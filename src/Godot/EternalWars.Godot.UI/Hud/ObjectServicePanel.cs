using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Players;
using EternalWars.Core.Domain.Towns;
using EternalWars.Godot.Shared.Controls;
using EternalWars.Godot.Shared.Events;
using Godot;

namespace EternalWars.Godot.UI.Hud;

/// <summary>
/// What an own hero can buy at a map building it stands at (ADR-068): a Hill Fort's upgrades of tier 1–3 stacks for 150 % of the upgrade price,
/// a War Machine Factory's machines at the blacksmith's prices, an artifact merchant's stock, a refugee camp's creatures, or what it may
/// sacrifice at an altar (ADR-079), a map tavern's heroes and the troops of an own garrison (ADR-082), a University's or War Academy's lessons
/// (ADR-139). Closes with Escape or "Close", and when the hero leaves. Its words are <see cref="ObjectShopText"/>'s and a row is off when
/// <see cref="ObjectShopRules"/> says why its command would refuse (ADR-453).
/// </summary>
public partial class ObjectServicePanel : PanelContainer
{
    private readonly Label _title = new();
    private readonly VBoxContainer _rows = new();
    private readonly Label _status = new() { AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(380, 0) };
    private GameSession _session = null!;
    private MapObjectId? _object;

    public void Bind(GameSession session)
    {
        _session = session;
        this.CenterAsScreen();
        var box = new VBoxContainer();
        AddChild(box);
        var header = new HBoxContainer();
        box.AddChild(header);
        header.AddChild(_title);
        header.AddCloseButton(Close);
        box.AddChild(_rows);
        box.AddChild(_status);
        Visible = false;

        this.SubscribeWhileInTree<ResourcesChanged>(session.Events, _ => Refresh());
        this.SubscribeWhileInTree<ArmyChanged>(session.Events, _ => Refresh());
        this.SubscribeWhileInTree<WarMachineBought>(session.Events, _ => Refresh());
        this.SubscribeWhileInTree<ArtifactBought>(session.Events, _ => Refresh());
        this.SubscribeWhileInTree<LessonTaken>(session.Events, _ => Refresh());
        this.SubscribeWhileInTree<LessonsDrawn>(session.Events, _ => Refresh()); // the first visit opens the panel before the school draws the lessons
        this.SubscribeWhileInTree<SacrificeMade>(session.Events, _ => Refresh());
        this.SubscribeWhileInTree<DecisionResolved>(session.Events, _ => Refresh());
        this.SubscribeWhileInTree<HeroMoved>(session.Events, _ => Refresh());
        this.SubscribeWhileInTree<TurnStarted>(session.Events, _ => Refresh());
        this.SubscribeWhileInTree<GarrisonChanged>(session.Events, _ => Refresh());
        this.SubscribeWhileInTree<HeroHired>(session.Events, _ => Refresh());
    }

    /// <summary>Whether the panel serves this kind of object.</summary>
    public static bool Serves(MapObject mapObject) =>
        mapObject is HillFort or WarMachineFactory or ArtifactMerchant or RefugeeCamp or SacrificialAltar or MapTavern or MapGarrison or SkillSchool;

    public void Open(MapObjectId id)
    {
        _object = id;
        _status.Text = "";
        Refresh();
    }

    public void Close()
    {
        _object = null;
        Visible = false;
    }

    public override void _UnhandledKeyInput(InputEvent @event)
    {
        if (Visible && @event is InputEventKey { Pressed: true, Keycode: Key.Escape })
        {
            Close();
            GetViewport().SetInputAsHandled();
        }
    }

    private void Refresh()
    {
        // Another person's command of a simultaneous day: its battle and question are theirs, this screen keeps the one it shows (ADR-366).
        if (!_session.InShownTurn)
        {
            return;
        }

        if (Served() is not ({ } mapObject, { } hero))
        {
            if (_object is not null)
            {
                Close();
            }

            return;
        }

        var state = _session.State;
        Visible = true;
        _title.Text = ObjectShopText.Title(mapObject, hero);
        _rows.ClearChildren();

        var player = state.CurrentPlayer;
        switch (mapObject)
        {
            case HillFort fort:
                ShowHillFort(fort, hero, player);
                break;
            case WarMachineFactory factory:
                ShowFactory(factory, hero, player);
                break;
            case ArtifactMerchant merchant:
                ShowMerchant(merchant, hero, player);
                break;
            case RefugeeCamp camp:
                ShowCamp(camp, hero, player);
                break;
            case SacrificialAltar altar:
                ShowAltar(altar, hero);
                break;
            case MapTavern tavern:
                ShowTavern(tavern, hero, player);
                break;
            case MapGarrison garrison:
                ShowGarrison(garrison, hero, player);
                break;
            case SkillSchool school:
                ShowSchool(school, hero, player);
                break;
        }
    }

