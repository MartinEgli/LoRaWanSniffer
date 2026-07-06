using System.Globalization;
using System.IO.Ports;
using LoRaWanSniffer.Core;

namespace LoRaWanSniffer.Gui;

internal sealed class MainForm : Form
{
    private readonly ComboBox _profileCombo = new();
    private readonly ComboBox _portCombo = new();
    private readonly NumericUpDown _baudRateInput = new();
    private readonly TextBox _frequencyInput = new();
    private readonly NumericUpDown _sfInput = new();
    private readonly NumericUpDown _bandwidthInput = new();
    private readonly NumericUpDown _codingRateInput = new();
    private readonly NumericUpDown _syncWordInput = new();
    private readonly CheckBox _forceConfigCheck = new();
    private readonly CheckBox _payloadOnlyCheck = new();
    private readonly Button _refreshPortsButton = new();
    private readonly Button _startButton = new();
    private readonly Button _stopButton = new();
    private readonly Button _clearButton = new();
    private readonly Button _exportButton = new();
    private readonly Label _profileDescription = new();
    private readonly DataGridView _grid = new();
    private readonly StatusStrip _statusStrip = new();
    private readonly ToolStripStatusLabel _statusLabel = new();
    private readonly List<SniffPacket> _packets = [];
    private DraginoSerialSniffer? _sniffer;

    public MainForm()
    {
        Text = "LoRaWAN Sniffer Lab";
        Width = 1320;
        Height = 820;
        MinimumSize = new Size(1100, 640);
        StartPosition = FormStartPosition.CenterScreen;

        BuildLayout();
        LoadProfiles();
        RefreshPorts();
        UpdateControlState(running: false);
    }

    protected override async void OnFormClosing(FormClosingEventArgs e)
    {
        await StopSnifferAsync();
        base.OnFormClosing(e);
    }

