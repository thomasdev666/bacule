# Audit Bascule : gameplay

Audit en lecture seule (aucun fichier du dépôt modifié, aucun build ni test lancé). Chemins relatifs à `/home/user/bacule`. `GS` = `Assets/Bascule/Scripts/Runtime/Game/GameSession.cs`, `Core/` = `Assets/Bascule/Scripts/Core/`, `UI/` = `Assets/Bascule/Scripts/Runtime/UI/`.

**Deux niveaux de preuve, à ne pas confondre :**
- **[code]** : lu dans le code, certain.
- **[simulation]** : tiré de `Tools/sim_out/parties.json` (400 parties jouées par les joueurs automatiques du projet, physique approchée pymunk, 5 niveaux d'adresse, fichier du 20 décembre). Ce ne sont pas de vrais joueurs. Je n'ai rien relancé : j'ai seulement lu ce fichier. Les vrais chiffres viendront de `Tools/stats_report.py`.

Je n'ai pas pu jouer au jeu ni l'entendre : tout ce qui touche au ressenti réel (dosage des secousses, musique) est déduit du code.

---

## 1. Ce qui est déjà bon

- **Boucle claire et lisible en une phrase** : viser, lâcher, fusionner, tenir. Règles en C# pur, testées, déterministes par graine (`Core/SpawnSequence.cs`, `GameRng`).
- **Tension bien construite** : musique à deux couches, tempo et battement de cœur calés sur le danger (`GameApp.UpdateMusic`, 3260), voile rouge, sueur, humeurs de Basile, niveau à bulle.
- **Garde-fous d'équité intelligents** : le 128 ne fait pas perdre sur un exploit (`GiveCalm`, GS:1100), renfort après un 128 sans décaler la suite (GS:982), premières rafales qui ne font jamais perdre (`Core/Wind.cs`, `Gentle`), rebords de planche.
- **Moments forts déjà mis en scène** : bannière du 64 et du 128, néon des combos, paliers de 1 000, record battu en cours de partie, chute au ralenti avec les « derniers mots », photo de la chute pour la carte.
- **Première partie soignée** : ouverture scriptée qui fait fusionner tout de suite (`spawn.firstGameOpening`), main animée, pas d'écran avant de jouer.
- **Duel 1.7** : écran partagé, « LÉA VA LÂCHER ! », dernier poids, fantômes, 60 scénarios de test réseau.
- **Méta riche** : missions, défi du jour, événement de la semaine, saison, ligue, coffres, quête du débutant.

---

## 2. Constats

### P0 : bloquant

#### P0-1. En duel (et en duel classé), ne rien poser ne peut pas faire perdre : on gagne en attendant
- **Preuve [code]**
  - Aucun lâcher forcé : `GS.HandleAim` (808-825) attend le doigt sans limite de temps. Recherche de « inactif / auto-drop / anti-jeu » dans `Scripts`, `Tests`, `docs/LIGUES.md` : rien.
  - Le vent seul ne fait jamais perdre : `duel.gustMaxPeakRatio: 0.92` et `gustStrengthMax: 0.64` (`bascule_tuning.json`), plafond appliqué dans `Core/Wind.cs` `UpdateScripted` (207). Planche vide, amortissement 0,5 : dépassement d'environ 16 %, soit 0,74 de l'angle max au pire.
  - Le score ne compte que si personne ne tombe : `DuelRules.Decide` (`Core/Duel.cs`), `if (myFall == null) return DuelOutcome.Win;`.
  - En classé, cette victoire rapporte les points pleins : `League.Points` (`Core/League.cs:114`) ne filtre que l'abandon éclair (`HollowWin`). Contre un fantôme : +10 par victoire.
- **Effet joueur** : la meilleure tactique est de poser deux poids au centre puis d'attendre que l'autre (qui joue vraiment, planche de plus en plus sensible : ×1,75 à 170 s) tombe. Contre un fantôme tombé avant 3 minutes, un téléphone posé sur la table gagne. Le classement de la ligue peut se remplir sans jouer, et le duel entre amis récompense celui qui ne joue pas. À l'inverse, le bandeau « TU MÈNES +64 » (1.7) laisse croire que le score compte.
- **Correction proposée** (duel seulement, aucun effet sur les scores solo)
  1. **Sablier de pose** : en mode Duel, le poids tenu tombe tout seul au bout de N secondes (5 s par exemple, anneau autour du poids les 2 dernières). `GS.HandleAim` + un champ `duel.holdSeconds` dans `Core/Duel.cs` (`DuelTuning`) et le tuning. Les fantômes enregistrés ne sont pas touchés (ils rejouent leurs photos).
  2. **Garde-fou de ligue** : dans `League.Points`, une victoire avec moins de X poids posés ou un score nul vaut les points d'une défaite (même esprit que `HollowWin`).
  3. Nouveaux scénarios dans `Tests/Bascule.Duel.Tests` (« le joueur qui ne pose rien ne gagne pas »), comme l'exige CLAUDE.md.
- **Effort** : M. **Risque** : moyen (règle de duel modifiée : à annoncer ; fantômes enregistrés avant le changement à garder jouables). **Score solo** : inchangé.

---

### P1 : fort impact

#### P1-1. Sur iPhone, aucune vibration sauf à la chute
- **Preuve [code]** : `Services/FeedbackServices.cs:143-180`. `Light()` et `Medium()` appellent `Vibrate(..., false)` ; sous `UNITY_IOS` : `if (strong) Handheld.Vibrate();`. Seul `Heavy()` vibre, avec le long bourdonnement système. Aucun plugin haptique dans `Assets/Plugins/iOS` (seulement Share, Store, Tracking).
- **Effet joueur** : sur la plateforme principale, les atterrissages (GS:906), fusions (1122), combos (1138), sauvetages (748), rafales (964, 969), 128 (1110), record (1340) et tous les boutons (`Ui.Click`) sont muets dans la main. C'est le retour le moins cher et le plus « physique » d'un jeu de poids.
- **Correction** : petit plugin `Assets/Plugins/iOS/BasculeHaptics.mm` (UIImpactFeedbackGenerator léger / moyen / lourd / rigide, UINotificationFeedbackGenerator pour succès et échec, `prepare()` au début de partie), appelé depuis `HapticsService`. Ensuite graduer : atterrissage selon la valeur, fusion selon le rang, « tic » de plus en plus serré quand le danger dépasse 0,8. Apple recommande de réserver les vibrations aux moments qui comptent et de laisser un réglage pour les couper (déjà présent : `Enabled`).
- **Effort** : M (plugin + essai sur iPhone). **Risque** : faible. **Score** : inchangé.

#### P1-2. La jauge « prochaine récompense » du HUD est morte depuis la saison
- **Preuve [code]** : `UI/Screens.cs:934-945` (`UpdateProgress`) lit `HeadCatalog.NextScoreHead(App.Profile.unlockedHeads)`. Or depuis la saison 1 (`GameApp.Awake` : `SeasonPath.Start`), `Progress.ApplyRun` ne donne plus de têtes (`Core/Profile.cs:442-447`, « Saison : plus de têtes ») : `unlockedHeads` ne change plus. La jauge vise donc toujours la même tête (la plus basse non possédée), se remplit dès ce score à chaque partie, affiche le portrait « débloqué », et rien n'est donné. L'écran de fin, lui, a été adapté (`ShowNextGoal` → `ShowSeasonGoal`, 1428).
- **Effet joueur** : la seule promesse visible pendant la partie est fausse, et le milieu de partie n'a plus d'objectif court.
- **Correction** : dans `UpdateProgress`, si `avatarSeason >= 1`, viser le prochain but réel dans cet ordre : record personnel s'il est à portée, sinon prochaine pièce d'avatar au score (`ItemUnlock.Score` : 2 500, 4 000, 5 000, 10 000 dans `Core/Avatar.cs`), sinon prochain monde (`Difficulty.ThemeScores`). Mettre à jour l'aperçu correspondant (`Tools/scene_preview.py`).
- **Effort** : S à M. **Risque** : faible.

#### P1-3. Près de la moitié des défis du jour sont irréalisables d'après la simulation du projet
- **Preuve [code + simulation]** : `Core/Profile.cs:497-560`, 28 défis. Part des 400 parties simulées qui les réussissent :
  - **0 %** pour les 9 défis « sans perdre un poids » (`clean_*`, `drops_clean`) : aucune partie simulée ne finit avec 0 poids tombé (minimum 2, médiane 16) ;
  - `gust 2` 0 %, `hold 240` 2 %, `balloon 2` 2 %, `drops 150` 3 % ;
  - à l'autre bout : `combo 4` 78 %, `value_combo 64/4` 74 %.
  - Même problème pour la mission `CleanScore` (`Core/Economy.cs:479` et 521 : il faut `LostWeights == 0` sur toute la partie).
- **Effet joueur** : un jour sur deux, le défi (150 pièces, mis en avant sur l'accueil et dans le HUD avec une barre qui passe au rouge « raté » au premier poids tombé) est hors de portée ; les autres jours il est donné. Un défi jugé impossible fait décrocher du rendez-vous quotidien.
- **Réserve** : les joueurs automatiques ne cherchent pas à éviter les chutes de poids et la physique est approchée. À confirmer avec les statistiques réelles, mais l'écart est trop grand pour être du bruit.
- **Correction** : (1) recalibrer chaque défi pour viser 15 à 35 % de réussite par partie d'un joueur moyen ; (2) remplacer « aucun poids tombé » par « au plus N » ou « aucun poids de 8 ou plus tombé » ; (3) ajouter un test dans `Tests/Bascule.Core.Tests` qui rejoue `parties.json` et refuse un défi sous 3 % ou au-dessus de 80 % ; (4) ajouter un compteur anonyme « défi réussi » (`StatsProtocol`) pour régler sur le réel. L'ordre des 28 défis ne doit pas changer (commentaire du fichier).
- **Effort** : M. **Risque** : faible. **Score** : inchangé (récompenses seulement).

#### P1-4. L'adresse paie peu : bien jouer et mal jouer donnent presque le même score
- **Preuve [simulation]** : score médian par niveau d'adresse : 0,1 → 2 171 ; 0,3 → 2 298 ; 0,5 → 2 299 ; 0,7 → 2 599 ; 0,9 → 3 051. Le joueur le plus maladroit (lâchers au hasard un tiers du temps, visée très bruitée) fait 71 % du score du meilleur ; les durées sont les mêmes (110 à 135 s). `docs/DECISIONS.md` notait déjà « 1,7 fois plus longtemps que le hasard ».
- **Preuve [code]** : le score est une pure endurance : points = valeur créée × 3 × combo (`Core/ScoreKeeper.cs`), sans aucun bonus de prise de risque. La seule décision payante est la cascade (combo remis à zéro à chaque lâcher, `OnDrop`) et le 128 (+600). Le couple ne dépend que de la position horizontale (GS:1040) : jouer au centre est toujours le meilleur choix. La partie se joue en fait sur le 64 : il pèse 34 (`64^0.85`) pour un couple de défaite de 11,9, donc seul il doit rester à moins de 1,15 unité du centre alors qu'il fait 1,75 de large ; 94 % des parties simulées fabriquent un 64, 32 % un 128.
- **Effet joueur** : peu de sentiment de progresser, records dus à la suite tirée plus qu'aux choix, duel décidé par la chance. C'est la limite de fond pour « des mécanismes intéressants ».
- **Correction sans toucher au score** (voir section 4 pour le détail) :
  - enseigner la stratégie qui existe (levier, cascade préparée, « garde tes 64 au centre ») : conseils contextuels après les parties 3 à 10 ;
  - rendre la préparation lisible : halo sur les poids de même valeur que le poids tenu ;
  - récompenser le beau jeu en **étoiles de style** (pièces, XP de saison), jamais en points : C-1.
- **Toute modification du barème** (bonus de risque, combo entre lâchers…) rendrait les scores non comparables avec le classement actuel : à réserver à un mode à part (C-3).
- **Effort** : M (pédagogie + halo), L (style). **Risque** : faible tant que le barème ne bouge pas.

#### P1-5. Une grande partie du contenu de jeu est après le score de la plupart des parties
- **Preuve [code]** : vent à partir de 5 000 (`wind.startScore`), sensibilité à partir de 4 000 (`plank.sensitivityFromScore`), mondes jusqu'à 15 000 (`Difficulty.ThemeScores`, Core/ScoreKeeper.cs:143) ; missions de vent seulement si record ≥ 6 500 (`Core/Economy.cs:446`).
- **Preuve [simulation]** : 19 % des parties atteignent 5 000, 8 % 6 000. `docs/RAPPORT.md` donnait une médiane de 1 350 avec l'ancien réglage. Avant 4 000 points, la seule chose qui change est le tirage des poids (paliers aux lâchers 15, 40 et 90).
- **Effet joueur** : pour la majorité, toutes les parties se ressemblent : pas d'événement, pas de surprise. La moitié des 14 mondes n'est presque jamais vue.
- **Correction** : ne pas avancer le vent (cela durcirait le jeu et fausserait les scores). Ajouter de la variété **sans effet sur la planche** : C-2 (passeport des mondes, annonce d'entrée dans un monde, visiteurs décoratifs) et de la variété **dans un mode séparé** : C-3.
- **Effort** : M. **Risque** : faible.

#### P1-6. Rejouer après une chute prend au moins 5 secondes, sans pouvoir passer
- **Preuve [code]** : `BeginLose` (GS:1236) `_loseTimer = 2.2f`, décompté en temps ralenti (`_slowMo = 1.4f`, timeScale 0,35) : environ 3 s réelles avant l'écran de fin ; aucun toucher n'est lu en état `Losing`. Puis `StartRun` : arrivée de Basile `ArriveSeconds = 1.6f` + `_cooldown = 0.35f` (GS:421, 445). S'y ajoutent l'attente de la barre d'XP et, toutes les 3 parties, le coffre obligatoire avant de rejouer (`GameApp.Replay`, 1737).
- **Effet joueur** : le « encore une » est freiné. Sur des sessions de 2 parties (constat de `docs/RAPPORT_1_3.md`), c'est le moment où l'on ferme le jeu.
- **Correction** : (1) un toucher après 0,8 s de chute passe à l'écran de fin (`GS.Update`, cas `Losing`) ; (2) en « Rejouer », arrivée raccourcie à 0,7 s (garder 1,6 s pour la première partie du lancement et le duel, dont le compte à rebours dépend) ; (3) bouton Rejouer actif tout de suite.
- **Effort** : S. **Risque** : faible (vérifier que la photo de la chute, prise à 0,3 s, reste faite). **Score** : inchangé.

#### P1-7. On ne sait pas pourquoi on a perdu
- **Preuve [code]** : les « derniers mots » sont tirés au hasard (`GS:1250`, `UnityEngine.Random.Range(0, LastWords)`), dont « C'était le vent ! » (`Core/Loc.cs:227`) même sans vent. L'écran de fin (`UI/Screens.cs:1158-1195`) donne titre, score, record, sauvetage ou combo : rien sur la cause. Pourtant `_lossSnapshot` (GS:1234) contient tout : poids, positions, angle.
- **Effet joueur** : pas d'apprentissage d'une partie à l'autre ; la défaite paraît arbitraire. Les jeux de fusion à physique tiennent parce qu'on peut pointer l'erreur précise.
- **Correction** : au moment de `BeginLose`, calculer le poids qui pèse le plus du côté tombé (même calcul que `Revive`, GS:543-547) et s'il y avait du vent. (1) Derniers mots choisis selon la cause (« Ce 64 était trop au bord ! », « Le vent m'a eu ! », « Trop d'un seul côté ! ») ; (2) ce poids clignote pendant le ralenti ; (3) une ligne « Conseil » sur l'écran de fin pendant les 10 premières parties. Nouveaux textes dans `Core/Loc.cs`.
- **Effort** : M. **Risque** : faible.

#### P1-8. Les poids tombés : retour négatif répété, toujours à pleine force
- **Preuve [code]** : chaque poids tombé déclenche texte « Perdu ! », `Shake(0.35f)`, son, vibration moyenne et sursaut de Basile (GS:1211-1225), que ce soit un 1 ou un 32.
- **Preuve [simulation]** : médiane de 16 poids tombés par partie (un toutes les 7 secondes environ), surtout des petits.
- **Conséquence visible** : le titre « Mains de beurre » (`Core/Brag.cs:57`, dès 5 poids tombés) sort dans 55 % des parties simulées, « Roi du combo » dans 31 %, « Funambule » dans 11 % ; les 8 autres titres se partagent 2 %. Le titre affiché en fin de partie et sur la carte de partage est donc presque toujours le même, et il est moqueur.
- **Correction** : graduer le retour avec la valeur (un 1 ou un 2 : petit « plouf », pas de secousse ni de vibration ; à partir de 8 : l'effet actuel). Revoir l'ordre et les seuils des titres (par exemple « Mains de beurre » si plus de 30 % des poids posés sont tombés) et ajouter un test de répartition sur `parties.json`. La pénalité de points ne bouge pas.
- **Effort** : S. **Risque** : faible. **Score** : inchangé.

#### P1-9. Duel : aucune interaction entre les deux joueurs, pas de réactions, pas de série
- **Preuve [code]** : les messages réseau se limitent à Hello, Start, Snapshot, Fell, Finished, Rematch, Leave (`Core/Duel.cs`, `DuelMsg`). Aucune réaction prédéfinie (recherche « emote / réaction » : rien). L'écran de résultat montre le bilan général (`duel_record`, victoires / duels) mais pas le score de la série contre cet ami. En classé, « Revanche » relance une recherche (`GameApp.DuelRematchOrRanked`, 1107).
- **Effet joueur** : deux parties solo côte à côte. Ce qui fait parler entre amis (chambrer, « belle », série) manque.
- **Correction** : C-4 (réactions prédéfinies, série entre amis) et C-5 (montgolfière envoyée chez l'adversaire).
- **Effort** : M à L. **Risque** : moyen (protocole : garder la compatibilité avec les anciennes versions, comme pour `Hello.Avatar`).

---

### P2 : finition

#### P2-1. Le sauvetage est fêté trop tard, et le ralenti décale l'horloge du duel
- **Preuve [code]** : `NearMissTracker` ne valide le sauvetage que lorsque le danger redescend sous 0,5 (`Core/ScoreKeeper.cs`, `_safeRatio`) ; « OUF ! » et ralenti partent à ce moment-là (GS:742-749), parfois plusieurs secondes après la frayeur. Pendant les 0,9 s de grâce au-delà de la limite (`loseGraceSeconds`), rien n'indique le temps restant.
- **Duel** : ce ralenti agit aussi en duel. `_runTime` avance en temps ralenti (GS:921) et sert d'heure de chute envoyée à l'adversaire (`DuelController.OnLocalLoseStarted`, 774). Chaque sauvetage retarde mon horloge d'environ 0,3 s, autant que `tieWindowSeconds` (0,3) : avec deux sauvetages de plus que l'adversaire et deux chutes à moins d'une demi-seconde, l'ordre peut s'inverser ; mes rafales et ma fin des 3 minutes arrivent aussi plus tard. Je ne l'ai pas reproduit : à confirmer par un scénario dans `Tests/Bascule.Duel.Tests` (un test existe déjà pour les fantômes, `GhostStaysInSyncThroughSlowMotion`).
- **Correction** : pas de ralenti de sauvetage en mode Duel (une ligne dans `NewNearMiss`). En solo : anneau qui se vide autour de Basile pendant la grâce, et « OUF ! » dès que la planche repasse sous la limite en revenant ; ne pas changer `_safeRatio` (il compte les sauvetages des missions).
- **Effort** : S. **Risque** : faible.

#### P2-2. La visée donne peu d'information
- **Preuve [code]** : un trait vertical blanc de 0,05 de large (GS:798-800), arrêté à la hauteur du pivot ; aucun repère du centre, aucune mise en avant des poids de même valeur.
- **Correction** : halo sur les poids identiques au poids tenu ; petit repère du centre sur la planche ; trait arrêté sur le premier obstacle. Un aperçu de la bascule à venir rendrait le jeu plus facile : à ne pas faire sans décision (scores).
- **Effort** : S à M. **Risque** : faible ; le halo aide un peu (information, pas mécanique).

#### P2-3. Le combo n'a pas d'affichage permanent, et lâcher vite le casse
- **Preuve [code]** : le multiplicateur n'apparaît que dans un texte flottant (GS:1131) ; `ScoreKeeper.OnDrop` remet la chaîne à zéro dès le lâcher suivant (GS:864), même si la cascade n'est pas finie (délai minimal 0,45 s). Le tutoriel ne dit pas comment faire un combo.
- **Correction** : pastille « ×2 » près du score avec un anneau de 1,2 s ; conseil « Prépare un escalier 2-4-8 : une seule fusion déclenche les autres ». Changer la règle du lâcher toucherait le score : ne pas le faire.
- **Effort** : S.

#### P2-4. Caméra : seulement des secousses
- **Preuve [code]** : `Effects.LateUpdate` (Game/Effects.cs:230-243) : décalage aléatoire à chaque image, pas de zoom, pas d'arrêt sur image.
- **Correction** : arrêt de 60 à 90 ms sur les fusions de 32 et plus et sur le 128 (les repères du métier donnent 60 à 120 ms, au-delà cela paraît saccadé) ; très léger zoom avant (2 à 3 %) quand le danger dépasse 0,85 ; secousse dirigée du côté de l'impact. Respecter « Animations réduites ». En duel, pas d'arrêt du temps (voir P2-1).
- **Effort** : S à M.

#### P2-5. Les mondes changent sans rien dire
- **Preuve [code]** : GS:1332 « Le décor change en fondu, sans message ». Aucun suivi des mondes vus dans `Profile`.
- **Correction** : C-2.

#### P2-6. L'approche du record n'est pas mise en scène
- **Preuve [code]** : la ligne « Record » suit le score (`UI/Screens.cs:870`) ; l'annonce n'arrive qu'une fois le record battu (GS:1334).
- **Correction** : à 90 % du record, la ligne passe à « Record dans 240 » et pulse ; même traitement pour l'objectif de la partie.
- **Effort** : S.

#### P2-7. Seconde chance et classement du jour
- **Preuve [code]** : `CanRevive` n'exclut que le duel (GS:514) ; après une vidéo, la partie repart planche à plat avec les poids gênants retirés, et le score final est envoyé aux classements Monde et Jour (`GameApp.OnRunEnded`, « le meilleur des deux est gardé »).
- **Effet** : sur une même graine (défi du jour), un score avec vidéo et un score sans ne sont pas comparables.
- **Correction possible** : au défi du jour, envoyer au classement le score d'avant la seconde chance, ou marquer les scores « avec seconde chance ». **Cela change la règle d'un classement existant : décision du propriétaire.**
- **Effort** : S. **Risque** : moyen.

#### P2-8. Tutoriel : il manque trois idées
- **Preuve [code]** : étapes Viser, Fusionner, Bravo, « Ça penche » (`UI/Screens.cs:460`, 653-700). Rien sur le levier (plus loin du centre = plus de bascule), sur le danger du 64, sur la cascade.
- **Correction** : trois conseils contextuels, une fois chacun, sur les parties 2 à 6 : premier poids de 16 ou plus posé loin du centre, premier 64, première occasion d'escalier.
- **Effort** : S.

#### P2-9. Commentaire de réglage périmé
- `bascule_tuning.json`, `plank._aide` : « Couple de défaite environ 11,9 : un 16 aux trois quarts de la planche ». Avec `torqueExponent: 0.85`, un 16 pèse 10,6 et ne fait jamais perdre seul ; c'est un 32 à 63 % du bout. À corriger pour ne pas régler sur une fausse idée.

---

## 3. Recherche : ce que font les meilleurs jeux casual de fusion, de physique et d'adresse

- **Rétention** : médianes 2025 autour de 22 % au jour 1 et 4 % au jour 7 ; le haut du panier vers 40 % et 12 %. Les jeux « hybrides » (boucle simple + progression) tiennent mieux que les purs hyper-casual, et le conseil dominant est d'optimiser le jour 7, pas le jour 1. Si la valeur du jeu n'est pas claire dans les 5 à 15 premières minutes, le joueur part.
- **Quasi-échec** : l'étude de référence sur un jeu casual montre que frôler la réussite donne la plus forte envie de rejouer, mais aussi la plus forte frustration. D'autres études ne retrouvent pas l'effet. À retenir pour Bascule : fêter le sauvetage (réussite) plutôt que fabriquer de faux « presque », surtout avec un public jeune.
- **Fusion à physique** : ce qui marche, c'est le mélange ordre / chaos (une petite imprécision change tout), les réactions en chaîne, la pression qui monte quand la place manque, et des défaites que l'on peut attribuer à un moment précis.
- **Sensations** : superposer plusieurs retours sur un même choc (secousse, arrêt bref, éclair, particules, chiffre), doser la secousse de façon non linéaire, ne pas en abuser ; le « jus » doit toujours illustrer la mécanique centrale.
- **Vibrations** : rares, subtiles, synchronisées avec le son, désactivables.

Ce que Bascule a déjà : chaînes, tension sonore, superposition d'effets. Ce qui lui manque par rapport à ces repères : vibrations sur iPhone, cause de défaite lisible, variété avant 5 000 points, boucle de relance courte, décisions à risque.

---

## 4. Nouveaux mécanismes (sans casser l'équité ni le classement)

Pour chacun : effet sur le score solo existant.

#### C-1. Étoiles de style (score : **inchangé**)
Chaque partie note le « beau jeu » sur 3 étoiles, à partir de chiffres déjà mesurés (`RunStats`) : cascade de 4 ou plus, sauvetage à 90 % ou plus, 64 fabriqué sans perdre de poids de 8 ou plus, rafale traversée. Les étoiles donnent des pièces et de l'XP de saison, jamais de points. Elles donnent une raison de jouer autrement que « tout au centre », et un deuxième chiffre à comparer entre amis sur la carte de partage. Fichiers : nouveau `Core/Style.cs`, `EconomyRun.Apply`, écran de fin, `Core/Brag.cs`, `Tools/player_sim.py` (économie à resynchroniser). Effort L.

#### C-2. Passeport des mondes et vie du décor (score : **inchangé**)
- Tampon à la première entrée dans chaque monde (14 + variantes), page « Passeport » dans la collection, petite récompense de style par tampon ; bandeau discret « La Plage ! » à l'entrée.
- La jauge du HUD (P1-2) peut viser « prochain monde dans 320 ».
- Visiteurs purement décoratifs selon le monde (mouette qui se pose sur le bout de la planche et s'envole quand elle penche, crabe, luciole) : aucun effet sur la physique.
Fichiers : `Profile` (liste des mondes vus), GS:1326, `Backdrop`, `ArtCatalog` + ArtPack pour les nouveaux dessins. Effort M à L.

#### C-3. « Partie à thème » du jour, dans un mode à part (score solo : **inchangé si classement séparé**)
Les maquettes `docs/idees/idee_mode_du_jour.png` et `idee_poids_speciaux.png` existent mais rien n'est codé (`GameMode` n'a que `Infinite, Daily, Duel`). Proposition : une règle par jour de la semaine, par exemple « Gros poids » (tirage décalé d'un cran), « Planche courte », « Vent taquin » (rafales douces dès le début), « Poids doré » (un poids marqué vaut double s'il est fusionné dans les 20 s).
- **Attention score** : le classement « Jour » garde aujourd'hui le meilleur score de la journée, partie normale ou défi (`GameApp.EnqueueScores`). Une partie à thème ne doit **pas** y écrire : nouveau `GameMode`, nouveau classement (ou aucun), jamais `bascule_monde`.
- Pas de minuterie qui pousse à revenir (public jeune) : le thème du jour est simplement différent demain.
Effort L. Risque moyen (équilibrage par thème avec `balance_sim.py`).

#### C-4. Duel : réactions prédéfinies et série entre amis (score : **inchangé**)
- 6 réactions dessinées (bravo, ouf, peur, rire, pouce, « encore ! »), envoyées d'un toucher sur ma carte, affichées sur la bande de l'adversaire ; 1 toutes les 3 s au plus, coupables dans les réglages ; jamais de texte libre. Nouveau message `DuelMsg` ignoré par les anciennes versions.
- Série contre un même ami : « Toi 2 – 1 Léa » sur l'écran de résultat, « Belle ! » à 1 partout, souvenir du bilan par ami dans `Profile`.
Effort M. Scénarios à ajouter dans `Tests/Bascule.Duel.Tests`.

#### C-5. Duel : ma montgolfière souffle chez l'adversaire (score solo : **inchangé** ; règle du duel modifiée)
Quand je fais s'envoler un 128, la montgolfière traverse vers la bande de l'adversaire et lui envoie une rafale douce annoncée (même annonce que le vent). Règle symétrique, donc équitable ; elle donne enfin un intérêt à marquer en duel et crée le moment que l'on raconte. Contre un fantôme : désactivé des deux côtés. À décider avec le propriétaire, car cela change la nature du duel classé. Effort L. Risque moyen.

#### C-6. Idées écartées, et pourquoi
- **Bonus de points pour le jeu risqué, poids spéciaux en partie normale, réserve de poids (« garder pour plus tard »), aperçu de la bascule** : tous modifient le score atteignable ; les records et le classement mondial actuels ne seraient plus comparables. Seulement dans C-3.
- **Avancer le vent ou la sensibilité** : même raison (jeu plus dur).

---

## 5. Les 10 premières actions, dans l'ordre

| # | Action | Constat | Effort | Impact |
|---|---|---|---|---|
| 1 | Vibrations sur iPhone (plugin UIImpactFeedback) et graduation selon la valeur | P1-1 | M | Très fort : chaque geste du jeu gagne un retour |
| 2 | Duel : sablier de pose + garde-fou de ligue + scénarios de test | P0-1 | M | Fort : ferme la victoire sans jouer |
| 3 | Jauge du HUD rebranchée (record, pièce d'avatar, prochain monde) | P1-2 | S-M | Fort : un but à chaque partie |
| 4 | Rejouer plus vite (chute passable au toucher, arrivée courte) | P1-6 | S | Fort pour le « encore une » |
| 5 | Cause de la défaite : derniers mots vrais, poids fautif qui clignote, conseil | P1-7 | M | Fort : on apprend, on rejoue |
| 6 | Défis du jour et mission « sans rien perdre » recalibrés + test de répartition | P1-3 | M | Fort sur le rendez-vous quotidien |
| 7 | Poids tombés gradués + titres de fin de partie rééquilibrés | P1-8 | S | Moyen à fort : moins de punition, cartes de partage variées |
| 8 | Sensations : arrêt bref sur grosses fusions, anneau de grâce, record en approche, pastille de combo ; pas de ralenti en duel | P2-1, 3, 4, 6 | M | Moyen, visible tout de suite |
| 9 | Stratégie lisible : halo des poids identiques, 3 conseils (levier, 64, escalier) | P1-4, P2-2, P2-8 | M | Moyen : l'adresse se voit mieux |
| 10 | Variété et social sans toucher au score : passeport des mondes, puis réactions et série en duel, puis étoiles de style | C-2, C-4, C-1 | L | Fort à long terme |

À trancher par le propriétaire avant de coder : la montgolfière envoyée en duel (C-5), la partie à thème et son classement (C-3), le traitement de la seconde chance au classement du jour (P2-7).

---

## Sources de la recherche

- [GameAnalytics : repères du jeu mobile 2025 (résumé)](https://gamedevreports.substack.com/p/gameanalytics-mobile-gaming-benchmarks)
- [Appodeal : rapport casual mobile 2025](https://appdevelopermagazine.com/mobile-casual-benchmarks-report-2025/)
- [Supersonic : 6 façons d'améliorer la rétention du jour 1 au jour 7](https://supersonic.com/learn/blog/6-ways-to-boost-your-games-retention-from-d1-d7/)
- [Supersonic : étude de cas Merge Miners](https://supersonic.com/learn/case-studies/merge-miners/)
- [Le ratio jour 7 / jour 1 (gamedev.net)](https://gamedev.net/blogs/entry/2298160-the-d7d1-retention-ratio-for-mobile-games-a-comple/)
- [Larche, Musielak, Dixon : quasi-réussites et envie de continuer (2016)](https://link.springer.com/article/10.1007/s10899-016-9633-7)
- [Finserås et al. : quasi-échec dans un jeu vidéo, étude expérimentale (2019)](https://link.springer.com/article/10.1007/s11469-019-00070-9)
- [Wikipédia : effet de quasi-réussite](https://en.wikipedia.org/wiki/Near-miss_effect)
- [Lessons from a Smart Watermelon (analyse d'un jeu de fusion à physique)](https://jboger.substack.com/p/lessons-from-a-smart-watermelon)
- [The "Juice" Factor: Designing Game Feel](https://hackread.com/the-juice-factor-designing-game-feel/)
- [Secousse d'écran et arrêt sur image (dev.to)](https://dev.to/saltmire/godot-4-screen-shake-and-hit-stop-in-one-script-11eh)
- [Apple : recommandations sur les vibrations](https://developer.apple.com/design/human-interface-guidelines/playing-haptics)
- [Apple WWDC21 : concevoir son et vibrations ensemble](https://developer.apple.com/videos/play/wwdc2021/10278)
