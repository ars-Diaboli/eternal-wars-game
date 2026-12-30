# Towns

[Guide index](../presentation.md)

## Town screen
<a id="town-screen"></a>
ADR-246, ADR-294, ADR-296, ADR-297, ADR-300, ADR-301, ADR-302, ADR-304, ADR-504; the plan and its 3D scene: [town-screen-plan.md](../../papers/town-screen-plan.md).
- **Main screen**: under the resource bar, whose small close button leaves the town; the player's towns float in the main area's
  top-right corner as the adventure map's town list (a click opens one; [ and ] step through them). The main area is the town's 3D scene where its town type
  has a layout (every playable town type has one), else the faction's key painting; a layout the memory setting did not keep (ADR-558) is
  built when its town opens. During a switch the former town remains dimmed until the next town dissolves into view. The waiting panel names the destination after 0.3 seconds of rendered waiting.
  The hall, fort and a [landmark](../../papers/town-models/README.md) give each town its skyline (ADR-807).
  Use the same opening camera for all eight street plans (ADR-826). Turn buildings towards the paths and
  use changes of height to separate roofs. Even where two towns offer the same service, the shape of the
  building, the way into it and the materials should belong to the place.
  Every building and dwelling line has a distinct model at each level (ADR-808). Scaffolding surrounds a building on the day
  it goes up. Unbuilt plots are bare land. Once the town has the Capitol its two closed dwelling plots hold citizens' homes.
  Streets and houses fill the town in three steps as the hall grows from village to town to city.
  Keep the edges open to the faction's landscape at every level (ADR-809). The fort, citadel and castle show their
  defences on the keep's plot. The perimeter walls and moat belong to the siege battlefield.
  A built Fort, Citadel or Castle flies two banners (ADR-844). Each faction has a distinctive banner shape and emblem.
  When a town changes hands, the banners keep the town's shape and emblem but take the new owner's colour.
  Neutral towns use grey. Streets stay clear of flags, and the bottom bar identifies the garrison hero without a separate banner.
  The pointer over a building outlines it in bronze and
  shows the hand, and the status bar names it and says whether it can be built or upgraded, or what that waits for; a click opens its window (or
  its information, for one without a window) and a right click its information. Bare land the town can still build on picks too: it shows
  a ghost of its building, and a click opens the Hall with that building selected. ← and → (the controller's d-pad) walk the plots as a
  ring round the town, Enter (A) opens the one reached. The scene opens at the town's hero shot: Q and E turn it up to 25° either way,
  the wheel or + and − zoom in two steps; a building's window opens at once while the camera eases toward the building behind it, and
  back when the window closes. A new building closes the window and plays its construction scene (at instant speed neither): the camera eases to it and it rises
  through its scaffolding in dust (with the Capitol, the citizens' homes too), 1.5 s at normal speed, by the speed setting for the
  player's own heroes (none at instant); a click ends it. From the map the screen fades through black into the hero shot (0.5 s, by the
  same setting, none at instant), and the town's scene is loaded ahead, so it opens at once. The
  adventure map and its side panels are put away while the scene shows. The bottom bar, as tall as two [army rows](camera-and-ui.md#camera-and-ui)
  (ADR-433), holds square icon buttons in grids as the adventure map's action grid, left to right: the faction's emblem; Swap, Exchange
  (the garrison hero and the visitor trade on the exchange screen, HXS-6) and the garrison hero's button (into the garrison or lead out)
  in a column; the garrison over the visiting hero (a click on the visitor's portrait opens the hero screen); the action strip two wide
  and four high (Split, One, Spread, Singles, Gather, Send, Send all and Dismiss for the picked stack; Dismiss asks first); the windows'
  eight quick buttons and the governor in a fixed 3×3 grid (unbuilt services are greyed, Hall and Recruitment always open, ADR-435).
  Click a building without a window in the town scene for its information. The right side shows daily income, next Monday's growth (its tooltip gives each line's, with the
  parts where there is more than the base: fort, artifacts, growth building, Grail; next week's event is drawn on Monday)
  and seven quick recruitment slots arranged three over four. The far-right column holds Recruit all above
  Upgrade all (asks first). Follow the [seven-dwelling rule](../towns-and-economy.md#creature-tech-tree).
  Reserve one position per tier and two for additional choices. Show unbuilt positions as blank cells,
  placing spare choices at the earliest eligible tiers. Built dwellings show their available counts,
  including zero. Click a creature to open its dwelling. Recruitment
  lists all built dwellings. The date is in the status bar.
  - **Recruitment and bulk actions** (ADR-695). A single pennant opens Recruitment. Layered pennants with
    a plus open the Recruit all preview. Give Upgrade all and Recruit all the same button size, icon size and
    clickable area as the town service grid at every UI scale. Keep the plan and price visible before purchase.
- **Windows**: one at a time over the dimmed main area, as large as it; Escape closes it, a second Escape leaves the town. B, R,
  G, V, M, S, F and C open the Hall, Recruitment, the Mage guild, the Tavern, the Marketplace, the Blacksmith, the Fort and the Caravan; U
  is Upgrade all, H the visiting hero's screen, Space swaps the heroes, X opens their exchange.
  - **Hall**: the buildings in columns by kind (Core, Military, Magic, Dwellings, Unique; the `kind` column of `buildings.csv`) as tiles
    with distinct building silhouettes and a separate state symbol (ADR-699, ADR-700). Dwellings show the creature.
    Show the state symbol at the top right with diamonds below it filled through the displayed level. Keep the wording on hover.
    Show the full cost in the status bar on hover or focus and in the details modal. Mark unaffordable tiles with a red
    exclamation point and highlight amounts the treasury cannot cover. Draw requirements as lines between tiles. Hovering a tile lights its chain of requirements
    and dims the rest. The dwellings stand as the 7-of-9 block, a column per tier. Clicking a tile opens a modal showing the next
    level, its cost with what is lacking, the requirements as ✓ / ✗ buttons that select them, what it gives, the refusal, Build and
    **Show in town** (the Hall closes and a ghost of that level stands on its plot until Escape or a click); a dwelling that would close
    others draws them crossed through, with the warning in the modal. Escape returns to the tree.
  - **Recruitment**: three columns. On the left, over the window's whole height with the title beside it, the town's nine creatures in
    five rows by tier, as large as the height lets them be, with how many wait; the unbuilt ones faded but selectable; one picked.
    Beside them its creature card with pressed Base and Upgraded portraits when both exist, and **Recruit** for the creature shown (greyed while its
    dwelling is not built, and for the upgraded one until it is upgraded) and Recruit all under it. The 512 px portrait on its faction's
    backdrop fits the space above the armies. A dwelling on the strip opens its card, building and upgrade controls.
    **Recruit** lets the player choose the garrison or visiting hero, defaulting to the garrison when both have room. **Recruit all**
    lists each stack, stock, expected growth and destination above the combined price. Both deliver immediately.
  - **Map dwellings** and town recruitment share stack portraits and the quantity dialog with caravan hiring (ADR-688).
    Show stock, expected growth next Monday before the week event, destination, arrival, unit price, total and remaining funds.
    The slider, typed number, single steps, Half, a week's growth when available and affordable Max all update the same order.
    Direct hires join the visiting hero at that hero's price. Caravan hires use the destination governor's discount.
  - **Mage guild**: a shelf per level, dark with what it needs until built; the spell buildings' spells framed in their school's colour;
    the visiting hero's known spells marked, those learned on this visit marked apart, those it cannot learn greyed with the reason; the
    spell book is bought here. The war lodge shows the warcries by level.
  - **Tavern** (ADR-784). Keep the Thieves' Guild, weekly rumour and Hire with its gold cost in the header.
    Show up to four named 128 px portraits in two columns, with the selected hero rimmed in the player's colour.
    The middle shows the hero as hired, including crest, name, level, class, primary stats, experience, mana and
    movement. Show return and refusal details below those stats. Beside them, skills scroll by groups of three
    with three rows visible. The seven read-only army slots span both sections. On the right, show the spell book,
    war machines and artifacts in a three-column grid with vertical scrolling beyond nine slots. The book opens
    for reading. Align the preferred creature, specialty and starting spell beneath the grid with the army row.
    Keep the 72 px slots and the same layout when switching candidates.
  - **Marketplace** (ADR-697). Each side shows six resource pictures with stock counts. Name the resource and
    the side in the status bar on hover or focus. Keep the pair, rate, quantity slider, Max, resulting balances
    and Trade visible in the centre. Show the Resource Silo's income and allow sending to an ally when available.
  - **Fort**: the walls, keep, towers, gate and moat of its level,
    the next level's gain, the garrison's strength and the siege bonus of the town's buildings.
  - **Caravan** lists owned dwellings and stores in reach, including depleted sources, and the incoming and outgoing caravans.
    Selecting a garrison stack adds destinations for sending all or part of it. Review the destination, estimated arrival day and
    total charge before dispatch. Estimates use the owner's remembered map and visible heroes, assuming unexplored ground
    is passable. Dispatch checks the actual route. A resource pickup takes all stored goods and shows the provider's next yield.
  - **Blacksmith** cards keep machine stats, the visiting hero's ownership and price aligned, including on unavailable purchases.
    The **governor** window compares the current governor and the selected candidate on Stewardship, both discounts, incoming
    caravan capacity and the town's marketplace contribution. It names any other post the candidate would leave.
  - The **Undead Transformer** has a button below Upgrade all when built. It pairs each input with its output and names the garrison or visiting hero in both the list and the
    final review. Choose at most one result per stack. Cancel has initial focus and keeps the selections. Convert commits the
    reviewed stacks together after a permanent loss warning.
- The 2D harness keeps the earlier one-screen town panel as a tool (TOWN-16).
