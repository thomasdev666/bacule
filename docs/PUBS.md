# Pubs : mieux payées, sans en montrer plus

Objectif : chaque pub rapporte plus (eCPM), sans ajouter une seule pub imposée. Trois leviers, du plus fort au plus faible :

1. **Plus de réseaux en enchères dans LevelPlay.** Chaque pub est mise aux enchères entre tous les réseaux branchés. Plus il y a d'acheteurs, plus le prix monte.
2. **Pubs personnalisées** (1.4) : avec l'accord du joueur (15 ans ou plus), puis la demande de suivi d'iPhone. Elles se paient souvent 2 à 3 fois plus cher.
3. **Plus de pubs choisies**, toujours au choix du joueur (1.4) : coffre gratuit, doubler le coffre, tête et planche exclusives. Les vidéos récompensées sont les mieux payées.

Règles des pubs imposées (`AdPolicy`, section `ads` de `bascule_tuning.json`) : pas avant la 6e partie ; **jamais pendant les 4 premières parties de chaque lancement du jeu** (1.4 : un joueur de longue date ne voit plus de pub dès sa première partie) ; ensuite au plus une toutes les 4 parties et 3 minutes ; jamais après un record, une nouvelle tête, une vidéo choisie ou une partie de moins de 25 s. Un retour dans le jeu après plus de 30 min en arrière-plan compte comme un nouveau lancement.

