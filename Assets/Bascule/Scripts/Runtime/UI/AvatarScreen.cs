using System;
using System.Collections.Generic;
using Bascule.Core;
using Bascule.Services;
using UnityEngine;
using UnityEngine.UI;

namespace Bascule.UI
{
    /// <summary>
    /// « Mon Basile » (saison 1) : le personnage en grand sur son podium, six grands onglets (visage, cheveux, tenue,
    /// accessoires, planche, emotes) et leurs sous-onglets (visage : peau, forme, yeux, sourcils, nez, bouche…), une
    /// ligne de couleurs et les pièces en cartes par rareté. Toucher une
    /// pièce possédée la porte ; une pièce verrouillée s'essaie sur le podium (« Aperçu ») et s'achète ou dit comment
    /// la gagner. Tout se paie en pièces de jeu, rien ne change le score.
    /// </summary>
    public sealed class AvatarScreen : UiScreen
    {
        const float Unit = 100f;          // pixels d'interface par unité du squelette (Basile fait environ 580 px)
        const float StageFeetY = -818f;   // pieds de Basile, depuis le haut de l'écran
        const float TabsY = -866f, TabW = 158f, TabH = 112f, TabStep = 170f;
        const float ChipsY = -990f, ChipH = 68f, ChipsWidth = 988f; // mêmes bords que les cartes (46 px de chaque côté)
        // Pastilles de couleur : toujours la même taille ; au-delà d'une largeur d'écran, la rangée glisse sur le côté.
        const float ColorsY = -1072f, ColorsH = 80f, ColorsWidth = 1080f, ColorStep = 86f, ColorSize = 70f, ColorEdge = 84f;
        // Haut de la liste (juste sous les couleurs, les sous-onglets ou les onglets). Les cartes commencent GridPad plus
        // bas, hors du fondu du haut.
        const float GridTop = 1146f, GridTopNoColors = 1054f, GridTopAlone = 974f;
        const int GridPad = 32, GridFoot = 90; // GridFoot : hauteur du fondu du bas, et air sous la dernière rangée
        const int Columns = 4;
        const float CardW = 240f, CardH = 284f, CardGap = 16f;
        // Cartes des emotes : plus hautes, le mini Basile y tient debout au-dessus de son nom.
        const float EmoteCardH = 336f, EmoteUnit = 38f;
        // Dans chaque carte : bandeau d'état, puis nom, puis image. Le fond clair de la carte fait 220 px de large : le
        // bandeau garde 10 px d'air de chaque côté, et un nom au moins 9 px (FitText n'utilise que 97 % de sa zone).
        const float FootW = 200f, FootH = 52f, FootY = 20f, NameW = 208f, NameH = 38f, NameY = 76f;
        const int FootFont = 32, NameFont = 28;
        const float IconY = -92f, IconBox = 150f;
        // Cadre « portée » ou « essayée » : il dépasse de 6 px le contour de la carte et suit ses coins.
        const float FrameOut = 5f, FrameCorner = 58f;

        // Les grands onglets et leurs sous-onglets, du visage vers les vêtements (comme un créateur d'avatar).
        static readonly AvatarTab[][] Groups =
        {
            new[] { AvatarTab.Skin, AvatarTab.Face, AvatarTab.Eyes, AvatarTab.Brows, AvatarTab.Nose, AvatarTab.Mouth },
            new[] { AvatarTab.Hair, AvatarTab.Beard },
            new[] { AvatarTab.Top, AvatarTab.Bottom, AvatarTab.Shoes },
            new[] { AvatarTab.Accessory, AvatarTab.Eyewear, AvatarTab.Mark },
            new[] { AvatarTab.Plank },
            new[] { AvatarTab.Emote },
        };
        static readonly string[] GroupNames = { "av_group_face", "av_group_hair", "av_group_outfit", "av_group_extras", "av_tab_plank", "av_tab_emote" };

        // Balayer de côté : sous-onglet suivant, puis grand onglet suivant (Peau, Visage… Coiffure, Barbe… Emotes).
        public override bool SwipeTabs => true;
        public override bool Swipe(int dir)
        {
            var all = new List<AvatarTab>();
            foreach (var g in Groups) all.AddRange(g);
            int i = all.IndexOf(_tab), to = Mathf.Clamp(i + dir, 0, all.Count - 1);
            if (i < 0 || to == i) return false;
            SelectTab(all[to]);
            return true;
        }

        static int GroupOf(AvatarTab tab)
        {
            for (int g = 0; g < Groups.Length; g++) if (Array.IndexOf(Groups[g], tab) >= 0) return g;
            return 0;
        }

        AvatarTab _tab = AvatarTab.Skin;
        // Dernier sous-onglet ouvert de chaque grand onglet : on y revient en retouchant le grand onglet.
        readonly AvatarTab[] _lastSub = { AvatarTab.Skin, AvatarTab.Hair, AvatarTab.Top, AvatarTab.Accessory, AvatarTab.Plank, AvatarTab.Emote };
        RectTransform _stage, _figureHolder, _colors, _colorRow, _chips, _grid, _previewPill;
        ScrollRect _colorScroll;
        string _colorsOf;               // rangée de couleurs affichée : tant qu'elle ne change pas, elle garde sa position
        float _revealFrom, _revealTo, _revealTime; // la liste glisse jusqu'à la carte essayée
        GridLayoutGroup _gridLayout;
        Text _tabTitle, _tabCount, _coins, _seasonTier;
        RectTransform _seasonFill;
        MascotFigure _figure;
        string _figureCode;
        // Nouvelle tenue en cours de dessin (en arrière-plan) : l'ancienne reste affichée, un petit rond tourne.
        bool _figureWaiting, _emotesWaiting;
        float _waitSince, _figurePop;
        string _wantedCode;
        RectTransform _loading;
        sealed class CardRef { public AvatarItem Item; public PlankSkin Plank; public Image Bg, Frame; public GameObject Footer; }
        /// <summary>Ce que dit le cadre d'une carte : rien, portée (blanc) ou essayée sur le podium (violet, comme « Aperçu »).</summary>
        enum Mark { None, Worn, Tried }
        readonly List<CardRef> _cards = new List<CardRef>();
        // Secours seulement (appareil très lent, dessin en arrière-plan échoué) : au bout de ce temps, l'image est dessinée sur place. À 4 s,
        // une pièce un peu longue à dessiner l'était deux fois, la seconde en figeant l'écran plusieurs secondes.
        const float MaxWait = 15f;
        // Onglet Emotes : son attente part de l'ouverture de l'onglet, pas du dernier changement de tenue.
        float _emotesSince;
        AvatarState _preview;           // pièce essayée (verrouillée), ou null
        float _clock;
        readonly Image[] _tabBg = new Image[Groups.Length];
        readonly Image[] _tabIcon = new Image[Groups.Length];
        readonly GameObject[] _tabNew = new GameObject[Groups.Length];
        readonly List<(MascotFigure fig, EmotePose pose)> _emoteCards = new List<(MascotFigure, EmotePose)>();

