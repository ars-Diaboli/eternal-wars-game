using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Presentation;
using EternalWars.Core.Events;
using EternalWars.Godot.Shared.Audio;
using EternalWars.Godot.Shared.Events;
using EternalWars.Godot.Shared.Map;
using Godot;

namespace EternalWars.Game;

/// <summary>
/// The game's sound (ADR-486): the audio director on the app's root for the app's life, the menu's music, every button's click; and for each
/// game shown, the cues of the rules' events it hears, the music of the screen shown (the map, the underground, a town, a battle, the end) and
/// the ambient loops of the ground under the camera, with the week's dusk.
/// </summary>
/// <remarks>
/// Heard on the map: a step where the viewer sees it; what the player at this screen does in its turn (and what the shown turn does, watching
/// a replay); the start of a day, a week, a turn of its own; the game's end. A battle's cues come from the battle scene as its steps play, so
/// they sound with the animation; quick combat and the instant speed play none.
/// </remarks>
internal sealed class AudioComposer(GameParts parts)
{
    /// <summary>How far from the camera's point a step is still heard, in tiles (it fades out towards there).</summary>
    private const float Hearing = 14f;

    /// <summary>The director on the root, the settings' volumes, the buttons' clicks and the menu's music.</summary>
    public void Start()
    {
        var audio = parts.Audio;
        parts.Root.AddChild(audio);
        audio.Apply(parts.AudioSettings);
        audio.ListenToButtons();
        audio.Mood = MusicMood.Menu;
    }

    /// <summary>The sounds of the game just begun, until it is left.</summary>
    public void Follow()
    {
        var game = parts.Game!;
        var audio = parts.Audio;
        var session = parts.Session;
        game.SubscribeWhileInTree<IEvent>(session.Events, Heard);
        parts.Battle.Played += e => Cue(e, battle: true);
        parts.Battle.Opened += () => audio.Mood = MusicMood.Battle;
        parts.Battle.Closed += () => audio.Mood = EndMood() ?? MapMood(); // a battle that ended the game: its result's music under the result screen
        var townScreen = parts.Hud.TownScreen;
        townScreen.VisibilityChanged += () =>
        {
            if (session.State.Outcome is null && !parts.Battle.IsOpen)
            {
                audio.Mood = townScreen.Visible ? MusicMood.Town : MapMood();
            }
        };
        parts.Context.LevelChanged += () =>
        {
            if (audio.Mood is MusicMood.Adventure or MusicMood.Underground)
            {
                audio.Mood = MapMood();
            }
        };
        audio.Surroundings = Surroundings;
        audio.Mood = parts.Battle.IsOpen ? MusicMood.Battle : MapMood();
        if (session.State.Map.Levels > 1)
        {
            audio.Prepare(MapMood() == MusicMood.Adventure ? MusicMood.Underground : MusicMood.Adventure); // the other level's, read before it is shown (ADR-531)
        }
        game.TreeExiting += () =>
        {
            if (parts.Game is { } current && current != game)
            {
                return; // freed at the end of the frame a new game began in ("Play again", a replay's seek): the new game's sounds stay
            }

            audio.Surroundings = null;
            audio.Mood = MusicMood.Menu;
        };
    }

    /// <summary>The volumes changed in the menu: applied at once.</summary>
    public void Apply() => parts.Audio.Apply(parts.AudioSettings);

    private MusicMood MapMood() => parts.Context.Level > 0 ? MusicMood.Underground : MusicMood.Adventure;

    /// <summary>Victory or defeat once the game has ended, for this computer's players; null while it goes on.</summary>
    private MusicMood? EndMood() => parts.Session.State.Outcome is { } outcome
        ? outcome.Winners.Any(parts.Context.PlaysHere) ? MusicMood.Victory : MusicMood.Defeat
        : null;

    /// <summary>A rules event, heard on the map when the player here sees it or does it; battles' events come from the scene instead.</summary>
    private void Heard(IEvent e)
    {
        if (e is GameEnded ended)
        {
            Cue(e, battle: false);
            if (!parts.Battle.IsOpen) // a battle that ended it plays on: its closing turns to the result's music
            {
                parts.Audio.Mood = ended.Winners.Any(parts.Context.PlaysHere) ? MusicMood.Victory : MusicMood.Defeat;
            }

            return;
        }

        if (e is HeroMoved moved)
        {
            // Heard only where it is seen: in sight, and not a hero the viewer cannot see there (Veil III, ADR-120).
            if (parts.Context.Shows(Core.Domain.Editing.MapLayer.Heroes) && moved.To.Level == parts.Context.Level && parts.Context.IsInSight(moved.To)
                && parts.Session.State.FindHero(moved.Hero) is { } walker && parts.Context.CanSee(walker))
            {
                var offset = MapSpace.ToWorld(moved.To) - parts.Camera.Target;
                var distance = new Vector2(offset.X, offset.Z).Length() / MapSpace.TileSize;
                if (distance < Hearing)
                {
                    Cue(e, battle: false, volumeDb: -6f - (12f * distance / Hearing));
                }
            }

            return;
        }

        var state = parts.Session.State;
        var ours = e is DayStarted or WeekStarted or TurnStarted || (parts.Session.InShownTurn && (parts.Context.PlaysHere(state.CurrentPlayer.Id) || !parts.Playing));
        if (ours)
        {
            Cue(e, battle: false);
        }
    }

    private void Cue(IEvent e, bool battle, float volumeDb = 0f)
    {
        if (SoundCues.Of(e, parts.Session.State, parts.Context.PlaysHere) is { } cue && SoundCues.IsBattle(cue) == battle)
        {
            parts.Audio.Play(cue, volumeDb);
        }
    }

    /// <summary>The ground under the camera and the day's dusk, while the map is shown (not under a battle or a town).</summary>
    private (TerrainMix Mix, float Dusk)? Surroundings()
    {
        if (!GodotObject.IsInstanceValid(parts.Camera) || parts.Battle.IsOpen || parts.Hud.TownScreen.Visible)
        {
            return null;
        }

        var focus = parts.Camera.Target / MapSpace.TileSize;
        var mix = TerrainMix.Around(parts.Session.State.Map, parts.Context.Level, focus.X, focus.Z, known: parts.Context.IsExplored);
        var dusk = parts.Context.Level > 0 ? 0f : WeekLight.Of(parts.Session.State.Date).Dusk;
        return (mix, dusk);
    }
}
