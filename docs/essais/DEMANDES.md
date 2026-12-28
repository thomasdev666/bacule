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

### T20 Arrivée de Basile et chute refaites (GameSession.UpdateIntro, MascotView.Tick)
Filmer chacune (pilote : `filmer`), au ralenti si possible, sur iPhone 6,7" et iPhone SE.
1. **Arrivée au lancement** (profil sans partie en cours) : il entre de la gauche d'un bon pas, penché vers l'avant, bras balancés ; les pieds ne patinent pas (un pied posé recule sous le corps) ; un peu de poussière à chaque pas. Il freine (le corps repart en arrière), baisse la tête, s'accroupit, les mains descendent en s'écartant jusqu'aux deux bouts de la planche (aucun bras croisé), la planche tressaute, puis il la soulève : lente au départ, d'un coup ensuite, elle dépasse un peu et tangue, se pose sur le coussin ; poussière, étincelles dorées, visage content. Durée totale environ 3,9 s. Vérifier : chaussures jamais détachées des jambes pendant la marche, mains toujours sur la planche pendant la montée, pas de saut à la fin quand les mains reprennent leur place normale, aucun dessin sur place (le visage d'effort n'est montré que s'il est déjà prêt).
2. **Début de partie** (JOUER) : même marche, planche sur les épaules ; les pieds suivent la distance.
3. **Chute** (laisser tomber la planche à gauche, puis à droite) : il penche du côté qui cède en agitant les bras en l'air (0,4 s), un pied décolle, puis il tombe ASSIS sur place (jambes de chaque côté, semelles vers l'extérieur), rebondit une fois, les mains retombent au sol, la tête ballotte, étoiles au-dessus de la tête. Un seul choc (poussière des deux côtés, une secousse, un son). Vérifier surtout : short et haut des jambes sans trou quand il est assis (pantalon long, short, jupe, robe) ; coudes vers l'extérieur ; chaussures tournées sans se détacher ; il reste entier à l'écran ; la planche vrille moins qu'avant.
4. **Écran de fin de partie** : Basile est maintenant assis (plus haut qu'allongé). Vérifier sur les 4 formats qu'il ne gêne ni la carte ni les boutons ; sinon ajuster le dégradé du bas ou la hauteur du décor et le noter.
5. « Revivre » puis « Rejouer » : il se relève d'un coup, pose normale (pieds droits, jambes sous lui, rotation nulle).
6. « Animations réduites » : arrivée sans poussière ni tangage, pas de chute (il reste debout, bras baissés), comme avant.
Si un mouvement paraît faux, corriger sur place (les durées sont les constantes en tête de chaque bloc) et noter les valeurs retenues.

### T21 Gestes de navigation (UI/SwipeNav.cs, GameApp.SwipeBackTarget / BackOne)
Le pilote sait simuler un doigt (PointerInput.Fake*) : ajouter une action « glisser x1 y1 x2 y2 durée » si elle manque.
1. **Retour par le bord gauche** : sur Mon Basile, Boutique, Classement, Réglages, Missions, Saison : poser le doigt dans les 11 % de gauche, glisser vers la droite. Le contenu suit le doigt, une pastille « retour » sort du bord et devient bleue passé 24 % de la largeur ; lâcher après : retour à l'accueil. Lâcher avant : tout revient en place, rien ne se ferme. Un glissé rapide et court (plus de 13 % en moins de 0,28 s) suffit aussi.
2. **Fenêtres** : même geste sur une fenêtre de question (ConfirmScreen), le cadeau du jour, la fenêtre d'un joueur, la ligue : elle se ferme, la page dessous reste. Roue : ferme si elle ne tourne pas, revient en place si elle tourne.
3. **Jamais** : en partie (le doigt déplace le poids, même depuis le bord gauche), en duel, pendant un coffre, une récompense, la machine à surprises, les questions du premier lancement, l'annonce de saison, la fenêtre du passe Premium. Vérifier qu'aucun geste n'y ferme quoi que ce soit.
4. **Pas de clic fantôme** : commencer le glissé sur un bouton large (une ligne du classement, une carte de la boutique) : au lâcher, le bouton n'est PAS déclenché. Un toucher normal sur la flèche « retour » (en haut à gauche, dans la zone du bord) marche toujours, même si le doigt bouge un peu.
5. **Onglets en balayant** : Mon Basile : balayer vers la gauche passe au sous-onglet suivant (Peau, Visage, Yeux… puis Coiffure, Barbe… jusqu'à Emotes), vers la droite revient. Classement : Monde, Jour, Amis. La liste défile toujours verticalement ; une liste horizontale ou une réglette garde son geste.
6. Après un retour par geste, rouvrir la même page : le contenu est bien à sa place (pas décalé à droite).
7. Android : le geste système de retour (bord) et le nôtre ne ferment pas deux écrans d'un coup.

### T22 Classement : le vrai Basile de chaque joueur
1. Classement Monde, Jour, Amis, Ligue et podium : MA ligne (et la barre « Ta place ») montre mon Basile actuel ; changer de coiffure ou de chapeau puis rouvrir : la ligne a changé.
2. Hors ligne (pilote) : la ligne « meilleur score » montre aussi mon Basile.
3. Un autre joueur en 2.0 (deuxième compte ou données simulées avec un code d'avatar) : sa ligne montre son Basile ; un joueur d'une ancienne version garde sa tête d'avant. Pendant le dessin, la ligne garde son rond d'attente ; aucun blocage (noter `DrawnOnTheSpot`).
4. Toucher la ligne : la fenêtre du joueur montre le même portrait.

### T23 Remise à zéro complète (ResetVersion 2) et ligue sans attente
1. Profil déjà en saison (`seasonReset` 1) avec planches (bambou de la quête, planche des vidéos, planches achetées), quête finie, 240 parties : au lancement, tout repart : une seule planche (celle de départ), quête du débutant de nouveau affichée à « 0 / 1 partie », compteur de la planche des vidéos à zéro, coffre de la première partie de nouveau offert, cadeau du jour au jour 1. Record, classement, ligue, amis, série de jours, achats : inchangés. L'annonce de saison se rejoue une fois.
2. Jouer une partie : étape 1 de la quête (300 pièces), puis étape 2 tout de suite si le record dépasse 500 (coffre) ; la planche bambou ne revient qu'après 5 parties jouées DEPUIS la remise à zéro.
3. Relancer : rien n'est remis à zéro une deuxième fois.
4. **Ligue** : ouvrir le classement (la ligue se charge en avance), toucher « Ligue » : la liste est là tout de suite, sans « Chargement… ». Fermer, rouvrir : immédiat, sans cascade rejouée ; si les points ont changé, la liste se met à jour sans écran vide. Première ouverture sans préchargement (depuis l'écran Duel) : noter le temps.

### T24 Mise à jour obligatoire (UpdateGateScreen, AppUpdate)
Pilote : `call DebugStoreVersion 9.9` fait comme si l'App Store proposait la 9.9 ; `call DebugStoreVersion` (sans argument) ou la version du jeu enlève l'écran. Remettre le profil sauvegardé à la fin (le profil retient `updateKnownVersion`).
1. Sur l'accueil, `call DebugStoreVersion 9.9` : l'écran « Mise à jour disponible » couvre tout (Basile, « Bascule 9.9 est sorti ! », bouton vert). Aucun bouton de l'accueil ne répond dessous ; retour Android (Échap) et glisser depuis le bord gauche ne le ferment pas. Captures sur les 4 formats, aucun texte coupé.
2. « Mettre à jour » : ouvre la page du store (dans l'éditeur : le navigateur), l'écran reste. Après le 2e appui, « Continuer sans mettre à jour » apparaît (dans les 2 s) ; il ferme l'écran, l'accueil reprend ses fenêtres (cadeau, etc.), et l'écran ne revient pas dans la session.
3. Quitter le mode Play et relancer SANS rappeler DebugStoreVersion : l'écran revient tout seul dès l'accueil (version retenue dans le profil), avec « Continuer » déjà proposé.
4. En pleine partie, `call DebugStoreVersion 9.9` : rien pendant la partie ; l'écran arrive dans les 2 s après la fin de partie. Même essai pendant un duel contre un fantôme.
5. Par-dessus une fenêtre ouverte (coffre, boutique, Mon Basile) : l'écran passe devant et le reste.
6. Réglages : 5 touches sur « Version » ouvrent l'aperçu (éditeur), « Continuer » le ferme ; la ligne « Sur l'App Store : … » s'affiche quand une version est connue.
7. Console : 0 erreur. Vérifier que `Profile.updateAsks` n'augmente que sur « Mettre à jour ».

### T25 Profil d'un joueur : Basile en entier et niveau (PlayerMenuScreen, fiche publique)
Chaque joueur publie sa fiche (Basile, emote, niveau) avec son code ami (`PublishCard`, Cloud Save public : clés `avatar`, `emote`, `level`), au lancement puis à chaque retour à l'accueil si quelque chose a changé. À l'ouverture d'un profil, le jeu lit la fiche du joueur (`GetPlayerCardAsync`).
1. Classement Monde, toucher un joueur : le portrait rond d'abord, puis son Basile en entier (debout, sur son socle, rayons derrière) dès que ses images sont prêtes ; noter le délai. Aucun à-coup à l'apparition (`fps`). Captures sur les 4 formats : rien ne dépasse de la carte (grand chapeau), pseudo, pastilles, tuiles et boutons bien espacés.
2. Joueur d'une ancienne version (ancienne tête, pas de fiche) : son ancien personnage en entier, pas de pastille « Niveau ». Joueur 2.0 : « Niveau N » doré ; avec « Ton ami » les deux pastilles sont côte à côte sans se toucher.
3. Avec deux comptes (éditeur + un téléphone, ou deux profils) : changer de tenue et d'emote sur le compte A, revenir à l'accueil, ouvrir le profil de A depuis B : nouvelle tenue, pose de l'emote choisie, bon niveau.
4. Ouvrir dix profils à la suite, fermer pendant le chargement, rouvrir un autre : jamais le Basile d'un autre joueur, 0 erreur dans la Console, mémoire stable.
5. Hors ligne : le profil s'ouvre avec ce que montre le classement, sans erreur.

### T26 Notifications jamais derrière la barre du haut (Toast)
Retour de Thomas (iPhone, 2.0) : « Récompense de saison à récupérer ! » apparaissait derrière le niveau et les pièces. Cause : affichée sur l'écran de fin (tout en haut), puis l'accueil s'ouvrait par-dessus. Maintenant la notification reste devant tout et suit l'écran (sous la barre du haut sur l'accueil), et celle du palier de saison n'est plus envoyée après une partie solo (l'écran de fin a sa ligne dorée).
1. `set Profile.seasonXp` juste sous un palier, jouer une partie qui le passe : pas de notification sur l'écran de fin, la ligne de saison est dorée « Récompense de saison à récupérer ! ».
2. Gagner un objet par un exploit (bannière « Nouvel objet ») et toucher « Accueil » aussitôt : la bannière passe sous la barre du haut (niveau, pièces), devant l'accueil, jamais derrière. `film` du passage. Même essai en ouvrant le classement puis en revenant.
3. La chasser du doigt marche toujours après le déplacement ; pendant une partie elle reste sous le score.

### T27 Plus de pub imposée entre les parties (2.0)
Réglage `ads.interstitialEnabled: false` (`bascule_tuning.json`, règle `AdPolicy.ShouldShowInterstitial`). Les services de pub ne
chargent plus d'interstitiel (identifiant `null` passé à `LevelPlayAdService` / `UnityAdsService`).
1. Jouer 12 parties solo d'affilée (plus de 25 s chacune), revenir à l'accueil ou rejouer à chaque fois : **aucune pub plein écran
   imposée**, jamais. La bannière en partie et les vidéos choisies (revivre, x2, roue, boutique) marchent toujours.
2. Journal : aucun `ad_interstitial` dans les statistiques, aucune erreur « interstitial » dans la Console.
3. Profil avec `gamesPlayed` ≥ 15 et sans achat « Sans publicité » : la fenêtre « Retirer les publicités » apparaît **une seule fois**
   à l'accueil (texte « Joue sans aucune pub imposée, pour toujours… »). Profil `adsRemoved` : jamais, et pas de bannière.
4. Sur iPhone (build) : réglages > diagnostic des pubs, la ligne « Entre parties » doit dire « coupée ».

### T28 Bouton de tri dans Mon Basile
`AvatarScreen` : pastille discrète (trois barres + nom du tri) au bout de la ligne des sous-onglets, qui sont calés à gauche (`AvatarCatalog.Sorted`, choix gardé dans
`Profile.avatarSort`).
1. Onglets Haut, Bas, Chaussures, Chapeau, Lunettes, Détails, Coiffure, Barbe : toucher la pastille plusieurs fois. Ordre attendu : **style**
   (ordre habituel) → **acquis** (mes pièces d'abord) → **rareté** (légendaires, épiques, rares, communes) → **prix** (offertes, puis
   du moins cher au plus cher, puis ce qui se gagne ; une pièce achetée reste à la place de son prix) → style. La liste remonte en haut à chaque toucher.
2. La pastille ne touche pas les sous-onglets (Accessoires est le plus serré), sur les 4 formats. Les quatre noms
   (Style, Acquis, Rareté, Prix) tiennent sans rétrécir.
3. Le tri reste le même en changeant d'onglet, et après avoir fermé puis rouvert le jeu.
4. Pastille absente de Visage, Planche et Emotes : les pièces y gardent l'ordre habituel.
5. Acheter une pièce en tri « prix » : elle ne change pas de place. En tri « acquis » : elle remonte avec mes pièces. Pas d'erreur.
6. Mesurer le temps de réaction d'un toucher sur l'onglet Haut (71 pièces) : il ne doit pas se voir.

## P1 Publication de la 2.0, iPhone et Android (demandée par Thomas le 25/12/2026)

Vérifié côté cloud : Core 299, Duel 281, module serveur 74, compilations iOS et Android ; `Tools/verif_publication.py` 42/42
(sur l'export `27f109c`, à relancer sur le nouveau).

1. Faire les deux builds 2.0 à partir du **même commit** : Android 53 (`.aab`) et export iOS (commande « ios » du pilote avant).
2. **iPhone** : `verif_publication.py` sur le nouvel export, pousser bacule-ios, Codemagic, TestFlight. Mettre ce build dans la
   fiche 2.0 à la place du 126 et joindre les achats `bascule.pass.s1` et `bascule.removeads`. L'ajouter au groupe de testeurs
   externe si Apple ne demande pas de vérification ; sinon le dire à Thomas.
3. **Android** : publier le 53 en test interne et le préparer dans le test fermé, à la place de la 1.5.
4. **Panne relevée par TestFlight** : version, appareil, cause. Si elle touche la 2.0, le dire avant tout envoi.
5. Écrire le résultat dans `RESULTATS.md` et pousser.
6. **S'arrêter avant l'envoi en examen** (Apple et test fermé Google) : donner à Thomas le numéro du build à tester avec la liste
   « L'essentiel pour la 2.0 » (`docs/AVANT_PUBLICATION.md`), puis lui demander son accord. La publication Apple est automatique
   après approbation.

## P2 Records divisés par 4 : refaire la 2.0 (demandé par Thomas le 25/12/2026)

« Divise tout les score par 4 et fait en sorte de tout corriger pour ce classement ». Le build 127 (envoyé à Apple le 25/12 à
20 h 43) garde les anciens records : il ne doit pas sortir.

1. **Avec l'accord de Thomas, retirer la 2.0 (127) de l'examen** chez Apple. Si elle est déjà sortie, s'arrêter et le dire.
2. **Classement en ligne**, avec la clé Unity du PC (jamais affichée ni enregistrée dans le dépôt) :
   `python Tools/rebalance_scores.py` (essai, n'écrit rien), relire la liste, puis `python Tools/rebalance_scores.py --ecrire`.
   Attendu : `bascule_monde_s3` créé, autant de joueurs que `bascule_monde`, 0 manquant. `bascule_monde` ne change pas.
3. **T29 dans Unity**, sur une copie de profil d'avant la saison (`scoreScale` 0, `avatarSeason` 0, `bestScore` 9000) :
   accueil, pause, fin de partie et Classement → Monde montrent 2 250 ; relancer deux fois, le chiffre ne rebouge pas ; faire
   mieux que 2 250 annonce un record. Même essai avec un profil déjà en saison 1 (`scoreScale` 0, `seasonReset` 2) : seul le
   record change, ni pièces ni objets perdus. Annonce de saison : la ligne « records divisés par 4 » tient sur les 4 formats.
4. Builds du même commit : iOS (bacule-ios, Codemagic) et Android 54. Relancer `verif_publication.py` : la ligne « Records de
   bascule_monde copiés dans bascule_monde_s3 » doit être OK.
5. Fiches Apple et Google : remplacer la phrase « Ton record, tes amis et tes achats restent » dans les nouveautés (`docs/STORE.md`).
6. Thomas teste ce build sur iPhone (« L'essentiel pour la 2.0 »), puis donne son accord pour l'envoi en examen.
7. **Le jour de la sortie, puis trois jours après** : relancer `rebalance_scores.py --ecrire` pour les records battus entre-temps en 1.5.

### T30 Bilan des duels gagnés et perdus (demandé par Thomas le 28/12/2026), pour la 2.0.1
1. **Profil d'un joueur** (`fiche`, action du pilote : 24 V, 3 N, 15 D) : panneau « Duels », barre de couleurs aux bouts arrondis, pour un
   inconnu et pour un ami (deux boutons), sur les 4 formats et sur une tablette (la fenêtre se réduit, rien ne sort de l'écran).
   Avant l'arrivée de la fiche : des tirets, pas de saut de la fenêtre.
2. **Écran Duel** : « Ton bilan : … » sous la carte VS dès un duel compté, sinon l'ancienne phrase.
3. **Duel entre deux appareils en 2.0.1** : pendant 3, 2, 1 la barre montre les deux bilans (pseudo long raccourci) ; à la fin, les
   bilans ont pris +1 des deux côtés, « Entre vous » aussi ; revanche : mêmes chiffres des deux côtés.
4. **Contre un fantôme** : rien ne change (gros scores, pas de bilan, compteurs inchangés).
5. **Fermer le jeu en plein duel** puis relancer : un duel perdu de plus, une seule fois. Quitter par la croix : un seul perdu.
6. **Ligue** : bilan sous mon pseudo et sous ceux des joueurs qui ont fait un duel classé en 2.0.1 ; les autres : pseudo centré.
La 2.0 est publique depuis le 25/12 : la prochaine version s'appelle **2.0.1** (P2 à adapter : il n'y a plus rien à retirer).
