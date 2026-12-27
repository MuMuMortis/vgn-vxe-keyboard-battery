using DeviceBatteryInfo.ConfigFlow;
using DeviceBatteryInfo.Sources.Hid;
using DeviceBatteryInfo.Sources.Vxe;

namespace DeviceBatteryInfo.Tests;

internal static class TestModels
{
    public static DeviceModelCatalog Catalog() =>
        new(
            [
                new HidFamily(
                    [new VxeProtocol(), new VgnProtocol(), new VgnS87Protocol()],
                    new HidSharpTransport(Serilog.Core.Logger.None),
                    Serilog.Core.Logger.None
                ),
            ]
        );
}
