using EternalWars.Core.Domain.Armies;
using EternalWars.Core.Domain.Artifacts;
using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Decisions;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Info;
using EternalWars.Core.Domain.Towns;
using EternalWars.Godot.Shared.Controls;
using EternalWars.Godot.Shared.Events;
using EternalWars.Godot.UI.Widgets;
using Godot;

namespace EternalWars.Godot.UI.Hud;

/// <summary>
/// Exchange screen for a <see cref="HeroExchangeDecision"/> (ADR-153): the two heroes side by side, each with its seven army slots, war machines,
/// paper doll and backpack. The armies are <see cref="Widgets.ArmyBar"/>s (ADR-294): drag a stack onto a slot of either hero (Shift: split, Ctrl:
/// one), or click it, then the slot (<see cref="MoveStackCommand"/>); the quick arrangements, the hover badge and Alt + drag send stacks across
/// (ADR-407), and the <see cref="Widgets.ArmyActionStrip"/> under the columns acts on the picked stack.
/// Click an artifact, then where it goes: a slot of the other hero's paper doll puts it on, its backpack carries it (<see cref="GiveArtifactCommand"/>);
/// the own paper doll or backpack puts it on or takes it off. An artifact can also be dragged there and let go (ADR-162). A war machine button gives it to the other hero (<see cref="GiveWarMachineCommand"/>).
/// Refusals show below; Close (or Escape) resolves the decision. It covers its parent. A right click on a hero's name, a stack or an artifact
/// opens its information window (ADR-154).
/// </summary>
public partial class ExchangePanel : PanelContainer
{
    private readonly HBoxContainer _columns = new() { SizeFlagsHorizontal = SizeFlags.ExpandFill };
    private readonly Label _hint = new();
    private readonly Label _status = new() { AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(600, 0) };
    private GameSession _session = null!;
    private object? _shownDecision; // the question the panel was last refreshed with
    private Widgets.ArmyBarGroup _bars = null!;
    private ArtifactInHand? _artifact;

