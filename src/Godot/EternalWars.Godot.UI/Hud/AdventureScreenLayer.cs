using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Magic;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Towns;
using EternalWars.Godot.Shared.Cameras;
using EternalWars.Godot.Shared.Map;
using Godot;

namespace EternalWars.Godot.UI.Hud;

/// <summary>
/// The adventure HUD's full-screen panels and the windows over the map, on a layer above the HUD (ADR-050): the town screen (ADR-246,
/// ADR-296), the hero screen and, while playing, the exchange screen (ADR-153, ADR-407), the
/// intel window, the dwelling, marketplace and service screens, the Thieves' Guild, the kingdom overview, the quest log, the puzzle map and
/// the spell book (ADR-210). It opens the screen of an object a hero of this screen's player visits (<see cref="OpenVisited"/>).
/// </summary>
internal sealed partial class AdventureScreenLayer : CanvasLayer
{
    private GameSession _session = null!;
    private MapViewContext _context = null!;
    private AdventureWorldView _world = null!;
    private StrategyCamera _camera = null!;
    private Action<string> _announce = null!;
    private DwellingPanel _dwellingScreen = null!;
    private MarketplacePanel _marketScreen = null!;
    private ObjectServicePanel _serviceScreen = null!;
    private ThievesGuildPanel _guildScreen = null!;
    private AdventureIntelPanel _intelScreen = null!;
    private SpellBookPanel _spellBook = null!;
    private ExchangeScreenPanel? _exchangeScreen; // the exchange screen, while playing (not in the replay viewer)

    public AdventureScreenLayer()
    {
        Name = "TownScreen";
        Layer = 1;
    }

    /// <summary>An adventure spell was armed on the hero screen or in the spell book and waits for its cell.</summary>
    public event Action<HeroId, string>? SpellAimed;

    public TownScreen.TownScreenPanel TownScreen { get; private set; } = null!;

    public HeroScreenPanel HeroScreen { get; private set; } = null!;

    public KingdomOverviewPanel KingdomScreen { get; private set; } = null!;

    public QuestLogPanel QuestScreen { get; private set; } = null!;

    public PuzzleMapPanel PuzzleScreen { get; private set; } = null!;

    /// <summary>The screens that cover the map and stop short of the top and status bars: town, hero, exchange.</summary>
    public IReadOnlyList<Control> FullScreens => _fullScreens;

    private readonly List<Control> _fullScreens = [];

    /// <summary>
    /// The "Layout" tab's mirror (ADR-313): the hero screen's columns and bottom row run the other way (ADR-460). The exchange screen keeps the
    /// hero who moved on the left either way.
    /// </summary>
    public bool Mirrored
    {
        set
        {
            HeroScreen.Mirrored = value;
        }
    }

    /// <summary>A full-screen panel covers the map and takes the input (Escape closes it); the Thieves' Guild and the intel window do not count.</summary>
    public bool IsScreenOpen => TownScreen.Visible || HeroScreen.Visible || _dwellingScreen.Visible || _marketScreen.Visible || _serviceScreen.Visible
        || KingdomScreen.Visible || QuestScreen.Visible || PuzzleScreen.Visible;

    /// <summary>
    /// A window stands over the map: a full-screen panel, or the Thieves' Guild, the intel window or the spell book, beside which the map still
    /// takes the input.
    /// </summary>
    public bool IsMapCovered => IsScreenOpen || _guildScreen.Visible || _intelScreen.Visible || _spellBook.Visible;

    /// <summary>
    /// Builds the panels for <paramref name="session"/>; the town screen and the quest log move <paramref name="camera"/>.
    /// <paramref name="announce"/> takes the status line's messages, <paramref name="menuOpen"/> says whether the app's game menu is open over
    /// the screens. In the replay viewer (<paramref name="playing"/> false) there is no exchange screen.
    /// </summary>
    public void Bind(
        GameSession session, MapViewContext context, AdventureWorldView world, StrategyCamera camera, bool playing, Action<string> announce,
        Func<bool> menuOpen)
    {
        (_session, _context, _world, _camera, _announce) = (session, context, world, camera, announce);

        // The town screen covers the map and the HUD (ADR-050); a hero stepping into an own town opens it.
        TownScreen = new TownScreen.TownScreenPanel();
        AddChild(TownScreen);
        TownScreen.HeroRequested += hero => HeroScreen.Open(hero);
        TownScreen.SwitchRequested += ShowTown;
        TownScreen.Bind(session);
        TownScreen.Announce = announce;
        var heroScreen = new HeroScreenPanel();
        HeroScreen = heroScreen;
        AddChild(heroScreen);
        HeroScreen.Bind(session);
        _fullScreens.AddRange([TownScreen, heroScreen]);
        if (playing)
        {
            AddExchange(menuOpen);
        }

        HeroScreen.AdventureSpellArmed += Aimed;
        AddIntel();
        AddObjectScreens();
        TownScreen.IsCovered = () => HeroScreen.Visible || _marketScreen.Visible || _guildScreen.Visible || _exchangeScreen?.Visible == true;
        heroScreen.IsCovered = () => _intelScreen.Visible || menuOpen(); // the ledger reopened over it, the game menu
        heroScreen.Announce = announce;

        MoveChild(_guildScreen, -1); // the guild opens over the town screen's windows
        AddOverviews();
        AddSpellBook();
        MoveChild(_intelScreen, -1); // the ledger and the town open over the book
    }

