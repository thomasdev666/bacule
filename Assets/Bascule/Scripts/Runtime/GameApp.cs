using System;
using System.Collections.Generic;
using Bascule.Core;
using Bascule.Duel;
using Bascule.Services;
using Bascule.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Bascule
{
    /// <summary>
    /// Point d'entrée : construit tout le jeu par le code au lancement (caméra, monde, interface, services),
    /// dans n'importe quelle scène. Rien à câbler dans l'éditeur.
    /// </summary>
    public sealed class GameApp : MonoBehaviour
    {
        public static GameApp Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance != null) return;
            new GameObject("Bascule").AddComponent<GameApp>();
        }

        /// <summary>Lien vers la politique de confidentialité (obligatoire sur les stores). À remplacer.</summary>
        public const string PrivacyUrl = "https://orpheex.fr/bascule/confidentialite";
        /// <summary>Page d'aide et de contact (demandée par les stores).</summary>
        public const string SupportUrl = "https://orpheex.fr/bascule";
        /// <summary>Adresse qui reçoit les signalements de pseudos (à lire chaque jour : Apple demande une réponse rapide).</summary>
        public const string ContactEmail = "contact@orpheex.fr";
        /// <summary>Version des conditions (aucun écran au lancement ; la politique de confidentialité est dans les réglages).</summary>
        const int ConsentVersion = 2;
        const float AutosaveSeconds = 10f;

        /// <summary>Identifiants Unity Ads (tableau de bord Unity Ads > Monetization). À remplacer avant la publication.</summary>
        static class AdIds
        {
#if UNITY_IOS
            public const string Game = "800428080", Rewarded = "BP_Rewarded_iOS", Interstitial = "BP_Interstitial_iOS";
            /// <summary>LevelPlay (tableau de bord Unity → Monetization) : clé de l'app iOS et identifiants des blocs.</summary>
            public const string LevelPlayAppKey = "2959b19e5", LevelPlayRewarded = "xvinq3655r2dltpx", LevelPlayInterstitial = "7lj35rsgj2famh1w";
            /// <summary>Bloc « Banner » (1.5, LevelPlay → Ad units, rafraîchissement 30 s). « A_REMPLIR » : pas de bannière.</summary>
            public const string LevelPlayBanner = "358ljy0tx574p6cx";
#else
            public const string Game = "800440542", Rewarded = "BP_Rewarded_Android", Interstitial = "BP_Interstitial_Android";
            /// <summary>LevelPlay, app Android (clé 299cf570d) : blocs récompensé, interstitiel et bannière (30 s).</summary>
            public const string LevelPlayAppKey = "299cf570d", LevelPlayRewarded = "9zq2w621w6nu8vqp", LevelPlayInterstitial = "9tx9lj4ofxc1qwgh";
            public const string LevelPlayBanner = "naplg4d3pzw55lsf";
#endif
            /// <summary>
            /// Pubs de test dans les builds de développement seulement : la version envoyée à Apple (build normal)
            /// affiche les vraies pubs. Pour voir des pubs de test sur ton iPhone avec la vraie version, ajoute-le
            /// comme « appareil de test » dans le tableau de bord Unity Ads (ne jamais cliquer sur ses propres pubs).
            /// </summary>
            public static readonly bool TestMode = Debug.isDebugBuild;
        }

        public Tuning Tuning { get; private set; }
        public Profile Profile { get; private set; }
        public ArtCache Art { get; private set; }
        public GameSession Session { get; private set; }
        public LeaderboardSync Leaderboard { get; private set; }
        public string TodayKey => Daily.Key(DateTime.UtcNow);
        /// <summary>Jour local (cadeau, missions, publicités) : change à minuit chez le joueur.</summary>
        public string LocalDay => DateTime.Now.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        public double Now => Dates.UnixSeconds(DateTime.UtcNow);
        public bool HasSavedRun => _save.HasRun;
        public Analytics Stats { get; private set; }
        public EconomyGain LastGain => _pendingGain;
        public bool LastGainDoubled => _gainDoubled;
        public IPurchaseService Purchases => _purchases;
        public bool NotificationsSupported => _notifications.IsSupported;

        SaveService _save;
        AudioService _audio;
        MusicPlayer _music;
        HapticsService _haptics;
        IAdService _ads;
        bool _adsStarted;
        IPurchaseService _purchases;
        IShareService _share;
        INotificationService _notifications;
        ScoreCard _card;
        Camera _cam;
        Font _font;
        int _tiltFromFile = 1;

        Canvas _canvas;
        CanvasScaler _scaler;
        RectTransform _frame;
        Camera _borders;
        HomeScreen _home;
        HudScreen _hud;
        PauseScreen _pause;
        GameOverScreen _gameOver;
        CollectionScreen _collection;
        AvatarScreen _avatar;
        SeasonScreen _season;
        PassOfferScreen _passOffer;
        SeasonIntroScreen _seasonIntro;
        UpdateGateScreen _updateGate;
        LootScreen _loot;
        ChestScreen _chest;
        SurpriseScreen _surprise;
        bool _chestOpened;
        LeaderboardScreen _leaderboard;
        SettingsScreen _settings;
        PromptScreen _prompt;
        PlayerMenuScreen _playerMenu;
        GiftScreen _gift;
        MissionsScreen _missions;
        ShopScreen _shop;
        ConfirmScreen _confirm;
        HeadRevealScreen _headReveal;
        DailyScreen _daily;
        WelcomeScreen _welcome;
        OnboardScreen _onboard;
        WheelScreen _wheelScreen;
        QuestScreen _questScreen;
        EventScreen _eventScreen;
        DuelLobbyScreen _duelLobby;
        DuelHudScreen _duelHud;
        DuelResultScreen _duelResult;
        /// <summary>Duel en temps réel (code, vue en direct, résultat).</summary>
        public DuelController Duel { get; private set; }
        AdOverlay _adOverlay;
        BannerPlaceholder _bannerFrame;
        Toast _toast;
        UiScreen _current;

        RunResult _pendingResult;
        RunRewards _pendingRewards;
        EconomyGain _pendingGain;
        bool _gainDoubled, _celebration, _leavingGameOver, _starterPopupPending, _ratePending;
        float _lastRunSeconds;
        // Parties finies depuis le lancement du jeu : pas de pub imposée pendant les premières (AdTuning.sessionGraceGames).
        // Un retour dans le jeu après plus de 30 min en arrière-plan compte comme un nouveau lancement.
        int _gamesThisSession;
        /// <summary>Parties lancées depuis l'ouverture de l'appli, finies ou quittées (choix de la bannière).</summary>
        int _runsStartedThisSession;
        DateTime _backgroundSince = DateTime.MinValue;
        bool _pendingFinalized = true;
        float _autosave;
        Vector2Int _screenSize;

        // ------------------------------------------------------------------ Lancement

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            AudioService.UseSafeBuffer();

            // Écrans 120 Hz (iPhone Pro, ProMotion, beaucoup d'Android) : le jeu suit l'écran, jusqu'à 120 images/s.
#if UNITY_2022_2_OR_NEWER
            int hz = Mathf.RoundToInt((float)Screen.currentResolution.refreshRateRatio.value);
#else
            int hz = Screen.currentResolution.refreshRate;
#endif
            _displayHz = Mathf.Clamp(hz, 60, 120);
            ApplyFrameRate(false);
            QualitySettings.vSyncCount = 0;
            Time.fixedDeltaTime = 1f / 60f;
#if !(BASCULE_INPUTSYSTEM && ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER)
            Input.multiTouchEnabled = false; // une seule main, un seul doigt
#endif
            Screen.sleepTimeout = SleepTimeout.NeverSleep;

            _save = new SaveService();
            Profile = _save.LoadProfile();
            // Records divisés par 4 pour la saison 1 (une seule fois), avant la remise à zéro et avant tout envoi en ligne.
            if (ScoreRebalance.Apply(Profile, Boards.World)) _save.SaveProfile(Profile);
            // Saison 1 (une seule fois) : avatar personnalisable au lieu des têtes, et tout le monde repart de zéro
            // (pièces, niveau, objets ; le record et le classement restent).
            if (SeasonPath.NeedsStart(Profile))
            {
                // Décidé ici, avant la première partie : un nouveau joueur ne doit jamais voir « Nouvelle saison ! ».
                // (Sa première partie démarre toute seule : au moment d'afficher l'accueil, il avait déjà « joué ».)
                bool played = Profile.gamesPlayed > 0;
                SeasonPath.Start(Profile);
                if (!played) Profile.seasonWelcomeCoins = -1;
                _save.SaveProfile(Profile);
            }
            // Jeu fermé en plein duel contre un joueur : c'est un abandon, donc un duel perdu (l'adversaire, lui, a gagné).
            if (!string.IsNullOrEmpty(Profile.duelOpen))
            {
                string rival = Profile.duelOpen == "?" ? "" : Profile.duelOpen;
                Profile.duelOpen = "";
                DuelRecord.Init(Profile);
                Profile.duelsPlayed++;
                Profile.duelLosses++;
                DuelRival.Record(Profile, rival, DuelOutcome.Lose);
                _save.SaveProfile(Profile);
            }
            if (_save.SeasonReset) _save.ClearRun(); // la partie en cours datait de l'ancienne saison
            Stats = new Analytics();
            // Statistiques anonymes (docs/STATISTIQUES.md) : chaque événement du journal devient des compteurs du jour.
            Stats.AddSink(new ActionSink((name, data) => PlayStats.OnEvent(Profile, DateTime.Now, name, data)));
            Tuning = TuningLoader.Load();
            _tiltFromFile = Tuning.plank.tiltDirection;
            Loc.Language = Loc.Resolve(Profile.settings.language, Application.systemLanguage.ToString());

            _font = Resources.Load<Font>("Fonts/Fredoka-Bold");
            if (_font == null) _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Art = new ArtCache();
            Art.Build();
            Ui.Font = _font;
            Ui.TitleFont = Resources.Load<Font>("Fonts/LilitaOne-Regular"); // null : les titres restent en Fredoka
            Ui.Art = Art;
            BootCurtain.Create(_font); // même ciel et même logo que l'écran de chargement : pas de flash au démarrage
            Ui.Click = () => { _audio.Play(Sfx.Click, 1, 0.6f); _haptics.Light(); };
            Ui.Sound = sfx => _audio.Play(sfx, 1, sfx == Sfx.Open || sfx == Sfx.Back ? 0.45f : 0.8f);

            _cam = Camera.main;
            if (_cam == null)
            {
                var camGo = new GameObject("Camera");
                camGo.tag = "MainCamera";
                _cam = camGo.AddComponent<Camera>();
            }
            _cam.clearFlags = CameraClearFlags.SolidColor;
            _cam.cullingMask &= ~(1 << 5); // l'interface (couche UI) n'est pas filmée par la caméra du jeu
            DontDestroyOnLoad(_cam.gameObject);
            // Un seul écouteur, sur la caméra du jeu, avec le limiteur qui évite la saturation du mélange.
#if UNITY_2023_1_OR_NEWER
            var listener = FindFirstObjectByType<AudioListener>();
#else
            var listener = FindObjectOfType<AudioListener>();
#endif
            if (listener == null) listener = _cam.gameObject.AddComponent<AudioListener>();
#if !UNITY_WEBGL || UNITY_EDITOR
            // Pas sur le web : Unity n'y prend pas en charge OnAudioFilterRead (le navigateur mixe lui-même le son).
            if (listener.GetComponent<SoftLimiter>() == null) listener.gameObject.AddComponent<SoftLimiter>();
#endif

            _audio = new AudioService(gameObject);
            _music = new MusicPlayer(gameObject);
            _audio.Duck = a => _music.Duck(a);
            _haptics = new HapticsService();

            var sessionGo = new GameObject("Partie");
            sessionGo.transform.SetParent(transform, false);
            Session = sessionGo.AddComponent<GameSession>();
            Session.Init(Tuning, Art, _font, _cam, _audio, _haptics);
            Session.RunEnded += OnRunEnded;
            Session.Dropped += () => _hud.OnDropped();
            Session.Merged += v => _hud.OnMerged(v);
            Session.Ballooned += pts => _hud.OnBalloon(pts);
            Session.ScreenFlash += (a, c) => _hud.Flash(a, c);
            Session.WeightLost += v => _hud.OnWeightLost(v);
            Session.Combo += c => _hud.OnCombo(c);
            Session.LoseStarted += () => Duel?.OnLocalLoseStarted();
            InitDuel();
            Missions.DuelsAvailable = DuelAvailable;

            // La régie démarre une fois l'âge et le choix des pubs connus (premier lancement : après les questions).
            _ads = new NoAdService();
            if (!PrivacyRules.NeedsAsking(Profile, CurrentYear)) StartAds();
#if BASCULE_IAP && !UNITY_EDITOR
            _purchases = new UnityIapService();
#else
            _purchases = new StubPurchaseService();
#endif
            _purchases.Purchased += OnPurchased;
#if BASCULE_NOTIFICATIONS && (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            _notifications = new MobileNotificationService(this);
#else
            _notifications = new NoNotificationService();
#endif
#if UNITY_WEBGL && !UNITY_EDITOR
            _share = new WebShareService();
#else
            _share = new NativeShareService(msg => _toast.Say(msg));
#endif
            _card = new ScoreCard(Art);

#if BASCULE_UGS
            ILeaderboardService lb = new UgsLeaderboardService();
#else
            ILeaderboardService lb = new OfflineLeaderboardService();
#endif
#if UNITY_EDITOR
            // Pilote d'essais : rien n'est envoyé aux classements, à la ligue ni aux statistiques.
            if (Autopilot.Active) lb = new OfflineLeaderboardService();
