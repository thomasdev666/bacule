# Personnalisation de Basile et saison 1

Ce document décrit une proposition. Rien de ce qu'il contient n'est encore dans le jeu.
Maquettes : `docs/maquettes/perso` (planche d'ensemble : `planche.jpg`). Pour les refaire :

```
dotnet run --project Tools/ArtPreview -c Release -- Exports/art
dotnet run --project Tools/maquettes_perso/Rendu -c Release -- Exports/art
python3 Tools/maquettes_perso/scenes.py
python3 Tools/maquettes_perso/build.py
node Tools/maquettes_perso/shot.js
```

Les personnages des maquettes sont dessinés par le vrai code du jeu (têtes et tenues composées librement).

## L'idée

Aujourd'hui, on débloque des **têtes toutes faites**. Demain, on construit **son propre Basile** pièce par pièce :
peau, coiffure et sa couleur, accessoire, haut (couleur et motif), bas, chaussures, planche.
Chaque pièce se débloque une fois et se combine librement avec toutes les autres.

Pourquoi c'est mieux :
- chaque joueur a un Basile **unique**, qu'il a envie de montrer (duels, classement, vidéos) ;
- une petite pièce à débloquer est un objectif **court** : il y a toujours quelque chose à gagner dans la semaine ;
- les pièces se cumulent : 180 objets donnent des millions de combinaisons, sans dessiner des millions de têtes.

## La saison 1 : tout recommence

| On garde | On remet à zéro |
|---|---|
| Records, classements, ligues | Toutes les têtes débloquées |
| « Sans pub » pour ceux qui l'ont acheté | Les pièces de tenue liées aux têtes |
| Basile doré pour son acheteur (il devient un ensemble de pièces dorées) | |

Recommandations :
- **Remercier les anciens joueurs** : des pièces offertes selon le nombre de têtes qu'ils avaient (écran « Nouvelle saison »).
  Sans ça, ceux qui avaient tout débloqué ont l'impression de tout perdre.
- **Les planches** ne sont pas liées au personnage : on peut les garder. À décider.
- Annoncer la saison **dans le jeu** au premier lancement (maquette 5), avec un seul bouton : « Créer mon Basile ».

## Les écrans (maquettes)

1. **Mon Basile, coiffure** : Basile en grand sur un podium, les onglets en ronds avec une vraie vignette,
   la couleur au-dessus de la grille. Chaque case dit tout de suite comment l'avoir : équipée, possédée, prix,
   défi en cours (3 / 5), événement (temps restant), ligue.
2. **Mon Basile, haut** : couleur et motif choisis à part ; les vignettes montrent Basile qui porte déjà le haut.
3. **Essai gratuit** : toucher une pièce verrouillée la met tout de suite sur Basile (« ESSAI GRATUIT »).
   On achète seulement si ça plaît ; « Garder ma tenue » annule l'essai.
4. **Saison** : un niveau de saison qui monte avec les quêtes, un parcours de récompenses à deux voies (gratuite pour tous, Premium avec le passe : voir docs/ECONOMIE.md, 3 ter),
   les quêtes du jour et de la semaine, l'événement en cours.
5. **Nouvelle saison** : ce qu'on garde, ce qui est nouveau, le bouton pour créer son Basile.

Les boutons « Hasard » (tenue au hasard parmi ses pièces), « Tenues » (3 tenues enregistrées) et « Montrer »
(image à partager) sont sur l'écran Mon Basile.

## Comment on débloque

| Moyen | Exemples | Rôle |
|---|---|---|
| Kit de départ | toutes les peaux, 3 coiffures, 2 hauts, 1 bas, 1 paire de chaussures, plusieurs couleurs | personne ne commence « moche » |
| Pièces (boutique du jour) | 6 pièces qui changent chaque jour, de 300 à 2 500 pièces | une raison de revenir chaque jour |
| Défis permanents | « Fais un combo ×5 », « Gagne 3 duels » | apprendre le jeu en jouant |
| Parcours de saison | une pièce tous les quelques niveaux, gratuit | le fil rouge de la saison |
| Quêtes du jour et de la semaine | font monter le niveau de saison | habitude de jeu |
| Événements uniques | objets propres à l'événement | les moments forts |
| Ligues et duels | pièces de prestige (Élite, Top 100) | la fierté, pas la puissance |
| Machine à surprises | sans doublon, chances affichées | comme aujourd'hui |

Règles à garder :
- **Jamais rien qui change le score.** Tout est du style.
- **Toutes les couleurs de peau sont gratuites dès le départ**, jamais vendues.
- Les pièces d'un événement peuvent **revenir lors d'un événement suivant** : le public est jeune,
  on évite la peur de rater quelque chose pour toujours.
- Argent réel : seulement « Sans pub » et les pièces ; pas de pièce de tenue vendue directement en euros.
- Rareté visible par la couleur du cadre : commun (gris-bleu), rare (bleu), épique (violet), légendaire (or).

## Ce que ça demande techniquement

- **Basile assemblé en calques dans le jeu** (cheveux, accessoire, haut, bas, chaussures) au lieu d'une image par tête.
  Chaque pièce est dessinée une fois ; les couleurs sont appliquées dans le jeu. Le dessin du corps (`MascotArtist.BuildOutfit`)
  sait déjà composer une tenue ; il faut le faire pour la tête aussi, puis l'ArtPack garde les pièces séparées.
- **Un « code d'avatar »** court (les numéros des pièces et des couleurs) remplace le numéro de tête :
  sauvegarde, duel en direct, fantômes, classement, carte de partage. Une ancienne version du jeu qui reçoit ce code
  affiche une tête par défaut.
- **De nouvelles coiffures plus différentes** : plusieurs coiffures actuelles se ressemblent trop une fois mises
  côte à côte (Mèche, Court, Chignon). La refonte est l'occasion d'en dessiner de vraiment distinctes.
- **Mesurer** avec les statistiques anonymes : écran Mon Basile ouvert, pièce débloquée (par moyen), essai puis achat,
  niveau de saison atteint. On vérifie que ça fait revenir les joueurs.

## L'ordre proposé

1. Maquettes de la personnalisation (ce document).
2. **Refonte de toutes les interfaces** : nouvelle direction visuelle, peut-être un nouveau style de personnage,
   plus lisible pour plus de monde. À faire avant de coder Mon Basile, pour ne pas le construire deux fois.
3. Code : Basile en calques, code d'avatar, écran Mon Basile, conversion de Basile doré.
4. Contenu : les pièces, la boutique du jour, les quêtes, le parcours de la saison 1, l'équilibrage des prix.
5. Lancement de la saison 1 (une version du jeu, avec l'écran « Nouvelle saison »).


## Ce qui est dans le jeu (1.8)

- **Règles** : `Core/Avatar.cs`.
  - `AvatarCatalog` : toutes les pièces, avec leur façon de se débloquer (gratuite, pièces, niveau, score, duels, palier de saison, Basile doré, Légendes). Ne jamais réordonner les listes : le code d'avatar sauvegardé garde des positions.
  - `SeasonPath` : 30 paliers gratuits, de plus en plus longs (150 XP pour le premier, 1 455 pour le dernier, 24 075 en tout) ; une partie donne 10 + racine du score en XP de saison (docs/ECONOMIE.md, 3 bis-3).
  - `DailyShop` : 4 pièces par jour, tirées parmi celles que le joueur n'a pas.
  - `AvatarCatalog.Sorted` : ordre des pièces dans Mon Basile, choisi par le bouton « Tri » (style, acquis, rareté, prix ; gardé dans `Profile.avatarSort`).
- **Début de saison** (`SeasonPath.Start`, au lancement, une seule fois) :
  - les têtes ne se gagnent plus ;
  - on garde le classement, « sans publicité », Basile doré (peau dorée et lunettes) et les Légendes ;
  - tout le monde repart de zéro : pièces, niveau, objets, planches achetées (docs/ECONOMIE.md, 3 bis-3) ; une fenêtre d'accueil l'annonce aux anciens joueurs. Il n'y a plus de pièces d'accueil.
- **Emotes** : seule Victoire est gratuite ; les autres se gagnent ou s'achètent avec des pièces. Jamais en euros.
- **Coffres légendaires et machine à surprises** : une pièce d'avatar à la place d'une tête, sans doublon. Les chances restent affichées.
- **Duel** : le message d'accueil envoie le code d'avatar à la fin. Les anciennes versions l'ignorent et voient Basile ou Basile doré (`AvatarCatalog.LegacyHead`).
- **Dessin** : l'avatar devient une tête « synthétique » (`AvatarCatalog.ToHead`). Le corps a sa clé (`_a` + code) et se dessine au besoin. Les icônes « objet seul » sont dans l'ArtPack (`Core/ItemArt.cs`).
- **Écrans** : `UI/AvatarScreen.cs` (Mon Basile) et `UI/SeasonScreen.cs` (parcours). La boutique a une section « Boutique du jour ».

### Mon Basile détaillé (comme un Bitmoji)

Le joueur règle maintenant le visage pièce par pièce, puis les vêtements.

| Onglet | Rubriques |
|---|---|
| Visage | peau, forme du visage, yeux (forme et couleur), sourcils (forme et couleur), nez, bouche (forme et rouge à lèvres) |
| Cheveux | coiffure et couleur, barbe et moustache |
| Tenue | haut, bas, chaussures (chacun avec sa couleur) |
| Accessoires | chapeau (couleur réglable pour certains), lunettes, détails (rousseur, peintures, cicatrice…) |
| Planche | la planche de jeu |
| Emotes | la pose de Basile hors partie |

- **Toujours gratuit** : toutes les teintes de peau naturelles (14), toutes les formes de visage et tous les nez. On ne vend jamais un trait du visage qui tient à l'apparence d'une personne. Les peaux de fantaisie (or, extraterrestre, bleu ciel, lilas, rose bonbon, robot, diablotin) se gagnent en jouant ; aucune peau ne s'achète, ni en pièces, ni en coffre, ni dans le passe Premium (test `SkinsAreNeverSold`).
- **Un emplacement par famille** : chapeau, lunettes, barbe et détail se portent ensemble (avant : un seul accessoire). Un ancien code d'avatar se relit : son accessoire retrouve son emplacement (`AvatarCatalog.Migrate`).
- **Récompenses** : le parcours de saison et les coffres légendaires donnent des pièces de personnalisation (`SeasonPath`, `AvatarCatalog.RandomChestItem`). Certaines pièces ne se trouvent que dans les coffres (`ItemUnlock.Chest`). Les chances affichées des coffres n'ont pas changé.
- **Calques de la tête** (pour que changer une pièce soit immédiat) : fond → visage (yeux, bouche) → cheveux → sourcils → objets (barbe, lunettes, chapeau). Chaque calque a sa clé (`HeadDef.LayerKey`, `HairKey`, `AccKey`, `FaceLook.Key`, `BrowKey`) : changer de lunettes ne redessine qu'une image.
- **Dessins** : `Core/FaceArt.cs` (yeux, sourcils, nez, bouches), `Core/HatArt.cs` (chapeaux : ils épousent le crâne, les cheveux sont coupés dessous), `Core/BeardArt.cs`, `Core/EyewearArt.cs`, `Core/FigureArt.cs` (Basile debout dans une pose, pour les icônes d'emote).
- **Le short et les chaussettes** : la jambe du short est dessinée sur la cuisse (`ShortsThigh`), elle plie avec la jambe et ne fait qu'une pièce avec le bassin. La chaussette est ajustée à la jambe, avec deux bandes de la couleur du haut (`NatSock`).
- **Aperçu sans Unity** : `dotnet run --project Tools/ArtPreview -c Release -- Exports/art basile`, puis `python3 Tools/screens_preview_basile.py Exports/art docs/apercu`. Le script reprend les positions d'`AvatarScreen.cs` avec les vrais dessins et doit finir par « 0 élément(s) trop serré(s) ». Un nom de pièce doit tenir sur une ligne dans sa carte (228 × 38) : préférer un nom court.
- **Tests** : `Tests/Bascule.Core.Tests/AvatarTests.cs`.

### Vestiaire 2.0 : beaucoup plus de choix

| Famille | Avant | Maintenant | Ce qui arrive |
|---|---|---|---|
| Hauts | 47 | 71 | 7 motifs (damier, cœurs, vagues, losanges, léopard, fleurs, arc-en-ciel) et 8 écussons (smiley, patte, note, soleil, ancre, ballon, trèfle, fusée) |
| Bas | 7 | 20 | jean troué, survêtement, treillis, carreaux, pyjama étoilé, flammes, léopard, damier, short en jean, short hawaïen, short étoilé, kilt, jupe à pois |
| Chaussures | 8 | 16 | skate, scratch, flammes, mocassins, santiags, bottes fourrées, chaussons lapin, baskets ailées |
| Sur la tête | 40 | 46 | bois de renne, oreilles de chien, petite pousse, canard, cerises, pompons (couleur réglable) |
| Détails du visage | 14 | 19 | arc-en-ciel, fleur, bisou, rayures de tigre, supporter |
| Peaux | 9 | 21 | 7 teintes naturelles offertes, 5 peaux de fantaisie à gagner |

- **Un nouveau bas = une coupe d'origine + un décor.** `Bottoms.Cut` donne la forme des jambes (celle d'un des sept bas d'origine), `Bottoms.MotifOf` l'imprimé. Le dessin (`OutfitArt.cs`) garde donc le pantalon d'une seule pièce ; le décor est posé sur le bassin, la cuisse et le tibia (`BottomMotif`). Pour ajouter un bas : une valeur à la fin de `Bottom`, sa coupe, son motif, une ligne dans `AvatarCatalog`.
- **Motifs et écussons** : `ApplyMotif` et `SymbolShape` (`WardrobeArt.cs`). Un haut = une ligne dans `AvatarCatalog.Tops` (ne jamais réordonner) et une ligne de catalogue.
- **Chaussures** : toutes sur le même gabarit (`ShoeBody`, `LayeredShoe`), dans `WardrobeArt.cs`.
- **Serre-têtes et maquillages** : `DrawWardrobeHat` et `DrawWardrobeMark` (`PassHatArt.cs`). Ils se posent sur les cheveux sans les couper : pas de réglage par coiffure.
- **Prix** : entre 300 et 3 000 pièces selon la pièce ; quelques-unes se gagnent (niveau, score, duels). Rien ne change le score.
- **Vérifié à l'image** : chaque pièce portée et chaque icône ont été regardées sur des planches de contrôle. Pas encore vu dans Unity.

**Pas encore fait** :
- des lunettes nouvelles et des chapeaux couvrants nouveaux (les plus longs à dessiner proprement sur toutes les coiffures) ;
- l'emote affichée en duel ;
- l'avatar des autres joueurs au classement (ils gardent leur tête) ;
- les codes promo, qui donnent encore des têtes.
