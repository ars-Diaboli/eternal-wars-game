using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Events;

namespace EternalWars.Core.Domain.Editing;

/// <summary>
/// What the per-area editors of a <see cref="MapEditorSession"/> share: the scenario, the catalog, the event bus and the undo history with its
/// open stroke. Every edit runs through <see cref="Run(IEditorCommand)"/>, which executes it and records it (or adds it to the stroke).
/// </summary>
internal sealed class EditorContext(GameState scenario, MapObjectCatalog catalog, IEventBus bus)
{
    private List<IEditorCommand>? _stroke;
    private string _strokeDescription = "";
    private bool _dirty;

    public GameState Scenario { get; } = scenario;

    public MapObjectCatalog Catalog { get; } = catalog;

    public IEventBus Bus { get; } = bus;

    public UndoHistory History { get; } = new();

    public MapSelection Selection { get; } = new();

    /// <summary>The kinds the session's layers hide (ADR-262): changed through <see cref="MapLayers"/>.</summary>
    public MapLayer Hidden { get; set; }

    /// <summary>The kinds the session's layers lock (ADR-262): changed through <see cref="MapLayers"/>.</summary>
    public MapLayer Locked { get; set; }

    /// <summary>The kinds that can be selected and erased now: shown and not locked.</summary>
    public MapLayer Editable => MapLayer.All & ~(Hidden | Locked);

    public void BeginStroke(string description)
    {
        if (_stroke is not null)
        {
            throw new InvalidOperationException("A stroke is already in progress.");
        }

        _stroke = [];
        _strokeDescription = description;
    }

    public void EndStroke()
    {
        var stroke = _stroke ?? throw new InvalidOperationException("No stroke in progress.");
        _stroke = null;
        if (stroke.Count > 0)
        {
            History.Record(stroke.Count == 1 ? stroke[0] : new CompositeCommand(_strokeDescription, stroke));
            PublishHistory();
        }
    }

    /// <summary>
    /// Runs <paramref name="edits"/> (calls of the editors) as one undo step named <paramref name="description"/>; inside an open stroke
    /// they join that stroke instead. Edits that change nothing record nothing, a refused edit among them too: the step is what was done (the
    /// scenery scatter skips what does not fit). An operation that must be done whole or not at all uses <see cref="AllOrNothing"/>.
    /// </summary>
    public void AsOneStep(string description, Action edits)
    {
        if (_stroke is not null)
        {
            edits();
            return;
        }

        var stroke = _stroke = [];
        try
        {
            edits();
        }
        catch
        {
            _stroke = null;
            for (var i = stroke.Count - 1; i >= 0; i--)
            {
                stroke[i].Undo();
            }

            throw;
        }

        _stroke = null;
        if (stroke.Count > 0)
        {
            History.Record(new CompositeCommand(description, stroke));
            PublishHistory();
        }
    }

    /// <summary>
    /// <see cref="AsOneStep(string, Action)"/> for edits that draw from the scenario's random numbers: undoing the step puts the generator
    /// back where it was, so the same edit made again gives the same result. Draws that led to no edit are taken back at once.
    /// </summary>
    public void AsOneStep(string description, Action<GameRandom> edits) => AsOneStep(description, () =>
    {
        var random = Scenario.Random;
        var (before, recorded) = (random.State, _stroke!.Count);
        try
        {
            edits(random);
        }
        catch
        {
            random.Restore(before); // nothing was edited: the draws are taken back too
            throw;
        }

        var after = random.State;
        if (after == before)
        {
            return;
        }

        if (_stroke.Count == recorded)
        {
            random.Restore(before);
            return;
        }

        Done(new DelegateCommand("Random numbers", () => random.Restore(after), () => random.Restore(before)));
    });

    public bool ChangeHistory(Func<bool> change)
    {
        if (_stroke is not null)
        {
            throw new InvalidOperationException("Finish the current stroke before undo/redo.");
        }

        var position = History.Position;
        bool changed;
        try
        {
            changed = change();
        }
        catch when (History.Position != position)
        {
            // A jump that failed part of the way (UndoHistory.MoveTo) stays where it stopped: the history tells the steps that did move.
            PublishHistory();
            throw;
        }

        if (changed)
        {
            PublishHistory();
        }

        return changed;
    }

    /// <summary>Executes the command and records it as one undo step (or as part of the open stroke).</summary>
    public void Run(IEditorCommand command)
    {
        command.Execute();
        Done(command);
    }

    /// <summary>Runs an edit made of two closures; <paramref name="bytes"/> tells its size once it has run (<see cref="IEditorCommand.Bytes"/>).</summary>
    public void Run(string description, Action execute, Action undo, Func<long>? bytes = null) => Run(new DelegateCommand(description, execute, undo, bytes));

    /// <summary>
    /// <see cref="Run(string, Action, Action, Func{long}?)"/> for an edit that adds objects or heroes new to the scenario, their ids taken from
    /// <see cref="GameState.NextObjectId"/> or <see cref="GameState.NextHeroId"/> before it runs: its undo gives those ids back (ADR-522), so the scenario's highest id is where it was,
    /// a redo adds the same objects again and the same edit made again gives the same ids.
    /// </summary>
    public void RunPlacement(string description, Action execute, Action undo, Func<long>? bytes = null)
    {
        var highest = Scenario.HighestObjectId;
        var highestHero = Scenario.HighestHeroId;
        Run(
            description,
            execute,
            () =>
            {
                undo();
                Scenario.HighestObjectId = highest;
                Scenario.HighestHeroId = highestHero;
            },
            bytes);
    }

