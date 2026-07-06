namespace LoRaWanSniffer.Core;

public sealed record SnifferSettings(
    HardwareProfile Profile,
    string PortName,
    int BaudRate,
    double FrequencyMHz,
    int SpreadingFactor,
    int BandwidthCode,
    int CodingRateCode,
    int SyncWord,
    int Crc,
    bool ForceP2PConfig,
    bool ResetAfterConfig,
    bool PayloadOnly);
