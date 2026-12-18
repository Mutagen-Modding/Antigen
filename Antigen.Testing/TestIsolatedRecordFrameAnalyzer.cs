using Antigen.SDK.Analyzers;
using Antigen.SDK.Topics;
using Mutagen.Bethesda.Plugins.Records.Internals;
using Mutagen.Bethesda.Skyrim;

namespace Antigen.Testing;

public class TestIsolatedRecordFrameAnalyzer : IIsolatedRecordFrameAnalyzer<INpcGetter>
{
    public static readonly TopicDefinition HasEdid = MutagenTopicBuilder.DevelopmentTopic(
            "Has EDID",
            Severity.Warning)
        .WithoutFormatting("Test frame analyzer found an EDID subrecord");

    public IEnumerable<TopicDefinition> Topics => [HasEdid];

    public void AnalyzeRecord(IsolatedRecordFrameAnalyzerParams<INpcGetter> param)
    {
        if (param.Frame.TryFindSubrecord(RecordTypes.EDID, out _))
        {
            param.AddTopic(HasEdid.Format());
        }
    }
}
