using Antigen.SDK.Analyzers;
using Antigen.SDK.Topics;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;

namespace Antigen.Skyrim.Record.Faction;

public class FactionNotBuySellAnalyzer : IIsolatedRecordAnalyzer<IFactionGetter>
{
    // Vanilla VendorItems lists which require NotSellBuy to be true
    private static readonly HashSet<FormKey> VendorBuySellListsWithNotSellBuyTrue =
    [
        FormKeys.SkyrimSE.Skyrim.FormList.VendorItemsMisc.FormKey,
        FormKeys.SkyrimSE.Skyrim.FormList.VendorItemsMiscLucan.FormKey,
        FormKeys.SkyrimSE.Dragonborn.FormList.DLC2DremoraVendorExclusion.FormKey
    ];

    // Vanilla VendorItems lists which require NotSellBuy to be false
    private static readonly HashSet<FormKey> VendorBuySellListsWithNotSellBuyFalse =
    [
        FormKeys.SkyrimSE.Skyrim.FormList.VendorItemsApothecary.FormKey,
        FormKeys.SkyrimSE.Skyrim.FormList.VendorItemsBlacksmith.FormKey,
        FormKeys.SkyrimSE.Skyrim.FormList.VendorItemsFletcher.FormKey,
        FormKeys.SkyrimSE.Skyrim.FormList.VendorItemsHunter.FormKey,
        FormKeys.SkyrimSE.Skyrim.FormList.VendorItemsInnkeeper.FormKey,
        FormKeys.SkyrimSE.Skyrim.FormList.VendorItemsJeweler.FormKey,
        FormKeys.SkyrimSE.Skyrim.FormList.VendorItemsLumberjack.FormKey,
        FormKeys.SkyrimSE.Skyrim.FormList.VendorItemsSpells.FormKey,
        FormKeys.SkyrimSE.Skyrim.FormList.VendorItemsTailor.FormKey,
    ];

    public static readonly TopicDefinition<bool> FactionNotBuySellList = MutagenTopicBuilder.FromDiscussion(
            549,
            "NotBuySell set to wrong value",
            Severity.Error)
        .WithFormatting<bool>("When using this VendorBuySellList the Property NotBuySell needs to be set to {0}");

    public IEnumerable<TopicDefinition> Topics { get; } = [FactionNotBuySellList];
    public void AnalyzeRecord(IsolatedRecordAnalyzerParams<IFactionGetter> param)
    {
        var faction = param.Record;

        if (!faction.IsVendor()) return;

        if (faction.VendorValues is null) return;

        if (faction.VendorBuySellList.FormKey == FormKey.Null) return;

        if (faction.VendorValues.NotSellBuy)
        {
            if (VendorBuySellListsWithNotSellBuyFalse.Contains(faction.VendorBuySellList.FormKey))
            {
                param.AddTopic(FactionNotBuySellList.Format(false));
            }
        }
        else
        {
            if (VendorBuySellListsWithNotSellBuyTrue.Contains(faction.VendorBuySellList.FormKey))
            {
                param.AddTopic(FactionNotBuySellList.Format(true));
            }
        }
    }

    public IEnumerable<Func<IFactionGetter, object?>> FieldsOfInterest()
    {
        yield return x => x.VendorBuySellList;
    }
}
