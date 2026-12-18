using Antigen.Reporting.Handlers;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;

namespace Antigen;

public interface IIsolatedAnalyzerRunner
{
    /// <summary>
    /// Runs ONLY isolated record analyzers on the given record objects. <br />
    /// The records need not exist in any load order. <br />
    /// This is not a comprehensive analysis: contextual record analyzers and fully
    /// contextual analyzers do not run, as they require a load order to resolve links.
    /// </summary>
    /// <param name="records">Records to analyze</param>
    /// <returns>Analysis results for topics found on the given records</returns>
    IAsyncEnumerable<AnalyzerResult> Analyze(params IEnumerable<IMajorRecordGetter> records);

    /// <summary>
    /// Runs ONLY isolated analyzers on every record of the given mod object. <br />
    /// Frame analyzers do not run, as in-memory mods have no raw record frames. <br />
    /// This is not a comprehensive analysis: contextual analyzers do not run.
    /// </summary>
    /// <param name="mod">Mod to analyze</param>
    /// <returns>Analysis results for topics found in the given mod</returns>
    IAsyncEnumerable<AnalyzerResult> Analyze(IModGetter mod);

    /// <summary>
    /// Runs ONLY isolated analyzers, including frame analyzers, on a mod file on disk. <br />
    /// This is not a comprehensive analysis: contextual analyzers do not run.
    /// </summary>
    /// <param name="modPath">Path to the mod file to analyze</param>
    /// <returns>Analysis results for topics found in the given mod file</returns>
    IAsyncEnumerable<AnalyzerResult> Analyze(ModPath modPath);
}