#endif
            Leaderboard = new LeaderboardSync(lb, Profile, SaveProfile);
            Leaderboard.RankKnown += OnRankKnown;
            InitLeaderboard();

            BuildCanvas();
            ApplySettings(false);
            _screenSize = new Vector2Int(Screen.width, Screen.height);
            Session.Layout();
            // Au lancement, la mascotte arrive et ramasse sa planche (sauf si une partie attend d'être reprise).
            if (!HasSavedRun) Session.PlayIntro();

            NewDayCheck();
            PlayStats.OnSession(Profile, DateTime.Now, _save.FreshInstall);
            StartCoroutine(WarmUp());
            // Version déjà vue sur l'App Store au lancement précédent : l'écran de mise à jour n'attend pas le réseau.
            _storeVersion = Profile.updateKnownVersion ?? "";
            _storeMinOs = Profile.updateKnownMinOs ?? "";
            StartCoroutine(CheckStoreVersion());
            Stats.Event("app_open", ("day", Profile.daysPlayed), ("games", Profile.gamesPlayed), ("level", Profile.level), ("coins", Profile.coins));
            // Pas d'écran d'explication au lancement : on arrive directement sur le jeu.
            if (Profile.consentVersion < ConsentVersion) { Profile.consentVersion = ConsentVersion; SaveProfile(); }
            ShowHome();
        }

        /// <summary>Année en cours (âge du joueur, Core/Privacy.cs).</summary>
        public static int CurrentYear => DateTime.UtcNow.Year;

        /// <summary>Ce que la régie a le droit de faire pour ce joueur.</summary>
        public AdPrivacy AdPrivacyNow => new AdPrivacy
        {
            Personalized = PrivacyRules.Personalized(Profile, CurrentYear),
            Child = PrivacyRules.ChildDirected(Profile, CurrentYear),
        };

        /// <summary>
        /// Démarre la régie (une seule fois), avec le consentement du joueur. Avant les questions du premier lancement,
        /// aucune pub n'est chargée : rien n'est envoyé aux régies sans connaître l'âge et le choix du joueur.
        /// </summary>
        void StartAds()
        {
            if (_adsStarted) return;
            _adsStarted = true;
#if BASCULE_LEVELPLAY && !UNITY_EDITOR
            _ads = new LevelPlayAdService(AdIds.LevelPlayAppKey, AdIds.LevelPlayRewarded, Tuning.ads.interstitialEnabled ? AdIds.LevelPlayInterstitial : null, AdPrivacyNow, AdIds.LevelPlayBanner);
#elif BASCULE_UNITYADS && !UNITY_EDITOR
            _ads = new UnityAdsService(AdIds.Game, AdIds.Rewarded, Tuning.ads.interstitialEnabled ? AdIds.Interstitial : null, AdIds.TestMode, AdPrivacyNow);
#else
            // Pubs simulées seulement dans l'éditeur et les versions de test ; une version publiée sans régie n'en montre aucune.
            if (Application.isEditor || Debug.isDebugBuild)
                _ads = new SimulatedAdService(this, (visible, remaining, rewarded) => _adOverlay.Set(visible, remaining, rewarded),
                    visible => { if (visible) _bannerFrame.Show(); else _bannerFrame.Hide(); });
            else _ads = new NoAdService();
#endif
        }

        /// <summary>Le joueur a changé son choix (réglages) : la régie le sait pour les pubs suivantes.</summary>
        void ApplyAdPrivacy()
        {
            if (!_adsStarted) { StartAds(); return; }
#if BASCULE_LEVELPLAY && !UNITY_EDITOR
            LevelPlayAdService.ApplyPrivacy(AdPrivacyNow);
#elif BASCULE_UNITYADS && !UNITY_EDITOR
            UnityAdsService.ApplyPrivacy(AdPrivacyNow);
#endif
        }

        /// <summary>
        /// Fluidité : toutes les images sont dessinées en arrière-plan dès le lancement (sur un autre cœur), puis chargées
        /// en mémoire une par image affichée, de préférence pendant les menus. Pendant une partie, plus rien n'est
        /// calculé au dernier moment (nouveau poids, expression, ambiance qui change à 2 500 points…).
        /// </summary>
        System.Collections.IEnumerator WarmUp()
        {
            Art.PrepareInBackground(Art.GameplayJobs());
            Art.PrepareInBackground(Backdrop.AllSceneJobs());
            // Saison : plus de têtes à porter, seulement leurs portraits (classement) et la tenue du joueur.
            if (Profile.avatarSeason >= 1) { Art.PrepareInBackground(Art.HeadJobs(true)); Art.PrepareLook(AvatarCatalog.MyHead(Profile)); }
            else Art.PrepareInBackground(Art.HeadJobs(false));
            yield return null;

            // 1. Ce qui sert en partie : poids, expressions, rougeur.
            foreach (var v in WeightCatalog.Values) { yield return WaitFile("weight" + v); Art.Weight(v); yield return null; }
            // Saison : le visage choisi dans Mon Basile (yeux, bouche, sourcils) ; sinon le visage de toujours.
            var mine = AvatarCatalog.MyHead(Profile);
            foreach (Expression e in Enum.GetValues(typeof(Expression)))
            {
                if (mine.Look != null)
                {
                    yield return WaitFile(ArtCatalog.FaceKey(e, mine.Look));
                    yield return WaitFile(ArtCatalog.BrowKey(e, mine.Look));
                    Art.Face(e, mine); Art.Brows(e, mine);
                }
                else { yield return WaitFile("face_" + e); Art.Face(e); }
                yield return null;
            }
            yield return WaitFile(ArtCatalog.FlushKey(mine.Shape));
            _ = Art.FlushOf(mine);

            // Portraits affichés pendant ou juste après une partie (prochaine tête), et ceux de la boutique.
            var soon = new List<HeadDef>();
            var nextScore = HeadCatalog.NextScoreHead(Profile.unlockedHeads);
            foreach (var h in HeadCatalog.All)
                if ((h.Unlock == UnlockKind.Score && nextScore != null && h.UnlockValue >= nextScore.UnlockValue && soon.Count < 3) || h.Unlock == UnlockKind.Premium)
                    soon.Add(h);
            var shopNext = HeadCatalog.NextShopHead(Profile.unlockedHeads);
            if (shopNext != null) soon.Add(shopNext);
            var urgent = new List<KeyValuePair<string, Func<Raster>>>();
            foreach (var h in soon) { urgent.Add(ArtCache.PortraitJob(h, false)); urgent.Add(ArtCache.PortraitJob(h, true)); }
            Art.PrepareInBackground(urgent, true);
            foreach (var h in soon)
            {
                yield return WaitFile("portrait" + h.Id); Art.Portrait(h); yield return null;
                yield return WaitFile("locked" + h.Id); Art.Locked(h); yield return null;
            }

            // 2. Les ambiances du décor (grosses images) : chargées hors partie, sauf la suivante si on joue déjà.
            // Seulement le deuxième monde : les suivants se chargent un par un pendant la partie (GameSession), pour ne
            // pas garder 14 décors en mémoire.
            yield return WaitFile("scene_t1ground");
            yield return Session.Backdrop.Preload(1);

            // 3. Les portraits (collection, boutique).
            foreach (var h in HeadCatalog.All)
            {
                while (Session.IsRunning && !Session.Paused) yield return null;
                yield return WaitFile("portrait" + h.Id);
                Art.Portrait(h);
                yield return null;
            }
        }

        /// <summary>Attend (au plus quelques secondes) qu'une image préparée en arrière-plan soit prête.</summary>
        System.Collections.IEnumerator WaitFile(string key)
        {
            float limit = Time.realtimeSinceStartup + 20f;
            while (!ArtCache.IsReady(key) && Art.Preparing && Time.realtimeSinceStartup < limit) yield return null;
        }

        /// <summary>Nouveau jour : missions, jours joués. Appelé au lancement et au retour dans l'appli.</summary>
        void NewDayCheck()
        {
            Progress.TouchDay(Profile, LocalDay);
            if (Missions.Refresh(Profile, LocalDay)) SaveProfile();
        }

        bool _leaderboardInit;

        async void InitLeaderboard()
        {
            if (_leaderboardInit || Leaderboard.Service.IsOnline) return;
            _leaderboardInit = true;
            bool ok;
            try { ok = await Leaderboard.Service.InitializeAsync(); }
            finally { _leaderboardInit = false; }
            if (!ok) return;
            if (!string.IsNullOrEmpty(Profile.pseudo)) await Leaderboard.Service.SetPseudoAsync(Profile.pseudo);
            // Le record déjà fait est renvoyé à chaque lancement (le classement mondial garde le meilleur score : sans effet
            // s'il y est déjà). Sinon un joueur qui change d'appareil, réinstalle le jeu ou passe à une nouvelle
            // version reste « Pas encore classé » tant qu'il n'a pas battu son record (retour TestFlight 1.4).
            if (Profile.bestScore > 0) Leaderboard.Enqueue(Boards.World, Profile.bestScore, AvatarCatalog.LegacyHead(Profile), "", MyAvatarCode);
            ArtCache.TrimPlayerPortraits();
            Leaderboard.Flush(TodayKey);
            SendStats();
            CheckLeagueReward();
            // Amis réciproques : les derniers amis ajoutés sont republiés à chaque lancement (un ajout fait hors ligne,
            // ou avec une ancienne version, finit ainsi par arriver chez l'ami).
            if (Profile.friends.Count > 0) _ = Leaderboard.Service.PublishFriendLinksAsync(Profile.friends);
            // Notification de duel : jeton du téléphone rangé (ou effacé si les rappels ont été coupés).
            RefreshPushToken(true);
            _socialTimer = 2f;
            _inviteTimer = 1f;
            // Code ami court (Cloud Save) : publié une fois, puis gardé dans le profil.
            string code = await PublishCard();
            if (!string.IsNullOrEmpty(code) && code != Profile.friendCode)
            {
                Profile.friendCode = code;
                SaveProfile();
                if (_leaderboard != null && _leaderboard.Visible) _leaderboard.Refresh();
            }
        }

        bool _statsSending;

        /// <summary>
        /// Envoie les compteurs anonymes en attente au module Cloud Code (docs/STATISTIQUES.md). Hors ligne, module pas
        /// déployé ou réseau coupé : ils restent dans la sauvegarde et repartent à la prochaine occasion.
        /// </summary>
        async void SendStats()
        {
            if (_statsSending || !Leaderboard.Service.IsOnline) return;
            string batch = PlayStats.Batch(Profile);
            if (string.IsNullOrEmpty(batch)) return;
            _statsSending = true;
            try
            {
                string reply = await Leaderboard.Service.SendStatsAsync(batch);
                if (string.IsNullOrEmpty(reply)) return;
                PlayStats.OnReply(Profile, batch, reply);
                SaveProfile();
            }
            catch (Exception e) { Debug.LogWarning("[Bascule] Statistiques : " + e.Message); }
            finally { _statsSending = false; }
        }

        /// <summary>Code à donner à un ami : le court s'il est publié (« 4K7-Q2M »), sinon le long.</summary>
        public string MyFriendCode
        {
            get
            {
                if (!string.IsNullOrEmpty(Profile.friendCode)) return FriendCode.FormatShort(Profile.friendCode);
                var id = Leaderboard.Service.PlayerId;
                return string.IsNullOrEmpty(id) ? "" : FriendCode.Format(id);
            }
        }

        void BuildCanvas()
        {
            if (EventSystem.current == null)
            {
                var es = new GameObject("EventSystem", typeof(EventSystem));
#if BASCULE_INPUTSYSTEM && ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
                es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
                es.AddComponent<StandaloneInputModule>();
#endif
                DontDestroyOnLoad(es);
            }

            if (_canvas == null)
            {
                var go = new GameObject("Interface", typeof(RectTransform));
                go.layer = 5;
                DontDestroyOnLoad(go);
                _canvas = go.AddComponent<Canvas>();
                _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                _canvas.sortingOrder = 10;
                _scaler = go.AddComponent<CanvasScaler>();
                _scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                _scaler.referenceResolution = new Vector2(Ui.RefWidth, Ui.RefHeight);
                _scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                go.AddComponent<GraphicRaycaster>();
            }
            FitCanvas();

            Ui.Clear(_canvas.transform);
            Ui.TextScale = Profile.settings.textScale;
            // Cadre portrait : sur un écran paysage (éditeur, PC), toute l'interface tient dans une colonne 9:16.
            _frame = Ui.Rect("Cadre", _canvas.transform);
            FitFrame();
            var t = _frame;
            _home = Make<HomeScreen>(t, null);
            _hud = Make<HudScreen>(t, null);
            _duelHud = Make<DuelHudScreen>(t, null);
            _gameOver = Make<GameOverScreen>(t, Palette.Shade);
            _collection = Make<CollectionScreen>(t, Palette.Shade);
            _avatar = Make<AvatarScreen>(t, Palette.Shade);
            _season = Make<SeasonScreen>(t, Palette.Shade);
            _leaderboard = Make<LeaderboardScreen>(t, Palette.Shade);
            _settings = Make<SettingsScreen>(t, Palette.Shade);
            _pause = Make<PauseScreen>(t, Palette.Shade);
            _prompt = Make<PromptScreen>(t, Palette.Shade);
            _playerMenu = Make<PlayerMenuScreen>(t, Palette.Shade);
            _friendRequest = Make<FriendRequestScreen>(t, Palette.Shade);
            _duelQuit = Make<DuelQuitScreen>(t, Palette.Shade);
            _league = Make<LeagueScreen>(t, new Color(0.08f, 0.05f, 0.18f, 0.97f));
            _leagueReward = Make<LeagueRewardScreen>(t, new Color(0.08f, 0.05f, 0.18f, 0.9f));
            _missions = Make<MissionsScreen>(t, Palette.Shade);
            _shop = Make<ShopScreen>(t, Palette.Shade);
            _gift = Make<GiftScreen>(t, Palette.Shade);
            _duelLobby = Make<DuelLobbyScreen>(t, Palette.Shade);
            _duelResult = Make<DuelResultScreen>(t, new Color(0.08f, 0.05f, 0.18f, 0.93f));
            _daily = Make<DailyScreen>(t, Palette.Shade);
            _friendPicker = Make<FriendPickerScreen>(t, Palette.Shade);
            _duelInvite = Make<DuelInviteScreen>(t, new Color(0.08f, 0.05f, 0.18f, 0.9f));
            _welcome = Make<WelcomeScreen>(t, Palette.Shade);
            _onboard = Make<OnboardScreen>(t, Palette.Shade);
            _wheelScreen = Make<WheelScreen>(t, new Color(0.08f, 0.05f, 0.18f, 0.95f));
            _questScreen = Make<QuestScreen>(t, Palette.Shade);
            _eventScreen = Make<EventScreen>(t, Palette.Shade);
            _confirm = Make<ConfirmScreen>(t, Palette.Shade);
            _passOffer = Make<PassOfferScreen>(t, Palette.Shade);
            _seasonIntro = Make<SeasonIntroScreen>(t, new Color(0.07f, 0.04f, 0.17f, 0.985f));
            _updateGate = Make<UpdateGateScreen>(t, new Color(0.07f, 0.04f, 0.17f, 0.985f));
            _loot = Make<LootScreen>(t, Palette.Shade);
            _surprise = Make<SurpriseScreen>(t, new Color(0.08f, 0.05f, 0.18f, 0.985f));
            _chest = Make<ChestScreen>(t, new Color(0.08f, 0.05f, 0.18f, 0.97f)); // presque opaque : le bilan derrière ne brouille pas le coffre
            _headReveal = Make<HeadRevealScreen>(t, new Color(0.08f, 0.05f, 0.18f, 1f)); // nouvelle tête en grand (code promo)
            _adOverlay = Make<AdOverlay>(t, new Color(0, 0, 0, 0.92f));
            _bannerFrame = Make<BannerPlaceholder>(t, null);
            _toast = Make<Toast>(t, null);
            _swipe.Build(_canvas, Art);
        }

        T Make<T>(Transform canvas, Color? bg) where T : UiScreen, new()
        {
            var s = new T();
            s.Create(this, canvas, bg);
            _screens.Add(s);
            return s;
        }

        readonly List<UiScreen> _screens = new List<UiScreen>();
        readonly SwipeNav _swipe = new SwipeNav();

        /// <summary>Le menu ou la fenêtre affiché par-dessus tous les autres ; null s'il n'y en a pas.</summary>
        UiScreen TopModal()
        {
            UiScreen top = null;
            int best = -1;
            foreach (var s in _screens)
            {
                if (!s.Modal || !s.Visible) continue;
                int i = s.Root.GetSiblingIndex();
                if (i > best) { best = i; top = s; }
            }
            return top;
        }

        /// <summary>
        /// L'écran que le geste de retour fermerait, dans le même ordre que <see cref="BackOne"/> ; null quand le geste ne
        /// doit rien faire : en partie (le doigt déplace le poids), sur une récompense qui s'ouvre, pendant les questions
        /// du premier lancement, ou si une fenêtre que « retour » ne ferme pas est affichée par-dessus.
        /// </summary>
        internal UiScreen SwipeBackTarget()
        {
            if (_chest.Visible || _headReveal.Visible || _surprise.Visible || _onboard.Visible) return null;
            UiScreen t =
                _prompt.Visible ? _prompt : _playerMenu.Visible ? _playerMenu : _friendRequest.Visible ? _friendRequest
                : _duelQuit.Visible ? _duelQuit : _leagueReward.Visible ? _leagueReward : _league.Visible ? _league
                : _confirm.Visible ? _confirm : _gift.Visible ? _gift : _welcome.Visible ? _welcome
                : _duelInvite.Visible ? _duelInvite : _friendPicker.Visible ? _friendPicker : _wheelScreen.Visible ? _wheelScreen
                : _questScreen.Visible ? _questScreen : _eventScreen.Visible ? _eventScreen : _daily.Visible ? (UiScreen)_daily : null;
            if (t == null)
            {
                if (_current == _hud) return null;
                if (_current == _duelLobby || _current == _duelResult || _current == _season || _current == _avatar || _current == _collection
                    || _current == _leaderboard || _current == _settings || _current == _missions || _current == _shop) t = _current;
            }
            if (t == null) return null;
            var top = TopModal();
            return t.Modal ? (top == t ? t : null) : (top == null ? t : null);
        }

        /// <summary>L'écran à onglets affiché au premier plan (balayage de côté) ; null sinon, et toujours en partie.</summary>
        internal UiScreen SwipeTabTarget()
        {
            var s = TopModal() ?? (_current == _hud ? null : _current);
            return s != null && s.SwipeTabs ? s : null;
        }

        /// <summary>
        /// Le jeu est en portrait. Téléphones (même très allongés, iPhone 14 Pro : 0,46) et tablettes (iPad : 0,69 à 0,75)
        /// remplissent tout l'écran ; seul un écran plus large (ordinateur, tablette tournée) affiche une colonne portrait.
        /// </summary>
        public const float MaxAspect = 0.8f;

        static bool Landscape => Screen.height > 0 && Screen.width / (float)Screen.height > MaxAspect;

        void FitCanvas()
        {
            // Téléphones fins : on cale la largeur. Tablettes et écrans paysage : la hauteur.
            float aspect = Screen.height > 0 ? Screen.width / (float)Screen.height : 0.5f;
            _scaler.matchWidthOrHeight = aspect > 9f / 16f ? 1f : 0f;
            FitFrame();

            // Caméra du jeu limitée à la colonne portrait, bandes noires autour.
            if (Landscape)
            {
                float w = Screen.height * (9f / 16f) / Screen.width;
                _cam.rect = new Rect(0.5f - w * 0.5f, 0f, w, 1f);
                if (_borders == null)
                {
                    var go = new GameObject("Bordures");
                    DontDestroyOnLoad(go);
                    _borders = go.AddComponent<Camera>();
                    _borders.depth = _cam.depth - 10;
                    _borders.clearFlags = CameraClearFlags.SolidColor;
                    _borders.backgroundColor = new Color(0.06f, 0.05f, 0.1f);
                    _borders.cullingMask = 0;
                }
                _borders.enabled = true;
            }
            else
            {
                _cam.rect = new Rect(0, 0, 1, 1);
                if (_borders != null) _borders.enabled = false;
            }
        }

        void FitFrame()
        {
            if (_frame == null) return;
            if (Landscape)
            {
                _frame.anchorMin = new Vector2(0.5f, 0f);
                _frame.anchorMax = new Vector2(0.5f, 1f);
                _frame.pivot = new Vector2(0.5f, 0.5f);
                _frame.sizeDelta = new Vector2(Ui.RefHeight * 9f / 16f, 0f);
                _frame.anchoredPosition = Vector2.zero;
            }
            else Ui.Stretch(_frame);
        }

        // ------------------------------------------------------------------ Navigation

        void Show(UiScreen screen)
        {
            foreach (var s in new UiScreen[] { _passOffer, _loot, _home, _hud, _gameOver, _collection, _avatar, _season, _leaderboard, _settings, _pause, _missions, _shop, _gift, _confirm, _daily, _welcome, _onboard, _friendPicker, _duelInvite, _wheelScreen, _questScreen, _eventScreen, _duelLobby, _duelResult, _league })
                if (s != screen) s.Hide();
            if (_lookDirty && screen != _avatar) { _lookDirty = false; ApplyMyLook(); }
            // Le HUD du duel accompagne le HUD de jeu, juste au-dessus de lui.
            if (screen == _hud && Duel != null && Duel.InMatch)
            {
                _duelHud.Show();
                _duelHud.Root.SetSiblingIndex(_hud.Root.GetSiblingIndex() + 1);
            }
            else _duelHud.Hide();
            _current = screen;
            screen?.Show();
        }

        public void GoHome()
        {
            if (_current == _gameOver && !_leavingGameOver) { if (ChestWaiting) { OpenRunChest(GoHome); return; } LeaveGameOver(GoHome); return; }
            FinalizeRun();
            if (Session.IsRunning)
            {
                SaveRunSnapshot();
                // Partie quittée en cours (elle pourra être reprise) : comptée à part dans les statistiques.
                Stats.Event("run_left", ("mode", Session.Mode.ToString()), ("score", Session.Score), ("seconds", Session.RunTime), ("banner", _bannerRun ? 1 : 0));
            }
            Session.SetPaused(false);
            Session.GoIdle();
            ShowHome();
        }

        void ShowHome()
        {
            Show(_home);
            // Retour à l'accueil (fin de partie, Mon Basile fermé) : ma fiche publique suit si quelque chose a changé.
            if (_publishedCard != null && _publishedCard != CardSignature && Leaderboard.Service.IsOnline) _ = PublishCard();
            _socialTimer = Mathf.Min(_socialTimer, 1.5f); // amis et invitations vérifiés peu après le retour à l'accueil
            _inviteTimer = Mathf.Min(_inviteTimer, 0.5f);
            if (!string.IsNullOrEmpty(_pendingDuelCode)) { ConsumePendingDuelLink(); return; }
            HomePopups();
        }

        /// <summary>
        /// Au plus une fenêtre à chaque retour à l'accueil, par ordre d'importance :
        /// cadeau du jour, offre de départ (une fois), suggestion « sans pubs » (une fois), rappels (une fois).
        /// </summary>
        void HomePopups()
        {
            // Une fenêtre est déjà ouverte par-dessus l'accueil (coffre, cadeau, tête gagnée, machine, pub…) : on attend
            // qu'elle se ferme. Sinon, au retour dans l'appli, la récompense de ligue s'ouvrait en plein coffre.
            if (OverlayOpen) return;
            // Une version plus récente est sur l'App Store : l'écran de mise à jour passe avant tout le reste.
            if (ShowUpdateGate()) return;
            // Tout premier lancement (1.6) : plus d'écran de bienvenue ni de pseudo avant de jouer, la première partie
            // démarre tout de suite (le tutoriel s'affiche pendant la partie). Le pseudo viendra après quelques parties,
            // l'âge et les pubs après la première.
            if (Profile.welcomePending)
            {
                Profile.welcomePending = false;
                SaveProfile();
                if (Profile.gamesPlayed == 0 && !HasSavedRun)
                {
                    Stats.Event("first_autostart");
                    Play(GameMode.Infinite);
                    return;
                }
            }
            // Puis pseudo, âge et pubs (seulement ce qui manque ; un joueur déjà installé ne voit que l'âge et les pubs).
            if (NeedsOnboarding) { _onboard.Open(AfterOnboarding, NeedsPseudo, NeedsPrivacyNow); return; }
            // Nouvelle saison : une fois, pour les joueurs qui avaient déjà joué (tout repart de zéro, on le leur dit).
            if (Profile.seasonWelcomeCoins >= 0)
            {
                int gift = Profile.seasonWelcomeCoins;
                Profile.seasonWelcomeCoins = -1;
                SaveProfile();
                if (Profile.gamesPlayed > 0)
                {
                    Stats.Event("season_welcome", ("coins", gift));
                    _seasonIntro.Open(gift, ShowAvatar);
                    return;
                }
            }
            // Coffres gagnés en route (quête du débutant, roue) : ouverts maintenant, devant le joueur.
            if (_bonusChests.Count > 0)
            {
                var (loot, title) = _bonusChests.Dequeue();
                _chest.PresentLoot(loot.Coins, loot.Head, title, () => { _home.Refresh(); HomePopups(); }, loot.Tier, loot.Item);
                return;
            }
            // Un tout nouveau joueur joue d'abord : le cadeau arrive après sa première partie.
            if (Profile.gamesPlayed >= 1 && DailyGift.Available(Profile.gift, LocalDay)) { _gift.Show(); return; }
            if (_starterPopupPending && Offers.StarterActive(Profile, Now))
            {
                _starterPopupPending = false;
                Profile.offers.starterPopupShown = true;
                SaveProfile();
                Stats.Event("offer_shown", ("offer", "starter"));
                ShowShop("offre_depart");
                return;
            }
            // Ligue : la semaine finie, ma division et mes pièces.
            if (_leagueRewardPending != null) { ShowLeagueReward(); return; }
            if (AdPolicy.ShouldHintRemoveAds(Tuning.ads, Profile.ads, Profile))
            {
                Profile.ads.removeAdsHintShown = true;
                SaveProfile();
                Stats.Event("offer_shown", ("offer", "removeads"));
                _confirm.Ask(Loc.Get("removeads_hint_title"), Loc.Get("removeads_hint_body"), Art.IconSprite(Icon.Film),
                    Loc.Get("p_removeads") + "  " + _purchases.Price(Shop.RemoveAds), () => BuyProduct(Shop.RemoveAds), Loc.Get("later"), null);
                return;
            }
            // Note sur le store, juste après un record (le joueur est content) : c'est ce qui fait le plus monter le jeu
            // dans la recherche. iPhone : la fenêtre de notation d'Apple directement (pas de question avant : Apple
            // décide de l'afficher, au plus 3 fois par an), au plus 3 fois, à 4 jours d'écart au moins.
            // Android : une seule fois, avec une question avant (la page du jeu s'ouvre dans Google Play).
            if (_ratePending && RatingDue())
            {
                _ratePending = false;
                Profile.ratingAsked = true;
                Profile.ratingAsks++;
                Profile.ratingLastDay = LocalDay;
                SaveProfile();
                Stats.Event("rate_prompt", ("n", Profile.ratingAsks));
#if UNITY_IOS && !UNITY_EDITOR
                OpenStoreReview();
#else
                _confirm.Ask(Loc.Get("rate_title"), Loc.Get("rate_body"), Art.IconSprite(Icon.Star), Loc.Get("rate_yes"), OpenStoreReview, Loc.Get("rate_no"), null);
#endif
                return;
            }
            if (!Profile.notificationsAsked && _notifications.IsSupported && Profile.chestsOpened >= 1)
            {
                Profile.notificationsAsked = true;
                SaveProfile();
                _confirm.Ask(Loc.Get("notif_ask_title"), Loc.Get(DuelPushAvailable ? "notif_ask_body_duel" : "notif_ask_body"), Art.IconSprite(Icon.Bell),
                    Loc.Get("notif_yes"), () => SetNotifications(true), Loc.Get("later"), null);
            }
        }

        public void ShowCollection()
        {
            if (Profile.avatarSeason >= 1) { ShowAvatar(); return; }
            _collection.OpenOnNews(); Show(_collection); Stats.Event("collection_open");
        }

        // ------------------------------------------------------------------ Saison 1 : Mon Basile (Core/Avatar.cs)

        /// <summary>L'écran de personnalisation (ou l'ancienne collection pour une sauvegarde d'avant la saison).</summary>
        public void ShowAvatar()
        {
            if (Profile.avatarSeason < 1) { _collection.OpenOnNews(); Show(_collection); return; }
            FinalizeRun();
            Show(_avatar);
            Stats.Event("avatar_open");
        }

        /// <summary>Écran d'où l'on a ouvert la saison : le bouton retour y revient (accueil ou Mon Basile).</summary>
        UiScreen _seasonFrom;

        public void LeaveSeason()
        {
            if (_seasonFrom == _avatar) ShowAvatar(); else GoHome();
        }

        /// <summary>Prend d'un coup tous les paliers atteints : un seul message, avec le total des pièces et des objets.</summary>
        public void ClaimAllSeasonTiers()
        {
            int tiers = 0, coins = 0, items = 0;
            string only = null;
            var loot = new List<LootScreen.Entry>();
            for (int t = 1; t <= SeasonPath.Tier(Profile); t++)
            {
                var reward = SeasonPath.Rewards[Math.Max(0, Math.Min(SeasonPath.Rewards.Count - 1, t - 1))];
                if (!SeasonPath.Claim(Profile, t)) continue;
                tiers++;
                if (reward.Item != null) { items++; only = AvatarCatalog.Get(reward.Item)?.Name(Loc.Language); loot.Add(LootOf(reward.Item)); } else coins += reward.Coins;
                Stats.Event("season_claim", ("tier", t));
            }
            // Voie Premium (si le joueur a le passe) : mêmes paliers, lots en plus.
            for (int t = 1; t <= SeasonPath.Tier(Profile); t++)
            {
                var reward = SeasonPath.PremiumRewards[Math.Max(0, Math.Min(SeasonPath.PremiumRewards.Count - 1, t - 1))];
                if (!SeasonPath.ClaimPremium(Profile, t)) continue;
                tiers++;
                if (reward.Item != null) { items++; only = AvatarCatalog.Get(reward.Item)?.Name(Loc.Language); loot.Add(LootOf(reward.Item)); } else coins += reward.Coins;
                Stats.Event("pass_claim", ("tier", t));
            }
            if (tiers == 0) return;
            SaveProfile();
            // Plusieurs lots d'un coup : une fenêtre les montre un par un. Un seul : le bandeau habituel suffit.
            if (loot.Count + (coins > 0 ? 1 : 0) >= 2)
            {
                if (coins > 0) loot.Add(new LootScreen.Entry { Icon = Art.CoinPile(coins >= 400 ? 6 : coins >= 150 ? 3 : 2), Name = Loc.Format("loot_coins", Loc.FormatScore(coins)), Tint = ArtCache.Hex("#3A2E86") });
                _loot.Open(loot, Loc.Format("season_claimed_many", tiers));
            }
            else _toast.Reward(items > 0 ? Icon.Star : Icon.Coin, items > 0 ? Palette.Purple : Palette.Accent, Loc.Format("season_claimed_many", tiers),
                items == 1 && only != null ? Loc.Format("av_new_item", only) : items > 0 ? Loc.Format("av_new_items", items) : "", coins);
            _audio.Play(Sfx.Chime, 1, 0.9f);
            _haptics.Light();
            if (_season.Visible) _season.Refresh();
            if (_home.Visible) _home.Refresh();
        }

        public void ShowSeason()
        {
            if (Profile.avatarSeason < 1) return;
            FinalizeRun();
            if (_current != _season) _seasonFrom = _current;
            Show(_season);
            Stats.Event("season_open", ("tier", SeasonPath.Tier(Profile)));
        }

        /// <summary>Porte une pièce possédée : sauvegardé tout de suite, et le Basile du jeu change aussi.</summary>
        public void WearAvatarItem(AvatarItem it)
        {
            if (!AvatarCatalog.Owns(Profile, it)) return;
            AvatarCatalog.Wear(Profile.avatar, it);
            _audio.Play(Sfx.Equip, 1, 0.7f);
            SaveProfile();
            // Dans Mon Basile, le Basile de la partie est caché : on l'habille une seule fois, en quittant l'écran,
            // au lieu de redessiner toutes ses expressions à chaque pièce essayée.
            if (_current == _avatar) _lookDirty = true; else ApplyMyLook();
        }

        bool _lookDirty;

        HeadDef _pendingLook;
        float _pendingLookSince;

        /// <summary>
        /// Basile du jeu habillé avec la tenue du joueur. Si ses images ne sont pas encore dessinées, elles le sont en
        /// arrière-plan et Basile se change dès qu'elles sont prêtes (au lieu de bloquer l'écran pendant le dessin).
        /// </summary>
        void ApplyMyLook()
        {
            var head = AvatarCatalog.MyHead(Profile);
            if (Art.LookReady(head)) { _pendingLook = null; Session.SetHead(head); return; }
            Art.DropBackground(); // le préchauffage de Mon Basile ne doit pas passer avant la tenue portée
            Art.PrepareLook(head, true);
            if (_pendingLook == null) _pendingLookSince = Time.unscaledTime;
            _pendingLook = head;
        }

        void TickPendingLook()
        {
            if (_pendingLook == null) return;
            // Tant que les images se dessinent en arrière-plan, on attend : Basile garde sa tenue d'avant quelques secondes de
            // plus. Les redessiner ici figeait l'écran (13 s dans l'éditeur après l'achat d'un chapeau). Secours : plus rien
            // en cours et toujours pas d'images (dessin raté), ou une minute passée.
            float waited = Time.unscaledTime - _pendingLookSince;
            if (!Art.LookReady(_pendingLook) && (waited < 8f || (Art.Preparing && waited < 60f))) return;
            var head = _pendingLook;
            _pendingLook = null;
            Session.SetHead(head);
            if (_home.Visible) _home.Refresh();
        }

        /// <summary>
        /// Pièce pas encore possédée (déjà essayée sur le podium) : achat en pièces de jeu, offre en boutique (Basile
        /// doré, Légendes), ou comment la gagner. <paramref name="done"/> enlève l'aperçu quand la fenêtre se ferme.
        /// </summary>
        public void OfferAvatarItem(AvatarItem it, Action done)
        {
            string name = it.IsColor ? Loc.Get(AvatarScreen.TabKey(it.Tab)) : it.Name(Loc.Language);
            Sprite pic = Art.ItemIcon(it) ?? Art.Portrait(AvatarCatalog.MyHead(Profile));
            if (it.Unlock == ItemUnlock.Coins)
            {
                if (Profile.coins < it.UnlockValue) { MissingCoins(it.UnlockValue, pic); return; }
                _confirm.Ask(it.IsColor ? Loc.Get("av_buy_color") : Loc.Format("av_buy_title", name), Loc.Format("price_coins", Loc.FormatScore(it.UnlockValue)) + "\n\n" + Loc.Get("cosmetic_note"), pic,
                    Loc.Get("buy"), () =>
                    {
                        if (!AvatarCatalog.Buy(Profile, it)) return;
                        _audio.Play(Sfx.Buy, 1, 0.85f);
                        if (!Profile.seenItems.Contains(it.Key)) Profile.seenItems.Add(it.Key);
                        AvatarCatalog.Wear(Profile.avatar, it);
                        SaveProfile();
                        ApplyMyLook();
                        Stats.Event("item_buy", ("item", it.Key), ("price", it.UnlockValue));
                        _toast.Reward(Icon.Star, Palette.Purple, Loc.Format("av_bought", name), Loc.Get("av_bought_detail"), 0);
                        done?.Invoke();
                    }, Loc.Get("cancel"), done);
                return;
            }
            if (it.Unlock == ItemUnlock.Golden || it.Unlock == ItemUnlock.Legends)
            {
                _confirm.Ask(name, AvatarScreen.Condition(it, false), pic, Loc.Get("av_see_offer"),
                    () => { done?.Invoke(); ShowShop("objet_" + it.Key); }, Loc.Get("later"), done);
                return;
            }
            if (it.Unlock == ItemUnlock.Season || it.Unlock == ItemUnlock.Pass)
            {
                // Pièce du passe de saison : on peut aller voir le parcours (les deux voies y sont côte à côte).
                _confirm.Ask(name, AvatarScreen.Condition(it, false), pic, Loc.Get("pass_see"),
                    () => { done?.Invoke(); ShowSeason(); }, Loc.Get("later"), done);
                return;
            }
            _confirm.Ask(name, AvatarScreen.Condition(it, false), pic, Loc.Get("pseudo_ok"), done, null, null);
        }

        /// <summary>Vignette d'un objet gagné, pour la fenêtre « Tes récompenses ».</summary>
        LootScreen.Entry LootOf(string key)
        {
            var it = AvatarCatalog.Get(key);
            return new LootScreen.Entry
            {
                Icon = (it != null ? Art.ItemIcon(it) : null) ?? Art.IconSprite(Icon.Star),
                Name = it != null ? it.Name(Loc.Language) : "",
                Tint = it != null ? CollectionScreen.RarityColor(it.Rarity) : Palette.Purple,
                Legendary = it != null && it.Rarity == Rarity.Legendary,
            };
        }

        /// <summary>Le passe Premium de la saison : explication, prix du magasin, achat.</summary>
        public void OfferSeasonPass()
        {
            if (SeasonPath.HasPremium(Profile)) return;
            Stats.Event("pass_offer", ("tier", SeasonPath.Tier(Profile)));
            _passOffer.Open(Profile, _purchases.Price(Shop.CurrentPass), () => BuyProduct(Shop.CurrentPass));
        }

        /// <summary>« Récupérer » un palier de la saison (voie gratuite, ou voie Premium avec le passe).</summary>
        public void ClaimSeasonTier(int tier, bool premium = false)
        {
            var track = premium ? SeasonPath.PremiumRewards : SeasonPath.Rewards;
            var reward = track[Math.Max(0, Math.Min(track.Count - 1, tier - 1))];
            if (premium ? !SeasonPath.ClaimPremium(Profile, tier) : !SeasonPath.Claim(Profile, tier)) return;
            SaveProfile();
            Stats.Event(premium ? "pass_claim" : "season_claim", ("tier", tier));
            var item = reward.Item != null ? AvatarCatalog.Get(reward.Item) : null;
            if (item != null && !item.IsColor && item.Tab != AvatarTab.Emote)
            {
                // Un objet gagné se fête : Basile arrive en le portant, avec le bouton « Porter ».
                var look = Profile.avatar.Clone();
                AvatarCatalog.Wear(look, item);
                _headReveal.Show(AvatarCatalog.ToHead(look), item.Name(Loc.Language), Loc.Format("season_claimed", tier),
                    Loc.Get(AvatarScreen.TabKey(item.Tab)), () => { WearAvatarItem(item); if (_season.Visible) _season.Refresh(); });
            }
            else if (item != null) _toast.Reward(Icon.Star, Palette.Purple, Loc.Format("season_claimed", tier), Loc.Format("av_new_item", item.Name(Loc.Language)), 0);
            else _toast.Reward(Icon.Coin, Palette.Accent, Loc.Format("season_claimed", tier), "", reward.Coins);
            _audio.Play(Sfx.Chime, 1, 0.9f);
            _haptics.Light();
            if (_season.Visible) _season.Refresh();
            if (_home.Visible) _home.Refresh();
        }

        /// <summary>Après une partie ou un duel : nouvelles pièces d'avatar, et palier de saison atteint.</summary>
        void AnnounceAvatarNews(List<AvatarItem> items, bool newTier)
        {
            if (Profile.avatarSeason < 1) return;
            if (items != null && items.Count == 1) _toast.Reward(Icon.Star, Palette.Purple, Loc.Format("av_new_item", items[0].Name(Loc.Language)), Loc.Get("av_title"), 0, 3f);
            else if (items != null && items.Count > 1) _toast.Reward(Icon.Star, Palette.Purple, Loc.Format("av_new_items", items.Count), Loc.Get("av_title"), 0, 3f);
            else if (newTier) _toast.Say(Loc.Get("season_to_claim"), Icon.Star, Palette.Accent, 3f);
            if (items != null) foreach (var it in items) Stats.Event("item_earned", ("item", it.Key));
        }
        /// <summary>Sauvegarde immédiate du profil (têtes vues, réglages).</summary>
        public void SaveProfileNow() => SaveProfile();

        /// <summary>Depuis le bilan : aller acheter la tête de la boutique qu'on peut s'offrir (la partie est enregistrée).</summary>
        /// <summary>Ligne « prochain lot » de la fin de partie : la saison (ou la boutique des têtes avant la saison 1).</summary>
        public void OpenNextGoal()
        {
            if (Profile.avatarSeason < 1) { OpenShopHeads(); return; }
            if (_current == _gameOver && !_leavingGameOver) { if (ChestWaiting) { OpenRunChest(OpenNextGoal); return; } LeaveGameOver(OpenNextGoal); return; }
            FinalizeRun();
            Session.SetPaused(false);
            Session.GoIdle();
            ShowSeason();
        }

        public void OpenShopHeads()
        {
            if (_current == _gameOver && !_leavingGameOver) { if (ChestWaiting) { OpenRunChest(OpenShopHeads); return; } LeaveGameOver(OpenShopHeads); return; }
            FinalizeRun();
            Session.SetPaused(false);
            Session.GoIdle();
            _collection.SetTab("sec_shop");
            Show(_collection);
        }
        /// <summary>Raccourci « Têtes » de la boutique : la collection, sur l'onglet des têtes à acheter.</summary>
        public void ShowShopHeadsTab()
        {
            _collection.SetTab("sec_shop");
            Show(_collection);
        }

        /// <summary>Carte « Ta planche » de la collection : la boutique, directement sur les planches.</summary>
        public void ShowPlanks()
        {
            ShowShop("planches");
            _shop.ScrollToPlanks();
        }
        public void ShowSettings() { Show(_settings); Stats.Event("settings_open"); }
        public void ShowMissions() { Missions.Refresh(Profile, LocalDay); Show(_missions); Stats.Event("missions_open"); }

        public void ShowShop(string from)
        {
            Stats.Event("shop_open", ("from", from));
            Show(_shop);
        }

        public void ShowLeaderboard()
        {
            Show(_leaderboard);
            Stats.Event("leaderboard_open");
            if (string.IsNullOrEmpty(Profile.pseudo) && Leaderboard.Service.IsOnline) AskPseudo();
        }

        // ------------------------------------------------------------------ Partie

        public void Play(GameMode mode)
        {
            FinalizeRun();
            _save.ClearRun();
            uint seed = mode == GameMode.Daily ? Daily.Seed(TodayKey) : GameRng.RandomSeed();
            StartRun(mode, seed);
        }

        void StartRun(GameMode mode, uint seed)
        {
            Session.SetPaused(false);
            if (Profile.randomHead && Profile.avatarSeason < 1 && mode != GameMode.Duel) RollRandomHead(); // tête au hasard : une autre tête à chaque partie (pas en duel : l'adversaire a déjà reçu la nôtre)
            // Mode infini seulement : objectif de la partie et partie spéciale (récompenses, jamais le score).
            Session.Goal = mode == GameMode.Infinite ? RunGoal.For(Profile) : 0;
            Session.Special = mode == GameMode.Infinite ? SpecialRun.Next(Profile) : SpecialKind.None;
            // Bannière : jamais la 1re partie du lancement (Core.BannerPolicy), et seulement si elle est déjà chargée. On
            // compte les parties lancées, pas seulement les parties finies : une partie quittée en cours compte aussi.
            _runsStartedThisSession++;
            _bannerRun = BannerPolicy.ShouldShow(Tuning.ads, Profile, mode, _runsStartedThisSession) && _ads != null && _ads.BannerReady;
            _bannerShownThisRun = false;
            Session.BannerLift = _bannerRun ? BannerLift() : 0f;
            Session.FirstGameOpening = mode == GameMode.Infinite && Profile.gamesPlayed == 0 && !Profile.tutorialDone;
            // Une partie démarre : aucune fenêtre ne doit rester ouverte dessous (un coffre de la roue encore à l'écran
            // se retrouvait sous le score et le poids suivant). Les lots sont déjà gagnés : fermer ne fait rien perdre.
            foreach (var over in new UiScreen[] { _chest, _wheelScreen, _surprise, _headReveal, _loot, _passOffer })
                if (over != null && over.Visible) over.Hide();
            Session.StartRun(mode, seed, mode == GameMode.Daily ? TodayKey : "");
            Show(_hud);
            if (Session.Special != SpecialKind.None)
                _toast.Reward(Icon.Star, Palette.Purple, Loc.Get("special_now"), Loc.Get("special_" + Session.Special), 0, 3.2f, swipeInGame: true);
            Stats.Event("run_start", ("mode", mode.ToString()), ("n", Profile.gamesPlayed + 1));
        }

        /// <summary>Défi du jour : on explique la règle et le record avant de lancer, au lieu de démarrer une partie sans prévenir.</summary>
        public void ShowDailyIntro()
        {
            _daily.Show();
            _daily.Root.SetAsLastSibling();
        }

        // ------------------------------------------------------------------ Duel en temps réel

        string _pendingDuelCode;

        /// <summary>Le duel en temps réel est disponible dans cette version (paquet réseau installé).</summary>
        public bool DuelAvailable => Duel != null && Duel.Available;

        void InitDuel()
        {
#if BASCULE_MULTIPLAYER
            IDuelNetwork real = new UgsDuelNetwork();
#else
            IDuelNetwork real = new OfflineDuelNetwork();
#endif
#if UNITY_EDITOR
            // Pilote d'essais : aucune partie n'est ouverte sur le vrai relais (sauf scénario « …_reseau »).
            if (Autopilot.Active && !Autopilot.RealNetwork) real = new OfflineDuelNetwork(true);
#endif
            // Le vrai réseau, ou un fantôme rejoué comme un adversaire (duel classé quand personne n'attend).
            var link = new DuelLink(real);
            // Le fantôme avance avec le temps de MA partie : toujours au même instant de partie que moi.
            link.RunTime = () => Session.RunTime;
            IDuelNetwork net = link;
            Duel = new DuelController(net, () => Tuning);
            if (net.Available) Duel.AttachView(OpponentView.Create(transform, Art, _font, Tuning));
            Duel.StartRun = seed =>
            {
                FinalizeRun();
                _save.ClearRun();
                StartRun(GameMode.Duel, seed);
            };
            Duel.FinishRun = () => Session.FinishDuelRun();
            Duel.Capture = snap => Session.CaptureDuel(snap);
            Duel.RunTime = () => Session.RunTime;
            Duel.Score = () => Session.Score;
            Duel.LockInput = on => Session.InputLocked = on;
            Duel.Changed += OnDuelChanged;
            Duel.ResolveCode = ResolveDuelCode;
            Duel.Hosted += OnDuelHosted;
            Duel.Notice += key => _toast?.Say(Loc.Get(key));
            Duel.ResultReady += OnDuelResult;
            Duel.NoOpponent += OnNoOpponent;
            // Fantôme encore en route : la recherche attend un peu pour enchaîner directement dessus.
            Duel.GhostLoading = () => _ghostLoading;
            Duel.Recorded += PublishGhost;

            // Invitation : bascule://duel/CODE ouvre le jeu et rejoint le duel (au lancement ou application déjà ouverte).
            Application.deepLinkActivated += OnDeepLink;
            if (!string.IsNullOrEmpty(Application.absoluteURL))
            {
                _pendingDuelCode = DuelRules.CodeFromLink(Application.absoluteURL);
                SetDuelFallback(_pendingDuelCode, DuelRules.SessionFromLink(Application.absoluteURL));
            }
        }

        /// <summary>
        /// Code de la partie à essayer si le code ami ne mène à aucun duel ouvert (hôte sans code ami publié, ancienne
        /// version) : lien ?c=SESSION&amp;f=AMI, ou invitation reçue d'un ami.
        /// </summary>
        string _duelFallbackFor, _duelFallback;

        void SetDuelFallback(string code, string session)
        {
            _duelFallbackFor = DuelRules.NormalizeCode(code);
            _duelFallback = session != null && session != _duelFallbackFor ? session : null;
        }

        void OnDeepLink(string url)
        {
            var code = DuelRules.CodeFromLink(url);
            if (code == null) return;
            SetDuelFallback(code, DuelRules.SessionFromLink(url));
            Stats.Event("duel_link");
            if (Duel.InMatch) return; // déjà en duel : on ne coupe pas la partie en cours
            // Coffre, machine à surprises ou pub à l'écran : l'invitation attend le retour à l'accueil.
            if (_chest.Visible || _surprise.Visible || AdBusy) { _pendingDuelCode = code; return; }
            if (Duel.InDuel) Duel.Leave();
            JoinDuel(code);
        }

        /// <summary>Un lien d'invitation a ouvert le jeu : on rejoint le duel dès que l'accueil est prêt.</summary>
        void ConsumePendingDuelLink()
        {
            if (string.IsNullOrEmpty(_pendingDuelCode)) return;
            var code = _pendingDuelCode;
            _pendingDuelCode = null;
            JoinDuel(code);
        }

        /// <summary>
        /// Code de duel à donner à l'ami : mon code ami (1.4.1), qui mène toujours à ma partie du moment, même recréée
        /// après un passage dans Snap ou Messages. Tant qu'il n'est pas publié : le code de la session.
        /// </summary>
        public string DuelShareCode => _shareCodeReady && !string.IsNullOrEmpty(Profile.friendCode) ? Profile.friendCode : Duel.Code;
        bool _shareCodeReady, _openDuelPublished;
        string _invitedFriendId;

        /// <summary>
        /// Code ami d'un joueur qui a ouvert un duel → code de sa session ; sinon le code de partie du lien ou de
        /// l'invitation ; null : le code tapé est déjà un code de session.
        /// </summary>
        async System.Threading.Tasks.Task<string> ResolveDuelCode(string code)
        {
            string fallback = code == _duelFallbackFor ? _duelFallback : null;
            var fc = FriendCode.ParseShort(code);
            if (fc == null || fc == Profile.friendCode) return fallback;
            // Jeu ouvert par le lien d'invitation : le classement se connecte encore. On l'attend (10 s au plus) au lieu
            // de prendre le code ami pour un code de partie (« code invalide » en 1.4).
            for (int i = 0; i < 40 && !Leaderboard.Service.IsOnline; i++) await System.Threading.Tasks.Task.Delay(250);
            if (!Leaderboard.Service.IsOnline) return fallback;
            var session = await Leaderboard.Service.FindOpenDuelAsync(fc);
            return string.IsNullOrEmpty(session) ? fallback : session;
        }

        /// <summary>Partie créée ou recréée : publiée sous mon code ami, et l'ami déjà invité reçoit le nouveau code.</summary>
        async void OnDuelHosted(string session)
        {
            _shareCodeReady = false;
            if (!string.IsNullOrEmpty(_invitedFriendId) && _inviteSent)
                _ = Leaderboard.Service.SendDuelInviteAsync(_invitedFriendId, session, Profile.pseudo, AvatarCatalog.LegacyHead(Profile));
            if (string.IsNullOrEmpty(Profile.friendCode)) return;
            bool ok = await Leaderboard.Service.PublishOpenDuelAsync(session);
            if (Duel.Code != session) return; // recréée entre-temps
            _shareCodeReady = ok;
            _openDuelPublished |= ok;
            if (_duelLobby.Visible) _duelLobby.Refresh();
        }

        /// <summary>Plus de duel ouvert (départ de la partie, sortie) : mon code ami ne mène plus nulle part.</summary>
        void CloseOpenDuel()
        {
            _shareCodeReady = false;
            if (!_openDuelPublished) return;
            _openDuelPublished = false;
            _ = Leaderboard.Service.PublishOpenDuelAsync("");
        }

        // ------------------------------------------------------------------ Duel classé, ligue et fantômes (1.5)

        LeagueScreen _league;
        LeagueRewardScreen _leagueReward;
        /// <summary>Points de ligue gagnés au dernier duel classé (écran de résultat).</summary>
        public int LastLeaguePoints { get; private set; }
        /// <summary>Fantôme prêt pour le cas où personne ne viendrait (cherché dès le début de la recherche).</summary>
        GhostRecording _ghostReady;
        bool _ghostLoading;
        (int rank, Division division, int coins)? _leagueRewardPending;

        /// <summary>« Duel classé » : un adversaire trouvé tout seul, sans code. Rapporte des points de ligue.</summary>
        public void DuelRanked()
        {
            if (!DuelAvailable) { _toast.Say(Loc.Get("duel_unavailable")); return; }
            if (Duel.InDuel) return;
            if (!Leaderboard.Service.IsOnline)
            {
                // Jeu ouvert sans réseau : on retente la connexion maintenant (elle n'était essayée qu'au lancement).
                _toast.Say(Loc.Get("ranked_offline"), 3f);
                InitLeaderboard();
                return;
            }
            FinalizeRun();
            if (Session.IsRunning) { SaveRunSnapshot(); Session.SetPaused(false); Session.GoIdle(); }
            if (_league.Visible) _league.Hide();
            Show(_duelLobby);
            Stats.Event("ranked_search", ("points", Profile.league.points));
            PrepareGhost();
            Duel.FindMatch(MyHello());
        }

        /// <summary>Résultat : « Revanche » entre amis, « Nouveau duel classé » en classé (un autre adversaire à chaque fois).</summary>
        public void DuelRematchOrRanked()
        {
            if (!Duel.Ranked) { DuelRematch(); return; }
            Duel.Leave();
            Session.InputLocked = false;
            Session.SetPaused(false);
            Session.GoIdle();
            DuelRanked();
            // Recherche impossible (hors ligne) : on ne reste pas sur un écran de résultat vide.
            if (!Duel.InDuel) Show(_duelLobby);
        }

        async void PrepareGhost()
        {
            // Déjà prêt (cherché à l'ouverture de l'écran du duel) ou en route : rien à refaire.
            if (_ghostLoading || _ghostReady != null) return;
            _ghostLoading = true;
            try
            {
                var g = await Leaderboard.Service.FindGhostAsync(Profile.league.recentGhosts, Tuning.league.ghostMaxAgeDays);
                if (g != null && g.Usable(Tuning.duel, Tuning.league) && !Moderation.IsBlocked(Profile, g.PlayerId)) _ghostReady = g;
            }
            catch (Exception e) { Debug.LogWarning("[Bascule] Fantôme : " + e.Message); }
            finally { _ghostLoading = false; }
        }

        /// <summary>
        /// Personne dans la file : on enchaîne tout de suite sur le fantôme d'un joueur (1.7 : plus de question à valider).
        /// Il reste clairement annoncé : « Fantôme de … » sur l'écran du duel et pendant toute la partie. Sinon on le dit.
        /// </summary>
        void OnNoOpponent()
        {
            var g = _ghostReady;
            Stats.Event("ranked_none", ("ghost", g != null ? 1 : 0));
            if (!_duelLobby.Visible) return; // le joueur est parti ailleurs entre-temps
            _duelLobby.Refresh();
            if (g == null) { _toast.Say(Loc.Get("ranked_none_toast"), 3.5f); return; }
            StartGhostDuel(g);
        }

        void StartGhostDuel(GhostRecording g)
        {
            if (Duel.InDuel || g == null) return;
            _ghostReady = null;
            Show(_duelLobby);
            if (!Duel.StartGhost(MyHello(), g)) { _toast.Say(Loc.Get("ranked_none_toast"), 3f); return; }
            if (!string.IsNullOrEmpty(g.PlayerId))
            {
                Profile.league.recentGhosts.Remove(g.PlayerId);
                Profile.league.recentGhosts.Add(g.PlayerId);
                Profile.league.Sanitize();
                SaveProfile();
            }
            Stats.Event("ranked_ghost");
        }

        /// <summary>Ma partie classée complète devient mon fantôme (remplace le précédent). Compression hors du fil principal.</summary>
        async void PublishGhost(GhostRecording rec)
        {
            try
            {
                if (rec == null || !rec.Usable(Tuning.duel, Tuning.league) || !Leaderboard.Service.IsOnline) return;
                string data = await System.Threading.Tasks.Task.Run(() => rec.ToBase64());
                bool ok = await Leaderboard.Service.PublishGhostAsync(data);
                Stats.Event("ghost_published", ("ok", ok ? 1 : 0), ("kb", data.Length / 1024));
            }
            catch (Exception e) { Debug.LogWarning("[Bascule] Fantôme : publication : " + e.Message); }
        }

        public void OpenLeague()
        {
            Stats.Event("league_open");
            _league.Show();
        }

        public void CloseLeague() => _league.Hide();
        /// <summary>Charge la ligue à l'avance (voir <see cref="LeagueScreen.Prefetch"/>).</summary>
        public void PrefetchLeague() => _league.Prefetch();

        /// <summary>Ma place dans la ligue de la semaine vient d'être lue (envoi des points, ou classement ouvert).</summary>
        public void SetLeagueRank(int rank)
        {
            if (rank <= 0 || Profile.league.rank == rank) return;
            Profile.league.rank = rank;
            SaveProfile();
            if (_duelResult.Visible) _duelResult.Refresh();
            else if (_duelLobby.Visible && !Duel.InDuel) _duelLobby.Refresh();
        }

        /// <summary>
        /// Lundi (ou plus tard) : la semaine où j'ai marqué des points est finie. On lit ma place finale dans l'archive du
        /// classement, on donne les pièces de ma division une seule fois, et on l'annonce à l'accueil.
        /// </summary>
        bool _leagueRewardBusy;

        async void CheckLeagueReward()
        {
            if (_leagueRewardBusy || !Leaderboard.Service.IsOnline) return;
            _leagueRewardBusy = true;
            try
            {
                string week = League.WeekKey(DateTime.UtcNow);
                if (!League.RewardPending(Profile.league, week)) return;
                var start = League.WeekStart(Profile.league.lastWeek);
                int rank = start == null ? 0 : await Leaderboard.Service.GetArchivedRankAsync(League.Board, start.Value);
                if (rank < 0) return; // réponse impossible pour l'instant : on redemandera au prochain lancement
                int coins = League.Claim(Profile, rank, Tuning.league, out var division);
                SaveProfile();
                Stats.Event("league_week_end", ("rank", rank), ("division", division.ToString()), ("coins", coins));
                if (rank <= 0) return;
                _leagueRewardPending = (rank, division, coins);
                if (_home.Visible && CanShowInvite) { ShowLeagueReward(); _home.Refresh(); }
            }
            catch (Exception e) { Debug.LogWarning("[Bascule] Ligue : fin de semaine : " + e.Message); }
            finally { _leagueRewardBusy = false; }
        }

        /// <summary>
        /// Le classement en ligne connaît plus de points que le téléphone pour CETTE semaine (jeu réinstallé, autre
        /// appareil) : on les reprend, sinon rien ne monterait avant de les avoir dépassés.
        /// </summary>
        public void AdoptLeaguePoints(int serverPoints)
        {
            var s = Profile.league;
            League.Roll(s, League.WeekKey(DateTime.UtcNow));
            if (serverPoints <= s.points) return;
            s.points = serverPoints;
            SaveProfile();
        }

        void ShowLeagueReward()
        {
            if (_leagueRewardPending == null) return;
            var (rank, division, coins) = _leagueRewardPending.Value;
            _leagueRewardPending = null;
            _haptics.Medium();
            PlaySfx(Sfx.Chime, 8, 0.9f);
            _leagueReward.Open(rank, division, coins);
        }

        DuelHello MyHello() => new DuelHello
        {
            Name = string.IsNullOrEmpty(Profile.pseudo) ? "" : Profile.pseudo,
            Head = AvatarCatalog.LegacyHead(Profile),
            Plank = Profile.selectedPlank,
            Avatar = Profile.avatarSeason >= 1 && Profile.avatar != null ? Profile.avatar.Code : "",
            Id = Leaderboard.Service.PlayerId ?? "",
            Record = DuelRecord.Of(Profile),
        };

        public void OpenDuel()
        {
            if (!DuelAvailable) { _toast.Say(Loc.Get("duel_unavailable")); return; }
            FinalizeRun();
            Stats.Event("duel_open", ("wins", Profile.duelWins));
            Show(_duelLobby);
            // Le fantôme est cherché dès l'ouverture : si personne n'est en ligne, le duel classé démarre sans attendre.
            if (Leaderboard.Service.IsOnline) PrepareGhost();
        }

        public void DuelHost()
        {
            Stats.Event("duel_host");
            Duel.Host(MyHello());
        }

        public void DuelJoinPrompt()
        {
            _prompt.Ask(Loc.Get("duel_join_prompt"), "", InputField.ContentType.Alphanumeric, JoinDuel, 12);
        }

        void JoinDuel(string code)
        {
            if (!DuelAvailable) { _toast.Say(Loc.Get("duel_unavailable")); return; }
            if (Duel.InDuel) return;
            code = DuelRules.NormalizeCode(code);
            if (string.IsNullOrEmpty(code)) { _toast.Say(Loc.Get("duel_invalid")); return; }
            FinalizeRun();
            if (Session.IsRunning) { SaveRunSnapshot(); Session.SetPaused(false); Session.GoIdle(); }
            Show(_duelLobby);
            Stats.Event("duel_join");
            Duel.Join(MyHello(), code);
        }

        // ------------------------------------------------------------------ Amis : ajout réciproque et invitations au duel

        FriendPickerScreen _friendPicker;
        DuelInviteScreen _duelInvite;
        float _socialTimer;
        bool _socialBusy, _inviteSent;
        readonly HashSet<string> _seenInvites = new HashSet<string>();
        /// <summary>Une invitation de plus de 5 minutes ne s'affiche plus (le duel a été abandonné).</summary>
        const long InviteMaxAge = 300;

        public void OpenFriendPicker() => _friendPicker.Show();

        public async System.Threading.Tasks.Task<bool> InviteFriendToDuel(string friendId, string name)
        {
            if (string.IsNullOrEmpty(Duel.Code)) return false;
            bool ok = await Leaderboard.Service.SendDuelInviteAsync(friendId, Duel.Code, Profile.pseudo, AvatarCatalog.LegacyHead(Profile));
            if (ok)
            {
                // L'invitation est écrite : le serveur peut prévenir l'ami sur son téléphone (s'il l'a accepté).
                SendDuelPush(friendId);
                _inviteSent = true;
                _invitedFriendId = friendId;
                InvitedName = name;
                InvitedHead = FriendHeads.TryGetValue(friendId, out var h) ? h : 0;
                Stats.Event("duel_invite_friend");
                if (_duelLobby.Visible) _duelLobby.Refresh();
            }
            else _toast.Say(Loc.Get("duel_invite_failed"), 2.5f);
            return ok;
        }

        /// <summary>Ami invité au duel en cours (affiché dans la salle d'attente), vide sinon.</summary>
        public string InvitedName { get; private set; } = "";
        public int InvitedHead { get; private set; }
        /// <summary>Têtes des amis (vues dans le classement des amis), pour leurs portraits.</summary>
        public readonly Dictionary<string, int> FriendHeads = new Dictionary<string, int>();
        (string id, string name) _challengeAfterHost;

        /// <summary>Défier un ami en un geste : le duel est créé, puis l'invitation part dès que le code existe.</summary>
        public void ChallengeFriend(string friendId, string name)
        {
            if (!DuelAvailable) { _toast.Say(Loc.Get("duel_unavailable")); return; }
            if (Duel.InDuel)
            {
                if (Duel.Current == DuelController.Phase.Hosting) _ = InviteFriendToDuel(friendId, name);
                return;
            }
            FinalizeRun();
            Show(_duelLobby);
            _challengeAfterHost = (friendId, name);
            Stats.Event("duel_challenge_friend");
            DuelHost();
        }

        void ClearDuelInvite()
        {
            if (!_inviteSent) return;
            _inviteSent = false;
            _ = Leaderboard.Service.ClearDuelInviteAsync();
        }

        float _inviteTimer;
        bool _inviteBusy;

        /// <summary>
        /// Amis (toutes les 30 s hors partie) : les joueurs qui nous ont ajouté arrivent comme DEMANDES à accepter ou
        /// refuser (1.4.1 ; avant, ils étaient ajoutés d'office, sans rien demander). Une seule requête par case, et
        /// seulement hors partie : le jeu ne se met jamais à attendre le réseau.
        /// </summary>
        async void SyncFriends()
        {
            if (_socialBusy || !Leaderboard.Service.IsOnline) return;
            _socialBusy = true;
            try
            {
                var me = Leaderboard.Service.PlayerId;
                var addedMe = await Leaderboard.Service.FindPlayersWhoAddedMeAsync();
                bool mutual = false;
                foreach (var id in addedMe) if (Profile.friends.Contains(id)) mutual = true;
                if (mutual) GrantDuo();

                // Mes demandes acceptées (ils m'ont ajouté à leur tour) : amis confirmés, annoncés une fois.
                var accepted = Friendship.Confirm(Profile, addedMe);
                if (accepted.Count > 0)
                {
                    SaveProfile();
                    foreach (var id in accepted)
                        if (!PlayerInfo.ContainsKey(id)) PlayerInfo[id] = await Leaderboard.Service.GetPublicProfileAsync(id);
                    _toast.Say(Loc.Format("freq_accepted_toast", RequestName(accepted[0])), Icon.Heart, Palette.Secondary, 4f);
                    Stats.Event("friend_request_accepted_by_other", ("n", accepted.Count));
                }
                // Pseudo et tête des demandes envoyées (lignes « en attente » du classement Amis).
                foreach (var id in Friendship.SentRequests(Profile))
                    if (!PlayerInfo.ContainsKey(id)) PlayerInfo[id] = await Leaderboard.Service.GetPublicProfileAsync(id);
                var pending = Core.FriendRequests.Pending(Profile, addedMe, me);
                bool changed = pending.Count != PendingFriends.Count || pending.Exists(id => !PendingFriends.Contains(id));
                PendingFriends.Clear();
                PendingFriends.AddRange(pending);
                string firstNew = null;
                foreach (var id in pending)
                {
                    // Pseudo et tête publics, pour la demande et la liste.
                    if (!PlayerInfo.ContainsKey(id)) PlayerInfo[id] = await Leaderboard.Service.GetPublicProfileAsync(id);
                    if (_seenRequests.Add(id) && firstNew == null) firstNew = id;
                }
                if (firstNew != null)
                {
                    Stats.Event("friend_request_received", ("pending", pending.Count));
                    var (name, head) = PlayerInfo[firstNew];
                    string who = PseudoFilter.Display(name, Loc.Get("lb_player"));
                    if (CanShowInvite) { _haptics.Light(); _friendRequest.Open(firstNew, who, head); }
                    else _toast.Say(Loc.Format("freq_toast", who), Icon.Heart, Palette.Secondary, 5f);
                }
                if ((changed || accepted.Count > 0) && _leaderboard.Visible) _leaderboard.Refresh();
                if (accepted.Count > 0 && _duelLobby.Visible) _duelLobby.Refresh();
            }
            catch (Exception e) { Debug.LogWarning("[Bascule] Demandes d'ami : " + e.Message); }
            finally { _socialBusy = false; }
        }

        /// <summary>Demandes d'ami en attente (joueurs qui m'ont ajouté, pas encore acceptés ni refusés).</summary>
        public readonly List<string> PendingFriends = new List<string>();
        /// <summary>Pseudo et tête publics des joueurs des demandes (affichage).</summary>
        public readonly Dictionary<string, (string name, int head)> PlayerInfo = new Dictionary<string, (string, int)>();
        /// <summary>Demandes déjà annoncées pendant cette session (la fenêtre ne revient pas toutes les 30 s).</summary>
        readonly HashSet<string> _seenRequests = new HashSet<string>();
        FriendRequestScreen _friendRequest;
        DuelQuitScreen _duelQuit;

        /// <summary>Parrainage « Duo » : la tête se gagne dès qu'un ami et toi êtes amis tous les deux.</summary>
        void GrantDuo()
        {
            if (!DuoHead.Grant(Profile)) return;
            SaveProfile();
            Stats.Event("duo_head");
            _toast.Reward(Icon.Heart, Palette.Secondary, Loc.Format("new_head", DuoHead.Head.Name(Loc.Language)), Loc.Get("duo_detail"), 0);
            if (_home.Visible) _home.Refresh();
        }

        /// <summary>Nom affichable d'un joueur des demandes (« Joueur » s'il n'a pas de pseudo public).</summary>
        public string RequestName(string playerId) =>
            PseudoFilter.Display(PlayerInfo.TryGetValue(playerId, out var info) ? info.name : "", Loc.Get("lb_player"));
        public int RequestHead(string playerId) => PlayerInfo.TryGetValue(playerId, out var info) ? info.head : 0;

        /// <summary>J'accepte la demande : amis tous les deux (scores, duels, tête Duo).</summary>
        public void AcceptFriendRequest(string playerId)
        {
            if (string.IsNullOrEmpty(playerId)) return;
            // Liste pleine : la demande reste en attente (il suffit de faire de la place), avec la vraie raison.
            if (!Profile.friends.Contains(playerId) && Profile.friends.Count >= Core.FriendCode.MaxFriends)
            {
                _toast.Say(Loc.Format("friends_full", Core.FriendCode.MaxFriends));
                return;
            }
            string name = RequestName(playerId);
            PendingFriends.Remove(playerId);
            bool ok = Core.FriendRequests.Accept(Profile, playerId, Leaderboard.Service.PlayerId);
            if (!ok && !Profile.friends.Contains(playerId)) { _toast.Say(Loc.Get("friend_offline")); return; }
            SaveProfile();
            _ = Leaderboard.Service.PublishFriendLinksAsync(Profile.friends);
            Stats.Event("friend_request_accept", ("friends", Profile.friends.Count));
            SyncPush();
            _toast.Say(Loc.Format("freq_now_friends", name), Icon.Heart, Palette.Secondary, 3f);
            GrantDuo();
            if (_leaderboard.Visible) _leaderboard.Refresh();
            if (_duelLobby.Visible) _duelLobby.Refresh();
        }

        /// <summary>Je refuse : la demande disparaît et ne reviendra plus (rien n'est dit à l'autre joueur).</summary>
        public void DeclineFriendRequest(string playerId)
        {
            if (string.IsNullOrEmpty(playerId)) return;
            PendingFriends.Remove(playerId);
            if (Core.FriendRequests.Decline(Profile, playerId)) SaveProfile();
            Stats.Event("friend_request_decline");
            _toast.Say(Loc.Get("freq_declined"), 2f);
            if (_leaderboard.Visible) _leaderboard.Refresh();
        }

        /// <summary>« Ajouter en ami » depuis le profil d'un joueur du classement : il reçoit une demande.</summary>
        public void AddFriendFromProfile(string playerId, string name)
        {
            if (!Leaderboard.Service.IsOnline) { _toast.Say(Loc.Get("friend_offline")); return; }
            // Il m'avait déjà demandé : c'est une acceptation.
            if (PendingFriends.Contains(playerId)) { AcceptFriendRequest(playerId); return; }
            if (!FriendCode.Add(Profile, playerId, Leaderboard.Service.PlayerId)) { _toast.Say(Loc.Get("friend_already")); return; }
            SaveProfile();
            _ = Leaderboard.Service.PublishFriendLinksAsync(Profile.friends);
            Stats.Event("friend_add_profile", ("friends", Profile.friends.Count));
            _toast.Say(Loc.Format("friend_request_sent", string.IsNullOrEmpty(name) ? Loc.Get("lb_player") : name), Icon.Check, Palette.Play);
            if (_leaderboard.Visible) _leaderboard.Refresh();
        }

        /// <summary>
        /// Invitations au duel (toutes les 4 s sur les menus) : la plus récente d'un ami s'affiche en grand
        /// (DuelInviteScreen). Une invitation de plus de 5 minutes, ou déjà vue, ne revient pas.
        /// </summary>
        async void CheckInvites()
        {
            if (_inviteBusy || !Leaderboard.Service.IsOnline || !DuelAvailable || Duel.InDuel || Profile.friends.Count == 0) return;
            _inviteBusy = true;
            try
            {
                long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                DuelInvite best = null;
                foreach (var inv in await Leaderboard.Service.FindDuelInvitesAsync())
                {
                    if (!Friendship.IsConfirmed(Profile, inv.FromId) || Moderation.IsBlocked(Profile, inv.FromId)) continue;
                    if (Math.Abs(now - inv.At) > InviteMaxAge || _seenInvites.Contains(inv.FromId + inv.Code)) continue;
                    if (best == null || inv.At > best.At) best = inv;
                }
                if (best == null || !CanShowInvite) return;
                _seenInvites.Add(best.FromId + best.Code);
                string name = PseudoFilter.Display(best.FromName, Loc.Get("lb_player"));
                Stats.Event("duel_invite_received");
                _haptics.Medium();
                PlaySfx(Sfx.Chime, 8, 0.9f);
                // On rejoint par le code ami de l'hôte (sa partie du moment, même recréée après un passage dans Snap),
                // avec le code de l'invitation en repli.
                string session = best.Code;
                string friendCode = FriendCode.Short(best.FromId);
                _duelInvite.Open(name, best.Head, () =>
                {
                    Stats.Event("duel_invite_accept");
                    SetDuelFallback(friendCode, session);
                    JoinDuel(string.IsNullOrEmpty(friendCode) ? session : friendCode);
                });
            }
            catch (Exception e) { Debug.LogWarning("[Bascule] Invitations au duel : " + e.Message); }
            finally { _inviteBusy = false; }
        }

        /// <summary>Une fenêtre est ouverte par-dessus l'accueil (ou une pub est en cours) : rien d'autre ne doit s'y ajouter.</summary>
        bool OverlayOpen => AdBusy || _chest.Visible || _headReveal.Visible || _surprise.Visible || _confirm.Visible || _prompt.Visible
            || _gift.Visible || _leagueReward.Visible || _welcome.Visible || _onboard.Visible || _duelInvite.Visible || _friendRequest.Visible;

        /// <summary>Une invitation peut s'afficher : pas de partie, de pub, de coffre ni d'autre fenêtre en cours.</summary>
        bool CanShowInvite => !_updateGate.Visible && !Duel.InDuel && !AdBusy && !Session.IsRunning && !_confirm.Visible && !_prompt.Visible
            && !_friendRequest.Visible && !_playerMenu.Visible && !_league.Visible && !_leagueReward.Visible
            && !_chest.Visible && !_headReveal.Visible && !_surprise.Visible && !_welcome.Visible && !_onboard.Visible && !_duelInvite.Visible && !_gameOver.Visible
            && !_gift.Visible;

        /// <summary>Écrans de menu sur lesquels on vérifie les amis et les invitations.</summary>
        bool SocialScreen => _home.Visible || _wheelScreen.Visible || _leaderboard.Visible || _shop.Visible || _collection.Visible || _missions.Visible
            || _settings.Visible || (_duelLobby.Visible && !Duel.InDuel);

        public void DuelCancel()
        {
            ClearDuelInvite();
            Duel.Leave();
            ShowHome();
        }

        public void DuelShareInvite()
        {
            if (string.IsNullOrEmpty(Duel.Code)) return;
            Stats.Event("duel_invite");
            // Le lien porte les deux codes : celui de la partie (lu par toutes les versions) et mon code ami (1.4.1).
            string friend = DuelShareCode != Duel.Code ? DuelShareCode : null;
            _share.ShareText(Loc.Format("duel_invite_text", DuelRules.InviteLink(Duel.Code, friend), DuelShareCode));
        }

        public void DuelCopyCode()
        {
            if (string.IsNullOrEmpty(DuelShareCode)) return;
            GUIUtility.systemCopyBuffer = DuelShareCode;
            _toast.Say(Loc.Get("duel_copied"), Icon.Check, Palette.Play);
        }

        public void DuelAskQuit()
        {
            if (!Duel.InMatch) { DuelHome(); return; }
            // Ma partie est finie (j'attends son score) : partir ne change plus le résultat, pas besoin de confirmer.
            if (Duel.Current == DuelController.Phase.Waiting) { Duel.Forfeit(); return; }
            _duelQuit.Open(Duel.TheirName, Duel.TheirHead, Duel.Ranked && !Duel.VsGhost, () => { if (Duel.InMatch) Duel.Forfeit(); });
        }

        /// <summary>Après une victoire : inviter un autre ami à venir jouer (code ami et lien du jeu).</summary>
        public void ShareDuelBrag()
        {
            Stats.Event("duel_brag");
            string code = MyFriendCode;
            _share.ShareText(Loc.Format("duel_brag_text", string.IsNullOrEmpty(code) ? "" : code, StoreLink));
        }

        /// <summary>Lien du jeu sur le store de ce téléphone.</summary>
        string StoreLink =>
