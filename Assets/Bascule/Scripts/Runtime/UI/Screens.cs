using System;
using System.Collections.Generic;
using Bascule.Core;
using Bascule.Services;
using UnityEngine;
using UnityEngine.UI;

namespace Bascule.UI
{
    /// <summary>Base d'un écran : racine plein écran, voile optionnel, contenu dans la zone sûre.</summary>
    public abstract class UiScreen
    {
        protected GameApp App;
        protected ArtCache Art => App.Art;
        public RectTransform Root { get; private set; }
        protected RectTransform Safe;
        public bool Visible => Root != null && Root.gameObject.activeSelf && (_intro == null || !_intro.Leaving);
        ScreenIntro _intro;

        public void Create(GameApp app, Transform canvas, Color? background)
        {
            App = app;
            Root = Ui.Stretch(Ui.Rect(GetType().Name, canvas));
            if (background.HasValue)
            {
                var bg = Root.gameObject.AddComponent<Image>();
                bg.color = background.Value;
                bg.raycastTarget = true; // bloque les touchers vers le jeu
            }
            Safe = Ui.Stretch(Ui.Rect("Zone", Root));
            Safe.gameObject.AddComponent<SafeArea>();
            // Les menus (avec un fond) s'ouvrent en fondu ; l'accueil, la partie et les messages apparaissent tout de suite.
            if (background.HasValue) { _intro = Root.gameObject.AddComponent<ScreenIntro>(); _intro.Content = Safe; }
            Build();
            Root.gameObject.SetActive(false);
        }

        /// <summary>Menu ou fenêtre (avec un fond) : il prend les touchers, on le ferme avec « retour ».</summary>
        public bool Modal => _intro != null;

        /// <summary>Vrai pour un écran à onglets qu'on change en balayant de côté.</summary>
        public virtual bool SwipeTabs => false;

        /// <summary>Balayage de côté (+1 : onglet suivant, -1 : précédent). Vrai si l'onglet a changé.</summary>
        public virtual bool Swipe(int dir) => false;

        /// <summary>Le contenu suit le doigt pendant le geste de retour (<see cref="SwipeNav"/>) ; 0 le remet en place.</summary>
        public void SlideContent(float x) { if (Safe != null) Safe.anchoredPosition = new Vector2(x, 0f); }
        public float ContentSlide => Safe != null ? Safe.anchoredPosition.x : 0f;

        protected abstract void Build();
        public virtual void Show()
        {
            SlideContent(0f);
            // Un menu qui s'ouvre s'entend (pas un simple rafraîchissement d'un écran déjà ouvert).
            if (_intro != null && !Visible) Ui.Sound?.Invoke(Sfx.Open);
            if (_intro != null && _intro.Leaving) _intro.Enter(); // rouvert pendant son fondu de sortie
            Root.gameObject.SetActive(true);
            Root.SetAsLastSibling();
            Opening = true;
            try { Refresh(); } finally { Opening = false; }
        }

        /// <summary>Vrai pendant le <see cref="Refresh"/> qui suit l'ouverture de l'écran : c'est le moment de faire arriver les listes en cascade.</summary>
        protected bool Opening { get; private set; }

        /// <summary>Poussières de lumière dans le fond de l'écran, derrière le contenu.</summary>
        protected void Ambient(Color? color = null, int count = 16) => Juice.Ambient(Root, Safe, color ?? new Color(0.78f, 0.84f, 1f, 0.5f), count);
        /// <summary>Ferme l'écran. Les menus (avec un fond) s'effacent en fondu au lieu de disparaître d'un coup.</summary>
        public virtual void Hide()
        {
            if (Root == null || !Root.gameObject.activeSelf) return;
            if (_intro != null) _intro.Leave(); else Root.gameObject.SetActive(false);
        }
        public virtual void Refresh() { }
        public virtual void Tick(float dt) { }

        protected Button BackButton(Action onBack)
        {
            var b = Ui.IconButton(Safe, Icon.Back, Palette.Dark, () => { Ui.Sound?.Invoke(Sfx.Back); onBack(); }, "Retour");
            Ui.Place((RectTransform)b.transform, 0, 1, 36, -36, 150, 156, 0, 1);
            return b;
        }

        protected Text Header(string text)
        {
            var t = Ui.Title(Safe, text, 84);
            Ui.Place(t.rectTransform, 0.5f, 1, 70, -112, 700, 130);
            return t;
        }

        /// <summary>Petite étiquette sombre translucide avec icône et texte.</summary>
        protected Text Tag(Transform parent, Icon? icon, string text, float w, float h, out RectTransform rt, int size = 44)
        {
            var pill = Ui.Glass(parent, "Etiquette");
            rt = pill.rectTransform;
            rt.sizeDelta = new Vector2(w, h);
            var row = pill.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.childAlignment = TextAnchor.MiddleCenter; row.spacing = 12; row.padding = new RectOffset(24, 24, 4, 4);
            row.childControlWidth = row.childControlHeight = true; row.childForceExpandWidth = row.childForceExpandHeight = false;
            if (icon.HasValue)
            {
                var ic = Ui.Icon(pill.transform, Art.IconSprite(icon.Value));
                Ui.Size(ic, h * 0.72f, h * 0.72f);
            }
            var t = Ui.Title(pill.transform, text, size);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            return t;
        }
    }

    // ===================================================================== Accueil

    public sealed class HomeScreen : UiScreen
    {
        // Accueil, direction premium (docs/DIRECTION_GRAPHIQUE.md, maquette docs/maquettes/da/1_accueil.jpg) :
        // en haut le profil et les pièces, le logo, quatre tuiles sur les côtés, puis en bas, sous Basile, la barre de
        // niveau, le gros bouton JOUER et la barre de navigation (l'onglet Accueil ouvert au milieu).
        Text _best, _coins, _special, _name, _levelNum, _levelText, _xpText;
        Text _missionBadge, _shopBadge, _headBadge;
        GameObject _missionBadgeGo, _shopBadgeGo, _headBadgeGo, _wheelBadge, _eventBadge, _dailyBadge, _questBadge;
        GameObject _specialGo, _bestIcon, _questTile;
        RectTransform _eventTile;
        Image _portrait, _navHead;
        Button _resume;
        RectTransform _xpFill;
        float _widgetClock;
        int _shownCoins = -1;
        string _shownHead;
        GameObject _seasonBadge;
        // Haut de la pile du bas (barre de niveau, ou « Reprendre » quand il est là) : Basile se tient juste au-dessus.
        RectTransform _dock, _levelBar;
        readonly Vector3[] _corners = new Vector3[4];

        /// <summary>Barre de navigation du bas (hauteur dans la zone sûre), puis la pile au-dessus.</summary>
        const float NavHeight = 196f, PlayY = 228f, PlayH = 186f, BarY = 440f, BarH = 104f, ResumeY = 562f;
        /// <summary>
        /// Tuiles des côtés : taille, marge, rangées (0 = en bas). Elles se posent juste au-dessus de la pile du bas, de
        /// part et d'autre du corps de Basile, sous sa planche : rien ne le recouvre.
        /// </summary>
        const float TileSize = 156f, TileEdge = 34f, TileRow1 = 1f, TileRow2 = 0f, TilePitch = 236f;
        readonly List<(RectTransform rt, float row)> _tiles = new List<(RectTransform, float)>();

        static readonly Color[] LogoColors = { Palette.Primary, Palette.Accent, Palette.Play, Palette.Secondary, Palette.Purple, Palette.Primary, Palette.Accent };
        static readonly Color TileBlue = ArtCache.Hex("#4F5FE0");

        protected override void Build()
        {
            BuildTop();
            BuildLogo();
            BuildTiles();
            BuildBottom();
            BuildNav();
        }

        // ------------------------------------------------------------------ Haut : profil et pièces
        void BuildTop()
        {
            // Profil : portrait cerclé d'or, pastille de niveau, pseudo et niveau. Touche = réglages (profil, compte).
            var chip = Ui.Image(Safe, Art.Chip ?? Art.Pill, Color.white, "Profil", true);
            Ui.Place(chip.rectTransform, 0, 1, 92, -44, 420, 100, 0, 1);
            chip.raycastTarget = true;
            var pb = chip.gameObject.AddComponent<Button>();
            pb.transition = Selectable.Transition.None;
            pb.onClick.AddListener(() => { Ui.Click?.Invoke(); App.ShowSettings(); });
            chip.gameObject.AddComponent<PressScale>();
            _name = Ui.Title(chip.transform, "", 46, Color.white, "Pseudo");
            Ui.Place(_name.rectTransform, 0, 1, 112, -6, 290, 52, 0, 1);
            _name.alignment = TextAnchor.MiddleLeft;
            _levelText = Ui.Plain(Ui.Label(chip.transform, "", 34, Palette.Soft, TextAnchor.MiddleLeft, "Niveau"));
            Ui.Place(_levelText.rectTransform, 0, 0, 112, 6, 290, 42, 0, 0);

            var ring = Ui.Image(Safe, Art.Circle, Palette.Accent, "Cadre");
            Ui.Place(ring.rectTransform, 0, 1, 24, -28, 132, 132, 0, 1);
            Ui.Ring(ring, Palette.Outline, 4f);
            var inner = Ui.Image(ring.transform, Art.Circle, ArtCache.Hex("#2C3098"), "Fond");
            Ui.Place(inner.rectTransform, 0.5f, 0.5f, 0, 0, 112, 112);
            _portrait = Ui.Icon(inner.transform, null, "Portrait");
            Ui.Place(_portrait.rectTransform, 0.5f, 0.5f, 0, -4, 112, 112);
            var lv = Ui.Image(ring.transform, Art.Orb ?? Art.Circle, Palette.Secondary, "PastilleNiveau");
            Ui.Place(lv.rectTransform, 1, 0, 6, -4, 64, 64, 1, 0);
            _levelNum = Ui.Title(lv.transform, "1", 38);
            Ui.Stretch(_levelNum.rectTransform, 0, 0, 0, 3);
            _levelNum.horizontalOverflow = HorizontalWrapMode.Overflow;

            _coins = MetaUi.CoinPill(Safe, Art, out var coinsRt, 50, () => App.ShowShop("accueil"));
            Ui.Place(coinsRt, 1, 1, -28, -40, 340, 104, 1, 1);
            // Pas d'engrenage : toucher le profil (portrait, pseudo, niveau) ouvre les réglages.
        }

        // ------------------------------------------------------------------ Logo (inchangé : les lettres se balancent)
        void BuildLogo()
        {
            var logo = Ui.Rect("Logo", Safe);
            Ui.Place(logo, 0.5f, 1, 0, -282, 980, 200);
            var rock = logo.gameObject.AddComponent<Rock>();
            rock.Angle = 3.5f; rock.Speed = 1.2f;
            string word = Loc.Get("title");
            float step = 118f, x0 = -(word.Length - 1) * step * 0.5f;
            var letters = Ui.Wordmark(logo, word, 156, LogoColors);
            for (int i = 0; i < word.Length; i++)
                foreach (var letter in new[] { letters[i].back, letters[i].face })
                {
                    Ui.Place(letter.rectTransform, 0.5f, 0.5f, x0 + i * step, 0, 150, 200);
                    var r = letter.gameObject.AddComponent<Rock>();
                    r.Angle = 5f; r.Speed = 2.2f; r.Phase = i * 0.6f; r.Bob = 10f;
                }
            // Record, sous le logo.
            _best = Tag(Safe, Icon.Trophy, "", 520, 74, out var bestRt, 42);
            Ui.Place(bestRt, 0.5f, 1, 0, -440, 560, 76);
            var fit = bestRt.gameObject.AddComponent<ContentSizeFitter>();
            fit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            _bestIcon = bestRt.GetChild(0).gameObject;
        }

        // ------------------------------------------------------------------ Tuiles des côtés
        /// <summary>Tuile carrée bleue en relief, dessin au centre, nom dessous, pastille sur le coin.</summary>
        RectTransform Tile(string name, Sprite picture, Action onTap, float side, float y, out GameObject badge, out Text badgeText, out Image pic)
        {
            var root = Ui.Rect(name, Safe);
            Ui.Place(root, side < 0 ? 0 : 1, 0, side < 0 ? TileEdge : -TileEdge, 0, TileSize + 20, TileSize + 64, side < 0 ? 0 : 1, 0);
            _tiles.Add((root, y));
            var b = Ui.IconButton(root, Icon.Star, TileBlue, onTap, "Tuile");
            Ui.Place((RectTransform)b.transform, 0.5f, 1, 0, 0, TileSize, TileSize + 8, 0.5f, 1);
            pic = b.transform.Find("Contenu/Icone").GetComponent<Image>();
            pic.sprite = picture;
            pic.color = Color.white;
            var layout = b.GetComponentInChildren<ButtonLayout>();
            if (layout != null) layout.IconSize = TileSize - 44;
            var label = Ui.Title(root, Loc.Get(name), 38, Color.white, "Nom");
            Ui.Place(label.rectTransform, 0.5f, 0, 0, 0, TileSize + 60, 54, 0.5f, 0);
            badgeText = MetaUi.Badge(b.transform, Art, out badge);
            Ui.Place((RectTransform)badge.transform, 1, 1, 18, 18, 58, 58, 1, 1);
            var disc = badge.GetComponent<Image>();
            disc.sprite = Art.Circle; disc.type = Image.Type.Simple;
            Ui.Ring(disc, Color.white, 4f);
            badgeText.text = "!";
            Ui.Stretch(badgeText.rectTransform, -4, -2, -4, 3);
            Ui.Isolate(root.gameObject);
            // Le carré ne bouge pas (quatre tuiles qui flottent donnaient le tournis) : seul son dessin s'anime.
            return root;
        }

        void BuildTiles()
        {
            // Gauche : défi du jour, missions (la quête du débutant passe devant tant qu'elle dure).
            Tile("tile_daily", Art.IconSprite(Icon.Calendar), App.ShowDailyIntro, -1, TileRow1, out _dailyBadge, out _, out var dailyPic);
            Tile("missions", Art.IconSprite(Icon.Target), App.ShowMissions, -1, TileRow2, out _missionBadgeGo, out _missionBadge, out var missionPic);
            var wd = dailyPic.gameObject.AddComponent<Wiggle>(); wd.Period = 4.4f; wd.Delay = 1.2f;
            var wm = missionPic.gameObject.AddComponent<Wiggle>(); wm.Period = 4.4f; wm.Delay = 2.3f;
            _questTile = Tile("tile_quest", Art.QuestBadge, App.ShowQuest, -1, 2f, out _questBadge, out _, out var questPic).gameObject;
            var wq = questPic.gameObject.AddComponent<Wiggle>(); wq.Period = 4.4f; wq.Delay = 0.4f;
            // Droite : roue (elle tourne doucement), événement de la semaine.
            Tile("wheel_short", Art.WheelSmall, App.ShowWheel, 1, TileRow1, out _wheelBadge, out _, out var wheelPic);
            wheelPic.gameObject.AddComponent<Spin>().Speed = -18f;
            _eventTile = Tile("event_short", Art.WeekBadge, App.ShowEvent, 1, TileRow2, out _eventBadge, out _, out var eventPic);
            // Le dessin de chaque tuile sursaute à son tour : l'accueil n'est jamais figé.
            var w = eventPic.gameObject.AddComponent<Wiggle>(); w.Period = 4.4f; w.Delay = 3.4f;
        }

        // ------------------------------------------------------------------ Bas : niveau, JOUER, reprendre
        void BuildBottom()
        {
            // Barre de niveau : écusson à gauche, rail sombre, remplissage doré, « Niv. 7 » et « 340 / 500 ».
            var bar = Ui.Rect("BarreNiveau", Safe);
            _levelBar = bar;
            Ui.Place(bar, 0.5f, 0, 20, BarY, 800, BarH, 0.5f, 0);
            var track = Ui.Image(bar, Art.Chip ?? Art.Pill, Color.white, "Rail", true);
            Ui.Place(track.rectTransform, 0, 0.5f, 60, 0, 740, 80, 0, 0.5f);
            _xpFill = MetaUi.Bar(track.transform, Art, Palette.Accent, "XP");
            var xpTrack = (RectTransform)_xpFill.parent;
            Ui.Stretch(xpTrack, 8, 8, 8, 8);
            xpTrack.GetComponent<Image>().color = new Color(0, 0, 0, 0);
            var lvl = Ui.Title(track.transform, "", 44, Color.white, "Niveau");
            Ui.Place(lvl.rectTransform, 0, 0.5f, 92, 0, 360, 64, 0, 0.5f);
            lvl.alignment = TextAnchor.MiddleLeft;
            lvl.horizontalOverflow = HorizontalWrapMode.Overflow;
            _levelBarText = lvl;
            _xpText = Ui.Title(track.transform, "", 40, Color.white, "XP");
            Ui.Place(_xpText.rectTransform, 1, 0.5f, -28, 0, 280, 64, 1, 0.5f);
            _xpText.alignment = TextAnchor.MiddleRight;
            _xpText.horizontalOverflow = HorizontalWrapMode.Overflow;
            var crest = Ui.Image(bar, Art.LeagueCrest(1), Color.white, "Ecusson");
            Ui.Place(crest.rectTransform, 0, 0.5f, 0, 2, 132, 132, 0, 0.5f);
            crest.preserveAspect = true;
            // L'écusson se balance et un reflet court sur la barre dorée.
            var cr = crest.gameObject.AddComponent<Rock>(); cr.Angle = 2.5f; cr.Speed = 1.2f; cr.Bob = 1.5f; // discret : à 7 degrés il attirait trop le regard
            var xpImg = _xpFill.GetComponent<Image>();
            if (xpImg != null) MetaUi.Shine(xpImg);
            // Saison : la barre ouvre le parcours ; pastille quand un palier attend d'être récupéré.
            var barHit = Ui.Image(bar, Art.Pixel, new Color(0, 0, 0, 0), "OuvrirSaison");
            Ui.Stretch(barHit.rectTransform);
            barHit.raycastTarget = true;
            barHit.gameObject.AddComponent<Button>().onClick.AddListener(() => { Ui.Click?.Invoke(); App.ShowSeason(); });
            var sb = MetaUi.Badge(crest.transform, Art, out _seasonBadge);
            Ui.Place((RectTransform)_seasonBadge.transform, 1, 1, 6, 6, 50, 50, 1, 1);
            sb.text = "!";
            _seasonBadge.SetActive(false);

            var play = Ui.Button(Safe, Loc.Get("play"), Palette.Play, () => App.Play(GameMode.Infinite), Icon.Play, 100, "Jouer");
            Ui.Place((RectTransform)play.transform, 0.5f, 0, 0, PlayY, 720, PlayH, 0.5f, 0);
            var pulse = play.gameObject.AddComponent<Pulse>();
            pulse.Amount = 0.045f; pulse.Speed = 3.2f;
            UnityEngine.Object.Destroy(play.GetComponent<PressScale>());
            Juice.Sheen(play, 2.4f, 0.8f);
            // Ruban « partie spéciale » sur le bouton Jouer, quand la prochaine partie en est une.
            var ribbon = Ui.Image(play.transform, Art.Pill, Palette.Purple, "Speciale", true);
            _specialGo = ribbon.gameObject;
            Ui.Place(ribbon.rectTransform, 1, 1, 40, -4, 340, 84, 1, 1);
            ribbon.rectTransform.localRotation = Quaternion.Euler(0, 0, -6f);
            ribbon.raycastTarget = false;
            _special = Ui.Title(ribbon.transform, "...", 44);
            Ui.Stretch(_special.rectTransform, 16, 4, 16, 4);
            _special.resizeTextForBestFit = true; _special.resizeTextMinSize = 32; _special.resizeTextMaxSize = 44;
            _special.raycastTarget = false;

            _resume = Ui.Button(Safe, Loc.Get("resume"), Palette.Success, App.ResumeSavedRun, Icon.Replay, 48, "Reprendre");
            Ui.Place((RectTransform)_resume.transform, 0.5f, 0, 0, ResumeY, 560, 104, 0.5f, 0);
            Juice.Sheen(_resume, 4.2f, 2.6f);
        }

        Text _levelBarText;
        RectTransform _navContent;

        /// <summary>
        /// Descend le contenu de la barre de navigation de près de la moitié de la marge du bas de l'écran (barre d'accueil
        /// de l'iPhone), sans jamais aller jusqu'à elle : icônes et légendes sont alors centrées dans la barre visible.
        /// </summary>
        void NavShift()
        {
            if (_navContent == null) return;
            float inset = Safe.anchorMin.y * ((RectTransform)Safe.parent).rect.height;
            float down = Mathf.Min(46f, Mathf.Max(0f, inset) * 0.45f);
            _navContent.offsetMin = new Vector2(0, -down);
            _navContent.offsetMax = new Vector2(0, -down);
        }

        // ------------------------------------------------------------------ Barre de navigation
        void BuildNav()
        {
            // Fond : de la barre jusqu'au bas de l'écran (sous l'indicateur d'accueil de l'iPhone).
            var bg = Ui.Image(Safe, Art.NavBar ?? Art.Pixel, Art.NavBar != null ? Color.white : ArtCache.Hex("#262A8E"), "Navigation", true);
            var bgRt = bg.rectTransform;
            bgRt.anchorMin = new Vector2(0, 0); bgRt.anchorMax = new Vector2(1, 0); bgRt.pivot = new Vector2(0.5f, 0);
            bgRt.offsetMin = new Vector2(-40, -180); bgRt.offsetMax = new Vector2(40, NavHeight);
            bg.type = Image.Type.Simple;
            bg.raycastTarget = true;
            // Icônes et légendes dans un conteneur : sur un téléphone à barre d'accueil (iPhone), le fond descend jusqu'au
            // bas de l'écran ; on descend alors un peu le contenu pour qu'il soit centré dans la barre (NavShift).
            _navContent = Ui.Stretch(Ui.Rect("NavContenu", Safe));

            var items = new List<(string key, Icon icon, Sprite pic, Action action)>
            {
                ("shop", Icon.Bag, null, () => App.ShowShop("accueil")),
                (App.Profile.avatarSeason >= 1 ? "av_nav" : "heads", Icon.Heads, null, App.ShowAvatar),
                ("home", Icon.Home, null, null),
            };
            if (App.DuelAvailable) items.Add(("duel", Icon.Swords, null, App.OpenDuel));
            items.Add(("leaderboard", Icon.Trophy, Art.Trophy, App.ShowLeaderboard));
            // L'onglet Accueil reste au milieu : avec quatre onglets seulement (pas de duel), il est le troisième de quatre.
            float slot = 1080f / items.Count;
            for (int i = 0; i < items.Count; i++)
            {
                var it = items[i];
                float x = (i - (items.Count - 1) * 0.5f) * slot;
                if (it.key == "home")
                {
                    var tab = Ui.Image(_navContent, Art.NavTab ?? Art.Pill, Color.white, "OngletAccueil", true);
                    Ui.Place(tab.rectTransform, 0.5f, 0, x, -180, slot, NavHeight + 230, 0.5f, 0);
                    var home = Ui.IconButton(tab.transform, Icon.Home, Palette.Play, null, "Accueil");
                    Ui.Place((RectTransform)home.transform, 0.5f, 1, 0, -18, 132, 138, 0.5f, 1);
                    home.gameObject.AddComponent<Pulse>().Amount = 0.04f;
                    var hl = Ui.Title(tab.transform, Loc.Get("home"), 40, Color.white, "Legende");
                    Ui.Place(hl.rectTransform, 0.5f, 0, 0, 180 + 10, slot - 8, 50, 0.5f, 0);
                    continue;
                }
                var cell = Ui.Image(_navContent, Art.Pixel, new Color(0, 0, 0, 0), "Onglet_" + it.key);
                Ui.Place(cell.rectTransform, 0.5f, 0, x, 0, slot, NavHeight, 0.5f, 0);
                cell.raycastTarget = true;
                var btn = cell.gameObject.AddComponent<Button>();
                btn.transition = Selectable.Transition.None;
                var act = it.action;
                btn.onClick.AddListener(() => { Ui.Click?.Invoke(); act?.Invoke(); });
                cell.gameObject.AddComponent<PressScale>();
                var ic = Ui.Icon(cell.transform, it.pic ?? Art.IconSprite(it.icon), "Icone");
                ic.preserveAspect = true;
                Ui.Place(ic.rectTransform, 0.5f, 1, 0, -14, 104, 104, 0.5f, 1);
                // Les icônes de la barre sursautent chacune à leur tour.
                Ui.Isolate(cell.gameObject);
                var nw = ic.gameObject.AddComponent<Wiggle>(); nw.Angle = 11f; nw.Period = 6.4f; nw.Delay = 0.9f + i * 1.5f;
                if (it.pic == null && it.key != "heads" && it.key != "av_nav") ic.color = it.key == "shop" ? Palette.Accent : it.key == "duel" ? ArtCache.Hex("#8FB4FF") : Color.white;
                if (it.key == "heads" || it.key == "av_nav") _navHead = ic;
                var lbl = Ui.Title(cell.transform, Loc.Get(it.key), 34, Palette.Soft, "Legende");
                Ui.Place(lbl.rectTransform, 0.5f, 0, 0, 14, slot - 12, 46, 0.5f, 0);
                lbl.resizeTextForBestFit = true; lbl.resizeTextMinSize = 26; lbl.resizeTextMaxSize = lbl.fontSize;
                if (it.key == "shop" || it.key == "heads" || it.key == "av_nav")
                {
                    var t = MetaUi.Badge(ic.transform, Art, out var go);
                    Ui.Place((RectTransform)go.transform, 1, 1, 22, 18, 52, 52, 1, 1);
                    var disc = go.GetComponent<Image>();
                    disc.sprite = Art.Circle; disc.type = Image.Type.Simple;
                    Ui.Ring(disc, Color.white, 3.5f);
                    t.fontSize = Mathf.RoundToInt(32 * Ui.TextScale);
                    Ui.Stretch(t.rectTransform, -4, -2, -4, 3);
                    if (it.key == "shop") { _shopBadge = t; _shopBadgeGo = go; } else { _headBadge = t; _headBadgeGo = go; }
                }
            }
        }

        public override void Refresh()
        {
            var p = App.Profile;
            NavShift();
            _best.text = p.bestScore > 0 ? Loc.Format("best", Loc.FormatScore(p.bestScore)) : Loc.Get("hint_short");
            _bestIcon.SetActive(p.bestScore > 0);
            bool resume = App.HasSavedRun;
            _resume.gameObject.SetActive(resume);
            _dock = resume ? (RectTransform)_resume.transform : _levelBar;
            float dockTop = resume ? ResumeY + 104f : BarY + BarH;
            foreach (var (rt, row) in _tiles)
                rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, dockTop + 26f + row * TilePitch);

