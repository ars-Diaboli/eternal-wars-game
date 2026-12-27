"""Exterior silhouettes. +Z faces the gate. See the key paintings in docs/content/faction-art.md."""
from site_town_haven import haven_town
from site_town_sylvan import sylvan_town
from site_town_academy import academy_town
from site_town_dungeon import dungeon_town
from site_town_inferno import inferno_town
from site_town_necropolis import necropolis_town
from site_town_stronghold import stronghold_town
from site_town_bestiary import bestiary_town
from site_town_firstborn import conflux_town, dragon_utopia_town


MODELS = {
    "town.conflux": conflux_town,
    "town.dragon-utopia": dragon_utopia_town,
    "town.haven": haven_town,
    "town.sylvan": sylvan_town,
    "town.academy": academy_town,
    "town.necropolis": necropolis_town,
    "town.inferno": inferno_town,
    "town.dungeon": dungeon_town,
    "town.stronghold": stronghold_town,
    "town.swamp-bestiary": bestiary_town,
}