        public static string TabKey(AvatarTab t) => "av_tab_" + t.ToString().ToLowerInvariant();

        protected override void Build()
        {
            // Fond : bleu nuit profond, halo violet derrière le podium.
            var bg = Ui.Image(Root, null, ArtCache.Hex("#1A1440"), "Fond");
            Ui.Stretch(bg.rectTransform);
            bg.transform.SetAsFirstSibling();
            var halo = Ui.Image(Root, Art.SoftDisc, new Color(0.48f, 0.36f, 1f, 0.42f), "Halo");
            Ui.Place(halo.rectTransform, 0.5f, 1, 0, -560, 1300, 1000);
            Ambient(new Color(0.85f, 0.8f, 1f, 0.5f), 14);
            halo.transform.SetSiblingIndex(1);
            var rays = Ui.Image(Root, Art.Rays, new Color(1f, 1f, 1f, 0.06f), "Rayons");
            Ui.Place(rays.rectTransform, 0.5f, 1, 0, -560, 1700, 1700);
            rays.transform.SetSiblingIndex(2);
            rays.gameObject.AddComponent<Spin>().Speed = 4f;

            BackButton(App.GoHome);
            var title = Ui.Title(Safe, Loc.Get("av_title"), 76);
            Ui.Place(title.rectTransform, 0.5f, 1, 0, -112, 560, 120);
            // Assez large pour « 20 000 » (un paquet de pièces en donne 6 000) sans mordre sur la pièce ni sur le « + ».
            _coins = MetaUi.CoinPill(Safe, Art, out var coinRt, 42, () => App.ShowShop("mon_basile"));
            Ui.Place(coinRt, 1, 1, -36, -60, 300, 96, 1, 1);

            // Podium : ombre ovale, disque lumineux et anneau doré.
            _stage = Ui.Rect("Podium", Safe);
            Ui.Place(_stage, 0.5f, 1, 0, StageFeetY, 10, 10);
            var podium = Ui.Image(_stage, Art.SoftDisc, new Color(0.04f, 0.02f, 0.12f, 0.7f), "Socle");
            Ui.Place(podium.rectTransform, 0.5f, 0.5f, 0, -6, 520, 120);
            var top = Ui.Image(_stage, Art.Circle, ArtCache.Hex("#3B2E8F"), "Disque");
            // L'anneau du disque s'arrête 18 px au-dessus des onglets (866) : le podium flotte, il n'est pas posé dessus.
            Ui.Place(top.rectTransform, 0.5f, 0.5f, 0, 14, 430, 80);
            Ui.Ring(top, ArtCache.Hex("#FFC93C"), 4f);
            _figureHolder = Ui.Rect("Basile", _stage);
            Ui.Place(_figureHolder, 0.5f, 0.5f, 0, 20, 10, 10);
            // Basile bouge à chaque image : dans son propre sous-canvas, le reste de l'écran n'est pas recalculé.
            Ui.Isolate(_stage.gameObject);
            var load = Ui.Image(_stage, Art.Ring, new Color(1f, 1f, 1f, 0.85f), "Chargement");
            _loading = load.rectTransform;
            Ui.Place(_loading, 0.5f, 0.5f, 0, 330, 84, 84);
            var spinGap = Ui.Image(_loading, Art.Circle, ArtCache.Hex("#FFC93C"), "Point");
            Ui.Place(spinGap.rectTransform, 0.5f, 1, 0, 0, 22, 22);
            _loading.gameObject.AddComponent<Spin>().Speed = -360f;
            _loading.gameObject.SetActive(false);

            // Étiquette « Aperçu » quand on essaie une pièce qu'on n'a pas.
            var pill = Ui.Image(Safe, Art.Pill, Palette.Highlight, "Apercu", true);
            _previewPill = pill.rectTransform;
            Ui.Place(_previewPill, 0.5f, 1, 0, -226, 300, 76);
            var pt = Ui.Title(pill.transform, Loc.Get("av_preview"), 40);
            Ui.Stretch(pt.rectTransform, 16, 2, 16, 4);
            _previewPill.gameObject.SetActive(false);

            // À gauche du podium : le parcours de saison (palier et barre).
            var season = Ui.IconButton(Safe, Icon.Star, ArtCache.Hex("#4F5FE0"), App.ShowSeason, "Saison");
            Ui.Place((RectTransform)season.transform, 0, 1, 40, -330, 150, 150, 0, 1);
            // Le nom du bouton juste dessous, au même niveau que « Boutique » ; le palier et sa barre ensuite.
            var seasonLabel = Ui.Label(Safe, Loc.Get("season_short"), 30, Palette.Soft);
            Ui.Place(seasonLabel.rectTransform, 0, 1, 40, -488, 150, 44, 0, 1);
            _seasonTier = Ui.Title(Safe, "", 38, Palette.Accent, "Palier");
            Ui.Place(_seasonTier.rectTransform, 0, 1, 40, -536, 150, 52, 0, 1);
            _seasonFill = MetaUi.Bar(Safe, Art, Palette.Accent, "BarreSaison");
            var barRt = (RectTransform)_seasonFill.parent;
            Ui.Place(barRt, 0, 1, 46, -594, 138, 20, 0, 1);
            // Le rail habituel est gris foncé (cartes claires) : sur ce fond de nuit, un rail clair montre ce qui reste.
            barRt.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.24f);

            // À droite : la boutique (boutique du jour, machine à surprises).
            var shop = Ui.IconButton(Safe, Icon.Bag, ArtCache.Hex("#E0503A"), () => App.ShowShop("mon_basile"), "Boutique");
            Ui.Place((RectTransform)shop.transform, 1, 1, -40, -330, 150, 150, 1, 1);
            var shopLabel = Ui.Label(Safe, Loc.Get("av_shop"), 30, Palette.Soft);
            Ui.Place(shopLabel.rectTransform, 1, 1, -40, -488, 150, 44, 1, 1);

