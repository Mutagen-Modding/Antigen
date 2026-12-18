using System.IO.Abstractions;
using Antigen.Testing;
using Antigen.Reporting.Handlers;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using Mutagen.Bethesda.Testing.AutoData;
using Noggog;
using Shouldly;
using Xunit;

namespace Antigen.Tests;

public sealed class IsolatedAnalyzerRunnerTests
{
    [Theory, MutagenAutoData(GameRelease.SkyrimSE)]
    public async Task AnalyzeRecords_RawRecord_RunsIsolatedAnalyzers(
        TestIsolatedRecordAnalyzer testAnalyzer,
        IFileSystem fileSystem)
    {
        // Arrange - a record that is not part of any load order
        var mod = new SkyrimMod(ModKey.FromNameAndExtension("Test.esp"), SkyrimRelease.SkyrimSE);
        var npc = mod.Npcs.AddNew();
        npc.Height = 5;

        var runner = IsolatedAnalyzerRunnerBuilder.Create(GameRelease.SkyrimSE)
            .WithFileSystem(fileSystem)
            .WithAnalyzers(testAnalyzer)
            .Build();

        // Act
        var results = new List<AnalyzerResult>();
        await foreach (var result in runner.Analyze(npc))
        {
            results.Add(result);
        }

        // Assert
        results.ShouldNotBeEmpty();
        results.ShouldContain(r => r.Topic.TopicDefinition.Id == TestIsolatedRecordAnalyzer.WasRun.Id);
        results.ShouldContain(r => r.Topic.TopicDefinition.Id == TestIsolatedRecordAnalyzer.HasHeight.Id);
        results.ShouldAllBe(r => r.Record == npc);
        results.ShouldAllBe(r => r.ModKey == mod.ModKey);
    }

    [Theory, MutagenAutoData(GameRelease.SkyrimSE)]
    public async Task AnalyzeRecords_DoesNotRunContextualAnalyzers(
        TestIsolatedRecordAnalyzer isolatedAnalyzer,
        TestContextualRecordAnalyzer contextualAnalyzer,
        IFileSystem fileSystem)
    {
        // Arrange
        var mod = new SkyrimMod(ModKey.FromNameAndExtension("Test.esp"), SkyrimRelease.SkyrimSE);
        var npc = mod.Npcs.AddNew();
        npc.Height = 5;

        var runner = IsolatedAnalyzerRunnerBuilder.Create(GameRelease.SkyrimSE)
            .WithFileSystem(fileSystem)
            .WithAnalyzers(isolatedAnalyzer, contextualAnalyzer)
            .Build();

        // Act
        var results = new List<AnalyzerResult>();
        await foreach (var result in runner.Analyze(npc))
        {
            results.Add(result);
        }

        // Assert - only the isolated analyzer ran
        results.ShouldNotBeEmpty();
        results.ShouldAllBe(r => r.Topic.TopicDefinition.Id != TestContextualRecordAnalyzer.HasHeight.Id
            || r.Topic.AnalyzerType != typeof(TestContextualRecordAnalyzer));
        results.ShouldContain(r => r.Topic.TopicDefinition.Id == TestIsolatedRecordAnalyzer.WasRun.Id);
    }

    [Theory, MutagenAutoData(GameRelease.SkyrimSE)]
    public async Task Analyze_Mod_RunsIsolatedAnalyzersOnAllRecords(
        TestIsolatedRecordAnalyzer testAnalyzer,
        IFileSystem fileSystem)
    {
        // Arrange
        var mod = new SkyrimMod(ModKey.FromNameAndExtension("Test.esp"), SkyrimRelease.SkyrimSE);
        var npc1 = mod.Npcs.AddNew();
        var npc2 = mod.Npcs.AddNew();

        var runner = IsolatedAnalyzerRunnerBuilder.Create(GameRelease.SkyrimSE)
            .WithFileSystem(fileSystem)
            .WithAnalyzers(testAnalyzer)
            .Build();

        // Act
        var results = new List<AnalyzerResult>();
        await foreach (var result in runner.Analyze(mod))
        {
            results.Add(result);
        }

        // Assert
        results.ShouldContain(r => r.Topic.TopicDefinition.Id == TestIsolatedRecordAnalyzer.WasRun.Id && r.Record == npc1);
        results.ShouldContain(r => r.Topic.TopicDefinition.Id == TestIsolatedRecordAnalyzer.WasRun.Id && r.Record == npc2);
    }

