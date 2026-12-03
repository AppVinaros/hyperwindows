"""Monta los GIF de docs/ con las imágenes que saca Animaciones.exe. Necesita Pillow.

python pruebas/animaciones/gif.py carpeta_de_imágenes docs
"""
import sys
from pathlib import Path
from PIL import Image

for d in sorted(p for p in Path(sys.argv[1]).iterdir() if p.is_dir()):
    fotos, ms = [], []
    for f in sorted(d.glob("*.png")):
        im = Image.open(f).convert("RGBA")
        fondo = Image.new("RGBA", im.size, (16, 24, 40, 255))  # el de la miniatura: un GIF no tiene esquinas suaves
        im = Image.alpha_composite(fondo, im).convert("RGB")
        t = int(f.stem.split("-")[1])
        if fotos and im.tobytes() == fotos[-1].tobytes(): ms[-1] += t
        else: fotos.append(im); ms.append(t)
    # Una sola paleta para todos los cuadros, sin tramado: no parpadea y ocupa poco.
    muestra = fotos[::max(1, len(fotos) // 8)]
    tira = Image.new("RGB", (fotos[0].width, fotos[0].height * len(muestra)))
    for i, im in enumerate(muestra): tira.paste(im, (0, i * im.height))
    paleta = tira.quantize(128, dither=Image.Dither.NONE)
    q = [im.quantize(palette=paleta, dither=Image.Dither.NONE) for im in fotos]
    salida = Path(sys.argv[2]) / f"{d.name}.gif"
    q[0].save(salida, save_all=True, append_images=q[1:], duration=ms, loop=0, optimize=False)
    print(f"{salida}: {len(q)} cuadros, {sum(ms)} ms, {salida.stat().st_size // 1024} KB")
