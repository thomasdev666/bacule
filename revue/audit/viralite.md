# Audit « viralité » de Bascule

Audit en lecture seule (code lu le 22/12/2026). Chaque constat cite le fichier et la ligne. Ce que je n'ai pas pu vérifier est signalé « non vérifié ».

Résumé en trois phrases : le jeu a déjà les bons ingrédients (chute filmable, carte 9:16, duel en direct, fantômes, code ami, notifications), mais **la boucle « je partage → mon ami arrive → il me défie » est cassée à plusieurs endroits** : le message partagé promet un code que le jeu ne sait plus lire, le lien mène à une page d'aide sans bouton d'installation, sur Android l'image ne part pas et le lien de duel n'ouvre pas le jeu. Deuxième manque : **Mon Basile ne se voit presque nulle part chez les autres** (classements, amis, invitations affichent le Basile par défaut) et ne se partage pas. Réparer ces points rapporte plus que n'importe quelle nouvelle fonction ; ensuite, le meilleur levier est un **défi asynchrone par lien** (« bats mon score sur les mêmes poids »), que le code permet presque déjà.

---

## 1. Ce qui est déjà bon

- **Moments à filmer conçus dans le jeu** : chute au ralenti, derniers mots de Basile, photo de la chute sans interface (`Runtime/Game/GameSession.cs:99-103, 1301`), sauvetage chiffré « 97 % ».
- **Carte 9:16** lisible en vignette (logo, polaroïd de la vraie chute, score géant, titre drôle, frise de tension) : `Runtime/UI/ScoreCard.cs`, image `docs/apercu/carte_partage.png`.
- **Titres de partie** (« Mains de beurre », « Funambule de l'extrême ») : l'échec se partage autant que l'exploit (`Core/Brag.cs:52-65`).
- **Bouton Partager qui s'anime seulement quand ça vaut le coup** (record, sauvetage ≥ 95 %, record frôlé) : `Runtime/UI/Screens.cs:1196-1198`. Pas de harcèlement.
- **Duel en direct solide** : lien d'invitation avec code de partie + code ami qui suit la partie recréée (`Core/Duel.cs:186-194`, `GameApp.cs:1037-1050`), invitation en un geste depuis la liste d'amis, notification iPhone très encadrée (amis acceptés, 21 h-8 h, quotas : `docs/NOTIFICATIONS.md`).
- **Fantômes** (`Core/League.cs:219`) : la brique technique d'un défi asynchrone existe déjà.
- **Sécurité des mineurs bien pensée** : pas de chat, pseudos filtrés (`Core/PseudoFilter.cs`), signaler / bloquer, amis réciproques, effacement du compte. C'est conforme à la règle 1.2 d'Apple (filtre, signalement, blocage, contact publié).
- **Mode vidéo** (`Screens.cs:713-717`) et `docs/promo/STRATEGIE_TIKTOK.md` : la stratégie « vidéos d'abord » de `docs/PLAN_10000.md` est la bonne.

---

## 2. Le parcours complet, toucher par toucher

### A. « Je bats mon record → je l'envoie »
1. Fin de partie → **Partager** (1 toucher, bouton secondaire en bas à gauche, `Screens.cs:1150`).
2. Feuille de partage du téléphone → appli → contact → envoyer (3 à 4 touchers).

Ce que reçoit l'ami :
- **iPhone** : l'image 9:16 + le texte (`Plugins/iOS/BasculeShare.mm`). Snapchat, Instagram et TikTok jettent souvent le texte ; il est copié dans le presse-papiers (`GameApp.cs:2082`), bien.
- **Android** : **le texte seul, sans image** (constat P0-3).
- Texte (`Brag.Summary`, `Core/Brag.cs:108-129`) :
  ```
  🏆 Nouveau record sur Bascule : 4 820 points !
  Mon titre : « Funambule de l'extrême », avec un sauvetage à 97 % de la chute 😱

  Tu crois faire mieux ? 😏 Joue exactement la même partie que moi avec le code K7PM-3QXZ
  👉 orpheex.fr/bascule
  ```

### B. « Il installe »
3. L'ami touche `orpheex.fr/bascule` → **page d'aide et de contact, sans bouton App Store ni Google Play** (constat P0-2). Il doit chercher « Bascule » lui-même dans le store.
4. Installation (248 Mo d'après `docs/PLAN_10000.md`), premier lancement : la 1re partie démarre tout de suite (1.6), bien.

### C. « Il me défie »
5. Il cherche où taper le code K7PM-3QXZ : **cet écran n'existe pas** (constat P0-1).
6. Pour un vrai duel, il lui faut mon code ami… qui n'est ni dans le message ni sur la carte. Il doit me redemander, puis Classement → Amis → Ajouter un ami → taper le code → j'accepte → Duel → Défier. **Au moins 8 touchers et deux allers-retours de messages.**

### D. Variante « invitation au duel en direct » (Accueil → Duel → Créer un code → Envoyer l'invitation : 4 touchers + feuille de partage)
- Ami **avec** le jeu, iPhone : lien → page `duel.html` → « Rejoindre le duel » → le jeu s'ouvre et rejoint. 2 touchers. Bien.
- Ami **avec** le jeu, Android : le bouton tente `bascule://duel/…`, que l'appli Android ne déclare pas → rien ne s'ouvre → redirection vers… l'App Store d'Apple (constat P0-4).
- Ami **sans** le jeu : store → installation → le code du duel est perdu (pas de lien différé). Il doit revenir sur le message, retenir le code, ouvrir Duel → « J'ai un code » → le taper. Pendant ce temps l'hôte doit garder l'écran ouvert (« Le duel attend ton ami tant qu'il garde l'écran ouvert », `docs/site/bascule/duel.html`). Installation de 248 Mo + première partie : l'hôte est parti depuis longtemps. **Le duel en direct ne peut pas servir de premier contact** ; il faut un défi qui attend (asynchrone).

---

## 3. Constats

### P0 : la boucle de partage est cassée

#### P0-1. Le message partagé promet un « code défi » que le jeu ne sait plus lire
- **Preuve** : `Core/Brag.cs:126` écrit `brag_challenge` avec `ChallengeCode.Encode(b.Seed)` (« Joue exactement la même partie que moi avec le code {0} », `Core/Loc.cs:204`). `ChallengeCode.TryDecode` n'est appelé que par les tests (`Tests/Bascule.Core.Tests/CoreTests.cs:2004`), jamais par le jeu. `GameMode` n'a que `Infinite, Daily, Duel` (`Core/Profile.cs:7`). L'entrée « J'ai un code défi » décrite dans `docs/DECISIONS.md:42` a disparu ; « J'ai un code » (`Loc.cs:760`) n'accepte que les codes de duel.
- Incohérences voisines : la carte ne porte plus le code (`ScoreCard.cs:208-210`, « Tu fais mieux ? Défie-moi en duel ! ») alors que `docs/PARTAGE.md:56` et `README.md:94` disent le contraire ; le mode vidéo annonce « Nom du jeu et code défi à l'écran » (`Loc.cs:234`) mais n'affiche que « BASCULE · le jeu d'équilibre » (`Loc.cs:235`).
- **Effet** : l'ami le plus motivé (celui qui installe pour relever le défi) cherche où taper le code et ne trouve pas. C'est exactement le joueur qu'il ne faut pas perdre.
- **Correction** : soit (S, tout de suite) remplacer la phrase par une promesse tenue (« Tu crois faire mieux ? Ajoute-moi : code ami 4K7-Q2M ») ; soit (mieux, voir proposition V1) rétablir le défi par code **et** par lien. Mettre à jour `docs/PARTAGE.md`, `README.md`, `creator_hint`.
- Effort S (texte) / L (défi complet). Risque : nul.

#### P0-2. Le lien de tous les partages mène à une page d'aide sans bouton d'installation
- **Preuve** : `Brag.Site = "orpheex.fr/bascule"` (`Core/Brag.cs:35`), imprimé sur la carte (`ScoreCard.cs:156`) et dans le texte. `docs/site/bascule/index.html` est « Aide, contact et confidentialité » : aucun lien `apps.apple.com` ni `play.google.com`, pas de balise `og:image`, pas de `apple-itunes-app` (seul `duel.html` en a).
- **Effet** : celui qui touche le lien voit un texte d'aide. Dans WhatsApp / iMessage, l'aperçu du lien est vide (pas d'image). Chaque partage perd la majorité de ses curieux à cette étape.
- **Correction** : faire de `index.html` une vraie page d'arrivée : logo, GIF ou vidéo de 5 s d'une chute (`docs/promo/bascule_lancement_accroche.mp4` existe), deux boutons de store (détection iPhone / Android en JavaScript), `<meta name="apple-itunes-app" content="app-id=6831568074">`, balises `og:title`, `og:description`, `og:image` (1200 × 630, une capture avec le logo). Déplacer l'aide plus bas ou dans `aide.html` (l'« URL d'assistance » des stores peut rester `…/bascule/`). Écrire `https://` dans le texte partagé (un domaine nu n'est pas toujours cliquable).
- Fichiers : `docs/site/bascule/index.html`, `style.css`, `Core/Brag.cs:35`. Effort S à M. Risque : nul (page statique, aucun traceur à ajouter).

#### P0-3. Android : la carte de score n'est pas partagée, seulement le texte
- **Preuve** : `Runtime/Services/MonetizationServices.cs:645-646` : `#elif UNITY_ANDROID && !UNITY_EDITOR  AndroidShare(text);` et `AndroidShare` fait un `ACTION_SEND` `text/plain` (lignes 669-686). L'image n'est jointe que si le paquet NativeShare est installé (`BASCULE_NATIVESHARE`), or `Packages/manifest.json` ne le contient pas. Non vérifié : le projet de build réel peut l'avoir ajouté à la main.
- **Effet** : sur Android (sortie 1.6 en préparation, et la majorité des collégiens français), le partage est un message texte. La carte, le meilleur support du jeu, ne sort jamais.
- **Correction** : ajouter NativeShare au manifeste (`https://github.com/yasirkula/UnityNativeShare.git`, MIT, gère le `FileProvider`), ou écrire l'équivalent (provider + `EXTRA_STREAM` `image/png`). Ajouter un contrôle dans `Tools/verif_publication.py` côté Android.
- Effort S (paquet) + test sur un vrai téléphone. Risque : faible.

#### P0-4. Android : le lien d'invitation au duel n'ouvre pas le jeu, et renvoie vers l'App Store
- **Preuve** : le schéma `bascule://` n'est déclaré que pour iOS (`Editor/BasculeSetup.cs:59`, `Editor/IosBuildPost.cs:48-64`). Aucun `intent-filter` dans le dépôt (pas de `Assets/Plugins/Android`, `Editor/AndroidAdsPost.cs` n'en ajoute pas). `duel.html` : un seul bouton de store, `https://apps.apple.com/app/id6831568074`, utilisé aussi comme repli automatique après 1,6 s. `docs/NOTIFICATIONS.md` confirme aussi : notification de duel « iPhone seulement ».
- **Effet** : un joueur Android invité touche « Rejoindre le duel », rien ne se passe, puis il atterrit sur l'App Store d'Apple.
- **Correction** : (1) `Editor/AndroidAdsPost.cs` (ou un manifeste personnalisé) : ajouter à l'activité principale un `intent-filter` `VIEW` / `DEFAULT` / `BROWSABLE` pour `bascule://duel` ; idéalement aussi les **App Links** `https://orpheex.fr/bascule/duel.html` (fichier `/.well-known/assetlinks.json`) et les **Universal Links** iOS (`apple-app-site-association` + capacité Associated Domains), ce qui supprime la page intermédiaire pour ceux qui ont le jeu. (2) `duel.html` : détecter Android, bouton Google Play, lien `intent://duel/CODE#Intent;scheme=bascule;package=fr.orpheex.bascule;end` (Chrome ouvre l'appli ou le Play Store tout seul). (3) `GameApp.StoreLink` (`GameApp.cs:1573-1579`) envoie le lien du store **de l'expéditeur** : un iPhone envoie un lien App Store à un ami Android. Le remplacer par la page d'arrivée, qui choisit le bon store.
- Effort M. Risque : faible ; à tester sur Android réel avant la 1.6.

