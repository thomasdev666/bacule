# Audit « performances » : Bascule

Audit en lecture seule (aucun fichier du dépôt modifié, aucun build ni test lancé dans `/home/user/bacule`).
Chemins relatifs à `/home/user/bacule/Assets/Bascule/Scripts/` sauf mention contraire.

**Comment lire les chiffres.** Les temps de dessin viennent d'un petit banc d'essai console (.NET 8 Release, serveur x64 4 cœurs) qui compile les vrais fichiers `Core` : `/tmp/claude-0/s/367082239100/scratchpad/audit/tmp_performances/bench/`. Un téléphone sous IL2CPP est en général 2 à 4 fois plus lent : c'est une **estimation**, pas une mesure sur appareil. Les tailles du pack sont mesurées sur les en-têtes PNG. Ce qui n'a pas pu être vérifié est dit à la fin (le dossier `ProjectSettings` ne contient que `ProjectVersion.txt`).

---

## 1. Ce qui est déjà bon

- **Partie en cours** : `GameSession.Update/FixedUpdate`, `MascotView.Tick`, `Effects` (particules et textes en réserve, plafond 140) n'allouent rien en régime normal. Le HUD ne change un texte que quand la valeur change.
- **ArtPack** : aucun dessin au lancement pour les images du catalogue, import ASTC sans mipmaps (`Editor/ArtPackImport.cs`), décors libérés quand on change de monde (`Backdrop`), monde suivant préchargé image par image.
- **Sauvegarde** : écriture disque hors du fil principal, atomique (tmp + move) (`Services/SaveService.cs:125`).
- **Classement et ligue** : portraits posés 2 par image au lieu de 50 d'un coup (`UI/Screens.cs:1944-1960`, `UI/LeagueScreens.cs:137-155`), dernière page gardée par onglet.
- **Caméra de l'adversaire** éteinte dès qu'elle n'est plus cadrée (`Duel/OpponentView.cs:273-277`). `NeonEdge` se désactive seul quand il est éteint.
- Horloges d'écran souvent limitées à 1 fois par seconde ou toutes les 30 s (défi du jour, ligue, salon de duel).
- 60 images/s par défaut, `Juice.Calm` respecté partout.

---

## 2. Constats

### P0-1. Mon Basile : la tenue touchée passe derrière 36 à 49 dessins de préchauffage, sans priorité ni annulation

**C'est la cause principale du « pas instantané ».**

Preuve :
- `Game/ArtCache.cs:554` : `PrepareInBackground(jobs, true);` : dans `PrepareLook`, les calques de tête partent **toujours** en « urgent » (un `Task.Run` par tenue), quel que soit le paramètre `urgent` reçu. Pas de plafond, pas d'ordre, pas d'annulation.
- `UI/AvatarScreen.cs:276-292` (`Prewarm`/`Warm`) : à **chaque toucher**, tout l'onglet est relancé (toutes les couleurs et toutes les pièces) avec le nouvel état.
- `UI/AvatarScreen.cs:386-412` (`TryShowFigure`) : tant que `Art.LookReady` est faux, l'ancienne tenue reste affichée jusqu'à 4 s (`MaxWait`).

Chiffres du banc (par image 384², serveur) : calque arrière de tête 37 ms, cheveux 35 ms, accessoires 28 ms, portrait 86 ms ; corps : haut 148 ms (9 images), bas 32 ms, chaussures 12 ms.
Travail de préchauffage déclenché par un seul toucher, depuis la tenue de départ : onglet Cheveux 36 tenues = 72 images de tête ; Haut 49 tenues = 98 groupes de corps ; Accessoire 49 tenues = 115 images de tête.
Sur 4 cœurs de serveur, 72 images × 35 ms = environ 0,6 s de calcul avant que la file soit vide ; sur téléphone (2 à 4 fois plus lent, cœurs partagés avec le jeu) **1,5 à 3 s** pendant lesquelles la tenue touchée attend son tour. Changer de couleur relance le tout.

Effet joueur : on touche une coupe, rien ne bouge pendant 0,5 à 3 s, puis Basile change d'un coup. Tous les cœurs sont pris, donc le défilement de la grille saccade pendant ce temps.

Correction (`Game/ArtCache.cs`, `UI/AvatarScreen.cs`) :
1. Une **seule file à priorité** pour têtes et corps : 1 travailleur « urgent » réservé à la tenue affichée + 1 travailleur de fond (2 au plus sur un appareil à 6 cœurs ou plus). Supprimer le `Task.Run` par tenue de la ligne 554 et respecter le paramètre `urgent`.
2. **Numéro de génération** : chaque `Prewarm` incrémente un compteur ; un travail de fond dont la génération est dépassée est abandonné avant de commencer.
3. Préchauffer **dans l'ordre utile** : d'abord les cartes visibles à l'écran, d'abord les pièces possédées ; ne préchauffer les couleurs que de la pièce portée.
4. Remettre le résultat **en mémoire** (octets RGBA passés au fil principal par une file) au lieu d'écrire le `.rgbz` puis de le relire et le décompresser : économise 1 à 3 ms d'inflate et 2 `File.Exists` par calque sur le fil principal.

