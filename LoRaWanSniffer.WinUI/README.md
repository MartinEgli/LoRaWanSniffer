# LoRaWAN Sniffer WinUI

WinUI-3-Desktop-App fuer lokale LoRaWAN-/Raw-LoRa-Sniffing-Experimente.

## Start

```powershell
dotnet run --project .\LoRaWanSniffer.WinUI\LoRaWanSniffer.WinUI.csproj -p:Platform=x64
```

## Build

```powershell
dotnet build .\LoRaWanSniffer.WinUI\LoRaWanSniffer.WinUI.csproj -p:Platform=x64
```

## Publish

```powershell
dotnet publish .\LoRaWanSniffer.WinUI\LoRaWanSniffer.WinUI.csproj -c Release -p:Platform=x64 -r win-x64 --self-contained false -p:PublishTrimmed=false -o .\LoRaWanSniffer.WinUI\dist\win-x64
```

Die App nutzt `LoRaWanSniffer.Core` fuer Hardwareprofile, Dragino-Serial-Handling und LoRaWAN-Frame-Parsing.

## Bedienung

- `Region` waehlt den LoRaWAN-Frequenzplan, z.B. EU868.
- `Frequenz` waehlt daraus einen einzelnen Kanal fuer den Single-Channel-Sniffer.
- `Baud` waehlt typische serielle Baudraten fuer Dragino/AT-/Serial-Quellen.
- `neueste oben` dreht die Paketliste live um, damit neue Eintraege oben erscheinen.
- Die Paketliste faerbt Devices stabil nach `DeviceName`, `DevAddr` oder `DevEUI`.
- M0-TX-Logs mit `device=... devaddr=... raw_hex=...` werden als TX-Zeilen dekodiert.
