"""Build a self-contained finish or distance review from the fixed game smoke maps."""
import argparse
import base64
from pathlib import Path

# Rectangles in the unchanged 1600x900 game camera, frame 21. Keep the contextual view underneath.
WAVES = [
    ("01", "Living crowns", "grove", (425, 202, 530, 190),
     "Oak on the left. Inspect the maple pair beside the chest in the wider view. Scots pine is unchanged."),
    ("02", "Dry stone", "quarry", (575, 240, 223, 355),
     "Granite below the snowy tor and basalt by the chalk scree. Compare the upper planes with their shaded feet."),
    ("03", "Understory", "grove", (580, 420, 217, 350),
     "Hazel beside the road and flowering elder below the dog rose. Check separation from the grass."),
    ("04", "Timber and masonry", "quarry", (815, 225, 214, 430),
     "Compare the dry well rim and the stranded cart rails. The gold mine and pickup retain their original finishes."),
    ("05", "Moss", "grove", (615, 218, 198, 396),
     "Moss twins above the road and basin below. Colour follows existing growth on upper surfaces. The ivy dolmen is unchanged."),
]


RANGE = [
    ("01", "Normal zoom", 10, (510, 225, 575, 430),
     "Check the road, mine entrance and chest against the shaded side of the trees."),
    ("02", "Close foliage", 21, (395, 180, 810, 510),
     "Compare the dark tree west of the road with the lighter one beside the rider. Follow their shadows to the ground."),
    ("03", "Left rotation limit", 28, (390, 105, 820, 690),
     "Look for a detached shadow or a missing crown between the rider and the entrance."),
    ("04", "Right rotation limit", 41, (390, 105, 820, 690),
     "The pine overlaps the lower hero ring at this angle in both builds. Check the guard and road beside it."),
    ("05", "Far pan", 51, (420, 238, 585, 415),
     "Compare the tree outlines and road as the camera moves away. The light fog boundary follows the viewer."),
]


DEADWOOD = [
    ("01", "Road bend", 10, (535, 216, 520, 430),
     "Check the wood against grass, snow and ash. Follow the road from the west to the entrance."),
    ("02", "Standing and fallen wood", 21, (520, 172, 605, 483),
     "Compare the thin crowns left of the rider and the fallen trunk above the chest. Check the roots and shadows."),
    ("03", "Rotated view", 28, (480, 145, 625, 553),
     "Follow the forks across the road and the pale branches below it. The guard and the chest should remain distinct."),
]


def build(before, after, out, distance=False, deadwood=False):
    pictures = []
    sections = []
    if deadwood:
        views, title, fixture = DEADWOOD, "Deadwood finishes", "deadwood"
    elif distance:
        views, title, fixture = RANGE, "Scenery variation and distance", "grove"
    else:
        views, title, fixture = WAVES, "Environment finishes", None
    phase = "Seed 1 · Game camera" + ("" if fixture else " · Frame 21")
    for tier, suffix in (("High", ""), ("Low", "-light")):
        for scene in dict.fromkeys(view[2] for view in views):
            name, frame = (fixture, scene) if fixture else (scene, 21)
            for side, root in (("before", before), ("after", after)):
                path = root / ("game-material-" + name + suffix) / f"frame{frame:08d}.png"
                data = base64.b64encode(path.read_bytes()).decode()
                pictures.append(f'<image id="{tier}-{scene}-{side}" width="1600" height="900" href="data:image/png;base64,{data}"/>')

    def pair(scene, box):
        x, y, w, h = box
        result = '<div class="pair">'
        for side in ("before", "after"):
            result += f'<figure><figcaption>{side}</figcaption><svg viewBox="{x} {y} {w} {h}">'
            for quality in ("High", "Low"):
                result += f'<use class="{quality}" href="#{quality}-{scene}-{side}"/>'
            result += "</svg></figure>"
        return result + "</div>"

    for number, name, scene, box, note in views:
        if fixture:
            name += f" · Frame {scene}"
        sections.append(f'<section><h2><small>{number}</small> {name}</h2><p>{note}</p>{pair(scene, box)}'
                        f'<details><summary>Game camera</summary>{pair(scene, (390, 105, 820, 690))}</details></section>')
    out.write_text("""<!doctype html><meta charset="utf-8"><meta name="viewport" content="width=device-width">
<title>""" + title + """</title>
<style>
body{background:#121917;color:#f0ecdd;margin:0 auto;padding:24px;max-width:980px;font:16px/1.5 system-ui}
h1,h2{font-family:Georgia,serif;font-weight:normal} h1{font-size:38px;margin-bottom:0}
small,summary,figcaption{color:#d7b97e} p{color:#bdcdc5} section{border-top:1px solid #405249;padding-bottom:24px}
nav{position:sticky;top:0;background:#121917;padding:18px 0;z-index:1} label{padding-right:20px}
summary,label{cursor:pointer} .pair{display:flex;gap:12px;justify-content:center;margin-bottom:16px}
figure{margin:0;width:49%;text-align:center} figcaption{text-transform:uppercase;letter-spacing:2px;font-size:12px}
svg{display:block;width:100%;max-height:430px} .Low,body:has(#low:checked) .High{display:none}
body:has(#low:checked) .Low{display:inline}body:has(#gray:checked) figure{filter:grayscale(1)}
</style>
<h1>""" + title + "</h1><p>" + phase + """</p>
<nav><label><input id="low" type="checkbox"> Low quality</label><label><input id="gray" type="checkbox"> Greyscale</label></nav>
<svg style="position:absolute;width:0;height:0"><defs>""" + "".join(pictures) + "</defs></svg>" +
                   "".join(sections), encoding="utf-8")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("before", type=Path)
    parser.add_argument("after", type=Path)
    parser.add_argument("out", type=Path)
    mode = parser.add_mutually_exclusive_group()
    mode.add_argument("--range", action="store_true", help="Compare the grove at five camera poses")
    mode.add_argument("--deadwood", action="store_true", help="Compare the six production dead trees at three camera poses")
    args = parser.parse_args()
    build(args.before, args.after, args.out, args.range, args.deadwood)
