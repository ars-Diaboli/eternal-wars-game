# Heroes and exchange

[Guide index](../presentation.md)

## Hero and exchange screens
<a id="hero-screen"></a>
ADR-407, ADR-460, ADR-461, ADR-463 and ADR-689. See the [hero screen plan](../../papers/hero-screen-plan.md).
- **Hero screen** (H, the hero card or the hero list): one page over the map, which scrolls only when the window is too small for it; its
  close button stands at the very end of the resources' bar above it (ADR-463). Every panel is 16 px inside at the sides and 12 px at the
  top and bottom. Under 1,600 px of UI width the portrait card is narrower and gear tiles measure 50 px instead of 72.
  - **Portrait card** (left). The portrait has a frame in the player's colour. Beside it, the hero's gold name sits above the level,
    class and four primary stats. Click the name for hero information, including the map biography in detailed view.
    Below the portrait, the faction crest comes first, followed by the preferred creature and specialty. The creature tooltip names
    the creature, its upgrade and the battle bonus. Morale, luck and scouting align to the right of that row. Each stat shows its
    value below the icon and lists the sources in its tooltip. Experience, mana and movement are
    icons before bars with "current/total" inside (experience out of what the next level needs); the status bar adds how much is left to
    the next level and what a day's movement is made of. When level-ups wait, a line with Open.
    Below 1920 × 1080 the hero screen shows two groups of three secondary skills per row with 8 px between groups.
    At 1920 × 1080 and above, each group has its own row of 80 px icons. Each learned skill shows its level as I … IV
    on the spell book's rank badge (ADR-502). The heading stays "Secondary skills" (ADR-755). Hover or focus a skill to read its name, effective level and
    effect on the status bar. Unlearned skills are dim.
    A click or controller Y opens the information window, with the highest level, the group's points and what artifacts add.
  - **Dismiss hero** sits at the foot of the portrait card. The question names the hero and lists the troops,
    machines, spell book, equipped and carried items and governorships that will be lost. It explains whether
    the hero can return at level one and whether the town keeps its garrison. Cancel has initial focus.
  - **Paper doll** (centre, ADR-701, ADR-704). Both screens show plate for Might or hooded robes for Magic.
    Each has a male and a female cut, chosen from the displayed portrait. Equipment appears only in the slots
    over the figure. Centre the helmet on the head, armour on the chest and boots on the feet, with the neck and cloak at the shoulders,
    weapon and shield at the hands, rings at the hips and four miscellaneous slots in a column on the left.
    Keep the feet close together under the boots slot (ADR-707). Fit the figures to adult proportions
    with the inseam just below halfway and the knees about 28% of standing height above the soles.
    Allow for the extra height of a pointed hood (ADR-708). Both robes part above the knees to show
    trousers and tall boots. The male coat has long embroidered side panels. The female robe has curved,
    overlapping folds and a modest flare that leaves the ring slots clear.
    Empty slots have a translucent fill and an outline. Leave the inside blank and show the slot name
    on hover or focus. Use solid fills in high contrast. Dim the figure while an artifact is picked or
    dragged so valid destinations stand out.
  - **War machines** occupy three places at the top left of each figure on both screens (ADR-710, ADR-712).
    Leave a gap before the four miscellaneous slots and align the last slot with the bottom of the equipment area.
    Scale the figure proportionally to fit, keeping the artifact tiles the same size as the backpack tiles.
    In both views, show machine names and
    availability in the status bar on hover or focus (ADR-699). Keep
    “Siege only” visible for an offensive machine below Advanced Ballistics. On the Hero screen, use the same blank
    recessed cells as other empty slots. On Exchange, mark absent machines with a dashed slot and a dim icon.
    Keep “Missing” if the empty slot can be mistaken for disabled equipment. Inspection sheets retain machine names.
  - **Equipment actions** use an artifact-sized spell book at the top right and Take off all at the bottom right.
    On the hero screen, place the first relic name above Join or Take apart to the left of the boots.
    On Exchange, keep the relic name and action above and below Take off all respectively.
    Ctrl + Tab toggles the hero screen's book. During an exchange each hero's book
    opens for inspection only. Escape returns to the same transfer.
  - **Artifact descriptions** (ADR-757): what it gives, after its slot when it is carried; a relic's or set's piece adds the whole and how
    many of its pieces are worn; a carried one what putting it on would change if that is more than its own bonus, or why it cannot be worn.
    The information window has the rarity, what the whole gives and each piece worn, carried or missing (ADR-501).
  - **Backpack** (beside the doll): the count, the sort and the slot filter over a five-wide grid that shows as many rows as its box holds,
    more only as the artifacts need, so its scroll bar shows only when they do not fit.
  - **Heroes** (right): the player's heroes in a column from the top, the shown one raised; a click switches ([ and ] too).
  - **Army** sits below the gear. Beside its seven square slots, hover or focus the **Loose** or **Tight** icon to preview
    the starting troop columns. The diagram and army share a frame. Start at two visible squares across and widen
    to fit the deployed stacks. Each number identifies the army slot. The pressed icon shows the chosen formation (ADR-462, ADR-692).
- **Exchange** opens between two heroes on the map or a visiting hero and a garrison hero in town. Their equipment
  and backpacks face each other. Each army sits below its inventory and the right army in town is the garrison.
  At narrow widths **Hero cards** switches both inventories to portrait cards and back.
  - The centre names the sender, recipient and selection. Picking an item or stack sets the direction. **Reverse
    direction** clears the pick and exchanges the roles. The army headings preview both outcomes for the selected
    transfer, a specific destination or a focused group action. The quantity dialog updates the two counts together.
  - Group one-way transfers by scope and keep both swaps together in a separate group (ADR-697). Keep the
    scope of Transfer All explicit. Outline the destination backpack once and highlight the specific slot under
    the pointer. Keep the full movement instruction in the status bar and the selection and outcome in the panel.
  - **Transfer selected** sends one stack or artifact. **Split and send** chooses the quantity to send across.
    **Split** uses a free slot in the same row. **Send kind** sends all stacks of the selected creature.
  - **Transfer All** gives all eligible troops, machines and artifacts. Each category can also move separately.
    Swapping armies and swapping worn gear are separate actions. **Undo** (Ctrl + Z) restores both sides to when
    the exchange opened. **Done** ends the exchange.
  - Dragging, hover badges and click-to-place share the army and artifact shortcuts. Alt, Shift and Ctrl with
    Left or Right give the army, artifacts or everything respectively. Space swaps armies and Ctrl + Space swaps worn gear.
- **Refusals** go to the status bar; a button the rules refuse is greyed with the reason in its tooltip.
- **Mirror**: the map's mirror runs the hero screen's columns the other way; the exchange keeps the mover on the left.
- **Controller and keyboard**: Tab and the arrows (the d-pad) move the focus, which a bright rim marks; Enter (A) acts on the focused
  control (an artifact: put on or take off); Y opens the focused control's information window and closes it; X or the Menu key lists the
  focused stack's or artifact's actions (the strip's buttons, put on or take off, give to the other hero, Information), a refused one
  greyed with its reason; B or Escape closes.
- The LAN chat hides while a town, hero or exchange screen is open.
