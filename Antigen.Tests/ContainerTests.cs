using Autofac;
using Antigen.Engines;
using Antigen.Testing;
using Xunit;

namespace Antigen.Tests;

public sealed class ContainerTests
{
    [Fact]
    public void ResolvesIsolatedEngine()
    {
        var builder = new ContainerBuilder();
        builder.RegisterModule<TestModule>();
        var container = builder.Build();
        container.Resolve<IsolatedAnalyzerEngine>();
    }

    [Fact]
    public void ResolvesContextualEngine()
    {
        var builder = new ContainerBuilder();
        builder.RegisterModule<TestModule>();
        var container = builder.Build();

        container.Resolve<ContextualAnalyzerEngine>();
    }
}
