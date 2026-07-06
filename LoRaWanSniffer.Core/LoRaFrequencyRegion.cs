using System.Globalization;

namespace LoRaWanSniffer.Core;

public sealed record LoRaFrequencyChannel(string Name, double FrequencyMHz, string Note = "")
{
    public override string ToString()
    {
        var frequency = FrequencyMHz.ToString("F3", CultureInfo.InvariantCulture);
        return string.IsNullOrWhiteSpace(Note)
            ? $"{Name} - {frequency} MHz"
            : $"{Name} - {frequency} MHz ({Note})";
    }
}

public sealed record LoRaFrequencyRegion(string Id, string Name, IReadOnlyList<LoRaFrequencyChannel> Channels)
{
    public override string ToString() => Name;

    public static IReadOnlyList<LoRaFrequencyRegion> All { get; } =
    [
        new(
            "eu868",
            "EU868 / Schweiz / Europa",
            [
                new("CH0", 868.100, "Standard uplink"),
                new("CH1", 868.300, "Standard uplink"),
                new("CH2", 868.500, "Standard uplink"),
                new("CH3", 867.100, "optional uplink"),
                new("CH4", 867.300, "optional uplink"),
                new("CH5", 867.500, "optional uplink"),
                new("CH6", 867.700, "optional uplink"),
                new("CH7", 867.900, "optional uplink"),
                new("RX2", 869.525, "typisch downlink")
            ]),
        new(
            "us915",
            "US915",
            [
                new("CH0", 902.300, "uplink"),
                new("CH1", 902.500, "uplink"),
                new("CH2", 902.700, "uplink"),
                new("CH3", 902.900, "uplink"),
                new("CH4", 903.100, "uplink"),
                new("CH5", 903.300, "uplink"),
                new("CH6", 903.500, "uplink"),
                new("CH7", 903.700, "uplink"),
                new("RX2", 923.300, "typisch downlink")
            ]),
        new(
            "au915",
            "AU915",
            [
                new("CH0", 915.200, "uplink"),
                new("CH1", 915.400, "uplink"),
                new("CH2", 915.600, "uplink"),
                new("CH3", 915.800, "uplink"),
                new("CH4", 916.000, "uplink"),
                new("CH5", 916.200, "uplink"),
                new("CH6", 916.400, "uplink"),
                new("CH7", 916.600, "uplink"),
                new("RX2", 923.300, "typisch downlink")
            ]),
        new(
            "as923",
            "AS923",
            [
                new("CH0", 923.200, "uplink"),
                new("CH1", 923.400, "uplink"),
                new("CH2", 922.200, "regional optional"),
                new("CH3", 922.400, "regional optional")
            ]),
        new(
            "in865",
            "IN865",
            [
                new("CH0", 865.0625, "uplink"),
                new("CH1", 865.4025, "uplink"),
                new("CH2", 865.9850, "uplink"),
                new("RX2", 866.5500, "typisch downlink")
            ]),
        new(
            "kr920",
            "KR920",
            [
                new("CH0", 922.100, "uplink"),
                new("CH1", 922.300, "uplink"),
                new("CH2", 922.500, "uplink"),
                new("RX2", 921.900, "typisch downlink")
            ]),
        new(
            "ru864",
            "RU864",
            [
                new("CH0", 864.100, "uplink"),
                new("CH1", 864.300, "uplink"),
                new("CH2", 864.500, "uplink"),
                new("CH3", 864.700, "uplink"),
                new("CH4", 864.900, "uplink"),
                new("RX2", 869.100, "typisch downlink")
            ])
    ];
}
