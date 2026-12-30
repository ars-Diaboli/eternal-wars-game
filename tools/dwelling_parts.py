"""Fit a town workshop shell to its adventure-map lot, retaining its material slots."""
import numpy as np

from site_art import m


def fit(draw, width, height, back, front, x=0):
    start = len(m.faces)
    draw()
    vertices = np.vstack([p for p, _, _ in m.faces[start:]])
    low, high = vertices.min(0), vertices.max(0)
    scale = np.array([width, height, front-back]) / (high-low)
    for i in range(start, len(m.faces)):
        poly, tint, paint = m.faces[i]
        m.faces[i] = ((poly-low)*scale + (x-width/2, 0, back), tint, paint)
