using DeviceBatteryInfo.Core;
using MacroDeck.Localization;
using MacroDeck.Sdk.Actions;
using MacroDeck.Sdk.ConfigFlow;
using Serilog;

namespace DeviceBatteryInfo.ConfigFlow;

internal sealed class DeviceConfigFlow(
    DeviceModelCatalog models,
    IReadOnlyList<BatterySlot> currentDevices,
    ILogger logger
) : IConfigFlow
{
    private const string StepBasics = "basics";
    private const string StepOther = "other";

    private readonly Dictionary<string, string?> _draft = new(StringComparer.Ordinal);

    public Task<ConfigFlowResult> StartAsync(
        IConfigFlowContext context,
        CancellationToken cancellationToken
    )
    {
        var editing = FindEditing(context);
        if (editing is not null)
        {
            SeedDraftFrom(editing);
        }

        logger.Information(
            "Device config started (editing={Editing}).",
            editing?.DisplayName ?? "<new>"
        );
        return Task.FromResult(ConfigFlowResult.Step(BuildBasicsStep(editing)));
    }

    public Task<ConfigFlowResult> SubmitAsync(
        string stepId,
        IReadOnlyDictionary<string, object?> input,
        IConfigFlowContext context,
        CancellationToken cancellationToken
    )
    {
        Merge(input);

        var editing = FindEditing(context);
        var name =
            Draft(DeviceConfigKeys.Name)
            ?? (context as IConfigFlowEntryContext)?.EntryTitle
            ?? string.Empty;
        _draft[DeviceConfigKeys.Name] = name;

        switch (stepId)
        {
            case StepBasics:
            {
                if (name.Length == 0)
                {
                    return Task.FromResult(
                        ConfigFlowResult.Error(
                            BuildBasicsStep(editing),
                            Strings.ConfigFlow.Device.FixFields(),
                            new Dictionary<string, LocalizedText>
                            {
                                [DeviceConfigKeys.Name] = MacroDeckStrings.Validation.Required(
                                    Strings.ConfigFlow.Device.Name.Label()
                                ),
                            }
                        )
                    );
                }

                return Task.FromResult(ConfigFlowResult.Step(BuildOtherStep(editing)));
            }

            case StepOther:
            {
                var brand = Draft(DeviceConfigKeys.CatalogBrand);
                var entry = models.ById(
                    brand is null ? null : Draft(CatalogDeviceKey(brand))
                );

                if (entry is null || entry.BrandId != brand)
                {
                    return Task.FromResult(
                        ConfigFlowResult.Error(
                            BuildOtherStep(editing),
                            Strings.ConfigFlow.Device.FixFields(),
                            new Dictionary<string, LocalizedText>
                            {
                                [DeviceConfigKeys.CatalogDevice] =
                                    Strings.ConfigFlow.Device.Other.Model.Invalid(),
                            }
                        )
                    );
                }

                _draft[DeviceConfigKeys.CatalogDevice] = entry.Id;
                return Task.FromResult(Complete(name));
            }

            default:
                return Task.FromResult(
                    ConfigFlowResult.Error(
                        BuildBasicsStep(editing),
                        Strings.ConfigFlow.Device.UnknownStep()
                    )
                );
        }
    }

    private ConfigFlowResult Complete(string name)
    {
        var values = new Dictionary<string, ConfigFlowValue>(StringComparer.Ordinal)
        {
            [DeviceConfigKeys.Name] = ConfigFlowValue.Plain(name),
            [DeviceConfigKeys.Type] = ConfigFlowValue.Plain(DeviceConfigKeys.TypeCatalog),
            [DeviceConfigKeys.CatalogDevice] = ConfigFlowValue.Plain(
                Draft(DeviceConfigKeys.CatalogDevice)
            ),
        };

        logger.Information(
            "Device config complete: {Name} ({Model}).",
            name,
            Draft(DeviceConfigKeys.CatalogDevice)
        );
        return ConfigFlowResult.Complete(name, values);
    }

    private ConfigFlowStep BuildBasicsStep(BatterySlot? editing) =>
        new()
        {
            StepId = StepBasics,
            Title = editing is null
                ? Strings.ConfigFlow.Device.Title()
                : Strings.ConfigFlow.Device.EditTitle(editing.DisplayName),
            Description = Strings.ConfigFlow.Device.Description(),
            Fields =
            [
                ActionParameter.Text(
                    DeviceConfigKeys.Name,
                    label: Strings.ConfigFlow.Device.Name.Label(),
                    defaultValue: Draft(DeviceConfigKeys.Name) ?? editing?.DisplayName,
                    required: true
                ),
            ],
        };

    private ConfigFlowStep BuildOtherStep(BatterySlot? editing)
    {
        var editingEntry = editing is null ? null : models.For(editing);
        var brands = models.Brands;
        var selectedBrand =
            Draft(DeviceConfigKeys.CatalogBrand) ?? editingEntry?.BrandId ?? brands[0].Id;

        var fields = new List<ActionParameter>
        {
            ActionParameter.Choice(
                DeviceConfigKeys.CatalogBrand,
                brands
                    .Select(b => new ActionParameterOption { Value = b.Id, Label = b.Label })
                    .ToArray(),
                label: Strings.ConfigFlow.Device.Other.Brand.Label(),
                defaultValue: selectedBrand,
                required: true
            ),
        };

        foreach (var (brandId, _) in brands)
        {
            var brandModels = models.ModelsFor(brandId);
            var defaultModel =
                Draft(CatalogDeviceKey(brandId))
                ?? (editingEntry?.BrandId == brandId ? editingEntry.Id : null)
                ?? brandModels[0].Id;

            fields.Add(
                ActionParameter
                    .Choice(
                        CatalogDeviceKey(brandId),
                        brandModels
                            .Select(m => new ActionParameterOption
                            {
                                Value = m.Id,
                                Label = m.Name,
                            })
                            .ToArray(),
                        label: Strings.ConfigFlow.Device.Other.Model.Label(),
                        defaultValue: defaultModel,
                        required: true
                    )
                    .OnlyWhen(DeviceConfigKeys.CatalogBrand, brandId)
            );
        }

        return new ConfigFlowStep
        {
            StepId = StepOther,
            Title = Strings.ConfigFlow.Device.Other.Title(),
            Description = Strings.ConfigFlow.Device.Other.Description(),
            Fields = fields,
        };
    }

    private static string CatalogDeviceKey(string brandId) =>
        $"{DeviceConfigKeys.CatalogDevice}:{brandId}";

    private void SeedDraftFrom(BatterySlot slot)
    {
        _draft[DeviceConfigKeys.Name] = slot.DisplayName;
        if (models.For(slot) is { } catalogEntry)
        {
            _draft[DeviceConfigKeys.CatalogBrand] = catalogEntry.BrandId;
            _draft[CatalogDeviceKey(catalogEntry.BrandId)] = catalogEntry.Id;
        }
    }

    private BatterySlot? FindEditing(IConfigFlowContext context)
    {
        var title = (context as IConfigFlowEntryContext)?.EntryTitle;
        return string.IsNullOrEmpty(title)
            ? null
            : currentDevices.FirstOrDefault(d =>
                string.Equals(d.DisplayName, title, StringComparison.Ordinal)
            );
    }

    private void Merge(IReadOnlyDictionary<string, object?> input)
    {
        foreach (var (key, value) in input)
        {
            if (value is string s)
            {
                _draft[key] = s.Length == 0 ? null : s;
            }
            else if (value is null && _draft.ContainsKey(key))
            {
                _draft[key] = null;
            }
        }
    }

    private string? Draft(string key) =>
        _draft.GetValueOrDefault(key) is { Length: > 0 } s ? s : null;
}