            // Grands onglets : six icônes.
            float x0 = -(Groups.Length - 1) * TabStep * 0.5f;
            for (int i = 0; i < Groups.Length; i++)
            {
                int g = i;
                var b = Ui.Image(Safe, Art.Deep, Color.white, "Onglet_" + g, true);
                Ui.Place(b.rectTransform, 0.5f, 1, x0 + i * TabStep, TabsY, TabW, TabH, 0.5f, 1);
                b.raycastTarget = true;
                b.gameObject.AddComponent<Button>().onClick.AddListener(() => { Ui.Click?.Invoke(); SelectTab(_lastSub[g]); });
                _tabBg[g] = b;
                var ic = Ui.Icon(b.transform, null, "Icone");
                ic.preserveAspect = true;
                Ui.Stretch(ic.rectTransform, 12, 11, 12, 22); // au-dessus de la lèvre sombre du bouton
                _tabIcon[g] = ic;
                MetaUi.Badge(b.transform, Art, out var nb);
                Ui.Place((RectTransform)nb.transform, 1, 1, 10, 10, 34, 34, 1, 1);
                var t = nb.GetComponentInChildren<Text>();
                if (t != null) t.text = "";
                nb.SetActive(false);
                _tabNew[g] = nb;
            }
            // Au pied du podium : le nom du grand onglet à gauche, le compte des pièces du sous-onglet à droite.
            _tabTitle = Ui.Title(Safe, "", 50, Palette.Ink, "NomOnglet");
            Ui.Place(_tabTitle.rectTransform, 0, 1, 44, StageFeetY + 96, 260, 64, 0, 1);
            _tabTitle.alignment = TextAnchor.MiddleLeft;
            _tabCount = Ui.Label(Safe, "", 44, Palette.Soft, TextAnchor.MiddleRight, "Compte");
            Ui.Place(_tabCount.rectTransform, 1, 1, -44, StageFeetY + 96, 260, 64, 1, 1);
            // Bouton de tri, discret, au bout de la ligne des sous-onglets : chaque toucher passe au tri suivant.
            var sort = Ui.Image(Safe, Art.Pill, new Color(0.05f, 0.03f, 0.15f, 0.35f), "Tri", true);
            Ui.Ring(sort, new Color(1f, 1f, 1f, 0.22f), 3f);
            Ui.Place(sort.rectTransform, 0.5f, 1, ChipsWidth * 0.5f, ChipsY, SortW, ChipH, 1, 1);
            sort.raycastTarget = true;
            sort.gameObject.AddComponent<Button>().onClick.AddListener(NextSort);
            _sortPill = sort.gameObject;
            // Icône « trier » : trois barres de plus en plus courtes.
            for (int i = 0; i < 3; i++)
            {
                var bar = Ui.Image(sort.transform, null, Palette.Soft, "Barre" + i);
                Ui.Place(bar.rectTransform, 0, 0.5f, 24, 11 - 11 * i, 28 - 9 * i, 5, 0, 0.5f);
            }
            _sortText = Ui.Label(sort.transform, Loc.Get("av_sort_style"), 44, Palette.Soft, TextAnchor.MiddleCenter, "Texte");
            Ui.Stretch(_sortText.rectTransform, 58, 4, 16, 6);

            var area = Ui.Rect("Zone", Safe);
            Ui.Stretch(area, 24, GridTop, 24, 0);
            _grid = Ui.Scroll(area, out _);
            var grid = _grid.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(CardW, CardH);
            grid.spacing = new Vector2(CardGap, CardGap);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = Columns;
            grid.childAlignment = TextAnchor.UpperCenter;
            grid.padding = new RectOffset(0, 0, GridPad, GridFoot);
            _gridLayout = grid;
            var fit = _grid.gameObject.GetComponent<ContentSizeFitter>() ?? _grid.gameObject.AddComponent<ContentSizeFitter>();
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            // Les mini Basile des emotes bougent : la liste a son propre sous-canvas.
            Ui.Isolate(_grid.gameObject);

            // Bas de la liste : elle se fond dans la nuit au lieu d'être coupée net (on voit qu'elle continue). Dans son
            // propre sous-canvas, sinon la liste, qui a le sien, passerait devant. L'image du fondu est opaque en haut :
            // retournée (échelle -1 autour de son bord haut, posé sur le bas de l'écran), elle est opaque en bas.
            var foot = Ui.Image(Safe, Art.Fade, ArtCache.Hex("#1A1440"), "FonduBas");
            Ui.Stretch(foot.rectTransform);
            foot.rectTransform.anchorMax = new Vector2(1, 0);
            foot.rectTransform.sizeDelta = new Vector2(0, GridFoot);
            foot.rectTransform.pivot = new Vector2(0.5f, 1);
            foot.rectTransform.anchoredPosition = Vector2.zero;
            foot.rectTransform.localScale = new Vector3(1, -1, 1);
            Ui.Isolate(foot.gameObject);

            // Sous-onglets du grand onglet ouvert (visage : peau, forme, yeux, sourcils, nez, bouche). Créés après la
            // liste, dont le haut passe 4 px sous eux : ils restent devant et gardent toute leur zone de toucher.
            _chips = Ui.Rect("SousOnglets", Safe);
            Ui.Place(_chips, 0.5f, 1, 0, ChipsY, ChipsWidth, ChipH, 0.5f, 1);

            BuildColorRow();
        }

        /// <summary>
        /// Rangée de couleurs, sur toute la largeur de l'écran : au repos elle s'aligne sur les cartes, et quand il y a
        /// trop de couleurs elle glisse sous les bords (en fondu) au lieu de se tasser.
        /// </summary>
        void BuildColorRow()
        {
            _colors = Ui.Rect("Couleurs", Safe);
            Ui.Place(_colors, 0.5f, 1, 0, ColorsY, ColorsWidth, ColorsH, 0.5f, 1);
            _colors.gameObject.AddComponent<RectMask2D>().softness = new Vector2Int(44, 0);
            var touch = _colors.gameObject.AddComponent<Image>();
            touch.color = new Color(1, 1, 1, 0.001f);
            _colorRow = Ui.Rect("Rangee", _colors);
            _colorRow.anchorMin = new Vector2(0, 0);
            _colorRow.anchorMax = new Vector2(0, 1);
            _colorRow.pivot = new Vector2(0, 0.5f);
            _colorRow.sizeDelta = new Vector2(ColorsWidth, 0);
            _colorRow.anchoredPosition = Vector2.zero;
            _colorScroll = _colors.gameObject.AddComponent<ScrollRect>();
            _colorScroll.vertical = false;
            _colorScroll.movementType = ScrollRect.MovementType.Elastic;
            _colorScroll.content = _colorRow;
            _colorScroll.viewport = _colors;
        }

        public override void Show()
        {
            _preview = null;
            base.Show();
        }

        public override void Hide()
        {
            // Le préchauffage (des centaines d'images) ne sert qu'ici : il continuait des minutes après, même en partie.
            if (Visible && App != null) Art.DropBackground();
            // Les pièces vues pendant la visite ne sont plus « nouvelles ».
            if (Visible && App != null) MarkSeen(_tab);
            base.Hide();
        }

