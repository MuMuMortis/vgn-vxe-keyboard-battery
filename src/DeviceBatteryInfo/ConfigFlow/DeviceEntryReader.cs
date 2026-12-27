using DeviceBatteryInfo.Core;
using MacroDeck.Sdk.ConfigFlow;

namespace DeviceBatteryInfo.ConfigFlow;

internal static class DeviceEntryReader
{
    private static readonly TimeSpan BetweenReads = TimeSpan.FromMilliseconds(40);

    public static async Task<IReadOnlyList<BatterySlot>> ReadAsync(
        IIntegrationConfig config,
        DeviceModelCatalog models,
        CancellationToken cancellationToken
    )
    {
        var entries = await HostCallRetry.RunAsync(
            () => config.GetEntriesAsync(cancellationToken),
            cancellationToken
        );
        if (entries.Count == 0)
        {
            return [];
        }

        var ordered = entries.OrderBy(e => e.Id).ToArray();
        var slots = new List<BatterySlot>(ordered.Length);
        var used = new HashSet<string>(StringComparer.Ordinal);

        foreach (var entry in ordered)
        {
            async Task<string?> Read(string key)
            {
                await Task.Delay(BetweenReads, cancellationToken).ConfigureAwait(false);
                return await HostCallRetry
                    .RunAsync(
                        () => config.GetStringAsync(entry.Id, key, cancellationToken),
                        cancellationToken
                    )
                    .ConfigureAwait(false);
            }

            var name = await Read(DeviceConfigKeys.Name) is { Length: > 0 } n ? n : entry.Title;
            var typeValue = await Read(DeviceConfigKeys.Type);
            var model = models.ById(await Read(DeviceConfigKeys.CatalogDevice) ?? typeValue);
            if (model is null)
            {
                // This fork only knows VGN/VXE keyboard models; an entry for anything else has no source.
                continue;
            }

            var id = BatterySlots.Reserve(BatterySlots.Slug(name), used);
            slots.Add(
                new BatterySlot(
                    id,
                    name,
                    model.Kind,
                    DeviceType.Catalog,
                    CatalogDeviceId: model.Id,
                    EntryId: entry.Id
                )
            );
        }

        return slots;
    }
}