            _name.text = string.IsNullOrEmpty(p.pseudo) ? Loc.Get("home_player") : p.pseudo;
            _levelText.text = Loc.Format("level", p.level);
            _levelNum.text = p.level.ToString();
            _levelBarText.text = Loc.Format("level", p.level);
            int need = Levels.XpToNext(App.Tuning.economy, p.level);
            _xpText.text = Loc.Format("xp_of", Loc.FormatScore(Math.Min(p.xp, need)), Loc.FormatScore(need));
            MetaUi.FillTo(_xpFill, Levels.Fraction(App.Tuning.economy, p));
            var head = AvatarCatalog.MyHead(p);
            string headKey = head.AvatarCode ?? head.Id.ToString();
            // Portrait pas encore dessiné (tenue qui vient de changer) : il sera mis à jour quand il sera prêt.
            if (_shownHead != headKey && (Art.PortraitReady(head, false) || _shownHead == null))
            {
                _shownHead = headKey;
                _portrait.sprite = Art.Portrait(head);
                if (_navHead != null) _navHead.sprite = _portrait.sprite;
            }

            Missions.Refresh(p, App.LocalDay);
            int left = p.missions.list.FindAll(m => !m.done).Count;
            _missionBadgeGo.SetActive(left > 0);
            _missionBadge.text = left.ToString();
            int fresh = p.avatarSeason >= 1 ? AvatarScreen.NewCount(p) : HeadNews.Count(p);
            _seasonBadge.SetActive(p.avatarSeason >= 1 && SeasonPath.Unclaimed(p) > 0);
            _headBadgeGo.SetActive(fresh > 0);
            _headBadge.text = fresh > 9 ? "9+" : fresh.ToString();
            _shopBadgeGo.SetActive(Offers.StarterActive(p, App.Now));
            _shopBadge.text = "!";
            _dailyBadge.SetActive(!Daily.PlayedToday(p.daily, App.TodayKey));
            var next = SpecialRun.Next(p);
            _specialGo.SetActive(next != SpecialKind.None);
            if (next != SpecialKind.None) _special.text = Loc.Get("special_short_" + next);
            RefreshWidgets();
            _shownCoins = -1;
            Tick(0);
        }

        void RefreshWidgets()
        {
            var p = App.Profile;
            _wheelBadge.SetActive(Wheel.FreeReady(p.wheel, App.Now));
            var ev = App.CurrentEvent;
            WeeklyEvent.Roll(p.week, ev.Week);
            _eventBadge.SetActive(p.week.progress == 0 && p.gamesPlayed >= 1);
            bool quest = BeginnerQuest.Active(p);
            _questTile.SetActive(quest);
            _questBadge.SetActive(quest && p.quest.done == 0);
        }

