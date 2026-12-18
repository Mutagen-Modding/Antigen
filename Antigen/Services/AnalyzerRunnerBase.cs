using System.Reactive.Linq;
using System.Reactive.Subjects;
using Autofac;
using Antigen.Reporting.Handlers;
using Antigen.SDK.Drops;
using Antigen.SDK.Topics;
using Mutagen.Bethesda.Plugins;
using NiflySharp;
using Noggog.WorkEngine;

namespace Antigen.Services;

internal abstract class AnalyzerRunnerBase(
    IWorkDropoff? workDropoff,
    IObservable<int?>? threads,
    ILifetimeScope lifetimeScope)
{
    private sealed class NumWorkThreadsByObservable(IObservable<int?> numThreads) : INumWorkThreadsController
    {
        public IObservable<int?> NumDesiredThreads { get; } = numThreads;
    }

    protected IObservable<AnalyzerResult> RunEngine(Func<ILifetimeScope, CancellationToken, Task> runEngine)
    {
        var handler = new ReportHandler();
        var workDropoff1 = workDropoff;
        WorkConsumer? workConsumer = null;
        if (workDropoff1 == null)
        {
            var dropoff = new WorkDropoff();
            workConsumer = new WorkConsumer(
                threads == null ? new NumWorkThreadsUnopinionated() : new NumWorkThreadsByObservable(threads),
                dropoff,
                dropoff);
            workDropoff1 = dropoff;
        }

        var s = lifetimeScope.BeginLifetimeScope(b =>
        {
            b.RegisterInstance(handler)
                .AsImplementedInterfaces();
            b.RegisterInstance(workDropoff1)
                .As<IWorkDropoff>()
                .As<IWorkQueue>();
        });
        return handler.Results.Merge(
            Observable.FromAsync(async c =>
            {
                workConsumer?.Start();
                try
                {
                    await runEngine(s, c);
                }
                finally
                {
                    handler.MarkComplete();
                    workConsumer?.Dispose();
                }
                return Observable.Empty<AnalyzerResult>();
            }).Switch());
    }

    protected sealed class ReportHandler : IReportHandler
    {
        public readonly Subject<AnalyzerResult> Results = new();

        public void Dropoff(
            ReportContextParameters parameters,
            ModKey sourceMod,
            IFormLinkIdentifier majorRecord,
            Topic topic)
        {
            Results.OnNext(new AnalyzerResult
            {
                ModKey = sourceMod,
                Record = majorRecord,
                Topic = topic
            });
        }

        public void Dropoff(string filePath, NifFile nifFile, ReportContextParameters parameters, Topic topic)
        {
            Results.OnNext(new AnalyzerResult
            {
                ModKey = null,
                Record = null,
                Topic = topic
            });
        }

        public void Dropoff(
            ReportContextParameters parameters,
            Topic topic)
        {
            Results.OnNext(new AnalyzerResult
            {
                ModKey = null,
                Record = null,
                Topic = topic
            });
        }

        public void MarkComplete()
        {
            Results.OnCompleted();
        }
    }
}
