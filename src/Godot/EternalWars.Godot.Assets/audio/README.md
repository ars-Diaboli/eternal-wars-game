# Audio

The game's sounds (ADR-486). Until a file is here, each sound is a short stand-in made in code (`Synth`); a file dropped here replaces
it by name, with no code change. `.ogg` (preferred), `.wav` or `.mp3`. Music and ambience loop; effects play once.

## sfx/

One file per cue, named as the cue in kebab-case (`SoundCues.FileName`):

- **Adventure map**: `step`, `coins`, `pickup`, `chest`, `artifact`, `flag`, `build`, `recruit`, `level-up`, `learn`, `dig`, `teleport`,
  `map-spell`, `visit`, `hire`, `day-start`, `week-start`, `turn-start`.
- **Battle**: `battle-start`, `strike`, `shot`, `death`, `heal`, `morale`, `fire-spell`, `water-spell`, `air-spell`, `earth-spell`,
  `spell` (other schools), `resisted`, `victory`, `defeat`.
- **The game**: `game-won`, `game-lost`.
- **Screens**: `click`, `hover`, `open`, `close`, `refused`.

Keep effects short (under 2 s; a step under 0.3 s) and peak-normalised; the game sets their loudness.

## music/

One loop per mood: `menu`, `adventure`, `underground`, `town`, `battle`, `victory`, `defeat`. A mood may have several pieces, played in
turn: `adventure`, `adventure-2`, `adventure-3`, ….

## ambience/

Seamless loops, mixed by the ground round the camera: `meadow` (birds over grass), `forest`, `wind` (high and cold ground), `surf` (by
the water), `marsh`, `embers` (by lava), `cave` (underground), `crickets` (in place of the birds at dusk).

Directional loops (ADR-641) share this folder and the Ambience slider. Use mono recordings with clean loop points,
some quiet between events and room for other sounds in the mix. The game positions each recording in stereo.

| Location | File stems |
|---|---|
| Water and mills | `river`, `waterfall`, `windmill`, `water-wheel` |
| Settlements, mines and magical sites | `settlement`, `hammer`, `magic` |
| Woodland, mountains, desert and volcanic ground | `leaves`, `scree`, `sand`, `lava` |
