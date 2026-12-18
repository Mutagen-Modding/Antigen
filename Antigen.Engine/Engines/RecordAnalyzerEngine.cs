using Antigen.Config.Run;
using Antigen.Drivers;
using Antigen.SDK.Caches;
using Antigen.SDK.Drops;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Cache;
using Mutagen.Bethesda.Plugins.Order;
using Mutagen.Bethesda.Plugins.Records;
using Noggog.WorkEngine;

namespace Antigen.Engines;

public interface IRecordAnalyzerEngine
{
    /// <summary>
    /// Runs only the record analyzers against the given records
    /// </summary>
    /// <param name="records">Records to analyze</param>
    /// <param name="cancel">Cancellation token</param>
    Task Run(IEnumerable<IFormLinkIdentifier> records, CancellationToken cancel);
}

public class RecordAnalyzerEngine(
    ILoadOrderGetter<IModListingGetter<IModGetter>> loadOrder,
    ILinkCache linkCache,
    ICacheConstructor[] cacheConstructors,
    IBlacklistedModsProvider blacklistedModsProvider,
    IWorkDropoff workDropoff,
    IReportDropbox reportDropbox,
    IDriverProvider<ITargetRecordContextualDriver> contextualDrivers,
    IDriverProvider<IRecordIsolatedDriver> isolatedDrivers)
    : IRecordAnalyzerEngine
{
    public IDriverProvider<ITargetRecordContextualDriver> ContextualModDrivers { get; } = contextualDrivers;
    public IDriverProvider<IRecordIsolatedDriver> IsolatedDrivers { get; } = isolatedDrivers;

    public async Task Run(IEnumerable<IFormLinkIdentifier> records, CancellationToken cancel)
    {
        if (cancel.IsCancellationRequested) return;
        var targetRecords = records.ToArray();
        if (targetRecords.Length == 0) return;
        var cacheCache = new ProvideCaches(linkCache, cacheConstructors);

        List<Task> toDo = [];

        var applicableIsolatedDrivers = IsolatedDrivers.Drivers
            .Where(d => d.Applicable)
            .ToArray();
        if (applicableIsolatedDrivers.Length > 0)
        {
            var targets = ResolveWinningTargets(targetRecords, cancel).ToArray();
            if (targets.Length > 0)
            {
                var driverParams = new RecordIsolatedDriverParams(
                    reportDropbox,
                    cancel,
                    new ReportContextParameters(linkCache),
                    targets);

                toDo.Add(Task.WhenAll(applicableIsolatedDrivers.Select(driver =>
                {
                    return workDropoff.EnqueueAndWait(() =>
                    {
                        return driver.Drive(driverParams);
                    }, cancel);
                })));
            }
        }

        var contextualParam = new TargetRecordContextualDriverParams(
            linkCache,
            loadOrder,
            reportDropbox,
            cacheCache,
            cancel,
            targetRecords);

        toDo.Add(Task.WhenAll(ContextualModDrivers.Drivers.Select(driver =>
        {
            return workDropoff.EnqueueAndWait(() =>
            {
                return driver.Drive(contextualParam);
            }, cancel);
        })));

        if (cancel.IsCancellationRequested) return;
        await Task.WhenAll(toDo);
    }

    private IEnumerable<RecordIsolatedTarget> ResolveWinningTargets(
        IReadOnlyList<IFormLinkIdentifier> records,
        CancellationToken cancel)
    {
        foreach (var identifier in records)
        {
            if (cancel.IsCancellationRequested) yield break;
            if (!linkCache.TryResolveSimpleContext(identifier, out var context)) continue;
            if (context.Record is not {} rec) continue;
            if (rec.IsDeleted) continue;
            if (blacklistedModsProvider.IsBlacklisted(context.ModKey)) continue;

            yield return new RecordIsolatedTarget(rec, context.ModKey);
        }
    }
}
