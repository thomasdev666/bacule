# Bascule : notes pour Claude Code

Jeu mobile Unity 6 (portrait, Android/iOS). Le cahier des charges et les choix faits sont dans `README.md` et `docs/DECISIONS.md`.

## Architecture
- `Assets/Bascule/Scripts/Core` : règles en **C# pur** (`noEngineReferences: true`). Pas de `UnityEngine` ici. C# 9 maximum.
- `Assets/Bascule/Scripts/Runtime` : le jeu Unity. `GameApp` se lance tout seul (`RuntimeInitializeOnLoadMethod`) et construit tout par le code : pas de prefab, pas de scène à câbler.
- Services optionnels activés par des defines d'asmdef (`versionDefines`) : `BASCULE_UGS`, `BASCULE_NATIVESHARE`, `BASCULE_INPUTSYSTEM`, `BASCULE_UNITYADS`, `BASCULE_IAP` (IAP 4.x), `BASCULE_NOTIFICATIONS`.
- Réglages de gameplay : `Assets/Bascule/Resources/bascule_tuning.json`. Les noms de champs doivent correspondre à `Core/Tuning.cs` (un test le vérifie).
- API Unity qui diffèrent selon la version : passer par `Rigidbody2DCompat` (`velocity` / `linearVelocity`).

