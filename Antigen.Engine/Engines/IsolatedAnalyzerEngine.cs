using System.IO.Abstractions;
using Antigen.Config.Run;
using Antigen.Drivers;
using Antigen.SDK.Drops;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Environments.DI;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Binary.Parameters;
using Mutagen.Bethesda.Plugins.Cache;
using Mutagen.Bethesda.Plugins.Cache.Internals.Implementations;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Plugins.Records.DI;
using Noggog.WorkEngine;

namespace Antigen.Engines;

public interface IIsolatedAnalyzerEngine : IEngine
{
    /// <summary>
    /// Runs only isolated record analyzers on the given record objects.
    /// The records need not exist in any load order.
    /// </summary>
    Task RunRecords(IEnumerable<IMajorRecordGetter> records, CancellationToken cancel);

    /// <summary>
    /// Runs only isolated analyzers on every record of the given mod object.
    /// Frame analyzers do not run, as in-memory mods have no raw record frames.
    /// </summary>
    Task RunMod(IModGetter mod, CancellationToken cancel);

    /// <summary>
    /// Runs only isolated analyzers, including frame analyzers, on a mod file on disk.
    /// </summary>
    Task RunModFile(ModPath modPath, CancellationToken cancel);
}

public class IsolatedAnalyzerEngine(
    IFileSystem fileSystem,
    IModImporter modImporter,
    IGameReleaseContext gameReleaseContext,
    IBlacklistedModsProvider blacklistedModsProvider,
    IWorkDropoff workDropoff,
    IReportDropbox reportDropbox,
    IDriverProvider<IRecordIsolatedDriver> recordIsolatedDrivers,
    IDriverProvider<IIsolatedDriver> isolatedDrivers)
    : IIsolatedAnalyzerEngine
{
    // An unresolvable cache, used when analyzing records that are not part of any load order
    private readonly ILinkCache _emptyLinkCache = new ImmutableLoadOrderLinkCache(
        [],
        gameReleaseContext.Release.ToCategory(),
        null);
    public IDriverProvider<IRecordIsolatedDriver> RecordIsolatedDrivers { get; } = recordIsolatedDrivers;
    public IDriverProvider<IIsolatedDriver> IsolatedDrivers { get; } = isolatedDrivers;

    public IEnumerable<IDriver> Drivers => RecordIsolatedDrivers.Drivers
        .Concat<IDriver>(IsolatedDrivers.Drivers);

    public async Task RunRecords(IEnumerable<IMajorRecordGetter> records, CancellationToken cancel)
    {
        if (cancel.IsCancellationRequested) return;
        var targets = records
            .Where(rec => !blacklistedModsProvider.IsBlacklisted(rec.FormKey.ModKey))
            .Select(rec => new RecordIsolatedTarget(rec, rec.FormKey.ModKey))
            .ToArray();
        if (targets.Length == 0) return;

        var driverParams = new RecordIsolatedDriverParams(
            reportDropbox,
            cancel,
            new ReportContextParameters(_emptyLinkCache),
            targets);

        await Task.WhenAll(RecordIsolatedDrivers.Drivers.Select(driver =>
        {
            return workDropoff.EnqueueAndWait(() =>
            {
                return driver.Drive(driverParams);
            }, cancel);
        }));
    }

    public async Task RunMod(IModGetter mod, CancellationToken cancel)
    {
        if (cancel.IsCancellationRequested) return;
        if (blacklistedModsProvider.IsBlacklisted(mod.ModKey)) return;

        var driverParams = new IsolatedDriverParams(
            mod.ToUntypedImmutableLinkCache(),
            reportDropbox,
            mod,
            fileParams: null,
            cancel);

        await Task.WhenAll(IsolatedDrivers.Drivers.Select(driver =>
        {
            return workDropoff.EnqueueAndWait(() =>
            {
                return driver.Drive(driverParams);
            }, cancel);
        }));
    }

    public async Task RunModFile(ModPath modPath, CancellationToken cancel)
    {
        if (cancel.IsCancellationRequested) return;
        if (blacklistedModsProvider.IsBlacklisted(modPath.ModKey)) return;

        var mod = modImporter.Import(modPath, new BinaryReadParameters()
        {
            FileSystem = fileSystem
        });

        var driverParams = new IsolatedDriverParams(
            mod.ToUntypedImmutableLinkCache(),
            reportDropbox,
            mod,
            new IsolatedDriverFileParams(
                fileSystem,
                modPath),
            cancel);

        if (cancel.IsCancellationRequested) return;
        await Task.WhenAll(IsolatedDrivers.Drivers.Select(driver =>
        {
            return workDropoff.EnqueueAndWait(() =>
            {
                return driver.Drive(driverParams);
            }, cancel);
        }));
    }
}
