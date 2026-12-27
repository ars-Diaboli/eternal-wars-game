# Camera and UI

[Guide index](../presentation.md)

## Camera and UI
- **Loading and screen transitions** (ADR-642). The home menu sits against the shaded side of a Gothic cloister.
  New games show The War Council. Saved games and replays show Necropolis. Without its painting the screen is plain black.
  The bar advances at generation and world-building milestones.
  Cancel is available during generation. In Graphics, Screen transitions offers Normal, Reduced (brief fades) and
  Instant. Input is available as pages open. Hero movement and combat retain their own speed settings.
- **Camera** (ADR-022): tilted **15–30° from vertical** (more tilted zoomed in), **rotatable ±45°**, zoom, pan. It glides (ADR-485),
  easing in and out over 0.35–0.9 s by the distance, to the hero picked (Tab, the hero list, a new turn's first hero) and to what the
  shown events point at (a computer hero coming into sight, a battle's place); it jumps between levels; panning by hand stops a glide.
  Manual panning eases at both ends and wheel steps accumulate into a smooth zoom (ADR-654). The camera follows
  a fraction of explored relief at close range. Where trees cover the selected rider, the overlapping branches
  fade. The strategic view stays in focus.
- **Screenshots and cinematic view** (ADR-654). F11 hides the interface, route, selection, grid and labels.
  F8 frames the location from a lower angle, centring the courtyard at an explored town gate.
  F7 starts a four-second flyover. Use WASD, Q/E and the
  wheel to reframe. In either mode, Ctrl+1 through Ctrl+9 store views and 1 through 9 recall them for this
  viewer and level until the game closes. Esc restores the play view. F12 saves a clean PNG in
  `user://screenshots` from any adventure view. Fog and turn timers still apply. In Graphics, Cinematic
  depth of field toggles soft focus for F8 and F7 only. It starts on.
- **UI**: a HoMM-style side panel on the right, or the left when mirrored (ADR-191, ADR-309, ADR-313): the minimap in a framed panel in
  the top corner, which takes the clicks on it, and the town list in its own panel below; the hero list at the other edge; the bottom row above the
  status bar; the resources on the top bar and the calendar (date, week's event; a tournament's countdown, "Battle in 5 days", ADR-366) on
  the status bar's right end (ADR-225, ADR-309);
  full-screen town and hero screens. F10 opens Save and load, Settings (hero travel, tooltips, hints and map options),
  Sound, Layout (timeline, mirror, UI scale and panel opacity), Graphics and [Battle](battle.md#battle-screen).
- **Bottom row** (ADR-309): above the status bar, framed panels of one height: from the edge away from the minimap the selected hero's
  card and its army strip, from the minimap's edge End turn and the action buttons (mirrored with the layout). With no own hero selected
  the card and the strip are hidden and the others keep their places.
- **Hero card** (ADR-309, ADR-310): the portrait as tall as the card, the same margin to its frame all round (a click opens the hero
  screen), two thin bars beside it (movement green, experience to the next level gold; the numbers in their tooltips), then three rows:
  the level and name ("Lv 3 | Orrin"); Attack, Defence, Spell power and Knowledge; morale and luck as icons with a signed value ("+2",
  "−1") and the mana left as an icon and a number (the maximum in its tooltip), then "Hero 1/1" when the player may have only one hero (a
  tournament's, ADR-366; why in its tooltip); the card 360 px wide.
- **Army strip** (ADR-309, ADR-653). All seven slots are square when they fit beside the other controls.
  Otherwise they keep their height and narrow to a 2:3 ratio. Empty slots are dim. Each stack shows the creature portrait and a
  large count. Hovering shows its name on the status bar. A click opens the hero screen and a right click opens the creature's information window.
  If the compact strip still needs more room, its inner end fades out over the map. Hovering reveals the full strip over the
  action buttons. Where the cut would leave the strip under half its compact width (ADR-315), the action buttons move up, just above
  the place they leave (beside the minimap's panel, towards the middle, where they would cover it), and the strip takes that place; a
  list whose foot would stand under them stops above them.
- **Action buttons** (ADR-210, ADR-309, ADR-316): two rows of four square icon buttons: Move (Space), spell book (C), kingdom (K),
  quests (Q); puzzle map (P), dig (G), marketplace (M), menu (F10). The hero screen (H, the hero card) and the level switch (L, the
  minimap's caption) have no button. No labels: each one's name and key
  come from one hotkey table, which the keys also follow, and show on the status bar ("Dig [G]"); a greyed button adds why ("Move [Space]
  · Click a cell to plan a route first"). Move walks the selected hero along the route shown on the map; it is greyed with no hero, no
  route of its or no movement left today. The spell book and dig act on the selected hero and are greyed without one (the spell book also
  when the hero has none); the marketplace without a town marketplace. In the replay viewer Move and the spell book, dig and marketplace
  buttons are greyed. The spell book opens over the map ([Spell book](information-windows.md#spell-book)): the adventure spells cast from its pages, the
  battle spells and warcries explained. Show an open document with a seal for Quests (ADR-698).
- **End turn** (ADR-204, ADR-309, ADR-310) uses a 72 px hourglass centred in a square tile as tall as the bottom row.
  The tile has a single frame and no caption. Hovering shows "End turn [Z]" on the status bar.
  Seven dots mark the days of the week near the tile's edge, starting at the top and continuing clockwise.
  Past days use the player's colour, today adds a soft glow and future days are grey. The hourglass brightens under the pointer,
  dims during another player's turn and is absent from the replay viewer. If a hero can still move, clicking the hourglass or
  pressing Z opens a centred question such as "Mara and Aldric can still move. End the turn?" Choose End the turn or Cancel.
  Z or Enter confirms, and a new turn closes the question.
- **Top bar** (ADR-309): the six resources (short amounts past 6 digits for gold and 4 for the others, the full one in the tooltip) in the
  top corner away from the minimap, within the status bar's 16:9 width, on a layer over the full-screen panels. The town, hero and exchange
  screens stop short of it. While any of them is open, both the top and status bars span the full viewport.
- **Status bar** (ADR-186, ADR-204, ADR-309): a narrow stripe along the bottom of the adventure map, as wide as the screen up to 16:9 and a
  centred 16:9 width on a wider screen. The battle and pre-game screens use the same width. Windows over
  a screen use that screen's bar; the map editor keeps pop-up tooltips. On the left the subject: the icon and name of what the pointer is
  over (a HUD control's icon and label, a town building's name, the hero, object or ground under it on the map), then a divider and the
  detail: the subject's description while the pointer is over it (a control's tooltip, a building's state, what a map object gives, as
  "+2 ore a day" or to its owner "Yours: +2 ore a day", "Owner: Red" for another player's hero, town or garrison, a remembered object's
  "Last seen on Day 3"), else the latest message; the hotkey hints are the first. A control with nothing to add shows its name alone,
  without the divider (ADR-757). The detail is always one line (a description's line breaks become " · "). While the bar shows, a short tooltip (up to
  three lines and 120 characters after translation) appears there alone, including on artifacts. Longer tips keep their pop-ups.
  When another player takes the screen in hot-seat, the hover text, the hover card and the messages about the last player's moves go.
  News shows only to the players it is for, and waits for those who do not have the screen: a lost town for its old and new owner, a lost
  hero for its owner and whoever's turn it was, and a player's defeat or an autosave that failed for everyone. The line of a
  town that fell with the hero in its garrison names the hero too.
  For lengthy descriptions with a sheet, the bar gives the inspection gesture (ADR-506, ADR-685). On the
  adventure map the calendar is on the right (ADR-225). On the adventure map the menu is one of the action buttons; in battle the
  "Menu [F10]" button stands on the bar's right end, and before a game and in the replay viewer's battles in the bottom right corner. In
  the replay viewer the bar stands above the viewer's bar. What it says in battle is in the [battle screen](battle.md#battle-screen).
- **Icon buttons** follow [Compact controls](controls-and-navigation.md#compact-controls). Use square buttons with 48 px icons in bars and panels,
  36 px in the adventure and battle action grids and 32 px in rows, window headers and the replay viewer's bar.
  Replay actions include Play/Pause, Next turn, Next day, Skip to the result and Play from here (ADR-309).
  Keep playback beside speed. Use a pennant for Next turn, a sunrise for Next day and a branch beside
  “Play from here” (ADR-698). Make it clear before activation, including by keyboard and controller, that
  this starts a separate game and preserves the replay.
  Play/Pause shows the action available on the next press. The square close “×” sits at the top right and matches
  its row's button height or a text button's height beside a title alone (ADR-225). A button whose icon is missing
  keeps its text. Window footer actions (OK, Accept, Start, Back, Close, Save, Load) sit at the right of their row
  and fit a small icon followed by their text.
- **Turn banner and timer** (ADR-091, ADR-309): "<Player>'s turn" with the player's crest (its first town's faction) on the player's
  colour at the top centre. With one person at the game it shows for 3 s when that person's turn starts, and not in the computer's
  turns; in hot-seat and LAN games it stays while every turn lasts ("Everyone's turn" on a simultaneous day). The replay viewer has none.
  A timed game's clock is a pill just under it, over the map and the battle: the time left ("1:05"), white above a minute and red from
  it down, "0:30 stopped during the battle", "Time is up: the turn ends as soon as it can"; each warning ("1 minute left!") shows 3 s
  in a red ribbon under the pill.
- **Minimap** (ADR-309, ADR-633). Shaded terrain, wooded areas, rock ridges and shorelines show the shape of the level.
  Roads and rivers join across tiles, with the road drawn as a bridge at crossings. Unexplored ground is dark and textured.
  With refog, terrain and sites outside sight fade to muted colours. Enemy heroes
  disappear when the player loses sight of them.
  - Castles and pennants use player colours. Gold rings mark selected heroes. A mine shows its resource inside its owner's
    rim, ivory for neutral. Crossed swords mark guards, including a small badge on guarded mines. Violet spirals mark portals
    and turquoise stairs mark underground gates. Small decorations have no pins.
  - A plus on a symbol means more sites or heroes share its space. Selected heroes take priority, then visible symbols
    before remembered ones. A light line with dark edging and gold corners follows the camera within the map borders.
  - Under the map, on one line, the level
  caption ("Surface" or "Underground" with that level's icon; a click switches level; not on one-level maps), then Zoom in and Zoom out,
  which zoom the camera as the wheel does. Left-click the minimap to centre the view on the point under the pointer.
  Hold and drag to pan smoothly, even within a tile. The map fills its sunk slot up to the slot's rim
  (ADR-316); its longer side is 320 px, less on a low screen so that the minimap's panel takes at most a third of the screen's height
  (never under 140 px).
- **Hero list** (ADR-309): at the edge away from the minimap, down on the bottom row (above the hero card) and growing up to the top bar, one entry per hero and growing with them, no heading:
  the portrait, as tall as a town's picture in the town list (ADR-553; a lettered placeholder while a hero has none), then two thin upright bars, movement left (green) and mana (blue); the
  selected hero's entry framed in the player's colour. Hovering one puts the name on the status bar and a card beside the list, towards
  the middle: name and level, movement and mana as numbers, the four stats, the army's seven slots. The selected hero has no such card,
  as the bottom row shows all of it (ADR-757). A click selects the hero. More heroes than
  the edge holds scroll with the wheel. In a computer's turn the lists and the resources stay the person's, never the computer's.
- **Town list** (ADR-309, ADR-313): its own panel on the minimap's side, the hero list's twin: down on the bottom row (above End turn
  and the actions) and growing up to the minimap's panel, one entry per town and growing with them, no heading and no text; more towns
  than the room holds scroll with the wheel. An entry is the town's picture filling it, a wide painted view of its town type, walled or, without a fort, a village (the faction's crest while a picture is missing), the governor's portrait in the top corner and the build mark in the
  bottom one: a hammer on a stone while the town can build today, a green check mark once it has built today (ADR-553); a keep with a laurel wreath instead when
  nothing is left to build: every building at its last level and every dwelling line built out or closed by the 7-of-9 rule (ADR-030),
  the Grail building and a second Capitol not counted. The name and the build state go to the status bar on hover; a click centres the
  map on the town and opens its screen.
- **Route** (ADR-581) uses rising green wisps for today. Later days alternate dimmer red and ivory, starting with red tomorrow.
  A larger wisp marks a plain destination. A red cross marks an explored blocked tile, an amber exclamation mark an attack,
  and a turquoise star a visit, pickup, town entry or friendly meeting. The arcs rotate parallel to the terrain.
  The status bar shows travel days and movement left on arrival. The selected rider stays lit in shadow and
  shows an animated effect in its owner's colour (ADR-595). The hero's home town determines the shape.
  Haven and Necropolis share rising light reeds, Sylvan and Dungeon share branching ley lines, Academy
  and Inferno share ghost embers, Stronghold and Bestiary share drifting frost breath, and Conflux
  and Dragon Utopia share starfall. Heroes without a recognised town use light reeds.
  A collected pile stays on the map until the walking hero reaches it.
- **Heraldry** (ADR-211): each town type has a crest (its figure on a painted shield). It stands before the faction's name wherever the
  UI names one: the town list, the town and hero screens' titles, the kingdom overview, the tavern's sheet, the new-game screen's
  factions, the leaderboard and the map editor's faction choices.
- **Cursors** (ADR-204, [cursor-prompts.md](../../content/prompts/cursor-prompts.md)). Menus and panels use an arrow. On the adventure map
  the horse shows a reachable destination, with a day badge for longer journeys. Selection, visits, exchange, attacks, towns, spells
  and blocked cells have contextual cursors. The destination marker has no extra floating action icon.
  In battle, a sword (melee), a bow or a broken arrow (a shot dealing half or less; a shot that loses damage carries the share
  it keeps on the same small plate, as a fraction in lowest terms: 7/8, 1/2, 7/16 with Darkness; ADR-553), a wand or a ring (one-target or area
  spell), a boulder (the controlled siege engine), a boot, wing or portal (walk, fly, teleport), and a blocked sign. Over an enemy the
  pointer's place round the target's centre (eight 45° sectors) picks the side to strike from, one of eight; the sword points that way and the cells the
  attacker would stand on are highlighted; an unreachable side gives way to the nearest reachable one. Still images drawn at 64 px, shown at 43 px (the arrow, the hourglass and the
  blocked sign at 32 px); while an image is missing the nearest system cursor stands in (arrow, hand, cross, forbidden, busy). Controls show the arrow.
- **Adventure cards** (ADR-687) use a shared illustration, subject and labelled consequences. A required choice keeps all offers
  available for comparison. Make each consequence row selectable, with the choice and effect together (ADR-699).
  Keep the selected row visibly pressed and use a separate Confirm action. The player can change the selection
  freely before submitting. Long lists scroll.
  A full army confirms its checked stacks with Keep. Messages and dialogues require acknowledgement with OK after the last line.
  Battles and hero exchanges keep their own controls.
- **Notice cards** (ADR-754) report an artifact, a full backpack, a refusal, a sign or message, a site that changes the hero
  (skills, spells, keys, movement), a plundered creature bank, a quest, the new week and a defeat.
- **Without a card** (ADR-754, ADR-762) a visit is a line on the status bar ("Orrin collects 500 gold."), and the hero can walk on at once:
  resources (a pile, a campfire, a windmill), a site with nothing left, a mine flagged, what a lookout or a bought map reveals, and
  what an own town's unique building gives the hero. A flagged dwelling has that line too, then its own screen.
  Lines of the same moment stand together, the same words once. They come behind news still on the bar, and wait like it for a
  player who does not have the screen.
- **When a window opens** (ADR-754). A card, a question, the exchange screen, quick combat's question, a visited object's screen and the
  result of the game open when the hero has walked there, never on the click. The status bar's line comes at the same moment.
  The battle scene opens as the player's hero takes the step into the enemy (ADR-761). A computer hero's attack that the player
  [sees](battle.md#battle-screen) still opens it before that hero's walk has been shown.
  From the step that brings a card or a question until it is answered the map takes no command: no step, click on the map, HUD button,
  hotkey or End turn, and the cursor is the plain arrow. So no second window opens over the first. Zoom, camera movement and the game
  menu (F10) still work. Before that step the player can still send the hero
  [somewhere else](controls-and-navigation.md#moving-a-hero).
  A visit's required decision comes first, then its cards one after another, then the object's screen.
  Continue has the focus: Enter, Space, the controller's A or Escape closes a card. Handover hides a player's cards until their next turn.
  The map dims behind a card, a question, End turn's question and the LAN pause card.
  The pause card stands in the middle with "Game paused", why,
  and on the host "Computer plays <colour>" buttons; no Resume.
- **Hover card** (ADR-309, ADR-755): resting the pointer for a moment on another player's mine, dwelling or provider shows a small card
  beside it with the name and the owner, without a picture, while the status bar says what it gives. An object that another player held when it
  was last seen has the same card, while the status bar gives the day. Nothing else has a card, and none shows over a HUD control or
  while the map is dimmed. The status bar has the name and its description at once.
- **LAN chat** (ADR-194, ADR-309, ADR-313): over the map between the minimap's panel and the town list when there is room for it, else
  beside the minimap's panel towards the middle; over a battle, see the [battle screen](battle.md#battle-screen).
- **Language** (ADR-496, ADR-773): English by default, French, German, Italian, Russian and Spanish, each by its own name. The picker, a
  globe beside a list, stands above the tabs of the settings window, before a game and during one, where a player who cannot read the
  screen finds it. The whole game is translated, with the names and stories of its creatures, buildings, spells, artifacts, heroes and
  maps; what a player or a map's author wrote stays as written, except a name that is also the game's own (a town called "Haven"). Builds for testing also offer "Pseudo (testing)", which accents and
  lengthens every line of the text tables, to find text that is not in them and layouts too tight. Kept
  in `settings.json`; the map editor uses the same setting. The map's and the battle's HUD and the menu itself change at once, as do an open window's fixed labels, buttons and
  tabs; its other lines change when it is next opened, and the battle log keeps the lines it has. On a LAN each computer reads the host's
  refusals and notices in its own language.
- **Window mode** (ADR-186). The game starts in a 1920 × 1080 window by default. In the game and map editor,
  use Settings or Alt+Enter to switch between Windowed and borderless Fullscreen at the screen's own size.
  The mode applies immediately and is saved in `settings.json` for the next launch.
- **Icons and Cursors** (ADR-421, ADR-700). Graphics → Icons offers **Aluminium** (the default, with small
  beige details), **Beige** (the inverse on command icons and Hall symbols) and **Coloured** (painted variants
  where available). Keep the same outline, proportions and meaning across finishes. Use the
  [shared accent](controls-and-navigation.md#compact-controls) for the sand, coin, seal or other distinguishing detail.
  Cursors have independent Aluminium and Coloured choices. Both preferences live in `settings.json`.
  Cursors change immediately. Icons update as screens reopen, including the full HUD on restart.
- **Layout** (ADR-118, ADR-156, ADR-309): the "Layout" tab sets the battle's timeline (in the bottom row, the default, or at the top) and the adventure map's HUD:
  the default arrangement or its mirror, left and right swapped. The change shows at once and is kept in `settings.json` with the speeds,
  not in saves. An older saved layout loads as the default or its mirror, whichever side its HUD stood on. The Layout page previews the
  effective UI scale and mirrored HUD arrangement in an illustrative map; the Graphics page shows the same sample with atmosphere on or off.
- **Window size and UI scale** (ADR-672): windowed apps are limited to 720–2560 pixels high; fullscreen keeps the monitor's native size.
  The game and editor offer 100 % from 720 pixels high, 125 % from 1600 × 900, 150 % from 1080 pixels high and 200 % from 1440 pixels high, shared by the game's Layout tab and editor
  Preferences. The selected scale is saved, but resizing below its threshold temporarily uses the largest available scale no greater than
  the preference and never overwrites it. The game also lowers the effective scale to keep at least 960 by 540 of its own pixels where the
  HUD fits whole; this width-fit safety can produce a fractional effective scale.
- **Frames** (ADR-310, ADR-311): every frame of the game is drawn in code by one shader, not painted: the map's HUD (the column, the
  hero list, the bottom row, the top bar, the status bar, the turn banner and timer, the map's hover card), the screens and their
  windows, questions, notices and the pause card, dialogs, tooltips, the menu's panels, cards and tiles, lists and text fields, and every
  button. The look: a near-black face with a faint top-to-bottom shade, corners
  of 6 px, a thin grey rim lit from the upper left (bright where it faces the light and near the lit corners, fading and a little worn
  along the edges, near black on the far side), a dark line inside it and a soft drop shadow. Panels stand out with a slight bevel;
  slots (army stacks, the hero and town entries, the portrait, the minimap, a tile, a list, a text field) are sunk in; buttons bulge
  slightly, light up under the pointer, sink while held and dim when disabled. The selected hero's entry takes the player's colour on its
  rim with a glow, a town's entry its owner's colour on the rim, the turn banner its player's, a town's windows its faction's accent, a
  building tile its state's colour and a spell its school's. Windows, dialogs and tooltips are opaque; a screen's panel over the main
  menu's picture lets a little of it through. Each part keeps the content margins of the frame it replaced, so nothing moves.
- **Panel opacity** (ADR-310): 40, 60, 80 or 100 % (the default), chosen on the "Layout" tab, applied at once and at start, kept in
  `settings.json` with the interface settings; a value off the list goes to the nearest (the smaller of two as near). It is the
  opacity of the HUD frames' faces; their rims and shadows stay whole, and a button's face is never under 55 %.
- **Theme** (ADR-191, ADR-294, ADR-311): the frames above, and the controls the shader does not frame drawn flat to match: a
  near-black face and a thin grey rim with 6 px corners on tabs, drop-down menus, scroll bars, sliders, progress bars and
  check boxes. Dividers are quiet grey lines. A window's title sits over a divider. Every control the screens use has the look, so no default
  Godot control shows. High contrast keeps flat boxes in light frames. The aluminium base is pale satin metal with worn edges and
  a dark outline (ADR-312). Paired pictures share a silhouette. Fixed resource, skill, school, spell, artifact and faction art keeps
  its identifying colours. The war machines are shown in colour wherever they appear (the hero and exchange
  screens, the tavern, the blacksmith, the battle); the silver take only draws an empty war machine slot (ADR-553). Both takes of an icon have the same subject and shape; while one is missing, the other shows. Attack is a
  double-headed axe, damage (min–max) crossed swords. The files are in `textures/ui/icons/<common|game|editor>/<colour|alu|both/<look>>/<area>/`
  and `textures/ui/cursors/<look>/`; the map editor shows the default looks. Two faces: headings and titles in a carved
  capital face, the rest in a humanist sans, body text at least 16 px at 1080p; two pairings are proposed for the owner's pick (Cinzel with
  Alegreya Sans, the default, and Marcellus SC with Fira Sans), the licences beside them in `fonts/`.
  Neither heading face has Cyrillic letters; the body face's bold lends them (ADR-773). The map editor keeps the colours and
  Godot's font in its compact variant.
- **Army rows** (ADR-294, ADR-433): an army is a row of seven slots led by its hero's frame (the hero's portrait; a dimmed hero icon
  without a hero), each stack shown by its
  portrait and count. Drag a stack onto a slot to move it, merge it with the same creature or swap it with another; **Shift** + drag asks
  how many to split off, **Ctrl** + drag moves one creature, a double or right click opens its information. The quick arrangements
  (ADR-407): **Ctrl** + click splits off one creature into the first free slot, **Alt** + click spreads the stack evenly over the free
  slots (the stack keeps what does not divide), **Ctrl** + **Alt** + click puts one creature in every free slot, **Shift** + **Alt** +
  click gathers every stack of the creature into this one. Where the row has another army across (the exchange's other hero, a town's
  garrison and visitor), a hovered stack shows an arrow badge that sends it there (Shift + click: how many), and **Alt** + drag onto the
  other row sends every stack of the creature. A slot names its stack ("20 Pikeman"), and each button of the
  action strip names the gesture that does the same (ADR-757). A click picks a stack and a click on another
  slot moves it there (Shift: split, Ctrl: one creature). The **action strip** under a row acts on the picked stack, for the keyboard and
  the controller: Split, One, Spread, Singles, Gather, Send and Send all, and Dismiss (Delete, or a stack dragged onto it; asks first,
  not in an exchange). Each button greys with the reason in its tooltip. Refusals and what an arrangement left behind ("Two stacks
  stayed: no free slot") go to the screen's status line. In a town, a stack the town can upgrade carries an arrow badge with the price in
  its tooltip, and a hero's frame dragged onto the other row swaps the heroes, moves the visitor in or leads the garrison hero out. The
  town, hero and exchange screens use the rows and the strip.
- **Counts and costs** (ADR-294): a count is chosen in a dialog with a slider, − and +, Max (what the treasury pays for), a typed number,
  the cost of one, the total and the treasury after paying, short amounts in red (recruiting, splitting a stack). The split dialog also
  has quick buttons: 1, Half, All but one and Even (the spread instead of the move), with both sides' counts shown ("18 · 6"). A cost
  shows what the player lacks in red, and its tooltip names the shortfall.
- **Artifacts** (ADR-596) use silver-white for Treasure, blue for Minor, yellow for Major and orange for Relic (the
  tier, an assembled relic, the Grail), a set's piece green whatever its tier. An artifact tile has a face washed in that colour, a rim of
  it and the rarity's corner mark (a square, a dot, a diamond, a star, three leaves), so the colour is never the only cue. The status bar
  gives its name and what it does; a description too long for the bar opens as a tooltip under the name in the colour. A missing artifact picture
  falls back to the item's initials. A place an assembled relic blocks shows the relic dimmed. While an artifact is moved, the places that take it are
  ringed and marked and the rest dim. The [paper doll](heroes-and-exchange.md#hero-and-exchange-screens) shows thirteen artifact slots. Sorting the
  backpack by slot, tier, value or newest and filtering by slot kind change only the view.
- **Spacing** (ADR-118, ADR-163): one set of margins and gaps for every panel:
  4 px between slots and the cells of a grid (army slots, paper doll, backpack), 6 between rows, 8 between controls side by side, 16
  above a section's heading (Army, Worn artifacts, Buildings, ...), 8 inside a panel, 16 inside a screen or window over the map, 8 from
  the window's edge to the HUD parts and between them.
- **Preferences panel** (ADR-680): the same category pages are available before and during play. Before a game, Settings in the main menu opens
  Graphics, Sound and Layout without loading a map. In F10, general settings, Sound, Layout, Graphics and Combat are separate from Save/load.
  Pages scroll within a bounded viewport; the footer stays in one place across categories with Reset category, Apply and Resume (Close before a
  game). Reset affects only the selected category; changes apply immediately and Apply or leaving with Resume/Close saves them. The Layout and
  Graphics previews are illustrative, not a loaded or performance-representative map scene.
- **FPS limit** in Graphics caps the game's frame rate across menus and gameplay. Release builds default to 120 FPS
  and debug builds to Unlimited. Reset category restores the build default. Unlimited removes the game's cap and leaves VSync unchanged.
- **Before a game** (ADR-163): the main menu, the new-game screen and the leaderboard stand on a full-window picture (cropped to fit, never
  stretched, a little darkened), in dark panels that let some of it through. The main menu is a column on its left. The game's "Menu [F10]"
  button shows only in a game (F10 still opens the menu). The F10 menu and the result screen are opaque, so the map does not show through.
- **Audio** (ADR-486) *(placeholder sounds)*: driven by the game's events, never polled. **Effects**: a step, gold and pickups, chests,
  artifacts, flagging, building, recruiting, a level up, learning, digging, teleports, adventure spells, visits, hiring, the day, week and
  turn starts; in battle the strike, the shot, a death, healing, morale and each spell school, played with the animation they belong to;
  the game won or lost. Only what the person may hear: steps and actions in sight and within about 14 tiles of the camera (fainter
  further off), their own actions in the turn shown, never what the fog hides. **Music** by the screen: the main menu, the adventure map
  (the underground its own), the town screen, battle, victory and defeat, crossfading over 2.2 s; a mood with several pieces plays them in
  turn. **Ambience** (ADR-641) follows the camera across explored ground. Meadow birds give way to crickets at dusk.
  Surf, woodland, wind, marsh, embers and underground echoes blend as the camera travels. Snow softens the mix.
  Up to four nearby sounds move across the stereo field as the camera pans or turns. Rivers and falls, rustling trees,
  shifting sand, mountain rockfalls and bubbling lava follow the landscape. Mill machinery, distant carts and bells,
  hammers and magical tones require a site in sight. Zooming out quiets these details. Changing viewers clears the mix.
  The **interface** plays a click on every
  button. Five volumes on this computer, in the F10 menu's **"Sound"** tab: master, music, effects, ambience and interface (5 % steps),
  and "Mute", kept in `settings.json`. Debug builds use a separate `settings.debug.json` and start muted until the player enables sound.
  An explicit settings path takes precedence. Until the real sounds come, each is a short stand-in made in code; a file in `audio/` replaces
  it by name (`audio/README.md`).