    /// <summary>
    /// Runs <paramref name="edit"/> on each of <paramref name="ids"/> as one undo step (<see cref="AsOneStep(string, Action)"/>): all of
    /// them, or none when one is refused (what the others did is taken back and the refusal returned). An id that is not on the map is
    /// <see cref="EditResult.InvalidTarget"/>.
    /// </summary>
    public EditResult AllOrNothing(string description, IReadOnlyCollection<MapObjectId> ids, Func<MapObject, EditResult> edit)
    {
        var result = EditResult.Ok;
        AsOneStep(description, () =>
        {
            var start = _stroke!.Count;
            try
            {
                foreach (var id in ids)
                {
                    result = Object<MapObject>(id) is { } mapObject ? edit(mapObject) : EditResult.InvalidTarget;
                    if (result != EditResult.Ok)
                    {
                        TakeBack(start);
                        return;
                    }
                }
            }
            catch
            {
                TakeBack(start); // an edit that throws leaves nothing done either
                throw;
            }
        });
        return result;

        void TakeBack(int start)
        {
            for (var i = _stroke!.Count - 1; i >= start; i--)
            {
                _stroke[i].Undo();
                _stroke.RemoveAt(i);
            }
        }
    }

    /// <summary>Records a command that has already run (one that had to run to learn whether it changes anything).</summary>
    public void Done(IEditorCommand command)
    {
        if (_stroke is not null)
        {
            _stroke.Add(command);
            return;
        }

        History.Record(command);
        PublishHistory();
    }

    /// <summary>
    /// Sets one value through <paramref name="set"/> as an undoable <see cref="PropertyEdit{T}"/>. Nothing happens (no undo step, no event) when
    /// <paramref name="next"/> equals the current value (<paramref name="equals"/>, else the default equality).
    /// </summary>
    public void Edit<T>(string description, Func<T> get, Action<T> set, T next, Func<T, T, bool>? equals = null)
    {
        if (PropertyEdit<T>.Create(description, get, set, next, equals) is { } edit)
        {
            Run(edit);
        }
    }

    public void Publish<TEvent>(TEvent @event)
        where TEvent : IEvent => Bus.Publish(@event);

    /// <summary>The scenario's object with the id when it is a <typeparamref name="TObject"/>, else null.</summary>
    public TObject? Object<TObject>(MapObjectId id)
        where TObject : MapObject => Scenario.FindObject(id) as TObject;

    public Hero? Hero(HeroId id) => Scenario.MapHero(id);

    /// <summary>Adds the object at the end of the scenario's objects, or back at <paramref name="index"/> when undoing its removal.</summary>
    public void AddObject(MapObject mapObject, int? index = null)
    {
        Scenario.AddObject(mapObject, index);
        Bus.Publish(new MapObjectPlaced(mapObject.Id, mapObject.Definition.Id, mapObject.Position));
    }

    /// <summary>Removes the object; returns where it was, for an undo to put it back there (the order is the order rules visit objects in).</summary>
    public int RemoveObject(MapObject mapObject)
    {
        var index = Scenario.RemoveObject(mapObject);
        Bus.Publish(new MapObjectRemoved(mapObject.Id));
        return index;
    }

    /// <summary>
    /// Puts <paramref name="to"/> in <paramref name="from"/>'s place in the object list, then tells of the one leaving and the other coming. They
    /// have one id, which is on the map when <see cref="MapObjectRemoved"/> is heard, so a selection of it stays (a town retyped is still the
    /// town that was selected, ADR-457).
    /// </summary>
    public void ReplaceObject(MapObject from, MapObject to)
    {
        var index = Scenario.RemoveObject(from);
        Scenario.AddObject(to, index);
        Bus.Publish(new MapObjectRemoved(from.Id));
        Bus.Publish(new MapObjectPlaced(to.Id, to.Definition.Id, to.Position));
    }

    /// <summary>Adds the hero at the end of the scenario's heroes, or back at <paramref name="index"/> when undoing its removal.</summary>
    public void AddHero(Hero hero, int? index = null)
    {
        Scenario.AddHero(hero, index);
        Bus.Publish(new HeroPlaced(hero.Id, hero.Owner, hero.Position));
    }

    /// <summary>Removes the hero; returns where it was, for an undo to put it back there.</summary>
    public int RemoveHero(Hero hero)
    {
        var index = Scenario.RemoveHero(hero);
        Bus.Publish(new HeroRemoved(hero.Id));
        return index;
    }

    /// <summary>Whether two lists hold the same items in the same order (no-op check for list-valued edits).</summary>
    public static bool SameItems<T>(IReadOnlyList<T> a, IReadOnlyList<T> b) => a.SequenceEqual(b);

    /// <summary>The map as it is now was saved: it has no unsaved work until the history moves.</summary>
    public void MarkSaved()
    {
        History.MarkSaved();
        PublishUnsaved();
    }

    /// <summary>The map as it is now is in no file: it has unsaved work until it is saved.</summary>
    public void MarkUnsaved()
    {
        History.MarkUnsaved();
        PublishUnsaved();
    }

    private void PublishHistory()
    {
        Bus.Publish(new UndoHistoryChanged(History.UndoDescription, History.RedoDescription, History.Position, History.Count));
        PublishUnsaved();
    }

    /// <summary>Tells when the map starts or stops having unsaved work, not at every step.</summary>
    private void PublishUnsaved()
    {
        if (_dirty != History.IsDirty)
        {
            _dirty = History.IsDirty;
            Bus.Publish(new UnsavedWorkChanged(_dirty));
        }
    }
}
