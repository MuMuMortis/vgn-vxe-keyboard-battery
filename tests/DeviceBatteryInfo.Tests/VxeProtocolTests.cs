using DeviceBatteryInfo.Core;
using DeviceBatteryInfo.Sources.Vxe;
using NUnit.Framework;

namespace DeviceBatteryInfo.Tests;

[TestFixture]
public sealed class VxeProtocolTests
{
    // A real reply captured from the VXE V87 2.4G dongle: report id 4, command 26 (0x1A) echoed in
    // byte 3, level 63 in byte 8, charging flag 0 in byte 9.
    private static readonly byte[] CapturedReply =
        [0x04, 0x00, 0x00, 0x1A, 0x06, 0x00, 0x00, 0x00, 0x3F, 0x00];

    [Test]
    public void Reads_level_and_discharging_from_a_captured_reply()
    {
        var reading = VxeProtocol.ParseBattery(CapturedReply);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(reading.Percent, Is.EqualTo(63));
            Assert.That(reading.Status, Is.EqualTo(BatteryStatus.Discharging));
        }
    }

    [Test]
    public void Charging_flag_maps_to_charging()
    {
        var reply = CapturedReply.ToArray();
        reply[9] = 1;

        Assert.That(VxeProtocol.ParseBattery(reply).Status, Is.EqualTo(BatteryStatus.Charging));
    }

    [Test]
    public void A_nonzero_charging_flag_is_charging()
    {
        var reply = CapturedReply.ToArray();
        reply[9] = 2;

        Assert.That(VxeProtocol.ParseBattery(reply).Status, Is.EqualTo(BatteryStatus.Charging));
    }

    [Test]
    public void Other_reports_are_not_battery_replies()
    {
        Assert.That(VxeProtocol.IsBatteryReport([0x04, 0x00, 0x00, 0x05, 0x06]), Is.False);
        Assert.That(VxeProtocol.IsBatteryReport(CapturedReply), Is.True);
    }

    [Test]
    public void A_short_report_is_not_a_battery_reply()
    {
        Assert.That(VxeProtocol.IsBatteryReport([0x04, 0x00, 0x00, 0x1A]), Is.False);
        Assert.Throws<InvalidOperationException>(() => VxeProtocol.ParseBattery([0x04, 0x00]));
    }

    [Test]
    public void An_out_of_range_level_is_no_reading()
    {
        var reply = CapturedReply.ToArray();
        reply[8] = 0x7F;

        Assert.Throws<InvalidOperationException>(() => VxeProtocol.ParseBattery(reply));
    }

    [Test]
    public void The_protocol_lists_the_vgn_and_vxe_models_that_share_it()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(
                new VxeProtocol().Devices.Select(d => d.Name),
                Is.EquivalentTo(["V87", "V87 RGB", "VXE75", "VXE75 V2"])
            );
            Assert.That(
                new VgnProtocol().Devices.Select(d => d.Name),
                Is.EquivalentTo(["S99", "V98pro", "V98pro V2", "N75 PRO"])
            );
            Assert.That(
                new VgnS87Protocol().Devices.Select(d => d.Name),
                Is.EquivalentTo(["S87"])
            );
            var vxe = new VxeProtocol().Devices.Single(d => d.Name == "V87 RGB");
            Assert.That(vxe.ProductIds, Is.EquivalentTo([0x5055]));
            Assert.That(
                new VxeProtocol().Devices.Single(d => d.Name == "VXE75").ProductIds,
                Is.EquivalentTo([0x5088, 0x5055])
            );
            Assert.That(
                new VxeProtocol().Devices.Single(d => d.Name == "VXE75 V2").ProductIds,
                Is.EquivalentTo([0x5088, 0x5055])
            );
            Assert.That(
                new VgnProtocol().Devices.SelectMany(d => d.ProductIds).Distinct(),
                Is.EquivalentTo([0x5088, 0x5055])
            );
            Assert.That(
                new VgnS87Protocol().Devices.Single().ProductIds,
                Is.EquivalentTo([0x1029, 0x1028])
            );
        }
    }

    [Test]
    public void The_v87_keeps_its_dongle_id_and_gains_the_cable_id()
    {
        var device = new VxeProtocol().Devices.Single(d => d.Name == "V87");

        Assert.That(device.ProductIds, Is.EquivalentTo([0x5088, 0x5055]));
    }
}