    /// <summary>
    /// Two own heroes met: the exchange screen covers the map like the hero screen (ADR-153). It opens itself when two own heroes meet; not in
    /// the replay viewer (ADR-407).
    /// </summary>
    private void AddExchange(Func<bool> menuOpen)
    {
        var exchange = new ExchangeScreenPanel();
        AddChild(exchange);
        _exchangeScreen = exchange;
        exchange.Bind(_session, _context.AfterPlayback);
        exchange.IsCovered = menuOpen;
        exchange.Announce = _announce;
        _fullScreens.Add(exchange);
    }

    /// <summary>The intel window (the ledger, a town listened to), which the hero screen reopens.</summary>
    private void AddIntel()
    {
        _intelScreen = new AdventureIntelPanel();
        AddChild(_intelScreen);
        _intelScreen.Bind(_session);
        _intelScreen.ShowRequested += ShowPosition;
        HeroScreen.LedgerReopened += ShowLedger;
        HeroScreen.EavesdropReopened += (hero, town) =>
        {
            if (_session.State.FindObject(town) is Town listened)
            {
                HeroScreen.Close();
                ShowEavesdrop(hero, listened);
            }
        };
    }

    /// <summary>The dwelling, marketplace and service screens and the Thieves' Guild.</summary>
    private void AddObjectScreens()
    {
        _dwellingScreen = new DwellingPanel();
        AddChild(_dwellingScreen);
        _dwellingScreen.Bind(_session);
        _marketScreen = new MarketplacePanel();
        AddChild(_marketScreen);
        _marketScreen.Bind(_session);
        _serviceScreen = new ObjectServicePanel();
        AddChild(_serviceScreen);
        _serviceScreen.Bind(_session);
        _guildScreen = new ThievesGuildPanel();
        AddChild(_guildScreen);
        _guildScreen.Bind(_session);
        TownScreen.ThievesGuildRequested += () => _guildScreen.Open(_session.State.CurrentPlayer.Id);
    }

    /// <summary>The kingdom overview, the quest log (its entries move the camera) and the puzzle map.</summary>
    private void AddOverviews()
    {
        KingdomScreen = new KingdomOverviewPanel();
        AddChild(KingdomScreen);
        KingdomScreen.Bind(_session);
        QuestScreen = new QuestLogPanel();
        AddChild(QuestScreen);
        QuestScreen.Bind(_session);
        QuestScreen.ShowRequested += ShowPosition;
        PuzzleScreen = new PuzzleMapPanel();
        AddChild(PuzzleScreen);
        PuzzleScreen.Bind(_session);
    }

    private void ShowPosition(MapPosition position)
    {
        CloseAll();
        _context.SetLevel(position.Level);
        _camera.FocusOn(MapSpace.ToWorld(position));
    }

    /// <summary>The selected hero's spell book (ADR-210): its adventure spells are cast as from the hero screen.</summary>
    private void AddSpellBook()
    {
        _spellBook = new SpellBookPanel();
        AddChild(_spellBook);
        _spellBook.Bind(_session);
        _spellBook.AdventureSpellArmed += Aimed;
        _spellBook.LedgerReopened += ShowLedger;
        _spellBook.EavesdropReopened += (hero, town) =>
        {
            if (_session.State.FindObject(town) is Town listened)
            {
                _spellBook.Close();
                ShowEavesdrop(hero, listened);
            }
        };
    }

    private void Aimed(HeroId hero, string spell)
    {
        SpellAimed?.Invoke(hero, spell);
        _announce(AdventureSpellPrompt.Aim(_session.State, hero, spell));
    }

