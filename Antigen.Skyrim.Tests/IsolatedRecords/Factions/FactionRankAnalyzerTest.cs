using Antigen.Skyrim.Record.Faction;
using Antigen.Testing.Frameworks;
using Mutagen.Bethesda.Skyrim;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Strings;
using Mutagen.Bethesda.Testing.AutoData;
using Xunit;

namespace Antigen.Skyrim.Tests.IsolatedRecords.Factions;

public sealed class FactionRankAnalyzerTest
{
    [Theory, MutagenModAutoData]
    public void DetectsRanksWithoutTitle(
        IsolatedRecordTestFixture<FactionRankAnalyzer, Faction, IFactionGetter> fixture)
    {
        fixture.Run(
            prepForError: rec =>
            {
                rec.Ranks.Add(new Rank
                {
                    Title = null
                });
                rec.Ranks.Add(new Rank
                {
                    Title = new GenderedItem<TranslatedString?>(
                        new TranslatedString(Language.English,
                            new KeyValuePair<Language, string>(Language.English, "   ")),
                        new TranslatedString(Language.English,
                            new KeyValuePair<Language, string>(Language.English, "Valid Title")))
                });
            },
            prepForFix: rec =>
            {
                rec.Ranks[0].Title = new GenderedItem<TranslatedString?>(
                    new TranslatedString(Language.English,
                        new KeyValuePair<Language, string>(Language.English, "Valid Title")),
                    new TranslatedString(Language.English,
                        new KeyValuePair<Language, string>(Language.English, "Valid Title")));
                rec.Ranks[1].Title = new GenderedItem<TranslatedString?>(
                    new TranslatedString(Language.English,
                        new KeyValuePair<Language, string>(Language.English, "Valid Title")),
                    new TranslatedString(Language.English,
                        new KeyValuePair<Language, string>(Language.English, "Valid Title")));
            },
            FactionRankAnalyzer.NoRankName,
            FactionRankAnalyzer.NoRankName);
    }

    [Theory, MutagenModAutoData]
    public void FullyTitledRanksProduceNoErrors(
        IsolatedRecordTestFixture<FactionRankAnalyzer, Faction, IFactionGetter> fixture)
    {
        fixture.RunShouldBeNoError(rec =>
        {
            rec.Ranks.Add(new Rank
            {
                Title = new GenderedItem<TranslatedString?>(
                    new TranslatedString(Language.English,
                        new KeyValuePair<Language, string>(Language.English, "Title")),
                    new TranslatedString(Language.English,
                        new KeyValuePair<Language, string>(Language.English, "Title")))
            });
        });
    }
}
