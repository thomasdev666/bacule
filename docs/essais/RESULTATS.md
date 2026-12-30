# Résultats des essais (session du PC, Unity 6000.0.85f2)

Essais joués par le **pilote d'essais** (`Tools/Autopilot`, voir plus bas), vue Game au format Android 1080 × 2400
(et iPhone SE / iPad pour E7). Profil de test de l'éditeur sauvegardé avant, remis après chaque passage.
Console : **0 erreur** sur tous les passages (seul avertissement : « Statistiques : Request timeout », normal dans l'éditeur).

## Cause principale des « rien ne bouge »
Le profil de test avait **« Animations réduites » activé** (Réglages). Ce réglage coupe volontairement les animations
d'interface : fond de la saison, lots qui apparaissent un par un, fleurs, tuiles, Basile qui bouge à l'accueil.
Seul l'interrupteur des Réglages l'active. Une fois coupé, tout s'anime (vérifié ci-dessous).

## E1 Lancement — OK après correction
- Le décor ne glisse plus et ne « zoome » plus : collines et tuiles sont à la même place pendant l'arrivée et sur l'accueil.
- **Corrigé** : quand Basile se penchait pour ramasser la planche, ses bras se croisaient en X (coude calculé pour des
  mains au-dessus des épaules). Le coude reste maintenant du côté extérieur (`MascotView`, après `TwoBone`).
- Capture : `captures/E1_arrivee.png`.

## E2 Accueil — OK
60 images/s stables, pire image 19 ms. Les animations n'apparaissent qu'avec « Animations réduites » coupé.

## E3 Chapeaux — OK
Six chapeaux touchés à la suite (Casquette, Bonnet de Noël, Toque, Pirate, Oreilles de chat, Haut-de-forme) :
le chapeau est sur la tête dès la première capture (< 0,1 s), **aucun rond de chargement**.
À noter : ouvrir Mon Basile coûte une image de ~190 ms, l'onglet Accessoires ~130 ms (dans l'éditeur, plus lent qu'un téléphone).

## E4 Roue — OK
La roue tourne, ralentit, s'arrête ; la fenêtre du lot apparaît avec son rebond et « Super ! » est dans la fenêtre.
Pas reproduit « l'animation ne marche pas » (probablement « Animations réduites »).
Détail : dès le lancement du tour, le haut affiche déjà « Prochain tour gratuit dans 24 h 00 ».
Capture : `captures/E4_roue.png`.

## E5 Passe de saison — OK
- Fond animé (étoiles) visible avec les animations normales ; « PREMIUM » lisible ; titre non chevauché.
- Fenêtre d'achat : rien ne déborde (« Débloquer 2,99 € », « Plus tard »).
- « Tout récupérer » : 11 paliers, 10 vignettes qui apparaissent une par une en ~1,3 s, noms lisibles, objets rares dorés.
  Ouverture : une image de ~240 ms. Capture : `captures/E5_tout_recuperer.png`.

## E6 Partie et chute — OK après corrections
- Le jeu pardonne beaucoup : en chargeant un côté, les poids glissent (« Perdu ! ») et Basile ne tombe pas. La chute a
  été déclenchée directement (`invoke Session.BeginLose`).
- **Corrigé** : la planche traversait Basile et le sol et sortait par le bas de l'écran. Un sol n'existe que pendant la
  défaite (`GameSession._floor`) : planche et poids rebondissent et restent au sol.
- **Corrigé** : Basile tombait en partie hors de l'écran (tête coupée). Il glisse vers le milieu en basculant.
- **Corrigé** (ancien défaut) : « Revivre » replaçait les poids autour du point d'appui de Basile encore couché.
  Il est remis debout au centre avant le calcul ; vérifié : planche à plat, poids dessus.
- Capture : `captures/E6_chute_et_sol.png`.

## E7 Divers — OK après correction
- Cadeau du 7e jour : le titre ne touche plus le coffre. **Corrigé** : la zone du titre dépassait la case de 10 points
  (« Aujourd'hui » collé au bord) ; marge de 40 maintenant. Vérifié sur iPhone SE, Android 20:9 et iPad :
  `captures/E7_cadeau_3_formats.png`.
- Missions : icône chronomètre sur « Tiens 2 min 30… » : OK.

## E9 Fenêtres de question — OK, deux corrections
Trop cher (jauge « 101 / 400 » lisible), payable (« Acheter Casquette ? »), objet de coffre, Supprimer mes données,
Mes statistiques (texte long) : hauteur selon le contenu, rien ne déborde, image centrée dans le médaillon, rayons visibles.
- **Corrigé** : « Elle se cache dans les coffres légendaires » pour « Oreilles d'ours » (pluriel) → « À trouver dans les
  coffres légendaires. »
- **Corrigé** : « Supprimer » (effacer les données en ligne) était vert comme une action sans risque ; il est rouge
  (`ConfirmScreen.MarkDanger`, remis en vert à la question suivante, vérifié).
- « Statistiques anonymes » est un interrupteur, pas une fenêtre.
- Capture : `captures/E9_fenetres_question.png`.

## E10 Coffre de la roue sous la partie — expliqué
C'est **le pilote d'essais** qui l'a provoqué (Thomas l'a vu passer à l'écran pendant les essais) : après « Super ! » sur
la roue, le coffre s'ouvre normalement (vérifié), mais le scénario est revenu à l'accueil par le code (`GoHome`) sans
le toucher ; le coffre en attente est revenu au début de la partie suivante. Un joueur ne peut pas faire ce geste.
Avec StartRun qui ferme les fenêtres restées ouvertes, la partie démarre propre (vérifié).
Au passage : une fois, une erreur « [InAppPurchasing] RequestFailedException » au lancement (réseau des services Unity
dans l'éditeur), pas revue aux passages suivants.

## E11 Saison, haut de la liste — corrigé sur place
- **Cause** : ni sous-canvas ni masque en défaut. Le relevé (`clip _season._col`, nouvelle action du pilote) montre que
  les 586 dessins de la liste reçoivent bien la découpe et le fondu de 30 px, sous-canvas de `Pulse`/`Spin` compris.
  C'est le liseré doré des cartes Premium : `Ui.Ring` (`RoundOutline`) empile une vingtaine de copies de la carte. Dans
  le fondu, chaque copie est à peine visible, mais vingt copies superposées redeviennent opaques : la carte arrivait
  d'un coup (opaque dès le 2e pixel), alors que la carte gratuite d'à côté s'effaçait normalement.
- **Corrigé** (`SeasonScreen.RewardCard`) : le liseré est une seule plaque arrondie dorée derrière la carte
  (`DuelUi.Rounded`, rayon 67, carte + 10). Mesuré après : la carte Premium monte en 8 pixels de capture, comme la gratuite.
- **Changement visible à valider** : l'ancien liseré sortait brun foncé (l'or multiplié par le bord sombre de l'image de
  la carte) ; le nouveau est vraiment doré, comme dans la maquette `screens_preview_saison.py`.
- Reste (non corrigé, même cause, partout où une liste défile) : les textes à contour et les petites pastilles
  cadenas/couronne (`Ui.Ring`) sortent du fondu plus vite que le reste. Peu visible vu leur taille.
- Les cartes ne passent pas sous les pastilles : la zone commence bien 10 px dessous.
- Unity compile sans erreur, `Tools/CompileCheck` 0 erreur. Capture : `captures/E11_fondu_avant_apres.png` (avant à gauche).

## E12 Roue — OK
« Ton tour gratuit est prêt ! » avant ; « Bonne chance ! » pendant tout le tour et sous la fenêtre du lot ; après
« Super ! », « Prochain tour gratuit dans 23 h 59 ». Capture : `captures/E12_roue.png`.

## Remarqué en passant (non corrigé)
- Un coffre gagné à la roue, si l'on quitte sans l'ouvrir (impossible pour un joueur, mais possible par le code),
  réapparaît pendant la partie suivante, sous le score.

## Le pilote d'essais
- `Assets/Bascule/Scripts/Runtime/Debug/Autopilot.cs` (éditeur seulement) joue un scénario texte ; `Editor/AutopilotHost.cs`
  le lance dans Unity ouvert. `Tools/Autopilot/run.ps1` dépose la demande, attend et affiche le journal ;
  `Tools/Autopilot/planche.py` assemble les captures. Scénarios : `essais.txt`, `essais_suite.txt`, `chute.txt`, `cadeau.txt`.

---

# Campagne « avant TestFlight » (1.7, saison 1) — 22 décembre 2026

Jouée dans Unity 6000.0.85f2 avec le pilote d'essais, format Android 20:9 sauf T5. « Animations réduites » coupé sauf T9.
Profil de l'éditeur sauvegardé avant, remis après. **Pendant les essais, classements et duel étaient hors ligne**
(`OfflineLeaderboardService`, `OfflineDuelNetwork(true)` quand le pilote tourne) : rien n'est parti sur les classements ni
sur le relais. Achats : `StubPurchaseService` (l'éditeur n'utilise jamais Unity IAP), pubs : `SimulatedAdService`.
Tests après corrections : Core 287/287, Duel 281/281, `Tools/CompileCheck` 0 erreur (aussi avec `UNITY_ANDROID`).

## Tableau : bloquant pour TestFlight / gênant / détail

| Niveau | Quoi | État |
|---|---|---|
| **Bloquant** | Rien trouvé dans Unity. | — |
| **Gênant** | T1 : un tout nouveau joueur voyait la fenêtre « Nouvelle saison ! Les têtes laissent la place à Mon Basile… » à son premier accueil. | **Corrigé** (`GameApp`), revérifié |
| **Gênant** | T7 : le vrai duel classé (recherche d'un adversaire, relais) et le duel entre amis par code/lien n'ont **pas** été joués en ligne ici ; seul le duel contre un fantôme l'a été. | À faire sur iPhone (docs/AVANT_PUBLICATION.md) |
| **Gênant** | T11 : pas de build iOS d'essai (plateforme active du projet : Android ; la bascule vers iOS réimporte tout). | À faire par Thomas / session cloud |
| Détail | T7 : une victoire « sans jouer » (0 poids posé) ne donne aucun point de ligue (bien) mais donne quand même **+25 pièces** ; un abandon donne +12 pièces. | Règle d'économie : laissé à la session cloud |
| Détail | T7 : écran de fin après abandon, l'adversaire affiche « Tenu 0:00 ». | Non corrigé (duel) |
| Détail | T7 : sous la ligue, « Victoire +30 · Égalité +15 · Défaite +8 · Fantôme : +10 / +5 / +2 » passe sur 2 lignes, le « +2 » seul. | Non corrigé |
| Détail | T4 : petits textes sous `Ui.MinFont` (44) après réduction : description du protège-série (23), noms des cartes de Mon Basile (28), « Porter » (32), ligue du salon de duel (34-35). Lisibles sur les captures, limites sur un petit téléphone. | Non corrigé (maquettes à resynchroniser) |
| Détail | T4/T5 : fin de partie, « Récompense de saison à récupérer ! » dépasse sa zone de 8 px en hauteur (92 pour 84), sans chevauchement visible. | Non corrigé |
| Détail | T3 : pastille « +0 » pièces à la fin d'une partie qui ne rapporte rien. | Non corrigé |
| Détail | T1 : en première partie, « Record : 0 » puis le record suit le score ; lot de coffre nommé « Courts » sans dire que c'est une coiffure ; vidéo « Doubler » proposée avant que l'âge soit connu. | Avis, non corrigé |
| Détail | Console de l'éditeur : `[InAppPurchasing] RequestFailedException` à chaque Play depuis 21 h 27. Vient de l'outil d'édition du catalogue d'Unity IAP (jeton du compte Unity de l'éditeur, `TokenExchange`), pas du jeu. | Se reconnecter dans le Unity Hub si elle reste |
| Détail | Réglages : « Version 1.6 » tant que « Bascule > Configurer le projet » n'avait pas été lancé. | Fait (T11) : 1.7 |

## T1 Nouveau joueur — OK après correction
Profil vide. La première partie démarre seule, tutoriel affiché, poids 2, 2, 4, 1, 1…, pas de bannière. Fin : une seule
fenêtre, « Ouvrir le coffre ! » (le coffre s'ouvre aussi si l'on touche Accueil), puis année de naissance, puis choix
des pubs, puis accueil avec la quête du débutant (1/3). Bannière et « Revivre (pub) » à partir de la 2e partie, pseudo
demandé au retour de la 3e (« Idée » → « MiniFusée85 »). Pièces : 390 après la 1re partie (quête + coffre), 422 à 430 après
trois parties très courtes (36, 96 et 102 points) : les 800 du premier jour ne sont atteints qu'avec la roue, les deux
autres missions et le palier 60, non joués ici.
- **PAS OK puis corrigé** : fenêtre « Nouvelle saison ! » montrée à un joueur qui n'a jamais eu de tête.
  `GameApp` : au passage en saison, un profil sans partie jouée reçoit `seasonWelcomeCoins = -1` (déjà vu).
  `SeasonPath.Start` (Core) n'est pas touché. Revérifié : profil vide, 1 partie, relance → année de naissance, pas de
  fenêtre de saison, `seasonWelcomeCoins = -1`.
Capture : `captures/T1_nouveau_joueur.png`.

## T2 Ancien joueur → saison 1 — OK
Profil 1.6 fabriqué (30 têtes, sans pub + pack de départ) : fenêtre de bienvenue une seule fois, 4 350 pièces
(1 000 → 5 350), record 9 205 et rang gardés, pas de bannière, Basile doré équipé. Relance : plus de fenêtre, 5 350 pièces.
« Revivre (pub) » reste proposé à un joueur sans pub (vidéo choisie, normal).

## T3 Vraie partie — OK
Plusieurs parties au robot (il fusionne et équilibre), dont une de 2 204 points et une de 3 006 points en 105 s après « Revivre ». Jour → coucher →
crépuscule → nuit, bandeau « UN 64 ! Encore un 64 = +984 points ! », « Partie spéciale ! XP doublée », phrase de
défaite juste (« Ce 64 était trop au bord ! »). Pause : Continuer / Recommencer / Accueil, bannière cachée ; Accueil
puis « Reprendre la partie » rend le score exact (425). Sans vidéo prête : « Pas de vidéo pour le moment. Réessaie
plus tard ! », rien donné. Avec vidéo : Revivre reprend la partie à 2 150, « x2 » passe de +153 à +186, bouton retiré
ensuite. Partager : « Légende copiée ». Rejouer ×5 : mémoire 423 à 431 Mo, pas de hausse. À-coups pendant ces parties :
47 images au-dessus de 50 ms en 6 minutes, aux changements d'écran ou au démarrage de mes enregistrements vidéo, pire 209 ms (partage).
Avis franc : la partie se lit bien, la tension monte ; la fin de partie est chargée (score, XP, coffre, saison, pièces,
quatre boutons) mais rien ne se chevauche. Capture : `captures/T3_partie.png`.

## T4 Chaque écran, chaque bouton — OK
`tapall` a passé les 186 boutons de 17 écrans (accueil, réglages, boutique, planches, saison, classement, ligue,
missions, défi, roue, machine à surprises, événement, quête, duel, amis, collection, Mon Basile) : chacun fait quelque
chose. Les « sans effet » du journal étaient des interrupteurs, des défilements, une tenue déjà portée ou l'onglet
déjà choisi (le pilote ne compare que les textes) ; revérifiés à part : vibrations, musique, peau, raccourcis de la
boutique, « prochain lot » de la saison. Pas revérifiés un par un : son, taille du texte, statistiques anonymes, pubs
personnalisées. Aucune clé brute (contrôle `texts`), pas de texte anglais vu sur les captures, 0 erreur dans la Console. Textes : seul dépassement, le montant de
pièces de Mon Basile à partir de 5 chiffres (« 18 331 » : 121 px pour 87, il tient encore dans la pastille). Taille de
texte 1,5 : aucun dépassement de plus. Touche retour : chaque écran revient à l'accueil, la fenêtre « Code du duel »
revient au salon, en partie elle ouvre la pause. Les liens extérieurs (confidentialité, aide, noter) n'ont pas été
touchés. Les lignes « Test : … » des réglages n'existent que dans l'éditeur et les builds de développement.

## T5 Tailles d'écran — OK
iPhone SE 750×1334, 15 Pro Max 1290×2796, Android 1080×2400, tablette 2048×2732 : accueil, partie, fin, Mon Basile,
saison, fenêtre du passe, boutique, réglages, fenêtre de question, roue, classement, missions. Rien de coupé ni de
chevauché. (L'app iOS est « iPhone seulement » : sur iPad elle tourne au format iPhone ; le 4:3 ne concerne
qu'une tablette Android.) Captures : `captures/T5_accueil_4_formats.png`, `T5_fin_4_formats.png`, `T5_passe_4_formats.png`.

## T6 Argent et récompenses — OK
- Boutique qui ne répond pas (`set Purchases.Silent true`) : prix par défaut affichés (comme `UnityIapService.Price`),
  achat refusé, `seasonPass` reste 0, « Boutique indisponible : vérifie ta connexion » pour Restaurer.
- Achat simulé du passe : « Passe Premium activé ! Tes lots Premium sont prêts. », « Premium actif », « Tout
  récupérer » : 12 paliers, 11 vignettes dont « 500 pièces », 101 → 601 pièces.
- Vidéos sans pub prête (coffre, 50 pièces, tour de roue) : message « Pas de vidéo pour le moment », pièces et coffres
  inchangés (601, 26).
- 30 coffres : 13 communs, 11 rares, 3 épiques, 3 légendaires ; 6 rares sur 11 avec objet. Sur 4 000 coffres de profils
  neufs : 56,0 / 28,0 / 9,3 / 6,8 % et 50 % des rares avec objet (affiché : 56/28/10/6).
- Machine à surprises : 57 lots, chances affichées = `SurpriseBox.Odds` (somme 1,000 ; ici objets 81,3 %, pièces
  18,8 % car toutes les planches sont déjà acquises) ; 10 tirages, 0 doublon, lot de pièces 3 000.
- Pas de pièces en boucle : ouvrir et fermer saison, roue, missions, événement, quête ne change rien (411 → 411).
Capture : `captures/T6_argent.png`.

## T7 Duel classé — OK contre un fantôme, pas joué en ligne
Hors ligne : « Connecte-toi à Internet pour le duel classé », « Connecte-toi à internet pour jouer en duel » pour un
code. Duel contre un fantôme d'essai (`ghostduel`) : recherche, 3-2-1, « Partez ! », écran partagé (score adverse,
« TU ES DERRIÈRE », chrono), « Rafale dans 0:04 · pour vous deux » puis « RAFALE ! », « K.O. ! », « Victoire ! » 812 à
630, +30 pièces, « +10 points de ligue » (fantôme). Abandon : fenêtre « Abandonner le duel ? », puis « Défaite · Tu as
quitté le duel », « Abandon : aucun point de ligue ». Victoire sans poser de poids : « +0 points de ligue ».
Capture : `captures/T7_duel.png`.

## T8 Performances — OK (PC de Thomas, éditeur)
60 images/s et 0 image au-dessus de 50 ms : accueil 20 s (pire 17 ms), partie à 27 puis 36 poids (25 ms), Mon Basile
fixe et en défilement (21 ms), saison (19 ms), boutique (19 ms). Mémoire : 407 Mo au début, 433 Mo après tous les
écrans, 423 à 431 Mo sur six parties d'affilée. Lancement → accueil : environ 6,5 s dans l'éditeur (une seule image
longue de 6,4 à 6,9 s, le chargement), non représentatif d'un téléphone.

## T9 Animations réduites — OK
Accueil figé, roue qui tourne sans pluie de pièces, chute sans dessin animé (Basile reste debout, triste) ;
saison, passe, Mon Basile, boutique, fenêtre de question et coffre restent lisibles et utilisables. Réglage recoupé : les animations reviennent tout de suite.
Capture : `captures/T9_animations_reduites.png`.

## T10 Sauvegarde et cas tordus — OK
- Quitter Play en pleine partie (396 points) : à la relance, « Reprendre la partie », reprise à 420 points (396 à ma
  dernière lecture avant l'arrêt), puis fin normale.
- Coffre gagné non ouvert (nouveau joueur) : à la relance le coffre est compté (1), les pièces sont là (430), ni perdu
  ni doublé.
- Roue quittée pendant le tour : lot déjà donné (105 → 135), tour compté, « Prochain tour gratuit dans 23 h 59 ».
- « Tout récupérer » quitté pendant la fenêtre : 135 → 945 pièces et 8 → 11 paliers dès le toucher, identiques après.
- Sans réseau (services hors ligne, le Wi-Fi du PC n'a pas été coupé) : classement vide sans erreur, ligue « Pas
  d'Internet : tes scores partiront plus tard. », duel et amis avec leur message.
Capture : `captures/T10_cas_tordus.png`.

## T11 Avant le build iOS — fait en partie
« Bascule > Configurer le projet » lancé : version 1.7, build iOS 10, code Android 51, identifiant
`fr.orpheex.bascule`, 1 scène. Console : aucune erreur du jeu (voir la ligne `[InAppPurchasing]` du tableau).
Build iOS d'essai : non fait. `bacule-ios` : pas touché.

## Changements de code de cette campagne
- `GameApp` : fenêtre de saison jamais montrée à un nouveau joueur (ci-dessus).
- Pilote d'essais (éditeur seulement) : classements et duel hors ligne quand il tourne (`Autopilot.Active` ; un scénario
  dont le nom contient `_reseau` garde le vrai relais), `OfflineDuelNetwork(true)`, `SimulatedAdService.Empty`,
  `StubPurchaseService.Silent`, format « iPad 12,9 pouces », commandes d'éditeur `configure` / `buildios` par
  `Temp/Autopilot/editor.txt`, actions `bot`, `tapall`, `texts`, `back`, `fps`, `fpsscroll`, `mem`, `chests`,
  `surprises`, `ghostduel` (en-tête de `Autopilot.cs`).

---

# T12 Fin de partie refaite — OK, une retouche (22 décembre 2026)

Joué dans Unity sur les 4 formats de T5 (iPhone SE 750×1334, 15 Pro Max 1290×2796, Android 1080×2400, tablette
2048×2732), profil de Thomas copié (sauvegardé avant, remis après), classements et duel hors ligne.
`Tools/CompileCheck` 0 erreur après la retouche (tests Core et Duel non relancés : seule une position d'interface change).

| Point demandé | Résultat |
|---|---|
| Partie ordinaire : trois cases, niveau, coffre, prochain lot | **OK** sur les 4 formats. Aucun trou, rien ne se chevauche ; la carte ne touche ni le titre ni les boutons (sur iPhone SE l'écart avec le titre est le plus petit, mais net). Partie à 0 point : combo et poids max affichent « – ». |
| Sans aucune pièce gagnée | **OK** : pas de pastille, pas de « +0 ». |
| Nouveau record | **OK** : « NOUVEAU RECORD ! » rouge qui bat, titre doré, record doré dans sa case. **Pas vu** : la pastille du classement à la place de « SCORE » (classements hors ligne pendant les essais). |
| Coffre gagné | **OK** : bouton doré « Ouvrir le coffre ! » ; après ouverture « Coffre ouvert : +70 pièces » (aussi +100, +230) avec 3 étoiles, pastille de pièces mise à jour. |
| Objet gagné | **OK après retouche** : l'objet (« T-shirt lune », étiquette NOUVEAU) remplace les trois cases et la ligne de saison, « Record : 9 205 » reste sous le score. L'étiquette NOUVEAU mordait de quelques pixels sur la ligne du coffre : bloc descendu de 14 (`Arrange`, 10 → 24, même valeur dans `Tools/screens_preview_fin.py`), revérifié en Android. |
| « Revivre » absent | **OK** : après un Revivre utilisé (et après un coffre ouvert), la rangée des pièces prend sa place au-dessus de « Rejouer », la carte se recentre. |
| Toucher « prochain lot » | **OK** : ouvre la saison ; retour → accueil. Avec un coffre en attente : le coffre s'ouvre d'abord, « Super ! » mène à la saison, retour → accueil. |
| Barre d'XP qui passe un niveau | **OK** : « Niv. 19 » → « Niv. 20 » doré, pastille « Niv. 20 +120 » qui part de la barre et monte, compteur de pièces qui grimpe jusqu'à +120. |
| Apparition des lignes | **OK** : le score compte, puis les lignes arrivent l'une après l'autre en une demi-seconde environ ; avec « Animations réduites », tout est là dès la première image. |

Remarques (non corrigées) :
- Niveau passé sur une partie qui ne rapporte aucune pièce (6 points) : la pastille affiche « +0 » pendant une
  demi-seconde, avant de monter à « +120 ». Le total final décide de l'affichage, donc le « +0 » passe à l'écran.
- Intitulés des trois cases (« RECORD », « COMBO », « POIDS MAX ») et étiquette « NOUVEAU » : taille 34 à 36, sous
  `Ui.MinFont` (44). Lisibles sur les captures ; voulu d'après le code (taille 30 demandée).
- Sur les grands téléphones (15 Pro Max, Android 20:9), il reste un grand vide entre la carte et les boutons : conforme
  à la maquette (carte centrée à 45 %).
- `python Tools/screens_preview_fin.py` sur ce PC (Windows) finit par « 1 élément trop serré » : « Prochain coffre dans
  2 parties », zone de 596 px, taille 44 → 43. Dans Unity ce texte tient en 44. Écart de police entre ce PC et le cloud
  sans doute ; les images `docs/apercu/fin_de_partie*.png` de ce commit ont été refaites ici.
- Le pilote : régler `chestGames` ou `xp` sur l'écran de fin est faussé par l'enregistrement de la partie au
  « Rejouer » ; les régler avant `Play`.

Captures : `captures/T12_ordinaire_4_formats.png`, `T12_coffre_ouvert_4_formats.png`, `T12_cas.png`, `T12_niveau.png`.

## Saison : numéros des paliers illisibles — corrigé (remarque de Thomas, 22 décembre 2026)
Sur un palier atteint mais pas encore récupéré, le numéro de la pastille dorée du rail était écrit en brun foncé
(`GoldInk`) **avec** le contour sombre des titres : une tache, pas un chiffre. La maquette, elle, le dessinait sans
contour. **Corrigé** (`SeasonScreen.Row`) : numéro toujours blanc à contour sombre, comme sur les pastilles vertes et
bleues ; même chose dans `Tools/screens_preview_saison.py`. Vérifié dans Unity (paliers 8, 9, 10).
Capture : `captures/T12_numeros_saison_avant_apres.png` (avant à gauche).

---

# T13, T14, T15 — fin de partie retouchée, cadeau du jour à thème, fluidité (22-23 décembre 2026)

Joué dans Unity avec le pilote (profil de Thomas copié, sauvegardé avant, remis après ; « Animations réduites » coupé ;
classements et duel hors ligne). **Demande de Thomas pendant les essais : la version s'appelle 2.0** (et plus 1.7) :
`BasculeSetup.Version = "2.0"`, build iOS 10, code Android 51 inchangés.

## T13 Fin de partie, retouches — OK (iPhone SE et Android 20:9, cas le plus haut aussi en 15 Pro Max)

| Point | Résultat |
|---|---|
| Case « Poids max » | **OK**. Vrai poids de la partie, chiffre sur la plaque, « POIDS / MAX » sur deux lignes ; il se balance. Vu avec 8, 64, 128 et 1024 : chiffre centré, pas coupé. « 1024 » est écrit en taille 27 (petit mais lisible). Le poids ne touche pas « NOUVEAU RECORD ! ». |
| Cases « Record » et « Combo » | **OK**. Intitulé et valeur l'un sous l'autre à droite du dessin. « 123 456 » tient dans la case (il rétrécit un peu), aucun texte ne dépasse (`texts` : 0 « DÉPASSE »). |
| Hauteur, cas le plus haut | **OK**. Nouveau record + bouton du coffre + ligne de saison + Revivre + pièces sur iPhone SE : la carte ne touche ni le titre ni la rangée des pièces (écart le plus petit sous le titre, mais net). |
| Voile de nuit en bas | **OK**. Fondu sans bord net, jusqu'au bas de l'écran sur les trois formats ; Basile couché et la planche ne brouillent plus les boutons. **Pas vu** : la bannière de pub (il n'y en a pas dans l'éditeur ; elle est dessinée par le SDK par-dessus le jeu, le voile ne peut pas la cacher). |
| « +0 » fugitif | **OK**. Partie à 6 points sans pièce, niveau 19 → 20 : aucune pastille tant que la barre n'a pas passé le niveau, puis elle apparaît et monte à « +120 » (`LastGain.Total = 120`, `Coins = 0`, `LevelCoins = 120`). |

Remarque pour le pilote : un poids max de 1024 ou un record de 123 456 débloquent tous deux un objet (« Couronne »), qui
remplace les trois cases ; pour voir le record à 6 chiffres dans sa case il faut une deuxième partie.

## T14 Cadeau du jour, semaines à thème — OK après trois retouches

| Point | Résultat |
|---|---|
| Les six semaines | **OK**. Style (violet), coffres (orange), saison (bleu), en or (jaune), planche (vert), surprise (rouge) : pastille « Semaine … · Jour 2/7 » lisible, couleur différente, rien de coupé. |
| Chaque sorte de tuile | **OK**, en petit et en gros (jour 7) : pièces (tas au jour 7), coffre, surprise, objet (vrai dessin, halo), XP (étoile bleue, « +240 XP »), protège-série, planche. Jour passé = coche ; aujourd'hui = orange qui bat ; demain = étiquette bleue. |
| **Légendes des tuiles (remarque de Thomas)** | **Corrigé**. « Coffre », « Surprise », « 100 », « Protège-série » étaient écrits à 40 du bas de la tuile : ils mordaient sur son rebord sombre et avaient l'air de sortir de la case. Légende remontée (40 → 54) et un peu moins large (marge 12 → 18 de chaque côté), dessin remonté (14 → 20) et à peine plus petit (coffre 124 → 114, objet 122 → 116, surprise 104 → 100, pièce/étoile 100 → 96), coche 44 → 54. Mêmes valeurs dans `Tools/screens_preview_cadeau.py`. Vérifié sur les 4 formats. |
| Récupérer | **OK**. Objet : fenêtre « Cadeau : Cœur peint ! » (le dessin de la tuile), « Le porter » → le Basile le porte ; gros objet « Cadeau : Fleur ! +100 pièces », fleur visible sur Basile. XP : bandeau « XP de saison ! +40 XP », `seasonXp` 1302 → 1342. Protège-série : bandeau « Protège-séries en réserve : 1/2 », `streakShields` 0 → 1. Coffre : « Coffre du jour ! », il s'ouvre, +50. Planche : « Nouvelle planche : Bambou ! +150 pièces », « La porter ». Pièces : +400. Surprise : la machine s'ouvre avec « Ouvrir · gratuit ». |
| Ligne « Ensuite : Semaine … » | **OK**. Présente quand il n'y a pas « x2 en vidéo » (style jour 2 → « Semaine des coffres » ; saison jour 7 → « Semaine en or »), absente sinon. |
| Jour manqué | **OK**. Sans protège-série : série 3 de la semaine style, un jour sauté → « Semaine des coffres · Jour 1/7 » (`streak` 1, `cycles` 2). Avec un protège-série : « Semaine style · Jour 4/7 », réserve 1 → 0. |
| Cas limites | Saison finie (3600 XP) : les tuiles XP montrent des pièces. Réserve pleine (2) : la tuile protège-série montre « 150 ». **Corrigé** : au jour 7, ces remplacements (et « toutes les planches déjà gagnées ») affichaient une petite pièce et « 750 » ou « 240 » tout seul ; maintenant un vrai tas de pièces et « 750 pièces », comme la semaine en or. 4 formats : fenêtre entière, rien de coupé. |

Pas vérifié : que la barre de saison de l'accueil avance après le cadeau XP (l'accueil montre la barre de niveau ; le
chiffre `seasonXp`, lui, a bien monté).

## T15 Fluidité — 60 images/s partout, deux blocages corrigés

Mesures dans l'éditeur (PC de Thomas, format Android 20:9), compteur d'images du pilote ; « à-coup » = une image de plus
de 50 ms. Deuxième passage après corrections, **cache d'images vidé** (le cas le plus dur) :

| Écran | Images/s | Pire image | À-coups |
|---|---|---|---|
| Accueil | 60 | 19 ms | 0 |
| Partie (46 poids, 47 s) | 60 | 34 ms | 1 (54 ms) |
| Fin de partie | 60 | 19 ms | 1 à l'ouverture (75 ms) |
| Coffre | 60 | 20 ms | 0 |
| Mon Basile (10 coiffures, 10 hauts, défilement) | 60 | 34 ms | ouverture 183 ms, onglets 134 et 137 ms, puis 51 à 74 ms par pièce |
| Boutique (ouverture, défilement) | 60 | 18 ms | ouverture 114 ms |
| Saison (défilement, « Tout récupérer ») | 60 | 31 ms | ouverture 178 ms, Tout récupérer 156 ms |
| Cadeau du jour | 60 | 17 ms | 1 (61 ms) |
| Roue (un tour) | 60 | 18 ms | 1 (53 ms) |
| Classement (4 onglets) | 60 | 19 ms | 0 |
| Duel contre un fantôme (30 s) | 60 | 19 ms | 3 (51 à 88 ms) |

Mémoire en fin de passage : 479 Mo au total (éditeur compris).

**Corrigé 1 — Mon Basile se figeait 2 secondes** (2 111, 2 362 et 2 037 ms au premier passage). En essayant plusieurs
pièces pas encore dessinées à la suite, l'attente de 4 s (`MaxWait`) courait depuis la première pièce touchée : une fois
dépassée, la pièce suivante était dessinée sur place, sur le fil principal (`headback…` 2 067 ms dans le journal).
L'attente repart maintenant à chaque nouvelle pièce touchée (`AvatarScreen.RefreshFigure`, `_wantedCode`). Après : plus
aucune image au-dessus de 140 ms, même cache vidé.

**Corrigé 2 — la boutique se figeait 1,4 seconde à sa première ouverture** (1 332 et 1 439 ms). Les 14 aperçus de
planches étaient dessinés sur place à chaque lancement (`MetaUi.PlankPreview`, hors ArtPack). Ils sont maintenant dans
l'ArtPack (`ArtCatalog.PlankPreviewKey`, images `plank_preview_<id>`, pack refait : 2 516 images). Après : 114 à
197 ms. `ArtCache.ArtVersion` n'a pas bougé (aucun dessin existant n'a changé, seulement des images en plus).

**À décrire, non corrigé — premier lancement après la mise à jour.** `ArtVersion` a changé depuis la 1.6 : le cache
d'images des joueurs repart de zéro. Avec le profil de Thomas (Basile personnalisé) et un cache vide, la première image
du jeu a pris 20 s dans l'éditeur, contre 7 s d'habitude (rechargement de l'éditeur compris) : la tenue personnalisée
est redessinée au lancement. Une seule fois par joueur, et un Basile par défaut est déjà dans l'ArtPack ; à mesurer sur
iPhone avec le build TestFlight (mise à jour par-dessus la 1.6).

Pilote : le journal dit maintenant, à côté d'un à-coup, si la mémoire a été ramassée et quelle image a été dessinée
sur place (`ArtCache.DrawnOnTheSpot`, éditeur seulement).

Captures : `captures/T13_poids_iphone_se.png`, `T13_plus_haut.png`, `T14_semaines.png`,
`T14_legendes_avant_apres.png`, `T14_pieces_a_la_place.png`, `T14_recuperer.png`.

## T15 (suite) — tout relancé, build iOS 2.0, export poussé (23 décembre 2026)

- Tests : `Bascule.Core.Tests` 289/289, `Bascule.Duel.Tests` 281/281, `BasculePush.Tests` 74/74.
  `Tools/CompileCheck` : 0 erreur, y compris avec les paquets (`BASCULE_STUBS;BASCULE_UNITYADS;BASCULE_IAP;BASCULE_NOTIFICATIONS`)
  en `UNITY_IOS` et en `UNITY_ANDROID`.
- Aperçus sur ce PC : saison, 1.5 et 1.7 finissent par « 0 élément(s) trop serré(s) ». Cadeau et fin de partie : 1 serré,
  « Prochain coffre dans 2 parties » (44 → 43) ; Mon Basile : 4 serrés (« Basile doré » 32 → 24, « Queue de cheval »
  28 → 25). Ces textes n'ont pas été touchés et tiennent dans Unity ; écart de police de ce PC sans doute (déjà vu en
  T12). Seules les images `docs/apercu/cadeau_du_jour*.png` ont été refaites ici ; à relancer côté cloud.
- **Build iOS** : Unity 6000.0.85f2, « Configurer le projet » → **version 2.0, build 10**, build dans
  `Documents\bacule-ios` : **réussi, 0 erreur**, 1 avertissement (« Cocoapod installation is disabled », habituel sur
  Windows), 1 197 Mo. Console : « Notifications de duel : ACTIVÉES (…production) » et « SDK dynamiques ajoutés à la
  cible Unity-iPhone du Podfile ». La plateforme active du projet Unity est maintenant **iOS** (elle était Android).
- Piège rencontré : un premier build est sorti en 1.7. Unity n'avait pas recompilé le code de l'éditeur après la
  copie (« You are building a player, but you have uncompiled code changes ») : « 1.7 » → « 2.0 » ne change ni la
  taille du fichier, et le build est parti avant la compilation. Refait après recompilation ; c'est ce second build
  qui a été envoyé. À retenir pour le pilote : attendre la fin de la compilation avant `buildios`.
- **Export poussé** (confirmation de Thomas dans la conversation) : `bacule-ios`, branche `main`, commit
  **`d9936a7` « Export iOS 2.0 »** (précédent : `2479e52` « Export iOS 1.6 »).
- `python Tools/verif_publication.py ../bacule-ios-git --rapide` après l'envoi : **33/33 vérifications OK**
  (version de l'export = 2.0, retouche du Centre de contrôle, InMobi et AppLovin dans la cible Unity-iPhone,
  notifications en production, classements inchangés). Un premier passage avait donné « Statistiques anonymes :
  HTTP 504 » ; au second, OK.
- Reste à faire par Thomas : lancer Codemagic, puis les tests sur iPhone de `docs/AVANT_PUBLICATION.md`. Rien n'a été
  envoyé à Apple ni changé sur un compte.

## Build Codemagic de la 2.0 et envoi à TestFlight (23 décembre 2026)

- Build Codemagic n° 23 (commit `d9936a7`) : **échec** à « Compiler et créer l'IPA » en 18 s (« Failed to archive », code 65),
  sans message d'erreur lisible. Cause : `xcode: latest` dans `codemagic.yaml` est passé à **Xcode 27.2** ; le dernier build
  réussi (1.6, n° 22) avait été compilé avec **Xcode 26.6**. L'export 2.0 n'y est pour rien (mêmes réglages que la 1.6).
- Correction dans le dépôt `bacule-ios` (commit `1de7b20`) : `xcode: 26.6` et le journal `xcodebuild` gardé dans les
  artefacts (`/tmp/xcodebuild_logs/*.log`) pour voir la vraie erreur la prochaine fois.
- Build n° 24 : **réussi** (compilation 6 min 30), IPA envoyée à App Store Connect sans erreur, remise à TestFlight lancée.
- **À prévoir** : Apple prévient (avertissement 90725) qu'à partir d'**avril 2027** les apps devront être compilées avec
  Xcode 27 (SDK iOS 27). Il faudra donc trouver pourquoi l'archive échoue avec Xcode 27 (Unity 6000.0.85f2 ou un SDK de pub)
  avant cette date ; le journal gardé dans les artefacts servira à ça.
- Visuels de la fiche : propositions de logo et nouveaux visuels des achats dans `docs/store/propositions` (rien n'est
  encore choisi ni envoyé sur App Store Connect). Pour le logo, `MascotArtist.Standing` a reçu un paramètre facultatif
  `armTilt` (0 dans le jeu : aucun dessin du jeu ne change) et `Tools/ArtPreview` exporte les Basile d'essai.

## T16 — retours iPhone sur la 2.0 : remise à zéro, accueil, prix (23 décembre 2026)

Unity 6000.0.85f2, pilote d'essais, formats iPhone SE (16:9), Android 20:9, iPhone 6,7 pouces et iPad 12,9 pouces.
Captures : `captures/t16_se_android.jpg`, `captures/t16_max_ipad.jpg`, `captures/t16_saison_fin.jpg`.

- **Remise à zéro : OK.** Profil en saison (`avatarSeason` 1, `seasonReset` 0, 32 023 pièces, niveau 49, 1 394 XP,
  53 objets, 8 planches, `coinsBought` 0) : au lancement pièces 0, niveau 1, « Niv. 1 0 / 125 », Basile de départ,
  planches 8 → 3, planche choisie remise à 0, record 9 205 gardé. Fenêtre « Nouvelle saison ! » une fois, texte entier
  lisible sur les 4 formats. Relance : pas de deuxième fenêtre, rien ne bouge. Profil neuf : pas de fenêtre
  (`seasonReset` 1, `seasonWelcomeCoins` -1). Profil avec « Basile doré » : peau dorée (7) et maillot doré gardés.
  À savoir : la sauvegarde de l'éditeur de Thomas a `coinsBought` = 18 000 (achats d'essai) ; avec elle, la remise à
  zéro garde jusqu'à 18 000 pièces et affiche le texte « Tes … pièces achetées sont gardées » (non capturé ici).
- **Accueil : OK.** Plus d'engrenage, toucher le profil ouvre les réglages. Pastille « Record » sous le logo, sans
  toucher les lettres. Les tuiles ne bougent pas sur 6 captures à 0,5 s d'écart (animation du dessin non mesurée).
- **Barre du bas : OK** sur les 4 formats : légendes au-dessus de la barre d'accueil sur les formats hauts, l'onglet
  Accueil ne mord pas sur « JOUER » ; 16:9 inchangé.
- **Prix : OK, une correction.** Cartes lisibles jusqu'à « 4 000 » (Pirate) ; « 6 000 » non vu à l'écran (pas fait
  défiler). Objet épique violet, légendaire doré. Achat d'une coiffure (800) puis d'une couleur de cheveux (1 500) :
  20 000 → 19 200 → 17 700 sur les 4 formats.
  **Corrigé** : dans Mon Basile, le compteur de pièces débordait de sa pastille à partir de 10 000 (« 20 000 » mordait
  sur la pièce et sur le « + »). Pastille 250 → 300, texte 46 → 42 (`AvatarScreen.cs` et `screens_preview_basile.py`).
- **Passe de saison : OK.** Écran Saison « 0 / 150 XP » au premier palier ; après une partie à 9 000 points en
  « XP x2 » : palier 1, « 98 / 195 XP » (un seul palier gagné). `seasonXp` = 24 075 : « Tous les paliers atteints ! ».
- Remarques non corrigées : (1) la même partie à 9 000 points fait passer le **niveau du joueur** de 1 à 7
  (« +1900 XP ») ; (2) la fenêtre d'achat d'une couleur de cheveux s'intitule « Acheter Coiffure ? » ; (3) le message
  « … : à toi ! » recouvre le compteur de pièces de Mon Basile sur iPad pendant quelques secondes.
- Tests : Core 291/291, Duel 281/281, BasculePush 74/74, `Tools/CompileCheck` 0 erreur. Aperçu Mon Basile : mêmes
  « SERRÉ » de police que sur ce PC en T15 (« Basile doré », « Rousseur étoiles »), textes non touchés.

## Nouvelle icône et build iOS 2.0 refait (23 décembre 2026)

- Icône : `Assets/Bascule/Icone/icone_1024.png` = `docs/store/propositions/logo_officiel.png` (Basile de départ,
  t-shirt rouge, planche tenue à deux mains, fond turquoise), composée par `Tools/icone_v20.py`. Vérifiée dans
  l'export (`Icon-Store-1024.png`).
- Build iOS : version 2.0, build 10 (Codemagic numérote lui-même), **réussi, 0 erreur**, 99 s, 1 198 Mo.
- Export recopié dans `Documents\bacule-ios-git` et enregistré dans un commit **local, pas poussé**.
  `verif_publication.py --rapide` : 34/34.

## T17, T18, T19 — vestiaire 2.0, annonce de saison, niveaux ralentis (23 décembre 2026)

Unity 6000.0.85f2, code jusqu'à `6550626`, formats iPhone SE, Android 20:9, iPhone 6,7" et iPad. 0 erreur dans la Console sur
tous les scénarios. Tests : Core 294, Duel 281, BasculePush 74, CompileCheck 0 erreur.

### T17 — vestiaire 2.0 : OK, une correction
- Hauts : compteur « x / 71 », liste parcourue jusqu'en bas. Chemise à fleurs, Sweat léopard, Tee arc-en-ciel, Pull losanges
  achetés et portés, dessin net. Délai d'apparition : un haut jamais dessiné dans une couleur met environ 2 s à s'afficher la
  première fois (Sweat léopard en bleu : 2 s) ; ensuite c'est immédiat (moins de 0,25 s). Le « Sweat camo » est une pièce
  Premium (palier 9), non essayée ; la « Veste camo » (1 000) a été achetée et portée.
- Bas : Jean troué, Survêtement, Flammes (carte « Flammes », se gagne à 20 000 points), Short hawaïen, Kilt, Pantalon damier
  portés ; en partie les jambes plient correctement avec chacun (5 parties jouées).
- Chaussures : Chaussons lapin, Baskets ailées, Bottes fourrées, Santiags, sur le podium et en partie.
- Accessoires : Canard, Bois de renne, Oreilles de chien, Cerises, Pompons sur cheveux courts, longs et crâne rasé : bien
  posés partout ; les pompons changent de couleur.
- Détails : Arc-en-ciel, Bisou, Rayures de tigre, Supporter portés.
- Peau : 21 cartes, les teintes naturelles sont toutes « Porter » (gratuites), les 5 fantaisie affichent leur condition
  (Palier 30, Niv. 9, Niv. 16…).
- Noms : aucun nom ne déborde de sa carte sur les 4 formats.
- Machine à surprises : 136 lots, somme des chances 1,000, 40 tirages, 0 doublon. Boutique du jour : 0 erreur.
- **Corrigé** : dans la boutique du jour, une emote en vente s'affichait avec un carré blanc à la place de l'image
  (`ShopScreen.DailyShopSection`) ; c'est maintenant une étoile, comme sur le parcours de saison.
- Non corrigé : le compteur de pièces de Mon Basile déborde à 6 chiffres (« 200 000 »), cas hors jeu normal.

### T18 — annonce de saison : OK, une correction
- Ancien joueur (`avatarSeason` 0) : annonce en plein écran, une seule fois ; rien à la relance, rien pour un nouveau profil.
- Les trois Basile sont nets, 60 images/s, pire image 21 ms, aucun à-coup.
- 4 formats : titre, podium, trois lignes et deux boutons tiennent sans chevauchement.
- « Créer mon Basile » ouvre Mon Basile, « Plus tard » ferme et laisse l'accueil (cadeau du jour ensuite).
- `coinsBought` > 0 : troisième ligne « Tes 12 345 pièces achetées restent. »
- « Animations réduites » : tout est en place d'un coup, sans confettis.
- **Corrigé** : au lancement, l'entrée animée (titre, Basile un par un, confettis, lignes) se jouait derrière l'écran de
  chargement, donc l'annonce arrivait déjà installée. Elle attend maintenant que l'écran de chargement s'efface
  (`BootCurtain.Hiding`, `SeasonIntroScreen.Held`). Vérifié au film : le Basile du milieu, puis gauche, droite, puis les lignes.

### T19 — niveaux ralentis : OK
- Nouveau profil, partie à 9 000 points : « +294 XP », niveau 2 seulement, barre à peine entamée.
- Même partie en « XP x2 » : « +588 XP », niveau 2, 338 / 350 dans le profil (pas de niveau 3).
- Trois petites parties (1 200, 1 000, 1 500) : 113, puis 217, puis niveau 2 à la troisième (93 / 350).
- Passage au niveau 2 : +96 pièces, pastille « Niv. 2 +96 » jouée une seule fois.
- Non vu : le texte « x / y » de la barre de l'accueil (le cadeau du jour la recouvrait) ; les valeurs viennent du profil.

### Build
iOS 2.0, build 10 : Succeeded, 0 erreur, 99 s, 1 202 Mo. `verif_publication.py --rapide` : 34/34. Export enregistré dans
`bacule-ios-git` (commit local `8603b7a`), non poussé.

Captures : `captures/t17_accessoires.jpg`, `t17_bas_chaussures.jpg`, `t17_listes_se.jpg`, `t18_annonce_film.jpg`,
`t18_formats.jpg`, `t19_niveau.jpg`, `t19_fin_accueil.jpg`.

## T20 à T25 : arrivée et chute, gestes, classement, remise à zéro, mise à jour, profils (23 décembre 2026)

Joués dans l'éditeur, hors ligne (classements coupés pour ne rien envoyer). 0 erreur dans la Console.

### T20 — arrivée et chute de Basile : OK, deux corrections
- **Corrigé** : la moitié de la marche d'arrivée se jouait derrière l'écran de chargement ; elle l'attend maintenant.
- **Corrigé** : l'arrivée attendait 12 images fluides d'affilée, sans limite. Quand le jeu saccade (vu avec le film du
  pilote, possible sur un téléphone lent), Basile n'arrivait jamais et ses mains flottaient sur l'accueil. Attente limitée à
  1,5 s, mains rangées hors de l'écran (`GameSession.UpdateIntro`). Revérifié avec saccades et sans.
- Chute : assis, planche sur les genoux, tout reste à l'écran ; jupe et robe sans trou. « Revivre » le remet debout.
- « Animations réduites » : il reste debout, triste, la planche tombe à côté.
- À noter : iPhone SE sans « Revivre », sa tête dépasse entre la carte et « Rejouer » (assombrie). Au premier lancement
  du jour, le cadeau s'ouvre par-dessus l'arrivée.
- Non vérifié : une chute clairement à droite, un jean en position assise.
- **À surveiller** : un gel de 18 s vu une fois au lancement d'une partie juste après l'achat d'une robe, cause inconnue.
  Un gel semblable avait eu lieu en T17. Non reproduit en deux nouvelles parties. À observer sur téléphone.

### T21 — gestes : OK
- Glisser depuis le bord gauche : court = reste, long ou rapide = retour, sur Mon Basile, Boutique, Classement, Réglages,
  Missions, Saison ; ferme aussi roue, ligue, question d'achat. Contenu bien en place à la réouverture, aucun clic fantôme.
- Balayage de côté : onglets de Mon Basile et du Classement. Sans effet en partie et sur le coffre.
- Non essayé : fenêtre du cadeau, duel, machine à surprises, premier lancement, annonce de saison.

### T22 — vrai Basile au classement : OK pour ma ligne
- Ma ligne montre mon Basile et change avec lui. Non vérifié hors ligne : les autres joueurs et le podium.

### T23 — remise à zéro : OK
- Profil de `seasonReset` 1 (8 planches, quête finie, 240 parties) : 1 planche, quête à 0, cadeau au jour 1, niveau 1 ;
  record, victoires, amis, achats et pièces achetées gardés. Annonce rejouée une fois ; rien de refait à la relance.
- Non vérifié : « ligue sans attente », qui demande Internet.

### T24 — mise à jour obligatoire : OK
- 4 formats, retour et gestes sans effet dessus, « Continuer » après le deuxième essai, revient à la relance.
- En partie : rien, puis l'écran à la fin. En duel : rien, et il arrive en quittant le résultat (pas sur le résultat).
- Aperçu par 5 touches sur « Version » : OK.

### T25 — profil d'un joueur : OK hors ligne
- 4 formats : rien ne dépasse, 60 images/s, 5 profils à la suite sans mélange, mémoire stable (415 Mo).
- Ancien joueur : personnage en entier, pas de niveau. Niveau seul et « Niveau » + « Ton ami » : bien placés, avec une fiche
  simulée (action `fiche` du pilote), sur iPhone SE et Android.
- Non vérifié : la vraie fiche en ligne et l'essai à deux comptes (point 3).

### Tests et build
Core 297, Duel 281, BasculePush 74, tous réussis, avant la dernière correction de l'arrivée ; compilation iOS revérifiée après.
iOS 2.0 build 10 : Succeeded, 0 erreur ; `verif_publication.py --rapide` 34/34. Export en local (`3aa27e2`), non poussé.

Captures : `t20_arrivee.jpg`, `t21_gestes.jpg`, `t22_classement.jpg`, `t23_remise_a_zero.jpg`,
`t24_mise_a_jour_formats.jpg`, `t25_profils_formats.jpg`, `t25_niveau_ami_duel.jpg`.

## Builds 2.0 du 23 décembre 2026 (soir)

- **iOS** : export `8113109` de bacule-ios, Codemagic réussi, build 125 envoyé à App Store Connect (0 erreur, 1 avertissement : Xcode 27 exigé en avril 2027).
- **Android** : `Builds/fr.orpheex.bascule_52.aab` (2.0, versionCode 52, API 36, arm64), signé avec la même clé que le 51. Publié en test interne le 24/12/2026 à 0 h 13 (liste « Bascule Tester »), pas encore essayé sur un téléphone Android. Le test fermé (1.5, refusé le 18/11) et 15 modifications en attente d'examen restent à traiter.
- Unity est resté sur la plateforme Android : commande « ios » du pilote avant le prochain export iOS.

## Fiches 2.0 des magasins (24 décembre 2026) : brouillons, rien envoyé en examen

- **Apple** : version 2.0 créée et remplie (textes, notes d'examen, en-tête, 7 captures, build 125). L'image « Résultats de recherche » est encore l'ancienne. Publication automatique après approbation.
- **Achats Apple** : six approuvés ; `bascule.pass.s1` créé le 24/12 (non consommable, 2,99 €, 175 pays, identifiant Apple 6851410573), pas encore envoyé : l'ajouter à la version 2.0 au moment de l'envoi. Capture pour la vérification : `docs/store/achats/verification`.
- **Google** : fiches française et anglaise remplies (description, icône, image de présentation, 7 captures).
- **Achats Google** : les 7 produits sont créés et actifs depuis le 24/12 (voir plus bas).
- **Refus Google du 18/11** : « Utilisation abusive de l'appareil et du réseau », vulnérabilité de sécurité de l'ancienne version de Unity. Google demande de remplacer la version sur toutes les pistes : le test fermé contient encore la 1.5.
- **15 modifications en attente** : test fermé 1.5 et ses réglages, fiches française et anglaise, déclarations (contenu, 13 ans et plus, confidentialité, pubs, sécurité des données, santé), jeu sur PC, catégorie Arcade.

## T26 à T28 (24 décembre 2026)

### T26 Notifications : OK après correction
- Rien sur l'écran de fin en solo ; « Nouvel objet » s'affiche à l'accueil, devant l'écran, sous la barre du haut. Classement, retour et balayage de la notification : OK. En partie, le message est sous le score.
- **Corrigé** : quand la partie faisait passer un palier de saison, la ligne dorée « Récompense de saison à récupérer ! » n'apparaissait pas sur l'écran de fin. Il lisait le profil d'avant la partie (rien n'est enregistré tant que « Revivre » est proposé). Il lit maintenant `GameApp.ProfileAfterRun`.

### T27 Plus de pub imposée : OK
- 12 parties solo, aucune pub entre les parties, 0 erreur. Bannière en partie, absente avec « Sans pub ». « Marre des pubs ? » proposé une fois.
- Non vérifié : la ligne de diagnostic sur iPhone, les vidéos choisies.
- À relire : « Joue sans aucune pub imposée » vend surtout, désormais, la disparition de la bannière.

### T28 Bouton de tri de Mon Basile : OK sur les 4 formats, une correction
- Style, Acquis, Rareté, Prix : ordres justes, noms lisibles, bouton au bout de la ligne sans toucher les sous-onglets. Absent de Visage, Planche, Emotes. Tri gardé d'un onglet à l'autre et après relance.
- **Corrigé** : essayer ou acheter une pièce longue à dessiner figeait l'écran 5 à 6 s dans l'éditeur (dessinée une seconde fois sur le fil principal après 4 s d'attente). Secours repoussé à 15 s ; pire à-coup après achat : 0,25 s. L'attente de l'onglet Emotes part de son ouverture ; juste après un changement de tenue, il montre des étoiles pendant quelques secondes.
- Comportement laissé tel quel : la pièce achetée reste à sa place, portée ; la liste se retrie à la prochaine ouverture de l'onglet.

Captures : `t26_recompense_saison.jpg`, `t28_tri_formats.jpg`.

### Achats Google Play
Sept produits ponctuels créés et activés, prix France TTC vérifiés : pass.s1 2,99 €, starter 3,99 €, removeads 2,99 €, coins.small 0,99 €, coins.medium 2,99 €, coins.large 6,99 €, legends 4,99 €. Google ajoute la TVA au prix saisi : saisir le prix hors taxe. Icônes sans texte : `python Tools/icones_play.py`, dans `docs/store/achats/google`. Achat pas encore essayé sur un téléphone.

### Tests et build
Core 299, Duel 281, tous réussis ; compilation iOS 0 erreur. iOS 2.0 (build 10) : Succeeded, 0 erreur, poussé sur bacule-ios (`27f109c`), Codemagic réussi : build 126 disponible dans TestFlight le 24/12. Le fichier Android 52 ne contient pas ces changements : en refaire un (53).

## Fiches corrigées, « plus de pub imposée » (24 décembre 2026) : brouillons, rien envoyé en examen

- **Apple** : build 126 dans la version 2.0 ; phrase sur les publicités corrigée dans la description et dans les notes d'examen.
- **Achat Apple `bascule.removeads`** : description « Plus aucune pub imposée ni bannière », à l'état « Finaliser avant soumission » : l'envoyer avec la 2.0 et `bascule.pass.s1`.
- **Google** : même correction dans les fiches française et anglaise, enregistrées en brouillon. L'achat était déjà juste.
- **Reste** : la page `docs/site/bascule/confidentialite.html` (en ligne sur orpheex.fr) parle encore de pubs plein écran entre deux parties ; à corriger à la sortie de la 2.0, la version publique actuelle en montre encore.

## T28, nouveau tri par prix (points 1 et 5) : OK, un figement corrigé

- **Point 1** : ordre relevé à l'écran et comparé aux prix du catalogue pour les 8 listes (Coiffure, Barbe, Haut, Bas, Chaussures, Chapeau, Lunettes, Détails) et les 4 tris : identique partout. En « prix » : offertes, du moins cher au plus cher, puis ce qui se gagne ; les pièces achetées restent à la place de leur prix.
- **Point 5** : Casquette (400) achetée en tri « prix » : 3e sur 46 avant, après, et après réouverture de l'onglet. Lunettes Carrées en tri « acquis » : 4e puis 3e, à la réouverture de l'onglet seulement (la liste ne bouge pas sous le doigt). 0 erreur.
- **Corrigé** : 8 s après l'achat, l'écran se figeait 13 s (tête redessinée sur le fil principal par `GameApp.TickPendingLook`, alors qu'elle se dessinait déjà en arrière-plan). Il attend maintenant la fin du dessin en cours (secours à 60 s). Revérifié : chapeau, kilt puis partie lancée aussitôt, pire à-coup 0,63 s. Cause probable du blocage de 18 s vu pendant T20 à T25 (non prouvé). Une partie lancée juste après un achat commence avec l'ancienne tenue, qui change dès que la nouvelle est prête.
- Build 126 et fichier Android 52 ne contiennent ni ce tri, ni cette correction. Aucun build refait (demande de Thomas).

Capture : `t28_tri_prix.jpg`.

## P1, builds 2.0 iPhone et Android (25 décembre 2026)

Les deux builds viennent du même commit du jeu, `ca80436` (tri par prix, plus de figement après un achat).

- **Tests** : Core 299, Duel 281, module serveur 74, tous réussis.
- **iPhone** : export sans erreur, `verif_publication.py` 34/34 sur le nouvel export, poussé sur bacule-ios (`d466b0e`), Codemagic réussi : **build 127** disponible dans TestFlight, ajouté au groupe interne « Bascule » et au groupe externe « Basculooo » (déjà approuvé par Apple, aucune vérification demandée).
- **Android** : `fr.orpheex.bascule_53.aab` (version 2.0, code 53). Même signature que les 51 et 52, mêmes autorisations et même configuration des services en ligne que le 52.
- **Panne TestFlight** : une seule, sur la **1.5 (build 121)**, testeur interne. Aucune panne sur les builds 2.0 (124, 125, 126). Apple ne donne ni l'appareil exact (trois sont enregistrés) ni le rapport : cause inconnue.
- **Fiche Apple 2.0** : build 127 à la place du 126. Brouillon d'envoi créé avec la 2.0 (127), `bascule.pass.s1` et `bascule.removeads`. **Pas envoyé en examen.**
- **Google** : release « 2.0 (53) » en brouillon dans le test interne (nom et notes remplis), en attente du dépôt du fichier par Thomas. Test fermé pas encore préparé : il attend ce fichier.
- **Reste** : tests sur iPhone (« L'essentiel pour la 2.0 »), puis accord de Thomas avant l'envoi en examen chez Apple et Google.
- **Aperçus Apple refaits pour la Saison 1** (demande de Thomas) : image « Résultats de recherche » (c'était encore l'ancienne) et en-tête, avec les personnages de la saison. Les 7 captures étaient déjà celles de la 2.0, dans toutes les tailles d'iPhone.
- **Envoyé en vérification chez Apple le 25 décembre 2026 à 20 h 43**, sur demande de Thomas : 2.0 (127), `bascule.pass.s1` et `bascule.removeads`. État : « En attente de vérification ». Publication automatique après approbation. Thomas a confirmé juste après avoir testé le build 127 sur son iPhone.

## Android 53 dans la Play Console (29 décembre 2026)

- Fichier 53 (2.0) déposé par Thomas, publié en test interne à 22 h 29 (liste « Bascule Tester », 3 personnes).
- 53 enregistrée dans le test fermé à la place de la 1.5 (51) refusée, notes en français et en anglais, France, déploiement 100 %. Rien n'est envoyé en examen : 15 modifications attendent l'accord de Thomas.
- Pour demander la production, Google veut 12 testeurs inscrits au test fermé pendant 14 jours. Compteur à 0.
- À régler avant l'examen : la page de confidentialité en ligne date du 6 novembre et parle de pubs non personnalisées par Unity Ads seul. La bonne version est `docs/site/bascule/confidentialite.html`.
- Fait le 29 décembre au soir : page https://orpheex.fr/bascule/confidentialite mise à jour (LevelPlay et ses régies, choix des pubs personnalisées, profil public, notifications, 13 ans et plus). La source est la page du site, `Documents/Orphee-X/site/bascule/confidentialite.html` ; `docs/site/bascule/confidentialite.html` est un modèle plus ancien, ne pas le copier par-dessus.
- **Déclarations Google corrigées le 30 décembre 2026** (accord de Thomas), d'après les pages d'AdMob et d'Unity Ads sur la sécurité des données (LevelPlay et AppLovin : pages non trouvées) :
  - Identifiant publicitaire : ajout de « Publicité ou marketing » et « Prévention des fraudes ».
  - Sécurité des données, recueillies et partagées : ID utilisateur, historique des achats, position approximative (adresse IP), plantages, diagnostics, interactions, autres actions, ID de l'appareil. Recueillies seulement : pseudo (« Nom », facultatif), autres données de performance. L'ID utilisateur était déclaré « éphémère » : corrigé.
  - Suppression des données : Oui, lien vers la page de confidentialité.
- **15 modifications envoyées à Google pour examen le 30 décembre 2026** (test fermé 2.0 (53), fiches, déclarations). Google annonce sept jours en général. La publication gérée est désactivée : le test fermé s'ouvre tout seul après acceptation.
