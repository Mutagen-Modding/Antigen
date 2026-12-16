using Antigen.Skyrim.Record.Faction;
using Antigen.Testing.Frameworks;
using Mutagen.Bethesda.Skyrim;
using Mutagen.Bethesda.Testing.AutoData;
using Xunit;

namespace Antigen.Skyrim.Tests.IsolatedRecords.Factions;

public sealed class FactionNotBuySellAnalyzerTest
{
    [Theory, MutagenModAutoData]
    public void DetectsFactionsWithVendorBuySellListButNotSellBuyFalse(
        IsolatedRecordTestFixture<FactionNotBuySellAnalyzer, Faction, IFactionGetter> fixture)
    {
        fixture.Run(
            prepForError: rec =>
            {
                rec.Flags |= Faction.FactionFlag.Vendor;
                rec.VendorBuySellList = FormKeys.SkyrimSE.Skyrim.FormList.VendorItemsMisc.AsNullable();
                rec.VendorValues = new VendorValues { NotSellBuy = false };
            },
            prepForFix: rec =>
            {
                rec.Flags |= Faction.FactionFlag.Vendor;
                rec.VendorBuySellList = FormKeys.SkyrimSE.Skyrim.FormList.VendorItemsMisc.AsNullable();
                rec.VendorValues = new VendorValues { NotSellBuy = true };
            },
            FactionNotBuySellAnalyzer.FactionNotBuySellList);
    }

    [Theory, MutagenModAutoData]
    public void DetectsFactionsWithVendorBuySellListButNotSellBuyTrue(
        IsolatedRecordTestFixture<FactionNotBuySellAnalyzer, Faction, IFactionGetter> fixture)
    {
        fixture.Run(
            prepForError: rec =>
            {
                rec.Flags |= Faction.FactionFlag.Vendor;
                rec.VendorBuySellList = FormKeys.SkyrimSE.Skyrim.FormList.VendorItemsBlacksmith.AsNullable();
                rec.VendorValues = new VendorValues { NotSellBuy = true };
            },
            prepForFix: rec =>
            {
                rec.Flags |= Faction.FactionFlag.Vendor;
                rec.VendorBuySellList = FormKeys.SkyrimSE.Skyrim.FormList.VendorItemsBlacksmith.AsNullable();
                rec.VendorValues = new VendorValues { NotSellBuy = false };
            },
            FactionNotBuySellAnalyzer.FactionNotBuySellList);
    }

}