## Vérifier sans Unity (SDK .NET 8)
- `dotnet test Tests/Bascule.Core.Tests` : tests des règles.
- `dotnet test Tests/Bascule.Duel.Tests` : duels simulés (vrai `DuelController`, faux réseau : 4G, Snap, pauses, abandons, duel classé, fantômes…). Toute modification du duel doit y passer ; un nouveau bug de duel = un nouveau scénario.
- Duel classé, ligues et fantômes : `docs/LIGUES.md` (règles dans `Core/League.cs`, réglages `league` du tuning, classement en ligne `bascule_ligue` à créer une fois). Aperçus 1.5 : `python3 Tools/screens_preview_v15.py Exports/art docs/apercu`. Ce script reproduit `ButtonLayout` et `FitText` et affiche « SERRÉ » pour tout bouton ou texte qui doit rétrécir pour tenir : il doit finir par « 0 élément(s) trop serré(s) », sinon agrandir la zone dans le code de l'interface ET dans la maquette.
- Mon Basile (docs/PERSONNALISATION.md, `UI/AvatarScreen.cs`) : aperçu `dotnet run --project Tools/ArtPreview -c Release -- Exports/art basile` puis `python3 Tools/screens_preview_basile.py Exports/art docs/apercu` (mêmes positions que le code, vrais dessins, même contrôle « SERRÉ » ; garder les deux synchronisés). Peau (teintes naturelles), forme du visage et nez restent toujours gratuits ; aucune peau ne se vend. Vestiaire 2.0 : un nouveau bas = une valeur à la fin de `Bottom` + `Bottoms.Cut` (coupe d'origine) + `Bottoms.MotifOf` ; hauts dans `AvatarCatalog.Tops` ; chaussures, motifs et écussons dans `Core/WardrobeArt.cs`.
- Duel en direct (1.7, écran partagé : `DuelHudScreen` dans `UI/DuelScreens.cs`, `HudScreen.SetDuelLayout`, caméra de l'adversaire `Duel/OpponentView.cs`) : aperçu `python3 Tools/screens_preview_v17.py Exports/art docs/apercu` (mêmes positions que le code, même contrôle « SERRÉ » ; garder les deux synchronisés).
- `dotnet build Tools/CompileCheck` : compile Core et Runtime contre les DLL de référence Unity (NuGet). Ajouter `-p:ExtraDefines=UNITY_ANDROID` pour vérifier le code Android.
- Notifications de duel (docs/NOTIFICATIONS.md) : module Cloud Code `Server/BasculePush` (.NET 8, compile aussi `Core/DuelPush.cs`, `Core/PseudoFilter.cs` et `Core/StatsProtocol.cs` : ces fichiers ne dépendent de rien d'autre dans Core). `dotnet test Server/BasculePush.Tests` ; déploiement `python3 Tools/deploy_push_module.py` (clé de service). Capacité Push de l'app : interrupteur Bascule > Notifications de duel (iOS), `Editor/NotificationsSetup.cs`.
- Statistiques anonymes (docs/STATISTIQUES.md) : compteurs sans identifiant (`Core/StatsProtocol.cs`, `Core/PlayStats.cs`), fonction Stats du module `BasculePush`, rapport `python3 Tools/stats_report.py 30`. Un nouveau compteur : nom dans StatsProtocol, traduction dans PlayStats.OnEvent, ligne dans le rapport, module redéployé avant la version du jeu.
- Essais dans Unity (session sur le PC de Thomas, Unity ouvert sur `Downloads\Bascule_V20.5\Bascule`) : pilote d'essais
  `Runtime/Debug/Autopilot.cs` (éditeur seulement) + `Editor/AutopilotHost.cs`. `powershell -File Tools\Autopilot\run.ps1 -Copy
  -Scenario Tools\Autopilot\essais.txt -Out <dossier> -ProfileBackup <sauvegarde du profil>` recopie le code, joue le scénario
  (toucher un bouton, appeler un écran, lâcher un poids, filmer, régler une valeur du profil) et rend journal et captures ;
  `python Tools\Autopilot\planche.py <dossier> <planche.png>` les assemble. Actions : en-tête de `Autopilot.cs`.
  Toujours sauvegarder le profil de l'éditeur (`%USERPROFILE%\AppData\LocalLow\Orphex\Bascule`) avant et le remettre après.
- `python3 Tools/balance_sim.py 20` : simulation d'équilibrage (pymunk).
- `python3 Tools/game_library.py 80` puis `python3 Tools/player_sim.py 1000 60` : modèle de 1000 joueurs (rétention, pubs, achats). Garder `player_sim.py` (DESIGNS["apres"], paliers, prix) synchronisé avec `Core/Economy.cs` et `Core/HeadCatalog.cs`.
- Paquets optionnels (pub, achats, rappels) : `dotnet build Tools/CompileCheck -p:ExtraDefines="BASCULE_STUBS;BASCULE_UNITYADS;BASCULE_IAP;BASCULE_NOTIFICATIONS;UNITY_ANDROID"` (et `UNITY_IOS`) compile ce code contre `Tools/CompileCheck/PackageStubs.cs`.
- Musique et bruitages : `dotnet run --project Tools/AudioPreview -- Exports/audio` exporte des WAV (dont `demo_partie.wav`, la montée de tension) pour écouter sans Unity.
- Icône (2.0) : composée par `python3 Tools/icone_v20.py Exports/art docs/store/propositions` à partir des dessins du jeu (Basile de départ exporté par `dotnet run --project Tools/ArtPreview -c Release -- Exports/art basile`) ; copier ensuite `docs/store/propositions/logo_officiel.png` dans `Assets/Bascule/Icone/icone_1024.png`. `IconArtist.AppIcon` (Core/UiArt.cs) est l'ancienne icône.
- Aperçus : `dotnet run --project Tools/ArtPreview -- Exports/art`, puis `python3 Tools/render_preview.py Exports/art docs/apercu` et `python3 Tools/scene_preview.py Exports/art docs/apercu ecrans` (écrans 1.4 : duel, classement, premier lancement, vidéos de la boutique : `python3 Tools/screens_preview_v14.py Exports/art docs/apercu`). Toujours regarder les images après une modification des dessins.
- Après toute modification d'un dessin (`Core/*Art*.cs`, `Toon.cs`) : relancer `dotnet run --project Tools/ArtPack -c Release` (images dessinées à l'avance dans `Resources/ArtPack`, chargées au lancement) et augmenter `ArtCache.ArtVersion`. Toute nouvelle image doit être ajoutée à `Core/ArtCatalog.cs` (un test vérifie que le pack est complet).
- Performances (pratiques mobiles) : aucun dessin au lancement (ArtPack), éléments d'interface animés dans leur propre sous-canvas (`Ui.Isolate`), 60 images/s par défaut, rien de transparent dessiné pour rien, écritures disque hors du fil principal.
- Les constantes du squelette (`MascotRig`) et des poids (`WeightArtist`) sont recopiées dans `Tools/scene_preview.py` : les garder synchronisées.

- Fin de partie (`GameOverScreen` dans `UI/Screens.cs`, la carte prend la hauteur de son contenu : méthode `Arrange`) : aperçu `python3 Tools/screens_preview_fin.py Exports/art docs/apercu` (mêmes positions que le code, même contrôle « SERRÉ » ; garder les deux synchronisés).
- Cadeau du jour (`GiftScreen` dans `UI/MetaScreens.cs`, règles `DailyGift` dans `Core/Economy.cs`) : six semaines à thème dans `dailyGiftWeeks` / `dailyGiftThemes` du tuning ; chaque nouvelle série de 7 jours prend la semaine suivante. Aperçu : `python3 Tools/screens_preview_cadeau.py Exports/art docs/apercu` (mêmes positions que le code, même contrôle « SERRÉ » ; garder les deux synchronisés). Un nouveau thème : nom `gift_week_<thème>` dans `Loc.cs`, couleur dans `GiftScreen.WeekColor`.
- Passe de saison (docs/ECONOMIE.md, 3 ter) : deux voies, gratuite et Premium (`SeasonPath`, produit `Shop.CurrentPass`, écran `UI/SeasonScreen.cs`). La voie Premium ne donne que du style ; une pièce Premium se déclare avec `ItemUnlock.Pass` et son palier. Aperçu : `python3 Tools/screens_preview_saison.py Exports/art docs/apercu` (garder synchronisé avec l'écran, même contrôle « SERRÉ »). Annonce de la saison au premier lancement (`UI/SeasonIntroScreen.cs`, trois Basile dessinés à l'avance : `ArtCatalog.SeasonHero`) : même script, images `saison_annonce*.png`.
- Économie (docs/ECONOMIE.md) : les pièces n'achètent que du style (têtes, planches `Core/Cosmetics.cs`, machine à surprises sans doublon avec chances affichées, protège-série). Jamais rien qui change le score. Garder `PLANK_PRICES`, `SURPRISE_PRICE`, `SHIELD_PRICE` de `Tools/player_sim.py` synchronisés (`python3 Tools/player_sim.py 1000 60 economie`).
- Textes : chaque `Text` créé par `Ui.Label` reçoit `FitText`, qui réduit la taille jusqu'à ce que le texte tienne dans sa zone. Les libellés de boutons restent sur une ligne.
- Partage (docs/PARTAGE.md) : titres, frise de tension et résumé dans `Core/Brag.cs` ; carte 9:16 dans `Runtime/UI/ScoreCard.cs`, recopiée dans `Tools/scene_preview.py` (`share_card`, image `docs/apercu/carte_partage.png`) : garder les positions synchronisées.

- Bande-annonce de saison (film dans la forêt, marche de profil, 1080 × 1920, 32 s) : `dotnet run --project Tools/Trailer/Export -c Release -- <travail> Tools/Trailer/tenues.txt 180` (personnages : poses, têtes de trois quarts, pose du jeu ; sons du jeu), puis `python3 Tools/Trailer/bande_annonce.py Exports/art <travail> Exports/video/bande_annonce_saison1.mp4` (ajouter `planche 1.5,9,22` pour des images de contrôle). La vidéo n'est pas dans le dépôt.

## Conventions
- Textes visibles : toujours via `Loc.Get` (FR et EN dans `Core/Loc.cs`), jamais en dur.
- Interface : `UI/Ui.cs` (taille de texte ≥ `Ui.MinFont`, référence 1080 × 1920).
- Animations d'interface communes (cascade des listes, éclats, reflet des boutons, fond vivant, compteur de pièces) : `UI/Juice.cs`, à réutiliser plutôt que d'en réécrire ; elles respectent « Animations réduites » (`Juice.Calm`).
- Un bouton dont on change le texte ensuite doit être créé avec un libellé non vide (sinon `Ui.ButtonLabel` renvoie null).
- Ne jamais renuméroter les têtes (`HeadCatalog`) : leurs identifiants sont sauvegardés chez les joueurs.
- Monétisation : rien qui donne un avantage en partie contre de l'argent ; les pubs imposées passent uniquement par `AdPolicy`. Pubs personnalisées : seulement avec `PrivacyRules.Personalized` (15 ans et plus + accord) ; réseaux et identifiants : `docs/PUBS.md`, `Editor/AdNetworkSettings.cs`.
- Commentaires et documentation en français. Le jeu est publié en français uniquement (`Loc.FrenchOnly`).
- Identité : éditeur Orphex, identifiant `fr.orpheex.bascule`, pages légales dans `docs/site/bascule` (à mettre sur orpheex.fr).
- Fiche App Store (docs/STORE.md) : images des achats mis en avant, des événements et captures avec titre dans `docs/store`, refaites par `python3 Tools/store_listing_assets.py Exports/art docs/apercu docs/store`.
- **Avant chaque envoi à Apple** : lancer `python3 Tools/verif_publication.py ../bacule-ios` (tout doit être OK) et faire passer à Thomas les tests sur iPhone de `docs/AVANT_PUBLICATION.md`. Ne jamais renommer un classement ni une clé Cloud Save sans copier les données (`Tools/copy_leaderboards.py`).