        public override void Tick(float dt)
        {
            // Basile se tient au-dessus de la pile du bas : on remonte le monde juste ce qu'il faut.
            var s = App.Session;
            if (s != null && _dock != null)
            {
                _dock.GetWorldCorners(_corners); // canvas en superposition : coordonnées = pixels de l'écran
                float need = _corners[1].y + 24f - s.FeetScreenY;
                s.HomeLift = Mathf.Clamp(need / Mathf.Max(1f, s.PixelsPerUnit), 0f, 6f);
            }
            _widgetClock += dt;
            if (_widgetClock >= 5f) { _widgetClock = 0f; NavShift(); _wheelBadge.SetActive(Wheel.FreeReady(App.Profile.wheel, App.Now)); }
            int c = App.Profile.coins;
            if (c == _shownCoins) return;
            _shownCoins = c;
            _coins.text = Loc.FormatScore(c);
        }
    }

    // ===================================================================== Pendant la partie

    public sealed class HudScreen : UiScreen
    {
        Text _score, _best, _next, _hint, _mode, _goal, _mark;
        CanvasGroup _hintGroup;
        int _shownGoal = -2;
        float _goalPunch;
        // Barre d'avancement du défi du jour (« 32 / 60 »).
        RectTransform _dailyBar, _dailyFill;
        Image _dailyFillImg;
        Text _dailyText;
        int _dailyShown = int.MinValue;
        Image _hand;
        // Tutoriel de la première partie : viser, fusionner, équilibrer ; puis les cœurs.
        enum Tuto { Off, Aim, Merge, Good, Watch }
        Tuto _tuto;
        bool _balanceShown;
        static bool _lostShown;
        Image _nextWeight, _vignette, _progressFill, _nextHead;
        RectTransform _bubble, _progressFillRt;
        GameObject _progress;
        int _shownScore = -1, _shownNext = -1;
        float _punch, _hintTimer, _bubbleX, _flashA, _glow;
        Image _flash;
        RectTransform _hudBottom;
        // Disposition du duel : l'en-tête TOI / VS / adversaire remplace le score ; niveau et « Suivant » se resserrent.
        RectTransform _pauseRt, _scorePillRt, _tubeRt, _nextRt;
        Text _nextLabel;
        float _nextSize = 150f;
        bool _duelLayout;
        // Annonce de rafale : grande banderole animée (UI/GustBanner.cs).
        GustBanner _gust;
        // Envol d'un 128 : grande bannière dorée avec les points gagnés (UI/BalloonBanner.cs).
        BalloonBanner _balloonBanner;
        // Le conseil « deux 64 = un 128 » a été donné pendant cette partie.
        bool _tip128Run;
        float _lastTease = -999f;
        /// <summary>Entre deux annonces du 64 dans une même partie (secondes).</summary>
        const float TeaseGap = 60f;
        readonly Vector3[] _corners = new Vector3[4];

        NeonEdge _neon;

        /// <summary>Combo : le contour de l'écran s'illumine (plus fort et plus longtemps avec la longueur du combo).</summary>
        public void OnCombo(int chain)
        {
            _neon.ReducedMotion = App.Profile.settings.reducedMotion;
            _neon.Combo(chain);
        }

        /// <summary>Éclair de couleur plein écran (appelé par la partie sur un gros combo ou un 128).</summary>
        public void Flash(float strength, Color color)
        {
            if (App.Profile.settings.reducedMotion) return;
            _flash.color = new Color(color.r, color.g, color.b, 0);
            _flashA = Mathf.Max(_flashA, strength);
            _flash.gameObject.SetActive(true);
            _glow = 1f;
        }
        const float TubeTravel = 255f, ProgressWidth = 400f;

        protected override void Build()
        {
            // Voile rouge de danger, sous tout le reste.
            _vignette = Ui.Image(Root, Art.Vignette, new Color(1, 1, 1, 0), "Danger");
            // Éclair plein écran (gros combo, 128) : très bref, coupé en mode animations réduites.
            _flash = Ui.Image(Root, null, new Color(1, 1, 1, 0), "Eclair");
            Ui.Stretch(_flash.rectTransform);
            _flash.gameObject.SetActive(false);
            Ui.Stretch(_vignette.rectTransform);
            _vignette.transform.SetAsFirstSibling();
            // Néon des combos sur tout le contour de l'écran (sous les textes du HUD, au-dessus du jeu).
            _neon = NeonEdge.Create(Root);
            _neon.transform.SetSiblingIndex(1);

            var pause = Ui.IconButton(Safe, Icon.Pause, Palette.Dark, App.PauseGame, "Pause");
            _pauseRt = (RectTransform)pause.transform;
            Ui.Place(_pauseRt, 0, 1, 30, -30, 140, 148, 0, 1);

            var scorePill = Ui.Glass(Safe, "FondScore");
            Ui.Place(scorePill.rectTransform, 0.5f, 1, 0, -40, 440, 150, 0.5f, 1);
            _scorePillRt = scorePill.rectTransform;
            _score = Ui.Title(scorePill.transform, "0", 108);
            Ui.Stretch(_score.rectTransform, 0, -6, 0, 6);
            _score.horizontalOverflow = HorizontalWrapMode.Overflow;
            _best = Ui.Title(Safe, "", 40, ArtCache.Hex("#FFE7A0"));
            Ui.Place(_best.rectTransform, 0.5f, 1, 0, -222, 600, 56);
            _mode = Ui.Title(Safe, "", 40, ArtCache.Hex("#BFE0FF"));
            Ui.Place(_mode.rectTransform, 0.5f, 1, 0, -470, 600, 56);

            // Niveau à bulle : la bulle file vers le côté haut, les bouts rouges = danger.
            var tube = Ui.Image(Safe, Art.LevelTube, Color.white, "Niveau");
            Ui.Place(tube.rectTransform, 0.5f, 1, 0, -300, 600, 90);
            _tubeRt = tube.rectTransform;
            var bubble = Ui.Image(tube.transform, Art.Bubble, Color.white, "Bulle");
            _bubble = bubble.rectTransform;
            Ui.Place(_bubble, 0.5f, 0.5f, 0, 0, 74, 74);
            // La bulle bouge à chaque image : dans son propre sous-canvas, le reste du HUD n'est pas recalculé.
            Ui.Isolate(tube.gameObject);

            // Progression vers la prochaine tête.
            // Une vraie jauge : rail sombre cerné, remplissage doré avec reflet, bouts bien ronds (CapsuleSlice),
            // et la prochaine tête dans un médaillon rond au bout du rail.
            var rim = Ui.Image(Safe, Art.Pill, Palette.Outline, "Progression", true);
            _progress = rim.gameObject;
            Ui.Place(rim.rectTransform, 0.5f, 1, -40, -400, ProgressWidth + 12, 46);
            CapsuleSlice.Attach(rim);
            var track = Ui.Image(rim.transform, Art.Pill, ArtCache.Hex("#4A4E78"), "Rail", true);
            Ui.Stretch(track.rectTransform, 6, 6, 6, 6);
            CapsuleSlice.Attach(track);
            _progressFill = Ui.Image(track.transform, Art.Pill, Palette.Accent, "Remplissage", true);
            CapsuleSlice.Attach(_progressFill);
            _progressFillRt = _progressFill.rectTransform;
            _progressFillRt.anchorMin = new Vector2(0, 0); _progressFillRt.anchorMax = new Vector2(0, 1);
            _progressFillRt.pivot = new Vector2(0, 0.5f);
            _progressFillRt.anchoredPosition = Vector2.zero;
            MetaUi.Shine(_progressFill);
            // Médaillon du but : fond nuit cerclé d'or, pour que le trophée doré (ou l'objet à gagner) se lise d'un coup d'œil.
            var medal = Ui.Image(rim.transform, Art.Circle, Palette.Accent, "Medaillon");
            Ui.Place(medal.rectTransform, 1, 0.5f, 40, 0, 104, 104);
            var medalIn = Ui.Image(medal.transform, Art.Circle, ArtCache.Hex("#241854"), "Fond");
            Ui.Place(medalIn.rectTransform, 0.5f, 0.5f, 0, 0, 90, 90);
            _nextHead = Ui.Icon(medal.transform, null, "ProchaineTete");
            Ui.Place(_nextHead.rectTransform, 0.5f, 0.5f, 0, 2, 70, 70);

            // Poids suivant.
            var box = Ui.Card(Safe, "Suivant");
            Ui.Place(box.rectTransform, 1, 1, -26, -26, 210, 250, 1, 1);
            _nextRt = box.rectTransform;
            _nextLabel = Ui.Label(box.transform, Loc.Get("next"), 40, Palette.Ink);
            _nextWeight = Ui.Icon(box.transform, null, "Poids");
            PlaceNext(false);
            _next = Ui.Label(_nextWeight.transform, "1", 44, Palette.InkDark);
            _next.resizeTextForBestFit = true; _next.resizeTextMinSize = 20; _next.resizeTextMaxSize = 60;

            // Conseil : un texte cerné qui flotte au-dessus de la planche, sans panneau (plus léger, ne cache rien).
            var hintRt = Ui.Rect("Conseil", Safe);
            Ui.Place(hintRt, 0.5f, 0.5f, 0, 330, 900, 150);
            _hintRt = hintRt;
            _hintGroup = hintRt.gameObject.AddComponent<CanvasGroup>();
            _hintGroup.blocksRaycasts = false; _hintGroup.interactable = false;
            _hint = Ui.Title(hintRt, Loc.Get("hint"), 48);
            Ui.Stretch(_hint.rectTransform);
            _hint.resizeTextForBestFit = true; _hint.resizeTextMinSize = Ui.MinFont; _hint.resizeTextMaxSize = _hint.fontSize;
            _hint.raycastTarget = false;

            // Objectif de la partie (mode infini) : petite ligne sous la progression, verte une fois atteint.
            _goal = Ui.Title(Safe, "...", 40, ArtCache.Hex("#BFE0FF"), "Objectif");
            Ui.Place(_goal.rectTransform, 0.5f, 1, 0, -470, 700, 56);
            _goal.horizontalOverflow = HorizontalWrapMode.Overflow;
            // Défi du jour : barre d'avancement sous l'objectif.
            var barBg = Ui.Image(Safe, Art.Pill, new Color(0.1f, 0.08f, 0.22f, 0.55f), "AvancementDefi", true);
            _dailyBar = barBg.rectTransform;
            Ui.Place(_dailyBar, 0.5f, 1, 0, -522, 560, 40);
            var fill = Ui.Image(_dailyBar, Art.Pill, Palette.Accent, "Remplissage", true);
            _dailyFillImg = fill;
            _dailyFill = fill.rectTransform;
            _dailyFill.anchorMin = new Vector2(0, 0); _dailyFill.anchorMax = new Vector2(0, 1);
            _dailyFill.pivot = new Vector2(0, 0.5f);
            _dailyFill.offsetMin = new Vector2(4, 4); _dailyFill.offsetMax = new Vector2(40, -4);
            _dailyText = Ui.Title(_dailyBar, "", 30, Color.white);
            Ui.Stretch(_dailyText.rectTransform, 10, 0, 10, 2);
            Ui.Isolate(_dailyBar.gameObject);
            _dailyBar.gameObject.SetActive(false);
            // Repère invisible au bas de l'interface du haut (bas de la ligne « Objectif ») : le poids tenu se place dessous.
            _hudBottom = Ui.Rect("BasInterface", Safe);
            Ui.Place(_hudBottom, 0.5f, 1, 0, -498, 10, 2, 0.5f, 0.5f);
            // Mode vidéo : le nom du jeu et le code défi restent lisibles sur les écrans filmés (TikTok, Reels, Shorts).
            _mark = Ui.Title(Safe, "", 40, new Color(1, 1, 1, 0.8f), "Filigrane");
            Ui.Place(_mark.rectTransform, 0.5f, 0, 0, 34, 1000, 56, 0.5f, 0);
            _mark.horizontalOverflow = HorizontalWrapMode.Overflow;
            _gust = new GustBanner(Safe, Art);
            _balloonBanner = new BalloonBanner(Safe, Art);
            _hand = Ui.Icon(Safe, Art.IconSprite(Icon.Hand), "Main");
            Ui.Place(_hand.rectTransform, 0.5f, 0.5f, 0, 120, 150, 150);
        }

        void UpdateWind(GameSession s, float dt)
        {
            bool started = _gust.Tick(s.WindPhase, s.WindDirection, s.WindWarning, s.WindEnvelope, App.Profile.settings.reducedMotion, dt);
            if (started)
            {
                var p = App.Profile;
                if (!p.windTipShown) { p.windTipShown = true; Say("tip_wind", 4.2f, 2); }
            }
        }

        GameObject HintRoot => _hintGroup.gameObject;
        RectTransform _hintRt;

        int _hintPriority;

        /// <summary>
        /// Affiche un conseil au-dessus de la planche. Un conseil important (l'explication du 128) ne peut pas être
        /// remplacé par un conseil moins important tant qu'il n'a pas eu le temps d'être lu.
        /// </summary>
        void Say(string key, float seconds, int priority = 0) => SayText(Loc.Get(key), seconds, priority);

        void SayText(string text, float seconds, int priority = 0)
        {
            if (_hintTimer > 0.3f && priority < _hintPriority) return;
            _hintPriority = priority;
            _hint.text = text;
            _hintTimer = seconds;
            _hintRt.localScale = Vector3.one * 1.08f;
        }

        public void OnDropped()
        {
            if (_tuto == Tuto.Aim) { _tuto = Tuto.Merge; Say("tuto_merge", 7f); }
            // Un poids lâché ferme le conseil affiché, sauf un conseil important (le 128) qui reste le temps d'être lu.
            else if (_tuto == Tuto.Off && _hintPriority < 2) _hintTimer = Mathf.Min(_hintTimer, 0.3f);
        }

        public void OnMerged(int value)
        {
            if (_tuto == Tuto.Merge || _tuto == Tuto.Aim) { _tuto = Tuto.Good; Say("tuto_good", 4.5f, 1); return; }
            // Un 64 : grande banderole bleue « UN 64 ! Encore un 64 = +984 points ! » avec la montgolfière du 128 (retour de
            // Thomas : l'ancien conseil écrit passait inaperçu). Au premier 64 de chaque partie, puis au plus une fois par
            // minute ; jamais par-dessus la banderole d'une montgolfière qui s'envole.
            var p = App.Profile;
            if (value == 64 && (!_tip128Run || Time.unscaledTime - _lastTease >= TeaseGap) && !_balloonBanner.Visible)
            {
                _tip128Run = true;
                _lastTease = Time.unscaledTime;
                if (p.balloonTips < 1000) p.balloonTips++;
                p.balloonTipShown = true;
                var t = App.Tuning.score;
                int worth = 128 * t.pointsPerValue + t.balloonBonus;
                _balloonBanner.Tease(worth, _gust.Visible, p.settings.reducedMotion);
            }
        }

        /// <summary>Un 128 s'envole : grande bannière dorée, et la première fois, ce qu'il faut en retenir.</summary>
        public void OnBalloon(int points)
        {
            _balloonBanner.Show(points, _gust.Visible, App.Profile.settings.reducedMotion);
            var p = App.Profile;
            if (p.totalBalloons == 0 && !_firstBalloonSaid)
            {
                _firstBalloonSaid = true;
                Say("tip_128_done", 5.5f, 2);
            }
        }
        bool _firstBalloonSaid;

        public void OnWeightLost(int value)
        {
            // Expliqué la première fois qu'un poids tombe, pendant les premières parties.
            if (_lostShown || App.Profile.gamesPlayed > 5) return;
            _lostShown = true;
            Say("tuto_lost", 4.5f);
        }

        public void HideHint() => OnDropped();

        public override void Show()
        {
            base.Show();
            var s0 = App.Session;
            _shownScore = -1;
            _shownNext = -1;
            _balanceShown = false;
            _tuto = App.Profile.tutorialDone || s0.Mode != GameMode.Infinite || s0.Drops > 0 ? Tuto.Off : Tuto.Aim;
            if (_tuto == Tuto.Aim) Say("tuto_aim", 999f);
            else { _hint.text = Loc.Get("hint"); _hintTimer = App.Profile.gamesPlayed < 3 && !App.Profile.settings.creatorMode ? 6f : 0f; }
            var s = App.Session;
            bool creator = App.Profile.settings.creatorMode;
            _mark.gameObject.SetActive(creator);
            if (creator)
                _mark.text = s.Mode == GameMode.Daily ? Loc.Format("creator_mark_daily", Brag.DayNumber(s.DayKey))
                    : Loc.Get("creator_mark");
            _mode.text = s.Mode == GameMode.Duel ? Loc.Get("duel") : ""; // défi du jour : la ligne de l'objectif le dit déjà
            _shownGoal = -2;
            UpdateGoal(s);
            _gust.Hide();
            _balloonBanner.Hide();
            // Nouvelle partie (pas une reprise après la pause) : le conseil du 128 peut revenir.
            if (s0.Drops == 0) _tip128Run = false;
            _neon.Off();
            _flashA = 0f; _flash.gameObject.SetActive(false); // pas d'éclair resté de la partie précédente
            // La barre du défi du jour repart cachée : elle se replace (avec le repère du poids tenu) à la première image.
            _dailyBar.gameObject.SetActive(false);
            _dailyShown = int.MinValue;
            SetDuelLayout(App.Duel != null && App.Duel.InMatch);
        }

        /// <summary>
        /// Duel (écran partagé, 1.7) : plus de pause (le temps ne s'arrête pas chez l'autre), plus de score central ni de
        /// record. Ma ligne, sous la barre du duel : ma carte (DuelHudScreen) à gauche, le niveau au milieu, « Suivant »
        /// couché à droite ; le poids tenu descend sous cette ligne.
        /// </summary>
        void SetDuelLayout(bool duel)
        {
            _duelLayout = duel;
            _pauseRt.gameObject.SetActive(!duel);
            _scorePillRt.gameObject.SetActive(!duel);
            _best.gameObject.SetActive(!duel);
            _tubeRt.gameObject.SetActive(true);
            _nextRt.gameObject.SetActive(true);
            if (duel)
            {
                _mode.gameObject.SetActive(false);
                _goal.gameObject.SetActive(false);
                _progress.SetActive(false);
                const float rowMid = DuelHudScreen.RowTop + DuelHudScreen.RowHeight * 0.5f;
                Ui.Place(_tubeRt, 0.5f, 1, 0, -rowMid, 600, 90);
                _tubeRt.localScale = Vector3.one * 0.6f;
                Ui.Place(_nextRt, 1, 1, -16, -DuelHudScreen.RowTop, 320, DuelHudScreen.RowHeight, 1, 1); // comme ma carte, à gauche
                Ui.Place(_hudBottom, 0.5f, 1, 0, -DuelHudScreen.HudBottom, 10, 2, 0.5f, 0.5f);
            }
            else
            {
                _mode.gameObject.SetActive(true);
                Ui.Place(_tubeRt, 0.5f, 1, 0, -300, 600, 90);
                _tubeRt.localScale = Vector3.one;
                Ui.Place(_nextRt, 1, 1, -26, -26, 210, 250, 1, 1);
                Ui.Place(_hudBottom, 0.5f, 1, 0, -498, 10, 2, 0.5f, 0.5f);
            }
            _nextRt.localScale = Vector3.one;
            PlaceNext(duel);
        }

        /// <summary>« Suivant » : debout (titre puis poids) en partie, couché (titre à gauche, poids à droite) en duel.</summary>
        void PlaceNext(bool row)
        {
            _nextSize = row ? 100f : 150f;
            if (row)
            {
                Ui.Place(_nextLabel.rectTransform, 0, 0.5f, 18, 0, 170, 60, 0, 0.5f);
                Ui.Place(_nextWeight.rectTransform, 1, 0.5f, -70, 0, _nextSize, _nextSize);
            }
            else
            {
                Ui.Place(_nextLabel.rectTransform, 0.5f, 1, 0, -44, 200, 56);
                Ui.Place(_nextWeight.rectTransform, 0.5f, 0, 0, 108, _nextSize, _nextSize);
            }
            _shownNext = -1; // le chiffre se replace à la taille du poids
        }

        /// <summary>Barre « 32 / 60 » du défi du jour : avance en direct, verte une fois réussi, rouge si c'est raté.</summary>
        void UpdateDailyBar(GameSession s)
        {
            bool on = s.Mode == GameMode.Daily && !(App.Duel != null && App.Duel.InMatch) && !DailyChallenge.DoneToday(App.Profile, s.DayKey);
            if (_dailyBar.gameObject.activeSelf != on)
            {
                _dailyBar.gameObject.SetActive(on);
                // Le poids tenu se place sous la barre.
                Ui.Place(_hudBottom, 0.5f, 1, 0, on ? -548 : -498, 10, 2, 0.5f, 0.5f);
                _dailyShown = int.MinValue;
            }
            if (!on) return;
            var p = DailyChallenge.Track(DailyChallenge.For(s.DayKey), s.LiveStats);
            int key = p.Done ? -1 : p.Failed ? -2 : p.Current;
            if (key == _dailyShown) return; // texte et barre seulement quand ça change (pas d'allocation à chaque image)
            if (_dailyShown >= 0 && key == -1) _goalPunch = 1f;
            _dailyShown = key;
            float w = _dailyBar.rect.width > 1 ? _dailyBar.rect.width : 560f;
            _dailyFill.sizeDelta = new Vector2(Mathf.Max(32f, (w - 8f) * (p.Failed ? 1f : p.Fraction)), _dailyFill.sizeDelta.y);
            _dailyFillImg.color = p.Done ? Palette.Play : p.Failed ? Palette.Primary : Palette.Accent;
            _dailyText.text = p.Done ? Loc.Get("daily_progress_done") : p.Failed ? Loc.Get("daily_progress_failed")
                : p.Time ? Loc.Format("daily_progress", Loc.FormatDuration(p.Current), Loc.FormatDuration(p.Target))
                : Loc.Format("daily_progress", Loc.FormatScore(p.Current), Loc.FormatScore(p.Target));
        }

        void UpdateGoal(GameSession s)
        {
            // Défi du jour : son objectif reste affiché sous le niveau pendant la partie.
            if (s.Mode == GameMode.Daily && !(App.Duel != null && App.Duel.InMatch))
            {
                if (_shownGoal == 2) return;
                _shownGoal = 2;
                _goal.gameObject.SetActive(true);
                bool done = DailyChallenge.DoneToday(App.Profile, s.DayKey);
                _goal.text = done ? Loc.Get("daily_objective_done") : Loc.Format("daily_objective", Loc.DailyText(DailyChallenge.For(s.DayKey)));
                _goal.color = done ? ArtCache.Hex("#9CF5B0") : ArtCache.Hex("#FFE7A0");
                return;
            }
            int state = s.Goal <= 0 ? -1 : s.GoalDone ? 1 : 0;
            if (state == _shownGoal) return;
            if (_shownGoal == 0 && state == 1) _goalPunch = 1f;
            _shownGoal = state;
            _goal.gameObject.SetActive(state >= 0);
            if (state < 0) return;
            _goal.text = state == 1 ? Loc.Get("goal_reached") : Loc.Format("goal_label", Loc.FormatScore(s.Goal));
            _goal.color = state == 1 ? ArtCache.Hex("#9CF5B0") : ArtCache.Hex("#BFE0FF");
        }


        public override void Tick(float dt)
        {
            var s = App.Session;
            UpdateWind(s, dt);
            _balloonBanner.Tick(dt);
            // Duel : quand j'ai lâché (et que l'adversaire tient encore), sa bande grandit par-dessus ma ligne.
            if (_duelLayout)
            {
                bool row = !(App.Duel.IFell && !App.Duel.TheyFell);
                if (_tubeRt.gameObject.activeSelf != row) { _tubeRt.gameObject.SetActive(row); _nextRt.gameObject.SetActive(row); }
            }
            // Canvas en superposition : les coins sont directement en pixels d'écran.
            _hudBottom.GetWorldCorners(_corners);
            WorldLayout.HudBottomScreenY = _corners[0].y;
            if (s.Score != _shownScore)
            {
                // Le score bondit d'autant plus que le gain est gros, et brille en doré sur les gros gains.
                if (_shownScore >= 0 && s.Score > _shownScore)
                {
                    int gain = s.Score - _shownScore;
                    _punch = Mathf.Min(1.8f, 0.8f + gain / 150f);
                    if (gain >= 100) _glow = Mathf.Max(_glow, Mathf.Min(1f, gain / 300f));
                }
                _shownScore = s.Score;
                _score.text = Loc.FormatScore(s.Score);
                int best = Mathf.Max(App.Profile.bestScore, s.Score);
                // À 90 % du record, la ligne compte ce qu'il reste : le record se voit venir.
                int pb = App.Profile.bestScore;
                bool soon = pb >= 500 && s.Score < pb && s.Score >= pb * 0.9f;
                _best.text = soon ? Loc.Format("best_soon", Loc.FormatScore(pb - s.Score)) : Loc.Format("best", Loc.FormatScore(best));
                if (soon != _bestSoon)
                {
                    _bestSoon = soon;
                    if (soon) _bestColor = _best.color;
                    _best.color = soon ? Palette.Accent : _bestColor;
                }
                UpdateProgress(s.Score);
            }
            _punch = Mathf.MoveTowards(_punch, 0, dt * 4f);
            float k = 1f + _punch * 0.22f;
            _score.rectTransform.localScale = new Vector3(k, k, 1);
            _glow = Mathf.MoveTowards(_glow, 0, dt * 2.2f);
            _score.color = Color.Lerp(Color.white, Palette.Accent, _glow);
            if (_flashA > 0f)
            {
                _flashA = Mathf.MoveTowards(_flashA, 0f, dt * 2.4f);
                var fc = _flash.color; fc.a = _flashA; _flash.color = fc;
                if (_flashA <= 0f) _flash.gameObject.SetActive(false);
            }

            int next = s.NextValue;
            if (next != _shownNext)
            {
                _shownNext = next;
                _nextWeight.sprite = Art.Weight(next);
                _next.text = next.ToString();
                float plate = (WeightArtist.PlateCenterY - 0.5f) * _nextSize;
                float h = WeightArtist.DigitHeight(next.ToString().Length) * _nextSize * 1.45f;
                Ui.Place(_next.rectTransform, 0.5f, 0.5f, 0, plate, _nextSize * 2f / 3f, h);
                _next.fontSize = Mathf.RoundToInt(h);
                _nextWeight.GetComponent<RectTransform>().localScale = Vector3.one * 1.25f;
            }
            var nw = _nextWeight.rectTransform;
            nw.localScale = Vector3.Lerp(nw.localScale, Vector3.one, dt * 8f);

            // Bulle : vers le côté haut de la planche (comme un vrai niveau).
            float max = App.Tuning.plank.maxAngle;
            float target = Mathf.Clamp(-s.Angle / max, -1.12f, 1.12f) * TubeTravel / 1.12f;
            _bubbleX = Mathf.Lerp(_bubbleX, target, 1f - Mathf.Exp(-dt * 14f));
            _bubble.anchoredPosition = new Vector2(_bubbleX, 0);

            float danger = Mathf.Clamp01((s.Danger - 0.62f) / 0.38f);
            float pulse = danger > 0.7f ? 0.75f + Mathf.Sin(Time.unscaledTime * 10f) * 0.25f : 1f;
            _vignette.color = new Color(1, 1, 1, danger * 0.85f * pulse);
            // Un voile plein écran transparent est quand même dessiné : on le coupe quand il ne se voit pas.
            bool vis = danger > 0.01f;
            if (_vignette.enabled != vis) _vignette.enabled = vis;

            if (_tuto != Tuto.Off && !_balanceShown && s.Danger > 0.55f && _tuto != Tuto.Aim)
            {
                _balanceShown = true;
                Say("tuto_balance", 3.5f);
            }
            if (_tuto == Tuto.Good && _hintTimer <= 0) _tuto = Tuto.Watch;
            _hintTimer -= dt;
            // Apparition et disparition en fondu (pas de panneau qui surgit).
            float a = Mathf.Clamp01(_hintTimer / 0.35f);
            _hintGroup.alpha = Mathf.MoveTowards(_hintGroup.alpha, a, dt * 5f);
            bool hintOn = _hintTimer > 0 || _hintGroup.alpha > 0.01f;
            if (HintRoot.activeSelf != hintOn) HintRoot.SetActive(hintOn);
            UpdateGoal(s);
            UpdateDailyBar(s);
            _goalPunch = Mathf.MoveTowards(_goalPunch, 0, dt * 2.5f);
            _goal.rectTransform.localScale = Vector3.one * (1f + _goalPunch * 0.25f);
            var hr = _hintRt;
            hr.localScale = Vector3.Lerp(hr.localScale, Vector3.one, dt * 8f);
            // Main qui montre le geste : glisser de gauche à droite, puis lâcher.
            bool hand = _tuto == Tuto.Aim;
            _hand.gameObject.SetActive(hand);
            if (hand)
            {
                float t = Time.unscaledTime * 1.4f;
                _hand.rectTransform.anchoredPosition = new Vector2(Mathf.Sin(t) * 260f, 160f + Mathf.Abs(Mathf.Cos(t)) * 20f);
                _hand.color = new Color(1, 1, 1, 0.75f + Mathf.Sin(t * 2f) * 0.25f);
            }

        }

        int _goalBest = -1;
        bool _bestSoon;
        Color _bestColor = Color.white;
        AvatarItem _goalItem;

        void UpdateProgress(int score)
        {
            // Saison : les têtes de score n'existent plus. La jauge vise le record à battre, un but vrai à chaque partie.
            if (App.Profile.avatarSeason >= 1)
            {
                int best = App.Profile.bestScore;
                _progress.SetActive(best > 0 && !(App.Duel != null && App.Duel.InMatch));
                if (best <= 0) return;
                // Le record battu, la jauge vise la prochaine pièce d'avatar qui se gagne au score : toujours un but en vue.
                if (_goalBest != best)
                {
                    _goalBest = best;
                    _goalItem = null;
                    foreach (var it in AvatarCatalog.All)
                        if (it.Unlock == ItemUnlock.Score && it.UnlockValue > best && (_goalItem == null || it.UnlockValue < _goalItem.UnlockValue)) _goalItem = it;
                }
                if (score >= best && _goalItem != null)
                {
                    float g = Mathf.Clamp01((score - best) / (float)Mathf.Max(1, _goalItem.UnlockValue - best));
                    _progressFillRt.sizeDelta = new Vector2(Mathf.Max(34f, ProgressWidth * g), 0);
                    var pic = Art.ItemIcon(_goalItem) ?? Art.IconSprite(Icon.Star);
                    if (_nextHead.sprite != pic) _nextHead.sprite = pic;
                    _nextHead.color = Color.white;
                    return;
                }
                float k = Mathf.Clamp01(score / (float)best);
                _progressFillRt.sizeDelta = new Vector2(Mathf.Max(34f, ProgressWidth * k), 0);
                var cup = Art.IconSprite(Icon.Trophy);
                if (_nextHead.sprite != cup) _nextHead.sprite = cup;
                _nextHead.color = Palette.Accent;
                return;
            }
            _nextHead.color = Color.white;
            var nextHead = HeadCatalog.NextScoreHead(App.Profile.unlockedHeads);
            _progress.SetActive(nextHead != null && !(App.Duel != null && App.Duel.InMatch));
            if (nextHead == null) return;
            int prev = 0;
            foreach (var h in HeadCatalog.All)
                if (h.Unlock == UnlockKind.Score && h.UnlockValue < nextHead.UnlockValue && h.UnlockValue > prev) prev = h.UnlockValue;
            float t = Mathf.Clamp01((score - prev) / (float)Mathf.Max(1, nextHead.UnlockValue - prev));
            _progressFillRt.sizeDelta = new Vector2(Mathf.Max(34f, ProgressWidth * t), 0); // 34 = hauteur du rail : un rond au départ
            _nextHead.sprite = score >= nextHead.UnlockValue ? Art.Portrait(nextHead) : Art.Locked(nextHead);
        }
    }

    public sealed class PauseScreen : UiScreen
    {
        Text _score;
        RectTransform _menu;

        protected override void Build()
        {
            var card = Ui.Card(Safe, "Fenetre");
            Ui.Place(card.rectTransform, 0.5f, 0.5f, 0, 0, 820, 960);
            card.gameObject.AddComponent<PopIn>();
            var title = Ui.Title(card.transform, Loc.Get("pause"), 100, Palette.Accent);
            Ui.Place(title.rectTransform, 0.5f, 1, 0, -110, 700, 150);
            // Où en est la partie : le score et le record à battre.
            _score = Ui.Label(card.transform, "", 46, Palette.Soft);
            Ui.Place(_score.rectTransform, 0.5f, 1, 0, -215, 720, 60);
            var col = Ui.Rect("Menu", card.transform);
            Ui.Place(col, 0.5f, 0.5f, 0, -100, 660, 560);
            Ui.Column(col, 30);
            var go = Ui.Button(col, Loc.Get("continue"), Palette.Play, App.ResumeGame, Icon.Play, 62);
            Ui.Size(go, 170);
            Juice.Sheen(go, 3.2f, 1f);
            _menu = col;
            Ui.Size(Ui.Button(col, Loc.Get("restart"), Palette.Accent, App.RestartRun, Icon.Replay, 56), 150);
            Ui.Size(Ui.Button(col, Loc.Get("home"), Palette.Dark, App.GoHome, Icon.Home, 56), 150);
        }

        public override void Refresh()
        {
            var s = App.Session;
            _score.text = Loc.Format("pause_score", Loc.FormatScore(s.Score), Loc.FormatScore(Mathf.Max(App.Profile.bestScore, s.Score)));
            if (Opening) Juice.Cascade(_menu, 0, 0.06f, 3, 0.08f);
        }
    }

    // ===================================================================== Fin de partie

    public sealed class GameOverScreen : UiScreen
    {
        Text _title, _subtitle, _score, _best, _nextText, _level, _xp, _coins;
        // Mise en page (référence 1080 × 1920), recopiée dans Tools/screens_preview_fin.py : la carte prend la hauteur
        // de son contenu et se centre entre le titre et la rangée des pièces (plus de trou quand une ligne manque).
        const float CardW = 960f, RowW = 884f, TitleBottom = 205f;
        const float ShareY = 246f, ReplayY = 418f, ReviveY = 590f, CoinsY = 730f;
        const float VeilHeight = 1150f, VeilBelow = 220f, VeilAlpha = 0.8f;
        CanvasGroup _coinsGroup;
        RectTransform _chips, _levelRow, _chestRow, _nextRt, _nextTrackRt;
        // Cases des chiffres : 136 de haut ; le poids y est dessiné à 112, son chiffre écrit sur sa plaque comme en partie.
        const float ChipH = 136f, ChipWeight = 112f;
        readonly Text[] _chipValue = new Text[2];
        Text _chipNumber;
        Image _chipWeight, _nextArrow;
        Pulse _bestPulse, _nextPulse;
        float _levelY = -418f, _arrangedFor = -1f;
        Button _revive, _double;
        // Place au classement (« +12 places · 34e mondial ») : une pastille en haut de la carte, à la place du mot
        // « SCORE » (en 1.4 elle débordait au-dessus de la carte et cachait le titre de la partie).
        RectTransform _rankTag;
        GameObject _scoreLabel;
        Image _rankBg;
        Text _rankText;
        int _rankPriority;
        RectTransform _heads, _rays, _card, _xpFill;
        GameObject _nextBlock;
        Image _nextPortrait, _nextFill;
        GameObject _nextTrack;
        EconomyGain _gain;
        Pulse _sharePulse;
        // Barre d'XP animée niveau par niveau (1.2) : elle se remplit, s'arrête à chaque niveau gagné, montre sa
        // récompense (les pièces rejoignent le compteur), puis repart. Plus de bandeau « Niveau X » par-dessus l'écran.
        float _xpV, _xpTo, _xpWait, _levelPunch, _coinsPunch;
        int _levelCoinsShown;
        bool _chestOpened;
        Image _xpFillImage;
        RectTransform _coinsRt;
        RectTransform _levelPop;
        Text _levelPopText;
        CanvasGroup _levelPopGroup;
        float _levelPopT = -1f;
        // Récompenses de la partie (objectif, missions, bonus) : montrées dans la carte après la barre d'XP,
        // une par une, comme les niveaux. Jamais de bandeau par-dessus l'écran de fin.
        readonly List<KeyValuePair<string, int>> _runRewards = new List<KeyValuePair<string, int>>();
        int _runRewardIndex, _runRewardCoinsShown, _runRewardCoins;
        readonly Image[] _chestPips = new Image[Chest.GamesPerChest];
        RectTransform _chestIcon, _chestBtnIcon;
        Button _chestBtn;
        Text _chestText;
        float _chestPop;

        protected override void Build()
        {
            var rays = Ui.Image(Safe, Art.Rays, new Color(1, 0.92f, 0.6f, 0.35f), "Rayons");
            _rays = rays.rectTransform;
            Ui.Place(_rays, 0.5f, 1, 0, -560, 1500, 1500);
            _rays.gameObject.AddComponent<Spin>().Speed = 12f;

            // Voile de nuit derrière les boutons : Basile couché et la planche ne brouillent plus le bas de l'écran.
            // L'image du fondu est opaque en haut : retournée autour de son bord haut, posé sous le bas de l'écran
            // (elle couvre aussi la marge du bas des téléphones à encoche), elle est opaque en bas.
            var veil = Ui.Image(Safe, Art.Fade, new Color(0.07f, 0.055f, 0.18f, VeilAlpha), "VoileBas");
            Ui.Stretch(veil.rectTransform);
            veil.rectTransform.anchorMax = new Vector2(1, 0);
            veil.rectTransform.sizeDelta = new Vector2(0, VeilHeight);
            veil.rectTransform.pivot = new Vector2(0.5f, 1);
            veil.rectTransform.anchoredPosition = new Vector2(0, -VeilBelow);
            veil.rectTransform.localScale = new Vector3(1, -1, 1);
            veil.raycastTarget = false;

            // En haut : « Basile a lâché ! » puis le titre de la partie, celui qu'on a envie de montrer (ou d'avouer).
            _subtitle = Ui.Title(Safe, "", 44, ArtCache.Hex("#BFE0FF"));
            Ui.Place(_subtitle.rectTransform, 0.5f, 1, 0, -70, 1000, 60);
            _title = Ui.Title(Safe, "", 66, Color.white);
            Ui.Place(_title.rectTransform, 0.5f, 1, 0, -150, 1000, 100);
            _title.resizeTextForBestFit = true; _title.resizeTextMinSize = 44; _title.resizeTextMaxSize = _title.fontSize;

            var card = Ui.Card(Safe, "Bilan");
            _card = card.rectTransform;
            Ui.Place(_card, 0.5f, 1, 0, -220, CardW, 860, 0.5f, 1);
            card.gameObject.AddComponent<PopIn>();
            var lbl = Ui.Label(card.transform, Loc.Get("score_label"), 46, Palette.Soft);
            Ui.Place(lbl.rectTransform, 0.5f, 1, 0, -56, 600, 56);
            _scoreLabel = lbl.gameObject;
            var tag = Ui.Image(card.transform, Art.Pill, Palette.Play, "Classement", true);
            _rankBg = tag;
            _rankTag = tag.rectTransform;
            Ui.Place(_rankTag, 0.5f, 1, 0, -52, 470, 70);
            _rankTag.localRotation = Quaternion.Euler(0, 0, -1.5f);
            var trophy = Ui.Icon(tag.transform, Art.IconSprite(Icon.Trophy), "Trophee");
            Ui.Place(trophy.rectTransform, 0, 0.5f, 16, 0, 50, 50, 0, 0.5f);
            _rankText = Ui.Title(tag.transform, "", 36, Color.white);
            Ui.Stretch(_rankText.rectTransform, 74, 2, 22, 0);
            _rankText.horizontalOverflow = HorizontalWrapMode.Overflow;
            Ui.Isolate(tag.gameObject);
            tag.gameObject.SetActive(false);
            _score = Ui.Title(card.transform, "0", 164, Palette.Accent);
            // Contour plus fin que celui d'un titre de cette taille (10 px, ombre de 19 px) : il empiétait sur la suite.
            foreach (var sh in _score.GetComponents<Shadow>()) UnityEngine.Object.DestroyImmediate(sh);
            Ui.Outlined(_score, 6f);
            Ui.Place(_score.rectTransform, 0.5f, 1, 0, -164, 900, 180);
            _score.horizontalOverflow = HorizontalWrapMode.Overflow;
            _score.gameObject.AddComponent<CountUp>().enabled = false;
            // Le fait marquant de la partie, s'il y en a un : nouveau record, sauvetage de justesse, record frôlé.
            _best = Ui.Title(card.transform, "", 50, Palette.Primary);
            Ui.Place(_best.rectTransform, 0.5f, 1, 0, -284, 880, 60);
            _bestPulse = _best.gameObject.AddComponent<Pulse>();
            _bestPulse.Amount = 0.05f;

            // Trois chiffres de la partie, chacun dans sa case : record, meilleur combo, plus gros poids.
            _chips = Ui.Rect("Chiffres", card.transform);
            Ui.Place(_chips, 0.5f, 1, 0, -370, RowW, ChipH);
            Chip(0, "go_chip_best", Art.IconSprite(Icon.Trophy), Palette.Accent);
            Chip(1, "go_chip_combo", Art.IconSprite(Icon.Flame), ArtCache.Hex("#FF8A3C"));
            WeightChip(2);

            // Niveau : la barre d'XP se remplit à chaque partie, même ratée.
            _levelRow = Row("Niveau", 96, 0.9f);
            _level = Ui.Title(_levelRow, "", 46, Palette.Secondary);
            Ui.Place(_level.rectTransform, 0, 0.5f, 28, 0, 180, 60, 0, 0.5f);
            _level.alignment = TextAnchor.MiddleLeft;
            _xpFill = MetaUi.Bar(_levelRow, Art, Palette.Play, "XP");
            Ui.Place((RectTransform)_xpFill.parent, 0, 0.5f, 214, 0, 440, 38, 0, 0.5f);
            _xpFillImage = _xpFill.GetComponent<Image>();
            MetaUi.Shine(_xpFillImage);
            _xp = Ui.Label(_levelRow, "", 44, Palette.Soft, TextAnchor.MiddleRight);
            Ui.Place(_xp.rectTransform, 1, 0.5f, -26, 0, 196, 60, 1, 0.5f);

            // Coffre : se remplit d'une étoile par partie, s'ouvre toutes les 3 parties. Quand il est gagné, la ligne
            // devient un bouton doré « Ouvrir le coffre ! » avec un petit coffre qui gigote dedans.
            _chestRow = Row("Coffre", 104, 1.1f);
            _chestIcon = MetaUi.MiniChest(_chestRow, Art, 76);
            Ui.Place(_chestIcon, 0, 0.5f, 18, 2, 76, 76 * 0.9f, 0, 0.5f);
            _chestText = Ui.Label(_chestRow, "...", 44, Palette.Ink, TextAnchor.MiddleLeft);
            Ui.Place(_chestText.rectTransform, 0, 0.5f, 104, 0, 596, 60, 0, 0.5f);
            for (int i = 0; i < _chestPips.Length; i++)
            {
                // Trois étoiles dorées (icône du jeu) : pleines une à une, grises tant qu'elles ne sont pas gagnées.
                _chestPips[i] = Ui.Icon(_chestRow, Art.IconSprite(Icon.Star), "Case");
                Ui.Place(_chestPips[i].rectTransform, 1, 0.5f, -44 - (_chestPips.Length - 1 - i) * 56, 0, 52, 52, 0.5f, 0.5f);
            }
            _chestBtn = Ui.Button(card.transform, Loc.Get("chest_open"), Palette.Accent, () => App.OpenRunChest(), null, 52, "OuvrirCoffre");
            Ui.Place((RectTransform)_chestBtn.transform, 0.5f, 1, 0, -620, RowW, 136);
            var btnLabel = Ui.ButtonLabel(_chestBtn);
            if (btnLabel != null) btnLabel.transform.parent.GetComponent<RectTransform>().offsetMin = new Vector2(130, 0);
            _chestBtnIcon = MetaUi.MiniChest(_chestBtn.transform, Art, 92);
            Ui.Place(_chestBtnIcon, 0, 0.5f, 40, 8, 92, 92 * 0.9f, 0, 0.5f);
            Juice.Sheen(_chestBtn, 2.6f, 1.2f);

            // Prochain lot (saison) : la carotte qui donne envie de rejouer. Toute la ligne se touche : elle ouvre la saison.
            _nextRt = Row("ProchainLot", 140, 1.3f);
            _nextBlock = _nextRt.gameObject;
            var nextBtn = _nextBlock.AddComponent<Button>();
            nextBtn.transition = Selectable.Transition.None;
            nextBtn.onClick.AddListener(() => { App.PlaySfx(Sfx.Click); App.OpenNextGoal(); });
            _nextPulse = _nextBlock.AddComponent<Pulse>();
            _nextPulse.Amount = 0.025f;
            var halo = Ui.Image(_nextRt, Art.SoftDisc, new Color(1f, 0.82f, 0.3f, 0.35f), "Halo");
            Ui.Place(halo.rectTransform, 0, 0.5f, 6, 0, 140, 140, 0, 0.5f);
            halo.raycastTarget = false;
            _nextPortrait = Ui.Icon(_nextRt, null, "Portrait");
            Ui.Place(_nextPortrait.rectTransform, 0, 0.5f, 22, 0, 108, 108, 0, 0.5f);
            _nextPortrait.raycastTarget = false;
            _nextText = Ui.Label(_nextRt, "", 44, Palette.Ink, TextAnchor.MiddleLeft);
            Ui.Place(_nextText.rectTransform, 0, 0.5f, 152, 28, 610, 64, 0, 0.5f);
            _nextText.resizeTextForBestFit = true; _nextText.resizeTextMinSize = 36; _nextText.resizeTextMaxSize = _nextText.fontSize;
            _nextText.raycastTarget = false;
            var track = Ui.Image(_nextRt, Art.Pill, Palette.Track, "Barre", true);
            _nextTrackRt = track.rectTransform;
            Ui.Place(_nextTrackRt, 0, 0.5f, 152, -34, 610, 32, 0, 0.5f);
            CapsuleSlice.Attach(track);
            track.raycastTarget = false;
            _nextTrack = track.gameObject;
            _nextFill = Ui.Image(track.transform, Art.Pill, Palette.Accent, "Remplissage", true);
            CapsuleSlice.Attach(_nextFill);
            MetaUi.Shine(_nextFill);
            var fr = _nextFill.rectTransform;
            fr.anchorMin = new Vector2(0, 0); fr.anchorMax = new Vector2(0, 1); fr.pivot = new Vector2(0, 0.5f);
            // Petite flèche à droite : la ligne mène quelque part.
            var disc = Ui.Image(_nextRt, Art.SoftDisc, Palette.Secondary, "Fleche");
            Ui.Place(disc.rectTransform, 1, 0.5f, -22, 0, 76, 76, 1, 0.5f);
            disc.raycastTarget = false;
            _nextArrow = disc;
            var arrow = Ui.Icon(disc.transform, Art.IconSprite(Icon.Play), "Icone");
            Ui.Place(arrow.rectTransform, 0.5f, 0.5f, 3, 0, 38, 38);
            arrow.raycastTarget = false;

            // Objets gagnés pendant la partie : ils prennent la place du prochain lot.
            _heads = Ui.Rect("NouvellesTetes", card.transform);
            Ui.Place(_heads, 0.5f, 1, 0, -760, 880, 230);
            var h = _heads.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = 20; h.childAlignment = TextAnchor.MiddleCenter;
            h.childControlWidth = h.childControlHeight = false; h.childForceExpandWidth = h.childForceExpandHeight = false;

            // Récompense d'un niveau : « Niv. 7  +150 » (pièce dorée) qui jaillit du bout de la barre et monte en s'effaçant.
            // Créée en dernier dans la carte : elle passe devant les lignes.
            _levelPop = Ui.Rect("RecompenseNiveau", card.transform);
            Ui.Place(_levelPop, 0, 1, 480, -418, 660, 80);
            _levelPopGroup = _levelPop.gameObject.AddComponent<CanvasGroup>();
            _levelPopGroup.blocksRaycasts = false; _levelPopGroup.interactable = false;
            var popBg = Ui.Image(_levelPop, Art.Pill, Palette.Accent, "Fond", true);
            Ui.Stretch(popBg.rectTransform);
            CapsuleSlice.Attach(popBg);
            var popCoin = Ui.Icon(_levelPop, Art.IconSprite(Icon.Coin), "Piece");
            Ui.Place(popCoin.rectTransform, 1, 0.5f, -50, 0, 56, 56);
            _levelPopText = Ui.Title(_levelPop, "...", 44);
            Ui.Place(_levelPopText.rectTransform, 0.5f, 0.5f, -30, 2, 560, 70);
            Ui.Isolate(_levelPop.gameObject);
            _levelPop.gameObject.SetActive(false);

            // Pièces gagnées, et x2 en vidéo (au choix) : entre la carte et les boutons.
            _coins = MetaUi.CoinPill(Safe, Art, out var coinsRt, 56);
            Ui.Place(coinsRt, 0.5f, 0, -200, CoinsY, 340, 116);
            _coinsRt = coinsRt;
            _coinsGroup = coinsRt.gameObject.AddComponent<CanvasGroup>();
            _double = Ui.Button(Safe, Loc.Get("coins_double"), Palette.Purple, App.DoubleRunCoins, Icon.Film, 54, "Doubler");
            Ui.Place((RectTransform)_double.transform, 0.5f, 0, 200, CoinsY, 340, 132);
            _double.gameObject.AddComponent<Pulse>().Amount = 0.04f;

            // Rejouer est l'action principale (vert, comme JOUER) ; revivre en vidéo reste un second choix, sans insister.
            _revive = Ui.Button(Safe, Loc.Get("revive"), Palette.Purple, App.ReviveWithAd, Icon.Film, 54, "Revivre");
            Ui.Place((RectTransform)_revive.transform, 0.5f, 0, 0, ReviveY, 780, 140);
            var replay = Ui.Button(Safe, Loc.Get("replay"), Palette.Play, App.Replay, Icon.Replay, 66, "Rejouer");
            Juice.Sheen(replay, 3.2f, 2.2f);
            Ui.Place((RectTransform)replay.transform, 0.5f, 0, 0, ReplayY, 780, 170);
            replay.gameObject.AddComponent<Pulse>().Amount = 0.025f;
            var share = Ui.Button(Safe, Loc.Get("share"), Palette.Secondary, App.ShareScore, Icon.Share, 50, "Partager");
            Ui.Place((RectTransform)share.transform, 0.5f, 0, -200, ShareY, 380, 136);
            _sharePulse = share.gameObject.AddComponent<Pulse>();
            _sharePulse.Amount = 0.05f;
            var home = Ui.Button(Safe, Loc.Get("home"), Palette.Dark, App.GoHome, Icon.Home, 50, "Accueil");
            Ui.Place((RectTransform)home.transform, 0.5f, 0, 200, ShareY, 380, 136);
        }

        /// <summary>Une ligne de la carte : case sombre en creux, qui apparaît à son tour.</summary>
        RectTransform Row(string name, float height, float delay)
        {
            var row = Ui.Image(_card, Art.Well ?? Art.Pill, Color.white, name, true);
            Ui.Place(row.rectTransform, 0.5f, 1, 0, -500, RowW, height);
            row.gameObject.AddComponent<PopIn>().Delay = delay;
            return row.rectTransform;
        }

        RectTransform ChipBox(int i)
        {
            var chip = Ui.Image(_chips, Art.Well ?? Art.Pill, Color.white, "Chiffre", true);
            Ui.Place(chip.rectTransform, 0.5f, 0.5f, (i - 1) * 300f, 0, 284, ChipH);
            chip.gameObject.AddComponent<PopIn>().Delay = 0.5f + i * 0.22f;
            return chip.rectTransform;
        }

        /// <summary>Petit intitulé d'une case (« RECORD ») : centré dans la zone de droite, à droite du dessin.</summary>
        Text ChipCaption(RectTransform chip, string key, float left, float y, float height)
        {
            var cap = Ui.Title(chip, Loc.Get(key), 30, Palette.Soft, "Intitule");
            Ui.Plain(cap);
            Ui.Place(cap.rectTransform, 0, 0.5f, left, y, 284 - left - 14, height, 0, 0.5f);
            return cap;
        }

        /// <summary>Une case « chiffre » : dessin à gauche ; à droite, l'intitulé et la valeur en gros, centrés l'un sous l'autre.</summary>
        void Chip(int i, string caption, Sprite picture, Color tint)
        {
            var chip = ChipBox(i);
            var pic = Ui.Icon(chip, picture, "Dessin");
            pic.color = tint;
            Ui.Place(pic.rectTransform, 0, 0.5f, 18, 0, 68, 68, 0, 0.5f);
            ChipCaption(chip, caption, 94, 32, 40);
            _chipValue[i] = Ui.Title(chip, "0", 52, Palette.Ink, "Valeur");
            Ui.Place(_chipValue[i].rectTransform, 0, 0.5f, 94, -20, 176, 64, 0, 0.5f);
            _chipValue[i].resizeTextForBestFit = true; _chipValue[i].resizeTextMinSize = 34; _chipValue[i].resizeTextMaxSize = 52;
        }

        /// <summary>
        /// La case du plus gros poids : le vrai poids de la partie, avec son chiffre sur sa plaque (comme le « poids
        /// suivant » en jeu), et l'intitulé sur deux lignes à côté.
        /// </summary>
        void WeightChip(int i)
        {
            var chip = ChipBox(i);
            _chipWeight = Ui.Icon(chip, Art.Weight(2), "Poids");
            Ui.Place(_chipWeight.rectTransform, 0, 0.5f, 12, 2, ChipWeight, ChipWeight, 0, 0.5f);
            _chipWeight.gameObject.AddComponent<Rock>().Angle = 4f;
            _chipNumber = Ui.Label(_chipWeight.transform, "2", 44, Palette.InkDark);
            _chipNumber.resizeTextForBestFit = true; _chipNumber.resizeTextMinSize = 18; _chipNumber.resizeTextMaxSize = 60;
            ChipCaption(chip, "go_chip_weight", 130, 0, 84).lineSpacing = 0.9f;
            Ui.Isolate(_chipWeight.gameObject); // il se balance : son propre sous-canvas
        }

        /// <summary>Montre ce poids dans sa case, chiffre posé sur la plaque (mêmes proportions que HudScreen).</summary>
        void ShowChipWeight(int value)
        {
            value = Mathf.Max(2, value);
            string text = value.ToString();
            _chipWeight.sprite = Art.Weight(value);
            _chipNumber.text = text;
            float h = WeightArtist.DigitHeight(text.Length) * ChipWeight * 1.7f;
            Ui.Place(_chipNumber.rectTransform, 0.5f, 0.5f, 0, (WeightArtist.PlateCenterY - 0.5f) * ChipWeight, ChipWeight * 2f / 3f, h);
            _chipNumber.fontSize = Mathf.RoundToInt(h);
            _chipNumber.resizeTextMaxSize = _chipNumber.fontSize;
        }

        /// <summary>
        /// Range la carte de haut en bas selon ce qu'il y a à montrer, lui donne la hauteur de son contenu et la centre
        /// entre le titre et la rangée des pièces. La rangée des pièces descend quand « Revivre » n'est pas proposé.
        /// </summary>
        void Arrange()
        {
            float y = 252f; // sous le gros chiffre
            if (_best.gameObject.activeSelf) { Ui.Place(_best.rectTransform, 0.5f, 1, 0, -(y + 30), 880, 60); y += 66; }
            if (_chips.gameObject.activeSelf) { y += 8; Ui.Place(_chips, 0.5f, 1, 0, -(y + ChipH * 0.5f), RowW, ChipH); y += ChipH; }
            y += 14;
            _levelY = -(y + 48);
            Ui.Place(_levelRow, 0.5f, 1, 0, _levelY, RowW, 96); y += 96;
            y += 12;
            if (_chestBtn.gameObject.activeSelf) { Ui.Place((RectTransform)_chestBtn.transform, 0.5f, 1, 0, -(y + 68), RowW, 136); y += 136; }
            else { Ui.Place(_chestRow, 0.5f, 1, 0, -(y + 52), RowW, 104); y += 104; }
            if (_heads.gameObject.activeSelf) { y += 24; Ui.Place(_heads, 0.5f, 1, 0, -(y + 115), 880, 230); y += 230; }
            else if (_nextBlock.activeSelf) { y += 12; Ui.Place(_nextRt, 0.5f, 1, 0, -(y + 70), RowW, 140); y += 140; }
            y += 30;

            // Sous la carte : les pièces gagnées (rien du tout plutôt qu'un « +0 »), puis les boutons.
            bool revive = _revive.gameObject.activeSelf, coins = _coinsRt.gameObject.activeSelf, twice = _double.gameObject.activeSelf;
            float coinsY = revive ? CoinsY : ReviveY + 6f;
            Ui.Place(_coinsRt, 0.5f, 0, twice ? -200 : 0, coinsY, 340, 116);
            Ui.Place((RectTransform)_double.transform, 0.5f, 0, 200, coinsY, 340, 132);
            float floor = coins || twice ? coinsY + 58f + 16f : revive ? ReviveY + 70f + 20f : ReplayY + 85f + 24f;

            float height = Safe.rect.height > 100f ? Safe.rect.height : 1920f;
            _arrangedFor = height;
            float free = Mathf.Max(0f, height - floor - TitleBottom - y);
            Ui.Place(_card, 0.5f, 1, 0, -(TitleBottom + free * 0.45f), CardW, y, 0.5f, 1);
        }

        public void Present(RunResult r, RunRewards rewards, EconomyGain gain, bool canRevive, bool reviveFree, Texture card)
        {
            Show();
            _rankTag.gameObject.SetActive(false);
            _scoreLabel.SetActive(true);
            _rankPriority = 0;
            _gain = gain;
            _xpV = gain.XpFractionBefore;
            _xpTo = gain.LevelsGained + gain.XpFractionAfter;
            _xpWait = 0.7f; // petite attente : la carte apparaît, puis la barre se remplit
            _levelCoinsShown = 0;
            _chestOpened = false;
            _levelPunch = _coinsPunch = 0f;
            _levelPopT = -1f;
            _levelPop.gameObject.SetActive(false);
            _level.text = Loc.Format("level", gain.LevelBefore);
            _level.color = Palette.Secondary;
            MetaUi.SetFill(_xpFill, _xpV);
            var brag = App.BragOf(r, rewards);
            _subtitle.text = Loc.Format("game_over", App.Tuning.mascot.mascotName);
            _title.text = Loc.Format("title_label", Brag.Title(brag));
            _title.color = rewards.NewBest ? Palette.Accent : Color.white;
            _score.GetComponent<CountUp>().Run(r.Score);
            var newHeads = new List<HeadDef>(rewards.NewHeads);
            newHeads.AddRange(gain.LevelHeads);
            var newItems = rewards.NewItems ?? new List<AvatarItem>();
            _rays.gameObject.SetActive(rewards.NewBest || newHeads.Count > 0 || newItems.Count > 0);
            int? gap = Brag.PointsFromBest(brag);
            bool anyNew = newHeads.Count > 0 || newItems.Count > 0;
            // Le fait marquant : record, sauvetage de justesse ou record frôlé. Sinon rien (les cases suffisent) ; et
            // quand des objets gagnés prennent la place des cases, le record reste écrit ici.
            string best = Loc.FormatScore(Mathf.Max(rewards.PreviousBest, r.Score));
            _best.text = rewards.NewBest ? Loc.Get("new_best")
                : r.BestSave >= 0.85f ? Loc.Format("near_miss", NearMissTracker.DisplayPercent(r.BestSave))
                : gap.HasValue ? Loc.Format("close_to_best", Loc.FormatScore(gap.Value))
                : anyNew ? Loc.Format("best", best) : "";
            _best.color = rewards.NewBest ? Palette.Primary : anyNew && r.BestSave < 0.85f && !gap.HasValue ? Palette.Soft : Palette.Accent;
            _best.gameObject.SetActive(_best.text.Length > 0);
            _bestPulse.enabled = rewards.NewBest;
            if (!rewards.NewBest) _best.rectTransform.localScale = Vector3.one;
            _chips.gameObject.SetActive(!anyNew);
            _chipValue[0].text = best;
            _chipValue[0].color = rewards.NewBest ? Palette.Accent : Palette.Ink;
            _chipValue[1].text = r.BestChain >= 2 ? "×" + r.BestChain : "–";
            ShowChipWeight(r.MaxValue);
            _xp.text = Loc.Format("xp_gain", gain.Xp);
            // Les pièces du coffre s'ajoutent quand on l'ouvre ; celles des niveaux, quand la barre passe chaque niveau.
            RefreshCoins();
            _double.gameObject.SetActive(gain.Coins >= 10);
            // Le bouton Partager s'anime aux moments dont on a envie de parler : record, sauvetage fou, record frôlé.
            bool worthSharing = rewards.NewBest || r.BestSave >= 0.95f || gap.HasValue;
            _sharePulse.enabled = worthSharing;
            if (!worthSharing) _sharePulse.transform.localScale = Vector3.one;
            _double.interactable = true;

            Ui.Clear(_heads);
            bool any = newHeads.Count > 0 || newItems.Count > 0;
            _heads.gameObject.SetActive(any);
            // Saison : les pièces d'avatar gagnées (objet seul, halo doré, « NOUVEAU »).
            for (int i = 0; i < newItems.Count && i < 3; i++)
            {
                var cell = Ui.Rect("Objet", _heads);
                cell.sizeDelta = new Vector2(250, 230);
                var halo = Ui.Image(cell, Art.SoftDisc, new Color(1f, 0.82f, 0.3f, 0.75f), "Halo");
                Ui.Place(halo.rectTransform, 0.5f, 1, 0, 30, 250, 250, 0.5f, 1);
                halo.raycastTarget = false;
                var icon = Ui.Icon(cell, Art.ItemIcon(newItems[i]) ?? Art.IconSprite(Icon.Star));
                icon.preserveAspect = true;
                Ui.Place(icon.rectTransform, 0.5f, 1, 0, 0, 176, 176, 0.5f, 1);
                var ntag = Ui.Image(cell, Art.Pill, Palette.Primary, "Nouveau", true);
                Ui.Place(ntag.rectTransform, 1, 1, 6, 10, 168, 50, 1, 1);
                ntag.transform.localRotation = Quaternion.Euler(0, 0, -10);
                ntag.gameObject.AddComponent<Pulse>().Amount = 0.08f;
                var nt = Ui.Title(ntag.transform, Loc.Get("new_tag"), 30);
                Ui.Stretch(nt.rectTransform, 8, 0, 8, 3);
                var nm = Ui.Title(cell, newItems[i].Name(Loc.Language), 36);
                Ui.Place(nm.rectTransform, 0.5f, 0, 0, 2, 250, 50, 0.5f, 0);
                cell.gameObject.AddComponent<PopIn>().Delay = 0.4f + i * 0.15f;
            }
            for (int i = 0; i < newHeads.Count && i < 3; i++)
            {
                var cell = Ui.Rect("Tete", _heads);
                cell.sizeDelta = new Vector2(250, 230);
                // Halo doré derrière la tête gagnée.
                var halo = Ui.Image(cell, Art.SoftDisc, new Color(1f, 0.82f, 0.3f, 0.75f), "Halo");
                Ui.Place(halo.rectTransform, 0.5f, 1, 0, 30, 250, 250, 0.5f, 1);
                halo.raycastTarget = false;
                var icon = Ui.Icon(cell, Art.Portrait(newHeads[i]));
                Ui.Place(icon.rectTransform, 0.5f, 1, 0, 0, 176, 176, 0.5f, 1);
                // Étiquette « NOUVEAU ! » : on voit tout de suite que la tête vient d'être débloquée.
                var ntag = Ui.Image(cell, Art.Pill, Palette.Primary, "Nouveau", true);
                Ui.Place(ntag.rectTransform, 1, 1, 6, 10, 168, 50, 1, 1);
                ntag.transform.localRotation = Quaternion.Euler(0, 0, -10);
                ntag.gameObject.AddComponent<Pulse>().Amount = 0.08f;
                var nt = Ui.Title(ntag.transform, Loc.Get("new_head_tag"), 30);
                Ui.Stretch(nt.rectTransform, 8, 0, 8, 3);
                // Le nom posé sous la tête, dans la case (pivot en bas) : il ne déborde plus de la carte.
                var name = Ui.Title(cell, newHeads[i].Name(Loc.Language), 36);
                Ui.Place(name.rectTransform, 0.5f, 0, 0, 2, 250, 50, 0.5f, 0);
                cell.gameObject.AddComponent<PopIn>().Delay = 0.4f + i * 0.15f;
            }

            _nextBlock.SetActive(!any);
            if (!any) ShowNextGoal(r);

            bool free = reviveFree;
            Ui.ButtonLabel(_revive).text = Loc.Get(free ? "revive_free" : "revive");
            _revive.gameObject.SetActive(canRevive);

            // Coffre : cases remplies (le coffre ouvert montre les 3 cases pleines).
            int filled = gain.Chest != null ? Chest.GamesPerChest : gain.ChestProgress;
            for (int i = 0; i < _chestPips.Length; i++)
            {
                _chestPips[i].color = i < filled ? Palette.Accent : new Color(0.45f, 0.5f, 0.6f, 0.45f);
                _chestPips[i].rectTransform.localScale = Vector3.one;
            }
            SetChestRow(gain.Chest != null, false);
            _chestPop = gain.Chest != null ? 1.2f : 0f;

            // Récompenses de la partie : avec un coffre, elles sont listées dans l'écran du coffre. Sans coffre, elles
            // jaillissent une par une dans la carte, après la barre d'XP (aucun bandeau par-dessus l'écran).
            _runRewards.Clear();
            _runRewardIndex = 0;
            _runRewardCoinsShown = 0;
            if (gain.Chest == null)
            {
                if (gain.GoalReached) _runRewards.Add(new KeyValuePair<string, int>(Loc.Get("goal_reached"), gain.GoalCoins));
                if (gain.DailyObjective != null) _runRewards.Add(new KeyValuePair<string, int>(Loc.Get("daily_objective_done"), gain.DailyCoins));
                if (gain.MissionsDone.Count > 0)
                {
                    int mc = 0; foreach (var m in gain.MissionsDone) mc += m.reward;
                    _runRewards.Add(new KeyValuePair<string, int>(gain.MissionsDone.Count > 1 ? Loc.Format("missions_done_n", gain.MissionsDone.Count) : Loc.Get("mission_title"), mc));
                }
                if (gain.MissionsBonus) _runRewards.Add(new KeyValuePair<string, int>(Loc.Get("missions_bonus_done"), gain.BonusCoins));
            }
            _runRewardCoins = 0;
            foreach (var rw in _runRewards) _runRewardCoins += rw.Value;
            RefreshCoins();
            Arrange();
        }

        void SetChestRow(bool waiting, bool opened)
        {
            bool button = waiting && !opened;
            _chestBtn.gameObject.SetActive(button);
            _chestRow.gameObject.SetActive(!button);
            int left = Chest.GamesPerChest - (_gain?.ChestProgress ?? 0);
            _chestText.text = opened ? Loc.Format("chest_opened", Loc.FormatScore(_gain?.Chest?.Coins ?? 0))
                : left <= 1 ? Loc.Get("chest_next_1") : Loc.Format("chest_next_n", left);
        }

        /// <summary>Le coffre vient d'être ouvert : ses pièces rejoignent le total.</summary>
        public void OnChestOpened()
        {
            if (_gain == null) return;
            _chestOpened = true;
            SetChestRow(true, true);
            RefreshCoins();
            Arrange();
        }

        /// <summary>
        /// Pièces gagnées affichées : la partie, les missions et l'objectif tout de suite ; les niveaux au moment où la barre
        /// les passe ; le coffre quand on l'ouvre ; le double quand la vidéo est vue.
        /// </summary>
        void RefreshCoins()
        {
            if (_gain == null) return;
            int total = _gain.Total - _gain.LevelCoins + _levelCoinsShown - (_runRewardCoins - _runRewardCoinsShown)
                - (_chestOpened ? 0 : (_gain.Chest?.Coins ?? 0))
                + (App.CoinsDoubled ? _gain.Coins : 0);
            _coins.text = "+" + Loc.FormatScore(Mathf.Max(0, total));
            // Aucune pièce à gagner sur cette partie : pas de pastille « +0 ». Décidé sur le total final (niveaux et coffre
            // compris), pour que la carte ne bouge pas pendant que la barre d'XP se remplit.
            bool show = _gain.Total > 0;
            if (_coinsRt.gameObject.activeSelf != show) { _coinsRt.gameObject.SetActive(show); if (_arrangedFor > 0f) Arrange(); }
            // Sa place est gardée, mais elle reste invisible tant qu'elle afficherait « +0 » (pièces d'un niveau ou d'un
            // coffre pas encore comptées) : elle apparaît avec les premières pièces.
            _coinsGroup.alpha = total > 0 ? 1f : 0f;
        }

        /// <summary>La barre vient de passer un niveau : récompense visible, son, vibration, pièces au compteur.</summary>
        void OnLevelReached(int level)
        {
            var eco = App.Tuning.economy;
            int coins = Levels.LevelCoins(eco, level);
            _levelCoinsShown = Mathf.Min(_gain.LevelCoins, _levelCoinsShown + coins);
            RefreshCoins();
            _level.text = Loc.Format("level", level);
            _level.color = Palette.Accent;
            _levelPunch = 1f;
            _coinsPunch = 1f;
            ShowPop(Loc.Format("level", level) + "  +" + Loc.FormatScore(coins));
            _xpFillImage.color = Palette.Accent;
            App.PlaySfx(Sfx.Chime, Mathf.Clamp(2 + level - _gain.LevelBefore, 1, 8));
            App.HapticMedium();
        }

        /// <summary>Pastille dorée qui jaillit du bout de la barre et monte en s'effaçant (niveau, objectif, missions).</summary>
        void ShowPop(string text)
        {
            _levelPopText.text = text;
            _levelPopT = 0f;
            _levelPop.gameObject.SetActive(true);
        }

        void TickXp(float dt)
        {
            if (_xpWait > 0f) { _xpWait -= dt; return; }
            // Barre finie : les autres récompenses de la partie, une par une.
            if (_xpV >= _xpTo - 1e-4f && _runRewardIndex < _runRewards.Count)
            {
                var r = _runRewards[_runRewardIndex++];
                _runRewardCoinsShown += r.Value;
                RefreshCoins();
                ShowPop(r.Value > 0 ? r.Key + "  +" + Loc.FormatScore(r.Value) : r.Key);
                _coinsPunch = 1f;
                App.PlaySfx(Sfx.Chime, 4 + _runRewardIndex);
                _xpWait = 1.1f;
                return;
            }
            if (_xpV < _xpTo - 1e-4f)
            {
                // Prochain arrêt : le niveau suivant s'il est atteint pendant cette partie, sinon la fin de la barre.
                float next = Mathf.Floor(_xpV + 1e-4f) + 1f;
                bool toLevel = next <= _xpTo + 1e-4f;
                float stop = toLevel ? next : _xpTo;
                // Un niveau entier se remplit en ~0,8 s (plus vite s'il y en a beaucoup), et ralentit à l'approche de l'arrêt.
                float speed = (App.Profile.settings.reducedMotion ? 2.5f : 1.25f) * (_gain.LevelsGained > 3 ? 1.6f : 1f);
                float left = stop - _xpV;
                _xpV = Mathf.MoveTowards(_xpV, stop, dt * speed * Mathf.Lerp(0.35f, 1f, Mathf.Clamp01(left * 4f)));
                if (toLevel && _xpV >= stop - 1e-4f)
                {
                    _xpV = stop;
                    MetaUi.SetFill(_xpFill, 1f);
                    OnLevelReached(_gain.LevelBefore + (int)Mathf.Round(stop));
                    _xpWait = 0.55f; // le temps de voir la récompense
                    return;
                }
            }
            int whole = Mathf.Min(_gain.LevelsGained, Mathf.FloorToInt(_xpV + 1e-4f));
            float frac = _xpV - whole;
            MetaUi.SetFill(_xpFill, frac);
            if (_levelPunch <= 0f) _level.text = Loc.Format("level", _gain.LevelBefore + whole);
        }

        void TickXpFx(float dt)
        {
            _levelPunch = Mathf.MoveTowards(_levelPunch, 0f, dt * 2.2f);
            _coinsPunch = Mathf.MoveTowards(_coinsPunch, 0f, dt * 2.5f);
            _level.rectTransform.localScale = Vector3.one * (1f + 0.35f * _levelPunch * _levelPunch);
            if (_levelPunch <= 0f && _level.color != Palette.Secondary) _level.color = Palette.Secondary;
            _coinsRt.localScale = Vector3.one * (1f + 0.15f * Mathf.Sin(_coinsPunch * Mathf.PI));
            _xpFillImage.color = Color.Lerp(Palette.Play, Palette.Accent, _levelPunch);
            if (_levelPopT >= 0f)
            {
                _levelPopT += dt;
                float t = _levelPopT / 1.3f;
                float pop = t < 0.15f ? Mathf.Lerp(0.4f, 1.15f, t / 0.15f) : Mathf.Lerp(1.15f, 1f, Mathf.Clamp01((t - 0.15f) * 6f));
                _levelPop.localScale = Vector3.one * pop;
                _levelPop.anchoredPosition = new Vector2(480f, _levelY + 70f + 50f * Mathf.Clamp01(t));
                _levelPopGroup.alpha = t < 0.7f ? 1f : Mathf.Clamp01(1f - (t - 0.7f) / 0.3f);
                if (t >= 1f) { _levelPopT = -1f; _levelPop.gameObject.SetActive(false); }
            }
        }

        /// <summary>Choisit l'objectif le plus proche : la prochaine tête de score, de niveau ou de la boutique.</summary>
        /// <summary>Saison : la prochaine récompense du parcours (pièce exclusive ou pièces) et la barre d'XP du palier.</summary>
        void ShowSeasonGoal()
        {
            var p = App.ProfileAfterRun;
            var next = SeasonPath.Next(p);
            bool claim = SeasonPath.Unclaimed(p) > 0;
            _nextBlock.SetActive(next != null || claim);
            if (next == null && !claim) return;
            var item = next != null && next.Item != null ? AvatarCatalog.Get(next.Item) : null;
            // Un palier attend : cadeau, ligne dorée qui bat doucement, pas de barre (elle était pleine et ne disait rien).
            _nextPortrait.sprite = claim ? Art.IconSprite(Icon.Gift)
                : item != null ? (Art.ItemIcon(item) ?? Art.IconSprite(Icon.Star)) : Art.CoinPile(next.Coins >= 400 ? 6 : 3);
            _nextPortrait.color = claim ? Palette.Accent : Color.white;
            _nextPortrait.preserveAspect = true;
            _nextText.text = claim ? Loc.Get("season_to_claim")
                : Loc.Format("season_next", next.Tier, item != null ? item.Name(Loc.Language) : Loc.Format("wheel_prize_coins", Loc.FormatScore(next.Coins)));
            _nextText.color = claim ? Palette.Accent : Palette.Ink;
            ShowNextBar(!claim, claim ? 1f : SeasonPath.TierFraction(p), Palette.Accent);
            _nextPulse.enabled = claim;
            if (!claim) _nextRt.localScale = Vector3.one;
            _nextArrow.color = claim ? Palette.Play : Palette.Secondary;
        }

        /// <summary>Avec la barre : texte sur une ligne au-dessus. Sans barre : le texte prend toute la hauteur (deux lignes).</summary>
        void ShowNextBar(bool bar, float fill, Color color)
        {
            _nextTrack.SetActive(bar);
            Ui.Place(_nextText.rectTransform, 0, 0.5f, 152, bar ? 28 : 0, 610, bar ? 64 : 116, 0, 0.5f);
            _nextFill.color = color;
            _nextFill.rectTransform.sizeDelta = new Vector2(Mathf.Max(32f, 610f * Mathf.Clamp01(fill)), 0);
        }

        void ShowNextGoal(RunResult r)
        {
            var p = App.Profile;
            if (p.avatarSeason >= 1) { ShowSeasonGoal(); return; }
            int best = Mathf.Max(p.bestScore, r.Score);
            int coins = p.coins + (_gain?.Total ?? 0);
            float bestT = -1f;
            HeadDef goal = null;
            string text = "";

            var next = HeadCatalog.NextScoreHead(p.unlockedHeads);
            if (next != null)
            {
                int prev = 0;
                foreach (var h in HeadCatalog.All)
                    if (h.Unlock == UnlockKind.Score && h.UnlockValue < next.UnlockValue && h.UnlockValue > prev) prev = h.UnlockValue;
                float t = Mathf.Clamp01((best - prev) / (float)Mathf.Max(1, next.UnlockValue - prev));
                bestT = t; goal = next;
                text = Loc.Format("next_head_left", Loc.FormatScore(next.UnlockValue), Loc.FormatScore(best)); // une tête de score se gagne en une seule partie
            }
            var shop = HeadCatalog.SuggestedShopHead(p.unlockedHeads, coins, p.gamesPlayed);
            if (shop != null)
            {
                float t = Mathf.Clamp01(coins / (float)shop.UnlockValue);
                if (t > bestT) { bestT = t; goal = shop; text = coins >= shop.UnlockValue ? Loc.Format("can_buy_head", shop.Name(Loc.Language)) : Loc.Format("next_shop_head", Loc.FormatScore(shop.UnlockValue - coins), shop.Name(Loc.Language)); }
            }
            var lvl = HeadCatalog.NextLevelHead(p.unlockedHeads);
            if (lvl != null && _gain != null)
            {
                float t = Mathf.Clamp01((_gain.LevelAfter - 1 + _gain.XpFractionAfter) / Mathf.Max(1f, lvl.UnlockValue - 1));
                if (t > bestT) { bestT = t; goal = lvl; text = Loc.Format("next_level_head", lvl.UnlockValue); }
            }
            _nextBlock.SetActive(goal != null);
            if (goal == null) return;
            // Tête de la boutique déjà payable : on la montre en couleur, avec un bouton pour aller l'acheter
            // (au lieu d'une barre pleine qui ne disait rien).
            bool affordable = goal.Unlock == UnlockKind.Shop && coins >= goal.UnlockValue;
            _nextPortrait.sprite = affordable ? Art.Portrait(goal) : Art.Locked(goal);
            _nextPortrait.color = Color.white;
            _nextText.text = text;
            _nextText.color = Palette.Ink;
            ShowNextBar(!affordable, bestT, goal.Unlock == UnlockKind.Shop ? Palette.Accent : goal.Unlock == UnlockKind.Level ? Palette.Play : Palette.Primary);
            _nextPulse.enabled = false;
            _nextRt.localScale = Vector3.one;
        }

        public override void Tick(float dt)
        {
            if (_gain == null) return;
            if (Mathf.Abs(Safe.rect.height - _arrangedFor) > 1f && Safe.rect.height > 100f) Arrange();
            TickXp(dt);
            TickXpFx(dt);
            if (_chestBtn != null && _chestBtn.gameObject.activeSelf && !App.Profile.settings.reducedMotion)
            {
                float now = Time.unscaledTime, shake = Mathf.Repeat(now, 1.3f) < 0.45f ? 1f : 0f;
                _chestBtnIcon.localEulerAngles = new Vector3(0, 0, Mathf.Sin(now * 30f) * 7f * shake);
                _chestBtnIcon.localScale = Vector3.one * (1f + 0.06f * shake * Mathf.Abs(Mathf.Sin(now * 15f)));
            }
            if (_chestPop > 0f)
            {
                // Le coffre sautille quand il s'ouvre.
                _chestPop -= dt;
                float b = Mathf.Abs(Mathf.Sin(_chestPop * 9f)) * Mathf.Clamp01(_chestPop) * 0.3f;
                _chestIcon.localScale = Vector3.one * (1f + b);
                if (_chestPop <= 0f) _chestIcon.localScale = Vector3.one;
            }
        }

        public void OnDoubled()
        {
            _double.interactable = false;
            _double.gameObject.SetActive(false);
            RefreshCoins();
            Arrange();
            if (_gain != null)
            {
                ShowPop(Loc.Get("coins_doubled") + "  +" + Loc.FormatScore(_gain.Coins));
                _coinsPunch = 1f;
                App.PlaySfx(Sfx.Chime, 6);
            }
        }

        public void HideRevive() { _revive.gameObject.SetActive(false); if (_gain != null) Arrange(); }

        /// <summary>
        /// Place au classement après l'envoi du score (quelques instants après l'écran de fin). Le plus parlant
        /// l'emporte : places gagnées au mondial, puis au classement du jour, puis la simple place.
        /// </summary>
        public void ShowRank(bool world, int rank, int previous)
        {
            if (rank <= 0) return;
            int gained = previous > 0 ? previous - rank : 0;
            int priority = (gained > 0 ? 4 : previous == 0 ? 2 : 1) + (world ? 1 : 0);
            if (priority <= _rankPriority) return;
            _rankPriority = priority;
            string where = Loc.Format(world ? "go_rank_world" : "go_rank_daily", Loc.Rank(rank));
            _rankText.text = gained > 0 ? Loc.Format("go_rank_up", Loc.FormatScore(gained)) + " · " + where
                : previous == 0 ? Loc.Get("go_rank_new") + " · " + where : where;
            _rankBg.color = gained > 0 ? Palette.Play : world ? Palette.Purple : Palette.Secondary;
            float w = Mathf.Clamp(_rankText.preferredWidth + 110f, 360f, 700f);
            _rankTag.sizeDelta = new Vector2(w, 70);
            _rankTag.gameObject.SetActive(true);
            _scoreLabel.SetActive(false); // le gros chiffre suffit : la pastille prend la place du mot « SCORE »
            var pop = _rankTag.GetComponent<PopIn>();
            if (pop == null) pop = _rankTag.gameObject.AddComponent<PopIn>();
            pop.enabled = false; pop.enabled = true;
            if (gained > 0) { App.PlaySfx(Sfx.Chime, 12, 0.7f); App.HapticLight(); }
        }
    }

    // ===================================================================== Collection

    public sealed class CollectionScreen : UiScreen
    {
        // Organisation : en haut la tête portée (grande, avec sa rareté) et la progression ; puis des onglets par
        // famille de têtes ; dans chaque onglet, une grille triée par difficulté, la prochaine à gagner signalée.
        RectTransform _col, _area;
        Text _count, _coins, _wornName, _wornRarity;
        Image _wornPortrait, _wornHalo, _wornChip;
        UiSwitch _random;
        RectTransform _progressFill;
        string _tab = "sec_score";
        readonly Dictionary<string, Button> _tabs = new Dictionary<string, Button>();
        readonly Dictionary<string, Text> _tabCounts = new Dictionary<string, Text>();
        readonly Dictionary<string, (GameObject go, Text text)> _tabNews = new Dictionary<string, (GameObject, Text)>();
        // Portraits pas encore en mémoire : ils apparaissent au fur et à mesure, sans bloquer l'ouverture du menu.
        readonly List<(Image image, HeadDef head, bool locked)> _pending = new List<(Image, HeadDef, bool)>();

        static readonly string[] Tabs = { "sec_score", "sec_level", "sec_shop", "sec_special", "sec_premium" };

        public static Color RarityColor(Rarity r) =>
            r == Rarity.Common ? ArtCache.Hex("#8D99AE") : r == Rarity.Rare ? ArtCache.Hex("#4A9BFF") : r == Rarity.Epic ? ArtCache.Hex("#A66CFF") : ArtCache.Hex("#FFB627");

        static bool InTab(string tab, HeadDef h)
        {
            switch (tab)
            {
                case "sec_score": return h.Unlock == UnlockKind.Score || h.Unlock == UnlockKind.Default;
                case "sec_level": return h.Unlock == UnlockKind.Level;
                case "sec_shop": return h.Unlock == UnlockKind.Shop;
                // Les têtes de partenaires (offertes avec un code) sont rangées avec les Légendes.
                case "sec_special": return h.IsSpecial && h.Unlock != UnlockKind.Code;
                default: return h.Unlock == UnlockKind.Premium || h.Unlock == UnlockKind.Code;
            }
        }

        /// <summary>Tête rangée dans cet onglet et visible pour ce joueur (tête de partenaire : seulement une fois le code entré).</summary>
        static bool Shown(string tab, HeadDef h, Profile p) => InTab(tab, h) && HeadCatalog.IsVisible(h, p.unlockedHeads);

        protected override void Build()
        {
            BackButton(App.GoHome);
            var header = Header(Loc.Get("heads"));
            header.rectTransform.anchoredPosition = new Vector2(-70, header.rectTransform.anchoredPosition.y);
            header.rectTransform.sizeDelta = new Vector2(440, header.rectTransform.sizeDelta.y);
            _coins = MetaUi.CoinPill(Safe, Art, out var crt, 46, () => App.ShowShop("collection"));
            Ui.Place(crt, 1, 1, -36, -60, 270, 104, 1, 1);

            // Tête portée.
            var hero = Ui.Card(Safe, "TetePortee");
            Ui.Place(hero.rectTransform, 0.5f, 1, 0, -236, 1008, 280, 0.5f, 1);
            _wornHalo = Ui.Image(hero.transform, Art.SoftDisc, Color.white, "Halo");
            Ui.Place(_wornHalo.rectTransform, 0, 0.5f, 10, 0, 280, 280, 0, 0.5f);
            _wornPortrait = Ui.Icon(hero.transform, null, "Portrait");
            Ui.Place(_wornPortrait.rectTransform, 0, 0.5f, 40, 0, 220, 220, 0, 0.5f);
            var label = Ui.Label(hero.transform, Loc.Get("worn_head"), 38, Palette.Soft, TextAnchor.MiddleLeft);
            Ui.Place(label.rectTransform, 0, 1, 300, -48, 420, 50, 0, 0.5f);
            _wornName = Ui.Title(hero.transform, "", 62, Color.white);
            Ui.Place(_wornName.rectTransform, 0, 1, 300, -104, 440, 76, 0, 0.5f);
            _wornName.alignment = TextAnchor.MiddleLeft;
            _wornChip = Ui.Image(hero.transform, Art.Pill, Color.white, "Rarete", true);
            Ui.Place(_wornChip.rectTransform, 0, 1, 300, -164, 230, 56, 0, 0.5f);
            _wornRarity = Ui.Title(_wornChip.transform, "", 36);
            Ui.Stretch(_wornRarity.rectTransform, 12, 0, 12, 4);
            // Tête au hasard : un interrupteur en haut à droite de la carte.
            var rnd = Ui.Label(hero.transform, Loc.Get("random_head"), 36, Palette.Soft, TextAnchor.MiddleRight);
            Ui.Place(rnd.rectTransform, 1, 1, -36, -46, 230, 48, 1, 0.5f);
            _random = UiSwitch.Create(hero.transform, Art, App.Profile.randomHead);
            Ui.Place((RectTransform)_random.transform, 1, 1, -36, -112, 140, 78, 1, 0.5f);
            var swImg = _random.GetComponent<Image>();
            swImg.raycastTarget = true;
            _random.gameObject.AddComponent<Button>().onClick.AddListener(() => { Ui.Click?.Invoke(); App.SetRandomHead(!App.Profile.randomHead); });
            // Progression de la collection.
            _count = Ui.Title(hero.transform, "", 44, Palette.Accent);
            Ui.Place(_count.rectTransform, 1, 0, -36, 92, 280, 60, 1, 0.5f);
            _count.alignment = TextAnchor.MiddleRight;
            _progressFill = MetaUi.Bar(hero.transform, Art, Palette.Accent, "Progression");
            Ui.Place((RectTransform)_progressFill.parent, 1, 0, -36, 44, 400, 30, 1, 0.5f);

            // Onglets : une famille de têtes à la fois (moins long à parcourir, et on voit ce qui reste dans chacune).
            var bar = Ui.Glass(Safe, "Onglets");
            Ui.Place(bar.rectTransform, 0.5f, 1, 0, -536, 1008, 128, 0.5f, 1);
            for (int i = 0; i < Tabs.Length; i++)
            {
                string tab = Tabs[i];
                var b = Ui.Button(bar.transform, Loc.Get(tab), Palette.Dark, () => { _tab = tab; Refresh(); }, null, 36, "Onglet");
                Ui.Place((RectTransform)b.transform, 0, 0.5f, 10 + i * 198, 4, 196, 112, 0, 0.5f);
                _tabs[tab] = b;
                var cnt = Ui.Label(b.transform, "", 30, ArtCache.Hex("#D8E9FF"));
                Ui.Place(cnt.rectTransform, 0.5f, 0, 0, 22, 180, 34, 0.5f, 0);
                _tabCounts[tab] = cnt;
                // Pastille rouge : têtes de cet onglet gagnées mais pas encore vues.
                var nb = MetaUi.Badge(b.transform, Art, out var nbGo);
                Ui.Place((RectTransform)nbGo.transform, 1, 1, 14, 14, 50, 50, 1, 1);
                var nd = nbGo.GetComponent<Image>(); nd.sprite = Art.Circle; nd.type = Image.Type.Simple;
                Ui.Ring(nd, Color.white, 3.5f);
                nb.fontSize = Mathf.RoundToInt(30 * Ui.TextScale);
                Ui.Stretch(nb.rectTransform, -4, -2, -4, 3);
                nbGo.SetActive(false);
                _tabNews[tab] = (nbGo, nb);
                // Le libellé de l'onglet remonte pour laisser la place au compte.
                var lbl = Ui.ButtonLabel(b);
                if (lbl != null) lbl.transform.parent.GetComponent<RectTransform>().offsetMin = new Vector2(18, 46);
            }

            _area = Ui.Rect("Zone", Safe);
            Ui.Stretch(_area, 24, 680, 24, 20);
            _col = Ui.Scroll(_area, out _);
            Ui.Column(_col, 10);
            _col.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(0, 0, 0, 40);
            Ui.ClearOfFade(_col.GetComponent<VerticalLayoutGroup>());
        }

        /// <summary>
        /// En tête de la liste : la planche portée et un bouton « Planches » vers la boutique. Beaucoup de joueurs ne
        /// savaient pas qu'on pouvait changer de planche (elles étaient seulement au milieu de la boutique).
        /// </summary>
        void PlankCard(Profile p)
        {
            var skin = PlankCatalog.Get(p.selectedPlank);
            var card = Ui.Card(_col, "TaPlanche");
            Ui.Size(card, 150);
            var img = Ui.Icon(card.transform, MetaUi.PlankPreview(Art, skin), "Planche");
            img.preserveAspect = true;
            Ui.Place(img.rectTransform, 0, 0.5f, 30, 0, 300, 80, 0, 0.5f);
            img.rectTransform.localRotation = Quaternion.Euler(0, 0, 5f);
            var label = Ui.Label(card.transform, Loc.Format("gift_item_plank", skin.Name(Loc.Language)), 44, Palette.Ink, TextAnchor.MiddleLeft);
            label.fontStyle = FontStyle.Bold;
            Ui.Place(label.rectTransform, 0, 0.5f, 350, 0, 330, 70, 0, 0.5f);
            var b = Ui.Button(card.transform, Loc.Get("heads_planks"), Palette.Secondary, App.ShowPlanks, Icon.Bag, 42, "Planches");
            Ui.Place((RectTransform)b.transform, 1, 0.5f, -20, 0, 270, 116, 1, 0.5f);
        }

        /// <summary>Ouvre la collection sur un onglet (« sec_shop » : les têtes de la boutique).</summary>
        public void SetTab(string tab) { if (System.Array.IndexOf(Tabs, tab) >= 0) _tab = tab; }

        /// <summary>À l'ouverture : directement sur l'onglet qui contient des têtes nouvelles, s'il y en a.</summary>
        public void OpenOnNews()
        {
            var p = App.Profile;
            if (HeadNews.Count(p, h => InTab(_tab, h)) > 0) return;
            foreach (var tab in Tabs)
                if (HeadNews.Count(p, h => InTab(tab, h)) > 0) { _tab = tab; return; }
        }

        // Têtes nouvelles montrées pendant cette visite (étiquette « NOUVEAU ! » jusqu'à la fermeture du menu).
        readonly HashSet<int> _shownNew = new HashSet<int>();

        public override void Hide() { base.Hide(); _shownNew.Clear(); }

        public override void Refresh()
        {
            var p = App.Profile;
            Ui.Clear(_col);
            _pending.Clear();
            _coins.text = Loc.FormatScore(p.coins);

            var worn = AvatarCatalog.MyHead(p);
            var rarity = HeadCatalog.RarityOf(worn);
            _wornPortrait.sprite = Art.Portrait(worn);
            _wornName.text = worn.Name(Loc.Language);
            var rc = RarityColor(rarity);
            _wornHalo.color = new Color(rc.r, rc.g, rc.b, 0.45f);
            _wornChip.color = rc;
            _wornRarity.text = Loc.Get("rarity_" + rarity);
            if (_random != null && _random.On != p.randomHead) _random.On = p.randomHead;
            // Les têtes de partenaires pas encore débloquées (code promo) ne sont ni montrées ni comptées.
            int visible = HeadCatalog.VisibleCount(p.unlockedHeads);
            _count.text = Loc.Format("collection_short", p.unlockedHeads.Count, visible);
            MetaUi.SetFill(_progressFill, p.unlockedHeads.Count / (float)Mathf.Max(1, visible));

            foreach (var tab in Tabs)
            {
                int total = 0, owned = 0;
                foreach (var h in HeadCatalog.All) if (Shown(tab, h, p)) { total++; if (p.unlockedHeads.Contains(h.Id)) owned++; }
                _tabs[tab].GetComponent<Image>().color = tab == _tab ? Palette.Primary : Palette.Dark;
                _tabCounts[tab].text = owned + "/" + total;
                int fresh = HeadNews.Count(p, h => InTab(tab, h));
                var (newGo, newText) = _tabNews[tab];
                newGo.SetActive(fresh > 0 && tab != _tab);
                newText.text = fresh > 9 ? "9+" : fresh.ToString();
            }

            PlankCard(p);

            var heads = new List<HeadDef>();
            foreach (var h in HeadCatalog.All) if (Shown(_tab, h, p)) heads.Add(h);
            // Tri par difficulté (les têtes premium gardent l'ordre du catalogue).
            if (_tab != "sec_premium" && _tab != "sec_special") heads.Sort((a, b) => a.UnlockValue.CompareTo(b.UnlockValue));
            HeadDef next = null;
            if (_tab == "sec_score" || _tab == "sec_level" || _tab == "sec_shop")
                foreach (var h in heads) if (!p.unlockedHeads.Contains(h.Id)) { next = h; break; }

            var gridRt = Ui.Rect("Grille", _col);
            int rows = (heads.Count + 2) / 3;
            Ui.Size(gridRt, rows * 438 + 10);
            var grid = gridRt.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(326, 420);
            grid.spacing = new Vector2(14, 18);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 3;
            grid.childAlignment = TextAnchor.UpperCenter;
            // Les têtes nouvelles de l'onglet affiché sont vues maintenant (elles gardent « NOUVEAU ! » pendant cette visite).
            foreach (var h in heads) if (HeadNews.IsNew(p, h.Id)) _shownNew.Add(h.Id);
            foreach (var h in heads) Cell(gridRt, h, h == next);
            var seen = new List<int>();
            foreach (var h in heads) seen.Add(h.Id);
            if (HeadNews.MarkSeen(p, seen)) App.SaveProfileNow();

            // Les portraits qui manquent : dessinés tout de suite en arrière-plan, en priorité.
            var urgent = new List<KeyValuePair<string, Func<Raster>>>();
            foreach (var (_, head, locked) in _pending) if (!Art.PortraitReady(head, locked)) urgent.Add(ArtCache.PortraitJob(head, locked));
            if (urgent.Count > 0) Art.PrepareInBackground(urgent, true);
        }

        public override void Tick(float dt)
        {
            // Au plus 2 portraits chargés par image (et 1 seul s'il faut le dessiner) : le menu reste fluide.
            int budget = 2;
            for (int i = 0; i < _pending.Count && budget > 0;)
            {
                var (image, head, locked) = _pending[i];
                if (image == null) { _pending.RemoveAt(i); continue; }
                bool ready = Art.PortraitReady(head, locked);
                if (!ready && Art.Preparing) { i++; continue; } // encore en préparation en arrière-plan : on attend
                image.sprite = locked ? Art.Locked(head) : Art.Portrait(head);
                image.color = Color.white;
                _pending.RemoveAt(i);
                budget -= ready ? 1 : 2;
            }
        }

        void Cell(Transform parent, HeadDef h, bool isNext)
        {
            var p = App.Profile;
            bool owned = p.unlockedHeads.Contains(h.Id);
            bool worn = p.selectedHead == h.Id;
            bool buyable = !owned && h.Unlock == UnlockKind.Shop;
            bool affordable = buyable && p.coins >= h.UnlockValue;
            var rarity = HeadCatalog.RarityOf(h);
            var rc = RarityColor(rarity);
            var cell = Ui.Card(parent, "Tete" + h.Id);
            Ui.Surface(cell, worn ? Palette.Highlight : (Color?)null);
            if (!worn && !owned && !affordable) cell.color = new Color(0.72f, 0.72f, 0.84f, 1f);
            cell.raycastTarget = true;
            var b = cell.gameObject.AddComponent<Button>();
            b.onClick.AddListener(() => { Ui.Click?.Invoke(); if (owned) App.SelectHead(h.Id); else App.TapLockedHead(h); });
            cell.gameObject.AddComponent<PressScale>();

            // Bandeau et halo à la couleur de la rareté.
            var band = Ui.Image(cell.transform, Art.Pill, rc, "Rarete", true);
            Ui.Place(band.rectTransform, 0.5f, 1, 0, -16, 240, 12, 0.5f, 1);
            var halo = Ui.Image(cell.transform, Art.SoftDisc, new Color(rc.r, rc.g, rc.b, owned ? 0.42f : 0.18f), "Halo");
            Ui.Place(halo.rectTransform, 0.5f, 1, 0, -18, 250, 250, 0.5f, 1);
            if (rarity == Rarity.Legendary && owned) halo.gameObject.AddComponent<Pulse>().Amount = 0.05f;

            // Les têtes à acheter se montrent en couleur : c'est ce qui donne envie.
            // Légendes et têtes de partenaires : en couleur avec leur nom (on voit ce qu'on peut obtenir).
            bool showcase = h.Unlock == UnlockKind.Premium || h.Unlock == UnlockKind.Code;
            bool locked = !(owned || buyable || showcase);
            var icon = Ui.Icon(cell.transform, Art.PortraitIfLoaded(h, locked));
            if (icon.sprite == null)
            {
                icon.sprite = Art.SoftDisc;
                icon.color = Palette.Placeholder;
                _pending.Add((icon, h, locked));
            }
            // Portrait un peu plus petit qu'avant (236) : le nom, la rareté et la condition ont leur place dessous.
            Ui.Place(icon.rectTransform, 0.5f, 1, 0, -24, 206, 206, 0.5f, 1);
            if (locked)
            {
                var lockIcon = Ui.Icon(cell.transform, Art.IconSprite(Icon.Lock));
                Ui.Place(lockIcon.rectTransform, 0.5f, 1, 0, -127, 80, 80);
            }
            if (affordable || isNext) icon.gameObject.AddComponent<Pulse>().Amount = 0.04f;
            if (_shownNew.Contains(h.Id) && !worn)
            {
                // Tête gagnée que le joueur découvre : étiquette dorée qui pulse.
                var ntag = Ui.Image(cell.transform, Art.Pill, Palette.Accent, "Nouveau", true);
                Ui.Place(ntag.rectTransform, 0, 1, 6, -6, 190, 58, 0, 1);
                ntag.transform.localRotation = Quaternion.Euler(0, 0, 8);
                ntag.gameObject.AddComponent<Pulse>().Amount = 0.08f;
                var nt = Ui.Title(ntag.transform, Loc.Get("new_head_tag"), 34);
                Ui.Stretch(nt.rectTransform, 10, 0, 10, 4);
            }
            if (worn || isNext)
            {
                var tag = Ui.Image(cell.transform, Art.Pill, worn ? Palette.Primary : Palette.Play, "Etiquette", true);
                Ui.Place(tag.rectTransform, 1, 1, -6, -6, 176, 58, 1, 1);
                tag.transform.localRotation = Quaternion.Euler(0, 0, -8);
                var tt = Ui.Title(tag.transform, Loc.Get(worn ? "equipped" : "next_head"), 34);
                Ui.Stretch(tt.rectTransform, 10, 0, 10, 4);
            }

            bool showName = owned || buyable || showcase || isNext;
            // Trois lignes sous le portrait, sans se chevaucher : nom, rareté, puis condition (deux lignes possibles).
            var name = Ui.Label(cell.transform, showName ? h.Name(Loc.Language) : "???", 40, Palette.Ink);
            Ui.Place(name.rectTransform, 0.5f, 0, 0, 158, 300, 50);
            var rl = Ui.Label(cell.transform, Loc.Get("rarity_" + rarity), 28, rc);
            Ui.Place(rl.rectTransform, 0.5f, 0, 0, 116, 300, 34);
            if (buyable)
            {
                var price = Ui.Rect("Prix", cell.transform);
                Ui.Place(price, 0.5f, 0, 0, 58, 300, 56);
                var hl = price.gameObject.AddComponent<HorizontalLayoutGroup>();
                hl.childAlignment = TextAnchor.MiddleCenter; hl.spacing = 6; hl.childControlWidth = hl.childControlHeight = true; hl.childForceExpandWidth = false;
                var coin = Ui.Icon(price, Art.IconSprite(Icon.Coin));
                coin.color = Palette.Accent;
                Ui.Size(coin, 48, 48);
                var pt = Ui.Label(price, Loc.FormatScore(h.UnlockValue), 42, affordable ? Palette.Play : Palette.Soft);
                pt.horizontalOverflow = HorizontalWrapMode.Overflow;
                return;
            }
            string sub = owned ? "" : Loc.UnlockText(h);
            // « Avoir un ami réciproque », « Jackpot de la roue » : sur deux lignes dans la carte plutôt que d'en déborder.
            var cond = Ui.Label(cell.transform, sub, 30, Palette.Soft);
            Ui.Place(cond.rectTransform, 0.5f, 0, 0, 58, 296, 76);
            cond.horizontalOverflow = HorizontalWrapMode.Wrap;
            cond.lineSpacing = 0.9f;
        }
    }

    // ===================================================================== Classement

    public sealed class LeaderboardScreen : UiScreen
    {
        string _board = Boards.World;
        RectTransform _list, _area, _meBar;
        Text _status, _meRank, _meName, _meScore;
        Image _meFace;
        Button _pseudo;
        GameObject _friendButtons;
        Button _myCode;
        readonly Dictionary<string, (Image bg, Text label)> _tabs = new Dictionary<string, (Image, Text)>();
        readonly List<(Image image, HeadDef head)> _pending = new List<(Image, HeadDef)>();
        int _request;

        const string Friends = "friends", League = "league";

        // Balayer de côté : Monde, Jour, Amis (la Ligue a son propre écran, elle s'ouvre par son onglet).
        static readonly string[] SwipeBoards = { Boards.World, Boards.Daily, Friends };
        public override bool SwipeTabs => true;
        public override bool Swipe(int dir)
        {
            int i = Array.IndexOf(SwipeBoards, _board), to = Mathf.Clamp(i + dir, 0, SwipeBoards.Length - 1);
            if (i < 0 || to == i) return false;
            _board = SwipeBoards[to];
            _cascade = true;
            Refresh();
            return true;
        }
        static readonly Color Night = ArtCache.Hex("#17124F"), NightSoft = ArtCache.Hex("#241B6B");
        static readonly Color Gold = ArtCache.Hex("#FFC93C"), Silver = ArtCache.Hex("#C9D3E3"), Bronze = ArtCache.Hex("#E08A4F");

        bool _cascade;

        protected override void Build()
        {
            Ambient();
            BackButton(App.GoHome);
            Header(Loc.Get("leaderboard"));
            // Onglets (direction premium) : une barre bleu nuit, l'onglet choisi en pastille bleue. « Ligue » ouvre la
            // ligue de la semaine ; Monde, Jour et Amis changent la liste.
            var bar = Ui.Image(Safe, Art.Pill, Night, "Onglets", true);
            Ui.Place(bar.rectTransform, 0.5f, 1, 0, -270, 1010, 120);
            var tabs = new[] { (League, "league_title"), (Boards.World, "lb_world"), (Boards.Daily, "lb_daily"), (Friends, "lb_friends") };
            for (int i = 0; i < tabs.Length; i++)
            {
                string board = tabs[i].Item1;
                var bg = Ui.Image(bar.transform, Art.Pill, Palette.Secondary, "Onglet", true);
                Ui.Place(bg.rectTransform, 0, 0.5f, 10 + i * 248, 0, 246, 100, 0, 0.5f);
                bg.raycastTarget = true;
                var b = bg.gameObject.AddComponent<Button>();
                var nav = b.navigation; nav.mode = Navigation.Mode.None; b.navigation = nav;
                b.transition = Selectable.Transition.None;
                b.onClick.AddListener(() =>
                {
                    Ui.Click?.Invoke();
                    if (board == League) { App.OpenLeague(); return; }
                    _board = board; _cascade = true; Refresh();
                });
                bg.gameObject.AddComponent<PressScale>();
                var label = Ui.Title(bg.transform, Loc.Get(tabs[i].Item2), 40);
                Ui.Stretch(label.rectTransform, 8, 2, 8, 0);
                _tabs[board] = (bg, label);
            }
            _status = Ui.Title(Safe, "", 44);
            Ui.Place(_status.rectTransform, 0.5f, 1, 0, -480, 920, 200); // assez haut pour un message sur trois lignes
            _status.resizeTextForBestFit = true; _status.resizeTextMinSize = 36; _status.resizeTextMaxSize = 44;
            MetaUi.LoadingRing(Safe, Art, _status, 0, -640);

            _area = Ui.Rect("Liste", Safe);
            Ui.Stretch(_area, 36, 350, 36, 345);
            _list = Ui.Scroll(_area, out _);
            Ui.Column(_list, 14);

            // Ta place, toujours visible en bas (classements mondial et du jour).
            var me = Ui.Image(Safe, Art.Panel, Palette.Secondary, "MaPlace", true);
            _meBar = me.rectTransform;
            Ui.Place(_meBar, 0.5f, 0, 0, 265, 1008, 136);
            // Le rang dans une pastille rouge à gauche, centrée dans le bloc ; « Ta place » au-dessus du pseudo.
            var rankPill = Ui.Image(me.transform, Art.Pill, Night, "Rang", true);
            Ui.Place(rankPill.rectTransform, 0, 0.5f, 22, 0, 160, 92, 0, 0.5f);
            _meRank = Ui.Title(rankPill.transform, "", 50, Color.white);
            Ui.Stretch(_meRank.rectTransform, 12, 2, 12, 0);
            _meFace = Ui.Icon(me.transform, null, "Tete");
            Ui.Place(_meFace.rectTransform, 0, 0.5f, 196, 0, 106, 106, 0, 0.5f);
            var meTag = Ui.Plain(Ui.Label(me.transform, Loc.Get("lb_your_place"), 30, Color.white, TextAnchor.MiddleLeft));
            Ui.Place(meTag.rectTransform, 0, 1, 316, -12, 380, 36, 0, 1);
            _meName = Ui.Plain(Ui.Label(me.transform, "", 46, Palette.Ink, TextAnchor.MiddleLeft));
            Ui.Place(_meName.rectTransform, 0, 0.5f, 316, -16, 390, 70, 0, 0.5f);
            _meScore = Ui.Plain(Ui.Label(me.transform, "", 52, Palette.Ink, TextAnchor.MiddleRight));
            Ui.Place(_meScore.rectTransform, 1, 0.5f, -34, 0, 260, 90, 1, 0.5f);

            // Amis : partager son code, ajouter celui d'un ami.
            var fb = Ui.Rect("BoutonsAmis", Safe);
            _friendButtons = fb.gameObject;
            Ui.Place(fb, 0.5f, 0, 0, 265, 1000, 140);
            var share = Ui.Button(fb, Loc.Get("friend_code_btn"), Palette.Purple, App.ShareFriendCode, Icon.Share, 44, "MonCode");
            _myCode = share;
            Ui.Place((RectTransform)share.transform, 0.5f, 0.5f, -250, 0, 480, 130);
            var add = Ui.Button(fb, Loc.Get("friend_add"), Palette.Play, App.AskFriendCode, Icon.Plus, 44, "Ajouter");
            Ui.Place((RectTransform)add.transform, 0.5f, 0.5f, 250, 0, 480, 130);

            _pseudo = Ui.Button(Safe, "...", Palette.Secondary, App.AskPseudo, Icon.Face, 48, "Pseudo");
            Ui.Place((RectTransform)_pseudo.transform, 0.5f, 0, 0, 100, 760, 140);
        }

        public override void Tick(float dt)
        {
            // Portraits chargés au fur et à mesure (jamais 50 dessins d'un coup à l'ouverture).
            Art.LoadPortraits(_pending);
        }

        /// <summary>
        /// Dernière page chargée de chaque onglet (et ses joueurs « autour de toi ») : en changeant d'onglet, la liste
        /// s'affiche tout de suite, puis se met à jour en arrière-plan seulement si quelque chose a changé (retour de
        /// Thomas : un chargement à chaque passage Monde / Jour / Amis).
        /// </summary>
        sealed class CachedPage
        {
            public LeaderboardPage Page;
            public List<LeaderboardEntry> Around;
            public string Signature;
        }

        readonly Dictionary<string, CachedPage> _cache = new Dictionary<string, CachedPage>();
        bool _prefetching;

        /// <summary>Résumé d'une page : sert à savoir si la page fraîche est différente de celle affichée.</summary>
        static string Signature(LeaderboardPage page)
        {
            var sb = new System.Text.StringBuilder();
            foreach (var e in page.Entries) sb.Append(e.PlayerId).Append(':').Append(e.Rank).Append(':').Append(e.Score).Append(':').Append(e.Head).Append(':').Append(e.Avatar).Append(':').Append(e.Name).Append('|');
            if (page.Me != null) sb.Append("me:").Append(page.Me.Rank).Append(':').Append(page.Me.Score);
            return sb.ToString();
        }

        public override async void Refresh()
        {
            if (Opening) _cascade = true;
            foreach (var kv in _tabs)
            {
                bool on = kv.Key == _board;
                kv.Value.bg.color = on ? Palette.Secondary : new Color(1, 1, 1, 0f);
                kv.Value.label.color = on ? Color.white : ArtCache.Hex("#D8E9FF");
            }
            var pl = Ui.ButtonLabel(_pseudo);
            if (pl != null) pl.text = string.IsNullOrEmpty(App.Profile.pseudo) ? Loc.Get("pseudo_title") : App.Profile.pseudo;
            string board = _board;
            bool friends = board == Friends;
            _friendButtons.SetActive(friends);
            // Le code court s'affiche sur le bouton : on peut le lire à voix haute à un ami.
            var codeLabel = Ui.ButtonLabel(_myCode);
            if (codeLabel != null)
                codeLabel.text = string.IsNullOrEmpty(App.Profile.friendCode) ? Loc.Get("friend_code_btn")
                    : Loc.Format("friend_code_short", FriendCode.FormatShort(App.Profile.friendCode));
            int request = ++_request;

            var service = App.Leaderboard.Service;
            if (!service.IsOnline)
            {
                ClearList();
                _status.text = Loc.Get(friends ? "friend_offline" : "lb_offline");
                int best = board == Boards.Daily ? (App.Profile.daily.bestDate == App.TodayKey ? App.Profile.daily.bestScoreToday : 0) : App.Profile.bestScore;
                if (best > 0 && !friends) Row(0, App.Profile.pseudo, best, AvatarCatalog.MyHead(App.Profile), true);
                return;
            }

            // Onglet déjà vu : affiché tout de suite, sans « Chargement… ».
            _cache.TryGetValue(board, out var cached);
            if (cached != null) Render(cached, friends, request);
            else
            {
                ClearList();
                _status.text = Loc.Get("lb_loading");
            }
            // Les scores pas encore envoyés partent d'abord : le classement affiché est à jour.
            await App.Leaderboard.FlushAsync(App.TodayKey);
            if (request != _request || !Visible) return;
            LeaderboardPage page;
            if (friends)
            {
                // Seulement les amis confirmés : une demande envoyée n'y entre qu'une fois acceptée (1.5).
                var confirmed = Friendship.ConfirmedFriends(App.Profile);
                if (confirmed.Count == 0)
                {
                    _cache.Remove(Friends);
                    ClearList();
                    bool requests = App.PendingFriends.Count > 0 || Friendship.SentRequests(App.Profile).Count > 0;
                    _status.text = requests ? "" : Loc.Get("friends_empty");
                    RequestRows();
                    Prefetch();
                    return;
                }
                page = await service.GetFriendsAsync(Boards.World, confirmed);
            }
            else page = await service.GetTopAsync(board, PageSize);
            if (request != _request || !Visible) return;
            if (page == null || !page.Online)
            {
                // Réseau raté : on garde la liste déjà affichée ; sinon, comme avant (liste vide et son message).
                if (cached == null) Render(new CachedPage { Page = page ?? new LeaderboardPage() }, friends, request);
                return;
            }
            string signature = Signature(page);
            if (cached == null || cached.Signature != signature)
            {
                var fresh = new CachedPage { Page = page, Signature = signature };
                _cache[board] = fresh;
                Render(fresh, friends, request);
            }
            Prefetch();
        }

        void ClearList()
        {
            Ui.Stretch(_area, 36, 350, 36, 345);
            Ui.Clear(_list);
            _pending.Clear();
            _meBar.gameObject.SetActive(false);
            _around = null;
            _more = null;
        }

        /// <summary>
        /// Les autres onglets sont chargés en arrière-plan, une fois, pendant qu'on regarde le premier : même le premier
        /// passage à un autre onglet est immédiat.
        /// </summary>
        async void Prefetch()
        {
            App.PrefetchLeague(); // l'onglet Ligue s'ouvrira sans attente
            if (_prefetching) return;
            _prefetching = true;
            try
            {
                var service = App.Leaderboard.Service;
                foreach (var board in new[] { Boards.World, Boards.Daily, Friends })
                {
                    if (_cache.ContainsKey(board) || !service.IsOnline || !Visible) continue;
                    LeaderboardPage page;
                    if (board == Friends)
                    {
                        var confirmed = Friendship.ConfirmedFriends(App.Profile);
                        if (confirmed.Count == 0) continue;
                        page = await service.GetFriendsAsync(Boards.World, confirmed);
                    }
                    else page = await service.GetTopAsync(board, PageSize);
                    if (page != null && page.Online && !_cache.ContainsKey(board))
                        _cache[board] = new CachedPage { Page = page, Signature = Signature(page) };
                }
            }
            catch (Exception e) { Debug.LogWarning("[Bascule] Classement (préchargement) : " + e.Message); }
            finally { _prefetching = false; }
        }

        /// <summary>Affiche une page (podium, lignes, « Voir plus », « Autour de toi », ta place) à la place de la liste.</summary>
        void Render(CachedPage data, bool friends, int request)
        {
            ClearList();
            var page = data.Page;
            // Joueurs bloqués ou signalés : masqués (le rang des autres ne change pas). Pseudos filtrés à l'affichage.
            var shown = new List<LeaderboardEntry>();
            foreach (var e in page.Entries)
            {
                if (!e.IsMe && Moderation.IsBlocked(App.Profile, e.PlayerId)) continue;
                if (!e.IsMe) e.Name = PseudoFilter.Display(e.Name, Loc.Get("lb_player"));
                if (friends && !string.IsNullOrEmpty(e.PlayerId)) App.FriendHeads[e.PlayerId] = e.Head;
                shown.Add(e);
            }
            _status.text = shown.Count == 0 ? Loc.Get(friends ? "friends_empty" : _board == Boards.Daily ? "lb_daily_empty" : "lb_empty") : "";
            if (friends) RequestRows();
            // Podium des trois premiers, puis les autres en lignes.
            int podium = shown.Count >= 2 ? Mathf.Min(3, shown.Count) : 0;
            if (podium > 0) Podium(shown.GetRange(0, podium), friends);
            for (int i = podium; i < shown.Count; i++)
            {
                var e = shown[i];
                Row(e.Rank, e.Name, e.Score, App.HeadOf(e), e.IsMe, e.PlayerId, friends);
            }
            _loaded = page.Entries.Count;
            _lastRank = page.Entries.Count > 0 ? page.Entries[page.Entries.Count - 1].Rank : 0;
            // Mondial et du jour : 50 joueurs à la fois, « Voir plus » pour les suivants (jusqu'à 500).
            if (!friends && page.Entries.Count >= PageSize) AddMoreButton();
            // Plus loin que les joueurs affichés : les joueurs juste devant et juste derrière soi.
            if (!friends && page.Me != null && page.Me.Rank > _lastRank && _lastRank > 0) AddAroundMe(request, data);
            // À l'ouverture et au changement d'onglet : le podium puis les lignes arrivent en cascade.
            if (_cascade && shown.Count > 0) { _cascade = false; Juice.Cascade(_list, 0, 0.05f, 9); }
            // Ta place (mondial et du jour) : en bas, toujours visible, même hors des 50 premiers.
            if (!friends)
            {
                var me = shown.Find(e => e.IsMe) ?? page.Me;
                _meBar.gameObject.SetActive(true);
                if (me != null && me.Rank > 0)
                {
                    _meRank.text = Loc.Rank(me.Rank);
                    _meScore.text = Loc.FormatScore(me.Score);
                }
                else { _meRank.text = "–"; _meScore.text = ""; }
                _meName.text = me != null ? (string.IsNullOrEmpty(App.Profile.pseudo) ? Loc.Get("lb_you") : App.Profile.pseudo) : Loc.Get("lb_not_ranked");
                _meFace.sprite = Art.Portrait(AvatarCatalog.MyHead(App.Profile));
            }
        }

        /// <summary>Demandes d'ami en attente, en haut de l'onglet Amis : portrait, pseudo, Accepter (vert) et Refuser.</summary>
        void RequestRows()
        {
            SentRows();
            var pending = App.PendingFriends;
            if (pending.Count == 0) return;
            var title = Ui.Title(_list, Loc.Format("freq_section", pending.Count), 46, Palette.Accent);
            title.alignment = TextAnchor.LowerLeft;
            Ui.Size(title, 84);
            foreach (var pid in pending.ToArray())
            {
                string id = pid, who = App.RequestName(pid);
                int head = App.RequestHead(pid);
                var row = Ui.Card(_list, "Demande");
                Ui.Surface(row, ArtCache.Hex("#A8407E"));
                Ui.Size(row, 150);
                var icon = Ui.Icon(row.transform, Art.PortraitIfLoaded(HeadCatalog.Get(head), false));
                if (icon.sprite == null) { icon.sprite = Art.SoftDisc; icon.color = Palette.Placeholder; _pending.Add((icon, HeadCatalog.Get(head))); }
                Ui.Place(icon.rectTransform, 0, 0.5f, 26, 0, 124, 124, 0, 0.5f);
                var n = Ui.Plain(Ui.Label(row.transform, who, 46, Palette.Ink, TextAnchor.MiddleLeft));
                Ui.Place(n.rectTransform, 0, 0.5f, 170, 20, 480, 64, 0, 0.5f);
                var w = Ui.Plain(Ui.Label(row.transform, Loc.Get("profile_wants"), 32, Palette.Soft, TextAnchor.MiddleLeft));
                Ui.Place(w.rectTransform, 0, 0.5f, 170, -34, 480, 44, 0, 0.5f);
                var yes = Ui.Button(row.transform, "", Palette.Play, () => App.AcceptFriendRequest(id), Icon.Check, 40, "Accepter");
                Ui.Place((RectTransform)yes.transform, 1, 0.5f, -150, 0, 120, 112, 1, 0.5f);
                var no = Ui.Button(row.transform, "", Palette.Secondary, () => App.DeclineFriendRequest(id), Icon.Close, 40, "Refuser");
                Ui.Place((RectTransform)no.transform, 1, 0.5f, -18, 0, 120, 112, 1, 0.5f);
            }
        }

        /// <summary>Demandes que j'ai envoyées, en attente : une ligne discrète chacune, avec « Annuler ».</summary>
        void SentRows()
        {
            var sent = Friendship.SentRequests(App.Profile);
            sent.RemoveAll(id => Moderation.IsBlocked(App.Profile, id));
            if (sent.Count == 0) return;
            var title = Ui.Title(_list, Loc.Format("freq_sent_section", sent.Count), 40, ArtCache.Hex("#BFE0FF"));
            title.alignment = TextAnchor.LowerLeft;
            Ui.Size(title, 76);
            foreach (var pid in sent.ToArray())
            {
                string id = pid, who = App.RequestName(pid);
                int head = App.RequestHead(pid);
                var row = Ui.Card(_list, "DemandeEnvoyee");
                Ui.Size(row, 130);
                var icon = Ui.Icon(row.transform, Art.PortraitIfLoaded(HeadCatalog.Get(head), false));
                if (icon.sprite == null) { icon.sprite = Art.SoftDisc; icon.color = Palette.Placeholder; _pending.Add((icon, HeadCatalog.Get(head))); }
                Ui.Place(icon.rectTransform, 0, 0.5f, 26, 0, 104, 104, 0, 0.5f);
                var n = Ui.Plain(Ui.Label(row.transform, who, 42, Palette.Ink, TextAnchor.MiddleLeft));
                Ui.Place(n.rectTransform, 0, 0.5f, 150, 18, 480, 56, 0, 0.5f);
                var w = Ui.Plain(Ui.Label(row.transform, Loc.Get("freq_sent_wait"), 30, Palette.Soft, TextAnchor.MiddleLeft));
                Ui.Place(w.rectTransform, 0, 0.5f, 150, -30, 480, 40, 0, 0.5f);
                var cancel = Ui.Button(row.transform, Loc.Get("freq_cancel"), Palette.Muted, () => App.CancelFriendRequest(id), null, 36, "Annuler");
                Ui.Place((RectTransform)cancel.transform, 1, 0.5f, -18, 0, 230, 100, 1, 0.5f);
            }
        }

        const int PageSize = 50, MaxLoaded = 500;
        int _loaded, _lastRank;
        Button _more;
        RectTransform _around;

        void AddMoreButton()
        {
            if (_loaded >= MaxLoaded) return;
            _more = Ui.Button(_list, Loc.Get("lb_more"), Palette.Secondary, LoadMore, Icon.Plus, 44, "VoirPlus");
            Ui.Size(_more, 120);
            // Le bouton reste juste après le dernier joueur chargé, avant « Autour de toi ».
            if (_around != null) _more.transform.SetSiblingIndex(_around.GetSiblingIndex());
        }

        async void LoadMore()
        {
            if (_more == null) return;
            int request = _request;
            _more.interactable = false;
            int index = _more.transform.GetSiblingIndex();
            var page = await App.Leaderboard.Service.GetTopAsync(_board, PageSize, _loaded);
            if (request != _request || !Visible || _more == null) return;
            Destroy(_more.gameObject);
            _more = null;
            foreach (var e in page.Entries)
            {
                if (!e.IsMe && Moderation.IsBlocked(App.Profile, e.PlayerId)) continue;
                string name = e.IsMe ? e.Name : PseudoFilter.Display(e.Name, Loc.Get("lb_player"));
                var row = Row(e.Rank, name, e.Score, App.HeadOf(e), e.IsMe, e.PlayerId);
                row.SetSiblingIndex(index++);
            }
            _loaded += page.Entries.Count;
            if (page.Entries.Count > 0) _lastRank = page.Entries[page.Entries.Count - 1].Rank;
            // Ta place est maintenant dans la liste : « Autour de toi » ne sert plus.
            if (_around != null && page.Entries.Exists(e => e.IsMe)) { Destroy(_around.gameObject); _around = null; }
            if (page.Entries.Count >= PageSize) AddMoreButton();
        }

        async void AddAroundMe(int request, CachedPage data)
        {
            // Déjà chargés avec cette page : affichés tout de suite.
            var around = data.Around;
            if (around == null)
            {
                around = await App.Leaderboard.Service.GetAroundMeAsync(_board, 3);
                if (data.Page.Online) data.Around = around;
            }
            if (request != _request || !Visible || around.Count == 0) return;
            // Une colonne dans la liste : la colonne de la liste lit sa hauteur préférée (pas de ContentSizeFitter ici).
            _around = Ui.Rect("AutourDeToi", _list);
            Ui.Column(_around, 14);
            var title = Ui.Title(_around, Loc.Get("lb_around"), 46, Palette.Accent);
            title.alignment = TextAnchor.LowerLeft;
            Ui.Size(title, 90);
            foreach (var e in around)
            {
                if (e.Rank <= _lastRank || (!e.IsMe && Moderation.IsBlocked(App.Profile, e.PlayerId))) continue;
                string name = e.IsMe ? e.Name : PseudoFilter.Display(e.Name, Loc.Get("lb_player"));
                var row = Row(e.Rank, name, e.Score, App.HeadOf(e), e.IsMe, e.PlayerId);
                row.SetParent(_around, false);
            }
        }

        static void Destroy(GameObject go) => UnityEngine.Object.Destroy(go);

        /// <summary>
        /// Podium : le 1er au centre (plus haut, couronne), le 2e à gauche, le 3e à droite. Socles or, argent et
        /// bronze avec le pseudo et le score ; le portrait posé dessus, sa place dans une pastille.
        /// </summary>
        void Podium(List<LeaderboardEntry> top, bool friends)
        {
            var holder = Ui.Rect("Podium", _list);
            Ui.Size(holder, 590);
            float[] xs = { 0f, -330f, 330f };
            float[] heights = { 250f, 200f, 170f };
            Color[] medals = { Gold, Silver, Bronze };
            // Le 1er est dessiné en dernier : sa couronne et son portrait passent devant.
            foreach (int i in new[] { 1, 2, 0 })
            {
                if (i >= top.Count) continue;
                var e = top[i];
                float x = xs[i], h = heights[i], size = i == 0 ? 230f : 190f;
                var block = Ui.Image(holder, Art.Panel, medals[i], "Socle", true);
                Ui.Place(block.rectTransform, 0.5f, 0, x, 0, 312, h, 0.5f, 0);
                var name = Ui.Title(block.transform, string.IsNullOrEmpty(e.Name) ? "-" : e.Name, 40, e.IsMe ? Palette.Accent : Color.white);
                Ui.Place(name.rectTransform, 0.5f, 1, 0, -54, 290, 56);
                var score = Ui.Title(block.transform, e.Score > 0 ? Loc.FormatScore(e.Score) : "–", 40, ArtCache.Hex("#FFF5D6"));
                Ui.Place(score.rectTransform, 0.5f, 1, 0, -112, 290, 54);

                var ring = Ui.Image(holder, Art.Circle, e.IsMe ? Palette.Primary : medals[i], "Cercle");
                Ui.Place(ring.rectTransform, 0.5f, 0, x, h + size * 0.5f - 14, size, size);
                var inner = Ui.Image(ring.transform, Art.Circle, NightSoft, "Fond");
                Ui.Place(inner.rectTransform, 0.5f, 0.5f, 0, 0, size - 18, size - 18);
                var podiumHead = App.HeadOf(e);
                var face = Ui.Icon(ring.transform, Art.PortraitIfLoaded(podiumHead, false), "Tete");
                Ui.Place(face.rectTransform, 0.5f, 0.5f, 0, 2, size - 24, size - 24);
                if (face.sprite == null) { face.sprite = Art.SoftDisc; face.color = Palette.Placeholder; _pending.Add((face, podiumHead)); }
                var badge = Ui.Image(ring.transform, Art.Circle, medals[i], "Place");
                Ui.Place(badge.rectTransform, 1, 0, -18, 18, 76, 76);
                var badgeRim = Ui.Image(badge.transform, Art.Ring, Color.white, "Bord");
                Ui.Stretch(badgeRim.rectTransform);
                var num = Ui.Title(badge.transform, (i + 1).ToString(), 44);
                Ui.Stretch(num.rectTransform, 0, 0, 0, 4);
                if (i == 0)
                {
                    var crown = Ui.Icon(holder, Art.IconSprite(Icon.Crown), "Couronne");
                    crown.color = Gold;
                    Ui.Place(crown.rectTransform, 0.5f, 0, x, h + size + 25, 130, 104); // dessin recentré dans son image (1.5) : +5
                    crown.gameObject.AddComponent<Rock>().Angle = 6f;
                }
                // Toucher un joueur du podium : défier un ami, ou signaler / bloquer.
                if (!e.IsMe && !string.IsNullOrEmpty(e.PlayerId))
                {
                    string id = e.PlayerId, who = e.Name;
                    ring.raycastTarget = true;
                    var b = ring.gameObject.AddComponent<Button>();
                    int pHead = e.Head, pRank = friends ? 0 : e.Rank, pScore = e.Score;
                    b.onClick.AddListener(() => { Ui.Click?.Invoke(); App.ShowPlayerProfile(id, who, pHead, pRank, pScore, _board == Boards.Daily, podiumHead); });
                    ring.gameObject.AddComponent<PressScale>();
                }
            }
        }

        RectTransform Row(int rank, string name, int score, HeadDef head, bool me, string playerId = null, bool friend = false)
        {
            bool report = !me && !string.IsNullOrEmpty(playerId);
            bool challenge = friend && report && App.DuelAvailable;
            var row = Ui.Card(_list, "Ligne");
            Ui.Surface(row, me ? Palette.Secondary : (Color?)null);
            Ui.Size(row, 140);
            var medal = rank >= 1 && rank <= 3;
            if (medal)
            {
                var disc = Ui.Image(row.transform, Art.Circle, new[] { Gold, Silver, Bronze }[rank - 1], "Medaille");
                Ui.Place(disc.rectTransform, 0, 0.5f, 34, 0, 90, 90, 0, 0.5f);
                var num = Ui.Title(disc.transform, rank.ToString(), 50);
                Ui.Stretch(num.rectTransform, 0, 0, 0, 4);
            }
            else
            {
                var r = Ui.Title(row.transform, rank > 0 ? rank.ToString() : "-", 50, me ? Color.white : ArtCache.Hex("#C9CCF5"));
                Ui.Place(r.rectTransform, 0, 0.5f, 24, 0, 116, 110, 0, 0.5f);
                r.horizontalOverflow = HorizontalWrapMode.Overflow;
            }
            // Portrait dans un médaillon cerclé d'or, comme sur la maquette.
            var frame = Ui.Image(row.transform, Art.Circle, Gold, "Medaillon");
            Ui.Place(frame.rectTransform, 0, 0.5f, 146, 0, 120, 120, 0, 0.5f);
            var frameIn = Ui.Image(frame.transform, Art.Circle, NightSoft, "Fond");
            Ui.Place(frameIn.rectTransform, 0.5f, 0.5f, 0, 0, 108, 108);
            var icon = Ui.Icon(row.transform, Art.PortraitIfLoaded(head, false));
            if (icon.sprite == null) { icon.sprite = Art.SoftDisc; icon.color = Palette.Placeholder; _pending.Add((icon, head)); }
            Ui.Place(icon.rectTransform, 0, 0.5f, 152, 1, 108, 108, 0, 0.5f);
            float nameW = challenge ? 300 : report ? 330 : 400;
            var n = Ui.Plain(Ui.Label(row.transform, string.IsNullOrEmpty(name) ? "-" : name, 46, Palette.Ink, TextAnchor.MiddleLeft));
            Ui.Place(n.rectTransform, 0, 0.5f, 286, 0, nameW, 100, 0, 0.5f);
            var s = Ui.Plain(Ui.Label(row.transform, score > 0 ? Loc.FormatScore(score) : "–", 50, Palette.Ink, TextAnchor.MiddleRight)); // ami sans score : « – »
            Ui.Place(s.rectTransform, 1, 0.5f, challenge ? -150 : -36, 0, 220, 100, 1, 0.5f);
            string id = playerId, who = name;
            if (report)
            {
                // Toute la ligne se touche : profil du joueur (ajouter en ami, défier, signaler, bloquer).
                int pRank = friend ? 0 : rank;
                row.raycastTarget = true;
                var open = row.gameObject.AddComponent<Button>();
                open.transition = Selectable.Transition.None;
                open.onClick.AddListener(() => { Ui.Click?.Invoke(); App.ShowPlayerProfile(id, who, 0, pRank, score, _board == Boards.Daily, head); });
            }
            if (challenge)
            {
                // Ami : défi en un geste (épées) ; le drapeau reste dans le menu du joueur (appui sur le portrait).
                var duel = Ui.Button(row.transform, "", Palette.Play, () => App.ChallengeFriend(id, who), Icon.Swords, 40, "Defier");
                Ui.Place((RectTransform)duel.transform, 1, 0.5f, -18, 0, 116, 108, 1, 0.5f);
            }
            else if (report)
            {
                // Pseudo choquant : petit drapeau discret pour le signaler ou bloquer le joueur (App Store, règle 1.2).
                // Le dessin est petit, la zone touchable reste grande (88 × 100).
                var hit = Ui.Rect("Signaler", row.transform);
                Ui.Place(hit, 1, 0.5f, -264, 0, 88, 100, 1, 0.5f);
                var hitImg = hit.gameObject.AddComponent<Image>();
                hitImg.color = new Color(0, 0, 0, 0);
                hit.gameObject.AddComponent<Button>().onClick.AddListener(() => App.ShowPlayerProfile(id, who, 0, friend ? 0 : rank, score, _board == Boards.Daily, head));
                var flag = Ui.Icon(hit, Art.IconSprite(Icon.Flag), "Drapeau");
                Ui.Place(flag.rectTransform, 0.5f, 0.5f, 0, 0, 54, 54);
                flag.color = new Color(1f, 1f, 1f, 0.55f);
                flag.raycastTarget = false;
            }
            return row.rectTransform;
        }
    }

    // ===================================================================== Réglages

    public sealed class SettingsScreen : UiScreen
    {
        // Réglages rangés en sections (cartes crème) : une pastille d'icône colorée, un libellé, et à droite un
        // interrupteur, un choix de taille ou une flèche. Les outils de prototype ne sont visibles que dans l'éditeur
        // et les versions de développement.
        RectTransform _col;
        const float RowH = 128f, Pad = 18f;

        protected override void Build()
        {
            Ambient(null, 10);
            BackButton(App.GoHome);
            Header(Loc.Get("settings"));
            var area = Ui.Rect("Zone", Safe);
            Ui.Stretch(area, 44, 240, 44, 20);
            _col = Ui.Scroll(area, out _);
            Ui.Column(_col, 14);
            // Un peu d'air de chaque côté : le contour des titres de section alignés à gauche n'est plus coupé.
            _col.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(12, 12, 4, 40);
            Ui.ClearOfFade(_col.GetComponent<VerticalLayoutGroup>());
        }

        public override void Refresh()
        {
            Ui.Clear(_col);
            var s = App.Profile.settings;

            var sound = Section(Loc.Get("sec_sound"), 3);
            SwitchRow(sound, 0, Icon.Sound, Palette.Secondary, Loc.Get("sound"), s.sound, v => { s.sound = v; App.ApplySettings(false); });
            SwitchRow(sound, 1, Icon.Star, Palette.Purple, Loc.Get("music"), s.music, v => { s.music = v; App.ApplySettings(false); });
            SwitchRow(sound, 2, Icon.Vibrate, Palette.Success, Loc.Get("vibration"), s.vibration, v => { s.vibration = v; App.ApplySettings(false); });

            bool hfps = App.HighFrameRateAvailable;
            var display = Section(Loc.Get("sec_display"), hfps ? 4 : 3);
            TextSizeRow(display, 0, s);
            SwitchRow(display, 1, Icon.Play, Palette.Accent, Loc.Get("reduced_motion"), s.reducedMotion, v => { s.reducedMotion = v; App.ApplySettings(false); });
            SwitchRow(display, 2, Icon.Film, Palette.Primary, Loc.Get("creator_mode"), s.creatorMode, v =>
            {
                s.creatorMode = v;
                App.ApplySettings(false);
                if (v) App.Reward(Icon.Film, Palette.Purple, Loc.Get("creator_mode"), Loc.Get("creator_hint"), 0);
            });
            if (hfps) SwitchRow(display, 3, Icon.Flame, Palette.Secondary, Loc.Get("high_fps"), s.highFrameRate, v => { s.highFrameRate = v; App.ApplySettings(false); });

            if (App.NotificationsSupported)
            {
                var notif = Section(Loc.Get("sec_notif"), 1);
                SwitchRow(notif, 0, Icon.Bell, Palette.Accent, Loc.Get(App.DuelPushAvailable ? "notifications_duel" : "notifications"), s.notifications, v => App.SetNotifications(v));
            }

            bool removeAds = !App.Profile.adsRemoved;
            var account = Section(Loc.Get("sec_account"), removeAds ? 5 : 4);
            int r = 0;
            LinkRow(account, r++, Icon.Star, Palette.Success, Loc.Get("stats"), App.ShowStats);
            LinkRow(account, r++, Icon.Bag, Palette.Primary, Loc.Get("shop"), () => App.ShowShop("reglages"));
            // Code d'un partenaire (BDE, créateur) : il offre une tête (Core/Promo.cs).
            LinkRow(account, r++, Icon.Gift, Palette.Accent, Loc.Get("promo_row"), App.AskPromoCode);
            if (removeAds) LinkRow(account, r++, Icon.Film, Palette.Purple, Loc.Get("remove_ads"), App.BuyRemoveAds);
            LinkRow(account, r++, Icon.Replay, Palette.Dark, Loc.Get("restore"), App.RestorePurchases);

            bool online = App.Leaderboard.Service.IsOnline;
            bool blocked = App.Profile.blocked.Count > 0;
            var help = Section(Loc.Get("sec_help"), (online ? 6 : 5) + (blocked ? 1 : 0));
            int h = 0;
            // Noter le jeu à tout moment : ouvre directement la page « Écrire un avis » de l'App Store (ou Google Play).
            LinkRow(help, h++, Icon.Star, Palette.Accent, Loc.Get("rate_row"), App.RateFromSettings);
            LinkRow(help, h++, Icon.Bell, Palette.Secondary, Loc.Get("support"), App.OpenSupport);
            LinkRow(help, h++, Icon.Lock, Palette.Dark, Loc.Get("privacy"), App.OpenPrivacy);
            // Pubs personnalisées : le choix du premier lancement, modifiable à tout moment (RGPD).
            bool adult = !PrivacyRules.IsMinor(App.Profile, GameApp.CurrentYear);
            SwitchRow(help, h++, Icon.Film, Palette.Purple, Loc.Get(adult ? "ads_personal" : "ads_personal_minor"),
                PrivacyRules.Personalized(App.Profile, GameApp.CurrentYear), v => App.SetAdChoice(v ? AdChoice.Personalized : AdChoice.Standard, Refresh));
            // Statistiques anonymes (docs/STATISTIQUES.md) : allumées par défaut, coupables à tout moment.
            SwitchRow(help, h++, Icon.Target, Palette.Success, Loc.Get("stats_anonymous"), !s.statsOff, v => { PlayStats.SetEnabled(App.Profile, v); App.SaveProfileNow(); });
            if (blocked) LinkRow(help, h++, Icon.Face, Palette.Secondary, Loc.Get("mod_unblock_all"), App.UnblockAll);
            if (online) LinkRow(help, h++, Icon.Close, Palette.Primary, Loc.Get("delete_data"), App.AskDeleteOnlineData, true);

            // Outils de test : jamais dans la version publiée.
            if (Application.isEditor || Debug.isDebugBuild)
            {
                var proto = Section(Loc.Get("proto"), 4);
                string dir = s.tiltDirectionOverride == 0 ? Loc.Get("tilt_file") : s.tiltDirectionOverride > 0 ? Loc.Get("tilt_natural") : Loc.Get("tilt_inverse");
                LinkRow(proto, 0, Icon.Swords, Palette.Primary, $"{Loc.Get("tilt_dir")} : {dir}", () =>
                {
                    s.tiltDirectionOverride = s.tiltDirectionOverride == 0 ? 1 : s.tiltDirectionOverride > 0 ? -1 : 0;
                    App.ApplySettings(false);
                    Refresh();
                });
                LinkRow(proto, 1, Icon.Gear, Palette.Dark, Loc.Get("reload_tuning"), App.ReloadTuning);
                LinkRow(proto, 2, Icon.Coin, Palette.Accent, Loc.Get("debug_coins"), App.DebugAddCoins);
                LinkRow(proto, 3, Icon.Calendar, Palette.Accent, Loc.Get("debug_newday"), App.DebugNextDay);
            }

            var foot = Ui.Label(_col, Loc.Format("version", Application.version) + "  ·  " + Loc.Get("publisher"), 40, ArtCache.Hex("#BFE0FF"));
            foot.raycastTarget = true;
            foot.gameObject.AddComponent<Button>().onClick.AddListener(App.OnVersionTapped);
            Ui.Size(foot, 90);
            // Version lue sur l'App Store : la preuve, sur le téléphone, que la vérification de mise à jour fonctionne.
            if (App.StoreVersion.Length > 0)
            {
                var store = Ui.Label(_col, Loc.Format("version_store", App.StoreVersion), 34, new Color(0.75f, 0.88f, 1f, 0.75f));
                Ui.Size(store, 56);
            }
        }

        /// <summary>Titre de section puis carte crème de <paramref name="rows"/> lignes.</summary>
        RectTransform Section(string title, int rows)
        {
            var t = Ui.Title(_col, title, 44, Palette.Accent);
            t.alignment = TextAnchor.LowerLeft;
            Ui.Size(t, 78);
            var card = Ui.Card(_col, "Section");
            Ui.Size(card, rows * RowH + Pad * 2);
            return card.rectTransform;
        }

        RectTransform Row(RectTransform card, int index, Icon icon, Color color, string label, Action onTap, bool danger = false)
        {
            var row = Ui.Rect("Ligne", card);
            row.anchorMin = new Vector2(0, 1); row.anchorMax = new Vector2(1, 1); row.pivot = new Vector2(0.5f, 1);
            row.sizeDelta = new Vector2(-Pad * 2 - 24, RowH);
            row.anchoredPosition = new Vector2(0, -Pad - index * RowH);
            if (index > 0)
            {
                var line = Ui.Image(row, null, Palette.Divider, "Separation");
                line.rectTransform.anchorMin = new Vector2(0, 1); line.rectTransform.anchorMax = new Vector2(1, 1);
                line.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                line.rectTransform.sizeDelta = new Vector2(-126, 3);
                line.rectTransform.anchoredPosition = new Vector2(63, 0);
            }
            var disc = Ui.Image(row, Art.Circle, color, "Pastille");
            Ui.Place(disc.rectTransform, 0, 0.5f, 6, 0, 92, 92, 0, 0.5f);
            var ic = Ui.Icon(disc.transform, Art.IconSprite(icon), "Icone");
            Ui.Place(ic.rectTransform, 0.5f, 0.5f, 0, 0, 58, 58);
            // Rouge clair : le rouge vif ne se lisait pas sur le panneau bleu nuit.
            var text = Ui.Label(row, label, 44, danger ? ArtCache.Hex("#FF9A9E") : Palette.Ink, TextAnchor.MiddleLeft, "Libelle");
            text.rectTransform.anchorMin = new Vector2(0, 0); text.rectTransform.anchorMax = new Vector2(1, 1);
            text.rectTransform.offsetMin = new Vector2(124, 0); text.rectTransform.offsetMax = new Vector2(-190, 0);
            text.resizeTextForBestFit = true; text.resizeTextMinSize = 32; text.resizeTextMaxSize = text.fontSize;
            text.horizontalOverflow = HorizontalWrapMode.Wrap; text.verticalOverflow = VerticalWrapMode.Truncate;
            if (onTap != null)
            {
                var hit = row.gameObject.AddComponent<Image>();
                hit.color = new Color(1, 1, 1, 0);
                var b = row.gameObject.AddComponent<Button>();
                b.transition = Selectable.Transition.None;
                b.onClick.AddListener(() => { Ui.Click?.Invoke(); onTap(); });
                // La ligne réagit au doigt, comme un bouton.
                row.gameObject.AddComponent<PressScale>().Depth = 0.97f;
            }
            return row;
        }

        void SwitchRow(RectTransform card, int index, Icon icon, Color color, string label, bool value, Action<bool> set)
        {
            UiSwitch sw = null;
            var row = Row(card, index, icon, color, label, () => { sw.On = !sw.On; set(sw.On); Ui.Sound?.Invoke(Sfx.Toggle); });
            sw = UiSwitch.Create(row, Art, value);
            Ui.Place((RectTransform)sw.transform, 1, 0.5f, 0, 0, 150, 84, 1, 0.5f);
        }

        void LinkRow(RectTransform card, int index, Icon icon, Color color, string label, Action onTap, bool danger = false)
        {
            var row = Row(card, index, icon, color, label, onTap, danger);
            // Flèche à l'intérieur de la ligne, à 48 px du bord de la carte (jamais sur sa bordure).
            var arrow = Ui.Icon(row, Art.IconSprite(Icon.Back), "Fleche");
            arrow.color = new Color(0.55f, 0.6f, 0.68f, 0.9f);
            Ui.Place(arrow.rectTransform, 1, 0.5f, -46, 0, 44, 44, 1, 0.5f);
            arrow.rectTransform.localRotation = Quaternion.Euler(0, 0, 180f);
        }

        /// <summary>Taille du texte : trois « A » de plus en plus grands, celui choisi en bleu.</summary>
        void TextSizeRow(RectTransform card, int index, Settings s)
        {
            var row = Row(card, index, Icon.Star, Palette.Secondary, Loc.Get("text_size"), null);
            var label = row.Find("Libelle") as RectTransform;
            label.offsetMax = new Vector2(-330, 0);
            float[] scales = { 1f, 1.25f, 1.5f };
            int[] sizes = { 34, 42, 50 };
            for (int i = 0; i < 3; i++)
            {
                float sc = scales[i];
                bool on = Mathf.Abs(s.textScale - sc) < 0.05f;
                var b = Ui.Image(row, Art.Pill, on ? Palette.Secondary : Palette.Idle, "Taille", true);
                Ui.Place(b.rectTransform, 1, 0.5f, -(2 - i) * 104, 0, 96, 84, 1, 0.5f);
                b.raycastTarget = true;
                var t = Ui.Label(b.transform, "A", 44, on ? Color.white : Palette.Ink);
                t.fontSize = Mathf.RoundToInt(sizes[i] * Ui.TextScale);
                Ui.Stretch(t.rectTransform, 0, 0, 0, 4);
                if (on) Ui.Outlined(t, 3f);
                var btn = b.gameObject.AddComponent<Button>();
                btn.transition = Selectable.Transition.None;
                btn.onClick.AddListener(() =>
                {
                    Ui.Click?.Invoke();
                    if (Mathf.Abs(s.textScale - sc) < 0.05f) return;
                    s.textScale = sc;
                    App.ApplySettings(true);
                });
                b.gameObject.AddComponent<PressScale>();
            }
        }
    }

    // ===================================================================== Fenêtres

    /// <summary>Demande un texte (pseudo, code de duel).</summary>
    public sealed class PromptScreen : UiScreen
    {
        Text _title, _note;
        Image _card;
        InputField _input;
        Action<string> _ok;

        protected override void Build()
        {
            var card = Ui.Card(Safe, "Fenetre");
            _card = card;
            Ui.Place(card.rectTransform, 0.5f, 0.66f, 0, 0, 940, 720);
            card.gameObject.AddComponent<PopIn>();
            _title = Ui.Label(card.transform, "", 56, Palette.Ink);
            Ui.Place(_title.rectTransform, 0.5f, 1, 0, -110, 860, 140);
            // Règles (pseudo) : sous le titre ; la fenêtre s'agrandit seulement quand il y en a.
            _note = Ui.Label(card.transform, "", 44, Palette.Soft);
            Ui.Place(_note.rectTransform, 0.5f, 1, 0, -255, 860, 170);

            var field = Ui.Image(card.transform, Art.Pill, Color.white, "Champ", true);
            field.raycastTarget = true;
            Ui.Place(field.rectTransform, 0.5f, 0.5f, 0, 30, 800, 150);
            var text = Ui.Label(field.transform, "", 60, Palette.InkDark, TextAnchor.MiddleCenter);
            Ui.Stretch(text.rectTransform, 50, 10, 50, 10);
            var placeholder = Ui.Label(field.transform, "...", 60, Palette.Muted, TextAnchor.MiddleCenter);
            Ui.Stretch(placeholder.rectTransform, 50, 10, 50, 10);
            _input = field.gameObject.AddComponent<InputField>();
            _input.textComponent = text;
            _input.placeholder = placeholder;
            _input.characterLimit = 16;
            _input.lineType = InputField.LineType.SingleLine;
            // iPhone : pas de barre de saisie noire au-dessus du clavier ; on écrit directement dans le champ du jeu.
            _input.shouldHideMobileInput = true;
            // Curseur bien visible et sélection colorée (sinon on ne voit pas où l'on écrit).
            _input.customCaretColor = true;
            _input.caretColor = Palette.InkDark;
            _input.caretWidth = 4;
            _input.caretBlinkRate = 1.2f;
            _input.selectionColor = new Color(0.29f, 0.61f, 1f, 0.35f);

            var ok = Ui.Button(card.transform, Loc.Get("pseudo_ok"), Palette.Play, () => { var v = _input.text; Hide(); _ok?.Invoke(v); }, Icon.Check, 54);
            Ui.Place((RectTransform)ok.transform, 0.5f, 0, 205, 120, 390, 150);
            var skip = Ui.Button(card.transform, Loc.Get("pseudo_skip"), Palette.Muted, Hide, Icon.Close, 50);
            Ui.Place((RectTransform)skip.transform, 0.5f, 0, -205, 120, 390, 150);
        }

        public void Ask(string title, string initial, InputField.ContentType type, Action<string> ok, int maxLength = 16, string note = null)
        {
            Show();
            _title.text = title;
            bool hasNote = !string.IsNullOrEmpty(note);
            _note.gameObject.SetActive(hasNote);
            _note.text = note ?? "";
            _card.rectTransform.sizeDelta = new Vector2(940, hasNote ? 940 : 720);
            _input.characterLimit = maxLength;
            _input.contentType = type;
            _input.text = initial ?? "";
            _ok = ok;
            _input.ActivateInputField();
        }
    }

    /// <summary>Signaler un pseudo ou bloquer un joueur du classement (règle 1.2 de l'App Store).</summary>
    /// <summary>
    /// Profil d'un joueur touché dans le classement, dans le style de l'écran Duel : carte sombre, rayons, grand
    /// portrait, pseudo, deux tuiles (place et record), puis l'action du moment (« Ajouter en ami », « Accepter /
    /// Refuser », ou « Défier » et « Retirer des amis »). « Signaler » et « Bloquer » restent en bas, discrets
    /// (App Store, règle 1.2). La croix en haut à droite ferme.
    /// </summary>
    public sealed class PlayerMenuScreen : UiScreen
    {
        Text _title, _status, _rank, _best, _rankLabel, _bestLabel, _level;
        string _id, _name;
        GameObject _unfriend, _duel, _add, _accept, _decline, _cancel, _statusPill, _levelPill, _portrait;
        Image _card, _face, _ring, _statusBack;
        // Son Basile en entier (2.0), dans sa pose : dessiné en arrière-plan, le portrait rond tient la place en attendant.
        RectTransform _holder;
        MascotFigure _figure;
        HeadDef _look;
        EmotePose _pose = EmotePose.Standing;
        bool _figureWanted;
        float _clock;
        // Bilan de ses duels : gagnés, nuls, perdus, part de victoires et barre de couleurs.
        Text _won, _drawn, _lost, _percent;
        RectTransform _fit, _barWon, _barDrawn, _barLost;
        const float Top = 1142f, Bottom = 190f, RowStep = 160f;
        const float FigureUnit = 58f, FeetY = -430f, PillY = -592f, TileY = -732f;

        /// <summary>Le joueur affiché (pour ranger sa fiche quand elle arrive du réseau).</summary>
        public string PlayerId => _id;

        protected override void Build()
        {
            _fit = Ui.Stretch(Ui.Rect("Ajustement", Safe)); // réduit la fenêtre sur un écran trop court (tablette)
            var card = Ui.Image(_fit, Art.Deep, Color.white, "Fenetre", true);
            _card = card;
            Ui.Place(card.rectTransform, 0.5f, 0.52f, 0, 0, 940, 1400);
            card.gameObject.AddComponent<PopIn>();
            // Rayons et halo derrière le portrait, découpés aux coins de la carte.
            var clip = DuelUi.Rounded(card.transform, Color.white, 52, "Decoupe");
            Ui.Stretch(clip.rectTransform, 10, 10, 10, 10);
            clip.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var rays = Ui.Image(clip.transform, Art.Rays, new Color(1f, 0.85f, 0.4f, 0.26f), "Rayons");
            Ui.Place(rays.rectTransform, 0.5f, 1, 0, -250, 1100, 1100);
            rays.gameObject.AddComponent<Spin>().Speed = 10f;
            Ui.Isolate(rays.gameObject);
            var halo = Ui.Image(card.transform, Art.SoftDisc, new Color(1f, 0.8f, 0.3f, 0.5f), "Halo");
            Ui.Place(halo.rectTransform, 0.5f, 1, 0, -250, 480, 480);
            halo.raycastTarget = false;
            // Petit socle sous ses pieds.
            var floor = Ui.Image(card.transform, Art.Circle, new Color(0.06f, 0.05f, 0.2f, 0.4f), "Socle");
            Ui.Place(floor.rectTransform, 0.5f, 1, 0, FeetY - 2, 330, 50);
            floor.raycastTarget = false;
            _face = DuelUi.Portrait(card.transform, Palette.Primary, 250, "Portrait");
            _ring = _face.transform.parent.GetComponent<Image>();
            _portrait = _ring.gameObject;
            Ui.Place((RectTransform)_face.transform.parent, 0.5f, 1, 0, -262, 250, 250);
            _holder = Ui.Rect("Basile", card.transform);
            Ui.Place(_holder, 0.5f, 1, 0, FeetY, 10, 10);
            _title = Ui.Title(card.transform, "", 70, Color.white);
            Ui.Place(_title.rectTransform, 0.5f, 1, 0, -508, 860, 96);
            // Sous le pseudo : son niveau (pastille dorée) et « Ton ami » / « Veut être ton ami ».
            var lvl = Ui.Image(card.transform, Art.Pill, ArtCache.Hex("#FFC93C"), "Niveau", true);
            _levelPill = lvl.gameObject;
            Ui.Place(lvl.rectTransform, 0.5f, 1, 0, PillY, 300, 62);
            _level = Ui.Plain(Ui.Title(lvl.transform, "", 36, ArtCache.Hex("#3A2440")));
            Ui.Stretch(_level.rectTransform, 20, 2, 20, 0);
            var pill = Ui.Image(card.transform, Art.Pill, Palette.Secondary, "Statut", true);
            _statusBack = pill;
            _statusPill = pill.gameObject;
            Ui.Place(pill.rectTransform, 0.5f, 1, 0, PillY, 440, 62);
            _status = Ui.Title(pill.transform, "", 34, Color.white);
            Ui.Stretch(_status.rectTransform, 20, 2, 20, 0);

            // Deux tuiles : sa place et son record.
            // Libellés selon l'onglet d'où vient le joueur (Monde ou Jour), posés à chaque ouverture.
            _rank = Tile(card.transform, -222, Loc.Get("profile_place"), Icon.Trophy, Palette.Accent, out _rankLabel);
            _best = Tile(card.transform, 222, Loc.Get("profile_best"), Icon.Star, Palette.Secondary, out _bestLabel);
            BuildRecord(card.transform);

            var close = Ui.Button(card.transform, "", Palette.Dark, Hide, Icon.Close, 40, "Fermer");
            Ui.Place((RectTransform)close.transform, 1, 1, -22, -22, 104, 104, 1, 1);
            var report = Ui.Button(card.transform, Loc.Get("profile_report"), Palette.Dark, () => { Hide(); App.ReportPlayer(_id, _name); }, Icon.Flag, 38, "Signaler");
            Ui.Place((RectTransform)report.transform, 0.5f, 0, -200, 100, 380, 110);
            var block = Ui.Button(card.transform, Loc.Get("profile_block"), Palette.Dark, () => { Hide(); App.BlockPlayer(_id); }, Icon.Close, 38, "Bloquer");
            Ui.Place((RectTransform)block.transform, 0.5f, 0, 200, 100, 380, 110);

            _unfriend = Ui.Button(card.transform, Loc.Get("friend_remove"), Palette.Muted, () => { Hide(); App.RemoveFriend(_id); }, null, 46, "RetirerAmi").gameObject;
            _duel = Ui.Button(card.transform, Loc.Get("duel_friend_challenge"), Palette.Play, () => { Hide(); App.ChallengeFriend(_id, _name); }, Icon.Swords, 56, "Defier").gameObject;
            _add = Ui.Button(card.transform, Loc.Get("profile_add"), Palette.Play, () => { Hide(); App.AddFriendFromProfile(_id, _name); }, Icon.Plus, 56, "Ajouter").gameObject;
            _accept = Ui.Button(card.transform, Loc.Get("freq_accept"), Palette.Play, () => { Hide(); App.AcceptFriendRequest(_id); }, Icon.Check, 56, "Accepter").gameObject;
            _decline = Ui.Button(card.transform, Loc.Get("freq_decline"), Palette.Muted, () => { Hide(); App.DeclineFriendRequest(_id); }, null, 46, "Refuser").gameObject;
            _cancel = Ui.Button(card.transform, Loc.Get("freq_cancel_long"), Palette.Muted, () => { Hide(); App.CancelFriendRequest(_id); }, Icon.Close, 46, "AnnulerDemande").gameObject;
        }

        void BuildRecord(Transform card)
        {
            var panel = DuelUi.Rounded(card, ArtCache.Hex("#3B2A73"), 44, "Duels");
            Ui.Place(panel.rectTransform, 0.5f, 1, 0, -965, 864, 270);
            var title = Ui.Title(panel.transform, Loc.Get("rec_title"), 42);
            Ui.Place(title.rectTransform, 0, 1, 40, -44, 300, 60, 0, 0.5f);
            title.alignment = TextAnchor.MiddleLeft;
            _percent = Ui.Title(panel.transform, "", 34, ArtCache.Hex("#FFE9A8"));
            Ui.Place(_percent.rectTransform, 1, 1, -40, -44, 460, 60, 1, 0.5f);
            _percent.alignment = TextAnchor.MiddleRight;
            Text Count(float x, string key, string hex)
            {
                var v = Ui.Title(panel.transform, "", 74, ArtCache.Hex(hex));
                Ui.Place(v.rectTransform, 0.5f, 1, x, -112, 240, 84);
                var l = Ui.Plain(Ui.Label(panel.transform, Loc.Get(key), 30, ArtCache.Hex("#D8E9FF")));
                Ui.Place(l.rectTransform, 0.5f, 1, x, -170, 240, 40);
                return v;
            }
            _won = Count(-270, "rec_won", DuelUi.Won);
            _drawn = Count(0, "rec_drawn", DuelUi.Drawn);
            _lost = Count(270, "rec_lost", DuelUi.Lost);
            // Barre arrondie : les trois parts sont découpées par le fond.
            var bar = DuelUi.Rounded(panel.transform, new Color(0.13f, 0.09f, 0.28f, 1f), 13, "Barre");
            Ui.Place(bar.rectTransform, 0.5f, 0, 0, 54, 784, 26);
            bar.gameObject.AddComponent<Mask>();
            RectTransform Part(string hex, string name) => Ui.Image(bar.transform, null, ArtCache.Hex(hex), name).rectTransform;
            _barWon = Part(DuelUi.Won, "Gagnes"); _barDrawn = Part(DuelUi.Drawn, "Nuls"); _barLost = Part(DuelUi.Lost, "Perdus");
        }

        /// <summary>Bilan du joueur ; null : pas encore reçu, ou version d'avant.</summary>
        void ShowRecord(DuelRecord r)
        {
            bool any = r != null && r.Total > 0;
            _won.text = r != null ? r.Wins.ToString() : "–";
            _drawn.text = r != null ? r.Draws.ToString() : "–";
            _lost.text = r != null ? r.Losses.ToString() : "–";
            _percent.text = any ? Loc.Format("rec_percent", r.Percent) : r != null ? Loc.Get("rec_none") : "";
            float a = any ? r.Wins / (float)r.Total : 0f, b = any ? (r.Wins + r.Draws) / (float)r.Total : 0f;
            Span(_barWon, 0f, a); Span(_barDrawn, a, b); Span(_barLost, b, any ? 1f : b);
        }

        static void Span(RectTransform rt, float from, float to)
        {
            rt.gameObject.SetActive(to > from);
            rt.anchorMin = new Vector2(from, 0f); rt.anchorMax = new Vector2(to, 1f);
            rt.offsetMin = new Vector2(from > 0f ? 2f : 0f, 0f); rt.offsetMax = new Vector2(to < 1f ? -2f : 0f, 0f);
        }

        /// <summary>Tuile crème : pastille d'icône, petit libellé, grande valeur.</summary>
        Text Tile(Transform card, float x, string label, Icon icon, Color tint, out Text labelText)
        {
            var tile = Ui.Card(card, "Tuile");
            Ui.Place(tile.rectTransform, 0.5f, 1, x, TileY, 420, 150);
            var dot = Ui.Image(tile.transform, Art.Circle, tint, "Pastille");
            Ui.Place(dot.rectTransform, 0, 0.5f, 70, 0, 92, 92);
            var ic = Ui.Icon(dot.transform, Art.IconSprite(icon), "Icone");
            Ui.Stretch(ic.rectTransform, 18, 18, 18, 18);
            var l = Ui.Plain(Ui.Label(tile.transform, label, 32, Palette.Soft, TextAnchor.MiddleLeft));
            Ui.Place(l.rectTransform, 0, 0.5f, 136, 36, 270, 44, 0, 0.5f);
            labelText = l;
            var v = Ui.Plain(Ui.Label(tile.transform, "", 54, Palette.Ink, TextAnchor.MiddleLeft));
            Ui.Place(v.rectTransform, 0, 0.5f, 136, -20, 270, 70, 0, 0.5f);
            return v;
        }

        /// <param name="daily">Ouvert depuis l'onglet Jour : sa place et son meilleur score du jour.</param>
        public void Open(string playerId, string name, int head = 0, int rank = 0, int score = 0, bool daily = false, HeadDef face = null)
        {
            Show();
            bool known = rank > 0 && score > 0;
            _rankLabel.text = Loc.Get(!known ? "profile_place" : daily ? "profile_place_daily" : "profile_place_world");
            _bestLabel.text = Loc.Get(daily ? "profile_best_daily" : "profile_best");
            _id = playerId;
            _name = string.IsNullOrEmpty(name) ? Loc.Get("lb_player") : name;
            _title.text = _name;
            _look = face ?? HeadCatalog.Get(head);
            _pose = EmotePose.Standing;
            _face.sprite = Art.Portrait(_look);
            // Le portrait d'abord (déjà prêt), puis son Basile en entier dès que ses images sont dessinées.
            DropFigure();
            _portrait.SetActive(true);
            _figureWanted = true;
            ShowRecord(null);
            _levelPill.SetActive(false);
            TryFigure();
            _rank.text = known ? Loc.Rank(rank) : "–";
            _best.text = score > 0 ? Loc.FormatScore(score) : "–";
            bool friend = Friendship.IsConfirmed(App.Profile, playerId);
            bool sent = Friendship.IsSent(App.Profile, playerId);
            bool asked = !friend && !sent && App.PendingFriends.Contains(playerId);
            _statusPill.SetActive(friend || asked || sent);
            LayoutPills();
            _status.text = friend ? Loc.Get("profile_friend") : asked ? Loc.Get("profile_wants") : sent ? Loc.Get("profile_sent") : "";
            _statusBack.color = friend ? Palette.Secondary : sent ? Palette.Muted : Palette.Primary;
            _ring.color = friend ? Palette.Secondary : sent ? Palette.Muted : Palette.Primary;
            // Boutons du cas présent, empilés au-dessus de « Signaler / Bloquer ».
            var rows = new List<GameObject>();
            if (friend) { rows.Add(_unfriend); if (App.DuelAvailable) rows.Add(_duel); }
            else if (sent) rows.Add(_cancel);
            else if (asked) { rows.Add(_decline); rows.Add(_accept); }
            else rows.Add(_add);
            foreach (var go in new[] { _unfriend, _duel, _add, _accept, _decline, _cancel }) go.SetActive(rows.Contains(go));
            for (int i = 0; i < rows.Count; i++)
                Ui.Place((RectTransform)rows[i].transform, 0.5f, 0, 0, Bottom + 74 + i * RowStep, 800, 146);
            float height = Top + Bottom + rows.Count * RowStep;
            _card.rectTransform.sizeDelta = new Vector2(940, height);
            float room = Safe.rect.height > 100f ? Safe.rect.height : 1920f;
            _fit.localScale = Vector3.one * Mathf.Min(1f, (room - 20f) / (height * 1.04f)); // 1,04 : la fenêtre est un peu au-dessus du milieu
        }

        /// <summary>
        /// Sa fiche publique est arrivée : son Basile du moment (null = inconnu, on garde celui du classement), son niveau
        /// (0 = inconnu, pastille cachée) et son emote.
        /// </summary>
        public void SetCard(HeadDef look, int level, int emote, DuelRecord duels = null)
        {
            ShowRecord(duels);
            var pose = Enum.IsDefined(typeof(EmotePose), emote) ? (EmotePose)emote : EmotePose.Standing;
            if ((look != null && look.Id != _look.Id) || pose != _pose)
            {
                if (look != null) { _look = look; _face.sprite = Art.Portrait(look); }
                _pose = pose;
                _figureWanted = true;
            }
            _levelPill.SetActive(level > 0);
            if (level > 0) _level.text = Loc.Format("unlock_level", level);
            LayoutPills();
        }

        /// <summary>Niveau et statut côte à côte quand les deux sont là, sinon la pastille présente est centrée.</summary>
        void LayoutPills()
        {
            bool level = _levelPill.activeSelf, status = _statusPill.activeSelf;
            Ui.Place((RectTransform)_levelPill.transform, 0.5f, 1, status ? -228 : 0, PillY, 300, 62);
            Ui.Place((RectTransform)_statusPill.transform, 0.5f, 1, level ? 158 : 0, PillY, 440, 62);
        }

        void DropFigure()
        {
            if (_figure != null) UnityEngine.Object.Destroy(_figure.Root.gameObject);
            _figure = null;
        }

        /// <summary>Montre son Basile si ses images sont prêtes ; sinon les fait dessiner en arrière-plan (jamais sur place).</summary>
        void TryFigure()
        {
            if (!_figureWanted || _look == null) return;
            var expression = MascotFigure.ExpressionOf(_pose);
            if (!Art.LookReady(_look, expression, false)) { Art.PrepareLook(_look, true, expression, false); return; }
            _figureWanted = false;
            DropFigure();
            _figure = new MascotFigure(_holder, Art, _look, expression, FigureUnit, 0.3f);
            _figure.Emote(_pose, _clock);
            if (!Juice.Calm) _figure.Root.gameObject.AddComponent<PopIn>();
            _portrait.SetActive(false);
        }

        public override void Tick(float dt)
        {
            _clock += dt;
            if (_figureWanted) TryFigure();
            if (_figure != null) _figure.Emote(_pose, _clock);
        }
    }

    /// <summary>
    /// Demande d'ami reçue (fenêtre sur les menus), dans le style de l'invitation au duel : son portrait et le mien,
    /// reliés par un cœur qui bat, puis Accepter, Refuser ou Plus tard (elle reste dans Classement → Amis).
    /// </summary>
    public sealed class FriendRequestScreen : UiScreen
    {
        Text _title;
        Image _theirs, _mine;
        string _id;

        protected override void Build()
        {
            var card = Ui.Image(Safe, Art.Deep, Color.white, "Fenetre", true);
            Ui.Place(card.rectTransform, 0.5f, 0.52f, 0, 0, 960, 1160);
            card.gameObject.AddComponent<PopIn>();
            var clip = DuelUi.Rounded(card.transform, Color.white, 52, "Decoupe");
            Ui.Stretch(clip.rectTransform, 10, 10, 10, 10);
            clip.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var rays = Ui.Image(clip.transform, Art.Rays, new Color(1f, 0.55f, 0.7f, 0.3f), "Rayons");
            Ui.Place(rays.rectTransform, 0.5f, 1, 0, -300, 1300, 1300);
            rays.gameObject.AddComponent<Spin>().Speed = 12f;
            Ui.Isolate(rays.gameObject);
            _theirs = DuelUi.Portrait(card.transform, Palette.Primary, 270, "Ami");
            Ui.Place((RectTransform)_theirs.transform.parent, 0.5f, 1, -205, -300, 270, 270);
            _theirs.transform.parent.gameObject.AddComponent<Rock>().Angle = 4f;
            _mine = DuelUi.Portrait(card.transform, Palette.Secondary, 230, "Moi");
            Ui.Place((RectTransform)_mine.transform.parent, 0.5f, 1, 225, -320, 230, 230);
            // Le cœur entre les deux portraits.
            var glow = Ui.Image(card.transform, Art.SoftDisc, new Color(1f, 0.45f, 0.6f, 0.7f), "Halo");
            Ui.Place(glow.rectTransform, 0.5f, 1, 20, -330, 240, 240);
            var disc = Ui.Image(card.transform, Art.Circle, Color.white, "Pastille");
            Ui.Place(disc.rectTransform, 0.5f, 1, 20, -330, 132, 132);
            var heart = Ui.Icon(disc.transform, Art.IconSprite(Icon.Heart), "Coeur");
            heart.color = Palette.Primary;
            Ui.Stretch(heart.rectTransform, 22, 22, 22, 22); // cœur recentré dans son image (1.5) : marges égales
            disc.gameObject.AddComponent<Pulse>().Amount = 0.09f;
            Ui.Isolate(disc.gameObject);
            _title = Ui.Title(card.transform, "", 62, Color.white);
            Ui.Place(_title.rectTransform, 0.5f, 1, 0, -545, 880, 150);
            var sub = Ui.Label(card.transform, Loc.Get("freq_sub"), 40, ArtCache.Hex("#D8E9FF"));
            Ui.Place(sub.rectTransform, 0.5f, 1, 0, -676, 840, 110);
            var yes = Ui.Button(card.transform, Loc.Get("freq_accept"), Palette.Play, () => { Hide(); App.AcceptFriendRequest(_id); }, Icon.Check, 62, "Accepter");
            Ui.Place((RectTransform)yes.transform, 0.5f, 0, 0, 290, 820, 176);
            yes.gameObject.AddComponent<Pulse>().Amount = 0.025f;
            var no = Ui.Button(card.transform, Loc.Get("freq_decline"), Palette.Muted, () => { Hide(); App.DeclineFriendRequest(_id); }, Icon.Close, 44, "Refuser");
            Ui.Place((RectTransform)no.transform, 0.5f, 0, -208, 110, 400, 124);
            var later = Ui.Button(card.transform, Loc.Get("freq_later"), Palette.Dark, Hide, null, 44, "PlusTard");
            Ui.Place((RectTransform)later.transform, 0.5f, 0, 208, 110, 400, 124);
        }

        public void Open(string playerId, string name, int head)
        {
            Show();
            Root.SetAsLastSibling();
            _id = playerId;
            _title.text = Loc.Format("freq_title", name);
            _theirs.sprite = Art.Portrait(HeadCatalog.Get(head));
            _mine.sprite = Art.Portrait(AvatarCatalog.MyHead(App.Profile));
        }
    }

    /// <summary>Écran de la publicité simulée (en attendant la vraie régie).</summary>
    public sealed class AdOverlay : UiScreen
    {
        Text _text;

        protected override void Build()
        {
            var icon = Ui.Icon(Safe, Art.IconSprite(Icon.Film));
            Ui.Place(icon.rectTransform, 0.5f, 0.5f, 0, 260, 220, 220);
            icon.gameObject.AddComponent<Pulse>().Amount = 0.08f;
            _text = Ui.Title(Safe, "", 60);
            Ui.Place(_text.rectTransform, 0.5f, 0.5f, 0, -60, 1000, 400);
        }

        public void Set(bool visible, float remaining, bool rewarded = true)
        {
            if (!visible) { Hide(); return; }
            if (!Visible) Show();
            _text.text = Loc.Get("ad_playing") + "\n" + Mathf.CeilToInt(remaining) + "\n\n" + Loc.Get("ad_simulated");
        }
    }

    /// <summary>
    /// Pubs simulées (Unity, versions de développement) : cadre gris à la place exacte de la vraie bannière, en bas,
    /// au-dessus de la barre d'accueil, pour voir dans quelles parties elle s'afficherait. Ne bloque aucun toucher.
    /// Taille : 320 × 50 points sur un écran de 375 points de large (comme GameApp.BannerLift).
    /// </summary>
    public sealed class BannerPlaceholder : UiScreen
    {
        protected override void Build()
        {
            var frame = Ui.Image(Safe, null, new Color(0.13f, 0.13f, 0.16f, 0.9f), "Banniere");
            frame.raycastTarget = false;
            Ui.Place(frame.rectTransform, 0.5f, 0, 0, 0, 922, 144, 0.5f, 0);
            var label = Ui.Label(frame.transform, Loc.Get("ad_banner_simulated"), Ui.MinFont, Color.white);
            label.raycastTarget = false;
            Ui.Place(label.rectTransform, 0.5f, 0.5f, 0, 0, 880, 120);
        }
    }

    /// <summary>Message court en bas de l'écran.</summary>
    public sealed class Toast : UiScreen
    {
        // Deux présentations, toujours en haut de l'écran (comme une notification) :
        // un message court (étiquette crème compacte, petite pastille d'icône) et une bannière de récompense
        // (carte crème, pastille colorée avec icône, titre, détail, pièces gagnées).
        RectTransform _pill, _card;
        Text _text, _title, _detail, _amount;
        Image _disc, _icon, _coin, _pillDisc, _pillIcon;
        float _timer;
        const float PillHeight = 116f, PillMaxWidth = 900f;
        const float BannerWidth = 960f, BannerPad = 36f, TextLeft = 176f;

        // Chasser la notification d'un geste (glisser sur le côté ou vers le haut, ou la toucher), comme sur le téléphone.
        Image _pillImg, _cardImg;
        SwipeDismiss _pillSwipe, _cardSwipe, _swipe;

        void OnSwiped()
        {
            App.HapticLight();
            _timer = 0f; // la suivante (s'il y en a une) arrive tout de suite, sinon tout se range
        }

        struct Item { public bool Reward, SwipeInGame; public string Text, Detail; public Icon Icon; public Color Color; public int Coins; public float Seconds; public float? Y; }
        readonly Queue<Item> _queue = new Queue<Item>();

        protected override void Build()
        {
            var pill = Ui.Image(Safe, Art.Pill, ArtCache.Hex("#2B2A7A"), "Message", true);
            Ui.Ring(pill, new Color(1f, 1f, 1f, 0.35f), 3f);
            _pill = pill.rectTransform;
            pill.gameObject.AddComponent<PopIn>();
            _pillImg = pill;
            _pillSwipe = pill.gameObject.AddComponent<SwipeDismiss>();
            _pillSwipe.Dismissed = OnSwiped;
            _pillDisc = Ui.Image(pill.transform, Art.Circle, Palette.Secondary, "Pastille");
            Ui.Place(_pillDisc.rectTransform, 0, 0.5f, 14, 0, 88, 88, 0, 0.5f);
            _pillIcon = Ui.Icon(_pillDisc.transform, null, "Icone");
            Ui.Place(_pillIcon.rectTransform, 0.5f, 0.5f, 0, 0, 60, 60);
            _text = Ui.Label(pill.transform, "", 46, Palette.Ink, TextAnchor.MiddleLeft);
            Ui.Stretch(_text.rectTransform, 120, 8, 36, 8);
            _text.resizeTextForBestFit = true; _text.resizeTextMinSize = Ui.MinFont; _text.resizeTextMaxSize = _text.fontSize;

            var card = Ui.Card(Safe, "Recompense");
            _card = card.rectTransform;
            card.gameObject.AddComponent<PopIn>();
            _cardImg = card;
            _cardSwipe = card.gameObject.AddComponent<SwipeDismiss>();
            _cardSwipe.Dismissed = OnSwiped;
            // Bannière : pastille à gauche, bloc de texte au milieu (titre + détail sur 1 ou 2 lignes),
            // pièces à droite. La hauteur suit le texte : rien ne déborde ni ne touche le bord.
            _disc = Ui.Image(card.transform, Art.Circle, Palette.Success, "Pastille");
            Ui.Place(_disc.rectTransform, 0, 0.5f, BannerPad, 0, 116, 116, 0, 0.5f);
            _icon = Ui.Icon(_disc.transform, null, "Icone");
            Ui.Place(_icon.rectTransform, 0.5f, 0.5f, 0, 0, 78, 78);
            _title = Ui.Title(card.transform, "", 48, Palette.Accent);
            _title.alignment = TextAnchor.MiddleLeft;
            _title.verticalOverflow = VerticalWrapMode.Truncate;
            _title.resizeTextForBestFit = true; _title.resizeTextMinSize = 36; _title.resizeTextMaxSize = 48;
            _detail = Ui.Label(card.transform, "", 40, Palette.Ink, TextAnchor.UpperLeft);
            _detail.lineSpacing = 0.95f;
            _coin = Ui.Icon(card.transform, Art.IconSprite(Icon.Coin), "Piece");
            _coin.color = Palette.Accent;
            Ui.Place(_coin.rectTransform, 1, 0.5f, -178, 0, 64, 64, 0.5f, 0.5f);
            _amount = Ui.Title(card.transform, "", 52, Palette.Accent);
            Ui.Place(_amount.rectTransform, 1, 0.5f, -BannerPad, 0, 124, 70, 1, 0.5f);
            _amount.alignment = TextAnchor.MiddleRight;
            _amount.horizontalOverflow = HorizontalWrapMode.Overflow;
        }

        /// <summary>Message court ; s'il y en a déjà un, il attend son tour.</summary>
        public void Say(string message, float seconds = 2.5f) => Say(message, Icon.Bell, Palette.Secondary, seconds);

        public void Say(string message, Icon icon, Color color, float seconds = 2.5f) =>
            Enqueue(new Item { Text = message, Icon = icon, Color = color, Seconds = seconds });

        /// <summary>Bannière de récompense (mission réussie, niveau gagné…).</summary>
        /// <param name="swipeInGame">
        /// Se chasse du doigt même pendant une partie (annonce de la partie spéciale, au lancement, avant le premier poids).
        /// Un toucher qui commence sur elle ne lâche pas de poids (GameSession ignore ce qui commence sur l'interface).
        /// </param>
        public void Reward(Icon icon, Color color, string title, string detail, int coins, float seconds = 2.8f, bool swipeInGame = false) =>
            Enqueue(new Item { Reward = true, SwipeInGame = swipeInGame, Icon = icon, Color = color, Text = title, Detail = detail, Coins = coins, Seconds = seconds });

        /// <summary>Bannière de récompense à une hauteur donnée (bilan de fin de partie), à la place de la file.</summary>
        public void RewardAt(float y, Icon icon, Color color, string title, string detail, int coins, float seconds = 3.2f)
        {
            _queue.Clear();
            Display(new Item { Reward = true, Icon = icon, Color = color, Text = title, Detail = detail, Coins = coins, Seconds = seconds, Y = y });
        }

        /// <summary>Efface le message affiché et ceux qui attendent (on quitte l'écran où ils avaient un sens).</summary>
        public void Clear() { _queue.Clear(); _timer = 0; Hide(); }

        void Enqueue(Item item)
        {
            if (Visible && _timer > 0.2f) { if (_queue.Count < 6) _queue.Enqueue(item); return; }
            Display(item);
        }

        void Display(Item it)
        {
            Show();
            _pill.gameObject.SetActive(!it.Reward);
            _card.gameObject.SetActive(it.Reward);
            var rt = it.Reward ? _card : _pill;
            float y = it.Y ?? AutoY();
            _shown = rt;
            _autoY = !it.Y.HasValue;
            _y = y;
            if (it.Reward)
            {
                _disc.color = it.Color;
                _icon.sprite = Art.IconSprite(it.Icon);
                _title.text = it.Text;
                _detail.text = it.Detail ?? "";
                bool coins = it.Coins > 0;
                _coin.gameObject.SetActive(coins);
                _amount.text = coins ? "+" + Loc.FormatScore(it.Coins) : "";
                // Largeur du texte : de la pastille jusqu'aux pièces (ou jusqu'au bord, avec la même marge).
                float textW = BannerWidth - TextLeft - (coins ? 230f : BannerPad + 8f);
                const float top = 30f, titleH = 60f, gap = 2f, bottom = 30f;
                Ui.Place(_title.rectTransform, 0, 1, TextLeft, -top, textW, titleH, 0, 1);
                bool hasDetail = !string.IsNullOrEmpty(_detail.text);
                _detail.gameObject.SetActive(hasDetail);
                float detailH = 0f;
                if (hasDetail)
                {
                    Ui.Place(_detail.rectTransform, 0, 1, TextLeft, -(top + titleH + gap), textW, 100, 0, 1);
                    detailH = Mathf.Min(_detail.preferredHeight, _detail.fontSize * 2.4f);
                    _detail.rectTransform.sizeDelta = new Vector2(textW, detailH);
                }
                float h = Mathf.Max(176f, top + titleH + (hasDetail ? gap + detailH : 0f) + bottom);
                Ui.Place(rt, 0.5f, 1, 0, y, BannerWidth, h, 0.5f, 1);
                // Sans détail, le titre se centre verticalement.
                if (!hasDetail) _title.rectTransform.anchoredPosition = new Vector2(TextLeft, -(h - titleH) * 0.5f);
            }
            else
            {
                _text.text = it.Text;
                _pillDisc.color = it.Color;
                _pillIcon.sprite = Art.IconSprite(it.Icon);
                // Largeur ajustée au texte : une petite étiquette, pas une barre pleine largeur.
                FitText.Restore(_text);
                float w = Mathf.Clamp(_text.preferredWidth + 160f, 420f, PillMaxWidth);
                Ui.Place(rt, 0.5f, 1, 0, y, w, PillHeight, 0.5f, 1);
            }
            _timer = it.Seconds;
            var pop = rt.GetComponent<PopIn>();
            if (pop != null) { pop.enabled = false; pop.enabled = true; }
            // Pendant une partie, la bannière ne capte pas le doigt (on vise avec) : on ne la chasse que sur les menus, sauf
            // l'annonce de la partie spéciale, qui arrive avant le premier poids (retour de Thomas).
            bool touch = !App.HudVisible || it.SwipeInGame;
            _pillImg.raycastTarget = touch && !it.Reward;
            _cardImg.raycastTarget = touch && it.Reward;
            _swipe = it.Reward ? _cardSwipe : _pillSwipe;
            _swipe.ResetPose();
        }

        // La notification affichée, sa hauteur, et si elle suit l'écran en cours (pas de hauteur imposée).
        RectTransform _shown;
        bool _autoY;
        float _y;

        /// <summary>
        /// En haut, comme une notification : ne cache ni les boutons ni la zone de jeu. Pendant la partie, juste sous le
        /// score et le niveau à bulle. Sur l'accueil, sous la barre du haut (profil, niveau, pièces).
        /// </summary>
        float AutoY() => App.HudVisible ? -540f : App.HomeVisible ? -176f : -36f;

        public override void Tick(float dt)
        {
            // Un écran ouvert après elle (retour à l'accueil pendant qu'elle est affichée) passait devant : la
            // notification se retrouvait derrière le niveau et les pièces. Elle reste devant tout, à la hauteur de
            // l'écran du moment.
            if (Root.GetSiblingIndex() != Root.parent.childCount - 1) Root.SetAsLastSibling();
            if (_autoY && _shown != null && (_swipe == null || !_swipe.Busy))
            {
                float y = AutoY();
                if (!Mathf.Approximately(y, _y))
                {
                    _y = y;
                    _shown.anchoredPosition = new Vector2(_shown.anchoredPosition.x, y);
                    if (_swipe != null) _swipe.ResetPose();
                }
            }
            // Tenue sous le doigt (ou en train de partir) : elle ne disparaît pas toute seule.
            if (_swipe != null && _swipe.Busy) { _timer = Mathf.Max(_timer, 0.8f); return; }
            _timer -= dt;
            if (_timer > 0) return;
            if (_queue.Count > 0) Display(_queue.Dequeue());
            else Hide();
        }
    }
}
