# Demandes d'essai (session cloud → session du PC)

**E1 à E12, la campagne « avant TestFlight » (T1 à T11) et T12 à T15 traitées le 22 décembre 2026 : voir RESULTATS.md** (à garder, ajouter la suite dessous).

## Campagne « avant TestFlight » (version 1.7, saison 1)

But : Thomas veut envoyer un build sur TestFlight et ne pas le faire pour rien. Tout ce qui peut se voir dans Unity
doit être vu maintenant. Version à tester : dernier commit de `v1.1-poids-pubs-achats`.

**Façon de travailler**
- « Animations réduites » **coupé** (sauf T9). Sauvegarder le profil de l'éditeur avant, le remettre après.
- Pour chaque essai : OK / PAS OK, ce qui a été vu (mesures, texte exact), capture utile dans `captures/`.
- Corriger sur place ce qui est petit et sûr (position, taille, durée, texte, couleur), avec les tests concernés.
  Ce qui change une règle, l'économie, la sauvegarde ou le duel : décrire et laisser à la session cloud.
- Un défaut trouvé = le chercher aussi sur les écrans voisins (même cause, autres endroits).
- Finir par un tableau « bloquant pour TestFlight / gênant / détail » dans RESULTATS.md, puis pousser.

### T1 Nouveau joueur (le plus important)
Profil vide (supprimer le profil de l'éditeur). Lancer.
- La 1re partie démarre seule, tutoriel affiché, premiers poids 2, 2, 4, pas de bannière.
- Fin de partie : âge demandé, premier coffre (au moins rare), aucune fenêtre qui s'empile sur une autre.
- Accueil ensuite : quête du débutant visible, aucune pastille « ! » qui ne mène à rien.
- Jouer 3 parties : le pseudo est demandé après la 3e. Ouvrir Mon Basile, saison, boutique, roue, cadeau du jour :
  noter tout ce qu'un débutant ne comprendrait pas (texte, bouton sans effet, écran vide).
- Pièces gagnées sur ces 3 parties + coffres + quête : donner le total (attendu : environ 800 le premier jour).

### T2 Ancien joueur qui passe à la saison 1
Profil de la 1.6 (têtes débloquées, « sans pubs » acheté, Basile doré) : le fabriquer avec `set` si besoin.
- Fenêtre de bienvenue de la saison une seule fois, pièces offertes (150 par tête, 6 000 au plus), record et
  classement gardés, « sans pubs » gardé, Basile doré gardé (peau dorée + lunettes).
- Relancer : la fenêtre ne revient pas.

### T3 Une vraie partie, du début à la fin (sensations)
Jouer 5 parties complètes à la main ou au pilote (`drop`), dont une longue (score > 3 000).
- Lisibilité : poids tenu, poids suivant, jauge de stabilité, but de la jauge, « Record dans … ! ».
- Rien ne cache le jeu : message, bannière, encoche, bouton pause. Tester avec et sans bannière.
- Rafales de vent : annonce visible avant, fleurs et nuages qui suivent.
- Fusions : son, éclat, arrêt sur image à partir de 32 (agréable ou saccadé ?).
- Poids perdu petit / gros : effet gradué.
- Changement de monde (décor) : pas d'à-coup (mesurer la pire image).
- Défaite : phrase de Basile juste, chute, « Revivre » (vidéo), fin de partie : chiffres, coffre, doubler, partager,
  rejouer en un toucher. Enchaîner « Rejouer » 5 fois de suite : pas de fuite ni de ralentissement.
- Pause : reprendre, quitter, « Reprendre la partie » depuis l'accueil après avoir quitté.
- Donner un avis franc : qu'est-ce qui rend la partie moins agréable (trop long, trop vide, trop chargé) ?

### T4 Chaque écran, chaque bouton
`tree` sur chaque écran : toucher **tous** les boutons une fois. Accueil, Mon Basile (7 onglets + emotes + planche),
boutique (tout en bas aussi), saison, classement (4 onglets), ligue, missions, défi du jour, cadeau du jour, roue,
coffre, machine à surprises, événement de la semaine, quête, réglages (chaque ligne), profil d'un joueur, amis.
- Aucun bouton sans effet, aucune fenêtre qui s'ouvre sous une autre, bouton retour partout (et touche Échap).
- Aucun texte coupé, qui déborde, qui passe sous un autre, ou en anglais ; aucune clé de texte brute (« av_… »).
- Listes : défiler jusqu'en bas, rien de masqué par la barre du bas ou la bannière.

### T5 Tailles d'écran
Refaire accueil, partie, fin de partie, Mon Basile, saison, boutique, fenêtre d'achat du passe, fenêtre de question en :
iPhone SE (750 × 1334), iPhone 15 Pro Max (1290 × 2796), Android 20:9 (1080 × 2400), iPad (2048 × 2732).
Planche de captures par format. Chercher : éléments sous l'encoche, coupés en bas, trop petits sur iPad.

### T6 Argent et récompenses (sans rien acheter pour de vrai)
- Passe Premium : fenêtre d'achat avec prix vide (produit pas encore créé chez Apple : le bouton doit rester propre,
  pas « Débloquer » tout seul ni erreur) ; simuler l'achat (`set` sur le profil) : lots Premium des paliers atteints
  ouverts, bandeau « Premium actif », cadenas enlevés ; « Restaurer les achats » dans les réglages.
