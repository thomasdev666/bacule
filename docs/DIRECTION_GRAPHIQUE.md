# Nouvelle direction graphique (proposition)

Ce document décrit une proposition. Rien de ce qu'il contient n'est encore dans le jeu.
Maquettes : `docs/maquettes/da` (`planche.jpg` et `planche_2.jpg` : tous les écrans ; `avant_apres.jpg` : accueil et boutique avant / après ;
`5_corps.jpg` et `corps_gros_plan.jpg` : le corps de Basile aujourd'hui et proposé).

```
dotnet run --project Tools/ArtPreview -c Release -- Exports/art
dotnet run --project Tools/maquettes_perso/Rendu -c Release -- Exports/art
python3 Tools/maquettes_da/scenes.py        # demande numpy et scipy
python3 Tools/maquettes_da/build.py
node Tools/maquettes_da/shot.js
python3 Tools/maquettes_da/planche.py
```

## Ce qui faisait « bas de gamme »

- Des aplats : panneaux crème et cases blanches sans lumière ni volume.
- Un gros contour presque noir autour de tout, textes compris.
- Des icônes blanches au trait pour tout, même pour ce qui a de la valeur (pièces, coffre).
- Une seule taille de titre et peu de hiérarchie : tout a le même poids.
- Chaque écran a son fond et sa mise en page : rien ne relie les écrans entre eux.

## Les règles de la nouvelle direction

1. **Une lumière qui vient d'en haut, partout.** Chaque élément a un reflet clair en haut, une tranche plus foncée en bas
   et une ombre douce dessous. Les boutons ont une vraie épaisseur.
2. **Plus de noir.** Les contours sont en bleu nuit (`#14104A`) ou dans une teinte plus foncée de l'élément
   (vert foncé autour du bouton vert, brun autour de l'or).
3. **Un fond qui a de la profondeur** : bleu profond, halo de projecteur derrière le sujet, trame discrète, vignette.
   L'accueil garde le monde du jeu, avec un voile en haut et en bas pour que l'interface se lise.
4. **De vrais dessins pour ce qui a de la valeur** : la pièce d'or, le coffre, les écussons, Basile lui-même.
   Les icônes au trait restent pour les actions (retour, partager, hasard).
5. **La rareté se lit de deux façons** : la couleur de la carte (gris-bleu, bleu, violet, or) et son nom écrit
   quand l'objet est mis en avant. La couleur seule ne suffit pas pour tout le monde.
6. **Une hiérarchie nette** : un seul bouton vert par écran (l'action principale), l'or pour la valeur
   (pièces, légendaire, offre), le bleu nuit pour tout le reste.
7. **Une barre du bas commune** : Boutique, Mon Basile, Accueil, Duel, Classement. L'onglet ouvert monte et s'éclaire.
   On sait toujours où l'on est, et le bouton JOUER est sous le pouce.
8. **Deux polices** : Lilita One pour les titres, les boutons et les nombres ; Fredoka pour les textes secondaires.
   Les deux sont libres (OFL).

## Les briques (toutes réutilisées d'un écran à l'autre)

| Brique | Où | Dans `build.py` |
|---|---|---|
| Bouton en relief (vert, or, bleu, violet, rouge, nuit) | partout | `btn` |
| Panneau bleu et zone en creux | Mon Basile, boutique | `pan`, `well` |
| Compteur de pièces (la pièce déborde, « + » vert) | en-tête | `coins` |
| Carte d'objet par rareté, avec étiquette d'état | Mon Basile, boutique | `carte`, `etiquette` |
| Onglets accrochés au panneau | Mon Basile | `onglets` |
| Barre du bas | tous les écrans | `nav` |
| Ruban (promotion, rareté) | boutique, récompense | `ruban` |
| Podium et fond de scène | Mon Basile, récompense | `podium`, `fond_scene` |

Tout est fait de dégradés, de reflets et d'ombres simples : chaque brique peut devenir une image étirable (9-slice)
dessinée par `Core/UiArt.cs` et rangée dans l'ArtPack, comme les boutons actuels.

## Les écrans

1. **Accueil** : le monde du jeu, Basile au centre, le logo du jeu actuel (les 7 lettres de couleur qui flottent, gardé
   tel quel), les raccourcis en tuiles avec de vrais dessins qui tiennent dans leur tuile (coffre, roue détaillée),
   la saison au-dessus d'un seul gros bouton JOUER, placé nettement au-dessus de la barre du bas.
2. **Mon Basile** (`2_mon_basile`, `2b_mon_basile_haut`) : Basile sur un podium éclairé, les onglets accrochés au
   panneau, les couleurs en billes brillantes, les cartes par rareté avec leur état (équipé, prix, défi, événement).
   Ordre des onglets : Peau, Coiffure, Haut, Bas, Chaussures, Accessoire, Planche (le corps de haut en bas, puis ce
   qu'on ajoute par-dessus).
3. **Boutique** : une offre vedette avec un vrai visuel (Basile doré, les poings sur les hanches), la boutique du jour,
   « Sans publicité » et les pièces gratuites, puis les lots de pièces. Les offres et les prix sont ceux du jeu actuel.
4. **Nouvel objet** : la carte légendaire, les rayons dorés, Basile qui porte déjà l'objet, un bouton « Équiper ».
5. **Le corps de Basile** (`5_corps`) : aujourd'hui et proposé, en partie, sans la planche et dans la boutique.
6. **Partie en cours** (`6_partie`) : le jeu reste en plein écran ; en haut, pause, score et record, la carte « Suivant »,
   une grosse jauge d'équilibre (vert au centre, rouge aux bords) et la progression vers le monde suivant.
7. **Fin de partie** (`7_fin_de_partie`) : le score en grand, le titre gagné, le ruban « Nouveau record », l'XP, les
   pièces et leur ×2, le coffre ; une seule grande action (REJOUER), « Revivre » en second, puis Partager et Accueil.
8. **Duel en direct** (`8_duel`) : la même disposition que l'écran partagé du jeu (1.7), dans la nouvelle direction :
   l'adversaire en haut, la barre « Tu mènes » et le chrono doré au milieu, ta partie en bas.
9. **Classement** (`9_classement`) : Ligue, Monde, Amis ; ta division en vedette, les récompenses de la semaine,
   la liste avec la zone de montée et ta ligne mise en avant.
10. **Saison** (`10_saison`) : ton niveau et ton XP, puis un chemin de paliers avec la récompense de chacun (objets
    montrés seuls). Gratuit : pas de passe payant dans cette proposition.
11. **Réglages** (`11_reglages`) : son et vibrations, affichage, compte (profil, statistiques anonymes, code promo,
    restaurer les achats, supprimer mes données en ligne), avec de vrais interrupteurs.

**Un objet est toujours montré seul** : un haut sans tête ni mains, un pantalon sans chaussures, un accessoire sans
visage (onglets, grilles, boutique du jour). Seules les coiffures gardent la tête, puisqu'elles se portent dessus.

## Le corps de Basile : une seule forme qui plie

Aujourd'hui, le corps est fait de pièces posées les unes sur les autres (buste, haut du bras, avant-bras, main, cuisse,
mollet), chacune avec son contour et son ombre : on voit chaque articulation, et les épaules sont très larges.

La proposition :

- **Une carrure plus naturelle** : épaules moins larges et tombantes, buste plus étroit que les épaules, bras sans
  biceps bombé, pieds moins écartés. Hors partie, les bras sont plus courts (en partie, ils doivent atteindre la
  planche au-dessus de la tête) et, hors partie, Basile fait son **emote**.

### Les emotes
Comme les danses d'un jeu de combat en ligne, mais en poses fixes faciles à lire : le joueur choisit l'emote que son Basile fait sur l'accueil, dans Mon Basile, à la fin des parties et en duel (en face de l'adversaire).
- **Victoire** (les deux poings levés) est l'emote par défaut et **la seule gratuite**.
- Toutes les autres se gagnent (défi, événement, saison) ou s'achètent **avec des pièces seulement**, jamais en euros, comme le reste du style.
- Une emote ne change rien au score.
- Onglet « Emotes » en dernier dans Mon Basile (`2c_mon_basile_emotes.jpg`) : toucher une emote la fait essayer sur le podium (« Aperçu »).
- Les 7 premières : `emotes.jpg` (script `Tools/maquettes_da/poses.py`). Dans le jeu, chacune pourra s'animer (une courte boucle) ; les bras croisés cachent le haut, à proposer en boutique mais pas par défaut.
- **Un seul contour** autour de tout le personnage : plus de trait à l'épaule, au coude, au genou ni au poignet.
  Le bras sort de l'épaule ; son trait ne reprend que sous l'aisselle, là où il passe devant le buste.
- **Une seule lumière** (en haut à gauche), calculée sur le personnage entier : la teinte ne change plus d'une pièce
  à l'autre, quel que soit l'angle du membre.

### Le bas du corps et les chaussures
- **Jambes droites** hors partie (pieds sous les hanches, plus de genoux arqués). Avec un pantalon, la jambe et le
  pantalon ne font qu'une pièce, sans couture à la hanche.
- **Chaussures de trois quarts** (le bout vers l'avant et l'extérieur), plus de profil plaqué sous une jambe vue de face :
  talon sous la cheville, bout arrondi, semelle d'épaisseur régulière avec le même contour que la tige, lacets en
  barrettes sur une bande d'œillets (pas trois bandes obliques), languette qui dépasse devant la jambe.
- **La jambe entre dans la chaussure** : le col est une vraie ouverture. La chaussure existe en deux pièces
  (`MascotArtist.ShoeLayer`) : l'arrière du col et l'intérieur sous la jambe, l'avant par-dessus (`shoe_back`,
  `shoe_front` dans `Exports/art/perso_uni`). Le jeu actuel pose encore la chaussure entière par-dessus la jambe
  (`ShoeLayer = 0`) ; les deux pièces serviront au corps d'un seul tenant.
- **Avec un pantalon, c'est l'inverse** : la chaussure entière est posée d'abord, et la jambe du pantalon tombe
  par-dessus, avec un ourlet droit juste au-dessus de la cheville (`OURLET` dans `corps.py`). Elle couvre le haut de
  la tige des montantes et des bottes (`chaussures_pantalon.jpg`).
- Gros plan : `Tools/maquettes_da/corps.py` ; tous les modèles (basket, montante, botte, ville, ballerine) viennent du
  même dessin (`ShoeBody`, `LayeredShoe`, `SoleShape` dans `Core/MascotArt.cs`).

### La police des titres
Titres, nombres et libellés de boutons en **Lilita One** (`Ui.TitleFont`, licence OFL dans `Resources/Fonts`), plus marquée
que Fredoka ; le logo BASCULE et les textes courants gardent Fredoka. Les aperçus (`sp.title`) suivent la même règle.

Comment c'est fait dans les maquettes : `MascotArtist.Frame` (`Natural`, `NoLine`) et `Toon.Aplat` dessinent les mêmes
pièces en aplats, membres sans trait (`Exports/art/perso_uni`) ; `Tools/maquettes_da/corps.py` (`perso_uni`) les pose,
puis calcule le contour et l'ombre sur l'ensemble. Ces réglages sont éteints par défaut : les dessins du jeu sont
identiques au pixel près.

Si la proposition est retenue, dans le jeu :

1. reporter la carrure dans `MascotRig` (valeurs `NAT` de `corps.py`) et dans `Tools/scene_preview.py` ;
2. deux images par pièce (le trait dessous, l'aplat dessus), triées par groupe (jambe, buste, bras) : le contour
   n'apparaît alors qu'au bord de l'ensemble, sans calcul en partie ;
3. l'ombre commune par un petit shader sur le personnage, ou dessinée une fois par pose pour les écrans fixes ;
4. les poses hors partie dans `MascotView` (boutique, Mon Basile, récompense) ;
5. refaire le pack d'images (`Tools/ArtPack`) et augmenter `ArtCache.ArtVersion`.

## Ce que la recherche a apporté

- La profondeur et une logique de lumière font la différence entre une interface plate et une interface soignée.
- La clarté passe avant la décoration : une action principale par écran, peu d'éléments, bien rangés.
- Dans une boutique : une offre vedette avec un visuel propre (pas une icône agrandie), puis une grille ;
  le compteur de pièces toujours visible ; les chances affichées pour tout tirage au sort.
- Dans un écran de personnalisation : le personnage prend le plus de place possible et les onglets
  sont visiblement reliés à ce qu'ils commandent.

## La suite

1. Valider la direction sur ces écrans (ou la corriger), puis peaufiner chaque élément un par un.
2. Valider le corps proposé (ou le corriger) avant de le porter dans le jeu.
3. Les écrans secondaires : cadeau du jour, coffre, roue, missions, profil, premier lancement ; et placer « Défi du jour »
   et « Reprendre la partie » sur l'accueil.
4. Dans le jeu : redessiner les briques dans `Core/UiArt.cs`, ajouter la police, refaire les écrans un par un,
   avec les aperçus et le contrôle « 0 élément trop serré ».

## Le pantalon d'une seule forme

Un pantalon (jogging, jean, pantalon de ville) n'est plus un short suivi de deux cuisses et de deux mollets : c'est
**une seule forme**, de la taille aux chevilles, avec un seul contour et une seule ombre. Il n'y a donc aucune couture à
la hanche ni au genou, quelle que soit la pose (debout, sous la planche, emotes).

- **Même gabarit pour tous les modèles** : largeur à la hanche, au genou et à la cheville dans `PANTALON`
  (`Tools/maquettes_da/corps.py`). Changer de pantalon ne change que la couleur et les détails, jamais la silhouette :
  tous les hauts et toutes les chaussures vont donc avec tous les pantalons.
- **Des jambes avec de la carrure** : Basile n'est pas maigre. La cheville du pantalon est plus large que la tige
  d'une chaussure montante, qui ne dépasse jamais sur les côtés.
- **Les détails suivent la forme** : bande latérale et bord-côte du jogging, couture orange et revers du jean, pli et
  ceinture du pantalon de ville.
- **Sous le haut**, le pantalon ne dépasse jamais du vêtement ; la hanche s'évase seulement en dessous.
- Le pantalon tombe par-dessus la chaussure, avec un ourlet droit.

Aperçu : `docs/maquettes/da/pantalons.jpg`. Le short garde pour l'instant l'ancien montage (short + jambes nues).

## Le corps d'un seul tenant dans le jeu (saison 1)

Le corps du jeu est maintenant celui des maquettes :
- Chaque pièce (`MascotArtist.BuildGame`) est dessinée sans trait, et reçoit à côté une image « trait » (`_line`) : sa
  silhouette un peu élargie, dans la couleur de son contour (`Raster.OutlineLayer`).
- Les traits d'un groupe passent sous toutes ses pièces (jambes ; buste et haut des bras ; avant-bras ; mains) : on ne voit
  plus ni genou, ni coude, ni épaule, seulement le bord du personnage. Même ordre dans la partie (`MascotView`) et dans les
  écrans (`MascotFigure`).
- Pantalon : la chaussure passe sous la jambe, et le pantalon s'arrête par un ourlet droit juste au-dessus de la cheville.
- Squelette : épaules (0,58 ; 3,12), hanches 0,31, chevilles 0,42 ; bras 1,2 + 1,18 pour tenir la planche jusqu'à
  l'angle de chute. Hors partie (emotes) : bras à 0,69 de leur longueur, jambes presque tendues, pieds à 0,36.
- La densité de dessin (`MascotArtist.U`) et la carrure (`Frame`) sont propres à chaque fil : les icônes de la boutique
  se dessinent à une autre densité pendant qu'un corps se dessine ailleurs, sans le déformer.

## Le pantalon : une articulation à l'intérieur du vêtement

- Le tissu d'une jambe de pantalon est uni, avec un bord un peu plus sombre le long de ses côtés seulement (calculé sur la jambe prolongée, pas sur ses bouts ronds) : au genou, la cuisse et le tibia ont la même teinte, rien ne dessine l'articulation.
- Ce qui court le long de la jambe (bande du jogging, couture du jean) est une image à part, la « garniture » (`MascotArtist.TrimSuffix`, pièces `thigh_trim` et `shin_trim`). Le jeu la pose au-dessus de la cuisse et du tibia à la fois (`MascotView.LegTrim`, `MascotFigure`) : le rond du genou ne la recouvre jamais.
- Au genou, chaque bande dépasse un peu de son os : jambe tendue, les deux bouts se superposent ; jambe pliée, ils se croisent en un seul coin.

## Des écrans vivants (`UI/Juice.cs`)

Les animations communes à tous les écrans sont dans `Runtime/UI/Juice.cs`. Tout ce qui bouge en continu a son propre sous-canvas, et rien ne bouge avec « Animations réduites » (`Juice.Calm`).

- `Juice.Cascade` : les éléments d'une liste arrivent l'un après l'autre (à l'ouverture d'un écran : `UiScreen.Opening`).
- `Juice.Burst` / `BurstAt` : gerbe d'éclats (tenue portée, palier récupéré, pièces gagnées).
- `Juice.Sheen` : reflet qui traverse un gros bouton (JOUER, Rejouer, Récupérer). Un seul par écran.
- `UiScreen.Ambient` : poussières de lumière dans le fond d'un menu.
- `CoinTicker` (posé par `MetaUi.CoinPill`) : le compteur de pièces défile et la pièce sursaute quand le montant change.
- `MetaUi.FillTo` : barre qui se remplit en douceur depuis zéro à l'ouverture.
- `Wiggle` : petit sursaut périodique d'une icône (rotation seule, sans toucher à la mise en page).
