"""Fit specifications shared by the pack importer, authoring tools and LOD builder."""
import csv
from pathlib import Path


with Path(__file__).with_name('obstacle-fit.csv').open(encoding='utf-8') as source:
    OBSTACLES = {row['model']: row for row in csv.DictReader(source)}

with Path(__file__).with_name('grove-fit.csv').open(encoding='utf-8') as source:
    GROVE = {row['model']: row for row in csv.DictReader(source)}

with Path(__file__).with_name('weathering-fit.csv').open(encoding='utf-8') as source:
    WEATHERED_PROPS = {row['model']: row for row in csv.DictReader(source)}

CARVINGS = {'obstacle_ivy_stairs', 'obstacle_ivy_column', 'obstacle_ivy_dolmen',
            'obstacle_flooded_arch', 'obstacle_kelp_pool', 'obstacle_grounded_skiff', 'rural_net_boat'}
