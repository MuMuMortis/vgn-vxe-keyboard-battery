using DeviceBatteryInfo.Core;
using DeviceBatteryInfo.Sources.Hid;

namespace DeviceBatteryInfo.Sources.Vxe;

// VXE keyboards that VGN VHUB drives with the shared "weisheng" protocol.
// The V87 dongle (320F:5088) was verified on real hardware; the wired ids and the other models are
// taken from VGN VHUB's device table and use the same protocol, but were not tested here.
internal sealed class VxeProtocol() : WeishengProtocol("VXE", 0x320F)
{
    public override IReadOnlyList<HidDeviceInfo> Devices { get; } =
    [
        new("V87", 0x5088, 0x5055) { Kind = BatterySourceKind.Keyboard },
        new("V87 RGB", 0x5055) { Kind = BatterySourceKind.Keyboard },
        new("VXE75", 0x5088, 0x5055) { Kind = BatterySourceKind.Keyboard },
        new("VXE75 V2", 0x5088, 0x5055) { Kind = BatterySourceKind.Keyboard },
    ];
}