    /// <summary>The object opened and the hero at it, while it serves an own hero of the player whose turn it is and no question waits; else null.</summary>
    private (MapObject Object, Hero Hero)? Served()
    {
        var state = _session.State;
        return _object is { } id && state.FindObject(id) is { } mapObject && Serves(mapObject) && state.HeroAt(mapObject.VisitPosition) is { } hero
               && hero.Owner == state.CurrentPlayer.Id && state.PendingDecision is null
            ? (mapObject, hero)
            : null;
    }

    private void ShowHillFort(HillFort fort, Hero hero, Player player)
    {
        var state = _session.State;
        _rows.AddChild(new Label { Text = ObjectShopText.HillFort });
        foreach (var (slot, stack) in hero.Army.Stacks)
        {
            var creature = state.Creatures.Get(stack.Creature);
            if (HillFortRules.UpgradeOf(state.Creatures, stack.Creature) is not { } upgraded)
            {
                _rows.AddChild(new Label { Text = ObjectShopText.NoUpgrade(stack, creature) });
                continue;
            }

            var button = new Button
            {
                Text = ObjectShopText.Upgrade(stack, creature, upgraded),
                Disabled = ObjectShopRules.CheckUpgrade(state, hero, slot) is not null,
            }.WithCost(HillFortRules.Cost(state.Creatures, stack));
            var at = slot;
            button.Pressed += () => Run(new UpgradeAtHillFortCommand(player.Id, fort.Id, at));
            _rows.AddChild(button);
        }
    }

    private void ShowFactory(WarMachineFactory factory, Hero hero, Player player)
    {
        var state = _session.State;
        _rows.AddChild(new Label { Text = ObjectShopText.Factory });
        foreach (var slot in Enum.GetValues<WarMachineSlot>())
        {
            var owned = hero.WarMachines.Contains(slot);
            var button = new Button
            {
                Text = ObjectShopText.Machine(TownRules.WarMachineName(state, hero, slot), owned),
                Disabled = ObjectShopRules.CheckBuyMachine(state, hero, slot) is not null,
            }.WithMachineIcon(state, hero, slot);
            if (!owned)
            {
                button.WithCost(WarMachines.Cost(slot));
            }

            var which = slot;
            button.Pressed += () => Run(new BuyWarMachineAtFactoryCommand(player.Id, factory.Id, which));
            _rows.AddChild(button);
        }
    }

    private void ShowMerchant(ArtifactMerchant merchant, Hero hero, Player player)
    {
        var state = _session.State;
        _rows.AddChild(new Label { Text = ObjectShopText.Merchant });
        for (var slot = 0; slot < merchant.Stock.Count; slot++)
        {
            if (merchant.Stock[slot] is not { } id)
            {
                _rows.AddChild(new Label { Text = ObjectShopText.Sold });
                continue;
            }

            var artifact = state.Artifacts.Get(id);
            var button = new Button
            {
                Text = ObjectShopText.Artifact(artifact),
                Disabled = ObjectShopRules.CheckBuyArtifact(state, hero, merchant, slot) is not null,
            }.WithCost(ArtifactMerchantRules.Price(artifact));
            var at = slot;
            button.Pressed += () => Run(new BuyArtifactCommand(player.Id, merchant.Id, at));
            _rows.AddChild(button);
        }
    }

    private void ShowCamp(RefugeeCamp camp, Hero hero, Player player)
    {
        var state = _session.State;
        if (camp.Creature is not { } id || camp.Available == 0)
        {
            _rows.AddChild(new Label { Text = ObjectShopText.NoRefugees });
            return;
        }

        var creature = state.Creatures.Get(id);
        var count = TownRules.MaxAffordable(player.Resources, creature.Cost, camp.Available);
        _rows.AddChild(ResourceIcons.CostLine(ObjectShopText.Refugees(camp, creature), creature.Cost, ObjectShopText.Each));
        var button = new Button { Text = ObjectShopText.Hire(count), Disabled = ObjectShopRules.CheckRecruitRefugees(state, hero, camp, count) is not null };
        if (count > 0)
        {
            button.WithCost(creature.Cost * count);
        }

        button.Pressed += () => Run(new RecruitAtRefugeeCampCommand(player.Id, camp.Id, count));
        _rows.AddChild(button);
    }

