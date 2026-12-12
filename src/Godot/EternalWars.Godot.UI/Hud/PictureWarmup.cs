using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Towns;
using EternalWars.Core.Domain.Turns;
using EternalWars.Godot.Shared.Map;
using Godot;

namespace EternalWars.Godot.UI.Hud;

/// <summary>
/// The pictures the HUD shows of every person at this screen (a hot-seat game, ADR-531): their heroes' portraits in the hero list and on the
/// hero card, their armies' creatures in the army strip, their towns' pictures in the town list and their crests on the turn banner. Each is
/// read, scaled and cached (<see cref="HeroIcons"/>, <see cref="CreatureIcons"/>, <see cref="TownPictures"/>, <see cref="Heraldry"/>) from the
/// frame after the first one drawn, a few milliseconds' work a frame, so a turn handed to the next person does not read them; then it frees
/// itself. Nothing is shown.
/// </summary>
internal sealed partial class PictureWarmup : Node
{
    /// <summary>The work a frame, in microseconds: a picture may run past it.</summary>
    private const ulong Budget = 4000;

    private GameState _state = null!;
    private MapViewContext _context = null!;
    private IEnumerator<int>? _steps;
    private ulong _boundFrame;

    public void Bind(GameState state, MapViewContext context)
    {
        (_state, _context) = (state, context);
        Name = "PictureWarmup";
        _boundFrame = Engine.GetProcessFrames();
    }

    public override void _Process(double delta)
    {
        if (Engine.GetProcessFrames() <= _boundFrame + 1)
        {
            return;
        }

        _steps ??= Steps().GetEnumerator();
        var until = Time.GetTicksUsec() + Budget;
        do
        {
            if (!_steps.MoveNext())
            {
                _steps.Dispose();
                SetProcess(false);
                QueueFree();
                return;
            }
        }
        while (Time.GetTicksUsec() < until);
    }

    private IEnumerable<int> Steps()
    {
        foreach (var player in _state.Players.Where(p => _context.PlaysHere(p.Id)).ToList())
        {
            _ = Heraldry.Crest(TurnBanner.CrestOf(_state, player), TurnBannerPanel.CrestSize);
            yield return 0;
            foreach (var town in TownListPanel.TownsOf(_state, player.Id))
            {
                _ = TownPictures.Of(town.TownType, village: town.Level(BuiltInBuildings.Fort) == 0);
                yield return 0;
            }

            foreach (var hero in _state.HeroesOf(player.Id).ToList())
            {
                var card = HeroCard.Of(hero);
                _ = HeroIcons.PortraitOrPlaceholder(card.Portrait, hero.Name, HeroListPanel.PortraitSize);
                yield return 0;
                _ = HeroIcons.PortraitOrPlaceholder(card.Portrait, card.Name, SelectedHeroCard.PortraitSize);
                yield return 0;
                foreach (var stack in card.Slots)
                {
                    if (stack is not null)
                    {
                        _ = CreatureIcons.Get(stack.Creature.Value, ArmyStrip.PictureSize);
                        yield return 0;
                    }
                }
            }
        }
    }
}