#if UNITY_ANDROID
            "https://play.google.com/store/apps/details?id=" + Application.identifier;
#else
            "https://apps.apple.com/app/id" + AppStoreId;
#endif

        public void DuelRematch()
        {
            Stats.Event("duel_rematch");
            Duel.AskRematch();
            if (_duelResult.Visible) _duelResult.Refresh();
        }

        public void DuelHome()
        {
            ClearDuelInvite();
            Duel.Leave();
            Session.InputLocked = false;
            Session.SetPaused(false);
            Session.GoIdle();
            ShowHome();
        }

        void OnDuelChanged()
        {
            // Ma partie est finie (j'ai lâché : j'attends son score) ou le duel est terminé : plus rien à abandonner.
            if (_duelQuit.Visible && (!Duel.InMatch || Duel.Current == DuelController.Phase.Waiting)) _duelQuit.Hide();
            switch (Duel.Current)
            {
                case DuelController.Phase.None:
                    if (Profile.duelOpen.Length > 0) { Profile.duelOpen = ""; SaveProfile(); } // quitté proprement : déjà compté
                    DeferEdgeGestures(false);
                    _challengeAfterHost = (null, null);
                    InvitedName = "";
                    _invitedFriendId = null;
                    CloseOpenDuel();
                    if (_duelLobby.Visible) _duelLobby.Refresh();
                    break;
                case DuelController.Phase.Connecting:
                case DuelController.Phase.Hosting:
                case DuelController.Phase.Greeting:
                case DuelController.Phase.Searching:
                    if (Duel.Current == DuelController.Phase.Hosting && !string.IsNullOrEmpty(_challengeAfterHost.id))
                    {
                        var (fid, fname) = _challengeAfterHost;
                        _challengeAfterHost = (null, null);
                        _ = InviteFriendToDuel(fid, fname);
                    }
                    if (!_duelLobby.Visible) Show(_duelLobby); else _duelLobby.Refresh();
                    break;
                case DuelController.Phase.Countdown:
                    // Départ (ou revanche) : la partie est lancée à la prochaine image par le contrôleur.
                    DeferEdgeGestures(true);
                    if (!Duel.VsGhost && Profile.duelOpen.Length == 0)
                    {
                        Profile.duelOpen = Duel.Them != null && !string.IsNullOrEmpty(Duel.Them.Id) ? Duel.Them.Id : "?";
                        SaveProfile();
                    }
                    CloseOpenDuel();
                    _confirm.Hide();
                    _prompt.Hide();
                    break;
                case DuelController.Phase.Results:
                    DeferEdgeGestures(false);
                    if (_duelResult.Visible) _duelResult.Refresh();
                    break;
            }
        }

        /// <summary>
        /// Pendant un duel, un glissement depuis le bord de l'écran (Centre de contrôle, notifications) demande un second
        /// geste sur iPhone : un lâcher près du bord n'ouvre plus le Centre de contrôle en pleine partie.
        /// </summary>
        static void DeferEdgeGestures(bool on)
        {
#if UNITY_IOS && !UNITY_EDITOR
            UnityEngine.iOS.Device.deferSystemGesturesMode = on ? UnityEngine.iOS.SystemGestureDeferMode.All : UnityEngine.iOS.SystemGestureDeferMode.None;
#endif
        }

        void OnDuelResult()
        {
            if (_duelQuit.Visible) _duelQuit.Hide(); // le duel s'est fini pendant qu'on hésitait
            var o = Duel.Outcome;
            int coins;
            // Victoire « creuse » en classé : l'adversaire est parti dès le début. Ni points, ni victoire comptée.
            // Victoire « sans jouer » (presque aucun poids posé soi-même) : même traitement.
            bool idle = Duel.Ranked && League.IdleWin(o, Session.OwnDrops, Tuning.league);
            bool hollow = Duel.Ranked && (idle || League.HollowWin(o, Duel.ByForfeit && o == DuelOutcome.Win, Duel.MySeconds, Tuning.league));
            // Ce qui compte comme une vraie victoire (tête « Challenger », mission « gagner un duel ») : contre un joueur,
            // dans un duel qui a vraiment eu lieu.
            var counted = (Duel.VsGhost || hollow) && o == DuelOutcome.Win ? DuelOutcome.Draw : o;
            if (Duel.VsGhost || hollow)
            {
                // Contre un fantôme : moitié des pièces. Victoire creuse : les pièces d'une défaite.
                coins = hollow ? DuelRules.Coins(DuelOutcome.Lose, Tuning.duel) : DuelRules.Coins(o, Tuning.duel) / 2;
                Wallet.Add(Profile, coins);
                if (hollow) Profile.duelsPlayed++;
            }
            else
            {
                coins = DuelRules.Record(Profile, o, Tuning.duel);
                if (Duel.Them != null) DuelRival.Record(Profile, Duel.Them.Id, o);
            }
            // Bilans à jour pour l'écran de résultat et une revanche (l'adversaire compte ce duel de son côté).
            Duel.Me.Record = DuelRecord.Of(Profile);
            if (!Duel.VsGhost && Duel.Them != null && Duel.Them.Record != null && (!hollow || o == DuelOutcome.Win)) Duel.Them.Record.Add(DuelRecord.Mirror(o));
            Profile.duelOpen = "";
            LastLeaguePoints = 0;
            if (Duel.Ranked)
            {
                string week = League.WeekKey(DateTime.UtcNow);
                LastLeaguePoints = League.Award(Profile.league, week, o, Duel.VsGhost, Duel.IForfeited, idle || (Duel.ByForfeit && o == DuelOutcome.Win), idle ? 0f : Duel.MySeconds, Tuning.league);
                if (Profile.league.points > 0) Leaderboard.Enqueue(League.Board, Profile.league.points, AvatarCatalog.LegacyHead(Profile), week, MyAvatarCode, DuelRecord.Of(Profile).Code);
                Leaderboard.Flush(TodayKey);
                Stats.Event("ranked_end", ("outcome", o.ToString()), ("ghost", Duel.VsGhost ? 1 : 0), ("points", LastLeaguePoints), ("week_points", Profile.league.points));
            }
            Missions.Refresh(Profile, LocalDay);
            coins += DuelRules.ApplyMissions(Profile, counted, Tuning.economy, out var duelMissions);
            foreach (var m in duelMissions) _toast.Reward(MetaUi.MissionIcon(m.kind), MetaUi.MissionColor(m.kind), Loc.Get("mission_title"), Loc.MissionText(m), m.reward, 2.6f);
            var heads = DuelRules.UnlockHeads(Profile);
            if (Profile.avatarSeason >= 1) AnnounceAvatarNews(AvatarCatalog.CheckEarned(Profile), false);
            Duel.SetRewards(coins, heads);
            SaveProfile();
            Stats.Event("duel_end", ("outcome", o.ToString()), ("seconds", Duel.MySeconds), ("forfeit", Duel.ByForfeit),
                ("wins", Profile.duelWins), ("played", Profile.duelsPlayed));
            if (heads.Count > 0) Stats.Event("head_unlocked", ("id", heads[0].Id));
            if (o == DuelOutcome.Win) _haptics.Medium();
            // Abandon de ma part : ma partie s'arrête là.
            if (Session.IsRunning && Session.Mode == GameMode.Duel) { Session.InputLocked = false; Session.GoIdle(); }
            // Un instant pour voir la fin (bras levés, chute de l'adversaire), puis le résultat.
            StartCoroutine(ShowDuelResult(Duel.ByForfeit ? 0.4f : 1.4f));
        }

        System.Collections.IEnumerator ShowDuelResult(float delay)
        {
            float t = 0f;
            while (t < delay) { t += Time.unscaledDeltaTime; yield return null; }
            if (Duel.Current != DuelController.Phase.Results) yield break; // revanche déjà lancée, ou duel quitté
            Session.InputLocked = false;
            _confirm.Hide();
            Show(_duelResult);
            _audio.Play(Duel.Outcome == DuelOutcome.Lose ? Sfx.Click : Sfx.Lift);
        }

        public void ResumeSavedRun()
        {
            var snapshot = _save.LoadRun();
            if (snapshot == null) { _home.Refresh(); return; }
            Session.SetPaused(false);
            Session.ResumeRun(snapshot);
            Show(_hud);
        }

        public void PauseGame()
        {
            if (!Session.IsRunning || Session.Mode == GameMode.Duel) return; // le temps ne s'arrête pas chez l'adversaire
            Session.SetPaused(true);
            SaveRunSnapshot();
            _pause.Show();
        }

        public void ResumeGame()
        {
            _pause.Hide();
            Session.SetPaused(false);
        }

        public void RestartRun()
        {
            _pause.Hide();
            var mode = Session.Mode;
            uint seed = mode == GameMode.Infinite ? GameRng.RandomSeed() : Session.Seed;
            _save.ClearRun();
            StartRun(mode, seed);
        }

        public void Replay()
        {
            if (_current == _gameOver && !_leavingGameOver) { if (ChestWaiting) { OpenRunChest(Replay); return; } LeaveGameOver(Replay); return; }
            FinalizeRun();
            var mode = Session.Mode;
            uint seed = mode == GameMode.Infinite ? GameRng.RandomSeed() : mode == GameMode.Daily ? Daily.Seed(TodayKey) : Session.Seed;
            StartRun(mode, seed);
        }

        /// <summary>
        /// Scores en ligne d'une partie solo : le classement mondial (parties normales) et le classement du jour, qui
        /// garde le meilleur score de la journée, quelle que soit la partie (normale ou défi du jour).
        /// </summary>
        void EnqueueScores(RunResult result)
        {
            if (result.Mode == GameMode.Duel) return;
            if (result.Mode == GameMode.Infinite) Leaderboard.Enqueue(Boards.World, result.Score, AvatarCatalog.LegacyHead(Profile), "", MyAvatarCode);
            string day = result.Mode == GameMode.Daily && !string.IsNullOrEmpty(result.DayKey) ? result.DayKey : TodayKey;
            Leaderboard.Enqueue(Boards.Daily, result.Score, AvatarCatalog.LegacyHead(Profile), day, MyAvatarCode);
        }

        void OnRunEnded(RunResult result)
        {
            _save.ClearRun();
            if (result.Mode == GameMode.Duel)
            {
                // Duel : pas de bilan solo (record, classement, coffre) ; le résultat arrive quand les deux ont fini.
                Duel.OnLocalRunEnded(result);
                return;
            }
            _pendingResult = result;
            _pendingFinalized = false;
            _gainDoubled = false;
            _leavingGameOver = false;
            _chestOpened = false;
            // Le joueur a quitté l'écran de jeu pendant la chute (lien d'invitation à un duel) : la partie est
            // enregistrée sans bilan, pour ne pas afficher l'écran de fin par-dessus un autre écran.
            if (_current != _hud)
            {
                _pendingGain = null;
                EnqueueScores(result);
                FinalizeRun();
                Session.GoIdle();
                return;
            }

            // Aperçu des récompenses sans rien enregistrer : le joueur peut encore revivre.
            var preview = JsonUtility.FromJson<Profile>(JsonUtility.ToJson(Profile));
            preview.Sanitize();
            var rewards = Progress.ApplyRun(preview, result.Mode, result.Achievements, TodayKey);
            _pendingRewards = rewards;
            _pendingGain = EconomyRun.Apply(Tuning.economy, preview, result.Stats, LocalDay);
            _afterRun = preview;
            _celebration = rewards.NewBest || rewards.NewHeads.Count > 0 || rewards.NewItems.Count > 0 || _pendingGain.LevelHeads.Count > 0;
            _lastRunSeconds = result.Seconds;
            // Classements : le score part tout de suite (avant, il partait en quittant l'écran de fin).
            // Une seconde chance ne peut que l'améliorer : le meilleur des deux est gardé.
            EnqueueScores(result);
            Leaderboard.Flush(TodayKey);

            // La carte de score n'est fabriquée qu'au moment de partager (sinon : à-coup à chaque défaite).
            Texture card = null;

            _hud.Hide();
            // Seconde chance : toujours contre une vidéo choisie par le joueur (même avec « Sans publicité », qui retire
            // seulement les pubs imposées entre les parties).
            bool canRevive = Session.CanRevive && _ads.CanShowRewarded && AdPolicy.CanWatchRewarded(Tuning.ads, Profile.ads, LocalDay);
            _gameOver.Present(result, rewards, _pendingGain, canRevive, false, card);
            _current = _gameOver;
            // La partie est sur le disque dès l'écran de fin (record, pièces), sans attendre la sortie de l'appli.
            SaveProfile();
        }

        Profile _afterRun;
        /// <summary>
        /// Profil tel qu'il sera une fois la partie enregistrée. Tant que « Revivre » est proposé, rien n'est encore gagné
        /// dans le vrai profil : l'écran de fin lit celui-ci (sinon un palier de saison passé n'y était pas annoncé).
        /// </summary>
        public Profile ProfileAfterRun => _afterRun ?? Profile;

        /// <summary>Enregistre la partie terminée (record, têtes, pièces, missions, classement). Sans effet si déjà fait.</summary>
        void FinalizeRun()
        {
            if (_pendingFinalized || _pendingResult == null) return;
            _pendingFinalized = true;
            _afterRun = null;
            var r = _pendingResult;
            int levelBefore = Profile.level;
            int unclaimedBefore = SeasonPath.Unclaimed(Profile);
            bool tutorial = !Profile.tutorialDone;
            ApplyRunTo(Profile, r, out var rewards, out var gain, out bool starter);
            if (starter) _starterPopupPending = true;
            if (rewards.NewBest) _ratePending = true;
            if (tutorial) Stats.Event("tutorial_done", ("score", r.Score));
            SaveProfile();
            ShowLiveRewards();
            Leaderboard.Flush(TodayKey);
            SendStats();
            if (rewards.NewHeads.Count > 0 || gain.LevelHeads.Count > 0) Session.SetHead(AvatarCatalog.MyHead(Profile));
            // Palier de saison atteint : l'écran de fin le dit déjà sur sa ligne dorée « Récompense de saison à récupérer ».
            // La notification en plus ne sert qu'en duel, où cet écran n'apparaît pas.
            AnnounceAvatarNews(rewards.NewItems, Duel.InDuel && SeasonPath.Unclaimed(Profile) > unclaimedBefore);

            Stats.Event("run_end", ("mode", r.Mode.ToString()), ("n", Profile.gamesPlayed), ("score", r.Score), ("seconds", r.Seconds), ("drops", r.Drops), ("banner", _bannerRun ? 1 : 0),
("lost", r.LostWeights), ("revived", r.Revived), ("best", rewards.NewBest),
                ("heads", rewards.NewHeads.Count + gain.LevelHeads.Count), ("coins", gain.Total), ("level", Profile.level));
            if (Profile.level > levelBefore) Stats.Event("level_up", ("level", Profile.level));
            foreach (var m in gain.MissionsDone) Stats.Event("mission_done", ("kind", m.kind.ToString()), ("target", m.target));
            if (gain.MissionsBonus) Stats.Event("missions_all");
        }

        /// <summary>Tout ce qu'une partie terminée change dans une sauvegarde (la vraie, ou une copie).</summary>
        void ApplyRunTo(Profile p, RunResult r, out RunRewards rewards, out EconomyGain gain, out bool starterStarted)
        {
            rewards = Progress.ApplyRun(p, r.Mode, r.Achievements, TodayKey);
            gain = EconomyRun.Apply(Tuning.economy, p, r.Stats, LocalDay);
            // Saison : les niveaux gagnés pendant la partie débloquent aussi des pièces d'avatar.
            if (p.avatarSeason >= 1) rewards.NewItems.AddRange(AvatarCatalog.CheckEarned(p));
            p.totalScore += r.Score;
            p.totalMerges += r.Merges;
            p.totalBalloons += r.Balloons;
            p.totalSeconds += r.Seconds;
            AdPolicy.OnRunEnded(p.ads);
            // Seulement pour le vrai profil : la copie sauvegardée en sortant de l'appli (SaveProfileWithPendingRun)
            // passait aussi ici, et chaque Centre de contrôle sur l'écran de fin comptait une partie de plus.
            if (p == Profile)
            {
                _lastRunHadBanner = _bannerShownThisRun; // la bannière a vraiment été montrée (pas seulement prévue)
                _gamesThisSession++; // aucune pub imposée pendant les premières parties de chaque lancement
            }
            starterStarted = Offers.CheckStarter(Tuning.ads, p, Now);
            p.tutorialDone = true;
            // Quête du débutant et événement de la semaine (récompenses données ici ; affichées par FinalizeRun).
            var quest = BeginnerQuest.OnRun(p, r.Stats.Seed);
            var week = WeeklyEvent.OnRun(p, CurrentEvent, r.Stats);
            if (p == Profile) { _lastQuest = quest; _lastWeek = week; }
        }

        bool _privacyAskedHere;
        List<BeginnerQuest.Result> _lastQuest;
        List<WeeklyEvent.Reward> _lastWeek;
        /// <summary>Coffres gagnés hors fin de partie (quête, roue…), ouverts devant le joueur au retour à l'accueil.</summary>
        readonly Queue<(Chest.Loot loot, string title)> _bonusChests = new Queue<(Chest.Loot, string)>();

        /// <summary>Événement de la semaine en cours (lundi 00:00 UTC).</summary>
        public WeeklyEvent.Def CurrentEvent => WeeklyEvent.For(WeeklyEvent.WeekKey(DateTime.UtcNow), Profile);

        /// <summary>Récompenses de la quête et de l'événement : un bandeau chacune, les coffres attendent l'accueil.</summary>
        void ShowLiveRewards()
        {
            if (_lastQuest != null)
                foreach (var q in _lastQuest)
                {
                    string title = Loc.Format("quest_done", q.Step.Index + 1, BeginnerQuest.Steps.Length);
                    Stats.Event("quest_step", ("step", q.Step.Index + 1));
                    if (q.Chest != null) { _bonusChests.Enqueue((q.Chest, Loc.Get("quest_chest_title"))); _toast.Reward(Icon.Gift, Palette.Accent, title, Loc.Get("quest_chest_detail"), 0); }
                    else if (q.Plank != null) _toast.Reward(Icon.Star, Palette.Play, title, Loc.Format("quest_plank_detail", q.Plank.Name(Loc.Language)), 0);
                    else _toast.Reward(Icon.Coin, Palette.Accent, title, Loc.Get(q.Step.Key), q.Coins);
                    if (q.Plank != null) Session.SetPlank(q.Plank);
                }
            if (_lastWeek != null)
                foreach (var w in _lastWeek)
                {
                    string title = Loc.Format("event_tier_done", w.Tier + 1, WeeklyEvent.TierFractions.Length);
                    Stats.Event("event_tier", ("tier", w.Tier + 1));
                    if (w.Item != null) _toast.Reward(Icon.Star, Palette.Purple, title, Loc.Format("event_item_won", w.Item.Name(Loc.Language)), 0);
                    else if (w.Head != null) _toast.Reward(Icon.Crown, Palette.Purple, title, Loc.Format("event_head_won", w.Head.Name(Loc.Language)), 0);
                    else if (w.Ticket) _toast.Reward(Icon.Gift, Palette.Primary, title, Loc.Get("event_ticket_won"), 0);
                    else _toast.Reward(Icon.Coin, Palette.Accent, title, Loc.Get("event_coins_won"), w.Coins);
                }
            _lastQuest = null;
            _lastWeek = null;
        }

        /// <summary>
        /// L'application passe en arrière-plan sur l'écran de fin, alors que la partie n'est pas encore enregistrée
        /// (le joueur peut encore revivre) : on écrit sur le disque une copie de la sauvegarde avec la partie comptée.
        /// Si iOS ferme l'application, rien n'est perdu ; si le joueur revient, il peut toujours revivre, et la partie
        /// n'est comptée qu'une fois (avant : une pub « revivre » faisait compter la partie deux fois).
        /// </summary>
        void SaveProfileWithPendingRun() => SaveProfile();

        /// <summary>Copie de la sauvegarde avec la partie en attente comptée (voir <see cref="SaveProfileWithPendingRun"/>).</summary>
        void SavePendingCopy()
        {
            try
            {
                var copy = JsonUtility.FromJson<Profile>(JsonUtility.ToJson(Profile));
                copy.Sanitize();
                ApplyRunTo(copy, _pendingResult, out _, out _, out _);
                _save.SaveProfile(copy);
            }
            catch (Exception e) { Debug.LogWarning("[Bascule] Sauvegarde de la partie en attente : " + e.Message); _save.SaveProfile(Profile); }
        }

        /// <summary>Un coffre gagné à cette partie attend d'être ouvert.</summary>
        public bool ChestWaiting => _pendingGain?.Chest != null && !_chestOpened && _pendingResult != null;

        /// <summary>
        /// Ouvre le coffre de la partie devant le joueur (écran du coffre). La partie est alors enregistrée : on ne peut
        /// plus revivre. <paramref name="after"/> : ce qui suit la fermeture (rejouer, accueil), ou rien.
        /// </summary>
        public void OpenRunChest(Action after = null)
        {
            if (!ChestWaiting) { after?.Invoke(); return; }
            _chestOpened = true;
            int goal = _pendingResult.Goal;
            FinalizeRun();
            _gameOver.HideRevive();
            var loot = _pendingGain.Chest;
            // Coffre de fin de partie : ses pièces peuvent être doublées avec une vidéo (une fois, au choix du joueur).
            Action<Action<int>> doubler = null;
            if (loot != null && loot.Coins > 0)
                doubler = done => WatchRewarded(Placements.ChestDouble, () =>
                {
                    int added = AdRewards.DoubleChest(Profile, loot);
                    Stats.Event("chest_doubled", ("coins", added));
                    done?.Invoke(added);
                });
            _chest.Present(_pendingGain, goal, () => { _gameOver.OnChestOpened(); after?.Invoke(); }, doubler);
        }

        public void PlaySfx(Sfx s, int step = 0, float volume = 1f) => _audio.Play(s, step, volume);
        public void HapticMedium() => _haptics.Medium();
        public void HapticLight() => _haptics.Light();

        void LeaveGameOver(Action next)
        {
            // Rapport 1.3 : l'âge et le choix des pubs se demandent à la fin de la première partie (le joueur a déjà
            // joué), avant la toute première pub.
            if (!_onboard.Visible && !_privacyAskedHere && PrivacyRules.NeedsAsking(Profile, CurrentYear))
            {
                _privacyAskedHere = true; // une fois par lancement : jamais de boucle
                FinalizeRun();
                _onboard.Open(() => { AfterOnboarding(); LeaveGameOver(next); }, false, true);
                return;
            }
            _leavingGameOver = true;
            _toast.Clear(); // le bilan de la partie ne suit pas le joueur sur l'écran suivant
            FinalizeRun();
            if (_ads.CanShowInterstitial && AdPolicy.ShouldShowInterstitial(Tuning.ads, Profile.ads, Profile, _celebration, _lastRunSeconds, Now, LocalDay, _gamesThisSession, _lastRunHadBanner))
            {
                Stats.Event("ad_interstitial", ("games", Profile.gamesPlayed), ("today", Profile.ads.interstitialsToday + 1));
                _adStarted = Time.realtimeSinceStartup;
                _ads.ShowInterstitial(() =>
                {
                    _adStarted = -1f;
                    AdPolicy.OnInterstitialShown(Profile.ads, Now, LocalDay);
                    SaveProfile();
                    next();
                    _leavingGameOver = false;
                });
                return;
            }
            next();
            _leavingGameOver = false;
        }

        bool _bannerRun, _lastRunHadBanner, _bannerOn, _bannerShownThisRun;

        /// <summary>
        /// De combien remonter le monde pendant une partie avec bannière. Points en pixels : largeur de l'écran / 375
        /// (le plus étroit des iPhone) ; sur un écran plus large, la bannière est estimée un peu plus haute : marge en plus.
        /// </summary>
        float BannerLift()
        {
            float ppp = Mathf.Max(1f, Screen.width / 375f);
            return BannerPolicy.Lift(Screen.height, SafeArea.Area.yMin, ppp, _cam.orthographicSize, WorldLayout.GroundAboveBottom);
        }

        /// <summary>La bannière ne se montre que pendant le jeu lui-même : ni pendant l'arrivée, ni en pause, ni à la fin.</summary>
        void UpdateBanner()
        {
            bool want = _bannerRun && _current == _hud && Session.IsRunning && !Session.Paused && !Profile.adsRemoved && !AdBusy;
            if (want == _bannerOn || _ads == null) return;
            _bannerOn = want;
            _ads.SetBanner(want);
            if (want) _bannerShownThisRun = true;
        }

        /// <summary>Une pub est à l'écran (ou va l'être). Garde-fou de 5 minutes si la régie ne répond jamais.</summary>
        bool AdBusy => _adStarted >= 0f && Time.realtimeSinceStartup - _adStarted < 300f;
        float _adStarted = -1f;

        /// <summary>Pub récompensée choisie par le joueur, avec plafond quotidien.</summary>
        public void WatchRewarded(string placement, Action onReward)
        {
            if (!AdPolicy.CanWatchRewarded(Tuning.ads, Profile.ads, LocalDay)) { _toast.Say(Loc.Get("ad_cap")); return; }
            if (!_ads.CanShowRewarded) { _toast.Say(Loc.Get("ad_unavailable")); Stats.Event("ad_unavailable", ("placement", placement)); return; }
            if (AdBusy) return; // double toucher : une seule pub à la fois
            _adStarted = Time.realtimeSinceStartup;
            _ads.ShowRewarded(placement, ok =>
            {
                _adStarted = -1f;
                if (!ok) { _toast.Say(Loc.Get("ad_closed")); return; }
                AdPolicy.OnRewardedWatched(Profile.ads, Now, LocalDay);
                Stats.Event("ad_rewarded", ("placement", placement), ("today", Profile.ads.rewardedToday));
                onReward?.Invoke();
                SaveProfile();
            });
        }

        public void ReviveWithAd()
        {
            // Partie déjà enregistrée (coffre ouvert, écran de fin quitté) : on ne peut plus la reprendre.
            if (!Session.CanRevive || _pendingFinalized || _pendingResult == null || _current != _gameOver) { _gameOver.HideRevive(); return; }
            void Revive()
            {
                // Le bouton ne disparaît qu'ici : si la pub n'est pas disponible, la seconde chance reste proposée.
                _gameOver.HideRevive();
                _pendingFinalized = true; // la partie continue : on enregistrera à la vraie fin
                _pendingResult = null;
                SaveProfile(); // la copie de l'écran de fin (partie comptée) est remplacée : rien ne compte deux fois
                Session.Revive();
                Show(_hud);
            }
            WatchRewarded(Placements.Revive, () => { Stats.Event("revive", ("free", false)); Revive(); });
        }

        /// <summary>Doubler les pièces de la partie (vidéo), une fois par partie.</summary>
        public void DoubleRunCoins()
        {
            if (_gainDoubled || _pendingGain == null || _pendingGain.Coins <= 0) return;
            WatchRewarded(Placements.DoubleCoins, () =>
            {
                _gainDoubled = true;
                Wallet.Add(Profile, _pendingGain.Coins);
                // Pas de bandeau : la carte de fin montre le gain elle-même.
                _gameOver.OnDoubled();
            });
        }

        /// <summary>Ce que raconte la partie qu'on vient de finir (titre, frise, record frôlé…).</summary>
        public BragInfo BragOf(RunResult r, RunRewards rewards)
        {
            return new BragInfo
            {
                Mode = r.Mode, DayKey = r.DayKey, Seed = r.Seed, Score = r.Score,
                NewBest = rewards != null ? rewards.NewBest : r.Score > Profile.bestScore,
                PreviousBest = rewards != null ? rewards.PreviousBest : Profile.bestScore,
                BestSave = r.BestSave, Saves = r.Saves, BestChain = r.BestChain, Balloons = r.Balloons,
                MaxValue = r.MaxValue, LostWeights = r.LostWeights, Seconds = r.Seconds, Tension = r.Tension,
            };
        }

        /// <summary>
        /// Partage : la carte 9:16 (photo de la chute, titre, score, code défi) et le résumé « à la Wordle ».
        /// Le résumé est aussi copié : TikTok et Instagram ignorent souvent le texte joint, on le colle en légende.
        /// </summary>
        public void ShareScore()
        {
            var r = _pendingResult ?? Session.BuildResult();
            var b = BragOf(r, _pendingResult != null ? _pendingRewards : null);
            var head = AvatarCatalog.MyHead(Profile);
            try
            {
                string text = Core.Brag.Summary(b);
                _card.Render(b, head, Tuning.mascot.mascotName, Session.HasPhoto && Session.Photo.IsCreated() ? Session.Photo : null, Session.PhotoFocusY);
                GUIUtility.systemCopyBuffer = text;
                if (_card.Path != null) _share.ShareImage(_card.Path, text);
                else _share.ShareText(text);
                if (!_share.ShowsOwnPanel) _toast.Say(Loc.Get("caption_copied"), Icon.Share, Palette.Secondary);
                Stats.Event("share_score", ("mode", r.Mode.ToString()), ("score", r.Score), ("title", Core.Brag.TitleKey(b)), ("best", b.NewBest));
            }
            catch (Exception e) { Debug.LogWarning("[Bascule] Partage : " + e.Message); }
        }

        void OnRankKnown(string board, int rank)
        {
            if (board == League.Board) { SetLeagueRank(rank); return; }
            // Places gagnées depuis la dernière fois (mondial, ou du jour pour le jour en cours), affichées en fin de partie.
            bool world = board == Boards.World;
            int previous = world ? Profile.worldRank : (Profile.dailyRankDay == TodayKey ? Profile.dailyRank : 0);
            if (world) Profile.worldRank = rank;
            else if (board == Boards.Daily) { Profile.dailyRank = rank; Profile.dailyRankDay = TodayKey; }
            SaveProfile();
            if (_gameOver.Visible && (world || board == Boards.Daily)) _gameOver.ShowRank(world, rank, previous);
            if (!world || Profile.avatarSeason >= 1) return;
            foreach (var h in HeadCatalog.All)
            {
                if (h.Unlock != UnlockKind.WorldTop || Profile.unlockedHeads.Contains(h.Id) || rank > h.UnlockValue) continue;
                Profile.unlockedHeads.Add(h.Id);
                SaveProfile();
                _toast.Say(Loc.Format("new_head", h.Name(Loc.Language)), Icon.Face, Palette.Purple);
            }
        }

        // ------------------------------------------------------------------ Collection, réglages, achats

        /// <summary>Tête au hasard : activée ou coupée depuis la collection. Activée, elle change tout de suite de tête.</summary>
        public void SetRandomHead(bool on)
        {
            if (Profile.avatarSeason >= 1) return; // saison : un seul avatar, personnalisé
            Profile.randomHead = on;
            if (on) RollRandomHead();
            SaveProfile();
            _collection.Refresh();
            if (on) _toast.Say(Loc.Get("random_head_on"), Icon.Face, Palette.Purple);
        }

        void RollRandomHead()
        {
            int id = HeadCatalog.PickRandom(Profile.unlockedHeads, Profile.selectedHead, () => UnityEngine.Random.value * 0.99999);
            if (id == Profile.selectedHead) return;
            Profile.selectedHead = id;
            SaveProfile();
            Session.SetHead(HeadCatalog.Get(id));
        }

        /// <summary>Réglages → Code promo : le code d'un partenaire débloque sa tête, une seule fois par joueur.</summary>
        public void AskPromoCode() =>
            _prompt.Ask(Loc.Get("promo_title"), "", InputField.ContentType.Standard, RedeemPromoCode, 24, Loc.Get("promo_note"));

        void RedeemPromoCode(string text)
        {
            var result = PromoCodes.Redeem(Profile, text, out var promo);
            switch (result)
            {
                case PromoResult.Empty:
                    return;
                case PromoResult.Unknown:
                    Stats.Event("promo_unknown");
                    _toast.Say(Loc.Get("promo_unknown"), Icon.Close, Palette.Primary, 3f);
                    return;
                case PromoResult.AlreadyUsed:
                    _toast.Say(Loc.Get("promo_used"), Icon.Check, Palette.Secondary, 3f);
                    return;
            }
            SaveProfile();
            Stats.Event("promo_ok", ("code", promo.Key));
            var head = HeadCatalog.Get(promo.HeadId);
            // Le personnage complet apparaît en grand (il tombe du ciel avec sa tenue et sa planche), puis « La porter ».
            _headReveal.Show(head, Loc.Get("promo_ok_title"), Loc.Format("promo_gift", promo.Partner), () => SelectHead(head.Id));
            if (_collection.Visible) _collection.Refresh();
        }

        public void SelectHead(int id)
        {
            if (Profile.avatarSeason >= 1) return;
            if (!Profile.unlockedHeads.Contains(id)) return;
            Profile.randomHead = false; // choisir une tête précise coupe le hasard
            Profile.selectedHead = id;
            SaveProfile();
            Session.SetHead(HeadCatalog.Get(id));
            _collection.Refresh();
        }

        /// <summary>Tête verrouillée touchée dans la collection : l'acheter (pièces) ou aller à la boutique (premium).</summary>
        public void TapLockedHead(HeadDef h)
        {
            if (h.Unlock == UnlockKind.Premium) { ShowShop("collection"); return; }
            // Tête de partenaire : on propose tout de suite d'entrer le code.
            if (h.Unlock == UnlockKind.Code) { AskPromoCode(); return; }
            if (h.Unlock != UnlockKind.Shop) { _toast.Say(Loc.UnlockText(h)); return; }
            if (Profile.coins < h.UnlockValue)
            {
                _confirm.Ask(Loc.Format("missing_coins", Loc.FormatScore(h.UnlockValue - Profile.coins)), Loc.Get("missing_coins_body"), Art.Portrait(h),
                    Loc.Get("shop"), () => ShowShop("tete"), Loc.Get("cancel"), null);
                _confirm.ShowCoins(Profile.coins, h.UnlockValue);
                return;
            }
            _confirm.Ask(Loc.Format("buy_head", h.Name(Loc.Language)), Loc.FormatScore(h.UnlockValue), Art.Portrait(h),
                Loc.Get("buy"), () =>
                {
                    if (!EconomyRun.BuyHead(Profile, h)) return;
                    _audio.Play(Sfx.Buy, 1, 0.85f);
                    Stats.Event("head_buy", ("id", h.Id), ("price", h.UnlockValue));
                    _toast.Say(Loc.Format("bought_head", h.Name(Loc.Language)), Icon.Face, Palette.Purple);
                    SelectHead(h.Id);
                    ShowCollection();
                }, Loc.Get("cancel"), null);
        }

        // ------------------------------------------------------------------ Dépenses en pièces (rien ne change le score)

        /// <summary>Pas assez de pièces : on dit combien il manque et on propose la boutique.</summary>
        void MissingCoins(int price, Sprite image)
        {
            _audio.Play(Sfx.Deny, 1, 0.8f);
            _confirm.Ask(Loc.Format("missing_coins", Loc.FormatScore(price - Profile.coins)), Loc.Get("missing_coins_body"), image,
                Loc.Get("see_coins"), () => { ShowShop("manque"); _shop.ScrollToCoins(); }, Loc.Get("cancel"), null);
            _confirm.ShowCoins(Profile.coins, price);
        }

        /// <summary>Planche touchée dans la boutique : la choisir, ou l'acheter.</summary>
        public void TapPlank(PlankSkin s)
        {
            if (s.AdExclusive && !Cosmetics.OwnsPlank(Profile, s.Id)) { _toast.Say(Loc.Get("plank_exclusive_hint"), 3f); return; }
            if (Cosmetics.OwnsPlank(Profile, s.Id))
            {
                Cosmetics.SelectPlank(Profile, s.Id);
                SaveProfile();
                Session.SetPlank(s);
                _shop.Refresh();
                return;
            }
            var preview = _shop.PlankSprite(s);
            if (Profile.coins < s.Price) { MissingCoins(s.Price, preview); return; }
            _confirm.Ask(Loc.Format("buy_plank", s.Name(Loc.Language)), Loc.Format("price_coins", Loc.FormatScore(s.Price)) + "\n\n" + Loc.Get("cosmetic_note"), preview,
                Loc.Get("buy"), () =>
                {
                    if (!Cosmetics.BuyPlank(Profile, s)) return;
                    _audio.Play(Sfx.Buy, 1, 0.85f);
                    Stats.Event("plank_buy", ("id", s.Id), ("price", s.Price));
                    SaveProfile();
                    Session.SetPlank(s);
                    _toast.Reward(Icon.Star, Palette.Secondary, Loc.Format("bought_plank", s.Name(Loc.Language)), Loc.Get("plank_equipped_detail"), 0);
                    _shop.Refresh();
                    if (_avatar.Visible) _avatar.Refresh(); // achetée depuis Mon Basile : la carte perd son prix tout de suite
                }, Loc.Get("cancel"), null);
        }

        /// <summary>Machine à surprises : chances affichées avant d'ouvrir, jamais de doublon.</summary>
        public void OpenSurprise()
        {
            if (!SurpriseBox.Available(Profile)) { _toast.Say(Loc.Get("surprise_none"), Icon.Gift, Palette.Purple); return; }
            if (Profile.surpriseTickets <= 0 && Profile.coins < SurpriseBox.Price) { MissingCoins(SurpriseBox.Price, Art.IconSprite(Icon.Gift)); return; }
            _surprise.Present();
        }

        /// <summary>Bouton Ouvrir de la machine : la tête est tirée et payée, puis le carrousel la montre.</summary>
        public void ConfirmSurprise()
        {
            if (_surprise.Busy) return;
            var pool = SurpriseBox.Odds(Profile);
            bool free = Profile.surpriseTickets > 0;
            var won = SurpriseBox.Open(Profile, GameRng.HashSeed(Profile.playerId + "|surprise"), free);
            if (won == null) { _surprise.Hide(); MissingCoins(SurpriseBox.Price, Art.IconSprite(Icon.Gift)); return; }
            Stats.Event("surprise_open", ("kind", won.Kind.ToString()), ("id", won.Kind == PrizeKind.Head ? won.Head.Id : won.Kind == PrizeKind.Item ? (won.Item.Key.GetHashCode() & 0xFFFF) : won.Kind == PrizeKind.Plank ? won.Plank.Id : won.Coins), ("free", free), ("n", Profile.surprisesOpened));
            SaveProfile();
            _haptics.Medium();
            _surprise.Spin(won, pool);
        }

        /// <summary>Lot de la machine à « porter » : la tête ou la planche gagnée.</summary>
        public void WearPrize(Prize p)
        {
            if (p == null) return;
            if (p.Kind == PrizeKind.Head) SelectHead(p.Head.Id);
            else if (p.Kind == PrizeKind.Item) { WearAvatarItem(p.Item); if (!Profile.seenItems.Contains(p.Item.Key)) Profile.seenItems.Add(p.Item.Key); SaveProfile(); }
            else if (p.Kind == PrizeKind.Plank) TapPlank(p.Plank);
        }

        public void OnSurpriseClosed() { if (_shop.Visible) _shop.Refresh(); if (_collection.Visible) _collection.Refresh(); if (_avatar.Visible) _avatar.Refresh(); }

        public void BuyShield()
        {
            if (Profile.streakShields >= StreakShield.Max) { _toast.Say(Loc.Get("shield_full"), Icon.Calendar, Palette.Accent); return; }
            if (Profile.coins < StreakShield.Price) { MissingCoins(StreakShield.Price, Art.IconSprite(Icon.Calendar)); return; }
            _confirm.Ask(Loc.Get("shield_title"), Loc.Get("shield_desc") + "\n\n" + Loc.Format("price_coins", Loc.FormatScore(StreakShield.Price)), Art.IconSprite(Icon.Calendar),
                Loc.Get("buy"), () =>
                {
                    if (!StreakShield.Buy(Profile)) return;
                    _audio.Play(Sfx.Buy, 1, 0.85f);
                    Stats.Event("shield_buy", ("stock", Profile.streakShields));
                    SaveProfile();
                    _toast.Say(Loc.Format("shield_stock", Profile.streakShields, StreakShield.Max), Icon.Calendar, Palette.Accent);
                    _shop.Refresh();
                }, Loc.Get("cancel"), null);
        }

        // ------------------------------------------------------------------ Cadeau, missions

        public void ClaimGift(bool doubled)
        {
            if (!DailyGift.Available(Profile.gift, LocalDay)) { _gift.Hide(); return; }
            void Claim(bool twice)
            {
                var r = DailyGift.Claim(Tuning.economy, Profile, LocalDay, GameRng.HashSeed(Profile.playerId + "|gift"));
                if (r == null) { _gift.Hide(); return; }
                if (twice) Wallet.Add(Profile, r.DoublableCoins);
                int coins = r.Coins * (twice ? 2 : 1);
                Stats.Event("gift_claim", ("day", r.Day), ("item", r.Item.ToString()), ("doubled", twice));
                SaveProfile();
                _gift.Hide();
                _home.Refresh();
                if (DailyGift.ShieldsUsedLastClaim > 0) _toast.Reward(Icon.Calendar, Palette.Accent, Loc.Get("shield_used"), Loc.Format("shield_stock", Profile.streakShields, StreakShield.Max), 0);
                switch (r.Item)
                {
                    case GiftItem.Chest:
                        // Le coffre du jour s'ouvre devant le joueur, comme celui des parties (on le tapote).
                        _chest.PresentLoot(r.Chest.Coins * (twice ? 2 : 1), r.Chest.Head, Loc.Get("gift_chest_title"), () =>
                        {
                            _home.Refresh();
                            // Certains jours donnent un coffre ET des pièces (1.6) : on les annonce après le coffre.
                            if (coins > 0) _toast.Reward(Icon.Gift, Palette.Primary, Loc.Get("gift_title"), Loc.Format("gift_day", r.Day), coins);
                            // Puis la fenêtre suivante de l'accueil, s'il y en a une (récompense de ligue…).
                            if (_home.Visible) HomePopups();
                        }, r.Chest.Tier, r.Chest.Item);
                        break;
                    case GiftItem.Ticket:
                        _toast.Reward(Icon.Gift, Palette.Purple, Loc.Get("gift_ticket_title"), null, coins);
                        if (SurpriseBox.Available(Profile)) _surprise.Present();
                        break;
                    case GiftItem.Head:
                        if (r.Head != null)
                        {
                            var head = r.Head;
                            _headReveal.Show(head, Loc.Get("gift_head_title"), coins > 0 ? "+" + Loc.FormatScore(coins) + " " + Loc.Get("coins_word") : Loc.Get("gift_head_sub"), () => SelectHead(head.Id));
                        }
                        else _toast.Reward(Icon.Gift, Palette.Primary, Loc.Get("gift_title"), Loc.Format("gift_day", r.Day), coins);
                        break;
                    case GiftItem.Item:
                    case GiftItem.BigItem:
                        if (r.Avatar != null)
                        {
                            // L'objet pour Basile : on le montre, et on propose de le porter tout de suite.
                            var gift = r.Avatar;
                            _confirm.Ask(Loc.Format("gift_item_title", gift.Name(Loc.Language)), coins > 0 ? "+" + Loc.FormatScore(coins) + " " + Loc.Get("coins_word") : "", Art.ItemIcon(gift) ?? Art.IconSprite(Icon.Gift),
                                Loc.Get("wear_item"), () => WearAvatarItem(gift), Loc.Get("later"), null);
                        }
                        else _toast.Reward(Icon.Gift, Palette.Primary, Loc.Get("gift_title"), Loc.Format("gift_day", r.Day), coins);
                        break;
                    case GiftItem.Xp:
                        if (r.Xp > 0) _toast.Reward(Icon.Star, Palette.Secondary, Loc.Get("gift_xp_title"), Loc.Format("gift_xp", Loc.FormatScore(r.Xp)), coins);
                        else _toast.Reward(Icon.Gift, Palette.Primary, Loc.Get("gift_title"), Loc.Format("gift_day", r.Day), coins);
                        break;
                    case GiftItem.Shield:
                        if (r.Shield) _toast.Reward(Icon.Calendar, Palette.Accent, Loc.Get("gift_shield_title"), Loc.Format("shield_stock", Profile.streakShields, StreakShield.Max), coins);
                        else _toast.Reward(Icon.Gift, Palette.Primary, Loc.Get("gift_title"), Loc.Format("gift_day", r.Day), coins);
                        break;
                    case GiftItem.Plank:
                        if (r.Plank != null)
                        {
                            var plank = r.Plank;
                            _confirm.Ask(Loc.Format("gift_plank_title", plank.Name(Loc.Language)), coins > 0 ? "+" + Loc.FormatScore(coins) + " " + Loc.Get("coins_word") : "", MetaUi.PlankPreview(Art, plank),
                                Loc.Get("wear"), () => TapPlank(plank), Loc.Get("later"), null);
                        }
                        else _toast.Reward(Icon.Gift, Palette.Primary, Loc.Get("gift_title"), Loc.Format("gift_day", r.Day), coins);
                        break;
                    default:
                        _toast.Reward(Icon.Gift, Palette.Primary, Loc.Get("gift_title"), Loc.Format("gift_day", r.Day), coins);
                        break;
                }
            }
            if (doubled) WatchRewarded(Placements.GiftDouble, () => Claim(true));
            else Claim(false);
        }

        /// <summary>Ce que le cadeau de tel jour fera gagner, en quelques mots (rappel « demain »).</summary>
        string GiftWords(int day, int week, int number)
        {
            var t = Tuning.economy;
            var kind = DailyGift.ItemOf(t, day, week);
            switch (kind)
            {
                case GiftItem.Item:
                case GiftItem.BigItem:
                    return DailyGift.NextItem(Profile, number, day, kind == GiftItem.BigItem) != null ? Loc.Get("gift_notif_item")
                        : Loc.Format("gift_notif_coins", Loc.FormatScore(DailyGift.Amount(t, day, week) + (kind == GiftItem.BigItem ? DailyGift.BigItemFallbackCoins : DailyGift.ItemFallbackCoins)));
                case GiftItem.Xp:
                    return Loc.Format(DailyGift.XpUseful(Profile) ? "gift_notif_xp" : "gift_notif_coins", Loc.FormatScore(DailyGift.XpOf(t, day, week)));
                case GiftItem.Shield:
                    return DailyGift.ShieldUseful(Profile) ? Loc.Get("gift_notif_shield") : Loc.Format("gift_notif_coins", Loc.FormatScore(DailyGift.Amount(t, day, week) + DailyGift.ShieldFallbackCoins));
                case GiftItem.Chest: return Loc.Get("gift_notif_chest");
                case GiftItem.Ticket: return Loc.Get("gift_notif_ticket");
                case GiftItem.Plank: return DailyGift.NextPlank(Profile) != null ? Loc.Get("gift_notif_plank") : Loc.Format("gift_notif_coins", Loc.FormatScore(DailyGift.Amount(t, day, week) + DailyGift.PlankFallbackCoins));
                case GiftItem.Head: return DailyGift.NextHead(Profile) != null ? Loc.Get("gift_notif_head") : Loc.Format("gift_notif_coins", Loc.FormatScore(DailyGift.Amount(t, day, week) + HeadCatalog.TreasureFallbackCoins));
                default: return Loc.Format("gift_notif_coins", Loc.FormatScore(DailyGift.Amount(t, day, week)));
            }
        }

        public void RerollMission(int index)
        {
            WatchRewarded(Placements.Reroll, () =>
            {
                if (Missions.Reroll(Profile, index)) Stats.Event("mission_reroll", ("index", index));
                _missions.Refresh();
            });
        }

        // ------------------------------------------------------------------ Boutique

        /// <summary>Achats demandés par le joueur et pas encore terminés (voir OnPurchased).</summary>
        readonly HashSet<string> _buying = new HashSet<string>();

        public void BuyProduct(string id)
        {
            if (!_purchases.IsAvailable) { _toast.Say(Loc.Get("store_unavailable")); return; }
            if (_buying.Contains(id)) return; // deuxième toucher pendant que la feuille de paiement s'ouvre
            Stats.Event("iap_start", ("product", id));
            _buying.Add(id);
            _purchases.Buy(id, ok =>
            {
                _buying.Remove(id);
                if (!ok) { _toast.Say(Loc.Get("purchase_failed")); Stats.Event("iap_fail", ("product", id)); }
            });
        }

        /// <summary>Le store confirme un achat (ou le rend après une réinstallation) : on donne le produit.</summary>
        void OnPurchased(string id)
        {
            // Achats de test effacés (TestFlight) : ce que le magasin redonne tout seul au lancement est ignoré ; seul un
            // achat demandé maintenant (ou « Restaurer mes achats », qui lève l'effacement) donne le produit.
            if (Profile.testPurchasesCleared && !_buying.Contains(id)) return;
            if (!Shop.Grant(Profile, id)) return;
            Stats.Event("iap_done", ("product", id));
            // Basile doré, Légendes : leurs pièces d'avatar arrivent avec l'achat.
            if (Profile.avatarSeason >= 1)
            {
                var items = AvatarCatalog.CheckEarned(Profile);
                if (id == Shop.Starter && AvatarCatalog.Owns(Profile, "skin." + AvatarCatalog.GoldenSkin))
                {
                    var gold = AvatarCatalog.Get("skin." + AvatarCatalog.GoldenSkin);
                    if (gold != null) AvatarCatalog.Wear(Profile.avatar, gold);
                    ApplyMyLook();
                }
                if (items.Count > 0 && _avatar.Visible) _avatar.Refresh();
            }
            SaveProfile();
            // Écrit sur le disque avant de répondre au magasin : un achat payé n'est jamais perdu si l'appli est fermée
            // juste après (le magasin considère le produit livré dès que cette fonction rend la main).
            SaveService.Flush();
            if (id == Shop.CurrentPass)
            {
                _toast.Reward(Icon.Crown, Palette.Accent, Loc.Get("pass_thanks"), Loc.Get("pass_thanks_sub"), 0);
                _audio.Play(Sfx.Buy, 1, 0.9f);
                if (_season.Visible) _season.Refresh();
            }
            else _toast.Say(Loc.Get("thanks"), Icon.Heart, Palette.Primary);
            if (_shop.Visible) _shop.Refresh();
            if (_settings.Visible) _settings.Refresh();
            if (_home.Visible) _home.Refresh();
            if (_confirm.Visible) _confirm.Hide();
        }

        public void WatchFreeCoins()
        {
            if (AdPolicy.FreeCoinsLeft(Tuning.ads, Profile.ads, LocalDay) <= 0) { _toast.Say(Loc.Get("free_coins_none")); return; }
            WatchRewarded(Placements.FreeCoins, () =>
            {
                Profile.ads.freeCoinsToday++;
                Wallet.Add(Profile, Tuning.ads.freeCoinsAmount);
                _toast.Reward(Icon.Coin, Palette.Accent, Loc.Get("free_coins_title"), Loc.Format("free_coins_left", AdPolicy.FreeCoinsLeft(Tuning.ads, Profile.ads, LocalDay)), Tuning.ads.freeCoinsAmount);
                if (_shop.Visible) _shop.Refresh();
            });
        }

        // ------------------------------------------------------------------ Roue, quête, événement (Core/LiveOps.cs)

        public void ShowWheel()
        {
            FinalizeRun();
            Stats.Event("wheel_open", ("free", Wheel.FreeReady(Profile.wheel, Now) ? 1 : 0));
            Show(_wheelScreen);
        }

        public void ShowQuest() => _questScreen.Show();
        public void ShowEvent() => _eventScreen.Show();

        /// <summary>Tour de roue (gratuit, ou après une vidéo) : le lot est tiré et donné ; l'écran l'annonce à l'arrêt.</summary>
        public Wheel.Result SpinWheel(bool viaAd)
        {
            var r = Wheel.Spin(Profile, viaAd, Now, LocalDay, (uint)Environment.TickCount ^ (uint)Profile.wheel.spins * 7919u);
            if (r == null) return null;
            SaveProfile();
            Stats.Event("wheel_spin", ("ad", viaAd ? 1 : 0), ("prize", r.Kind.ToString()), ("coins", r.Coins));
            ScheduleNotifications();
            return r;
        }

        /// <summary>Le joueur a vu son lot : coffre ouvert devant lui, tête portée, accueil à jour.</summary>
        public void AfterWheelPrize(Wheel.Result r, bool viaAd)
        {
            if (r == null) return;
            if (r.Item != null) _toast.Reward(Icon.Star, Palette.Purple, Loc.Format("av_new_item", r.Item.Name(Loc.Language)), Loc.Get("wheel_detail_Jackpot"), 0);
            if (r.Head != null) { SelectHead(r.Head.Id); _toast.Reward(Icon.Crown, Palette.Purple, Loc.Format("new_head", r.Head.Name(Loc.Language)), Loc.Get("wheel_detail_Jackpot"), 0); }
            if (r.Chest != null) _chest.PresentLoot(r.Chest.Coins, r.Chest.Head, Loc.Get("wheel_chest_title"), () => { if (_wheelScreen.Visible) _wheelScreen.Refresh(); }, r.Chest.Tier, r.Chest.Item);
        }

        // ------------------------------------------------------------------ Vidéos de la boutique (Core/AdRewards.cs)

        /// <summary>Une vidéo pour la Superstar (tête exclusive) : chaque vidéo vue compte, même des jours après.</summary>
        public void WatchForExclusiveHead()
        {
            var head = AdRewards.ExclusiveHead;
            if (head == null || AdRewards.HeadOwned(Profile)) return;
            WatchRewarded(Placements.ExclusiveHead, () =>
            {
                bool won = AdRewards.WatchedForHead(Tuning.ads, Profile);
                string name = head.Name(Loc.Language);
                if (won)
                {
                    Stats.Event("video_head_won", ("views", Profile.adRewards.headViews));
                    SelectHead(head.Id);
                    _toast.Reward(Icon.Crown, Palette.Purple, Loc.Format("video_won_head", name), Loc.Get("video_won_head_detail"), 0);
                    _haptics.Medium();
                }
                else VideoStepToast(AdRewards.HeadNeeded(Tuning.ads) - Profile.adRewards.headViews, name);
                if (_shop.Visible) _shop.Refresh();
            });
        }

        /// <summary>Une vidéo pour la planche « Scène étoilée » (assortie, exclusive).</summary>
        public void WatchForExclusivePlank()
        {
            var plank = AdRewards.ExclusivePlank;
            if (plank == null || AdRewards.PlankOwned(Profile)) return;
            WatchRewarded(Placements.ExclusivePlank, () =>
            {
                bool won = AdRewards.WatchedForPlank(Tuning.ads, Profile);
                string name = plank.Name(Loc.Language);
                if (won)
                {
                    Stats.Event("video_plank_won", ("views", Profile.adRewards.plankViews));
                    Session.SetPlank(plank);
                    _toast.Reward(Icon.Star, Palette.Purple, Loc.Format("video_won_plank", name), Loc.Get("plank_equipped_detail"), 0);
                    _haptics.Medium();
                }
                else VideoStepToast(AdRewards.PlankNeeded(Tuning.ads) - Profile.adRewards.plankViews, name);
                if (_shop.Visible) _shop.Refresh();
            });
        }

        void VideoStepToast(int left, string name)
        {
            _toast.Say(left <= 1 ? Loc.Format("video_last", name) : Loc.Format("video_left", left, name), Icon.Film, Palette.Purple);
        }

        /// <summary>Un coffre gratuit contre une vidéo (quelques fois par jour).</summary>
        public void WatchForChest()
        {
            if (AdRewards.ChestsLeft(Tuning.ads, Profile, LocalDay) <= 0)
            {
                _toast.Say(Loc.Format("video_chest_none", Tuning.ads.adChestsPerDay));
                return;
            }
            WatchRewarded(Placements.VideoChest, () =>
            {
                var loot = AdRewards.OpenChest(Tuning.ads, Profile, LocalDay, (uint)Environment.TickCount);
                if (loot == null) return;
                SaveProfile();
                Stats.Event("video_chest", ("coins", loot.Coins), ("head", loot.Head != null ? 1 : 0));
                _chest.PresentLoot(loot.Coins, loot.Head, Loc.Get("video_chest_won"), () => { if (_shop.Visible) _shop.Refresh(); }, loot.Tier, loot.Item);
            });
        }

        // ------------------------------------------------------------------ Rappels

        public void SetNotifications(bool on)
        {
            if (!on)
            {
                Profile.settings.notifications = false;
                _notifications.CancelAll();
                SaveProfile();
                if (_settings.Visible) _settings.Refresh();
                SyncPush(); // plus de notification de duel non plus : le jeton est effacé en ligne
                return;
            }
            _notifications.RequestPermission(granted =>
            {
                Profile.settings.notifications = granted;
                Stats.Event("notif_permission", ("granted", granted));
                SaveProfile();
                if (_settings.Visible) _settings.Refresh();
                RefreshPushToken(true);
            });
        }

        /// <summary>
        /// Rappels programmés en quittant l'appli : au plus un par jour, en fin d'après-midi.
        /// Demain : cadeau et missions. Ce soir : série de défi en danger. Dans 3 jours : retour.
        /// </summary>
        void ScheduleNotifications()
        {
            if (!_notifications.IsSupported || !Profile.settings.notifications) return;
            _notifications.CancelAll();
            var today = DateTime.Now.Date;
            var now = DateTime.Now;
            // Au plus un rappel par jour (promis dans la politique de confidentialité) : le plus utile du jour gagne.
            var plan = new SortedDictionary<DateTime, (string id, string title, string body, DateTime at)>();
            void Add(string id, string title, string body, DateTime at)
            {
                if (at <= now.AddMinutes(5) || plan.ContainsKey(at.Date)) return;
                plan[at.Date] = (id, title, body, at);
            }
            int streak = Daily.CurrentStreak(Profile.daily, TodayKey);
            if (streak >= 2 && !Daily.PlayedToday(Profile.daily, TodayKey))
                Add("serie", Loc.Format("notif_streak_title", streak), Loc.Get("notif_streak_body"), today.AddHours(19));
            // Roue de la chance : prête 24 h après le dernier tour gratuit (jamais en pleine nuit).
            double wheelIn = Wheel.FreeIn(Profile.wheel, Now);
            if (Profile.wheel.spins > 0 && wheelIn > 0)
            {
                var at = now.AddSeconds(wheelIn);
                if (at.Hour < 9) at = at.Date.AddHours(9);
                else if (at.Hour >= 21) at = at.Date.AddDays(1).AddHours(9);
                Add("roue", Loc.Get("notif_wheel_title"), Loc.Get("notif_wheel_body"), at);
            }
            string tomorrow = today.AddDays(1).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
            int nextDay = DailyGift.NextDay(Profile.gift, tomorrow, DailyGift.Cycle(Tuning.economy));
            int nextWeek = DailyGift.WeekIndex(Tuning.economy, Profile.gift, tomorrow, 0, Profile.playerId);
            Add("cadeau", Loc.Get("notif_gift_title"), Loc.Format("notif_gift_body", GiftWords(nextDay, nextWeek, DailyGift.CycleNumber(Tuning.economy, Profile.gift, tomorrow, 0))), today.AddDays(1).AddHours(18).AddMinutes(30));
            // Superstar : plus que quelques vidéos (seulement si le joueur a commencé).
            int views = Profile.adRewards.headViews, need = AdRewards.HeadNeeded(Tuning.ads);
            if (views > 0 && !AdRewards.HeadOwned(Profile))
                Add("superstar", Loc.Get("notif_superstar_title"), Loc.Format("notif_superstar_body", need - views), today.AddDays(2).AddHours(18).AddMinutes(15));
            // Événement : les derniers jours de la semaine, s'il reste des paliers.
            if (Profile.week.week == WeeklyEvent.WeekKey(DateTime.UtcNow) && Profile.week.tiers < WeeklyEvent.TierFractions.Length)
            {
                var left = WeeklyEvent.Left(DateTime.UtcNow);
                if (left.TotalHours > 30) Add("semaine", Loc.Get("notif_event_title"), Loc.Get("notif_event_body"), now.Add(left).AddHours(-30).Date.AddHours(18));
            }
            Add("retour", Loc.Get("notif_comeback_title"), Loc.Format("notif_comeback_body", Loc.FormatScore(Profile.bestScore)), today.AddDays(3).AddHours(18).AddMinutes(30));
            foreach (var n in plan.Values) _notifications.Schedule(n.id, n.title, n.body, n.at);
        }

        // ------------------------------------------------------------------ Notification de duel (1.5, docs/NOTIFICATIONS.md)

        /// <summary>
        /// Notifications de duel possibles dans ce build : iPhone, et capacité Push ajoutée à l'app (interrupteur Bascule >
        /// Notifications de duel (iOS), qui pose le symbole BASCULE_PUSH). Sinon les textes ne parlent que des rappels.
        /// </summary>
        public bool DuelPushAvailable =>
