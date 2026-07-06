namespace LoRaWanSniffer.Core;

public sealed class SniffPacket
{
    public DateTimeOffset Timestamp { get; set; } = DateTimeOffset.Now;
    public PacketDirection Direction { get; set; } = PacketDirection.Rx;
    public string DeviceName { get; set; } = "";
    public LoRaWanMessageType MType { get; set; } = LoRaWanMessageType.Unknown;
    public string DevAddr { get; set; } = "";
    public string JoinEui { get; set; } = "";
    public string DevEui { get; set; } = "";
    public string FCnt { get; set; } = "";
    public string FPort { get; set; } = "";
    public string PayloadHex { get; set; } = "";
    public string Mic { get; set; } = "";
    public string Rssi { get; set; } = "";
    public string Snr { get; set; } = "";
    public string RawHex { get; set; } = "";
    public string Message { get; set; } = "";

    public bool HasPayload =>
        !string.IsNullOrWhiteSpace(PayloadHex) ||
        Message.Contains("payload=", StringComparison.OrdinalIgnoreCase);
}