Gain attendu : attente perçue ramenée au temps de dessin d'**une** tenue (1 ou 2 calques : 0,1 à 0,3 s sur téléphone au lieu de 0,5 à 3 s), et grille fluide pendant le préchauffage.
Effort : M. Risque : moyen (fils d'exécution) ; à couvrir par un test console de la file (ordre, annulation).

### P0-2. Mon Basile : aucun retour immédiat au toucher

Preuve : `UI/AvatarScreen.cs:392` : `_loading.gameObject.SetActive(false)` est appelé dans tous les cas, donc l'indicateur d'attente ne s'affiche jamais ; l'ancienne tenue reste figée jusqu'à ce que la nouvelle soit prête.

Effet joueur : le toucher semble ignoré. C'est ce qui transforme une attente de 0,3 s en « ça freeze ».

Correction (`UI/AvatarScreen.cs`) : à l'image même du toucher, (a) contour de sélection déplacé sur la carte, (b) petit rebond de Basile (`Juice`), (c) si la tenue n'est pas prête après 120 ms, anneau discret sur la scène. Mieux : afficher tout de suite un **aperçu en demi-résolution** (192² = 4 fois moins de pixels, donc environ 9 ms au lieu de 37 ms par calque sur serveur, 20 à 40 ms sur téléphone) puis remplacer par la version nette quand elle arrive.
Gain : réaction visible en moins de 50 ms dans tous les cas.
Effort : S pour le retour visuel, M pour l'aperçu demi-résolution. Risque : faible.

### P0-3. Mon Basile : trop de travail sur le fil principal à chaque toucher (le vrai « freeze »)

Preuve, dans l'ordre d'exécution après `Tap` (`UI/AvatarScreen.cs:691-706`) :
1. `App.WearAvatarItem` → `SaveProfile` → `JsonUtility.ToJson(p)` sur le fil principal (`Services/SaveService.cs:58`) : tout le profil sérialisé à chaque toucher.
2. `RefreshLight` (`UI/AvatarScreen.cs:264-270`) : `BuildColors` détruit et recrée toutes les pastilles de couleur (jusqu'à 17 boutons avec `Button`, `PressScale`, `RoundOutline`) ; `UpdateCards` détruit et recrée le pied (image + icône + texte avec `FitText`) de **toutes** les cartes de l'onglet (jusqu'à 35) alors que 2 seulement ont changé.
3. `Prewarm` : pour chaque tenue candidate, `LookReady` puis `PrepareInBackground` font chacun des `File.Exists` (les réponses négatives ne sont pas mémorisées, `Game/ArtCache.cs:473-524`, `427-459`) : plusieurs centaines d'appels système par toucher.
4. Quand la tenue est prête : `Destroy` de l'ancien `MascotFigure` et création d'un neuf, soit environ 45 `Image` (`UI/HeadRevealScreen.cs`), avec lecture + décompression + envoi au GPU de chaque texture sur le fil principal, puis `Juice.Burst` (10 objets créés).
5. Un peu plus tard, `TickPendingLook` (`GameApp.cs:792-800`) appelle `Session.SetHead` et `_home.Refresh()` alors que le joueur est encore dans Mon Basile : rechargement synchrone des images du Basile de la partie, que l'on ne voit pas.

Effet joueur : une image longue (estimée 30 à 80 ms sur téléphone moyen, non mesurée) au toucher, une deuxième à l'apparition, une troisième pour le Basile caché derrière.

Correction :
- `UI/AvatarScreen.cs` : `UpdateCards` ne touche que l'ancienne et la nouvelle carte ; `BuildColors` ne reconstruit que si la pièce change de palette, sinon déplace seulement l'anneau de sélection.
- `UI/HeadRevealScreen.cs` (`MascotFigure`) : ajouter `SetHead(HeadDef)` qui remplace les `sprite` des images existantes au lieu de tout recréer.
- `GameApp.cs` : dans Mon Basile, ne pas sauvegarder ni appliquer au Basile de la partie à chaque toucher : marquer « à faire » et le faire une fois en quittant l'écran (et dans `OnApplicationPause`). Les 6 expressions et le portrait 384² ne sont alors dessinés que pour la tenue finale, pas pour chaque essai.
- `Game/ArtCache.cs` : un `HashSet<string>` des fichiers connus du cache, rempli une fois (un seul `Directory.GetFiles`) et tenu à jour à chaque écriture : plus aucun `File.Exists` ensuite.

Gain attendu : coût du toucher sur le fil principal divisé par 5 à 10 (quelques millisecondes), plus d'image sautée à l'apparition.
Effort : M. Risque : faible à moyen (bien sauvegarder à la sortie et à la mise en arrière-plan).

### P0-4. Mémoire : tout ce que l'on essaie dans Mon Basile reste chargé pour toujours

Preuve (`Game/ArtCache.cs`) : seuls les corps passés par `UseMascot` (l.261-309, `SpareBodies = 2`) sont libérés. Les corps chargés par `MascotParts` pour l'aperçu, et les dictionnaires `_headBack`, `_headFront`, `_headAcc`, `_looks`, `_portrait`, `_locked`, `_items` ne sont jamais vidés. Textures créées à l'exécution : RGBA32 non compressé.
Chiffres : un calque de tête 384² = 590 Ko ; un groupe « haut » = 1 750 Ko, « bas » = 1 276 Ko. Essayer 30 hauts et 20 coiffures = 30 × 1,75 + 20 × 2 × 0,59 = environ **76 Mo** qui ne reviennent jamais. `WarmUp` (`GameApp.cs:327-385`) charge en plus les 82 portraits du catalogue. Le cache disque `art_v38` n'a pas de plafond non plus (`CacheDir`, l.715-731 : seuls les anciens dossiers sont effacés).

Effet joueur : après quelques minutes dans Mon Basile, mémoire qui gonfle, ramasse-miettes et pression mémoire, puis fermeture de l'app par iOS sur les appareils à 2 ou 3 Go. Ralentissements « sans raison » plus tard dans la séance.

Correction : cache à éviction (LRU) avec budget, par exemple 24 calques de tête et 6 groupes de corps hors tenue portée ; `Destroy(texture)` à l'éviction ; tout libérer en quittant l'écran sauf la tenue portée ; plafond du cache disque (par exemple 60 Mo, plus anciens effacés en arrière-plan). `WarmUp` : ne précharger que les portraits visibles sur l'accueil, pas les 82.
Gain : mémoire de Mon Basile bornée à environ 20 Mo quoi qu'on essaie.
Effort : M. Risque : moyen (ne jamais détruire une texture encore affichée : compter les utilisations ou n'évincer que ce qui n'est pas la tenue montrée).

### P0-5. Contours de texte : 28 à 32 copies de chaque lettre (`RoundOutline`)

Preuve : `UI/Ui.cs:781-817` : `RoundOutline.ModifyMesh` recopie chaque quad de lettre dans 8 à 24 directions selon le rayon, en plus de l'ombre. Un titre taille 76 : 15 copies, doublées par l'ombre. Un libellé de 12 lettres = environ 360 quads (1 440 sommets) au lieu de 12, recalculés en C# à chaque changement de texte, de couleur ou de taille (`FitText` fait plusieurs essais).

Effet joueur : c'est la première cause probable de « les interfaces réagissent lentement » : ouverture d'écran lourde (tous les titres et boutons régénèrent leur maillage), et beaucoup de pixels transparents dessinés plusieurs fois.

Correction, au choix :
- (a) **S** : plafonner à 8 directions + 1 ombre (visuellement très proche sous 6 px de rayon) : sommets divisés par 2 à 3.
- (b) **M** : garder un seul quad par lettre et faire le contour dans un shader de texte (dilatation de l'alpha) ; ou passer les titres en TextMeshPro SDF (contour gratuit, déjà fourni avec uGUI 2.0).
- (c) Pour les textes qui ne changent jamais (titres d'écran, libellés de boutons) : aucune action de plus une fois (a) ou (b) faite.
Gain : (a) -50 à -65 % de sommets d'interface ; (b) -90 % et reconstruction de texte 10 fois moins chère.
Effort : S (a) / M à L (b). Risque : (a) faible, à contrôler sur les aperçus ; (b) moyen (rendu des polices à revalider partout, et les scripts d'aperçu Python reproduisent `FitText`).

### P1-1. Chaque bouton fait tourner deux scripts à chaque image, pour rien

Preuve : `UI/Ui.cs:524-539` (`PressScale.Update` règle `localScale` à chaque image même au repos) et `UI/Ui.cs:477-520` (`ButtonLayout.LateUpdate` compare rectangle et texte à chaque image). Un écran comme la boutique ou Mon Basile a 40 à 80 boutons.

Effet : 100 à 150 appels de script par image, et surtout un `localScale` réécrit qui peut salir le canvas.
Correction : `PressScale` s'active (`enabled = true`) sur `OnPointerDown` et se désactive quand l'échelle est revenue à 1 ; `ButtonLayout` passe par `OnRectTransformDimensionsChange` + un appel explicite quand on change le libellé (`Ui.SetButtonLabel`).
Gain : 0,3 à 1 ms par image sur téléphone d'entrée de gamme (estimation), zéro reconstruction parasite.
Effort : S. Risque : faible.

### P1-2. Transition d'écran animée sur le canvas racine

Preuve : `UI/Ui.cs:541-563` (`ScreenIntro`) : alpha du `CanvasGroup` + échelle du contenu pendant 0,22 s sur la racine de l'écran, qui n'a pas son propre canvas. `UiScreen.Show` fait `SetActive(true)` : tous les `Text` de l'écran régénèrent leur maillage (avec P0-5) à la même image.

Effet : l'image d'ouverture est la plus longue, et les 13 images suivantes re-trient tout le canvas : l'animation d'entrée saccade justement quand on la regarde.
Correction : donner à chaque écran son propre `Canvas` (sans `GraphicRaycaster` supplémentaire si l'on garde celui de la racine : mettre `overrideSorting` à faux) ; masquer un écran par `canvas.enabled = false` au lieu de `SetActive(false)` pour les écrans fréquents (accueil, bilan, boutique, Mon Basile) : plus de régénération à la réouverture.
Gain : ouverture d'un écran déjà vu quasi gratuite (au lieu de 10 à 40 ms estimés).
Effort : M. Risque : moyen (les `Tick` doivent tester la visibilité autrement que par `activeInHierarchy`).

### P1-3. Listes reconstruites en entier à chaque `Refresh`

Preuve :
- Boutique : `UI/MetaScreens.cs:735-741` : `Ui.Clear(_col)` puis toute la page recréée (offres, vidéos, planches, paquets) ; `Refresh` est rappelé après chaque achat ou vidéo.
- Saison : `UI/SeasonScreen.cs:86-87` : les 30 paliers détruits et recréés (environ 12 objets chacun, dont 2 ou 3 textes avec contour) à chaque ouverture **et à chaque récompense récupérée**, puis `Canvas.ForceUpdateCanvases()` (l.98).
- Mon Basile : grille de l'onglet recréée à chaque changement d'onglet (jusqu'à 35 cartes).
Aucune liste n'est virtualisée ; `Ui.Scroll` utilise `ContentSizeFitter` + `VerticalLayoutGroup`.

Effet : à-coup de 50 à 150 ms (estimation téléphone) à l'ouverture de la boutique et de la saison, et après chaque « Récupérer ».
Correction : (a) Saison : garder les 30 lignes, ne mettre à jour que la ligne récupérée ; (b) Boutique : construire les sections une fois, mettre à jour les états (prix, « possédé », compteurs) ; (c) Mon Basile : une réserve de 35 cartes réutilisées d'un onglet à l'autre (on change sprite, texte, état) ; (d) construire sur 2 ou 3 images si la liste dépasse 12 éléments.
Gain : ouverture et rafraîchissement 5 à 10 fois plus rapides.
Effort : M (par écran). Risque : faible à moyen.

### P1-4. Textes réécrits à chaque image

Preuve :
- `UI/MetaScreens.cs:1188-1198` (boutique) : `_coins.text = Loc.FormatScore(...)`, `_starterTimer.text`, `_dailyTimer.text` à **chaque image** : 3 chaînes allouées + `Loc.Format` + `DateTime.Now`.
- `UI/MetaScreens.cs:660-664` (missions) : `_timer.text = Loc.Format(...)` à chaque image, deux `DateTime.Now`.
- `UI/DuelScreens.cs:452-456` : texte d'attente recomposé à chaque image (`new string('.', dots)` + concaténations).
- `UI/BootCurtain.cs:236` : `_pct.text = ... + " %"` à chaque appel.
uGUI ne reconstruit pas si la chaîne est identique, mais l'allocation a lieu 60 fois par seconde.

Effet : environ 10 à 20 Ko alloués par seconde dans la boutique : ramasse-miettes plus fréquent, micro-saccades.
Correction : horloge à 1 s (comme `DailyScreen`, `UI/LiveOpsScreens.cs:502-506`) et ne réécrire que si la valeur entière a changé.
Effort : S. Risque : nul.

### P1-5. La scène de jeu est dessinée derrière les menus opaques

Preuve : aucune occurrence de `_cam.enabled` dans `GameApp.cs` ; les écrans Mon Basile, Ligue, Coffre, Surprise, Nouvelle tête ont un fond à 0,97-1,0 d'opacité (`GameApp.cs:519-537`). Le décor fait 6 couches plein écran en transparence (ciel, soleil, nuages, collines loin et près, sol : `Game/Backdrop.cs`).

Effet : chaque pixel est peint 6 à 8 fois avant même l'interface ; téléphone qui chauffe dans les menus, images perdues sur les appareils d'entrée de gamme.
Correction (`GameApp.cs`, dans `Show`) : `_cam.enabled = false` quand l'écran affiché est opaque (un booléen `CoversWorld` sur `UiScreen`), caméra remplacée par un simple effacement de couleur ; rallumer au retour. Passer le ciel en matériau opaque (il couvre tout l'écran et n'a pas besoin de transparence).
Gain : -50 à -70 % de pixels peints sur ces écrans (estimation) ; batterie et chaleur.
Effort : S. Risque : faible (vérifier la carte de partage, qui photographie la scène).

### P1-6. Lancement : tout est fait d'un coup dans `Awake`

Preuve (`GameApp.cs:147-278`) : chargement du profil, `Art.Build()`, polices, `AudioService` (synthèse de 30 bruitages sur le fil principal : `Services/FeedbackServices.cs:70-81`), `GameSession.Init` (planche et rebords **dessinés** sur le fil principal : `Game/GameSession.cs:237`, `290`, `347`), puis `BuildCanvas` qui construit les **35 écrans** (`GameApp.cs:505-540`), soit plus de 1 000 appels de création d'éléments d'interface (comptage `grep` : Screens 270, MetaScreens 263, DuelScreens 152, LiveOps 89…).

Effet : écran figé au lancement (durée non mesurée ; estimée 1 à 2,5 s sur téléphone moyen entre l'écran Unity et le rideau animé), et mémoire d'interface maximale dès le départ.
Correction :
- Ne construire au lancement que l'accueil, le HUD, la pause, le bilan et le toast ; les autres **à la première ouverture** (`Make<T>` paresseux derrière une propriété). Les plus fréquents peuvent être construits un par image dans `WarmUp` après l'affichage de l'accueil.
- Bruitages : synthèse dans un `Task.Run` (tableaux de `float`), `AudioClip.Create` + `SetData` au retour ; ou mieux, les exporter une fois en fichiers (l'outil `Tools/AudioPreview` les produit déjà).
- Planche et rebord par défaut dans l'ArtPack ; les autres planches via le cache disque.
Gain : lancement réduit de 40 à 60 % (estimation), première image interactive plus tôt.
Effort : M. Risque : moyen (les `App.ShowX` supposent des écrans non nuls : passer par un accesseur).

### P1-7. Planches dessinées sur le fil principal à l'ouverture d'écrans

Preuve : `UI/MetaScreens.cs:102-109` (`MetaUi.PlankPreview` : `SceneArtist.PlankPreview` synchrone, gardé seulement en mémoire). Appelé pour chaque planche dans l'onglet Planches de Mon Basile (`UI/AvatarScreen.cs:487`, `660`), dans la boutique (`UI/MetaScreens.cs:676`), et **à chaque ouverture de Mon Basile** pour l'icône de l'onglet (`UI/AvatarScreen.cs:327`). `OpponentView.SetPlankSkin` (`Duel/OpponentView.cs:186`) dessine aussi la planche de l'adversaire sur le fil principal au début du duel.

Effet : à-coup à la première ouverture de la boutique ou de l'onglet Planches (temps par planche non mesuré dans le banc ; image d'environ 420 × 60 px, donc quelques millisecondes chacune, multipliées par le nombre de planches).
Correction : ajouter les aperçus de planches à `Core/ArtCatalog.cs` (donc à l'ArtPack) et passer par `ArtCache.Cached`. Quelques dizaines de petites images : moins de 300 Ko.
Effort : S. Risque : nul (penser à `ArtCache.ArtVersion` et au test du pack).

### P1-8. Expressions du visage chargées en pleine partie

Preuve : `MascotView.ApplyFace` charge l'expression à la première utilisation (lecture + décompression synchrones) ; `WarmUp` ne précharge que celles de la tenue du lancement. Après un changement de tenue, la première grimace de peur en partie déclenche une lecture disque au pire moment (planche qui penche).

Effet : micro-saccade en jeu au premier danger après avoir changé de tenue.
Correction (`GameApp.cs`) : après `Session.SetHead`, une coroutine charge les 6 expressions, une par image. Même chose pour la tenue de l'adversaire au début d'un duel (`Duel/OpponentView.cs:105`).
Effort : S. Risque : nul.

### P1-9. HUD : échelle et couleur réécrites à chaque image sur un canvas non isolé

Preuve (`UI/Screens.cs`, `HudScreen.Tick`) : `_score.rectTransform.localScale`, `_score.color`, `_vignette.color`, `_hintGroup.alpha`, échelle de `_goal` et de `_nextWeight` réglés à chaque image, même sans changement ; `_nextWeight.GetComponent<RectTransform>()` à chaque image.

Effet : le canvas du HUD peut être reconstruit 60 fois par seconde pendant la partie (le score a un contour : voir P0-5).
Correction : n'écrire que si la valeur change (garder la dernière), mettre le score, la vignette et « poids suivant » chacun dans `Ui.Isolate`, mettre le `RectTransform` en champ.
Gain : 0,5 à 2 ms par image en partie sur téléphone d'entrée de gamme (estimation).
Effort : S. Risque : faible.

### P1-10. Poussières d'ambiance, barres et éclats

Preuve (`UI/Juice.cs`) : `Drift` (l.204-262) déplace et recolore 14 à 16 images à chaque image sur chaque menu : son sous-canvas est reconstruit en continu ; `BarEase.Update` (l.368-380) appelle `SetFill` indéfiniment même arrivé à la cible ; `Sparks`/`Burst` (l.39, 147-200) créent puis détruisent 10 à 16 objets par gerbe ; `Sheen` utilise un `Mask` (stencil, 2 appels de dessin en plus par bouton brillant). `Game/Effects.cs` : onde de choc et ballon non mis en réserve.

Correction : `BarEase` se désactive à la cible ; réserve d'éclats partagée (32 images) ; `Drift` à 30 mises à jour par seconde ou en un seul maillage (`MaskableGraphic` unique, comme `NeonEdge`) ; `Sheen` avec `RectMask2D` au lieu de `Mask`.
Effort : S à M. Risque : faible.

### P1-11. Trop de sous-canvas et de lanceurs de rayons

Preuve : `UI/Ui.cs:336` : `Ui.Isolate` ajoute `Canvas` + `GraphicRaycaster` à chaque élément animé ; `Pulse`, `Spin`, `Rock` s'isolent eux-mêmes. Le logo de l'accueil : 7 lettres avec 2 `Rock` chacune ; chaque pastille (`MetaUi.Badge`) a son `Pulse`. Chaque sous-canvas = au moins un appel de dessin séparé, et chaque `GraphicRaycaster` est parcouru à chaque toucher.

Effet : sur l'accueil, plusieurs dizaines d'appels de dessin évitables et un coût de toucher qui grandit avec le nombre de lanceurs : participe au « réagit lentement ».
Correction : `Ui.Isolate(go, raycast: false)` par défaut pour les éléments décoratifs (pas de `GraphicRaycaster`) ; regrouper le logo dans **un** sous-canvas ; marquer `raycastTarget = false` sur toutes les images et textes décoratifs (à faire dans `Ui.Image`/`Ui.Label` par défaut, `true` seulement pour les boutons).
Gain : -20 à -40 appels de dessin sur l'accueil (estimation), toucher plus vif.
Effort : S à M. Risque : faible (vérifier que les boutons placés dans un élément isolé restent cliquables).

### P1-12. Taille du pack : 1 443 images de corps pour les anciennes têtes

Mesures (`Assets/Bascule/Resources/ArtPack`) : 2 209 PNG, 30,9 Mo sur disque, 688 Mo s'ils étaient tous décodés en RGBA. Par famille : corps `mascot_h*` 1 443 images / 11,8 Mo ; portraits 82 / 4,3 Mo ; décors 111 / 4,0 Mo ; objets 183 / 3,9 Mo ; calques de tête 164 / 4,4 Mo.

Effet : le poids dans l'app dépend du format ASTC choisi à l'import, pas du PNG (non vérifiable ici) ; 2 209 fichiers dans `Resources` alourdissent aussi l'index chargé au démarrage. Chaque corps = environ 20 textures séparées, donc **environ 40 appels de dessin pour Basile** (`Game/MascotView.cs` : 22 parties + 18 traits), autant pour l'adversaire en duel.
Correction :
- Les corps de têtes différentes qui partagent la même tenue pointent déjà sur des groupes (`MascotArtist.GroupKeys`) pour l'avatar ; faire de même pour les anciennes têtes : dédoublonner par contenu au moment du pack (`Tools/ArtPack` : hachage des pixels, table de renvoi). Gain probable de plusieurs Mo (non mesuré : à chiffrer par un hachage des 1 443 fichiers).
- Une **planche d'images (atlas) par corps** : 1 texture au lieu de 20, Basile en 2 ou 3 appels de dessin au lieu de 40.
- Un `SpriteAtlas` pour `ui_*`, `icon_*` et les formes de base : l'interface se dessine en beaucoup moins de lots.
Effort : M (dédoublonnage) / L (atlas). Risque : moyen (bords qui bavent dans un atlas : garder 2 px de marge ; `ArtVersion` à augmenter).

### P1-13. Android : objets Java recréés à chaque vibration

Preuve : `Services/FeedbackServices.cs:156-168` : `new AndroidJavaClass("android.os.VibrationEffect")` + `createOneShot` à chaque vibration ; `Ui.Click` vibre à chaque bouton.
Effet : 2 allers-retours JNI + allocations par toucher : 1 à 3 ms sur Android d'entrée de gamme (estimation).
Correction : garder la classe en champ statique, et mettre en cache les 3 ou 4 effets (léger, moyen, fort) créés une fois.
Effort : S. Risque : nul.

### P2-1. Latence audio des clics
`Services/FeedbackServices.cs:41-42` : tampon DSP forcé à 1 024 échantillons (environ 21 ms par tampon, 40 à 60 ms de retard total). À tester à 512 sur iOS (matériel homogène) en gardant 1 024 sur Android. Effort S, risque moyen (craquements : à écouter sur appareil). Aussi : `Play("thud" + value)` alloue une chaîne par son ; indexer par tableau.

### P2-2. Physique
`Game/GameSession.cs:194-195` : 12 itérations de vitesse, 8 de position, pas de 1/60, interpolation et collision continue sur les poids. C'est cher mais c'est le cœur du jeu et le nombre de corps reste petit (quelques dizaines) : **ne pas y toucher sans repasser `Tools/balance_sim.py` et les tests de duel** (le duel compare deux simulations). Seul gain sûr : réserve de `WeightBody` (5 objets, 2 `TextMesh`, 1 corps, 1 collider créés puis détruits à chaque poids ; `Game/GameSession.cs:1058` `ToArray` à chaque fusion, l.1155 `GetComponents`). Effort M, risque moyen.

### P2-3. Fréquence d'images et batterie
`GameApp.cs:167` : `Screen.sleepTimeout = NeverSleep` pour toute l'app, menus compris ; `GameApp.cs:2952` : 60 images/s partout (ou la fréquence de l'écran). Proposition : `NeverSleep` seulement en partie et en duel, réglage système ailleurs ; dans les menus sans toucher depuis 10 s, descendre à 30 images/s (`OnDemandRendering.renderFrameInterval = 2`) et revenir à 60 au premier toucher. Gain : environ -30 à -40 % de consommation dans un menu laissé ouvert (estimation). Effort S, risque faible.

### P2-4. Dessinateur logiciel lent et gourmand en mémoire
`Core/Raster.cs` : `BleedEdges` clone le tableau de pixels et un tableau de booléens à chaque passe ; `DrawShape` appelle un délégué par pixel. Chaque calque 384² alloue plus de 1 Mo temporaire sur un fil de fond : le ramasse-miettes s'arrête sur **tous** les fils, donc aussi sur l'affichage (hypothèse, non mesurée). Corrections : tampons réutilisés par fil (`[ThreadStatic]` ou `ArrayPool`), boîte englobante serrée par forme, `BleedEdges` sur une file de bord au lieu de l'image entière. Gain visé : dessin 1,5 à 2 fois plus rapide et 5 fois moins d'allocations. Effort M, risque faible si l'on compare les images pixel à pixel avant/après (test Core).

### P2-5. Piste de fond : tenues vraiment instantanées
Aujourd'hui la couleur de peau, la coiffure, sa couleur, l'accessoire, les lunettes, la barbe… sont cuits dans **un seul** calque (clé `HeadBack`), d'où une combinatoire impossible à mettre dans le pack. En séparant les calques (tête nue par peau et forme, cheveux en niveaux de gris teintés par le GPU, accessoire, lunettes, barbe : chacun une image fixe), les 294 pièces tiendraient dans l'ArtPack (quelques centaines d'images) et **plus rien ne serait dessiné sur le téléphone** : changement de tenue en une image, sans attente ni cache disque. Coût : refonte de `Core/MascotArt.cs` / `Toon.cs` (ombrage teinté par matériau ou par carte de teinte), des aperçus et du pack. Effort L, risque élevé (rendu à revalider image par image). À faire seulement si P0-1 à P0-3 ne suffisent pas.

### P2-6. Divers
- `GameApp.Show` (l.605-618) alloue un tableau de 24 écrans à chaque appel : le mettre en champ.
- `PointerInput.OverUi` (`Game/WorldBits.cs:50-58`) : `new PointerEventData` par appui ; réutiliser.
- `UI/LiveOpsScreens.cs:795-799` (roue) : couleur des ampoules réécrite à chaque image ; n'écrire qu'au changement d'état.
- Texte flottant : 10 `TextMesh` par texte (9 copies de contour, `Game/Effects.cs`).
- `Duel/OpponentView.cs:249-250` : poids de l'adversaire créés et détruits sans réserve.

---

## 3. Les 10 actions à faire en premier

| # | Action | Fichiers | Impact | Effort |
|---|---|---|---|---|
| 1 | File de dessin unique à priorité, plafonnée, annulable ; corriger `ArtCache.cs:554` ; préchauffage limité aux cartes visibles | `Game/ArtCache.cs`, `UI/AvatarScreen.cs` | Tenue affichée en 0,1-0,3 s au lieu de 0,5-3 s | M |
| 2 | Retour immédiat au toucher (sélection, rebond, anneau après 120 ms, aperçu demi-résolution) | `UI/AvatarScreen.cs` | Plus d'impression de blocage | S à M |
| 3 | Toucher léger : ne mettre à jour que 2 cartes, réutiliser `MascotFigure`, sauvegarder et appliquer au jeu en quittant l'écran, index des fichiers du cache | `UI/AvatarScreen.cs`, `UI/HeadRevealScreen.cs`, `GameApp.cs`, `Game/ArtCache.cs` | Fil principal 5 à 10 fois moins chargé par toucher | M |
| 4 | Éviction mémoire (LRU) des calques et corps essayés + plafond du cache disque | `Game/ArtCache.cs` | Mémoire bornée (environ 20 Mo au lieu de 76 Mo et plus) | M |
| 5 | Contours de texte : 8 directions au plus (puis shader ou SDF) | `UI/Ui.cs` | -50 à -65 % de sommets d'interface, ouvertures d'écran plus rapides | S (puis M-L) |
| 6 | `PressScale`, `ButtonLayout`, `BarEase` endormis au repos ; textes d'horloge à 1 s ; HUD écrit seulement au changement | `UI/Ui.cs`, `UI/Juice.cs`, `UI/MetaScreens.cs`, `UI/Screens.cs`, `UI/DuelScreens.cs` | Moins de reconstructions et d'allocations à chaque image | S |
| 7 | Caméra du jeu éteinte derrière les écrans opaques ; `raycastTarget` faux par défaut ; isolation sans `GraphicRaycaster` | `GameApp.cs`, `UI/Ui.cs` | -50 à -70 % de pixels peints dans ces menus, toucher plus vif | S |
| 8 | Listes : ne plus tout reconstruire (saison : 1 ligne ; boutique : états ; Mon Basile : cartes réutilisées) ; un canvas par écran | `UI/SeasonScreen.cs`, `UI/MetaScreens.cs`, `UI/AvatarScreen.cs`, `UI/Screens.cs` | Ouverture et rafraîchissement 5 à 10 fois plus rapides | M |
| 9 | Lancement : écrans construits à la demande, bruitages synthétisés hors fil principal, planches et rebords dans l'ArtPack | `GameApp.cs`, `Services/FeedbackServices.cs`, `Core/ArtCatalog.cs`, `UI/MetaScreens.cs` | Lancement -40 à -60 % (estimation) | M |
| 10 | Pack : dédoublonner les corps des anciennes têtes, atlas par corps et atlas d'interface ; expressions préchargées après changement de tenue | `Tools/ArtPack`, `Game/ArtCache.cs`, `Game/MascotView.cs`, `GameApp.cs` | Basile en 2-3 appels de dessin au lieu de 40, app plus légère | M à L |

---

## 4. Ce qui n'a pas pu être vérifié

- **Aucune mesure sur téléphone** : les temps « téléphone » sont des estimations à partir du banc serveur. Avant de corriger, prendre 3 captures avec le Profiler Unity sur un Android d'entrée de gamme : ouverture de Mon Basile, 10 touchers dans l'onglet Haut, ouverture de la boutique.
- **Réglages du projet** : `ProjectSettings` absent du dépôt (seul `ProjectVersion.txt`) : ramasse-miettes incrémental, niveau de qualité, réglages IL2CPP et élagage du code non vérifiés. À contrôler : ramasse-miettes incrémental activé, anticrénelage coupé (jeu 2D), « Optimize Mesh Data ».
- **Format réel des textures dans l'app** : aucun `.meta` dans `Resources/ArtPack` ; le format ASTC dépend du post-processeur `Editor/ArtPackImport.cs` (lu, non exécuté). Le poids final du pack dans l'app n'est donc pas chiffré.
- **Dédoublonnage des corps** (P1-12) : le gain en Mo n'est pas mesuré.
- **Temps de dessin d'un aperçu de planche**, de la synthèse des bruitages et de `JsonUtility.ToJson` : non mesurés.
- **Réseau** (`UgsLeaderboardService`, `DuelNetwork`, `MonetizationServices`) et `ScoreCard` : non lus en détail ; les écrans qui s'en servent utilisent `async` (`LeagueScreen.Refresh`), aucun appel bloquant repéré dans ce qui a été lu, mais ce n'est pas une vérification complète.
- **Pauses du ramasse-miettes dues au dessin en arrière-plan** (P2-4) : hypothèse, non mesurée.