    public void Bind(GameSession session)
    {
        _session = session;
        _bars = new Widgets.ArmyBarGroup
        {
            Move = (from, to, count) => MoveCommand((HeroId)from.Army, from.Slot, (HeroId)to.Army, to.Slot, count),
            Run = commands => commands.All(Run),
            Info = (at, detailed) => _bars.ArmyAt(at.Army)?[at.Slot] is { } stack
                ? InfoSheets.Creature(_session.State, stack.Creature, detailed, InfoSheets.Known(stack))
                : null,
            State = () => _session.State,
            ArmyOf = key => ArmyOf((HeroId)key),
            Other = key => Across((HeroId)key),
            Dismisses = false, // the exchange's question refuses it, and a revert would bring the stack back
            NoDismissal = "No stack is dismissed during an exchange: end it first.",
            Status = text => _status.Text = text,
        };
        _bars.PickChanged += () =>
        {
            if (_bars.Picked is not null && _artifact is not null)
            {
                _artifact = null; // a stack picked drops the artifact in hand
                Refresh();
                return;
            }

            ShowHint();
        };
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        OffsetBottom = -StatusBar.Height; // the status bar stays in sight below (ADR-204)
        OffsetTop = ResourceTopBar.Height; // and the top bar above (ADR-309)
        this.UseOpaqueBackground();
        var scroll = new ScrollContainer { SizeFlagsVertical = SizeFlags.ExpandFill, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        AddChild(scroll);
        var box = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        scroll.AddChild(box);

        var header = new HBoxContainer();
        box.AddChild(header);
        header.AddChild(new Label { Text = "Exchange", ThemeTypeVariation = UiTheme.TitleLabel });
        header.AddCloseButton(Close);
        box.AddChild(_hint);
        box.AddChild(_columns);
        box.AddChild(new Widgets.ArmyActionStrip(_bars));
        box.AddChild(_status);
        Visible = false;

        this.SubscribeWhileInTree<DecisionRequested>(session.Events, _ => Refresh());
        this.SubscribeWhileInTree<DecisionResolved>(session.Events, _ => Refresh());
        // A question resolved in another person's command of a simultaneous day (a defeat) is seen once the game is back in the shown turn (ADR-366).
        this.SubscribeWhileInTree<CommandExecuted>(session.Events, _ =>
        {
            if (!ReferenceEquals(_session.State.PendingDecision, _shownDecision))
            {
                Refresh();
            }
        });
        this.SubscribeWhileInTree<ArmyChanged>(session.Events, _ => Refresh());
        this.SubscribeWhileInTree<GarrisonChanged>(session.Events, _ => Refresh()); // a garrison hero's army in a town's exchange (HXS-6)
        this.SubscribeWhileInTree<WarMachineGiven>(session.Events, _ => Refresh());
        this.SubscribeWhileInTree<ArtifactGiven>(session.Events, _ => Refresh());
        this.SubscribeWhileInTree<ArtifactEquipped>(session.Events, _ => Refresh());
        this.SubscribeWhileInTree<ArtifactUnequipped>(session.Events, _ => Refresh());
        this.SubscribeWhileInTree<RelicAssembled>(session.Events, _ => Refresh());
        this.SubscribeWhileInTree<RelicTakenApart>(session.Events, _ => Refresh());
        this.SubscribeWhileInTree<RelicReady>(session.Events, e => _status.Text = $"All pieces of {_session.State.Artifacts.Get(e.Relic).Name} are worn: press Assemble to join them.");
        Refresh();
    }

    public override void _UnhandledKeyInput(InputEvent @event)
    {
        if (Visible && @event is InputEventKey { Pressed: true, Keycode: Key.Escape })
        {
            if (_bars.Picked is not null || _artifact is not null)
            {
                _bars.Picked = null;
                _artifact = null;
                Refresh();
            }
            else
            {
                Close();
            }

            GetViewport().SetInputAsHandled();
        }
    }

    private void Close() => Run(new CompleteExchangeCommand(_session.State.CurrentPlayer.Id));

    /// <summary>The army a column's hero trades: its own, or in a town's exchange (HXS-6) the town's garrison or visiting hero's.</summary>
    private ArmyRef? ArmyOf(HeroId hero)
    {
        if (_session.State.PendingDecision is not HeroExchangeDecision exchange)
        {
            return null;
        }

        return exchange.Town is { } town
            ? ArmyRef.OfTown(town, _session.State.GarrisonOf(hero) is not null ? TownArmy.Garrison : TownArmy.VisitingHero)
            : ArmyRef.OfHero(hero);
    }

    /// <summary>
    /// A stack moved between the columns or within one: between two heroes on the map <see cref="MoveStackCommand"/>; in a town's exchange
    /// (HXS-6) <see cref="MoveTownStackCommand"/> between the garrison (the garrison hero's army, ADR-112) and the visiting hero.
    /// </summary>
    private GameCommand? MoveCommand(HeroId from, int fromSlot, HeroId to, int toSlot, int? count)
    {
        var player = _session.State.CurrentPlayer.Id;
        return ArmyOf(from) is { Town: { } town } source && ArmyOf(to) is { } target
            ? new MoveTownStackCommand(player, town, source.Which, fromSlot, target.Which, toSlot, count)
            : new MoveStackCommand(player, from, fromSlot, to, toSlot, count);
    }

    /// <summary>The other hero of the exchange, with the arrow from this hero's column to it (the mover is on the left).</summary>
    private Widgets.OtherArmy? Across(HeroId hero)
    {
        if (_session.State.PendingDecision is not HeroExchangeDecision exchange)
        {
            return null;
        }

        var other = hero == exchange.Hero ? exchange.Other : exchange.Hero;
        return new Widgets.OtherArmy(other, hero == exchange.Hero ? "→" : "←", _session.State.GetHero(other).Name);
    }

    private void Refresh()
    {
        // Another person's command of a simultaneous day: its battle and question are theirs, this screen keeps the one it shows (ADR-366).
        if (!_session.InShownTurn)
        {
            return;
        }

        _shownDecision = _session.State.PendingDecision;
        Clear(_columns);
        if (_session.State.PendingDecision is not HeroExchangeDecision exchange)
        {
            Visible = false;
            _bars.Picked = null;
            _artifact = null;
            _status.Text = "";
            return;
        }

        Visible = true;
        ShowHint();
        foreach (var (heroId, otherId) in new[] { (exchange.Hero, exchange.Other), (exchange.Other, exchange.Hero) })
        {
            _columns.AddChild(Column(_session.State.GetHero(heroId), otherId));
        }
    }

    private void ShowHint() =>
        _hint.Text = _artifact is { } a
            ? $"{_session.State.Artifacts.Get(a.Id).Name}: click a paper-doll slot to put it on, or a backpack to carry it (Esc cancels)."
            : _bars.Picked is not null
                ? "Click the slot the stack goes to (Esc cancels)."
                : "Drag a stack or an artifact where it goes (Shift: split, Ctrl: one), or click it, then where it goes; a stack's arrow sends it across.";

    private VBoxContainer Column(Hero hero, HeroId other)
    {
        var state = _session.State;
        var column = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(560, 0) };
        column.AddChild(new Label { Text = $"{hero.Name}, level {hero.Level} {hero.Class}" }
            .WithInfo(detailed => InfoSheets.Hero(_session.State, hero, hero.Owner, detailed)));
        column.AddChild(new Label
        {
            Text = $"Attack {hero.TotalAttack}   Defense {hero.TotalDefense}   Spell Power {hero.TotalSpellPower}   Knowledge {hero.TotalKnowledge}",
        });

        column.AddHeading("Army");
        var army = new Widgets.ArmyBar(_bars, hero.Id);
        column.AddChild(army);
        army.Show(state, _bars.ArmyAt(hero.Id) ?? hero.Army, hero.Name); // a garrison hero's is its town's garrison

        var machines = new HFlowContainer();
        column.AddChild(machines);
        machines.AddChild(new Label { Text = hero.WarMachines.Count == 0 ? "War machines: none" : "War machines:" });
        foreach (var machine in hero.WarMachines.Order())
        {
            var give = new Button { Text = $"{TownRules.WarMachineName(state, hero, machine)} →", TooltipText = "Give to the other hero" }
                .WithMachineIcon(state, hero, machine);
            give.Pressed += () => Run(new GiveWarMachineCommand(state.CurrentPlayer.Id, hero.Id, machine, other));
            machines.AddChild(give);
        }

        column.AddHeading("Worn artifacts");
        var doll = new GridContainer { Columns = 3 }.WithArtifactDrag(null, null, new ArtifactPlace(hero.Id, Doll: true), Drop);
        column.AddChild(doll);
        foreach (var slot in ArtifactSlots.All)
        {
            var worn = hero.Artifacts.Worn(slot);
            var blocked = hero.Artifacts.AllBlocked.Where(b => b.Slot == slot).Select(b => state.Artifacts.Get(b.Relic).Name).ToList();
            for (var i = 0; i < ArtifactSlots.Capacity(slot); i++)
            {
                var artifact = i < worn.Count ? state.Artifacts.Get(worn[i]) : null;
                var blocker = artifact is null && i - worn.Count < blocked.Count ? blocked[i - worn.Count] : null;
                var button = new Button
                {
                    Text = $"{slot}: {artifact?.Name ?? (blocker is null ? "—" : $"(held by {blocker})")}",
                    TooltipText = artifact is null ? "" : ArtifactText(artifact),
                    CustomMinimumSize = new Vector2(184, 0),
                    ClipText = true,
                    ToggleMode = true,
                    ButtonPressed = artifact is not null && _artifact == new ArtifactInHand(hero.Id, artifact.Id, true),
                    Disabled = artifact is null && _artifact is null,
                };
                if (artifact is not null)
                {
                    button.Tint(artifact); // its rarity's colour (HXS-13)
                }

                var id = artifact?.Id;
                button.Pressed += () => ClickDoll(hero.Id, id);
                button.WithArtifactDrag(id is { } held ? new ArtifactInHand(hero.Id, held, true) : null, artifact?.Name, new ArtifactPlace(hero.Id, Doll: true), Drop);
                if (id is { } shown)
                {
                    button.WithInfo(detailed => InfoSheets.Artifact(_session.State, shown, detailed));
                }

                doll.AddChild(button);
            }
        }

        var relics = new HFlowContainer();
        column.AddChild(relics);
        foreach (var relic in ArtifactService.Assemblable(state.Artifacts, hero))
        {
            var id = relic.Id;
            var join = new Button { Text = $"Assemble {relic.Name}", TooltipText = ArtifactText(relic) }.Tint(relic);
            join.Pressed += () => Run(new AssembleRelicCommand(state.CurrentPlayer.Id, hero.Id, id));
            relics.AddChild(join);
        }

        column.AddHeading($"Backpack ({hero.Artifacts.Backpack.Count}/{ArtifactSlots.BackpackSize})");
        var backpack = new HFlowContainer();
        column.AddChild(backpack);
        var into = new Button { Text = "Into the backpack", Disabled = _artifact is null, TooltipText = "Carry the picked artifact" };
        into.Pressed += () => ClickBackpack(hero.Id, null);
        into.WithArtifactDrag(null, null, new ArtifactPlace(hero.Id, Doll: false), Drop);
        backpack.WithArtifactDrag(null, null, new ArtifactPlace(hero.Id, Doll: false), Drop); // between and beside the buttons
        backpack.AddChild(into);
        foreach (var id in hero.Artifacts.Backpack.Distinct())
        {
            var artifact = state.Artifacts.Get(id);
            var count = hero.Artifacts.Backpack.Count(b => b == id);
            var button = new Button
            {
                Text = $"{artifact.Name} ({artifact.Slot})" + (count > 1 ? $" ×{count}" : ""),
                TooltipText = ArtifactText(artifact),
                ToggleMode = true,
                ButtonPressed = _artifact == new ArtifactInHand(hero.Id, id, false),
            }.Tint(artifact);
            var artifactId = id;
            button.Pressed += () => ClickBackpack(hero.Id, artifactId);
            button.WithInfo(detailed => InfoSheets.Artifact(_session.State, artifactId, detailed))
                .WithArtifactDrag(new ArtifactInHand(hero.Id, artifactId, false), artifact.Name, new ArtifactPlace(hero.Id, Doll: false), Drop);
            backpack.AddChild(button);
        }

        return column;
    }

