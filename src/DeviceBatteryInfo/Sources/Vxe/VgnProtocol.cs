using DeviceBatteryInfo.Core;
using DeviceBatteryInfo.Sources.Hid;

namespace DeviceBatteryInfo.Sources.Vxe;

// VGN keyboards that VGN VHUB drives with the shared "weisheng" protocol (320F:5055 cable,
// 320F:5088 dongle). Ids are from VGN VHUB's device table; none of these were tested here.
internal sealed class VgnProtocol() : WeishengProtocol("VGN", 0x320F)
{
    public override IReadOnlyList<HidDeviceInfo> Devices { get; } =
    [
        new("S99", 0x5088, 0x5055) { Kind = BatterySourceKind.Keyboard },
        new("V98pro", 0x5088, 0x5055) { Kind = BatterySourceKind.Keyboard },
        new("V98pro V2", 0x5088, 0x5055) { Kind = BatterySourceKind.Keyboard },
        new("N75 PRO", 0x5088, 0x5055) { Kind = BatterySourceKind.Keyboard },
    ];
}

// The VGN S87 uses a different vendor id (373B) but the same weisheng protocol and report ids.
internal sealed class VgnS87Protocol() : WeishengProtocol("VGN", 0x373B)
{
    public override IReadOnlyList<HidDeviceInfo> Devices { get; } =
        [new("S87", 0x1029, 0x1028) { Kind = BatterySourceKind.Keyboard }];
}
