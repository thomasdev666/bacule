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
