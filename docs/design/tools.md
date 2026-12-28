# Tools

> Part of the [game design](overview.md). How to run them: [development.md](../technical/development.md).

## Map editor
A **separate standalone app**, not an in-game mode (ADR-023). Core `MapEditorSession` (undo / redo) with Godot UI (tool palette, inspector,
problems panel, map settings window):
- terrain painting, roads and rivers with a [brush](#editor-brushes) (drag strokes, lines, flood fill);
- **Start zones** (the Start zone tool; MP-4, ADR-197): a player's zone, or Erase, painted with the brush and shown as tiles of the
  player's colour, where a player's day stays its own in a simultaneous first week;
- **Height** (the Height tool; ADR-181, ADR-182): the ground's height: raise, lower, level (towards the height where the stroke started) and smooth
  with a round brush (the radius, a strength of 1–8 eighths of a cell width a dab, and a falloff of 0–6 tiles past the brush over which
  the strength fades smoothly: 0 is a hard edge, one tile unless changed; ADR-287); "From terrain"
  under the brush and a "Heights from terrain" button for the whole map; an **"Auto height"** switch (on by default) that gives newly
  painted terrain its height there and about 3 tiles around. Placing an object of more than one tile levels the ground under it at its
  entrance's height, and painting near one levels it again. Each stroke or placement is one undo step. Heights are clamped to the
  [relief's limits](presentation.md#art-direction) (walkable 0–4, water below 0, impassable rock above 4, the shoreline at 0 for a beach or up to 4 beside walkable ground for a cliff
  coast's lip: raise a shoreline with the brush for a cliff, lower it to 0 for a beach; heights from terrain give beaches) and nothing more; the validator
  does not warn about height;
- the map's size: [resize, crop and shift](#editor-resize); [stamps](#editor-stamps) of map pieces;
- scenery: [scatter](#editor-scatter) over an area, [rotation and mirroring](#editor-scenery-turn);
- objects: placement from the [object browser](#editor-browser) and removal ([erase by kind](#editor-brushes)), gate linking, mine owners and guards, map dwellings, artifact pickups, riddles, witch huts, shrines;
- heroes (type, army, war machines, morale and luck, artifacts, spell book, placeholder), monsters (with guard mode, ADR-065; random by
  tier), towns (buildings, dwellings, garrison, guild spells, random faction);
- the map settings window: map name and description, player slots and teams, victory and defeat conditions (ADR-057), the map's bans
  ([adventure-map.md](adventure-map.md#map-bans-and-random-placeholders), ADR-133) and the week events;
- **Map events** (the Events panel, ADR-129): the map's events in the order they run, each with its trigger, cells and actions, made
  and edited there; what they can do is in [adventure-map.md](adventure-map.md#pandoras-box-and-map-events). What is typed there and
  not yet applied (a node's text, a new event's form, a name, a new variable) stays while the map is edited, undone or redone;
- validation; [generate from a template and the template editor](random-maps.md#editor).

**The window** (EDIT-1, ADR-250): a bar on top (the menus, the Map and Template tabs, the toolbar: New, the template editor, Open,
Save, Undo, Redo, the level, the grid, the three regions and Test), three docked regions around the map view, and a status bar at the
bottom. The tools and the options of the one in use are on the left, the inspector on the right
(Inspector, Layers, Overlays, Fairness, Events, Generate), Problems, History and Output at the bottom. A tool picked (its button, its key
or the Tools menu) says in the status bar what a click or a drag on the map does with it.
- **Side bars** (ADR-282): a thin bar on each edge of the window holds a button per panel, its icon over its name. The left bar has the
  left region's panels at its top and the bottom region's at its foot, the right bar the right region's. A button shows its panel (opening
  its region), or collapses the region when its panel is the one showing; the buttons of the panels in sight are lit.
- **A region** shows one panel at a time under a header with the panel's name and a Hide button. It is resized with its splitter and
  collapsed with Hide, its side-bar button, its button on the toolbar or the View menu; F11 hides them all and shows them again (the side
  bars stay). A panel taller than its region scrolls, and the scroll bar's room is kept while it is not needed.
- The splitter positions, the collapsed regions and each region's open panel are kept in `editor-settings.cfg` in the user data
  folder.

**Map and Template tabs** (EDIT-3), after the menus: the Map tab is the map with its regions; the Template tab is the
[template editor](random-maps.md#template-editor), which fills the room between the bars. Both stay as they were left while the other
shows; the template editor also stays so when another map is opened. Open, Save and Save as (the File menu and Ctrl+O, Ctrl+S,
Ctrl+Shift+S), Undo and Redo, and Select all, Deselect, Cut, Copy, Paste, Duplicate and Delete act on the tab shown: the template's
[files](random-maps.md#template-editor), history and graph selection on the Template tab; New map… is always the map's, and the
Templates menu has the template's own file commands. Generating a map in the Template tab opens it in the Map tab. While the Template tab shows, the commands that work on the map's view (the level, the grid, the regions, the
tools) are greyed; a command that opens one of the map's panels or the map settings window shows the Map tab. Quitting asks over the
template's unsaved work, then the map's.

**Map settings** (EDIT-1, ADR-256): one window over the editor, opened with Map → Map settings or F7 (the Map menu's other entries
open it at a tab). Its tabs:
- **General**: the map's name and description ("Apply name and description" sets both), its difficulty (ADR-101), the hero limit per
  player (ADR-068), the arena switch (ADR-161) and the tournament switch (ADR-366: it fixes the hero limit at 1, the players' own limits too, turns the arena off and hides
  its switch, and greys out the Victory and loss tab);
- **Players**: the player slots (name, human or computer by default, team, own hero limit, the factions it may take; add a slot,
  remove the last), whether the setup screen may change teams, and the team counts it must keep to (ADR-117). The factions are a menu of
  the playable towns to tick, or "Any faction"; the new-game screen offers only the ticked ones (ADR-257);
- **Victory and loss** (ADR-057): the default rules and the special conditions, each for one player or any player; on an arena map
  they are kept but greyed out;
- **Bans** (ADR-133);
- **Week events** (ADR-084): on or off, the weeks without events at the start, the factions whose creatures the weekly and the monthly
  events pick;
- **Rumours** (ADR-257): one rumour a line; "Apply rumours" sets them. The game's taverns tell one a week, in this order;
- **Texts** (EDIT-11, ADR-258): every text of the map by group (the map, players, heroes, objects, rumours, events) with a search box,
  each edited in place and applied on Enter or when the field is left, as the edit of its own panel (its rules hold; the list also keeps
  the map's and players' names and an event's texts from being blank); a refused text stays in its field and the line above the list says
  why. Event and variable names are not listed: things are found by them.

Each change is an undo step at once, as in a panel. The window's Undo and Redo (also Ctrl+Z and Ctrl+Y outside a text field) take
back any step while it is open; nothing else in the editor takes input then. Close, Escape or F7 closes it; it opens again at the tab
shown last.

**The look**: the game's theme (ADR-191) in a compact variant: the same colours, a 14 px font, tighter rows and gaps and lower buttons.
Every tool and command has an icon in the menus, on the toolbar and in the palette; where the art does not exist yet it is a
placeholder, a coloured tile with the name's two letters.
A tool's button in the palette is its icon alone, its name and key in the tooltip, and the tools' options never repeat the status
bar's hint, so the object browser keeps the room in the left region (ADR-282).

**Files** (File menu):
- **New map** (Ctrl+N, ADR-259) opens the new-map wizard, in three steps: the size (the presets 48 × 48 to 256 × 256, or any size
  from 16 to 256 a side), the levels (the surface, or the surface and the underground) and the ground (a terrain a hero can walk on);
  the players (1 to 8), each a person or the computer by default; a template, or none. Without a template it makes a blank map: the
  ground, the underground below, the players named by colour, each with a hero. With one it ends in the Generate panel, set to the
  template at its size nearest the chosen one and to the players (the template decides the ground and the levels); Generate makes
  the map. Cancel or Escape closes the wizard. After a blank map the status bar names the next steps: a town for each player, then
  Problems and Test.
- **The empty state**: the editor starts on a blank map with a card over it that offers the wizard, Open and the sample maps. The map
  can be painted at once; the card goes at the first edit, with its close button or when another map opens.
- **Sample maps** (the empty state, or Help > Sample maps at any time): Ember March, Two Towns, the arenas and the sixteen
  [shipped map files](../content/shipped-maps.md#map-files), each opened as a new, unsaved map on the Map tab, to look at or change.
- **Open** (Ctrl+O), **Save** (Ctrl+S) and **Save as** (Ctrl+Shift+S) use a file dialog, the system's own where there is one. It
  starts in the maps folder (`user://maps`), or in the folder of the map's file. Save writes to the map's file; a map without a file
  asks for one. The dialog asks before it overwrites a file.
- **Open recent** lists the last ten files opened or saved, the newest first (kept in `editor-settings.cfg`).
- The window's title is the file's name (the map's name for a map without a file), with an asterisk in front while the map has
  unsaved work.
- **Unsaved work**: making a new map (the wizard's blank map, Generate, a sample map), Open, Quit (Ctrl+Q) and closing the window first ask "Save", "Don't save" or
  "Cancel". Escape is Cancel.
- **Autosave**: every 2 minutes (a preference), a map with unsaved work that changed since the last autosave is copied to `user://maps/.autosave/`;
  the newest five stay. The map's own file is not touched.
- **Recovery**: when the editor did not close properly and an autosave was made after the last save (or after the last map was
  opened), the next start offers to restore the newest one: "Restore", "Discard" or "Later" (Escape is Later). Only Discard (or a save, or
  another map opened) gives the autosave up; after Later the next start offers it again, and after Restore a crash before the map is saved
  does. A restored map has no file and counts as unsaved work. A second editor started while one runs offers nothing.

**Commands**: every action is a command with a name, an icon, an optional shortcut, and a check whether it can run now. The menus
(File, Edit, View, Map, Tools, Templates, Test, Help) and the toolbar are built from the commands; an item that cannot run is greyed
and says why in its tooltip. Shortcuts (each can be rebound in Preferences): the File menu's, Ctrl+Z undo, Ctrl+Y redo, Ctrl+X cut, Ctrl+C copy, Ctrl+V paste, Ctrl+D duplicate, Delete, Ctrl+A select all, Escape
drops the selection or the tool (below), Ctrl+F find on the map, Ctrl+G go to, Ctrl+R rotate scenery, Ctrl+M mirror scenery, the tools' keys (T Terrain, R Road, I River, Z StartZone, G Height, O Object,
C Scatter, N Monster, H Hero, E Erase, K LinkGates, V Select, M Move, P Paste, B Grail, U Measure), L the next level, F11 the panels, F7 the map settings, Ctrl+Shift+P the command palette, Ctrl+, Preferences. The Map
menu opens the map settings (at a tab) and the Events panel, the Tools menu picks a tool. F5 is Test (below), F1 [help](#editor-help).

<a id="editor-context-menus"></a>
**Context menus** (ADR-286): a right click offers the commands that apply where it is, built from the commands as the menus are (greyed
with the reason when they cannot run now; a group that does not apply is left out):
- **On the map**: a hero or object under the pointer that is not selected becomes the selection, as a click of Select would. With things
  selected: Inspector, Cut, Copy, Paste, Duplicate, Delete, Rotate and Mirror (when scenery is selected), Save selection as stamp, Focus,
  Deselect. With only tiles selected: Cut, Copy, Paste, Crop to selection, Save selection as stamp, Focus, Deselect. With nothing:
  Paste, Select all, Go to, Find on the map, Whole map, Switch level, Ghost the other level, Grid, Top-down view, Map settings, Test the map.
- **On a browser entry**: the entry is chosen, then Object (the tool), Favourite (ticked when it is one) and Find on the map (Find with the
  entry's kind typed: "Gold mine"; a monster, a dwelling or an artifact entry types the kind they share, so every monster, dwelling or
  artifact pickup is listed).
- **On a region's header or a panel's side bar button**: the region's other panels, what the panel works with (the History panel: Undo
  and Redo), the region shown or hidden, and Hide all panels.

**Selection** (EDIT-1, ADR-250). The selection holds tiles, objects, heroes and map events. It is not an undo step, and a thing that
leaves the map leaves the selection.
- The **Select** tool (V): a click selects the hero, the object or the events of the cell under the pointer; a click on open ground
  drops the selection. A drag selects the tiles of the rectangle and what stands in it (an object with any of its cells there). Shift
  adds to the selection, Alt takes out of it. A double click on an object selects every object of its kind in view.
- The **filter** (five boxes in the tool's options: objects, heroes, monsters, scenery, events) says which kinds of things clicks,
  rectangles and Select all pick.
- **Select all** (Ctrl+A) selects every thing on the shown level that the filter lets through. **Escape** (Deselect, ADR-290) drops
  what the tool is in the middle of (a gate picked to link, a route measured), else ends pasting, else drops the selection, and with
  nothing selected drops the tool: the Select tool is picked. **Delete** removes the selected objects and heroes as one undo step;
  selected tiles and events stay.
- Selected tiles are tinted and outlined in blue; a selected object or hero has a yellow outline round its cells with a handle at
  each corner; a selected event's cells are outlined in violet.
- After a click, a rectangle or a move with these tools the status bar counts what is selected, and a selection whose only thing is
  one object or one hero opens in the inspector. Select all and Deselect leave the inspector as it is.
- While a text field has the focus, plain keys (letters, Delete, Escape) are the field's and run no command.

**Move**. A drag that starts on a selected object or hero moves everything selected by the same offset, on its level; released on
the tile it started from, it moves nothing. With the
**Move** tool (M) a drag on an object or hero that is not selected selects it alone and moves it.
- A ghost shows the cells the things would take: green where they fit, red where they do not. A move with a red cell is refused.
- The rules are placement's: every cell on the map; no cell on another object or hero (a hero may stand on its own town's entrance);
  an object's entrance and a hero's tile on passable terrain. Things that move together are not in each other's way.
- The ground under a moved object of more than one tile is levelled as placement does; the ground it left stays as it is.
- An object keeps its links (gates), owner and contents. A move is one undo step, which also puts the ground back.
- After a move the things stay selected; selected tiles and events are let go.

**The clipboard** (EDIT-4, ADR-250). Copy (Ctrl+C) takes the selected tiles and objects as a fragment; Cut (Ctrl+X) also removes the
copied objects from the map (the terrain, roads, rivers and ground stay), as one undo step.
- A fragment holds the tiles' terrain, roads and rivers, the heights of their corners, and the objects with all their settings. A
  gate's link stays when both ends are in the fragment and is dropped otherwise. Heroes, start zones and event cells are not copied.
  Of a selection over several levels, the lowest level's part is taken.
- Paste (Ctrl+V) picks the **Paste** tool: the fragment's middle follows the pointer as a ghost (green cells, red where an object
  does not fit), every click pastes it once more, Escape goes back to the Select tool. Duplicate (Ctrl+D) does the same with a copy
  of the selection and leaves the clipboard as it was.
- The tool's five boxes (terrain, heights, roads, rivers, objects) say which layers a paste brings.
- A paste is one undo step. Its objects are checked as placement checks them (on the map, on no other object or hero, the entrance
  on passable terrain, counting the terrain the paste brings; the limits on obelisks and Eyes of the Magi); one that does not fit
  refuses the whole paste. Tiles that would land off the map are left out.
- Pasted objects get new ids, and the links between them point at the new copies. What names an object by its id (a victory
  condition's town, an event's town) does not follow a cut and paste; a move keeps the id.
- A pasted object loses what the map does not have: an owner that is not one of its players (it becomes neutral), a Pandora's box's
  event that is no hero event there, and a quest that is no quest there or that another quest object has already.
- The ground under a pasted object of more than one tile is levelled as placement does, and so is the ground of objects the pasted
  heights reach. When the heights are pasted, the terrain's Auto height does not shape the ground.
- What was pasted is selected. The clipboard is the editor's, not the map's: it stays when another map is opened, so a piece of one
  map can be pasted into another.

<a id="editor-stamps"></a>
**Stamps** (ADR-250, ADR-251, ADR-631). Choose a stamp in the object browser, then click the map to place it.
Each click is one undo step. The Paste tool shows the footprint and lets you choose which layers to bring.
Escape ends placement. The clipboard stays as it was.
- **Landscape stamps** holds fourteen built-in scenes. Hover for a game-camera preview, size, main terrain and visitable sites.
  **Fishing landing** has a western road to supply crates beside a beach hut. **Abandoned fishery** has an eastern
  approach to a marsh lean-to. Both are 13 × 9 tiles with water to the south. The hut and traps are scenery.
  Line up the roads with existing routes, the Riverside village stream with a river or the south edge of Smuggler's cove
  with open water. Bridges appear only at crossings that qualify. The unpainted corners keep their original terrain.
  To keep the map's ground and paths, leave only Objects checked.
- **Stamps** holds your own designs. Select a piece of a map and choose **Edit → Save selection as stamp**.
  Saving again under the same name replaces your copy. A built-in landscape with that name stays available.
- A stamp belongs to no map, so it can be used in every map. What a map does not have is taken from the stamped objects as from
  pasted ones.

<a id="editor-browser"></a>
**The object browser** (EDIT-1, ADR-253) stands in the left region, under the tools and the options of the tool in use. It lists
everything that can be put on the map. A click on an entry makes it the Object tool's choice and brings that tool in.
- **Categories**, each a heading that opens and closes: towns, heroes, monsters, mines and providers, dwellings, treasure, artifacts,
  power-ups, utilities and travel, banks, events and quests, scenery. Inside a category the entries stand in groups:
  - monsters and dwellings by faction (the neutrals last), in tier order; one entry per creature, a dwelling for base creatures only;
  - artifacts by slot, in tier order, after the three "random artifact" pickups that roll one of their tier;
  - mines, then providers, deposits and abandoned mines;
  - scenery by kind (trees, rocks, walls…).
- **Search**: typing lists the entries that fit, whatever their category. Every typed word must start a word of the name or one of
  the entry's search words (its category, group, resource, faction, tier as "tier3" or "t3", slot, colour, what a bank pays), or stand
  inside the name. Names that start with the word come first, entries found by a search word only come last: "gold" finds the gold
  mine, the gold pile and the dwarven treasury. At most 60 entries show; typing more narrows the list. The list follows once typing
  pauses (0.15 s, ADR-540), so a word typed builds it once.
- **Terrain filter** shows scenery suited to the chosen terrain and landscapes containing it. Choose any terrain,
  the one under the pointer on the map or a specific terrain. Other entries stay visible.
- **★ Favourites and ⟲ Recent** stand first. Favourite in an entry's [right-click menu](#editor-context-menus), or the ★ on the card, adds the entry to the
  favourites or takes it out. Recent holds the last 12 entries that were placed, the newest first. Both are kept in the editor's
  settings, so they are the same in every map.
- Search [stamps](#editor-stamps) by name. Built-in landscapes also match terrain and site names.
  Try “stamp ore” for the Mountain mining camp.
- **The card** at the bottom shows the entry under the pointer, or the chosen one: its picture, its footprint (the entrance
  lighter), its category and group, its size, a one-line rule and, for scenery, its terrains. A chosen stamp stays on it while you
  point at others, whose tooltips describe them.
- **Pictures** (ADR-254, ADR-255): an entry shows its icon where one exists (a town's crest, a resource pile's resource, the hero),
  else a thumbnail of its model when no other entry is drawn alike, else a coloured tile with two letters of its name. A thumbnail
  is rendered once, the first time its entry is listed, and kept in `user://cache/thumbs/` under the model's hash; a model that
  changes gets a new picture, and deleting the folder only costs rendering again. Entries whose models are alike (every monster,
  the dwellings, the mines, the named artifacts) keep their letters until their own portraits and icons exist.

<a id="editor-inspector"></a>
**The inspector** (ADR-254) shows the selected hero or object in sections; a click on a section's heading closes or opens it, and
what is closed is kept in the editor's settings. A section shows only when the thing has something for it.
- **Identity**: what it is and whose (a hero's type and stats, a town's owner, name and faction, a monster's creature and number). A
  single selected object other than a town has a **Name** field (ADR-257): a name of its own, up to 60 characters and not only digits,
  applied on Enter or when the field is left, blank for none.
  The map events, the conditions and the quest form show it, and the quest form takes a monster's or a hero's name in place of its id;
  the map keeps the id, so a rename changes nothing. Names must be unique (Problems reports a given name that another object also has,
  ignoring case, a town named as its faction too; two such towns are not reported). A hero has its name, the roster hero whose portrait it shows ("(its own)" for its roster
  entry's), a biography for the hero screen, and its skills, each with a level ("(remove)" unlearns it) and "Add a skill…"; Tactics is
  with the stats.
- **Contents**: what it holds or gives (an army, spells, artifacts, buildings, a box's gifts, a chest's values).
- **Guard**: who must be fought for it (a garrison, a mine's or a box's guard, a monster's disposition and guard mode).
- **Messages**: the texts it shows (a sign, a box's message, a sphinx's riddle).
- **Links**: jump links to the things it is tied to. A click selects the linked object or hero, shows it in the inspector and
  moves the view there; a link to an event cell moves the view. The links are:
  - a gate's partner or exit, and for an exit every gate that leads to it;
  - what a quest object's quest names: the monster or hero to beat, the town to hold;
  - the cells that run the same event as a Pandora's box;
  - for a monster, a hero or a town an event names: the quest object, box or cell that runs that event.
- **Events**: the map events it runs (a box's hero event, a quest object's quest, a town's events), each with "Edit".

**Several objects** (ADR-255): when the selection is two or more objects of one kind (all monsters, all mines, all towns) and no
hero, the inspector shows them together. A field set there is set on every one of them as one undo step, and each keeps its own
values of the other fields; a field whose values differ shows "—" until it is set. If one of the objects refuses the value, none
of them changes. A mine's guard creature keeps each mine's own count; chests' gold and experience are typed after "Fixed values"
is ticked. The fields that only make sense for one object (a town's name, buildings, dwellings, guild spells and garrison,
a box's contents, guard and message, a garrison's troops, a scroll's spell) say "select one to edit".
Objects of different kinds are listed by kind, with nothing to edit.

**Shrines and warcry sites** (ADR-825). Under Power-ups, choose a level and school or place a
random-school shrine of that level. Leave the spell open for a draw at game start, or use the
inspector to fix a matching spell. For a common spell selection, select shrines of the same
level and school setting together. Warcry sites show their [lessons](adventure-map.md#magic)
in place of a spell picker.

**Pickers** (ADR-255): creatures, heroes, artifacts, spells and skills are chosen with a button that shows the chosen one's picture
and name. A click opens a grid under the row: a search field (Enter takes the first found), and the items by group (creatures by
town, heroes by town and class, artifacts by tier or by slot, spells by level and school, skills by group), each with its picture.
The pictures are the lettered tiles until portraits and icons exist (ADR-245). The inspector, the Events panel's event form, the
Monster tool's creature and the Victory and loss tab's hero and artifact use them; a faction is shown with its crest, in the map's
and the template's panels alike. Drop-downs are
left for short fixed lists (a disposition, a road type, a difficulty), files, and this map's own towns and objects (ADR-281).

**The Object tool** (O) places the browser's choice with its top-left tile where clicked; the treasure chest is chosen at the start.
Before the click a ghost shows the tiles it would take, red where it does not fit; all of them are red when the map may hold no
more of the thing (a player's heroes, the obelisks, the Eyes of one colour). A monster is placed aggressive with its number
left to the game's start, a dwelling and an artifact pickup already hold their creature or artifact (one undo step), and a hero is
placed for the player picked in the tool's options and opens in the inspector. A thing with an owner (a town, a mine, a resource
provider, a garrison, a dwelling) is placed for the owner the tool's options name, Neutral at the start, in the same undo step: a
player's town is where that player starts. The **Monster** and **Hero** tools place the same things with their own options, a ghost
showing the cell before the click, red where it does not fit (ADR-290). The Object tool has two more (ADR-286):
- **Random variant** (for an entry with others like it): each click places one of the entries of its group placed alike and of its tier
  (any working mine, a tree of any shape, a monster of the same faction and tier), drawn among those that fit; one other than the chosen
  entry counts only where it suits the terrain. The draw comes from the map's random numbers, so undo puts it back.
- **Snap entrance to a road** (for a thing with an entrance): the thing moves up to 3 tiles from the pointer so that its entrance is on a
  road or beside one, the nearest place where it fits; with no road near it stays where pointed.
- **The ghost** shows where the chosen entry goes; with Random variant on it shows the first variant that fits, and the one drawn may
  have another shape and, snapped, another place (the ghost is red only when none fits).

**Link gates** (the LinkGates tool): a click on a two-way gate or a one-way entrance, then one on its partner or its exit, links the
two as one undo step; a first click on anything else says what to click. The gate picked first is outlined until the second click,
and Escape drops it. While the tool is picked the map draws every link as an arrow (ADR-290): a cyan arc between two linked two-way
gates with a head at each end, an orange one from a one-way entrance to its exit, and a post with a head pointing up on a gate whose
partner is on the other level.

**The Grail** (the Grail tool, ADR-140): a click on open ground at least 10 cells from the edges buries the Grail there, and a click
on it again takes it away. Left unset, it is drawn at the game's start on maps with obelisks.

**Measure** (the Measure tool, U, ADR-283): a click picks where a hero starts, and the route the game's pathfinding takes follows the
pointer from there, drawn on the map by day as the game draws a hero's; a second click keeps it, a third starts again. The status bar
gives its steps, its movement points and its days. The options are the hero's movement points a day (1500 with no army, 100 to 5000)
and the player whose hero walks (its keys, garrisons and allies count). The hero has no army, skill or artifact, so it is at home on no
terrain; it goes round guarded tiles and visits as a hero in the game does, ends on a monster or a hero (not an allied one), takes
gates, and ignores the fog. A day
ends when a step leaves no movement point. Nothing is edited.

<a id="editor-scatter"></a>
**Scatter** (EDIT-6, ADR-252). The Scatter tool puts scenery on the tiles its brush is dragged over, when the button comes up;
"Scatter in selection" does the same over the selected tiles. The scenery is chosen as the random map generator chooses it
(ADR-157): for each tile a kind drawn by its weight on the tile's terrain, then that kind's largest piece that fits.
- **Free tiles only**: passable ground with no object, hero, road, river or event cell. A terrain none of the ticked kinds is made
  for stays free.
- **Density** (1 to 100 %, 35 at first): how many of the free tiles are covered. Pieces of several tiles lie where covered tiles
  are side by side.
- **Kinds**: a box for each kind of scenery (trees, rocks, walls…), with All and None.
- **Keep paths open** (on at first): a piece is left out where it would close a way between the tiles round it, or the way to an
  entrance beside it. Whatever could be walked to before can be walked to after.
- The draws come from the map's own random numbers, which start from the map's seed each time the map is opened: the same
  edits on the same map give the same scenery. A scatter is one undo step, and undoing it puts the random numbers back, so the
  same scatter comes again.

<a id="editor-scenery-turn"></a>
**Rotation and mirroring** (EDIT-6, ADR-252, ADR-803). **Rotate objects** (Ctrl+R) turns scenery a quarter
turn clockwise and toggles border and quest gates between horizontal and vertical, around the same
passage. **Mirror objects** (Ctrl+M) flips scenery and asymmetric site footprints left to right.
Both actions are in Edit and each takes one undo step.
- A turned piece takes the cells of its turned shape: a wall of 3 × 1 tiles becomes 1 × 3. Four turns bring it back to its place.
- The turned shapes must fit as placed objects do: on the map, on no other object or hero. When one piece does not fit, none is
  turned. Pieces turned together may take each other's old cells.
- A site qualifies for mirroring if reversing the rows left to right changes a blocked, free or
  interaction cell. Creature dwellings and combat markers keep their facing. Ineligible selections stay put.
- The map file, copies and stamps preserve the facing. The preview, model and entrance use the same transform.

<a id="editor-resize"></a>
**Resize, crop and shift** (EDIT-8, ADR-250, ADR-251). "Resize map" (Map menu) opens a window with the new width and height, 16 to
256 tiles each (square or not; the square presets are buttons), and nine anchor buttons that say where the map as it is stays in
the new one. The same window shifts everything by a number of tiles on a map of the same size. "Crop to selection" (Map menu) makes
the box round the selected tiles the map; the box must be at least 16 tiles a side.
- Ground that ends up outside is cut with its roads, rivers, heights and start zones. New ground is grass (subterranean below the
  surface) at its terrain's height.
- An object with any cell outside, a hero or an event cell outside is removed. A buried Grail that would lie nearer than 10 tiles
  to the new edge is taken away. When anything would be removed, the window lists it first ("Remove and resize", Back, Cancel).
- Everything is one undo step, the removals included. What stays keeps its ids, links and settings; the places event actions name
  (reveal, give a hero) move with the map, and the validator warns of one that is off the map. The selection is let go.
- With the middle anchor and an odd change of size, the odd tile is added (or cut) on the right and at the bottom.

<a id="editor-brushes"></a>
**Brushes** (EDIT-1, ADR-250). The **Terrain**, **Road**, **River**, Start zone and Erase tools share one brush: a size of 1 to 9 tiles across,
square or round.
- The tiles under the brush are outlined in white before the click. A stroke is one undo step.
- A drag paints along the straight line between the tiles the pointer passes, so a fast drag leaves no gaps. Shift + click draws a
  line from the tile painted last.
- **The Terrain tool's terrains** are a row of colour swatches, each in its terrain's colour on the map with the name as its tooltip;
  the picked one is framed and named beside them, so the tool's options stay a few lines high and the object browser keeps its room.
- **Fill** (a box in the Terrain tool): a click gives the terrain to the whole area of the clicked tile's terrain that is joined side
  by side (not across corners) on that level, as one undo step.
- The Height tool keeps its own round brush with a radius.
- A key that runs a command does not also move or turn the camera while it is held (E picks Erase and is the camera's turn key).
- The **Erase** tool (E) removes the ticked kinds under the brush: objects, scenery, monsters, heroes, roads, rivers, event cells
  (the first four are ticked at the start). An object goes when the brush touches any of its cells, and what linked to a removed gate
  loses its link. "Erase in selection" removes the ticked kinds over the selection instead: the selected objects and heroes, every
  cell of the selected events, and what is on the selected tiles.

**The command palette** (Ctrl+Shift+P, or View > Command palette): a search field and the commands that can run now, each with its
icon and shortcut. Typing narrows the list as you type: every typed word must fit the name, a name that starts with a word comes
before one that has it at a word's start, then inside a word, then as letters in order ("svas" finds "Save as"). Up and Down move
through the list, Enter or a click runs the command, Escape closes the palette.

**Preferences** (Edit > Preferences, Ctrl+,), kept in `editor-settings.cfg` and applied on "OK". The General tab:

| Preference | Range | At start |
|---|---|---|
| UI scale | [Same choices as the game](presentation/camera-and-ui.md) | 100 % |
| Contrast | normal, or high: opaque near-black grounds, light frames, white text, the quiet and greyed text lightened | normal |
| Autosave interval | 1 to 30 minutes | 2 |
| Camera move speed | 4 to 40 tiles a second (at 100 % zoom) | 12 |
| Camera turn speed | 30 to 180 degrees a second | 90 |
| Camera zoom speed | 1 to 5 (a notch of the wheel divides or multiplies the camera's distance by 1.05 to 1.25) | 3 |
| New map's size | 16 to 256 tiles a side | 36 |
| Game (for Test) | an exported game's program, or the game's Godot project (its folder or `project.godot`) | empty: the game project beside the editor's |

The **Shortcuts** tab (ADR-275) lists every command with its key. A click on the key waits for the next key press with its
modifiers (Ctrl, Shift, Alt) and makes it the command's; Escape, a click elsewhere or another tab gives up waiting, so Escape itself
is given back only by "Default". Alt+Enter stays the window mode's, and plain keys run no command while a text field has the focus.
"None" takes the command's key away, "Default" gives back its own. The filter finds commands by name or key. A key two commands share
is shown in red on both, each naming the other, with a line over the list saying which; "OK" cannot be pressed until every key is
one command's. Only the keys that differ from the defaults are kept; a default key the user gave another command is taken from the
command that had it.

"Defaults" puts the values of a new installation into the tab shown; "Cancel" or Escape changes nothing.

**Scale and contrast** (ADR-277): both take effect at once, without a restart. At every scale the editor fits its window, however few
points that leaves (a 1600 × 900 window at 200 % is 800 × 450): when the window gets smaller or the scale larger, the left region takes
at most 30 % of the width, the right 35 % and the bottom 40 % of the height, so the map keeps room (a region dragged wider stays so
until then); the boxes over the editor (the map settings, Preferences, the wizard, the help) scroll inside the window; tab rows that do
not fit show arrows; the rows of buttons on the Template tab and over the Problems list wrap.

**The camera** (ADR-260) looks at the map tilted, 15° to 30° from straight down (more tilted closer), or straight down (View >
Top-down view, orthographic like a plan, every tile the same size); it goes out far enough to show a 256 × 256 map.
- W, A, S, D move it, Q and E turn it up to 45° either way, the wheel zooms, and dragging with the middle button moves the map with
  the pointer.
- **F** (View > Focus the selection) frames the selection: its tiles and every cell of its objects, heroes and events, on the shown
  level, else on the level it is on. **Home** (View > Whole map) frames the shown level. Both fit into the part of the window the map
  shows in, between the panels.
- **Bookmarks**: Ctrl+1 … 9 store the view and the level shown, 1 … 9 return to them (View > Bookmarks lists them, View > Store bookmark stores one). They belong to the
  map open and are not saved.
- **The minimap** (ADR-261, ADR-633) under the right panel uses the [adventure map symbols](presentation.md#camera-and-ui)
  with the whole level visible. Selected heroes have gold rings. The outlined area follows the view between the panels.
  Left-click to centre the map view on the point under the pointer.
  Hold and drag to pan smoothly, even within a tile.
- **Ghost the other level** (View > Ghost the other level, the minimap's box, the map's context menu; ADR-287): on a map of two levels the
  other level's terrain colours show faintly through the shown one, in the map view and on the minimap, so the underground can be laid
  out under the surface (and back). It follows painting on either level and stays on from map to map.
- **Go to** (Ctrl+G, View > Go to…): type a tile ("12, 7", or "12, 7, 1" for the level; the shown level otherwise), an id ("#12": the
  object and the hero of that id, named or not) or a name: the list follows as you type with the tile or the id first, then the heroes,
  the named objects (every town) and the events with a cell whose names fit, as the command palette ranks them. **Find on the map**
  (Ctrl+F, Edit > Find on the map…) is the same box that also finds objects by their kind: "gold mine" lists every gold mine on the map,
  named or not, after the names. Up and Down choose, Enter or a click goes there (a hero or an object also becomes the
  selection, unless its layer is hidden or locked), Escape closes it.
- Going to a tile from Go to, the Problems panel or the events puts it in the middle of the map's part of the window.

**Views and checks of the map**, panels of the right region, and the map's test and exports:
- **Layers** (ADR-262, the Layers panel of the right region, View > Layers): a Show box for the terrain, roads, rivers, objects, scenery,
  monsters, heroes, events, start zones and the grid, and a Locked box for the roads, rivers, objects, scenery, monsters, heroes and
  events. A hidden or locked kind is not selected (a click, a box, Select all, a jump or Go to) and not erased; locking or hiding it lets
  go of what was selected of it. A copy leaves out hidden or locked roads and rivers, and a paste does not paint over them. The brushes
  still paint terrain, roads, rivers and start zones. The grid hides with the terrain. "Show and unlock all" undoes it all; every map
  opened starts with everything shown and unlocked.
- **Overlays** (ADR-264, the Overlays panel of the right region, View > Overlays, or View > Overlay): one at a time over the shown level,
  with a legend in the map view's lower left corner. Passability distinguishes [walk-on and adjacent interaction cells](adventure-map.md#map-objects),
  blocked cells and the cells a monster guards.
  Owners tints everything that can have an owner, and every hero, in its owner's colour (unowned: grey); Guard strength is a heat map
  of the army power guarding each cell in five bands from the level's weakest to its strongest guard; Reach tints every tile by the
  days a hero needs from a chosen start (a player's start, or the first selected cell, for the first player), up to 7 and then
  "more"; Zones shows a generated map's zones, laid out again from what its description records, and otherwise the start zones;
  Height contours draws a line every half cell of height, thicker at each whole cell. An overlay follows every edit and the level
  shown, and changes nothing on the map.
- **Fairness** (ADR-266, the Fairness panel of the right region, View > Fairness or Map > Fairness): a row per start (a player's first
  town, else its first hero) with the days to the nearest town, mine of each resource and resource provider ("—": none reached), the
  treasure in gold and the guards' army power within 3 and 7 days, and the mines within 3 days; under it the warnings, where a start is
  more than 20 % from the starts' mean or reaches nothing another start reaches. A click on a row shows the start. The numbers follow
  the edits while the tab shows, worked out in the background on a copy of the map (ADR-290).
- **Test** (ADR-267, F5 or Test > Test the map): a window to play the map in the game, started as a separate program while the editor
  stays as it is. It chooses the player played (the others are the computer, or off: they end every turn at once), where the hero
  starts (where the map puts it, at the selected hero, whose owner is then played, or on the selected cell), the starting day, the map
  revealed, and a cheat panel in the game (resources, a level, more of the hero's first creature). The window shows the command the game
  starts with; a map with errors, or choices the game would refuse (a start the player cannot use, an arena map not on day 1), is not
  tested. The game opens the map at once, keeps its saves in the temporary folder apart from the player's, and never ranks the game.
- **Export** (File menu): Export report (Markdown) writes the map's problems and its fairness table with the warnings; Export map
  picture (PNG) writes the level shown top-down, north up, with what the map view draws (an overlay, the grid) but not the selection
  or the objects' captions.
  Both ask for the file, beside the map's own by default.

The camera keys do nothing while a text field is being typed into, while a question, a dialog, the palette or Preferences is open,
while Ctrl is held, and on the Template tab. A shortcut pressed in the middle of a stroke on the map is ignored.

**The bottom panels**:
- **Problems**: the validator's issues, checked a moment after every change, in the background on a copy of the map. Its last check is
  the only one: the Events tab shows its findings for each event, and a save's message names its errors (ADR-540). While a check runs,
  the Events tab says "Checking the map…" and marks the findings it shows as the last check's, and a save's message says the map is still
  being checked, its errors following in the status bar when the check is done. Two buttons with
  the counts show and hide the errors and the warnings; a list picks one kind (heroes, objects, ground, players, rules, content,
  events). A click on a problem shows its tile and selects the hero or object there, the culprit (ADR-290), as a jump link does; a double click on an event's problem opens the event. Where the fix is clear the row
  names it (ADR-265): link an unlinked gate with its only possible partner, point a one-way entrance at the only free exit, make what
  belongs to a missing player neutral, give a player without a start the one neutral town in its start zone, give a player without a
  town the neutral town nearest its heroes (when no other neutral town and no other such player's hero is as near), give a hero without an army what a hired hero
  brings (its type's starter army; for a hero of no type, a week of the first creature with a growth of its owner's nearest town on its
  level, not a random one), paint a tournament player's missing start zone over the ground its heroes and towns reach (when that ground
  touches no other player's zone and holds no other player's start). The Fix button runs the
  selected problem's fix as one undo step; if the map changed since it was checked, nothing happens and Output says so.
  - **Hero problems**: an owner that does not exist; a hero on impassable ground or inside an object (its own town's entrance
    excepted), without an army, or with known spells and no spell book; unknown hero types, creatures or artifacts.
  - **Object problems**: an entrance no one can reach; each kind's own (owners, gate links, creatures, artifacts and heroes, prisons,
    garrisons, towns, Pandora's Boxes, quest objects without a quest); a name two objects share; more than four Eyes of the Magi of a
    colour, a border post without its colour's Keymaster's Tent; a buried Grail no hero can dig up or too near the edge, more than 25
    obelisks, obelisks on a map too small for the Grail, and a buried Grail with no obelisks to find it by.
  - **Ground problems**: roads and rivers on impassable terrain, one warning for each stretch of touching tiles (with its length).
  - **Player problems**: a player without a starting hero or town; a start zone of a player the map lacks, a player without a start
    zone on a map that has them, a zone without its player's towns; a town given to a player whose factions do not include its own.
  - **Rule problems**: victory and loss conditions that point at nothing, or a game that cannot end; the grace period on for a player
    who starts without a town; more heroes than a player may have; an arena map without a combat place, or whose enemies meet on day 1.
    A [tournament](victory-and-modes.md#game-modes) map (ADR-366) that is an arena too, has other than two players, allies, or a hero limit
    other than 1; a player of it without a start zone; and its two start zones joined, a tile of one reached from the other, or from
    where its player's heroes stand or towns are, over passable ground no object blocks (guards, garrisons and entrances stop nobody) or
    by a gate, portal or teleporter, either way. These two do not keep a game from starting; the others do. A warning when one
    zone is much richer than the other by what stands in it: more towns, more mines of a resource, or treasure further apart than the
    generator lets alike starts be (15 % of their mean, at least 1500 gold).
  - **Content problems**: a ban naming nothing, or something the author placed by hand; a random monster whose tier has no creatures.
  - **Event problems**: what stops a map event loading (errors) and its warnings, such as a place an action names that is off the map, or
    a Build of a dwelling the 7-of-9 rule will close by then in a town the event names (by the town's dwellings and the event's
    earlier Builds), which the game skips (ADR-547).
- **History**: the start, then every undo step, oldest first; the undone steps are dim. A click on a row jumps there. It keeps the last 200
  steps, fewer when they hold more than about 128 MiB (a resize keeps both maps); the oldest go first, the newest always stays.
- **Output**: the editor's messages with their time (what was saved, opened, autosaved or generated, why an edit was refused).

<a id="editor-help"></a>
**Help** (F1, or Help > Help; ADR-276): F1 opens the help at the page for what is under the pointer: a tool, a panel or its tab, a
field's label, a problem in the Problems list, or the template editor's parts (on the Template tab the template's pages come first).
Over nothing with a page, or from the menu, it opens at the editor's first page. The pages are this document's and
[random-maps.md](random-maps.md)'s own paragraphs: each one that starts with a bold term is a page, the bullets with a bold term under it
its sub-pages, and the decision numbers are left out. The help lists the pages by document, finds them by title, and its links open
the page they name; Escape or Close closes it.

**The status bar**, left to right: the tile under the pointer (x, y, level, terrain, height, the hero, town or object there, with its
owner for a hero or a thing with one: "Gold mine (Red)", "Sawmill (neutral)"); the last message; the background work ("Checking the
map…" while the problems are being checked, "Analysing fairness…" while the fairness numbers are worked out); the counts of errors and warnings (a click opens Problems);
the save state ("Not saved" for a map without a file, "No changes" after a file is opened, "Saved" with the time, and "Unsaved changes" whenever the map
differs from the saved one: undoing back to the saved step clears it); the zoom in percent.

## 2D harness and simulator
- **Viewer** (Godot 2D app): a top-down debug front-end over the same core, for rule development and visual debugging of AI.
- **Headless simulator** (`tools/EternalWars.Tools.Sim`, plain .NET, no Godot): battle statistics, scripted and AI-vs-AI games on hand-made
  or generated maps, replays, balance reports (towns, creatures, lines), template layouts and [fairness](random-maps.md#pipeline). Fast
  enough for CI and for tuning over thousands of games; CI generates and plays every shipped template (`sim maps`). `sim battle` gives
  the win rate, the losses and the creatures' casts by spell, each per battle (ADR-548).
- **Faction balance** (`sim balance`, ADR-495): the adventure AI plays every faction against every other from both seats on generated
  maps, side by side; the report gives each faction's win share with its 95 % interval (marked strong or weak when it leaves out even),
  the first seat's share, a faction-against-faction table and the games' lengths. A run repeats exactly from its seeds.

## Map composer
`tools/EternalWars.Tools.Maps` (plain .NET, no Godot) puts the [shipped map files](../content/shipped-maps.md#map-files) together from recipes that draw
the land, name its places and tell its story. It leads roads and rivers, stocks the land with finds and guards, gives every start the same finds, dresses
the rest with scenery and checks the result ([guide](../technical/map-composing.md)). The files open in the editor like any other map.

## Data tables
Creatures, heroes, buildings, artifacts, spells, scenery and riddles are CSV tables in `src/Core/data` (JSON for nested data), embedded in
`EternalWars.Core.Domain` (ADR-071, DATA-1); designers edit a copy and load it with `--creatures=`-style flags
([development.md](../technical/development.md#editing-creature-stats)).