    private void ShowLedger(HeroId hero) =>
        _intelScreen.ShowLedger(AdventureIntel.Ledger(_session.State, _session.State.GetHero(hero).Owner, inTowns: true));

    private void ShowEavesdrop(HeroId hero, Town listened) =>
        _intelScreen.ShowTown(AdventureIntel.Town(_session.State, listened, _session.State.GetHero(hero).Owner));

    /// <summary>Closes the screens over the map (town, hero, dwelling, market, services, kingdom, quest log, Thieves' Guild, spell book).</summary>
    public void CloseAll()
    {
        TownScreen.Close();
        HeroScreen.Close();
        _dwellingScreen.Close();
        _marketScreen.Close();
        _serviceScreen.Close();
        KingdomScreen.Hide();
        QuestScreen.Hide();
        PuzzleScreen.Hide();
        _guildScreen.Hide();
        _spellBook.Close();
    }

    /// <summary>The town screen of an own town: the map centres on it first.</summary>
    public void ShowTown(MapObjectId id)
    {
        if (_session.State.FindObject(id) is not Town town || town.Owner != _session.State.CurrentPlayer.Id)
        {
            return;
        }

        _context.SetLevel(town.VisitPosition.Level);
        _camera.FocusOn(MapSpace.ToWorld(town.VisitPosition));
        _world.PathPreview.Clear();
        TownScreen.Open(id);
    }

    /// <summary>The hero screen of an own hero.</summary>
    public void ShowHero(HeroId? id)
    {
        if (id is not { } hero || _session.State.HeroesOf(_session.State.CurrentPlayer.Id).All(h => h.Id != hero))
        {
            _announce(Texts.Line("hud.screen-layer.no-hero"));
            return;
        }

        HeroScreen.Open(hero);
    }

    /// <summary>The town screen of the listed player's next town.</summary>
    public void OpenNextTown()
    {
        var towns = TownListPanel.TownsOf(_session.State, _context.ListedPlayer);
        if (towns.Count == 0)
        {
            _announce(Texts.Line("hud.screen-layer.no-town"));
            return;
        }

        var open = TownScreen.CurrentTown;
        var index = open is null ? -1 : towns.ToList().FindIndex(t => t.Id == open);
        ShowTown(towns[(index + 1) % towns.Count].Id);
    }

    /// <summary>The marketplace screen, reached from the player's towns.</summary>
    public void OpenMarketplace() => _marketScreen.Open();

    /// <summary>The book of <paramref name="hero"/>, an own hero, if it has one; closes the book when it is open.</summary>
    public void OpenSpellBook(Hero? hero)
    {
        if (_spellBook.Visible)
        {
            _spellBook.Close();
            return;
        }

        if (hero is null)
        {
            _announce(Texts.Line("hud.screen-layer.no-hero"));
            return;
        }

        if (!hero.HasSpellBook)
        {
            _announce(Texts.Line("hud.screen-layer.has-no-spell-book", ("hero", hero.Name)));
            return;
        }

        _spellBook.Open(hero.Id);
    }

    /// <summary>
    /// Whether the visited object has a screen of its own for a player at this screen: the marketplace, a service, a dwelling, the Den of Thieves, an
    /// own town.
    /// </summary>
    public bool HasScreen(MapObjectVisited e) =>
        _context.PlaysHere(_session.State.CurrentPlayer.Id) && _session.State.FindObject(e.Object) is { } visited
        && (visited is Marketplace or CreatureDwelling or DenOfThieves || ObjectServicePanel.Serves(visited)
            || (visited is Town town && town.Owner == _session.State.CurrentPlayer.Id));

    /// <summary>A hero visited an object with a screen of its own (<see cref="HasScreen"/>): it opens.</summary>
    public void OpenVisited(MapObjectVisited e)
    {
        if (!HasScreen(e) || _session.State.FindObject(e.Object) is not { } visited)
        {
            return;
        }

        if (visited is DenOfThieves)
        {
            _guildScreen.OpenDen(_session.State.CurrentPlayer.Id);
        }

        if (visited is Marketplace marketplace)
        {
            _marketScreen.Open(marketplace.Id);
        }

        if (ObjectServicePanel.Serves(visited))
        {
            _serviceScreen.Open(visited.Id); // Hill Fort, War Machine Factory (ADR-068)
        }

        if (visited is CreatureDwelling dwelling)
        {
            _dwellingScreen.Open(dwelling.Id); // flagged by now (the visit flagged it first); recruit from it here
        }

        if (visited is Town town)
        {
            ShowTown(town.Id);
        }
    }
}
