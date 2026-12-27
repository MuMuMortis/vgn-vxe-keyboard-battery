using DeviceBatteryInfo.Core;
using DeviceBatteryInfo.HostBatteries;
using DeviceBatteryInfo.Sources;
using MacroDeck.Plugin.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace DeviceBatteryInfo.Tests;

internal static class WidgetTestHarness
{
    private static PluginTestHarness CreateHarness() =>
        PluginTestHarness.Create(builder =>
        {
            builder
                .UseLocalization(Strings.LocalizationCatalog)
                .RegisterIntegration<BatteryIntegration>();

            builder.Services.AddOptions<BatteryPluginOptions>();
            builder.Services.AddSingleton<BatteryRegistry>();
            builder.Services.AddSingleton<BatteryTrendTracker>();
            builder.Services.AddSingleton<ChargingInference>();
            builder.Services.AddSingleton<DeviceCatalog>();
            builder.Services.AddSingleton<HostBatteryPublisher>();
            builder.Services.AddBatterySources();
            builder.Services.AddSingleton<BatteryPollingService>();
        });

    internal static async Task<PluginTestHarness> InitializedWithWidgetsAsync()
    {
        var harness = CreateHarness();
        await harness.InitializeIntegrationsAsync();
        harness
            .Services.GetRequiredService<DeviceCatalog>()
            .Set(
                [
                    new BatterySlot(
                        "mouse",
                        "Mouse",
                        BatterySourceKind.Mouse,
                        DeviceType.Catalog,
                        EntryId: Guid.Parse("5d3c8f2a-1b7e-4c90-a6d4-93e0f1b2c7a8")
                    ),
                    new BatterySlot(
                        "keyboard",
                        "Keyboard",
                        BatterySourceKind.Keyboard,
                        DeviceType.Catalog,
                        EntryId: Guid.Parse("ad8f8d0b-16c6-4f4a-8c09-2b2f2c6f4d11")
                    ),
                ]
            );
        return harness;
    }

    internal static BatteryIntegration Integration(PluginTestHarness harness) =>
        harness.Services.GetRequiredService<BatteryIntegration>();
}