#### P0-5. On ne mesure presque rien du bouche-à-oreille
- **Preuve** : seul `share_score` est traduit en compteur anonyme (`Core/PlayStats.cs:156`). `duel_invite`, `duel_link`, `friend_share`, `duel_brag`, `friend_add`, `duel_join` sont émis (`GameApp.cs:1009, 1283, 1543, 1567, 2894, 2915`) mais n'ont pas de compteur dans `Core/StatsProtocol.cs`.
- **Effet** : impossible de savoir combien d'invitations partent, combien arrivent, ni si une correction améliore la boucle. `docs/PLAN_10000.md` suppose « chaque joueur en amène 0,2 à 0,4 » sans pouvoir le vérifier.
- **Correction** : compteurs sans identifiant `invites` (invitation ou code envoyé), `link_opens` (jeu ouvert par un lien), `friend_adds`, `defi_sent`, `defi_played`, et une étape d'entonnoir `friend1` (premier ami). Procédure de `CLAUDE.md` : nom dans `StatsProtocol`, traduction dans `PlayStats.OnEvent`, ligne dans `Tools/stats_report.py`, module redéployé avant la version.
- Effort M. Risque : nul (compteurs anonymes déjà acceptés).

### P1 : fort impact

#### P1-1. Mon Basile est invisible chez les autres (classements, amis, invitations, fiche du joueur)
- **Preuve** : tout ce qui est publié en ligne passe par `AvatarCatalog.LegacyHead(Profile)` (`Core/Avatar.cs:767-768`), qui vaut **0 (Basile) ou 61 (doré)** dès que `avatarSeason >= 1`, et tous les joueurs y passent au lancement (`GameApp.cs:172`). Concerné : scores mondiaux, du jour et de ligue (`GameApp.cs:415, 1671, 1751, 1753`), profil public du code ami (`GameApp.cs:427`), invitation au duel (`GameApp.cs:1302`). Les métadonnées du classement ne portent que `head` (`UgsLeaderboardService.cs:58`). Seul le duel en direct envoie le vrai avatar (`DuelHello.Avatar`, `GameApp.cs:1250`).
- **Effet** : j'ai passé du temps (et des pièces) sur mon Basile, et dans le classement Amis, sur le podium, dans la fiche du joueur et dans « Léo te défie ! », tout le monde est le même Basile brun. La personnalisation ne sert pas de vitrine, donc elle ne donne pas envie aux autres. C'est le moteur social n°1 des jeux à avatar (on veut la tenue qu'on a vue chez un ami).
- **Correction** : ajouter le code d'avatar (`Profile.avatar.Code`, déjà borné à 96 caractères dans `Core/Duel.cs:351`) : (1) dans les métadonnées de score `{"head":"0","av":"…"}` (`UgsLeaderboardService.cs:58`, lecture à côté de `ParseHead` ligne 680) ; (2) dans le profil public Cloud Save à côté de `pseudo` / `head` (`UgsLeaderboardService.cs:186-188`, `GetPublicProfileAsync`) ; (3) dans `SendDuelInviteAsync`. `LeaderboardEntry` reçoit un champ `Avatar`, l'affichage passe par `AvatarCatalog.HeadOf(head, avatar)` comme le fait déjà `DuelController.cs:51`. Les anciennes versions ignorent la clé inconnue. Dessiner les portraits des autres à la demande, hors du fil principal (`ArtCache.PrepareLook`), avec le Basile par défaut en attendant.
- Fichiers : `Services/LeaderboardService.cs`, `Services/UgsLeaderboardService.cs`, `GameApp.cs`, `UI/Screens.cs` (lignes du classement, podium, fiche du joueur ~2700), `UI/DuelScreens.cs` (liste d'amis, invitation). Effort M à L. Risque : performances d'une liste de 50 portraits composés (limiter aux lignes visibles, garder un cache) ; aucun risque de modération (un avatar n'est fait que de pièces du catalogue).

#### P1-2. Mon Basile ne se partage pas (le bouton « Montrer » des maquettes n'existe pas)
- **Preuve** : `docs/PERSONNALISATION.md:53-54` prévoit « Hasard », « Tenues » et « Montrer (image à partager) » ; `Runtime/UI/AvatarScreen.cs` n'a aucun partage (aucune occurrence de `Share`, et aucune clé `av_show` dans `Loc.cs`).
- **Effet** : le moment où le joueur est le plus fier de son personnage (il vient de finir sa tenue) n'a pas de sortie. Les cartes d'avatar sont un format très partagé chez les 10-15 ans.
- **Correction** : voir proposition V3 (carte « Mon Basile »).
- Effort M. Risque : faible.

#### P1-3. La carte de score ne dit pas qui a joué ni comment le rejoindre
- **Preuve** : `ScoreCard.cs:181` : sous le score, « NOUVEAU RECORD ! » ou « Basile · nom de la tête » ; jamais le pseudo. Le bandeau dit « Défie-moi en duel ! » (`Loc.cs:238`) sans code ami ni code défi. L'image est souvent la seule chose qui survit (Stories, TikTok, capture renvoyée).
- **Effet** : une carte repartagée par un tiers ne permet ni de retrouver le joueur ni de relever le défi.
- **Correction** : sur le bandeau, une ligne utile : « Défi K7PM-3QXZ » (une fois V1 fait) ou « Mon code ami : 4K7-Q2M », et le pseudo filtré au-dessus du score (« Léo · 4 820 »). Option : un petit code QR vers la page du défi (les cartes sont souvent montrées d'écran à écran dans la cour ; un QR se scanne avec l'appareil photo). Garder `Tools/scene_preview.py` (`share_card`) synchronisé.
- Effort S (texte) à M (QR : petit générateur en C# pur dans Core, testable). Risque : le pseudo est déjà public et filtré ; le rendre désactivable (« Afficher mon pseudo sur la carte ») pour les plus prudents.

#### P1-4. Le partage du code ami n'a aucun lien
- **Preuve** : `friend_share_text` = « Ajoute-moi sur Bascule ! Mon code ami : {0} » (`Loc.cs:293`, `GameApp.cs:2895`). Pas de lien, pas d'image. `OnDeepLink` ne connaît que les duels (`GameApp.cs:1004-1016`).
- **Effet** : un ami sans le jeu ne sait pas où aller ; un ami avec le jeu doit ouvrir Classement → Amis → Ajouter → taper.
- **Correction** : lien `https://orpheex.fr/bascule/ami.html?c=4K7Q2M` → `bascule://ami/4K7Q2M` ; `OnDeepLink` ouvre directement la fiche du joueur avec « Ajouter en ami » (l'écran existe, `Screens.cs:2720`). Même page web que le duel (boutons de store si le jeu manque, code à copier).
- Effort M. Risque : faible (la demande d'ami reste à accepter).

#### P1-5. Le duel gagné ne produit qu'un texte
- **Preuve** : `ShareDuelBrag` → `ShareText(duel_brag_text)` (`GameApp.cs:1565-1570`) : « Je joue à Bascule, viens me défier en duel ! Mon code ami… ». Pas d'image, pas le résultat.
- **Effet** : « j'ai battu Léo 4 820 à 3 100 » est le message le plus chargé socialement du jeu (il interpelle une personne précise et son groupe), et il n'existe pas.
- **Correction** : carte « VS » (variante de `ScoreCard`) : les deux Basile face à face, pseudos, scores, « K.O. en 1 min 42 », couronne ; texte « J'ai battu Léo ! Qui est le prochain ? + lien ». Proposer aussi au perdant (« Revanche demandée »). Voir V4.
- Effort M. Risque : montrer le pseudo de l'adversaire sur une image publique : ne l'afficher que pour un **ami accepté** ; contre un inconnu ou un fantôme, écrire « un adversaire ».

#### P1-6. Aucun défi qui attend : tout repose sur le duel en direct
- **Preuve** : les duels entre amis exigent les deux joueurs en même temps (`duel.html` : « Le duel attend ton ami tant qu'il garde l'écran ouvert ») ; les fantômes ne servent qu'au classé et sont tirés au hasard (`FindGhostAsync(avoid, maxAgeDays)`, `Services/LeaderboardService.cs:86`). L'onglet Amis ne compare que le record mondial (`Screens.cs:2045, 2094` : `Boards.World`).
- **Effet** : des collégiens ne sont pas libres au même moment (cours, écrans limités le soir). Les jeux qui tiennent entre amis sont asynchrones (« à ton tour »). Les sources consultées vont dans le même sens : privilégier l'asynchrone au synchrone pour les invitations (blog Jest, voir Sources).
- **Correction** : propositions V1 (défi par lien) et V2 (fantôme d'un ami, classement Amis du jour).

#### P1-7. Rien ne me dit qu'un ami m'a dépassé
- **Preuve** : aucune clé de texte ni logique « dépassé / battu par un ami » (recherche dans `Loc.cs` : rien) ; `SyncFriends` (`GameApp.cs:1356`) ne gère que les demandes et les invitations.
- **Effet** : la rivalité, raison n°1 de revenir dans un jeu de score entre amis, n'est jamais déclenchée.
- **Correction** : au retour à l'accueil, comparer le classement Amis à la dernière photo gardée dans le profil ; si un ami est passé devant : bandeau « Léo t'a dépassé : 5 120 ! » avec « Reprendre ma place » (lance une partie avec la barre d'objectif réglée sur son score, la barre du défi du jour existe déjà : `_dailyBar`, `Screens.cs:598`). Plus tard seulement, la même chose en notification (mêmes garde-fous que `DuelPush` : amis acceptés, 21 h-8 h, 1 par jour).
- Effort M (en jeu). Risque : pression sociale sur des enfants : une seule annonce par jour, ton léger, jamais de compte à rebours.

### P2 : finition

- **P2-1. Page `duel.html` sans image d'aperçu** : `og:title` et `og:description` mais pas d'`og:image` ; l'aperçu du lien dans WhatsApp / iMessage / Snap est une ligne grise. Ajouter une image (S).
- **P2-2. Pas de lien différé** : après installation, le code est perdu. Sans SDK de suivi (à éviter avec des mineurs) : Android, lire le **Play Install Referrer** (`…details?id=fr.orpheex.bascule&referrer=defi%3DK7PM3QXZ`, bibliothèque Google sans identifiant publicitaire) ; iPhone, pas d'équivalent propre : la page copie le code et l'écran « J'ai un code » propose « Coller » (un geste du joueur, pas de lecture automatique du presse-papiers, qui affiche une alerte iOS). Effort M. Non vérifié en pratique sur ce projet.
- **P2-3. Le partage n'est proposé qu'en fin de partie solo.** Autres moments de fierté sans sortie : tête ou objet légendaire (`HeadRevealScreen`), montée de division du lundi (`league_end_title`), palier de saison, série du défi du jour. Un bouton « Montrer » discret sur ces écrans, avec la carte adaptée (M chacun, après V3).
- **P2-4. Codes de créateurs vides** : `PromoCodes.All = { }` (`Core/Promo.cs:36`). Le système est prêt (tête invisible avant le code, logo cousu) mais demande une version du jeu par partenaire. Pour aller vite avec des créateurs : préparer 3 à 5 têtes « créateur » génériques d'avance dans une version, et activer leurs codes sans mise à jour via un petit fichier distant (liste de codes → identifiant de tête déjà présent). Effort M. Risque : Apple, un code ne doit débloquer que du cosmétique gratuit (déjà noté dans `docs/PARTENAIRES.md`).
- **P2-5. Les « emotes » sont des poses hors partie** (`Core/Avatar.cs:60`), pas des réactions. En duel, aucune réaction prédéfinie n'existe (aucune occurrence dans `Core/Duel.cs` ni `Runtime/Duel`). Voir V6.
- **P2-6. Numéro du défi du jour** : `Brag.FirstDay = 1er novembre 2026` (`Brag.cs:39`), le commentaire de `docs/PARTAGE.md:76` dit « à changer pour la date de sortie ». Ne plus y toucher maintenant que des cartes circulent (sinon « le n°12 » change de jour) ; corriger la doc.
- **P2-7. Le défi du jour est le meilleur sujet de conversation (« même partie pour tous ») mais n'a pas de classement Amis.** `GetFriendsAsync(board, ids)` accepte n'importe quel classement : ajouter un sélecteur « Record / Aujourd'hui » dans l'onglet Amis (S à M).

---

## 4. Ce que dit la recherche (web, décembre 2026)

Les sources trouvées sont surtout des blogs de professionnels, pas des études ; les chiffres sont des ordres de grandeur.

- **Facteur K = invitations par joueur × taux d'installation par invitation.** 1,5 invitation × 20 % = 0,3. À lire avec la rétention des invités (blog Playio). Bascule ne mesure aucun des deux termes (P0-5).
- **Un bouton « Partager » générique ne suffit pas** ; ce qui marche : une demande personnelle à un ami précis, un lien avec un bel aperçu, l'asynchrone plutôt que le direct, et le moins d'étapes possible entre le lien et le jeu. Un test publié annonce 25 % de joueurs qui invitent et 2 arrivées par inviteur, avec un jeu qui se lance dans le navigateur sans installation (blog Jest ; chiffres d'un éditeur qui vend sa plateforme, à prendre avec prudence).
- **Vidéos courtes** : un jeu dont le principe se comprend en moins de 3 secondes se diffuse ; les moments drôles ou inattendus font filmer, et les spectateurs refont leur propre vidéo (AppMagic, FoxData). Bascule coche la case (une planche qui penche se comprend en une seconde).
- **Lien différé** : Firebase Dynamic Links s'arrête (la FAQ de Firebase annonce le 11 janvier 2027) ; sans SDK tiers, restent Universal Links / App Links (ouvrir l'appli installée) et, sur Android, le Play Install Referrer.
- **Règles pour un public jeune** :
  - Apple 1.2 (contenu créé par les joueurs) : filtre, signalement, blocage, contact publié. Déjà en place pour les pseudos.
  - Apple 3.2.2 (x) : interdit de **forcer** à noter, télécharger d'autres applis ou « autres actions liées au store » pour accéder à un contenu ; l'appli peut récompenser des actions **dans** l'appli. Apple sanctionne ce qui gonfle les classements du store. Conséquence : **ne jamais récompenser l'envoi d'un partage ni une installation** ; une récompense de style liée à une action de jeu avec un ami (jouer un duel ensemble, devenir amis réciproques, ce que fait déjà la tête Duo) reste du bon côté. Aucune source officielle ne dit explicitement qu'un parrainage cosmétique est permis : le décrire dans les notes de vérification.
  - Apple 4.5.3 : pas de notifications non sollicitées. Les garde-fous de `DuelPush` y répondent ; les garder pour toute nouvelle notification sociale.
  - Apple 5.1.4 et 2.3.8 : ne pas se présenter comme « pour enfants » hors catégorie Enfants ; données de mineurs = politique de confidentialité et lois applicables.
  - Google Play (Familles) : une « fonction sociale » est l'échange de contenu libre ; si des enfants sont dans le public visé, rappel de sécurité en ligne avant tout échange libre et contrôle par un adulte. Bascule n'a pas d'échange libre (pseudo filtré, réactions prédéfinies) : rester dans ce cadre évite ces obligations, et bien le déclarer dans le questionnaire de classification.
  - CNIL (8 recommandations, 2021) : moins de 15 ans = consentement conjoint enfant + parent pour les traitements fondés sur le consentement ; protection par défaut ; pas d'interfaces trompeuses ni de mécanismes faits pour retenir. Conséquences : liens de défi **sans donnée personnelle** (pas de pseudo dans l'adresse, pas d'identifiant de joueur lisible), pas de carnet d'adresses, pas de compte à rebours sur les invitations, pseudo sur la carte désactivable.

---

## 5. Mécanismes proposés, classés par impact sur le bouche-à-oreille

### V1. Défi asynchrone par lien : « Bats mon score sur les mêmes poids » (impact le plus fort)
- **Idée** : après une partie, « Défier un ami » crée un lien `https://orpheex.fr/bascule/defi.html?g=K7PM3QXZ&s=4820`. L'ami touche : le jeu s'ouvre sur « Défi : 4 820 points à battre, mêmes poids », une partie avec la barre d'objectif. À la fin : « Tu as battu le défi de 320 points ! » → **« Renvoyer le défi »** avec son propre score (ping-pong : chaque partie produit un nouveau message). Si l'ami n'a pas le jeu, la page montre le score à battre, les boutons de store et le code à taper après installation. Le défi n'expire pas, personne n'attend personne.
- **Existe déjà** : `ChallengeCode` (graine ↔ code, contrôle d'erreur, testé), la graine fait toute la partie (`GameApp.cs:909-913`, `SpawnSequence`), la barre d'objectif du défi du jour (`Screens.cs:598`), l'analyse des liens (`DuelRules.Param`, `Core/Duel.cs:219`), la page `duel.html` à copier, `OnDeepLink`.
- **À ajouter** : `Core/ChallengeLink.cs` (lien ↔ graine + score, en C# pur, testé) ; `GameApp.OnDeepLink` (chemin `defi`) et entrée « J'ai un code » qui accepte aussi un code défi (les deux formats se distinguent par la longueur : 8 caractères avec contrôle contre 6) ; `GameApp.PlayChallenge(seed, target)` ; texte et bandeau de la carte (`Brag.Summary`, `ScoreCard`) ; écran de fin (victoire / défaite contre le défi, bouton « Renvoyer ») ; `docs/site/bascule/defi.html` ; textes `Loc` ; compteurs `defi_sent` / `defi_played`.
- **Points à trancher** : (1) une partie à graine connue peut être rejouée pour l'apprendre : ne pas envoyer son score au classement mondial (ou seulement la première tentative), comme le duel ; (2) la « partie spéciale » ne change que pièces, XP et coffre (`Core/Economy.cs:553, 588, 594`), donc pas la suite de poids : à confirmer par un test « même graine, deux profils différents → mêmes poids » (non vérifié pour `spawn.firstGameOpening` de la toute première partie : l'exclure du défi).
- **Effort** : L (1 à 2 jours avec tests et page web). **Risque** : faible. Aucune donnée personnelle dans le lien (graine + score). Pas de pseudo dans l'adresse : la page dit « Ton ami a fait 4 820 ». Pas de serveur.

### V2. Défier le fantôme d'un ami + classement Amis du jour
- **Idée** : dans la liste d'amis, si l'ami n'est pas en ligne, « Défier son fantôme » : on joue contre sa dernière partie enregistrée, avec l'écran partagé du duel (sa planche en haut). Résultat visible par lui à sa prochaine ouverture (« Léo a battu ton fantôme ! Revanche ? »).
- **Existe déjà** : enregistrement, publication et relecture des fantômes (`Core/League.cs:219`, `GameApp.PublishGhost` ligne 1164, `Duel.StartGhost` ligne 1152, pastille « FANTÔME »).
- **À ajouter** : `ILeaderboardService.GetGhostAsync(playerId)` (lecture directe de la donnée publique `ghost` d'un joueur, au lieu du tirage au hasard) ; bouton dans `FriendPickerScreen` / liste d'amis de `DuelScreens.cs` ; un petit message public « fantôme battu par X » sur le modèle de `duel_to` ; enregistrer aussi un fantôme en duel amical (aujourd'hui seulement en classé). Scénarios dans `Tests/Bascule.Duel.Tests` (règle du projet).
- **Effort** : M à L. **Risque** : faible (amis acceptés seulement, joueur bloqué exclu comme aujourd'hui) ; pas de points de ligue (sinon arrangement entre amis, même règle que les duels amicaux).

### V3. Carte « Mon Basile » à partager, et avatars visibles partout
- **Idée** : bouton « Montrer » sur Mon Basile : carte 9:16 avec le personnage en pied sur son podium, sa planche, sa pose (les emotes servent enfin à quelque chose hors du jeu), pseudo, niveau, division de ligue, record, « Ajoute-moi : 4K7-Q2M » + lien d'ami (P1-4). Et corriger P1-1 pour que ce Basile soit celui que les autres voient.
- **Existe déjà** : toute la chaîne de rendu d'image (`ScoreCard` : caméra dédiée, canevas, PNG, partage), le rendu de Basile en pied (`MascotView`, aperçu de `AvatarScreen`), les poses.
- **À ajouter** : `UI/AvatarCard.cs` (ou un mode de `ScoreCard`), bouton + `Loc` (`av_show`), maquette dans `Tools/screens_preview_basile.py` (contrôle « SERRÉ »), partie « avatar en ligne » de P1-1.
- **Effort** : M (carte) + M à L (avatars en ligne). **Risque** : faible ; l'avatar n'est composé que de pièces du catalogue (rien à modérer). Peau, forme du visage et nez restent gratuits : la carte ne doit jamais afficher de rareté ou de prix sur ces éléments.

### V4. Carte de duel « VS » et revanche
- Détail en P1-5. **Existe** : `DuelResultScreen` (deux colonnes, couronne, scores, temps), `ScoreCard`. **Ajouter** : variante de carte, texte, bouton pour le perdant aussi. **Effort** : M. **Risque** : pseudo de l'adversaire seulement s'il est un ami accepté.

### V5. « Revoir la chute » : rejeu des dernières secondes, prêt à filmer
- **Idée** : sur l'écran de fin, « Revoir » rejoue les 6 à 8 dernières secondes en plein écran, sans interface, avec le ralenti final, le titre de la partie et « BASCULE » incrustés ; le joueur lance l'enregistrement d'écran de son téléphone (ou étape 2 : export MP4).
- **Existe déjà** : le jeu sait enregistrer une partie en photos (5 par seconde) et la rejouer dans une vue (`GhostRecorder`, `GhostPlayback`, `Duel/OpponentView.cs`), le ralenti, les derniers mots, le mode vidéo.
- **À ajouter** : étape 1 (sans module natif) : garder en mémoire les photos des 8 dernières secondes de toute partie solo, écran `ReplayScreen` qui les rejoue en grand avec interpolation. Étape 2 (plus tard) : export MP4 par un module natif (déjà repéré dans `docs/PARTAGE.md` § 5), à tester en mémoire et en chauffe.
- **Effort** : L (étape 1), L + risque technique (étape 2). **Risque** : fidélité du rejeu à 5 photos/s pour une chute rapide (monter à 15-20/s sur les dernières secondes ; non vérifié). Pas de risque de modération (pas de caméra ni de micro du joueur).

### V6. Réactions prédéfinies en duel (pas de chat)
- **Idée** : 4 à 6 réactions à toucher pendant et après un duel (« 😱 », « Bien joué ! », « Revanche ? », Basile qui transpire), affichées sur la bande de l'adversaire. Les duels deviennent drôles à regarder à deux dans la cour, et à filmer.
- **Existe** : le canal de messages du duel (`Core/Duel.cs`, format extensible, les anciennes versions ignorent la fin du message), la bande adverse (`DuelHudScreen`).
- **À ajouter** : un type de message « réaction » (un octet), limite d'une réaction toutes les 2 s, interrupteur « Réactions » dans les réglages, coupées d'office contre un joueur bloqué ; scénarios dans `Tests/Bascule.Duel.Tests`. Quelques réactions supplémentaires en récompense de style (pièces, saison).
- **Effort** : M. **Risque** : liste fermée, donc rien à modérer ; éviter les réactions moqueuses (pas de « nul », pas de rire sur la chute de l'autre).

### V7. Parrainage en style uniquement, sans récompenser le partage
- **Existe** : tête « Duo » pour 1 ami réciproque (`Core/HeadCatalog.cs:507`, `UnlockKind.Friends`).
- **À ajouter** : une petite échelle liée à des **actions de jeu à deux**, pas à des envois : 1er duel joué contre un ami → planche « Duo » ; 3 amis réciproques → tenue assortie ; 10 duels amicaux → pose à deux. Les deux joueurs gagnent (le nouveau aussi). Afficher la progression dans l'onglet Amis (aujourd'hui « Ajoute tes amis… » sans raison de le faire, `Loc.cs:271`).
- **Effort** : S à M (ajouter des objets à la **fin** des catalogues, jamais renuméroter ; `Tools/player_sim.py` à synchroniser). **Risque** : Apple 3.2.2 : ne rien donner pour un partage ou une installation en soi ; plafonner (pas de course à 50 amis) ; pas de durée limitée.

### V8. Codes de créateurs et compétitions de classe
- **Créateurs** : P2-4 (têtes prêtes d'avance, codes activables à distance). Un créateur donne son code en vidéo, ses abonnés portent « sa » tête dans le classement (visible grâce à P1-1).
- **Classe / groupe d'amis** : pas de groupe nommé librement (ce serait du contenu à modérer, et un nom de classe + collège est une donnée qui localise des mineurs). À la place : le **classement Amis de la semaine** (remis à zéro le lundi comme la ligue, podium avec les avatars, carte à partager « Podium de la semaine »), qui donne le même effet « classement de la classe » sans aucun texte libre. Pour la « compétition d'école » de `docs/PLAN_10000.md`, un code défi de la semaine fixe (V1) épinglé par l'organisateur suffit.
- **Effort** : M. **Risque** : faible.

### V9. Moments « à filmer » supplémentaires (peu coûteux)
- Mode vidéo : afficher vraiment le code défi (promis par `creator_hint`), et le proposer une fois, après un premier record partagé, au lieu de le laisser dans les réglages.
- Après un sauvetage ≥ 97 % : une demi-seconde de zoom sur le visage de Basile (image de vignette idéale).
- Titre de la partie affiché en grand pendant la chute au ralenti (il n'apparaît aujourd'hui que sur l'écran de fin), pour qu'une vidéo d'écran se termine sur la chute + « Mains de beurre ».
- **Effort** : S chacun. **Risque** : nul. À faire avec l'équipe « ressenti de jeu » pour ne pas doubler le travail.

---

## 6. Les 10 actions que je ferais en premier

| # | Action | Constat | Effort | Impact / effort |
|---|---|---|---|---|
| 1 | Page d'arrivée `orpheex.fr/bascule` : boutons App Store / Google Play, image d'aperçu `og:image`, vidéo de 5 s ; `https://` dans le texte partagé | P0-2, P2-1 | S à M | Très fort : chaque partage déjà envoyé en profite |
| 2 | Texte partagé : retirer la promesse du code inutilisable (mettre le code ami en attendant V1) ; corriger `creator_hint` et les docs | P0-1 | S | Très fort |
| 3 | Android : image dans le partage (NativeShare ou `FileProvider`) | P0-3 | S | Très fort avant la 1.6 |
| 4 | Android : `intent-filter` `bascule://`, page `duel.html` avec Google Play et lien `intent://`, lien de store neutre dans `duel_brag_text` | P0-4 | M | Fort avant la 1.6 |
| 5 | Compteurs anonymes de la boucle (invitations, liens ouverts, amis ajoutés, défis) | P0-5 | M | Fort : sans eux, on pilote à l'aveugle |
| 6 | Défi asynchrone par lien et par code (« bats mon score, mêmes poids »), avec « Renvoyer le défi » | V1, P1-6 | L | Le meilleur levier nouveau |
| 7 | Avatars réels dans les classements, la liste d'amis, la fiche du joueur et les invitations | P1-1 | M à L | Fort : la personnalisation devient une vitrine |
| 8 | Carte « Mon Basile » (bouton « Montrer ») + pseudo et code sur la carte de score + lien d'ami `ami.html` | P1-2, P1-3, P1-4, V3 | M | Fort |
| 9 | Carte « VS » après un duel + annonce « Léo t'a dépassé » à l'accueil + classement Amis du jour / de la semaine | P1-5, P1-7, P2-7 | M | Moyen à fort (fait revenir) |
| 10 | Défier le fantôme d'un ami, puis réactions prédéfinies en duel, puis « Revoir la chute » | V2, V6, V5 | L | Moyen ; à lancer quand 1 à 9 sont mesurés |

---

## 7. Limites de cet audit

- Aucun build ni test lancé (consigne) : les comportements Android et iPhone sont déduits du code, pas observés sur téléphone.
- Je n'ai pas accès au projet de build réel (`../bacule-ios`, projet Android) : la présence de NativeShare ou d'un manifeste Android ajouté à la main n'est pas vérifiable ici.
- La recherche web a surtout rendu des blogs de vendeurs ; je n'ai trouvé aucune étude chiffrée récente sur les jeux « de cour d'école » en France. Les règles Apple citées viennent de la page officielle lue ce jour ; celles de Google et de la CNIL viennent de résumés de recherche et sont à relire sur les pages officielles avant de s'y appuyer.

## Sources

- [App Review Guidelines (Apple)](https://developer.apple.com/app-store/review/guidelines/)
- [Règlement Familles de Google Play](https://support.google.com/googleplay/android-developer/answer/9893335?hl=en)
- [CNIL : les droits numériques des mineurs](https://www.cnil.fr/fr/les-droits-numeriques-des-mineurs) et [les 8 recommandations](https://cnil.fr/fr/la-cnil-publie-8-recommandations-pour-renforcer-la-protection-des-mineurs-en-ligne)
- [Jest : The Return of Virality](https://about.jest.com/blog/the-return-of-virality/)
- [Playio : viral coefficient and organic uplift](https://blog.playio.co/viral-coefficient-organic-uplift-mobile-games)
- [AppMagic : what developers can find on TikTok](https://appmagic.rocks/blog/tiktok-trends-mobile-games)
- [FoxData : classement des jeux mobiles, mai 2026](https://foxdata.com/fr/blogs/global-mobile-game-rankings-may-2026-top-15-downloads-revenue/)
- [Firebase : FAQ sur l'arrêt de Dynamic Links](https://firebase.google.com/support/dynamic-links-faq)
- [Branch : life after Firebase Dynamic Links](https://www.branch.io/resources/blog/life-after-firebase-dynamic-links-three-paths-to-a-better-deep-linking-stack/)
- [TechCrunch 2014 : Apple rejette les applis qui récompensent le partage](https://techcrunch.com/2014/06/09/apple-begins-rejecting-apps-that-offer-rewards-for-video-views-social-sharing)
