using DeviceBatteryInfo.ConfigFlow;
using DeviceBatteryInfo.Core;
using MacroDeck.Sdk.ConfigFlow;
using NUnit.Framework;

namespace DeviceBatteryInfo.Tests;

[TestFixture]
public sealed class DeviceEntryReaderTests
{
    private sealed class FakeConfig(
        params (Guid Id, string Title, Dictionary<string, string?> Data)[] entries
    ) : IIntegrationConfig
    {
        public Task<IReadOnlyList<ConfigEntrySnapshot>> GetEntriesAsync(
            CancellationToken cancellationToken = default
        ) =>
            Task.FromResult<IReadOnlyList<ConfigEntrySnapshot>>(
                entries.Select(e => new ConfigEntrySnapshot(e.Id, e.Title)).ToArray()
            );

        public Task<string?> GetStringAsync(
            Guid entryId,
            string key,
            CancellationToken cancellationToken = default
        ) => Task.FromResult(entries.First(e => e.Id == entryId).Data.GetValueOrDefault(key));

        public Task<string?> GetSecretAsync(
            Guid entryId,
            string key,
            CancellationToken cancellationToken = default
        ) => GetStringAsync(entryId, key, cancellationToken);

        public Task SetStringAsync(
            Guid entryId,
            string key,
            string? value,
            CancellationToken cancellationToken = default
        ) => throw new NotSupportedException();

        public Task SetSecretAsync(
            Guid entryId,
            string key,
            string value,
            CancellationToken cancellationToken = default
        ) => throw new NotSupportedException();
    }

    private static readonly Guid First = Guid.Parse("00000000-0000-0000-0000-000000000001");
    private static readonly Guid Second = Guid.Parse("00000000-0000-0000-0000-000000000002");

    [Test]
    public async Task No_entries_yields_an_empty_list()
    {
        var slots = await DeviceEntryReader.ReadAsync(
            new FakeConfig(),
            TestModels.Catalog(),
            CancellationToken.None
        );

        Assert.That(slots, Is.Empty);
    }

    [Test]
    public async Task A_catalog_entry_resolves_its_model_from_the_catalog_id()
    {
        var config = new FakeConfig(
            (
                First,
                "Keyboard",
                new()
                {
                    ["type"] = "catalog",
                    ["name"] = "My V87",
                    ["catalogDevice"] = "vxe-v87",
                }
            )
        );

        var slot = (
            await DeviceEntryReader.ReadAsync(
                config,
                TestModels.Catalog(),
                CancellationToken.None
            )
        ).Single();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(slot.Id, Is.EqualTo("my-v87"));
            Assert.That(slot.DisplayName, Is.EqualTo("My V87"));
            Assert.That(slot.Type, Is.EqualTo(DeviceType.Catalog));
            Assert.That(slot.CatalogDeviceId, Is.EqualTo("vxe-v87"));
            Assert.That(slot.Kind, Is.EqualTo(BatterySourceKind.Keyboard));
            Assert.That(slot.EntryId, Is.EqualTo(First));
        }
    }

    [Test]
    public async Task An_entry_that_stored_the_model_as_its_type_still_resolves()
    {
        var config = new FakeConfig(
            (
                First,
                "Keyboard",
                new() { ["type"] = "vgn-s99", ["name"] = "Keyboard" }
            )
        );

        var slot = (
            await DeviceEntryReader.ReadAsync(
                config,
                TestModels.Catalog(),
                CancellationToken.None
            )
        ).Single();

        Assert.That(slot.CatalogDeviceId, Is.EqualTo("vgn-s99"));
    }

    [Test]
    public async Task An_entry_for_an_unknown_model_is_ignored()
    {
        var config = new FakeConfig(
            (
                First,
                "Mouse",
                new()
                {
                    ["type"] = "razer-deathadder-v3-pro",
                    ["name"] = "Mouse",
                    ["catalogDevice"] = "razer-deathadder-v3-pro",
                }
            )
        );

        Assert.That(
            await DeviceEntryReader.ReadAsync(
                config,
                TestModels.Catalog(),
                CancellationToken.None
            ),
            Is.Empty
        );
    }

    [Test]
    public async Task Duplicate_names_get_distinct_ids()
    {
        var config = new FakeConfig(
            (
                First,
                "Keyboard",
                new()
                {
                    ["type"] = "catalog",
                    ["name"] = "VXE V87",
                    ["catalogDevice"] = "vxe-v87",
                }
            ),
            (
                Second,
                "Keyboard",
                new()
                {
                    ["type"] = "catalog",
                    ["name"] = "VXE V87",
                    ["catalogDevice"] = "vxe-v87",
                }
            )
        );

        var slots = (
            await DeviceEntryReader.ReadAsync(
                config,
                TestModels.Catalog(),
                CancellationToken.None
            )
        ).ToArray();

        Assert.That(slots.Select(s => s.Id), Is.EqualTo(["vxe-v87", "vxe-v87-2"]));
    }

    [Test]
    public async Task A_missing_name_falls_back_to_the_entry_title()
    {
        var config = new FakeConfig(
            (
                First,
                "Keyboard",
                new() { ["type"] = "catalog", ["catalogDevice"] = "vxe-v87" }
            )
        );

        var slot = (
            await DeviceEntryReader.ReadAsync(
                config,
                TestModels.Catalog(),
                CancellationToken.None
            )
        ).Single();

        Assert.That(slot.DisplayName, Is.EqualTo("Keyboard"));
    }
}
