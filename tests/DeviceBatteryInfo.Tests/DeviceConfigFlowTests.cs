using DeviceBatteryInfo.ConfigFlow;
using DeviceBatteryInfo.Core;
using MacroDeck.Sdk.ConfigFlow;
using NUnit.Framework;

namespace DeviceBatteryInfo.Tests;

[TestFixture]
public sealed class DeviceConfigFlowTests
{
    private sealed class FakeContext(string? entryTitle = null) : IConfigFlowEntryContext
    {
        public IOAuthSession OAuth => throw new NotSupportedException();

        public string? EntryTitle => entryTitle;
    }

    private static DeviceConfigFlow Flow(IReadOnlyList<BatterySlot>? current = null) =>
        new(TestModels.Catalog(), current ?? [], Serilog.Core.Logger.None);

    private static async Task<ConfigFlowResult> RunAsync(
        DeviceConfigFlow flow,
        Dictionary<string, object?> basics,
        Dictionary<string, object?>? other = null,
        FakeContext? context = null
    )
    {
        context ??= new FakeContext();
        await flow.StartAsync(context, CancellationToken.None);

        var result = await flow.SubmitAsync("basics", basics, context, CancellationToken.None);
        if (result.Kind == ConfigFlowResultKind.Step && result.NextStep!.StepId == "other")
        {
            result = await flow.SubmitAsync("other", other ?? [], context, CancellationToken.None);
        }

        return result;
    }

    [Test]
    public async Task Start_returns_the_basics_step_with_only_the_display_name()
    {
        var result = await Flow().StartAsync(new FakeContext(), CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Kind, Is.EqualTo(ConfigFlowResultKind.Step));
            Assert.That(result.NextStep!.StepId, Is.EqualTo("basics"));
            Assert.That(result.NextStep!.Fields.Select(f => f.Name), Is.EqualTo(new[] { "name" }));
        }
    }

    [Test]
    public async Task An_empty_name_is_rejected()
    {
        var flow = Flow();
        await flow.StartAsync(new FakeContext(), CancellationToken.None);

        var result = await flow.SubmitAsync(
            "basics",
            new Dictionary<string, object?> { ["name"] = "" },
            new FakeContext(),
            CancellationToken.None
        );

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Kind, Is.EqualTo(ConfigFlowResultKind.Error));
            Assert.That(result.FieldErrors, Does.ContainKey("name"));
        }
    }

    [Test]
    public async Task Basics_advances_to_the_brand_and_model_step()
    {
        var flow = Flow();
        await flow.StartAsync(new FakeContext(), CancellationToken.None);

        var result = await flow.SubmitAsync(
            "basics",
            new Dictionary<string, object?> { ["name"] = "My keyboard" },
            new FakeContext(),
            CancellationToken.None
        );

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Kind, Is.EqualTo(ConfigFlowResultKind.Step));
            Assert.That(result.NextStep!.StepId, Is.EqualTo("other"));
            var brand = result.NextStep!.Fields.First(f => f.Name == "catalogBrand");
            Assert.That(
                brand.Options!.Select(o => o.Value),
                Is.EquivalentTo(new[] { "vgn", "vxe" })
            );
            var vxeModels = result.NextStep!.Fields.First(f => f.Name == "catalogDevice:vxe");
            Assert.That(
                vxeModels.Options!.Select(o => o.Value),
                Is.EquivalentTo(new[] { "vxe-v87", "vxe-v87-rgb", "vxe-vxe75", "vxe-vxe75-v2" })
            );
            var vgnModels = result.NextStep!.Fields.First(f => f.Name == "catalogDevice:vgn");
            Assert.That(
                vgnModels.Options!.Select(o => o.Value),
                Is.EquivalentTo(new[] { "vgn-s99", "vgn-v98pro", "vgn-v98pro-v2", "vgn-n75-pro", "vgn-s87" })
            );
        }
    }

    [Test]
    public async Task The_other_step_completes_for_a_catalog_model()
    {
        var result = await RunAsync(
            Flow(),
            new Dictionary<string, object?> { ["name"] = "My V87" },
            new Dictionary<string, object?>
            {
                ["catalogBrand"] = "vxe",
                ["catalogDevice:vxe"] = "vxe-v87",
            }
        );

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Kind, Is.EqualTo(ConfigFlowResultKind.Complete));
            Assert.That(result.EntryTitle, Is.EqualTo("My V87"));
            Assert.That(result.Values!["type"].Value, Is.EqualTo("catalog"));
            Assert.That(result.Values!["catalogDevice"].Value, Is.EqualTo("vxe-v87"));
            Assert.That(result.Values!["name"].Value, Is.EqualTo("My V87"));
        }
    }

    [Test]
    public async Task The_other_step_rejects_a_model_that_is_not_the_selected_brand()
    {
        var result = await RunAsync(
            Flow(),
            new Dictionary<string, object?> { ["name"] = "My keyboard" },
            new Dictionary<string, object?>
            {
                ["catalogBrand"] = "vgn",
                ["catalogDevice:vgn"] = "vxe-v87",
            }
        );

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Kind, Is.EqualTo(ConfigFlowResultKind.Error));
            Assert.That(result.NextStep!.StepId, Is.EqualTo("other"));
            Assert.That(result.FieldErrors, Does.ContainKey("catalogDevice"));
        }
    }

    [Test]
    public async Task Editing_pre_fills_both_steps_from_the_named_device()
    {
        var flow = Flow(
            [
                new BatterySlot(
                    "vxe-v87",
                    "VXE V87",
                    BatterySourceKind.Keyboard,
                    DeviceType.Catalog,
                    CatalogDeviceId: "vxe-v87"
                ),
            ]
        );
        var context = new FakeContext("VXE V87");

        var basics = await flow.StartAsync(context, CancellationToken.None);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(
                basics.NextStep!.Fields.First(f => f.Name == "name").DefaultValue,
                Is.EqualTo("VXE V87")
            );
        }

        var other = await flow.SubmitAsync(
            "basics",
            new Dictionary<string, object?>(),
            context,
            CancellationToken.None
        );
        using (Assert.EnterMultipleScope())
        {
            Assert.That(other.NextStep!.StepId, Is.EqualTo("other"));
            Assert.That(
                other.NextStep!.Fields.First(f => f.Name == "catalogBrand").DefaultValue,
                Is.EqualTo("vxe")
            );
            Assert.That(
                other.NextStep!.Fields.First(f => f.Name == "catalogDevice:vxe").DefaultValue,
                Is.EqualTo("vxe-v87")
            );
        }
    }
}
