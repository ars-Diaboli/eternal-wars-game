"""Fit specifications shared by the pack importer, authoring tools and LOD builder."""
import csv
from pathlib import Path


with Path(__file__).with_name('obstacle-fit.csv').open(encoding='utf-8') as source:
    OBSTACLES = {row['model']: row for row in csv.DictReader(source)}

with Path(__file__).with_name('grove-fit.csv').open(encoding='utf-8') as source:
    GROVE = {row['model']: row for row in csv.DictReader(source)}
