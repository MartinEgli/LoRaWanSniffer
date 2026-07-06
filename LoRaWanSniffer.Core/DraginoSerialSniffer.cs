using System.Globalization;
using System.IO.Ports;
using System.Text;

namespace LoRaWanSniffer.Core;

public sealed class DraginoSerialSniffer : IDisposable
{
    private readonly SnifferSettings _settings;
    private readonly SynchronizationContext? _uiContext;
    private readonly StringBuilder _buffer = new();
    private SerialPort? _serialPort;
    private CancellationTokenSource? _cts;
    private Task? _worker;
    private string _lastRssi = "";
    private string _lastSnr = "";

    public event EventHandler<SniffPacket>? PacketReceived;
    public event EventHandler<string>? StatusChanged;

    public DraginoSerialSniffer(SnifferSettings settings, SynchronizationContext? uiContext = null)
    {
        _settings = settings;
        _uiContext = uiContext;
    }

    public void Start()
    {
        if (_worker is not null)
        {
            return;
        }

        _cts = new CancellationTokenSource();
        _serialPort = new SerialPort(_settings.PortName, _settings.BaudRate, Parity.None, 8, StopBits.One)
        {
            Handshake = Handshake.None,
            DtrEnable = false,
            RtsEnable = false,
            ReadTimeout = 100,
            WriteTimeout = 1000,
            NewLine = "\r\n",
            Encoding = Encoding.ASCII
        };

        _serialPort.Open();
        RaiseStatus($"Port {_settings.PortName} geoeffnet");
        _worker = Task.Run(() => RunAsync(_cts.Token));
    }

    public async Task StopAsync()
    {
        if (_cts is null)
        {
            return;
        }

        _cts.Cancel();
        if (_worker is not null)
        {
            try
            {
                await _worker.ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
            }
        }

        _worker = null;
        _cts.Dispose();
        _cts = null;
        CloseSerial();
        RaiseStatus("Gestoppt");
    }

    private async Task RunAsync(CancellationToken cancellationToken)
    {
        if (_serialPort is null)
        {
            return;
        }

        if (_settings.Profile.ConfigureDraginoP2P)
        {
            if (!_settings.ForceP2PConfig)
            {
                RaiseStatus("P2P-Konfiguration ist deaktiviert. ForceP2PConfig einschalten.");
                return;
            }

            await ConfigureDraginoP2PAsync(cancellationToken).ConfigureAwait(false);
        }

        var nextPoll = DateTimeOffset.Now.AddMilliseconds(500);
        while (!cancellationToken.IsCancellationRequested)
        {
            FlushSerialText();

            if (_settings.Profile.PollReceiveBuffer && DateTimeOffset.Now >= nextPoll)
            {
                SendCommand("AT+RECV=0", emit: !_settings.PayloadOnly);
                nextPoll = DateTimeOffset.Now.AddSeconds(1);
            }

            await Task.Delay(80, cancellationToken).ConfigureAwait(false);
        }
    }

    private async Task ConfigureDraginoP2PAsync(CancellationToken cancellationToken)
    {
        var frequency = _settings.FrequencyMHz.ToString("F3", CultureInfo.InvariantCulture);
        var commands = new[]
        {
            $"AT+FRE={frequency},{frequency}",
            $"AT+SF={_settings.SpreadingFactor},{_settings.SpreadingFactor}",
            $"AT+BW={_settings.BandwidthCode},{_settings.BandwidthCode}",
            $"AT+CR={_settings.CodingRateCode},{_settings.CodingRateCode}",
            $"AT+CRC={_settings.Crc},{_settings.Crc}",
            $"AT+SYNCWORD={_settings.SyncWord}",
            "AT+GROUPMOD=0,0",
            "AT+RXMOD=65535,0"
        };

        RaiseStatus($"Konfiguriere {_settings.FrequencyMHz:F3} MHz SF{_settings.SpreadingFactor}");
        foreach (var command in commands)
        {
            SendCommand(command, emit: !_settings.PayloadOnly);
            await Task.Delay(260, cancellationToken).ConfigureAwait(false);
            FlushSerialText();
        }

        if (_settings.ResetAfterConfig)
        {
            SendCommand("ATZ", emit: !_settings.PayloadOnly);
            await Task.Delay(4000, cancellationToken).ConfigureAwait(false);
            FlushSerialText();
        }

        RaiseStatus("Sniffer aktiv");
    }

    private void SendCommand(string command, bool emit)
    {
        _serialPort?.Write(command + "\r\n");
        if (emit)
        {
            RaisePacket(new SniffPacket { Direction = PacketDirection.Tx, Message = command });
        }
    }

    private void FlushSerialText()
    {
        if (_serialPort is null)
        {
            return;
        }

        var chunk = _serialPort.ReadExisting();
        if (chunk.Length == 0)
        {
            return;
        }

        _buffer.Append(chunk.Replace("\r\n", "\n").Replace('\r', '\n'));

        while (true)
        {
            var current = _buffer.ToString();
            var newlineIndex = current.IndexOf('\n', StringComparison.Ordinal);
            if (newlineIndex < 0)
            {
                break;
            }

            var line = current[..newlineIndex].Trim();
            _buffer.Remove(0, newlineIndex + 1);
            if (line.Length > 0)
            {
                ProcessLine(line);
            }
        }
    }

    private void ProcessLine(string line)
    {
        if (line.StartsWith("Rssi=", StringComparison.OrdinalIgnoreCase))
        {
            _lastRssi = line.Split('=', 2).Last().Trim();
            if (!_settings.PayloadOnly)
            {
                RaisePacket(new SniffPacket { Message = line, Rssi = _lastRssi, Snr = _lastSnr });
            }

            return;
        }

        var packet = LoRaWanFrameParser.TryParseReceiveLine(line, _lastRssi, _lastSnr);
        if (packet is null)
        {
            return;
        }

        if (!string.IsNullOrWhiteSpace(packet.Rssi))
        {
            _lastRssi = packet.Rssi;
        }

        if (!string.IsNullOrWhiteSpace(packet.Snr))
        {
            _lastSnr = packet.Snr;
        }

        if (_settings.PayloadOnly && !packet.HasPayload)
        {
            return;
        }

        RaisePacket(packet);
    }

    private void RaisePacket(SniffPacket packet) =>
        PostToContext(() => PacketReceived?.Invoke(this, packet));

    private void RaiseStatus(string status) =>
        PostToContext(() => StatusChanged?.Invoke(this, status));

    private void PostToContext(Action action)
    {
        if (_uiContext is null)
        {
            action();
            return;
        }

        _uiContext.Post(_ => action(), null);
    }

    private void CloseSerial()
    {
        if (_serialPort is null)
        {
            return;
        }

        try
        {
            if (_serialPort.IsOpen)
            {
                _serialPort.Close();
            }
        }
        finally
        {
            _serialPort.Dispose();
            _serialPort = null;
        }
    }

    public void Dispose()
    {
        _cts?.Cancel();
        CloseSerial();
        _cts?.Dispose();
    }
}