- Boutique : chaque produit a un prix ou un état propre quand la boutique ne répond pas.
- Vidéos récompensées (revivre, doubler, tour de roue, coffre vidéo) quand aucune pub n'est prête : message clair,
  rien de bloqué, rien de donné sans vidéo.
- Coffres : ouvrir 30 coffres (`invoke`), relever la répartition et vérifier qu'elle colle aux chances affichées
  (56 / 28 / 10 / 6) et qu'un rare donne un objet environ une fois sur deux. Machine à surprises : 10 tirages,
  jamais moins de 1 000 pièces, jamais de doublon, chances affichées = `SurpriseBox.Odds`.
- Pièces : aucun moyen d'en gagner en boucle (rouvrir un écran, quitter/revenir, changer la date du PC d'un jour).

### T7 Duel
Duel classé contre un fantôme, du début à la fin : recherche, 3-2-1, écran partagé, sablier de pose (poids tenu 6 s →
il tombe, décompte 3-2-1), fin, points de ligue, retour à l'accueil. Abandon en cours. Victoire « sans jouer »
(moins de 5 poids posés) : pas de points. Entrée du duel entre amis : code, lien, annulation.

### T8 Performances
`fps` 20 s sur : accueil, partie chargée (20 poids), Mon Basile (défilement), saison (défilement), boutique.
Donner images/s moyennes, pire image, et le nombre d'à-coups > 50 ms du journal. Mémoire après 10 parties
(Profiler : total utilisé) : ne doit pas monter sans fin. Temps entre le lancement et l'accueil jouable.

### T9 Animations réduites
Activer le réglage : rien ne doit rester à moitié animé, bloqué, invisible ou décalé (fleurs droites, papillons
absents, fenêtres sans rebond mais visibles, montgolfière, chute). Le couper : tout repart sans relancer.

### T10 Sauvegarde et cas tordus
Quitter le mode Play en pleine partie puis relancer (partie reprise ?). Quitter pendant l'ouverture d'un coffre,
pendant un tour de roue, pendant « Tout récupérer » : rien de perdu, rien de donné deux fois. Sans réseau (couper le
Wi-Fi du PC) : lancement, partie, classement, duel, boutique : messages clairs, aucun écran bloqué.

### T11 Avant le build iOS
- Menu Bascule → Configurer le projet : version **2.0** (décision de Thomas le 22 décembre, au lieu de 1.7), build **10** (vérifier dans Player Settings).
- Console propre au lancement (0 erreur, lister les avertissements nouveaux).
- Build iOS d'essai si le temps le permet : il doit réussir, avec les deux lignes attendues dans la Console
  (« le jeu continue quand le Centre de contrôle est ouvert », « SDK dynamiques ajoutés… »). **Ne pas pousser
  `bacule-ios`** : Thomas le fera.

### T12 Fin de partie refaite (GameOverScreen)
Maquette : `docs/apercu/fin_de_partie_3_cas.png` (`Tools/screens_preview_fin.py`). La carte prend la hauteur de son
contenu (`Arrange`) et se centre entre le titre et les boutons. À voir dans Unity, sur les 4 formats de T5 :
- Partie ordinaire : trois cases (record, combo, poids max avec le dessin du poids), ligne niveau, ligne coffre,
  ligne « prochain lot » de la saison. Aucun trou, rien qui se chevauche, la carte ne touche ni le titre ni les boutons.
