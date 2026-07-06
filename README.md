# LoRaWAN Sniffer

Windows tools for local LoRaWAN and raw LoRa sniffing experiments.

## Projects

| Project | Purpose |
| --- | --- |
| `LoRaWanSniffer.Core` | Hardware profiles, serial handling and LoRaWAN frame parsing. |
| `LoRaWanSniffer.Gui` | Lightweight WinForms desktop UI. |
| `LoRaWanSniffer.WinUI` | WinUI 3 desktop UI with device coloring and newest-first packet view. |

## Build

```powershell
dotnet build .\LoRaWanSniffer.Core\LoRaWanSniffer.Core.csproj
dotnet build .\LoRaWanSniffer.Gui\LoRaWanSniffer.Gui.csproj
dotnet build .\LoRaWanSniffer.WinUI\LoRaWanSniffer.WinUI.csproj -p:Platform=x64
```

## Publish

```powershell
dotnet publish .\LoRaWanSniffer.Gui\LoRaWanSniffer.Gui.csproj -c Release -r win-x64 --self-contained false -o .\LoRaWanSniffer.Gui\dist\win-x64
dotnet publish .\LoRaWanSniffer.WinUI\LoRaWanSniffer.WinUI.csproj -c Release -p:Platform=x64 -r win-x64 --self-contained false -p:PublishTrimmed=false -o .\LoRaWanSniffer.WinUI\dist\win-x64
```
