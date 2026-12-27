# Adding a model

## A model that uses the same protocol

The model lists live in `src/DeviceBatteryInfo/Sources/Vxe/`:

- `VxeProtocol.cs` for VXE models (USB vendor id `320F`),
- `VgnProtocol.cs` for VGN models on vendor id `320F`,
- `VgnS87Protocol` in `VgnProtocol.cs` for the VGN S87 (vendor id `373B`).

A row in `Devices` is one model. `HidDeviceInfo` takes the model name and every product id it
answers on: the 2.4G dongle, the cable, or both. For example, the V87 is
`new("V87", 0x5088, 0x5055) { Kind = BatterySourceKind.Keyboard }` (dongle first).

Model ids are `slug(brand + name)` and stored in user configuration, so a new model must not reuse
an existing model's name in a way that collides, and a shipped model must never be renamed. Add a
line to the README table, to the Linux udev rule (`packaging/linux/70-vgn-vxe-keyboard-battery.rules`)
for each new product id, and copy the rule into `docs/linux-setup.md`. Run the tests before packing.

## A model with a different protocol

Add an `HidProtocol` implementation under `Sources/Vxe/` (see `WeishengProtocol.cs` for a complete
example of a request/reply protocol on `HidReportKind.InputOutput`) and declare its `Devices`. It is
registered automatically by `BatterySourceRegistration` (the assembly scan picks up every
non-abstract `HidProtocol`). Mention the model in the README table and the udev rule.

## Be honest about testing

A model is only marked as verified in the README when its battery was actually read on that model.
Ids and protocol details taken from a vendor app are useful, but say that they were not tested on
real hardware.