#if UNITY_IOS && BASCULE_PUSH
            _notifications.IsSupported;
#else
            false;
#endif

        /// <summary>Jeton de notification de ce téléphone : null tant qu'iOS ne l'a pas donné, vide s'il n'y en a pas.</summary>
        string _pushToken;
        /// <summary>Dernières données rangées en ligne (jeton, amis, fuseau) : rien n'est renvoyé tant qu'elles ne changent pas.</summary>
        string _pushSynced;
        bool _pushBusy;
        DateTime _pushTokenAt = DateTime.MinValue, _pushRetryAt = DateTime.MinValue;

        /// <summary>
        /// Redemande le jeton (au lancement en ligne, au retour dans l'appli, après l'accord) : iOS peut le changer, et le
        /// joueur peut couper les notifications dans les Réglages de l'iPhone. Au plus toutes les 10 minutes sauf
        /// <paramref name="force"/>.
        /// </summary>
        void RefreshPushToken(bool force = false)
        {
            if (!_notifications.IsSupported || !Profile.settings.notifications) { SyncPush(); return; }
            if (!force && (DateTime.UtcNow - _pushTokenAt).TotalMinutes < 10) return;
            _pushTokenAt = DateTime.UtcNow;
            _notifications.GetPushToken(token =>
            {
                if (token == null) return; // pas de réponse claire d'iOS : rien ne change, on redemandera (10 min, ou au lancement)
                _pushToken = token;
                SyncPush();
            });
        }

        /// <summary>
        /// Range en ligne (données privées) le jeton, les amis confirmés et le fuseau horaire, seulement quand ils changent
        /// (vérifié toutes les 4 s sur les menus : une liste d'amis qui change est prise en compte d'elle-même). Rappels
        /// coupés ou refusés : le jeton est effacé, plus aucune notification de duel n'arrive.
        /// </summary>
        async void SyncPush()
        {
            if (_pushBusy || !Leaderboard.Service.IsOnline || DateTime.UtcNow < _pushRetryAt) return;
            string token = Profile.settings.notifications ? _pushToken : "";
            if (token == null) return;                                       // jeton pas encore connu
            if (token.Length == 0 && !Profile.settings.pushShared) return;   // rien en ligne, rien à effacer
            string friends = token.Length == 0 ? "" : DuelPush.FriendsCsv(Friendship.ConfirmedFriends(Profile));
            string tz = token.Length == 0 ? "" : DuelPush.FormatTz(DateTimeOffset.Now.Offset);
            string state = token + "|" + friends + "|" + tz;
            if (state == _pushSynced) return;
            _pushBusy = true;
            try
            {
                if (token.Length > 0 && !Profile.settings.pushShared)
                {
                    // Noté AVANT l'envoi : si la sauvegarde se perdait juste après, couper les rappels n'effacerait plus rien.
                    Profile.settings.pushShared = true;
                    SaveProfile();
                }
                if (!await Leaderboard.Service.UpdatePushAsync(token, friends, tz))
                {
                    _pushRetryAt = DateTime.UtcNow.AddSeconds(60); // Cloud Save indisponible : pas une requête toutes les 4 s
                    return;
                }
                _pushSynced = state;
                if (token.Length == 0 && Profile.settings.pushShared)
                {
                    Profile.settings.pushShared = false;
                    SaveProfile();
                }
            }
            finally { _pushBusy = false; }
        }

        /// <summary>Le serveur prévient l'ami invité (rien n'est affiché ici : l'invitation marche avec ou sans).</summary>
        async void SendDuelPush(string friendId)
        {
            string status = await Leaderboard.Service.SendDuelPushAsync(friendId);
            if (string.IsNullOrEmpty(status)) return;
            Stats.Event("duel_push", ("status", status));
            if (status != "sent" && status != "off") Debug.Log("[Bascule] Notification de duel : " + status);
        }

        public void AskPseudo()
        {
            _prompt.Ask(Loc.Get("pseudo_title"), Profile.pseudo, InputField.ContentType.Standard, name =>
            {
                if (string.IsNullOrWhiteSpace(name)) return;
                // Pseudo visible par tout le monde : longueur, caractères et grossièretés vérifiés.
                name = PseudoFilter.Clean(name);
                if (name == null) { _toast.Say(Loc.Get("pseudo_refused"), 3.5f); return; }
                SetPseudo(name);
            }, 16, Loc.Get("pseudo_rules"));
        }

        /// <summary>Pseudo déjà vérifié (PseudoFilter) : enregistré et envoyé au classement.</summary>
        public async void SetPseudo(string name)
        {
            Profile.pseudo = name;
            SaveProfile();
            Stats.Event("pseudo_set");
            await Leaderboard.Service.SetPseudoAsync(name);
            if (_leaderboard.Visible) _leaderboard.Refresh();
        }

        // ------------------------------------------------------------------ Premier lancement : pseudo, âge, pubs

        /// <summary>Pseudo : demandé après quelques parties (ou plus tôt, en ouvrant le classement), plus avant de jouer.</summary>
        bool NeedsPseudo => string.IsNullOrEmpty(Profile.pseudo) && !Profile.pseudoAsked && Profile.gamesPlayed >= PseudoAfterGames;
        public const int PseudoAfterGames = 3;
        /// <summary>Âge et pubs : demandés une fois que le joueur a fait sa première partie.</summary>
        bool NeedsPrivacyNow => PrivacyRules.NeedsAsking(Profile, CurrentYear) && Profile.gamesPlayed >= 1;
        bool NeedsOnboarding => NeedsPseudo || NeedsPrivacyNow;

        /// <summary>« C'est parti ! » sur l'écran de bienvenue : on enchaîne sur le pseudo (l'âge et les pubs viendront après la 1re partie).</summary>
        public void AfterWelcome()
        {
            if (NeedsOnboarding) _onboard.Open(AfterOnboarding, NeedsPseudo, NeedsPrivacyNow);
            else AfterOnboarding();
        }

        void AfterOnboarding()
        {
            if (PrivacyRules.AgeKnown(Profile)) Stats.Event("privacy_done");
            SaveProfile();
            // La régie démarre une fois l'âge et le choix connus (sans effet si elle tourne déjà).
            if (!PrivacyRules.NeedsAsking(Profile, CurrentYear)) StartAds();
        }

        /// <summary>
        /// Choix des pubs (premier lancement ou réglages). Accord d'un joueur de 15 ans ou plus sur iPhone : la demande
        /// d'iOS suit (une seule fois dans la vie de l'app). <paramref name="then"/> : quand tout est fini.
        /// </summary>
        public void SetAdChoice(AdChoice choice, Action then)
        {
            if (choice == AdChoice.Personalized && PrivacyRules.IsMinor(Profile, CurrentYear))
            {
                _toast.Say(Loc.Get("ads_personal_minor_toast"), 3f);
                then?.Invoke();
                return;
            }
            PrivacyRules.SetChoice(Profile, choice, CurrentYear);
            SaveProfile();
            Stats.Event("ads_choice", ("personal", choice == AdChoice.Personalized ? 1 : 0));
            if (choice == AdChoice.Personalized && TrackingPermission.CanAsk)
            {
                TrackingPermission.Request(this, granted =>
                {
                    Stats.Event("att", ("granted", granted ? 1 : 0));
                    ApplyAdPrivacy();
                    then?.Invoke();
                });
                return;
            }
            ApplyAdPrivacy();
            then?.Invoke();
        }

        // ------------------------------------------------------------------ Diagnostic des pubs (caché)

        int _versionTaps;
        float _versionTapTime;

        /// <summary>
        /// Réglages : toucher 7 fois la ligne de version affiche l'état de la régie (codes d'erreur LevelPlay) ;
        /// 7 fois de plus demande le Test Suite LevelPlay au prochain lancement. Rien ne change pour le joueur.
        /// </summary>
        public void OnVersionTapped()
        {
            if (Time.unscaledTime - _versionTapTime > 1.5f) _versionTaps = 0;
            _versionTapTime = Time.unscaledTime;
            _versionTaps++;
            // Version TestFlight (ou éditeur) : 5 touches montrent l'écran de mise à jour obligatoire, pour le voir sur
            // un vrai téléphone avant la sortie. Jamais dans la version de l'App Store.
            if (_versionTaps == 5 && (StoreEnvironment.IsTest || Application.isEditor)) { PreviewUpdateGate(); return; }
            // Dans une fenêtre (une ligne par type de pub) : dans une notification, le texte débordait.
            // Version TestFlight : second bouton « Achats de test » (jamais dans la version de l'App Store).
            if (_versionTaps == 7)
            {
                if (StoreEnvironment.IsTest)
                    _confirm.Ask("LevelPlay", AdDiagnostic, Art.IconSprite(Icon.Film), "OK", null, Loc.Get("test_purchases"), AskClearTestPurchases);
                else _confirm.Ask("LevelPlay", AdDiagnostic, Art.IconSprite(Icon.Film), "OK", null, null, null);
            }
            if (_versionTaps == 14)
            {
#if BASCULE_LEVELPLAY && !UNITY_EDITOR
                PlayerPrefs.SetInt(LevelPlayAdService.TestSuitePref, 1);
                PlayerPrefs.Save();
#endif
                _toast.Say(Loc.Get("diag_testsuite"), 5f);
                _versionTaps = 0;
            }
        }

        /// <summary>
        /// Version de test seulement : efface les achats faits avec TestFlight sur ce téléphone (Apple ne permet pas de les
        /// effacer, et le jeu les garde dans sa sauvegarde), pour revoir les offres de la boutique et les pubs.
        /// </summary>
        void AskClearTestPurchases()
        {
            if (!StoreEnvironment.IsTest) return;
            _confirm.Ask(Loc.Get("test_purchases"), Loc.Get("test_purchases_body"), Art.IconSprite(Icon.Replay),
                Loc.Get("test_purchases_ok"), ClearTestPurchases, Loc.Get("cancel"), null);
        }

        void ClearTestPurchases()
        {
            if (!StoreEnvironment.IsTest) return;
            int head = Profile.selectedHead;
            Shop.ClearTestPurchases(Profile);
            SaveProfile();
            if (Profile.selectedHead != head) Session.SetHead(AvatarCatalog.MyHead(Profile));
            _toast.Say(Loc.Get("test_purchases_done"), 3f);
            if (_settings.Visible) _settings.Refresh();
            if (_shop.Visible) _shop.Refresh();
            if (_home.Visible) _home.Refresh();
        }

        string AdDiagnostic
        {
            get
            {
#if BASCULE_LEVELPLAY && !UNITY_EDITOR
                if (_ads is LevelPlayAdService lp) return lp.Diagnostic;
#endif
                return _ads.IsSimulated ? Loc.Get("diag_simulated") : "Unity Ads";
            }
        }

        // ------------------------------------------------------------------ Modération du classement

        public void ShowPlayerMenu(string playerId, string name) => ShowPlayerProfile(playerId, name, -1, 0, 0);

        /// <summary>
        /// Profil d'un joueur touché dans le classement : sa tête, son pseudo, sa place et son record, et selon le cas
        /// « Ajouter en ami », « Accepter / Refuser » sa demande, ou « Défier » et « Retirer des amis » ; « Signaler » et
        /// « Bloquer » toujours. <paramref name="head"/> = -1 : inconnue (on prend celle publiée avec son code ami).
        /// </summary>
        /// <param name="daily">Joueur touché dans l'onglet Jour : sa place et son score sont ceux du jour.</param>
        /// <summary>Code de mon Basile, envoyé avec mes scores (null avant la saison).</summary>
        string MyAvatarCode => Profile.avatarSeason >= 1 && Profile.avatar != null ? Profile.avatar.Code : null;

        /// <summary>
        /// La tête à montrer pour une ligne de classement : mon Basile d'aujourd'hui pour ma ligne, le Basile envoyé avec
        /// son score pour un autre joueur, sinon son ancienne tête (versions d'avant la 2.0).
        /// </summary>
        public HeadDef HeadOf(LeaderboardEntry e)
        {
            if (e == null) return HeadCatalog.Get(0);
            if (e.IsMe) return AvatarCatalog.MyHead(Profile);
            try { return AvatarCatalog.HeadOf(e.Head, e.Avatar); }
            catch (Exception) { return HeadCatalog.Get(e.Head); }
        }

        public void ShowPlayerProfile(string playerId, string name, int head, int rank, int score, bool daily = false, HeadDef face = null)
        {
            if (string.IsNullOrEmpty(playerId) || playerId == Leaderboard.Service.PlayerId) return;
            if (head < 0) head = FriendHeads.TryGetValue(playerId, out var fh) ? fh : RequestHead(playerId);
            _playerMenu.Open(playerId, name, head, rank, score, daily, face);
            LoadPlayerCard(playerId, head);
        }

        /// <summary>Fiches publiques déjà lues (Basile, emote, niveau), gardées deux minutes.</summary>
        readonly Dictionary<string, (PlayerCard card, float at)> _cards = new Dictionary<string, (PlayerCard, float)>();

        /// <summary>Va chercher la fiche publique du joueur affiché : son Basile du moment en entier et son niveau.</summary>
        async void LoadPlayerCard(string playerId, int legacyHead)
        {
            PlayerCard card;
            if (_cards.TryGetValue(playerId, out var known) && Time.unscaledTime - known.at < 120f) card = known.card;
            else
            {
                try { card = await Leaderboard.Service.GetPlayerCardAsync(playerId); }
                catch (Exception) { card = null; }
                if (card == null) return;
                _cards[playerId] = (card, Time.unscaledTime);
            }
            if (!_playerMenu.Visible || _playerMenu.PlayerId != playerId) return;
            HeadDef look = null;
            if (!string.IsNullOrEmpty(card.Avatar))
            {
                try { look = AvatarCatalog.HeadOf(legacyHead, card.Avatar); }
                catch (Exception) { look = null; } // code d'une version plus récente : on garde ce que montre le classement
            }
            _playerMenu.SetCard(look, card.Level, card.Emote, card.Duels);
        }

        // Ma fiche publique : republiée quand mon Basile, mon emote, mon niveau ou mon pseudo a changé.
        string _publishedCard;
        string CardSignature => (MyAvatarCode ?? "") + "|" + MyEmote + "|" + Profile.level + "|" + Profile.pseudo + "|" + DuelRecord.Of(Profile).Code;
        int MyEmote => Profile.avatar != null ? Profile.avatar.emote : 0;

        System.Threading.Tasks.Task<string> PublishCard()
        {
            _publishedCard = CardSignature;
            return Leaderboard.Service.PublishFriendCodeAsync(Profile.pseudo, AvatarCatalog.LegacyHead(Profile), MyAvatarCode, Profile.level, MyEmote, DuelRecord.Of(Profile).Code);
        }

        /// <summary>J'annule une demande d'ami envoyée (pas encore acceptée).</summary>
        public void CancelFriendRequest(string playerId)
        {
            if (!FriendCode.CancelRequest(Profile, playerId)) return;
            SaveProfile();
            _ = Leaderboard.Service.PublishFriendLinksAsync(Profile.friends);
            Stats.Event("friend_request_cancel");
            SyncPush();
            _toast.Say(Loc.Get("freq_cancelled"), 2.5f);
            if (_leaderboard.Visible) _leaderboard.Refresh();
        }

        public void RemoveFriend(string playerId)
        {
            if (!FriendCode.Remove(Profile, playerId)) return;
            SaveProfile();
            _ = Leaderboard.Service.PublishFriendLinksAsync(Profile.friends);
            Stats.Event("friend_remove");
            SyncPush(); // il ne peut plus m'envoyer de notification de duel
            _toast.Say(Loc.Get("friend_removed"), 2.5f);
            if (_leaderboard.Visible) _leaderboard.Refresh();
        }

        public void BlockPlayer(string playerId)
        {
            Moderation.Block(Profile, playerId, Leaderboard.Service.PlayerId);
            SaveProfile();
            Stats.Event("player_block");
            SyncPush(); // il ne peut plus m'envoyer de notification de duel
            _toast.Say(Loc.Get("mod_blocked"), 3f);
            if (_leaderboard.Visible) _leaderboard.Refresh();
        }

        /// <summary>
        /// Signalement : un e-mail prérempli (pseudo + identifiants) part vers l'éditeur. Le joueur reste visible ;
        /// pour ne plus le voir, « Bloquer ». Pour supprimer le pseudo : tableau de bord Unity Cloud →
        /// Leaderboards → chercher l'identifiant du joueur.
        /// </summary>
        public void ReportPlayer(string playerId, string name)
        {
            // Signaler n'efface plus le joueur (1.2) : seul « Bloquer » le masque. L'e-mail part vers l'éditeur.
            Stats.Event("player_report");
            string subject = Uri.EscapeDataString(Loc.Get("mod_mail_subject"));
            string body = Uri.EscapeDataString(Loc.Format("mod_mail_body", name, playerId, Leaderboard.Service.PlayerId ?? ""));
            Application.OpenURL("mailto:" + ContactEmail + "?subject=" + subject + "&body=" + body);
            _toast.Say(Loc.Get("mod_reported"), 3.5f);
        }

        public void UnblockAll()
        {
            Moderation.UnblockAll(Profile);
            SaveProfile();
            _toast.Say(Loc.Get("mod_unblocked"));
            if (_settings.Visible) _settings.Refresh();
        }

        // ------------------------------------------------------------------ Amis

        public void ShareFriendCode()
        {
            string code = MyFriendCode;
            if (string.IsNullOrEmpty(code)) { _toast.Say(Loc.Get("friend_offline")); return; }
            Stats.Event("friend_share", ("short", string.IsNullOrEmpty(Profile.friendCode) ? 0 : 1));
            _share.ShareText(Loc.Format("friend_share_text", code));
        }

        public void AskFriendCode()
        {
            if (!Leaderboard.Service.IsOnline) { _toast.Say(Loc.Get("friend_offline")); return; }
            _prompt.Ask(Loc.Get("friend_prompt"), "", InputField.ContentType.Standard, async text =>
            {
                // Code court (« 4K7-Q2M ») : le serveur retrouve le joueur. Sinon, ancien code long collé tel quel.
                string id = null;
                var shortCode = FriendCode.ParseShort(text);
                if (shortCode != null) id = await Leaderboard.Service.FindPlayerByCodeAsync(shortCode);
                if (id == null) id = FriendCode.Parse(text);
                if (id == null) { _toast.Say(Loc.Get("friend_invalid")); return; }
                // Il m'avait déjà demandé : c'est une acceptation (amis confirmés tout de suite).
                if (PendingFriends.Contains(id)) { AcceptFriendRequest(id); return; }
                if (!FriendCode.Add(Profile, id, Leaderboard.Service.PlayerId)) { _toast.Say(Loc.Get("friend_already")); return; }
                SaveProfile();
                // Demande envoyée : il la verra dès qu'il ouvre le jeu ; il entre dans mes amis quand il accepte.
                _ = Leaderboard.Service.PublishFriendLinksAsync(Profile.friends);
                Stats.Event("friend_add", ("friends", Profile.friends.Count));
                _toast.Say(Loc.Get("friend_request_sent_code"), Icon.Check, Palette.Play);
                if (_leaderboard.Visible) _leaderboard.Refresh();
            }, 120);
        }

        /// <summary>Droit à l'effacement : supprime le compte en ligne (pseudo, scores, amis). La progression locale reste.</summary>
        public void AskDeleteOnlineData()
        {
            _confirm.Ask(Loc.Get("delete_title"), Loc.Get("delete_body"), Art.IconSprite(Icon.Close), Loc.Get("delete_ok"), async () =>
            {
                if (!Leaderboard.Service.IsOnline) { _toast.Say(Loc.Get("delete_offline")); return; }
                bool ok = await Leaderboard.Service.DeleteAccountAsync();
                if (!ok) { _toast.Say(Loc.Get("delete_offline")); return; }
                Profile.pseudo = "";
                Profile.friendCode = ""; // le code ami publié en ligne est effacé avec le compte
                Profile.friends.Clear();
                Profile.pendingScores.Clear();
                SaveProfile();
                Stats.Event("online_data_deleted");
                _toast.Say(Loc.Get("delete_done"));
            }, Loc.Get("cancel"), null);
            _confirm.MarkDanger();
        }

        public void OpenSupport() => Application.OpenURL(SupportUrl);

        int _displayHz = 60;

        /// <summary>
        /// 60 images/s par défaut, comme la plupart des jeux mobiles : à 120, le téléphone chauffe et finit par
        /// ralentir de lui-même (et la batterie fond). 120 en option, seulement si l'écran le permet.
        /// </summary>
        void ApplyFrameRate(bool high)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            Application.targetFrameRate = -1; // sur le web, le navigateur cadence l'affichage
