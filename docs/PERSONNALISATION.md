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
4. **Saison** : un niveau de saison qui monte avec les quêtes, un parcours de récompenses **toutes gratuites**,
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
  - `SeasonPath` : 30 paliers gratuits, 120 XP chacun (l'XP des parties).
  - `DailyShop` : 4 pièces par jour, tirées parmi celles que le joueur n'a pas.
- **Début de saison** (`SeasonPath.Start`, au lancement, une seule fois) :
  - les têtes ne se gagnent plus ;
  - on garde le classement, « sans publicité », Basile doré (peau dorée et lunettes) et les Légendes ;
  - les anciens joueurs reçoivent 150 pièces par tête qu'ils avaient (6 000 au plus), annoncées par une fenêtre d'accueil.
- **Emotes** : seule Victoire est gratuite ; les autres se gagnent ou s'achètent avec des pièces. Jamais en euros.
- **Coffres légendaires et machine à surprises** : une pièce d'avatar à la place d'une tête, sans doublon. Les chances restent affichées.
- **Duel** : le message d'accueil envoie le code d'avatar à la fin. Les anciennes versions l'ignorent et voient Basile ou Basile doré (`AvatarCatalog.LegacyHead`).
- **Dessin** : l'avatar devient une tête « synthétique » (`AvatarCatalog.ToHead`). La tête ne dépend que de la peau, de la coiffure et de l'accessoire, donc elle est partagée par toutes les tenues. Le corps a sa clé (`_a` + code) et se dessine au besoin. Les icônes « objet seul » sont dans l'ArtPack (`Core/ItemArt.cs`).
- **Écrans** : `UI/AvatarScreen.cs` (Mon Basile, 8 onglets) et `UI/SeasonScreen.cs` (parcours). La boutique a une section « Boutique du jour ».
- **Tests** : `Tests/Bascule.Core.Tests/AvatarTests.cs`.

**Pas encore fait** :
- le corps d'un seul tenant (pantalon, poses) dans le jeu ;
- l'emote affichée en duel ;
- l'avatar des autres joueurs au classement (ils gardent leur tête) ;
- les codes promo, qui donnent encore des têtes.
