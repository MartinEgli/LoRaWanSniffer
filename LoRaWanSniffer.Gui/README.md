# LoRaWAN Sniffer GUI

Windows-Desktop-GUI fuer lokale LoRaWAN-/Raw-LoRa-Sniffing-Experimente.

## Start

```powershell
dotnet run --project .\LoRaWanSniffer.Gui\LoRaWanSniffer.Gui.csproj
```

## Aktuell unterstuetzt

| Profil | Status | Zweck |
| --- | --- | --- |
| Dragino LA66 USB P2P Kanal-Sniffer | implementiert | Konfiguriert LA66 P2P Firmware auf einen einzelnen Kanal und pollt `AT+RECV=0`. |
| Dragino LA66 Serial/AT Monitor | implementiert | Liest serielle AT-Ausgaben ohne Radio-Konfiguration. |
| Generische serielle Quelle | implementiert | Liest Text/Hex-Zeilen und versucht LoRaWAN-Frames zu dekodieren. |
| SX130x/SX1302/SX1303 Gateway Logs | vorbereitet | Fuer echte Multichannel-Gateway-Analyse vorgesehen. |
| ChirpStack MQTT Events | vorbereitet | Fuer spaetere Network-Server-Events vorgesehen. |

Der Dragino LA66 bleibt ein Single-Channel-Sniffer: Er sieht nur genau die eingestellte Frequenz, den Spreading Factor und die weiteren Funkparameter.
