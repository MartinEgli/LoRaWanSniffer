namespace LoRaWanSniffer.Core;

public sealed record HardwareProfile(
    string Id,
    string Name,
    string Description,
    bool IsImplemented,
    bool ConfigureDraginoP2P,
    bool PollReceiveBuffer,
    int DefaultSyncWord)
{
    public override string ToString() => Name;

    public static IReadOnlyList<HardwareProfile> All { get; } =
    [
        new(
            "dragino-la66-p2p",
            "Dragino LA66 USB P2P Kanal-Sniffer",
            "Konfiguriert LA66 P2P Firmware auf einen LoRaWAN-Kanal und pollt AT+RECV=0.",
            IsImplemented: true,
            ConfigureDraginoP2P: true,
            PollReceiveBuffer: true,
            DefaultSyncWord: 1),
        new(
            "dragino-la66-at-monitor",
            "Dragino LA66 Serial/AT Monitor",
            "Oeffnet den seriellen Port und liest AT-Ausgaben. Keine Radio-Konfiguration.",
            IsImplemented: true,
            ConfigureDraginoP2P: false,
            PollReceiveBuffer: false,
            DefaultSyncWord: 1),
        new(
            "generic-serial",
            "Generische serielle Quelle",
            "Liest Textzeilen von beliebiger serieller Hardware und versucht LoRaWAN-Hex zu dekodieren.",
            IsImplemented: true,
            ConfigureDraginoP2P: false,
            PollReceiveBuffer: false,
            DefaultSyncWord: 1),
        new(
            "sx130x-gateway",
            "SX130x/SX1302/SX1303 Gateway Logs",
            "Geplantes Profil fuer Gateway-Logs oder UDP/MQTT Events.",
            IsImplemented: false,
            ConfigureDraginoP2P: false,
            PollReceiveBuffer: false,
            DefaultSyncWord: 1),
        new(
            "chirpstack-mqtt",
            "ChirpStack MQTT Events",
            "Geplantes Profil fuer Application- und Gateway-Event-Streams.",
            IsImplemented: false,
            ConfigureDraginoP2P: false,
            PollReceiveBuffer: false,
            DefaultSyncWord: 1)
    ];
}
