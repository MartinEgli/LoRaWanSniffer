namespace LoRaWanSniffer.Core;

public enum PacketDirection
{
    Rx = 0,
    Tx = 1
}

public enum LoRaWanMessageType
{
    Unknown = 0,
    JoinRequest,
    JoinAccept,
    UnconfirmedDataUp,
    UnconfirmedDataDown,
    ConfirmedDataUp,
    ConfirmedDataDown,
    RejoinRequest,
    Proprietary
}

public static class PacketEnumExtensions
{
    public static string ToDisplayText(this PacketDirection direction) =>
        direction == PacketDirection.Tx ? "TX" : "RX";

    public static string ToDisplayText(this LoRaWanMessageType messageType) =>
        messageType == LoRaWanMessageType.Unknown ? "" : messageType.ToString();

    public static LoRaWanMessageType ParseMessageType(string value) =>
        Enum.TryParse<LoRaWanMessageType>(value, ignoreCase: true, out var parsed)
            ? parsed
            : LoRaWanMessageType.Unknown;
}
