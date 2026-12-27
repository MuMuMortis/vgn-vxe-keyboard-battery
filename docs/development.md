# Development

## Requirements

- .NET SDK 10.0.
- The Macro Deck plugin CLI, for running against Macro Deck and packing:
  `dotnet tool install --global MacroDeck.Plugin.Cli --prerelease` (or keep the version the other
  Macro Deck plugins use).

## Build and test

```bash
dotnet build
dotnet test
```

The build and the tests need no Macro Deck installation. The test project references the source
project directly.

Some tests check the manifest, the localization catalog and the model catalog. Remember to bump
`version` in `src/DeviceBatteryInfo/manifest.json` on every artifact you hand over: Macro Deck caches
per-plugin state by version, so re-installing the same version can leave stale widget registrations.

## Project layout

```
src/DeviceBatteryInfo/
  manifest.json                  plugin id, name, version and entrypoints
  Program.cs                     DI: registry, polling, battery source registration
  BatteryIntegration*.cs         the integration (variables, events, config flow, widgets, issues,
                                 host battery catalog)
  ConfigFlow/                    display name -> brand -> model; config entry reader
  Core/                          battery slots, registry, polling, trend, charging inference
  Sources/Hid/                   HID enumeration and the input/output report transport
  Sources/Vxe/                   the VGN/VXE "weisheng" protocol and its model lists
  Ui/                            the Battery panel / Battery tile UI
  Variables/                     variable catalogue
  Localization/Strings.resx      UI strings
  Assets/icon.svg
tests/DeviceBatteryInfo.Tests/   unit tests
packaging/linux/                 the udev rule (also copied into docs/linux-setup.md)
```

## The protocol

VGN VHUB's "weisheng" keyboard protocol is used by the models listed in the README. The dongle or
the cable exposes a vendor HID collection (`FF1C:0092`) with 64-byte input and output reports. The
plugin writes report id 4 followed by `[0, 0, 26, 6, 0, 0, 0]` (command 26 = get battery level).
The reply is report id 4 with command 26 echoed in byte 3; the level is byte 8 and the charging
flag is byte 9. `Sources/Vxe/WeishengProtocol.cs` has the code, `Sources/Vxe/VxeProtocol.cs` and
`Sources/Vxe/VgnProtocol.cs` the vendor and product ids taken from VGN VHUB's device table.

Only the VXE V87 over its 2.4G dongle (`320F:5088`) has been verified on real hardware.

## Packing

```bash
macrodeck-plugin build --source src/DeviceBatteryInfo --output ./artifacts
```

The result is `artifacts/com.mumumortis.vgn-vxe-keyboard-battery-<version>.macroDeckPlugin`. Install it from
Macro Deck's Integrations page ("Install from file"). The package is not signed in the store; Macro
Deck asks for confirmation on install.
