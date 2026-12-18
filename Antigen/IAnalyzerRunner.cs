using Antigen.Reporting.Handlers;
using Mutagen.Bethesda.Plugins;

namespace Antigen;

public interface IAnalyzerRunner
{
    /// <summary>
    /// Run the analysis
    /// </summary>
    /// <returns>Analysis results for topics found in the run</returns>
    IAsyncEnumerable<AnalyzerResult> Analyze();

    /// <summary>
    /// Run ONLY the record analyzers against the given records. <br />
    /// The winning override defined in the load order will be used for analysis.
    /// </summary>
    /// <param name="records">Records to analyze</param>
    /// <returns>Analysis results for topics found on the given records</returns>
    IAsyncEnumerable<AnalyzerResult> Analyze(params IEnumerable<IFormLinkIdentifier> records);
}
