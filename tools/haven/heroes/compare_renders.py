"""Compare registered Godot renders. Write visual-comparison.csv under --after.

RGB MAE uses 8-bit channel values. SSIM uses 11x11 luminance windows with
population moments. Both include the union of the silhouettes, so moving a
limb counts even where it reveals the background. Scores measure change,
not whether the new art looks better.
"""
import argparse
import csv
from pathlib import Path

import numpy as np


try:
    from PIL import Image

    def read_rgb(path):
        with Image.open(path) as image:
            return np.asarray(image.convert('RGB'))

except ImportError:
    # The Blender Python used by project-python.ps1 has NumPy without Pillow.
    # Use libpng's simplified read API with in-memory input for Unicode paths.
    import ctypes as ct
    from ctypes.util import find_library

    class PngImage(ct.Structure):
        _fields_ = [('opaque', ct.c_void_p), ('version', ct.c_uint32),
                    ('width', ct.c_uint32), ('height', ct.c_uint32),
                    ('format', ct.c_uint32), ('flags', ct.c_uint32),
                    ('colormap_entries', ct.c_uint32), ('warning_or_error', ct.c_uint32),
                    ('message', ct.c_char * 64)]

    library = find_library('png16') or find_library('libpng16')
    if not library:
        raise SystemExit('Reading PNGs requires Pillow or libpng 1.6.')
    png = ct.CDLL(library)
    png.png_image_begin_read_from_memory.argtypes = [ct.POINTER(PngImage), ct.c_char_p, ct.c_size_t]
    png.png_image_finish_read.argtypes = [ct.POINTER(PngImage), ct.c_void_p, ct.c_void_p,
                                          ct.c_int32, ct.c_void_p]
    png.png_image_free.argtypes = [ct.POINTER(PngImage)]
    png.png_image_free.restype = None

    def read_rgb(path):
        data = path.read_bytes()
        image = PngImage(version=1)
        try:
            if not png.png_image_begin_read_from_memory(image, data, len(data)):
                raise ValueError(f'{path}: {image.message!r}')
            image.format = 2  # PNG_FORMAT_RGB
            rgb = np.empty((image.height, image.width, 3), dtype=np.uint8)
            if not png.png_image_finish_read(image, None, rgb.ctypes.data, 0, None):
                raise ValueError(f'{path}: {image.message!r}')
            return rgb
        finally:
            png.png_image_free(image)


def foreground(rgb, view):
    # preview.gd uses a flat portrait backdrop and an ivory studio floor.
    # Reject the floor's colour range including its soft vignette and shadows.
    r, g, b = rgb.astype(np.int16).transpose(2, 0, 1)
    if view == 'portraits':
        return (abs(r-251) > 3) | (abs(g-246) > 3) | (abs(b-239) > 3)
    return (r < 198) | (abs(r-g-6) > 3) | (abs(g-b-4) > 3)


def window_sum(values):
    # A summed-area table, zero padded for windows clipped at image edges.
    s = np.pad(values, (6, 5)).cumsum(0, dtype=np.float64).cumsum(1)
    return (s[11:, 11:] - s[:-11, 11:]) - (s[11:, :-11] - s[:-11, :-11])


def compare(before, after, view):
    if before.shape != after.shape:
        raise ValueError(f'different image sizes {before.shape} and {after.shape}')
    mask = foreground(before, view) | foreground(after, view)
    count = int(mask.sum())
    if not count:
        raise ValueError('no foreground detected')
    mae = np.abs(before[mask].astype(np.int16) - after[mask]).mean()
    if mae == 0:
        return count, 0., 1.
    # Restrict both the neighbourhood statistics and the mean of the SSIM
    # map to foreground. Do not compare the three travel crops separately:
    # their blank outer margins already exceed the window radius.
    n = window_sum(mask)[mask]

    def mean(values):
        return window_sum(values)[mask] / n

    x, y = [(rgb @ [0.299, 0.587, 0.114]) * mask for rgb in (before, after)]
    a, b = mean(x), mean(y)
    vx, vy = mean(x*x)-a*a, mean(y*y)-b*b
    covariance = mean(x*y)-a*b
    c1, c2 = (255*.01)**2, (255*.03)**2
    similarity = (2*a*b+c1)/(a*a+b*b+c1) * (2*covariance+c2)/(vx+vy+c2)
    return count, mae, similarity.mean()


def run(before, after):
    names = {p.name for p in (before/'previews').glob('*.png')}
    if not names:
        raise ValueError(f'No previews in {before}')
    rows = []
    for view in ('previews', 'portraits', 'travel', 'lod-studio'):
        if view == 'lod-studio' and not all((root/view).is_dir() for root in (before, after)):
            continue
        for root in (before, after):
            mismatch = names ^ {p.name for p in (root/view).glob('*.png')}
            if mismatch:
                raise ValueError(f'Unmatched renders in {root/view}: {sorted(mismatch)}')
        scores = {}
        for name in sorted(names):
            try:
                count, mae, ssim = compare(read_rgb(before/view/name), read_rgb(after/view/name), view)
            except ValueError as exc:
                raise ValueError(f'{view}/{name}: {exc}') from exc
            hero = Path(name).stem
            rows.append((hero, view, count, f'{mae:.6f}', f'{ssim:.8f}'))
            scores[hero] = (mae, ssim)
        high = max(scores, key=lambda hero: scores[hero][0])
        low = min(scores, key=lambda hero: scores[hero][1])
        print(f'{view} ({len(scores)})  Highest RGB MAE {scores[high][0]:.4f} ({high})  '
              f'Lowest SSIM {scores[low][1]:.6f} ({low})', flush=True)
    with (after/'visual-comparison.csv').open('w', encoding='utf-8', newline='') as fp:
        csv.writer(fp).writerows([('hero', 'view', 'foreground_pixels', 'rgb_mae', 'ssim'), *rows])


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--before', required=True, type=Path)
    parser.add_argument('--after', required=True, type=Path)
    args = parser.parse_args()
    try:
        run(args.before, args.after)
    except (ValueError, OSError) as exc:
        parser.error(str(exc))