## 2.0 : plus de pub imposée entre les parties
Les interstitiels sont coupés (`ads.interstitialEnabled: false` dans `bascule_tuning.json`) : ils rapportaient peu et faisaient
partir les nouveaux joueurs. Le jeu ne les charge même plus. Il reste la **bannière** pendant les parties solo et les
**vidéos récompensées** choisies par le joueur. Tout ce qui parle d'interstitiel plus bas ne sert que si on les rallume
(remettre `true`, rien d'autre à changer). « Retirer les publicités » enlève la bannière ; il est proposé une fois, après
`removeAdsHintAfterGames` parties.

## Ce que le code fait déjà (1.4)

| Sujet | Où |
|---|---|
| Âge (année de naissance), choix des pubs, réglage « Pubs personnalisées » | `Core/Privacy.cs`, `UI/OnboardScreens.cs`, réglages |
| Consentement transmis à LevelPlay et aux réseaux (Google, AppLovin, Meta, Unity, Chartboost, InMobi) | `LevelPlayAdService.ApplyPrivacy` |
| Moins de 15 ans : pas de personnalisation, signalé « enfant » à toutes les régies, pas de demande de suivi | `PrivacyRules.ChildDirected` |
| Demande de suivi d'iPhone (ATT), seulement après l'accord dans le jeu | `Plugins/iOS/BasculeTracking.mm`, `TrackingPermission` |
| Texte de la demande de suivi, 84 identifiants SKAdNetwork (tous les grands réseaux) | `Editor/IosBuildPost.cs`, `Editor/AdNetworkSettings.cs` |
| Identifiant AdMob (iPhone et Android) ajouté au build s'il est rempli | `AdNetworkSettings.AdMobIosAppId`, `AdMobAndroidAppId` |
| La régie ne démarre qu'une fois l'âge et le choix connus | `GameApp.StartAds` |

## À faire de ton côté, dans l'ordre

### 1. Choisir les réseaux (LevelPlay → Setup → Networks)

Commence par ces cinq. Ce sont les plus gros acheteurs en France, et ils sont tous en enchères (« bidding ») : aucun réglage de prix à faire.

| Réseau | Compte à créer | Ce que LevelPlay demande |
|---|---|---|
| **AppLovin** | dash.applovin.com | Report Key, SDK Key, puis une zone « Rewarded » et une « Interstitial » |
| **Google AdMob** | admob.google.com | Identifiant d'app (`ca-app-pub-…~…`), un bloc récompensé et un interstitiel |
| **Meta Audience Network** | business.facebook.com | Identifiant d'app Meta et des placements (compte Business vérifié) |
| **Mintegral** | mintegral.com | App Key, App ID, placements |
| **Liftoff (Vungle)** | publisher.vungle.com | App ID, référence des placements |

Ensuite, si tu veux aller plus loin : Pangle, InMobi, Moloco, DT Exchange, Chartboost.

Pour chaque réseau, remplis aussi **ses informations de paiement** (banque, formulaire fiscal). Chaque réseau te paie séparément, chaque mois, au-dessus d'un minimum.

### 2. Installer les adaptateurs dans Unity

Unity → **Ads Mediation → Network Manager** → **Install** sur chaque réseau activé dans le tableau de bord. Puis `Assets → External Dependency Manager → Android Resolver → Force Resolve`.

Ces modules sont installés dans le projet Unity de `Downloads\Bascule_V20.5\Bascule`, pas dans Git, comme LevelPlay.

### 3. Google AdMob : l'identifiant d'app, obligatoire

Sans lui, **le jeu plante au lancement** dès que l'adaptateur AdMob est installé. Mets-le dans `Assets/Bascule/Scripts/Editor/AdNetworkSettings.cs` :

```csharp
public const string AdMobIosAppId = "ca-app-pub-XXXXXXXXXXXXXXXX~YYYYYYYYYY";
public const string AdMobAndroidAppId = "ca-app-pub-XXXXXXXXXXXXXXXX~ZZZZZZZZZZ";
```

Ce n'est pas un secret. L'app iPhone et l'app Android ont chacune le leur.

### 4. Vérifier avant d'envoyer

Réglages du jeu : touche 7 fois la ligne de version pour voir l'état de la régie, puis 7 fois de plus pour ouvrir le **Test Suite LevelPlay** au lancement suivant. Il montre chaque réseau, son adaptateur et une pub de test.

### 5. App Store et Google Play

- **App Store Connect → Confidentialité de l'app** : les données de la régie deviennent « utilisées pour vous suivre » (voir `docs/APP_STORE.md`).
- **Google Play Console → Contenu de l'app** :
  - Identifiant publicitaire : **Oui**, pour la publicité.
  - Section sécurité des données : remplie le 30 décembre 2026, détail dans `docs/essais/RESULTATS.md` (« Android 53 dans la Play Console »). À revoir si une régie est ajoutée ou retirée.
- **Politique de confidentialité** (`docs/site/bascule/confidentialite.html`) : déjà mise à jour (âge, consentement, réseaux). À remettre en ligne.

## Des pubs imposées courtes

Le jeu ne peut pas choisir la durée d'une pub : c'est le réseau qui l'envoie. On la règle dans le tableau de bord de chaque réseau, sur le bloc **interstitiel** seulement (les vidéos récompensées sont choisies par le joueur, elles peuvent rester longues) :

- **Google AdMob** : dans le bloc interstitiel, garder seulement les pubs « display » (texte, image, rich media) et décocher la vidéo, si tu veux des pubs imposées vraiment courtes (elles se paient un peu moins).
- **Unity Ads, Liftoff, Mintegral, Pangle et les autres** : sur le placement interstitiel, choisir une pub **passable** (bouton « Passer » ou croix après 5 s) quand le réseau le propose.

## État au 12/11/2026 (iPhone seulement : le jeu n'est pas encore sur Google Play)

- **Google AdMob** : compte **validé le 22/11/2026** (éditeur `pub-3087780473555937`, ligne DIRECT présente dans `orpheex.fr/app-ads.txt`). App iOS associée à l'App Store (`ca-app-pub-3087780473555937~5965751815`) ; app Android `ca-app-pub-3087780473555937~7771510278` (blocs bannière `…/1667322260`, interstitiel `…/2788832249`, récompensé `…/7849587239`), à associer à sa fiche Google Play dès la sortie (AdMob → Applications → Paramètres → Associer à un store), puis vérification de l'app par AdMob.
- **Liftoff** : app créée (App ID `6af5f5eab828b7d5f62cc750`), placements Interstitiel `DEFAULT-2531405` et Récompensé `BASCULE-7622057` (à saisir dans LevelPlay → Instances) ; validation en attente de la lecture du fichier `app-ads.txt`.
- **Mintegral** : compte en cours de validation ; clés à saisir ensuite dans LevelPlay (APP Key dans « APP Setting », Skey et Secret dans Account → API Tools).
- **Unity Ads et ironSource Ads** (LevelPlay) : lignes ajoutées (liste d'Unity : Monetization → Settings → Organization → App-ads.txt ; ironSource : éditeur `698899`). Dans Unity, renseigner ensuite l'« App-ads URL » si la page le demande.
- **AppLovin** : inscription faite, compte en attente de confirmation par AppLovin.
- **Pangle** : app « Bascule » créée (ID 8932945, en test) ; compléter les informations de l'entreprise pour l'activer, puis créer les placements. Sa ligne app-ads.txt viendra ensuite.
- **InMobi** : compte créé (ORPHEE X), app Bascule iOS (App Key 10000254834) avec placements ; liste app-ads.txt d'InMobi ajoutée (ligne DIRECT `8a84b603e05f47fbbef99ff2d12ba74b`).
- **Chartboost** : app Bascule créée (en attente de l'intégration du SDK, normal) ; créer des emplacements en enchères (« bidding ») seulement.
- **DT Exchange** : inscription en cours de vérification.
- **Meta Audience Network** : pas commencé (la page « Monétisation » de Meta Business Suite concerne les Pages Facebook, pas les applis).
- **app-ads.txt** : en ligne sur https://orpheex.fr/app-ads.txt depuis le 12/11/2026 (vérifié : texte brut, accessible aux robots de Google). Version complète dans `docs/site/app-ads.txt`, à publier à la racine de orpheex.fr (le site du développeur indiqué sur la fiche App Store est `https://orpheex.fr/bascule`).

Chaque nouvelle régie donne sa ligne : l'ajouter à la fin du fichier. Les adaptateurs installés dans Unity avant un build peuvent être activés plus tard depuis LevelPlay, sans nouvelle version ; un adaptateur absent du build demande une nouvelle version.

## Branchés dans LevelPlay (12/11/2026)

Instances Rewarded et Interstitial actives et ajoutées aux groupes de médiation (enchères, All Countries) pour : ironSource, Unity Ads, Liftoff, Google AdMob, InMobi, Chartboost. Blocs AdMob iOS : interstitiel `ca-app-pub-3087780473555937/4650789819`, récompensé `ca-app-pub-3087780473555937/9212676344`. « Google AdMob Native » laissé vide (pas de pub native dans le jeu). Restent à brancher dès validation de leur compte : AppLovin, Mintegral, DT Exchange, Pangle.

## Plafond côté LevelPlay (12/11/2026)

Ad unit **Interstitial_iOS** (Setup → Ad units → Advanced settings) : **Capping 6 par jour**, **Pacing 1 pub toutes les 10 minutes**. S'applique tout de suite à toutes les versions installées, en plus des règles du jeu (`AdPolicy`). Mis en place après un retour de joueur (« une pub à chaque partie »).

## Bannière (1.5)

La plus petite (320 × 50 points), en bas de l'écran, **seulement pendant une partie solo** : jamais la 1re partie de chaque lancement, la 2e oui, puis une sur deux ; jamais en duel, jamais pour ceux qui ont acheté « sans pubs » (l'achat retire aussi la bannière), pas pendant les 3 premières parties d'un nouveau joueur. Elle disparaît en pause, à la chute et sur l'écran de fin. Pas de pub imposée juste après une partie avec bannière. Le monde remonte d'un rien pendant ces parties pour qu'elle ne touche pas les pieds de Basile. Règles : `Core/Economy.cs` (`BannerPolicy`), réglages `ads.banner*` du tuning.

À faire une fois :
1. LevelPlay → **Setup → Ad units** → app Bascule iOS → ajouter une unité **Banner** ; rafraîchissement **30 s** (le meilleur compromis : deux fois plus d'affichages qu'à 60 s, sans descendre sous le minimum conseillé par les régies). Fait le 14/11/2026 : unité **Banner** iOS `358ljy0tx574p6cx`, rafraîchissement 30 s, dans `GameApp.AdIds.LevelPlayBanner`. Instances Banner ajoutées le même jour (enchères, All Countries) : Chartboost, Unity Ads (`BP_Banner_iOS`), Liftoff (`BANNER-2891667`), InMobi (son propre numéro d'emplacement, pas celui de Liftoff) ; ironSource automatique. AdMob : bloc « Bannière » à vérifier.
2. Pour chaque réseau déjà branché (ironSource, Unity Ads, Liftoff, Google AdMob, InMobi, Chartboost) : créer un emplacement **bannière** dans son tableau de bord (AdMob : nouveau bloc de type « Bannière » dans l'app Bascule iOS ; Unity Ads : placement Banner), le saisir dans LevelPlay → **Setup → SDK Networks**, puis l'ajouter au groupe de médiation de la bannière (enchères, All Countries).
3. Rien à ajouter dans `app-ads.txt` : mêmes régies.

**À surveiller : les clics par erreur.** On vise en touchant n'importe où, et la bannière est là où le pouce se pose parfois : une touche qui commence dessus ouvre la pub. Dans LevelPlay → Reports, regarder le **taux de clic (CTR) de la bannière** les premiers jours : normal sous 1 à 2 % ; nettement au-dessus, ce sont des clics par erreur (les régies peuvent couper le compte) : prévenir Claude pour éloigner la bannière (marge plus grande, ou en haut).

Calcul (14/11/2026, `Tools/player_sim.py`, réglages de la 1.5) : environ 1,3 affichage de bannière par jour de jeu, pubs imposées divisées par deux environ (0,11 → 0,06 par jour), revenu pub à peu près égal ou un peu plus haut selon le prix réel des bannières ; mêmes chiffres de joueurs qui reviennent.

## Régies à bibliothèque dynamique (plantage au lancement de la 1.4 build 21)

InMobiSDK et AppLovinSDK sont des bibliothèques **dynamiques** : le Podfile d'External Dependency Manager ne les liait qu'à UnityFramework, l'app ne les embarquait pas et iOS la fermait au lancement. `Editor/IosPodfileFix.cs` les ajoute à la cible `Unity-iPhone` du Podfile après chaque build iOS (vérifié sur les binaires le 13/11/2026 ; les autres régies sont statiques). **À chaque nouvelle régie : vérifier si son SDK est dynamique et l'ajouter à la liste.**

## Adaptateurs installés dans Unity (fait le 12/11/2026)

Network Manager : AppLovin, Chartboost, DT Exchange, Google (AdMob), InMobi, Liftoff Monetize, Mintegral, Pangle sont installés et à jour (Unity Ads et ironSource inclus). Ils peuvent donc être activés depuis LevelPlay sans nouvelle version. À refaire seulement si on ajoute une nouvelle régie.

## Tous les liens pour brancher les réseaux

Dans LevelPlay : **Setup → SDK Networks**, choisir le réseau, entrer ses identifiants, puis ses blocs (interstitiel et récompensé) pour iPhone et pour Android. Guide général : https://docs.unity.com/grow/levelplay/platform/get-started/networks

| Réseau | Créer le compte | Guide LevelPlay (identifiants à copier) |
|---|---|---|
| Unity Ads | https://cloud.unity.com | https://docs.unity.com/en-us/grow/levelplay/sdk/unity/networks/guides/unity-ads |
| Google AdMob | https://admob.google.com | https://docs.unity.com/en-us/grow/levelplay/sdk/unity/networks/guides/google-admob |
| Meta Audience Network | https://business.facebook.com | https://docs.unity.com/en-us/grow/levelplay/sdk/unity/networks/guides/meta-audience-network |
| AppLovin | https://dash.applovin.com | https://docs.unity.com/en-us/grow/levelplay/sdk/react/networks/guides/applovin |
| Mintegral | https://www.mintegral.com | https://docs.unity.com/en-us/grow/levelplay/sdk/android/networks/guides/mintegral |
| Liftoff Monetize (Vungle) | https://publisher.vungle.com | https://docs.unity.com/grow/levelplay/sdk/unity/networks/guides/liftoff-monetize |
| Pangle | https://www.pangleglobal.com | https://docs.unity.com/en-us/grow/levelplay/sdk/unity/networks/guides/pangle |
| Moloco | https://www.moloco.com | https://docs.unity.com/en-us/grow/levelplay/sdk/android/networks/guides/moloco |
| DT Exchange (Digital Turbine) | https://console.fyber.com | https://docs.unity.com/en-us/grow/levelplay/sdk/unity/networks/guides/dt-exchange |
| Chartboost | https://dashboard.chartboost.com | https://docs.unity.com/en-us/grow/levelplay/sdk/android/networks/guides/chartboost |
| InMobi | https://publisher.inmobi.com | dans la liste « Mediated networks » de la doc LevelPlay |

Unity Ads, Mintegral, Liftoff et l'enchère Google ont une **configuration automatique** dans LevelPlay (ils créent l'app et les blocs pour toi) : commence par eux. Chartboost et DT Exchange n'acceptent plus que des blocs en enchères (« bidding ») : ne crée pas de blocs à prix fixe. Liste complète des réseaux et des versions d'adaptateurs : https://docs.unity.com/en-us/grow/levelplay/sdk/unity/mediation-networks

## Pour gagner encore plus (tableau de bord LevelPlay)

- **Laisse tourner les enchères 1 à 2 semaines** avant de juger l'eCPM. Les réseaux apprennent ce que vaut ton public.
- **Pas de prix plancher trop haut** au début : un plancher trop haut fait baisser le taux de remplissage (des pubs non vues = 0 €).
- **Placements séparés** (optionnel) : `revive`, `chest_double`, `exclusive_head`, `video_chest`… (`Placements` dans le code). Ils permettent de voir lequel rapporte le plus dans les rapports.
- **Google et l'Europe** : sans plateforme de consentement certifiée par Google (TCF), AdMob montre des pubs « limitées » aux joueurs européens. Les autres réseaux utilisent le consentement transmis par LevelPlay. Pour aller au bout, il faudra brancher la plateforme de consentement de Google (UMP), qui remplacerait l'écran « Des pubs qui te ressemblent ? ». C'est une étape pour plus tard, une fois AdMob actif et les revenus mesurés.
