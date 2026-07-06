using System.Collections.ObjectModel;
using System.Globalization;
using System.IO.Ports;
using System.Text;
using LoRaWanSniffer.Core;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml.Media;
using Windows.UI;

namespace LoRaWanSniffer.WinUI.Views
{
    public partial class MainPage : Page
    {
        private readonly ObservableCollection<PacketRow> _packetRows = [];
        private readonly List<SniffPacket> _packets = [];
        private readonly Dictionary<string, SolidColorBrush> _deviceBrushes = new(StringComparer.OrdinalIgnoreCase);
        private DraginoSerialSniffer? _sniffer;

        public MainPage()
        {
            InitializeComponent();
            PacketList.ItemsSource = _packetRows;
            LoadBaudRates();
            LoadRegions();
            LoadProfiles();
            RefreshPorts();
            UpdateControlState(running: false);
        }

        private void LoadBaudRates()
        {
            foreach (var baudRate in new[] { 9600, 19200, 38400, 57600, 115200, 230400, 460800, 921600 })
            {
                BaudCombo.Items.Add(baudRate);
            }

            BaudCombo.SelectedItem = 9600;
        }

        private void LoadRegions()
        {
            RegionCombo.ItemsSource = LoRaFrequencyRegion.All;
            RegionCombo.SelectedIndex = 0;
        }

        private void LoadProfiles()
        {
            HardwareCombo.ItemsSource = HardwareProfile.All;
            HardwareCombo.SelectedIndex = 0;
        }

        private void RefreshPorts()
        {
            var selected = PortCombo.SelectedItem as string;
            PortCombo.Items.Clear();
            foreach (var portName in SerialPort.GetPortNames().Order(StringComparer.OrdinalIgnoreCase))
            {
                PortCombo.Items.Add(portName);
            }

            if (selected is not null && PortCombo.Items.Contains(selected))
            {
                PortCombo.SelectedItem = selected;
            }
            else if (PortCombo.Items.Count > 0)
            {
                var draginoPort = PortCombo.Items
                    .Cast<string>()
                    .FirstOrDefault(name => name.Equals("COM14", StringComparison.OrdinalIgnoreCase));
                PortCombo.SelectedItem = draginoPort ?? PortCombo.Items[0];
            }
        }

        private void OnProfileChanged(object sender, SelectionChangedEventArgs e)
        {
            if (HardwareCombo.SelectedItem is not HardwareProfile profile)
            {
                return;
            }

            ProfileDescription.Text = profile.Description;
            SyncWordBox.Value = profile.DefaultSyncWord;
            ForceConfigCheck.IsEnabled = profile.ConfigureDraginoP2P;
            UpdateControlState(running: _sniffer is not null);
        }

        private void OnRegionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (RegionCombo.SelectedItem is not LoRaFrequencyRegion region)
            {
                return;
            }

            FrequencyCombo.ItemsSource = region.Channels;
            FrequencyCombo.SelectedIndex = region.Channels.Count > 0 ? 0 : -1;
        }

        private void OnRefreshPortsClicked(object sender, RoutedEventArgs e) => RefreshPorts();

        private async void OnStartClicked(object sender, RoutedEventArgs e)
        {
            await StartSnifferAsync();
        }

        private async void OnStopClicked(object sender, RoutedEventArgs e)
        {
            await StopSnifferAsync();
        }

        private void OnClearClicked(object sender, RoutedEventArgs e)
        {
            _packets.Clear();
            _packetRows.Clear();
            StatusText.Text = "Bereit";
        }

        private void OnNewestFirstChanged(object sender, RoutedEventArgs e) => RefreshPacketOrder();

        private void OnExportClicked(object sender, RoutedEventArgs e)
        {
            if (_packets.Count == 0)
            {
                StatusText.Text = "Keine Paketzeilen fuer CSV-Export";
                return;
            }

            var directory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                "LoRaWanSniffer");
            Directory.CreateDirectory(directory);

