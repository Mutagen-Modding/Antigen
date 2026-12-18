using System.IO.Abstractions;
using System.Reactive.Linq;
using Autofac;
using Antigen.Autofac;
using Antigen.Config.Run;
using Antigen.Config.Topic;
using Antigen.Modules;
using Antigen.SDK;
using Antigen.SDK.Analyzers;
using Antigen.SDK.Topics;
using Antigen.Services;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Environments.DI;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Meta;
using Noggog.WorkEngine;

namespace Antigen;

/// <summary>
/// Builder for an <see cref="IIsolatedAnalyzerRunner"/>, which runs ONLY isolated analyzers. <br />
/// It requires no link cache or load order, and in turn offers no contextual analysis. <br />
/// Results of an isolated run are not comprehensive.
/// </summary>
public sealed record IsolatedAnalyzerRunnerBuilder
{
    private readonly GameRelease _gameRelease;

    private IFileSystem? _fileSystem { get; init; }
    private IObservable<int?>? _numWorkThreads { get; init; }
    private IWorkDropoff? _workDropoff { get; init; }
    private Severity _minimumSeverity { get; init; } = Severity.Suggestion;
    private TopicConfig? _topicConfig { get; init; }
    private bool _addTypicalAnalyzers { get; init; }
    private IReadOnlyCollection<IAnalyzer> _customAnalyzers { get; init; } = [];
    private IReadOnlyCollection<ModKey> _blacklistedMods { get; init; } = [];

    private IsolatedAnalyzerRunnerBuilder(GameRelease gameRelease)
    {
        _gameRelease = gameRelease;
    }

    public static IsolatedAnalyzerRunnerBuilder Create(
        GameRelease gameRelease)
    {
        return new IsolatedAnalyzerRunnerBuilder(gameRelease);
    }

    public IsolatedAnalyzerRunnerBuilder WithFileSystem(IFileSystem fileSystem)
    {
        return this with
        {
            _fileSystem = fileSystem
        };
    }

    public IsolatedAnalyzerRunnerBuilder WithThreads(int threads)
    {
        if (_workDropoff != null)
        {
            throw new InvalidOperationException("Cannot configure threads when a work dropoff has already been registered. Use either WithThreads or WithWorkDropoff, not both.");
        }

        return this with
        {
            _numWorkThreads = Observable.Return<int?>(threads)
        };
    }

    public IsolatedAnalyzerRunnerBuilder WithThreads(IObservable<int?> threads)
    {
        if (_workDropoff != null)
        {
            throw new InvalidOperationException("Cannot configure threads when a work dropoff has already been registered. Use either WithThreads or WithWorkDropoff, not both.");
        }

        return this with
        {
            _numWorkThreads = threads
        };
    }

    public IsolatedAnalyzerRunnerBuilder WithWorkDropoff(IWorkDropoff workDropoff)
    {
        if (_numWorkThreads != null)
        {
            throw new InvalidOperationException("Cannot register a work dropoff when threads have already been configured. Use either WithThreads or WithWorkDropoff, not both.");
        }

        return this with
        {
            _workDropoff = workDropoff
        };
    }

    public IsolatedAnalyzerRunnerBuilder WithMinimumSeverity(Severity minimumSeverity)
    {
        return this with
        {
            _minimumSeverity = minimumSeverity
        };
    }

    public IsolatedAnalyzerRunnerBuilder WithTopicConfig(TopicConfig? topicConfig)
    {
        return this with
        {
            _topicConfig = topicConfig
        };
    }

    public IsolatedAnalyzerRunnerBuilder WithTypicalAnalyzers()
    {
        return this with
        {
            _addTypicalAnalyzers = true
        };
    }

    public IsolatedAnalyzerRunnerBuilder WithAnalyzers(params IEnumerable<IAnalyzer> analyzers)
    {
        var combined = _customAnalyzers.Concat(analyzers).ToArray();

        return this with
        {
            _customAnalyzers = combined
        };
    }

    public IsolatedAnalyzerRunnerBuilder WithBlacklistedMods(params IEnumerable<ModKey> modKeys)
    {
        var combined = _blacklistedMods.Concat(modKeys).ToArray();

        return this with
        {
            _blacklistedMods = combined
        };
    }

    public IIsolatedAnalyzerRunner Build()
    {
        var builder = new ContainerBuilder();

        builder.RegisterModule<AnalyzersModule>();

        // Dynamically load the appropriate analyzer module based on game release
        if (_addTypicalAnalyzers)
        {
            DynamicModuleLoader.LoadGameModule<IAnalyzerModule>(builder, _gameRelease);
        }

        builder
            .RegisterInstance(_fileSystem ?? new FileSystem())
            .As<IFileSystem>();

        builder
            .RegisterInstance(new GameReleaseInjection(_gameRelease))
            .AsImplementedInterfaces();

        builder
            .RegisterInstance(GameConstants.Get(_gameRelease))
            .AsSelf()
            .AsImplementedInterfaces();

        builder
            .RegisterInstance(_topicConfig ?? new TopicConfig())
            .AsSelf()
            .AsImplementedInterfaces();

        builder.RegisterInstance(new MinimumSeverityConfiguration(_minimumSeverity))
            .AsImplementedInterfaces();

        foreach (var analyzer in _customAnalyzers
                     .DistinctBy(x => x.GetType()))
        {
            builder.RegisterInstance(analyzer).AsImplementedInterfaces();
        }

        // Register blacklisted mods provider
        builder.RegisterInstance(new BuilderBlacklistedModsProvider(_blacklistedMods))
            .As<IBlacklistedModsProvider>()
            .SingleInstance();

        var cont = builder.Build();

        var factory = cont.Resolve<IsolatedAnalyzerRunner.Factory>();

        return factory(_workDropoff, _numWorkThreads);
    }

    /// <summary>
    /// Private implementation of IBlacklistedModsProvider for the builder
    /// </summary>
    private sealed class BuilderBlacklistedModsProvider(IEnumerable<ModKey> blacklistedMods) : IBlacklistedModsProvider
    {
        private readonly HashSet<ModKey> _blacklistedMods = blacklistedMods.ToHashSet();

        public bool IsBlacklisted(ModKey modKey)
        {
            return _blacklistedMods.Contains(modKey);
        }
    }
}
