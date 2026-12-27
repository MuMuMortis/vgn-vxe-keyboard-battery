using DeviceBatteryInfo.Core;
using DeviceBatteryInfo.Sources.Hid;

namespace DeviceBatteryInfo.Sources.Vxe;

// The "weisheng" keyboard protocol of VGN VHUB (also called the Evision protocol elsewhere), shared
// by a family of VGN and VXE keyboards. The dongle or cable exposes a vendor collection (usage page
// FF1C, usage 0092) with 64-byte input and output reports. Report id 4 with command 26
// (GetBatterLevel) asks for the battery; the reply is report id 4, command 26 echoed in byte 3, the
// level in byte 8 and a charging flag in byte 9. Verified on a VXE V87 2.4G dongle.
internal abstract class WeishengProtocol(string brand, int vendorId)
    : HidProtocol(
        brand,
        vendorId: vendorId,
        reportLength: 64,
        HidReportKind.InputOutput,
        usagePage: 0xFF1C,
        usage: 0x0092
    )
{
    // Report id 4, then [0, 0, command 26, length 6, 0, 0, 0]; the transport pads to the
    // interface's output report length. The 0,0 sequence and the 6 that follow the command are
    // what VGN VHUB sends for its VGN/VXE models (the "VGN variant" of the request).
    private static readonly byte[] BatteryRequest = [0x04, 0x00, 0x00, 0x1A, 0x06, 0x00, 0x00, 0x00];

    private const byte BatteryReportId = 0x04;
    private const byte BatteryCommand = 0x1A;
    private const int LevelIndex = 8;
    private const int ChargingIndex = 9;

    public override async Task<BatteryReading> ReadAsync(
        HidChannel channel,
        HidDeviceInfo device,
        CancellationToken cancellationToken
    ) =>
        ParseBattery(
            await channel.ExchangeAsync(BatteryRequest, IsBatteryReport, cancellationToken)
        );

    // The interface also carries the reply to every other keyboard command, so only a report id 4
    // with the battery command echoed counts. A short report is never a battery reply.
    internal static bool IsBatteryReport(byte[] report) => IsBatteryReply(report);

    internal static bool IsBatteryReply(ReadOnlySpan<byte> report) =>
        report.Length > ChargingIndex
        && report[0] == BatteryReportId
        && report[3] == BatteryCommand;

    internal static BatteryReading ParseBattery(ReadOnlySpan<byte> report)
    {
        if (!IsBatteryReply(report))
        {
            throw new InvalidOperationException("The report is not a battery reply.");
        }

        var level = report[LevelIndex];
        if (level > 100)
        {
            // An all-ones / uninitialised level is not a percentage; keep the last good value.
            throw new InvalidOperationException($"The keyboard reported level {level}: not a percentage.");
        }

        return BatteryReading.FromPercent(
            level,
            // The vendor app treats the byte as a truthy flag, not strictly 1.
            report[ChargingIndex] != 0 ? BatteryStatus.Charging : BatteryStatus.Discharging
        );
    }
}