#else
            Application.targetFrameRate = high ? _displayHz : 60;
#endif
        }

        public bool HighFrameRateAvailable => _displayHz > 60;

        /// <param name="rebuildUi">Vrai si la langue ou la taille du texte a changé (l'interface est reconstruite).</param>
        public void ApplySettings(bool rebuildUi)
        {
            var s = Profile.settings;
            _audio.Enabled = s.sound;
            UI.Juice.Calm = s.reducedMotion;
            _music.Enabled = s.music;
            _haptics.Enabled = s.vibration;
            ApplyFrameRate(s.highFrameRate);
            Loc.Language = Loc.Resolve(s.language, Application.systemLanguage.ToString());
            Tuning.plank.tiltDirection = s.tiltDirectionOverride != 0 ? s.tiltDirectionOverride : _tiltFromFile;
            Session.ApplyTuning(Tuning);
            Session.SetReducedMotion(s.reducedMotion);
            Session.SetHead(AvatarCatalog.MyHead(Profile));
            Session.SetPlank(PlankCatalog.Get(Profile.selectedPlank));
            SaveProfile();
            if (rebuildUi)
            {
                var wasSettings = _current == _settings;
                BuildCanvas();
                Show(wasSettings ? (UiScreen)_settings : _home);
            }
        }

        public void ReloadTuning()
        {
            Tuning = TuningLoader.Load();
            _tiltFromFile = Tuning.plank.tiltDirection;
            ApplySettings(false);
            _toast.Say(Loc.Get("reload_tuning") + " : OK");
        }

        public void BuyRemoveAds() => BuyProduct(Shop.RemoveAds);

        public void RestorePurchases()
        {
            if (!_purchases.IsAvailable) { _toast.Say(Loc.Get("store_unavailable")); return; }
            if (Profile.testPurchasesCleared) { Profile.testPurchasesCleared = false; SaveProfile(); }
            _purchases.Restore(ok =>
            {
                // Toujours une réponse visible : réussi, ou boutique injoignable.
                _toast.Say(Loc.Get(ok ? "restored" : "store_unavailable"));
                if (_settings.Visible) _settings.Refresh();
                if (_shop.Visible) _shop.Refresh();
            });
        }

        public void ShowStats()
        {
            var p = Profile;
            string body = string.Join("\n", new[]
            {
                Loc.Format("stat_games", Loc.FormatScore(p.gamesPlayed)),
                Loc.Format("stat_time", Loc.Duration(p.totalSeconds)),
                Loc.Format("stat_merges", Loc.FormatScore(p.totalMerges)),
                Loc.Format("stat_balloons", Loc.FormatScore(p.totalBalloons)),
                Loc.Format("stat_days", p.daysPlayed),
                Loc.Format("best", Loc.FormatScore(p.bestScore)),
            });
            _confirm.Ask(Loc.Get("stats"), body, Art.Portrait(AvatarCatalog.MyHead(p)), Loc.Get("pseudo_ok"), null, null, null);
        }

        public void OpenPrivacy() => Application.OpenURL(PrivacyUrl);

        // Outils de test (Réglages → Prototype, éditeur et versions de développement seulement).
        public void DebugAddCoins()
        {
            Wallet.Add(Profile, 1000);
            SaveProfile();
            _toast.Reward(Icon.Coin, Palette.Accent, "Test", null, 1000);
        }

        /// <summary>Fait comme si on était le lendemain : cadeau, missions et pubs du jour repartent.</summary>
        public void DebugNextDay()
        {
            string yesterday = DateTime.Now.AddDays(-1).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
            if (Profile.gift.lastDay == LocalDay) Profile.gift.lastDay = yesterday;
            Profile.missions.day = "";
            Profile.ads.day = "";
            NewDayCheck();
            SaveProfile();
            _toast.Say(Loc.Get("debug_newday") + " : OK");
        }

        /// <summary>iOS : fenêtre de note native d'Apple. Android : page du jeu sur Google Play.</summary>
        bool RatingDue()
        {
            if (Profile.gamesPlayed < 5) return false;
#if UNITY_IOS && !UNITY_EDITOR
            if (Profile.ratingAsks >= 3) return false;
            return string.IsNullOrEmpty(Profile.ratingLastDay) || Dates.DaysBetween(Profile.ratingLastDay, LocalDay) >= 4;
#else
            return !Profile.ratingAsked && Profile.daysPlayed >= 2;
#endif
        }

        void OpenStoreReview()
        {
            Stats.Event("rate_yes");
#if UNITY_IOS && !UNITY_EDITOR
            if (!UnityEngine.iOS.Device.RequestStoreReview()) OpenWriteReview();
#else
            OpenWriteReview();
#endif
        }

        /// <summary>
        /// Réglages → « Noter Bascule » : la page « Écrire un avis » de l'App Store (étoiles + avis), toujours disponible.
        /// La fenêtre d'Apple, elle, peut ne pas s'afficher (Apple la limite à 3 fois par an et le joueur peut la couper).
        /// </summary>
        public void RateFromSettings()
        {
            Stats.Event("rate_settings");
            Profile.ratingAsked = true;
            SaveProfile();
            OpenWriteReview();
        }

        void OpenWriteReview()
        {
#if UNITY_IOS
            Application.OpenURL("itms-apps://apps.apple.com/app/id" + AppStoreId + "?action=write-review");
#else
            Application.OpenURL("market://details?id=" + Application.identifier);
#endif
        }

        /// <summary>Identifiant numérique du jeu sur l'App Store (App Store Connect → Informations sur l'app → Apple ID).</summary>
        const string AppStoreId = "6831568074";

        /// <summary>
        /// Dernière version vue sur l'App Store et système qu'elle demande. Gardées dans la sauvegarde : au lancement
        /// suivant, l'écran de mise à jour s'affiche tout de suite, sans attendre la réponse du réseau.
        /// </summary>
        string _storeVersion = "", _storeMinOs = "";
        bool _storeChecking, _updateSkipped;
        DateTime _storeCheckedAt = DateTime.MinValue;
        float _updatePoll;

        [System.Serializable] class StoreLookup { public StoreResult[] results; }
        [System.Serializable] class StoreResult { public string version; public string minimumOsVersion; }

        /// <summary>
        /// Lit la version publiée sur l'App Store (recherche publique d'Apple, sans compte), dès le lancement puis à chaque
        /// retour dans l'appli. Deux adresses sont interrogées et la plus récente des deux réponses compte : juste après
        /// une sortie, les serveurs d'Apple ne répondent pas tous la même chose. Hors ligne ou en cas d'erreur : rien, le
        /// jeu continue normalement.
        /// </summary>
        System.Collections.IEnumerator CheckStoreVersion()
        {
#if UNITY_IOS && !UNITY_EDITOR
            if (_storeChecking) yield break;
            _storeChecking = true;
            yield return new WaitForSecondsRealtime(0.4f);
            if (Application.internetReachability != NetworkReachability.NotReachable)
            {
                string stamp = DateTime.UtcNow.Ticks.ToString();
                string found = "", minOs = "";
                var urls = new[]
                {
                    "https://itunes.apple.com/lookup?bundleId=" + Application.identifier + "&country=fr&t=" + stamp,
                    "https://itunes.apple.com/fr/lookup?id=" + AppStoreId + "&t=" + stamp,
                };
                foreach (var url in urls)
                {
                    using (var req = UnityEngine.Networking.UnityWebRequest.Get(url))
                    {
                        req.timeout = 10;
                        yield return req.SendWebRequest();
                        if (req.result != UnityEngine.Networking.UnityWebRequest.Result.Success) continue;
                        try
                        {
                            var r = JsonUtility.FromJson<StoreLookup>(req.downloadHandler.text);
                            if (r?.results == null || r.results.Length == 0) continue;
                            string v = r.results[0].version ?? "";
                            if (AppUpdate.Newest(found, v) != found) { found = AppUpdate.Newest(found, v); minOs = r.results[0].minimumOsVersion ?? ""; }
                        }
                        catch (Exception) { /* réponse illisible : on garde l'autre */ }
                    }
                }
                if (found.Length > 0) { _storeCheckedAt = DateTime.UtcNow; LearnStoreVersion(found, minOs); }
            }
            _storeChecking = false;
            ShowUpdateGate();
#else
            yield break;
#endif
        }

        /// <summary>Retient la version de l'App Store (la plus récente connue) et l'enregistre si elle a changé.</summary>
        void LearnStoreVersion(string version, string minOs)
        {
            string newest = AppUpdate.Newest(_storeVersion, version);
            if (newest == _storeVersion) return;
            _storeVersion = newest;
            _storeMinOs = minOs ?? "";
            _updateSkipped = false; // une version encore plus récente : l'écran revient
            if (Profile.updateKnownVersion != _storeVersion || Profile.updateKnownMinOs != _storeMinOs)
            {
                Profile.updateKnownVersion = _storeVersion;
                Profile.updateKnownMinOs = _storeMinOs;
                SaveProfile();
            }
        }

        /// <summary>Vrai si une version plus récente doit être installée (et que le joueur n'a pas été autorisé à continuer).</summary>
        bool UpdateRequired => !_updateSkipped
            && AppUpdate.MustUpdate(Application.version, _storeVersion, AppUpdate.OsVersion(SystemInfo.operatingSystem), _storeMinOs);

        /// <summary>
        /// Affiche l'écran de mise à jour s'il le faut. Jamais au milieu d'une partie, d'un duel ou d'une pub (il arrive
        /// juste après), ni hors ligne (le joueur ne pourrait pas mettre à jour). Vrai si l'écran est affiché.
        /// </summary>
        bool ShowUpdateGate()
        {
            if (_updateGate == null || !UpdateRequired) return false;
            if (_updateGate.Visible) return true;
            if (Session.IsRunning || Duel.InDuel || AdBusy) return false;
            if (Application.internetReachability == NetworkReachability.NotReachable) return false;
            Stats.Event("update_gate", ("from", Application.version), ("to", _storeVersion));
            _updateGate.Open(_storeVersion, AppUpdate.CanSkip(Profile, _storeVersion), UpdateNow, UpdateSkip);
            return true;
        }

        void UpdateNow()
        {
            AppUpdate.MarkStoreVisit(Profile, _storeVersion);
            SaveProfile();
            Stats.Event("update_go", ("to", _storeVersion), ("try", Profile.updateAsks));
            OpenStorePage();
        }

        /// <summary>« Continuer sans mettre à jour » (après deux essais ratés) : plus d'écran jusqu'au prochain lancement.</summary>
        void UpdateSkip()
        {
            _updateSkipped = true;
            Stats.Event("update_skip", ("to", _storeVersion));
            _updateGate.Hide();
            if (_current == _home) HomePopups();
        }

        /// <summary>
        /// Toutes les deux secondes : l'écran arrive dès que la partie, le duel ou la pub en cours est fini, reste devant
        /// toute fenêtre ouverte après lui, et montre « Continuer » quand le joueur revient de l'App Store sans mise à jour.
        /// </summary>
        void TickUpdateGate(float dt)
        {
            _updatePoll -= dt;
            if (_updatePoll > 0f) return;
            _updatePoll = 2f;
            if (_updateGate == null || !UpdateRequired) return;
            if (!_updateGate.Visible) { ShowUpdateGate(); return; }
            if (TopModal() != _updateGate) _updateGate.Root.SetAsLastSibling();
            _updateGate.SetSkip(AppUpdate.CanSkip(Profile, _storeVersion));
        }

        /// <summary>Version lue sur l'App Store (vide tant qu'elle n'est pas connue) : affichée dans les réglages.</summary>
        public string StoreVersion => _storeVersion;

        /// <summary>
        /// Aperçu de l'écran de mise à jour (essais TestFlight) : rien n'est enregistré, « Continuer » est proposé tout de
        /// suite, et le bouton ouvre la vraie page de l'App Store.
        /// </summary>
        void PreviewUpdateGate()
        {
            if (UpdateRequired) return; // le vrai écran est déjà là, ou va arriver
            string shown = _storeVersion.Length > 0 ? _storeVersion : Application.version;
            _updateGate.Open(shown, true, OpenStorePage, _updateGate.Hide);
        }