    /// <summary>A paper-doll slot of <paramref name="hero"/>, wearing <paramref name="worn"/> or empty.</summary>
    private void ClickDoll(HeroId hero, Core.Domain.Common.ArtifactId? worn) => Click(new ArtifactPlace(hero, Doll: true), worn);

    /// <summary>The backpack of <paramref name="hero"/>: one of its artifacts (<paramref name="carried"/>) or the "Into the backpack" button.</summary>
    private void ClickBackpack(HeroId hero, Core.Domain.Common.ArtifactId? carried) => Click(new ArtifactPlace(hero, Doll: false), carried);

    /// <summary>
    /// A click on an artifact place: with nothing picked, picks the artifact shown there; with one picked, moves it there (<see cref="Move"/>),
    /// or, when that would do nothing, picks the one shown there instead (or drops the pick).
    /// </summary>
    private void Click(ArtifactPlace place, Core.Domain.Common.ArtifactId? shown)
    {
        _bars.Picked = null;
        var here = shown is { } held ? new ArtifactInHand(place.Hero, held, place.Doll) : null;
        if (_artifact is { } picked && ArtifactDrag.Accepts(picked, place))
        {
            _artifact = null;
            Move(picked, place);
        }
        else
        {
            _artifact = here == _artifact ? null : here;
        }

        Refresh();
    }