- Partie sans aucune pièce gagnée : pas de pastille « +0 ».
- Nouveau record : « NOUVEAU RECORD ! » qui bat, pastille du classement à la place de « SCORE », record doré dans sa case.
- Coffre gagné : la ligne devient le bouton doré ; après ouverture, la ligne revient (« Coffre ouvert : +… »).
- Objet gagné : il remplace les trois cases et la ligne de saison ; le record reste écrit sous le score.
- « Revivre » absent (déjà utilisé, pas de pub) : la rangée des pièces descend à sa place, la carte se recentre.
- Toucher la ligne « prochain lot » : ouvre la saison (après le coffre s'il attend) ; retour → accueil.
- La barre d'XP qui passe un niveau : la pastille « Niv. X +… » jaillit bien de la barre (pas ailleurs).
- Les lignes apparaissent l'une après l'autre ; avec « Animations réduites », tout est là d'un coup.

### T13 Fin de partie : retouches après T12 (à voir sur iPhone SE et Android 20:9)
- **Case « Poids max »** : le vrai poids de la partie (dessin à 112, son chiffre sur sa plaque comme le « poids suivant »
  en jeu), qui se balance doucement, avec « POIDS / MAX » sur deux lignes à côté. Vérifier avec un poids à 1, 2, 3 et
  4 chiffres (8, 64, 128, 1024) : chiffre centré sur la plaque, lisible, pas coupé. Le haut du poids peut dépasser un peu
  de la case (voulu) mais ne doit pas toucher « NOUVEAU RECORD ! ».
- **Cases « Record » et « Combo »** : intitulé et valeur centrés l'un sous l'autre, à droite du dessin. Record à 6
  chiffres (« 123 456 ») : il rétrécit sans sortir de la case.
- **Hauteur** : les cases font 136 au lieu de 116. Cas le plus haut (record + coffre gagné + ligne de saison + Revivre +
  pièces) sur iPhone SE : la carte ne touche ni le titre ni la rangée des pièces.
- **Voile de nuit en bas** : derrière les boutons, le décor s'assombrit vers le bas (Basile couché et la planche ne
  brouillent plus les boutons). Vérifier qu'il n'y a pas de bord net, qu'il couvre bien jusqu'en bas (encoche comprise)
  et qu'il ne cache pas la bannière de pub.
- **« +0 » fugitif** (remarque de T12) : partie sans pièce où un niveau est passé : la pastille reste invisible jusqu'aux
  premières pièces, puis apparaît avec le total.

### T14 Cadeau du jour : semaines à thème (GiftScreen, DailyGift)
Règles : `Core/Economy.cs` (`DailyGift`), réglages `dailyGiftWeeks` / `dailyGiftThemes`, maquette
`docs/apercu/cadeau_du_jour_3_semaines.png` (`Tools/screens_preview_cadeau.py`).
- **Les six semaines** : régler `gift.cycles` de 1 à 6 (avec `gift.streak` = 7 × (cycles − 1) + k et `gift.lastDay` =
  hier) et capturer l'écran pour chaque thème : style, coffres, saison, en or, planche, surprise. Pastille du thème
  lisible (« Semaine style · Jour 2/7 »), couleur différente par thème, aucune légende coupée.
- **Chaque sorte de tuile** vue en petit ET en gros (jour 7) : pièces (tas de pièces au jour 7), coffre, surprise,
  objet pour Basile (vrai dessin + halo de sa rareté), XP de saison (étoile bleue, « +80 XP »), protège-série,
  planche. Jour passé = coche ; aujourd'hui = orange qui bat ; demain = étiquette bleue.
- **Récupérer** chaque sorte : objet → fenêtre « Cadeau : <nom> ! » avec « Le porter » (le Basile change bien) ;
  XP → bandeau « XP de saison ! » et la barre de saison de l'accueil avance ; protège-série → bandeau avec la
  réserve ; coffre → il s'ouvre comme avant. L'objet reçu est bien celui montré sur la tuile, et il est dans Mon Basile.
- **Ligne « Ensuite : Semaine … »** sous « Récupérer » les jours sans bouton « x2 » ; elle disparaît quand « x2 en
  vidéo » est là. Elle annonce bien la semaine qui arrive après le jour 7.
- **Jour manqué** : sans protège-série, sauter un jour → retour au jour 1 **sur la semaine suivante** (pas la même).
- **Cas limites** : saison finie (seasonXp = 3600) → la tuile XP montre des pièces ; réserve de protège-séries
  pleine (2) → pièces ; 4 formats d'écran (la fenêtre fait 1430 de haut, comme avant).