        // Bouton de tri : à droite des sous-onglets, qui se rangent alors à gauche. Absent du groupe Visage (la ligne est
        // pleine et presque tout y est gratuit) et des groupes sans sous-onglet (planches, emotes).
        const float SortW = 216f, SortGap = 12f;
        bool SortShown => GroupOf(_tab) != 0 && Groups[GroupOf(_tab)].Length > 1;
        static readonly string[] SortNames = { "av_sort_style", "av_sort_owned", "av_sort_rarity", "av_sort_price" };
        GameObject _sortPill;
        Text _sortText;

        AvatarSort Sort => (AvatarSort)Mathf.Clamp(App.Profile.avatarSort, 0, SortNames.Length - 1);

        void NextSort()
        {
            Ui.Click?.Invoke();
            App.Profile.avatarSort = ((int)Sort + 1) % SortNames.Length;
            App.SaveProfileNow();
            BuildCards();
            // La liste repart du haut : c'est là que le tri se voit.
            _grid.parent.GetComponent<ScrollRect>().StopMovement();
            _grid.anchoredPosition = new Vector2(_grid.anchoredPosition.x, 0f);
        }

        void SelectTab(AvatarTab tab)
        {
            MarkSeen(_tab);
            _tab = tab;
            _lastSub[GroupOf(tab)] = tab;
            _preview = null;
            Refresh();
        }

        /// <summary>Ouvre l'écran sur l'onglet d'une pièce (objet gagné dans un coffre ou au parcours de saison).</summary>
        public void Open(AvatarTab tab)
        {
            _tab = tab;
            _lastSub[GroupOf(tab)] = tab;
        }

        /// <summary>Couleurs proposées dans le sous-onglet ouvert (la barbe prend la couleur des cheveux).</summary>
        List<AvatarItem> TabColors()
        {
            if (_tab == AvatarTab.Beard) return Shown.beard != 0 ? AvatarCatalog.Colors(AvatarTab.Hair) : null;
            if (_tab == AvatarTab.Accessory && !AvatarCatalog.HatTintable(Shown)) return null;
            var l = AvatarCatalog.Colors(_tab);
            return l.Count > 0 ? l : null;
        }

        void MarkSeen(AvatarTab tab)
        {
            var p = App.Profile;
            bool changed = false;
            foreach (var it in AvatarCatalog.All)
                if (it.Tab == tab && AvatarCatalog.Owns(p, it) && it.Unlock != ItemUnlock.Free && !p.seenItems.Contains(it.Key)) { p.seenItems.Add(it.Key); changed = true; }
            if (changed) App.SaveProfileNow();
        }

        public static int NewCount(Profile p, AvatarTab? tab = null)
        {
            int n = 0;
            foreach (var key in p.avatarItems)
            {
                if (p.seenItems.Contains(key)) continue;
                var it = AvatarCatalog.Get(key);
                if (it != null && (tab == null || it.Tab == tab.Value)) n++;
            }
            return n;
        }

        public override void Refresh()
        {
            RefreshHeader();
            BuildChips();
            BuildColors();
            BuildCards();
            Prewarm();
        }

        /// <summary>
        /// Après avoir porté une pièce : seulement ce qui change (podium, couleurs, état des cartes), sans reconstruire la
        /// liste. Toucher une carte reste instantané.
        /// </summary>
        void RefreshLight()
        {
            RefreshHeader();
            BuildColors();
            UpdateCards();
            Prewarm();
        }

        /// <summary>
        /// Fait dessiner en arrière-plan tout ce que le joueur peut toucher dans l'onglet ouvert (chaque pièce et chaque
        /// couleur, essayée sur sa tenue actuelle) : quand il touche, l'image est déjà là.
        /// </summary>
        void Prewarm()
        {
            // Le préchauffage lancé pour la tenue d'avant ne sert plus : on l'oublie avant d'en demander un nouveau.
            Art.DropBackground();
            // La tenue portée, complète (toutes les expressions, le portrait) : prête pour l'accueil et la partie
            // quand on quittera l'écran.
            if (_preview == null) Art.PrepareLook(AvatarCatalog.MyHead(App.Profile));
            if (_tab == AvatarTab.Plank || _tab == AvatarTab.Emote) return;
            // Les pièces d'abord (c'est elles qu'on touche le plus), puis les couleurs.
            foreach (var it in AvatarCatalog.Pieces(_tab)) Warm(it);
            var colors = TabColors();
            if (colors != null) foreach (var it in colors) Warm(it);
        }

        /// <summary>Expression du podium : seule cette expression est dessinée pour une pièce essayée.</summary>
        static Expression StageExpression(AvatarState a) => MascotFigure.ExpressionOf((EmotePose)a.emote);

        void Warm(AvatarItem it)
        {
            var a = Shown.Clone();
            AvatarCatalog.Wear(a, it);
            if (a.Code != Shown.Code) Art.PrepareLook(AvatarCatalog.ToHead(a), false, StageExpression(a), false);
        }

        void RefreshHeader()
        {
            var p = App.Profile;
            _coins.text = Loc.FormatScore(p.coins);
            _seasonTier.text = Loc.Format("season_tier", SeasonPath.Tier(p));
            MetaUi.FillTo(_seasonFill, SeasonPath.TierFraction(p));
            int open = GroupOf(_tab);
            for (int g = 0; g < Groups.Length; g++)
            {
                bool on = g == open;
                _tabBg[g].sprite = on ? Art.Panel : Art.Deep;
                _tabBg[g].color = on ? Palette.Highlight : Color.white;
                _tabIcon[g].sprite = TabIcon(g);
                int fresh = 0;
                foreach (var sub in Groups[g]) fresh += NewCount(p, sub);
                _tabNew[g].SetActive(fresh > 0 && !on);
            }
            _tabTitle.text = Loc.Get(GroupNames[open]);
            RefreshFigure();
        }

        Sprite TabIcon(int group)
        {
            switch (group)
            {
                case 0:
                {
                    var mine = AvatarCatalog.MyHead(App.Profile);
                    return Art.PortraitIfLoaded(mine, false) ?? (Art.PortraitReady(mine, false) ? Art.Portrait(mine) : _tabIcon[group].sprite ?? Art.ItemIcon(AvatarCatalog.Get("face.0")));
                }
                case 1: return Art.TabHair;
                case 2: return Art.TabOutfit;
                case 3: return Art.ItemIcon(AvatarCatalog.Get("acc.Cap"));
                case 4: return MetaUi.PlankPreview(Art, PlankCatalog.Get(App.Profile.selectedPlank));
                default: return Art.TabEmote;
            }
        }