#if UNITY_EDITOR
        /// <summary>
        /// Pilote d'essais (« call DebugStoreVersion 2.1 ») : fait comme si l'App Store proposait cette version. Une version
        /// vide ou égale à celle du jeu enlève l'écran.
        /// </summary>
        public void DebugStoreVersion(string version)
        {
            _storeVersion = "";
            _updateSkipped = false;
            Profile.updateKnownVersion = "";
            if (!string.IsNullOrEmpty(version)) LearnStoreVersion(version, "");
            if (!ShowUpdateGate() && _updateGate.Visible) _updateGate.Hide();
        }
#endif

        /// <summary>Page du jeu sur l'App Store (bouton « Mettre à jour »).</summary>
        void OpenStorePage()
        {
#if UNITY_IOS && !UNITY_EDITOR
            Application.OpenURL("itms-apps://apps.apple.com/app/id" + AppStoreId);
#elif UNITY_ANDROID && !UNITY_EDITOR
            Application.OpenURL("market://details?id=" + Application.identifier);
#else
            Application.OpenURL("https://apps.apple.com/app/id" + AppStoreId);
#endif
        }

        public void Toast(string message, float seconds = 2.5f) => _toast.Say(message, seconds);
        public void Reward(Icon icon, Color color, string title, string detail, int coins) => _toast.Reward(icon, color, title, detail, coins);
        public void RewardAt(float y, Icon icon, Color color, string title, string detail, int coins) => _toast.RewardAt(y, icon, color, title, detail, coins);
        public bool CoinsDoubled => _gainDoubled;
        public bool GameOverVisible => _gameOver != null && _gameOver.Visible;
        public bool HudVisible => _hud != null && _hud.Visible;
        public bool HomeVisible => _home != null && _home.Visible;

        // ------------------------------------------------------------------ Sauvegarde, cycle de vie

        /// <summary>
        /// Écrit la sauvegarde. Sur l'écran de fin, tant que la partie n'est pas enregistrée (seconde chance possible),
        /// c'est la copie avec la partie comptée qui est écrite : 1.5, iOS « Custom » ne prévient plus toujours avant
        /// d'endormir le jeu, et une sauvegarde faite entre-temps (retour dans l'appli, ligue, nouveau jour) ne doit
        /// pas effacer la partie (record, pièces) écrite sur le disque.
        /// </summary>
        void SaveProfile()
        {
            if (!_pendingFinalized && _pendingResult != null) { SavePendingCopy(); return; }
            _save.SaveProfile(Profile);
        }

        void SaveRunSnapshot()
        {
            if (!Session.IsRunning || Session.Mode == GameMode.Duel) return; // un duel ne se reprend pas plus tard
            var s = Session.Capture();
            if (s != null) _save.SaveRun(s);
        }

        void Update()
        {
            var frameUtc = DateTime.UtcNow;
            if (_appAway && _lastFrameUtc != default) _awayFrozen = Math.Max(_awayFrozen, (frameUtc - _lastFrameUtc).TotalSeconds);
            _lastFrameUtc = frameUtc;
            float dt = Time.unscaledDeltaTime;
            if (_screenSize.x != Screen.width || _screenSize.y != Screen.height)
            {
                _screenSize = new Vector2Int(Screen.width, Screen.height);
                FitCanvas();
                Session.Layout();
            }

            Duel.Tick(Time.deltaTime);
            TickPendingLook();
            UpdateBanner();
            if (_hud.Visible) _hud.Tick(dt);
            if (_daily.Visible) _daily.Tick(dt);
            if (_duelHud.Visible) _duelHud.Tick(dt);
            if (_duelLobby.Visible) _duelLobby.Tick(dt);
            if (_league.Visible) _league.Tick(dt);
            if (_duelResult.Visible) _duelResult.Tick(dt);
            if (_home.Visible) _home.Tick(dt);
            if (_seasonIntro.Visible || _seasonIntro.Held) _seasonIntro.Tick(dt);
            // Hors partie : invitations au duel toutes les 4 s, amis réciproques toutes les 30 s.
            if (SocialScreen)
            {
                _inviteTimer -= dt;
                if (_inviteTimer <= 0f) { _inviteTimer = 4f; CheckInvites(); SyncPush(); }
                _socialTimer -= dt;
                if (_socialTimer <= 0f) { _socialTimer = 30f; SyncFriends(); }
            }
            // Le duel a commencé : l'invitation envoyée à l'ami n'a plus lieu d'être.
            if (_inviteSent && Duel.InMatch) ClearDuelInvite();
            if (_shop.Visible) _shop.Tick(dt);
            if (_wheelScreen.Visible) _wheelScreen.Tick(dt);
            if (_eventScreen.Visible) _eventScreen.Tick(dt);
            if (_missions.Visible) _missions.Tick(dt);
            if (_collection.Visible) _collection.Tick(dt);
            if (_avatar.Visible) _avatar.Tick(dt);
            if (_season.Visible) _season.Tick(dt);
            if (_loot.Visible) _loot.Tick(dt);
            if (_leaderboard.Visible) _leaderboard.Tick(dt);
            if (_playerMenu.Visible) _playerMenu.Tick(dt);
            if (_gameOver.Visible) _gameOver.Tick(dt);
            if (_chest.Visible) _chest.Tick(dt);
            if (_headReveal.Visible) _headReveal.Tick(dt);
            if (_surprise.Visible) _surprise.Tick(dt);
            UpdateMusic(dt);
            if (_toast.Visible) _toast.Tick(dt);

            if (Session.IsRunning && !Session.Paused)
            {
                _autosave -= dt;
                if (_autosave <= 0) { _autosave = AutosaveSeconds; SaveRunSnapshot(); }
            }

            // Gestes : glisser depuis le bord gauche pour revenir, balayer pour changer d'onglet.
            _swipe.Tick(this, Time.unscaledDeltaTime);
            TickUpdateGate(Time.unscaledDeltaTime);
            // Bouton « retour » Android.
            if (BackPressed()) BackOne();
        }

        /// <summary>Un pas en arrière : ferme la fenêtre du dessus, sinon quitte la page (bouton retour d'Android, geste de retour).</summary>
        internal void BackOne()
        {
            if (_updateGate.Visible) return; // mise à jour obligatoire : « retour » ne la ferme pas
            {
                if (_chest.Visible) _chest.Back();
                else if (_headReveal.Visible) _headReveal.Back();
                else if (_surprise.Visible) _surprise.Back();
                else if (_prompt.Visible) _prompt.Hide();
                else if (_playerMenu.Visible) _playerMenu.Hide();
                else if (_friendRequest.Visible) _friendRequest.Hide();
                else if (_duelQuit.Visible) _duelQuit.Hide(); // retour : on continue le duel
                else if (_leagueReward.Visible) _leagueReward.Hide();
                else if (_league.Visible) _league.Hide();
                else if (_confirm.Visible) _confirm.Hide();
                else if (_gift.Visible) _gift.Hide();
                else if (_welcome.Visible) { _welcome.Hide(); AfterWelcome(); }
                else if (_onboard.Visible) { /* questions du premier lancement : on y répond */ }
                else if (_duelInvite.Visible) _duelInvite.Hide();
                else if (_friendPicker.Visible) _friendPicker.Hide();
                else if (_wheelScreen.Visible) _wheelScreen.Back();
                else if (_questScreen.Visible) _questScreen.Hide();
                else if (_eventScreen.Visible) _eventScreen.Hide();
                else if (_daily.Visible) _daily.Hide();
                else if (_current == _hud && Session.Mode == GameMode.Duel && Duel.InMatch) DuelAskQuit();
                else if (_current == _duelLobby) DuelCancel();
                else if (_current == _duelResult) DuelHome();
                else if (_current == _hud && Session.IsRunning) { if (_pause.Visible) ResumeGame(); else PauseGame(); }
                else if (_current == _season) LeaveSeason();
                else if (_current == _avatar || _current == _collection || _current == _leaderboard || _current == _settings || _current == _missions || _current == _shop) GoHome();
            }
        }

        void UpdateMusic(float dt)
        {
            var s = Session;
            // Duel : musique compétitive, du compte à rebours jusqu'à l'écran de résultat.
            _music.SetDuel(Duel != null && (Duel.InMatch || Duel.Current == DuelController.Phase.Results));
            if (s.IsRunning && !s.Paused)
                _music.Set(Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.3f, 1f, s.Danger)), 1f);
            else if (s.Paused) _music.Set(0f, 0.25f);
            else if (s.HasRun) _music.Set(0f, 0.35f); // défaite, fin de partie
            else _music.Set(0f, 0.6f); // menus
            _music.Tick(dt);
        }

        static bool BackPressed()
        {
#if UNITY_EDITOR
            // Pilote d'essais : la touche retour demandée par un scénario.
            if (Autopilot.BackRequested) { Autopilot.BackRequested = false; return true; }
#endif
#if BASCULE_INPUTSYSTEM && ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            var kb = UnityEngine.InputSystem.Keyboard.current;
            return kb != null && kb.escapeKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.Escape);
