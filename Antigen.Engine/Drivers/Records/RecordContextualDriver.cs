using Antigen.Config.Run;
using Antigen.SDK.Analyzers;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using Noggog.WorkEngine;

namespace Antigen.Drivers.Records;

public class TargetRecordContextualDriver<TMajor>(
    IAnalyzerProvider<IContextualRecordAnalyzer<TMajor>> contextualRecordAnalyzerProvider,
    IBlacklistedModsProvider blacklistedModsProvider,
    IWorkDropoff dropoff)
    : ITargetRecordContextualDriver
    where TMajor : class, IMajorRecordGetter
{
    private readonly IContextualRecordAnalyzer<TMajor>[] _contextualRecordAnalyzers = [.. contextualRecordAnalyzerProvider.GetAnalyzers()];

    public bool Applicable => _contextualRecordAnalyzers.Length > 0;

    public IEnumerable<IAnalyzer> Analyzers => _contextualRecordAnalyzers;

    public async Task Drive(TargetRecordContextualDriverParams driverParams)
    {
        if (driverParams.CancellationToken.IsCancellationRequested) return;
        if (_contextualRecordAnalyzers.Length == 0) return;

        var tasks = driverParams.TargetRecords
            .Select(identifier => ResolveTarget(driverParams, identifier))
            .OfType<(TMajor Rec, ModKey SourceMod)>()
            .SelectMany(x => AnalyzeRecord(driverParams, x.Rec, x.SourceMod));
        await Task.WhenAll(tasks);
    }

    private (TMajor Rec, ModKey SourceMod)? ResolveTarget(
        TargetRecordContextualDriverParams driverParams,
        IFormLinkIdentifier identifier)
    {
        if (!driverParams.LinkCache.TryResolveSimpleContext(identifier, out var context)) return null;
        if (context.Record is not TMajor rec) return null;
        if (rec.IsDeleted) return null;
        if (blacklistedModsProvider.IsBlacklisted(context.ModKey)) return null;
        return (rec, context.ModKey);
    }

    private IEnumerable<Task> AnalyzeRecord(TargetRecordContextualDriverParams driverParams, TMajor rec, ModKey sourceMod)
    {
        var param = new ContextualRecordAnalyzerParams<TMajor>(
            driverParams.LinkCache,
            driverParams.LoadOrder,
            sourceMod,
            rec,
            driverParams.ReportDropbox,
            driverParams.ProvideCaches);
        return _contextualRecordAnalyzers.Select(analyzer =>
        {
            return dropoff.EnqueueAndWait(() =>
            {
                analyzer.AnalyzeRecord(param with
                {
                    AnalyzerType = analyzer.GetType()
                });
            }, driverParams.CancellationToken);
        });
    }
}