        // ------------------------------------------------------------------ Sous-onglets

        void BuildChips()
        {
            Ui.Clear(_chips);
            var subs = Groups[GroupOf(_tab)];
            _chips.gameObject.SetActive(subs.Length > 1);
            if (subs.Length <= 1) return;
            var p = App.Profile;
            // Largeur de chaque pastille selon la vraie largeur de son nom, avec la même marge pour toutes (la place se
            // partage entre les marges) ; l'ensemble est centré, ou calé à gauche quand le bouton de tri prend la droite.
            const float gap = 10f, minPad = 17f, maxPad = 34f;
            var w = new float[subs.Length];
            var labels = new Text[subs.Length];
            float names = 0f, width = ChipsWidth - (SortShown ? SortW + SortGap : 0f), room = width - gap * (subs.Length - 1);
            for (int i = 0; i < subs.Length; i++)
            {
                labels[i] = Ui.Label(_chips, Loc.Get(TabKey(subs[i])), 44, subs[i] == _tab ? Color.white : Palette.Soft);
                labels[i].horizontalOverflow = HorizontalWrapMode.Overflow;
                w[i] = labels[i].preferredWidth;
                names += w[i];
            }
            float pad = Mathf.Clamp((room - names) / (2 * subs.Length), minPad, maxPad);
            float total = names + 2 * pad * subs.Length + gap * (subs.Length - 1);
            float k = Mathf.Min(1f, width / total);
            float x = SortShown ? -ChipsWidth * 0.5f : -total * k * 0.5f;
            for (int i = 0; i < subs.Length; i++)
            {
                var sub = subs[i];
                bool on = sub == _tab;
                float cw = (w[i] + 2 * pad) * k;
                var chip = Ui.Image(_chips, Art.Pill, on ? Palette.Highlight : new Color(0.05f, 0.03f, 0.15f, 0.6f), "Sous_" + sub, true);
                Ui.Place(chip.rectTransform, 0.5f, 0.5f, x + cw * 0.5f, 0, cw, ChipH);
                chip.raycastTarget = true;
                chip.gameObject.AddComponent<Button>().onClick.AddListener(() => { Ui.Click?.Invoke(); SelectTab(sub); });
                // La police du texte est déjà grasse : pas de FontStyle.Bold, qui l'empâte et colle les lettres.
                var t = labels[i];
                t.transform.SetParent(chip.transform, false);
                Ui.Stretch(t.rectTransform, 8, 4, 8, 6);
                if (!on && NewCount(p, sub) > 0)
                {
                    var dot = Ui.Image(chip.transform, Art.Circle, Palette.Primary, "Nouveau");
                    Ui.Place(dot.rectTransform, 1, 1, 4, 4, 24, 24, 1, 1);
                }
                x += cw + gap * k;
            }
        }

        // ------------------------------------------------------------------ Podium

        AvatarState Shown => _preview ?? App.Profile.avatar;

        static string CodeOf(AvatarState a) => a.Code + "|" + a.emote;

        void RefreshFigure()
        {
            _previewPill.gameObject.SetActive(_preview != null);
            if (_figure != null && _figureCode == CodeOf(Shown)) { _figureWaiting = false; _loading.gameObject.SetActive(false); return; }
            // L'attente repart à chaque nouvelle pièce touchée. Avant, elle courait depuis la première : en essayant
            // plusieurs pièces pas encore dessinées à la suite, on dépassait MaxWait et la dernière était dessinée sur
            // place (le jeu se figeait 2 secondes).
            string wanted = CodeOf(Shown);
            if (!_figureWaiting || wanted != _wantedCode) _waitSince = _clock;
            _wantedCode = wanted;
            _figureWaiting = true;
            TryShowFigure();
        }

        /// <summary>Montre la tenue voulue si ses images sont prêtes ; sinon les fait dessiner en arrière-plan.</summary>
        void TryShowFigure()
        {
            var a = Shown;
            var head = AvatarCatalog.ToHead(a);
            // Changement immédiat : les choix de l'onglet sont dessinés à l'avance (Prewarm) et le corps est en trois
            // morceaux, donc au pire un seul petit morceau reste à dessiner ici. Ni attente, ni rond qui tourne.
            // Pas encore dessinée (pièce touchée juste après l'ouverture de l'onglet) : elle passe en tête de file, et
            // la tenue d'avant reste à l'écran jusque-là. Le jeu ne se fige jamais pour dessiner.
            var expression = StageExpression(a);
            if (_figure != null && !Art.LookReady(head, expression, false) && _clock - _waitSince <= MaxWait)
            {
                Art.PrepareLook(head, true, expression, false);
                _figureWaiting = true;
                // Un petit rond qui tourne si l'attente dépasse un instant : le toucher a bien été pris en compte.
                _loading.gameObject.SetActive(_clock - _waitSince > 0.45f);
                return;
            }
            _loading.gameObject.SetActive(false);
            _figureWaiting = false;
            bool swap = _figure != null;
            if (_figure != null) UnityEngine.Object.Destroy(_figure.Root.gameObject);
            _figureCode = CodeOf(a);
            _figure = new MascotFigure(_figureHolder, Art, head, expression, Unit, 0.3f);
            _figure.Emote((EmotePose)a.emote, _clock);
            // Nouvelle tenue : Basile rebondit et quelques éclats partent du podium.
            _figurePop = swap && !Juice.Calm ? 1f : 0f;
            if (swap) Juice.Burst(_stage, new Vector2(0, 250), 10, new Color(1f, 0.93f, 0.6f, 1f), 560f, 44f);
            _tabIcon[0].sprite = TabIcon(0);
        }

        public override void Tick(float dt)
        {
            _clock += dt;
            if (_figureWaiting) TryShowFigure();
            if (_emotesWaiting && (Art.LookReady(AvatarCatalog.MyHead(App.Profile)) || _clock - _emotesSince > MaxWait)) BuildCards();
            if (_figure != null) _figure.Emote((EmotePose)Shown.emote, _clock);
            // Petit rebond quand la nouvelle tenue apparaît.
            if (_figurePop > 0f)
            {
                _figurePop = Mathf.Max(0f, _figurePop - dt * 4f);
                float k = Mathf.Sin(_figurePop * Mathf.PI) * 0.06f;
                _figureHolder.localScale = new Vector3(1f + k, 1f - k * 0.5f, 1f);
            }
            foreach (var (fig, pose) in _emoteCards) fig.Emote(pose, _clock);
            if (_revealTime > 0f)
            {
                _revealTime = Mathf.Max(0f, _revealTime - dt / 0.25f);
                float left = _revealTime * _revealTime * _revealTime;
                _grid.anchoredPosition = new Vector2(_grid.anchoredPosition.x, Mathf.Lerp(_revealTo, _revealFrom, left));
            }
        }

