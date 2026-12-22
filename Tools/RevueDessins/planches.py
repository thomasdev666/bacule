"""Planches de contrôle de Mon Basile : assemble les images de Tools/RevueDessins en planches étiquetées, par thème.

python3 Tools/RevueDessins/planches.py <dossier des images> <dossier des planches> [thème]
Chaque case porte le nom de son image ; index.json donne la liste complète de chaque planche, dans l'ordre de lecture.
"""
import glob
import json
import os
import sys

from PIL import Image, ImageDraw, ImageFont

SRC, OUT = sys.argv[1], sys.argv[2]
ONLY = sys.argv[3] if len(sys.argv) > 3 else None
FONT = ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf', 14)
FOND = (46, 58, 110)


def planches(nom, prefixes, cols, rangs, case=256, cadre=None):
    """cadre = (gauche, haut, droite, bas) en fractions de l'image : ne garde qu'une partie (les jambes, le buste)."""
    fichiers = sorted(f for p in prefixes for f in glob.glob(os.path.join(SRC, p + '*.png')))
    par, sortie = cols * rangs, []
    for s in range(0, len(fichiers), par):
        lot = fichiers[s:s + par]
        r = (len(lot) + cols - 1) // cols
        o = Image.new('RGB', (cols * case, r * (case + 22)), FOND)
        d = ImageDraw.Draw(o)
        for i, f in enumerate(lot):
            im = Image.open(f).convert('RGBA')
            if cadre:
                im = im.crop((int(im.width * cadre[0]), int(im.height * cadre[1]), int(im.width * cadre[2]), int(im.height * cadre[3])))
            if im.width > case or im.height > case:
                im.thumbnail((case, case), Image.LANCZOS)
            x, y = (i % cols) * case, (i // cols) * (case + 22)
            o.paste(im, (x + (case - im.width) // 2, y + (case - im.height) // 2), im)
            d.text((x + 4, y + case + 3), os.path.basename(f)[:-4][:int(case / 8.2)], fill='white', font=FONT)
        fn = f'{nom}_{s // par + 1:02d}.png'
        o.save(os.path.join(OUT, fn))
        sortie.append((fn, [os.path.basename(f) for f in lot]))
    return sortie


THEMES = {
    # Chaque chapeau sur trois têtes (a : cheveux courts, b : cheveux longs, c : crâne rasé), puis son icône.
    'chapeaux': lambda: planches('chapeaux_portes', ['W'], 6, 3) + planches('chapeaux_coiffures', ['H', 'K'], 6, 3) + planches('icones_chapeaux', ['I05'], 7, 5, 192),
    'lunettes_details': lambda: planches('lunettes_portees', ['7lunettes_'], 5, 3) + planches('details_portes', ['8detail_'], 4, 3)
    + planches('icones_lunettes_details', ['I14', 'I15'], 7, 4, 192),
    # Pièces du passe de saison : coiffes sur toutes les coiffures, barbes et visages ; lunettes et détails sur tous les yeux.
    'passe': lambda: [x for v in ('Laurel', 'Knight', 'DragonHood', 'IceCrown', 'Ninja', 'Jester')
                      for x in planches('passe_coiffe_' + v, [f'PC_{v}_'], 6, 4) + planches('passe_visages_' + v, [f'PB_{v}_', f'PV_{v}_', f'PX_{v}_'], 7, 2)]
    + [x for v in ('NeonShades', 'HeroMask', 'Pixel', 'Lightning', 'StarFreckles')
       for x in planches('passe_yeux_' + v, [f'PL_{v}_'], 8, 4, 192) + planches('passe_coiffures_' + v, [f'PM_{v}_'], 8, 3, 192)],
    # Têtes qui mélangent chapeau, coiffure, lunettes, barbe et détail : est-ce que tout va ensemble ?
    'combinaisons': lambda: planches('combinaisons', ['X'], 6, 3),
    'cheveux_barbes': lambda: planches('coiffures', ['0coiffure_'], 6, 2) + planches('coiffures_seules', ['T_'], 6, 2)
    + planches('barbes', ['6barb'], 5, 2) + planches('icones_cheveux_barbes', ['I01', 'I13'], 7, 5, 192),
    'visage': lambda: planches('visage_formes_nez', ['1forme_', '2nez_'], 6, 2) + planches('visage_yeux_sourcils', ['3yeux_', '4sourcils_'], 4, 4)
    + planches('visage_bouches_expressions', ['5bouche_', 'xexpr_'], 5, 4) + planches('icones_visage', ['I00', 'I08', 'I09', 'I10', 'I11', 'I12'], 7, 5, 192),
    'tenues': lambda: planches('tenues_hauts', ['V_top_'], 5, 2, 300, (0.12, 0.05, 0.88, 0.8))
    + planches('tenues_bas_chaussures', ['V_bas_', 'V_chaussure_'], 5, 2, 300, (0.2, 0.5, 0.8, 1.0))
    + planches('tenues_emotes', ['V_emote_'], 4, 2, 384) + planches('tenues_zoom_jambes', ['Z_short_'], 4, 1, 420, (0.27, 0.6, 0.73, 1.0))
    + planches('tenues_poses_de_jeu', ['G_pose_'], 6, 2, 300, (0.2, 0.5, 0.8, 1.0)) + planches('icones_tenues', ['I02', 'I03', 'I04'], 7, 4, 192),
    # Vêtements des passes de saison : debout, puis dans les poses de jeu.
    'nouveautes': lambda: planches('nouveautes_bas', ['N_bas_'], 4, 6, 380, (0.18, 0.56, 0.82, 1.0)) + planches('nouveautes_chaussures', ['N_chaussure_'], 4, 6, 380, (0.18, 0.56, 0.82, 1.0))
    + planches('nouveautes_melanges', ['N_mele_'], 4, 6, 380, (0.1, 0.3, 0.9, 1.0)) + planches('nouveautes_hauts', ['N_haut_'], 6, 3, 330, (0.1, 0.05, 0.9, 0.85))
    + planches('nouveautes_icones', ['I02_top-3[5-9]', 'I02_top-4[0-9]', 'I03', 'I04'], 7, 4, 200),
}

os.makedirs(OUT, exist_ok=True)
index = {k: v() for k, v in THEMES.items() if ONLY in (None, k)}
json.dump(index, open(os.path.join(OUT, 'index.json'), 'w'), indent=1)
for k, v in index.items():
    print(k, len(v), 'planche(s)')