### T15 Fluidité, puis build iOS pour TestFlight (demande de Thomas : « mets la nouvelle version sur TestFlight après que tout soit bien fluide »)
À faire seulement quand T13 et T14 sont OK.
1. **Fluidité** (Profiler ou compteur d'images, « Animations réduites » coupé), écran par écran : accueil, partie
   (du premier poids au 128), fin de partie, Mon Basile (changer 10 fois de chapeau, de haut, de couleur), boutique,
   saison (défiler toute la liste, « Tout récupérer »), cadeau du jour, roue, coffre, classement, duel contre un
   fantôme. Noter le temps d'image moyen et le pire, et toute saccade visible (ouverture d'écran, premier affichage
   d'une image, défilement). Corriger ce qui est petit et sûr ; décrire le reste.
2. **Tout relancer** : `dotnet test Tests/Bascule.Core.Tests`, `dotnet test Tests/Bascule.Duel.Tests`,
   `dotnet build Tools/CompileCheck` (et la variante `UNITY_IOS` avec les paquets), les aperçus (0 serré).
3. **Build iOS** : Unity 6000.0.85f2, menu Bascule → Configurer le projet (version **2.0** (décision de Thomas le 22 décembre, au lieu de 1.7), build **10**), build
   iOS dans `Documents\bacule-ios`. Console sans erreur.
4. **Si Thomas le confirme dans la conversation** : recopier vers `Documents\bacule-ios-git` (robocopy habituel),
   commit « Export iOS 2.0 », `git push origin main`. Écrire dans RESULTATS.md le numéro de commit poussé. La session
   cloud lance ensuite `Tools/verif_publication.py` ; Thomas lance Codemagic si tout est OK.

### T16 Retours de Thomas sur iPhone (build 2.0) : remise à zéro, accueil, prix
Code : `SeasonPath.Start` / `NeedsStart` (Core/Avatar.cs), `HomeScreen` (UI/Screens.cs : `BuildTop`, `BuildLogo`,
`Tile`, `BuildNav`, `NavShift`), prix dans `Core/Avatar.cs` (docs/ECONOMIE.md, 3 bis-3).
- **Remise à zéro** : partir d'un profil déjà en saison (`avatarSeason` = 1, `seasonReset` = 0) avec `coins` = 32023,
  `level` = 49, `xp` = 1394, des objets de Mon Basile et des planches achetées. Au lancement : pièces 0, niveau 1,
  barre « Niv. 1 0 / … », Basile de départ, planches achetées parties, record inchangé. La fenêtre « Nouvelle saison ! »
  s'affiche une fois, texte entier lisible sur les 4 formats (« Tout le monde repart de zéro… »). Relancer : rien ne
  bouge, pas de deuxième fenêtre. Profil neuf : pas de fenêtre. Profil avec « Basile doré » : peau dorée gardée.
- **Accueil** : plus d'engrenage (toucher le profil ouvre les réglages) ; pastille « Record » un peu plus bas sous le
  logo, sans toucher les lettres qui se balancent ; les quatre tuiles (Défi, Missions, Roue, Semaine, et Quête) ne
  bougent plus, seul leur dessin s'anime (la roue tourne, les autres sursautent à leur tour).
- **Barre du bas** : sur un format à barre d'accueil (iPhone 14 Pro simulé), icônes et légendes sont centrées en
  hauteur dans la barre visible, légendes au-dessus de la barre d'accueil ; l'onglet Accueil descend d'autant et ne
  mord plus sur « JOUER ». Sur un format sans marge en bas (16:9), rien ne change. Capturer les 4 formats.
- **Prix** : Mon Basile, onglets Cheveux, Hauts, Accessoires : prix lisibles jusqu'à « 6 000 » sur les cartes, couleurs
  à 600 / 1 500 / 2 000, raretés inchangées (un objet épique reste violet). Acheter un objet et une couleur.
- **Passe de saison** : après la remise à zéro, jouer une partie à gros score (régler le score ou jouer une partie
  « XP x2 ») : la saison avance d'un ou deux paliers au plus, jamais dix. L'écran Saison affiche « x / 150 XP » au
  premier palier, « x / 195 XP » au deuxième, et la barre de l'accueil et celle de fin de partie suivent. Avec
  `seasonXp` = 24075 : « Tous les paliers atteints ».

### T17 Vestiaire 2.0 (Mon Basile : beaucoup plus de pièces)
Code : `Core/Outfits.cs` (`Bottoms`), `Core/WardrobeArt.cs`, `Core/PassHatArt.cs` (`DrawWardrobeHat`, `DrawWardrobeMark`), `Core/Avatar.cs`. ArtVersion 44 : au premier lancement le jeu recharge les images une fois.
1. Mon Basile, onglet Tenue > Haut : faire défiler jusqu'en bas (71 hauts). Capture du bas de la liste. Porter « Chemise à fleurs », « Sweat léopard », « T-shirt arc-en-ciel », « Pull losanges » : capture de chacun sur le podium. Mesurer le délai d'apparition (le léopard et le camouflage sont les plus lourds à dessiner).
2. Bas : porter « Jean troué », « Survêtement », « Pantalon flammes », « Short hawaïen », « Kilt », « Pantalon damier ». Capture de chacun, puis lancer une partie avec le jean troué et le pantalon flammes : la jambe plie-t-elle proprement (motif, trou, flammes au tibia) ? Capture en partie.
3. Chaussures : « Chaussons lapin », « Baskets ailées », « Bottes fourrées », « Santiags » : capture sur le podium et en partie (rien ne doit traverser la planche ni cacher le bas du pantalon de façon bizarre).
4. Accessoires : « Canard », « Bois de renne », « Oreilles de chien », « Cerises », « Pompons » (changer leur couleur) sur trois coiffures (courte, longue, sans cheveux). Détails : « Arc-en-ciel », « Bisou », « Rayures de tigre », « Supporter ».
5. Visage > Peau : 21 cartes. Les 7 nouvelles teintes naturelles sont-elles disponibles tout de suite ? Les 5 peaux de fantaisie affichent-elles leur condition (niveau 9, niveau 16, 6 000 points, 8 duels, 12 000 points) et non un prix ?
6. Les quatre formats : aucune carte dont le nom déborde (noms les plus longs : « Débardeur arc-en-ciel », « Pantalon à carreaux », « Baskets à scratch », « Oreilles de chien »).
7. Boutique du jour et machine à surprises : ouvrir, vérifier qu'une nouvelle pièce peut y apparaître sans erreur dans la Console.

### T18 Annonce de la saison (SeasonIntroScreen, remplace la petite fenêtre « Nouvelle saison ! »)
Maquette : `docs/apercu/saison_annonce.png`. ArtVersion 45 (les images se rechargent une fois).
1. Profil d'un ancien joueur (`avatarSeason` 0, des parties jouées) : au lancement, l'annonce plein écran s'ouvre une seule fois. Filmer les 3 premières secondes : ruban, « SAISON 1 » qui claque, les trois Basile qui arrivent l'un après l'autre (milieu, gauche, droite) avec confettis et sons, puis les trois lignes et le bouton. Captures à 0,3 s, 1 s et 3 s.
2. Les trois Basile sont nets dès leur apparition (pas de corps blanc ni de rond de chargement) ; ils se balancent ; les rayons tournent ; rien ne saccade. Noter les images par seconde si mesurable.
3. Les 4 formats (16:9, 20:9, iPhone 6,7 pouces, iPad) : la couronne ne touche pas « Mon Basile arrive ! », les lignes ne passent pas sous le bouton, rien ne sort de l'écran. Sur les formats hauts, dire si le vide entre les lignes et le bouton gêne.
4. « Créer mon Basile » ouvre Mon Basile ; « Plus tard » ferme. Relance : l'annonce ne revient pas. Profil neuf : pas d'annonce.
5. Profil avec `coinsBought` > 0 : la troisième ligne dit « Tes … pièces achetées restent. » sans déborder.
6. « Animations réduites » : pas de confettis, l'écran reste lisible.

### T19 Niveaux du joueur ralentis (Levels, réglages `economy` du tuning)
XP d'une partie = 10 + 3 × racine du score ; niveau n au suivant = 150 + 100 × n ; pièces au niveau n = 80 + 8 × n.
1. Profil neuf (niveau 1, 0 XP). Une partie à environ 9 000 points : la fin de partie annonce environ « +294 XP », le joueur passe au niveau 2 seulement, barre « 44 / 350 ». Capture.
2. Même partie pendant un « XP x2 » : deux niveaux au plus (niveau 3, « 13 / 450 » environ). Capture.
3. Trois petites parties (1 000 à 1 500 points) depuis un profil neuf : le niveau 2 arrive à la troisième au plus tard.
4. Le passage de niveau crédite bien 96 pièces au niveau 2 (80 + 8 × 2) et l'animation de niveau ne joue qu'une fois par niveau gagné.
5. La barre de niveau de l'accueil et celle de la fin de partie affichent le même « x / y ».
