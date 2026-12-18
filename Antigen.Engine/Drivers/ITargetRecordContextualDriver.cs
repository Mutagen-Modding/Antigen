using Antigen.SDK.Caches;
using Antigen.SDK.Drops;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Cache;
using Mutagen.Bethesda.Plugins.Order;
using Mutagen.Bethesda.Plugins.Records;

namespace Antigen.Drivers;

public interface ITargetRecordContextualDriver : IDriver
{
    Task Drive(TargetRecordContextualDriverParams driverParams);
}

public readonly struct TargetRecordContextualDriverParams(
    ILinkCache linkCache,
    ILoadOrderGetter<IModListingGetter<IModGetter>> loadOrder,
    IReportDropbox reportDropbox,
    IProvideCaches provideCaches,
    CancellationToken cancellationToken,
    IReadOnlyList<IFormLinkIdentifier> targetRecords)
{
    public readonly ILinkCache LinkCache = linkCache;
    public readonly ILoadOrderGetter<IModListingGetter<IModGetter>> LoadOrder = loadOrder;
    public readonly IReportDropbox ReportDropbox = reportDropbox;
    public readonly CancellationToken CancellationToken = cancellationToken;
    public readonly IProvideCaches ProvideCaches = provideCaches;

    /// <summary>
    /// The records to analyze
    /// </summary>
    public readonly IReadOnlyList<IFormLinkIdentifier> TargetRecords = targetRecords;

}