        // ------------------------------------------------------------------ Couleurs

        void BuildColors()
        {
            Ui.Clear(_colorRow);
            var list = TabColors();
            bool any = list != null && list.Count > 0;
            _colors.gameObject.SetActive(any);
            float gridTop = any ? GridTop : Groups[GroupOf(_tab)].Length > 1 ? GridTopNoColors : GridTopAlone;
            ((RectTransform)_grid.parent.parent).offsetMax = new Vector2(-24, -gridTop);
            if (!any) { _colorsOf = null; return; }
            var p = App.Profile;
            float span = (list.Count - 1) * ColorStep, width = Mathf.Max(ColorsWidth, span + 2 * ColorEdge);
            bool slides = width > ColorsWidth;
            float x0 = slides ? ColorEdge : (ColorsWidth - span) * 0.5f, chosen = x0;
            _colorRow.sizeDelta = new Vector2(width, 0);
            _colorScroll.horizontal = slides;
            for (int i = 0; i < list.Count; i++)
            {
                var it = list[i];
                bool owned = AvatarCatalog.Owns(p, it), worn = AvatarCatalog.Worn(Shown, it);
                float x = x0 + i * ColorStep;
                if (worn) chosen = x;
                // Choisie : anneau blanc, filet sombre, puis la couleur, dans la même place que les autres (elle ne mord
                // pas sur ses voisines). Sinon : un fin bord clair, pour que le noir se détache aussi du fond de nuit.
                var dot = Ui.Image(_colorRow, Art.Circle, worn ? Color.white : new Color(1f, 1f, 1f, 0.24f), "Couleur");
                Ui.Place(dot.rectTransform, 0, 0.5f, x, 0, ColorSize + 6, ColorSize + 6);
                if (worn)
                {
                    var gap = Ui.Image(dot.transform, Art.Circle, ArtCache.Hex("#1A1440"), "Filet");
                    Ui.Place(gap.rectTransform, 0.5f, 0.5f, 0, 0, ColorSize - 6, ColorSize - 6);
                }
                float size = worn ? ColorSize - 16 : ColorSize;
                var fill = Ui.Image(dot.transform, Art.Circle, ArtCache.Hex(AvatarCatalog.ColorHex(it)), "Teinte");
                Ui.Place(fill.rectTransform, 0.5f, 0.5f, 0, 0, size, size);
                if (it.Key == "col.hat.0")
                {
                    // Le chapeau dans ses couleurs d'origine : pastille blanche barrée d'une petite croix.
                    var orig = Ui.Icon(fill.transform, Art.IconSprite(Icon.Close), "Origine");
                    Ui.Place(orig.rectTransform, 0.5f, 0.5f, 0, 0, 36, 36);
                    orig.color = new Color(0.17f, 0.18f, 0.26f, 0.7f);
                }
                dot.raycastTarget = true;
                var item = it;
                dot.gameObject.AddComponent<Button>().onClick.AddListener(() => { Ui.Click?.Invoke(); Tap(item); });
                if (!owned)
                {
                    // Pièce ou cadenas dans le cercle : jamais à cheval sur la couleur d'à côté.
                    bool coins = it.Unlock == ItemUnlock.Coins;
                    var lockIc = Ui.Icon(dot.transform, Art.IconSprite(coins ? Icon.Coin : Icon.Lock), "Cadenas");
                    Ui.Place(lockIc.rectTransform, 0.5f, 0.5f, 14, -14, 30, 30);
                    if (coins) lockIc.color = Palette.Accent;
                }
            }
            // Nouvelle rangée : la couleur choisie est au milieu. Sinon la rangée reste là où le joueur l'a laissée.
            string of = _tab + "/" + list.Count;
            float at = of == _colorsOf ? -_colorRow.anchoredPosition.x : chosen - ColorsWidth * 0.5f;
            _colorsOf = of;
            _colorScroll.StopMovement();
            _colorRow.anchoredPosition = new Vector2(-Mathf.Clamp(at, 0f, width - ColorsWidth), 0);
        }

        // ------------------------------------------------------------------ Cartes

        void BuildCards()
        {
            Ui.Clear(_grid);
            _emoteCards.Clear();
            _cards.Clear();
            var p = App.Profile;
            // Les mini Basile des emotes portent la tenue du joueur : on attend qu'elle soit dessinée (en arrière-plan).
            if (!_emotesWaiting) _emotesSince = _clock;
            _emotesWaiting = false;
            if (_tab == AvatarTab.Emote && !Art.LookReady(AvatarCatalog.MyHead(p)) && _clock - _emotesSince <= MaxWait)
            {
                Art.PrepareLook(AvatarCatalog.MyHead(p), true);
                _emotesWaiting = true;
            }
            _gridLayout.cellSize = new Vector2(CardW, _tab == AvatarTab.Emote ? EmoteCardH : CardH);
            int owned = 0, total = 0;
            if (_tab == AvatarTab.Plank)
            {
                foreach (var s in PlankCatalog.All)
                {
                    total++;
                    bool own = Cosmetics.OwnsPlank(p, s.Id);
                    if (own) owned++;
                    PlankCard(s);
                }
            }
            else
            {
                foreach (var it in AvatarCatalog.Sorted(p, _tab, SortShown ? Sort : AvatarSort.Style))
                {
                    total++;
                    if (AvatarCatalog.Owns(p, it)) owned++;
                    Card(it);
                }
            }
            _sortPill.SetActive(SortShown);
            _sortText.text = Loc.Get(SortNames[(int)Sort]);
            _tabCount.text = Loc.Format("av_owned", owned, total);
            // Changement d'onglet ou ouverture : les cartes arrivent en vague.
            Juice.Cascade(_grid, 0, 0.022f, 16);
        }

        static Color RarityTint(Rarity r)
        {
            switch (r)
            {
                case Rarity.Rare: return ArtCache.Hex("#3A7BE0");
                case Rarity.Epic: return ArtCache.Hex("#8A4BE8");
                case Rarity.Legendary: return ArtCache.Hex("#E0A21E");
                default: return ArtCache.Hex("#566089");
            }
        }

