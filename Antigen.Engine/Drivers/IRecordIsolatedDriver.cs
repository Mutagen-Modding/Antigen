using Antigen.SDK.Drops;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;

namespace Antigen.Drivers;

public interface IRecordIsolatedDriver : IDriver
{
    Task Drive(RecordIsolatedDriverParams driverParams);
}

public readonly record struct RecordIsolatedTarget(
    IMajorRecordGetter Record,
    ModKey SourceMod);

public sealed class RecordIsolatedDriverParams(
    IReportDropbox reportDropbox,
    CancellationToken cancellationToken,
    ReportContextParameters reportContext,
    IReadOnlyList<RecordIsolatedTarget> targets)
{
    public readonly IReportDropbox ReportDropbox = reportDropbox;
    public readonly CancellationToken CancellationToken = cancellationToken;
    public readonly ReportContextParameters ReportContext = reportContext;

    /// <summary>
    /// The records to analyze, with the mod to report as their source
    /// </summary>
    public readonly IReadOnlyList<RecordIsolatedTarget> Targets = targets;

}
