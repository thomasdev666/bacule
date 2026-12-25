# Économie de Bascule (V18)

**Règle d'or** : les pièces n'achètent que du **style**. Rien ne change le score, la physique, la taille de la planche, les poids qui tombent ou la difficulté. Un joueur qui paie et un joueur qui ne paie pas ont exactement les mêmes chances au classement.

## 1. Ce que dit la recherche

- **Le cosmétique est la dépense idéale.** Il retire des pièces sans fausser la compétition. Il faut aussi des objets **chers et rares**, pour les joueurs les plus investis. Sources : [Unity, guide d'économie (partie 2)](https://unity.com/how-to/building-in-game-economy-guide-part-2), [Unity (partie 3)](https://activation.unity3d.com/how-to/design-balanced-game-economy-guide-part-3), [Pulse Geek](https://pulsegeek.com/articles/virtual-economy-basics-systems-sinks-and-stability/).
- **Équilibrer les gains et les dépenses.** Trop de gains et les pièces ne valent plus rien. Trop peu et les joueurs se sentent bloqués. Un joueur qui ne paie jamais doit pouvoir tout obtenir en jouant. Sources : [Adrian Crook](https://adriancrook.com/?p=8177), [Android Developers](https://android-developers.googleblog.com/2015/10/virtual-currency-sources-and-sinks.html?hl=es_419&m=1).
- **La « machine à surprises » de Crossy Road** (des pièces contre un personnage au hasard) est le modèle le plus cité pour un jeu d'arcade gratuit sans pression. Elle est aussi critiquée pour son côté jeu de hasard. Sources : [Mobile Dev Memo](https://mobiledevmemo.com/crossy-road-a-case-study-in-mobile-ad-monetization), [Pocket Gamer](https://www.pocketgamer.com/crossy-road/crossy-road-uses-a-free-to-play-model-to-make-over-1m-without-going-the-dungeon/).
- **Apple impose d'afficher les chances** de tout tirage au sort payant (règle 3.1.1, depuis 2017). Sources : [PC Gamer](https://www.pcgamer.com/apple-now-requires-app-store-games-to-disclose-loot-box-odds/), [Game Developer](https://gamedeveloper.com/business/guideline-changes-mean-app-store-devs-must-now-reveal-loot-crate-odds).

Choix de Bascule pour la machine :
- **pas de doublon** : on gagne toujours quelque chose de nouveau ;
- **chances affichées** avant chaque ouverture ;
- **tout ce qu'elle donne s'achète aussi directement** : le hasard reste un choix.

## 2. D'où viennent les pièces

| Source | Combien |
|---|---|
| Chaque partie | score ÷ 25 (×2 pendant une partie spéciale « pièces ») |
| Objectif de partie atteint | +25 |
| Missions du jour | 50 à 90 chacune, +150 si les trois sont faites |
| Cadeau du jour | 1.6 : **4 semaines différentes** qui se suivent (`dailyGiftWeeks` du tuning), chaque joueur partant d'une semaine à lui. Jour 7 selon la semaine : planche + 300, **tête Trésor** + 200 ou + 300, ou coffre + 500. Pièces, coffres et surprises gratuites les autres jours. Pièces ×2 en vidéo |
| Coffre (toutes les 3 parties, cadeau du jour, roue, vidéo, événement) | 1.5 : rareté tirée d'abord, chances écrites sous le coffre : **Commun 60 %** (60 à 110 pièces), **Rare 25 %** (150 à 230), **Épique 9 %** (280 à 400), **Légendaire 6 %** (une tête + 100 à 150 pièces : 1.6, une fois sur trois une **tête Trésor**, sinon une tête de la boutique hors luxe ; s'il n'en reste plus : épique). Le tout premier coffre est au moins rare. Moyenne 137 pièces (avant : 130) ; une tête dans 6 % des coffres (avant : 8 %). `Core/Engagement.cs` (`Chest`) |
| Passage de niveau | 50 + 10 × niveau |
| Pièces gratuites en vidéo | 60, 5 fois par jour |
| Paquets payants | 600 (0,99 €), 2 200 (2,99 €), 6 000 (6,99 €) |

Un joueur régulier (une dizaine de parties par jour) gagne environ 800 à 1 200 pièces par jour.

## 3. Où vont les pièces

| Dépense | Prix | Pourquoi |
|---|---|---|
| **Têtes de la boutique** (16) | 600 à 8 000 | La collection, visible sur Basile et dans le classement |
| **Machine à surprises** (V20) | 1 000, ou un ticket du cadeau du jour | Un lot au hasard : tête de la boutique (55 %), planche (15 %) ou pièces (30 % : 400, 1 200, jackpot 3 000). Sans doublon : têtes et planches déjà gagnées ne sortent plus. Dans chaque famille, les objets chers sortent plus rarement (1/prix). Toutes les chances sont affichées avant l'ouverture. La valeur moyenne en pièces reste bien sous le prix. |
| **Planches** (12 à acheter) | 800 à 35 000 | 1.6 : prix revus (Bambou 800, Skate 1 500, Surf 2 500, Marbre 4 000, Sucre d'orge 6 000) et **planches de luxe** (10 000 et plus) : Or massif 10 000, Banquise 12 000, Lave 15 000, Néon 18 000, Émeraude 22 000, Galaxie 26 000, Diamant 35 000. Le luxe ne sort jamais d'un cadeau ni de la machine : il se paie. Seule l'apparence change. Dans la boutique : raccourci « Planches » en haut, section « Luxe » à part, et une carte « Ta planche » en tête de la collection des têtes. |
| **Têtes de luxe** (5) | 10 000 à 30 000 | 1.6 : Baron, Reine, Diamant, Empereur, Basile de platine. Jamais données (coffre, machine, événement). |
| **Têtes Trésor** (10) | ne s'achètent pas | 1.6 : Pharaon, Sirène, Samouraï, Shérif, Ninja, Fantôme, Dragon, Lutin, Abeille, Yéti. Seulement en récompense : cadeau du jour (jour 7 de deux semaines sur quatre), coffre légendaire (une fois sur trois), événement de la semaine (une semaine sur deux). Chaque joueur les reçoit dans son propre ordre. |
| **Protège-série** | 300 (2 au plus en réserve) | Garde la série du cadeau du jour si l'on oublie un jour. Il s'utilise tout seul. |

Total pour tout avoir (1.6) : environ 157 000 pièces de têtes (dont 100 000 de luxe) et 152 800 de planches (dont 138 000 de luxe). Un joueur gratuit régulier y arrive en plusieurs mois. Un joueur qui achète un paquet y arrive plus vite, sans jamais jouer mieux.

## 3 bis. Rareté des têtes (V18)

Chaque tête a une rareté, affichée dans la collection avec un halo et une étiquette de couleur :

| Rareté | Couleur | Exemples |
|---|---|---|
| Commune | gris | Basile, paliers sous 3 000 points, niveaux 3 à 12, boutique sous 2 000 pièces |
| Rare | bleu | paliers de 3 000 à 10 000, niveaux 16 à 25, boutique jusqu'à 3 400, série de 5 jours, 128 envolé, combo ×5 |
| Épique | violet | paliers de 10 000 à 25 000, niveaux 30 à 40, boutique jusqu'à 5 800, sauvetage à 97 %, série de 14 jours |
| Légendaire | or | paliers à partir de 25 000 (jusqu'à 75 000), niveaux 45 à 60, boutique de 6 500 à 8 000, top 100 mondial, têtes premium |

Les têtes étaient trop faciles à obtenir : le joueur médian en avait 21 au bout de 60 jours. Quatre réglages ont été comparés sur le modèle de 1 000 joueurs :

| Réglage | Encore là après 7 jours | Après 30 jours | Minutes par joueur | Têtes après 60 jours (médiane) |
|---|---|---|---|---|
| V17 (avant) | 38,2 % | 9,6 % | 41 | 21 |
| Tout rare | 29,6 % | 9,3 % | 33 | 11 |
| **Début doux, puis rare (retenu)** | 31,8 % | 9,4 % | 34 | 13 |
| Début très doux, puis rare | 33,2 % | 9,2 % | 36 | 15 |

Plus les têtes sont rares, plus le modèle perd de joueurs dans la première semaine. Après 30 jours, l'écart est faible. Le réglage retenu garde quatre têtes faciles au tout début (250, 500, 1 000 et 1 500 points) pour accrocher les nouveaux joueurs. Ensuite, chaque tête demande un vrai effort. Si les premiers retours montrent trop de départs en première semaine, il suffit de baisser les premiers paliers dans `Core/HeadCatalog.cs`.

## 3 bis-2. Rééquilibrage de la saison 1 : des pièces plus rares

Constat : un joueur régulier (10 parties par jour) gagnait environ 1 200 à 1 600 pièces par jour, soit 2 à 3 objets
par jour, et tout le catalogue (environ 65 000 pièces) en un mois et demi. Trop vite : plus rien à désirer.

Principe : **un départ généreux, puis un rythme d'environ un objet tous les un à deux jours.**

| Source | Avant | Maintenant |
|---|---|---|
| Partie | 1 pièce pour 40 points | 1 pièce pour 90 points (`economy.scorePerCoin`) |
| Passage du niveau n | 40 + 8 × n | 40 + 4 × n (les premiers niveaux, fréquents, restent généreux) |
| Mission du jour | 50 à 150 | 30 à 90 ; bonus des trois missions 100 → 60 |
| Objectif de la partie | 25 | 15 |
| Cadeau du jour | 50 à 350 | 40 à 220 |
| Roue | 50 / 100 / 250, gros lot 1 500 | 30 / 60 / 150, gros lot 1 000 |
| Coffre | 130 en moyenne | 80 en moyenne |
| Vidéos « pièces gratuites » | 5 × 60 par jour | 3 × 50 par jour |
| Défi de la semaine | 150 par palier | 100 par palier |
| Passe, voie gratuite (paliers sans objet) | 100 / 150 / 400 | 60 / 100 / 250 |
| Passe, voie Premium (paliers sans objet) | – | 250 / 600 / 1 000 |
| Quête du débutant (1er jour) | 150 puis 300 | **300 puis 400** (plus généreux) |

Estimation pour un joueur régulier sans vidéo : environ 400 pièces par jour (500 à 600 avec les vidéos), contre
800 et plus le tout premier jour (quête, premiers niveaux, premier coffre). Les prix des objets ne changent pas.
Ce sont des estimations faites à la main, à vérifier avec les statistiques réelles (`Tools/stats_report.py`).
Le modèle `Tools/player_sim.py` (mêmes montants) ne montre pas d'écart de rétention au-delà de son bruit.

Les pièces n'achètent toujours que du style : gagner moins de pièces ne rend jamais une partie plus difficile.

## 3 bis-3. Version 2.0 : tout le monde repart de zéro, et les beaux objets coûtent cher

Demande de Thomas après l'essai sur iPhone (23 décembre) : avec 32 000 pièces d'avance, plus rien n'avait de valeur.

**Remise à zéro au début de la saison** (`SeasonPath.Start`, une seule fois par sauvegarde, `seasonReset`) :
pièces, niveau, XP, objets de Mon Basile, **toutes** les planches (achetées ou gagnées), protège-séries, tickets,
parcours de saison, quête du débutant, vidéos comptées pour la planche offerte, compteurs de coffres et cadeau du jour
repartent de zéro (`ResetVersion` 2 : les testeurs déjà remis à zéro le sont une seconde fois). Il n'y a plus de pièces
d'accueil. On garde : le record et le classement (divisés par 4 une seule fois, `ScoreRebalance` et `Tools/rebalance_scores.py`), la ligue, les amis, la série de jours, les achats (sans publicité,
Basile doré, Légendes, passe Premium), ce qui se gagne par un exploit (record, duels gagnés), et les pièces achetées
avec de l'argent pas encore dépensées. La quête du débutant et les vidéos repartent : leurs planches se regagnent
comme pour un nouveau joueur (la quête ne compte que les parties jouées depuis la remise à zéro).

**Prix des objets** (`Core/Avatar.cs`) : les petits objets (jusqu'à 500) ne bougent pas, pour que les premiers jours
restent généreux ; au-dessus, les prix montent nettement.

| Ancien prix | 600 | 700 | 800 | 900 | 1 000 | 1 100 | 1 200 | 1 300 | 1 500 | 2 000 |
|---|---|---|---|---|---|---|---|---|---|---|
| Nouveau prix | 800 | 1 000 | 1 300 | 1 600 | 2 000 | 2 300 | 2 600 | 3 000 | 4 000 | 6 000 |

Rareté : rare à partir de 1 000 (`RarePrice`), épique à partir de 4 000 (`EpicPrice`) ; chaque objet garde sa rareté.

**Couleurs** (elles coûtaient toutes 250) : 600 pour une couleur vive de vêtement ou de lèvres (`ColorPrice`),
1 500 pour une couleur originale (cheveux et sourcils de couleur vive, quatre dernières teintes de vêtement :
`SpecialColorPrice`), 2 000 pour des yeux violets ou rouges (`EyeColorPrice`). Les couleurs naturelles restent gratuites.

À environ 400 pièces par jour pour un joueur régulier : un petit objet en un jour, un objet rare en 3 à 6 jours, un
objet épique en 10 à 15 jours, une couleur originale en 4 jours. Tout le catalogue demande maintenant environ
150 000 pièces, soit près d'un an de jeu régulier. Les coffres, le cadeau du jour (`BigItemMaxPrice` passe à 1 600
pour garder les mêmes objets) et la machine à surprises donnent toujours les mêmes objets ; dans la machine, un objet
cher sort toujours plus rarement (chance en 1/prix). Estimation faite à la main, à vérifier avec les statistiques.

**Dosage du passe de saison** (`SeasonPath`, même retour de Thomas : « en une partie on gagne quasiment tout le
passe »). Avant : 30 paliers de 120 XP, et l'XP de saison était celle du niveau (10 + score / 10) : une partie à
27 000 points donnait 22 paliers, 45 pendant un « XP x2 ». Maintenant :

| | Avant | Maintenant |
|---|---|---|
| Coût d'un palier | 120 XP, toujours | 150 XP pour le premier, 45 de plus à chaque palier, 1 455 pour le dernier |
| Tout le parcours | 3 600 XP | 24 075 XP |
| XP de saison d'une partie | 10 + score / 10 | 10 + racine du score (`SeasonPath.GameXp`) |
| Partie à 500 / 3 000 / 27 000 points | 60 / 310 / 2 710 | 32 / 64 / 174 |
| Mission finie | 40 | 20 (`SeasonPath.MissionXp`) |

Un joueur régulier (10 parties par jour à 3 000 points) finit le parcours en un mois environ ; un très bon joueur
en deux semaines ; un joueur occasionnel arrive vers la moitié. Les premiers paliers restent rapides (deux ou trois
parties), les derniers demandent un à deux jours chacun. L'XP offerte par le cadeau du jour (40 à 240) compte
maintenant pour plusieurs parties.

**Dosage du niveau du joueur** (`Levels`, retour de Thomas et essai T16 : une partie à 9 000 points en « XP x2 »
faisait passer du niveau 1 au niveau 7, alors que 9 000 n'est pas un gros score).

| | Avant | Maintenant |
|---|---|---|
| XP d'une partie | 10 + score / 10 | 10 + 3 × racine du score (`economy.xpRootScore`) |
| Partie à 1 350 / 9 000 / 27 000 points | 145 / 910 / 2 710 | 120 / 294 / 502 |
| XP du niveau n au suivant | 75 + 50 × n | 150 + 100 × n |
| Pièces au passage du niveau n | 40 + 4 × n | 80 + 8 × n |
| 9 000 points au niveau 1 (en « XP x2 ») | 4 niveaux (6) | 1 niveau (2 au plus) |
| Niveau 10 | environ 20 parties moyennes | environ 50 parties moyennes (une semaine), 20 bonnes parties |

Les niveaux sont deux fois plus longs et donnent deux fois plus de pièces : un joueur moyen (1 350 points) gagne à
peu près autant de pièces de niveau qu'avant par partie. Un très bon joueur en gagne moins qu'avant (son XP ne
s'envole plus avec le score) ; ses pièces de partie (1 pour 90 points) ne changent pas. Les trois premières parties
donnent toujours le niveau 2. Estimation faite à la main, à vérifier avec les statistiques.

## 3 ter. Le passe de saison à deux voies

Le parcours de saison (30 paliers, XP des parties) a deux voies, visibles côte à côte (`UI/SeasonScreen.cs`) :

- **Voie gratuite** : un lot par palier pour tout le monde (pièces ou pièce de Mon Basile).
- **Voie Premium** : un lot de plus par palier pour qui a le **passe Premium** de la saison (`bascule.pass.s1`,
  achat unique, non consommable, 2,99 € par défaut ; le prix affiché vient du magasin).

Règles (dans `Core/Avatar.cs`, classe `SeasonPath`, testées dans `AvatarTests`) :

- Le passe n'ouvre **que du style** : pièces de Mon Basile, emotes, pièces de monnaie. Rien qui change le score.
- À l'achat, les lots Premium des paliers **déjà atteints** s'ouvrent aussi : on ne perd rien à l'acheter tard.
- La voie gratuite ne change pas quand on achète le passe, et n'est jamais appauvrie à son profit.
- Peaux, formes du visage et nez ne sont jamais dans la voie Premium (toujours gratuits).
- Pas de compte à rebours, pas de fenêtre qui s'ouvre toute seule : le passe se voit dans l'écran de saison et dans la
  boutique, et un toucher sur un lot Premium verrouillé ouvre une explication avec le prix (jamais un achat direct).
- Une nouvelle saison = un nouveau produit (`bascule.pass.s2`…) et `SeasonPath.Current` + 1.

Aperçu : `python3 Tools/screens_preview_saison.py Exports/art docs/apercu` (mêmes positions que le code, vrais
dessins, contrôle « SERRÉ »). `Tools/player_sim.py` connaît le produit (`PRICES["pass"]`).

## 4. Ce qui est volontairement exclu

- **Revivre avec des pièces** : ce serait acheter du score.
- **Voir plus de poids à l'avance, planche plus longue, ralenti à volonté** : ce serait acheter de la facilité.
- **Rejouer le Défi du jour** pour améliorer son score du jour : une seule partie compte pour tout le monde.

Revivre reste possible avec une vidéo, une fois par partie, pour tout le monde de la même façon.

## 5. Effet attendu (modèle de 1 000 joueurs)

Commande : `python3 Tools/player_sim.py 1000 60 economie`. C'est un modèle de joueurs simulés : il donne une tendance, pas une promesse.

Résultats de la V17 (avant le passage aux têtes plus rares) :

| | V10 | V17 (nouvelle économie) |
|---|---|---|
| Encore là après 7 jours | 36,3 % | 38,2 % |
| Encore là après 30 jours | 8,3 % | 9,6 % |
| Minutes jouées par joueur | 37 | 41 |
| Séances sans aucun progrès | 18 % | 16 % |
| Paquets de pièces achetés (pour 1 000 joueurs) | 4,0 | 5,0 |
| Revenu par joueur (60 jours) | 0,143 € | 0,151 € |

Les nouvelles dépenses donnent toujours un objectif proche : une planche, une surprise ou une tête. Elles ajoutent aussi un objectif lointain qui donne envie de compléter ses pièces : l'**Or massif**.

## 6. Où c'est dans le code

- `Core/Cosmetics.cs` : planches, machine à surprises, protège-série. Testés par `CosmeticsTests`.
- `Core/SceneArt.cs` : `SceneArtist.Plank(…, PlankSkin)` dessine chaque planche.
- `Runtime/UI/MetaScreens.cs` (`ShopScreen`) : cartes Surprise, Planches et Protège-série.
- `Runtime/GameApp.cs` : `OpenSurprise`, `ConfirmSurprise`, `TapPlank`, `BuyShield`. Les chances sont affichées avant l'achat, tête par tête (`SurpriseScreen`, dans `Runtime/UI/MetaScreens.cs`), puis un carrousel montre la tête gagnée.
- `Tools/player_sim.py` : `DESIGNS["v17"]`, `PLANK_PRICES`, `SURPRISE_PRICE`, `SHIELD_PRICE`. Ces valeurs sont à garder synchronisées avec `Core/Cosmetics.cs`.

## Coffres et machine à surprises après les tests de la saison 1

- **Coffres** : Commun 56 %, Rare 28 %, Épique 10 %, Légendaire 6 % (`Chest.TierOdds`, affichées sous le coffre). Un coffre **rare** contient une fois sur deux un petit objet de la boutique (400 pièces au plus) en plus des pièces ; l'épique toujours (500 au plus) ; le légendaire un objet réservé aux coffres. Moyenne en pièces inchangée (environ 85).
- **Machine à surprises** (1 000 pièces) : 65 % un objet, 20 % une planche, 13 % 1 200 pièces, 2 % le jackpot de 3 000. Le lot de 400 pièces est supprimé : on ne reçoit jamais moins que le prix payé.

## Cadeau du jour : six semaines à thème (1.7)

Un cadeau par jour, sept jours de suite, le septième étant le gros cadeau. Chaque série de sept jours est une **semaine
à thème** ; la série suivante prend la semaine d'après, même quand on repart au jour 1 après un jour manqué (on ne revoit
donc jamais deux fois de suite la même semaine). Chaque joueur commence à une semaine différente.

| Semaine | Ce qu'on y gagne | Gros cadeau du jour 7 |
|---|---|---|
| Semaine style | pièces, un objet pour Basile, coffre, surprise gratuite | un objet plus rare (500 à 900 en boutique) + 100 pièces |
| Semaine des coffres | quatre coffres, pièces, un protège-série | un coffre + 300 pièces |
| Semaine de saison | XP de saison (40, 60, 80), pièces, coffre, surprise | 240 XP de saison (deux paliers) |
| Semaine en or | pièces chaque jour ou presque, coffre, surprise | 400 pièces |
| Semaine de la planche | pièces, coffres, XP de saison, surprise | une planche + 150 pièces |
| Semaine surprise | trois surprises gratuites, un objet, coffre, protège-série | une surprise gratuite + 300 pièces |

Règles : l'objet offert est toujours un objet de la boutique que le joueur n'a pas (jamais de doublon), et la tuile montre
le vrai objet. S'il ne reste rien à offrir, des pièces à la place (objet 150, objet rare 400, protège-série 150 quand la
réserve est pleine, une pièce par XP quand la saison est finie). Rien ici ne change le score. Réglages : `dailyGiftWeeks`
et `dailyGiftThemes` de `bascule_tuning.json`.