            var fileName = $"lorawan-sniff-{DateTime.Now:yyyyMMdd-HHmmss}.csv";
            var path = Path.Combine(directory, fileName);
            File.WriteAllText(path, BuildCsv(), Encoding.UTF8);
            StatusText.Text = $"CSV gespeichert: {path}";
        }

        private async Task StartSnifferAsync()
        {
            if (HardwareCombo.SelectedItem is not HardwareProfile profile)
            {
                return;
            }

            if (!profile.IsImplemented)
            {
                await ShowMessageAsync("Dieses Hardwareprofil ist vorbereitet, aber noch nicht implementiert.");
                return;
            }

            if (PortCombo.SelectedItem is not string portName)
            {
                await ShowMessageAsync("Bitte einen COM-Port auswaehlen.");
                return;
            }

            if (BaudCombo.SelectedItem is not int baudRate)
            {
                await ShowMessageAsync("Bitte eine Baudrate auswaehlen.");
                return;
            }

            if (FrequencyCombo.SelectedItem is not LoRaFrequencyChannel channel)
            {
                await ShowMessageAsync("Bitte eine Frequenz auswaehlen.");
                return;
            }

            var settings = new SnifferSettings(
                profile,
                portName,
                baudRate,
                channel.FrequencyMHz,
                Convert.ToInt32(SfBox.Value, CultureInfo.InvariantCulture),
                Convert.ToInt32(BandwidthBox.Value, CultureInfo.InvariantCulture),
                Convert.ToInt32(CodingRateBox.Value, CultureInfo.InvariantCulture),
                Convert.ToInt32(SyncWordBox.Value, CultureInfo.InvariantCulture),
                Crc: 1,
                ForceP2PConfig: ForceConfigCheck.IsChecked == true,
                ResetAfterConfig: true,
                PayloadOnly: PayloadOnlyCheck.IsChecked == true);

            try
            {
                _sniffer = new DraginoSerialSniffer(settings);
                _sniffer.PacketReceived += OnPacketReceived;
                _sniffer.StatusChanged += OnStatusChanged;
                _sniffer.Start();
                UpdateControlState(running: true);
            }
            catch (Exception ex)
            {
                _sniffer?.Dispose();
                _sniffer = null;
                UpdateControlState(running: false);
                await ShowMessageAsync(ex.Message);
            }
        }

        private async Task StopSnifferAsync()
        {
            if (_sniffer is null)
            {
                return;
            }

            var sniffer = _sniffer;
            _sniffer = null;
            sniffer.PacketReceived -= OnPacketReceived;
            sniffer.StatusChanged -= OnStatusChanged;
            await sniffer.StopAsync();
            sniffer.Dispose();
            UpdateControlState(running: false);
        }

        private void OnPacketReceived(object? sender, SniffPacket packet)
        {
            DispatcherQueue.TryEnqueue(DispatcherQueuePriority.Normal, () => AddPacket(packet));
        }

        private void OnStatusChanged(object? sender, string status)
        {
            DispatcherQueue.TryEnqueue(DispatcherQueuePriority.Normal, () => StatusText.Text = status);
        }

        private void AddPacket(SniffPacket packet)
        {
            _packets.Add(packet);
            if (NewestFirstCheck.IsChecked == true)
            {
                _packetRows.Insert(0, CreatePacketRow(packet));
            }
            else
            {
                _packetRows.Add(CreatePacketRow(packet));
            }

            StatusText.Text = $"{_packets.Count} Paketzeilen";
        }

        private void RefreshPacketOrder()
        {
            if (NewestFirstCheck is null || _packetRows is null)
            {
                return;
            }

            _packetRows.Clear();
            var orderedPackets = NewestFirstCheck.IsChecked == true
                ? _packets.AsEnumerable().Reverse()
                : _packets;

            foreach (var packet in orderedPackets)
            {
                _packetRows.Add(CreatePacketRow(packet));
            }
        }

        private PacketRow CreatePacketRow(SniffPacket packet)
        {
            var key = GetDeviceKey(packet);
            return new PacketRow(packet, key, GetDeviceBrush(key));
        }

        private static string GetDeviceKey(SniffPacket packet)
        {
            if (!string.IsNullOrWhiteSpace(packet.DeviceName))
            {
                return packet.DeviceName;
            }

            if (!string.IsNullOrWhiteSpace(packet.DevAddr))
            {
                return packet.DevAddr;
            }

            if (!string.IsNullOrWhiteSpace(packet.DevEui))
            {
                return packet.DevEui;
            }

            if (!string.IsNullOrWhiteSpace(packet.JoinEui))
            {
                return packet.JoinEui;
            }

            return packet.Direction == PacketDirection.Tx ? "TX-local" : "unknown";
        }

        private SolidColorBrush GetDeviceBrush(string deviceKey)
        {
            if (_deviceBrushes.TryGetValue(deviceKey, out var brush))
            {
                return brush;
            }

            var palette = new[]
            {
                Color.FromArgb(255, 0, 120, 215),
                Color.FromArgb(255, 16, 137, 62),
                Color.FromArgb(255, 196, 43, 28),
                Color.FromArgb(255, 136, 23, 152),
                Color.FromArgb(255, 202, 80, 16),
                Color.FromArgb(255, 0, 153, 188),
                Color.FromArgb(255, 73, 130, 5),
                Color.FromArgb(255, 177, 70, 194),
                Color.FromArgb(255, 0, 99, 177),
                Color.FromArgb(255, 232, 17, 35),
                Color.FromArgb(255, 0, 178, 148),
                Color.FromArgb(255, 255, 140, 0)
            };

            var hash = 0;
            foreach (var value in deviceKey)
            {
                hash = unchecked((hash * 31) + value);
            }

            brush = new SolidColorBrush(palette[(hash & 0x7fffffff) % palette.Length]);
            _deviceBrushes[deviceKey] = brush;
            return brush;
        }

        private void UpdateControlState(bool running)
        {
            var canStart = !running && (HardwareCombo.SelectedItem as HardwareProfile)?.IsImplemented == true;
            StartButton.IsEnabled = canStart;
            StopButton.IsEnabled = running;
            HardwareCombo.IsEnabled = !running;
            PortCombo.IsEnabled = !running;
            BaudCombo.IsEnabled = !running;
            RegionCombo.IsEnabled = !running;
            FrequencyCombo.IsEnabled = !running;
            RefreshButton.IsEnabled = !running;
        }

        private async Task ShowMessageAsync(string message)
        {
            var dialog = new ContentDialog
            {
                Title = "LoRaWAN Sniffer",
                Content = message,
                CloseButtonText = "OK",
                XamlRoot = XamlRoot
            };

            await dialog.ShowAsync();
        }

        private string BuildCsv()
        {
            var builder = new StringBuilder();
            builder.AppendLine("timestamp,direction,device,mtype,devaddr,fcnt,fport,payload_hex,rssi,snr,mic,raw_hex,message");
            foreach (var packet in _packets)
            {
                builder.AppendLine(string.Join(",", [
                    Csv(packet.Timestamp.ToString("O", CultureInfo.InvariantCulture)),
                    Csv(packet.Direction.ToDisplayText()),
                    Csv(GetDeviceKey(packet)),
                    Csv(packet.MType.ToDisplayText()),
                    Csv(packet.DevAddr),
                    Csv(packet.FCnt),
                    Csv(packet.FPort),
                    Csv(packet.PayloadHex),
                    Csv(packet.Rssi),
                    Csv(packet.Snr),
                    Csv(packet.Mic),
                    Csv(packet.RawHex),
                    Csv(packet.Message)
                ]));
            }

            return builder.ToString();
        }

        private static string Csv(string value) => "\"" + value.Replace("\"", "\"\"") + "\"";
    }

    public sealed class PacketRow
    {
        public PacketRow(SniffPacket packet, string deviceLabel, SolidColorBrush deviceBrush)
        {
            DeviceLabel = deviceLabel;
            DeviceBrush = deviceBrush;
            Direction = packet.Direction.ToDisplayText();
            Time = packet.Timestamp.ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture);
            MType = packet.MType.ToDisplayText();
            DevAddr = packet.DevAddr;
            FCnt = packet.FCnt;
            FPort = packet.FPort;
            PayloadHex = packet.PayloadHex;
            Rssi = packet.Rssi;
            Snr = packet.Snr;
            Mic = packet.Mic;
            RawHex = packet.RawHex;
            Message = packet.Message;
        }

        public string DeviceLabel { get; }
        public SolidColorBrush DeviceBrush { get; }
        public string Direction { get; }
        public string Time { get; }
        public string MType { get; }
        public string DevAddr { get; }
        public string FCnt { get; }
        public string FPort { get; }
        public string PayloadHex { get; }
        public string Rssi { get; }
        public string Snr { get; }
        public string Mic { get; }
        public string RawHex { get; }
        public string Message { get; }
    }
}
