using Autofac;
using Antigen.Engines;
using Antigen.Reporting.Handlers;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using Noggog.WorkEngine;

namespace Antigen.Services;

internal class IsolatedAnalyzerRunner(
    IWorkDropoff? workDropoff,
    IObservable<int?>? threads,
    ILifetimeScope lifetimeScope) : AnalyzerRunnerBase(workDropoff, threads, lifetimeScope), IIsolatedAnalyzerRunner
{
    public delegate IsolatedAnalyzerRunner Factory(IWorkDropoff? workDropoff, IObservable<int?>? threads);

    public IAsyncEnumerable<AnalyzerResult> Analyze(params IEnumerable<IMajorRecordGetter> records)
    {
        return RunEngine((scope, cancel) =>
            {
                var engine = scope.Resolve<IIsolatedAnalyzerEngine>();
                return Task.Run(() => engine.RunRecords(records, cancel), cancel);
            })
            .ToAsyncEnumerable();
    }

    public IAsyncEnumerable<AnalyzerResult> Analyze(IModGetter mod)
    {
        return RunEngine((scope, cancel) =>
            {
                var engine = scope.Resolve<IIsolatedAnalyzerEngine>();
                return Task.Run(() => engine.RunMod(mod, cancel), cancel);
            })
            .ToAsyncEnumerable();
    }

    public IAsyncEnumerable<AnalyzerResult> Analyze(ModPath modPath)
    {
        return RunEngine((scope, cancel) =>
            {
                var engine = scope.Resolve<IIsolatedAnalyzerEngine>();
                return Task.Run(() => engine.RunModFile(modPath, cancel), cancel);
            })
            .ToAsyncEnumerable();
    }
}