    [Theory, MutagenAutoData(GameRelease.SkyrimSE)]
    public async Task Analyze_ModPath_RunsIsolatedAnalyzers(
        TestIsolatedRecordAnalyzer testAnalyzer,
        IFileSystem fileSystem,
        DirectoryPath existingDataDir)
    {
        // Arrange
        var mod = new SkyrimMod(ModKey.FromNameAndExtension("Test.esp"), SkyrimRelease.SkyrimSE);
        var npc = mod.Npcs.AddNew();
        npc.Height = 5;

        var modPath = Path.Combine(existingDataDir, mod.ModKey.FileName);
        await mod.BeginWrite
            .ToPath(modPath)
            .WithNoLoadOrder()
            .WithFileSystem(fileSystem)
            .WriteAsync();

        var runner = IsolatedAnalyzerRunnerBuilder.Create(GameRelease.SkyrimSE)
            .WithFileSystem(fileSystem)
            .WithAnalyzers(testAnalyzer)
            .Build();

        // Act
        var results = new List<AnalyzerResult>();
        await foreach (var result in runner.Analyze(new ModPath(modPath)))
        {
            results.Add(result);
        }

        // Assert
        results.ShouldContain(r => r.Topic.TopicDefinition.Id == TestIsolatedRecordAnalyzer.WasRun.Id);
        results.ShouldContain(r => r.Topic.TopicDefinition.Id == TestIsolatedRecordAnalyzer.HasHeight.Id);
    }

    [Theory, MutagenAutoData(GameRelease.SkyrimSE)]
    public async Task AnalyzeRecords_SkipsBlacklistedMods(
        TestIsolatedRecordAnalyzer testAnalyzer,
        IFileSystem fileSystem)
    {
        // Arrange
        var mod = new SkyrimMod(ModKey.FromNameAndExtension("Test.esp"), SkyrimRelease.SkyrimSE);
        var npc = mod.Npcs.AddNew();

        var runner = IsolatedAnalyzerRunnerBuilder.Create(GameRelease.SkyrimSE)
            .WithFileSystem(fileSystem)
            .WithAnalyzers(testAnalyzer)
            .WithBlacklistedMods(mod.ModKey)
            .Build();

        // Act
        var results = new List<AnalyzerResult>();
        await foreach (var result in runner.Analyze(npc))
        {
            results.Add(result);
        }

        // Assert
        results.ShouldBeEmpty();
    }

    [Theory, MutagenAutoData(GameRelease.SkyrimSE)]
    public async Task AnalyzeRecords_TypeMismatch_ProducesNoResults(
        TestIsolatedRecordAnalyzer testAnalyzer,
        IFileSystem fileSystem)
    {
        // Arrange - only an NPC analyzer is registered, but a weapon is given
        var mod = new SkyrimMod(ModKey.FromNameAndExtension("Test.esp"), SkyrimRelease.SkyrimSE);
        var weapon = mod.Weapons.AddNew();

        var runner = IsolatedAnalyzerRunnerBuilder.Create(GameRelease.SkyrimSE)
            .WithFileSystem(fileSystem)
            .WithAnalyzers(testAnalyzer)
            .Build();

        // Act
        var results = new List<AnalyzerResult>();
        await foreach (var result in runner.Analyze(weapon))
        {
            results.Add(result);
        }

        // Assert
        results.ShouldBeEmpty();
    }

    [Theory, MutagenAutoData(GameRelease.SkyrimSE)]
    public async Task Analyze_ModPath_RunsFrameAnalyzers(
        TestIsolatedRecordFrameAnalyzer frameAnalyzer,
        IFileSystem fileSystem,
        DirectoryPath existingDataDir)
    {
        // Arrange
        var mod = new SkyrimMod(ModKey.FromNameAndExtension("Test.esp"), SkyrimRelease.SkyrimSE);
        var npc = mod.Npcs.AddNew();
        npc.EditorID = "TestNpc";

        var modPath = Path.Combine(existingDataDir, mod.ModKey.FileName);
        await mod.BeginWrite
            .ToPath(modPath)
            .WithNoLoadOrder()
            .WithFileSystem(fileSystem)
            .WriteAsync();

        var runner = IsolatedAnalyzerRunnerBuilder.Create(GameRelease.SkyrimSE)
            .WithFileSystem(fileSystem)
            .WithAnalyzers(frameAnalyzer)
            .Build();

        // Act
        var results = new List<AnalyzerResult>();
        await foreach (var result in runner.Analyze(new ModPath(modPath)))
        {
            results.Add(result);
        }

        // Assert
        results.ShouldContain(r => r.Topic.TopicDefinition.Id == TestIsolatedRecordFrameAnalyzer.HasEdid.Id);
    }
}
