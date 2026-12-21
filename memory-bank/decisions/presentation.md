# Decisions: Presentation and UI

**Covers**: Art direction, the camera, terrain and fog drawing, the HUD, layout and theme, information windows, icons, cursors and heraldry, atmosphere, effects and audio.

**Current rules**: [docs/design/presentation.md](../../docs/design/presentation.md), [docs/content/prompts/](../../docs/content/prompts/). The design and technical docs state the rules as they are now; the ADRs below are the reasons and the history. A later ADR can change an earlier one: check the status and the [index](README.md) before relying on one.

| ADR | Title | Status |
|---|---|---|
| [008](#adr-008-homm-inspired-not-a-clone-dark-fantasy-realistic-presentation) | HoMM-inspired, not a clone; dark-fantasy realistic presentation | accepted |
| [022](#adr-022-strategy-camera) | Strategy camera | accepted |
| [095](#adr-095-speed-settings-and-hero-walking-implementation-2026-10-29) | Speed settings and hero walking (implementation, 2026-10-29) | implemented |
| [154](#adr-154-right-click-information-windows-and-detailed-tooltips-adr-118-ui-3-cd-adr-125-2026-11-09) | Right-click information windows and "Detailed tooltips" (ADR-118 UI-3 c–d, ADR-125, 2026-11-09) | implemented |
| [156](#adr-156-the-configurable-layout-and-the-layout-tab-adr-118-ui-3-2026-11-09) | The configurable layout and the "Layout" tab (ADR-118 UI-3, 2026-11-09) | implemented; partly superseded |
| [163](#adr-163-the-spacing-pass-the-main-menus-picture-and-small-usability-fixes-adr-101-adr-118-ui-3-b-2026-11-09) | The spacing pass, the main menu's picture and small usability fixes (ADR-101, ADR-118, UI-3 b, 2026-11-09) | implemented |
| [176](#adr-176-fog-of-war-looks-a-starry-void-or-clouds-opening-as-the-hero-walks-2026-11-11) | Fog of war looks: a starry void or clouds, opening as the hero walks (2026-11-11) | accepted |
| [178](#adr-178-information-windows-for-the-kingdom-overview-the-tavern-and-the-decision-prompts-adr-154-2026-11-11) | Information windows for the kingdom overview, the tavern and the decision prompts (ADR-154, 2026-11-11) | implemented |
| [179](#adr-179-a-rounder-smoother-fog-edge-half-the-stars-coloured-like-real-ones-adr-176-2026-11-11) | A rounder, smoother fog edge; half the stars, coloured like real ones (ADR-176, 2026-11-11) | accepted |
| [183](#adr-183-the-ground-is-one-splat-shaded-mesh-the-tile-grid-is-an-overlay-and-a-setting-adr-011-adr-182-2026-11-13) | The ground is one splat-shaded mesh; the tile grid is an overlay and a setting (ADR-011, ADR-182, 2026-11-13) | implemented |
| [186](#adr-186-fullscreen-short-resource-amounts-a-status-bar-along-the-bottom-and-centred-pop-ups-adr-118-adr-156-owner-notes-2026-11-16) | Fullscreen, short resource amounts, a status bar along the bottom and centred pop-ups (ADR-118, ADR-156, owner notes, 2026-11-16) | accepted; partly superseded |
| [190](#adr-190-a-long-press-opens-the-information-window-on-touch-adr-154-roadmap-2026-11-16) | A long press opens the information window on touch (ADR-154, roadmap, 2026-11-16) | implemented |
| [191](#adr-191-the-ui-theme-and-the-homm-style-side-panel-adr-118-adr-156-adr-163-adr-186-roadmap-2026-11-16) | The UI theme and the HoMM-style side panel (ADR-118, ADR-156, ADR-163, ADR-186, roadmap, 2026-11-16) | implemented; partly superseded |
| [200](#adr-200-terrains-blend-by-height-on-the-adventure-map-adr-183-2026-11-17) | Terrains blend by height on the adventure map (ADR-183, 2026-11-17) | implemented |
| [204](#adr-204-cursors-icon-only-buttons-a-status-bar-on-every-screen-sorted-map-lists-difficulty-icons-adr-116-adr-186-adr-201-owner-notes-2026-11-17) | Cursors, icon-only buttons, a status bar on every screen, sorted map lists, difficulty icons (ADR-116, ADR-186, ADR-201, owner notes, 2026-11-17) | accepted; partly superseded |
| [207](#adr-207-the-ground-is-drawn-in-chunks-editor-strokes-redraw-only-what-they-reach-adr-183-adr-197-2026-11-17) | The ground is drawn in chunks; editor strokes redraw only what they reach (ADR-183, ADR-197, 2026-11-17) | implemented |
| [208](#adr-208-map-objects-are-drawn-in-batches-captions-show-nearby-or-under-the-pointer-adr-031-adr-207-2026-11-18) | Map objects are drawn in batches; captions show nearby or under the pointer (ADR-031, ADR-207, 2026-11-18) | implemented |
| [209](#adr-209-the-ground-is-shown-as-a-smooth-surface-each-tile-drawn-as-2--2-squares-adr-182-adr-207-2026-11-18) | The ground is shown as a smooth surface, each tile drawn as 2 × 2 squares (ADR-182, ADR-207, 2026-11-18) | implemented |
| [210](#adr-210-the-adventure-maps-action-buttons-are-a-3--3-grid-in-a-corner-of-their-own-with-a-spell-book-adr-156-adr-191-adr-204-owner-notes-2026-11-18) | The adventure map's action buttons are a 3 × 3 grid in a corner of their own, with a spell book (ADR-156, ADR-191, ADR-204, owner notes, 2026-11-18) | implemented; partly superseded |
| [211](#adr-211-faction-crests-stand-beside-a-faction-wherever-the-ui-names-one-owners-heraldry-sheets-2026-11-18) | Faction crests stand beside a faction wherever the UI names one (owner's heraldry sheets, 2026-11-18) | — |
| [212](#adr-212-terrain-borders-blend-over-two-thirds-of-a-tile-a-picture-repeats-every-16-tiles-with-the-repeat-hidden-owner-2026-11-18) | Terrain borders blend over two thirds of a tile; a picture repeats every 16 tiles with the repeat hidden (owner, 2026-11-18) | partly superseded by ADR-415 |
| [240](#adr-240-the-splat-reads-adventure-only-pictures-and-normal-roughness-and-occlusion-maps-owner-adr-183-2026-11-19) | The splat reads adventure-only pictures and normal, roughness and occlusion maps (owner, ADR-183, 2026-11-19) | implemented; strengths superseded by ADR-473 |
| [244](#adr-244-ground-textures-each-terrain-its-own-saturated-colour-and-structure-at-a-30-m-scale-the-mood-comes-from-light-and-grading-owner-adr-183-2026-11-20) | Ground textures: each terrain its own saturated colour and structure, at a 30 m scale; the mood comes from light and grading (owner, ADR-183, 2026-11-20) | accepted; partly superseded by ADR-415, ADR-458 |
| [245](#adr-245-asset-prompts-for-spells-creatures-heroes-and-towns-ui-pieces-roads-and-rivers-the-puzzle-map-and-the-environment-cursors-in-grey-iron-one-layout-for-every-prompt-file-owner-adr-116-adr-204-adr-244-2026-11-20) | Asset prompts for spells, creatures, heroes and towns, UI pieces, roads and rivers, the puzzle map and the environment; cursors in grey iron; one layout for every prompt file (owner, ADR-116, ADR-204, ADR-244, 2026-11-20) | accepted |
| [246](#adr-246-town-screen-overhaul-a-3d-town-scene-with-full-town-windows-planned-in-six-steps-owner-adr-050-adr-114-adr-223-2026-11-20) | Town screen overhaul: a 3D town scene with full town windows, planned in six steps (owner, ADR-050, ADR-114, ADR-223, 2026-11-20) | accepted |
| [248](#adr-248-icons-and-portraits-painted-realistically-not-as-cartoons-new-style-blocks-and-an-anti-cartoon-negative-owner-adr-116-adr-245-2026-11-20) | Icons and portraits painted realistically, not as cartoons: new style blocks and an anti-cartoon negative (owner, ADR-116, ADR-245, 2026-11-20) | accepted |
| [249](#adr-249-prompts-ready-to-paste-one-block-a-sheet-at-most-a-lead-and-an-item-elsewhere-negatives-joined-in-advance-owner-adr-245-adr-248-2026-11-20) | Prompts ready to paste: one block a sheet, at most a lead and an item elsewhere, negatives joined in advance (owner, ADR-245, ADR-248, 2026-11-20) | accepted |
| [284](#adr-284-faction-key-paintings-set-each-towns-look-owner-adr-008-adr-246-adr-248-2026-11-22) | Faction key paintings set each town's look (owner, ADR-008, ADR-246, ADR-248, 2026-11-22) | accepted |
| [285](#adr-285-creature-portraits-in-2--2-sheets-creature-and-puzzle-prompts-redone-to-the-key-paintings-rocky-ground-is-dark-granite-owner-adr-284-2026-11-22) | Creature portraits in 2 × 2 sheets; creature and puzzle prompts redone to the key paintings; rocky ground is dark granite (owner, ADR-284, 2026-11-22) | accepted |
| [289](#adr-289-creature-portraits-in-high-contrast-with-plain-bases-and-clearly-upgraded-upgrades-academy-creatures-redone-owner-adr-285-2026-11-22) | Creature portraits in high contrast with plain bases and clearly upgraded upgrades; Academy creatures redone (owner, ADR-285, 2026-11-22) | accepted; partly superseded |
| [292](#adr-292-town-screen-answers-the-proposals-no-creatures-or-hero-models-in-the-scene-art-after-the-key-paintings-town-14--town-23-owner-adr-246-2026-11-22) | Town screen answers: the proposals, no creatures or hero models in the scene, art after the key paintings (TOWN-14 … TOWN-23, owner, ADR-246, 2026-11-22) | accepted |
| [293](#adr-293-sylvan-creatures-redone-to-the-owners-review-owner-adr-289-2026-11-22) | Sylvan creatures redone to the owner's review (owner, ADR-289, 2026-11-22) | implemented; partly superseded |
| [294](#adr-294-town-screen-steps-0-and-1-the-shell-behind---town-screennew-havens-style-frame-two-font-pairings-nine-slice-frames-the-shared-widgets-the-heroes-swap-adr-246-adr-292-2026-11-22) | Town screen steps 0 and 1: the shell behind --town-screen=new, Haven's style frame, two font pairings, nine-slice frames, the shared widgets, the heroes' swap (ADR-246, ADR-292, 2026-11-22) | implemented |
| [296](#adr-296-town-screen-step-2-the-windows-over-the-key-painting-the-overview-and-plans-in-core-recruit-all-upgrade-all-dismissing-renaming-the-rumour-table-resource-for-resource-sending-to-an-ally-town-17-adr-246-adr-292-2026-11-22) | Town screen step 2: the windows over the key painting, the overview and plans in core, Recruit all, Upgrade all, dismissing, renaming, the rumour table, resource for resource, sending to an ally (TOWN-17, ADR-246, ADR-292, 2026-11-22) | implemented |
| [297](#adr-297-town-screen-step-3-task-1-the-3d-town-scene-behind-the-bars-plots-read-from-layout-scenes-greybox-blocks-hover-and-pick-adr-246-adr-292-2026-11-22) | Town screen step 3, task 1: the 3D town scene behind the bars, plots read from layout scenes, greybox blocks, hover and pick (ADR-246, ADR-292, 2026-11-22) | implemented |
| [299](#adr-299-hero-portraits-womens-hair-medium-to-long-a-pose-of-each-kind-on-every-sheet-owner-adr-298-2026-11-22) | Hero portraits: women's hair medium to long, a pose of each kind on every sheet (owner, ADR-298, 2026-11-22) | accepted |
| [300](#adr-300-town-screen-step-3-task-2-greybox-layouts-for-the-eight-towns-after-their-key-paintings-the-layout-check-in-the-game-the-towns-painting-as-the-sky-adr-246-adr-292-adr-297-2026-11-22) | Town screen step 3, task 2: greybox layouts for the eight towns after their key paintings, the layout check in the game, the town's painting as the sky (ADR-246, ADR-292, ADR-297, 2026-11-22) | implemented |
| [301](#adr-301-town-screen-step-3-task-3-plot-states-walls-as-the-siege-has-them-streets-by-the-town-hall-banners-and-the-garrison-heros-banner-town-15-town-19-town-22-adr-291-2026-11-22) | Town screen step 3, task 3: plot states, walls as the siege has them, streets by the town hall, banners and the garrison hero's banner (TOWN-15, TOWN-19, TOWN-22, ADR-291, 2026-11-22) | implemented |
| [302](#adr-302-town-screen-step-3-task-4-the-town-camera-turned-25-round-the-town-and-zoomed-in-two-steps-by-the-lens-easing-toward-a-building-behind-its-window-town-14-adr-292-2026-11-22) | Town screen step 3, task 4: the town camera, turned ±25° round the town and zoomed in two steps by the lens, easing toward a building behind its window (TOWN-14, ADR-292, 2026-11-22) | implemented |
| [304](#adr-304-town-screen-step-3-tasks-5-and-6-the-bronze-outline-picking-unused-land-the-ring-of-plots-show-in-town-and-the-construction-scene-town-14-town-15-adr-090-adr-292-2026-11-23) | Town screen step 3, tasks 5 and 6: the bronze outline, picking unused land, the ring of plots, "Show in town" and the construction scene (TOWN-14, TOWN-15, ADR-090, ADR-292, 2026-11-23) | implemented |
| [306](#adr-306-town-screen-step-3-task-7-the-fade-through-black-into-the-hero-shot-and-the-layout-loaded-ahead-town-23-adr-090-adr-292-2026-11-23) | Town screen step 3, task 7: the fade through black into the hero shot and the layout loaded ahead (TOWN-23, ADR-090, ADR-292, 2026-11-23) | implemented; partly superseded by ADR-558 |
| [308](#adr-308-town-screen-step-3-task-8-the-budget-overlay-the-town-scenes-budget-set-and-a-layouts-resources-let-go-town-23-adr-294-adr-306-2026-11-23) | Town screen step 3, task 8: the budget overlay, the town scene's budget set and a layout's resources let go (TOWN-23, ADR-294, ADR-306, 2026-11-23) | implemented; partly superseded by ADR-558 |
| [309](#adr-309-the-adventure-hud-redesign-one-arrangement-mirrored-parts-along-the-edges-and-a-bottom-row-of-equal-panels-icon-only-buttons-in-a-2--5-grid-adr-156-adr-186-adr-191-adr-204-adr-210-owners-mockups-2026-11-24) | The adventure HUD redesign: one arrangement, mirrored; parts along the edges and a bottom row of equal panels; icon-only buttons in a 2 × 5 grid (ADR-156, ADR-186, ADR-191, ADR-204, ADR-210, owner's mockups, 2026-11-24) | accepted |
| [310](#adr-310-the-adventure-huds-frames-drawn-by-a-shader-a-bevelled-dark-panel-with-a-lit-worn-grey-rim-slots-sunk-in-the-panel-opacity-a-setting-adr-191-adr-294-adr-309-owner-2026-11-24) | The adventure HUD's frames drawn by a shader: a bevelled dark panel with a lit, worn grey rim; slots sunk in; the panel opacity a setting (ADR-191, ADR-294, ADR-309, owner, 2026-11-24) | implemented |
| [311](#adr-311-every-frame-of-the-game-drawn-by-the-shader-windows-dialogs-tooltips-cards-buttons-the-rest-of-the-theme-in-its-grey-adr-191-adr-294-adr-310-owner-2026-11-24) | Every frame of the game drawn by the shader: windows, dialogs, tooltips, cards, buttons; the rest of the theme in its grey (ADR-191, ADR-294, ADR-310, owner, 2026-11-24) | implemented |
| [312](#adr-312-the-ui-icons-and-the-cursors-in-aluminium-ui-element-promptsmd-down-to-the-backgrounds-adr-116-adr-204-adr-311-owner-2026-11-24) | The UI icons and the cursors in aluminium; ui-element-prompts.md down to the backgrounds (ADR-116, ADR-204, ADR-311, owner, 2026-11-24) | accepted |
| [313](#adr-313-the-town-list-in-its-own-panel-the-hero-lists-twin-the-side-column-down-to-the-minimap-adr-309-owner-2026-11-25) | The town list in its own panel, the hero list's twin; the side column down to the minimap (ADR-309, owner, 2026-11-25) | implemented |
| [314](#adr-314-the-battle-hud-restyle-side-plates-a-bottom-row-of-the-stack-panel-the-timeline-and-a-4--2-action-grid-spells-and-warcries-in-a-battle-spell-book-an-attack-estimate-with-kills-and-the-return-blow-adr-110-adr-156-adr-195-adr-309-owner-2026-11-26) | The battle HUD restyle: side plates, a bottom row of the stack panel, the timeline and a 4 × 2 action grid; spells and warcries in a battle spell book; an attack estimate with kills and the return blow (ADR-110, ADR-156, ADR-195, ADR-309, owner, 2026-11-26) | accepted |
| [315](#adr-315-on-a-narrow-screen-the-action-buttons-move-up-above-the-bottom-row-the-army-strip-takes-their-place-adr-309-owner-2026-11-25) | On a narrow screen the action buttons move up above the bottom row; the army strip takes their place (ADR-309, owner, 2026-11-25) | implemented |
| [316](#adr-316-the-minimap-fills-its-slot-and-its-panel-takes-at-most-a-third-of-the-screens-height-switch-level-and-hero-screen-leave-the-action-grid-2--4-adr-309-owner-2026-11-25) | The minimap fills its slot and its panel takes at most a third of the screen's height; Switch level and Hero screen leave the action grid (2 × 4) (ADR-309, owner, 2026-11-25) | implemented |
| [317](#adr-317-notice-cards-for-what-the-player-must-not-miss-the-rest-on-the-status-line-more-than-four-answers-as-a-scrolling-list-hud-1-hud-2-owner-2026-11-25) | Notice cards for what the player must not miss, the rest on the status line; more than four answers as a scrolling list (HUD-1, HUD-2, owner, 2026-11-25) | implemented |
| [318](#adr-318-academy-creatures-redone-to-the-owners-second-review-owner-adr-289-2026-11-26) | Academy creatures redone to the owner's second review (owner, ADR-289, 2026-11-26) | accepted |
| [319](#adr-319-sylvan-sheet-s4-to-the-owners-second-review-an-antlered-moon-doe-a-bare-unicorn-faint-treant-faces-owner-adr-293-2026-11-26) | Sylvan sheet S4 to the owner's second review: an antlered moon doe, a bare unicorn, faint treant faces (owner, ADR-293, 2026-11-26) | accepted |
| [321](#adr-321-dungeon-sheet-d2-to-the-owners-review-medusa-archers-a-bare-headed-minotaur-guard-owner-adr-289-2026-11-26) | Dungeon sheet D2 to the owner's review: medusa archers, a bare-headed minotaur guard (owner, ADR-289, 2026-11-26) | accepted |
| [322](#adr-322-dungeon-sheet-d3-to-the-owners-review-young-shadow-witches-with-shadow-bolts-no-orb-owner-adr-289-2026-11-26) | Dungeon sheet D3 to the owner's review: young shadow witches with shadow bolts, no orb (owner, ADR-289, 2026-11-26) | accepted |
| [323](#adr-323-dungeon-sheet-d4-to-the-owners-review-a-maroon-scorpicore-without-armour-or-glow-eye-and-mouth-spheres-with-eyestalks-owner-adr-289-2026-11-26) | Dungeon sheet D4 to the owner's review: a maroon scorpicore without armour or glow, eye-and-mouth spheres with eyestalks (owner, ADR-289, 2026-11-26) | accepted |
| [324](#adr-324-dungeon-sheet-d1-to-the-owners-review-hunched-eyeless-troglodytes-masked-scouts-and-stalkers-with-long-blades-owner-adr-289-2026-11-26) | Dungeon sheet D1 to the owner's review: hunched eyeless troglodytes, masked scouts and stalkers with long blades (owner, ADR-289, 2026-11-26) | accepted |
| [325](#adr-325-haven-sheet-h1-to-the-owners-review-medieval-foot-soldiers-with-true-length-swords-a-long-spear-a-halberdier-guardian-owner-adr-289-2026-11-26) | Haven sheet H1 to the owner's review: medieval foot soldiers with true-length swords, a long spear, a halberdier guardian (owner, ADR-289, 2026-11-26) | accepted |
| [326](#adr-326-haven-sheet-h2-to-the-owners-review-a-longbow-archer-a-bigger-crossbow-a-two-handed-mace-and-war-hammer-owner-adr-289-2026-11-26) | Haven sheet H2 to the owner's review: a longbow archer, a bigger crossbow, a two-handed mace and war hammer (owner, ADR-289, 2026-11-26) | accepted |
| [327](#adr-327-haven-sheet-h4-to-the-owners-review-closed-helms-true-length-lances-zweihander-paladins-owner-adr-289-2026-11-27) | Haven sheet H4 to the owner's review: closed helms, true-length lances, zweihander paladins (owner, ADR-289, 2026-11-27) | accepted |
| [328](#adr-328-haven-sheet-h3-to-the-owners-review-hooded-monks-the-priests-cross-headed-staff-owner-adr-289-2026-11-27) | Haven sheet H3 to the owner's review: hooded monks, the priest's cross-headed staff (owner, ADR-289, 2026-11-27) | accepted |
| [329](#adr-329-haven-sheet-h5-to-the-owners-review-a-masked-celestial-maiden-a-seraph-with-one-pair-of-great-feathered-wings-owner-adr-289-2026-11-27) | Haven sheet H5 to the owner's review: a masked celestial maiden, a seraph with one pair of great feathered wings (owner, ADR-289, 2026-11-27) | accepted |
| [330](#adr-330-inferno-sheet-i1-to-the-owners-review-pot-bellied-imps-a-trident-for-the-familiar-unarmed-horned-demons-owner-adr-289-2026-11-27) | Inferno sheet I1 to the owner's review: pot-bellied imps, a trident for the familiar, unarmed horned demons (owner, ADR-289, 2026-11-27) | accepted |
| [331](#adr-331-inferno-sheet-i2-to-the-owners-review-rust-red-maned-hounds-flayer-tormentors-with-arm-blades-owner-adr-289-2026-11-27) | Inferno sheet I2 to the owner's review: rust-red maned hounds, flayer tormentors with arm blades (owner, ADR-289, 2026-11-27) | accepted |
| [332](#adr-332-inferno-sheet-i3-to-the-owners-review-female-succubi-the-chargers-as-fiery-horses-owner-adr-289-2026-11-27) | Inferno sheet I3 to the owner's review: female succubi, the chargers as fiery horses (owner, ADR-289, 2026-11-27) | accepted |
| [333](#adr-333-inferno-sheet-i4-to-the-owners-review-a-fleshed-pit-fiend-with-a-glaive-a-ravager-of-flesh-and-riveted-iron-owner-adr-289-2026-11-27) | Inferno sheet I4 to the owner's review: a fleshed pit fiend with a glaive, a ravager of flesh and riveted iron (owner, ADR-289, 2026-11-27) | accepted |
| [334](#adr-334-inferno-sheet-i6-to-the-owners-review-breeders-as-half-woman-brood-queens-on-a-swollen-insect-abdomen-owner-adr-289-2026-11-27) | Inferno sheet I6 to the owner's review: breeders as half-woman brood-queens on a swollen insect abdomen (owner, ADR-289, 2026-11-27) | accepted |
| [335](#adr-335-inferno-sheet-i5-to-the-owners-review-red-winged-devils-with-tridents-spike-crested-red-gogs-owner-adr-289-2026-11-27) | Inferno sheet I5 to the owner's review: red winged devils with tridents, spike-crested red gogs (owner, ADR-289, 2026-11-27) | accepted |
| [336](#adr-336-the-plague-bearer-becomes-the-zombie-necropolis-sheet-n1-to-the-owners-review-faded-grey-skeletons-an-axe-and-no-shield-then-sword-and-shield-owner-adr-289-2026-11-27) | The Plague Bearer becomes the Zombie; Necropolis sheet N1 to the owner's review: faded grey skeletons, an axe and no shield, then sword and shield (owner, ADR-289, 2026-11-27) | accepted |
| [337](#adr-337-necropolis-sheet-n2-to-the-owners-review-hairless-beast-like-ghouls-with-a-spined-alghoul-hooded-skull-faced-wights-owner-adr-289-2026-11-27) | Necropolis sheet N2 to the owner's review: hairless beast-like ghouls with a spined alghoul, hooded skull-faced wights (owner, ADR-289, 2026-11-27) | accepted |
| [338](#adr-338-necropolis-sheet-n3-to-the-owners-review-weavers-without-webs-wingless-caped-vampires-owner-adr-289-2026-11-27) | Necropolis sheet N3 to the owner's review: weavers without webs, wingless caped vampires (owner, ADR-289, 2026-11-27) | accepted |
| [339](#adr-339-necropolis-sheet-n4-to-the-owners-review-black-armoured-faceless-knights-violet--and-crimson-robed-liches-owner-adr-289-2026-11-27) | Necropolis sheet N4 to the owner's review: black-armoured faceless knights, violet- and crimson-robed liches (owner, ADR-289, 2026-11-27) | accepted |
| [340](#adr-340-haven-sheets-to-the-owners-second-review-full-height-figures-one-livery-for-the-upgrades-hidden-monk-faces-a-glory-and-an-archangel-owner-adr-289-2026-11-27) | Haven sheets to the owner's second review: full-height figures, one livery for the upgrades, hidden monk faces, a glory and an archangel (owner, ADR-289, 2026-11-27) | accepted |
| [341](#adr-341-every-creature-portrait-at-full-height-owner-adr-340-2026-11-27) | Every creature portrait at full height (owner, ADR-340, 2026-11-27) | accepted |
| [342](#adr-342-inferno-sheet-i1-to-the-owners-second-review-a-long-plain-trident-for-the-familiar-rhinoceros-horns-for-the-horned-demons-owner-adr-330-2026-11-27) | Inferno sheet I1 to the owner's second review: a long plain trident for the familiar, rhinoceros horns for the horned demons (owner, ADR-330, 2026-11-27) | accepted |
| [343](#adr-343-inferno-sheet-i2-to-the-owners-second-review-hounds-without-fire-an-upright-charred-lacerator-unlike-the-tormentor-owner-adr-331-2026-11-27) | Inferno sheet I2 to the owner's second review: hounds without fire, an upright charred lacerator unlike the tormentor (owner, ADR-331, 2026-11-27) | accepted |
| [344](#adr-344-inferno-sheet-i3-to-the-owners-second-review-a-plain-succubus-and-a-regal-crimson-mistress-a-bare-jet-black-charger-a-nightmare-in-orange-fire-owner-adr-332-2026-11-27) | Inferno sheet I3 to the owner's second review: a plain succubus and a regal crimson mistress, a bare jet-black charger, a nightmare in orange fire (owner, ADR-332, 2026-11-27) | accepted |
| [345](#adr-345-inferno-sheet-i4-to-the-owners-second-review-the-pit-fiends-juggernaut-and-ravager-after-the-later-3d-games-creatures-of-those-names-owner-adr-333-2026-11-27) | Inferno sheet I4 to the owner's second review: the pit fiends, juggernaut and ravager after the later 3D game's creatures of those names (owner, ADR-333, 2026-11-27) | accepted |
| [346](#adr-346-inferno-sheet-i5-to-the-owners-second-review-a-war-scythe-for-the-arch-devil-owner-adr-335-2026-11-27) | Inferno sheet I5 to the owner's second review: a war scythe for the arch devil (owner, ADR-335, 2026-11-27) | accepted |
| [347](#adr-347-stronghold-sheet-t1-to-the-owners-review-armless-harpies-the-wings-in-place-of-the-arms-owner-adr-289-2026-11-27) | Stronghold sheet T1 to the owner's review: armless harpies, the wings in place of the arms (owner, ADR-289, 2026-11-27) | accepted |
| [348](#adr-348-stronghold-sheet-t3-to-the-owners-review-a-long-scimitar-for-the-wolf-raider-owner-adr-289-2026-11-27) | Stronghold sheet T3 to the owner's review: a long scimitar for the wolf raider (owner, ADR-289, 2026-11-27) | accepted |
| [349](#adr-349-stronghold-sheet-t4-to-the-owners-review-bald-one-eyed-olive-green-cyclopes-owner-adr-289-2026-11-27) | Stronghold sheet T4 to the owner's review: bald one-eyed olive-green cyclopes (owner, ADR-289, 2026-11-27) | accepted |
| [350](#adr-350-stronghold-sheet-t2-to-the-owners-review-centaurs-without-a-shield-owner-adr-289-2026-11-27) | Stronghold sheet T2 to the owner's review: centaurs without a shield (owner, ADR-289, 2026-11-27) | accepted |
| [351](#adr-351-academy-sheet-a1-to-the-owners-review-a-stubby-bell-mouthed-brass-gun-for-the-master-gremlin-owner-adr-289-2026-11-27) | Academy sheet A1 to the owner's review: a stubby bell-mouthed brass gun for the master gremlin (owner, ADR-289, 2026-11-27) | accepted |
| [352](#adr-352-swamp-sheet-w1-to-the-owners-review-lean-lizardmen-a-spear-alone-and-then-a-spear-and-shell-shield-owner-adr-289-2026-11-27) | Swamp sheet W1 to the owner's review: lean lizardmen, a spear alone and then a spear and shell shield (owner, ADR-289, 2026-11-27) | accepted |
| [353](#adr-353-swamp-sheet-w4-to-the-owners-review-chitin-scaled-gorgons-without-steam-a-snake-like-wyvern-owner-adr-289-2026-11-27) | Swamp sheet W4 to the owner's review: chitin-scaled gorgons without steam, a snake-like wyvern (owner, ADR-289, 2026-11-27) | accepted |
| [354](#adr-354-swamp-sheet-w5-to-the-owners-review-a-three-headed-hydra-and-a-five-headed-chaos-hydra-with-maroon-accents-owner-adr-289-2026-11-27) | Swamp sheet W5 to the owner's review: a three-headed hydra and a five-headed chaos hydra with maroon accents (owner, ADR-289, 2026-11-27) | accepted |
| [355](#adr-355-swamp-sheet-w2-to-the-owners-review-a-four-winged-serpent-fly-with-a-true-snakes-tail-owner-adr-289-2026-11-27) | Swamp sheet W2 to the owner's review: a four-winged serpent fly with a true snake's tail (owner, ADR-289, 2026-11-27) | accepted |
| [356](#adr-356-swamp-sheet-w3-to-the-owners-review-six-legged-basilisks-a-cobra-hooded-greater-basilisk-owner-adr-289-2026-11-27) | Swamp sheet W3 to the owner's review: six-legged basilisks, a cobra-hooded greater basilisk (owner, ADR-289, 2026-11-27) | accepted |
| [357](#adr-357-conflux-earth-spirit-and-earth-elemental-to-the-owners-review-soil-and-clay-not-stone-no-moss-or-roots-owner-adr-320-2026-11-27) | Conflux earth spirit and earth elemental to the owner's review: soil and clay, not stone, no moss or roots (owner, ADR-320, 2026-11-27) | accepted |
| [358](#adr-358-conflux-psychic-and-magic-elementals-to-the-owners-review-muscular-legless-figures-of-violet-and-rainbow-energy-owner-adr-320-2026-11-27) | Conflux psychic and magic elementals to the owner's review: muscular legless figures of violet and rainbow energy (owner, ADR-320, 2026-11-27) | accepted; superseded by ADR-406 |
| [359](#adr-359-conflux-sheet-c1-to-the-owners-review-air-water-storm-and-ice-told-apart-by-shape-size-colour-and-material-owner-adr-320-2026-11-27) | Conflux sheet C1 to the owner's review: air, water, storm and ice told apart by shape, size, colour and material (owner, ADR-320, 2026-11-27) | accepted |
| [360](#adr-360-creature-portrait-sheets-of-two-base-and-upgrade-side-by-side-each-creature-fitted-whole-in-a-23-cell-owner-adr-341-2026-11-27) | Creature portrait sheets of two, base and upgrade side by side, each creature fitted whole in a 2:3 cell (owner, ADR-341, 2026-11-27) | accepted |
| [365](#adr-365-the-kappa-drawn-as-a-toad-owner-adr-352-2026-11-27) | The Kappa drawn as a toad (owner, ADR-352, 2026-11-27) | accepted |
| [367](#adr-367-the-naga-with-the-naga-heros-super-pale-skin-owner-adr-318-2026-11-27) | The Naga with the naga hero's super pale skin (owner, ADR-318, 2026-11-27) | accepted |
| [368](#adr-368-the-efreet-as-a-fire-djinn-and-the-golden-golem-as-a-gold-iron-golem-owner-adr-318-2026-11-27) | The efreet as a fire djinn and the golden golem as a gold iron golem (owner, ADR-318, 2026-11-27) | accepted |
| [369](#adr-369-the-giant-and-the-titan-closer-to-the-series-classic-look-owner-adr-318-2026-11-27) | The giant and the titan closer to the series' classic look (owner, ADR-318, 2026-11-27) | accepted |
| [370](#adr-370-the-blade-dancer-and-war-dancer-masked-owner-2026-11-27) | The blade dancer and war dancer masked (owner, 2026-11-27) | accepted |
| [371](#adr-371-the-pixie-and-sprite-with-bigger-wings-a-slim-sprite-gown-and-stronger-contrast-owner-2026-11-27) | The pixie and sprite with bigger wings, a slim sprite gown and stronger contrast (owner, 2026-11-27) | accepted |
| [372](#adr-372-the-shadow-mistress-and-matriarch-as-lean-dark-elf-battle-sorceresses-owner-2026-11-27) | The shadow mistress and matriarch as lean dark-elf battle sorceresses (owner, 2026-11-27) | accepted |
| [373](#adr-373-the-spectator-and-beholder-with-the-classic-beholders-shape-and-anatomy-owner-adr-323-2026-11-27) | The spectator and beholder with the classic beholder's shape and anatomy (owner, ADR-323, 2026-11-27) | accepted |
| [374](#adr-374-the-shadow-horror-and-reaper-as-faceless-beings-of-living-darkness-owner-2026-11-27) | The shadow horror and reaper as faceless beings of living darkness (owner, 2026-11-27) | accepted |
| [375](#adr-375-the-wight-in-a-black-robe-and-the-wraith-without-its-flame-owner-2026-11-27) | The wight in a black robe and the wraith without its flame (owner, 2026-11-27) | accepted |
| [376](#adr-376-the-zombie-and-flesh-golem-with-faces-of-their-own-the-golem-sewn-from-many-bodies-owner-2026-11-27) | The zombie and flesh golem with faces of their own, the golem sewn from many bodies (owner, 2026-11-27) | accepted |
| [377](#adr-377-the-mummys-arm-held-close-and-the-lich-dragon-two-headed-owner-adr-363-2026-11-27) | The mummy's arm held close and the lich dragon two-headed (owner, ADR-363, 2026-11-27) | accepted |
| [378](#adr-378-the-specter-faceless-under-its-veil-and-the-banshee-without-sound-waves-owner-2026-11-27) | The specter faceless under its veil and the banshee without sound waves (owner, 2026-11-27) | accepted |
| [379](#adr-379-the-lich-and-arch-lich-in-tattered-sorcerers-robes-drawn-from-the-series-liches-owner-2026-11-27) | The lich and arch lich in tattered sorcerer's robes drawn from the series' liches (owner, 2026-11-27) | accepted |
| [380](#adr-380-a-feral-clawed-vampire-and-a-vampire-lord-with-a-greatsword-owner-2026-11-27) | A feral clawed vampire and a vampire lord with a greatsword (owner, 2026-11-27) | accepted |
| [381](#adr-381-the-hell-hound-and-cerberus-as-lava-cracked-demon-hounds-after-the-owners-reference-owner-2026-11-27) | The hell hound and cerberus as lava-cracked demon hounds after the owner's reference (owner, 2026-11-27) | accepted |
| [382](#adr-382-the-imp-and-familiar-in-natural-proportions-not-cartoonish-owner-2026-11-27) | The imp and familiar in natural proportions, not cartoonish (owner, 2026-11-27) | accepted |
| [383](#adr-383-the-horned-demons-as-knuckle-walking-ram-horned-brutes-in-iron-shackles-after-the-owners-reference-owner-adr-342-2026-11-27) | The horned demons as knuckle-walking ram-horned brutes in iron shackles after the owner's reference (owner, ADR-342, 2026-11-27) | accepted |
| [384](#adr-384-the-tormentor-and-lacerator-as-eyeless-skinless-spiked-demons-with-hooked-claws-after-the-owners-reference-owner-adr-343-2026-11-27) | The tormentor and lacerator as eyeless, skinless, spiked demons with hooked claws after the owner's reference (owner, ADR-343, 2026-11-27) | accepted |
| [385](#adr-385-the-gog-and-magog-with-demons-faces-not-goblins-owner-2026-11-27) | The gog and magog with demons' faces, not goblins' (owner, 2026-11-27) | accepted |
| [386](#adr-386-the-nightmare-with-smaller-flames-on-a-black-mane-and-tail-owner-2026-11-27) | The nightmare with smaller flames on a black mane and tail (owner, 2026-11-27) | accepted |
| [387](#adr-387-the-succubi-after-the-owners-reference-art-flame-red-hair-black-chitin-armour-bat-wings-and-a-whip-tail-owner-adr-344-2026-11-27) | The succubi after the owner's reference art: flame-red hair, black chitin armour, bat wings and a whip tail (owner, ADR-344, 2026-11-27) | accepted |
| [388](#adr-388-the-juggernaut-and-ravager-as-hunched-horned-brutes-with-lava-cracked-black-rock-after-the-owners-reference-owner-adr-345-2026-11-27) | The juggernaut and ravager as hunched horned brutes with lava-cracked black rock after the owner's reference (owner, ADR-345, 2026-11-27) | accepted |
| [389](#adr-389-the-pit-fiend-and-pit-lord-crouched-with-skeletal-wings-and-a-chained-sword-after-the-owners-reference-owner-adr-345-2026-11-27) | The pit fiend and pit lord crouched with skeletal wings and a chained sword after the owner's reference (owner, ADR-345, 2026-11-27) | accepted |
| [390](#adr-390-the-harpy-and-fury-with-real-semi-folded-bird-wings-not-a-feathered-cloak-owner-2026-11-27) | The harpy and fury with real semi-folded bird wings, not a feathered cloak (owner, 2026-11-27) | accepted |
| [391](#adr-391-the-cyclopes-grey-skinned-like-the-ogres-owner-adr-349-2026-11-28) | The cyclopes grey-skinned like the ogres (owner, ADR-349, 2026-11-28) | accepted |
| [392](#adr-392-leaner-ogres-with-shorter-tusks-the-ogre-shaman-without-fire-owner-2026-11-28) | Leaner ogres with shorter tusks, the ogre shaman without fire (owner, 2026-11-28) | accepted |
| [393](#adr-393-hunched-ape-like-behemoths-with-scythe-claws-and-no-shackles-after-the-owners-reference-owner-2026-11-28) | Hunched ape-like behemoths with scythe claws and no shackles after the owner's reference (owner, 2026-11-28) | accepted |
| [394](#adr-394-the-kappa-shaman-as-a-turtle-like-toad-without-a-necklace-owner-adr-365-2026-11-28) | The kappa shaman as a turtle-like toad without a necklace (owner, ADR-365, 2026-11-28) | accepted |
| [395](#adr-395-athletic-lizardmen-no-longer-skinny-owner-adr-352-2026-11-28) | Athletic lizardmen, no longer skinny (owner, ADR-352, 2026-11-28) | accepted |
| [396](#adr-396-a-yellow-brown-serpent-fly-with-exactly-four-wings-owner-adr-355-2026-11-28) | A yellow-brown serpent fly with exactly four wings (owner, ADR-355, 2026-11-28) | accepted |
| [397](#adr-397-a-teal-greater-basilisk-owner-adr-356-2026-11-28) | A teal greater basilisk (owner, ADR-356, 2026-11-28) | accepted |
| [398](#adr-398-gorgons-with-swapped-hides-smooth-plates-on-the-gorgon-and-a-teal-to-maroon-chitin-hide-on-the-mighty-gorgon-owner-adr-353-2026-11-28) | Gorgons with swapped hides, smooth plates on the gorgon and a teal-to-maroon chitin hide on the mighty gorgon (owner, ADR-353, 2026-11-28) | accepted |
| [399](#adr-399-great-horned-owl-owlbears-without-moss-after-the-owners-references-owner-2026-11-28) | Great-horned-owl owlbears without moss after the owner's references (owner, 2026-11-28) | accepted |
| [400](#adr-400-lithe-wyverns-on-their-hind-legs-and-wing-wrists-after-the-owners-reference-owner-adr-353-2026-11-28) | Lithe wyverns on their hind legs and wing wrists after the owner's reference (owner, ADR-353, 2026-11-28) | accepted |
| [401](#adr-401-the-hydra-with-teal-accents-the-chaos-hydra-keeping-maroon-owner-adr-354-2026-11-28) | The hydra with teal accents, the chaos hydra keeping maroon (owner, ADR-354, 2026-11-28) | accepted |
| [402](#adr-402-a-hooded-faceless-swamp-shaman-with-a-shell-headed-staff-no-cyan-smoke-owner-2026-11-28) | A hooded faceless swamp shaman with a shell-headed staff, no cyan smoke (owner, 2026-11-28) | accepted |
| [403](#adr-403-conflux-creatures-without-floating-stone-and-bronze-fragments-owner-adr-320-2026-11-28) | Conflux creatures without floating stone and bronze fragments (owner, ADR-320, 2026-11-28) | accepted |
| [404](#adr-404-a-legless-earth-spirit-rising-from-a-soil-mound-both-earth-creatures-sturdy-and-less-humanoid-owner-adr-357-2026-11-28) | A legless earth spirit rising from a soil mound, both earth creatures sturdy and less humanoid (owner, ADR-357, 2026-11-28) | accepted |
| [405](#adr-405-a-denser-filled-in-air-spirit-and-a-narrow-legless-funnel-tailed-storm-elemental-owner-adr-359-2026-11-28) | A denser, filled-in air spirit and a narrow, legless, funnel-tailed storm elemental (owner, ADR-359, 2026-11-28) | accepted |
| [406](#adr-406-psychic-and-magic-elementals-as-hooded-and-helmed-cloaked-figures-after-the-owners-references-owner-adr-358-2026-11-28) | Psychic and magic elementals as hooded and helmed cloaked figures after the owner's references (owner, ADR-358, 2026-11-28) | accepted |
| [408](#adr-408-a-darker-higher-contrast-black-dragon-owner-2026-11-28) | A darker, higher-contrast black dragon (owner, 2026-11-28) | accepted |
| [409](#adr-409-a-wingless-four-legged-dragonyte-and-a-dark-purple-faerie-dragon-owner-2026-11-28) | A wingless, four-legged dragonyte and a dark purple faerie dragon (owner, 2026-11-28) | accepted |
| [415](#adr-415-a-terrain-picture-repeats-every-8-tiles-on-the-adventure-map-owner-adr-212-adr-244-2026-11-29) | A terrain picture repeats every 8 tiles on the adventure map (owner, ADR-212, ADR-244, 2026-11-29) | implemented; prompt scale superseded by ADR-458 |
| [421](#adr-421-two-icon-looks-coloured-and-aluminium-chosen-per-icon-with-an-icons-and-a-cursors-setting-the-icon-files-by-scope-look-and-area-owner-adr-312-2026-11-29) | Two icon looks, coloured and aluminium, chosen per icon, with an Icons and a Cursors setting; the icon files by scope, look and area (owner, ADR-312, 2026-11-29) | accepted; partly superseded |
| [423](#adr-423-icon-sheets-of-four-an-icon-drawn-both-ways-on-one-paired-sheet-one-detail-rule-per-icon-group-owner-adr-421-2026-11-29) | Icon sheets of four; an icon drawn both ways on one paired sheet; one detail rule per icon group (owner, ADR-421, 2026-11-29) | accepted |
| [426](#adr-426-road-river-and-environment-prompts-as-one-ready-block-a-strip-a-model-or-a-material-owner-adr-249-2026-11-29) | Road, river and environment prompts as one ready block a strip, a model or a material (owner, ADR-249, 2026-11-29) | accepted |
| [428](#adr-428-roads-and-rivers-as-textured-strips-along-their-links-with-an-optional-round-joint-over-bends-forks-and-ends-owner-adr-245-adr-426-2026-11-29) | Roads and rivers as textured strips along their links, with an optional round joint over bends, forks and ends (owner, ADR-245, ADR-426, 2026-11-29) | implemented |
| [429](#adr-429-scenery-drawn-as-its-models-one-per-row-and-ground-family-the-nearest-family-standing-in-owner-adr-416-adr-425-adr-426-2026-11-29) | Scenery drawn as its models, one per row and ground family, the nearest family standing in (owner, ADR-416, ADR-425, ADR-426, 2026-11-29) | implemented; trees superseded by ADR-554 |
| [430](#adr-430-each-ground-tile-is-drawn-as-3--3-squares-owner-adr-209-2026-11-29) | Each ground tile is drawn as 3 × 3 squares (owner, ADR-209, 2026-11-29) | implemented |
| [433](#adr-433-heroes-shown-by-their-portraits-a-table-of-the-towns-heroes-on-the-new-game-screen-the-army-rows-frames-the-town-bar-two-rows-tall-owner-adr-225-adr-294-adr-407-2026-11-29) | Heroes shown by their portraits: a table of the town's heroes on the new-game screen, the army rows' frames, the town bar two rows tall (owner, ADR-225, ADR-294, ADR-407, 2026-11-29) | implemented |
| [435](#adr-435-stats-shown-as-their-icons-the-towns-quick-buttons-greyed-until-their-building-stands-owner-adr-154-adr-294-adr-314-2026-11-29) | Stats shown as their icons; the town's quick buttons greyed until their building stands (owner, ADR-154, ADR-294, ADR-314, 2026-11-29) | implemented |
| [437](#adr-437-map-objects-drawn-as-their-own-models-objectidglb-one-for-every-ground-the-owners-16-pickups-in-owner-adr-429-2026-11-30) | Map objects drawn as their own models, object_<id>.glb, one for every ground; the owner's 16 pickups in (owner, ADR-429, 2026-11-30) | implemented |
| [441](#adr-441-environment-prompts-one-file-a-category-walkable-ground-clutter-prompts-per-terrain-owner-adr-425-adr-426-2026-11-30) | Environment prompts one file a category; walkable ground clutter prompts per terrain (owner, ADR-425, ADR-426, 2026-11-30) | accepted |
| [453](#adr-453-code-health-phase-4-the-question-card-by-one-builder-per-decision-with-cores-words-the-object-panels-refusals-and-texts-from-core-adr-170-adr-438-2026-11-30) | Code health Phase 4: the question card by one builder per decision with Core's words; the object panel's refusals and texts from Core (ADR-170, ADR-438, 2026-11-30) | implemented |
| [454](#adr-454-code-health-phase-4-the-new-game-screen-in-parts-its-lan-lobby-sends-on-the-controls-signals-adr-192-adr-366-2026-11-30) | Code health Phase 4: the new-game screen in parts; its LAN lobby sends on the controls' signals (ADR-192, ADR-366, 2026-11-30) | implemented |
| [455](#adr-455-code-health-phase-4-the-template-editor-and-the-adventure-hud-as-compositions-of-parts-adr-247-adr-438-2026-11-30) | Code health Phase 4: the template editor and the adventure HUD as compositions of parts (ADR-247, ADR-438, 2026-11-30) | implemented |
| [456](#adr-456-code-health-phase-4-the-town-scene-in-parts-one-base-for-the-map-cameras-and-one-camera-math-adr-260-adr-297-adr-302-2026-11-30) | Code health Phase 4: the town scene in parts; one base for the map cameras and one camera math (ADR-260, ADR-297, ADR-302, 2026-11-30) | implemented |
| [458](#adr-458-ground-textures-painted-as-120-m-of-ground-the-surface-only-no-scattered-flowers-leaves-or-stones-owner-adr-244-adr-415-adr-441-2026-11-30) | Ground textures painted as 120 m of ground, the surface only: no scattered flowers, leaves or stones (owner, ADR-244, ADR-415, ADR-441, 2026-11-30) | accepted; battlefield scale superseded by ADR-473 |
| [459](#adr-459-code-health-phase-5-theme-tokens-for-font-sizes-least-sizes-and-dimmed-colours-a-ratchet-test-adr-163-adr-250-adr-294-2026-12-01) | Code health Phase 5: theme tokens for font sizes, least sizes and dimmed colours; a ratchet test (ADR-163, ADR-250, ADR-294, 2026-12-01) | implemented |
| [460](#adr-460-the-hero-and-exchange-screens-checked-pages-that-scroll-when-too-small-the-maps-mirror-the-controllers-x-and-y-a-focus-rim-the-old-screens-retired-adr-313-adr-407-2026-12-02) | The hero and exchange screens checked: pages that scroll when too small, the map's mirror, the controller's X and Y, a focus rim; the old screens retired (ADR-313, ADR-407, 2026-12-02) | implemented |
| [461](#adr-461-the-hero-screens-layout-by-the-owner-four-misc-slots-the-misc-column-and-the-war-machines-beside-the-doll-the-army-half-the-row-icon-stats-numbers-inside-the-bars-the-preferred-creature-and-the-specialty-on-the-portrait-card-owner-adr-407-2026-12-02) | The hero screen's layout by the owner: four misc slots, the misc column and the war machines beside the doll, the army half the row, icon stats, numbers inside the bars, the preferred creature and the specialty on the portrait card (owner, ADR-407, 2026-12-02) | implemented, machine placement superseded by ADR-710 |
| [463](#adr-463-the-hero-screens-second-round-72-px-artifacts-the-close-button-on-the-resources-bar-panel-padding-whole-skill-groups-a-backpack-without-an-idle-scroll-bar-owner-adr-461-2026-12-03) | The hero screen's second round: 72 px artifacts, the close button on the resources' bar, panel padding, whole skill groups, a backpack without an idle scroll bar (owner, ADR-461, 2026-12-03) | implemented |
| [466](#adr-466-placeholder-figures-for-creatures-and-heroes-primitives-put-together-by-kind-owner-2026-12-03) | Placeholder figures for creatures and heroes: primitives put together by kind (owner, 2026-12-03) | implemented |
| [470](#adr-470-the-themes-near-values-unified-two-wrapping-widths-one-screen-title-size-one-window-dim-the-events-tabs-colours-follow-the-high-contrast-owner-ui-4-adr-459-2026-12-03) | The theme's near values unified: two wrapping widths, one screen title size, one window dim; the Events tab's colours follow the high contrast (owner, UI-4, ADR-459, 2026-12-03) | implemented |
| [473](#adr-473-the-owners-v2-terrain-textures-on-the-map-and-the-battlefield-1024-px-shown-as-painted-tundra-stone-circles-and-coal-mine-owner-adr-240-adr-458-2026-12-03) | The owner's v2 terrain textures on the map and the battlefield, 1024 px, shown as painted; tundra, stone circles and coal mine (owner, ADR-240, ADR-458, 2026-12-03) | implemented |
| [479](#adr-479-creature-portraits-on-one-scale-by-size-class-long-weapons-tails-and-wings-may-be-cut-26-sheets-to-regenerate-owner-2026-12-04) | Creature portraits on one scale by size class; long weapons, tails and wings may be cut; 26 sheets to regenerate (owner, 2026-12-04) | accepted |
| [480](#adr-480-the-pegasus-is-ridden-an-elf-rider-with-a-long-hafted-sabre-glaive-owner-adr-360-adr-479-2026-12-04) | The Pegasus is ridden: an elf rider with a long-hafted sabre glaive (owner, ADR-360, ADR-479, 2026-12-04) | implemented |
| [481](#adr-481-the-taverns-portraits-and-the-picked-heros-sheet-the-hero-screens-formation-as-radio-buttons-owner-adr-296-adr-407-2026-12-05) | The tavern's portraits and the picked hero's sheet; the hero screen's formation as radio buttons (owner, ADR-296, ADR-407, 2026-12-05) | partly superseded by ADR-692 |
| [482](#adr-482-roads-as-smooth-curves-round-turns-a-slight-twist-on-straight-stretches-owner-adr-428-2026-12-05) | Roads as smooth curves: round turns, a slight twist on straight stretches (owner, ADR-428, 2026-12-05) | implemented |
| [484](#adr-484-resource-piles-turned-3045-off-the-grid-pickups-glow-a-little-a-warm-rim-and-a-round-light-under-them-owner-adr-437-2026-12-05) | Resource piles turned 30–45° off the grid; pickups glow a little: a warm rim and a round light under them (owner, ADR-437, 2026-12-05) | implemented |
| [485](#adr-485-eased-hero-walking-and-a-gliding-camera-owner-adr-022-adr-095-2026-12-05) | Eased hero walking and a gliding camera (owner, ADR-022, ADR-095, 2026-12-05) | implemented |
| [486](#adr-486-event-driven-audio-effects-music-by-screen-ambient-beds-by-the-ground-five-volumes-stand-in-sounds-made-in-code-owner-2026-12-05) | Event-driven audio: effects, music by screen, ambient beds by the ground, five volumes; stand-in sounds made in code (owner, 2026-12-05) | implemented |
| [487](#adr-487-visual-effects-spell-bursts-by-school-pickup-sparkles-walking-dust-chimney-smoke-dusk-fireflies-owner-adr-484-2026-12-05) | Visual effects: spell bursts by school, pickup sparkles, walking dust, chimney smoke, dusk fireflies (owner, ADR-484, 2026-12-05) | implemented |
| [488](#adr-488-the-maps-atmosphere-ambient-occlusion-valley-mist-a-colour-grade-by-the-ground-bloom-for-glows-cloud-shadows-an-atmosphere-setting-owner-2026-12-05) | The map's atmosphere: ambient occlusion, valley mist, a colour grade by the ground, bloom for glows, cloud shadows; an Atmosphere setting (owner, 2026-12-05) | implemented |
| [489](#adr-489-a-living-world-and-the-weeks-light-wind-sway-lapping-water-circling-birds-flapping-banners-dawn-on-day-1-dusk-on-day-7-owner-2026-12-05) | A living world and the week's light: wind sway, lapping water, circling birds, flapping banners; dawn on day 1, dusk on day 7 (owner, 2026-12-05) | implemented |
| [492](#adr-492-placeholder-looks-for-the-map-objects-without-art-walled-towns-by-faction-mines-buildings-and-scenery-of-simple-shapes-owner-adr-254-2026-12-05) | Placeholder looks for the map objects without art: walled towns by faction, mines, buildings and scenery of simple shapes (owner, ADR-254, 2026-12-05) | implemented |
| [493](#adr-493-the-spell-book-as-an-open-book-tooled-leather-and-parchment-category-tabs-eight-chapter-bookmarks-ranks-on-a-badge-the-mage-guild-keeps-its-look-owner-adr-210-adr-314-adr-407-2026-12-05) | The spell book as an open book: tooled leather and parchment, category tabs, eight chapter bookmarks, ranks on a badge; the mage guild keeps its look (owner, ADR-210, ADR-314, ADR-407, 2026-12-05) | implemented |
| [494](#adr-494-shader-warm-up-one-hidden-copy-of-every-way-the-world-is-drawn-a-few-frames-after-it-is-built-so-no-pipeline-compiles-in-play-owner-adr-487-adr-488-2026-12-05) | Shader warm-up: one hidden copy of every way the world is drawn, a few frames after it is built, so no pipeline compiles in play (owner, ADR-487, ADR-488, 2026-12-05) | implemented |
| [497](#adr-497-towns-fill-their-7--7-footprint-a-cut-cornered-curtain-wall-a-set-back-gatehouse-a-citadel-a-landmark-per-faction-and-streets-drawn-at-93--so-no-piece-reaches-a-free-cell-owner-adr-492-2026-12-05) | Towns fill their 7 × 7 footprint: a cut-cornered curtain wall, a set-back gatehouse, a citadel, a landmark per faction and streets, drawn at 93 % so no piece reaches a free cell (owner, ADR-492, 2026-12-05) | implemented |
| [500](#adr-500-the-taverns-sheet-is-the-hero-screens-card-the-hero-as-hiring-brings-it-its-skills-as-tiles-its-spells-artifacts-and-army-owner-adr-481-2026-12-06) | The tavern's sheet is the hero screen's card: the hero as hiring brings it, its skills as tiles, its spells, artifacts and army (owner, ADR-481, 2026-12-06) | implemented |
| [501](#adr-501-a-relics-or-sets-description-is-in-its-pieces-tooltips-and-information-not-under-the-paper-doll-which-keeps-only-join-and-take-apart-owner-adr-407-2026-12-06) | A relic's or set's description is in its pieces' tooltips and information, not under the paper doll, which keeps only Join and Take apart (owner, ADR-407, 2026-12-06) | implemented |
| [502](#adr-502-a-skills-level-is-a-roman-numeral-on-the-spell-books-rank-badge-at-its-tiles-corner-in-place-of-pips-owner-adr-463-adr-493-2026-12-06) | A skill's level is a Roman numeral on the spell book's rank badge at its tile's corner, in place of pips (owner, ADR-463, ADR-493, 2026-12-06) | implemented |
| [503](#adr-503-the-exchange-screens-sides-are-laid-out-as-the-hero-screen-the-portrait-card-with-the-skills-the-doll-with-its-machines-and-the-backpack-the-army-at-the-foot-owner-adr-407-adr-461-2026-12-06) | The exchange screen's sides are laid out as the hero screen: the portrait card with the skills, the doll with its machines and the backpack, the army at the foot (owner, ADR-407, ADR-461, 2026-12-06) | implemented |
| [504](#adr-504-the-town-screen-is-its-3d-scene-over-one-bottom-bar-of-icon-grids-the-emblem-the-heroes-buttons-the-armies-the-stacks-actions-the-windows-and-the-quick-recruitment-row-owner-adr-296-adr-407-2026-12-06) | The town screen is its 3D scene over one bottom bar of icon grids: the emblem, the heroes' buttons, the armies, the stacks' actions, the windows and the quick recruitment row (owner, ADR-296, ADR-407, 2026-12-06) | implemented |
| [505](#adr-505-the-exchange-screens-armies-share-a-row-under-the-sides-with-the-action-strip-between-them-the-taverns-army-is-a-read-only-army-row-owner-adr-500-adr-503-2026-12-06) | The exchange screen's armies share a row under the sides with the action strip between them; the tavern's army is a read-only army row (owner, ADR-500, ADR-503, 2026-12-06) | implemented |
| [506](#adr-506-a-short-tooltip-shows-only-on-the-status-bar-whose-line-is-always-one-line-owner-adr-309-2026-12-06) | A short tooltip shows only on the status bar, whose line is always one line (owner, ADR-309, 2026-12-06) | implemented |
| [508](#adr-508-the-taverns-card-has-no-portrait-no-morale-luck-or-scouting-and-no-bars-experience-mana-and-movement-as-stats-the-tiles-under-them-owner-adr-500-2026-12-06) | The tavern's card has no portrait, no morale, luck or scouting and no bars: experience, mana and movement as stats, the tiles under them (owner, ADR-500, 2026-12-06) | implemented |
| [512](#adr-512-the-taverns-sheet-keeps-its-boxes-in-place-the-skills-beside-the-card-scrolling-up-and-down-under-them-the-army-under-it-the-artifacts-as-large-as-the-skills-scrolling-sideways-the-window-as-wide-as-its-content-owner-adr-508-2026-12-06) | The tavern's sheet keeps its boxes in place: the skills beside the card scrolling up and down, under them the army, under it the artifacts as large as the skills scrolling sideways; the window as wide as its content (owner, ADR-508, 2026-12-06) | implemented |
| [516](#adr-516-the-recruitment-window-as-three-columns-the-towns-creatures-by-tier-the-picked-ones-card-with-recruit-and-recruit-all-and-its-portrait-large-on-its-factions-backdrop-owner-adr-296-2026-12-06) | The recruitment window as three columns: the town's creatures by tier, the picked one's card with Recruit and Recruit all, and its portrait large on its faction's backdrop (owner, ADR-296, 2026-12-06) | implemented |
| [529](#adr-529-the-maps-objects-are-drawn-from-one-unit-mesh-a-shape-and-their-lasting-effects-are-batch-shaders-adr-492-adr-521-2026-12-12) | The map's objects are drawn from one unit mesh a shape, and their lasting effects are batch shaders (ADR-492, ADR-521, 2026-12-12) | implemented |
| [530](#adr-530-the-atmospheres-cost-the-fogs-reach-the-atmosphere-under-the-world-and-a-graphics-level-adr-488-adr-489-adr-521-2026-12-12) | The atmosphere's cost: the fog's reach, the atmosphere under the world, and a graphics level (ADR-488, ADR-489, ADR-521, 2026-12-12) | implemented |
| [534](#adr-534-the-terrains-frame-and-the-games-start-steep-ground-alone-casts-the-suns-shadow-the-splat-shader-reads-22-tiles-the-layers-are-built-in-parallel-adr-521-2026-12-12) | The terrain's frame and the game's start: steep ground alone casts the sun's shadow, the splat shader reads 2×2 tiles, the layers are built in parallel (ADR-521, 2026-12-12) | implemented |
| [543](#adr-543-one-material-a-kind-of-bevel-a-themed-control-looked-at-once-a-frame-one-watch-on-the-trees-new-nodes-adr-310-adr-521-2026-12-12) | One material a kind of bevel, a themed control looked at once a frame, one watch on the tree's new nodes (ADR-310, ADR-521, 2026-12-12) | implemented |
| [544](#adr-544-artifact-tiles-share-their-rim-boxes-and-build-their-tooltips-when-asked-the-battle-timeline-is-built-once-a-frame-adr-521-2026-12-12) | Artifact tiles share their rim boxes and build their tooltips when asked; the battle timeline is built once a frame (ADR-521, 2026-12-12) | implemented |
| [545](#adr-545-the-town-screens-parts-take-the-towns-buildings-themselves-and-the-lists-wait-while-hidden-adr-308-adr-504-adr-521-2026-12-12) | The town screen's parts take the town's buildings themselves, and the lists wait while hidden (ADR-308, ADR-504, ADR-521, 2026-12-12) | implemented |
| [552](#adr-552-the-models-two-texture-sets-1024-and-256-px-drawn-by-the-graphics-level-the-editors-model-textures-preference-owner-cont-8-adr-429-adr-437-adr-530-adr-531-adr-533-2026-12-12) | The models' two texture sets, 1024 and 256 px, drawn by the graphics level; the editor's Model textures preference (owner, CONT-8, ADR-429, ADR-437, ADR-530, ADR-531, ADR-533, 2026-12-12) | implemented; the ground clutter's set superseded by ADR-562 |
| [553](#adr-553-the-owners-notes-of-2026-12-12-a-shots-penalty-beside-the-cursor-a-green-check-mark-for-a-town-that-built-today-hero-portraits-as-tall-as-the-town-pictures-war-machines-in-colour-adr-204-adr-309-adr-421-adr-461-owner-2026-12-12) | The owner's notes of 2026-12-12: a shot's penalty beside the cursor, a green check mark for a town that built today, hero portraits as tall as the town pictures, war machines in colour (ADR-204, ADR-309, ADR-421, ADR-461, owner, 2026-12-12) | implemented |
| [554](#adr-554-the-nature-models-trees-shrubs-obstacles-remains-a-hamlet-and-ground-plants-from-the-owners-packs-each-for-several-grounds-drawn-turned-and-sized-from-the-tiles-owner-adr-157-adr-425-adr-429-adr-489-adr-552-2026-12-13) | The nature models: trees, shrubs, obstacles, remains, a hamlet and ground plants from the owner's packs, each for several grounds, drawn turned and sized from the tiles (owner, ADR-157, ADR-425, ADR-429, ADR-489, ADR-552, 2026-12-13) | implemented; stony clutter partly superseded by ADR-561 |
| [558](#adr-558-the-memory-setting-town-layouts-kept-a-faction-where-the-machine-has-room-a-loading-panel-where-it-has-not-owner-town-24-adr-306-adr-308-adr-530-adr-545-2026-12-13) | The memory setting: town layouts kept a faction where the machine has room, a loading panel where it has not (owner, TOWN-24, ADR-306, ADR-308, ADR-530, ADR-545, 2026-12-13) | implemented |
| [563](#adr-563-the-models-simplified-where-their-size-on-the-map-does-not-call-for-their-triangles-within-half-a-percent-of-their-shape-the-owners-frame-budgets-for-the-nature-packs-owner-adr-521-adr-552-adr-554-adr-562-2026-12-13) | The models simplified where their size on the map does not call for their triangles, within half a percent of their shape; the owner's frame budgets for the nature packs (owner, ADR-521, ADR-552, ADR-554, ADR-562, 2026-12-13) | implemented, editor video memory superseded by ADR-722 |
| [565](#adr-565-the-model-tools-in-the-repository-the-packs-notes-kept-catalog-rows-from-a-spec-originals-kept-and-compared-by-eye-what-lies-outside-the-repository-written-down-owner-adr-554-adr-563-adr-564-2026-12-14) | The model tools in the repository: the packs' notes kept, catalog rows from a spec, originals kept and compared by eye; what lies outside the repository written down (owner, ADR-554, ADR-563, ADR-564, 2026-12-14) | implemented |
| [571](#adr-571-landscape-variants-resource-sites-and-grass-2026-12-14) | Landscape variants, resource sites and grass (2026-12-14) | implemented |
| [572](#adr-572-road-surfaces-and-map-startup-2026-12-14) | Road surfaces and map startup (2026-12-14) | implemented |
| [573](#adr-573-rolling-ground-and-shorelines-2026-12-14) | Rolling ground and shorelines (2026-12-14) | implemented |
| [574](#adr-574-zone-atmospheres-2026-12-14) | Zone atmospheres (2026-12-14) | implemented |
| [575](#adr-575-game-interface-art-direction-2026-12-14) | Game interface art direction (2026-12-14) | accepted |
| [576](#adr-576-shared-game-interface-rules-2026-12-14) | Shared game interface rules (2026-12-14) | partly superseded by ADR-691 |
| [577](#adr-577-main-menu-priorities-2026-12-14) | Main menu priorities (2026-12-14) | accepted |
| [578](#adr-578-adventure-guard-models-2026-12-15) | Adventure guard models (2026-12-15) | implemented |
| [579](#adr-579-shared-scenery-geometry-2026-12-15) | Shared scenery geometry (2026-12-15) | implemented |
| [580](#adr-580-water-by-shoreline-2026-12-15) | Water by shoreline (2026-12-15) | implemented |
| [581](#adr-581-hero-route-wisps-and-floating-signs-2026-12-16) | Hero route wisps and floating signs (2026-12-16) | implemented |
| [582](#adr-582-adventure-map-readability-2026-12-16) | Adventure map readability (2026-12-16) | accepted |
| [583](#adr-583-adventure-map-contrast-and-silhouettes-2026-12-17) | Adventure map contrast and silhouettes (2026-12-17) | implemented |
| [584](#adr-584-shared-deadwood-finish-2026-12-17) | Shared deadwood finish (2026-12-17) | implemented |
| [585](#adr-585-ordered-material-bindings-2026-12-17) | Ordered material bindings (2026-12-17) | implemented |
| [586](#adr-586-environment-finish-recipes-2026-12-17) | Environment finish recipes (2026-12-17) | implemented |
| [587](#adr-587-modeled-pickups-2026-12-17) | Modeled pickups (2026-12-17) | implemented |
| [588](#adr-588-scenery-variation-and-shadow-range-2026-12-17) | Scenery variation and shadow range (2026-12-17) | implemented |
| [589](#adr-589-land-colour-patches-2026-12-17) | Land colour patches (2026-12-17) | implemented |
| [590](#adr-590-editor-hardware-and-material-review-2026-12-17) | Editor hardware and material review (2026-12-17) | accepted |
| [591](#adr-591-land-patterns-2026-12-17) | Land patterns (2026-12-17) | implemented |
| [592](#adr-592-named-artifact-models-and-shared-rarity-colours-2026-12-17) | Named artifact models and shared rarity colours (2026-12-17) | implemented |
| [593](#adr-593-production-deadwood-and-sun-coverage-2026-12-17) | Production deadwood and sun coverage (2026-12-17) | implemented |
| [594](#adr-594-mirrored-scenery-2026-12-17) | Mirrored scenery (2026-12-17) | implemented |
| [595](#adr-595-hero-selection-by-faction-2026-12-17) | Hero selection by faction (2026-12-17) | implemented |
| [598](#adr-598-curved-rivers-and-visible-currents-2026-12-17) | Curved rivers and visible currents (2026-12-17) | implemented |
| [600](#adr-600-shaped-roadbeds-and-regional-wear-2026-12-17) | Shaped roadbeds and regional wear (2026-12-17) | implemented |
| [601](#adr-601-reuse-prepared-ground-plants-2026-12-17) | Reuse prepared ground plants (2026-12-17) | implemented |
| [602](#adr-602-optional-labels-at-explored-entrances-2026-12-17) | Optional labels at explored entrances (2026-12-17) | implemented |
| [603](#adr-603-compact-mine-architecture-2026-12-17) | Compact mine architecture (2026-12-17) | implemented |
| [604](#adr-604-snow-on-nature-models-2026-12-17) | Snow on nature models (2026-12-17) | implemented |
| [605](#adr-605-object-surroundings-on-the-drawn-map-2026-12-17) | Object surroundings on the drawn map (2026-12-17) | implemented |
| [606](#adr-606-snow-on-fixed-map-objects-2026-12-17) | Snow on fixed map objects (2026-12-17) | implemented |
| [607](#adr-607-dry-land-sawmill-2026-12-17) | Dry-land sawmill (2026-12-17) | implemented |
| [608](#adr-608-resource-visibility-and-site-angles-2026-12-18) | Resource visibility and site angles (2026-12-18) | implemented |
| [609](#adr-609-terrain-relief-and-rock-formations-2026-12-18) | Terrain relief and rock formations (2026-12-18) | implemented |
| [610](#adr-610-selectable-map-edges-2026-12-18) | Selectable map edges (2026-12-18) | implemented |
| [611](#adr-611-mine-motion-and-smoke-visibility-2026-12-18) | Mine motion and smoke visibility (2026-12-18) | implemented |
| [612](#adr-612-meshed-map-cliffs-2026-12-18) | Meshed map cliffs (2026-12-18) | implemented |
| [613](#adr-613-single-cliff-face-2026-12-18) | Single cliff face (2026-12-18) | implemented |
| [614](#adr-614-water-detail-and-sparse-bridges-2026-12-18) | Water detail and sparse bridges (2026-12-18) | implemented |
| [615](#adr-615-resource-pile-animation-and-pickup-light-2026-12-18) | Resource pile animation and pickup light (2026-12-18) | implemented |
| [616](#adr-616-volumetric-edge-mist-2026-12-18) | Volumetric edge mist (2026-12-18) | implemented |
| [617](#adr-617-rolling-clouds-and-fractured-cliffs-2026-12-18) | Rolling clouds and fractured cliffs (2026-12-18) | implemented |
| [618](#adr-618-working-hamlets-2026-12-18) | Working hamlets (2026-12-18) | implemented |
| [619](#adr-619-cloud-heights-and-edge-falloff-2026-12-18) | Cloud heights and edge falloff (2026-12-18) | implemented |
| [620](#adr-620-foreground-cliff-wisps-2026-12-18) | Foreground cliff wisps (2026-12-18) | implemented |
| [621](#adr-621-skylight-and-aerial-perspective-2026-12-18) | Skylight and aerial perspective (2026-12-18) | implemented |
| [622](#adr-622-weathered-cliff-faces-2026-12-18) | Weathered cliff faces (2026-12-18) | implemented |
| [623](#adr-623-walkable-ground-cover-2026-12-18) | Walkable ground cover (2026-12-18) | implemented |
| [624](#adr-624-forest-edges-and-foothills-2026-12-18) | Forest edges and foothills (2026-12-18) | implemented |
| [625](#adr-625-plant-communities-and-terrain-detail-2026-12-18) | Plant communities and terrain detail (2026-12-18) | implemented |
| [626](#adr-626-flat-beaches-and-outer-banks-2026-12-18) | Flat beaches and outer banks (2026-12-18) | implemented |
| [627](#adr-627-adventure-buildings-and-faction-towns-2026-12-18) | Adventure buildings and faction towns (2026-12-18) | implemented |
| [628](#adr-628-bounded-scenery-loading-2026-12-18) | Bounded scenery loading (2026-12-18) | implemented |
| [629](#adr-629-matte-ground-and-peat-channels-2026-12-18) | Matte ground and peat channels (2026-12-18) | implemented |
| [630](#adr-630-terrain-at-the-cliff-rim-2026-12-18) | Terrain at the cliff rim (2026-12-18) | implemented |
| [632](#adr-632-roadside-details-and-entrance-paths-2026-12-18) | Roadside details and entrance paths (2026-12-18) | implemented |
| [633](#adr-633-cartographic-minimap-2026-12-18) | Cartographic minimap (2026-12-18) | implemented |
| [634](#adr-634-river-drops-and-sheltered-water-2026-12-18) | River drops and sheltered water (2026-12-18) | implemented |
| [635](#adr-635-regional-buildings-and-landscapes-2026-12-18) | Regional buildings and landscapes (2026-12-18) | implemented |
| [636](#adr-636-parchment-clouds-and-remembered-land-2026-12-18) | Parchment, clouds and remembered land (2026-12-18) | implemented |
| [639](#adr-639-site-lighting-and-motion-2026-12-18) | Site lighting and motion (2026-12-18) | implemented |
| [641](#adr-641-spatial-environmental-audio-2026-12-18) | Spatial environmental audio (2026-12-18) | implemented |
| [642](#adr-642-loading-and-screen-transitions-2026-12-18) | Loading and screen transitions (2026-12-18) | implemented |
| [643](#adr-643-screen-space-geometry-budgets-2026-12-18) | Screen-space geometry budgets (2026-12-18) | implemented |
| [644](#adr-644-reference-resolutions-for-model-generation-2026-12-19) | Reference resolutions for model generation (2026-12-19) | implemented, briefs superseded by ADR-648 |
| [645](#adr-645-adventure-map-reactions-2026-12-19) | Adventure map reactions (2026-12-19) | implemented |
| [646](#adr-646-connected-river-flow-2026-12-19) | Connected river flow (2026-12-19) | implemented |
| [647](#adr-647-lod-targets-for-future-models-2026-12-19) | LOD targets for future models (2026-12-19) | proposed |
| [648](#adr-648-shared-reference-for-map-readability-2026-12-19) | Shared reference for map readability (2026-12-19) | accepted for briefs |
| [649](#adr-649-scenery-optimization-pilots-2026-12-19) | Scenery optimization pilots (2026-12-19) | pilot implemented |
| [650](#adr-650-geometry-comparison-set-2026-12-19) | Geometry comparison set (2026-12-19) | accepted |
| [651](#adr-651-adaptive-scenery-pilot-2026-12-19) | Adaptive scenery pilot (2026-12-19) | accepted |
| [653](#adr-653-square-army-slots-on-the-adventure-map-2026-12-19) | Square army slots on the adventure map (2026-12-19) | implemented |
| [654](#adr-654-adventure-camera-and-capture-2026-12-19) | Adventure camera and capture (2026-12-19) | implemented |
| [656](#adr-656-scenery-region-sizes-and-live-instances-2026-12-19) | Scenery region sizes and live instances (2026-12-19) | implemented |
| [657](#adr-657-square-battle-timeline-slots-2026-12-19) | Square battle timeline slots (2026-12-19) | implemented |
| [658](#adr-658-hysteresis-for-scenery-batches-2026-12-19) | Hysteresis for scenery batches (2026-12-19) | implemented |
| [659](#adr-659-local-weather-and-water-reflections-2026-12-19) | Local weather and water reflections (2026-12-19) | implemented |
| [661](#adr-661-regional-finishes-and-generated-settlements-2026-12-19) | Regional finishes and generated settlements (2026-12-19) | implemented |
| [662](#adr-662-geology-occlusion-and-landscape-checks-2026-12-19) | Geology, occlusion and landscape checks (2026-12-19) | implemented |
| [663](#adr-663-map-rendering-and-editor-refresh-costs-2026-12-19) | Map rendering and editor refresh costs (2026-12-19) | implemented |
| [664](#adr-664-boulder-geometry-and-shadow-casting-2026-12-19) | Boulder geometry and shadow casting (2026-12-19) | implemented |
| [665](#adr-665-ground-cover-density-and-canopy-overdraw-2026-12-19) | Ground cover density and canopy overdraw (2026-12-19) | implemented |
| [667](#adr-667-landscape-history-and-site-motion-2026-12-19) | Landscape history and site motion (2026-12-19) | implemented |
| [668](#adr-668-offline-scenery-index-order-2026-12-19) | Offline scenery index order (2026-12-19) | implemented |
| [669](#adr-669-road-crossings-and-known-settlements-2026-12-19) | Road crossings and known settlements (2026-12-19) | implemented |
| [672](#adr-672-resolution-based-ui-scales-and-window-bounds-2026-12-20) | Resolution-based UI scales and window bounds (2026-12-20) | implemented |
| [673](#adr-673-scenery-texture-mips-follow-the-reviewed-geometry-lod-2026-12-20) | Scenery texture mips follow the reviewed geometry LOD (2026-12-20) | implemented; rendered and hardware review open |
| [675](#adr-675-spell-costs-and-details-stay-within-the-open-book-2026-12-20) | Spell costs and details stay within the open book (2026-12-20) | implemented |
| [678](#adr-678-sortable-kingdom-guild-and-intelligence-reports-2026-12-20) | Sortable kingdom, guild and intelligence reports (2026-12-20) | implemented; final rendered check pending |
| [680](#adr-680-game-menu-preferences-live-previews-and-stable-category-actions-2026-12-20) | Game menu preferences, live previews and stable category actions (2026-12-20) | implemented and verified in Godot |
| [682](#adr-682-protect-projected-outlines-and-cull-hidden-editor-geometry-2026-12-20) | Protect projected outlines and cull hidden editor geometry (2026-12-20) | limited pilot |
| [683](#adr-683-faction-charges-on-adventure-flags-2026-12-20) | Faction charges on adventure flags (2026-12-20) | implemented |
| [684](#adr-684-battle-forecasts-reports-and-controls-2026-12-20) | Battle forecasts, reports and controls (2026-12-20) | implemented |
| [685](#adr-685-anchored-and-pinned-inspection-2026-12-20) | Anchored and pinned inspection (2026-12-20) | implemented |
| [687](#adr-687-quest-history-and-adventure-cards-2026-12-20) | Quest history and adventure cards (2026-12-20) | implemented |
| [688](#adr-688-town-service-previews-2026-12-20) | Town service previews (2026-12-20) | implemented |
| [689](#adr-689-hero-and-exchange-previews-2026-12-20) | Hero and exchange previews (2026-12-20) | implemented |
| [691](#adr-691-compact-controls-in-ui-reviews-2026-12-20) | Compact controls in UI reviews (2026-12-20) | accepted |
| [692](#adr-692-pressed-icons-for-exclusive-game-choices-2026-12-20) | Pressed icons for exclusive game choices (2026-12-20) | implemented |
| [694](#adr-694-distinct-battle-actions-and-concise-status-text-2026-12-20) | Distinct battle actions and concise status text (2026-12-20) | implemented |
| [695](#adr-695-town-recruitment-and-bulk-action-buttons-2026-12-20) | Town recruitment and bulk action buttons (2026-12-20) | implemented |
| [696](#adr-696-army-controls-and-group-spacing-2026-12-20) | Army controls and group spacing (2026-12-20) | implemented |
| [697](#adr-697-player-colour-and-selection-feedback-2026-12-20) | Player colour and selection feedback (2026-12-20) | implemented |
| [698](#adr-698-adventure-and-replay-symbols-2026-12-20) | Adventure and replay symbols (2026-12-20) | implemented |
| [699](#adr-699-compact-actions-and-readable-details-2026-12-20) | Compact actions and readable details (2026-12-20) | implemented |
| [700](#adr-700-shared-beige-and-command-icon-finishes-2026-12-20) | Shared beige and command icon finishes (2026-12-20) | implemented |
| [701](#adr-701-might-and-magic-paper-dolls-2026-12-20) | Might and Magic paper dolls (2026-12-20) | partly superseded by ADR-704 |
| [702](#adr-702-weapons-and-shields-on-paper-dolls-2026-12-20) | Weapons and shields on paper dolls (2026-12-20) | superseded by ADR-704 |
| [703](#adr-703-adventure-map-shadow-culling-2026-12-20) | Adventure map shadow culling (2026-12-20) | implemented |
| [704](#adr-704-artifact-slots-over-the-four-paper-dolls-2026-12-20) | Artifact slots over the four paper dolls (2026-12-20) | implemented |
| [705](#adr-705-adventure-map-performance-by-hardware-2026-12-20) | Adventure map performance by hardware (2026-12-20) | implemented |
| [706](#adr-706-tree-trunk-shadow-detail-2026-12-20) | Tree trunk shadow detail (2026-12-20) | implemented |
| [707](#adr-707-paper-doll-stance-and-empty-slots-2026-12-20) | Paper doll stance and empty slots (2026-12-20) | implemented |
| [708](#adr-708-paper-doll-proportions-and-tailoring-2026-12-20) | Paper doll proportions and tailoring (2026-12-20) | implemented |
| [709](#adr-709-adaptive-tree-shadow-batches-2026-12-20) | Adaptive tree shadow batches (2026-12-20) | implemented, threshold superseded by ADR-715 |
| [710](#adr-710-war-machines-above-miscellaneous-artifacts-2026-12-20) | War machines above miscellaneous artifacts (2026-12-20) | implemented |
| [711](#adr-711-screen-space-leaf-shadow-detail-2026-12-20) | Screen-space leaf shadow detail (2026-12-20) | implemented |
| [712](#adr-712-shared-equipment-column-2026-12-20) | Shared equipment column (2026-12-20) | implemented |
| [713](#adr-713-editor-painting-target-and-catalog-lods-2026-12-20) | Editor painting target and catalog LODs (2026-12-20) | implemented |
| [714](#adr-714-equipment-actions-beside-the-boots-2026-12-20) | Equipment actions beside the boots (2026-12-20) | implemented |
| [715](#adr-715-tree-shadow-cost-and-wind-bounds-2026-12-20) | Tree shadow cost and wind bounds (2026-12-20) | implemented |
| [716](#adr-716-map-shadow-shaders-receivers-and-static-cache-2026-12-20) | Map shadow shaders, receivers and static cache (2026-12-20) | implemented, cache prototype |
| [717](#adr-717-living-ground-cover-and-regional-plants-2026-12-20) | Living ground cover and regional plants (2026-12-20) | implemented |
| [718](#adr-718-static-depth-replay-in-map-cascades-2026-12-20) | Static depth replay in map cascades (2026-12-20) | default superseded by ADR-730 |
| [719](#adr-719-map-lighting-history-and-occlusion-2026-12-20) | Map lighting history and occlusion (2026-12-20) | implemented |
| [720](#adr-720-adaptive-vegetation-and-pickups-2026-12-20) | Adaptive vegetation and pickups (2026-12-20) | implemented |
| [721](#adr-721-adaptive-detail-for-the-remaining-map-models-2026-12-20) | Adaptive detail for the remaining map models (2026-12-20) | implemented |
| [722](#adr-722-editor-video-memory-budget-2026-12-20) | Editor video memory budget (2026-12-20) | superseded by ADR-724 |
| [723](#adr-723-adventure-map-antialiasing-2026-12-20) | Adventure map antialiasing (2026-12-20) | implemented |
| [724](#adr-724-preset-video-memory-budgets-2026-12-20) | Preset video memory budgets (2026-12-20) | implemented |
| [725](#adr-725-map-lighting-and-adaptive-rendering-2026-12-20) | Map lighting and adaptive rendering (2026-12-20) | implemented |
| [726](#adr-726-integrated-graphics-benchmark-2026-12-20) | Integrated graphics benchmark (2026-12-20) | superseded by ADR-728 |
| [727](#adr-727-conifer-canopies-moving-guards-and-thin-scenery-2026-12-20) | Conifer canopies, moving guards and thin scenery (2026-12-20) | implemented |
| [728](#adr-728-integrated-graphics-at-720p-2026-12-20) | Integrated graphics at 720p (2026-12-20) | implemented |
| [729](#adr-729-low-forest-and-map-edge-rendering-2026-12-20) | Low forest and map edge rendering (2026-12-20) | implemented |
| [730](#adr-730-automatic-static-shadow-caching-2026-12-20) | Automatic static shadow caching (2026-12-20) | implemented |
| [731](#adr-731-terrain-neighbourhoods-and-water-chunks-2026-12-20) | Terrain neighbourhoods and water chunks (2026-12-20) | implemented |
| [732](#adr-732-desert-plants-and-heavy-guards-2026-12-21) | Desert plants and heavy guards (2026-12-21) | implemented |
| [733](#adr-733-scenery-visibility-and-cached-roof-shadows-2026-12-21) | Scenery visibility and cached roof shadows (2026-12-21) | implemented |
| [734](#adr-734-live-terrain-materials-2026-12-21) | Live terrain materials (2026-12-21) | implemented |
| [735](#adr-735-paired-geometry-for-static-models-2026-12-21) | Paired geometry for static models (2026-12-21) | implemented |
| [736](#adr-736-grass-battles-and-the-haven-siege-2026-12-21) | Grass battles and the Haven siege (2026-12-21) | implemented |
| [737](#adr-737-battlefield-terrain-and-town-identity-2026-12-21) | Battlefield terrain and town identity (2026-12-21) | implemented |
| [738](#adr-738-shared-guard-geometry-and-fishing-settlements-2026-12-21) | Shared guard geometry and fishing settlements (2026-12-21) | implemented |
| [739](#adr-739-battle-actors-and-spell-effects-2026-12-21) | Battle actors and spell effects (2026-12-21) | implemented |
| [740](#adr-740-shared-nature-geometry-and-model-parts-2026-12-21) | Shared nature geometry and model parts (2026-12-21) | implemented |
| [741](#adr-741-battle-camera-detail-and-timing-2026-12-21) | Battle camera detail and timing (2026-12-21) | implemented |
| [742](#adr-742-shared-foliage-and-lava-textures-2026-12-21) | Shared foliage and lava textures (2026-12-21) | implemented |
| [743](#adr-743-shared-workshop-finishes-2026-12-21) | Shared workshop finishes (2026-12-21) | implemented |
| [744](#adr-744-one-portrait-source-for-guard-paint-2026-12-21) | One portrait source for guard paint (2026-12-21) | implemented |

### ADR-008: HoMM-inspired, not a clone; dark-fantasy realistic presentation
**Status**: accepted (2026-10-15)
We keep HoMM3's loop and structure but take deliberate departures, logged in [departures.md](../../docs/design/departures.md).
Art: realistic lighting and PBR materials, dark and grim atmosphere, recognisable nods to the
original. Modes in priority order: single-player vs AI, hot-seat, story campaign. Online multiplayer is
out of scope (LAN multiplayer added by ADR-088, ADR-098).

### ADR-022: Strategy camera
**Status**: accepted (2026-10-15)
Tilt 15–30° from vertical, coupled to zoom (zoomed in = 30°, zoomed out = 15°); rotation limited to ±45°
around the vertical axis, so the map never appears upside down and art can assume a "south-ish"
viewing direction; zoom and pan. Implemented in `StrategyCamera` (Godot.Shared), verified in Godot by the Phase 0 spike (ADR-043).

### ADR-095: Speed settings and hero walking (implementation, 2026-10-29)
**Status**: implemented (2026-10-29). Carries out ADR-090's speed settings (UI-1). Choices made here are marked *(choice)*.

- **Settings**: `SpeedSettings` (core, `Settings`): own heroes, computer heroes, "show computer heroes" and battle animations, each **slow,
  normal, fast or instant** (`AnimationSpeed`; 0.5×, 1×, 2×, no animation *(choice)*). "Own heroes" means every human player's heroes (hot-seat
  included); "don't show" is the computer heroes' fifth choice. Defaults: normal everywhere, computer heroes shown *(choice)*.
- **The file**: `SettingsFile` (Core.Data) keeps them in `settings.json` in the user data folder (`{"speed": {...}}`, room for later settings);
  a missing or broken file, or a missing value, gives the default. `--settings=<file>` uses another file (the smoke scenarios start from the
  defaults). Not in saves; no rule reads them.
- **Screen**: three rows under the save list and auto combat in the game menu (F10); a change applies at once and is written to the file.
- **Hero walking**: a step is 0.15 s at normal speed, as before, now with a small hop of the placeholder capsule. A computer hero's step is
  shown only when computer heroes are shown and the viewer sees one end of the step; otherwise it happens at once.
- **Computer turns**: the AI still plays a whole turn in one go. The hero views play the steps back one hero after another on one clock
  (`MapViewContext.Schedule`, advanced by the world view's frame time, so Movie Maker runs keep step). While computer steps are shown, the game
  app holds the AI, the next human turn, the input and the turn clock, and the camera follows each computer hero the viewer can see when it
  starts to walk; the map turns to the next human player when the playback ends.
- **Battles**: `BattleView3D.Speed` scales the animation queue; instant applies each step at once, like quick combat.
- Tests: `SettingsFileTests` (round trip, broken and missing files, partial files, step lengths). Smoke: `game-speed-settings` (the menu sets
  "Your heroes" to Slow, then the hero walks a route); the `game-auto-combat` clicks moved with the taller menu; `smoke-godot.ps1 -Only`
  runs some scenarios.

### ADR-154: Right-click information windows and "Detailed tooltips" (ADR-118 UI-3 c–d, ADR-125, 2026-11-09)
**Status**: implemented (2026-11-09), superseded in part by ADR-685 (placement and pinning). *(Proposal)* marks the agent's choices, for play-testing.

- **Window**: a right click opens one panel beside the pointer, above every screen: a title, what kind of thing it is, then its lines.
  *(proposal)* Holding the right button and letting go after 0.3 s closes it again (read while held); a quick click leaves it open until the
  next click or key. A left click or Escape that closes it does nothing else; another right click goes on to open the next window. The hover
  tooltips stay as they were.
- **What has one**: on the map a hero, a neutral stack, a town, any other object and open ground (terrain, road, river); in battle a stack
  (its count, top creature's health, Attack and Defense with what its hero, terrain and spells add, speed, initiative, morale, luck, shots,
  whether it retaliated, its rules in words and the spells on it); on the hero screen the army, the skills, the known spells (now one button
  each), the adventure spells and the artifacts; on the exchange screen the two heroes, their stacks and artifacts; on the town screen the
  buildings (every level with its cost, needs and income, what is built), the dwellings, the recruit buttons and the stacks; in battle the
  hero's and the stack's spell buttons.
- **What the player may know**: another player's hero, a neutral stack and a town show what the viewer's Scouting shows (ADR-125); an object
  under the fog shows as last seen (*"Last seen here; it may have changed since"*), an unexplored cell has no window. A town of the player's
  own lists its buildings; an object given once per hero or to its first visitor says which of the player's heroes took it.
- **"Detailed tooltips"** (off by default): a checkbox in the F10 menu, kept in `settings.json` beside the speeds (a new `interface` section;
  a file without it reads as off). It adds the formulas and the raw numbers: a creature's strength and map speed, the damage formula in
  battle, a spell's effect at each rank with the amount at the hero's Spell Power, an artifact's effects, a hero's base stats, ids.
- **Code**: core `Info/InfoSheets` (`InfoSheet` records, pure functions of the state: `Creature`, `BattleStack`, `Hero`, `Skill`, `Spell`,
  `Artifact`, `Building`, `Dwelling`, `MapCell`, `Town`); `DamageCalculator.AttackOf` / `DefenseOf` (what `Damage` already added, now shared);
  `InterfaceSettings`, `SettingsFile.LoadInterface`. Godot `InfoWindow` (a canvas layer) and `control.WithInfo(detailed => sheet)`. The map's
  right click (which showed a scouted army on the status line and an enemy town in the intel panel) now opens the window. Tests
  `InfoSheetTests`, `SettingsFileTests`; smoke scenario `game-info-windows`. No save format change.
- **Not done**: a long press on touch; windows for the kingdom overview, the tavern's heroes and the decision prompts.

### ADR-156: The configurable layout and the "Layout" tab (ADR-118 UI-3, 2026-11-09)
**Status**: implemented (2026-11-09); superseded in part by ADR-309 (one arrangement, mirrored or not) and ADR-314 (the initiative bar at the bottom by default). *(proposal)* marks the agent's choices, for play-testing.

- **The tab**: the F10 menu now has three tabs, "Save and load", "Settings" (auto combat, the speeds, "Detailed tooltips") and "Layout".
  Close and "Main menu" stay below the tabs. The layout choices: the battle's initiative bar (top, under the title, or bottom), the
  minimap's corner (any of four), the hero and town lists (beside the minimap, or along the bottom) and the action panel's side (right or
  left), plus "Default layout". A change shows at once, on the map and in a running battle.
- **Kept per computer**: `LayoutSettings` in the `layout` section of `settings.json`, beside the speeds and the interface settings. It is
  not in saves and changes no rule. A file without the section gives the default, which is the layout before this ADR.
- **Where the parts go** *(proposal)*, `HudArrangement`: each corner holds a stack of parts, from the corner outwards. The minimap (with
  "Switch level") is nearest its corner. Lists "beside the minimap" follow it in its stack, as in HoMM. Lists "along the bottom" run as rows
  between the bottom stacks, with narrower entries. The action panel (kingdom, quests, puzzle map and dig, marketplace) stands at the top
  of its side, after the minimap and lists if they are there. The turn, resources and status block does not move: it stays at the top left,
  beside the top-left stack. The bottom right leaves room for the menu button. With the initiative bar at the bottom, the battle log and
  the actions move up above it.
- **Code**: core `LayoutSettings` and `HudArrangement` (Domain) and `SettingsFile.LoadLayout` / `ReadLayout` (Data), with tests. Godot
  `AdventureHudLayout` is a full-screen container that lets the mouse through. It places the parts and moves them without reparenting,
  because a part's event subscriptions last only while it is in the tree. `HeroListPanel` and `TownListPanel` have a `Horizontal` form,
  `BattleHud` has `Layout`, and `GameMenuPanel` has its tabs and `LayoutChanged`. No save format change. Smoke scenario `game-layout`;
  `game-auto-combat` and `game-speed-settings` now open the "Settings" tab.
- **Not done**: the spacing pass (ADR-118 b); a layout for the 2D harness and the map editor.

### ADR-163: The spacing pass, the main menu's picture and small usability fixes (ADR-101, ADR-118, UI-3 b, 2026-11-09)
**Status**: implemented (2026-11-09); *(proposal)* marks the agent's choices, for play-testing.

- **Spacing** (UI-3 b): one set of numbers, `UiSpacing`, as theme constants, with Godot's default fonts, colours and boxes: 4 px between
  slots and grid cells, 6 between rows, 8 between controls side by side, 16 above a section's heading, 8 inside a panel, 16 inside a
  screen or window over the map, 8 from the window's edge *(proposal: the numbers)*. Each app merges them into Godot's default theme at
  start (`UiSpacing.Apply`): a theme on the root window does not reach controls under a `CanvasLayer`, where every HUD part and screen
  is. Panels lose their own separation numbers; the HUD's corners, the battle HUD, the turn timer, the information window, the menu
  button and the editor's and harness's panels place themselves with `UiSpacing.ScreenEdge`. Section headings (`AddHeading`) on the
  hero, exchange and town screens, the F10 menu's speed settings and the editor's inspector and conditions panels.
- **Main menu picture**: the reference prototype's main-menu picture (`reference/ew`, the owner's), saved as
  `textures/ui/backgrounds/main-menu.jpg` (JPEG, 0.4 MB instead of a 2.9 MB PNG, for the LFS quota), covers the window behind the main
  menu, the new-game screen and the leaderboard (`MenuBackground`: cropped to fit, never stretched, darkened by a quarter
  *(proposal)*). Those screens stand in dark panels that let a little of it through (`Screens.UseMenuPanel`); the main menu is a column
  on the left, as in the prototype.
- **Usability** *(proposal: which ones)*:
  - **Continue** heads the main menu: it loads the newest save (autosave or named; its tooltip names it) and has the focus; without a
    save it is disabled and New game has the focus. A save that fails to load leaves the F10 menu open with the reason.
  - The "Menu (F10)" button shows only in a game; on the screens before a game it covered nothing useful and opened a menu with only
    Load (F10 still works).
  - The F10 menu and the result screen are opaque, like the other screens: the map and the picture no longer show through their text.
  - The new-game screen's title is centred, like the leaderboard's.
- **Smoke**: `game-main-menu` presses its buttons by name (which button has the focus depends on whether the computer has a save).
- **Not done**: fonts and a theme of our own (the art pass); the town screen's inner rows keep their own layout; the editor's toolbar
  rows keep fixed offsets.

### ADR-176: Fog of war looks: a starry void or clouds, opening as the hero walks (2026-11-11)
**Status**: accepted and implemented (2026-11-11), the owner's request with reference shots of a starry fog; builds ADR-099's smooth fog. Outer boundary superseded by ADR-610.
- **Two looks, a setting on this computer** (`InterfaceSettings.Fog`, menu "Settings" → "Fog of war"; the settings file's `interface.fog`):
  **Dark** (the default *(owner's choice)*), a starry void: the map floats in space; **Clouds**, thick drifting clouds. Both hide exactly
  what the rules hide; **Clouds are opaque** like the void *(owner's choice: not see-through)*. Explored tiles out of sight (refog mode)
  are veiled: dimmed under the void, a thin haze under the clouds. The editor shows no fog.
- **Technique: a full-screen pass, not a mesh over the tiles** (`FogView`, `shaders/fog_of_war.gdshader`). Each pixel reads the depth
  buffer, finds where it stands on the map and reads a fog mask there (one texel a tile, with a hidden border). So an object at the edge
  shows the part that stands on explored ground and the rest dissolves (ADR-099); pixels with nothing behind them use the ground plane.
  The mask is blurred and read through a slowly moving noise warp of about a tile, so the edge wanders and never shows the grid; an edge
  between an explored and an unexplored tile fades over about 1.3 tiles in both looks *(owner's choice)*. The map's own edge melts into
  the void the same way.
- **The animation is real 3D parallax, not a scrolling picture**: three star layers and a nebula lie on planes 40 to 160 units below the
  map, so they shift against the land as the camera pans, turns and zooms; the nebula drifts, the stars twinkle. The void is mostly
  truly black: sparse stars, about one in eight big and bright, and small faint violet-blue nebula wisps *(owner's choice)*. The clouds lie on two
  planes above the ground and drift with the wind. Edge of the land under the void: a wide dark rim first, then the stars.
- **Procedural by default; textures optional**: `textures/fog/nebula.png` replaces the procedural nebula and `textures/fog/clouds.png`
  adds detail to the clouds when present (prompts for an image model were given with this ADR; the shots in the request are the target).
- **Smooth reveal**: the core reveals at once; the view fades each tile over 0.9 s, starting when the step that revealed it starts to play
  (`MapViewContext.LastStepStart`), so the fog rolls back as the hero walks. A reveal of 30 tiles or more (a captured town, a Crypt, a
  spell) opens as a wave from its middle. Entering or leaving sight fades in 0.5 s. A new viewer (hot-seat) or level snaps without fading.
- Rendering only: rules, saves and the AI are unchanged.

### ADR-178: Information windows for the kingdom overview, the tavern and the decision prompts (ADR-154, 2026-11-11)
**Status**: implemented (2026-11-11); *(proposal)* marks the agent's choices, for play-testing.

- **Kingdom overview**: a right click on a row's name or detail opens what it pays (a provider: what a week brings and what waits there),
  then the town's, mine's, provider's or hero's own window, as on the map. The "Every day" and "Waiting at providers" rows open the totals
  split into towns, mines and heroes *(proposal)*.
- **Tavern**: a right click on a hero's card or its Hire button (the tavern screen, and the town screen's Tavern row) opens the hero for hire:
  stats, specialty, each starting skill with what it does, the preferred creature and what that gives, the troops it brings, the price or why
  it is refused; detailed, its roster id and its rank in the faction's pool. A hero of the player's own coming back shows its hero window. The
  card's preferred creature and troops lines open the creature's window.
- **Decision prompts**: a right click on the prompt opens what it is about: the object the hero visits, with what it offers now in place of
  "Visit it to see what it holds" (the chest's two rewards, the price, the sphinx's question, the hut's skills, the gate's towns); the stack
  offering to join or fleeing, with its exact count; the hero who levels up or whose army is full. A map event's message, the battle and the
  exchange have none. The skill buttons (a level-up, a witch hut) open the skill with the level it would reach, a town gate's buttons the
  town, a full army's ticks the stack, a guard's buttons the stack.
- **Code**: core `InfoSheets.Income`, `KingdomTotal`, `TavernHero`, `Decision`, `SkillChoice` (`InfoSheets.Screens.cs`); the Godot panels add
  `WithInfo`. Tests `InfoSheetScreenTests`; smoke scenarios `game-info-screens` and `game-info-prompts`. No rule, map or save format change.
- **Not done**: the map tavern's offers (the object service screen), a long press on touch.

### ADR-179: A rounder, smoother fog edge; half the stars, coloured like real ones (ADR-176, 2026-11-11)
**Status**: accepted and implemented (2026-11-11), the owner's request: the revealed area looked rugged, not round.
- **A round clearing with a soft edge**: the fog mask (one texel a tile) is blurred with a 5×5 binomial filter (close to a Gaussian of about
  a tile) instead of a 3×3 tent, so a revealed circle of tiles loses its staircase; the edge fades over about two tiles. The noise warp that
  sways the edge is broad and slow (two octaves, under a tile) instead of four octaves over almost two tiles, so the line stays smooth. Under
  the void the dark rim starts a little later, so the clearing keeps its size; under the clouds the puffs move the edge less.
- **Half the stars**: each of the three star layers has half the stars it had; their size, brightness and twinkle are unchanged.
- **Star colours by temperature, like real stars** *(owner's choice)*: most are near white, pale yellow to pale blue; a few are accents from
  deep orange to blue. A star's halo carries its colour, its core is a little whiter. A bright star is dimmed as a whole rather than clipped,
  so a hot star stays blue instead of burning out to white.
- Rendering only (`shaders/fog_of_war.gdshader`): rules, saves and the AI are unchanged.

### ADR-183: The ground is one splat-shaded mesh; the tile grid is an overlay and a setting (ADR-011, ADR-182, 2026-11-13)
**Status**: implemented. Rendering only: no rule, save or map format changes.

- **One mesh a level** (`AdventureMapView`): a vertex per tile corner, shared by the tiles around it, and one per tile centre, at the
  relief's heights (ADR-182), so the surface is unchanged and `MapSpace.ToGround` and picking still meet it. One draw call whatever the map
  size. Only a change of heights rebuilds it.
- **Splat shader** (`shaders/terrain_splat.gdshader`, `TerrainSplat`): the terrains' textures are the layers of one texture array (1024 px,
  built once from `textures/terrain/`, shared by every level; a texture borrowed by several terrains is one layer with a tint per terrain;
  a terrain without a texture is its palette colour). Which terrain a tile has is a map-sized texture, one texel a tile, so painting
  terrain changes texels, not the mesh.
- **Blended biomes, not following the grid**: a terrain's influence at a pixel is the tile picture blurred over the 3 × 3 tiles around it
  with a round kernel that reaches 1.5 tiles, so a single tile of another terrain is a round patch (not a square) and a diagonal staircase
  of tiles a slanted line; the place the picture is read at is pushed about by a slow noise (up to about a third of a tile), so borders
  wander. Where influences are close the terrains mix, the brighter texels of each ground first, so one ground creeps into the other
  rather than cross-fading. Broad lighter and darker patches break up wide plains. Steep ground (cliffs) is also textured from the sides.
- **The grid is an overlay** of the same shader: thin anti-aliased lines on the tile edges that fade out when zoomed far away. It is a
  setting: in the game "Show the tile grid on the map" (the F10 menu's "Settings" tab, `InterfaceSettings.ShowGrid`, kept in
  `settings.json`, **off by default**); in the map editor a "Grid" box beside "Level", on by default and not saved. Views read it from
  `MapViewContext.ShowGrid`.
- **Not changed**: the battlefield keeps its single-terrain material (`AdventureMapView.TerrainMaterial`); roads and rivers stay plates on
  the ground; the textures are still the placeholders (no normal or roughness maps yet: the look-dev spike and the PBR art).

### ADR-186: Fullscreen, short resource amounts, a status bar along the bottom and centred pop-ups (ADR-118, ADR-156, owner notes, 2026-11-16)
**Status**: accepted (2026-11-16), built (2026-11-16); superseded in part by ADR-309 (the resources leave the status bar). From the owner's notes in `ideas.md`;
*(proposal)* marks the agent's fill-ins, for the owner to change.

- **Fullscreen**: the game plays only in a window today. A "Window mode" row in the F10 menu's "Settings" tab: Windowed or Fullscreen
  (borderless, the screen's own size) *(proposal: Godot's borderless fullscreen, not exclusive)*; kept in `settings.json` with the other
  settings, not in saves; applied at once and at start. Alt+Enter switches it too *(proposal)*. The map editor gets the same setting
  *(proposal)*.
  - *Built*: `InterfaceSettings.Window` (`WindowMode`: Windowed, Fullscreen) in the `interface` section of `settings.json`; Godot's
    non-exclusive fullscreen. The map editor has no menu: Alt+Enter alone switches it, kept in the editor's own `settings.json`.
- **Short resource amounts** everywhere the UI shows a stock of resources (the resource bar, the kingdom overview, the marketplace,
  costs): gold shows up to 6 digits (999 999); above that in millions with one decimal, "321.7m". The other resources show up to 4 digits
  (9 999); above that in thousands with one decimal, "31.7k". Rounded down *(proposal: never shows more than there is)*; a trailing ".0"
  stays *(proposal: the width stays steady)*; gold past 999.9m goes on in millions ("1234.5m") *(proposal)*. The right-click information
  window shows the full number *(proposal)*. One engine-free formatter in core, with tests.
  - *Built*: `ResourceAmountText` in core; the resource bar, the kingdom overview, the marketplace, every cost row (town, tavern, decision
    prompts, buttons with a price) and the gold balance use it. A shortened amount names the full one in its tooltip; the information
    windows and costs in words (tooltips) keep full numbers. Past 999.9 of a unit the formatter steps up to the next one, for gold as well:
    "1.2b" rather than "1234.5m", and other resources go "999.9k" → "1.0m" (as `ResourceAmountText` was written and tested before this
    was built; the owner may still prefer millions for gold).
- **Status bar** on the adventure map: a narrow stripe along the bottom edge, edge to edge on screens up to 16:9; on wider screens it
  stays 16:9 wide, centred *(proposal: centred)*. The resources sit on it, aligned right; its left part shows the game's tooltips and
  labels (what is under the pointer, the hints line and the messages that now go to the status line at the top left). The top-left block
  keeps the turn and End turn *(proposal)*. Lists "along the bottom" (ADR-156) and the bottom corners' parts stand above the stripe; the
  "Menu (F10)" button moves onto the stripe's right end *(proposal)*. In the replay viewer the viewer's bar stands above it *(proposal)*.
  - *Built*: `StatusBar` on the adventure HUD; the top-left block holds only the turn and End turn. On the map, the status line names the
    hero, object or ground under the pointer (the information window's title). In the replay viewer the status bar stands *above* the
    viewer's bar, not below it: the viewer's bar is also shown in battle, where there is no status bar, so it keeps the bottom edge; the
    menu button stays in the corner beside it there. In battle the menu button stands in the bottom right corner as before.
- **Pop-ups in the centre**: decision prompts (questions, choices), notices and alerts open in the middle of the screen, over the map,
  instead of in the top-left block. The information window (right click) still opens at the pointer *(proposal)*.
  - *Built*: the questions (`DecisionPanel`) and notices (`NoticePanel`, which also carries the week's event and other alerts) in a
    centred column, 520 px wide, with opaque panels.

### ADR-190: A long press opens the information window on touch (ADR-154, roadmap, 2026-11-16)
**Status**: implemented (2026-11-16); *(proposal)* marks the agent's choices, for play-testing.

- **Touch as the mouse**: the game reads a touch screen itself instead of through Godot's mouse emulation (turned off while the game runs).
  One finger is the pointer: a **tap** is a left click where the finger went down; a finger **moved** more than 12 px *(proposal)* is a
  left drag from there; a finger **held still for 0.5 s** *(proposal)* is a right click there, so it opens the information window of what is
  under it, on the map, in battle and on every screen, exactly as a right click does (ADR-154, ADR-178). Every screen keeps handling the
  mouse only.
- **No click under a long press**: the left press waits until the touch is known to be a tap or a drag, so holding a finger on a hero or a
  tile never also selects it or plans a route. A tap therefore acts when the finger lifts.
- **The window stays open** *(proposal)* when the finger lifts, unlike a held right button (a finger covers the screen while it is held);
  the next tap closes it and does nothing else, as a left click does.
- **A second finger** while the first is still undecided cancels the touch; there are no two-finger gestures (pinch zoom) yet.
- **Code**: core `Settings/TouchGesture` (the tap, drag and long press, from finger events and a clock; no Godot), Godot `TouchInput` (a node
  the game adds: touch events in, mouse events out through `Input.ParseInputEvent`). `AutoInput` gained `touch:x,y,frames`. Tests
  `TouchGestureTests`; smoke scenario `game-info-touch`. The map editor does not take touch. No save format change.

### ADR-191: The UI theme and the HoMM-style side panel (ADR-118, ADR-156, ADR-163, ADR-186, roadmap, 2026-11-16)
**Status**: implemented (2026-11-16); superseded in part by ADR-309 (the side panel goes, the theme stays). *(proposal)* marks the agent's choices, for play-testing and the art pass.

- **The side panel**: one framed column down a side of the adventure map, from the top edge to the status bar (ADR-186), holding the
  minimap with "Switch level", the hero and town lists and the action panel, as in HoMM. It is opaque and takes the clicks on it, so a
  click there never reaches the map. A new row in the F10 menu's "Layout" tab, **Side panel**: Right (the default), Left or Off. The
  owner's note: the panel can stand on either side, as the game's settings say.
- **With the panel on** the minimap, lists and action rows of the tab are greyed: the panel puts the minimap at the top of its side, the lists
  beside it (vertical) and the action panel below them. Their values are kept, and apply again when the panel is **off**: then the parts
  stand free in the corners as in ADR-156. A settings file without the row gets the panel on the right *(proposal: the HoMM look is the
  default, also for a file that had placed the parts freely)*.
- **The turn block** (date, player, End turn) stays at the top of the map, beside the panel when the panel is on the left *(proposal: not in
  the panel; the date with the week's event is too wide for it)*. The status bar keeps its place and the menu button; the panel stops
  above it.
- **The theme** *(proposal: the colours)*: dark slate panels framed in bronze, Godot's default fonts. `UiTheme` holds the colours and
  builds the theme from `UiSpacing`'s spacing (ADR-163) plus the panel box and the buttons' boxes (Button, OptionButton, MenuButton: a
  dark face, a dim bronze frame, bright bronze under the pointer, with the focus and pressed); each app merges it into Godot's default theme
  at start (`UiTheme.Apply`, in place of `UiSpacing.Apply`), so the map editor and the 2D harness get it too. The opaque screens, the
  menu panels before a game, the status bar (a 2 px bronze top edge) and the side panel (a 3 px frame) share the colours.
- **Code**: core `SidePanel` in `LayoutSettings` (the `sidePanel` key of the `layout` section in `settings.json`), `HudArrangement.PanelSide`
  and `Effective`, with tests; Godot `UiTheme`, `AdventureHudLayout` draws the panel behind its side's stack, `GameMenuPanel` has the row.
  Smoke scenario `game-side-panel`; `game-layout` turns the panel off first. No save format change.
- **Not done**: the camera still centres on the whole window, so a hero it centres on stands a little towards the panel's side; fonts,
  textured frames and icons of our own (the art pass); the battle HUD and the town screen keep their own layouts.

### ADR-200: Terrains blend by height on the adventure map (ADR-183, 2026-11-17)
**Status**: implemented. Rendering only: no rule, save or map format changes.

- **Height-based splat blending** (`shaders/terrain_splat.gdshader`), after the method of "height-based texture blending"
  (habr.com/ru/articles/442924): each layer of the terrain texture array carries its ground's height in alpha (bright = raised). A terrain
  stands at its influence (ADR-183's blurred, noise-pushed tile picture, 0 to 1) plus `height_relief` × its height there; the terrains
  within `blend_depth` of the highest show, each weighted by how far it rises above that line. Defaults are the article's: relief 1,
  depth 0.2. So at a border the stones of one ground stand out of the other's sand and the sand fills the gaps between them, instead
  of a cross-fade or ADR-183's brightness-scaled mix. A terrain that cannot come within `blend_depth` even at its highest is not read.
- **Where the height comes from** (`TerrainSplat`): `textures/terrain/<terrain>_height.png` when it exists (the name the texture prompts
  already ask for), else the albedo's brightness (the article's "alpha from greyscale"); either is stretched to the full 0–255 range
  (2 % clipped at each end) so every ground's relief counts alike. Layers are RGBA8; the plain white layer is at mid height.
- **Not changed**: the battlefield's single-terrain material; terrain textures, the influence kernel and the edge noise.

### ADR-204: Cursors, icon-only buttons, a status bar on every screen, sorted map lists, difficulty icons (ADR-116, ADR-186, ADR-201, owner notes, 2026-11-17)
**Status**: accepted (2026-11-17); superseded in part by ADR-309 (End turn leaves the side panel); built: the map lists' sort and filter (`MapListView`, `MapSizeClass` in Core.Domain, kept as
`InterfaceSettings.MapSort` / `MapSortReversed` / `MapSizeFilter`; a map file that does not load has no size: listed under All sizes only, last
by size); the cursors' choice (`AdventureCursors`, `BattleCursors`, `GameCursor`, Core.Domain `Cursors`) and the melee side
(`BattleTargeting.SideOf`, `CompassSide`), shown by `GameCursors` (Godot.UI), which falls back to system cursors (arrow, hand, cross,
forbidden, busy) until the images exist; the hotspots are a table in `GameCursors.Definition`, not a `cursors.csv`; the icon-only buttons
(`UiIcons.WithIcon`, label in `status_label` metadata, `SetLabel` for buttons renamed later; the map editor shows the label as the tooltip);
the status bar on the town, hero and exchange screens (the map's bar on its own layer above them), in battle (no resources; the menu button
on its right end) and before a game (`SetupScreenHost.Bar`); the days a move takes from the 2nd on, a badge of light digits on a dark plate
at the route cursor's bottom right (Core.Domain `DaysBadge`, drawn by `GameCursors`, the image widened to the right so the hotspot stays).
Not built: the difficulty icons (no art yet); a button with a description or a refusal in its tooltip still shows it as a pop-up as well. From the
owner's notes in `ideas.md` and their answers; *(proposal)* marks the agent's
fill-ins, for the owner to change. No rule, save or map format change.

- **Cursors** ([cursor-prompts.md](../../docs/content/prompts/cursor-prompts.md)): the pointer changes with what a click would do, with HoMM3's and HoMM5's
  states and our own art. A standard arrow on menus, the town and hero screens and panels; an hourglass while a computer turn plays or a game
  loads; a horse on the adventure map (move, visit, attack, exchange with a hero, enter a town; the days a move takes drawn by the game from
  the 2nd day on), a helmet and a keep to select a hero or town, a shovel to dig, a spell cursor for an adventure spell's target; in battle a
  sword for melee, a bow (an arrow, and a broken arrow when the shot deals half or less), a wand for a one-target spell, a ring for an area
  spell, a boulder for the controlled siege engine against walls, a boot, a wing or a portal for walking, flying and teleporting, and a
  blocked sign where nothing can be done. **Static images** (the owner's answer), shipped at 64 px and scaled to 48 and 32; the hotspot per
  cursor in a `cursors.csv` *(proposal)*. A missing file falls back to the system arrow, as missing icons keep the text.
- **Melee direction**: over an enemy, the pointer's place in the hovered cell (eight 45° sectors round its centre) picks the side to strike
  from, one of **eight**; the sword cursor points that way and the cells the attacker would stand on (its whole footprint) are
  highlighted. The sectors are taken round the **target's centre** (for a 2 × 2 target its whole footprint), not the hovered cell's. A side
  the attacker cannot reach gives way to the nearest reachable one by angle *(proposal)*; a click attacks from the shown side. The choice of side and stand cells is engine-free (Core.Domain, beside `BattleGrid.AttackPositions`, with tests); so is the
  choice of cursor for what is under the pointer, on the map and in battle *(proposal: one resolver each, returning a cursor id; the views
  only map ids to images)*.
- **Icon-only buttons**: a button with an icon (`UiIcons`) shows the icon alone on a **square** button, **48 px** where buttons stand in a
  bar or panel (the side panel's actions, wrapping into rows; the battle bar; End turn) and **32 px** in rows and window headers (Close,
  the hero screen's arrows, the hero list's info) *(proposal)*; no text label. The owner's change: the buttons along a **window's bottom**
  (OK, Accept, Cancel, Start, Back, Leave, Close (Esc), Save, Load, Delete, Save replay) keep their **text** with a small icon before it,
  are as wide as their text and stand at the **right** of their row (`Screens.ButtonRow`). Hovering it shows its label, with its hotkey when it has one ("End turn (E)"), on the **status bar**, not as a pop-up
  tooltip. A button whose icon file is missing keeps its text.
- **The turn block in the side panel** (the owner's change): with the side panel on, **End turn** stands with the panel's action buttons
  (after the marketplace) and the **calendar** (the date with the week's event, whose turn it is) at the **bottom** of the panel, above the
  status bar, its lines wrapping to the panel's width. With the panel off, both stay at the top left as before (`TurnPanel.InPanel`).
- **A status bar on every screen** (the owner's answer): the adventure map's (ADR-186) also along the bottom of the battle, town and hero
  screens and the screens before a game (main menu, new-game screen, lobby, leaderboard, replay list) *(proposal: the same 16:9-wide
  stripe; resources only on the map and the town screen)*. Windows over a screen use that screen's bar. The map editor keeps pop-up
  tooltips *(proposal)*.
- **Map lists sorted and filtered**: every map list on the new-game screen's tabs (ADR-201), in the game and the LAN lobby, gets a **Sort**
  choice, **Name** (A–Z, the default) or **Size** (small first, then by name), a second press reversing it, and a **Size** filter: All, or
  one of the map presets (48 … 256; adventure-map.md) *(proposal)*. A map counts as the smallest preset that holds its larger side (an
  arena of 35 × 18 is 48); a template is listed under every size it supports and sorts by its smallest. The tab counts show what passes the
  filter; a chosen map that the filter hides gives way to the first listed. Sort and filter are kept in `settings.json`, the same for every
  tab *(proposal)*. The ordering and size rule are engine-free (Core, with tests).
- **Difficulty icons** ([icon-prompts.md](../../docs/content/prompts/icon-prompts.md), sheet 29): five icons for the five levels (Beginner … Expert), one
  helmet growing grander, as HoMM3 shows its levels as a row of pictures. The owner's answer: **icons only**; difficulty still sets only
  the starting resources and the score and never changes the AI (ADR-101). On the new-game screen the complexity becomes a row of the
  five icon buttons after a "Map default" text button *(proposal)*, the label on the status bar; the victory screen and the leaderboard
  show the icon beside the name.

### ADR-207: The ground is drawn in chunks; editor strokes redraw only what they reach (ADR-183, ADR-197, 2026-11-17)
**Status**: implemented. Rendering only: no rule, save or map format changes. Replaces ADR-183's "one mesh a level".

- **Why**: on a 256 × 256 map a height dab in the editor took about 250 ms: the whole ground mesh was built again (about 80 ms), and the
  start zones' plates (about 160 ms) were all laid again on every change of heights. Terrain painting rebuilt the whole terrain map
  texture from the map on every dab.
- **Chunks** (`AdventureMapView`): the ground of a level is meshes of `ChunkTiles` (32) × 32 tiles, built like the one mesh was (a vertex per
  corner, one per tile centre); a corner on a chunk's edge is worked out the same in both chunks, so they meet without a seam. A change of
  heights rebuilds the chunks with a tile that has a corner within one of a changed corner (a corner's normal comes from its neighbours),
  the apron only when that reaches the map's edge, and the roads and rivers of the tiles it touches. A few draw calls more; the camera skips
  the chunks out of view.
- **Painting** changes only the painted tiles' bytes of the terrain map, then uploads the texture (Godot has no partial update).
- **Start zones** (`StartZonesView`): a change of heights lays again only the plates on the tiles it touches; painting zones and a change of
  level still redraw them all.
- **Effect** (the editor on a generated 256 × 256 two-level map, Debug build, 20 height strokes / 20 terrain strokes): a height dab
  250 → 12 ms, a terrain dab 78 → 5 ms. The editor smoke frames are the same as before.

### ADR-208: Map objects are drawn in batches; captions show nearby or under the pointer (ADR-031, ADR-207, 2026-11-18)
**Status**: implemented. Rendering only: no rule, save or map format changes.

- **Why**: every object was a node with a mesh instance per box (its blocked cells, its entrance, its flag) and a caption of its own: a
  generated 256 × 256 map of about 2,000 objects made about 7,000 nodes, and every caption on the level was drawn wherever the camera was.
- **Batches** (`MapObjectsView`): the boxes, plates and flags of a level's objects are instances of one `MultiMesh` per box size, coloured per
  instance (the colours read as before: the instance colour is taken as sRGB). A removed object's instances are hidden and reused; when all
  are taken, the instances are doubled. Only the quest objects' shapes (EVT-5) stay nodes of their own.
- **Captions** show within `MapObjectsView.CaptionRange` (20 world units) of the camera, fading out over the last 2; the camera starts 16
  from what it looks at, so the captions around it show and zooming out hides them. The object under the pointer shows its caption from
  any distance: the game's and the editor's input set `MapViewContext.Pointed`.
- **Effect** (the editor on generated maps): nodes 7,017 → 1,250 at 256 × 256 (1,969 objects), 3,883 → 1,176 at 144 × 144. Draw calls in
  view stay about the same (about 135); the gain is in nodes, memory and the far captions not drawn.

### ADR-209: The ground is shown as a smooth surface, each tile drawn as 2 × 2 squares (ADR-182, ADR-207, 2026-11-18)
**Status**: implemented (the owner: "more detailed terrain, geometry ×4", smoothed hills, the apron alike); its mesh is 3 × 3 squares a tile since ADR-430. Rendering only: no rule, save or
map format changes. Changes ADR-183's and ADR-207's mesh (a vertex per corner and per tile centre, at the relief's bilinear heights).

- **Why**: four flat triangles a tile made hills faceted, with a crease along every tile edge.
- **The surface** (`ReliefSurface`, Core): monotone bicubic through the relief's corners: a cubic along x through four rows of corners,
  then one along y, with Catmull-Rom tangents limited after Fritsch and Carlson. It passes through every corner and is smooth across tile
  edges; over a tile it stays between that tile's own corners, so there is no ripple at a cliff's foot, flat ground stays flat and a
  level's height range is still its corners' range. Past the map's edge it takes the nearest edge corners, as before. Rules keep the
  bilinear `AdventureMap.GroundHeightAt` (the editor's "height where the stroke starts", levelling at entrances).
- **The view follows it**: `MapSpace.ToGround`, `GroundY` (heroes walking, picking) and `GroundNormal` (plates on slopes) read
  `ReliefSurface`, so what stands on the ground meets the mesh. A tile's shown ground reads one corner past its own on every side, so a
  change of heights re-places what stands on tiles touching `ReliefSurface.Reach(area)` (the area grown by one).
- **The mesh** (`AdventureMapView.Ground`): every tile is `Subdivisions` (2) × 2 squares of four triangles to the square's centre, 16
  triangles a tile (4 before); the chunks and the apron (as four strips) are built alike. Heights come from `ReliefSurface.Grid`, which works
  each corner row's cubic out once a column; normals come from the surface a quarter tile either way.
- **Cost** (the editor, Debug build, generated maps): building a level's ground 75 → 200 ms at 256 × 256, 32 → 75 ms at 144 × 144; a height
  dab's ground rebuild 1–2 → 4–9 ms.

### ADR-210: The adventure map's action buttons are a 3 × 3 grid in a corner of their own, with a spell book (ADR-156, ADR-191, ADR-204, owner notes, 2026-11-18)
**Status**: implemented; superseded in part by ADR-309 (a 2 × 5 grid with Move). No rule, save or map format change; the settings file's layout loses `actionPanel` (a side) for `actionButtons` (a corner).

- **The grid** (`AdventureHud.BuildActions`): nine square 48 px icon buttons, three to a row: hero screen (H), spell book (C), kingdom
  (K); quests (Q), puzzle map (P), dig (G); marketplace, switch level (L), menu (F10). It takes in the level switch that stood under the
  minimap, the hero list's per-hero "Info" button (now one button for the selected hero) and the menu button that stood on the status
  bar's right end (on the map; in battle it stays there).
- **Disabled, not hidden**: the hero screen, spell book and dig act on the selected hero (`AdventureHud.ShowSelected`) and are greyed
  without one, the spell book also for a hero without a book; the marketplace without a town marketplace; the level switch on a one-level
  map. The tooltip (shown on the status bar) says why. In the replay viewer the hero, spell book, dig and marketplace buttons are greyed.
- **The spell book** (`SpellBookPanel`): a window over the map with the hero's mana, its adventure spells to cast (the same buttons as the
  hero screen's, `AdventureSpellButtons`; an aimed one closes the book and waits for its cell) and its battle spells by school with their
  costs; a right click opens a spell's information window. C or Escape closes it, and so does the next turn.
- **Where** (`LayoutSettings.ActionButtons`, `HudArrangement`): any corner, chosen in the "Layout" tab like the minimap, after the minimap
  and the lists when they share it; default top right. With the side panel on the grid stands in the panel under the lists, as before.
  End turn no longer moves among the actions with the panel on: it stays with the calendar, at the panel's bottom.
- **Menu icon**: a stone gear from the owner (`menu.png`).

### ADR-211: Faction crests stand beside a faction wherever the UI names one (owner's heraldry sheets, 2026-11-18)

- **Art**: the owner's heraldry sheets ([icon-prompts.md](../../docs/content/prompts/icon-prompts.md), sets 23–28), cut into `textures/ui/heraldry/`:
  `crest_<town>.png` and `crest_group_<group>.png` (the figure on a painted shield) and `charge_<id>.png` (the figure alone, engraved
  silver rather than the flat white the prompts asked for: its alpha still serves as a mask). Loaded by `Heraldry`, scaled and cached like
  the other icons; without the file the UI shows the name alone.
- **Where**: the town type's crest before the town's name in the town list and the kingdom overview, beside the town screen's title and the
  hero screen's (a roster hero's faction), on each tavern card, in the new-game screen's faction column (each choice and the fixed
  faction), the leaderboard's faction column and the map editor's faction choices (the town inspector, the week events' factions).
- **Not yet**: the group crests (no screen names a group) and the charges in the player's colour on banners and map flags, which need
  textured banner meshes first.

### ADR-212: Terrain borders blend over two thirds of a tile; a picture repeats every 16 tiles with the repeat hidden (owner, 2026-11-18)

- **Border**: a terrain's influence at a pixel (ADR-183) is the share of its tiles in a small square round the pixel, not a round blur, so
  it rises from 0 to 1 over a band a third of a tile to each side of a tile edge (`blend_width`): a border blends over about two thirds of
  a tile and the rest of a tile is its terrain alone. The edge noise still bends the borders; a lone tile of another terrain is a square
  with rounded, wandering edges. The height blend (ADR-200) is unchanged.
- **Scale** *(superseded by ADR-415: 8 × 8 tiles)*: one repeat of a terrain's picture covers 16 × 16 tiles (32 × 32 squares of the
  ground mesh), was 3 × 3.
- **Repeat hidden**: the ground is cut into cells 7 tiles wide (`variation_cell`, along the same wandering lines, off the tile edges);
  each cell shows each terrain's picture shifted by a random amount of its own, and neighbouring cells meet with the same height blend over
  the same band. A pixel inside a cell reads each terrain once, near a cell border twice, at a corner four times.

### ADR-240: The splat reads adventure-only pictures and normal, roughness and occlusion maps (owner, ADR-183, 2026-11-19)
**Status**: implemented; the strengths (normals 2.5, occlusion power 2) superseded by ADR-473. View only: no rule, save, map format or
LAN change.

- **Adventure-only pictures**: a picture in `textures/terrain/adventure/` is the adventure map's in place of the shared one of the same
  name; the battlefield keeps the shared one. No picture uses it yet: the owner tried a 1024 px PBR grass set (albedo, height, normal,
  roughness, occlusion) and dropped it; the support stays for the next set.
- **Detail maps**: beside a picture, `<name>_normal.png`, `_roughness.png` and `_ao.png` (any of them) give it a layer of a second texture
  array (`detail_layers`: normal XY, roughness, occlusion; `detail_of` per terrain, 0 for none). The splat mixes the detail with the same
  height-blend shares as the colour. The normal map is read from above only (OpenGL convention, green up the picture) and added to the
  mesh's normal; steep sides stay flat. A terrain without maps is flat, roughness 0.95 (as before) and unoccluded.
- **Strength** (owner: the first cut looked flat): the map is lit almost only by the sun, and Godot's `AO` darkens only ambient light, so
  the occlusion also darkens direct light (`occlusion_light_affect` 1) and is deepened (`occlusion_power` 2); the normal map is bent
  harder (`normal_strength` 2.5), because a high sun shows little of a gentle one. *(placeholders, tune by eye)*
- A metallic map is not read: ground is not metal, and the shader's default is 0.

### ADR-244: Ground textures: each terrain its own saturated colour and structure, at a 30 m scale; the mood comes from light and grading (owner, ADR-183, 2026-11-20)
**Status**: accepted; the adventure map's scale superseded by ADR-415, the painted scale (30 m) by ADR-458. Art direction for the terrain textures; no code, rule or format change. The prompts are in
[terrain-texture-prompts.md](../../docs/content/prompts/terrain-texture-prompts.md).

- **Why** (owner): the first generated set (made from the "desaturated, grim, 6 m patch" prompts) came out faded, grey-brown and nearly
  alike, with plants as large as a hero on the map.
- **Distinct grounds**: every terrain owns a signature colour and a signature surface structure that no other terrain shares (the
  prompts' "Tell them apart" table); stones only on the stony grounds. Grass is dense and green, dirt is wet churned mud, highlands are
  blue-green with flowering heather, and so on.
- **Saturated textures, mood in the game**: the textures are rich in colour and fairly bright; the dim, cold world comes from the
  light, fog, the splat's patches and the post grading, which can take colour away. *(choice: a faded texture cannot be made to read
  again; a vivid one can be toned down.)* This narrows presentation.md's "desaturated earth tones" to the final image, not the
  textures.
- **Scale**: one texture shows about **30 × 30 m** on the adventure map (it repeats every 16 tiles, so a tile is about 2 m, a hero's
  height) and about **12 × 12 m** on the battlefield (8 cells). The prompts size plants and stones to that.
- If the new set looks too loud on the map, a saturation and brightness control in the grading or the splat comes next; it is not
  built.

### ADR-245: Asset prompts for spells, creatures, heroes and towns, UI pieces, roads and rivers, the puzzle map and the environment; cursors in grey iron; one layout for every prompt file (owner, ADR-116, ADR-204, ADR-244, 2026-11-20)
**Status**: accepted; the "one layout" point superseded by ADR-249. Art direction and asset prompts only; no code, rule or format change. Parts marked *(proposal)* in the prompt
files (creature and hero backdrops, the puzzle picture over closed pieces, textured road and river strips, bridges, scatter debris,
nine-slice UI frames) need view work once the art exists.

- **One layout** (owner): every prompt file in `docs/content/prompts/` reads the same way: a short intro, "Compose a prompt" (a formula
  of named blocks), "Blocks", "Output", the subjects, "After generating". Engine detail, sources and lore that do not go into a prompt
  are left to the design docs and ADRs; the terrain file loses its "How the game uses them" and world sections.
- **Cursors in grey iron** (owner: the first takes came out brown, the horses above all): every cursor is cold grey iron and steel,
  the horse a forged iron figure, bronze, gold and brown named in the negative prompt. Sets 1–3 are to be regenerated.
- **New prompt files**: [spell-icon-prompts.md](../../docs/content/prompts/spell-icon-prompts.md) (36 common spells, six a school: the
  heroes' specialties, the creature casters' spells, the staple adventure spells),
  [creature-icon-prompts.md](../../docs/content/prompts/creature-icon-prompts.md) (all 180 creatures, a base above its upgrade on one
  sheet, one file a faction under `creature-icons/`, and a backdrop a faction),
  [hero-town-icon-prompts.md](../../docs/content/prompts/hero-town-icon-prompts.md) (the 128 roster heroes, the ten town types walled
  and as villages), [ui-element-prompts.md](../../docs/content/prompts/ui-element-prompts.md) (frames, buttons and their states, slots,
  skill-level frames, bars, screen and town-screen backgrounds),
  [road-river-prompts.md](../../docs/content/prompts/road-river-prompts.md) (three roads, four rivers, three bridges),
  [puzzle-map-prompts.md](../../docs/content/prompts/puzzle-map-prompts.md) (a picture a playable faction, its chief figure in the centre
  that opens last), [environment-prompts.md](../../docs/content/prompts/environment-prompts.md) (`scenery.csv`'s pieces per ground
  family, battle obstacles, scatter debris, shared materials).
- **Portraits** face right and keep the face and weapon in the middle band of the cell, so the wide army slots can crop them.

### ADR-246: Town screen overhaul: a 3D town scene with full town windows, planned in six steps (owner, ADR-050, ADR-114, ADR-223, 2026-11-20)
**Status**: accepted (the direction and the plan); nothing built. Supersedes ADR-050's "the town screen is 2D, also in the 3D game"
once step 3 of the plan lands. Plan, study and questions: [town-screen-plan.md](../../docs/papers/town-screen-plan.md).

- **Owner**: the town screen is to be overhauled to the quality of a current commercial strategy game, its main screen a **3D town
  scene**, and in function on the level of HoMM3 with HotA and HoMM5: a main screen, a building tree, recruitment, the tavern, the
  marketplace, the blacksmith and the other town windows.
- **Shape**: a 3D diorama per playable faction with a **plot** per building and dwelling (a model per level), hovered and clicked to
  open the building's window; the HoMM bottom bar (garrison and visiting hero, seven slots each) kept; 2D windows over the scene
  (Hall, Recruitment, Mage guild, Tavern, Marketplace, Blacksmith, Fort, Caravan and the rest). Every action stays a command
  (ADR-036); the scene and windows only read state.
- **Order**: six steps, each leaving a working game: decisions and wireframes; the UI foundation (fonts, frames, shared widgets);
  the windows over a 2D main screen; the 3D scene in greybox for all eight playable towns; Haven and Inferno in full art (ADR-034);
  the other six; polish and the adopted extras.
- **Open**: TOWN-14 … TOWN-23 (camera, plots, a 2D fallback, new town mechanics, mood, growth in the scene, creatures and heroes in
  it, the art method, the arrival); the plan follows their proposals until answered. New rules among them (Recruit all, Upgrade all,
  trading any pair, …) each get their own ADR and tests.

### ADR-248: Icons and portraits painted realistically, not as cartoons: new style blocks and an anti-cartoon negative (owner, ADR-116, ADR-245, 2026-11-20)
**Status**: accepted. Art direction and asset prompts only; no code, rule or format change.

- **Owner**: the generated icons come out too cartoonish; the prompts, including those of icons already generated, are to make them
  less so.
- **Style blocks** (`ICON-STYLE-A`, `ICON-STYLE-B`, `ICON-STYLE-CREST`, `SPELL-STYLE`, `CREATURE-STYLE`, `BACKDROP-STYLE`, `HERO-STYLE`,
  `TOWNICON-STYLE`, `CURSOR-STYLE`): a realistic painterly style like a detailed oil painting or concept-art study; true proportions and
  anatomy; real materials with fine wear; naturalistic light with a full range of values and muted colour. Edges come from light and
  shadow, not drawn lines; "bold", "simple" and "chunky" are gone. Readability at 32 px rests on silhouette and value contrast. The
  cursors keep their thick dark outline, which they need over the map, but their metal is drawn realistically.
- **`ICON-NEG-TOON`** (in [icon-prompts.md](../../docs/content/prompts/icon-prompts.md)): cartoon, comic, cel shading, flat fills,
  vector and clip art, mobile-game icons, thick outlines, exaggerated proportions, glossy plastic, oversaturated colour. Added to the
  negative of every painted sheet (tiers A and B, crests, spells, creatures, heroes, towns). The cursors get the same words in
  `CURSOR-NEG`, without the outline terms. `ICON-NEG` now names "plastic CGI render" instead of "3D render", so realism is not pushed
  away.
- **Unchanged**: tier C (one-colour button symbols the theme tints) and the heraldic charges (flat white stencils), which are flat by
  design.
- **Regenerate**: the icons and crests already in `textures/ui/` (tiers A and B, the crests) and cursor sets 1–3.

### ADR-249: Prompts ready to paste: one block a sheet, at most a lead and an item elsewhere, negatives joined in advance (owner, ADR-245, ADR-248, 2026-11-20)
**Status**: accepted. Asset prompts only; no code, rule or format change. Supersedes ADR-245's "one layout" point; superseded in part by ADR-426 (the road, river and environment files).

- **Owner**: a prompt should not need three or more text blocks put together by hand.
- **Sheets** (icons, cursors, spells, creatures, heroes, town icons, UI state sheets): every sheet has **one complete prompt block**:
  style, look, grid sentence and the numbered cells already joined, every "cell rule" written out. The tables keep the cell → file
  mapping and the check-only columns (hotspot, "reads as"); the subjects live only in the prompt.
- **Single pieces with variants** (terrain map or battlefield, town stages, scenery per ground family, siege pieces): at most **two
  pieces**, a pre-joined lead and the item's own block.
- **Negatives**: one ready negative block per kind of prompt, joined in advance; every file is self-contained (no blocks taken from
  another file), except the faction creature files, which link to one negative in the creature file.
- **Cost**: the shared style wording is repeated in each prompt of a file; a change to it is made in every copy (each file's "Shared
  wording" note says which words to search for).

### ADR-284: Faction key paintings set each town's look (owner, ADR-008, ADR-246, ADR-248, 2026-11-22)
**Status**: accepted. Art direction only; no code, rule or format change.

- **Owner**: the generated town paintings (one to three a town, Conflux and Dragon Utopia included) set the factions' and the game's
  design direction.
- **Where**: the paintings are in `docs/content/art/towns/`; [faction-art.md](../../docs/content/faction-art.md) states what they
  share and each town's setting, light, landmark, buildings, colours and what to avoid. Where a town has more than one painting, the
  first is the reference and the others are variations.
- **Precedence**: every faction asset follows them (the town scene and its models, the adventure-map town models, the town-screen
  backgrounds, backdrops, puzzle pictures). A prompt or model that disagrees is fixed, not the painting.
- **Changes in the prompt files** (town models, town icons, town-screen backgrounds, the Haven and Necropolis puzzle pictures, the
  Necropolis backdrop): Haven is a lakeside town under a castle with round, conical-roofed towers and the gold sun on its
  banners (no sun-cage brazier); Necropolis' light is cyan on a grey plain and its spire a straight obelisk; Dungeon is an enclosed
  cavern with a gothic citadel (no sinkhole, no pool); Conflux has the Altar of Thought, a castle and a mage guild instead of the gear;
  Dragon Utopia is dark granite with a dragon-head crag (no sun relief); Swamp Bestiary stands in a dark pine forest with cyan accents.
- **Shared look** (ADR-008, ADR-248): painterly realism from one camera, a low calm foreground, seven to nine readable buildings, one
  focal point, warm light against cool shadow, magic glow only in small accents.
- **Regenerate**: the existing `puzzle_haven`, `puzzle_necropolis` and `creature_backdrop_necropolis` pictures, made from the old
  prompts (hill-town, crooked spire, green sky).
- **Open**: TOWN-18 (one mood per faction) can take each painting's light as the faction's lighting set; the second takes' light
  (Haven overcast, Stronghold dusk) could serve for weather or a week's tint.

### ADR-285: Creature portraits in 2 × 2 sheets; creature and puzzle prompts redone to the key paintings; rocky ground is dark granite (owner, ADR-284, 2026-11-22)
**Status**: accepted. Asset prompts and two placeholder colours; no rule or format change.

- **Owner**: regenerate the puzzle and creature icon prompts to the updated design; creature sheets 2 × 2 instead of 2 × 3; Dragon
  Utopia's ground darker.
- **Creature sheets**: every sheet is 2 × 2 at 1024 × 1024. A town sheet holds two creatures over their upgrades; a town's nine pairs
  take five sheets, the last with its pair in the left column and a second try at each in the right (the better take is kept). Sheets
  of single creatures (Conflux, Dragon Utopia, the last neutral sheet) hold four, spare cells taking a second try. Creature subjects are
  unchanged except Necropolis' glow (green to cyan) and the dragonyte's scales (granite grey).
- **Faction looks and backdrops** in every creature file follow [faction-art.md](../../docs/content/faction-art.md): Haven's grey steel,
  gold sun and lake; Sylvan's misty gorge; Academy's gold star; Necropolis' cyan on grey; Inferno's orange fire and red lava on black
  ash; Dungeon's enclosed cavern; Stronghold's low warm sun; Swamp Bestiary's dark pine green with cyan; Conflux's element crystals;
  Dragon Utopia's granite.
- **Puzzle pictures**: all eight subjects rewritten to the paintings' towns, centres kept except Haven's (a white banner with the gold
  sun instead of the sun-cage brazier).
- **Rocky ground**: dark blue-grey speckled granite with rusty ochre stains and pale lichen, medium-dark, in the terrain texture and
  the plateau scenery prompts; told apart from rock by smooth wide slabs and speckle, not slate strata and moss. Until it has its own
  texture, the borrowed rough texture is tinted dark blue-grey and the minimap colour darkened (`AdventureMapView.Tint`, `Palette`).
- **Regenerate**: every creature portrait and backdrop, every puzzle picture, and the rocky-ground texture when it is made.

### ADR-289: Creature portraits in high contrast with plain bases and clearly upgraded upgrades; Academy creatures redone (owner, ADR-285, 2026-11-22)
**Status**: accepted; partly superseded by ADR-318 (Academy subjects). Asset prompts only; no rule or format change.

- **Owner**, on the first Academy sheets: a base and its upgrade differ too little; the colours look faded; both apply to every
  faction. Academy: no green or teal; the master gremlin not sci-fi, a musket instead of a hand gun; the djinn sultan a woman in
  saturated blue; no cloth on the gargoyle; three creatures looked like golems; both snow maidens looked like the djinn; the golems
  not robots, only the upgrade with a gladius and in real steel; only the titan of steel, the colossus with no weapon.
- **Every creature sheet**: the light passage asks for strong directional light, high contrast and rich deep colours (was soft
  light and muted colours); the upgrade cell asks for the same face and build, larger, heavier armed, more ornate and richer in
  colour, told apart at a glance. `NEG-CREATURE` adds faded, washed out, low contrast, desaturated, grey cast, sci-fi, robot, mecha and
  an upgrade identical to its base. The output rules say a base stays plain and its upgrade gains a feature that shows at 48 px.
- **Academy**: creatures in royal blue, bright steel, gold and ice-blue light, no verdigris (the buildings keep it); stone, iron and
  spirit creatures wear no cloth. The master gremlin carries a flintlock musket and powder horn; the iron golem is a crude forged iron
  statue with bare fists; the obsidian gargoyle keeps spread wings and horns; the animated armour is polished steel plate with a
  gladius; the snow maiden and enchantress are solid women in white fur and royal blue, not mist; the djinn sultan is a woman with
  sapphire-blue skin; the colossus is a living frost-grey giant with no weapon, the titan the same giant in polished steel with a
  lightning spear.
- **Academy by lore**: the thane and thunder thane, the efreet and the golden golem stay neutral in the game (not hired in the
  town, ids unchanged) but are Academy creatures by lore: drawn in its style on its backdrop, on Academy sheet A6. The thane is a
  pale-blue rune-tattooed half-giant with an axe (told apart from the colossus); the efreet a fire spirit in the djinn's gold
  shackles; the golden golem a slender gold statue. Likewise the specter and the banshee are Necropolis creatures by lore, in the
  spare right column of Necropolis sheet N5: a veiled ghost woman fading into mist (told apart from the wight and the wraith), the
  banshee her wailing upgrade with streaming white hair, cyan only. The timber and dire wolves are Sylvan by lore, in the spare
  right column of Sylvan sheet S5 (moss in the fur, pale-green eyes; the dire wolf with an elven collar of carved wood and antler).
  The gogs and the breeders are Inferno by lore: the gog and magog in the spare right column of Inferno sheet I5 (a squat wingless
  ash-grey demon, told apart from the imp), the breeders on a new sheet I6 (ember eggs, no green). One neutral sheet is left: the
  mammoths with the bandit over the troll.
- **Regenerate**: every creature sheet.

### ADR-292: Town screen answers: the proposals, no creatures or hero models in the scene, art after the key paintings (TOWN-14 … TOWN-23, owner, ADR-246, 2026-11-22)
**Status**: accepted; nothing built. The owner's answers in the [town screen plan](../../docs/papers/town-screen-plan.md#questions);
TOWN-15 is ADR-291. The plan's step-by-step implementation is in its [roadmap](../../docs/papers/town-screen-plan.md#implementation-plan).

- **The proposals** (TOWN-14, TOWN-16, TOWN-17, TOWN-18, TOWN-19, TOWN-23): a fixed hero shot turned ±25° and zoomed in two steps, the
  window opening at once; no 2D fallback, `TownPanel` kept in the harness; one lighting set per faction with a light week tint, no day
  cycle; walls by fort level and street filler by town hall level in three steps; a 0.5 s fade into the town.
- **TOWN-17 mechanics**: Recruit all, Upgrade all, tavern rumours, dismissing a stack and renaming a town now; any resource for any
  other at A's sell price over B's buy price; resources sent only between teammates; a goal building later (UI only); no selling of
  artifacts or creatures; spell research a candidate after step 6. Each is built as a core task of the plan's step 2 with its own ADR.
- **TOWN-20** (owner): no creatures idle at the dwellings; the scene has no creatures.
- **TOWN-22** (owner): no hero models in the scene; the garrison hero shows only as its banner on the keep.
- **TOWN-21** (owner): the proposal (a kit per faction, image-to-3D with clean-up for landmarks, Haven and Inferno first,
  `town-scene-prompts.md`), following the latest art direction: the key paintings and faction-art.md (ADR-284) and realistic, not
  cartoon (ADR-248). The style frame of step 0 is Haven's greybox lit after `key_haven-1`.

### ADR-293: Sylvan creatures redone to the owner's review (owner, ADR-289, 2026-11-22)
**Status**: implemented (2026-11-26: sheets S1–S5 and the backdrop generated and cut); partly superseded by ADR-319 (sheet S4). Asset prompts only; no rule or format change.

- **Owner**, on the first Sylvan sheets: the pixie and sprite looked like goblins and carried weapons; the satyr smoked a pipe and its
  upgrade looked the same; the dancers should be men with sabers, closer to the classic elven blade dancers; the hunter a woman and
  her upgrade a man, with a composite or recurve bow, not roots and branches; the druid a man, its upgrade looked the same; the
  pegasus needs a rider, its upgrade in mithril; the moon doe a glowing ghost; the unicorn too hairy; no lanterns on the ancient
  treant; no leaves and moss on the wolves, the dire wolf bigger and black.
- **Sylvan look**: leaves, moss and vines only as patterns on clothing and armour, never growing on bodies, fur or weapons; elves in
  fitted leather and pale carved-wood armour with leaf-shaped steel and gold-leaf trim.
- **Subjects**: the pixie a tiny elven faerie woman with bright dragonfly wings and empty hands, the sprite with luminous blue-violet
  butterfly wings; the satyr bare-chested with a club, its upgrade in a cuirass with gold-capped horns, a war sickle and a shield; the
  blade and war dancers elf men with two curved sabers; the hunter an elf woman and the arcane archer an elf man, both with clean
  composite recurve bows; the druid a bearded man in plain robes, the elder an old white-bearded man in a grand mantle with an antler
  crown; the pegasus ridden by an elf with a spear, the silver pegasus and its rider in mithril; the moon doe a translucent glowing
  spirit; the unicorn with a short neat mane; the ancient treant with a bark beard and autumn crown; the timber wolf clean grey, the
  dire wolf a massive black wolf.
- **Regenerate**: Sylvan sheets S1–S5.

### ADR-294: Town screen steps 0 and 1: the shell behind --town-screen=new, Haven's style frame, two font pairings, nine-slice frames, the shared widgets, the heroes' swap (ADR-246, ADR-292, 2026-11-22)
**Status**: implemented; the font pairing waits for the owner's pick, the budget numbers for the reference PC and the Deck. The
[town screen plan](../../docs/papers/town-screen-plan.md#implementation-plan)'s steps 0 and 1.

- **Shell** (step 0): `TownScreenPanel` (`Hud/TownScreen/`) opens instead of `TownPanel` with `--town-screen=new` until step 2 ends:
  the top bar (crest, name, ◄ ►, faction, town hall, governor, quick buttons, ×), the faction's key painting as the main area
  (`textures/ui/backgrounds/towns/`) with the notices card, the bottom bar (crest, the two army bars with Swap, income, date), and one
  window at a time over the dimmed painting (Escape closes it, a second Escape leaves). The Hall shows building tiles, the
  recruitment window creature cards with the recruit dialog; the other windows are titled and empty, the marketplace and tavern
  windows open today's screens. Both screens are `ITownScreen`s for the adventure HUD; the town sections take an `ITownSectionHost`,
  so both screens hold them.
- **Style frame** (step 0): `scenes/towns/haven.tscn`, Haven blocked out in CSG after `key_haven-1` (lake left, castle on a rise right,
  the mage guild's orb as the focal point, the tavern in the low foreground, snowy mountains far back). First renderer settings:
  Forward+, no SDFGI or VoxelGI (sky ambient light, SSAO, glow), filmic tone mapping, depth fog with aerial perspective, one shadowed
  sun. The frame budget is still to be measured on the reference PC and the Deck. Smoke `town-style-frame-haven` (a scenario may run a
  scene: `Scene`).
- **Fonts**: two OFL pairings in `fonts/` with their licences: Cinzel with Alegreya Sans (the default) and Marcellus SC with Fira Sans
  (`--fonts=b`, smoke `game-fonts-b`), for the owner's pick. Body text 16 px, headings 22, titles 28 (`HeadingLabel`, `TitleLabel`);
  the editor's compact variant keeps Godot's font and its look.
- **Frames and theme**: `UiFrames` draws greybox textures in code (a window's nine-slice bevelled bronze frame with an inner accent line
  per faction, slots, check and radio marks, the slider's grabber) until the UI art exists; `UiTheme` styles tabs, check boxes, fields,
  scroll bars, sliders, lists, menus, tooltips, separators, progress bars and embedded windows. Every panel with an opaque background
  takes the window frame. `WindowFrame` is a titled frame with a "×".
- **Widgets**: `CostLabel` (the lack in red, the shortfall in the tooltip; `WithCost(…, treasury)` on today's building tree, dwellings,
  tavern, blacksmith; the marketplace's buy price); `SliderDialog` (− / +, Max at what the treasury pays, cost of one, total, the
  treasury after paying; recruiting and splitting use it); `ArmyBar` with `ArmyBarGroup` (drag moves, merges or swaps; Shift + drag
  splits; Ctrl + drag moves one; Alt + click spreads; double or right click opens the information; a click picks and a click moves for
  the keyboard and the controller; the upgrade badge; a hero's frame dragged to the other row) on the town, hero and exchange screens,
  which lose their "Split" and "Recruit to visiting hero" check boxes (recruits go to the garrison, or to the visiting hero when the
  garrison has no room; the caravan sends the whole picked stack); `CreatureCard`; `BuildingTile` with its state by frame and symbol;
  `FocusOrder`.
- **Rules**: `SwapTownHeroesCommand`: the garrison and visiting heroes change places, each with its own troops (the garrison hero leads
  the garrison out, the visitor's army becomes the garrison); it needs both heroes and troops in the garrison, and the heroes on the map
  stay as many. `StackSpread`: a stack shared evenly over its army's empty slots, the stack keeping what does not divide, run as the
  existing stack commands. `TownRules.CheckUpgradeLine` for the badge and the command alike; `BuildingStatus.Closed` and
  `BuildingTree.DwellingStatus` for a line the 7-of-9 rule closed for good. Tests: `TownScreenFoundationTests`; the record names
  `swapTownHeroes` (re-pinned; older saves load unchanged).
- **Keys**: `TownScreenKeys`, the plan's keys as input actions the game app adds to its input map (the harness falls back to the keys);
  each quick button's label and key show on the status bar.
- **Smokes**: `game-town-shell`, `game-town-armies`, `game-hero-armies`, `game-fonts-b`, `town-style-frame-haven`; `game-artifact-drag`'s
  drop points follow the taller army rows.

### ADR-296: Town screen step 2: the windows over the key painting, the overview and plans in core, Recruit all, Upgrade all, dismissing, renaming, the rumour table, resource for resource, sending to an ally (TOWN-17, ADR-246, ADR-292, 2026-11-22)
**Status**: implemented. The [town screen plan](../../docs/papers/town-screen-plan.md#implementation-plan)'s step 2; the TOWN-17 answers
(ADR-292: a, b, c, e, h, i, j now) as rules.

- **Read models** (core, tested): `TownOverview` (the daily income; each line's growth next Monday by part, base, fort, artifacts, growth
  building and Grail, adding up to what the dwelling gets before next week's event, which is drawn on Monday; built today; the governor and its discounts; each plot's
  state: not built, built today, built, closed, citizens' homes while the Capitol stands) and `TownPlans` (Recruit all's and Upgrade
  all's orders and totals), so the screen, the AI and the commands agree. `Town.LastBuiltPlot` names the plot built today.
- **Recruit all** (TOWN-17 a): line by line, top tier first, the most the treasury still pays of the best creature each dwelling sells
  (the upgraded one in an upgraded dwelling), into the garrison while it has room for it, else the visiting hero; a line without room or
  money is skipped. `RecruitManyCommand` carries the orders: each checked as `RecruitCommand` would on copies, all or nothing, paid in
  one sum, one `CreaturesRecruitedMany` event.
- **Upgrade all** (TOWN-17 b): every stack of both rows the town can upgrade, best first (tier, then the larger stack, the garrison
  before the hero), each while the treasury pays the whole stack; skipped stacks leave room for cheaper ones. `UpgradeAllCommand` runs the
  plan it computes itself; refused when the plan is empty.
- **Dismissing** (TOWN-17 i): `DismissStackCommand` for a stack of an own hero on the map (never its last) or an own garrison (may be
  emptied); nothing paid back; `StackDismissed`. **Renaming** (TOWN-17 j): `RenameTownCommand`, one line of 1 to 32 characters once
  trimmed; `TownRenamed`. Both live in saves and replays as commands.
- **Rumours** (TOWN-17 h): the table `src/Core/data/rumours.csv` for maps without their own (a map's rumours, ADR-257, still come first).
  A player's taverns tell one line a week, drawn from a source seeded by the game's seed, the player and the week, as the tavern's offers
  are (ADR-070), not from `GameState.Random` on Monday as the plan said: the same all week while what it names stays, given back by replays
  and saves without being stored, and older records' random draws unchanged. Lines may name the strongest, richest or most-towned player and an artifact lying on
  the map with its third of the land (or the depths); a line naming what the game has not got is not told.
- **Trading** (TOWN-17 c, e): `ExchangeResourcesCommand` gives B units for `ceil(B × buy(B) / sell(A))` units of A at the player's
  marketplace rate (or a map marketplace's), gold on neither side; `SendResourcesCommand` sends any resources to a teammate still in the
  game, from a player with a marketplace town. The AI does not use them yet.
- **Hall columns**: a `kind` column in `buildings.csv` (`core`, `military`, `magic`, `dwelling`, `unique`; `BuildingCatalog.KindOf`).
- **The screen**: `TownScreenPanel` is the game's only town screen and the launch option is gone; `TownPanel` stays in the 2D harness
  (TOWN-16). The top bar renames the town and switches towns; the main area is the key painting with a strip of the town's buildings and
  the notices card; the bottom bar has the governor, the army rows, Split, Upgrade all, Swap, Dismiss, the income, the growth with its
  parts and the date. Windows (one partial-class file per group): the Hall (columns by kind, requirement links, hover chains, the 7-of-9
  block as a column per tier, the detail card with crossed-through previews), Recruitment and the dwelling window (the count dialog with
  its destination, Recruit all's summary), the Mage guild's shelves and the war lodge, the Tavern's hero cards (`TavernCard`, which
  replaces the old tavern screen; the crest until portraits), rumour and Thieves' Guild, the Marketplace (two columns, rate, slider, Trade, the Silo, sending to an ally), the Blacksmith's machine
  cards, the Fort's defences in words, the Caravan, the governor list, the Transformer. `SliderDialog` may ask a choice beside the count;
  `ConfirmDialog` asks before Recruit all, Upgrade all and a dismissal.
- **Tests and smokes**: `TownScreenRulesTests`; the record names `recruitMany`, `upgradeAll`, `dismissStack`, `renameTown`,
  `exchangeResources`, `sendResources` (re-pinned; older saves load unchanged). Smokes `game-town-open`, `game-town-switch`,
  `game-town-build`, `game-town-recruit`, `game-town-windows`; the town smokes run without the option, and `game-dwelling-caravan`,
  `game-info-screens`, `game-unique-buildings` and `game-magic` open the windows they need.

### ADR-297: Town screen step 3, task 1: the 3D town scene behind the bars, plots read from layout scenes, greybox blocks, hover and pick (ADR-246, ADR-292, 2026-11-22)
**Status**: implemented. The [town screen plan](../../docs/papers/town-screen-plan.md#implementation-plan)'s step 3, task 1.

- **`TownScene3D`** (Godot.Shared/Towns): a town type's layout scene with its own camera, light and `WorldEnvironment`, behind the town
  screen's bars. It loads `scenes/towns/<town>.tscn`, keeps one layout loaded, out of the tree while closed (its environment and lights
  leave with it), and frees it with the scene. Its plots follow `TownOverview.PlotsOf` and refresh on `TownBuilt`, `DwellingBuilt`,
  `TownBuildingDowngraded` and `TurnStarted`; a plot is rebuilt only when its state or level changed.
- **Layout convention** (the plan's "layouts as assets", made exact): a `Marker3D` per building and dwelling line, named
  `TownOverview.PlotNode(id)`: `plot_` and the plot id with dots as underscores, since a Godot node's name has no dots
  (`plot_dwelling-haven_footman`). Optional children: `Model` (the layout's own greybox, shown while built), `Hover` (an `Area3D`
  whose shapes are picked as boxes) and `Focus` (the camera's point). The root's `Camera` is the hero shot; missing camera, environment
  or sun get defaults. `TownLayoutTests` checks every layout's plots against its town type, both ways.
- **What a plot shows**: built (and built today, until the construction scene of task 6), the first of
  `models/towns/<town>/<plot id>_<level>.glb` (or a lower level's), the layout's `Model`, or a `PlotBlock`: a block sized by the
  building's kind (core broad, magic tall, a dwelling by its tier, unique), a gabled roof (a cone on magic buildings) and its name on a
  billboard sign. Not built, closed and citizens' homes show the bare land for now (homes, scaffolding and walls by level are task 3).
- **Hover and pick** are a ray against the plots' hover boxes, not physics: nothing waits for a physics frame and nothing collides. The
  town screen hands the scene the pointer through a transparent stage over the main area: the hand cursor, the name as tooltip and on the
  status bar, a click opens the building's window (a dwelling's window, or the information of a building without one) as its strip
  button does, a right click its information.
- **The game app** hides the adventure world, its sun, its camera and the HUD's map parts (`AdventureHud.MapPartsHidden`) while the
  scene is open (`GameScreens.ShowTown`); the notices go too, as the painting hid them; the status bar stays (a question hides the screen). A town type without a layout keeps the key
  painting, as does the 2D harness, which has no scene.
- **Haven's layout**: the style frame (ADR-294) became it: its castle keep is the town hall's model, the curtain walls and corner towers
  the fort's, the mage tower the mage guild's, the tavern, smithy and stables theirs, the archery targets the Archer's dwelling, the
  church the Monk's, the harbour the marketplace's; the other 13 plots stand on free ground as blocks. The style frame smoke runs it with
  every model in sight.
- **Smokes**: `game-town-scene` (the scene, a click on the tavern and on the keep, a right click on a block, back to the map);
  `game-town-open` and the other town smokes now open Haven's scene.

### ADR-299: Hero portraits: women's hair medium to long, a pose of each kind on every sheet (owner, ADR-298, 2026-11-22)
**Status**: accepted. Asset prompts only.

- **Owner**, on the redone Haven sheets: they look better; no short-haired women, medium to long hair; every portrait looked the same
  way, so vary the angle: some straight at the viewer, some to the left or right, some slightly upward.
- **Hair**: the style passage says women wear their hair medium to long, never cropped or shaved; the 30 cells of women with short,
  cropped, shaved or unnamed hair now name medium or long hair; the negative prompt adds short-haired women.
- **Pose**: each cell names its pose after the hero's name; every sheet has one towards the viewer (straight or head tilted), one
  turned left, one turned right (three-quarter, sometimes eyes on the viewer) and one with the chin lifted only a little (a first try
  tipped the head right back; the negative prompt adds head tipped back), in an order that changes
  from sheet to sheet; the light stays top left. The game does not mirror portraits (the old "face right" rule is dropped).
- **Sylvan** (owner, on the Sylvan sheet): elven men have no beards; no wide faces; some may look slightly East Asian. The Sylvan
  line asks for long narrow or oval faces, beardless clean-shaven men and some slightly East Asian features; Faelar, Calen, Rhovan and
  Orrindel lose their beards, Faelar, Caelwyn, Neriah, Calen and Rhovan their wide or square faces, and Aerendil, Varis, Ithiel and
  Siannon get slightly East Asian features.
- **Single cells** (owner, on the generated sheets): Benedikt Grau's chin lifted less; Sabine Kell more European; Rowena Pell a
  younger European woman; Sylvara, Faenor and Rhovan paler (Rhovan's dreadlocks loose hair); Neriah and Calen new non-African
  faces; Nymara young.
- **Haven portraits**: the owner's five Haven sheets are cut into `textures/ui/heroes/icon_hero_haven.<hero id>.png` (specks and
  fringe cleared); the game does not show hero portraits yet.
- **Regenerate**: every other hero sheet.

### ADR-300: Town screen step 3, task 2: greybox layouts for the eight towns after their key paintings, the layout check in the game, the town's painting as the sky (ADR-246, ADR-292, ADR-297, 2026-11-22)
**Status**: implemented. The [town screen plan](../../docs/papers/town-screen-plan.md#implementation-plan)'s step 3, task 2.

- **Eight layouts**: Sylvan, Academy, Necropolis, Inferno, Dungeon, Stronghold and Swamp Bestiary join Haven's (ADR-297) in
  `scenes/towns/`, each after its key painting and [faction-art.md](../../docs/content/faction-art.md): the faction's ground, sky, fog and
  sun, and its setting around the town (Sylvan's gorge with a waterfall and giant trees, Academy's snow, frozen lake and the cloud
  temple's peak, Necropolis' dead plain and far ruins, Inferno's ash and lava channels, Dungeon's cavern with a ceiling of stalactites
  and no sky, Stronghold's badlands and ruins, Swamp's channels, dark pines and sunken ruins).
- **One composition**: every layout uses Haven's plot places (the keep and fort on a rise at the back right, the landmark in the middle,
  the lesser buildings around it, a calm front band), so the shared hero shot frames them all; a few plots move where the painting
  wants it (Academy's cloud temple on its peak and observatory on a spur, Sylvan's gallery on a ledge, Swamp's Shell Wall before the
  stronghold). The landmark, the keep, the fort and the buildings the painting names have their own greybox `Model` (primitive meshes,
  so their hover boxes are written in the layout); the rest are blocks. The landmarks: the Elder Grove, Academy's mage tower with the
  castle's orrery beside it, the Necromancy Amplifier, the Altar of Brimstone, the Mana Spring, Stronghold's lodge under the beast skull,
  the Elder Totem (Swamp's War Lodge).
- **The layout check in the game**: `TownScene3D` reports an error when a layout it loads has no plot for one of the town's buildings or
  lines (the core `TownLayoutTests` checks both ways against a default town). The smoke `game-town-layouts` opens a fully built town of
  each type in turn, so it fails on such a layout and leaves a frame of each.
- **The sky**: when `textures/ui/backgrounds/towns/bg_town_<town>.jpg` exists and the layout's environment has a sky, that painting
  becomes the sky (`town_sky.gdshader`): its middle where the hero shot looks, its horizon on the horizon, 2.1 radians wide, the sky's
  top colour above it; the layout's `sky_span` and `sky_horizon` metadata change the fit. The procedural sky stays until the pictures
  are made; Dungeon's cavern has no sky and keeps none.

### ADR-301: Town screen step 3, task 3: plot states, walls as the siege has them, streets by the town hall, banners and the garrison hero's banner (TOWN-15, TOWN-19, TOWN-22, ADR-291, 2026-11-22)
**Status**: implemented. The [town screen plan](../../docs/papers/town-screen-plan.md#implementation-plan)'s step 3, task 3.

- **Plot states** (`TownPlot`, as `TownOverview.PlotsOf` has them): a plot not built, or a closed line, is unused land (its `Land` child
  when the layout has one, else the layout's ground) with nothing to pick; a building built today stands in scaffolding round its model
  until the next day; a closed line once the town has the Capitol shows the citizens' homes (its `Homes` child, else a few greybox houses in
  the town's look), with nothing to pick.
- **The scenery** is a core read model, `TownScenery`: the settlement (none, village, town, city by the town hall's level 0, 1, 2, 3–4), the
  wall's parts from `SiegeRules.Create` itself (Fort: wall and gate; Citadel: the moat too; Castle: towers and a wall as high as it is
  strong, `WallHealth`), the owner and the garrison hero with the town type of the hero's school. The siege's keep is not built: the
  layouts model it as the town hall on its rise, inside the fort's own walls.
- **Walls**: a layout's `Walls` node holds the wall's line (`Post0`, `Post1`, … markers) and its `Gate` marker; `TownDressing` builds the
  parts along it in the town's siege look (ADR-144): sections, the gatehouse, the moat outside (away from the plots) with a bridge, a
  tower with a banner at every post. Every layout's line runs up its left side and across its back to the keep's rise, the front left
  open for the hero shot.
- **Streets**: `Streets/Village`, `Streets/Town` and `Streets/City`, each shown from its settlement on, hold `Street*` (paving), `House*`
  (a house in the town's look) and `Banner*` markers; the layouts place them clear of the plots and the setting: a street in from the
  gate, lanes inside the walls, houses along them and in the gaps between the plots, the village nearest the middle of the hero shot.
- **Banners**: the owner's colour (grey for a neutral town) with the faction's charge (ADR-211) on the gatehouse, the towers and the
  streets; the garrison hero's banner, bigger and with the charge of the hero's own town type, on top of the town hall (the layout's
  `HeroBanner` marker moves it). A marker with children of its own is the layout's art and shows as it is.
- The scene follows `TownOwnerChanged`, `HeroEnteredGarrison` and `HeroLeftGarrison` besides the building events and the new day. Smoke
  `game-town-states` opens a village, a town, a city and a Capitol; `game-town-build` shows the scaffolding, `game-town-armies` the hero's
  banner.
- Not yet: a captured Capitol dropping to City Hall loses the homes (the plan keeps them; it needs the town to remember the Capitol).

### ADR-302: Town screen step 3, task 4: the town camera, turned ±25° round the town and zoomed in two steps by the lens, easing toward a building behind its window (TOWN-14, ADR-292, 2026-11-22)
**Status**: implemented. The [town screen plan](../../docs/papers/town-screen-plan.md#implementation-plan)'s step 3, task 4.

- **At rest the camera is the layout's hero shot**, and every town opens there (a town switched to with [ or ] too). Its moves are three
  numbers eased together (about 90 % of the way in 0.45 s, closing exponentially, so a new move mid-way just changes the goal): the turn,
  where it looks and the lens.
- **Turn**: Q and E held (60° a second; they turn it the way they turn the adventure map's camera) turn the hero shot up to 25° either way round the
  vertical through the plots' middle, which stays where it is on the screen; the shot's own tilt is kept.
- **Zoom**: the wheel over the scene, or + and − (the numpad's too), steps between the hero shot and two steps in by narrowing the lens (the tangent of half
  the field at 1, 0.75 and 0.56), not by moving the camera, so a close view never runs into the keep's rise or a wall.
- **A building's window**: the window opens at once; the camera eases toward the building's `Focus` marker behind it (to 0.42 of the hero
  shot's distance, the lens back to the hero shot's, the turn kept), whether the window was opened by a click in the scene, the building
  strip or a key. Closing the window, by Escape, ×, or a click beside it, eases it back to the turned and zoomed view. Turning and zooming
  wait while a window is open; Recruitment and the governor's window have no building of their own: opened from the scene's view they leave
  the camera where it is, opened over a building's window they close it and the camera eases back. The building under a still pointer
  follows the moving view, but not under an open window.
- The keys are input actions (`town_turn_left`, `town_turn_right`,
  `town_zoom_in`, `town_zoom_out`) beside the screen's others (ADR-294). The smoke script's `wheel:` takes a screen point
  (`wheel:up,2,640,360`; without one it turns at the screen's centre, as before); smoke `game-town-camera` clicks the tavern, turns, zooms, opens the Hall and comes back.

### ADR-304: Town screen step 3, tasks 5 and 6: the bronze outline, picking unused land, the ring of plots, "Show in town" and the construction scene (TOWN-14, TOWN-15, ADR-090, ADR-292, 2026-11-23)
**Status**: implemented. The [town screen plan](../../docs/papers/town-screen-plan.md#implementation-plan)'s step 3, tasks 5 and 6.

- **Outline**: the building under the pointer gets an outline in the UI's bright bronze, an inverted hull a few pixels wide at any distance
  (`town_outline.gdshader`, the meshes' material overlay), so it reads on any model without a second render pass. Its name and state are on the
  status bar: built, built today or not built, then what its next level waits for (can be built or upgraded, costs more than the player has,
  needs other buildings, or tomorrow when the town built today), in words, never by colour alone. The hand cursor and the right click for the
  information window stay as ADR-297 made them.
- **Unused land picks too**: a plot is picked by its hover shape when a building stands on it, or when the town can still build there
  (`PlotInfo.Buildable`: not a closed line, not the Grail building; lacking resources or buildings still counts). Its
  hover shape is the layout's `Hover`, or a box the size of its greybox block. Hovered, it shows a translucent bronze ghost of its first level;
  a click opens the Hall with that building selected (the Hall's tile keys are the plot ids). Closed lines, the Grail's plot and the
  citizens' homes pick nothing.
- **The ring of plots**: ← and → (the d-pad) walk the pickable plots ordered round the plots' middle as the screen shows them, so → goes right
  along the front and left along the back; the walk goes on from the plot under the pointer, or starts at the front's middle. The plot
  reached is hovered as the pointer would hover it; Enter (A) opens it. The ring takes its keys ahead of a focused button while no window
  is open; a key with nothing to walk or open goes on (Enter to the chat line). The controller's B is Escape and its shoulder buttons are [ and ]. They are input actions (`town_ring_left`,
  `town_ring_right`, `town_ring_open`) with joypad events beside the keys; the screen takes joypad buttons in `_UnhandledInput`.
- **"Show in town"** on the Hall's card closes the Hall and keeps a ghost of the selected level on its plot, the camera eased toward it as
  for a window; its line stands under the bottom bar's date. It is offered only for a plot that stands built or can still be built. Escape, a click in the scene, a step of the ring or any window puts it away and
  the camera eases back. The ghost is the model for that level, the layout's `Model`, or the greybox block, as the built plot would show.
- **The construction scene**: on `TownBuilt` or `DwellingBuilt` for the town shown, once the plots show it and unless the speed is instant,
  the window closes (one building a day: the Hall has nothing left to build), the camera eases to the plot and the building rises out of the ground through its scaffolding in a
  cloud of dust, then the camera eases back. With the Capitol, the citizens' homes on the closed lines rise with it. 1.5 s at normal speed,
  scaled by the own heroes' speed setting (ADR-090: slow 3 s, fast 0.75 s, none at instant), the setting for what the player does; a
  click, Enter or Escape ends it at once. The bell waits for the game's first sounds (step 4, task 6), which list the build sound.
- The smoke script's `move:x,y` moves the pointer without a button (hover). Smoke `game-town-pick` hovers the tavern and the caravan's land,
  walks the ring, opens the Stables' land, shows it in town and clicks the caravan's land; `game-town-build` now plays the construction scene
  before reopening the Hall.

### ADR-306: Town screen step 3, task 7: the fade through black into the hero shot and the layout loaded ahead (TOWN-23, ADR-090, ADR-292, 2026-11-23)
**Status**: implemented; the loader's "latest town wins" amended by ADR-558 (layouts kept as memory allows). The [town screen plan](../../docs/papers/town-screen-plan.md#implementation-plan)'s step 3, task 7.

- **The fade**: when the 3D scene opens from the map, the map's last frame darkens to black and the town's hero shot comes up out of it,
  0.5 s in all at normal speed, scaled by the own heroes' speed setting as the construction scene is (ADR-090: slow 1 s, fast 0.25 s, none
  at instant). It is only a picture over the screen (`TownArrival`, a canvas layer over the town screen and the status bar, under the
  dialogs): the town screen takes the pointer and the keys from its first frame. The map's frame is copied from the viewport once, as the
  scene opens. A town switched to with [ or ] does not fade (the scene stays open), nor does a town type without a layout (its painting).
- **Loaded ahead**: `TownScene3D.Prepare(town)` loads the town type's layout scene and its sky painting on the resource loader's threads
  while the scene is closed; once they are in, the layout is instantiated out of the tree and its plots dressed as that town has them, in
  one frame on the main thread (with the plots' own models, loaded there too: cheap in greybox, a candidate for the loader's threads when
  step 4's models come), so opening only adds it to the tree. One layout is kept, and the latest wish wins: a `Prepare` for another town, or
  the opening of a town of another type, lets a pending load go (collected once it finishes, or when the game leaves). Opening a town whose
  layout is still loading waits for that load rather than starting another. `TownPlot` measures
  its models through the transforms up to its marker, so the plots can be built out of the tree.
- **When**: a route shown on the map (`PathPreview.Shown`) that ends at the gate of a town of the player at this screen, which comes a
  click before the move; and at the start of that player's turn (and the game's) for the town T opens, the first in the town list, since the
  map has no selected town.
- **Under a second**: measured in the smokes at 1600 × 900, the first open took about 90 ms with the greybox layout loaded on the spot, 10–20
  ms loaded ahead, about 3 ms after that (the fade's copy of the map's frame comes after, in `Opened`). `Open` warns when it takes over a second; `LastOpenMilliseconds` keeps the time for the budget
  overlay (task 8).
- Smokes `game-town-arrival` (Orrin walks into Castlebridge, loaded at the turn's start: the fade; T: the fade again) and `game-town-route`
  (a route to Mosswatch loads Sylvan's layout in place of Haven's; the walk in opens it loaded).

### ADR-308: Town screen step 3, task 8: the budget overlay, the town scene's budget set and a layout's resources let go (TOWN-23, ADR-294, ADR-306, 2026-11-23)
**Status**: implemented; its one kept layout amended by ADR-558 (layouts kept as memory allows); the measurement on the reference PC and on the Deck waits for those machines. The [town screen plan](../../docs/papers/town-screen-plan.md#implementation-plan)'s step 3, task 8.

- **The overlay**: `BudgetOverlay`, a canvas layer over every screen in the game app, shows the frame's triangles, draw calls (with the shadow
  passes' share), the game's video memory and the frame time (the slower of the processor's and the graphics card's, each shown) against
  the budget, a number over its limit in red, and the town scene's opening time while one shows. F3 shows and hides it. The counts are the
  last frame's, the times the mean of half a second; the viewport's render times are measured only while it shows. The budget and the lines
  are engine-free (`TownSceneBudget`, `FrameSample` in Core.Domain/Towns, tests `TownSceneBudgetTests`). The frame time's limit is the
  Deck's when the game runs on one (Steam sets `SteamDeck=1`).
- **Measuring**: `--budget` starts the game with the overlay shown and writes its numbers to the log every ten frames, each line naming the
  town type shown (ten frames are a second of a smoke's movie; in a real window they are a sixth of one at 60 fps); `--budget=2560x1440`
  also renders the 3D that wide through the viewport's 3D scale (kept on a resize, the map's and the battle's 3D too), since a smoke's movie is the
  project's 1600 × 900 window whatever `--resolution` says (the bars are drawn at 1600 × 900, so the 3D costs what 1440p does and the 2D
  less). Smoke `game-town-budget` goes round the layouts map's eight fully built towns twice at 1440p. `TownScene3D.LastOpenMilliseconds`
  now times a town switched to with [ or ] as well as one opened from the map, since a switch to another type loads its layout.
- **The budget at full build**, the whole frame counted as Godot counts it: **≤ 1.5 M triangles; ≤ 2,000 draw calls**, the depth pass and
  the four shadow cascades included; **≤ 1 GB of video memory** for the game while the town shows; **60 fps** (16.7 ms) on the reference
  PC at 1440p and **40 fps** (25 ms) on the Deck; **opening within a second** (TOWN-23). The plan's placeholder of 400 draw calls is
  raised: the fully built greybox towns already draw 850 to 1,450, about half of them for the shadow cascades, and Godot draws each
  surface once for depth and once for colour. The art of step 4 keeps a building to a few surfaces; the Deck preset (step 4, task 8) is the
  place for fewer cascades.
- **Measured** on the development laptop (an RTX 500 Ada laptop GPU, not the reference PC; a debug build under Movie Maker, the 3D at
  2560 × 1440): Haven 33 k triangles, 853 draw calls (449 for shadows), 4–8 ms on the GPU, 8–11 ms on the CPU, opened in 10 ms
  loaded ahead and 22 ms on a switch; Inferno 39 k triangles, 942 draw calls (524), 5–12 ms on the GPU, 9–13 ms on the CPU, 25–85 ms
  to open on a switch. Over all eight: 33 k (Haven) to 385 k (Academy) triangles, 853 to 1,437 (Stronghold) draw calls, 464–511 MB of video
  memory for the whole game (the map alone about 370 MB), never more than 90 ms to open. The laptop's times wander by a factor of two
  between runs; the numbers that hold the line are the reference PC's and the Deck's, measured with the same smoke and F3.
- **A layout's resources let go**: the overlay showed video memory rising by the sky painting (about 37 MB) with each town type opened and
  never coming back, to 736 MB after the eight. The C# wrappers of what `TownScene3D` loaded or made (the layout's packed scene, the sky's
  painting, material, sky and environment, the loader's abandoned results, a plot's model scene) kept their resources alive until a garbage
  collection, which video memory does not prompt. They are disposed as soon as the scene holds what they wrap, so one layout's resources
  stay, as TOWN-23 wants: the second round of the eight stays at about 510 MB.
- Smokes `game-town-open` and `game-town-build` show the 3D scene (Haven's, since ADR-297); their descriptions say so.

### ADR-309: The adventure HUD redesign: one arrangement, mirrored; parts along the edges and a bottom row of equal panels; icon-only buttons in a 2 × 5 grid (ADR-156, ADR-186, ADR-191, ADR-204, ADR-210, owner's mockups, 2026-11-24)
**Status**: accepted (2026-11-24); building by the [adventure HUD plan](../../docs/papers/adventure-hud-plan.md#plan); superseded in part
by ADR-653 (army slot proportions), ADR-633 (the minimap's terrain, symbols and frame), ADR-581 (route markers), ADR-315 (the narrow screen's bottom row) and ADR-316 (the minimap's size, the grid's buttons); its open points 9.1 and 9.2 settled by ADR-317. Supersedes in part ADR-156, ADR-186, ADR-191, ADR-204 and ADR-210, as said below. No rule, save or map format change; the settings file's layout shrinks
(the plan's step 2). The guide to every part is the [paper's guide](../../docs/papers/adventure-hud-plan.md#guide); the owner's decisions,
row by row, are in the Claude doc it cites. Built so far: the town list's build mark and the "fully built" rule
(`BuildingTree.IsFullyBuilt`), the mark over a route's end (`AdventureCursors.RouteEndOf`, `RouteEnd`), the replay bar's icons, and the
level icons on Switch level (icon sheets 30–32); the layout as a mirrored flag (`LayoutSettings.Mirrored`, `HudArrangement`; today's
side panel stands on the mirrored side until the plan's step 3) and the UI scale setting (`InterfaceSettings.UiScalePercent`); the
hero card's model (`HeroCard`, its bars as `Gauge`s) and the descriptions by ownership for the status bar and the hover card
(`MapDescriptions`), the route's day tags and shades (`RouteDays`) and End turn's question (`EndTurnCheck`); the hotkey table
(`AdventureHotkeys`), which the input controller and the action buttons read; the top bar
with the resources (`ResourceTopBar`), and the status bar's subject and detail (`StatusBar.ShowSubject`, the map's from
`MapDescriptions`); the turn banner (`TurnBanner`, `TurnBannerPanel`) and the timer's pill and ribbon (`TurnClockText`,
`TurnTimerPanel`); the minimap's pictograms (`Minimap.Pictograms`), camera frame, level caption (`MapLevels`) and zoom buttons; the hero
list with portraits, bars and its hover card (`HeroHoverCard`) at the edge away from the minimap; the town list's four slots; the
bottom row: the hero card (`SelectedHeroCard`) and army strip (`ArmyStrip`), the 2×5 action grid (`AdventureActionGrid`, Move on
Space, Marketplace on M), End turn's hourglass with the week's dots and its question (Z); the route's day colours and tags, the
selection ring in the owner's colour; the map's hover card (`MapHoverCard`, `MapDescription.HasCard`), the question card with its
picture (`QuestionPictures`) and its list for more than four answers, notices with Continue, the map dimmed behind questions and the
the pause card in the middle, and the LAN chat by the town list (amends ADR-194's bottom left); the replay bar's day slider with its
week marks; on a narrow screen the army strip cut with a fade (`CutPart`) and shown whole on hover; the UI scale on the Layout tab,
applied at start and when changed.

- **Why**: the side panel (ADR-191) and the Layout tab's corners (ADR-156) grew part by part; the owner's six mockups set one HUD that
  leaves the map's middle free. The owner decided each of their 71 differences; the paper states the result once.
- **The arrangement**: resources top left; the turn banner top centre (single player: a few seconds at the turn's start; hot-seat and
  LAN: the whole turn, the timer pill under it); the minimap top right with the level caption and zoom buttons under it; the hero list
  down the left edge, growing; the town list down the right edge, four slots that scroll; along the bottom the selected hero's card, the
  army strip (7 slots), the action grid and End turn, panels of one height; the status bar under them. The default and its mirror (left
  and right columns swapped) are the only layouts.
- **Supersedes in part**:
  - ADR-156: the Layout tab's choices (minimap corner, lists beside the minimap or along the bottom, the action panel's side) become one
    choice, mirrored or not; older saved layouts load as the default or its mirror.
  - ADR-186: the resources leave the status bar for a bar of their own at the top left, which stays over the full-screen panels; the
    status bar keeps the hints, the messages, what the pointer is over and the calendar.
  - ADR-191: the side panel goes; its parts move to the edges and the bottom row. The theme (dark slate in worn bronze) stays.
  - ADR-204: End turn leaves the side panel for an hourglass tile at the bottom right with the week's seven day dots, today's in the
    player's colour, on Z, asking first when a hero can still move. Icon-only buttons, with names and reasons on the status bar, stay.
  - ADR-210: the 3 × 3 grid becomes 2 × 5 buttons wider than tall: Move (new, Space), Spellbook, Kingdom, Quests, Puzzle map / Dig,
    Marketplace (new key M), Switch level, Hero screen, Menu. Tab stays the next hero, with no button.
- **Player colour**: selections, the turn banner, the day dots and the hero's ring take the colour of the player whose HUD it is; the
  painted pieces that take it are painted pale and tinted at run time ([ui-element-prompts.md](../../docs/content/prompts/ui-element-prompts.md)).
- **Fully built** (the town list's mark): every building of the town's faction at its last level, and every dwelling line built out or
  closed for good by the 7-of-9 rule (ADR-030), so 7 of 9 dwellings count as all; the Grail building and a second Capitol do not count.
- **The route's end** shows what the hero does there, as the cursor decides it (ADR-204), with picking up (a pile, a chest, an artifact)
  told apart from other visits; a plain move shows nothing. The route's day colours are placeholders until the art pass.
- **UI scale**: a game setting of 100, 150 or 200 %, applied as the map editor's is, lowered on a window too small to keep 960 by 540 of the
  UI's own pixels (not below 100 %).
- **Open**: [HUD-1](../open-questions.md#hud-1) (which events stop play with a notice card) and [HUD-2](../open-questions.md#hud-2)
  (long answer lists).

### ADR-310: The adventure HUD's frames drawn by a shader: a bevelled dark panel with a lit, worn grey rim; slots sunk in; the panel opacity a setting (ADR-191, ADR-294, ADR-309, owner, 2026-11-24)

**Status**: implemented (2026-11-24); supersedes in part ADR-294 (the adventure HUD's painted frames) and ADR-309 (the HUD's frames);
superseded in part by ADR-311 (the frames everywhere, not the HUD's only).

- **Decision**: the adventure map's HUD frames are drawn in code by one shader (`shaders/ui_bevel.gdshader`, `BevelFrame` behind the part,
  `UiFrames.Bevel`) in place of the painted column, overlay, minimap, bar and tooltip frames and the flat slot and button boxes. The look
  and its parts are stated once in [presentation.md](../../docs/design/presentation.md) (Adventure HUD frames, Panel opacity).
- **Why**: the owner's reference screens frame the HUD in thin, unevenly lit grey rims on near-black faces, which no stretched or tiled
  texture reproduces: the rim's light changes along each edge. The owner tried the shader on a sample screen (`--ui-sample`: a gradient
  face, uniform black, black at 40 %) and chose the gradient face with the bevel lowered and corners of 6 px.
- **Kept**: each part keeps the content margins of the painted frame it replaced, so the layout (ADR-309) does not move; the town and
  hero screens, windows and tooltips elsewhere keep the painted frames (ADR-294). Two changes to the parts themselves, at the owner's
  word: the action buttons are square (they were wider than tall), and End turn's hourglass has no frame of its own inside the tile's,
  with the week's dots on a ring round it instead of a row under it (the tile square, the days gone by in the player's colour, today's glowing, the days to come grey). Then: the hero card's portrait as tall as the card (the same margin
  to the frame all round) and "LV 3 | Orrin", the primary stats, and morale, luck and mana (no mana bar) on three rows (the card 360 px wide); the stacks' counts in large type; the army strip's slots as
  tall as the row and two thirds as wide, the creature cut to 2:3; the hero list down on the bottom row, growing upwards.
- **Panel opacity**: an interface setting of 40, 60, 80 or 100 % (`InterfaceSettings.PanelOpacityPercent`), on the Layout tab, applied at
  once; the faces' opacity only, a button's never under 55 %.
- **Cost**: one draw call per frame (each has its own material for its size), a few dozen on the map, far inside ADR-308's budget.

### ADR-311: Every frame of the game drawn by the shader: windows, dialogs, tooltips, cards, buttons; the rest of the theme in its grey (ADR-191, ADR-294, ADR-310, owner, 2026-11-24)

**Status**: implemented (2026-11-24); supersedes in part ADR-191 (bronze on slate), ADR-294 (the painted window, title plate, tooltip
and divider) and ADR-310 (the shader for the HUD only).

- **Decision**: the adventure map's look (ADR-310) is the whole game's: the screens and their windows, questions and notices, dialogs,
  tooltips, the menu's panels, cards, tiles, lists, text fields and every button are framed by the shader, and the controls it does not
  frame (tabs, drop-down menus, scroll bars, sliders, marks, dividers) are drawn flat in its near-black and grey. The rules are stated
  once in [presentation.md](../../docs/design/presentation.md) (Frames, Theme).
- **Why**: the owner saw the end-turn question in the painted bronze frame beside the new HUD and asked for one look across windows,
  tooltips, questions and the other elements.
- **How**: the game theme's boxes are empty boxes marked with a frame kind (`UiFrames.Themed`); `ThemedBevels` gives every control drawn
  with one its frame behind it as it enters the tree or its box changes, as an internal child, so the screens' children are untouched. A
  frame's tint and opacity ride on the box: a faction's accent, a building's state, a spell's school; windows opaque, the HUD's panels
  the panel opacity setting.
- **Kept**: the map editor's compact theme and high contrast keep their flat boxes (ADR-250, ADR-277); the painted pieces stay as high
  contrast's window and as the content margins the frames keep. The battle HUD's own panels wait for its restyle (ADR-314).
- **Cost**: one draw call per framed control; the town screen's windows and the menu stay far inside ADR-308's budget.

### ADR-312: The UI icons and the cursors in aluminium; ui-element-prompts.md down to the backgrounds (ADR-116, ADR-204, ADR-311, owner, 2026-11-24)

**Status**: accepted (2026-11-24); supersedes in part ADR-116 and ADR-204 (the icons painted in colour, the cursors in grey iron); superseded in part by ADR-421 (two looks, chosen per icon).

- **Decision**: every UI icon but the heraldry, and every cursor, is **aluminium**: pale satin metal with a fine grainy bead-blasted
  texture, faint brushed lines and worn edges, light silvery grey faces and near-white bevels, soft low-contrast reflections, never dark
  and never mirror-bright, in a thick near-black outline with a thin white edge inside it; no gold, bronze or other colour but the dark
  red of the blocked sign. Three tiers: small aluminium objects in three-quarter view (resources, war machines, difficulty), bold
  aluminium glyphs seen from the front (stats, skills, magic schools, hero condition, the map's and the battle's actions, the HUD's
  marks), and the simplest glyphs, which the theme tints (buttons, the replay bar). Subjects are told apart by shape alone; spells and
  portals by a soft white glow. The crests keep their faction colours and the charges stay white masks. The prompts are in
  [icon-prompts.md](../../docs/content/prompts/icon-prompts.md) and [cursor-prompts.md](../../docs/content/prompts/cursor-prompts.md).
- **Why**: the owner asked for the icons, cursors and other elements in the style of their HUD mockup; of the test sheets (polished
  silver, grainy dark iron, lighter iron, aluminium) they chose the aluminium one, which keeps the old iron cursors' grain and detail.
- **Also**: [ui-element-prompts.md](../../docs/content/prompts/ui-element-prompts.md) keeps only the screen backgrounds: the frames,
  buttons, slots, bars and HUD pieces it described are drawn by the shader (ADR-310, ADR-311) and need no art.
- **Open**: resources and magic schools lose the colour that told them apart; if they read badly at 24 px, a faint wash of their own
  colour is the fallback.

### ADR-313: The town list in its own panel, the hero list's twin; the side column down to the minimap (ADR-309, owner, 2026-11-25)

**Status**: implemented (2026-11-25); supersedes in part ADR-309 (the town list in the side column, four slots and arrows) and ADR-194
(the chat's place under the town list).

- **Decision**: the town list leaves the side column for a panel of its own on the minimap's side, made like the hero list's at the
  other edge: down on the bottom row and growing up to the minimap's panel, one entry per town, no heading, no text, the wheel scrolling
  what does not fit. The side column's panel ends under the minimap. The LAN chat goes between the two panels when there is room, else
  beside the minimap's panel. The rules are in [presentation.md](../../docs/design/presentation.md) (UI, Town list, LAN chat).
- **Why**: the owner saw the column mostly empty under a single town and asked for a separate panel like the hero list, without titles
  or labels.
- **How**: `TownListPanel` lists every town; `AdventureHud.ListFrame` frames both lists; `AdventureHudLayout.SetTownList` places it. A
  list's panel hides while the list is empty.

### ADR-315: On a narrow screen the action buttons move up above the bottom row; the army strip takes their place (ADR-309, owner, 2026-11-25)

**Status**: implemented (2026-11-25); supersedes in part ADR-309 (on a narrow screen the army strip only cut, with a fade).

- **Decision**: where the bottom row does not fit and cutting the army strip would leave it under half its width, the action buttons
  move up, just above the place they leave (or beside the minimap's panel, towards the middle, where they would cover it), and the army
  strip takes that place. A list whose foot would stand under them stops above them. A smaller overflow still cuts the strip with a
  fade, shown whole on hover. The rule is in [presentation.md](../../docs/design/presentation.md) (Hero card and army strip).
- **Why**: under about 1,000 px of the UI's own width (1920×1080 at 200 %, 1280 wide above 100 %) the cut left the strip no room to be
  hovered; the owner chose to give it the actions' place and show the actions above it.
- **How**: `AdventureHudLayout.PlaceBottomRow` (`LeastStripShare`, `ActionsLifted`); the lists' foot from `Above`. Checked by the
  `hud-*` smokes at 1280×720, 1280×800 and 1920×1080.

### ADR-316: The minimap fills its slot and its panel takes at most a third of the screen's height; Switch level and Hero screen leave the action grid (2 × 4) (ADR-309, owner, 2026-11-25)

**Status**: implemented (2026-11-25); supersedes in part ADR-309 (the 2 × 5 grid with Switch level and Hero screen; the minimap's fixed
320 px).

- **Decision**: the minimap fills its sunk slot up to the slot's rim, with no dark band and second border inside it. Its longer side is
  320 px at most, less on a low screen so that the minimap's panel takes at most a third of the screen's height, never under 140 px; the
  panel narrows with it. The action grid drops Switch level and Hero screen and becomes two rows of four: Move, spell book, kingdom,
  quests; puzzle map, dig, marketplace, menu. H and L stay as keys; the hero card opens the hero screen, the minimap's caption switches
  level. The rules are in [presentation.md](../../docs/design/presentation.md) (Minimap, Action buttons).
- **Why**: the owner saw two borders round the minimap and a panel too large on small screens, and wanted the two buttons gone, each
  having another way in.
- **How**: `AdventureHud.BuildMinimap` (the slot's padding the rim's 3 px; the cell size refitted when the layer resizes);
  `MinimapWidget.CellPixels` resizes the widget; `AdventureActionGrid` (`Columns` 4).

### ADR-317: Notice cards for what the player must not miss, the rest on the status line; more than four answers as a scrolling list (HUD-1, HUD-2, owner, 2026-11-25)

**Status**: implemented (2026-11-25); settles HUD-1 (decision 9.2) and HUD-2 (decision 9.1) of ADR-309. Superseded in part by ADR-687 for notices and answer confirmation.

- **Decision**: a notice card (Continue) stops play for a map event's message, the new week's announcement, a player defeated, a quest
  done or failed (another player completed it first), and an artifact picked up from the map; the objects' own messages stay cards
  (ADR-068). Everything else is the status bar's line: resources picked up, a site's ordinary reward, a mine or dwelling flagged, a town
  or hero lost. A card for a human whose turn it is not waits for that player's next turn; several cards show one after another. A
  question card shows up to four answers as buttons and more as a scrolling list of rows (picture and name), the card's height capped.
  The rules are in [presentation.md](../../docs/design/presentation.md) (Pop-ups).
- **Why**: the owner's answers to HUD-1 (the proposal without a town or hero lost, with artifacts) and HUD-2 (the proposal).
- **How**: `QuestLost` (Core, published with the dropped log entries); `NoticePanel` (a queue per player, the new cards);
  `AdventureHud.ReportGameFlow` (a lost town or hero on the status line). The long answer list was built with the question card
  (ADR-309's step 4). Not yet: the status line's own words for a pickup, a reward or a flag (after a move it shows the move's outcome).

### ADR-314: The battle HUD restyle: side plates, a bottom row of the stack panel, the timeline and a 4 × 2 action grid; spells and warcries in a battle spell book; an attack estimate with kills and the return blow (ADR-110, ADR-156, ADR-195, ADR-309, owner, 2026-11-26)

**Status**: implemented (2026-11-26), superseded in part by ADR-657 (timeline proportions) and ADR-684 (reports and controls). See the [battle HUD plan](../../docs/papers/battle-hud-plan.md#plan). The rules are in
[presentation.md](../../docs/design/presentation.md#battle-screen). Supersedes in part
ADR-156 (the initiative bar's default place: the bottom row), ADR-110 (battle spells as one button each: a spell book window) and
ADR-195 (the chat over a battle: bottom left above the stack panel). No rule, save or map format change; the settings file gains the
combat settings.

- **Decision**: the battle's HUD in the adventure HUD's look (ADR-309's decision 11.5), the bevel frames of ADR-310 and ADR-311. The
  attacker's and defender's plates top left and right (portrait in the side's colour, name, mana), the round plate top centre; a bottom
  row of equal panels: the stack panel, the timeline (the Layout tab's "top" keeps it under the round plate) and a 4 × 2 action grid:
  Wait, Defend, Quick combat, Combat settings / Retreat, Surrender, Spell book, Menu. The spell book (C) opens a window with the battle
  spells by school and the known warcries as a category of their own; warcries have no buttons. Combat settings opens a window with the
  battle's view settings: animation speed, the grid, the active stack's reach. A click on a side's portrait shows one's own hero in
  full and the opponent's as the viewer's Scouting shows it (ADR-125). Hovering an enemy puts the attack estimate on the status bar:
  the damage range, the fewest and most kills, and whether the target strikes back. During deployment the grid shows Quick combat,
  Combat settings and Menu beside a wide Start battle. The guide to every part is the
  [paper's guide](../../docs/papers/battle-hud-plan.md#guide); the owner's decisions, row by row, are in the Claude doc it cites.
- **Why**: the owner's decisions on the round-1 mockups: the recommendations, with the opponent's hero by Scouting (2.2), warcries in
  the spell book (2.6), a settings button and Menu in the grid (5.1, 5.5), the kills as a range and the return blow named (7.2, 7.3),
  and settings and Menu during deployment (8.3).
- **How**: the plan's steps 2–5: `AttackEstimate` on the damage formula and the engine's return-blow rule, a battle hotkey table, the
  spell book's rows, the combat settings, `BattleHudLayout` and its parts; one new icon sheet for the stack panel's numbers.

### ADR-318: Academy creatures redone to the owner's second review (owner, ADR-289, 2026-11-26)
**Status**: accepted. Asset prompts only; no rule or format change. Supersedes ADR-289's "solid women in white fur and royal blue", "the titan the same giant in polished steel" and the golem's "solemn face", the animated armour's surcoat and the naga queen's sash.

- **Owner**, on Academy sheets A1 … A5: the snow maiden and enchantress should not be human but snow spirits, like the equivalent
  creature in HoMM6; the titan without a beard, in armour in the style of HoMM3's; the iron golem without a human face; the animated
  armour without clothing or glowing eyes, small gaps between its plates showing it is hollow; the nagas' blades narrow and much
  longer, no clothing; the shieldguard's face visible under a Scandinavian helmet, a one-handed axe.
- **Subjects**: the snow maiden a snow spirit in a slender woman's shape: frost-white packed-snow skin, glowing pupilless eyes, white
  hair breaking into snowflakes, icicle fingertips, a gown of hoarfrost grown from her body, no cloth; solid snow and ice with no mist
  or cloud tail, white where the djinn is blue. The enchantress the same spirit with an ice-crystal crown, clear cracked ice on her
  shoulders and arms, icicle hair, a mantle of ice shards, an ice glaive and a blizzard from her hand. The titan the colossus' living
  giant, clean-shaven with short grey hair, in classical armour: a polished steel muscle cuirass with gold trim, rounded layered
  pauldrons, bracers and a gold-buckled belt; the gold crown, lightning spear and storm clouds kept; not a steel statue. The iron
  golem's head blank riveted plates with only a dark slit. The animated armour bare plate with no surcoat, black emptiness behind the
  visor and thin dark gaps at the joints showing nothing inside. The naga and naga queen with very long, narrow, slightly curved
  swords longer than their arms, in scale armour with no cloth (the queen's sash gone). The shieldguard (`dwarf-defender`) in an
  open-faced Norse helm with a nasal bar and gold-trimmed brow guards, no visor or horns, the square star shield in one hand and a
  one-handed bearded axe in the other.
- **Regenerate**: Academy sheets A1 (the gremlins and dwarf unchanged), A2 (the gargoyles unchanged), A3 (the sorcerer and mage
  unchanged) and A4 (the djinns unchanged), and the titan's cells of A5.

### ADR-319: Sylvan sheet S4 to the owner's second review: an antlered moon doe, a bare unicorn, faint treant faces (owner, ADR-293, 2026-11-26)
**Status**: accepted. Asset prompts only; no rule or format change. Supersedes ADR-293's moon doe "no antlers", the unicorn's bridle of
gold leaves and the ancient treant's bark beard and autumn crown.

- **Owner**, on Sylvan sheet S4: fitting horns on the moon doe; no riding gear on the unicorn; both treants' faces much less
  pronounced; the ancient treant's leaves small green maple.
- **Subjects**: the moon doe with slender antlers of glowing silver curving like a crescent moon; the unicorn bare, with no bridle,
  halter, collar, saddle or tack; the treant and ancient treant only a faint hint of a face (two knot hollows and a crack, no nose,
  brow or beard); the ancient treant's crown small green maple leaves, no autumn colours.
- **Regenerate**: Sylvan sheet S4.

### ADR-321: Dungeon sheet D2 to the owner's review: medusa archers, a bare-headed minotaur guard (owner, ADR-289, 2026-11-26)
**Status**: accepted. Asset prompts only; no rule or format change. Supersedes ADR-289's Dungeon sheet D2 medusas' dagger, the
putrid medusa's veil and the minotaur guard's helm and glowing axe.

- **Owner**, on Dungeon sheet D2: the putrid medusa without a hood; both medusas archers, as in the classic games; the minotaur guard
  without a helmet and without the violet glow on the axe, closer to the classic look.
- **Subjects**: the medusa drawing a short recurved bow of black horn, a quiver at her hip, no blade; the putrid medusa a longer bow of
  bone and silver, the snake hair bare (no hood, veil or cloth); the minotaur guard bare-headed, horns capped with bronze, a bronze
  breastplate and studded leather war harness, a heavier axe of plain dark steel with no glow.
- **Rules**: none changed. Both medusas already shoot (8 and 10 shots) at full strength in melee (no `MeleePenalty`), the putrid
  medusa shooting back (`RangedRetaliation`).
- **Regenerate**: Dungeon sheet D2.

### ADR-322: Dungeon sheet D3 to the owner's review: young shadow witches with shadow bolts, no orb (owner, ADR-289, 2026-11-26)
**Status**: accepted. Asset prompts only; no rule or format change. Supersedes ADR-289's Dungeon sheet D3 shadow mistress's orb and
robes and the shadow matriarch's old age and spider-leg headdress.

- **Owner**, on Dungeon sheet D3: the shadow mistress and shadow matriarch a bit closer to the classic dark-elf witches; the matriarch
  not old.
- **Subjects**: the shadow mistress a young, slender witch in a close-fitting black lacquered bodice with a high pointed collar, violet
  sashes and silver bracers, a bolt of violet shadow coiling between the fingers of a raised hand, no orb or staff; the shadow
  matriarch the same young face (no wrinkles) under a tall crown of black and silver spikes, spiked pauldrons, a long layered gown of
  black and deep violet, shadow streaming from both hands. The raiders are unchanged.
- **Regenerate**: Dungeon sheet D3 (its raider cells may be kept from the last take).

### ADR-323: Dungeon sheet D4 to the owner's review: a maroon scorpicore without armour or glow, eye-and-mouth spheres with eyestalks (owner, ADR-289, 2026-11-26)
**Status**: accepted; partly superseded by ADR-373 (the spectator and beholder). Asset prompts only; no rule or format change. Supersedes ADR-289's Dungeon sheet D4 scorpicore carapace and
glowing stinger and the spectator's and beholder's jellyfish tendrils.

- **Owner**, on Dungeon sheet D4: the scorpicore without the violet glow and without the carapace on its lion body, its fur more
  maroon as in the classic games; the spectator and beholder closer to the classic look.
- **Subjects**: the manticore's fur red-brown; the scorpicore deep maroon fur over the whole lion body and mane, no armour on it, a
  larger wine-red scorpion tail with a huge barbed stinger, no glow; the spectator a floating ball of mottled brown and dull purple
  hide with one great yellow eye, a wide toothy mouth beneath it and a few short eyestalks on top, no tendrils below; the beholder
  larger and darker with a crown of many long eyestalks and a wider fanged mouth.
- **Regenerate**: Dungeon sheet D4.

### ADR-324: Dungeon sheet D1 to the owner's review: hunched eyeless troglodytes, masked scouts and stalkers with long blades (owner, ADR-289, 2026-11-26)
**Status**: accepted. Asset prompts only; no rule or format change. Supersedes ADR-289's Dungeon sheet D1 subjects.

- **Owner**, on Dungeon sheet D1: the troglodytes too humanoid, much closer to the classic games' look; the scout and stalker with
  much longer blades, no violet glow, both faces covered.
- **Subjects**: the troglodyte a small hunched reptile-like beast shown whole, eyeless, a long snout with a huge jaw of needle teeth,
  spines down the back, long clawed arms, blue-grey hide, a stone-tipped spear; the deep troglodyte the same beast with red-brown
  hide, a taller crest, bone spikes on the forearms and a barbed spear. The scout's face wrapped below the eyes, two long curved
  blades of plain steel; the stalker in a close black mask, longer sword-blades of dark steel, no glow, black shadow.
- **Regenerate**: Dungeon sheet D1.

### ADR-325: Haven sheet H1 to the owner's review: medieval foot soldiers with true-length swords, a long spear, a halberdier guardian (owner, ADR-289, 2026-11-26)
**Status**: accepted. Asset prompts only; no rule or format change. Supersedes ADR-289's Haven sheet H1 subjects (the crusader's
second sword and tabard, the guardian's tower shield and lowered pike).

- **Owner**, on Haven sheet H1: both footmen closer to a medieval foot soldier with swords of realistic length; the crusader still
  one sword, more expensive armour and a shield that is not round; the pikeman's spear of realistic length; the guardian without a
  shield, a halberd instead of the spear.
- **Subjects**: the footman a man-at-arms in a kettle helmet, mail over a gambeson, a one-handed arming sword about as long as his
  arm, a round wooden shield; the pikeman's spear at least twice his height, running out of the cell; the crusader the same sword,
  a polished bascinet, breastplate and pauldrons over fine mail, an off-white surcoat with a gold sun and a kite shield; the
  guardian in full plate with brass edges, no shield, a halberd held in both hands.
- **Rules**: none changed; the crusader's `DoubleStrike` stays (two blows with one sword).
- **Regenerate**: Haven sheet H1.

### ADR-326: Haven sheet H2 to the owner's review: a longbow archer, a bigger crossbow, a two-handed mace and war hammer (owner, ADR-289, 2026-11-26)
**Status**: accepted. Asset prompts only; no rule or format change. Supersedes ADR-289's Haven sheet H2 weapons (the zealot's flail
and torch, the archer's crossbow, the inquisitor's branding iron).

- **Owner**, on Haven sheet H2: the archer with an English longbow; the marksman's crossbow bigger; the zealot with a two-handed
  mace; the inquisitor with a two-handed hammer.
- **Subjects**: the zealot a heavy two-handed flanged iron mace, no flail or torch; the archer a yew longbow as tall as he is, drawn,
  a quiver of arrows; the inquisitor a great two-handed war hammer with a sun-stamped iron head; the marksman now a crossbowman with a
  big crossbow, its steel bow far wider than his shoulders, a brass winch.
- **Regenerate**: Haven sheet H2.

### ADR-327: Haven sheet H4 to the owner's review: closed helms, true-length lances, zweihander paladins (owner, ADR-289, 2026-11-27)
**Status**: accepted. Asset prompts only; no rule or format change. Supersedes ADR-289's Haven sheet H4 subjects (the open faces,
the short lances, the sacred warrior's burning crest and glowing blade).

- **Owner**, on Haven sheet H4: every face covered by a full helmet; both lances too short; the paladin and sacred warrior closer to
  the early classic paladin, a fully armoured warrior with a zweihander, no fire on the helmet.
- **Subjects**: all four in closed helmets, visor down, no face or hair showing; the lancer's and champion's lances about three
  times the rider's height, running out of the cell; the paladin in polished full plate and a closed great helm, a zweihander as
  tall as he is held in both hands; the sacred warrior the same with gilded edges, a white plume and a gilded guard, no fire or glow.
- **Regenerate**: Haven sheet H4.

### ADR-328: Haven sheet H3 to the owner's review: hooded monks, the priest's cross-headed staff (owner, ADR-289, 2026-11-27)
**Status**: accepted. Asset prompts only; no rule or format change. Supersedes ADR-289's Haven sheet H3 monk (bare head, censer)
and the priest's flame-cage staff.

- **Owner**, on Haven sheet H3: the monk and priest closer to the classic look; the staff only on the upgrade, its head closer to a
  cross. The griffins are unchanged.
- **Subjects**: the monk in a brown wool habit with the hood up, a rope belt and a wooden cross, a spark of holy light in a raised
  hand, no staff or censer; the priest the same with the hood up, off-white and gold vestments and a tall staff headed by a brass
  cross with flared arms and a thin sun ring, no cage or flame.
- **Regenerate**: Haven sheet H3 (its griffin cells may be kept from the last take).

### ADR-329: Haven sheet H5 to the owner's review: a masked celestial maiden, a seraph with one pair of great feathered wings (owner, ADR-289, 2026-11-27)
**Status**: accepted. Asset prompts only; no rule or format change. Supersedes ADR-289's Haven sheet H5 subjects (the robed spirit
of light, the six-winged seraph with a ring of flames and a spear).

- **Owner**, on Haven sheet H5: the radiant spirit visually like the later classic game's celestial; the seraph like the earlier
  3D game's angel, one pair of wings, the wings bigger and more realistic.
- **Subjects**: the radiant spirit a slender winged maiden in white and gold armour, a smooth featureless gold mask, a crown of sun
  rays, wings fading into light at the tips, a sword of light; the seraph a tall angel warrior with a bare stern face, steel and gold
  plate over a white tabard, a long sword, one pair of huge real feathered wings rooted at the shoulder blades, each longer than the
  body, no glow or flames.
- **Regenerate**: Haven sheet H5.

### ADR-330: Inferno sheet I1 to the owner's review: pot-bellied imps, a trident for the familiar, unarmed horned demons (owner, ADR-289, 2026-11-27)
**Status**: accepted. Asset prompts only; no rule or format change. Supersedes ADR-289's Inferno sheet I1 subjects (the imp's coal,
the horned demon's cleaver, the overseer's chain whip).

- **Owner**, on Inferno sheet I1: the imps closer to the classic games' imp, the familiar with a trident; the horned demons closer
  to the classic look, no flail, no weapons.
- **Subjects**: the imp a small pot-bellied red devil, big pointed ears, stubby horns, small bat wings, a barbed tail, empty-handed;
  the familiar the same with a small bronze trident trailing blue mana; the horned demon a hunched red-brown brute, forward-curving
  horns, great clawed hands, hooves, no weapon; the horned overseer deeper crimson, larger bronze-ringed horns, spiked shoulder plates
  and bronze-capped claws, still unarmed.
- **Regenerate**: Inferno sheet I1.

### ADR-331: Inferno sheet I2 to the owner's review: rust-red maned hounds, flayer tormentors with arm blades (owner, ADR-289, 2026-11-27)
**Status**: accepted; partly superseded by ADR-381 (the hounds) and ADR-384 (the tormentor and lacerator). Asset prompts only; no rule or format change. Supersedes ADR-289's Inferno sheet I2 subjects (the lava-rock
hounds, the thin grey tormentor with a mask of nails).

- **Owner**, on Inferno sheet I2: the hell hound and cerberus closer to the classic look; the tormentor and lacerator closer to the
  later classic game's flayers.
- **Subjects**: the hell hound a big hound with short rust-red and dark brown fur, a black spiky mane along neck and spine, real
  flames from the jaws; the cerberus the same with three fire-breathing heads and spiked collars; the tormentor a hunched demon of
  raw sinew bound in straps and hooks, a riveted cage mask, serrated blades of bone and iron growing from the forearms; the lacerator
  bigger and more flayed, longer scythe-like blades, bronze spine spikes, chains hooked into the back.
- **Regenerate**: Inferno sheet I2.

### ADR-332: Inferno sheet I3 to the owner's review: female succubi, the chargers as fiery horses (owner, ADR-289, 2026-11-27)
**Status**: accepted. Asset prompts only; no rule or format change. Supersedes ADR-289's Inferno sheet I3 subjects.

- **Owner**, on Inferno sheet I3: the succubus and succubus mistress female, closer to the later classic game's succubus; the hell
  charger and nightmare closer to the classic games' hell horses.
- **Subjects**: the succubus a lithe female demon, ash-violet skin, long black hair, swept-back horns, bat wings, fitted black leather
  and bronze armour, fire in a raised hand; the mistress the same with gold-ringed horns, crimson wings, gold-edged armour and fire in
  both hands; the hell charger a coal-black warhorse shown whole, a flaming mane and tail, burning hooves, short horns, bronze
  barding; the nightmare bigger, long swept-back horns, spiked barding, a blue-white fiery mane, smoke from the nostrils.
- **Regenerate**: Inferno sheet I3.

### ADR-333: Inferno sheet I4 to the owner's review: a fleshed pit fiend with a glaive, a ravager of flesh and riveted iron (owner, ADR-289, 2026-11-27)
**Status**: accepted. Asset prompts only; no rule or format change. Supersedes ADR-289's Inferno sheet I4 pit fiend (skull face)
and ravager (burning horn, fire roaring from the maw).

- **Owner**, on Inferno sheet I4: the pit fiend closer to the earlier 3D game's pit fiend; the ravager closer to the later classic
  game's ravager. The juggernaut and the pit lord are not named in the review.
- **Subjects**: the pit fiend a towering demon brute with a living heavy-jawed face (no skull), great forward-curving horns, crimson
  and black lava-cracked hide, spiked bronze pauldrons, a huge two-handed bronze glaive; the ravager a siege beast of raw muscle and
  riveted iron plates, a battering-ram head under an iron brow plate, tusks and forward horns, spikes, hooks and chains, embers in
  its maw.
- **Regenerate**: Inferno sheet I4, on a transparent background (the last take came back on grey).

### ADR-334: Inferno sheet I6 to the owner's review: breeders as half-woman brood-queens on a swollen insect abdomen (owner, ADR-289, 2026-11-27)
**Status**: accepted. Asset prompts only; no rule or format change. Supersedes ADR-289's Inferno sheet I6 subjects (the bloated
brute brood-mother).

- **Owner**, on Inferno sheet I6: the breeder and fel breeder closer to the later classic game's breeder.
- **Subjects**: the breeder shown whole, a gaunt horned female upper body with long clawed arms rising from an enormous ribbed
  abdomen like a termite queen's on jointed chitin legs, imps clinging to it; the fel breeder taller horns, crimson ember-cracked
  skin, a larger translucent abdomen with glowing egg clutches, bronze rings through the chitin, imps hatching.
- **Regenerate**: Inferno sheet I6.

### ADR-335: Inferno sheet I5 to the owner's review: red winged devils with tridents, spike-crested red gogs (owner, ADR-289, 2026-11-27)
**Status**: accepted. Asset prompts only; no rule or format change. Supersedes ADR-289's Inferno sheet I5 subjects (the gaunt grey
devils with sickles, the squat grey gogs).

- **Owner**, on Inferno sheet I5: the gog and magog closer to the classic look; the devil and arch devil between the classic and the
  earlier 3D game's devils.
- **Subjects**: the devil a tall muscular red lord of demons, a pointed beard, swept-back black horns, great bat wings, a tail, bronze
  pauldrons, a long black trident; the arch devil darker crimson, gold-ringed horns, ember-edged wings, black and gold half-armour, an
  iron crown, the trident's prongs in fire; the gog a wiry hunched red-orange demon with big ears and a crest of spikes, a fireball;
  the magog deeper red, a taller crest, bronze bracers and collar, a fireball in both hands.
- **Regenerate**: Inferno sheet I5.

### ADR-336: The Plague Bearer becomes the Zombie; Necropolis sheet N1 to the owner's review: faded grey skeletons, an axe and no shield, then sword and shield (owner, ADR-289, 2026-11-27)
**Status**: accepted. Renames a creature (id, name, portrait file); no rule or stat change. Supersedes ADR-289's Necropolis sheet N1
subjects (the bloated censer-bearing corpse, the skeleton's sword and round shield, the warrior's axe).

- **Owner**, on Necropolis sheet N1: the plague bearer a regular zombie as in the series, in the prompt and in the creature data; the
  skeletons' bone a faded grey; the skeleton an axe and no shield, the skeleton warrior a sword and a shield.
- **Rules**: `necropolis.plague-bearer` (Plague Bearer) is now `necropolis.zombie` (Zombie): same tier, class B, stats, price, growth
  and upgrade (Flesh Golem); the heroes who prefer it, the Undead Transformer and Necromancy (class B raises Zombies), the town's
  dwelling plot and the portrait file follow the new id. The id sorts
  after `necropolis.skeleton` now, which changes generated maps: `MapGenerator.Version` 15.
- **Subjects**: the skeleton faded chalky grey bone, a rusted war axe, no shield; the zombie a plain shambling dead man, grey-green
  rotting skin, torn shirt and breeches, empty reaching hands; the skeleton warrior the same grey bone, bolted plate, a straight sword
  and a tall shield with a bony hand; the flesh golem unchanged.
- **Regenerate**: Necropolis sheet N1.

### ADR-337: Necropolis sheet N2 to the owner's review: hairless beast-like ghouls with a spined alghoul, hooded skull-faced wights (owner, ADR-289, 2026-11-27)
**Status**: accepted. Asset prompts only; no rule or format change. Supersedes ADR-289's Necropolis sheet N2 subjects (the ragged
gaunt ghouls, the pale woman-like shrouded wights).

- **Owner**, on Necropolis sheet N2: the ghoul and alghoul closer to the later 3D game's and a well-known monster-hunting game's ghouls;
  the wight and wraith closer to the classic ones.
- **Subjects**: the ghoul a hairless corpse-eater on all fours, grey-white skin over spine and ribs, a bony crest, a wide toothed jaw,
  hooked claws, no clothing; the alghoul darker, with a ridge of bone spines and quills along the back; the wight a floating hooded
  spectre in a grey-violet robe, a pale skull-like face, clawed hands, wisps below the waist; the wraith a black smoke hood and
  black-violet shroud, a cyan flame between its hands.
- **Regenerate**: Necropolis sheet N2.

### ADR-338: Necropolis sheet N3 to the owner's review: weavers without webs, wingless caped vampires (owner, ADR-289, 2026-11-27)
**Status**: accepted. Asset prompts only; no rule or format change. Supersedes ADR-289's Necropolis sheet N3 subjects (the weavers'
cyan threads and web, the vampires' bat-wing cloaks).

- **Owner**, on Necropolis sheet N3: no spider web on the fate weaver; the vampires without wings and closer to the classic ones.
- **Subjects**: the death weaver and fate weaver unchanged but with no web and no threads; the vampire a pale nobleman with slicked
  black hair, a black cape with a tall red-lined collar, a ruffled doublet; the vampire lord silver hair, an iron crown, a black and deep
  red coat, a red-lined cape; neither with wings.
- **Regenerate**: Necropolis sheet N3.

### ADR-339: Necropolis sheet N4 to the owner's review: black-armoured faceless knights, violet- and crimson-robed liches (owner, ADR-289, 2026-11-27)
**Status**: accepted. Asset prompts only; no rule or format change. Supersedes ADR-289's Necropolis sheet N4 subjects (the skeletal
knights in grey rusted plate on skeletal horses, the hooded grey-robed liches).

- **Owner**, on Necropolis sheet N4: the dark knight and death knight in black armour, closer to the classic ones; the lich and arch
  lich closer to the classic ones.
- **Subjects**: the dark knight in full black lacquered plate, a closed helm with no face or skull showing, a black cape and lance, on a
  black undead warhorse with rotting hide (no bare skeleton); the death knight heavier, spiked pauldrons, a horned helm, a blood-red
  cape and trim, a black greatsword, the horse barded in black iron; the lich a bare skull in violet and dark blue robes with a high
  collar and gold trim, an orb staff, death mist from one hand, no hood; the arch lich in crimson and black with rich gold, a jewelled
  collar, a gold circlet, death mist in both hands.
- **Regenerate**: Necropolis sheet N4.

### ADR-340: Haven sheets to the owner's second review: full-height figures, one livery for the upgrades, hidden monk faces, a glory and an archangel (owner, ADR-289, 2026-11-27)
**Status**: accepted. Asset prompts only; no rule or format change. Supersedes ADR-325 to ADR-329 where they differ, and the creature
icon framing rule's wide band (the army slots are 2:3, taller than wide).

- **Owner**, on the regenerated Haven sheets H1–H5: some came out full height, some as portraits, so all full height; the monk and
  priest with the face hidden as in the classic game; the radiant spirit closer to the later 3D game's blazing glory; the seraph
  closer to a recent game's archangel; the upgraded humanoids' clothing and armour aligned.
- **Subjects**: every Haven sheet frames each figure whole from head to feet, a rider with the whole horse. Every upgraded human wears
  its base's garments and armour, better made, in one livery (polished steel with brass edges, off-white cloth with a gold sun,
  sky-blue trim): the guardian keeps the pikeman's sallet and adds a surcoat; the inquisitor is the same bare-faced shaved zealot in
  mail, pauldrons and a sun tabard (no hood or mask); the marksman keeps the archer's quilted jacket under a brigandine and tabard, a
  kettle helmet. The monk's and priest's hoods are pulled forward over a face lost in shadow. The radiant spirit is a glory: a winged
  warrior woman in white and gold, a crested gold helm, a sun-headed spear, wings of blazing gold-white flame and light. The seraph
  is an archangel: a towering male angel in ornate gold plate, a great sword with holy fire on the blade, one pair of huge real
  white wings.
- **Rules**: the creature icon framing rule now names the 2:3 crop through the middle; Haven's portraits are full length, the other
  towns' chest up.
- **Regenerate**: Haven sheets H1–H5.

### ADR-341: Every creature portrait at full height (owner, ADR-340, 2026-11-27)
**Status**: accepted. Asset prompts only; no rule or format change. Extends ADR-340's full-height framing from Haven to every sheet;
supersedes ADR-289's chest-up framing (giant creatures and dragons as the head and neck only).

- **Owner**: some portraits come out full height and some chest up; all of them full height, on every remaining sheet.
- **Subjects**: every sheet of every town, the neutrals, the dragons of Dragon Utopia and the swamp bestiary now asks for the whole
  creature at full height, a rider with the whole mount, beasts, giant creatures and dragons whole, never cropped at the chest, waist
  or knees, all figures on a sheet framed alike; Dragon Utopia's dragons are their whole bodies, not the head and neck. The creature
  icon framing rule says the same.
- **Regenerate**: every creature sheet whose portraits are chest up. A sheet already cut stays until it is regenerated.

### ADR-342: Inferno sheet I1 to the owner's second review: a long plain trident for the familiar, rhinoceros horns for the horned demons (owner, ADR-330, 2026-11-27)
**Status**: accepted; partly superseded by ADR-383 (the horned demons' horns). Asset prompts only; no rule or format change. Supersedes ADR-330's familiar trident (small, with blue mana)
and the horned demons' forward-curving horns.

- **Owner**, on the regenerated Inferno sheet I1: the imp's (familiar's) trident longer, no haze around it; the horned demon's horns
  closer to a rhinoceros's.
- **Subjects**: the familiar's blackened bronze trident taller than the imp, held upright, no glow, haze or mana; the horned demon one
  great conical horn on the snout and a smaller one on the brow, both pointing up, rough grey-brown horn, not ram or bull horns; the
  overseer the same horns larger and ringed with bronze.
- **Regenerate**: Inferno sheet I1.

### ADR-343: Inferno sheet I2 to the owner's second review: hounds without fire, an upright charred lacerator unlike the tormentor (owner, ADR-331, 2026-11-27)
**Status**: accepted; partly superseded by ADR-381 (the hounds) and ADR-384 (the tormentor and lacerator). Asset prompts only; no rule or format change. Supersedes ADR-331's flames from the hounds' mouths and the
lacerator as a bigger copy of the tormentor.

- **Owner**, on the regenerated Inferno sheet I2: no flames from the hounds' mouths; the tormentor and lacerator more different from
  each other.
- **Subjects**: the hell hound and cerberus snarl with bared fangs, no fire, flames or smoke from any mouth; the tormentor unchanged
  but shown whole; the lacerator standing tall and upright, charred black skin with ember cracks, a closed horned executioner's helm
  instead of the cage mask, a flayed-open ribcage, three rake-like hooked blades on each forearm, bronze plates nailed into the
  shoulders, hooked chains from the back.
- **Regenerate**: Inferno sheet I2.

### ADR-344: Inferno sheet I3 to the owner's second review: a plain succubus and a regal crimson mistress, a bare jet-black charger, a nightmare in orange fire (owner, ADR-332, 2026-11-27)
**Status**: accepted; partly superseded by ADR-386 (the nightmare's fire) and ADR-387 (the succubus pair). Asset prompts only; no rule or format change. Supersedes ADR-332's succubus pair (one woman with more gold), the
hell charger's flaming mane and bronze barding and the nightmare's blue-white fire.

- **Owner**, on the regenerated Inferno sheet I3: the succubus and her upgrade more different from each other; the hell charger with
  fewer flames, no armour and a darker coat; the nightmare in ordinary, not blue, flame and a darker coat.
- **Subjects**: the succubus young and plain, ash-violet skin, a black braid, small horns, small folded wings, a black leather harness,
  a small fireball; the mistress regal and taller, deep crimson skin, silver-white hair, huge gold-ringed ram horns and a spiked crown,
  vast crimson wings, black and gold armour, a crimson cape, fire in both hands; the hell charger jet-black and bare, no barding,
  embers only at the mane and tail tips, faintly burning hooves; the nightmare jet-black, spiked barding, a mane and tail of orange
  and red fire.
- **Regenerate**: Inferno sheet I3.

### ADR-345: Inferno sheet I4 to the owner's second review: the pit fiends, juggernaut and ravager after the later 3D game's creatures of those names (owner, ADR-333, 2026-11-27)
**Status**: accepted; partly superseded by ADR-388 (the juggernaut and ravager) and ADR-389 (the pit fiend and pit lord). Asset prompts only; no rule or format change. Supersedes ADR-333's pit fiend and pit lord (forward horns, a
bronze glaive, a two-headed pit lord) and ADR-289's slag-plated juggernaut.

- **Owner**, on the regenerated Inferno sheet I4: all four like the creatures of the same names in the later 3D game.
- **Subjects**: the pit fiend a towering hunched brute, a small head in huge shoulders, an underbite jaw with tusks, horns curling back
  and down, blackened iron slabs bolted on, a long-hafted iron cleaver-blade; the pit lord the same with one head only, great bat
  wings, bronze-ringed horns, bronze-edged armour, the blade in fire; the juggernaut a four-legged charging beast, bull and rhinoceros
  in one, a bony-plated head with two great forward horns, a shoulder hump, spine spikes, leathery hide, not stone or lava; the
  ravager the same beast plated in riveted iron, iron-capped horns, spikes, hooks and chains.
- **Regenerate**: Inferno sheet I4.

### ADR-346: Inferno sheet I5 to the owner's second review: a war scythe for the arch devil (owner, ADR-335, 2026-11-27)
**Status**: accepted. Asset prompts only; no rule or format change. Supersedes ADR-335's arch devil trident.

- **Owner**, on the regenerated Inferno sheet I5: the arch devil's trident replaced with a scythe.
- **Subjects**: the arch devil holds a great war scythe, a long black haft taller than he is and a huge curved blackened steel blade
  edged in fire; the devil keeps the black trident, the gogs unchanged.
- **Regenerate**: Inferno sheet I5.

### ADR-347: Stronghold sheet T1 to the owner's review: armless harpies, the wings in place of the arms (owner, ADR-289, 2026-11-27)
**Status**: accepted. Asset prompts only; no rule or format change. Narrows ADR-289's Stronghold sheet T1 harpy and fury.

- **Owner**, on Stronghold sheet T1: the harpy's hands and shoulders must not show; the goblins angry, not smiling.
- **Subjects**: the harpy and the fury have no arms or hands; the wings grow from where the arms would be, feathered up to the neck, so
  no human shoulders, arms, elbows or hands show, even behind the wings. The goblin and hobgoblin
  have an angry snarling face, no smile or grin.
- **Regenerate**: Stronghold sheet T1.

### ADR-348: Stronghold sheet T3 to the owner's review: a long scimitar for the wolf raider (owner, ADR-289, 2026-11-27)
**Status**: accepted; partly superseded by ADR-392 (the tusks' size). Asset prompts only; no rule or format change. Supersedes ADR-289's wolf raider spear and the ogre's one tusk.

- **Owner**, on Stronghold sheet T3: the wolf raider's spear replaced with a long scimitar-like weapon; the ogre with two big tusks.
- **Subjects**: the wolf raider raises a long curved scrap-iron scimitar, longer and broader than the wolf rider's blade, no spear; the
  ogre and ogre shaman have two big curved tusks, one on each side of the jaw; both goblin riders snarl, no smile.
- **Regenerate**: Stronghold sheet T3.

### ADR-349: Stronghold sheet T4 to the owner's review: bald one-eyed olive-green cyclopes (owner, ADR-289, 2026-11-27)
**Status**: accepted; partly superseded by ADR-391 (the skin colour). Asset prompts only; no rule or format change. Supersedes ADR-289's grey hide-clad cyclopes (drawn as hairy
two-eyed apes).

- **Owner**, on Stronghold sheet T4: the cyclops and cyclops king much closer to the classic ones.
- **Subjects**: the cyclops a towering olive-green giant, bald with one huge eye in the middle of the face, a jutting jaw with short
  tusks, no hair or beard, not an ape, a hide loincloth, a boulder raised in one hand; the cyclops king darker olive, a crown of
  rusted iron spikes, iron bracers, red-ochre war paint, a much larger boulder overhead in both hands. The roc and thunderbird
  unchanged.
- **Regenerate**: Stronghold sheet T4.

### ADR-350: Stronghold sheet T2 to the owner's review: centaurs without a shield (owner, ADR-289, 2026-11-27)
**Status**: accepted. Asset prompts only; no rule or format change. Supersedes ADR-289's centaur hide shield.

- **Owner**, on Stronghold sheet T2: no shield on the centaur.
- **Subjects**: the centaur holds its spear in both hands, no shield; the upgrade keeps its feathered long spear, still no shield. The
  orcs unchanged.
- **Regenerate**: Stronghold sheet T2.

### ADR-351: Academy sheet A1 to the owner's review: a stubby bell-mouthed brass gun for the master gremlin (owner, ADR-289, 2026-11-27)
**Status**: accepted. Asset prompts only; no rule or format change. Supersedes ADR-289's master gremlin flintlock musket.

- **Owner**, on Academy sheet A1: the gremlin's rifle closer to the earlier 3D game's.
- **Subjects**: the master gremlin holds at the hip a crude oversized hand-made gun: a short thick barrel of riveted brass and copper
  bands with a wide flared bell-shaped muzzle, a bulbous powder chamber, a stubby wooden stock; not a long musket. Still old-world
  gunpowder gear, nothing sci-fi. The rest of the sheet unchanged.
- **Regenerate**: Academy sheet A1.

### ADR-352: Swamp sheet W1 to the owner's review: lean lizardmen, a spear alone and then a spear and shell shield (owner, ADR-289, 2026-11-27)
**Status**: accepted; partly superseded by ADR-365 (the kappa) and ADR-395 (the lizardmen's build). Asset prompts only; no rule or format change. Supersedes ADR-289's lizardman shell shield and the lizard
warrior's toothed sword, and the river creatures' water-filled head hollow.

- **Owner**, on swamp sheet W1: the lizardmen skinnier; the base with a spear and no shield, the upgrade with a spear and a shield;
  no water pool on the turtle-like creature's head.
- **Subjects**: the lizardman lean and wiry with thin limbs, a long spear in both hands, no shield; the lizard warrior still lean, fish
  scale armour, the same long spear with a barbed bone head and a giant shell shield, no sword. Both turtle-like river creatures have
  a plain rounded head, no hollow or pool of water on it.
- **Regenerate**: swamp sheet W1.

### ADR-353: Swamp sheet W4 to the owner's review: chitin-scaled gorgons without steam, a snake-like wyvern (owner, ADR-289, 2026-11-27)
**Status**: accepted; partly superseded by ADR-398 (the gorgons' hides) and ADR-400 (the wyverns' shape). Asset prompts only; no rule or format change. Supersedes ADR-289's gorgons (metal plates, steam and green
vapour) and the plain wyvern.

- **Owner**, on swamp sheet W4: no steam on the gorgon, its skin chitin scales; the base wyvern more snake-like.
- **Subjects**: the gorgon a heavy bull whose hide is overlapping dark chitin scales like an insect's carapace, grown, not metal, no
  steam or vapour; the mighty gorgon larger, spikier scales with a dark green sheen, no vapour; the wyvern a long sinuous serpent's
  neck and body, a narrow snake head with slit eyes, smooth serpent scales, a long barbed snake tail, small legs and leathery wings.
  The wyvern monarch unchanged.
- **Regenerate**: swamp sheet W4.

### ADR-354: Swamp sheet W5 to the owner's review: a three-headed hydra and a five-headed chaos hydra with maroon accents (owner, ADR-289, 2026-11-27)
**Status**: accepted; partly superseded by ADR-401 (the hydra's accents). Asset prompts only; no rule or format change.
Supersedes ADR-289's five- and seven-headed hydras.

- **Owner**, on swamp sheet W5: the hydra with 3 heads, the upgrade with 5; maroon accents added.
- **Subjects**: the hydra exactly three heads, dark green scales with a maroon-red belly, maroon frills, crests and spine tips; the
  chaos hydra exactly five heads, black and green scales with stronger maroon accents, venom, broken shell plates. The head count is
  a look only; the hydras' attack rules do not depend on it.
- **Regenerate**: swamp sheet W5.

### ADR-355: Swamp sheet W2 to the owner's review: a four-winged serpent fly with a true snake's tail (owner, ADR-289, 2026-11-27)
**Status**: accepted. Asset prompts only; no rule or format change. Narrows ADR-289's serpent fly.

- **Owner**, on swamp sheet W2: the serpent fly with 4 wings, its lower part more like a snake's tail.
- **Subjects**: the serpent fly keeps the mantis head and scythe forelegs on a short thorax, exactly four dragonfly wings all visible,
  and below the thorax a long smooth sinuous snake's tail in fine scales with a paler belly, no segments, plates or insect legs, ending
  in a thin stinger. The sabre cats and the mantis unchanged.
- **Regenerate**: swamp sheet W2.

### ADR-356: Swamp sheet W3 to the owner's review: six-legged basilisks, a cobra-hooded greater basilisk (owner, ADR-289, 2026-11-27)
**Status**: accepted. Asset prompts only; no rule or format change. Supersedes ADR-289's greater basilisk bone crest.

- **Owner**, on swamp sheet W3: both basilisks with 6 legs in total; the upgrade with a cobra-like head.
- **Subjects**: the basilisk and greater basilisk have exactly six legs, three on each side, all visible, never eight; the greater
  basilisk has a cobra's flared hood behind a flat broad snake head with slit eyes and long fangs, no bone crest. The owlbears
  unchanged.
- **Regenerate**: swamp sheet W3.

### ADR-357: Conflux earth spirit and earth elemental to the owner's review: soil and clay, not stone, no moss or roots (owner, ADR-320, 2026-11-27)
**Status**: accepted. Asset prompts only; no rule or format change. Supersedes ADR-320's earth spirit (packed earth with stones and
roots), earth elemental (fitted boulders with lichen) and fire elemental (fire around a charred black core).

- **Owner**, on Conflux sheet C2: both earth creatures earth and soil, not stone; the earth spirit like the classic
  4th game's earth elemental; no moss or roots; the fire elemental closer to the classic one, no dark tones, a humanoid
  body with legs.
- **Subjects**: the earth spirit a big hunched figure of packed dark earth and clay, dried cracked mud, a small head low between
  massive rounded shoulders, huge blunt clay fists, crumbling soil; the earth elemental dense dark earth and wet clay in layered
  red-brown and black bands, compacted earthen fists, amber-glowing cracks; neither with rocks, boulders, moss, lichen, roots or
  plants. The fire elemental a clearly humanoid body of bright yellow, orange and gold flame with a head, arms and two
  legs standing on the ground, a white-hot heart, no black, smoke or charred core. The fire spirit unchanged.
- **Regenerate**: Conflux sheet C2.

### ADR-358: Conflux psychic and magic elementals to the owner's review: muscular legless figures of violet and rainbow energy (owner, ADR-320, 2026-11-27)
**Status**: accepted; superseded by ADR-406 (the cloaked figures). Asset prompts only; no rule or format change. Supersedes
ADR-320's slender featureless psychic and magic
elementals; the Conflux "no face" rule yields here to a bald head with blank glowing eyes.

- **Owner**, on Conflux sheet C3: the psychic and magic elementals very close to the classic ones.
- **Subjects**: the psychic elemental a muscular humanoid of glowing violet-purple energy, arms raised with crackling energy, a bald
  head with a heavy brow and blank glowing eyes, no mouth or hair, no legs: below the waist a swirling tail of energy; the magic
  elemental the same figure shimmering in every rainbow colour, multicoloured energy from both hands, a rainbow tail, no runes. The
  spare cell 3 of sheet C4 follows. The void and energy elementals unchanged.
- **Regenerate**: Conflux sheet C3 (and C4's spare).

### ADR-359: Conflux sheet C1 to the owner's review: air, water, storm and ice told apart by shape, size, colour and material (owner, ADR-320, 2026-11-27)
**Status**: accepted; partly superseded by ADR-405 (the air spirit's see-through body). Asset prompts only; no rule or format
change. Supersedes ADR-320's sheet C1 subjects (four blue-white swirling
figures).

- **Owner**, on Conflux sheet C1: the four creatures look too similar to each other.
- **Subjects**: the air spirit small, slender, nearly colourless white and silver, a mostly see-through funnel, a white crystal; the
  water spirit squat and rounded, glassy deep sea-green and teal water on a low wave, a teal crystal; the storm elemental towering
  and top-heavy like an anvil cloud, opaque dark charcoal and slate-purple, yellow-white lightning, sheets of rain, a yellow crystal;
  the ice elemental a solid blocky giant of opaque white and pale cyan glacier ice on two legs, faceted planes and straight edges, a
  pale cyan crystal. The sheet says the four must differ at a glance.
- **Regenerate**: Conflux sheet C1.

### ADR-360: Creature portrait sheets of two, base and upgrade side by side, each creature fitted whole in a 2:3 cell (owner, ADR-341, 2026-11-27)
**Status**: accepted. Asset prompts only; no rule or file format change. Supersedes the 2 × 2 sheet of every creature prompt (bases
over upgrades, a town's ninth line with second takes) and the sheet numbering ADR-321 to ADR-359 refer to.

- **Owner**: split every creature sheet into sheets of two creatures, the base and its upgrade; keep the full-height rule; fit each
  creature into a 2:3 box (3 for the height).
- **Rules**: a sheet is one row of two upright cells, 1024 × 768, each cell 512 × 768 (2 wide by 3 tall), the base on the left and
  its upgrade on the right ("the same creature as the one to its left"); the whole creature fits its cell at full height, a long or
  wide creature drawn smaller to fit the width. A creature without an upgrade shares a sheet with another (Dragon Utopia, the
  neutrals) or with a second take of itself. Each file stays 512 × 512: the cell centred on a transparent 768 × 768 square, then
  scaled, so the army strip's and the timeline's 2:3 cut through the middle shows the whole creature and the game needs no change.
  `NEG-CREATURE` drops "full-body figure for a large creature" (against the full-height rule) for cropped feet and creatures cut off
  at the cell's edge.
- **Sheets** are renumbered in the old order, each old sheet's left column, then its right: Haven H1–H9, Sylvan S1–S10, Academy
  A1–A11, Necropolis N1–N11, Inferno I1–I11, Dungeon D1–D9, Stronghold T1–T9, Swamp Bestiary W1–W10, Conflux C1–C7, Dragon Utopia
  U1–U5, neutral X1–X3. A sheet's shared notes are reworded for two (Haven's closed helmets); Conflux's "the four must differ at a
  glance" goes, each creature keeping its own shape, colour and crystal. The bone dragon is drawn whole (ADR-341 had missed it).
- **Regenerate**: every creature sheet.

### ADR-365: The Kappa drawn as a toad (owner, ADR-352, 2026-11-27)
**Status**: accepted; partly superseded by ADR-394 (the kappa shaman's look). Asset prompts only; no rule or format change.
Supersedes ADR-352's turtle-like kappa.

- **Owner**, on the Bestiary's kappa: the base kappa looks more like a toad.
- **Subjects**: a squat toad-like river creature on thick webbed hind legs, a broad flat toad head, a wide lipless mouth, bulging
  gold eyes, warty olive-brown skin, a small turtle shell, no beak and no pool on the head; the kappa shaman keeps its face and build,
  spitting water from its wide mouth.
- **Regenerate**: Swamp Bestiary sheet W2.

### ADR-367: The Naga with the naga hero's super pale skin (owner, ADR-318, 2026-11-27)
**Status**: accepted. Asset prompts only; no rule or format change.

- **Owner**, on Academy sheet A8: the naga's skin super pale, as on the Academy's naga hero.
- **Subjects**: the naga and the naga queen with super pale bone-white skin, fine white scales at the temples and throat, a still
  face, pale gold slit-pupilled eyes and long straight black hair bound with gold rings, as in the naga hero's portrait prompt.
- **Regenerate**: Academy sheet A8.

### ADR-368: The efreet as a fire djinn and the golden golem as a gold iron golem (owner, ADR-318, 2026-11-27)
**Status**: accepted. Asset prompts only; no rule or format change.

- **Owner**, on Academy sheet A11: the golden golem closer to the other golems; the efreet without horns, like the djinns.
- **Subjects**: the efreet a muscular bald man of smooth glowing red-orange skin, a stern face, no horns and no flames on the head,
  a swirl of flame and smoke below the waist, gold rune shackles with broken chains, drawn like the djinn; the golden golem a hulking
  faceless statue of riveted gold plates built like the iron golem, an ice-blue eye slit, huge bare fists, a royal-blue enamel star.
- **Regenerate**: Academy sheet A11.

### ADR-369: The giant and the titan closer to the series' classic look (owner, ADR-318, 2026-11-27)
**Status**: accepted. Asset prompts only; no rule or format change. Supersedes ADR-318's old bearded colossus and the crowned,
spear-armed titan.

- **Owner**, on Academy sheet A9: both titans much closer to HoMM3's look; skin of metal, any clothing grey, Greek-style helmets
  on both.
- **Subjects** (described from memory, no game named in the prompt): the colossus a towering clean-shaven giant with skin of
  burnished grey-silver metal, a plain grey steel Greek helmet with cheek guards, bare-chested in a grey loincloth, belt, bracers and
  sandals, bare fists, no weapon; the titan the same metal-skinned giant in a polished, gold-edged Greek helmet with a grey crest and
  polished silver steel classical armour with gold edges (breastplate, layered pauldrons, armoured skirt over grey cloth, greaves),
  hurling a bolt of lightning from his bare hand, no spear, cape, crown or storm cloud. The colossus is drawn whole, not as head and
  shoulders.
- **Regenerate**: Academy sheet A9.

### ADR-370: The blade dancer and war dancer masked (owner, 2026-11-27)
**Status**: accepted. Asset prompts only; no rule or format change.

- **Owner**, on Sylvan sheet S3: masks to hide the dancers' faces.
- **Subjects**: the blade dancer in a close-fitting dark grey-green leather mask, the war dancer in a smooth carved pale-wood mask
  with gold-leaf vine inlay; both cover the whole face from brow to chin with only two narrow eye slits.
- **Regenerate**: Sylvan sheet S3.

### ADR-371: The pixie and sprite with bigger wings, a slim sprite gown and stronger contrast (owner, 2026-11-27)
**Status**: accepted. Asset prompts only; no rule or format change.

- **Owner**, on Sylvan sheet S1: wings larger against the body; the sprite's dress more slim-fit; more colour contrast, both looked
  too pale. On the regenerated sheet: the wings' size right but spread too wide; the sprite's contrast dialled back a little and her
  dress like the pixie's.
- **Subjects**: each wing about as long as the body is tall (the sprite's longer), raised and swept up and back behind her, never
  spread flat to the sides, so each figure is taller than wide; the pixie's gown of deep green and dusky rose petals, deep emerald
  and gold wings; the sprite in a short fitted gown of silver and pale blue petals cut like the pixie's, her wings soft deep blue,
  violet and gold, more muted than the pixie's and never neon; deep shadows and rich colour on both, the glow cut to a shimmer on
  the wing edges with no halo or haze.
- **Regenerate**: Sylvan sheet S1.

### ADR-372: The shadow mistress and matriarch as lean dark-elf battle sorceresses (owner, 2026-11-27)
**Status**: accepted. Asset prompts only; no rule or format change.

- **Owner**, on Dungeon sheet D6: the visual style much closer to HoMM5's dark-elf equivalent (the shadow witch).
- **Subjects** (described from memory, no game named in the prompt): slate blue-grey skin, sharp angular faces, black lips, white
  hair in a high tail; fitted black lacquered leather armour with a ribbed corset and blade-like collar, long split crimson-and-black
  cloth panels over leggings, tall pointed boots, no ball gown, frills or layered skirts; the matriarch adds a headdress of steel
  blades, spiked black-and-silver armour and a crimson-lined cape, still fitted and never a wide gown. Black and dark crimson with
  violet magic, sleek and warlike rather than gothic or regal.
- **Regenerate**: Dungeon sheet D6.

### ADR-373: The spectator and beholder with the classic beholder's shape and anatomy (owner, ADR-323, 2026-11-27)
**Status**: accepted. Asset prompts only; no rule or format change. Supersedes ADR-323's spectator and beholder (the round balls
with no tendrils below).

- **Owner**, on Dungeon sheet D8: the shape and anatomy very close to HoMM3's beholder and evil eye; on the regenerated sheet,
  still too bad: something between HoMM3's evil eye and HoMM6's shadow watcher.
- **Subjects** (described from memory, no game named in the prompt): the classic layout kept (one great eye, a mouth beneath it,
  eyestalks on top, tentacles below; a body a little taller than wide) but dark and menacing: the upper body sheathed in dark
  slate chitin plates, one deep-set glowing violet slit-pupilled eye, a grim slit mouth of needle teeth (no gaping maw or tongue),
  long ink-black tentacles dissolving into smoke, a faint violet haze. The spectator four or five short eyestalks; the beholder
  larger, black plates with violet seams and brow spines, eight or nine longer eyestalks and a thicker mass of tentacles. Black,
  slate grey and deep violet; never cartoonish, never a bright pink or olive ball of flesh.
- **Regenerate**: Dungeon sheet D8.

### ADR-374: The shadow horror and reaper as faceless beings of living darkness (owner, 2026-11-27)
**Status**: accepted. Asset prompts only; no rule or format change.

- **Owner**, on Dungeon sheet D9: both shadow horrors something between HoMM6's Faceless and its darkness elemental.
- **Subjects** (described from memory, no game named in the prompt): a towering gaunt humanoid with a blank featureless head and a
  mane of black tendrils (the Faceless), dark blue-grey skin cracked with violet seams, long clawed arms, the body breaking into
  smoke and shadow from the hips down (the elemental) yet still standing on the ground, as walking shadows; the reaper larger,
  with a crown of tendrils, plates of shadow over shoulders and chest, forearms ending in curved blades of darkness instead of a
  scythe, a blazing violet core and a mantle of smoke. Never a hooded ghost, never a dragon, no wings.
- **Regenerate**: Dungeon sheet D9.

### ADR-375: The wight in a black robe and the wraith without its flame (owner, 2026-11-27)
**Status**: accepted. Asset prompts only; no rule or format change.

- **Owner**, on Necropolis sheet N4: the base creature's clothing black; the upgrade without the cyan fire.
- **Subjects**: the wight's robe pitch-black from hood to hem, no grey or violet in the cloth (its cold cyan eyes kept); the
  wraith's shroud black, both clawed hands empty and reaching, no flame, orb or glow.
- **Regenerate**: Necropolis sheet N4.

### ADR-376: The zombie and flesh golem with faces of their own, the golem sewn from many bodies (owner, 2026-11-27)
**Status**: accepted. Asset prompts only; no rule or format change.

- **Owner**, on Necropolis sheet N2: both faces different; the upgrade's hands the same size, and it should look made of body parts
  from different people.
- **Subjects**: the zombie a thin gaunt face with a long slack jaw and lank hair; the flesh golem its own face, a brutish bald head
  patched from two faces down a stitched seam, mismatched eyes and a lipless jaw; each limb from another body (a dark hairy arm, a
  pale tattooed one, legs of different tones, a chest of patches from sallow to dark brown) sewn with black thread and staples,
  both arms and fists the same size (the one enormous fist dropped).
- **Regenerate**: Necropolis sheet N2.

### ADR-377: The mummy's arm held close and the lich dragon two-headed (owner, ADR-363, 2026-11-27)
**Status**: accepted. Asset prompts only; no rule or format change.

- **Owner**, on Necropolis sheet N11: the mummy's hand not stretched so far forward; the lich dragon two-headed.
- **Subjects**: the mummy one arm raised a little, bent with the hand just before the chest, the other at its side, the figure
  compact and upright; the lich dragon two long necks from the shoulders, each with its own horned and crowned skull, cyan fire in
  both skulls' eyes and cold mist from both jaws. The two heads are art only; the creature's rules are unchanged.
- **Regenerate**: Necropolis sheet N11.

### ADR-378: The specter faceless under its veil and the banshee without sound waves (owner, 2026-11-27)
**Status**: accepted. Asset prompts only; no rule or format change.

- **Owner**, on Necropolis sheet N10: the specter without the female face; the banshee without the scream's sound waves.
- **Subjects**: the specter shows no face, only black shadow under the veil with two cold cyan points for eyes; the banshee keeps
  her wailing face, white hair and circlet, with nothing drawn in the air around her head (no rings, waves or glow).
- **Regenerate**: Necropolis sheet N10.

### ADR-379: The lich and arch lich in tattered sorcerer's robes drawn from the series' liches (owner, 2026-11-27)
**Status**: accepted. Asset prompts only; no rule or format change.

- **Owner**, on Necropolis sheet N8: the base lich without the glowing hand; glowing eyes, not too bright; a coronet on the lich
  and a crown on the arch lich; the clothing reworked from how liches look across HoMM3, HoMM5 and HoMM6; then the arch lich's
  clothes darker, maroon, and about 30 % less of them; then, as that made it too skinny, the same amount of clothes on both.
- **Subjects** (described from memory, no game named in the prompt), the series' common traits: a skeleton under a long tattered
  sorcerer's robe torn into strips at the hem and open at the chest to show the ribcage, a stiff mantle with a tall collar behind
  the skull, a bone-and-chain belt, a staff, bony feet. The lich in black and faded slate blue with a silver coronet and a
  skull-topped staff, the free hand empty; the arch lich in the lich's same robe and mantle, as broad and full, in dark
  maroon and black with thin tarnished gold, a gold crown with a fan of
  iron spikes behind it like a dark halo, bone spurs on the mantle, a faint cyan glow in the ribcage, a staff whose claw grips a
  glowing gem and death mist in one hand. Both with a dim cyan glow in the eye sockets, ancient and sinister rather than regal, no
  green-and-purple and no halo of light around them.
- **Regenerate**: Necropolis sheet N8.

### ADR-380: A feral clawed vampire and a vampire lord with a greatsword (owner, 2026-11-27)
**Status**: accepted. Asset prompts only; no rule or format change.

- **Owner**, on Necropolis sheet N6: a two-handed sword for the vampire lord; the vampire more feral, with claws or long nails;
  on the regenerated sheet, the vampire's pose straight like the lord's.
- **Subjects**: the vampire with loose wild hair, a snarl of long fangs, standing upright like the lord (no crouch or lunge),
  hands low at his sides curled like claws with long curved black nails; the vampire lord standing tall with a dark-steel
  greatsword held upright before him, point on the ground and both hands on the hilt.
- **Regenerate**: Necropolis sheet N6.

### ADR-381: The hell hound and cerberus as lava-cracked demon hounds after the owner's reference (owner, 2026-11-27)
**Status**: accepted. Asset prompts only; no rule or format change. Supersedes ADR-331's and ADR-343's hell hound and
cerberus (rust-red fur with a black mane).

- **Owner**, on Inferno sheet I3: first the hell hound closer to a pit bull and the cerberus darker, then the pit bull's body
  undone as disproportionate; then reference images of the later classic game's cerberus and hell hound concept art: the
  cerberus like it with three heads, the hell hound like it with one head.
- **Subjects** (from the owner's reference, no game named in the prompt): the hell hound one-headed, low and stalking, lean bare
  hairless flesh of scorched tan and brown, not fur, patches of cracked black lava crust with glowing seams, a jagged black ridge
  along the neck and spine, a broad wolf-like snarling head with a glowing mouth but no fire from it, long black claws, a short
  spiked black tail; the cerberus a bigger three-headed hound, crouched to pounce, molten red-orange flesh, a carapace of jagged
  black spiked plates over the back, shoulders and the tops of the heads, no fire from the mouths, chains from rings at the jaws
  and necks, a tail burning at the tip.
- **Regenerate**: Inferno sheet I3.

### ADR-382: The imp and familiar in natural proportions, not cartoonish (owner, 2026-11-27)
**Status**: accepted. Asset prompts only; no rule or format change.

- **Owner**, on Inferno sheet I1: the imps look disproportionate and cartoonish; on the regenerated sheet, the body a bit
  smaller and the wings a bit bigger.
- **Subjects**: the imp and familiar with believable anatomy: the head in proportion to the body, a small compact lean body
  about three quarters of the cell's height with a flat stomach and no pot belly, limbs of believable length, a narrow gaunt
  face with a cold sneer instead of a wide grin, in a tense crouch; large bat wings raised above the shoulders, each as long as
  the torso and legs together, tips above the head; the familiar keeps its ember cracks, longer horns, collar and trident.
- **Regenerate**: Inferno sheet I1.

### ADR-383: The horned demons as knuckle-walking ram-horned brutes in iron shackles after the owner's reference (owner, ADR-342, 2026-11-27)
**Status**: accepted. Asset prompts only; no rule or format change. Supersedes ADR-342's rhinoceros horns for both
horned demons.

- **Owner**, on Inferno sheet I2: the horned demons look too much like rhinoceroses; then two reference images (the classic 3D
  game's horned demon and a flaming-headed overseer): both like that, without too much fire; on the regenerated sheet, the faces
  too humanoid.
- **Subjects** (from the owner's reference, no game named in the prompt): the horned demon hunched like a great ape on its
  knuckles, bare orange-red muscle with arms far bigger than the legs, a small forward head with a bestial face (no human nose,
  lips or chin; a flat slit-nostrilled snout, bony ridges, a huge lipless maw of jagged fangs), ridged ram horns curling down
  around the face, short spikes on the head and back, an iron shackle band on each wrist, goat legs on cloven hooves, no weapon,
  armour or fire; the overseer the same, bigger, deeper crimson, huge ram horns plus a second shorter pair beside the jaw, glowing
  eyes, a goat-like tuft under the jaw, a few ember spots, only a small low flame from the split top of the skull, iron shackle
  cuffs with rings, shaggy grey-brown fur on the legs.
- **Regenerate**: Inferno sheet I2.

### ADR-384: The tormentor and lacerator as eyeless, skinless, spiked demons with hooked claws after the owner's reference (owner, ADR-343, 2026-11-27)
**Status**: accepted. Asset prompts only; no rule or format change. Supersedes ADR-331's and ADR-343's tormentor and lacerator
(the flayer with arm blades and the upright charred executioner).

- **Owner**, on Inferno sheet I4: the tormentor and lacerator much closer to the later classic game's versions; then two reference
  images of that game's tormentor and lacerator concept art: both like that.
- **Subjects** (from the owner's reference, no game named in the prompt): the tormentor a lean, wiry, hunched demon of glossy
  skinless red muscle, arms spread low, a broad eyeless head that is almost all maw with long jagged teeth, very long hooked
  claws on the hands and feet, curved pale bone spikes from the head, shoulders, spine, elbows and knees, no clothing, mask or
  weapon; the lacerator the same, taller, in deep crimson and blood-black muscle, with many more and longer spikes and claws
  glowing orange-yellow at the tips like forge-heated metal.
- **Regenerate**: Inferno sheet I4.

### ADR-385: The gog and magog with demons' faces, not goblins' (owner, 2026-11-27)
**Status**: accepted. Asset prompts only; no rule or format change.

- **Owner**, on Inferno sheet I10: the gogs' faces look like goblins'; make them more demon-like or like the classic game's.
- **Subjects** (described from memory, no game named in the prompt): no big pointed ears, long hooked nose or pointed chin; a broad
  flat skull-like face with a heavy brow ridge, deep-set ember eyes, a short flat snout with slit nostrils, cheekbone spurs, a wide
  lipless mouth of jagged fangs, two short thick horns curving back from the brow and the spike crest running from between them;
  the magog with the same face and longer horns. The body, loincloth and fireballs are unchanged.
- **Regenerate**: Inferno sheet I10.

### ADR-386: The nightmare with smaller flames on a black mane and tail (owner, 2026-11-27)
**Status**: accepted. Asset prompts only; no rule or format change. Supersedes ADR-344's nightmare mane and tail of fire.

- **Owner**, on Inferno sheet I6: fewer flames on the upgraded creature.
- **Subjects**: the nightmare's mane and tail of long black hair with short orange and red flames along the top of the mane and
  at the tail's end, the hair showing through, not a mane or tail made of fire; small low flames around the hooves, below the
  fetlocks; a thin wisp of smoke from the nostrils. The hell charger is unchanged.
- **Regenerate**: Inferno sheet I6.

### ADR-387: The succubi after the owner's reference art: flame-red hair, black chitin armour, bat wings and a whip tail (owner, ADR-344, 2026-11-27)
**Status**: accepted. Asset prompts only; no rule or format change. Supersedes ADR-344's succubus pair (the plain
succubus in a leather harness and the regal crimson mistress).

- **Owner**, on Inferno sheet I5: the succubus and her upgrade closer to the later classic game's succubi; then two reference images
  of that game's succubus and lilim concept art.
- **Subjects** (from the owner's reference, no game named in the prompt): the succubus slender and poised, tan skin with thin dark
  sigil tattoos, long flame-red hair, ridged bronze-brown horns curving back then forward, large dark-red bat wings, glossy black
  chitin-like armour with curved spikes (bodice, shoulder plate, hip guard, one long taloned gauntlet, thigh-high spiked boots on
  clawed feet), a long curved black horn-like blade, a very long thin bright-red whip tail; the mistress the same with hair turning
  to flame, darker horns, red-black wings and armour cracked with glowing lava-red, more spikes and two tails of trailing fire.
- **Regenerate**: Inferno sheet I5.

### ADR-388: The juggernaut and ravager as hunched horned brutes with lava-cracked black rock after the owner's reference (owner, ADR-345, 2026-11-27)
**Status**: accepted. Asset prompts only; no rule or format change. Supersedes ADR-345's juggernaut and ravager (the
four-legged bull-and-rhinoceros beast and its iron-plated upgrade).

- **Owner**, on Inferno sheet I8: the ravager closer to the later classic game's ravager; then two reference images of that game's
  juggernaut and ravager concept art: both like that.
- **Subjects** (from the owner's reference, no game named in the prompt): the juggernaut a huge two-legged brute hunched like a
  great ape, a small low head between enormous shoulders, long arms to the ground, short bowed legs, tan-brown bare muscle, a
  bull-like face with glowing eyes and downward tusks, great ram horns curling back, the forearms, fists, lower legs and hooves in
  a crust of jagged black volcanic rock with lava-red seams, no weapon or armour; the ravager the same brute bigger and molten
  red-orange throughout, longer glowing tusks, a crown of ember-tipped horns beside the ram horns, far more jagged black rock with
  lava cracks over the shoulders, back, arms and legs, faint red smoke.
- **Regenerate**: Inferno sheet I8.

### ADR-389: The pit fiend and pit lord crouched with skeletal wings and a chained sword after the owner's reference (owner, ADR-345, 2026-11-27)
**Status**: accepted. Asset prompts only; no rule or format change. Supersedes ADR-345's pit fiend and pit lord (the
upright brute with a cleaver-blade and the bat-winged lord).

- **Owner**, on Inferno sheet I7: two reference images of the later classic game's pit fiend and pit lord concept art: both like
  that.
- **Subjects** (from the owner's reference, no game named in the prompt): the pit fiend crouched low with its head thrust forward,
  burnt orange-brown lava-like skin, a long almost dragon-like head with a chain at the chin and a crest of jagged black horn
  plates, two skeletal wings of black thorny bone spars with no membrane, a long spiked tail on the ground, a huge black iron sword
  held point down with a ring in the guard and chains around the blade; the pit lord (one head) the same, bigger, molten red-orange,
  with real flames from the head, the wing spars and the back, the sword glowing red through its cracks.
- **Regenerate**: Inferno sheet I7.

### ADR-390: The harpy and fury with real semi-folded bird wings, not a feathered cloak (owner, 2026-11-27)
**Status**: accepted. Asset prompts only; no rule or format change.

- **Owner**, on Stronghold sheet T2: the base harpy's wings are completely off; on the regenerated sheet, the wings spread too
  wide: semi-folded like the fury's on the earlier sheet.
- **Subjects**: both wings real eagle-like bird wings, semi-folded close at the sides: the bent wrist raised beside the head, the
  folded wing sweeping down the side with the flight feathers hanging to about the knees and flaring slightly at the tips, never
  spread wide or raised above the head, never hanging like a feathered cloak; dusty grey for the harpy, black for the fury; still
  no arms or hands.
- **Regenerate**: Stronghold sheet T2.

### ADR-391: The cyclopes grey-skinned like the ogres (owner, ADR-349, 2026-11-28)
**Status**: accepted. Asset prompts only; no rule or format change. Supersedes ADR-349's olive-green skin.

- **Owner**, on Stronghold sheet T8: the cyclopes' skin a colour like the ogres'.
- **Subjects**: the cyclops weathered dull stone-grey with a faint cool tint, not green or olive; the cyclops king darker
  slate-grey, never green. Everything else is unchanged.
- **Regenerate**: Stronghold sheet T8.

### ADR-392: Leaner ogres with shorter tusks, the ogre shaman without fire (owner, 2026-11-28)
**Status**: accepted. Asset prompts only; no rule or format change. Supersedes ADR-348's big tusks.

- **Owner**, on Stronghold sheet T5: no fire on the upgraded ogre; both ogres slightly less fat, their tusks a third smaller.
- **Subjects**: both ogres broad and powerful, thick muscle under a moderate round belly, not obese; two short, thick, slightly
  curved tusks reaching only a little past the upper lip, well below the cheekbones; the ogre shaman keeps its horned headdress,
  red-ochre runes and bone staff, the other hand empty, with no fire, flame, glow or magic effect anywhere.
- **Regenerate**: Stronghold sheet T5.

### ADR-393: Hunched ape-like behemoths with scythe claws and no shackles after the owner's reference (owner, 2026-11-28)
**Status**: accepted. Asset prompts only; no rule or format change.

- **Owner**, on Stronghold sheet T9: no shackles; the body shape closer to a reference photo of two classic-style behemoth
  figurines; on the regenerated sheet, no belly and the clawed hands a bit forward.
- **Subjects** (from the owner's reference, no game named in the prompt): both shown whole, hunched ape-like on short bowed legs,
  the huge long arms reaching forward with the clawed hands held out in front, a big round back, a lean torso with no belly and a
  large low head; thick mostly bare hide with shaggy fur only on the head, shoulders, back ridge and a chin beard; a broad flat
  brutish face with small red eyes and a huge roaring mouth crowded with long fangs; three or four scythe-like bone-pale claws on
  each hand, as long as the forearms. The behemoth tan-brown; the ancient behemoth pale grey with grey-white fur, a bone spike
  ridge, longer fangs and claws, and no chains, shackles or metal.
- **Regenerate**: Stronghold sheet T9.

### ADR-394: The kappa shaman as a turtle-like toad without a necklace (owner, ADR-365, 2026-11-28)
**Status**: accepted. Asset prompts only; no rule or format change. Supersedes ADR-365's kappa shaman that keeps the base's face and
build.

- **Owner**, on Swamp Bestiary sheet W2: no necklace; the upgraded creature closer to a turtle.
- **Subjects**: the kappa stays the toad of ADR-365. The kappa shaman is larger and older and leans to the turtle: a big high-domed
  shell of ridged scutes over its whole back and sides, a turtle head on a short thick neck with a hooked horny beak, leathery scaly
  turtle skin on the neck and legs, short thick claws on the webbed feet, the same gold eyes, faint teal markings and the water jet
  from its beak; no necklace, beads, hanging shells or other jewellery.
- **Regenerate**: Swamp Bestiary sheet W2.

### ADR-395: Athletic lizardmen, no longer skinny (owner, ADR-352, 2026-11-28)
**Status**: accepted. Asset prompts only; no rule or format change. Supersedes ADR-352's skinny, wiry lizardmen.

- **Owner**, on Swamp Bestiary sheet W1: the lizardmen look too skinny.
- **Subjects**: the lizardman and the lizard warrior with a strong athletic build: a solid deep chest, broad shoulders, hard lean
  muscle on the arms and legs and a thick tail; no visible ribs or stick limbs, yet not hulking. The warrior a little broader and
  heavier; the weapons, the fish-scale armour and the shell shield stay as in ADR-352.
- **Regenerate**: Swamp Bestiary sheet W1.

### ADR-396: A yellow-brown serpent fly with exactly four wings (owner, ADR-355, 2026-11-28)
**Status**: accepted. Asset prompts only; no rule or format change. Narrows ADR-355's serpent fly.

- **Owner**, on Swamp Bestiary sheet W4, the upgrade only: 4 wings in total; the colour offset toward yellow and brown.
- **Subjects**: the serpent fly with exactly four dragonfly wings, one pair a side (the near pair one above the other, the far pair
  behind the body), never three on a side or more than four; straw-yellow, ochre and dun-brown with a little olive green, an
  ochre-brown snake tail with a pale yellow belly and faintly amber wings. The mantis unchanged.
- **Regenerate**: Swamp Bestiary sheet W4.

### ADR-397: A teal greater basilisk (owner, ADR-356, 2026-11-28)
**Status**: accepted. Asset prompts only; no rule or format change. Narrows ADR-356's greater basilisk.

- **Owner**, on Swamp Bestiary sheet W5: the upgrade's colour offset toward teal.
- **Subjects**: the greater basilisk in deep teal and blue-green scales, near-black teal on the back, a pale sea-green belly and hood
  lining; its six legs, cobra hood, stone patches and yellow-green eyes stay. The basilisk unchanged.
- **Regenerate**: Swamp Bestiary sheet W5.

### ADR-398: Gorgons with swapped hides, smooth plates on the gorgon and a teal-to-maroon chitin hide on the mighty gorgon (owner, ADR-353, 2026-11-28)
**Status**: accepted. Asset prompts only; no rule or format change. Supersedes ADR-353's gorgon hides (chitin on the gorgon,
larger, spikier green-sheened scales on the mighty gorgon).

- **Owner**, on Swamp Bestiary sheet W7: the upgraded gorgon's skin scales closer to the owner's reference; on the regenerated
  sheet, the base and upgraded skin types swapped, the upgrade a darker gradient from teal to maroon.
- **Subjects** (the plates from the owner's reference, no game named in the prompt): the gorgon's hide large, smooth, rounded plates
  fitted tightly like cobblestones or crocodile scutes, lying flat with glossy highlights and dark seams, bigger on the shoulders,
  back and flanks, banded on the legs, glossy dark olive-brown with a dull green sheen, no pointed or spiky scales. The mighty gorgon
  takes the overlapping pointed chitin scales, layered like a pine cone's, darker, shading from deep teal on the head, neck and
  shoulders to deep maroon on the hindquarters.
- **Regenerate**: Swamp Bestiary sheet W7.

### ADR-399: Great-horned-owl owlbears without moss after the owner's references (owner, 2026-11-28)
**Status**: accepted. Asset prompts only; no rule or format change. Replaces the owlbears' earlier prompt (grey-brown shoulder
feathers, the elder's moss).

- **Owner**, on Swamp Bestiary sheet W6: the owlbears closer to the owner's two references; no moss.
- **Subjects** (from the owner's references, no game named in the prompt): hunched, forward-leaning owlbears in a low prowling
  stance, one clawed forepaw raised; a great horned owl's head with a facial disc, tall ear tufts, fierce eyes and a hooked beak open
  in a screech; a shaggy bear body blending into feathers on the head and shoulders. The owlbear warm brown with a raised mantle of
  rust-orange barred feathers and orange eyes; the elder owlbear larger, near-black brown mottled tawny, a tawny-rimmed facial disc,
  yellow eyes, a white throat ruff, pale barred feathered forelegs and much longer talon claws. No moss, plants or lichen on either.
- **Regenerate**: Swamp Bestiary sheet W6.

### ADR-400: Lithe wyverns on their hind legs and wing wrists after the owner's reference (owner, ADR-353, 2026-11-28)
**Status**: accepted. Asset prompts only; no rule or format change. Narrows ADR-353's snake-like wyvern.

- **Owner**, on Swamp Bestiary sheet W8: the wyvern's body shape closer to the owner's reference; on the regenerated sheet, the
  wings flipped to point the standard way.
- **Subjects** (from the owner's reference, no game named in the prompt): a lean, lithe wyvern with a very long thin S-curved neck, a
  narrow snake head held low with a fringe of thin spines down the neck, huge raised bat wings far larger than the body, set the
  natural way round (leading edge and wrist toward the head, the fingers and trailing edge sweeping back over the hips and tail),
  crouched on two clawed hind legs and leaning on its folded wing wrists, and a very long thin whip tail curling in loops. The wyvern
  monarch the same build; the colours, horn crown and venom stinger stay.
- **Regenerate**: Swamp Bestiary sheet W8.

### ADR-401: The hydra with teal accents, the chaos hydra keeping maroon (owner, ADR-354, 2026-11-28)
**Status**: accepted. Asset prompts only; no rule or format change. Supersedes ADR-354's maroon accents on the base hydra.

- **Owner**, on Swamp Bestiary sheet W9: the base hydra without the red and maroon accents, teal instead.
- **Subjects**: the hydra dark green with a pale teal belly, teal head frills and crests and teal spine tips, no red or maroon; the
  chaos hydra keeps its maroon accents, now set against the base's teal.
- **Regenerate**: Swamp Bestiary sheet W9.

### ADR-402: A hooded faceless swamp shaman with a shell-headed staff, no cyan smoke (owner, 2026-11-28)
**Status**: accepted. Asset prompts only; no rule or format change. Replaces the shamans' earlier prompt (the swamp shaman's
lizard face and crocodile-skull staff, the cyan light and mist).

- **Owner**, on Swamp Bestiary sheet W10: no cyan smoke; the base creature's face hidden and its staff head changed.
- **Subjects**: the swamp shaman's face hidden in a deep reed-and-moss hood, only shadow inside; its driftwood staff headed by a fork
  of twisted roots clasping a large pale spiral shell, no skull; the raised hand empty. The witch doctor keeps its mask, collar and
  bone bowl, carries the same shell-headed staff, and has no smoke or mist from the bowl or anywhere, no glow but its eyes.
- **Regenerate**: Swamp Bestiary sheet W10.

### ADR-403: Conflux creatures without floating stone and bronze fragments (owner, ADR-320, 2026-11-28)
**Status**: accepted. Asset prompts only; no rule or format change. Supersedes the floating fragments in the Conflux creature
prompts' faction line.

- **Owner**, on a Conflux elemental sheet: no flying junk around any of the elementals.
- **Subjects**: the Conflux faction line on every creature sheet (C1–C7) drops the weathered stone and old green bronze fragments
  floating around each creature and asks for nothing in the air beside it: no stone, bronze pieces, ruins, rocks or debris. The
  wisp keeps its own bronze rune fragments and the worldwatcher its rune bands, which are part of those creatures.
- **Regenerate**: Conflux sheets C1–C7.

### ADR-404: A legless earth spirit rising from a soil mound, both earth creatures sturdy and less humanoid (owner, ADR-357, 2026-11-28)
**Status**: accepted. Asset prompts only; no rule or format change. Narrows ADR-357's earth spirit and earth elemental.

- **Owner**, on Conflux sheet C3: the base creature without legs; both a bit skinnier; on the regenerated sheets, both bodies less
  humanoid, then both slightly thicker, the hands not hanging so low, the upgrade slightly darker.
- **Subjects**: neither shaped like a person: lumpy, uneven, crumbling masses of soil and clay with no human anatomy (no muscles,
  ribs, necks or smooth skin), a shapeless lump for a head sunk into the shoulders with no face, thick crude arms bent at the elbow
  and held forward and a little raised, ending in shapeless clods at about waist height, no fingers. Both of a sturdy medium build,
  neither lean nor massive (the leaner build first asked for came out too thin). The earth spirit has no legs or feet, its body
  tapering below the waist into a mound of loose soil as if rising from the earth; the earth elemental a little thicker and a shade
  darker, on two short shapeless pillars of earth with no knees, feet or toes. Soil and clay, not stone, as in ADR-357.
- **Regenerate**: Conflux sheet C3.

### ADR-405: A denser, filled-in air spirit and a narrow, legless, funnel-tailed storm elemental (owner, ADR-359, 2026-11-28)
**Status**: accepted. Asset prompts only; no rule or format change. Supersedes ADR-359's mostly see-through air spirit.

- **Owner**, on Conflux sheet C1: the air elemental less hollow; on the regenerated sheets, no legs on the upgraded creature, then the
  storm elemental too wide, its lower part to narrow down like the air elemental's, and slightly less rain.
- **Subjects**: the air spirit stays small, slender, white and silver with a white crystal, but its funnel, upper body, arms and head
  are dense, tightly wound bands of wind and mist with no holes or gaps, see-through only at the thinnest outer wisps; the dust and
  dry leaves caught in it go, as ADR-403 cleared the floating fragments. The storm elemental is tall rather than wide, its shoulders
  only moderately broad, no anvil spread: a small cloud head low on the shoulders, long cloud arms close to its sides with clawed
  hands, and no legs or feet, the body narrowing below the chest into a long twisting funnel of dark cloud like the air spirit's; a
  light rain of a few thin streaks, not a curtain.
- **Regenerate**: Conflux sheet C1.

### ADR-406: Psychic and magic elementals as hooded and helmed cloaked figures after the owner's references (owner, ADR-358, 2026-11-28)
**Status**: accepted. Asset prompts only; no rule or format change. Supersedes ADR-358's muscular legless figures of violet and
rainbow energy; the Conflux "no cloth" rule yields here to the cloaks and robes that are part of these two.

- **Owner**, on Conflux sheet C5: both closer to the owner's reference screenshots of the classic equivalents.
- **Subjects** (from the owner's references, no game named in the prompt): tall, still, upright cloaked figures with no arms showing
  and robes reaching the ground. The psychic elemental a deep crimson hood and short red mantle over a long charcoal-black robe, a
  faceless head veiled in fine glowing red mesh, a faint violet crystal at the chest; the magic elemental a domed polished silver
  helm with a latticed grille, a long bright crimson cloak lined deep red over a dark slate-blue robe, a rainbow crystal at the
  chest. No crackling energy, swirling tails or auras.
- **Regenerate**: Conflux sheet C5.

### ADR-408: A darker, higher-contrast black dragon (owner, 2026-11-28)
**Status**: accepted. Asset prompts only; no rule or format change. Replaces the black dragon's dull obsidian scales.

- **Owner**, on Dragon Utopia sheet U5: the dragons darker, yet with higher contrast.
- **Subjects**: the black dragon (both takes) deep near-black, the darkest figure on the sheet, glossy like wet obsidian: crisp
  bright cold-grey highlights on every scale, spine, horn and claw edge against inky shadows, a thin cool rim light along the back,
  wings and tail, near-black wing membranes with lit edges, no flat grey areas; the faint violet-black void in its jaws stays.
- **Regenerate**: Dragon Utopia sheet U5.

### ADR-409: A wingless, four-legged dragonyte and a dark purple faerie dragon (owner, 2026-11-28)
**Status**: accepted. Asset prompts only; no rule or format change. Replaces the dragon-headed humanoid dragonyte with its axe and
the gold and teal faerie dragon.

- **Owner**, on Dragon Utopia sheet U2: the faerie dragon dark purple; the dragonyte not humanoid, a dragon without wings.
- **Subjects**: the dragonyte a heavy, low wingless drake on four thick clawed legs, a long neck and heavy tail, a broad horned head,
  granite-grey scales and a ridge of blade-like dorsal plates (for its Cleave), no wings, weapon, clothing or armour, never upright;
  the faerie dragon small with butterfly wings, deep dark purple scales and dark violet wings with plum-black veins and faint lilac
  eye-spots, violet-white sparks on its whiskers, no gold or teal.
- **Regenerate**: Dragon Utopia sheet U2.

### ADR-415: A terrain picture repeats every 8 tiles on the adventure map (owner, ADR-212, ADR-244, 2026-11-29)
**Status**: implemented (2026-11-29); the prompts' 30 m scale superseded by ADR-458. View only: no rule, save, map format or LAN change.

- **Owner**: one terrain picture over 16 × 16 tiles looked too coarse; it should look smaller and more detailed.
- **Scale**: on the adventure map one repeat of a terrain's picture covers 8 × 8 tiles (16 × 16 squares of the ground mesh), was 16 ×
  16 (`TilesPerTextureRepeat`, the splat's `uv_scale` 0.125). Each tile shows about 128 px of the 1024 px layer.
- **The pictures**: stay as they are: painted as about 30 × 30 m of ground (ADR-244), they now show over about 16 m, so plants and
  stones look half as large next to heroes and objects. The prompts keep the 30 m scale.
- **Unchanged**: the repeat stays hidden by the variation cells 7 tiles wide (ADR-212), now a little smaller than one repeat; the
  borders' blend and the battlefield's ground (one repeat over 4 units).

### ADR-421: Two icon looks, coloured and aluminium, chosen per icon, with an Icons and a Cursors setting; the icon files by scope, look and area (owner, ADR-312, 2026-11-29)
**Status**: accepted (2026-11-29); supersedes in part ADR-312 (every icon in aluminium); superseded in part by ADR-423 (paired sheets) and ADR-700 (icon finishes).
Built: the settings, the loaders and the files' folders; the coloured and aluminium takes still to draw come from icon-prompts.md, which
the owner regenerates whole.

- **Owner**: both kinds of icons are wanted, with a setting to switch; resources, every skill (the magic schools too), the war machines,
  every spell and artifact stay coloured; small icons and the confirmation, button and close icons are always aluminium; action buttons
  and the main hero stats are either, by the setting. The owner chose each icon's look in a table of every icon (the map editor's out of
  scope): the war machines, the hero's condition, the battle stack panel's numbers, the difficulty pieces, the map's marks, the faction
  charges and the cursors were set to both as well, the paper doll's figure to aluminium.
- **Looks**: an icon is **coloured** (painted realistically in colour), **aluminium** (ADR-312) or **both**. Always coloured: resources,
  skills, magic schools, spells, artifacts, faction crests. Always aluminium: buttons, the replay bar, the army and artifact buttons, the
  artifact slots' glyphs, the paper doll's figure, the small view icons, the map editor's icons. Both: the map's and the battle's action
  buttons, the hero's stats and condition, the stack panel's numbers, difficulty, the map's marks, war machines, the faction charges, and
  the cursors.
- **Settings**: **Icons** and **Cursors**, each Aluminium (the default, today's look) or Coloured, on the game's "Settings" tab, kept in
  `settings.json` with the interface settings (`InterfaceSettings.Icons`, `.Cursors`, `IconStyle`). The cursors change at once; screens
  already built keep their icons until built again. The map editor shows the default looks.
- **Same shape**: an icon drawn both ways has the same subject, pose and outline in both takes; only the finish differs. icon-prompts.md
  gives each such sheet a coloured twin with the same cells. **Attack** becomes a double-headed axe; the crossed swords that were attack's
  are **damage** (min–max).
- **Files** (`textures/ui/icons/`): `<scope>/<look>/<area>/<name>.png`, scope `common` (both apps use it), `game` or `editor` (no look
  level); look `colour`, `alu`, or `both/colour` and `both/alu`; area by meaning (`resources`, `hero`, `battle`, `buttons`, …). Names are
  unique across the tree. Cursors: `textures/ui/cursors/<colour|alu>/`. The resources, skills, machines, spells, artifacts, stats and
  heraldry folders are gone; their credits are in `icons/CREDITS.md`.
- **Code**: `EternalWars.Godot.Shared.Art.IconLibrary` finds a file by name (`IconPlaces` maps each name to its folder) in the chosen
  look, or in the other while that take is missing; changing a look raises `StyleChanged` and the loaders drop their cached pictures.
  `UiIcons`, `HeroIcons`, `ResourceIcons`, `SpellIcons`, `DifficultyIcons`, `Heraldry`, `ArtifactTile`, `PaperDoll`, the town's banners
  and `GameCursors` load through it.

### ADR-423: Icon sheets of four; an icon drawn both ways on one paired sheet; one detail rule per icon group (owner, ADR-421, 2026-11-29)
**Status**: accepted (2026-11-29); supersedes in part ADR-421 (a coloured twin sheet for each sheet drawn both ways). Built: icon-prompts.md,
cursor-prompts.md and spell-icon-prompts.md rewritten to it; most groups generated and cut (the roadmap lists the rest).

- **Owner**: every sheet holds four icons (2 × 2), the coloured and aluminium takes may share a sheet, and the icons of one group (all the
  action buttons) get one level of detail and one style. The icons drawn so far showed why: within the action buttons a painted hero
  bust beside three plain bars; among the skills a landscape and a face beside single objects; twin sheets drawn apart gave one icon a
  different shape in each look.
- **Sheets**: 2 × 2 at 1024 × 1024, one 512 px cell an icon. A **coloured** or an **aluminium** sheet has four icons in one look; a
  **paired** sheet has two icons, each column one icon, the top row its coloured take, the bottom row its aluminium take (the charges:
  the white mask above). Every icon drawn both ways and every cursor is on a paired sheet, so its two takes keep one silhouette (and, for
  a cursor, one hotspot). Spells are square paintings, two sheets a school.
- **Groups and detail rules**: icons the game shows together form a group (action buttons, stats, marks, war machines, difficulty,
  charges, resources, skills, magic schools, crests, buttons, army and artifact buttons; the cursors; the spells). A group has one style
  paragraph and one detail rule (how much of the cell the subject fills, how many small details it carries, what it may not have: ground,
  a second object, a face), both repeated word for word in each of its prompts; its subjects are rewritten to the rule (the hero a helm,
  Pathfinding a signpost, Warcry the war horn, surrender a sword with a cloth).
- **Ids**: sheets are named by group (`ACT-1`, `STA-3`, `CUR-8`, `SPL-12`), not numbered across the file; code and docs cite a group by
  its section name.

### ADR-426: Road, river and environment prompts as one ready block a strip, a model or a material (owner, ADR-249, 2026-11-29)
**Status**: accepted (2026-11-29); supersedes in part ADR-249 (a lead and an item for scenery per ground family). Built:
road-river-prompts.md and environment-prompts.md rewritten to it.

- **Owner**: the road, river and scenery prompts took too many steps to put together; they should read like the other prompt files.
- **One block a file**: every road and river strip, bridge, scenery model (one per scenery row and ground family), battle obstacle (one
  per kind and family), debris piece and material has one complete prompt block under its file name: the old lead and item joined word
  for word. One negative for each kind of prompt (`PATH-NEG`, `BRIDGE-NEG`, `ENV-NEG`, `MAT-NEG`).
- **Families** stay: a table gives each family's grounds and the look words its blocks carry; each scenery heading gives the footprint.
- **Ground clutter** (`tufts`, `pebbles`, `flowers`, `reeds`, `bones`): the blocks also ask for light neutral colours, since the game
  tints each piece to its ground (ADR-425).
- **Cost**: the environment file holds 220 prompt blocks; a change to the style sentences or a family's look is made in every block that
  has it. The terrain and town-model files keep their lead and item (ADR-249).

### ADR-428: Roads and rivers as textured strips along their links, with an optional round joint over bends, forks and ends (owner, ADR-245, ADR-426, 2026-11-29)
**Status**: implemented (2026-11-29). The owner's seven strips and seven joints (three roads, four rivers) in `textures/paths/`; the
bridges are prompts only.

- **Owner**: apply the generated road and river textures; add prompts for whatever turns and twists need.
- **Links** (`PathLinks`, Core): a tile with a road links to every orthogonal neighbour with one, and to a diagonal neighbour only when
  neither tile between them has one: a staircase of diagonal steps is drawn diagonal, a corner of three tiles as an L, never a triangle.
  Any two kinds link. Rivers alike. Drawing only.
- **Strips** (`PathStrips`, replacing the flat plates): from each tile's centre a piece of the kind's strip runs to the edge or corner
  toward each link, lying on the ground's surface. The picture runs along a line fixed in the world for each of the four directions, so a
  straight stretch shows it unbroken; at a bend, a fork, an end or a lone tile the pieces reach half a strip past the centre to close the
  corner. A road is 0.65 of a tile wide, a river a whole tile; the picture repeats along the path at its own proportions (each strip cut
  to its visible width and scaled to 512 px wide). Alpha-blended, rivers under roads (a road over a river reads as a bridge), both before
  the fog and the overlays; the lava glows from its own picture. Meshes per 32-tile square; a painted or reshaped tile rebuilds only the
  squares it and its neighbours are in. A kind without its file keeps its flat colour.
- **Joints** (prompts, `<strip>_joint.png`): a round patch with no direction, drawn as wide as the strip over the centre of every tile
  that is not a straight stretch, used as soon as its file exists; until then the pieces overlap and an end is cut square. No turn or
  fork textures are needed beyond that.

### ADR-429: Scenery drawn as its models, one per row and ground family, the nearest family standing in (owner, ADR-416, ADR-425, ADR-426, 2026-11-29)
**Status**: implemented (2026-11-29); its trees, forests and dead trees superseded by ADR-554 (the rocks stay). The owner's 24 rock models in `models/scenery/` (small: every family but fire; medium and large:
green, cold, dry, fire, deep, rock; huge: green, dry, fire, deep, rock) and 8 dead trees (pair and stand: cold, dry, wet, dead); the
other rows keep their boxes. With the dead trees (4,500–19,000 triangles a piece, over the prompts' budget) and the ground at 3 × 3
(ADR-430) the dense map's editor runs near its budgets: idle 115–117 fps, painting 58–64 fps, opening 2.6–3.3 s.

- **Owner**: apply the generated scenery models.
- **Families** (`SceneryFamilies`, Core): the environment prompts' eight (green, cold, dry, wet, dead, fire, deep, rock), each ground in
  one (water with the wet, the impassable rock with the rock). A piece takes the family most of its blocked cells' ground is in, read
  again when the editor paints under it. Drawing only.
- **Models** (`SceneryModels`): `models/scenery/scenery_<kind>_<size>_<family>.glb` (`scenery.rock.small` on snow →
  `scenery_rock_small_cold.glb`). A family not drawn for the row shows the nearest drawn one (each family's three nearest looks, then the
  rest in the prompts' order: a small rock on lava is the dry one until a fire one exists); a row with none keeps its stand-in boxes, as
  does the editor's object browser (its pictures stay the stand-ins').
- **Placing**: centred on the footprint's box, on the lowest ground of its blocked cells, never larger than the footprint as drawn, turned
  and mirrored as the piece lies (a mirror is skipped for a shape that is its own mirror image). A shape a quarter turn (or a half) keeps
  is turned further by its tile, so the same rock does not stand alike everywhere.
- **Drawing**: each mesh of a model is instanced per 32-tile square, as the boxes are (ADR-425), with Godot's own levels of detail. The
  dense 192 × 192 map (19,674 scenery pieces) still meets every editor budget: idle 128–145 fps (160 with boxes), painting 77–84 fps,
  opening 2.4–2.8 s.
- **Files**: a model keeps its geometry and materials; its pictures are split out beside it (`models/scenery/textures/`, at most 1024 px
  as the prompts ask, one file for a picture two models share), imported compressed with mipmaps, the normal maps as normal maps.

### ADR-430: Each ground tile is drawn as 3 × 3 squares (owner, ADR-209, 2026-11-29)
**Status**: implemented (2026-11-29). Rendering only: no rule, save, map format or LAN change. Changes ADR-209's mesh.

- **Owner**: smoother terrain; the textures' size stays as it is.
- **The mesh** (`AdventureMapView.Subdivisions` 3): every tile is 3 × 3 squares of four triangles to the square's centre, 36 triangles a
  tile (16 before), on the same smooth surface (`ReliefSurface`); the chunks and the apron alike. The tile's centre is still a vertex (the
  middle square's centre), so what `MapSpace.ToGround` stands on the ground meets the mesh exactly there.
- **Textures**: unchanged. The splat shader reads world space (one repeat every 8 tiles, ADR-415), not the mesh, so a denser mesh shows
  the same picture at the same size.
- **Cost** (the editor, the dense 192 × 192 map, 2 × 2 → 3 × 3): opening 2.4–2.8 → 2.7–3.1 s (budget 3 s; about +250 ms of ground),
  painting 73–81 → 67–72 fps, idle 134–143 → 126–134 fps.

### ADR-433: Heroes shown by their portraits: a table of the town's heroes on the new-game screen, the army rows' frames, the town bar two rows tall (owner, ADR-225, ADR-294, ADR-407, 2026-11-29)
**Status**: implemented (2026-11-29). View only: no rule, save, map format or LAN change.

- **Owner**: the new-game screen's hero list as a table of portraits, four a row, split by class; on the town screen the Garrison and
  Visiting labels go, the frames show the hero's portrait (a stand-in icon without a hero), and buttons move to the right so the bar is
  lower.
- **Hero picker** (`HeroPicker`, a random map's player row): the chosen hero's portrait and name, or "Random"; a click opens the town's heroes
  as portraits with their names, the mages then the warriors under their headings, four a row (a faction's eight and eight make 4 × 4), and
  Random under them. Greyed until a town is picked, as before.
- **Army rows** (`ArmyBar`, the town, hero and exchange screens): the hero's frame shows its portrait (the lettered stand-in while it has
  none) in place of its name; an empty frame a dimmed hero icon. The rows have no caption.
- **Town bar**: the garrison over the visiting hero, the action strip beside them in two columns of four (`ArmyActionStrip.InColumns`), then
  Upgrade all, Swap, Exchange and the garrison hero's button (into the garrison, lead out or swap) in one column: the bar is as tall as the
  two rows.
- **Tavern cards** (`TavernCard`, owner's later ask): each card opens with the hero's portrait (a returning hero's own, the lettered stand-in
  while it has none), its name beside it and, under the name, the faction's crest before its class and faction, in place of the crest and
  name.

### ADR-435: Stats shown as their icons; the town's quick buttons greyed until their building stands (owner, ADR-154, ADR-294, ADR-314, 2026-11-29)
**Status**: implemented (2026-11-29). View only: no rule, save, map format or LAN change; the information sheets keep their words.

- **Owner**: icons in place of the words Attack, Damage and the others; the town's quick buttons off while their building is not built.
- **Stat icons**: the battle stack panel's icons (ADR-314) and the hero stats' stand for Attack, Defense, Spell Power, Knowledge, Mana,
  Morale, Luck, Damage, Health, Speed, Initiative and Shots (`HeroIcons.Stat(name)`). An information window's line of numbers (its parts
  three spaces apart, "Attack 3   Defense 2   Damage 1–2") shows each stat as its icon before the value and the other parts in words
  (`HeroIcons.StatLine`); so do the creature card (recruitment) and the tavern card's hero stats. A stat whose icon file is missing keeps
  its name.
- **Town quick buttons**: the Mage guild (or the war lodge), the Tavern, the Marketplace, the Blacksmith, the Fort and the Caravan are greyed
  while the town has not built that building, the reason as the tooltip ("… has no tavern yet: build it in the Hall", or that the town
  cannot build one); their key shows the reason on the status line. The Hall and Recruitment always open; a building is still built from
  the Hall.

<a id="adr-437-map-objects-drawn-as-their-own-models-objectidglb-one-for-every-ground-the-owners-16-pickups-in-owner-adr-429-2026-11-30"></a>
### ADR-437: Map objects drawn as their own models, object_<id>.glb, one for every ground; the owner's 16 pickups in (owner, ADR-429, 2026-11-30)
**Status**: implemented (2026-11-30). View only: no rule, save, map format or LAN change.

- **Owner**: the 16 pickup models from [map-object-prompts.md](../../docs/content/prompts/map-object-prompts.md) used on the map: the six
  resource piles, the treasure chest, the Mage's chest, Pandora's box, the three artifact tiers, the campfire, the supply crates, the
  traveler's wagon and the corpse.
- **Lookup** (`SceneryModels.FindObject`): an object other than scenery is drawn as `models/objects/object_<id>.glb` when the file is
  there, the definition's id with its dots as underscores (`pile.gold` → `object_pile_gold.glb`), the same model on every ground (no
  ground families); without one it keeps its boxes. Drawn like the scenery's models (ADR-429): instanced per mesh and 32-tile square,
  centred on its footprint, made no larger than it, turned as the object lies and, for a one-tile object, a quarter turn more by its tile.
  A footprint without a blocked cell (a pile is all entrance) stands on its own tiles' lowest ground.
- **Robust**: a file that is there but fails to load (not imported in this app yet) keeps the boxes, as a missing one does.
- **Pictures**: taken out of the files into `models/objects/textures/` as `object_<material>.png` (256 px), one file for a picture several
  models share (wood, iron, forged iron, antique gold, rope and others): 47 pictures for the 16 models.
- **Cost**: 850–30,400 triangles a model (Pandora's box 30,400, the corpse 29,800, the major artifact 20,100, the relic 17,200, the wagon
  16,100, gold 13,400: most over the prompts' 3000), about 120 materials in all; 1,778 of these objects on the dense 192 map. Its editor
  with and without the models, run in turn: painting alike (60–61 against 59–63 fps), idle lower (106–114 against 131–152 fps), opening
  longer (3.4–4.4 against 2.9–3.1 s, over the 3 s budget). Fewer triangles and shared materials (one atlas a group) would win it back.
- **Known**: the mercury flasks' glass uses `KHR_materials_transmission`, which Godot's importer leaves out: the flasks draw opaque white.
  The editor's object browser still shows the boxes' thumbnails.


### ADR-441: Environment prompts one file a category; walkable ground clutter prompts per terrain (owner, ADR-425, ADR-426, 2026-11-30)
**Status**: accepted (2026-11-30); changes ADR-426 for the ground clutter. Built: the prompt files. The terrain pieces are prompts only:
the view still places ADR-425's five kinds as placeholder shapes. Its vegetation pieces superseded by ADR-554 (the nature packs' plants).

- **Owner**: prompts for walkable terrain clutter; the scenery prompts split by category, the one file having grown too large (2450
  lines, 220 blocks).
- **Split**: `environment-prompts.md` keeps what every block shares (files, use, negatives, families, output, after generating); the
  blocks moved word for word into `environment/` (rocks, plants, water and ground, ruins and bones, large scenery, battle obstacles,
  ground clutter, scatter props, materials), as the creature portraits are split by faction.
- **Ground clutter apart from scenery**: its own style sentences (part of the ground, never an obstacle or an item to pick up), four size
  sentences (within 0.3 × 0.3 units, so `GroundClutter`'s spread and largest size keep a piece on its tile; 0.08 / 0.2 / 0.3 / 0.5 tall)
  and `CLUTTER-NEG` (no gold, gems, crystals or glow: resources and treasure are objects). 50–300 triangles, no shadows, no front.
- **Pieces**: the five shared kinds keep their subjects and the tint (now `clutter_<id>.glb`, were `scatter_<id>.glb`); each of the 16
  walkable terrains with clutter gets three or four pieces of its own in its natural colour, made for its texture's look
  (`clutter_<terrain>_<piece>.glb`, 54 in all), stones only where the texture has them.
- **Proposed, not built**: a terrain's pieces join its kinds in `GroundClutter.Look`, taking most of the shared pieces' share there (the
  pebbles above all on the stone-free grounds); models in `models/clutter/`.

### ADR-453: Code health Phase 4: the question card by one builder per decision with Core's words; the object panel's refusals and texts from Core (ADR-170, ADR-438, 2026-11-30)
**Status**: implemented (2026-11-30), Phase 4 of the [code health plan](../../docs/papers/code-health-plan-2026-11-29.md) (S7, part). Two buttons follow their command's refusal
(below); otherwise no behaviour change.

- **Builders**: `DecisionPanel`'s switch is one `IDecisionBuilder` per decision type (`Godot.UI/Hud/Decisions`, a table by type), each
  filling a `DecisionCard` (prompt, answers, closing button). Every prompt and answer word is Core's `DecisionText`, beside the decisions.
  `Refresh` 156 lines (complexity 38) → 25 (9). The once-a-frame refresh was already ADR-438's.
- **Refusals**: `ObjectShopRules.Check*` says why a hill fort upgrade, factory machine, merchant artifact, refugee recruit, map tavern
  hire, garrison owner or stack move, or school lesson is refused; the commands refuse through it with the same words, and the panel
  disables a button it refuses. A garrison's Leave is disabled when the garrison has no slot for the stack, and a map tavern's hire button
  gives the price refusal as its tooltip (both refused on press before).
- **Texts**: `ObjectShopText` holds the panel's words; rule values come from the rules (`HillFortRules.MaxTier`, `CostPercent`).
- **Left**: the altar's buttons stay enabled where the command refuses (an owner question); the panel still refreshes on each event.
- **Checked**: tests pin every prompt, refusal and text and that each command refuses with the panel's words; the golden set identical;
  17 smoke scenarios, one new (`game-object-services`: hill fort, factory, map tavern, garrison, chest, deposit, a dialogue filling a full
  army).
- **Review**: the hill fort's price is worked out from `CostPercent` too, so the text and the price cannot part.

### ADR-454: Code health Phase 4: the new-game screen in parts; its LAN lobby sends on the controls' signals (ADR-192, ADR-366, 2026-11-30)
**Status**: implemented (2026-11-30), Phase 4 of the [code health plan](../../docs/papers/code-health-plan-2026-11-29.md) (S7, part). No behaviour change but the colour names
(below).

- **Parts**: `NewGameScreen` keeps the layout, the chosen map's details and the start; plain classes own their controls: `MapList`,
  `PlayerTable`, `ScenarioForm` (a hand-made map's players), `RandomMapForm` with `RandomPlayerRow`, `TournamentLengthRow`,
  `GameOptionsForm`, `SeatControllers`; the choice records are in `MapChoices.cs`. 1,550 → 651 lines over the two files, 69 → 25 fields.
- **Lobby on signals**: the 0.25 s poll is gone. Every control the lobby's setup reads raises the change by its own signal; settings set
  in code change inside flows that already raise it. The change is sent once a frame (`CallDeferred`) and only when the setup's text
  differs from the last sent; it now includes the colours' names, so a colour swap reaches the joined players. What comes back only
  rewrites the Joined labels, so nothing echoes.
- **Left**: the per-map preview cost on selection (P27).
- **Checked**: lobby and LAN tests; 14 smoke scenarios; a two-process LAN lobby in Godot (the client follows the host's map, settings,
  seats and tournament length; the client's seat and chat reach the host).
- **Seat names**: a hand-made map's seat whose colour differs from its place shows its colour's name in the lobby's
  joined text and messages, as a random map's already did.

### ADR-455: Code health Phase 4: the template editor and the adventure HUD as compositions of parts (ADR-247, ADR-438, 2026-11-30)
**Status**: implemented (2026-11-30), Phase 4 of the [code health plan](../../docs/papers/code-health-plan-2026-11-29.md) (S7, part). No behaviour change.

- **Template editor**: `TemplateEditorPanel` (1,537 lines over two files → 169) builds the same tree from parts in `Editor/Template/`:
  `TemplateTopRow`, `TemplateGraphTools`, `TemplateViews` with `TemplateSeedsTab`, `TemplateInspector` with `ZoneInspector`,
  `ConnectionInspector` and `TemplateSettingsInspector` on a `TemplateInspectorForm`, `TemplateGraphEdits` (the selection's edits and
  the clipboard), `ZonePresetMenus`. Generate's and the batch's workers hand results back through one `WorkerInbox` that `TemplateViews`
  drains each frame; the Seeds tab stops its batch when freed. Largest method complexity 45 → 16.
- **HUD**: `AdventureHud` (974 → 568 lines, 31 → 16 fields) keeps its public members, the dim, the hover card, the selected hero's card
  and army, End turn and `_Input` (so input order is unchanged), and composes `AdventureMinimap`, `AdventureActionButtons`,
  `EndTurnQuestionPanel`, `AdventureScreenLayer` (every full-screen panel and the spell book; the screens' properties read through it) and
  `GameFlowStatus`. P18's shared hero-display events were already in place (ADR-438).
- **Left**: `AdventureHudLayout`; the `--hero-screen` switch until ADR-407 is done.
- **Checked**: 33 smoke scenarios before and after (differences only from the template editor's random seed, the pointer and shimmer).
- **Review**: the template inspector's rebuild is `Rebuild` (a `Show` hid `CanvasItem.Show`).

### ADR-456: Code health Phase 4: the town scene in parts; one base for the map cameras and one camera math (ADR-260, ADR-297, ADR-302, 2026-11-30)
**Status**: implemented (2026-11-30), Phase 4 of the [code health plan](../../docs/papers/code-health-plan-2026-11-29.md) (S7, part). No behaviour change.

- **Town scene**: `TownScene3D` (1,043 → 558 lines, 35 → 12 fields) keeps its public members and composes `TownLayoutLoader` (the
  background loads, ADR-306), `TownLayout` (plots, hero shot, clip planes, pivot), `TownSky`, `TownCamera` (a child camera the scene's
  `_Process` advances, ADR-302), `TownHover` (ADR-304) and `ConstructionScene` (the rising building, the Capitol's homes, the dust).
- **Cameras**: `MapCamera` is the base of `StrategyCamera` and `EditorCamera`: focus, distance, yaw, pan and turn, the held keys and the
  typing guard, the ground under the screen, the tilted placement (134 shared lines once). Each keeps its distances, tilt range and wheel;
  the editor's its middle drag, framing and top-down view. `CameraOrbit` is the math all cameras share: the tilted orbit (the battle
  camera too), tilt by distance, the town camera's turn and ease, the ground under a point. The town camera is not a `MapCamera` (it turns
  an authored shot and zooms by its lens). The math stays in Godot: Core has no 3D vectors.
- **Checked**: 24 smoke scenarios before and after, two new (`game-map-camera`, `game-battle-zoom`); differences only from shimmer, dust
  particles, overlay timings and the real pointer (a re-run of `editor-camera` matches exactly).

### ADR-458: Ground textures painted as 120 m of ground, the surface only: no scattered flowers, leaves or stones (owner, ADR-244, ADR-415, ADR-441, 2026-11-30)
**Status**: accepted (2026-11-30); supersedes ADR-244's 30 m scale and ADR-415's "the prompts keep the 30 m scale"; the battlefield's
12 m superseded by ADR-473 (one texture for both). Art direction for the
terrain textures only; no code, rule or format change. The prompts are in
[terrain-texture-prompts.md](../../docs/content/prompts/terrain-texture-prompts.md).

- **Owner**: a grass texture generated as 120 × 120 m looked more fitting than the 30 m one, which showed flowers, pebbles and leaves
  as distinct specks; the textures should lose that clutter.
- **Scale**: one adventure-map texture is painted as about **120 × 120 m** of ground (`MAP-LEAD`). It still repeats every 8 tiles
  (ADR-415), so the ground reads as a fine, even grain next to heroes and objects; its structure is in patches and drifts several
  metres wide. The battlefield keeps about 12 × 12 m.
- **The surface only**: no scattered flowers, loose leaves, single stones, twigs, shells, bones, logs or bubbles in any terrain's
  block; `TERRAIN-NEG` names them. Such details are the ground clutter models' job (ADR-441). On the stony grounds (rough, rocky
  ground, rock, beach, highlands) the stones are the surface itself, packed into one material.
- **Even** (owner, on the first 120 m takes: wave-like bands on the grass, large orange streaks on the wasteland, big blotches on the
  forest floor): a texture has the same density and tone everywhere, its variation in small soft patches spread evenly; `MAP-LEAD`
  says so and `TERRAIN-NEG` names waves, streaks, swirls and large blotches (left out for sand and snow, whose ripples are their
  signature). Large-scale variation is the splat's job (ADR-212).
- **Forest floor in decayed-leaf brown** (owner: too red): tawny, umber and warm hazel with a little muted copper, not russet, orange
  and dark red; the bright moss keeps it apart from dirt's chocolate mud.
- **Dirt as fertile soil** (owner: the wet take read as red mud): generic dark fertile loam in deep coffee brown, only just moist
  and matte, crumbly and even; no mud, puddles, ruts or red clay. Forest floor's lighter tawny leaves and bright moss keep the two
  apart. Its ground clutter follows (clods dry and crumbly, a molehill in place of the puddle). This changes ADR-244's "dirt is wet
  churned mud".
- **Cursed lands in Necropolis' grey** (owner: drop the purple, follow the town's art, near black to grey with cyan only as magic):
  charcoal-black dead soil under pale grey ash with mats of withered black-grey grass, nearly colourless, neutral not blue; no purple,
  lilac or green mould (the art's "no green-and-purple Halloween colours"), no glow or cyan on the ground. The one exception to the
  saturated-colour rule; `TERRAIN-NEG`'s "dull, desaturated, greyish cast" is left out for it. Its ground clutter and the `dead`
  scenery family (18 blocks) follow: charcoal-black stone and wood, pale grey ash, dead grey lichen, bone splinters.
- **Highlands as deep moorland turf** (owner: far too purple, uneven, details too large; then a reference picture of even dark turf):
  an even, dense turf in cool bottle and pine green with a slight blue cast (the reference averages `#285830`, hue about 130°,
  saturation about 38 %; a take at hue 98° read too yellow) with small lighter moss cushions spread evenly; heather and grey
  stone only as a rare trace of tiny specks, no heather patches or slabs. Darker and cooler than grass, which keeps them apart.
- **Lava: obsidian, no sulphur, quieter glow** (owner): an even black basalt crust in plates with a clear network of thin glowing
  cracks (about a tenth of the area, was a fifth; a twentieth came out too faint) and a few small flat obsidian streaks flush with the
  crust, only a slight sheen (raised glossy patches read as plastic); no yellow sulphur, which also kept it
  from competing with the sulfur resource's yellow. Its ground clutter (`sulphur` now `obsidian`) and the `fire` scenery family (20
  blocks) follow.
- **Sand finer and natural** (owner: too orange, ripples too large): natural golden beige, light tan and soft honey, not orange;
  soft wind ripples a few metres apart (30 to 50 across the picture; well under a metre came out as a flat crinkled grain), evenly
  over the whole picture, no dunes or broad waves.
- **Beach as pebbles and gravel** (owner: grass-like wrack and a wavy look): an even, dry bed of small rounded pebbles and fine gravel
  in pale grey, beige and white with darker slate pebbles mixed through; no seaweed wrack, wet sand bands or curves. Wrack, driftwood
  and shells stay as its ground clutter.
- **Swamp dimmer, olive and teal** (owner: too bright, uneven): an even fine mix of dark teal-black water, olive mud and muted olive
  duckweed with a slight teal cast, small dull reed tufts; no bright lime, large mats, pools or big grass clumps. The teal follows
  Swamp Bestiary's pine green with cyan accents.
- **Rocky ground without its scorch** (owner): the one scorched patch read as a stray dark spot; the slabs are even all over.
- **Rough as limestone** (owner: the ochre take read as orange-rust): broken limestone in pale cream, buff and warm light grey, finely
  pitted by rain, chalky grit in the joints, faint grey-green lichen; value medium-bright. Angular packed pieces keep it apart from
  wasteland's flat cracked hardpan and beach's rounded shingle. Its ground clutter stones and gravel follow; the `dry` scenery family
  keeps its ochre look.
- **Regenerate**: the existing terrain set was made at 30 m and is to be regenerated from the new prompts.

### ADR-459: Code health Phase 5: theme tokens for font sizes, least sizes and dimmed colours; a ratchet test (ADR-163, ADR-250, ADR-294, 2026-12-01)
**Status**: implemented (2026-12-01), Phase 5 of the [code health plan](../../docs/papers/code-health-plan-2026-11-29.md) (theme). No picture change.

- **Font sizes**: `UiFonts` holds one scale by role, 11 to 96 (`TinySize`, `SmallSize`, `CaptionSize`, `CompactBodySize`, `BodySize`,
  `PlateNameSize`, `EmphasisSize`, `PanelTitleSize`, `ButtonGlyphSize`, `HeadingSize`, `TileMarkSize`, `DisplayNameSize`,
  `ScreenHeadingSize`, `TitleSize`, `ResultTitleSize`, `MenuTitleSize`, `TileCrossSize`). Every font-size override and drawn size in the
  UI names one (37 literals before). Close values keep their own names; unifying them is the owner's (UI-4).
- **Least sizes**: `UiSizes`, beside `UiSpacing`, names the recurring roles (38, the town, hero and inspector widths among them, out of
  `UiTheme`), and every least size goes through `UiSizes.Width` / `Height` / `Size` / `Square`, which scale by `CompactScale` in the
  editor's compact variant (`UiTheme.Compact`). `CompactScale` is 1, so the editor keeps today's sizes; changing them is one number (UI-4).
  A size one control uses stays a number at its place, through the accessor (109 lines); a widget's own measures stay its constants.
- **Colours**: `UiTheme` names the dims behind windows (`MapDim` 0.45, `WindowDim` 0.5, which replaces `DimmedCenter.Dim`) and the dimmed
  modulates, faintest first (`DimmedPlaceholder` 0.3 … `DragLabel` 0.9), the editor side bar's washes and `DimmedLocked`.
- **Ratchet**: `ThemeTokenTests` fails on a literal font size, a dimmed white or a literal least size in `src/Godot` or `src/Apps` outside
  the theme files (the style sample and Godot.Shared's `FormBuilder` excepted).
- **Left**: the 3D labels' font sizes; `EventsPanel`'s error and warning colours, which do not follow the high contrast; a control built
  before `UiTheme.Apply` takes the game's scale (harmless while `CompactScale` is 1).
- **Checked**: build, the full suite, 90 smoke scenarios before and after (differences only from tooltips, hover timing, animation,
  seeds, paths and the clock; 14 editor scenarios pixel-identical).

### ADR-460: The hero and exchange screens checked: pages that scroll when too small, the map's mirror, the controller's X and Y, a focus rim; the old screens retired (ADR-313, ADR-407, 2026-12-02)
**Status**: implemented (2026-12-02), step 5 of the [hero screen plan](../../docs/papers/hero-screen-plan.md).

- **Sizes**: each screen's page sits in a scroll box (`Screens.AddScrollingPage`) that scrolls only when the window leaves it too little
  room and follows the focus, so nothing is out of reach on a small window or at 200 %. Under 1,600 px of window width the hero screen
  takes 56 px tiles (64 above), an 8 × 2 backpack page (10 × 2), and a narrower card (330, 380 above) and tabs column (340, 480), so at
  1280 × 720 the page scrolls only up and down. Both screens are shot at 1280 × 720 and 1920 × 1080 at 100 %, and at 1920 × 1080 and
  2560 × 1440 at 200 %, each mirrored too (the `*-screen-*` smoke scenarios).
- **Mirror**: the map's mirror (ADR-313) runs the hero screen's columns (tabs, doll, portrait card) and its bottom row the other way, so
  the screen keeps the map's sides. The exchange screen keeps the hero who moved on the left either way.
- **Controller** (ADR-407's X and Y): Y opens the focused control's information window beside it and closes it again. X, and the Menu key,
  open the focused stack's or artifact's action list (`ActionMenu`): the action strip's buttons for a stack, put on or take off and give to
  the other hero for an artifact, and Information; a refused action is greyed with its reason as its tooltip. In the list A chooses, B or X
  close it. A slot or tile the keyboard or the controller focused shows a bright rim and glow, as its own box draws no focus.
  `game-hero-screen-controller` splits a stack, puts on a cape and opens and closes the windows on the controller alone.
- **LAN chat**: hidden while a town, hero or exchange screen covers its place over the map, back when the screen closes.
- **Retired**: `HeroPanel`, `ExchangePanel`, the sections only they used (the text stats, skills, artifacts, war machines and spell book) and
  `--hero-screen`. The smoke scenarios that used the old screens run on the new ones.
- **Left**: the game has no high-contrast switch (only the map editor's preferences pass it to `UiTheme.Apply`), so the screens were not
  shot in high contrast; their frames, rarity marks and drop rings follow `UiTheme.HighContrast` once the game has one. The exchange
  commands run through a LAN client in the core tests (`LanGameTests`); the two-process run in Godot is still to do.

### ADR-461: The hero screen's layout by the owner: four misc slots, the misc column and the war machines beside the doll, the army half the row, icon stats, numbers inside the bars, the preferred creature and the specialty on the portrait card (owner, ADR-407, 2026-12-02)
**Status**: implemented (2026-12-02). ADR-710 and ADR-712 supersede machine placement on the hero and exchange screens.

- **Four misc slots** (were three): a hero wears four miscellaneous artifacts, and a fifth takes off the first. The paper doll has
  thirteen places. This is a rule change with no rules version: a save or replay whose record put on a fourth misc artifact replays
  differently (the artifact is worn instead of replacing the first).
- **Doll**: the four misc places stand in a column to the left of the figure, and the war machines in a column to the right of it, on both
  screens; the hero screen's own war machines section is gone. The hero screen shows the machines in colour whatever the icons' look
  (ADR-421).
- **Bottom row**: the army with its action strip, and the backpack, each half the width. The army row there has no hero's frame (the
  card has the portrait); its seven slots share the width and stay square, the creatures' portraits filling them. The status line under
  the strip is gone: refusals and notes go to the status bar (ADR-204).
- **Portrait card**: beside the portrait, the hero's preferred creature (ADR-048) as its portrait, with the creature, its upgrade and the
  battle bonus in the tooltip and its information window on a right click; under it the specialty's icon and what it does (it leaves the
  Skills tab). Then Attack, Defense, Spell power and Knowledge as icons in a row with their values under them, and morale, luck and
  scouting as a second row. Experience, mana and movement are icons before taller bars with "current/total" inside: experience counts all
  of it out of what the next level needs ("0/1000" at level 1; at the last level the bar is full and shows the experience alone). The
  exchange screen's compact card takes the same bars.

### ADR-463: The hero screen's second round: 72 px artifacts, the close button on the resources' bar, panel padding, whole skill groups, a backpack without an idle scroll bar (owner, ADR-461, 2026-12-03)
**Status**: implemented (2026-12-03), partly superseded by ADR-689 (dismissal and formation layout). The owner reworked the hero screen (the skills onto the portrait card, the spell book as a window, the
backpack scrolling beside the doll, the heroes in a column on the right, the army under the doll) and left these notes.

- **Artifacts**: the doll's, the backpack's and the war machines' tiles are 72 px (56 on a window under 1,600 px wide), so the doll and the
  backpack fill their panel.
- **Close**: the screen's close button stands at the far end of the resources' bar above it (`ResourceTopBar.ShowClose`); the hero list
  takes its place at the top of the right-hand column.
- **Padding**: every panel of the screen is 16 px inside at the left and right and 12 px at the top and bottom (`UiSpacing.PanelSide`,
  `PanelEnd`).
- **Skills**: each group the hero has is a whole row of its three skills (`HeroSkillTable`, Core): a skill not learned yet is half visible,
  as an empty artifact place is; the group's points and each skill's text are in the tooltips and information windows. Three rows show,
  more scroll.
- **Backpack**: it shows the rows its box holds, more only as the artifacts need them (with an empty cell after them), so the scroll bar
  shows only when they do not fit.
- **Checked**: `HeroSkillTableTests`; `game-hero-screen` (the Biography tab is gone: the map's biography is in the hero's detailed
  information window, a click on the name).

### ADR-466: Placeholder figures for creatures and heroes: primitives put together by kind (owner, 2026-12-03)
**Status**: implemented (2026-12-03). Until creature and hero models exist, a battle's stacks were a capsule, a cylinder or a hovering
sphere, a map hero a capsule and a map monster a block; the owner asked for stand-ins that read better.

- **One figure per kind** (`PlaceholderFigure`, Godot.Shared/Art): primitives put together from the creature's tags and role. A humanoid
  carries a sword and a shield in the side's colour, a bow and quiver when it shoots, a staff with a glowing orb when it casts; giants
  and orcs are broader, elves and fey slimmer. Beasts stand on four legs, mounted creatures ride a horse with a lance and shield, dragons
  have a long neck, horns, glowing eyes and wings, constructs are blocks with a glowing slit, elementals floating spheres over a whirl.
  Flyers get wings swept back (they read from the strategy camera), holy creatures that are not human a halo, demons horns and a tail,
  the undead pale heads and glowing eyes, reptiles a tail. The body's colour stays the creature id's.
- **Battlefield**: the figure stands on the side's plate facing the enemy (a flyer floats over it); the body's colour is the one a hit
  flashes, the shield the side's (a control spell changes it); the count and health bar sit over its height. War machines keep their
  boxes.
- **Adventure map**: a hero is a rider in its owner's colour with a banner (a warrior with helmet, lance and shield; a mage with a pointed
  hat and staff) that turns to each step as it walks. A monster with a known creature stands as that creature's figure on its tile, larger
  for a larger creature, turned towards the viewer, its pieces batched like the other objects' boxes; a random monster keeps its block.
- **Checked**: `game-battle-3d`, `game-battle-zoom`, `game-battle-magic`, `game-adventure-intel`, `game-hire-hero`, `game-meet-by-click`.

### ADR-470: The theme's near values unified: two wrapping widths, one screen title size, one window dim; the Events tab's colours follow the high contrast (owner, UI-4, ADR-459, 2026-12-03)
**Status**: implemented (2026-12-03). The owner's answer to UI-4: the editor need not adapt to very small screens or high magnification (it is
a desktop app for medium to large screens); the rest as proposed.

- **The editor's sizes stay** (a): `UiSizes.CompactScale` stays 1; the editor's panels keep the sizes they were laid out at (ADR-250).
- **Two wrapping widths** (b): `UiSizes.DialogTextWidth` (420) for a panel's or a window's text, `MessageWidth` (520) for a screen's message.
  The dwelling, notice and end-turn texts (360) and the battle's windows (460) take 420; the game menu, the adventure intel and the play-test
  window (560) take 520. `NoteTextWidth`, `BattleTextWidth` and `WideMessageWidth` are gone.
- **One screen title size** (b): `UiFonts.TitleSize` (28) for every heading of a screen's size; the new-game screen's and the battle result's
  heading (26) and a campaign's name shown large (24) take it. `ScreenHeadingSize` and `DisplayNameSize` are gone.
- **One window dim** (b): `UiTheme.WindowDim` (0.5) also behind a question, the LAN pause card, a confirmation and a slider dialog over the map
  (`MapDim`, 0.45, is gone).
- **The Events tab** (c): its error and warning colours are the problem list's (`UiTheme.IssueError` / `IssueWarning`), so they follow the
  high contrast; without it they are the same colours as before.
- Left as they were, the proposal not naming them: the 17 / 18 name sizes, the 20 / 22 small window titles, the editor's small print, the
  seed fields, lobby chats, table windows, cards and the fades.

### ADR-473: The owner's v2 terrain textures on the map and the battlefield, 1024 px, shown as painted; tundra, stone circles and coal mine (owner, ADR-240, ADR-458, 2026-12-03)
**Status**: implemented (2026-12-03); supersedes ADR-458's "the battlefield keeps about 12 × 12 m" and ADR-240's strengths (normals
bent 2.5 times, occlusion squared). Map format v46 (three terrain codes); no other rule, save or LAN change.

- **Owner**: use the v2 texture sets on the adventure map and the battlefield; add terrains for the sets that are new; downsize the
  textures to 1024 px; the shader seemed to shift the colours.
- **One texture for both**: every terrain's picture and maps (`textures/terrain/<id>.png` with `_normal`, `_roughness`, `_ao`,
  `_height`, lava's `_emissive`) are the owner's v2 sets, painted as 120 m (ADR-458); lava's is the owner's later folded lava with
  continuous fissures (2026-12-04). They are the final terrain pictures (owner): they replace the pictures generated meanwhile on
  `main` for snow, ice, water, shallow water, swamp, sand, beach, cursed lands and rocky ground. The battlefield shows the same picture, one
  repeat over 8 × 8 cells (4 units, as before), and now reads the normal, roughness, occlusion and glow maps as well
  (`AdventureMapView.TerrainMaterial`), with the splat's strengths (`TerrainSplat.NormalStrength`, `OcclusionLightAffect`,
  `EmissionEnergy`). The prompts' `BATTLE-LEAD` (12 m) is gone; one prompt makes the texture for both.
- **1024 px files**: the sets came at 2048 px and the splat's layers are 1024 px, so the files are downsized: the edges wrapped (still
  seamless), the normal maps renormalised, the 16-bit height cut to 8 bits.
- **Shown as painted** (the colour shift): (a) the tints made for the placeholder pictures were still multiplied into the terrains'
  own pictures: lava by (0.75, 0.35, 0.25), water by (0.35, 0.55, 0.95), rock by 0.55, cursed lands by a violet (0.60, 0.50, 0.65). A
  tint now applies only to a borrowed picture (a terrain whose own is missing), and none is borrowed. (b) The splat's strengths, made
  for the faint first maps (ADR-240), bent the normals 2.5 times and squared the occlusion over the sun's light; the v2 maps are at
  full strength, so both are 1. (c) The broad lighter and darker patches are 6 % either way (`patch_strength`, was 14 %): the
  textures carry their own even variation (ADR-458).
- **Glow**: lava's `_emissive` map is a layer of a third texture array (`glow_layers`, `glow_of`), mixed by the height blend like the
  detail maps; the battlefield's material emits it (the map multiplied by white, not added to it).
- **Three new terrains**, appended to `TerrainType` (`Tundra`, `StoneCircles`, `CoalMine`; codes `t`, `o`, `m`; map format v46):
  passable, cost 150, no native town *(placeholders for the owner: a native town would also put the terrain into that town's start
  zones on random maps)*. Tundra and stone circles are of the `cold` scenery family, coal mine of `rock`; heights 12, 18 and 14
  eighths; ground clutter tufts (rust red on tundra) and pebbles, rocks drawn more often among the scenery of stone circles and coal
  mine; palette colours dark red, grey-brown and charcoal. They are not in the generator's default pools, so random maps stay as they
  were; the editor's terrain brush offers them. A tournament's neutral ground (a terrain no town is native to) may now be one of them.
- **Not done**: prompt sections for the three new terrains in
  [terrain-texture-prompts.md](../../docs/content/prompts/terrain-texture-prompts.md) (their sets came without them).

### ADR-479: Creature portraits on one scale by size class; long weapons, tails and wings may be cut; 26 sheets to regenerate (owner, 2026-12-04)
**Status**: accepted.

- **Owner**: creature portraits of one size looked different heights (Haven's and Sylvan's humanoids), and big creatures looked
  smaller than small ones, because each was fitted whole into its own cell and a long one was drawn smaller to fit.
- **Rule**: one scale for every portrait, by the creature's `size`: its body (head to feet, without weapons, wings, tails or plumes)
  338 px for Small, 430 for Medium, 496 for Large on the 512 square, the feet on one line 16 px above the bottom. What then runs past
  the edges (a spear, a lance, a tail, a wing, a dragon's hindquarters) is cut: a cut weapon keeps the sense of size. The head always
  stays whole inside the 2:3 middle. The creature prompts' framing passages and `NEG-CREATURE` say so
  ([creature-icon-prompts.md](../../docs/content/prompts/creature-icon-prompts.md)).
- **Existing portraits**: re-framed to the rule where that needs at most 1.6× enlargement (the 512 px files stay sharp at the largest
  display, 160 px, at 2× UI scale): 154 of 185. The other 31, and the four neutrals without a portrait, need their sheets
  regenerated, a base and its upgrade together: 26 sheets (Haven H6, H7; Sylvan S7, S9; Necropolis N3, N5, N7, N9, N10, N11; Inferno
  I3, I8; Dungeon D5, D7; Stronghold T4, T9; Swamp Bestiary W2, W3, W5, W6, W7; Conflux C2, C7; Dragon Utopia U2; Neutral X1, X2).
- **Cut so far** (2026-12-04, on this scale, the head top set by eye without crowns, horns, spines, staffs or lances): Sylvan S6–S8 and
  S9's fire bird (ADR-480), Necropolis N3–N11 (ghoul to lich dragon, 18 portraits; the banshee's first). The phoenix still needs its
  background removed. The wraith's smoke and the ghost dragon's mist fill their cells; the ghost and lich dragons' straight left edge
  (the sheet's cell edge) lies outside the 2:3 middle. Inferno I3 (hell hound, cerberus) and I8 (juggernaut, ravager): the hounds,
  long and low, are sized so the whole body shows (the hell hound at 0.70 of the sheet, not the height rule's 0.88) and the cerberus
  moved 48 px left so its three heads stay inside the 2:3 middle; the ravager's smoke is left out of its height. Dungeon D5 (dark and grim raider: the rider's head top, the plume and weapons left out)
  and D7 (manticore and scorpicore: from the wings' top, so the whole lion shows; the scorpicore's tail runs past the top and it is moved
  24 px left so its head stays inside the 2:3 middle).

### ADR-480: The Pegasus is ridden: an elf rider with a long-hafted sabre glaive (owner, ADR-360, ADR-479, 2026-12-04)
**Status**: implemented (2026-12-04). Prompts and creature tags only: no rule, save or LAN change.

- **Owner**: a generated Pegasus sheet came without riders; the Pegasus is not riderless: an elf rides it, with a rather long-hafted,
  sabre-like weapon.
- **Prompt** (Sylvan sheet S6): the portrait now opens with the rider (an elf on a pegasus, as the other mounted creatures open), holds
  a glaive (a pale ash haft longer than the rider is tall, a long single-edged blade curved like a sabre) and says that rider and winged
  horse are one creature; the Silver Pegasus keeps the same rider in mithril plate with a winged helm and an ornate silver glaive.
- **`NEG-CREATURE`**: "two subjects in one cell" and "two creatures in one cell" read a rider on its mount as two figures and pushed the
  rider out; they are now "two separate figures standing in one cell" and "the two icons touching or overlapping", and "a riderless
  mount where a rider is asked for" is added.
- **Tags**: both pegasi are `elf; mounted` (were `beast`), like the Dark Raider, so the placeholder figure (ADR-466) is a rider. No rule
  reads either tag.
- **No glow** (owner, on the second Pegasus sheet): the Sylvan lead's "a faint pale-green glow" and "an ancient misty forest" painted a
  pale haze round every figure, which the background cut cannot remove; the lead now says "an ancient deep forest" with no glow (every
  Sylvan sheet), and `NEG-CREATURE` adds "glow, aura, mist or haze around the figure". A glow that is the creature's own (the Moon
  Doe's spirit light, the Unicorn's shimmer, glowing eyes and tattoos) stays in its own picture's words.
- **Cut** (2026-12-04): Sylvan sheets S6, S7, S8 and S9's fire bird regenerated and cut on ADR-479's scale (Medium: the body from the
  top of the head, or the rider's head, to the feet 430 px, horns, antlers, crowns, wings and weapons left out; the feet 16 px above the
  bottom): pegasus, silver pegasus, moon doe, unicorn, treant, ancient treant, fire bird. The phoenix's background was not removed (its
  cell came out an opaque pale rectangle), so S9 needs its right cell cut out again or regenerating; its old portrait stays.

### ADR-481: The tavern's portraits and the picked hero's sheet; the hero screen's formation as radio buttons (owner, ADR-296, ADR-407, 2026-12-05)
**Status**: implemented (2026-12-05). ADR-692 supersedes the formation controls only.

- **Tavern window** (owner): the heroes for hire are large portraits (128 px) with only the name under them, two to a row; a click picks
  one, rimmed in the player's colour as in the hero list, and the window keeps the pick while it is built again. Beside them the picked
  hero's sheet, in two columns: name, crest, class and faction, the primary stats, the specialty and each skill with its icon and what it
  does; the preferred creature and the army it brings (or a returning hero's level and army); its name in gold. Hire, for the picked
  hero, stands under the portraits at the sheet's foot; the Thieves' Guild and the rumour share the line above. The cards' text and the
  gold balance (the resources' bar shows it) are gone.
- **Hero screen** (owner): Loose and Tight are radio buttons, on the right of the army's header just before the action strip; the war
  machines' column stands as far from the figure as the misc column; the close button sits at the very end of the resources' bar. The
  name, in the tavern's gold, and under it the level and class, start at the same edge beside the crest.

### ADR-482: Roads as smooth curves: round turns, a slight twist on straight stretches (owner, ADR-428, 2026-12-05)
**Status**: implemented (2026-12-05). Drawing only: no rule, save or LAN change; no new pictures.

- **Owner**: make the roads' turns much smoother and bring them closer to HoMM3's slightly twisted roads.
- **Centre line** (`PathCurves`, Core): each link between two road tiles (`PathLinks`) is a span of a uniform cubic B-spline through the
  tiles' centres, so a turn is a curve inside its corner tile, not two straight pieces meeting at the centre under a patch. A node (an
  end, a fork, a lone tile) keeps its centre, and the curves end there heading straight for their neighbours. On a straight stretch
  whose neighbours run straight on too, the tile's point is pushed up to 0.12 of a tile sideways by a fixed number from its place and
  level, so a long road wavers; bends are left round.
- **Strip**: the road's strip (`PathStrips`) is laid along the line, square to it at every sample, its picture along the chain's length
  (node to node, or round a loop), so it runs on unbroken through turns; the round joint covers forks, ends and lone tiles only. Each
  curve is cut at its middle, each half drawn with its own tile's kind in its tile's square; a road change rebuilds every square whose
  curves changed.
- **Rivers keep ADR-428's straight pieces**: a river is a tile wide, wider than a curve that turns inside a tile can carry.
- **Pictures**: the owner's straight strips bend as they are; no new pictures. Smoke scenarios `game-roads` and `editor-roads` show a map
  of bends, forks, a diagonal, a loop and the three kinds.

### ADR-484: Resource piles turned 30–45° off the grid; pickups glow a little: a warm rim and a round light under them (owner, ADR-437, 2026-12-05)
**Status**: implemented (2026-12-05). Pickup light colours and shapes superseded by ADR-583. Drawing only: no rule, save, LAN or map format change.

- **Owner**: rotate the resource piles 30–45 degrees to improve their perspective; add a slight glow to collectable items on the map for its
  readability.
- **Piles** (`SceneryModel.Place`): a resource pile's model is turned 30–45° off the tile grid, by its tile, on top of the quarter turn it
  already takes, so the tilted camera sees it from a corner, in depth, instead of face on; it is scaled by the turned model's box so it
  stays inside its tile.
- **Glow** (`MapObjectsView.IsCollectable`, `shaders/pickup_glow.gdshader`): what a hero picks up — resource piles, treasure chests,
  artifacts, loot and Pandora's Boxes — glows a little in a warm gold, pulsing slowly, each in its own phase: a rim where the model turns
  away from the eye (the model batches' material overlay; their meshes are theirs alone) and a soft round light 1.2 tiles wide on the
  ground under it. Added onto the picture, drawn under the fog; the editor shows it too.
- Smoke `editor-pickups`, `game-pickups` (`tools/smoke/pickups.ewmap.json`): every pile, a chest, the three artifacts, a Pandora's Box and a
  campfire.

### ADR-485: Eased hero walking and a gliding camera (owner, ADR-022, ADR-095, 2026-12-05)
**Status**: implemented (2026-12-05). Drawing only: no rule, save, LAN or map format change; the speed settings keep their step times.

- **Owner**: eased hero movement along the path (acceleration, a slight bob, turning toward the next step); the camera eases to the next
  hero on a new turn and pans briefly to an AI hero when one becomes visible.
- **Walk** (`StepEasing`, Core; `HeroView`): a route's first step sets off from rest and its last slows to a stop (`StepEasing.Along`:
  smoothstep for a one-step route, an ease-in or ease-out curve with the full speed where steps meet, linear in between), so the walk
  runs on without a pause at each tile. A bob of `sin(πt)` per step in place of the hop, a 6° lean into the walk, and a turn towards the
  next tile over 0.14 s the short way round (`StepEasing.Turn`). The step's duration is the speed setting's (ADR-095).
- **Camera** (`MapCamera.GlideTo`, `StepEasing.Glide`): the camera glides to a point, eased in and out over 0.35 s plus 0.012 s a unit of
  distance, at most 0.9 s. Selecting a hero glides (Tab, the hero list, a new turn's first hero: `AdventureInputController.Select`), as
  does following what the shown events point at (`WorldComposer.Look`: a computer hero walking into sight, a battle's place). A change
  of level jumps; panning by hand or `FocusOn` stops a glide.
- **Tests**: `PresentationTests` (a step goes from 0 to 1 and never back, the walk starts and ends still and keeps its pace where steps
  meet, the glide lands still without overshooting, a turn takes the short way round). Smoke `game-day` (a walk, then Tab).

### ADR-486: Event-driven audio: effects, music by screen, ambient beds by the ground, five volumes; stand-in sounds made in code (owner, 2026-12-05)
**Status**: implemented (2026-12-05). No rule, save, LAN or map format change. Settings: a new `audio` section in `settings.json`.

- **Owner**: the event-driven audio system, with placeholder sounds until real ones are produced.
- **Cues** (`SoundCues`, Core/Presentation): an event and the game state → the cue a screen plays, or none: steps, gold and pickups,
  chests, artifacts, flagging, building, recruiting, level ups, learning, digging, teleports, adventure spells, visits, hiring, the
  day, week and turn starts; in battle the start, strikes, shots, deaths, healing, morale, each school's spells, a resisted spell and
  the victory or defeat of the side played here (`GameChronicle.OwnerOf`); the game won or lost; the screens' click, open, close and
  refusal. Engine-free and tested.
- **What is heard** (`AudioComposer`, the game app): the app follows the session's events. A step sounds only in sight and within 14
  tiles of the camera, fainter further off; the person's own actions in the turn shown; day, week and turn starts; nothing the fog hides.
  Battle cues come from `BattleView3D.Played`, raised as each event's animation starts, so they keep time with it (not in quick combat
  or at instant speed).
- **Music** (`MusicMood`): menu, adventure, underground, town, battle, victory, defeat, from the screen shown, crossfading over 2.2 s; a mood with
  several pieces plays them in turn.
- **Ambience** (`Ambience`, Core): beds mixed by the terrains round the camera (`TerrainMix`): meadow, forest, wind, surf, marsh,
  embers, cave; the birds give way to crickets with the week's dusk (ADR-489).
- **The director** (`AudioDirector`, Godot.Shared/Audio): one node for the app's life with the buses Music, Effects, Ambience and
  Interface (made when missing), 14 effect voices with repeats limited, the music's crossfade and the beds' loops; a click on every
  button (`ListenToButtons`). `SoundLibrary` loads `audio/sfx|music|ambience/<name>.ogg|wav|mp3` and else wraps a stand-in that
  `Synth` makes in code (chimes, thuds, noise bursts, chord pads, 8 s seamless loops); `audio/README.md` lists the names.
- **Settings** (`AudioSettings`, `SettingsFile`): master, music, effects, ambience and interface volumes (0–100 in 5 % steps) and Mute,
  in the F10 menu's new "Sound" tab, applied at once and kept.
- **Tests**: `PresentationTests` (events sound their cues, a battle sounds victory or defeat for who plays here, the ambience follows the
  ground, files in kebab-case), `SettingsFileTests` (the audio section, its defaults, volumes within 0–100).
- **Not done**: real recordings and music (the owner's to produce), positional 3D sound, faction town themes.

### ADR-487: Visual effects: spell bursts by school, pickup sparkles, walking dust, chimney smoke, dusk fireflies (owner, ADR-484, 2026-12-05)
**Status**: implemented (2026-12-05). Pickup sparkle colours superseded by ADR-583. Drawing only *(placeholder particles)*.

- **Owner**: particle bursts for spell schools, pickup sparkles (on top of the new glow), dust under moving heroes, smoke from town
  chimneys, fireflies and mist at dusk.
- **Builders** (`Effects/Vfx`, Godot.Shared): GPU particles made in code, with shared soft and glowing materials: `Dust`, `Sparkles`,
  `Smoke`, `Burst` (a school's colour: fire orange, water blue, air pale cyan, earth ochre, others violet; `ElementColour`), `Aura`,
  `Fireflies`. A one-shot effect frees itself when done.
- **Where**: a puff of dust in the ground's colour as a hero sets off each step (`HeroView`); golden sparkles rising over every pickup
  (`MapObjectsView`, with ADR-484's glow); two plumes of smoke from each town; fireflies over grass, forest and marsh in the evening
  (`AtmosphereView`, ADR-489; the mist is ADR-488's). In battle (`BattleView3D.SpellEffects`): a burst on a spell's target, at an area
  spell's centre and on each stack a spell hurts; a glow rising round a stack for a lasting spell, healing (green) and a revival (gold),
  played as the event's animation starts.
- Smoke `game-day`, `game-dusk`, `game-pickups`.

### ADR-488: The map's atmosphere: ambient occlusion, valley mist, a colour grade by the ground, bloom for glows, cloud shadows; an Atmosphere setting (owner, 2026-12-05)
**Status**: implemented (2026-12-05). Drawing only. Settings: `interface.atmosphere` (on by default).

- **Owner**: SSAO; subtle volumetric fog in valleys; a colour-grading LUT per terrain or faction; bloom tuned for the pickup glow and
  spells; scrolling noise for cloud shadows across the map.
- **Where** (`AtmosphereView`, Godot.Shared/Map): the map's `Environment` is the strategy camera's (`Camera3D.Environment`), not a
  `WorldEnvironment`, because the town scene shares the world and has its own; the battle camera has its own
  (`AtmosphereView.BattleEnvironment`). *(choice: the camera's environment over a second WorldEnvironment, which Godot allows one of.)*
- **SSAO**: radius 0.8 tile, intensity 1.8, light affect 0.15.
- **Mist**: volumetric fog of density 0 everywhere but a `FogVolume` box over the map 1.6 high, thickest at the bottom (height falloff
  2.2), its density 0.035 plus 0.18 × the week light's mist (dawn and dusk thicker).
- **Grade** (`ColourGrade`, `TerrainMix`, Core): a small grade per terrain (warmth, tint, saturation, contrast, lift), mixed by the
  terrains within 8 tiles of the point the camera looks at, moved 0.6 towards a muted grade underground, eased as the camera moves and
  baked into a 17³ adjustment LUT when it changes. *(choice: per terrain, not per faction: the ground under the camera is what the eye
  reads; a faction's town screen has its own picture.)*
- **Bloom**: glow over the HDR threshold of 1 only (levels 1–3, additive), so it lifts the pickups' glow, lava and spells, not the
  ground; the battle's camera has the same.
- **Cloud shadows**: three octaves of value noise drifting slowly in the terrain and water shaders, darkening by the `cloud_shadow`
  shader global (0.2 on the surface with the setting, 0 otherwise; declared in each app's `project.godot`).
- **Setting**: "Atmosphere" in the F10 menu's Settings tab; off removes the occlusion, the mist, the grade, the cloud shadows, the wind
  (ADR-489) and the birds. *(choice: one switch for the costly parts, for slow machines.)*
- **Tests**: `PresentationTests` (the neutral grade changes no colour and a desert grade warms, the terrain mix weighs the tiles round a
  point and leaves out the map's outside). Smoke `game-day`, `game-dusk`.

### ADR-489: A living world and the week's light: wind sway, lapping water, circling birds, flapping banners; dawn on day 1, dusk on day 7 (owner, 2026-12-05)
**Status**: implemented (2026-12-05). Drawing only: no rule reads the light. A launch argument `--light-day=1..7` for the smoke runs.

- **Owner**: a vertex shader that sways vegetation in the wind, water lapping on the new beaches, birds circling, banners flapping on
  owned structures; a "week tint" (dawn on day 1, dusk on day 7).
- **Week light** (`WeekLight`, Core): the sun's height, direction, colour and strength and the sky's light by the day of the week:
  day 1 dawn (32°, from the east, rose, mist 0.7), day 2 morning, days 3–5 the plain day the map had, day 6 a golden afternoon, day 7
  dusk (24°, from the west, orange, a violet sky, dusk 1, mist 0.6). `AtmosphereView` eases a new day's light in over 3 s; the
  underground keeps the plain day. Fireflies come with the evening's dusk.
- **Wind** (`shaders/foliage.gdshader`, `Foliage.Swaying`): trees, forests and ground clutter sway by their height above their base,
  each in its own phase, by the `wind_strength` shader global (1 with the atmosphere, 0 without); stiff clutter (pebbles, bones,
  shingle, slabs, clods, molehills) does not.
- **Water** (`water.gdshader`): bands of foam run up the beach and back where the water is shallow, with a swash on its edge.
- **Birds** (`shaders/bird.gdshader`): three small flocks circle near the point the camera looks at, high over the ground, their wings
  beating, casting no shadow; surface only.
- **Banners** (`shaders/banner.gdshader`, `MapObjectsView`): an owned (or neutral) mine, dwelling, town or provider flies a banner in its
  owner's colour on a pole, rippling from the pole out, in place of the flag box.
- **Tests**: `PresentationTests` (the week dawns on day 1 and dusks on day 7). Smoke `game-day` (`--light-day=4`), `game-dusk` (`--light-day=7`).

### ADR-492: Placeholder looks for the map objects without art: walled towns by faction, mines, buildings and scenery of simple shapes (owner, ADR-254, 2026-12-05)
**Status**: implemented (2026-12-05). Drawing only; the art replaces each look as it arrives (a scenery model or an object's model wins).

- **Owner**: improve the placeholder 3D models of the map objects shown as cubes: mines, rocks and other scenery, towns and the rest.
- **Looks** (`PlaceholderLooks`, Godot.Shared): each kind without art is built of simple shapes on its footprint, in place of a box on
  every blocked tile. A town: a square of walls with corner towers and a gatehouse over the entrance, a keep and its tower, houses, in its
  faction's stone and roof colours, the keep's roof a pyramid, a dome or a spire by faction. A mine: a rocky hill with a timbered adit
  (boarded up when abandoned), a cart and its resource heaped in front, crystals on a crystal cavern; the sawmill, the alchemist's lab and
  the sulfur dune their own. A deposit: the hill with its resource's crystals. The buildings each a shape that tells them apart (a hall with
  stalls, a windmill, a water wheel, fountains, a well, temples, towers, tents, a ring of stones, a sphinx, a cage, a garrison's towers);
  creature banks by their rule (a cave, a graveyard, spires, a glen, ruins, a keep). Scenery by its kind (`SceneryTable.KindOf`): peaks
  highest in the middle (snow on the tallest), a volcano's lava, water with a sandy shore, forests and trees, walls and fissures turned
  along their run (diagonals too), ruins, bones, dunes, ice, pillars, mire; any other kind rocks. The quest objects keep their shapes.
- **Pieces** (`ModelPart`): the shapes add a four-sided pyramid and a gable roof (a prism), a sphere may be flattened, and a piece may be
  turned (Euler degrees). Each piece names the footprint tile nearest it and stands on that tile's ground. Variation (heights, offsets) is
  drawn from a hash of the definition's id, so a look is the same every run and its thumbnail hash (ADR-254) stays put.
- **Drawing** (`MapObjectsView`): every piece is an instance of a `MultiMesh` batch by shape, size and square of tiles (ADR-425), coloured
  per instance; no piece is a node of its own any more. Meshes are low in polygons (10 sides a cone or cylinder, 5 rings a sphere).
- **Kind switch**: `PlaceholderLooks` is a table by kind and joins `ArchitectureTests.KindTables` (ADR-469).
- **Tests**: `ArchitectureTests` (the registered kind tables). Looked at as renders of every built-in definition.

### ADR-493: The spell book as an open book: tooled leather and parchment, category tabs, eight chapter bookmarks, ranks on a badge; the mage guild keeps its look (owner, ADR-210, ADR-314, ADR-407, 2026-12-05)
**Status**: implemented (2026-12-05). Supersedes the spell book windows of ADR-210 (adventure map), ADR-314 (battle) and ADR-407 (hero
screen) in their look and layout; what they cast and how is unchanged.

- **Owner**: make the spell book look like a book, as in HoMM3 and HoMM4, at the polish of a current game, the mage guild excepted;
  eight bookmarks (every spell, the six schools, the warcries); a second sorting by what a spell is for (world map, offensive, buffs,
  debuffs, summoning); a spell's rank not in its name but in its line and as a mark on its picture; prompts for the art.
- **One book** (`SpellBookView`, Godot.UI `Books/`): the adventure map (`SpellBookPanel`), the hero screen (`SpellBookSection`) and the
  battle (`BattleSpellBookWindow`) show the same control, fed a `SpellBookContent`. A tooled leather cover with brass corners and two
  parchment pages drawn by `shaders/ui_spellbook.gdshader`; six spells a page in two columns, each its picture in a gilded frame, its plain
  name and a line (level, rank II or III, mana; in red ink why it cannot be cast now). The mana there is now beside a crystal on a small brass
  plaque at the foot (no name, no maximum; outside battle the tooltip adds the most mana), a wax seal (or Escape, C, a click beside the book) closes it; lifted page corners, the arrow keys, Page Up and Down and the wheel
  turn the pages. The whole book is laid out at one size and scaled to fit. The adventure map's separate spell buttons are gone.
- **Tabs** (top edge): All, then the categories (`SpellCategories`, Core): an adventure spell is the world map's; a battle spell's comes
  from its rank I effect (damage, a slaying, a zone that hurts: offensive; a buff, healing, reviving, moving, an own dispel, a sacrifice:
  buff; a curse, a dispel of the enemy's or of any spells, a zone that only blocks or darkens: debuff; a summon, a copy, raising the dead:
  summoning). Rally is a buff, Intimidate and Terror debuffs. The battle's book has no world map tab.
- **Bookmarks** (right edge): every spell together, the six schools in their order and the warcries (Primal Fury, ADR-067), always all
  eight in their places; one with nothing under the open tab is faded. A page shows its chapter's lines under the open tab. A book
  opens at every spell, or at the first chapter with anything (a hero of Primal Fury at its warcries). The Ledger of Ages and Eavesdrop
  read again for the week (rank III) stand beside their spells.
- **Rank**: the name is the spell's plain name; ranks II and III show in its line, in its tooltip and as a numeral on a gilded badge at
  its picture's lower right corner. The scripted input still names a spell with its rank ("Bless II (5 mana)").
- **Art** (`SpellBookArt`): twelve optional painted pieces `ui_spellbook_<id>.png` in `textures/ui/spellbook/`
  ([spellbook-prompts.md](../../docs/content/prompts/spellbook-prompts.md)); each one missing is drawn in code. A spell without its icon
  shows its school's emblem on its school's colour.
- **Mage guild**: keeps its own screen and look.
- **Tests**: `SpellCategoryTests` (a sample of every kind of effect, each category holding shipped spells, the warcries'). Looked at in the `game-action-buttons`, `game-magic`
  and `game-battle-magic` smoke runs.

### ADR-494: Shader warm-up: one hidden copy of every way the world is drawn, a few frames after it is built, so no pipeline compiles in play (owner, ADR-487, ADR-488, 2026-12-05)
**Status**: implemented (2026-12-05). The owner's "shader warm-up to avoid first-use stutter": the glow, water and effect shaders compiled
the first time each came into view, a frame's stall mid-play.

- **What** (`ShaderWarmup`, Godot.Shared): two frames after the session's world is built, a hidden 64 × 64 `SubViewport` with its own
  world draws one copy of every distinct way the world draws something: each `MeshInstance3D` surface (its material, its mesh's vertex
  format, its override and shadow setting), each `MultiMeshInstance3D` (a one-instance copy with the same format flags), each
  `GpuParticles3D`, `FogVolume`, `Label3D` and `Sprite3D`, plus one of each effect (`ShaderWarmup.Effects`: the spell bursts, sparkles,
  dust, smoke and fireflies of ADR-487, which are made only when needed). Copies are deduplicated by those keys, scaled to about a unit at
  the origin, lit by a copy of the sun and seen through the map's environment (so the glow and the colour grade's variants compile too);
  the viewport draws three frames and frees itself. *(choice: draw real copies rather than list shaders: Godot compiles pipelines per
  surface format and render state, which only drawing reaches.)*
- **Measured** (`--pipelines`, `PipelineWatch`: Godot's rendering info on mesh, surface and draw compilations, per frame): with the
  caches cleared, the coasts and pickups maps compiled surface pipelines at frame 72 of play without the warm-up; with it, at frame 4
  (inside the warm-up) and none later. `--no-warmup` turns it off to compare.
- **Cost**: one hidden draw of a few hundred small copies at the start of a game, before the first turn's input; the pipeline cache on
  disk makes later starts cheaper still.

### ADR-497: Towns fill their 7 × 7 footprint: a cut-cornered curtain wall, a set-back gatehouse, a citadel, a landmark per faction and streets, drawn at 93 % so no piece reaches a free cell (owner, ADR-492, 2026-12-05)
**Status**: implemented (2026-12-05). The owner: "higher volume, more detailed and taller models for towns that fill entire 7x7 cell field
with cut corners", then "shrink models by 5-7% so it will not expand/occupy free/passable cells". Replaces ADR-492's town look (a square
of walls inside a 5 × 5 area, at most 2.4 tall); the other placeholder looks stay.

- **Outline**: the curtain wall runs on the footprint's outline (the 7 × 7 square with its corner cells cut on the diagonal), the back
  and the sides 0.95 high, the front 0.75 so the town stays in view; every stretch is a piece per tile with a plinth, a coping and its
  tops: merlons (Haven, Academy, Dungeon), stakes or spikes (Necropolis, Inferno, Stronghold) or rounded caps (Sylvan, the swamp).
  Round towers at the eight bends (higher at the back, arrow slits towards the camera; Academy's and Dungeon's domed), a square tower
  halfway along each side.
- **Gate**: two great towers either side of the entrance tile and the gatehouse set back behind it, with its arch, portcullis and arms:
  the hero visiting stands in the gate's mouth.
- **Citadel** at the back on a platform: the keep under the faction's roof (pyramid, dome or spire) with a turret at each corner, the
  great tower (the town's highest point, about 4 tall) and a second tower, the great hall facing the square.
- **Landmark** in the back right corner by faction (Haven's cathedral, Academy's dome and minaret, Necropolis' mausoleum and obelisk,
  Inferno's spires round a fire pit, Dungeon's dome among crystals, Stronghold's great hut and totem, Sylvan's great tree, the swamp's
  hall on stilts), a tall tower in the back left.
- **Streets**: the road from the gate to the hall with a market square (a well, two stalls), two rows of houses each side (half-timbered,
  some with chimneys, a yard here and there; Sylvan's yards trees), houses in the front corners. House sizes come from three widths
  and three heights, so the map's batches by shape and size stay few.
- **Scale**: the town's pieces are drawn at 93 % about its middle (`Kit.ScaleAbout`), so no tower or wall reaches past the footprint
  or into its cut corners, which are free cells; a gap of free cells between two towns stays visible.
- **Cost**: Ember March at 2560 × 1440 (`game-map-budget`) went from about 566 draw calls (290 of them shadows) to about 1,000 (640) of
  the budget's 2,000; triangles about 500,000 of 1,500,000.
- **Smoke scenarios**: `editor-towns` (the eight factions' towns in the editor, then nearer) and `game-towns` (from Castlebridge's gate).

### ADR-500: The tavern's sheet is the hero screen's card: the hero as hiring brings it, its skills as tiles, its spells, artifacts and army (owner, ADR-481, 2026-12-06)
**Status**: implemented (2026-12-06). Builds on ADR-481's tavern window and ADR-461's hero card. The owner's note: make the tavern's hero
panel look closer to the hero screen's left panel, and show the starting spell and starting artifacts.

- **Prospect**: `TavernRules.Prospect` is the hero as hiring would bring it: a copy of a returning hero as it left (ADR-081; a retreat's
  empty army gets the starter army, and a full day's movement, as Hire gives), else a new level-1
  hero of the roster entry (`Hero.Create`: stats, skills, a mage's spell book and specialty spell, the offensive war machine) with its
  starter army (ADR-499) and a full day's movement. It is not added to the game; the sheet reads it instead of the roster entry, so what the
  sheet shows is what Hire gives.
- **Sheet**, three columns so it fits the window without scrolling: the hero screen's portrait card (`HeroPortraitCard`; the header the
  crest beside the name in gold, "Level 1 Mage" and the faction, "(native)" for the town's own; the stats, morale, luck, scouting, the
  preferred creature and specialty tiles, the experience, mana and movement bars); then Skills (the hero screen's group rows of tiles,
  64 px, the skills not learned dimmed) and Spells (a tile per spell, else "No spell book" or "A spell book without spells yet"); then
  Artifacts (the spell book, the war machines and, for a returning hero, what it carries, as tiles) and Army (a line per stack). Each tile's
  name is in its tooltip and its information on a right click.
- **Starting artifacts**: the roster gives no artifacts; a hired hero starts with the spell book (a magic town's mage) and its town's
  offensive machine, so those are what the sheet shows.
- **Tests**: `TavernTests` (the prospect equals the hired hero; a mage's spell book and specialty spell).

### ADR-501: A relic's or set's description is in its pieces' tooltips and information, not under the paper doll, which keeps only Join and Take apart (owner, ADR-407, 2026-12-06)
**Status**: implemented (2026-12-06). Changes ADR-407's lines under the doll. The owner's note: put the sets' descriptions in the
tooltips and information of the artifacts that are their pieces; remove them from the paper doll's view.

- **Pieces**: `InfoSheets.ArtifactWhole` gives a relic's piece or a set's piece its whole's lines: "A piece of Regalia of the Undead
  King: 1/3 worn" (or "Set …"), what the whole gives ("Joined: …", "Every piece worn: …"), the set's notes, and each piece with "worn",
  "carried" or "missing" for the hero. The hero and exchange screens' tile tooltips and the artifact's information window
  (`InfoSheets.Artifact`, now with the hero) show them; without a hero the lines name the whole and its pieces without progress.
- **Under the doll** only what can be done: a relic whose pieces are all worn with Join, a whole relic with Take apart. A relic's or
  set's progress line ("Regalia of the Undead King 1/3") is gone.
- **Tests**: `InfoSheetTests` (a relic's piece worn, carried and missing; a set's piece; a plain artifact adds nothing).

### ADR-502: A skill's level is a Roman numeral on the spell book's rank badge at its tile's corner, in place of pips (owner, ADR-463, ADR-493, 2026-12-06)
**Status**: implemented (2026-12-06). Changes ADR-463's level pips. The owner's note: show a skill's level the way the spell book shows a
spell's rank.

- **Badge**: a learned skill's tile carries the spell book's gilded roundel (`SpellBookArt.RankBadge`, its drawn fallback without the art)
  at its lower right corner, its level as I, II, III or IV (Basic … Master); the numeral is warm when an artifact adds to the level, a
  level III or IV one brighter. A skill not learned has none (its tile is dimmed). The badge scales with the tile (radius 9 … 17 px), so
  the hero screen's, the tavern's and the exchange's tiles all show it.
- **Where**: `SpellCell.DrawRankBadge` draws both the spell book's and the skills' badges; `SkillLevelBadge` lays it over a skill's tile
  (`HeroSkillIconsSection.Tile`). The tiles lose the pips' row, so the skill table is shorter.

### ADR-503: The exchange screen's sides are laid out as the hero screen: the portrait card with the skills, the doll with its machines and the backpack, the army at the foot (owner, ADR-407, ADR-461, 2026-12-06)
**Status**: implemented (2026-12-06), partly superseded by ADR-689 (transfer controls and narrow layout). Changes ADR-407's exchange layout (the compact card, the skills as small icons, the machines in a
column of their own). The owner's note: bring the hero exchange screen much closer to the hero screen in layout and structure.

- **A side** (the mover's on the left, the other mirrored on the right so the dolls face each other by the spine) is the hero screen's
  panels (`HeroScreenPanel.Frame`): the **card** (the crest beside the name in gold, which opens the hero's information, over the level and
  class; the portrait card at a 112 px portrait: stats, morale, luck, scouting, the preferred creature and specialty tiles, the bars; the
  skills by whole groups as 40 px tiles with their level badges, ADR-502), the **equipment** (the paper doll with the war machines upright on
  its spine side, the relics to Join or Take apart and Take off all under it, then the backpack in seven scrolling columns, as the hero
  screen's scrolls), and the **army** at the foot. The spine and the title row stay as they were.
- **Same parts**: the hero screen's sections (`HeroHeaderSection`, `HeroCardSection`, `HeroSkillIconsSection`, `HeroGearSection`,
  `WarMachineSlotsSection`) with sizes as parameters; the portrait card's compact mode and the exchange's skill strip are gone. The
  exchange's card shows no Open for waiting level-ups (the exchange is the question that waits).
- **Small windows**: two sides need about 1,600 px of width and 760 of height; below that the page scrolls (ADR-460), as the hero screen's
  does. Smoke `game-exchange*` (their points moved with the army and the dolls) and `exchange-screen-*` (now the blade's hover badge, which
  every size shows).

### ADR-504: The town screen is its 3D scene over one bottom bar of icon grids: the emblem, the heroes' buttons, the armies, the stacks' actions, the windows and the quick recruitment row (owner, ADR-296, ADR-407, 2026-12-06)
**Status**: implemented (2026-12-06). Changes ADR-296's top bar, building strip and notices and ADR-407's strip beside the town's rows.
The owner's notes, over several screenshots: merge the panels and drop duplicates, the buttons as an icon panel like the adventure map's
action grid, the towns listed as on the adventure map, a quick recruitment row like a hero's army.

- **No top bar**: the close button is the resource bar's, small, as the hero screen's (ADR-463); the player's towns float in the main area's
  top-right corner as the adventure map's town list, as tall as the towns (a click opens one; [ and ] still step). The town's name with
  ◄ ►, the faction and calendar labels, the notices card (built today, caravans coming, the governor's discount) and renaming the town
  are gone from the screen.
- **The bottom bar**, left to right: the faction's emblem (120 px); a column of Swap, Exchange and the garrison hero's button (into or
  out of the garrison; empty with two heroes, Swap being the swap); the garrison over the visitor, a click on the visitor's portrait opening
  the hero screen; the stack actions (ADR-407) as icons two wide and four high, sized so the bar stays the two rows' height; the windows'
  grid three high (the quick windows, the governor, the built buildings without a window of their own; dwellings have none, being the
  row's); then the income and growth with Upgrade all and Recruit all over the **quick recruitment row**: seven army-slot cells, a built
  line's creature (upgraded once the dwelling is) with how many wait in each, a click opening its dwelling window, the cells fitted to the
  room left. Icons: `icon-prompts.md` TWN-1 … TWN-7 in `game/both/{colour,alu}/town/`; Recruit all borrows Recruitment's for now.
- Smoke `game-town-open`, `game-town-recruit` (the Pikeman's cell), `game-town-armies`, `game-town-exchange`, `game-town-tooltips`.

### ADR-505: The exchange screen's armies share a row under the sides with the action strip between them; the tavern's army is a read-only army row (owner, ADR-500, ADR-503, 2026-12-06)
**Status**: implemented (2026-12-06). Changes ADR-503's army at each side's foot and ADR-500's army column.

- **Exchange**: the two sides' card and equipment panels stand beside the spine; under them one row holds the left army, the action strip
  in three columns and the right army, the armies without the heroes' portraits (each side's card is its hero). The title row is one line:
  the title, the status, Revert and close.
- **Tavern**: the sheet's faction line is gone (the crest's tooltip names it); the army sits under the skills, spells and artifacts as the
  town's garrison row shows one, only to look at (`ArmyBar.ReadOnly`: no picking or dragging, a right or double click opens a stack's
  information).

### ADR-506: A short tooltip shows only on the status bar, whose line is always one line (owner, ADR-309, 2026-12-06)
**Status**: implemented (2026-12-06), superseded in part by ADR-685 (short artifact tips). The owner's note: tooltips broke the status line's labels; drop short tooltips where the status bar
is, and say such brief descriptions there.

- While a status bar shows, the popup of a tooltip of at most three lines and 120 characters (lines joined by " · ") is hidden as Godot
  adds it (`StatusBar` watches the tree for the `TooltipPanel` popup under its control); the status line says the same. Longer tooltips
  and artifacts' (the name in its rarity's colour) keep their popups. Tooltip texts are not touched, so the code that sets them is as before.
- The status line's detail is always one line: a description's line breaks become " · ", so the line never grows and moves what is on it.

### ADR-508: The tavern's card has no portrait, no morale, luck or scouting and no bars: experience, mana and movement as stats, the tiles under them (owner, ADR-500, 2026-12-06)
**Status**: implemented (2026-12-06). Changes ADR-500's card. The owner's note, on a screenshot of the tavern: drop the hero's portrait
and the morale, luck and scouting row; show experience, mana and movement in their place the same way; the preferred creature and
specialty below the stats.

- **Card** (`HeroPortraitCard` with `prospect`): the header (crest, name, level and class), the four stats, under them experience
  ("0/1 000"), mana ("30/30") and movement ("1 500/1 500") as icons over their numbers, sharing the row as the stats do, with the bars'
  tooltips; then the preferred creature and specialty tiles at their own width. The portrait is the picked offer's on the left, so the
  card leaves it out; there are no bars and no level-ups line. The hero and exchange screens' cards are as before.
- **Narrow**: the card's column is 280 px and keeps that width; the skills, artifacts and army take the rest of the sheet.
- **Starting spell**: a hero with a spell book has a third tile beside the specialty, its starting spell (ADR-511; a returning hero's
  roster spell if it still knows it, else the first it knows), the name in the tooltip and the spell's information on a right click.
  The sheet's Spells section is gone.
- **Spell book**: a click on the Artifacts' spell-book tile opens the hero screen's book (`HeroSpellBook`, `SpellBookView`) over the
  town screen on the hero as hiring brings it; a cast says to hire the hero first. Escape, the seal or a click beside it closes it,
  Escape before the window. Smoke `game-tavern-book` (Ivo Varro's card, his book, the two Escapes).

### ADR-512: The tavern's sheet keeps its boxes in place: the skills beside the card scrolling up and down, under them the army, under it the artifacts as large as the skills scrolling sideways; the window as wide as its content (owner, ADR-508, 2026-12-06)
**Status**: implemented (2026-12-06). Changes ADR-500's three columns and ADR-505's army under the right-hand columns. The owner's notes,
over three screenshots of the tavern: the army at the sheet's foot under the card; the artifact and unit icons the size of the skill
icons; drop the empty space, the window narrower; the artifacts under the army, scrolling sideways from seven; the skills scrolling when
the groups do not fit; nothing moving when the content changes (one skill group or two).

- **Layout**: the card (ADR-508) and beside it Skills; under both, from the sheet's left edge, the Army row, under it the Artifacts row.
- **Fixed boxes**: Skills is three groups' rows tall (72 px tiles) and scrolls up and down beyond that; Artifacts is one row as wide as
  the army's, tall enough for its scroll bar, and scrolls sideways when the tiles do not fit (seven and more). A returning hero's line
  ("◆ Returns at level …") stands under Hire. So every hero's sheet has the same boxes in the same places.
- **Sizes**: the artifact tiles (spell book, war machines, a returning hero's artifacts) are 64 px icons in 72 px tiles, as the skills';
  the army's slots were already 72 px (`ArmyBar.SlotSize`), the creatures drawn whole within them. The card's rows and each heading over
  its row sit closer, so the sheet fits the window at 1600 × 900.
- **Window**: the tavern is as wide as its offers and sheet (the other town windows stay as large as the main area allows), a little
  taller than they are.
- Smoke `game-tavern-book`: Ivo Varro's sheet, his book from the spell book's tile, then Neriah's (two skill groups) with every box
  where Ivo's was.

### ADR-516: The recruitment window as three columns: the town's creatures by tier, the picked one's card with Recruit and Recruit all, and its portrait large on its faction's backdrop (owner, ADR-296, 2026-12-06)
**Status**: implemented (2026-12-06). Changes ADR-296's recruitment window (a creature card per line, unbuilt lines greyed). The owner's
sketch over the window: on the far left a column of creature icons, up to seven, those whose dwellings are built; to its right a column
with the picked creature's stats and the buttons (Recruit, Recruit all); beside that the creature's full-size picture, 512 × 512. Then,
over a screenshot: the creatures' column over the window's whole height with the title beside it; no tier line and no gold. Then: all
nine creatures in five rows by tier, the unbuilt ones faded but selectable, the icons as large as the window's height lets them be.

- **Creatures**: a column on the window's left over its whole height (`WindowFrame.Side`), a divider beside it, the title and its rule
  beside the column; in it the town's nine lines, a row per tier (two a row for tiers 1 to 4, the tier-5 line alone), each cell the
  line's creature (the upgraded one's face once its dwelling is upgraded) with how many wait in the corner. The cells are square and as
  large as five rows fill the column's height, so the column's width follows the window's height. A line whose dwelling is not built is
  faded, without a count, and can still be picked to read its card. One is picked (the first built line when the window opens), its rim
  in the player's colour; the pick stays while the window rebuilds.
- **Card**: the picked line's `CreatureCard` without its own portrait or tier line (the column is in tier order): the name, Base / Upgraded (the upgraded one first once the
  dwelling is upgraded), the numbers, the abilities, waiting and growth, the cost of one. Under it, at the column's foot, **Recruit
  <creature>** for the creature the card shows (greyed while the dwelling is not built, and for the upgraded one until it is upgraded,
  the tooltip saying which) and
  **Recruit all**; the gold is on the resource bar.
- **Picture**: the shown creature's portrait at 512 px (the size it is painted at) over its faction's backdrop
  (`creature_backdrop_<town>.png`, `neutral` for neutrals); it follows Base / Upgraded.
- **Window**: as wide as its three columns (as the tavern, ADR-512), as tall as the other windows.
- Smoke `game-town-recruit`: pick the Pikeman, show the upgraded one (Recruit greyed), the unbuilt Griffin, back to the Footman, then recruit and Recruit all
  as before.

### ADR-529: The map's objects are drawn from one unit mesh a shape, and their lasting effects are batch shaders (ADR-492, ADR-521, 2026-12-12)
**Status**: implemented (2026-12-12). Phase 2 of the [fourth code review's plan](../../docs/papers/code-health-plan-2026-12-11.md)
(R1, R3, R4).

- **Why**: on the 256² benchmark map the objects cost 1,150 draw calls in the game (147 batches at the start of a run, 1,499 at its
  end, 8,245–9,604 nodes) and 3,889 draw calls in the editor (16,725 batches, 29,953 nodes). Every size of every piece was a mesh
  and a batch of its own, every sparkle and chimney a `GpuParticles3D` node with a pre-run, each editor level loaded the scenery
  models again, and the effects made a new material on every call.
- **Decision**: every placeholder piece and figure part is drawn from one unit mesh a shape (`PieceMeshes`), its size in the
  instance's transform. Only a proportion that changes a shape's geometry (a sphere's height, the top of a cone, cylinder or
  pyramid, a figure's capsule, torus and cylinder ratios) makes another unit, so the figures' shapes (ADR-492) are exact. The pieces
  share one shader (`map_pieces`) that matches the vertex-colour standard material and turns normals by the inverse transpose, so
  a scaled piece is lit as a sized mesh was. Sparkles and chimney smoke are stateless billboards moved in the vertex shader
  (`LastingEffects`: `map_sparkles`, `map_smoke`), one batch a look and region, with no particles and no shadow; they loop on the
  shader's clock, so nothing bursts when an object comes into view. `MapObjectsView` keeps no node but the captions, caches each
  definition's looks by orientation, and both levels share one `SceneryModels`. `Vfx` keeps its materials by effect and colour.
  The timing reports show the shadow pass's share and the idle frame's GPU and CPU render time.
- **Not taken**: dropping the shadows of small pieces (0.19 ms of GPU at most); one scaled capsule or torus for every figure (it
  changes ADR-492's shapes); multimesh particles with a process material (they keep state for each instance and need the pre-run);
  one batch a figure for the whole map in the editor (left to the editor's own pass).
- **Measured** (counts, the same on every run): the game's draw calls 1,150 → 477 idle (1,329 → 493 at the end of a run), batches
  147 → 15 (1,499 → 227), nodes 8,245 → 8,104 (9,604 → 8,323); the editor's draw calls 3,889 → 2,444, batches 16,725 → 4,462,
  nodes 29,953 → 11,018, video memory 857 → 592 MB, opening 10–16 s → about 5.7 s (the objects of a level about 4 s → 1.3 s).
  Primitives are what they were. The ten looks scenarios differ from before only in where a smoke puff or a sparkle is. Budgets
  lowered: the game 530 draw calls and 712 MB, the editor 2,710 and 652 MB.
- **What it did not buy**: the game's idle frame. Its GPU time stayed about 15 ms with the atmosphere off, because the objects
  were never what filled it: hiding them all changes nothing, the terrain's shader takes about 9.5 ms and its shadow pass 1.5 ms
  (3.18 M of the shadow pass's 3.46 M primitives are terrain), the sun's shadows 2.3 ms. The game's start is the terrain's texture
  arrays (5.6 s + 0.9 s for the two levels) and the HUD (about 2 s); the objects take 8 ms.
- **Docs**: [architecture.md](../../docs/technical/architecture.md), [development.md](../../docs/technical/development.md) (Game
  timing), [presentation.md](../../docs/design/presentation.md).

### ADR-530: The atmosphere's cost: the fog's reach, the atmosphere under the world, and a graphics level (ADR-488, ADR-489, ADR-521, 2026-12-12)
**Status**: implemented (2026-12-12). Phase 2 of the [fourth code review's plan](../../docs/papers/code-health-plan-2026-12-11.md)
(R2, R5, R6, R10). The default level is the look of ADR-488 and ADR-489, unchanged.

- **Why**: after the terrain's frame (ADR-534) the 256² benchmark map took the GPU 9.3 ms a frame with the default settings.
  Measured by render pass: the fog-of-war shader cost about 2.1 ms on a hidden map and on an explored one alike (its blur, sway,
  shoreline and starfield ran on every pixel, clear ground too, before the pixel was thrown away); ambient occlusion about 2 ms,
  most of it the depth pass with normals it forces, not its own pass; the volumetric mist the plan blamed about 0.25 ms. The
  atmosphere kept processing and drawing behind the town scene and battles, and a weaker computer had no way to trade the look
  for the frame.
- **Decision, the fog's reach**: `FogReach` (Core.Domain, engine-free) gives each tile one byte, what the blurred mask can be
  within 3 tiles of it: clear, hidden, veiled or mixed. `FogView` works it out again for the changed region and uploads it beside
  the mask. The shader discards a clear tile of the map at once, draws only the sky on a hidden one and only the veil on a veiled
  one; only a mixed tile runs the blur, the sway and the shoreline. The starfield runs where stars show, skips a star past its
  halo and stops the nebula's octaves once they cannot show. The picture is the same pixel for pixel; the blur's reach must stay
  within `FogReach.Radius`.
- **Decision, under the world**: the atmosphere is a child of the world node, so it hides with the world behind the town scene
  and a battle and stops processing while hidden; it processes after the camera.
- **Decision, a graphics level** for each computer (`InterfaceSettings.Graphics`, beside Atmosphere in the menu's Settings tab;
  `GraphicsLevel` lists what each draws): **High**, the default, is the whole look. **Medium** leaves out ambient occlusion and
  its depth pass, draws the mist as height fog and halves the fireflies. **Low** also leaves out bloom, the fireflies and the
  void's nebula, takes a 2048 shadow atlas with two hard cascades out to 60 m, and draws the 3D at 0.75 scale with the interface
  at full size. The level holds on the map, in battle and in the town scene (a layout's authored occlusion and glow come back
  when the level rises). The Atmosphere switch keeps its meaning at every level; a file without the field, or with a number that is no level, reads as
  High (a name that is no level makes the file a damaged one, as for every other setting).
- **Not taken**: the mist without volumetric fog at the default (it is cheap); a lower render scale at the default (the scene is
  bound by geometry); changing the fireflies (their cost did not show again); a switch for each effect (three named levels are
  easier to choose); ambient occlusion at a lower quality (the depth pass, the real cost, stays); the reach worked out in a
  shader pass (a pass and a texture against a few milliseconds on a viewer change).
- **Measured** (the benchmark map, this laptop): with the default settings the GPU 9.3 → 8.2–8.3 ms, idle 98 → 109–113 fps,
  panning 78–91 → 103–104 fps; the fog pass about 2.1 → 1.07 ms over hidden ground and 0.1 ms over explored ground. Medium 6.4 ms
  and 133 fps; Low 3.5 ms and 210 fps (330 draw calls, 691,021 primitives, 601 MB). Counts at the default as before, but 18
  nodes more (the menu's new row) and 0.13 MB for the reach. `FogView`'s work on a viewer change 1.1–1.6 → 3.5–8.4 ms (the reach
  of the whole map again; keeping each viewer's would cut it).
- **Docs**: [presentation.md](../../docs/design/presentation.md), [architecture.md](../../docs/technical/architecture.md),
  [development.md](../../docs/technical/development.md).

### ADR-534: The terrain's frame and the game's start: steep ground alone casts the sun's shadow, the splat shader reads 2×2 tiles, the layers are built in parallel (ADR-521, 2026-12-12)
**Status**: implemented (2026-12-12). Phase 2 of the [fourth code review's plan](../../docs/papers/code-health-plan-2026-12-11.md)
(R7 in part).

- **Why**: on the 256² benchmark map the frame was bound by the GPU at about 15 ms with the atmosphere off (61 fps against about
  120 on 3 December), and the game took 10 s or more to start. Measured, not reasoned: nothing capped the frame (no vsync, no frame
  limit; with the world hidden the game ran at 196 fps); 3.46 M of the frame's 3.95 M primitives were the terrain drawn into the
  sun's four shadow splits (2.1–2.6 ms); the splat shader took 7.6 ms, on loops over nine slots that index arrays, not on its
  texture reads; the texture layers took 4 s to build, each picture loaded, uploaded and read back one after another.
- **Decision, the shadow**: the ground's shown pieces cast no shadow. Each has a child mesh that only casts, holding the
  triangles steeper than the week's lowest sun less 5° (19°), drawn from both sides: a ray to the sun meets the ground only
  across a slope steeper than the sun is high, whichever way that slope faces, so flat ground's shadow fell on nothing.
- **Decision, the shader**: a pixel reads 2×2 tiles (the blend band is under half a tile), a pixel inside one terrain and one
  variation cell reads one picture, and no array is indexed in a loop. The picture is the same by the arithmetic.
- **Decision, the start**: the layers are planned on the main thread and built in parallel, each picture decoded straight from
  its imported file (the terrain pictures stay imported lossless, without mipmaps; a file that does not read that way goes through
  video memory as before). The water bed, the road and river strips and the apron are worked out in parallel, the clutter models
  load on the loading threads, and `ShownRelief` is read without a lock once a level is worked out.
- **Not taken**: compressing the arrays at run time (`Image.Compress` is not in the export template); compressing them through
  the import (a baking step and import changes on about 110 files; it would save about 200 MB of the arrays' 275 MB and the 0.6 s
  of building them, proposed for later); a coarse caster mesh (shadow acne, and the cliffs' shadow outlines moved); a shorter
  shadow distance or two splits (a different picture); a disk cache of the layers (about 230 MB); a quality setting (ADR-530).
- **Measured** (counts the same on every run): primitives 3,951,857 → 942,371, the shadow pass 3,460,564 → 451,030, draw calls
  477 → 457; idle with the atmosphere off 61 fps → 123–128 fps (GPU 15.2 → 7.1 ms), with the default settings 43 → 98 fps (GPU
  22.5 → 9.3 ms); the shadow pass 2.1–2.6 → 0.22 ms; the start 10.3–14.1 s → 6.2–6.8 s on a quiet machine (8–14 s when other work
  loads it, every stage slower alike). Eleven looks scenarios against their shots before: only the dusk's open flat ground a shade
  lighter, the faint shadow flat ground cast on itself under the low sun being gone. Budgets lowered: 503 draw calls and
  1,037,000 primitives in the game.
- **Open**: an exported game starts and shows the ground, but whether it decodes the pictures straight or falls back to the
  texture path there is not measured; the water mesh by reach (R8); the arrays compressed through the import.
- **Docs**: [architecture.md](../../docs/technical/architecture.md),
  [terrain-texture-prompts.md](../../docs/content/prompts/terrain-texture-prompts.md).

### ADR-543: One material a kind of bevel, a themed control looked at once a frame, one watch on the tree's new nodes (ADR-310, ADR-521, 2026-12-12)
**Status**: implemented (2026-12-12). Phase 4 of the [fourth code review's plan](../../docs/papers/code-health-plan-2026-12-11.md).

- **Why**: the plan held that a `ShaderMaterial` a bevelled control ends canvas batching at each of them. Measured, one material
  for every frame saves 3–15 % of a screen's canvas draw calls (text and pictures break most batches). The cost was work and
  garbage: about 500 materials alive on a game screen; a frame's constructor 714 B and its every `Refresh` about 672 B and
  10–18 µs (eight parameters set through new `StringName`s); and, not in the plan and the largest, `ThemedBevels` queued a
  deferred update on every `ThemeChanged`, each running whole refreshes: opening the hero screen ran 1,633 updates and 2,781
  refreshes (about 100 ms, 5 MB), one exchange action up to 3,426 updates (up to 529 ms, 13 MB). Four handlers on
  `SceneTree.NodeAdded` each paid 0.5–1.5 µs a node: under 1 ms in a hot-seat switch (10–69 nodes), about 13 ms at a game's
  start (3,600 nodes).
- **Decision**: every bevel frame of a kind (panel, slot, button) shares one `ShaderMaterial` holding the kind's uniforms. What
  differs a frame is an instance uniform on its canvas item (size, fills, the state's highlight, raise, rim tint, rim width and
  glow, the wear seed), sent only when it changes, through kept `StringName`s; colours go as `Vector4` (a `Color` given to an
  instance uniform is made linear). Instance uniforms keep canvas batching. A frame tuned by hand (the style sample) takes a
  copy of its kind's material. `ThemedBevels` looks at a control at most once a frame, at the frame's end, passes over a control
  whose box has not changed and replaces a frame only when its kind changes. `TreeWatch` (Godot.Shared) is the one subscriber to
  `NodeAdded`; views register with `Add<T>` and leave with `Remove<T>` on leaving the tree, and a handler that throws is reported
  without stopping the others (`UiSourceScanTests.OnlyTreeWatch_HandlesTheTreesNodeAdded`). `BevelFrame.Refresh` is split, so its complexity suppression
  goes (13 left).
- **Not taken**: one material for every kind (more instance slots for about 3 draw calls); the values through vertex colour or
  `CUSTOM` (instance uniforms batch); looking at the box on the host's draw instead of on `ThemeChanged` (draws come more often);
  the bevel shader in `ShaderWarmup` (it warms 3D shaders).
- **Checked**: frames of 40 scenarios (the menu, the HUD at its sizes and scales, mirrored and at 60 % opacity, the hero screen,
  towns, the exchange, battles, both style samples, ten editor scenarios) at noise level against the run before (a mean
  difference of at most 1.5, at most 0.14 % of pixels over 40; the outliers differ as much between two runs of the code before).
  Bevel materials alive 464–519 to 3; canvas draw calls 117 to 112 (HUD), 108 to 92 (town), 402 to 393 (hero screen); a frame's
  constructor and refresh 714 B and 672 B to 0; opening the hero screen about 100 ms to 3–8 ms and the frame's allocations
  7–10 MB to 3.9 MB; an exchange action up to 529 ms to under 10 ms, 15 MB to 2.2 MB; 4,000 nodes added 33 to 18 ms.
- **The limit it brings**: Godot keeps a block of its global shader buffer for every canvas item with instance uniforms, 4,096
  at the buffer's default size (`rendering/limits/global_shader_variables/buffer_size`). Counted: about 550 frames alive in the
  game whatever screen is open (its screens are built at the start), under 50 in the editor. With 5,000 more made on purpose
  Godot logged "Too many instances using shader instance variables" for each frame past 4,096, which fails a smoke scenario,
  and drew those with the shader's defaults. The buffer's size is raised if the count comes near.

### ADR-544: Artifact tiles share their rim boxes and build their tooltips when asked; the battle timeline is built once a frame (ADR-521, 2026-12-12)
**Status**: implemented (2026-12-12). Phase 4 of the [fourth code review's plan](../../docs/papers/code-health-plan-2026-12-11.md).

- **Why**: measured on the hero and exchange screens and the battle HUD. Every `ArtifactTile.Show` set six style overrides, each
  with a new pair of boxes, and Godot raises a theme change for every override call, an unchanged or absent one too; each change
  queued a `ThemedBevels` update. One refresh of the hero screen (113 tiles) cost 65–72 ms in those calls and about 2,700
  deferred bevel updates (85–135 ms, 3.7–5 MB) later in the frame. Every tile also worked out its whole tooltip at `Show`
  (about 85 KB a carried artifact). The battle view's `Idle` comes after every step it shows, so the timeline was rebuilt many
  times a frame (80 rebuilds in 4 frames of `game-battle-3d`, 64 in the one frame of a quick combat), most showing the same order.
  The spell book's two boxes a cell draw measured 208 B and 0.1–0.4 ms, and a cell draws only on change: left.
- **Decision**: a tile takes one box a rim colour and contrast, made once and shared by every tile and state (nothing edits a box
  once given). The two drop rings are shared the same way, by colour. It sets a style, the drop ring's box or the letters' look only when it changes, the six states as one bulk theme
  change. Its tooltip's details (what it gives, the relic or set, "Put on:") are worked out the first time the pointer or the
  focus comes to it, or Godot asks for the tooltip; the name and rarity are set at `Show`. `BattleTimeline.Show` works out the
  order at once (and so whether it shows) and builds the entries at the end of the frame, only when the order differs from what
  is shown (and not at all when the timeline has left the tree by then).
- **Not taken**: the timeline's entries updated in place (one build a changed frame is 2–10 ms); `BattleHud.Refresh` once a frame
  (it would run after `BattleInputController`'s hover on `Idle`, and the prompt would overwrite the hover's line); shared boxes in
  `SpellCell._Draw`; `HeroPortraitCard` updated in place (4–6 ms, 340 KB and 40 nodes a refresh: in the plan's open list).
- **Checked**: deferred bevel updates a scenario 13,796 to 1,247 on the hero screen, 12,296 to 1,077 on the exchange, 9,577 to
  1,055 for an artifact drag; a hero refresh's bytes 1.21 to 0.66 MB and its time on a quiet run 70–146 to 10–13 ms; tooltip
  details built 141 to 5; timeline builds 80 to 4 (`game-battle-3d`), 65 to 2 (`game-auto-combat`), 55 to 25 (`game-ai-spells`).
  Frames of 28 scenarios unchanged, the new `game-artifact-tooltip` among them (the tooltip and the status bar's line on hover
  match the code before frame for frame).

### ADR-545: The town screen's parts take the town's buildings themselves, and the lists wait while hidden (ADR-308, ADR-504, ADR-521, 2026-12-12)
**Status**: implemented (2026-12-12). Phase 4 of the [fourth code review's plan](../../docs/papers/code-health-plan-2026-12-11.md).

- **Why**: measured, the town screen refreshed whole on the town's buildings and governor, and so did each part and the open
  window, so one build rebuilt every part and the window twice in a frame (the Hall twice: 349 nodes and 343 KB each). At every
  speed but instant the window was filled again and then closed by the construction scene in the same frame. The quick-recruit
  row was rebuilt on every army move and trade (44 KB, 11 nodes) only because Recruit all lived in it. The town lists refreshed
  on every build anywhere, and the town and hero lists of a closed screen, or behind one, refreshed in every hot-seat switch.
- **Decision**: the whole town screen refreshes only on its town and owner, a decision over it, or the turn. The town's buildings
  and governor (`TownScreenEvents.OnBuildings`) are in each part's and each window's own list: an event several sections read
  goes in each one's list and never in the screen's too, so a part is rebuilt once a frame. The header with the income is a part
  of its own. Recruit all's state belongs to the town buttons; the quick-recruit row refreshes on the dwellings and the waiting
  creatures only (`OnWaiting`). A building put up in the shown town closes the open window at once when its construction scene
  will play (`TownScene3D.PlaysConstruction`: not instant speed, a plot the layout has). `TownListPanel` and `HeroListPanel`
  refresh through a `RefreshScheduler` with `OnlyWhileShown`; the town list takes builds, governors and renames of the listed
  player's towns only.
- **Not taken**: the Hall's affordability updated in place on a gold change (with the Hall open gold changes only by a purchase
  on the bottom bar, and a build changes every tile; a tile's cost is its widgets'); `OnlyWhileShown` for the minimap (it is the
  new viewer's and shown: its 2.8 MB a switch on 256² is the core layer's buffer, in the plan's open list); a town layout kept a
  faction for the switch (against ADR-308's one layout kept for video memory: 55–130 ms of a switch to another faction's first
  town on a loaded machine, in the plan's open list).
- **Checked**: smoke `game-town-hall-open` (instant speed: Recruit all and a build with the Hall open, each part following) and
  `game-town-build` (normal speed: the window closes before it is filled, the scene plays), with 23 more town, hero and hot-seat
  scenarios; frames of 22 scenarios compared before and after with no visible change (two differ by as much between two runs of
  the same code: the information window's place, the construction dust). A build with the Hall open at instant speed: the Hall
  filled once, not twice; at normal speed not at all. `game-hot-seat-shared`: the hero list refreshed 6 times against 10, the
  town list 2 against 10. A closed town screen rebuilds nothing on hero or army events (its parts stop at the shown town:
  0 nodes, counted over the hero, exchange and artifact-drag scenarios). `TownScreenPanel.cs` 1,357 lines (1,372), its family 3,017 (3,037).

### ADR-552: The models' two texture sets, 1024 and 256 px, drawn by the graphics level; the editor's Model textures preference (owner, CONT-8, ADR-429, ADR-437, ADR-530, ADR-531, ADR-533, 2026-12-12)
**Status**: implemented (2026-12-12); the ground clutter's set superseded by ADR-562 (always the light set). Rendering only: no rule, save, map format or LAN change. Adds a part to ADR-530's graphics levels.

- **Owner** (CONT-8): "introduce LOD/graphics quality setting, repackage glb models to 2 texture resolutions 1024 and 256 and use them
  according to LOD/graphics setting".
- **What the files were**: the scenery's and the objects' pictures are not inside the models but beside them (ADR-429, ADR-437): the
  scenery's 80 pictures at 1024 × 1024, 1024 × 768 (medium rocks) and 1024 × 512 (small rocks), PNG, imported VRAM-compressed with
  mipmaps (a 1024 normal map is 1.4 MB in video memory, a colour or ORM map 0.7 MB); the objects' 47 at 256 × 256; the clutter has none.
  All 45 scenery models together hold 117–125 MB of textures in video memory.
- **The tool** (`tools/model-textures.py`, Python with Pillow, re-runnable, `--check` writes nothing and exits 1 when out of date): the
  full set is each model where it is, a picture over 1024 px scaled down in place (none today); the light set is
  `models/<folder>/256/<name>.glb`, made for a model with a picture over 256 px: the same bytes when its pictures lie beside it (git and
  LFS keep one object for both), its pictures written at most 256 px into `256/textures/` (aspect kept: 256 × 192, 256 × 128), PNG kept;
  a model with its pictures inside is written again with them scaled. Normal maps are scaled as vectors and made unit length again,
  colour with alpha premultiplied, and a `MASK` material's picture keeps its share of texels over the cut-off (the pines' and the
  forest's leaves do not thin out). A new light file gets its full file's `.import` settings (VRAM, mipmaps, normal map); a light file no
  model asks for is removed. Today: 44 scenery models get a light copy (the grove has no pictures), the objects none (already 256 px).
- **Which set is drawn** (`ModelTextureSets` in Core; `GraphicsLevel.ModelTextures`): **High** the full set (the whole look, unchanged);
  **Medium** and **Low** the light set. `SceneryModels` reads a model's light copy where there is one and the full file otherwise, or
  when the copy does not load (not imported yet). The set is read when a map is loaded: another level shows on the models from the next
  game begun or loaded (the menu's tooltip says so); the rest of the level applies at once, as before.
- **The editor** (no graphics level; it draws every object of the map): a "Model textures" row in Preferences, Full (1024 px) by
  default or Light (256 px), from the next map opened (`EditorPreferences.ModelTextures`, `model_textures` in `editor-settings.cfg`).
  No own row in the game's Settings tab: ADR-530 chose three named levels over a switch for each effect.
- **Levels of detail**: the importer's mesh LODs were already on for every model (ADR-429). A coarser LOD threshold was measured and not
  taken: in the editor on the benchmark map 4,087,921 primitives at Godot's 1 px, 3,731,790 at 2 px (−9 %), 3,435,523 at 4 px (−16 %),
  3,067,641 at 8 px (−25 %), because a model's instances are drawn per 32-tile square and a square takes one level by its nearest
  point; above 2 px a whole square changes detail at once (pop-in), and no GPU time gain showed through the runs' noise.
- **Measured** (the 256² benchmark map; the machine was loaded by other sessions throughout, so times varied two- to threefold between
  runs and only counts are firm): in isolation (Godot, all 45 scenery models loaded) textures in video memory 117–125 MB → 7.6–15 MB, and
  for five large models (three huge rocks, the forest, a large rock) the textures' reading 161–226 ms → 120–138 ms (per-file overhead
  stays), the meshes' 80–90 ms either way. The editor's video memory 618–622 MB → 567–568 MB (−52 MB), draw calls and primitives the
  same (2,454 / 4,087,921), its GPU frame unchanged (the models' cost is their 2.9 M triangles, not their textures). The game at Medium
  659–682 MB → 655–657 MB at idle and 688–720 → 673–690 MB at the end (the players of a first day see few models); the hot-seat
  switch's `MapObjectsView` the first time large models show 285–406 → 191–326 ms. Budgets kept (High is unchanged).
- **Looks**: the light textures are not visible at the default and middle zooms; at the closest zoom they are softer (a fire rock's
  cracks blur), nothing breaks; leaves keep their outline. Smoke scenarios `editor-scenery-models`, `editor-scenery-models-light`,
  `game-scenery-models`, `game-scenery-models-medium` on `tools/smoke/scenery-models.ewmap.json`.
- **Not taken**: the light set at High (softer at the closest zoom); 512 px as the proposal had it (the owner chose 1024 and 256); a
  coarser LOD threshold (above); JPEG for opaque colour (the copies keep the full files' `textures/*.png` names so they stay byte for byte
  the same); switching the set at once (all objects drawn again; the next map load is enough for a setting changed rarely); copies of
  models whose pictures are 256 px already.
- **Open**: the switch's first read of large models is still mostly per-file and mesh time (about 9 ms a texture file however small,
  15–20 ms a model's meshes); the editor's 60 fps needs fewer triangles (smaller squares for LODs, or lighter meshes), not textures.
- **Docs**: [presentation.md](../../docs/design/presentation.md), [architecture.md](../../docs/technical/architecture.md),
  [development.md](../../docs/technical/development.md) (Model texture sets, Editor timing),
  [environment-prompts.md](../../docs/content/prompts/environment-prompts.md), [map-object-prompts.md](../../docs/content/prompts/map-object-prompts.md).

### ADR-553: The owner's notes of 2026-12-12: a shot's penalty beside the cursor, a green check mark for a town that built today, hero portraits as tall as the town pictures, war machines in colour (ADR-204, ADR-309, ADR-421, ADR-461, owner, 2026-12-12)
**Status**: implemented (2026-12-12). The owner's four raw notes in ideas.md.

- **Why**: four UI notes. A shooter's player could not see how much of a shot a range, a wall or a rock takes before firing. The town
  list dimmed its hammer once a town had built, which read as "can't build" rather than "done today". The hero list's portraits
  (48 px) stood shorter than the town list's pictures (60 px) at the other edge. And with the default aluminium Icons look a war
  machine showed silver in battle and on the hero's machine row next to the coloured creatures, so an owned machine and an empty
  slot looked alike.
- **Decision, the shot's penalty**: while the battle cursor is a bow or a broken arrow over a stack it can shoot, a badge at the
  cursor's bottom right shows the share of its damage the shot keeps, as a fraction: the ranged penalty (distance and cover, less
  Marksmanship; ADR-070, ADR-072) as (8 − penalty)/8, times 1/2 into or out of Darkness (ADR-149). These are the two multipliers the
  damage calculator applies to a shot alone. The stacks' own numbers (attack against defense, skills, spells, luck) stay with the status
  bar's estimate (ADR-314). The fraction is in lowest terms (7/8, 3/4, 1/2, 7/16) with the denominator capped at 16. Today's rules make
  nothing finer; a finer fraction would be rounded to the nearest sixteenth and never shown as nothing. A whole shot (1/1) shows no
  badge. Core: `ShotFactor` (`For`, `FromPenalty`, `Of`), `BattleCursors.Choice`, `CursorChoice.Shot`. The badge is the days
  badge's plate and font (ADR-204), now `CursorBadge` with a slash glyph, drawn by `GameCursors`.
- **Decision, the town list's mark**: `BuildingTree.MarkOf` gives `TownBuildMark`. The keep with a laurel wreath once nothing is left to
  build, also on the day the last building went up. Otherwise a green check mark on a day the town has built (`TownRules.HasBuiltToday`).
  Otherwise the hammer. The check mark is the existing aluminium confirm icon tinted with `UiTheme.BuiltTodayMark`; no new art is needed.
  The list already refreshes on `TownBuilt`, `DwellingBuilt` and `TurnStarted`.
- **Decision, the hero list**: an entry's portrait is as tall as a town's picture in the town list. Both are 60 px with a 2 px inset, and
  both entries are 64 px tall: `UiSizes.ListPictureHeight`, `ListPictureInset`, `ListEntryHeight`. The portrait is drawn as a picture
  inside the entry, as the town's is, no longer as the button's padded icon. The difficulty pieces, which borrowed the old portrait size,
  keep their 48 px.
- **Decision, the war machines**: a machine is shown in colour wherever it appears, whatever the Icons setting. That covers the hero and
  exchange screens' machine slots, the tavern's card, the blacksmith and the war machine factory, the battle's timeline and stack panel, and
  a battle's loss row (a machine id now finds its icon, `WarMachines.TryKindOf`). The silver (aluminium) picture only
  draws an empty war machine slot, dimmed (`HeroIcons.EmptyMachineSlot`). This widens ADR-461's coloured machines from the hero
  screen to everywhere.
- **For the checks**: `--show-cursor` draws the cursor as a picture over everything (`CursorMirror`, composed by the game app only with
  the flag). Movie Maker's frames hold no system cursor, so this is the only way a smoke shot can show the badge.
- **Not taken**: showing the full damage multiplier (attack/defense, skills, spells) on the cursor. The status bar already gives the
  damage range, and a fraction of everything would change from stack to stack. Also not taken: changing the damage calculator's integer
  steps to apply the fraction in one multiply, which would move pinned digests. Also not taken: a new "built today" icon prompt (the
  tinted confirm mark reads well). And not taken: keeping a silver machine in the battle timeline under the aluminium look.
- **Docs**: [presentation.md](../../docs/design/presentation.md) (hero list, town list, cursors, icon looks, paper doll),
  [combat.md](../../docs/design/combat.md) (ranged penalty), [icon-prompts.md](../../docs/content/prompts/icon-prompts.md) (war machines).

### ADR-554: The nature models: trees, shrubs, obstacles, remains, a hamlet and ground plants from the owner's packs, each for several grounds, drawn turned and sized from the tiles (owner, ADR-157, ADR-425, ADR-429, ADR-489, ADR-552, 2026-12-13)
**Status**: implemented (2026-12-13). ADR-724 supersedes the game video memory limit. ADR-561 partly supersedes the stony clutter (the catalog's stones join a ground's own). Rendering and data: the obstacles, skeletons and hamlet are new scenery rows (`scenery.csv`), so the
generator gives other maps (ADR-555); no rule, save format, map format or LAN change. Replaces the scenery's tree, forest and dead-tree
models (ADR-429) and the vegetation pieces of the ground clutter (ADR-425, ADR-441).

- **Owner**: "zip archives in this directory hold 3d glb models mostly for trees, bushes and walkable clutter … use them in the project;
  in map editor and during map generation categorise all models by terrain landscape … do not reserve single model for single terrain …
  each tree … variate each model by +/-10% size, also rotate randomly … some non tree type objects may only be suitable/built to be
  observed from one direction - rotate them +/-45 degrees … drop existing trees and ground clutter that has noticeably lower visual
  quality … update Ember March and few other maps … if something is off with 3d model quality - notify me". Then: "make large trees and
  other big objects … 15-20% bigger on average", and three more packs (creature remains, giant skeletons, a medieval hamlet).
- **Intake** (`tools/nature-models.py`, re-runnable, `--check`): 31 packs the owner generated with ChatGPT, 286 models into `models/nature/` and `models/clutter/` under
  this project's names, the packs' collision hulls left out (the map blocks by tiles), embedded pictures taken out beside the models
  (deduplicated; `ModelTextureFilesTests` checks only pictures beside a model) and given `.import`s; the light set by
  `tools/model-textures.py` (ADR-552).
- **The catalog** (`src/Core/data/scenery-models.csv`, `SceneryArt` in Core.Domain, embedded): each model's role (tree 59, dead tree 17,
  shrub 12, obstacle 126, clutter 72), the scenery row it is the model of (an obstacle's), what it may stand for elsewhere (`tree`,
  `pine`, `dead-tree`, `bush`, `undergrowth`, `accent`, `dead-accent`, `mushrooms`, `bones`, `tuft`, `flower`, `reed`, `litter`), the grounds
  it suits (two or more, refused otherwise; a row's model takes its row's), its facing (`front`: made to be seen from +Z, 22 models), a
  weight and, for a large piece, its size in tiles a metre. Drawing only: nothing a rule, the AI or a save reads.
- **New rows**: 102 one-cell obstacles of their own (kinds `outcrop`, `cactus`, `marsh`, `thicket`, `relic`) and the fallen tree
  (`deadwood`, 2 cells); 9 giant skeletons (`skeleton`) and 6 hamlet buildings (`hamlet`), their footprints the cells their collision
  outline covers two fifths of at the drawn size (2–13 cells). The 9 small remains dress the bones rows.
- **The look** (`SceneryDressing` in Core.Domain): a tree, forest, dead-tree, bush, mushroom, bones or flower row is drawn from the
  catalog, a model a blocked cell made for that cell's ground; a pine row prefers conifers, else any tree. A 7 × 7 stand picks one species
  for 55 % of its trees and another for 25 %, the rest by weight, so woods read as woods of their ground. Groups of four cells or more get
  a smaller tree where four cells meet (55 %) and shrubs (a third of the open sides) or a log or stone (a tenth) along their edge; a lone
  tree a shrub (a fifth) or a stone (a tenth) at its foot; a dead tree a snag or tangle (a fifth). Every model is sized 1 ± 0.1 and turned
  at random; a `front` model within ±45° of its piece's orientation; a model larger than a tile within ±7° of its footprint's way (end for
  end when it may face any way, any quarter when square). All of it is hashed from the tile, so nothing is saved, the editor and every
  game draw the same piece alike, and maps made before look the same.
- **Sizes** (`SceneryModels.BaseScale`): trees a tenth of a tile a metre, at most 1.9 tiles tall and 1.5 across; shrubs a third, at most
  0.95 across; obstacles half, at most their footprint; then trees, dead trees and obstacles 1.18 times that (the owner's 15–20 %), so
  crowns and edges reach a little over their tiles; skeletons 0.36 and the hamlet 0.32 tiles a metre before it; ground plants 1.6 times
  their size.
- **Ground clutter**: tufts, flowers and reeds are the catalog's plants for the tile's ground, a 16 × 16 square drawing at most three
  tuft models, two flowers and two reeds (so the ground grows in patches, and the batches stay few); litter (leaves, twigs, cones, logs,
  fungi) does not sway. Pebbles and bones keep the stony low-poly pieces (no pack has mineral clutter).
- **Materials**: obstacles, remains and buildings tint grey detail pictures and shared atlases by vertex colour, which Godot's glTF import
  leaves off; the views turn it on for every nature model's surface with colours (the packs' readmes ask to keep it). The swaying shader
  (ADR-489) now carries a model's normal map, roughness map and channel, and lets light through cut-out leaves (`backlight` 0.25).
- **Dropped**: the 21 tree, forest and dead-tree models of `models/scenery/` and their 18 pictures (low-detail cards beside the new
  trees), and 35 vegetation clutter models (vertex-coloured tufts, flowers, reeds and the like, 5–11 KB each). The rocks stay (they match).
- **Quality notes** (the owner asked to be told): the woodland obstacles are more stylised than the stone and desert ones; a few tropical
  trees are very tall or wide (kapok, meranti and rainbow eucalyptus 23–24 m, banyan and poinciana about 20 m across: they reach the
  1.9-tile cap and are drawn smaller than their neighbours look); some palms' leaf pictures have no alpha (their blades are geometry, so
  they draw right); a few collision hulls stand taller than the art (river shingle, chalk scree; unused); two packs both had a
  `clutter_wood_sorrel` (one renamed); nothing broken.
- **Built-in maps**: Ember March, Two Towns, Frostfang Pass and Four Banners got woods, stones and remains (Ember March a dragon's skull
  and a coiled wyrm on its lava), each on its own ground, closing no way (`BuiltInSceneryTests`).
- **Prompts dropped**: the prompts of the removed models (`plants.md`, the forests of `large-scenery.md`, the vegetation pieces of
  `ground-clutter.md`); the stony clutter's stay.
- **Cost**: the repository grows by about 500 MB of models and pictures in the large-file store (the light copies are the same bytes).
- **Measured** (the benchmark map, generator 28, `tools/probes.ps1`): the game 549 draw calls idle and 561 panning (the budget 573
  holds), 1,169,708 and 1,225,737 primitives (700,582 of them shadows), 706–726 MB of video memory; the idle frame's GPU time 7.9–8.5 ms
  (8.3 before). The scenery's shadows, the ground clutter and the swaying shader each cost at most 0.3 ms of it. The editor 3,198 draw
  calls, 6,426,339 primitives, 931–950 MB (2,454, 4,087,801 and 606 before): each dressed piece is several models of 4–6 k triangles,
  their full textures (the editor's default set, ADR-552). Budgets set a tenth over (`GameTimings`: 1,348,000 primitives, 800 MB;
  `EditorTimings`: 3,550 draw calls, 7,100,000 primitives, 1,045 MB). Frame rates on the test laptop came at 110, 64 or 32 fps from run
  to run with the same GPU time (presentation locked to 60 or 30 Hz; ADR-536's slow runs), so they say nothing of this change. Medium and
  Low draw the light textures (ADR-552), the clutter plants too.
- **Not taken**: one model reserved for one ground (the owner); saving each model's choice, turn and size (the tiles decide them, so old
  maps and the editor agree without a format change); the packs' collision hulls (the map blocks by tiles); generic tufts as a fallback
  (every ground with tufts, flowers or reeds has catalog plants).
- **Tests**: `SceneryArtTests` (two grounds or more and the file there; each dressed row drawn on each of its grounds; the same piece
  alike; ±10 %; ±45° for a front model; a large one along its footprint; stands; pines; the catalog's refusals), `BuiltInSceneryTests`.
  Smoke scenarios `editor-nature`, `editor-nature-remains`, `game-nature` on `tools/smoke/nature.ewmap.json`.
- **Docs**: [adventure-map.md](../../docs/design/adventure-map.md) (nature models), [presentation.md](../../docs/design/presentation.md)
  (ground clutter, a living world), [development.md](../../docs/technical/development.md) (nature models),
  [architecture.md](../../docs/technical/architecture.md) (the map views).

### ADR-558: The memory setting: town layouts kept a faction where the machine has room, a loading panel where it has not (owner, TOWN-24, ADR-306, ADR-308, ADR-530, ADR-545, 2026-12-13)
**Status**: implemented (2026-12-13). Presentation only: no rule, save, map format or LAN change. One more field in the settings file
(`interface.memory`, Auto when missing or unknown). Amends ADR-308's one kept layout (now the Keep less mode, and Auto's floor).

- **Owner** (TOWN-24): "possibly we could introduce internal settings/mode - for low memory hardware : to load factions that are owned
  by all players if there is enough memory otherwise - show loading bar; could also be applied to other memory consuming things;"
- **The setting**: `InterfaceSettings.Memory` (`MemoryMode`: Auto, the default; Keep more; Keep less), in the game menu's settings
  beside the graphics level (F10, `settings.memory*` in the text table). Saved as `"memory": "Auto" | "KeepMore" | "KeepLess"`; an older
  file without it, or a number the game does not know, reads as Auto (an unknown name, as for the graphics level, leaves the file unread
  and every setting at its default).
- **The policy** (`MemoryPolicy`, Core.Domain/Presentation, engine-free): a view names what it keeps as a `MemoryUse` (its log name,
  main memory each, video memory each, the most worth keeping) and asks the policy built from the setting, the graphics level and
  what the machine reports (`MachineMemory`: Godot's `OS.get_memory_info()` "free" and "physical", read by `MemoryPolicies` in
  Godot.Shared/Effects when a game begins and when the memory setting or the graphics level changes).
  - `Keeps(use)`: Keep more the most; Keep less one; Auto one on the Low graphics level (weak machines) and on a machine reporting
    nothing, else `1 + (free − 2 GB) / bytes each`, between one and the most.
  - `HasVideoRoom(use, used)`: whether one more may be loaded to keep: always (Keep more), never (Keep less), Auto while the video memory
    in use plus two more (the one kept and one a screen may still have to load) stays within `TownSceneBudget.VideoMemoryBytes`
    (1 GB, ADR-308): up to 832 MB for town layouts.
  - `IsOverVideoBudget(use, used)`: Auto only, no room left for one more to load (over 928 MB for town layouts): one kept thing goes.
    Loading only with room and letting go only when over leaves what is kept between the two alone (with no gap Auto rebuilt a layout
    on every switch). The margin of one is needed because Godot counts video memory let go a frame late and some only after a .NET
    collection: with the ceiling at the 1 GB itself, `game-town-budget-kept` reached 1,044 MB.
  - The game's log says what the policy keeps (`Memory (Auto, graphics High, 27.5 GB free): keeps 8 town layouts`).
- **Town layouts** (`MemoryUses.TownLayouts`: 128 MB main memory, 96 MB video memory, at most 8 — a faction for each of eight players):
  `TownScene3D.Memory` takes the policy; `KeptTownLayouts` keeps the layouts besides the one used last, built and dressed out of the
  tree, the one used last first; the one used longest ago goes first, past the count, before a new layout loads without video room,
  and once a use finds the video memory over the budget. A kept layout freed takes its meshes and pictures at once (ADR-308's rule).
  - Which factions: those of the towns of the persons at this screen (`TownArrival`, the current player first), after the current
    player's first town (ADR-306's `Prepare`); `PrepareLater` queues them on the loader (`TownLayoutLoader.Many`) while fewer than the
    count are built or waiting and the video memory has room. The computer's players' towns are never opened on this screen, so their
    factions are not loaded ("owned by all players" read as all the players at this screen).
  - A layout prepared in the background is built in one frame and its plots dressed in the next (two frames of 7–90 ms, not one).
- **The loading panel** (owner: "otherwise - show loading bar"): a town whose layout is neither built nor in from the loader
  (`TownScene3D.Open` returns `TownSceneShow.Loading`) shows the screen's backdrop with a bevelled panel "Loading the town…"
  (`TownLoadingPanel`, `town.loading`) for one frame, then the layout is loaded and built on the game thread and the scene raises
  `LayoutLoaded`, on which the screen shows the town. A town shown before stays open under the panel, so the map does not come back for a
  frame. No progress bar: the load is one synchronous step after the panel is drawn, with nothing to count. The open's time on the
  budget overlay (`LastOpenMilliseconds`) includes the wait.
- **Measured** (`tools/perf-game.ps1`, the benchmark map Eight kingdoms 256² generator v28, 8 persons, 4 town types held, 16 switches;
  `-Memory` and `-Switches` added; the GPU and CPU times and counts trusted over fps, which jumps 110/64/32 on the laptop):
  - A layout: 32–75 MB of video memory (the four held: +54, +75, +32, +63 MB) and 5–10 MB of static memory. Built from files in
    23–118 ms on a loaded machine (9–16 ms quiet), dressed in 27–95 ms the first time; a kept layout dressed again in 1–18 ms.
  - Quiet machine: Keep less idle 747 MB video memory, 856 MB at the end, every GameTimings budget met; Keep more idle 906 MB, 1,008 MB at
    the end. The switches' times are the same (second round 54–102 ms against 59–94 ms, mean about 77 ms both): the layout is built and
    dressed in the frames after a switch, not in it (ADR-306 already). Idle GPU 8.6 against 9.3 ms. Orphan nodes 615 against 2,073
    (the kept layouts out of the tree).
  - Auto on the same machine (27.5 GB free: 8 kept by count) keeps the four layouts after the first round and builds none again (only the
    dressing, 1–18 ms), idle 883 MB; Keep less builds a layout again in nearly every switch (23–118 ms plus 27–95 ms of dressing).
  - Opening a town of a faction not kept (`game-town-budget`, Keep less, ] through eight types): 40–370 ms under Movie Maker on a quiet
    machine, 0.3–5.2 s on one loaded by other work (frames of 150–870 ms GPU time), against 10–250 ms before with the layout loaded in
    the open's frame: the open's time now counts the panel's frame and the build's, which the player sees as the panel rather than a
    frozen map. A town kept opens in 11–15 ms quiet. Video memory with Keep less 677–961 MB over 16 opens (the 1 GB held).
  - Godot's threaded load finishes a layout's many resources a frame at a time: 1.3–6.6 s under Movie Maker. Hence the synchronous
    build after the panel's frame for an open; the loader's threads stay for the background `Prepare`.
- **Budgets**: GameTimings stays as it was (800 MB video memory, 400 ms a switch); `perf-game.ps1` checks with Keep less by default, so
  the map's video memory budget keeps measuring the map with one layout. With Auto or Keep more the idle video memory is over 800 MB by
  the layouts kept, which is the point; the town scene's 1 GB (ADR-308) is what Auto holds to. Smoke `game-town-budget` runs Keep less
  (the town scene's budget as before), `game-town-budget-kept` Auto (three to five layouts kept, at most 993 MB).
- **Tests**: `MemoryPolicyTests` (the default, each mode, Auto by free memory 0 / 2 / 2.25 / 2.75 / 4 GB, Low graphics, unknown memory,
  the town layouts' numbers, `Of` normalizing, the video room and the over-budget gap); `SettingsFileTests` (the mode kept, Auto from an
  older file and from an unknown value); `LocalisationTests` and the size ratchet as they were (`TownScreenPanel` 1,357 to 1,377 lines of its 1,380 for the loading panel's wiring, its family 3,037 of 3,040: the next town-screen change moves the panel's wiring into a class of its own; `TownScene3D` 787 of 800 after `KeptTownLayouts` and `TownSceneShow` moved out) (`KeptTownLayouts` and `TownSceneShow`
  their own files, `TownScene3D.cs` 787 lines). Smoke: `game-town-loading` (Keep less: the panel drawn over the backdrop, the town in
  the next frame), `game-town-budget` (Keep less, 677–961 MB), `game-town-budget-kept` (Auto, at most 993 MB), with `game-town-open`,
  `-arrival`, `-route`, `-build`, `-hall-open`, `-layouts`, `game-hot-seat-shared` and `game-graphics`.
- **Docs**: design/presentation.md (the Memory setting, the F10 list, the town screen's loading panel), technical/architecture.md
  (`MemoryPolicy`, the town scene), technical/development.md (perf-game's `-Memory` and `-Switches`, the two budget smokes).
- **Other memory users the policy can take** (not applied yet; each a `MemoryUse` and a view asking `Keeps`): the scenery models of
  both graphics levels' texture sets (ADR-552) kept on a level change; the battle fields' scenes and the siege layouts kept between
  battles; music and ambient streams kept decoded; the minimap's layer buffers (2.8 MB a switch, ADR-545's open list) kept per person;
  the hero and town portraits warmed at a game's start; the other level's adventure chunks kept built after a level switch.
- **Not taken**: a progress bar (nothing to count in one synchronous build; a panel says the same); the open waiting for the loader's
  threads (seconds, above); instantiating the layout on a thread (Godot's scene instancing belongs on the main thread for a tree that
  joins it); `GC.Collect` after a layout goes (the wrappers' lag is below); the video card's total memory in the policy (Godot has no
  API for it; the used count and the fixed 1 GB stand in); the free memory read again every turn (read at a game's start and on a
  setting change).
- **Open**: the video memory still climbs 25–60 MB per town type opened until .NET collects (Keep less from 719 to 955 MB over 16
  switches; the same before this change, 688–899 MB in `game-town-budget`): some wrappers keep their resources until a collection, not
  freed at once as ADR-308 means; the budget measured on the reference PC and the Deck (ADR-308's open item) now for both modes.

### ADR-563: The models simplified where their size on the map does not call for their triangles, within half a percent of their shape; the owner's frame budgets for the nature packs (owner, ADR-521, ADR-552, ADR-554, ADR-562, 2026-12-13)
**Status**: implemented (2026-12-13). ADR-722 supersedes the editor video memory limit. Rendering and tools only: no rule, save, map format or LAN change. Settles ADR-562's missed
budgets.

- **Owner**: "lets go both ways: increase budgets - Game, primitives (still / panning) to 2M; Game, draw calls while panning to 1k;
  Editor, primitives to 11M; Editor, video memory to 1.9Gb; Simplify the new packs - for both new big meshes, bring them down to be below
  10k if possible without sacrificing quality; also go through other/existing meshes - compare amount of geometry to their size on map,
  if they stand out too much then try optimising them as well, especially clutter models", then "do not treat 10k triangle limit as
  strict, if model quality goes down too much, amount of geometry can exceed 10k budget".
- **Budgets** (`GameTimings`, `EditorTimings`): the game's draw calls 573 → **1,000** and primitives 1,348,000 → **2,000,000** (its video
  memory stays 800 MB); the editor's primitives 7,100,000 → **11,000,000** and video memory 1,045 → **1,900 MB** (its draw calls stay
  3,550). They no longer sit a tenth over the benchmark map: the owner's room for more nature packs.
- **What stood out**: the 574 models' triangles against their size on the map (`scenery.csv`'s footprint, the catalog's role): obstacles
  a median 9.7 k but 140 over 10 k (set 4's one-cell pieces a median 15.3 k, the spruce bowl 32.9 k on two cells); catalog clutter a
  median 1.3 k but 42 over 2.5 k (up to 7.6 k for a piece half a tile wide); map objects up to 30 k on one tile (Pandora's box, the
  loot corpse). Trees (median 6.5 k), shrubs and the scenery rocks are in line with their size.
- **The tool** (`tools/simplify-models.py`, gltfpack 1.3 from npm): a goal by role and footprint (an obstacle 8 k on one cell, 10 k on
  two, 12 k up to four, 16 k up to nine, 20 k beyond; a dead tree 8 k, a tree 10 k, a shrub 6 k, catalog clutter 2 k, a map object 8 k),
  simplified with normals, colours and texture coordinates weighed in, never past an error of **0.5 %** of the model's size: a goal, not
  a cap. A mesh of hard edges and seams everywhere is tried again across its seams (`-sp`), except clutter. The pictures stay beside the
  model (`-tr`), the attributes plain (`-noq`). The result carries `asset.extras.simplifiedFrom`, the hash of its source: running again
  changes nothing, and `nature-models.py` takes it for its pack's own (all five pack folders check with no change).
- **How the limits were set**: each candidate rendered beside its original in a scratch Godot project, close up and orthographic. At 1 %
  the shapes held but small separate parts went (a prickly pear's spines, a turf roof's tufts, seed heads); across seams at 1 % grass
  blades folded into shards and grass tufts vanished; leaf cards (alpha cut-out, the treeline and backwater packs' crowns) came out
  coarser even within seams. Hence 0.5 % throughout, clutter never across seams, a model with a cut-out material left alone (19, 0.41 M
  triangles), and `KEPT` for two stony clutter pieces whose one-triangle grass blades shorten at any useful limit (rubble heath, pebble
  crescent). At 0.5 % the spot checks match their originals, and the smoke maps at play distance cannot be told apart.
- **Result**: 115 models simplified, 1,645,945 → 1,240,485 triangles (49 across seams): set 4's 58 obstacles 986 k → 741 k, 33
  earlier obstacles and buildings 529 k → 394 k, 22 clutter pieces 85 k → 64 k, the loot corpse and the traveller's wagon 46 k → 41 k;
  49 others stop within a tenth of their source at the limit and stay as they were (Pandora's box among them). Many keep more than 10 k,
  as the owner allowed. Their light copies made again (`model-textures.py`).
- **Measured** on generator 32's map (Eight kingdoms at 256, seed 1): the game 561 draw calls idle and 574 at the pan's peak (1,000),
  1.34 M primitives idle and 1.46 M at the peak (2 M; 1.42 M and 1.54 M before), 757 MB (800); the editor 3,341 draw calls (3,550), 8.25 M
  primitives (11 M; 8.68 M before) and 1,264 MB (1,900; 1,288 before), with the graveyard's weight at 3 (ADR-562). Godot's own levels of detail already thin the far models, so
  the saving shows most close up and in the editor. The times on this laptop vary by run (the same build idled at 83 and 56 fps; a start
  of 6.0 to 7.1 s against 7 s).
- **Docs**: [development.md](../../docs/technical/development.md) (the toolchain's gltfpack, the intake's order, the tool, the budgets'
  origin), [environment-gaps.md](../../docs/content/environment-gaps.md) (the triangle counts new models should come in at).

### ADR-565: The model tools in the repository: the packs' notes kept, catalog rows from a spec, originals kept and compared by eye; what lies outside the repository written down (owner, ADR-554, ADR-563, ADR-564, 2026-12-14)
**Status**: implemented (2026-12-14). Tools and docs only: no rule, map, save or generator change.

- **Owner**: "move stuff that can be lost by whipeout or is unavaliable on other machine but useful for progressing the solution
  further; also document them if needed - so that agent on other machine could pick it up quickly". Until now the catalog rows of each
  model set were written by a scratch generator that held every set's table and read the unzipped packs' outlines, the simplified
  models were checked in a scratch Godot project, and some working knowledge lived only in one machine's agent memory.
- **The packs' notes** (`tools/model-packs/<pack>/`, 66 packs, about 1 MB): each pack's footprint or bounds JSON, index CSV and readme,
  as supplied; `tools/nature-models.py` keeps them on every intake. The packs themselves (about 300 MB a set) stay with the owner.
- **Catalog rows from a spec** (`tools/scenery-rows.py`): one CSV line a model (kind, name, grounds, facing, scale, seat, dresses, or a
  footprint given), appended to `scenery-models.csv` and `scenery.csv` with each obstacle's footprint worked out from its pack's outline
  (the scratch generator's rule, now centred on the model's origin as the game draws it: it gives back all 247 footprints the catalog has
  from an outline); `--footprints <pack> --scale` to choose a scale. The catalog files stay the one source: the tool only appends, and
  refuses a model or row already there, a missing GLB and fewer than two grounds. The scratch generator's tables are not kept.
- **Originals kept and compared** (`tools/simplify-models.py --keep <dir>`, `tools/compare-models.py`, `tools/model-compare/`): each
  model the simplifier changes is copied first; the comparison renders each original beside its model close up, tinted by its vertex
  colours as `SceneryModels.TintByVertices` does, and makes contact sheets with the triangle counts, in `.compare/` (git ignores it).
- **Written down** ([development.md](../../docs/technical/development.md)): the toolchain's Python and Pillow; the import's churn of
  tracked `.import` files; "Outside the repository" (the packs, the tools to install, the local output folders); "Working with agents"
  (fan-out agents on Opus, merging agents' worktrees, the smoke suite's length, a LAN check in Godot, the flat grass texture), moved from
  one machine's agent memory; a pointer in `CLAUDE.md`'s commands.

### ADR-571: Landscape variants, resource sites and grass (2026-12-14)

**Status**: implemented

The landscape catalog maps named editor objects to the existing blocking footprints. The generator samples
only the base rows so art additions do not alter its weights, work counts or replay results. Existing rows
select art by the majority terrain and position, independent of the gameplay random stream. Explicitly
placed variants keep their chosen art. Geometry uses the original footprint centre and map orientation.

The six resources have working mines, abandoned mines and deposits. The obelisk uses the same source
pack. Shared 256 px PBR textures and vertex colours keep these models available at either texture setting.
Terrain-specific stone scatter stays rigid. The grass shader maps the original albedo to moss and olive
using height while retaining the owner's detail maps. The final grass colour is halfway between that
grade and the original in approximate perceptual space.

### ADR-572: Road surfaces and map startup (2026-12-14)

**Status**: implemented

The three road materials supersede the painted road strips in ADR-428. Dirt has worn tracks, gravel has
fine aggregate and cobblestone uses small irregular fieldstones. The shader samples in world space so the
same pattern runs across forks and chunk boundaries. Bend the ribbon and joint vertices together before
sampling ground height. The links, movement costs, river art and saved maps are unchanged.

Parallel Godot 4.8 editor runs stalled while setting the terrain shader and collecting threaded strip loads.
Load path resources on demand and defer scenery loading until after terrain setup. This trades startup
parallelism for predictable ordering. Later bulk scenery redraws can still prefetch (ADR-531).

### ADR-573: Rolling ground and shorelines (2026-12-14)

**Status**: implemented

Keep authored heights, movement rules and existing cliff materials. Apply deterministic low swells to the
render surface, limited to 0.28 tile above or below the base to keep roads and model bases close to the
ground. Fade them out at low elevations to preserve the waterline. Mesh updates use the same coordinates
as point samples for picking and placement, including the moving selection ring.

Vary grass colour using the grass layer's contribution. Soften boundaries between terrains while retaining
the narrower blend for shifted copies of one texture. Low banks near water receive granular sand with a
darker, smoother wet edge. Limit the extra tile reads to low, gently sloping ground. Use the existing
water surface and atmosphere.

### ADR-574: Zone atmospheres (2026-12-14)

**Status**: implemented

Use an optional, independent map layer so a designer can give two regions of the same terrain different
looks without repurposing start zones. Template v14 can choose a preset on a separate seeded stream. Map
v51 stores the resolved cells as horizontal runs. Both fields are optional. Older maps get automatic
biome selection. Explicit Weekly keeps the traditional light on a region. Gameplay ignores the layer.

Keep one sun direction for consistent shadows. The ground samples a filtered tint and wetness map while
the camera blends light, mist, wind, particles and ambience over explored tiles. Do not mix the previous
viewer's environment into a new player's. Use the same presentation code for an editor preview without
enabling the editor's sun shadows. See [presentation](../../docs/design/presentation.md) for the controls.

### ADR-575: Game interface art direction (2026-12-14)

**Status**: accepted

Use Dark Court for shared game controls, Illuminated Manuscript for narrative and reading surfaces,
and Compact Command for data-heavy views. The three directions can coexist within a screen. Keep a
common meaning for selected items, focus and primary actions. The owner accepted the art directions.
Individual layouts, shared interaction proposals and rollout order remain under review in the
[game UI review](../../docs/papers/game-ui-review-2026-12-14.md).

### ADR-576: Shared game interface rules (2026-12-14)

**Status**: accepted. ADR-691 supersedes the default for control labels.

Adopt the seven [shared rules](../../docs/papers/game-ui-review-2026-12-14.md#accepted-shared-rules)
for window sizing, navigation, readability, interaction, economy, information and responsive layout.
Use the numeric readability targets for design and testing. This resolves the pending shared rules
in ADR-575. Individual screen layouts and implementation order remain under review.

### ADR-577: Main menu priorities (2026-12-14)

**Status**: accepted

Use the [approved main menu layout](../../docs/papers/game-ui-review-2026-12-14.md#screen-proposals).
Give a valid save a prominent Continue action, keep primary play options together and retain direct access
to secondary activities. Keep Quit separate to reduce accidental exits.

### ADR-578: Adventure guard models (2026-12-15)

**Status**: implemented

Use the [guard pipeline](../../tools/guards/README.md) to turn each portrait into a textured relief mesh
for the adventure camera. Keeping the painted pose and materials preserves the identity of each upgrade.
The map uses the creature remembered by the viewer (ADR-541), with the old figure as a missing-asset fallback.
Idle motion runs on batched meshes with a phase per tile. The inferred back shares the front painting,
so these models are specific to the limited adventure camera and do not replace battle figures.

### ADR-579: Shared scenery geometry (2026-12-15)

**Status**: implemented

The terrain comparison found repeated shapes across biomes. Keep named editor choices, saved identifiers and occupied
cells stable while sharing the mesh. Use the [asset pipeline](../../docs/technical/development.md) to generate surface
finishes. Allow only transformations compatible with the footprint. A wall repeats a single section at the blocked
cells, including diagonals. Count catalog choices separately from physical model files when assessing coverage.

### ADR-580: Water by shoreline (2026-12-15)

**Status**: implemented

Derive one of eight approved water surfaces for each connected body from its banks and scenery. This keeps
the editor, generated maps and saved scenarios consistent without storing a second terrain layer or drawing
random numbers. Upload the choices in a separate single-channel texture so repainting a shore can change
an entire lake without rebuilding its geometry. See [presentation](../../docs/design/presentation.md).

Generator v34 admits ponds and lakes on more terrain. Limit new flooded footprints by the zone's remaining
scenery density margin because flooding removes each tile from both scenery and fillable land. Keep frozen
snow models and the existing rules for movement and coast heights.

### ADR-581: Hero route wisps and floating signs (2026-12-16)

**Status**: implemented

The owner selected D1 rising wisps and V2 floating signs. This supersedes the route colours and map labels in ADR-309.
The selected style keeps the map clear of text while the status bar retains arrival information. Use the existing
viewer-aware route action to avoid revealing changes under fog. Keep markers on their actual cells and rotate
the arcs in the terrain plane so camera angle and relief preserve the sense of depth.

### ADR-582: Adventure map readability (2026-12-16)

**Status**: accepted

Use the [readability guidelines](../../docs/design/presentation.md#adventure-map-readability) from the art brief
through rendered review. A model can fit its tile and still hide a reward one tile behind it. The game camera
(ADR-022), neighbouring objects, weekly lighting and graphics settings determine what the player sees.
Judge the result in context. The proposed size, saturation, timing and recognition targets lack measurements
in our game. Keep them out of acceptance criteria. Retain the route language of ADR-581 and evaluate new
overlays, fading or visual profile data separately if a recurring problem warrants them.

### ADR-583: Adventure map contrast and silhouettes (2026-12-17)

**Status**: implemented. Pickup treatment superseded by ADR-587. Hero ring superseded by ADR-595.

The ADR-582 review showed a rider under the town name, small guards resembling props, blocking grass
resembling scatter, pickups sharing a gold finish and roads disappearing into similar ground. At far zoom
the selection also blended into the roofs. Keep the fixes local to the shared renderer. Anchor names clear
of figures regardless of occupancy, so a moving or unseen hero cannot change a town caption. Use the existing
instance colours for pickup accents and pair them with shape cues. This supersedes the shared gold treatment
in ADR-484 and ADR-487. Preserve map footprints, viewer knowledge, route signs and generation.

### ADR-584: Shared deadwood finish (2026-12-17)

**Status**: implemented

Use the imported material name as a finish key for geometry-only nature meshes. The three pilot trees have
compatible wrapped grain, vertex shading and identical PBR parameters. One geometry file can therefore serve
both tiers of ADR-552. Bind the tier's shared resource on a mesh copy to prevent one view recolouring another.
Keep the charred oak's distinct finish and keep the original intake path for other models. The
[pilot](../../docs/papers/master-material-library-plan.md#2-prove-the-binding-path-with-deadwood) preserved
the fixtures' draw counts and cut exported bytes. Broader adoption still requires per-family review.

### ADR-585: Ordered material bindings (2026-12-17)

**Status**: implemented

The name of an imported surface alone cannot express a variant that uses another finish on the same
geometry. Extend ADR-584 by resolving an ordered slot list through the selected art ID. Two Core tables
drive intake, prefetch, binding and checks. Each converted static model has one mesh part and one GLB
across both texture sizes. Copy the part before binding and reuse the result only for the same source,
ordered finish IDs, size and wind. Keep the paired layout elsewhere.

Publish the tables, converted files and tier resources together after validation. A broken declared slot
or missing tier fails instead of substituting an imported material or a full texture. The
[workflow](../../docs/technical/development.md#deadwood-finish) includes recovery and export checks.

### ADR-586: Environment finish recipes (2026-12-17)

**Status**: implemented

The [five paired trials](../../docs/papers/material-waves.md) share the ADR-585 binding path.
The recipe defines how to interpret the surface, including vertex tint, sidedness, leaf cutout,
optional detail maps and normal strength. Overrides keep the source recipe. Preserve distinct maps
where the grain, atlas or species differs. Reuse the wind shader and bind the selected tier before
creating its swaying copy. No new runtime passes or random choices.

Apply the reviewed colour adjustments to the original vertex data during conversion. Only the two
approved broadleaf crowns use the six-vertex card taper. Reject incompatible source layouts. Keep
the footprint, branch anchors and authored outer bounds. Only retire identical light pairs as part
of the backed-up first conversion. Retain dedicated paths for landmarks and special effects.

### ADR-587: Modeled pickups (2026-12-17)

**Status**: implemented. Artifact presentation extended by ADR-592.

The shared glow and violet diamond competed with the objects themselves. Sixteen meshes
carry their identity through silhouettes and materials. Chests show their contents, Pandora stays
sealed, and only artifacts float with a tier rim and glints. The three artifact shapes represent
tiers until the map can identify individual items from player knowledge. Keep modeled fronts visible.
Enlarge the wagon 50%, gold 30%, and crates and Pandora 20% after fitting to the tile. The visit
cell stays fixed. Omit captions on Pandora and the fallen adventurer while retaining inspection names.

### ADR-588: Scenery variation and shadow range (2026-12-17)

**Status**: implemented

The [camera trials](../../docs/papers/material-range.md) identified submissions from broad region
bounds and repeated shadow passes as the largest avoidable costs. Keep the 32-tile batch keys.
Fit a scenery batch to its live parts on upload, including the maximum wind displacement.
Use the same placement hash as ADR-554 with an independent sample for woody plant brightness.
The existing colour floats carry it to vertex-tinted surfaces. All parts retain their authored alpha.

On the strategy camera, fit the four sun cascades to zoom within the ADR-530 quality cap.
Leave the two-cascade preset, editor light, imported mesh LODs and caster silhouettes alone.
The grove trials did not justify extra meshes, impostors, a new instance channel or smaller batches.

### ADR-589: Land colour patches (2026-12-17)

**Status**: implemented

Reuse the meadow noise from ADR-573 once per fragment so patches keep the same scale across biomes.
TerrainSplat selects a palette by terrain. Tint each land sample before the height blend to avoid
colour jumps at tile borders. Grass keeps its green-sensitive treatment. The approved desert variant
reduces darkening by 60% while preserving the highlights and the underlying dune pattern.

### ADR-590: Editor hardware and material review (2026-12-17)

**Status**: accepted

The editor can require more capable hardware than the game. Evaluate their minimum specifications
independently. The [large-map comparisons](../../docs/papers/material-range.md) showed variable
opening times in both builds and no repeatable slowdown from the renderer changes.

Keep ADR-278's three-second map-open target and the probe's failure reporting. A timing miss alone
need not stop material work when a matched control shows no reproducible regression. Apply the
[batch criteria](../../docs/papers/master-material-library-plan.md#acceptance-and-reporting)
without changing game budgets or editor correctness and responsiveness checks.

### ADR-591: Land patterns (2026-12-17)

**Status**: implemented

Keep the palettes of ADR-589 and give the 18 non-grass land surfaces distinct patterns.
Use tile coordinates so shapes stay anchored as the camera moves. Directional noise follows
wind and strata. Distances to irregular cell centres and edges form clusters, rings and plates.
Evaluate each contributing terrain separately so a pattern never jumps at a biome boundary.
Keep meadow variation on grass and leave the water beds, cliff material and emission maps alone.

### ADR-592: Named artifact models and shared rarity colours (2026-12-17)

**Status**: implemented

The player can inspect a visible pickup's identity. Carry that identity in its last observed
`ObjectLook` (ADR-541) so fog and network views can select the same mesh without looking up a live
object. An unresolved pickup or missing model retains its tier mesh. The first three neck pieces
use relief meshes with their coloured inventory art. Their hovering motion runs on the GPU.

The inventory and map share the same rarity palette (ADR-407), including high contrast and the
green set-piece override. Colour the edge and glints, leaving the ground clear.

### ADR-593: Production deadwood and sun coverage (2026-12-17)

**Status**: implemented

Use the ADR-585 wood recipe for six further dead trees. Keep separate albedos when their colour
helps identify the tree and share the complete winter elm finish with windthrow. Check actual
UV area on the indexed mesh as well as accessor bounds. A valid range alone can hide a line of
collinear coordinates. Keep wind on a declared conifer override without modifying its shared finish.

The [production comparison](../../docs/papers/material-closeout.md) found a dense view above
the primitive budget at the ADR-588 trial range. Set the four-cascade distance to twice the
camera focus distance, bounded by 24 m and the quality cap. Retain the two-cascade and editor
lights and the existing game budgets.

### ADR-594: Mirrored scenery (2026-12-17)

**Status**: implemented

A reflection reverses triangle winding. Godot chooses the front face for a whole MultiMesh, so a
reflected instance can show its interior or shade the visible side as a back face. Use the determinant
of the final part transform to select a cached copy with reversed triangle indices for each surface,
LOD and shadow mesh. The batch key already distinguishes meshes. This keeps placement, materials,
vertex data and the shared source mesh intact even when two reflections cancel.

### ADR-595: Hero selection by faction (2026-12-17)

**Status**: implemented

The [selection effects](../../docs/design/presentation.md#camera-and-ui) pair the six arch-rivals,
the two Wild towns and the two Primordial towns. Shape conveys the pair while colour stays available
for ownership when players recruit outside their faction. Use the same town lookup as progression.
The hero view carries one mesh on the ground tangent through each step. Its shader animates the
ground and expands light sprites in camera space so they remain visible over slopes.

### ADR-598 Curved rivers and visible currents (2026-12-17)

**Implemented.** Repeated joints exposed the grid at each bend. Use the road spline layout with
broader lateral drift for rivers, keeping endpoints and forks anchored. Reserve joint patches for
those nodes and isolated tiles. Accumulated distance along each chain carries the moving highlights
across tile boundaries while the irregular shoreline stays still. A shared distance field cuts the
displayed terrain and drops road surfaces below the water at crossings. The river layer owns regional
bank geometry, springs, pools and the positions of rocks that drive local foam. Flow follows chain
traversal. The cut affects rendering only and leaves movement, ground picking and saved heights intact.

### ADR-600 Shaped roadbeds and regional wear (2026-12-17)

**Implemented.** Use the displaced centreline for both terrain excavation and road surfaces.
At crossings take the deeper cut and lower the paving beneath the current. Adjacent materials
share one height at their seam. Actual road links orient wheel marks on widened junctions.
Interpolate terrain weights across the mesh for deposits and batch verge scenery per chunk.
Keep these details in the road layer so they leave movement, picking and map data unchanged.

### ADR-601 Reuse prepared ground plants (2026-12-17)

**Implemented.** Revealing scenery could reopen a plant already loaded for ground clutter and hit
an uninitialized Godot handle when reading its material. Let the process-wide ground catalog publish
its prepared plant meshes. Skip duplicate prefetches and reuse a model only when the resolved file
and wind strength match. Distinct full-size files still load separately. Retain the prepared model
without extending the lifetime of the packed scene or its temporary nodes.

### ADR-602 Optional labels at explored entrances (2026-12-17)

**Implemented.** A building can enter memory when a player sees just one corner. Gate its floating
caption on exploration of the entrance, even on hover. Refresh captions on tile reveals because
the remembered object can stay unchanged. Store the preference locally, off by default. Keep editor
annotations and information cards independent of the preference.

### ADR-603: Compact mine architecture (2026-12-17)
**Status**: implemented (owner, ADR-599)

The owner's six workshop references use timber and masonry structures built around the extraction process.
Group equipment, stock and the structure into a single compact 3×2 yard. Retain the separate, walkable south
entrance. The mill race, adit, shaft headframe, stepped crystal face, retort house and sulfur kiln give the six
sites their silhouettes. Broken roofs and boarded openings identify abandoned sites. Exposed seams and timber
stockpiles mark deposits. All three states use weathered stone and timber with baked sky exposure.

Allow the full rear roofline. Place the flag above the highest point of the fitted mine and extend its mast to
the ground, including on compact older maps. Each site keeps the existing shared 256 px quarry maps and stays
within 10,000 triangles. A buried footing lets the low stock stay visible over the map's cosmetic relief.
The GLBs are original geometry built by `tools/mine-models.py`.

Share material recipes between the pickup and site generators. On a mixed mesh the runtime binds the pickup
shaders by surface name, regardless of surface order. Only resource fragments carry these names. Test all three
states of each resource against the materials in the corresponding loose pile.

### ADR-604: Snow on nature models (2026-12-17)
**Status**: implemented

The same species can grow on both sides of a snow line. Derive cover from the ground while dressing
each piece so existing maps and editor previews share the result. Cache a winter copy after resolving
shared geometry and finishes. Preserve wind, leaf cutouts and the dry material for other tiles.

Use the local conifer pool on snow and remove the orange autumn larch from that pool. Give treeline
stands the same weight on snow as on tundra. This changes seeded placement, so generator v38 has new
map pins. No snow state is saved.

### ADR-605: Object surroundings on the drawn map (2026-12-17)
**Status**: implemented

Ground wear must follow object memory and editor layers. Resolve the marks from the drawn footprint
index after changes settle, preserving a resource entrance underneath a guard. Filter one RGBA sample
per tile in the terrain shader so the material conforms to the same slopes and cuts as the terrain.

Use the placed model transform for hamlet details and the existing regional instance batches for
their meshes. Neighbouring terrain, roads, rivers and known objects can change the available space.
Keep this work in the map view so it needs no map migration, gameplay randomness or additional blockers.

### ADR-606: Snow on fixed map objects (2026-12-17)
**Status**: implemented

Use the visible object's oriented footprint to decide cover. Exclude outside entrances from the vote so
a road at the gate cannot change the whole roof. Keep disappearing loot, boxes, artifacts, resource
piles and guards clear. Permanent loot sites such as tombs follow the ground.

Reuse the cached snow finish for imported structures. Leave distinctive mineral surfaces exposed.
Batch the procedural pieces of towns and other sites separately by finish, preserving the slope of
scaled roofs, the colours of steep sides and the visibility of banners. This is a presentation choice
for the game and editor, with no change to generation, saved objects or simulation.

### ADR-607: Dry-land sawmill (2026-12-17)
**Status**: implemented (owner, refines ADR-603)

The sawmill can stand far from water. Use the owner's eighth design with a covered frame saw at the
left, a drying rack in the middle and a short log ramp at the right. Keep all three within the yard.
The abandoned mill has a jammed sash, stripped racks and a broken ramp.

The working model groups the moving sash and loose shavings on one surface. Its shader offsets the
stroke by site and scatters the shavings on every fourth downstroke. This keeps the ordinary map
batches, needs no update loop per mill and leaves the abandoned building and timber deposit still.

### ADR-608: Resource visibility and site angles (2026-12-18)
**Status**: implemented (owner, refines ADR-603)

Use the site's tile to choose a 15 degree turn in either direction. A change of state keeps the same
perspective. Fit the yard in plan before turning it so roofs keep their height and the outside approach
stays clear. This is purely visual and consumes no simulation randomness.

Aim for about half again as much visible product from the adventure camera. Expose ore along the upper
ledges, load the carts and crates, enlarge the flasks and keep the timber stacks outside the shed.
Broken structures keep some recognisable stock. The timber deposit already fills most of its silhouette,
so increase the number of logs there. Gold seams and loose coins share a polished finish with a dark
horizon and bright sky reflections.

### ADR-609: Terrain relief and rock formations (2026-12-18)
**Status**: implemented (owner, refines ADR-573)

Keep the broad roll under a terrain-specific profile. Use 30% strength for meadow hills, 50% for
wind-shaped sand and 70% for snowdrifts. These weights apply to the added forms. Keep corner heights,
the waterline and gameplay unchanged. Blend between tile centres on the shared display surface so
partial mesh redraws, picking, paths and objects agree. Refit nearby scenery after painting.

Draw shelves and loose stone with the known obstacle's regional instances. This keeps them together
through fog changes, edits and layer toggles. Keep the centre of a stone arch open. Use the visible
road's coverage to show gravel under the water at fords.

### ADR-610: Selectable map edges (2026-12-18)
**Status**: implemented. Supersedes the outer boundary treatment of ADR-176. Cliff rendering superseded by ADR-612.

The owner chose cliffs and mist as the default and an ornamental frame as the alternative.
Keep the permanent boundary distinct from unexplored land. Store the choice locally in
`InterfaceSettings.MapEdge` and apply it through the fog pass on the existing terrain apron.
This keeps both styles under the viewer's mask and leaves map files, movement and visibility unchanged.

### ADR-611: Mine motion and smoke visibility (2026-12-18)
**Status**: implemented (owner, extends ADR-603 and ADR-607)

Use the working equipment to identify an active mine. The iron cart, gold hoist and crystal derrick
each carry their own load. Mercury works smoke and sulfur kilns burn. In ruins only loose ropes,
falling debris and exposed minerals move. Veins show mineral reflections or sulfur vapor.

Keep a single instanced mesh per site. The second UV set marks moving parts, loads and local effects.
Shaders share motion by site position and time without advancing gameplay or adding update loops.
Draw airborne effects before the fog pass. Use the level's fog texture at the source, the drifting puff
and the ground behind it so neither a remembered chimney nor an overlapping plume shows through fog.
Town smoke follows the same rule.

### ADR-612: Meshed map cliffs (2026-12-18)
**Status**: implemented. Supersedes the painted cliffs in ADR-610. Outer ridge superseded by ADR-613. Mist layers superseded by ADR-616.

The owner wanted a visible drop as the camera turns. Join a strip of stepped rock faces to the
outer terrain vertices, carry the terrain material to a broken lip and vary the height of the
outer ridge. The opaque mesh supplies real depth to the fog pass. Sample two drifting layers
where the view ray passes below sea level, fading them against the rock and the exploration mask.
Keep the mesh out of picking and shadow casting. Only build it for a viewer using this style.

### ADR-613: Single cliff face (2026-12-18)
**Status**: implemented. Supersedes the outer ridge in ADR-612.

The second ridge looked like a duplicate map boundary from the rotated camera. Keep each
section descending from the brink. Vary the width of local rock shelves along the face
and lower the drifting mist so the upper rock stays visible.

### ADR-614: Water detail and sparse bridges (2026-12-18)
**Status**: implemented (owner, refines ADR-598 and ADR-609).

Keep most river crossings open so a bridge can serve as an occasional landmark. A location hash
admits about a quarter of straight, perpendicular crossings. The lowest score within four tiles
wins, subject to the actual curve angles and bank slopes. This local choice survives camera moves,
loads and editor redraws without storing bridge objects or drawing simulation randomness.
Fit one low deck about a tile long to the road in its existing scenery mesh. Traversal stays unchanged.

Bake wakes into the river strip using the same stones that appear in the channel. Animate foam
and shallow light in the water materials so the banks and flow remain legible at map scale
without individual effect nodes.

### ADR-615: Resource pile animation and pickup light (2026-12-18)
**Status**: implemented (owner, extends ADR-587 and ADR-611)

Loose gold, ore, crystals and mercury share the moving reflections of the material at its mine.
A sulfur heap releases a small trace of vapor. Wind lifts a few grains of sawdust from a lumber pile.
Each pile stays in place and the tile offsets the timing. Loose lumber and its sawdust use 80% scale.
Keep the standard pile light radius. Timber deposits and sawmills keep their original size.
In an open treasure chest, separate the coins and jewels from the hardware and spilled coins.
Use the gold pile's moving reflection on the coins inside and brief highlights on the coloured facets.

Give ordinary pickups a subdued light behind the silhouette in the resource colour or warm amber.
Reserve the stronger glow, rarity colours and floating sparkles for artifacts. Use the same rule
as the game for which loot disappears. A permanent site must still look like a landmark after a visit.
The level batches the effects with the remembered objects, masks them with fog and removes them
when the hero reaches the pickup.

### ADR-616: Volumetric edge mist (2026-12-18)
**Status**: implemented. Supersedes the two mist layers of ADR-612. Sample limit superseded by ADR-619.

Give the gray mist depth by sampling a drifting three-dimensional density field along each
camera ray, stopping at solid rock. Accumulate light and opacity front to back so nearby wisps
shade the folds behind them. Limit this work to the explored cliff boundary and stop after
twelve samples or when the mist is nearly opaque.

### ADR-617: Rolling clouds and fractured cliffs (2026-12-18)
**Status**: implemented. Builds on ADR-613 and ADR-616.

To soften streaks at rotated views, blend overlapping round lobes at two scales in the mist volume.
Vary their centres and heights as the bank drifts. Recess the upper rock beds and embed bevelled
blocks along the brink and shelves of the single face. Keep those blocks in one mesh surface so
their count adds no scene nodes. Check the lit caps and rusty seams against the darker fractures
from both ends of the camera sweep.

### ADR-618: Working hamlets (2026-12-18)
**Status**: implemented (owner, extends ADR-605 and ADR-611).

Convey daily activity with mechanisms, smoke and cloth. No additional inhabitants or animals.
Turn the existing mill geometry about its own axles and shorten the sail radius to clear the
ground for the whole revolution. Use the same explored bank check for the wheel and channel
so the wheel stays still at a dry or hidden bank. Place chimney plumes at the transformed model
caps and use the level's smoke mask. Keep cloth pinned to the rack and let the loose edge catch
the wind. Yard batches and shader time carry the motion without simulation state or per-site updates.

### ADR-619: Cloud heights and edge falloff (2026-12-18)
**Status**: implemented. Extends ADR-617 and supersedes the sample limit in ADR-616. Sample range extended by ADR-620.

The rectangular fade traced the map outline and the shallow volume flattened the cloud shapes.
Measure distance to the nearest point of the map, then vary the reach of the exponential fade with
drifting noise. Follow the view ray through up to 18 half-tile intervals, stopping at solid rock or
near opacity. Give the lower bank and upper tufts independent winds, varying centres and a shared
light direction. Sample toward the light to shade overlapping lobes.

### ADR-620: Foreground cliff wisps (2026-12-18)
**Status**: implemented. Extends ADR-619.

The low cloud bank left the upper rock faces exposed throughout the drift. Extend the march
to 21 half-tile intervals and add two independently moving wisps near the wall. Stop at
scene depth so projecting rocks can hide the cloud behind them. Fade both wisps before
they reach playable tiles.

### ADR-621: Skylight and aerial perspective (2026-12-18)
**Status**: implemented. Extends ADR-488, ADR-489 and ADR-574.

Dark eaves and long tree shadows swallowed details at low sun. Derive a cooler sky fill, sun softness
and airborne light from the same eased week and explored weather as the map. Reuse the opaque colour
pass for depth so the view stays clear near the hero and the fog of war, route signs and HUD keep
their own colours. Keep the underground light steady and preserve the plain atmosphere-off view.

### ADR-622: Weathered cliff faces (2026-12-18)
**Status**: implemented. Extends ADR-483 and ADR-609.

A single ground triangle could span the height of a coastal cliff. A slope threshold traced its
edges as repeated teeth. Carry the continuous water share and the lip height into the ground
material. Give steep ground projecting shelves in the same mesh and shadow caster, so each chunk
owns its detail and gentle ground keeps its triangle count. Leave the authored relief, picking
surface and movement grid intact.

### ADR-623: Walkable ground cover (2026-12-18)
**Status**: implemented. Extends ADR-425, ADR-562 and ADR-601.

The owner wanted natural grass, longer shapes and suitable local litter, with fewer than 1,000 triangles for a
single-cell piece. A blade patch costs 48 triangles. Meadow shading and root density sample the same two scales of
noise so patches keep their shape at a distance. A vine belongs to its root's batch, so edits or a change in what
the viewer knows invalidate nearby roots across batch boundaries. Movement, map data and game randomness stay intact.

Keep the source models for art work and bake their albedo and simplified geometry into a single named mesh pack.
It supplies both scatter and flower beds at all texture settings. Preserve the full 1,024 px terrain colour and
height layers. Filter the packed lighting channels to 640 px to keep the dense map within its video memory budget.

### ADR-624: Forest edges and foothills (2026-12-18)
**Status**: implemented. Extends ADR-554 and ADR-609.

The edges of separate tree pieces can meet in the middle of a forest. Size the canopy after the
view indexes known trees, so placement order cannot create a seam or reveal a hidden neighbour.
Refresh the affected pieces on removal, exploration and river edits. Use the existing scenery batches.

Fit rock shelves to the oriented footprint and the slope of each blocked cell. Keep a taller core
with fractured lower ledges and occasional native scrub. Falling timber keeps its authored direction.
Open ground stays with ADR-623. No movement, generator, save format or simulation changes.

### ADR-625: Plant communities and terrain detail (2026-12-18)
**Status**: implemented. Extends ADR-623 and ADR-624.

Independent scatter gave open terrain little sense of place. Seed irregular colonies in map coordinates so
a group can span several cells and cross rendering batches. Pick its growth from slope, shelter and the edges
the viewer has explored. Stop trails at unexplored or incompatible ground. Give each trail one source so
reveals and edits can rebuild the affected batches without leaving detached pieces.

Use shared meshes for grass, trail segments and local variants. Replace a share of the ordinary scatter to
keep the single-cell triangle limit and dense-map budgets. A filtered field per level carries litter, dampness,
wear and contact shade to the terrain material, so the ground keeps its pattern as blades fade in the distance.

### ADR-626: Flat beaches and outer banks (2026-12-18)
**Status**: implemented. Extends ADR-478 and ADR-573.

At sea level a flat beach can meet the water along a staircase of equal-height corners. Shape the
displayed bed near the waterline with a quadratic B-spline over adjacent water cells. The ground mesh,
object placement and water depth sample the same slope. Keep the centres of single-cell ponds and
islands on their respective sides of the surface.

The last row of water beyond the playable cells has no rising bank to hide its straight edge.
Taper the depth there along an irregular contour so foam and transparency follow the same bank.
Keep the stored relief, terrain and movement rules unchanged.

### ADR-627: Adventure buildings and faction towns (2026-12-18)
**Status**: implemented. Extends ADR-284, ADR-437 and ADR-603.

The eight town exteriors use the owner's [faction paintings](../../docs/content/faction-art.md).
At travel zoom, vary the perimeter as well as the skyline. Keep the entrance, free corners and
ownership flag readable when the town sits on rolling ground.

Build the sites offline with the mine workshop's scale and four shared textures. One mesh per
definition keeps the game and editor on the same art path. Use named material slots for the moving
parts and luminous glass so winter cover can settle on the structure independently. Preserve the
map orientation even for a symmetric passage. Check entrances after fitting the mesh, since an
off-centre spire or lock can shift the whole building. Vary the visible angle by tile, up to 15 degrees
either way. Offset the recessed gate back towards the centre of its lane and reduce the turn for towns.
Apply the fitted transform to the flagpole and chimney anchors too. Movement and saved maps stay unchanged.

### ADR-628: Bounded scenery loading (2026-12-18)
**Status**: implemented. Extends ADR-531 and ADR-572.

On the dense two-level map, opening the editor repeatedly stalled when hundreds of model and
material requests were in flight. Serial loading opened the map but took over nine seconds.
Submit scenes and finishes in groups of up to twelve, collect each group before requesting the
next and hand the loaded resources to the existing model cache on first use. Check both the
initial load and viewer switches when changing this limit.

### ADR-629: Matte ground and peat channels (2026-12-18)
**Status**: implemented. Extends ADR-574 and ADR-625.

Broad sun reflections on damp terrain made the ground look like plastic from the adventure camera.
Let moisture darken low parts of the surface texture. Tint the marsh pattern with peat, moss and
olive grass to make its contours readable as the light moves. Use the same blend weights for colour
and reflectivity so the matte finish meets ice and cliffs continuously. Water has its own shader.

### ADR-630: Terrain at the cliff rim (2026-12-18)
**Status**: implemented. Extends ADR-613 and ADR-622.

Snow made the material boundary at the top of the cliff look like a dark outline. Carry the terrain
over the bevel to the crest. The cap stores distance from that crest and the wall's local shade in UV2.
Use the relief of both textures and the terrain's border noise to expose basalt unevenly over the last
tile, compressing the blend on narrow ledges. Share the stone palette with the wall. The transition
stays outside the playable tiles and the ornamental frame uses its own edge.

### ADR-632: Roadside details and entrance paths (2026-12-18)
**Status**: implemented. Extends ADR-600 and ADR-605.

The owner wants roads to lead the eye to the places they serve. Plan short curves from known
entrances after the viewer's footprints have been indexed. Prefer an explored road ahead of the door,
then a shared walk to a nearby frontage. Reject routes through other objects, water or abrupt drops.
Use one wear texture per level for soil, road shoulders and grass so a viewer change clears all three
together. Repeated strokes take the maximum coverage, independent of discovery order.

Keep regional drift and wheel wear in the road material. Use actual links to pick directions for the
signs and prefer forks over nearby distance stones. Follow the outside of an uphill bend and leave
the inside clear. Fit the stonework to the available verge, with recessed drains on some longer runs.
Batch it with the existing shoulders. Road costs, generated routes, crossing frequency and saved maps stay intact.

### ADR-633: Cartographic minimap (2026-12-18)
**Status**: implemented. Supersedes the terrain, symbols and frame of ADR-309 in part. Extends ADR-261 and ADR-278.

The owner wants routes, obstacles and strategic sites to remain legible at HUD size. Keep the existing event-driven
layer and draw terrain, the camera footprint and symbols independently. Pack known ground and path links into
tile textures and sample them at display resolution. A changed tile affects its neighbours' slopes and path links.
Camera movement only redraws the clipped footprint.

Use the viewer's object memory and sight for both badges and terrain details. The editor sees the whole level.
Group symbols by their screen bounds, keeping the highest priority symbol at its own location. These choices do
not affect movement, visibility rules, saved games or the map format.

### ADR-634: River drops and sheltered water (2026-12-18)
**Status**: implemented. Extends ADR-598, ADR-614 and ADR-626.

The owner wants rivers to meet the terrain naturally and keep crossings sparse. Derive the current
from the map relief at the two ends of each spline link. Both halves share the same direction.
Keep chain order on level ground. Check the drawn height difference before building a cascade.
Only extend a single open channel towards adjacent water. Keep fords, changes of river material and
lava free of waterfalls.

Use the existing river joint surface for the falling sheet, spray and spreading foam. Rocks and
icicles share the bank mesh. Shade submerged stones and floating leaves in the water material,
using depth and the local water style. These details add no blockers, movement costs or saved data.

### ADR-635: Regional buildings and landscapes (2026-12-18)
**Status**: implemented. Extends ADR-541, ADR-605 and ADR-627.

The owner wants the factions recognisable beyond their town walls. Carry the paintings' masonry,
roof lines and landmarks into original meshes. Keep the signs of each service and the approach
consistent across factions. Resolve recruit dwellings from their remembered creature's town.
For inns and markets, measure from entrance to known town gate on the same level. Twelve tiles
keeps a town and its immediate surroundings together while leaving distant sites to local builders.
Break equal distances by gate row, column and object id. Ignore random town placeholders and flags.
Re-evaluate affected sites on gate changes and viewer switches. Keep the generic mesh as fallback.

Use broad exposure patterns for regional variations in the existing terrain shader. Blend each
terrain's material before combining neighbours and carry local soil into the yard and path masks.
This keeps the map format, simulation, visibility rules and tile footprints unchanged.

### ADR-636: Parchment, clouds and remembered land (2026-12-18)
**Status**: implemented. Extends ADR-176, ADR-179 and ADR-541.

The owner chose a parchment look alongside Dark and Clouds, sunlit cloud banks for Clouds and
a cool wash for explored land outside sight. Keep a single exploration mask and the existing reveal timing.
Anchor the compass and scrolls to the page so panning never repeats them as landmarks. Anchor the ink
to the explored ground and let the cloud deck drift above it. Load just the chosen backdrop.

Use the opaque map's luminance for the slate wash so buildings and paths remain legible across terrain types.
Date each player's remembered objects when sight ends or a one-off reveal shows them. Carry the day in
the same snapshot as the remembered flag so a joining client can show the same card. Hidden changes never
advance that day. This adds no observer and changes no route.

### ADR-639: Site lighting and motion (2026-12-18)

The owner wants local illumination and more signs of activity without introducing any inhabitants.
Keep the [effects](../../docs/design/presentation.md#adventure-map-readability) attached to the viewer's
drawn model, including its regional variant or fallback. Reuse its transform and release all its slots
when the site leaves the view. Sample the level's fog at the source and on the receiving surface.

Use one shared mesh per level for light pools and moving flecks, instanced by region (ADR-529).
Reconstruct the receiving surface from opaque depth. The result follows relief and the angle of walls
without a light node or shadow map at every site. This approximates nearby light and casts no new shadows.
Keep movement in shaders, sharing the mill's axle phase and the meadow's gusts. Lava uses a coarser
sample of its own emissive texture to light the margins of its cracks. No simulation or map data changes.

### ADR-641: Spatial environmental audio (2026-12-18)

The owner wants environmental detail on the adventure map. Keep the existing Ambience control and
[replaceable sounds](../../src/Godot/EternalWars.Godot.Assets/audio/README.md) (ADR-486, ADR-531).
On changes to the camera or the viewer's knowledge, sample the shown level within ten tiles of the
current ground focus. Read sites through visible memory. Derive water sounds from explored banks,
using the authored slope so smoothing cannot disclose adjacent hidden terrain.

Combine each family at its strongest gain and weight the stereo direction by the energy of its sources.
Keep four families and a spare mixer strip for transitions, independent of the number of objects.
The [regional mix](../../docs/design/presentation.md) continues beneath them. Use asynchronous synthesis,
unequal loop periods and staggered entries. Nothing consumes simulation randomness or changes save data.

### ADR-642: Loading and screen transitions (2026-12-18)
**Status**: implemented. Extends ADR-540 and ADR-558.

Give long waits a painted loading screen and short page changes a motion preference. The owner chose
a Gothic direction with faded colours. Keep live labels separate from the paintings. The generator
reports completed stages from its profile, including concurrent attempts. Session replacement stays
synchronous so no command can reach a half-built world. Draw the loading layer explicitly between
construction stages, then fade it away while the map draws. The bar measures milestones, not time.

Prepare built-in scenario metadata off the UI thread, warm the first hero's hidden inventory and
queue model files for small local starting areas when memory permits. Keep viewer knowledge separate.
Keep less skips speculative loading to protect the initial video memory budget. Use a dark reveal
across battle boundaries and keep old town scenery only within a town switch.

### ADR-643: Screen-space geometry budgets (2026-12-18)
**Status**: implemented. Extends ADR-563 and ADR-623.

The [survey](../../docs/papers/geometry-2026-12-18.md) found that some of the smallest props use
more triangles than whole towns. Project the vertices at their fitted size and bound new geometry by
its screen extent. Use the smallest sampled placement for a shared mesh and charge baked plants individually.
Keep existing overages at most at their recorded counts while replacements undergo visual review.
Measure imported LODs separately because the renderer may select much simpler geometry or keep full detail.
The [intake rules](../../docs/technical/geometry.md) leave the visual error stop and protected silhouettes intact.

### ADR-644: Reference resolutions for model generation (2026-12-19)
**Status**: implemented. Extends ADR-643 at the owner's request. ADR-648 supersedes the reference for briefs.

Budget non-interactive scenery at 1920 × 1080 and interactables at 2560 × 1440 at normal travel
zoom. The higher resolution reserves more detail for subjects that players inspect. Keep the 2 px²
area threshold and the existing [size bands](../../docs/technical/geometry.md#authoring-limits).
Set the reference in generation briefs and use it both for the fitted LOD0 cap and when measuring
the renderer's chosen LOD. Higher resolution can cause a finer LOD to be drawn. The
[calibrated inventory](../../docs/papers/geometry-2026-12-19.md) preserves the same source counts
for existing assets. These targets do not change game or editor display settings.

### ADR-645: Adventure map reactions (2026-12-19)
**Status**: implemented. Resolves REACTION-1.

Use the last observed construction stage to dress a town's inner courtyard. Weekly stocks leave
dwellings unchanged. Animate witnessed mine handovers and tie the lamps, equipment and local
sound to operation. Avoid new actors. Show brief ground scuffs and battle approach effects only
to directly witnessing participants. Ordinary travel needs direct sight of the rider and both
ends of the step. The view drops temporary marks when sight or the viewer changes. Keep these
effects out of game state, saves and movement rules.

### ADR-646: Connected river flow (2026-12-19)
**Status**: implemented. Extends ADR-634.

Choosing a direction from each local gradient reversed short reaches. Choose one outlet for
each connected network, preferring a water endpoint, then low ground away from mountains.
Trace whole branches inland from it. Keep an unbroken direction on closed circuits. Local
relief can add rapids and waterfalls only along the current. Bends, junctions and rock wakes
use that same course in the game and editor. No map format change.

### ADR-647: LOD targets for future models (2026-12-19)
**Status**: proposed. Extends ADR-643 and ADR-644. Implementation paused.

The [survey](../../docs/papers/geometry-2026-12-19.md) found that nature obstacles and scenery
retain nearly all their geometry at travel zoom. Record [screen-size LOD targets](../../docs/technical/geometry.md#lod-targets-for-future-models)
for future briefs. Let each family preserve its identifying features and judge savings on submitted
geometry in matched scenes. Existing intake caps and renderer settings remain in force.

### ADR-648: Shared reference for map readability (2026-12-19)
**Status**: accepted for briefs. Partly supersedes ADR-644. Implementation paused.

Players see scenery and interactables together. Compare them at the same projected size in a
single 1440p view. Give interactables more visible detail so players can pick out destinations,
rewards and threats at travel zoom. The [authoring guide](../../docs/technical/geometry.md#authoring-limits)
sets the relative budget. The [optimization priorities](../../docs/technical/geometry.md#optimization-priorities)
guide future trials. The automated audit retains ADR-644's calibration.

### ADR-649: Scenery optimization pilots (2026-12-19)
**Status**: pilot implemented. Extends ADR-647 and ADR-648.
[Combined verification](../../docs/papers/geometry-rollout-2026-12-19.md) holds wider rollout
pending the fixed travel checkpoint, editor budget investigation and lower-end hardware review.

The [target review](../../docs/papers/geometry-targets-2026-12-19.md) shows that the proposed
switches leave many large landmarks at full detail. Use the existing pilot threshold as an
initial checkpoint and reserve the larger goal for the combined work. The
[plan](../../docs/technical/geometry-plan.md) tests level selection and spatial grouping separately
and together before changing assets. Compare frame cost and readability before wider adoption.

### ADR-650: Geometry comparison set (2026-12-19)
**Status**: accepted for measurement. Implements the first step of ADR-649.

Freeze the [three travel views](../../docs/papers/geometry-grove-2026-12-19.md) before tuning
the renderer. Count submitted triangles by surface and drawn instance. Keep recognition controls
and passes separate. Godot's raw primitive counter can omit repeated instances on surfaces with
imported LODs. Cross-check the selected indices against the intact scene, and use independent
launches for timing so screenshots and isolation work stay outside the samples.

### ADR-651: Adaptive scenery pilot (2026-12-19)
**Status**: accepted for eight source meshes under ADR-649 and ADR-650.

Lowering the bias alone removed visible branches and cutout cards. Use reviewed index buffers
on private copies of the original meshes, including matching shadow indices. Let Godot choose
levels for the existing fitted batches. Keep close geometry, controls and unrelated meshes intact.
The [authoring procedure](../../docs/technical/geometry.md#map-pilot-levels) and
[measurements](../../docs/papers/geometry-lod-2026-12-19.md) cover the limits of this pilot.

### ADR-653: Square army slots on the adventure map (2026-12-19)
**Status**: implemented. Supersedes the fixed slot proportions in ADR-309.

Use spare width in the bottom row to show more of each creature portrait. Give all seven slots a square
when the framed strip fits beside the other controls. Keep the compact width as the basis for clipping
and moving the actions up (ADR-315), so widening the slots never displaces a control.

### ADR-654: Adventure camera and capture (2026-12-19)
**Status**: implemented.

Keep the strategic camera's zoom stops and tilt. Integrate motion in elapsed time, damp the zoom
towards accumulated wheel input and limit height correction to explored ground. Project the visible
selected rider into tree shaders. Fade overlapping foreground fragments with a feathered cutout so
shared scenery batches, nearby crowns, shadow silhouettes and the playable grid stay intact.

Keep [capture controls](../../docs/design/presentation.md#camera-and-ui) local to the view. Hide
annotations and block map commands while preserving fog and turn timing. Scope bookmarks to the
viewer, map level and open session. Only the optional cinematic lens uses depth of field, at 0.0525
strength, half the reviewed example. The Graphics preference lives in local interface settings.

### ADR-656: Scenery region sizes and live instances (2026-12-19)
**Status**: implemented for the spatial pilot under ADR-649.

Keep 32 × 32 tile groups for fitted map meshes. In the [four-way comparison](../../docs/papers/geometry-regions-2026-12-19.md),
smaller groups increased draw counts for little GPU benefit. Even a targeted split lost frame time in
five of six paired runs. Keep 16 and 8 available for debug comparisons. Test larger maps before rollout.

Fit the bounds and LOD bias to live instances only. Hide an empty batch and skip its buffer upload.
When a fitted batch has holes, pack live transforms and colours in the upload while retaining stable
logical slots for subsequent edits, layer changes and reveals. Leave ground cover and effects alone.

### ADR-657: Square battle timeline slots (2026-12-19)
**Status**: implemented. Supersedes the fixed timeline proportions in ADR-314.

Apply the wider portrait treatment from ADR-653 to both timeline positions. Measure all stacks,
gaps and the waiting divider before choosing squares so the wider portraits never hide a turn.

### ADR-658: Hysteresis for scenery batches (2026-12-19)
**Status**: implemented for the eight pilot meshes from ADR-651.

Remember one level per fitted batch. Use the [screen-space bands](../../docs/technical/geometry.md#lod-targets-for-future-models)
on its calibrated projected side. Restart after a refit, visibility change or frustum exit. Coalesce
camera and viewport changes, and steer Godot's existing index selection through local bias.
This keeps a single draw per surface and avoids uploading transforms during zoom. Retain the
group sizes from ADR-656 and test actual index counts in both map projections.

Keep Tumble Snare's first reduction conservative. The [matched transition captures](../../docs/papers/geometry-hysteresis-2026-12-19.md)
found a detached stem beyond the close-up limit. Retaining 114 more triangles in LOD1 corrected
it. Leave the source model, full-detail geometry and second reduction unchanged.

### ADR-659: Local weather and water reflections (2026-12-19)
**Status**: implemented. Extends ADR-574, ADR-621 and ADR-646.

Preserve map contrast in steps 17 and 18. Anchor fronts to explored terrain and sample the same
band for precipitation, ripples and drying. Use sparse local wisps and viewer-owned footprints for
shelter. Leave roads clear of wisp anchors and keep the existing fog density.

Reflect nearby opaque geometry with a short screen-space trace checked against the level's fog mask.
Fade missing samples into the existing water shading to avoid a second scene render. Keep floating
debris moving with the established current and preserve open channels through ice. Fallen branches
stay away from roads. These effects change no rules, saves or map data.

### ADR-661: Regional finishes and generated settlements (2026-12-19)
**Status**: implemented. Extends ADR-606 and ADR-637.

Apply one cached finish per model and climate. The blocked footprint decides by strict majority,
so a road at the entrance cannot change a roof. Preserve ownership colours, pickups and dynamic
materials. Fine growth and deposits are surface shading and add no geometry.

Use the built-in editor stamps as relative scenery layouts around existing strategic sites and
occasional road tiles. Embed the same authored files in Generation to keep Data's dependency
one-way. Keep stamps out of the economy and never import their terrain or paths. Charge groups
to the existing fill target before regular scatter and let the existing symmetry pass copy them.
Generator v40 changes seeded obstacle layouts, so refresh the generated map digests and both AI
work baselines (ADR-174, ADR-521). Existing maps retain their stored objects.

### ADR-662: Geology, occlusion and landscape checks (2026-12-19)
**Status**: implemented. Extends ADR-609, ADR-622 and ADR-627.

Keep weathering within the shared landscape height envelope. Interpolate cliff normals at fan
centres to suppress repeated spikes. Use the existing stone mesh for detached rocks in deep water.
Draw a depth-tested cue for a blocked sightline to the selected rider or a visible entrance. Keep the
terrain solid and use the level fog mask and screenshot controls. Fade ground cover and shadow
cascades at range boundaries. None of these effects changes map data, sight or movement.

The Willow Ford fixture repeatedly hit a Godot resource loader error collecting worker
batches immediately. Load the current view's missing scenery synchronously before creating
instances. This trades some potential load-time parallelism for reliable startup. Keep
background preparation for a future viewer separate. Scale the existing flock down close
to the lens so individual wings cannot clip across the ground.

Keep the original three showcase maps as fixtures. Render every terrain and both density tests with
the game camera at all three presets. Compare coarse colour and luminance contrast to tolerate
small moving details. Gate portable renderer counts separately from machine-specific timing.

### ADR-663: Map rendering and editor refresh costs (2026-12-19)
**Status**: implemented. Extends ADR-530, ADR-621 and ADR-660.

Use a rigid surface per placeholder figure, with paint roles and selection on the instance.
Keep the root transform for movement and attacks. Group merlons by wall section so damage
still removes the right pieces. Give short plants their own shadowless batches. Allow a grass
chunk's nearest corner to flatten before the centre enters the visibility fade.

Sample a shared 256 KiB noise lattice for ground variation. Retain the unwrapped grass placement
field and stochastic material offsets. Low skips decorative patterns, cover and shingle.
The screen texture contains only opaque geometry. Share the colour table and distance calculation
with transparent map materials, keeping fog of war, navigation and HUD colours independent.
Lit surfaces apply the grade to their base and add haze through emission before blending.

Use incremental minimap events. Compute one overlay at a time on a detached snapshot and discard
obsolete results. During a template drag redraw the graph immediately and defer auxiliary panels
until release. Superseding a preview cancels its generation at stage boundaries. Retain the run
number check for results already in transit.

### ADR-664: Boulder geometry and shadow casting (2026-12-19)
**Status**: implemented. Extends ADR-651 and ADR-658.

Replace only the large boulder source and its two reduced levels. Protect the UV boundaries,
ground contact and outermost vertices. Give the rock finish its own baked normal so the huge
crag can keep the original shading. Accept a small overage on the travel target to preserve
the outline. Keep the historical survey and first checkpoint fixed.

Keep the visible batch casting its own shadow. A separate caster sharing the same instance
buffer cuts shadow triangles, but affects little of the full pass and changes contact shading.
Keep the [paired experiment](../../docs/papers/geometry-rock-2026-12-19.md) in the measurement
tools for evaluating future candidates.

### ADR-665: Ground cover density and canopy overdraw (2026-12-19)
**Status**: implemented. Extends ADR-625 and ADR-658.

Limit density scaling to decorative grass, bramble runners and daisies. Use projected size at
the level plane so a pan does not reshuffle patches. Keep each root's rank stable, keep a
sorted buffer per batch and vary only the visible prefix on zoom. Hide empty batches and
leave ground shading, placement, occupancy and visibility rules intact.

Retain the original Spruce Bowl cards. Trimming transparent margins saved potential fragment
work but missed the silhouette tolerance and gave no consistent GPU win. Keep both
[experiments](../../docs/papers/geometry-cover-2026-12-19.md) separate from the obstacle
and scenery travel checkpoint.

### ADR-667: Landscape history and site motion (2026-12-19)
**Status**: implemented. Extends ADR-582, ADR-639 and ADR-662.

Use the existing cover and object batches. District coordinates select old traces, clipped against
the viewer's known occupancy, terrain and roads. Aqueduct fragments use a blocked dry ruin's
footprint. Historical battle debris is independent of play and cannot reveal actual encounters.
The map generator, passability, random stream and save format stay unchanged.

Give the static remains more presence than the motion. Attach intermittent effects to existing
models, fade them at distance and mask them in fog. A coastal observatory doubles as a beacon.
The calendar drives succession on original abandoned mines until restoration. No new actors,
light sources affecting other tiles or persistent animation state are needed.

### ADR-668: Offline scenery index order (2026-12-19)
**Status**: implemented. Extends ADR-651 and ADR-664.

Reorder opaque reduced triangles offline where both vertex cache estimates improve materially.
Keep each surface's oriented triangles, thresholds, original packed attributes, full detail and
material boundaries. Check the main and shadow resources independently against both texture tiers.

Use the [selective order](../../docs/papers/geometry-order-2026-12-19.md) on four obstacles and
the large boulder. It retains most of the modeled shadow benefit at a smaller storage cost than
the wider trial. Frame times were effectively unchanged. Leave vertex welding and shared fetch
remapping in the offline analysis until a full-stream implementation shows a measured benefit.

### ADR-669: Road crossings and known settlements (2026-12-19)
**Status**: implemented. Extends ADR-614 and ADR-632.

Leave dirt crossings as fords. Require both approaches to meet the road grade. Before spacing
and slope checks, admit 2 of 16 gravel scores and 5 of 16 cobblestone scores in the wilderness.
Within five tiles of a known settlement, admit 6 and 10 respectively. Give the higher threshold
priority within four tiles. Derive settlement influence from the viewer's drawn footprints so an
unknown village cannot announce itself with a bridge. Rebuild affected road chunks on changes.

Keep the timber supports, stone arches, drains and occasional wayside shrine in existing road
surfaces. Preserve movement costs, saves and map generation.

### ADR-672: Resolution-based UI scales and window bounds (2026-12-20)
**Status**: implemented. Extends ADR-309; replaces its unrestricted scale availability and window-size behavior.

Constrain windowed apps to 720–2560 vertical pixels. Do not resize native fullscreen, where the monitor mode may be outside those bounds.
Offer 100 % at 720p, 150 % at 1080p and 200 % at 1440p, with smaller options retained at taller heights. Normalize legacy editor
preferences to the shared 100/150/200 % choices. A saved preference above the current height's limit remains saved while its effective
scale temporarily falls to the largest available choice; growing the window restores the preference. Keep the game's separate width-fit
cap for the 960 × 540 HUD safety area.

### ADR-673: Scenery texture mips follow the reviewed geometry LOD (2026-12-20)
**Status**: implemented. Extends ADR-651 and ADR-658.

Use the existing scenery batch's projected-size selection for both reduced geometry and texture
sampling. The full, medium and low levels cap the largest sampled texture side at 1024, 512 and
256 px, respectively; do not make duplicate texture copies or alter shared source materials.
Apply the cap to albedo, normal and roughness maps, respecting each map's own dimensions and
retaining sources smaller than the selected cap. A saved Scenery detail distance preference
scales the same projection measure: High 1.35×, Medium 1× (the existing thresholds), Low 0.75×.
This changes selected mips, not texture residency; the separate graphics quality setting still
chooses the model texture set when a game starts or loads. Inspect slow zooms and representative
hardware before expanding the reviewed geometry pilot.

### ADR-675: Spell costs and details stay within the open book (2026-12-20)
**Status**: implemented. Extends ADR-493 and preserves its cover, category tabs, school bookmarks and spell actions.

Keep six spell entries on the left page and use the free right page for the selected spell's information. Hover, focus or right-click selects
details; a left click casts or arms only an available entry. An unavailable entry remains inspectable and marked, and its complete reason
appears in red. Keep its actual cost visible in the list and details, including discounts, rather than replacing it with the refusal or a base
cost from the generic information sheet. Bound long notes and effects in a scroll view. Keep the category tabs, school bookmarks and tier picker
independent; reset the selected detail when a page or filter changes. Battle-only spells outside battle show their restriction without casting.

No rules or saved data change. Verify the 720p and 1080p game book renders, refusal text, and existing adventure and battle spell actions.

### ADR-678: Sortable kingdom, guild and intelligence reports (2026-12-20)
**Status**: implemented; final rendered check pending.

Use a shared, scrollable report table with visible sortable headings, named rows, units and explicit totals. Kingdom income rows show source and
detail, daily amounts or provider stock across all six resource columns; show zero as `0` and keep daily and stored totals outside sorting. Guild
rows name the category and unit and compare players by rank only: do not expose the balances used to calculate those ranks. Preserve tavern row
limits, the Den's full table and the tournament refusal.

Intelligence rows use only the event's report data, label the source and report day when supplied, and distinguish absent/unknown fields from known
zeroes. Keep Veil and Scouting count ranges and aggregate them as ranges rather than estimates. The event has no older per-object sighting timestamp;
do not infer one or persist a report history. If a Scouting snapshot has no day, show Unknown rather than the current day.

No rules, save format or protocol changes. Verify kingdom, guild and intelligence layouts and sorting at 720p and 1080p, including report source
and day labels and existing tournament/tavern gates.

### ADR-680: Game menu preferences, live previews and stable category actions (2026-12-20)
**Status**: implemented and verified in Godot.

Keep preferences in distinct general, Sound, Layout, Graphics and Combat categories, separate from Save/load. Long category pages scroll inside a
bounded viewport while the action footer remains in the same position. Reset category changes only that category; Apply persists the live changes,
and Resume (or Close before a game) leaves the panel and saves them. Before a game, expose Graphics, Sound and Layout without requiring a map.

Show a lightweight illustrative map/HUD in Layout and Graphics. It reflects the actual effective UI scale and mirrored side arrangement; Graphics
also indicates Atmosphere on or off. This preview communicates settings but is not an in-world scene or a performance simulation. Smoke checks cover
pre-game changes and category resets at 1280×720 and 1920×1080. Rendered frames at both sizes confirmed the preview changes and stable F10
footer across all five preference categories, with 150% scale and reset also checked at 1080p.

### ADR-682: Protect projected outlines and cull hidden editor geometry (2026-12-20)
**Status**: limited to the reviewed pilot and editor. Extends ADR-651, ADR-668, ADR-670 and ADR-673.

Uniformly simplifying opaque surfaces erased thin details in the fixed comparison views.
Lock projected outlines and holes from multiple directions before reducing those surfaces.
Keep the imported filter on static cutouts, original canopy cards, full-detail vertices and
the fixed comparison set. Review the new reduced silhouettes separately while checking the
same full-detail coverage. Meeting the triangle target alone does not authorize expansion.

The integrated GPU spends much of the editor frame drawing objects outside the visible map
and shading ground behind docks. Limit submissions with conservative local bounds and use
the opaque interiors of editor panels to reject hidden fragments. Keep the gameplay camera,
editor picking coordinates, resolution and performance budgets unchanged. See the
[measurements](../../docs/papers/geometry-outlines-2026-12-20.md).

### ADR-683: Faction charges on adventure flags (2026-12-20)
**Status**: implemented. Extends ADR-211, ADR-301 and ADR-489.

Keep the town screen's convention on the map. A town's figure identifies its faction and the cloth identifies
its owner. Mines, dwellings and providers can change hands independently of the buildings around them. Use
the remembered owner's public starting faction for these flags. Looking up current towns could disclose a
capture through fog or give two sightings of the same owner different arms. Leave the cloth plain when
there is no faction to show. The editor can preview a fixed starting town before a game exists.

Sample the existing charge art on the moving cloth so it follows the folds and the mine's change of flag.
Mipmapped layers let every faction share one regional cloth batch. Tilt the fabric beyond its hoist so
the figure is legible from the [adventure camera](../../docs/design/presentation.md#adventure-map-readability).

### ADR-684: Battle forecasts, reports and controls (2026-12-20)
**Status**: implemented. Extends ADR-090 and ADR-680 and supersedes the result sequence in ADR-314.

Use the [same rows](../../docs/design/presentation.md#battle-screen) before and after combat so the player can compare both
armies at a glance. Fold Necromancy into the rewards section. Quick combat can finish drawing during `BattleEnded`,
before the hero receives anything. Record the displayed battle's reward events and render after dispatch so that the
report counts only loot the victor received. A forecast lists available loot because backpack capacity can limit it.

Keep the choice between a reversible preview and immediate resolution visible beside the actions. Share the local
battle controls between F10 and the battlefield so that skipping animations never implies handing over command.

### ADR-685: Anchored and pinned inspection (2026-12-20)
**Status**: implemented. Extends ADR-460 and supersedes the placement and dismissal rules in ADR-154 and the short artifact exception in ADR-506.

Use the same [information sheet](../../docs/design/presentation.md#information-windows) for a right click, the controller
and the action menu. A control's rectangle is a stable anchor regardless of where the pointer last rested. Keep long sheets
scrollable and allow one pinned snapshot so the player can compare it with another control without losing the source.
Dismiss it on handover so the next player cannot read it. Measure translated tips after hover details have loaded to keep
brief descriptions in the status bar and leave the larger sheet for deliberate inspection.

### ADR-687: Quest history and adventure cards (2026-12-20)
**Status**: implemented. Extends ADR-678 and ADR-686. Supersedes the notice and answer presentation in ADR-317.

Keep the [stage a rival won](../../docs/design/adventure-map.md) as personal history. Replaying the same commands rebuilds it
without changing quest eligibility or the save digest. Use remembered entrances for navigation. Send each LAN seat only
its offered objectives, answer effects and opened puzzle cells relative to the frame. This keeps scripts, other stages
and the puzzle origin private. The view schema requires matching builds.

Use one [illustrated card](../../docs/design/presentation.md#camera-and-ui) for requests and reports. Selecting an answer
leaves the consequences available for comparison until confirmation. Queue passive results separately for each player
so movement and a follow-up question cannot discard a reward or obscure a required choice.

### ADR-688: Town service previews (2026-12-20)
**Status**: implemented. Extends ADR-296, ADR-516 and ADR-576.

Use the [town service previews](../../docs/design/presentation.md#town-screen) approved in the game UI review.
Keep the recruitment illustration and share the stack and quantity controls. A dwelling's next growth can differ
from this week's, and the same recruits can cost a different amount when sent to a governor. Quote the actual
source, buyer and route before sending the existing commands. Show prices even for owned machines and compare
the governor's benefits with the candidate's in the same units. Keep the army and both stacks together through
the final, Cancel-first transformer question so the player can check every irreversible loss.

### ADR-689: Hero and exchange previews (2026-12-20)
**Status**: implemented. Extends ADR-407, ADR-462 and ADR-505. Supersedes parts of the layouts in ADR-463 and ADR-503.

Apply the [approved hero and exchange designs](../../docs/design/presentation.md#hero-and-exchange-screens).
A visitor must keep a creature while a garrison may empty. A weapon can replace another on a direct drop
or go into a backpack on a quick transfer. Show the planned result for each side before sending the existing
commands. Preserve the exchange opening as the single Undo point. On narrow screens give both inventories
priority and let the player bring both portrait cards forward together.

Use the battle deployment calculation for the formation diagram so large stacks and additional columns stay
accurate. Give skills a focus caption and distinguish a siege-only machine from one ready in the field.
Keep dismissal beside the hero's identity and name the losses before confirmation so an inventory change
cannot be confused with removing a hero.

### ADR-691: Compact controls in UI reviews (2026-12-20)
**Status**: accepted. Extends ADR-204 and supersedes the control labelling default in ADR-576.

The shared recommendation to pair an icon with a verb encouraged duplicate captions. On the End turn tile,
the caption took space away from both the hourglass and the day markers. The status bar already carries the verb
and shortcut. Apply [Compact controls](../../docs/design/presentation.md#compact-controls) in design and in agent reviews.

Reviewers should test recognition at play size and check the status bar before recommending text. A comparison
table needs headings because the player reads several values at once. That distinction depends on the task,
so the agent instructions, playtest skill and invariant checklist carry the check.

### ADR-692: Pressed icons for exclusive game choices (2026-12-20)
**Status**: implemented. Extends ADR-691 and supersedes the formation controls in ADR-481.

The owner asked for the choice itself to show the selection. The radio ring beside each formation took room
from the diagram and left little space for the difference between the two icons. The shared button frame now
keeps a grouped selection inset while another button has focus. This also distinguishes the saved deployment
from a temporary preview. See [Compact controls](../../docs/design/presentation.md#compact-controls).

### ADR-694: Distinct battle actions and concise status text (2026-12-20)
**Status**: implemented. Extends ADR-691 and the battle HUD in ADR-314.

The owner accepted [finding 01](../../docs/papers/game-ui-review-2026-12-20.md#accepted-improvements).
In the captured battle the flag meant fleeing, while the downward sword offered a paid surrender.
The sideways Wait icon also lost its hourglass silhouette at play size. Keep the existing action groups and
use the [battle symbols](../../docs/design/presentation.md#battle-screen) to distinguish these actions.
The Quick combat swords need a recognition check before any replacement is chosen.

The owner also asked to avoid repeating titles nearby. In the Quick combat status bar, the command and
shortcut appeared twice before the warning about losing manual control. The [compact controls rule](../../docs/design/presentation.md#compact-controls)
applies across the game, including headings and status descriptions. Keep the warning in full.

### ADR-695: Town recruitment and bulk action buttons (2026-12-20)
**Status**: implemented with the sizing revision. Extends ADR-688.

The owner accepted [finding 02](../../docs/papers/game-ui-review-2026-12-20.md#accepted-improvements).
Two sizes of the same pennant made browsing and bulk recruitment hard to distinguish. Different silhouettes
let both bulk actions share the [town service grid's dimensions](../../docs/design/presentation.md#town-screen)
while preserving the existing purchase preview and confirmation.

### ADR-696: Army controls and group spacing (2026-12-20)
**Status**: implemented with the spacing revision. Extends ADR-691.

The owner accepted [finding 04](../../docs/papers/game-ui-review-2026-12-20.md#accepted-improvements).
In the first sketch, the button bevels, enclosing frames and divider crowded one another. The town grid
already fits a narrow space and can be reused. Dismiss hero and Dismiss stack both resembled a crossed-out
stack, despite different losses. Use the [shared layout and icon rules](../../docs/design/presentation.md#compact-controls)
to keep actions recognisable in a row or grid and identify the target before confirmation.

### ADR-697: Player colour and selection feedback (2026-12-20)
**Status**: implemented. Extends ADR-692 and ADR-689.

The owner accepted [findings 05, 06 and 07](../../docs/papers/game-ui-review-2026-12-20.md#accepted-improvements).
Inconsistent outlines made different controls look more or less important. Apply the same
[player colour and highlight treatment](../../docs/design/presentation.md#compact-controls) across the game.
Marketplace needs stock counts and the trade quote during comparison. Exchange needs a single clear destination
and predicted results because moving an item and swapping two inventories have different effects.

### ADR-698: Adventure and replay symbols (2026-12-20)
**Status**: implemented for Quests and replay.

A rolled scroll could read as a telescope. The two replay jumps resembled playback controls and the takeover
button resembled a second Play button. The owner accepted the [quest and replay proposals](../../docs/papers/game-ui-review-2026-12-20.md#accepted-improvements).
Move is a separate [recognition study](../../docs/papers/game-ui-review-2026-12-20.md#move-reference).

### ADR-699: Compact actions and readable details (2026-12-20)
**Status**: implemented. Extends ADR-678, ADR-679, ADR-687, ADR-689 and ADR-691.

The owner accepted [both save proposals, findings 11–14 and the text references](../../docs/papers/game-ui-review-2026-12-20.md#accepted-improvements).
Distinct symbols help players recognise building types and distinguish deleting a record from resuming play.
Repeated record fields, selection summaries and oversized report windows make the extra information harder
to find. Players still need costs, outcomes, restrictions and explicit confirmations at the point of decision.
See [Compact controls](../../docs/design/presentation.md#compact-controls) and the [save browser](../../docs/design/victory-and-modes.md).

### ADR-700: Shared beige and command icon finishes (2026-12-20)
**Status**: implemented. Supersedes part of ADR-421. Extends ADR-697 and ADR-699. Resolves ICON-1.

The owner chose `#E0B060` after comparing the heading, title, selection and icon shades together.
[Compact controls](../../docs/design/presentation.md#compact-controls) share this accent so a change of
screen does not change the meaning of the highlight. Player colour takes precedence on selection.
The [two command finishes](../../docs/design/presentation.md#camera-and-ui) reuse one silhouette and
exchange the materials. Keeping Coloured as a separate option preserves existing preferences and
recognition of painted artwork. The Hall identifies types by stable building ids and dwellings by their
creatures, so different languages and upgrades need no new initials or artwork.

### ADR-701: Might and Magic paper dolls (2026-12-20)
**Status**: implemented. Slot placement superseded by ADR-704. Supersedes HXS-7 of ADR-407. Extends ADR-461 and ADR-503.

The owner asked for male and female figures for both Might and Magic. Use four painted costumes on the
[hero and exchange screens](../../docs/design/presentation.md#hero-and-exchange-screens). The hero's class
selects the costume family. The [roster](../../docs/technical/development.md#editing-heroes) associates the
cut with the displayed portrait so renamed heroes and map portrait overrides work without new saved state.
The figure is an art choice even for nonhuman portraits and has no effect on equipment rules.

In the game camera a central head slot covered the entire visor or hood. Flanking the figure with the
equipment keeps both visible and gives the four costumes the same drop targets. Muting the figure
during a transfer leaves the highlighted destinations easy to distinguish on both sides.

### ADR-702: Weapons and shields on paper dolls (2026-12-20)
**Status**: superseded by ADR-704. Extends ADR-701.

The owner asked to see equipped weapons and shields on all four figures. Reuse each artifact's painting
on the [hero and exchange screens](../../docs/design/presentation.md#hero-and-exchange-screens) so the item
in hand matches its slot. Fit each weapon by the grip and each costume by the hand. This keeps changes of
gear visible without separate paintings for every combination. A relic that occupies both hands shows
the corresponding pieces because its combined icon depicts the whole outfit. Keep the interaction and
the complete relic icon on the existing tiles.

### ADR-703: Adventure map shadow culling (2026-12-20)

**Status**: implemented. Extends ADR-022, ADR-588 and ADR-656.

The owner chose a 7–28 m play camera starting at 15 m. Close to the ground, one tree can
keep a whole grove in several shadow cascades. Keep the logical regions and draw only copies
whose wind-expanded bounds or cast shadows can reach the view. Partition crowded tree draws
at close range. The extra draws buy little at travel zoom. Coarse shadow meshes lightened the
canopy in a matched view, so keep the original meshes and sun settings. See the
[spatial groups](../../docs/technical/geometry.md#spatial-groups) for the rendering rules.

### ADR-704: Artifact slots over the four paper dolls (2026-12-20)
**Status**: implemented. Supersedes the layout in ADR-701 and all of ADR-702.

After reviewing the equipped figures, the owner chose the original artifact positions on the
[hero and exchange screens](../../docs/design/presentation.md#hero-and-exchange-screens).
Keep the four costumes from ADR-701 behind the tiles. The tiles alone show equipment, so the hero
can change appearance with the portrait and class while the familiar drop targets stay in place.

### ADR-705: Adventure map performance by hardware (2026-12-20)
**Status**: implemented. Extends ADR-472, ADR-530, ADR-590 and ADR-649. ADR-713 supersedes the editor painting requirement for LOD rollout. ADR-728 supersedes the integrated FPS target.

The owner chose 30 FPS on Low for the Zen 4 integrated Radeon and at least 120 FPS on High for
the RX 7900 XT. Use the [game timing profiles](../../docs/technical/development.md#game-timing)
for the large-map rollout checks. Keep the general probe and the loading, handover and resource
limits. A window that shrinks to the desktop can mask a miss, so fix the output size for both profiles.

The integrated GPU spent most of the opening frame shading terrain. Compile the two ground paths
separately and reduce repeated samples on [Low](../../docs/design/presentation.md) while retaining
the preset's resolution and height blending across different terrains. Keep the full pattern on
Medium, High and the editor.

The owner excludes low-end hardware from editor support. Keep the two existing texture sets
as High and Medium. Require both to meet the [editor target](../../docs/technical/development.md#editor-timing)
of 120 FPS on the RX 7900 XT. The editor draws the entire map and has different hardware
requirements from play. Integrated editor timings are diagnostic only.
Use optimized C# for the editor stroke. The [measurements](../../docs/papers/geometry-performance-2026-12-20.md#hardware-targets)
include the initial press. Keep terrain chunks parallel and finish the shared corner calculation
before dispatching the chunks. Scheduling more workers while readers waited for the same
height cache could stall a single brush press for over a second.

### ADR-706: Tree trunk shadow detail (2026-12-20)
**Status**: implemented. Extends ADR-703.

The owner asked to reduce shadow geometry at travel and overview zoom. At those distances
most trees in the landscape fixtures still cast visible shadows. Splitting groups further
adds many draws for little gain, and simplifying the leaf cards lightens the canopy. Use
the imported lower-detail trunk and branch indices only in the shadow pass. Keep the leaf
surface and the camera-facing tree intact. The [tree shadow rules](../../docs/technical/geometry.md#tree-shadows)
cover the zoom thresholds, fallback and comparison control.

### ADR-707: Paper doll stance and empty slots (2026-12-20)
**Status**: implemented. Extends ADR-704.

The empty helmet and armour glyphs doubled the painted details and the boots slot sat between widely
spaced feet. The owner chose a narrower stance and blank empty cells on the
[hero and exchange screens](../../docs/design/presentation.md#hero-and-exchange-screens).
Keep the slot outlines and original targets so players can still see where to drop equipment.

### ADR-708: Paper doll proportions and tailoring (2026-12-20)
**Status**: implemented. Extends ADR-707.

The owner asked for more natural robe openings and adult proportions across the four figures.
Paint the folds, lining and boots together so the cloth hangs around the legs. Fit each costume to
the [hero panel](../../docs/design/presentation.md#hero-and-exchange-screens) using estimated inseam
and knee positions. As a visual reference, the [FAA anthropometry tables](https://hf.tc.faa.gov/hfds/download-hfds/hfds_pdfs/Ch14_Anthropometry_and_biomechanics_Oct2009.pdf#page=25)
(measurements 34, 38 and 49) give ratios of roughly 47–48% and 28–29% of stature above the floor
from the male and female medians. Allow for headgear and preserve the original equipment targets.

### ADR-709: Adaptive tree shadow batches (2026-12-20)
**Status**: implemented. Extends ADR-703 and ADR-706. Split threshold superseded by ADR-715.

The owner chose adaptive shadow batching to preserve canopy detail. One nearby tree can
pull a grove into two sun cascades. Individual draws avoid that overlap at a steep cost
in draw calls. Allow one extra shadow draw where enough trees clear the last split
together. Retain all visible instances and leaf cards. See the [tree shadow rules](../../docs/technical/geometry.md#tree-shadows)
and [measurements](../../docs/papers/geometry-shadow-culling-2026-12-20.md#adaptive-tree-shadow-batches).

### ADR-710: War machines above miscellaneous artifacts (2026-12-20)
**Status**: implemented. Supersedes the hero screen's machine placement in ADR-461.

The owner wanted a larger figure without losing equipment space. Combining the two side columns
lets the figure grow while the artifact targets stay the size of backpack cells. The exchange
still fits two heroes side by side. See the [equipment layout](../../docs/design/presentation.md#hero-and-exchange-screens).

### ADR-711: Screen-space leaf shadow detail (2026-12-20)
**Status**: implemented. Extends ADR-706 and ADR-709.

Flattening every leaf card changed fine shadows in dense crowns. The owner chose to
simplify only bends that project below half a pixel, preserving every card and its
alpha texture. Use the existing shadow batches and keep full detail at close zoom
and in cinematic views. See the [tree shadow rules](../../docs/technical/geometry.md#tree-shadows).

### ADR-712: Shared equipment column (2026-12-20)
**Status**: implemented. Extends ADR-710 and supersedes exchange machine placement in ADR-461.

The owner wanted both heroes in an exchange to use the same equipment layout as the hero screen.
Anchoring the two groups at opposite ends separates machines from artifacts and keeps the lower
edge aligned with the actions. See the [equipment layout](../../docs/design/presentation.md#hero-and-exchange-screens).

### ADR-713: Editor painting target and catalog LODs (2026-12-20)
**Status**: implemented. Supersedes the editor FPS gate in ADR-705. Extends ADR-651 and ADR-673.

The owner kept the 120 FPS editor target on the RX 7900 XT and made it advisory for LOD rollout.
Keep measuring both editor tiers and require valid samples, opening, validation, resource and game
checks. The [editor timing probe](../../docs/technical/development.md#editor-timing) retains strict
standalone checks. Extend the [map levels](../../docs/technical/geometry.md#map-pilot-levels) to
obstacles first and then scenery. Protect thin surfaces even when only texture detail can change.

### ADR-714: Equipment actions beside the boots (2026-12-20)
**Status**: implemented. Extends ADR-712.

The owner asked for the same controls on both screens. Flanking the boots leaves more height for
the figure. In exchange the book supports inspection while a transfer is pending, so spells cannot
interrupt that decision. See the [equipment actions](../../docs/design/presentation.md#hero-and-exchange-screens).

### ADR-715: Tree shadow cost and wind bounds (2026-12-20)
**Status**: implemented. Supersedes the split threshold in ADR-709 and extends ADR-711.

Trees vary in cost across species and zoom levels. The owner chose to weigh the triangles
that can skip a cascade against the extra draws. Use tighter bounds for the shadow draws
that still include the full gust and rider motion. Keep the original bounds for visible
trees, close zoom and cinematics. See the [tree shadow rules](../../docs/technical/geometry.md#tree-shadows).

### ADR-716: Map shadow shaders, receivers and static cache (2026-12-20)
**Status**: implemented, cache prototype. Extends ADR-488, ADR-703 and ADR-715.

The owner asked to reduce repeated shading and shadow work. Use dedicated materials on
the shadow-only tree meshes, share a cloud field over terrain and water and reject
off-screen casters only when known terrain rules out every receiver. Separate static
and moving depth in an isolated prototype so invalidation and overlap can be tested
before changing the game's sun cascades. See the [map shadow rules](../../docs/technical/geometry.md#shadow-shaders-and-clouds).

### ADR-717: Living ground cover and regional plants (2026-12-20)
**Status**: implemented. Extends ADR-554, ADR-625 and ADR-645.

The owner asked to complete environmental motion and fill the remaining regional plant gaps.
Reuse existing scatter positions and the projected density rule for six small shared meshes.
Keep motion in the renderer so camera, visibility and quality changes leave the simulation
and saved maps alone. Batch the rare airborne details by clutter chunk and filter them by
current sight. See [ground cover](../../docs/design/ground-cover-plan.md#6-environmental-motion)
and [regional coverage](../../docs/content/environment-gaps.md).

### ADR-718: Static depth replay in map cascades (2026-12-20)
**Status**: default superseded by ADR-730. Extends ADR-716.

The owner asked to measure static shadow caching in the game at travel and overview
zoom while preserving visual quality. Replay static scenery depth in the sun's existing
cascades so dynamic shadows, receivers and soft filtering still use the same depth test.
Keep native casting as the default while replay has measurable edge differences.
See the [static shadow cache](../../docs/technical/geometry.md#static-shadow-cache).

### ADR-719: Map lighting history and occlusion (2026-12-20)
**Status**: implemented. Extends ADR-488, ADR-530, ADR-621 and ADR-716.

The owner asked to ground scenery and small objects, avoid drawing hidden geometry
and reuse lighting during camera movement. Use GTAO and sun contact shadows on the
High adventure map. Reproject one lighting sample and accumulate low mist separately,
discarding history across players and camera cuts. Preserve the shared cloud field.
Use Godot's hierarchical depth test with explored hill faces and opaque building
faces that survive every detail level. See the [map lighting rules](../../docs/technical/geometry.md#map-lighting-and-occlusion).

### ADR-720: Adaptive vegetation and pickups (2026-12-20)
**Status**: implemented. Extends ADR-673, ADR-706 and ADR-713.

The owner asked to extend adaptive detail to living trees, deadwood and shrubs, then resource
piles, chests and pickups. Reuse the scenery distance setting and projected-size bands.
Retain leaf cards and independent tree shadow cuts to protect canopy gaps and the existing
depth pass. Fit reviewed pickups to their live instances and allow for vertex motion. Keep
procedural effects and transparent surfaces intact. Compare repeated models by instance
because the Godot 4.8 primitive counter can omit copies of surfaces with LODs.
See the [map detail rules](../../docs/technical/geometry.md#map-pilot-levels) and
[rendered comparison](../../docs/papers/geometry-woodland-2026-12-20.md).

### ADR-721: Adaptive detail for the remaining map models (2026-12-20)
**Status**: implemented. Extends ADR-673 and ADR-720.

The owner asked for smooth geometry switches and three texture sampling limits across the
remaining map models. Share the projected-size bands and retain their history through edits to
the same group. Protect camera-facing guard contours, moving machinery and entrance lights.
Keep smoke and heat separate so fitted bounds cannot clip the effect or change fog handling.
The [map detail rules](../../docs/technical/geometry.md#map-pilot-levels) apply to the baked
cover pack independently of density. See the [camera checks](../../docs/papers/geometry-interactive-2026-12-20.md).

### ADR-722: Editor video memory budget (2026-12-20)
**Status**: superseded by ADR-724. Supersedes only the editor video memory limit in ADR-563.

The owner raised the editor limit to 3.5 GB to accommodate the full map with adaptive models.
Keep the existing probe units and enforce the limit for both supported texture sets, including
during LOD rollout. Gameplay budgets and the advisory painting target remain unchanged.
See [editor timing](../../docs/technical/development.md#editor-timing).

### ADR-723: Adventure map antialiasing (2026-12-20)
**Status**: implemented. Extends ADR-716 and ADR-719.

The owner asked for temporal and specular filtering, stable leaf coverage and better
occlusion during pans. On High, use Forward+ motion vectors with native-resolution
temporal AA. Restore local contrast after accumulation to keep distant crowns and grass
readable. Draw the HUD afterwards and isolate history by viewer.
Use one set of measured alpha scales for visible and shadow foliage. Keep the existing
normal variance filter and adjust its strength on the map. See the
[rendering rules](../../docs/technical/geometry.md#adventure-map-antialiasing).

### ADR-724: Preset video memory budgets (2026-12-20)
**Status**: implemented. Supersedes ADR-722 and the game video memory limit in ADR-554.

After the dense map checks, the owner requested 900 MB for Low gameplay, 1.9 GB for Medium,
3.7 GB for High and 5.5 GB for both editor presets. Use the active graphics setting for the
[game probe](../../docs/technical/development.md#game-timing) so custom runs get the same allowance
as matching hardware profiles. Keep the existing probe units. The
[editor probe](../../docs/technical/development.md#editor-timing)
still enforces memory during LOD rollout. All frame rate and handover targets stay unchanged.

### ADR-725: Map lighting and adaptive rendering (2026-12-20)
**Status**: implemented. Extends ADR-530, ADR-605 and ADR-723.

The owner asked for terrain contact blending, indirect lighting, adaptive particles and dynamic
resolution with FSR2. Generated maps and editor strokes need lighting that follows the current
terrain. Reuse the ground samples for contact shading and gather diffuse return from explored
terrain into a small probe grid. Keep the HUD and gameplay effects independent of GPU pressure.
Offer FSR2 explicitly because its reconstruction and memory cost vary across adapters. Preserve
the graphics preset in cinematic views and other scenes. See the [rendering rules](../../docs/technical/geometry.md#map-lighting-and-adaptive-rendering).

### ADR-726: Integrated graphics benchmark (2026-12-20)
**Status**: superseded by ADR-728. Extends ADR-705 and ADR-725.

The owner selected 1440 × 900 output at 30 FPS for integrated graphics. Measure the
[game profile](../../docs/technical/development.md#game-timing) at minimum, default and
maximum zoom. Report the internal scale separately so adaptive resolution remains visible
in comparisons. Keep the desktop profile and players' display settings unchanged.

### ADR-727: Conifer canopies, moving guards and thin scenery (2026-12-20)
**Status**: implemented. Extends ADR-711, ADR-713, ADR-720 and ADR-721.

Repeated conifers still submitted nearly every needle card. Allow visible card reductions on
the three [reviewed species](../../docs/papers/geometry-refinements-2026-12-20.md) at the two
existing switches. Keep full-detail cards, texture coverage, the original spruce bowl pilot
and independent shadow displacement limits. Require matched canopy masks and fewer measured
card samples before extending this exception.

Guard paint carries motion weights. Include those weights and displaced poses in the reduction
checks. Protect narrow gaps and thin stems by pinning triangles near silhouette failures.
Keep the finer mesh when the live camera exposes a gap, even if the offline checks passed.

### ADR-728: Integrated graphics at 720p (2026-12-20)
**Status**: implemented. Supersedes ADR-726 and the integrated FPS target in ADR-705.

After the [forest measurements](../../docs/papers/integrated-900p-2026-12-20.md), the owner chose
20 FPS at 1280 × 720 output on Low for the [integrated GPU benchmark](../../docs/technical/development.md#game-timing).
Retain all three zooms and report the internal 3D scale. Keep player settings, the desktop
profile and the separate revealed stress test. The benchmark sets a minimum, leaving faster
frames uncapped.

### ADR-729: Low forest and map edge rendering (2026-12-20)
**Status**: implemented. Extends ADR-703, ADR-706 and ADR-728.

The [revealed forest](../../docs/papers/integrated-720p-2026-12-20.md#revealed-forest) is GPU
bound even at Low's minimum scale. The owner requested separate tree visibility for camera
and sun, front-to-back drawing, cached fog detail and shared tree wind. Keep the current
geometry, motion, exploration rules and resolution. Limit the changes to Low gameplay
and compare [identical views](../../docs/technical/geometry.md#low-forest-rendering) at
all three zooms.

### ADR-730: Automatic static shadow caching (2026-12-20)
**Status**: implemented. Supersedes the opt-in default of ADR-718.

The [settlement comparison](../../docs/papers/map-surfaces-2026-12-20.md) showed lower
GPU times at both distances. Limit automatic replay to repeated, high-triangle stationary
geometry. Keep native casting during edits, camera churn and preparation. Share the same
depth row across translations of an identical basis. Keep native and expanded comparison
modes because fine shadow edges differ and the forest gains little.

### ADR-731: Terrain neighbourhoods and water chunks (2026-12-20)
**Status**: implemented. Extends ADR-478 and ADR-533.

Bake terrain IDs and shoreline membership per tile. Preserve live blending, relief and
lighting and the editor's ghost layer. The flat water shader uses world coordinates,
so equal spans of covered cells can share triangles. Split those rectangles at chunk
boundaries to keep painting and culling local. Keep the apron independently visible.
See the [surface checks](../../docs/papers/map-surfaces-2026-12-20.md).

### ADR-732: Desert plants and heavy guards (2026-12-21)
**Status**: implemented. Extends ADR-727.

Keep a passing middle reduction while independently retrying the far mesh against both
references. Accept a heavier middle mesh where moving guard outlines need it. Preserve
agave leaf seams and check colour inside the silhouette because an outline test missed
yellow patches. See the [18 comparisons](../../docs/papers/map-detail-2026-12-21.md).

### ADR-733: Scenery visibility and cached roof shadows (2026-12-21)
**Status**: implemented. Extends ADR-729 and ADR-730.

Cull bounded single copies with the same conservative shadow test as repeated scenery.
Order trees independently of their shadow casters at four-cascade travel and overview
zoom. The [forest and settlement checks](../../docs/papers/map-detail-2026-12-21.md)
support fewer submitted primitives and a shorter cache delay. Reconstruct roof slopes
inside each tile while rejecting depth discontinuities at eaves.

### ADR-734: Live terrain materials (2026-12-21)
**Status**: implemented. Extends ADR-731.

Keep full material baking in an offline probe. The [three fixtures](../../docs/papers/map-detail-2026-12-21.md#terrain-materials)
show a GPU saving, but the textures alone exceed High memory limits on large maps at
64 texels per tile. The bake also loses close detail and captures time-dependent shading.
Keep the live shader in both game and editor.

### ADR-735: Paired geometry for static models (2026-12-21)
**Status**: implemented. Extends ADR-732.

Retry middle and far cuts independently on static surfaces. Require a decreasing
total at each switch across the mesh, allowing protected surfaces to stay intact.
The [rendered checks](../../docs/papers/geometry-pairs-2026-12-21.md) caught small
disconnected features that passed the offline masks. Store their projected positions
with the reduction settings so rebuilds protect the same regions. Keep native vertex
streams, texture caps, shadow correspondence and switching thresholds.

### ADR-736: Grass battles and the Haven siege (2026-12-21)
**Status**: implemented. Extends ADR-052, ADR-144 and ADR-314. Answers CMB-15.

Use the grass clearing and Stonewatch as the first [combat art references](../../docs/design/presentation.md#battle-screen).
The [camera study](../../docs/papers/battle-scene-plan.md) showed lost foreground cells, repetitive ground
and a gate that was hard to distinguish from the wall. Fit the default view to the HUD and draw grid
and coverage together so a different ground material cannot hide the movement boundary.

Derive the dressing from stable encounter data. Looking up neighbouring map objects could disclose
hidden information, and spending game randomness on decoration could change a replay. Reuse the
map's imported models and texture tiers in battle-local batches. Give each fort target a separate
pivot so hits, restored damage and breaches leave the rest of the town alone. Keep the existing
terrain and faction fallbacks while the remaining scenes are reviewed.

### ADR-737: Battlefield terrain and town identity (2026-12-21)
**Status**: implemented. Extends ADR-736 and ADR-144.

A siege can happen on foreign ground. Choose the [landscape](../../docs/design/presentation.md#battle-screen)
from the encounter terrain and the [defences](../../docs/design/combat.md#sieges) from the supplied town.
Keep a shared implementation of the grid, crossing and damage states across those combinations.
Use catalogued scenery, regional buildings and the map's material sets so both texture tiers draw
the same silhouettes. Fit cliff segments to the exact blocked span, including the half-length cap.
The [rendered fixtures](../../docs/papers/battle-scene-plan.md#reproduction) use the same formations
across terrains to expose changes in contrast, spacing and targeting.

### ADR-738: Shared guard geometry and fishing settlements (2026-12-21)
**Status**: implemented. Extends ADR-552 and ADR-631.

Godot packages two imported scenes when identical guard meshes live under two paths. Keep one
geometry source and bind [world paint](../../docs/technical/development.md#guard-paint) per view.
Keep the UI import separate for its different filtering. Use the existing [landscape stamps](../../docs/design/tools.md#editor-stamps)
for arrangements whose parts already have independent footprints. A pair of fishing settlements
tests this approach without new meshes or changes to shipped scenarios. See the [measurements](../../docs/papers/asset-reuse-plan.md#first-results).

### ADR-739: Battle actors and spell effects (2026-12-21)
**Status**: implemented. Extends ADR-736, ADR-090 and ADR-487.

The simulation can be several steps ahead of the visible [battle](../../docs/design/presentation.md#battle-screen).
Keep the footprint, body pose and readout separate. Give each stack its own pose and flash on
the shared guard mesh. Fit each machine to its original one-column position and move its weapon
independently. Use planned endpoints for movement and missiles, then play spell accents at the
displayed positions when their events reach the queue. Separate short-lived effects from persistent
zone roots so skipping steps clears the former and preserves every surviving zone.

### ADR-740: Shared nature geometry and model parts (2026-12-21)
**Status**: implemented. Extends ADR-552 and ADR-738.

Nature models use several surfaces and image channels. Keep one authored GLB and record the
channels at import so the viewer can load just the selected [texture set](../../docs/technical/development.md#nature-texture-tiers).
Preserve the reviewed originals and the finish catalog. Assemble recurring site and fishing parts
before export. This keeps the existing shading, fog and placement boundaries. In the
[shore comparison](../../docs/papers/asset-reuse-production.md#rendering-the-baskets), separate
baskets required more visible and shadow draws with no consistent timing advantage.

### ADR-741: Battle camera detail and timing (2026-12-21)
**Status**: implemented. Extends ADR-658, ADR-736 and ADR-739.

The battlefield uses the reviewed scenery indices and texture bands with its own camera and world
positions. Reuse the map's fitted batches for static props. Keep animated guards individually
selectable and favour their silhouettes. A shared sun fitted to the hidden strategy camera can
change battle shadows after a map zoom. Fit the cascades to the board while combat is open and
restore the map range on close. A rebuild can reuse the open field's loaded art. Release it on exit.
Use the [live fixtures](../../docs/technical/development.md#battle-timing) for costs and the
scripted camera frames for readability. Capture encoding changes the timing of the game.

### ADR-742: Shared foliage and lava textures (2026-12-21)
**Status**: implemented. Extends ADR-740.

Compare source pixels, import settings and the reduced image independently for each
[texture tier](../../docs/technical/development.md#nature-texture-tiers). Two leaf materials
can share full colour but need different light cutouts. Two normal maps can match only after
reduction. Record those choices explicitly during import. A shared albedo also cannot determine
emission. Select the crack mask per variant and include it in the runtime finish cache key.

### ADR-743: Shared workshop finishes (2026-12-21)
**Status**: implemented. Extends ADR-740.

The site and mine workshops use the same quarry images but different normal strengths. Keep
each projection and its shading in the mesh. Generate [structural materials and import bindings](../../docs/technical/development.md#shared-object-finishes)
from the workshop recipes so compatible surfaces share a Godot resource without splitting
objects or changing their runtime shader selection. Keep the two relief strengths separate,
along with animated parts, products and effects. Verify the bindings on imported meshes.

### ADR-744: One portrait source for guard paint (2026-12-21)
**Status**: implemented. Extends ADR-738.

Generate [both world paint tiers](../../docs/technical/development.md#guard-paint) from the
catalog creature’s UI portrait. A paint edit can then refresh both tiers independently of depth
and geometry work. Keep generated world images in the repository so builds and imports work
without the art tools. The three Godot imports have distinct compression and mip requirements.
Preserve their paths and UIDs when refreshing paint.