#endif
        }

        /// <summary>
        /// Sorties et retours dans l'appli. 1.5 : sur iPhone, Unity ne met plus le jeu en pause quand le Centre de
        /// contrôle ou une notification passe devant (mode « Custom » de BasculeSetup, boucle gardée par IosBuildPost) :
        /// un duel continue pendant qu'on lance l'enregistrement de l'écran. OnApplicationPause n'arrive alors plus sur
        /// iPhone, OnApplicationFocus si : les deux mènent à AppAway / AppBack, une seule fois chacun.
        /// </summary>
        void OnApplicationPause(bool paused) { if (paused) AppAway(); else AppBack(); }

        void OnApplicationFocus(bool focus)
        {
            // Dans l'éditeur, cliquer hors de la vue du jeu enlève le focus : ce n'est pas une sortie.
            if (Application.isEditor) return;
            if (focus) AppBack(); else AppAway();
        }

        bool _appAway;
        /// <summary>
        /// Heure (horloge murale) de la dernière image, et plus long trou entre deux images depuis la sortie : le temps
        /// où le jeu a vraiment été figé. L'horloge murale, parce que le temps de Unity peut s'arrêter téléphone
        /// verrouillé ; le plus long trou, parce que des images peuvent tourner (appli « inactive » au retour) avant
        /// que le retour soit annoncé.
        /// </summary>
        DateTime _lastFrameUtc;
        double _awayFrozen;

        void AppBack()
        {
            if (!_appAway) return;
            _appAway = false;
            AudioListener.volume = 1f; // le son revient d'abord : rien de ce qui suit ne peut le laisser coupé
            // Réseau revenu, ou lundi passé pendant que l'appli dormait : connexion et récompense de la ligue.
            if (!Leaderboard.Service.IsOnline) InitLeaderboard(); else CheckLeagueReward();
            // Une mise à jour est peut-être sortie pendant que l'appli dormait (ou le joueur revient de l'App Store).
            if ((DateTime.UtcNow - _storeCheckedAt).TotalMinutes > 10) StartCoroutine(CheckStoreVersion());
            _updatePoll = 0f;
            // Duel : seul le temps où le jeu était vraiment figé compte (iOS endort l'appli en arrière-plan, Snap,
            // Messages) ; Centre de contrôle ou notification : le jeu a continué, 0 s, rien à refaire.
            double sinceFrame = _lastFrameUtc == default ? 0 : (DateTime.UtcNow - _lastFrameUtc).TotalSeconds;
            float frozen = (float)Math.Max(_awayFrozen, sinceFrame);
            _awayFrozen = 0;
            Duel.OnAppResumed(frozen < 0.5f ? 0f : frozen);
            if (_backgroundSince != DateTime.MinValue && (DateTime.UtcNow - _backgroundSince).TotalMinutes > 30) { _gamesThisSession = 0; _runsStartedThisSession = 0; }
            // Statistiques : un retour après plus de 30 s compte comme une nouvelle session (pas le Centre de contrôle).
            if (_backgroundSince != DateTime.MinValue && (DateTime.UtcNow - _backgroundSince).TotalSeconds > 30) PlayStats.OnSession(Profile, DateTime.Now, false);
            _backgroundSince = DateTime.MinValue;
            _music?.OnResume();
            // Retour dans l'appli : peut-être un nouveau jour (cadeau, missions).
            NewDayCheck();
            _notifications.CancelAll();
            // Notifications peut-être coupées (ou rallumées) dans les Réglages de l'iPhone pendant ce temps.
            RefreshPushToken();
            if (_home.Visible) { _home.Refresh(); HomePopups(); }
        }

        /// <summary>Le joueur quitte l'application : on sauvegarde la partie pour la reprendre au même endroit.</summary>
        void AppAway()
        {
            if (_appAway) return;
            _appAway = true;
            _awayFrozen = 0;
            _backgroundSince = DateTime.UtcNow;
            // 1.5 (iOS « Custom ») : Unity ne coupe plus le son tout seul quand on quitte l'appli ; sans ça, la musique
            // continuait quelques secondes sur l'écran d'accueil du téléphone. Volume à zéro plutôt que pause : un duel
            // continue derrière le Centre de contrôle, et des sons mis en pause seraient tous partis d'un coup au
            // retour. Rétabli dans AppBack.
            if (!Application.isEditor) AudioListener.volume = 0f;
            if (Duel.InDuel) Duel.OnAppPaused();
            if (Duel.InMatch) { }
            else if (Session.IsRunning)
            {
                SaveRunSnapshot();
                if (!Session.Paused) PauseGame();
            }
            // Écran de fin : la partie reste « en attente » en mémoire (seconde chance encore possible, et une pub
            // en plein écran met aussi le jeu en pause), mais elle est déjà comptée dans la sauvegarde sur le disque.
            SaveProfileWithPendingRun();
            ScheduleNotifications();
            SyncPush(); // dernier changement d'amis envoyé avant que le jeu s'endorme
            Stats.Event("app_pause", ("games", Profile.gamesPlayed));
            SendStats();
            SaveService.Flush();
        }

        void OnApplicationQuit()
        {
            Art?.DropBackground(); // les dessins en attente ne doivent pas retenir la fermeture
            SaveRunSnapshot();
            FinalizeRun();
            SaveProfile();
            ScheduleNotifications();
            SaveService.Flush();
        }
    }
}