    private void ShowAltar(SacrificialAltar altar, Hero hero)
    {
        var state = _session.State;
        var player = hero.Owner;
        var kind = SacrificeRules.For(ProgressionService.TownOf(state, hero));
        if (kind == SacrificeKind.None)
        {
            _rows.AddChild(new Label { Text = ObjectShopText.NothingToSacrifice(hero) });
            return;
        }

        if (kind.HasFlag(SacrificeKind.Creatures))
        {
            foreach (var (slot, stack) in hero.Army.Stacks)
            {
                var button = new Button { Text = ObjectShopText.Sacrifice(stack, state.Creatures.Get(stack.Creature)) };
                var at = slot;
                var count = stack.Count;
                button.Pressed += () => Run(new SacrificeCreaturesCommand(player, altar.Id, at, count));
                _rows.AddChild(button);
            }
        }

        if (kind.HasFlag(SacrificeKind.Artifacts))
        {
            foreach (var id in hero.Artifacts.Backpack.Concat(hero.Artifacts.AllWorn.Select(w => w.Id)).ToList())
            {
                var button = new Button { Text = ObjectShopText.Sacrifice(state.Artifacts.Get(id)) };
                button.Pressed += () => Run(new SacrificeArtifactCommand(player, altar.Id, id));
                _rows.AddChild(button);
            }
        }
    }

    private void ShowTavern(MapTavern tavern, Hero hero, Player player)
    {
        var state = _session.State;
        _rows.AddChild(new Label { Text = ObjectShopText.Tavern });
        if (TavernRules.Rumour(state, player.Id) is { } rumour)
        {
            _rows.AddChild(new Label { Text = ObjectShopText.Rumour(rumour), AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(UiTheme.ScreenTextWidth, 0) });
        }

        foreach (var offer in MapTavernRules.Offers(state, tavern))
        {
            var refusal = ObjectShopRules.CheckHire(state, hero, tavern, offer.Id);
            var button = new Button
            {
                Text = ObjectShopText.Offer(offer),
                Disabled = refusal is not null,
                TooltipText = refusal ?? "",
            }.WithCost(TavernRules.HeroCost);
            var id = offer.Id;
            button.Pressed += () => Run(new HireAtMapTavernCommand(player.Id, tavern.Id, id));
            _rows.AddChild(button);
        }
    }

    private void ShowGarrison(MapGarrison garrison, Hero hero, Player player)
    {
        var state = _session.State;
        if (ObjectShopRules.CheckGarrisonOwner(garrison, player.Id) is { } notTheOwner)
        {
            _rows.AddChild(new Label { Text = notTheOwner });
            return;
        }

        _rows.AddChild(new Label { Text = ObjectShopText.GarrisonArmy(hero) });
        AddStacks(hero.Army, toGarrison: true);
        _rows.AddChild(new Label { Text = ObjectShopText.GarrisonTroops });
        AddStacks(garrison.Troops, toGarrison: false);

        void AddStacks(Core.Domain.Armies.Army from, bool toGarrison)
        {
            foreach (var (slot, stack) in from.Stacks)
            {
                var button = new Button
                {
                    Text = ObjectShopText.MoveStack(stack, state.Creatures.Get(stack.Creature), toGarrison),
                    Disabled = ObjectShopRules.CheckMoveGarrisonStack(hero, garrison, slot, toGarrison) is not null,
                };
                var at = slot;
                button.Pressed += () => Run(new MoveGarrisonStackCommand(player.Id, garrison.Id, at, toGarrison));
                _rows.AddChild(button);
            }
        }
    }

    /// <summary>A University's or War Academy's lessons for the hero (ADR-139); learned ones and new groups past the limit are shown disabled.</summary>
    private void ShowSchool(SkillSchool school, Hero hero, Player player)
    {
        var state = _session.State;
        var lessons = SkillSchoolRules.LessonsOf(school, hero.Id);
        _rows.AddChild(lessons.Count == 0
            ? new Label { Text = ObjectShopText.NothingToTeach(hero) }
            : ResourceIcons.CostLine(ObjectShopText.Lessons(school), SkillSchoolRules.Price, ObjectShopText.ALesson));
        foreach (var lesson in lessons)
        {
            var button = new Button
            {
                Text = ObjectShopText.Lesson(hero, lesson),
                Disabled = ObjectShopRules.CheckLesson(state, hero, school, lesson.Skill) is not null,
                TooltipText = BuiltInSkills.Get(lesson.Skill).Description,
            };
            var id = lesson.Skill;
            button.Pressed += () => Run(new TakeLessonCommand(player.Id, school.Id, id));
            _rows.AddChild(button);
        }
    }

    private void Run(GameCommand command) => _status.Text = ObjectShopText.Status(_session.Execute(command));
}
