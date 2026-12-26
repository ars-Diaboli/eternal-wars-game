"""Neutral relief and UVs for bark, foliage, bast fibres and forest duff."""
import argparse
from math import tau
from pathlib import Path

import numpy as np

from scenery_parts import glb, models, write_part


def maps():
    """Author all channels from the same four height fields, before vertex tint."""
    from PIL import Image

    n = 512
    y, x = np.indices((n, n))/n
    rng = np.random.default_rng(4137)

    def noise(u, v):
        grid = rng.normal(size=(v+1, u+1))
        a, b = x*u, y*v
        i, j = a.astype(int), b.astype(int)
        s, t = a-i, b-j
        s, t = s*s*(3-2*s), t*t*(3-2*t)
        return ((1-t)*(grid[j, i]*(1-s)+grid[j, i+1]*s)
                + t*(grid[j+1, i]*(1-s)+grid[j+1, i+1]*s))

    fine = noise(247, 211)
    fleck = noise(88, 98)
    # Length runs along U. Narrow fissures fork where a plate breaks.
    line = y+.019*noise(4, 6)+.006*noise(17, 24)+.0016*fleck
    crack = np.abs(np.sin(line*tau*7+.72*noise(6, 12)))
    plates = .23*noise(8, 29)+.15*noise(17, 78)-1.22*np.exp(-crack*6)
    bark = plates+.115*np.sin(307*line)+.068*fine+.083*fleck
    midrib = np.abs(y-.5)
    veins = np.sin((x-.59*midrib+.015*noise(7, 5))*tau*13)
    leaf = .57*np.exp(-midrib*84)+.29*np.exp(-abs(veins)*6)+.12*noise(17, 12)+.047*fine
    fibre = .29*np.cos(tau*96*(y+.003*noise(4, 9)))+.21*noise(6, 123)+.073*fine
    duff = .24*noise(15, 17)+.18*noise(38, 46)+.135*fleck+.097*fine
    # Short curled leaf fragments and wood chips lie at mixed orientations.
    for i, j in rng.integers(16, n-16, size=(610, 2)):
        a = rng.uniform(0, tau)
        v, u = np.mgrid[-16:16, -16:16]
        r = (u*np.cos(a)+v*np.sin(a))/rng.uniform(6, 16)
        s = (v*np.cos(a)-u*np.sin(a))/rng.uniform(1, 7)+.42*r*r
        duff[i-16:i+16, j-16:j+16] += np.clip(1-r*r-s*s, 0, 1)*rng.uniform(.24, .93)
    h = np.block([[1.58*bark, leaf], [fibre, duff]])
    dy, dx = np.gradient(h)
    normal = np.stack((-1.65*dx, 1.65*dy, np.ones_like(h)), axis=2)
    normal /= np.linalg.norm(normal, axis=2, keepdims=True)
    grain = np.block([[fleck, fine], [fine, fleck]])
    value = 211+66*h+5*grain
    diffuse = np.stack([value+4, value, value-6], axis=2)
    orm = np.stack((249+32*h, 214-19*h+6*grain, np.zeros_like(h)), axis=2)
    for slot, array in (("albedo", diffuse), ("normal", 127.5*(1+normal)), ("orm", orm)):
        yield slot, Image.fromarray(np.clip(array.round(), 0, 255).astype("uint8"))


def write_maps(folder):
    folder.mkdir(exist_ok=True, parents=True)
    for slot, image in maps():
        image.save(folder/f"understory_{slot}.png")


def island(p, start, region, uv):
    """Keep edits local to this strip. Landscape.finish can then apply its usual weathering."""
    if not hasattr(p, "islands"):
        p.islands = {}
    for i, coord in zip(range(start, len(p.vertices)), uv, strict=True):
        p.islands[i] = .026+.448*np.array(coord)+.5*np.array([region%2, region//2])


def export(p, folder, name, cap):
    # Reuse the grain material's sampler, roughness and normal strength.
    doc, _ = glb["read_glb"]((models/"rural_timber_wagon.glb").read_bytes())
    doc["materials"][0]["name"] = "Understory"
    for image in doc["images"]:
        slot = image["name"].rsplit("_", 1)[-1]
        image.update(name=f"understory_{slot}", uri=f"textures/understory_{slot}.png")
    for i, uv in getattr(p, "islands", {}).items():
        pos, normal, _, paint = p.vertices[i]
        p.vertices[i] = pos, normal, uv, paint
    write_part(p, folder, name, cap, "Eternal Wars understory", doc)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("folder", type=Path, help="directory for the three full-resolution maps")
    write_maps(parser.parse_args().folder)
