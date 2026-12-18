using Autofac;
using Antigen.Drivers;
using Antigen.Drivers.RecordFrame;
using Antigen.Engines;
using Mutagen.Bethesda.Autofac;
using Noggog.Autofac;

namespace Antigen.Autofac;

public class MainModule : Module
{
    protected override void Load(ContainerBuilder builder)
    {
        builder.RegisterModule<CSharpExtModule>();
        builder.RegisterModule<MutagenModule>();
        builder.RegisterModule<ReflectionDriverModule>();
        builder.RegisterModule<HandlerModule>();
        builder.RegisterAssemblyTypes(typeof(IsolatedAnalyzerEngine).Assembly)
            .InNamespacesOf(
                typeof(ContextualAnalyzerEngine))
            .AsImplementedInterfaces()
            .AsSelf()
            .InstancePerLifetimeScope();
        builder.RegisterType<ContextualDriver>()
            .AsImplementedInterfaces()
            .InstancePerLifetimeScope();
        builder.RegisterType<RecordFrameDriver>()
            .AsImplementedInterfaces()
            .InstancePerLifetimeScope();
        builder.RegisterGeneric(typeof(InjectionDriverProvider<>))
            .As(typeof(IDriverProvider<>))
            .InstancePerLifetimeScope();
        builder.RegisterGeneric(typeof(FilteredAnalyzerProvider<>))
            .As(typeof(IAnalyzerProvider<>))
            .InstancePerLifetimeScope();
    }
}
