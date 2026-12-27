# Agent guidance

This repository is **VGN/VXE Keyboard Battery**, a standalone Macro Deck 3 plugin that shows the
battery of VGN and VXE keyboards (VGN VHUB's "weisheng" protocol, over the 2.4G dongle or the USB
cable). It is a fork of [PyFlat's Device Battery Info](https://github.com/PyFlat/Device-Battery-Info)
with the original widget UI and feature set kept, but only the VGN/VXE keyboard support remains: the
PC, phone/ADB, Bluetooth, KDE Connect and other-brand sources have been removed. Keep the MIT license
and the attribution in README.md when changing the project.

## Orientation

```
src/DeviceBatteryInfo/
  manifest.json                   plugin id com.mumumortis.vgn-vxe-keyboard-battery, name, version, entrypoints
  Program.cs                      DI: registry, polling, battery source registration
  BatteryIntegration*.cs          the integration: variables, events, config flow, widgets, issues,
                                  host battery catalog (IBatteryProvider)
  ConfigFlow/                     DeviceConfigFlow (display name, then brand + model),
                                  DeviceModelCatalog (brand -> models), DeviceEntryReader,
                                  DeviceConfigKeys
  Core/                           BatterySlot/DeviceType, DeviceCatalog, BatteryRegistry,
                                  BatteryPollingService, BatteryTrendTracker, ChargingInference,
                                  DeviceAccessProblems, HostCallRetry, RefreshRequests
  Sources/Hid/                    HID enumeration (HidSharp), the input/output report transport
                                  (HidSharpTransport), HidProtocol, HidFamily
  Sources/Vxe/                    WeishengProtocol (shared parse/request) and the model lists:
                                  VxeProtocol (brand VXE), VgnProtocol (brand VGN, 320F),
                                  VgnS87Protocol (brand VGN, 373B)
  Sources/DeviceFamily.cs         DeviceModel / IDeviceFamily / DeviceFamilyProvider contracts
  Sources/BatterySourceRegistration.cs  DI registration (assembly scan for HidProtocol families)
  Ui/                             Battery panel / Battery tile: BatteryWidgetView, DeviceGlyphs,
                                  BatteryWidgetConfigView, BatteryWidgetModel, BatteryWidgetTypes,
                                  BatteryWidgetSamples, BatteryWidgetPreviews, TextWidth, UiViewSession
  Actions/RefreshBatteryAction.cs "refresh" action
  Variables/BatteryVariableCatalog.cs  slot -> variable definitions
  Localization/Strings.resx       UI strings (the typed Strings class is generated at build time)
  Assets/icon.svg
tests/DeviceBatteryInfo.Tests/    unit tests (no hardware required)
packaging/linux/70-vgn-vxe-keyboard-battery.rules   udev rule, copied verbatim into docs/linux-setup.md
docs/                             development.md, linux-setup.md, adding-a-device.md
tools/StoreCanvas.cs              optional helper to pad store screenshot PNGs to 16:9
```

## Supported models

Model ids are persisted in user config, so never rename a shipped model (`slug(brand + name)`):

- VXE: `vxe-v87`, `vxe-v87-rgb`, `vxe-vxe75`, `vxe-vxe75-v2`
- VGN: `vgn-s99`, `vgn-v98pro`, `vgn-v98pro-v2`, `vgn-n75-pro`, `vgn-s87`

Product ids are listed in `Sources/Vxe/VxeProtocol.cs` and `Sources/Vxe/VgnProtocol.cs` (from VGN
VHUB's device table: 320F cable `5055`, dongle `5088`, VGN S87 cable `1028`, dongle `1029`; V87 RGB
is cable only). Only the VXE V87 over its 2.4G dongle has been verified on real hardware. When
adding or removing a model, update the README table, the model lists in the protocol files, and the
Linux udev rule plus its copy in `docs/linux-setup.md`.

## Protocol facts

The shared `weisheng` protocol (also called Evision elsewhere) is a vendor HID collection
`FF1C:0092` with 64-byte input and output reports (`HidReportKind.InputOutput`). The plugin writes
report id 4 then `[0, 0, 26, 6, 0, 0, 0]` (command 26) and matches a reply by report id 4 with
command 26 in byte 3. Level is byte 8, charging flag is byte 9 (any non-zero value is charging).
Levels above 100 throw instead of publishing a bogus value. The reply must be matched because the
same collection carries replies to every other keyboard command. `WeishengProtocol.ReadAsync` and
`ParseBattery` hold this logic; the concrete protocols only supply brand, vendor id and devices.

## Rules that are easy to get wrong

- **Bump `manifest.json` `version` on every artifact you hand over.** Macro Deck caches per-plugin
  state (localization, widget registrations) by version; re-installing the same version can leave a
  stale catalog and make widget types look missing.
- **The whole variable set is an on-demand catalog.** `BatteryIntegration.Variables` is empty on
  purpose (`SupportsCatalog => true`). Do not add eager variables; the host rejects a variable that
  is both eager and on-demand. Variable ids are `battery_<slot id>_<field>`; the folder is the
  `ParentId` only. Device names are `slug(display name)`, deduped in entry-id order.
- **`BatteryIntegration` is a singleton** and a host capability handler. Never block in a host
  callback; variable pushes are fire-and-forget. Wrap host calls that can be throttled in
  `HostCallRetry.RunAsync`.
- **UI layout is inherited from Device Battery Info.** Keep the widget UI and its options
  (layouts, rings/list, thresholds, colours, icons, ring style, name position, flows) intact.
  The udev rules and README are the only docs that list models.
- **Every configured keyboard is also published to Macro Deck's battery catalog** through
  `IBatteryProvider`/`HostBatteryPublisher`, driving the host's built-in Battery widget and letting
  other plugins' widgets show our keyboard as an "other provider" device. Other providers' devices
  are no longer shown in our own widgets.
- **A device is a model in a device family.** `HidFamily` runs every `HidProtocol`; protocols are
  registered by assembly scan in `BatterySourceRegistration.AddBatterySources`. A config entry
  stores `type=catalog` and `catalogDevice=<model id>`; `DeviceEntryReader` accepts the older form
  where the model id was stored as `type`. Unknown model ids are ignored.
- **HID facts:** `HidFamily` probes candidates with the protocol's own `ReadAsync` for up to 400 ms
  (`HidChannel.ProbeBudget`), caches the answering path, and forgets it when a read fails so a
  dongle/cable switch is picked up. Two entries of the same model are bound to different physical
  units (serial, else parent-instance token). The VXE V87 reply arrives in roughly 10-16 ms, well
  inside the default read budget (2 s). Only the vendor collection answers; the boot keyboard
  collection times out and is skipped by probing.
- **Linux permissions:** `BatteryIntegration.Issues` reports devices `HidFamily` recorded as
  blocked (`DeviceAccessProblems`); the fix is the udev rule in `packaging/linux/` (see
  `docs/linux-setup.md`).
- **Widgets:** never add a `press` event to the widget tree (the host then skips flows). The
  `UiSurfaceDeclarations` includes widget, preview and config. `BatteryWidgetConfigView` serves the
  widget config surface. Tests build every tree through a real `UiView`.
- **Tests:** run `dotnet test` (or an NUnit runner against the test DLL if the test-host process
  cannot be monitored in your environment). 190 tests pass at the time of writing.

## Packing

```bash
macrodeck-plugin build --source src/DeviceBatteryInfo --output ./artifacts
```

This publishes win-x64, osx-arm64 and linux-x64 and writes
`artifacts/com.mumumortis.vgn-vxe-keyboard-battery-<version>.macroDeckPlugin`. The manifest `permissions` must
stay minimal (`device:usb` only). The package is unsigned; Macro Deck asks for confirmation when
installing from file.
