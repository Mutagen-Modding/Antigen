using Autofac;
using Antigen.Engines;
using Antigen.Reporting.Handlers;
using Mutagen.Bethesda.Plugins;
using Noggog.WorkEngine;

namespace Antigen.Services;

internal class AnalyzerRunner(
    IWorkDropoff? workDropoff,
    IObservable<int?>? threads,
    ILifetimeScope lifetimeScope) : AnalyzerRunnerBase(workDropoff, threads, lifetimeScope), IAnalyzerRunner
{
    public delegate AnalyzerRunner Factory(IWorkDropoff? workDropoff, IObservable<int?>? threads);

    public IAsyncEnumerable<AnalyzerResult> Analyze()
    {
        return RunEngine((scope, cancel) =>
            {
                var engine = scope.Resolve<ContextualAnalyzerEngine>();
                return Task.Run(() => engine.Run(cancel), cancel);
            })
            .ToAsyncEnumerable();
    }

    public IAsyncEnumerable<AnalyzerResult> Analyze(params IEnumerable<IFormLinkIdentifier> records)
    {
        return RunEngine((scope, cancel) =>
            {
                var engine = scope.Resolve<IRecordAnalyzerEngine>();
                return Task.Run(() => engine.Run(records, cancel), cancel);
            })
            .ToAsyncEnumerable();
    }
}
