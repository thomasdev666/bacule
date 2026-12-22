"""Assemble des captures du pilote d'essais en une planche (pour les regarder d'un coup).

    python Tools/Autopilot/planche.py <dossier> <sortie.png> [motif] [largeur_vignette]
"""
import glob
import os
import sys

from PIL import Image, ImageDraw

folder, out = sys.argv[1], sys.argv[2]
pattern = sys.argv[3] if len(sys.argv) > 3 else "*.png"
tw = int(sys.argv[4]) if len(sys.argv) > 4 else 270
files = sorted(f for f in glob.glob(os.path.join(folder, pattern)) if os.path.abspath(f) != os.path.abspath(out))
if not files:
    sys.exit("aucune image")
ims = [Image.open(f).convert("RGB") for f in files]
th = int(ims[0].height * tw / ims[0].width)
cols = min(len(ims), 6)
rows = (len(ims) + cols - 1) // cols
sheet = Image.new("RGB", (cols * tw, rows * (th + 22)), (30, 30, 40))
d = ImageDraw.Draw(sheet)
for i, (f, im) in enumerate(zip(files, ims)):
    x, y = (i % cols) * tw, (i // cols) * (th + 22)
    sheet.paste(im.resize((tw, th)), (x, y + 22))
    d.text((x + 4, y + 4), os.path.splitext(os.path.basename(f))[0], fill=(255, 255, 255))
sheet.save(out)
print(out, len(files), "images")