    /// <summary>A drag let go over <paramref name="place"/>.</summary>
    private void Drop(ArtifactInHand item, ArtifactPlace place)
    {
        _bars.Picked = null;
        _artifact = null;
        Move(item, place);
        Refresh();
    }

    /// <summary>Gives, puts on or takes off (<see cref="ArtifactDrag.MoveCommand"/>).</summary>
    private void Move(ArtifactInHand item, ArtifactPlace place)
    {
        if (ArtifactDrag.MoveCommand(_session.State.CurrentPlayer.Id, item, place) is { } command)
        {
            Run(command);
        }
    }

    private string ArtifactText(ArtifactDefinition artifact) =>
        $"{artifact.Name} ({Widgets.ArtifactLook.Name(ArtifactRarities.Of(artifact))}, {artifact.Slot})\n{ArtifactBonuses.Of(_session.State.Artifacts.EffectsOf(artifact)).Describe(_session.State.Spells)}"
        + (_session.State.Artifacts.RelicOf(artifact.Id) is { } relic ? $"\nA piece of {_session.State.Artifacts.Get(relic).Name}" : "")
        + (artifact.Notes.Length > 0 ? $"\n{artifact.Notes}" : "");

    private bool Run(GameCommand command)
    {
        var result = _session.Execute(command);
        _status.Text = result.IsAccepted ? "" : $"Refused: {result.Error}";
        return result.IsAccepted;
    }

    private static void Clear(Node node)
    {
        // Freed at the end of the frame: the button whose signal is running stays valid.
        node.ClearChildren();
    }
}
