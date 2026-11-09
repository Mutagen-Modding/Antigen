using Antigen.SDK.Analyzers;
using Antigen.SDK.Topics;
using Antigen.Skyrim.Caches;
using Mutagen.Bethesda.Skyrim;

namespace Antigen.Skyrim.Record.Placed.Npc;

public class PersistenceLocationAnalyzer : IContextualRecordAnalyzer<IPlacedNpcGetter>
{
    public static readonly TopicDefinition<ILocationGetter, ICellGetter> PersistenceLocationWithCellWithoutLocation = MutagenTopicBuilder.FromDiscussion(
            385,
            "Placed Npc Persistence Location With Cell Without Location",
            Severity.Error)
        .WithFormatting<ILocationGetter, ICellGetter>("Placed Npc has persistence location {0} but the cell it is placed in {1} has no location defined");

    public static readonly TopicDefinition<ILocationGetter, ICellGetter, ILocationGetter> NotInsidePersistenceLocation = MutagenTopicBuilder.FromDiscussion(
            386,
            "Placed Npc Not Inside Persistence Location",
            Severity.Error)
        .WithFormatting<ILocationGetter, ICellGetter, ILocationGetter>("Placed Npc has persistence location {0} but the cell it is placed in {1} has location {2} which is not in the persistence location");

    public IEnumerable<TopicDefinition> Topics { get; } = [PersistenceLocationWithCellWithoutLocation, NotInsidePersistenceLocation,];

    public void AnalyzeRecord(ContextualRecordAnalyzerParams<IPlacedNpcGetter> param)
    {
        var placedNpc = param.Record;

        if (placedNpc.PersistentLocation.IsNull) return;
        if (placedNpc.PersistentLocation.FormKey == FormKeys.SkyrimSE.Skyrim.Location.PersistAll.FormKey) return;
        if (placedNpc.PersistentLocation.FormKey == FormKeys.SkyrimSE.Skyrim.Location.VirtualLocation.FormKey) return;

        var persistenceLocation = placedNpc.PersistentLocation.TryResolve(param.LinkCache);
        if (persistenceLocation is null) return;

        var cell = placedNpc.GetCell(param.LinkCache, param.ResolveCache<IExteriorCellCache>());
        if (cell is null) return;

        var location = cell.Location.TryResolve(param.LinkCache);
        if (location is null)
        {
            // As a fallback the worldspace location is also a valid location for persistence even if the cell has no location defined
            var worldspace = cell.GetWorldspace(param.LinkCache);
            if (worldspace is null || worldspace.Location.FormKey != persistenceLocation.FormKey)
            {
                param.AddTopic(
                    PersistenceLocationWithCellWithoutLocation.Format(persistenceLocation, cell));
            }
            return;
        }

        if (location
            .GetParentLocations(param.LinkCache, true)
            .All(parentLocation => parentLocation.FormKey != persistenceLocation.FormKey))
        {
            param.AddTopic(
                NotInsidePersistenceLocation.Format(persistenceLocation, cell, location));
        }
    }

    public IEnumerable<Func<IPlacedNpcGetter, object?>> FieldsOfInterest()
    {
        yield return x => x.PersistentLocation;
    }
}