        CardRef CardBase(Rarity rarity, out Image bg)
        {
            var cell = Ui.Rect("Case", _grid);
            // Cadre derrière la carte, collé à son contour (coins de la carte, plus l'épaisseur du cadre). Un Ui.Ring sur la
            // carte ne se voyait pas : il recopie l'image, contour foncé compris. Sans CapsuleSlice (l'image est posée
            // après) : les coins de la pilule, de 46 px, sont agrandis à la taille de ceux de la carte.
            var frame = Ui.Image(cell, null, Color.white, "Cadre", true);
            frame.sprite = Art.Pill;
            frame.pixelsPerUnitMultiplier = 46f / FrameCorner;
            Ui.Stretch(frame.rectTransform, -FrameOut, -FrameOut, -FrameOut, -FrameOut);
            frame.enabled = false;
            bg = Ui.Image(cell, Art.Panel, RarityTint(rarity), "Carte", true);
            Ui.Stretch(bg.rectTransform);
            bg.raycastTarget = true;
            // Reflet en haut de la carte, plus clair : un relief simple.
            var shine = Ui.Image(bg.transform, Art.SoftDisc, new Color(1, 1, 1, 0.14f), "Reflet");
            Ui.Place(shine.rectTransform, 0.5f, 1, 0, -40, 220, 120);
            var r = new CardRef { Bg = bg, Frame = frame };
            _cards.Add(r);
            return r;
        }

        /// <summary>
        /// Bandeau du bas de la carte : une seule ligne, icône et texte groupés au milieu (toujours le même écart).
        /// <paramref name="fill"/> : bandeau plein, pour la pièce essayée.
        /// </summary>
        GameObject Footer(Transform card, string text, Icon? icon, Color color, Color? fill = null)
        {
            var bar = Ui.Image(card, Art.Pill, fill ?? new Color(0.05f, 0.03f, 0.15f, 0.55f), "Etat", true);
            Ui.Place(bar.rectTransform, 0.5f, 0, 0, FootY, FootW, FootH, 0.5f, 0);
            // La police du texte est déjà grasse : pas de FontStyle.Bold, qui l'empâte et colle les lettres.
            var t = Ui.Label(bar.transform, text, FootFont, color);
            t.fontSize = Mathf.RoundToInt(FootFont * Ui.TextScale);
            t.horizontalOverflow = HorizontalWrapMode.Overflow; // une ligne : le texte rétrécit au lieu de passer à la ligne
            const float iconSize = 34f, gap = 8f, side = 12f;
            float lead = icon.HasValue ? iconSize + gap : 0f;
            // Un peu plus large que le texte : FitText garde 3 % de marge.
            float textW = Mathf.Min(t.preferredWidth * 1.04f + 2f, FootW - 2 * side - lead), x = -(lead + textW) * 0.5f;
            if (icon.HasValue)
            {
                var ic = Ui.Icon(bar.transform, Art.IconSprite(icon.Value));
                Ui.Place(ic.rectTransform, 0.5f, 0.5f, x, 0, iconSize, iconSize, 0, 0.5f);
                if (icon.Value == Icon.Coin) ic.color = Palette.Accent;
            }
            Ui.Place(t.rectTransform, 0.5f, 0.5f, x + lead, 0, textW, FootH - 4, 0, 0.5f);
            return bar.gameObject;
        }

        void ItemFooter(CardRef r)
        {
            var p = App.Profile;
            var card = r.Bg.transform;
            if (r.Footer != null) UnityEngine.Object.Destroy(r.Footer);
            if (r.Plank != null)
            {
                var s = r.Plank;
                bool own = Cosmetics.OwnsPlank(p, s.Id), on = p.selectedPlank == s.Id;
                r.Footer = on ? Footer(card, Loc.Get("av_worn"), Icon.Check, Palette.Play)
                    : own ? Footer(card, Loc.Get("av_wear"), null, Palette.Ink)
                    : s.AdExclusive ? Footer(card, Loc.Get("av_videos"), Icon.Film, Palette.Soft)
                    : Footer(card, Loc.FormatScore(s.Price), Icon.Coin, Palette.Accent);
                SetFrame(r, on ? Mark.Worn : Mark.None);
                return;
            }
            var it = r.Item;
            bool owned = AvatarCatalog.Owns(p, it), worn = AvatarCatalog.Worn(p.avatar, it);
            // Essayée sur le podium (« Aperçu ») sans être à moi : cadre violet et bandeau plein, le prix saute aux yeux.
            bool tried = !owned && _preview != null && AvatarCatalog.Worn(_preview, it);
            bool coins = it.Unlock == ItemUnlock.Coins, none = IsNone(it);
            r.Footer = worn ? Footer(card, Loc.Get(none ? "av_without" : "av_worn"), Icon.Check, Palette.Play)
                : owned ? Footer(card, Loc.Get(none ? "av_remove" : "av_wear"), null, Palette.Ink)
                : coins ? Footer(card, Loc.FormatScore(it.UnlockValue), Icon.Coin, tried ? ArtCache.Hex("#2B2440") : Palette.Accent, tried ? Palette.Accent : (Color?)null)
                : Footer(card, Condition(it, true), Icon.Lock, Palette.Ink, tried ? Palette.Highlight : (Color?)null);
            SetFrame(r, worn ? Mark.Worn : tried ? Mark.Tried : Mark.None);
        }

        /// <summary>La carte à croix (« Aucun ») : elle ne se porte pas, elle retire la pièce portée.</summary>
        static bool IsNone(AvatarItem it) => it.Key.EndsWith(".None", StringComparison.Ordinal) && it.Tab != AvatarTab.Hair;

        /// <summary>
        /// Nom sur la carte : quelques noms ont une version courte (« Carrées » dans l'onglet Lunettes), le nom complet
        /// reste dans les fenêtres d'achat et les messages.
        /// </summary>
        static string CardName(AvatarItem it) => Loc.HasKey("av_card_" + it.Key) ? Loc.Get("av_card_" + it.Key) : it.Name(Loc.Language);

        static void SetFrame(CardRef r, Mark m)
        {
            r.Frame.enabled = m != Mark.None;
            r.Frame.color = m == Mark.Tried ? TriedFrame : Color.white;
        }

        static readonly Color TriedFrame = ArtCache.Hex("#9C84FF");

        void NameLabel(Transform card, string text)
        {
            var name = Ui.Label(card, text, NameFont, Palette.Ink);
            name.fontSize = Mathf.RoundToInt(NameFont * Ui.TextScale);
            name.horizontalOverflow = HorizontalWrapMode.Overflow;
            Ui.Place(name.rectTransform, 0.5f, 0, 0, NameY, NameW, NameH, 0.5f, 0);
        }