    private void BuildLayout()
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4,
            Padding = new Padding(10)
        };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        Controls.Add(root);

        var controls = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            WrapContents = true
        };
        root.Controls.Add(controls, 0, 0);

        ConfigureCombo(_profileCombo, width: 260);
        ConfigureCombo(_portCombo, width: 100);
        ConfigureNumeric(_baudRateInput, 1200, 921600, 9600, width: 90);
        ConfigureNumeric(_sfInput, 5, 12, 7, width: 55);
        ConfigureNumeric(_bandwidthInput, 0, 9, 0, width: 55);
        ConfigureNumeric(_codingRateInput, 1, 4, 1, width: 55);
        ConfigureNumeric(_syncWordInput, 0, 1, 1, width: 55);
        _frequencyInput.Width = 85;
        _frequencyInput.Text = "868.100";

        _forceConfigCheck.Text = "P2P config";
        _forceConfigCheck.Checked = true;
        _forceConfigCheck.AutoSize = true;
        _payloadOnlyCheck.Text = "nur Payload";
        _payloadOnlyCheck.Checked = true;
        _payloadOnlyCheck.AutoSize = true;

        _refreshPortsButton.Text = "Ports";
        _startButton.Text = "Start";
        _stopButton.Text = "Stop";
        _clearButton.Text = "Clear";
        _exportButton.Text = "CSV";

        controls.Controls.AddRange([
            Labeled("Hardware", _profileCombo),
            Labeled("Port", _portCombo),
            _refreshPortsButton,
            Labeled("Baud", _baudRateInput),
            Labeled("MHz", _frequencyInput),
            Labeled("SF", _sfInput),
            Labeled("BW", _bandwidthInput),
            Labeled("CR", _codingRateInput),
            Labeled("SW", _syncWordInput),
            _forceConfigCheck,
            _payloadOnlyCheck,
            _startButton,
            _stopButton,
            _clearButton,
            _exportButton
        ]);

        _profileDescription.Dock = DockStyle.Top;
        _profileDescription.AutoSize = true;
        _profileDescription.Padding = new Padding(2, 8, 2, 8);
        root.Controls.Add(_profileDescription, 0, 1);

        ConfigureGrid();
        root.Controls.Add(_grid, 0, 2);

        _statusStrip.Items.Add(_statusLabel);
        _statusLabel.Text = "Bereit";
        root.Controls.Add(_statusStrip, 0, 3);

        _profileCombo.SelectedIndexChanged += (_, _) => ProfileChanged();
        _refreshPortsButton.Click += (_, _) => RefreshPorts();
        _startButton.Click += async (_, _) => await StartSnifferAsync();
        _stopButton.Click += async (_, _) => await StopSnifferAsync();
        _clearButton.Click += (_, _) => ClearPackets();
        _exportButton.Click += (_, _) => ExportCsv();
    }

    private static Control Labeled(string label, Control control)
    {
        var panel = new FlowLayoutPanel
        {
            AutoSize = true,
            WrapContents = false,
            Margin = new Padding(4, 3, 4, 3)
        };
        panel.Controls.Add(new Label
        {
            Text = label,
            AutoSize = true,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(0, 6, 3, 0)
        });
        panel.Controls.Add(control);
        return panel;
    }

    private static void ConfigureCombo(ComboBox comboBox, int width)
    {
        comboBox.DropDownStyle = ComboBoxStyle.DropDownList;
        comboBox.Width = width;
    }

    private static void ConfigureNumeric(NumericUpDown input, int min, int max, int value, int width)
    {
        input.Minimum = min;
        input.Maximum = max;
        input.Value = value;
        input.Width = width;
    }

    private void ConfigureGrid()
    {
        _grid.Dock = DockStyle.Fill;
        _grid.AllowUserToAddRows = false;
        _grid.AllowUserToDeleteRows = false;
        _grid.ReadOnly = true;
        _grid.RowHeadersVisible = false;
        _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;
        _grid.Columns.Add("time", "Zeit");
        _grid.Columns.Add("mtype", "MType");
        _grid.Columns.Add("devaddr", "DevAddr");
        _grid.Columns.Add("fcnt", "FCnt");
        _grid.Columns.Add("fport", "FPort");
        _grid.Columns.Add("payload", "Payload Hex");
        _grid.Columns.Add("rssi", "RSSI");
        _grid.Columns.Add("snr", "SNR");
        _grid.Columns.Add("mic", "MIC");
        _grid.Columns.Add("raw", "Raw Hex");
        _grid.Columns.Add("message", "Info");

        SetColumnWidth("time", 150);
        SetColumnWidth("mtype", 150);
        SetColumnWidth("devaddr", 95);
        SetColumnWidth("fcnt", 70);
        SetColumnWidth("fport", 60);
        SetColumnWidth("payload", 180);
        SetColumnWidth("rssi", 55);
        SetColumnWidth("snr", 55);
        SetColumnWidth("mic", 85);
        SetColumnWidth("raw", 330);
        SetColumnWidth("message", 230);
    }

    private void SetColumnWidth(string name, int width) => _grid.Columns[name].Width = width;

    private void LoadProfiles()
    {
        _profileCombo.Items.Clear();
        foreach (var profile in HardwareProfile.All)
        {
            _profileCombo.Items.Add(profile);
        }

        _profileCombo.SelectedIndex = 0;
    }

    private void RefreshPorts()
    {
        var selected = _portCombo.SelectedItem as string;
        _portCombo.Items.Clear();
        foreach (var portName in SerialPort.GetPortNames().Order(StringComparer.OrdinalIgnoreCase))
        {
            _portCombo.Items.Add(portName);
        }

        if (selected is not null && _portCombo.Items.Contains(selected))
        {
            _portCombo.SelectedItem = selected;
        }
        else if (_portCombo.Items.Count > 0)
        {
            var draginoPort = _portCombo.Items.Cast<string>().FirstOrDefault(name => name.Equals("COM14", StringComparison.OrdinalIgnoreCase));
            _portCombo.SelectedItem = draginoPort ?? _portCombo.Items[0];
        }
    }

    private void ProfileChanged()
    {
        if (_profileCombo.SelectedItem is not HardwareProfile profile)
        {
            return;
        }

        _profileDescription.Text = profile.Description;
        _syncWordInput.Value = profile.DefaultSyncWord;
        _forceConfigCheck.Enabled = profile.ConfigureDraginoP2P;
        _startButton.Enabled = profile.IsImplemented && _sniffer is null;
    }

    private async Task StartSnifferAsync()
    {
        if (_profileCombo.SelectedItem is not HardwareProfile profile)
        {
            return;
        }

        if (!profile.IsImplemented)
        {
            MessageBox.Show(this, "Dieses Hardwareprofil ist vorbereitet, aber noch nicht implementiert.", "Profil", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        if (_portCombo.SelectedItem is not string portName)
        {
            MessageBox.Show(this, "Bitte einen COM-Port auswaehlen.", "Port fehlt", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (!double.TryParse(_frequencyInput.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out var frequency))
        {
            MessageBox.Show(this, "Frequenz bitte als Zahl mit Punkt eingeben, z.B. 868.100.", "Frequenz", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var settings = new SnifferSettings(
            profile,
            portName,
            (int)_baudRateInput.Value,
            frequency,
            (int)_sfInput.Value,
            (int)_bandwidthInput.Value,
            (int)_codingRateInput.Value,
            (int)_syncWordInput.Value,
            Crc: 1,
            ForceP2PConfig: _forceConfigCheck.Checked,
            ResetAfterConfig: true,
            PayloadOnly: _payloadOnlyCheck.Checked);

        try
        {
            _sniffer = new DraginoSerialSniffer(settings, SynchronizationContext.Current ?? new WindowsFormsSynchronizationContext());
            _sniffer.PacketReceived += (_, packet) => AddPacket(packet);
            _sniffer.StatusChanged += (_, status) => _statusLabel.Text = status;
            _sniffer.Start();
            UpdateControlState(running: true);
            await Task.CompletedTask;
        }
        catch (Exception ex)
        {
            _sniffer?.Dispose();
            _sniffer = null;
            UpdateControlState(running: false);
            MessageBox.Show(this, ex.Message, "Start fehlgeschlagen", MessageBoxButtons.OK, MessageBoxIcon.Error);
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
        await sniffer.StopAsync();
        sniffer.Dispose();
        UpdateControlState(running: false);
    }

    private void UpdateControlState(bool running)
    {
        _startButton.Enabled = !running && (_profileCombo.SelectedItem as HardwareProfile)?.IsImplemented == true;
        _stopButton.Enabled = running;
        _profileCombo.Enabled = !running;
        _portCombo.Enabled = !running;
        _refreshPortsButton.Enabled = !running;
    }

    private void AddPacket(SniffPacket packet)
    {
        _packets.Add(packet);
        _grid.Rows.Add(
            packet.Timestamp.ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture),
            packet.MType.ToDisplayText(),
            packet.DevAddr,
            packet.FCnt,
            packet.FPort,
            packet.PayloadHex,
            packet.Rssi,
            packet.Snr,
            packet.Mic,
            packet.RawHex,
            packet.Message);
        if (_grid.Rows.Count > 0)
        {
            _grid.FirstDisplayedScrollingRowIndex = _grid.Rows.Count - 1;
        }

        _statusLabel.Text = $"{_packets.Count} Paketzeilen";
    }

    private void ClearPackets()
    {
        _packets.Clear();
        _grid.Rows.Clear();
        _statusLabel.Text = "Bereit";
    }

    private void ExportCsv()
    {
        if (_packets.Count == 0)
        {
            return;
        }

        using var dialog = new SaveFileDialog
        {
            Filter = "CSV (*.csv)|*.csv",
            FileName = $"lorawan-sniff-{DateTime.Now:yyyyMMdd-HHmmss}.csv"
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        using var writer = new StreamWriter(dialog.FileName);
        writer.WriteLine("timestamp,mtype,devaddr,fcnt,fport,payload_hex,rssi,snr,mic,raw_hex,message");
        foreach (var packet in _packets)
        {
            writer.WriteLine(string.Join(",", [
                Csv(packet.Timestamp.ToString("O", CultureInfo.InvariantCulture)),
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

        _statusLabel.Text = $"CSV gespeichert: {dialog.FileName}";
    }

    private static string Csv(string value) => "\"" + value.Replace("\"", "\"\"") + "\"";
}
