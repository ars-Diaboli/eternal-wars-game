# Mounted heroes

[Faction art](../../faction-art.md) · [Hero roster](../../hero-roster.md) · [Map readability](../../../design/presentation/adventure-map.md#adventure-map-readability)

These 2D concepts show the 36 rider designs for the adventure map. Each faction sheet places the male figure on the left
and the female figure on the right. Might riders occupy the top row and Magic riders the bottom row.
Conflux shows Magic riders only and Dragon Utopia shows Might riders only. Where the table lists two
mounts, the male rider uses the first and the female rider uses the second.

Each rider carries one spear or staff. The pennant below its tip shows the faction emblem on cloth in the player’s
colour, shown here in blue. Keep the free hand empty and the pennant clear of the rider’s face.

## Mounted models

Each [game model](../../../../src/Godot/EternalWars.Godot.Assets/scenes/mounted-heroes/)
pairs the rider with a mount on one skeleton. The taller standards let pennants fly back
over the riders. The eight town factions match the outlines of the castle banners.
Conflux has twin crystal points and Dragon Utopia has a swept wing.

The [three map meshes and the combat mesh](../../../technical/geometry.md#mounted-heroes)
share the same skeleton and animation clips. Review the four-second `Idle` loop, the
[ground stride](../../../design/presentation/controls-and-navigation.md#speed-settings) in
`Move` and the [spell gesture](../../../design/presentation/battle.md#battle-screen) in `Cast`.
In the gallery, open **Stride and cast** for four travel poses above four casting poses.
Check the weight shift between planted hooves or paws and the way the reins follow
the muzzle. At release, the free hand should reach toward the target while the
staff or spear clears the mount. The mount keeps its resting stance throughout the cast.
Check both sides in the orbit viewer, especially the far hand and the end of the shaft.
Use the [gallery instructions](../../../../tools/haven/heroes/README.md) to generate standalone
GLBs with embedded textures and compare each pose with its painting.

![All 36 mounted figures rendered from the combat models](models/overview.png)

## Factions

| Faction | Might mounts | Magic mounts |
|---|---|---|
| [Haven](#haven) | Armoured white horses | Dapple-grey horses |
| [Sylvan](#sylvan) | Unicorns | Moon does |
| [Academy](#academy) | Grey bulls | Snow leopards |
| [Necropolis](#necropolis) | Dark Knight’s warhorse and Death Knight’s warhorse | Spectral horses |
| [Inferno](#inferno) | Nightmare and Hell Charger | Demonic rhinos |
| [Dungeon](#dungeon) | Grim Raider’s raptor and Dark Raider’s raptor | Black panthers |
| [Stronghold](#stronghold) | Giant wolves | Giant boars |
| [Swamp Bestiary](#swamp-bestiary) | Gorgon bull and Mighty Gorgon | Elder Owlbear and Owlbear |
| [Conflux](#conflux) | — | Limestone rhino and moonlit spirit horse |
| [Dragon Utopia](#dragon-utopia) | Granite and glacier Dragonytes | — |

## Haven

The knights’ armour and their white horses’ barding share a burnished steel finish. Bright edges
and deep shadows separate the overlapping plates. Both knights wear articulated steel gauntlets.
A gold sun crowns the male knight’s closed helm. Steel wings frame the female knight’s open helm.
The male priest’s hood hides his entire face.

![Haven knights and priests](haven.png)

## Sylvan

Both unicorn riders wear forest-green hoods edged with gold leaves. The male mage wears a bronze circlet
with branching stag antlers and carries a forked amber staff. The female mage carries a crescent staff.

![Sylvan riders on unicorns and moon does](sylvan.png)

## Academy

The Titan wears a white crest. Gold rings float above the Djinn’s head, and her narrow cobalt skirt covers
her legs while leaving the bull’s flank visible. The astronomer’s narrow blue cloak leaves the snow leopard’s
spotted hindquarters visible. The Snow Maiden wears a fitted cobalt bodice with silver frost embroidery,
ivory sleeves and a pleated ivory skirt. A gold clasp gathers her white hair above a narrow blue cloak.
The pale blue crystals of her ice diadem echo the crystal in her staff.

![Academy Titan, Djinn, astronomer and Snow Maiden](academy.png)

## Necropolis

Both knights wear articulated steel gauntlets. The crowned skeleton rides the Dark Knight’s black
warhorse with a ragged mane and torn cloth. The female knight wears a crowned steel helm.
Her Death Knight’s warhorse has spiked iron barding, crimson cloth and cyan fire in its eyes.

Both mages ride spectral horses with pale bones and iron brow plates. Cyan light shines from
their eyes and between their ribs. Wisps of cyan fire curl through their black manes and tails.

The Arch Lich wears a bronze crown with ivory cheek guards, bone pauldrons and a burgundy cloak.
A bony claw grips the cyan crystal atop his iron staff.
The female mage carries a pointed spire staff.

![Necropolis knights on undead warhorses and mages on spectral horses](necropolis.png)

## Inferno

The male knight wears a closed helm with narrow red eye slits. The largest hook on his
pauldrons curves up to eye level. His Nightmare wears a pointed face guard and overlapping ebony plates
along its neck and flanks. Ember-red seams echo the knight’s armour and frame a red-eyed
skull on the horse’s breastplate.
The female knight wears jagged ebony plate with ember-red seams, clawed gauntlets and an
open-faced helm that leaves her braid visible. Her short-horned Hell Charger is unarmoured.

The silver-maned Gog wears blackened steel wizard armour with a high collar and bronze-edged
shoulder plates. An ember crystal glows at the centre of his breastplate.

The Gog and winged Succubus ride massive rhinos with hooked tails and clawed forepaws.
Ember-red cracks trace the horns, tails and forelegs. The hind feet retain three blunt toes.

![Inferno riders on a Nightmare, a Hell Charger and two demonic rhinos](inferno.png)

## Dungeon

Both raptors have long jaws, hooked tails and two powerful clawed legs. The male warrior rides
the Grim Raider’s raptor, with spiked plates from brow to shin. His white topknot emerges from his open helm.
The female warrior rides the Dark Raider’s raptor, with a leather harness over its violet scales.
The blindfolded mage wears his silver hair loose over his shoulders.

![Dungeon warriors on Raider raptors and mages on black panthers](dungeon.png)

## Stronghold

The bearded orc rides a charcoal-black wolf with grey guard hairs. The human warrior with the braided
ponytail and bone pauldron rides a grey-brown wolf.

The male shaman rides a sandy grey boar. Leather bindings hold curved tusks at the temples of his
fitted bone helm. The female shaman rides a brown boar and wears a rust-red scarf over her lower
face beneath a horned skull headdress.

![Stronghold wolf riders and boar-mounted shamans](stronghold.png)

## Swamp Bestiary

The male lizard captain wears a bronze helm with long, upturned ivory horns. He rides a Gorgon bull
with rounded plates. The female captain has turquoise scales, a coral crest and bronze armour.
Her Mighty Gorgon’s pointed scales shade from dark teal at the shoulders to maroon on the hindquarters.

The masked Witch Doctor rides an Elder Owlbear with a white throat, striped forelegs and long black claws.
The female shaman wears a crown of white heron feathers and rides a brown Owlbear.

![Swamp Bestiary captains on a Gorgon bull and a Mighty Gorgon, with shamans on owlbears](swamp-bestiary.png)

## Conflux

Both riders are Magic heroes. The male mage’s head, hands and legs match the Magic Elemental’s
burnished steel, with warm reflections and bright highlights across a finely mottled surface.
Gold ribs cross in pointed arches over a black opening where his face would be. Five short points
rise directly from his head to form a seamless crown. His charcoal robe covers
his knee and most of his shin. A small curved stirrup on a leather strap supports his steel foot
against the limestone rhino’s flank.

The Djinn has luminous blue skin, sapphire eyes and fine silver-blue markings across her
cheekbones. A single black braid falls over one shoulder. She rides a moonlit horse with
a white crescent on its brow.

![Conflux mages on a limestone rhino and a spirit horse](conflux.png)

## Dragon Utopia

Both riders are Might heroes. The male rider wears a battlemage’s teal robes over scale armour.
His wingless Dragonyte has angular granite scales. The female rider wears a crown of ivory dragon teeth
set in gold and carries a golden egg staff. Her wingless Dragonyte has rounded silver-blue scales.

![Dragon Utopia wardens on granite and glacier Dragonytes](dragon-utopia.png)