        /// <summary>Fait glisser la liste, s'il le faut, pour que la carte de la pièce essayée se voie en entier.</summary>
        void Reveal(AvatarItem it)
        {
            int i = _cards.FindIndex(c => c.Item == it);
            if (i < 0) return;
            float cell = _gridLayout.cellSize.y, top = GridPad + i / Columns * (cell + CardGap);
            float view = ((RectTransform)_grid.parent).rect.height, max = Mathf.Max(0f, _grid.rect.height - view);
            float now = _grid.anchoredPosition.y;
            float to = Mathf.Clamp(now, Mathf.Min(top + cell + GridFoot - view, max), Mathf.Max(0f, top - GridPad));
            if (Mathf.Abs(to - now) < 1f) return;
            _grid.parent.GetComponent<ScrollRect>().StopMovement();
            _revealFrom = now;
            _revealTo = to;
            _revealTime = 1f;
        }

        /// <summary>Met à jour l'état de chaque carte (portée, à porter, prix) sans reconstruire la liste.</summary>
        void UpdateCards()
        {
            var p = App.Profile;
            int owned = 0;
            foreach (var r in _cards)
            {
                if (r.Bg == null) continue;
                ItemFooter(r);
                if (r.Plank != null ? Cosmetics.OwnsPlank(p, r.Plank.Id) : AvatarCatalog.Owns(p, r.Item)) owned++;
            }
            _tabCount.text = Loc.Format("av_owned", owned, _cards.Count);
        }

        void Card(AvatarItem it)
        {
            var p = App.Profile;
            bool owned = AvatarCatalog.Owns(p, it);
            var cref = CardBase(it.Rarity, out var bg);
            cref.Item = it;
            var card = bg.rectTransform;
            bg.gameObject.AddComponent<Button>().onClick.AddListener(() => { Ui.Click?.Invoke(); Tap(it); });

            if (it.Tab == AvatarTab.Emote && _emotesWaiting)
            {
                // Tenue en cours de dessin : la carte se reconstruit dès qu'elle est prête.
                var wait = Ui.Icon(card, Art.IconSprite(Icon.Star), "Attente");
                Ui.Place(wait.rectTransform, 0.5f, 1, 0, -110, 80, 80);
                wait.color = new Color(1, 1, 1, 0.35f);
            }
            else if (it.Tab == AvatarTab.Emote)
            {
                // Mini Basile qui fait l'emote (mêmes images que le grand).
                var holder = Ui.Rect("Mini", card);
                Ui.Place(holder, 0.5f, 0, 0, 120, 10, 10);
                var fig = new MascotFigure(holder, Art, AvatarCatalog.MyHead(p), MascotFigure.ExpressionOf((EmotePose)it.Value), EmoteUnit, 0.3f);
                fig.Emote((EmotePose)it.Value, 0f);
                _emoteCards.Add((fig, (EmotePose)it.Value));
            }
            else if (IsNone(it))
            {
                var none = Ui.Icon(card, Art.IconSprite(Icon.Close), "Aucun");
                Ui.Place(none.rectTransform, 0.5f, 1, 0, IconY, 96, 96);
                none.color = new Color(1, 1, 1, 0.6f);
            }
            else
            {
                var ic = Ui.Icon(card, Art.ItemIcon(it), "Objet");
                ic.preserveAspect = true;
                // L'image a autant d'air au-dessus qu'en dessous, avant le nom. Les lunettes, larges et basses, prennent toute
                // la largeur ; pas le monocle, aussi haut que large : il sortirait de la carte.
                float box = it.Tab == AvatarTab.Eyewear && it.Value != (int)Accessory.Monocle ? 176f : IconBox;
                Ui.Place(ic.rectTransform, 0.5f, 1, 0, IconY, box, box);
                if (!owned) ic.color = new Color(1, 1, 1, 0.92f);
            }

            NameLabel(card, CardName(it));
            ItemFooter(cref);

            if (owned && it.Unlock != ItemUnlock.Free && !p.seenItems.Contains(it.Key))
            {
                var tag = Ui.Image(card, Art.Pill, Palette.Primary, "Nouveau", true);
                Ui.Place(tag.rectTransform, 0, 1, 8, -8, 120, 44, 0, 1);
                var tt = Ui.Title(tag.transform, Loc.Get("new_tag"), 26);
                Ui.Stretch(tt.rectTransform, 8, 1, 8, 3);
            }
        }

        void PlankCard(PlankSkin s)
        {
            var rarity = s.IsLuxury ? Rarity.Legendary : s.Price >= 2000 ? Rarity.Epic : s.Price >= 600 ? Rarity.Rare : Rarity.Common;
            var cref = CardBase(rarity, out var bg);
            cref.Plank = s;
            var card = bg.rectTransform;
            bg.gameObject.AddComponent<Button>().onClick.AddListener(() => { Ui.Click?.Invoke(); App.TapPlank(s); RefreshLight(); });
            var ic = Ui.Icon(card, MetaUi.PlankPreview(Art, s), "Planche");
            ic.preserveAspect = true;
            Ui.Place(ic.rectTransform, 0.5f, 1, 0, IconY, 196, 140);
            ic.rectTransform.localRotation = Quaternion.Euler(0, 0, 6f);
            NameLabel(card, s.Name(Loc.Language));
            ItemFooter(cref);
        }

        /// <summary>Comment gagner une pièce (texte court pour la carte, ou complet pour le message).</summary>
        public static string Condition(AvatarItem it, bool shortText)
        {
            string k;
            switch (it.Unlock)
            {
                case ItemUnlock.Level: k = "av_cond_level"; break;
                case ItemUnlock.Score: k = "av_cond_score"; break;
                case ItemUnlock.DuelWins: k = "av_cond_duels"; break;
                case ItemUnlock.Season: k = "av_cond_season"; break;
                case ItemUnlock.Golden: k = "av_cond_golden"; break;
                case ItemUnlock.Legends: k = "av_cond_legends"; break;
                case ItemUnlock.Chest: k = "av_cond_chest"; break;
                case ItemUnlock.Pass: k = "av_cond_pass"; break;
                default: return "";
            }
            if (!shortText) k += "_long";
            return Loc.Format(k, it.Unlock == ItemUnlock.Score ? Loc.FormatScore(it.UnlockValue) : it.UnlockValue.ToString());
        }

        // ------------------------------------------------------------------ Toucher

        void Tap(AvatarItem it)
        {
            var p = App.Profile;
            if (AvatarCatalog.Owns(p, it))
            {
                _preview = null;
                App.WearAvatarItem(it);
                RefreshLight();
                return;
            }
            // Pas encore à moi : je l'essaie sur le podium, puis on propose l'achat ou on dit comment la gagner.
            _preview = p.avatar.Clone();
            AvatarCatalog.Wear(_preview, it);
            RefreshLight();
            Reveal(it);
            App.OfferAvatarItem(it, () => { _preview = null; RefreshLight(); });
        }
    }
}
