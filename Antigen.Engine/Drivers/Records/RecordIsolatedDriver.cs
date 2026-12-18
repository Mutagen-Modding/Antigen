using Antigen.SDK.Analyzers;
using Antigen.SDK.Drops;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using Noggog.WorkEngine;

namespace Antigen.Drivers.Records;

/// <summary>
/// Runs isolated record analyzers on the given record targets. <br />
/// The records need not exist in any load order.
/// </summary>
public class RecordIsolatedDriver<TMajor>(
    IAnalyzerProvider<IIsolatedRecordAnalyzer<TMajor>> isolatedRecordAnalyzerProvider,
    IWorkDropoff dropoff) : IRecordIsolatedDriver
    where TMajor : class, IMajorRecordGetter
{
    private readonly IIsolatedRecordAnalyzer<TMajor>[] _isolatedRecordAnalyzers = isolatedRecordAnalyzerProvider.GetAnalyzers().ToArray();

    public bool Applicable => _isolatedRecordAnalyzers.Length > 0;

    public IEnumerable<IAnalyzer> Analyzers => _isolatedRecordAnalyzers;

    public async Task Drive(RecordIsolatedDriverParams driverParams)
    {
        if (driverParams.CancellationToken.IsCancellationRequested) return;
        if (_isolatedRecordAnalyzers.Length == 0) return;

        var tasks = driverParams.Targets
            .Where(x => x.Record is TMajor)
            .SelectMany(x => AnalyzeRecord(
                driverParams.CancellationToken,
                (TMajor)x.Record,
                x.SourceMod,
                driverParams.ReportContext,
                driverParams.ReportDropbox));
        await Task.WhenAll(tasks);
    }

    private IEnumerable<Task> AnalyzeRecord(
        CancellationToken cancel,
        TMajor rec,
        ModKey sourceMod,
        ReportContextParameters reportContext,
        IReportDropbox reportDropbox)
    {
        var isolatedParam = new IsolatedRecordAnalyzerParams<TMajor>(
            sourceMod,
            rec,
            reportContext,
            reportDropbox);
        return _isolatedRecordAnalyzers.Select(analyzer =>
        {
            return dropoff.EnqueueAndWait(() =>
            {
                analyzer.AnalyzeRecord(isolatedParam with
                {
                    AnalyzerType = analyzer.GetType()
                });
            }, cancel);
        });
    }
}
