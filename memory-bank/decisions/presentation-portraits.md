# Decisions: Presentation · portraits

**Covers**: Presentation decisions for portraits.

**Current rules**: [docs/design/presentation.md](../../docs/design/presentation.md), [docs/content/prompts/](../../docs/content/prompts/). The design and technical docs state the rules as they are now; the ADRs below are the reasons and the history. A later ADR can change an earlier one: check the status and the [index](README.md) before relying on one.

| ADR | Title | Status |
|---|---|---|
| [285](#adr-285-creature-portraits-in-2--2-sheets-creature-and-puzzle-prompts-redone-to-the-key-paintings-rocky-ground-is-dark-granite-owner-adr-284-2026-11-22) | Creature portraits in 2 × 2 sheets; creature and puzzle prompts redone to the key paintings; rocky ground is dark granite (owner, ADR-284, 2026-11-22) | accepted |
| [289](#adr-289-creature-portraits-in-high-contrast-with-plain-bases-and-clearly-upgraded-upgrades-academy-creatures-redone-owner-adr-285-2026-11-22) | Creature portraits in high contrast with plain bases and clearly upgraded upgrades; Academy creatures redone (owner, ADR-285, 2026-11-22) | accepted; partly superseded |
| [293](#adr-293-sylvan-creatures-redone-to-the-owners-review-owner-adr-289-2026-11-22) | Sylvan creatures redone to the owner's review (owner, ADR-289, 2026-11-22) | implemented; partly superseded |
| [299](#adr-299-hero-portraits-womens-hair-medium-to-long-a-pose-of-each-kind-on-every-sheet-owner-adr-298-2026-11-22) | Hero portraits: women's hair medium to long, a pose of each kind on every sheet (owner, ADR-298, 2026-11-22) | accepted |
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
| [479](#adr-479-creature-portraits-on-one-scale-by-size-class-long-weapons-tails-and-wings-may-be-cut-26-sheets-to-regenerate-owner-2026-12-04) | Creature portraits on one scale by size class; long weapons, tails and wings may be cut; 26 sheets to regenerate (owner, 2026-12-04) | accepted |
| [480](#adr-480-the-pegasus-is-ridden-an-elf-rider-with-a-long-hafted-sabre-glaive-owner-adr-360-adr-479-2026-12-04) | The Pegasus is ridden: an elf rider with a long-hafted sabre glaive (owner, ADR-360, ADR-479, 2026-12-04) | implemented |
| [805](#adr-805-haven-field-tunics-and-ten-approved-creature-portraits-2026-12-28) | Haven field tunics and ten approved creature portraits (2026-12-28) | accepted |
| [806](#adr-806-complete-the-haven-portrait-set-with-distinct-upgrade-poses-2026-12-28) | Complete the Haven portrait set with distinct upgrade poses (2026-12-28) | implemented |
| [831](#adr-831-resting-poses-and-fitted-cloaks-for-creature-portraits-and-skinned-models-2026-12-29) | Resting poses and fitted cloaks for creature portraits and skinned models (2026-12-29) | implemented |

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
second sword and tabard, the guardian's tower shield and lowered pike). ADR-805 supersedes the base infantry clothing.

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
and torch, the archer's crossbow, the inquisitor's branding iron). ADR-806 supersedes the Marksman's crossbow specification.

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
icon framing rule's wide band (the army slots are 2:3, taller than wide). ADR-805 supersedes the base uniforms and refines the poses.
ADR-806 supersedes the Marksman's clothing and weapon pose.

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

### ADR-805: Haven field tunics and ten approved creature portraits (2026-12-28)

**Status**: accepted. ADR-831 supersedes only the attack poses.

The owner approved [ten Haven portraits](../../docs/content/art/creature-portrait-review-2026-12-28-haven.csv).
The Footman, Pikeman and Archer wear belted tunics over chainmail with no plate armour. The shared field dress
makes the change to decorated armour easier to see in small army slots. This supersedes the affected clothing
in ADR-325 and ADR-340.

Keep the [Haven poses](../../docs/content/prompts/creature-icons/haven.md) legible in silhouette. The Guardian
braces a halberd. The Monk and Priest share an open palm, with a sun staff and censer identifying the Priest.
The Paladin's vertical blade becomes a diagonal greatsword on the advancing Sacred Warrior. Swept amber wings and
a spear distinguish the Radiant Spirit from the Seraph's spread white wings and raised sword.
Use the approved contours for the adventure guards and both paint sizes (ADR-744). Creature rules stay unchanged.

### ADR-806: Complete the Haven portrait set with distinct upgrade poses (2026-12-28)

**Status**: implemented. ADR-831 supersedes only the attack poses.

The owner approved the remaining eight [Haven portraits](../../docs/content/art/creature-portrait-review-2026-12-28-haven.csv).
Keep each upgrade recognisable at army-slot size through its stance and equipment. The Crusader raises his sword above a kite
shield. The Marksman carries a crossbow at rest across his brigandine, replacing the wide winched bow and quilted jacket in
ADR-326 and ADR-340. The Zealot leans into a stride while the armoured Inquisitor stands upright with a square hammer.
The Griffin folds its wings and the Royal Griffin raises its wings and a talon. The Lancer stands at rest while the Champion charges.

Together with ADR-805 this covers all nine [Haven lines](../../docs/content/prompts/creature-icons/haven.md).
Use these outlines and both world paint sizes for the adventure guards (ADR-744). Keep the separate battle models and rules.

### ADR-831: Resting poses and fitted cloaks for creature portraits and skinned models (2026-12-29)

**Status**: implemented

The same creature appears in small army slots, as a map guard and in battle. A permanent
spell or raised weapon can hide the face or imply an attack before a turn starts. Use
[resting poses](../../docs/content/prompts/creature-icon-prompts.md#resting-poses) across
the three views. Keep anatomy, equipment and upgrade silhouettes distinct. An elemental's
body may itself be flame or cloud. Animate attacks from rest and preserve the release sockets.

This supersedes the attack poses in ADR-805 and ADR-806, including the raised swords and
charging Champion. The Haven armour choices, gameplay and mesh limits stay in force.

Cloaks keep their length but fall close to the body so they leave hands, weapons, legs and
mounts visible. Match the twelve fitted portraits on both meshes, including the Arch Lich's
ivory and bronze crown-helmet with a teal brow stone. Keep the existing animation tracks and
fit the cloth to the mantle joints. Check the edges and lining in profile, from behind and in motion.
