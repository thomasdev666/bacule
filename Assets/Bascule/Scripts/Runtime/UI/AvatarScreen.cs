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
        const float StageFeetY = -836f;   // pieds de Basile, depuis le haut de l'écran
        const float TabsY = -866f, TabW = 158f, TabH = 112f, TabStep = 170f;
        const float ChipsY = -990f, ChipH = 68f, ChipsWidth = 1032f;
        const float ColorsY = -1070f, GridTop = 1154f, GridTopNoColors = 1070f, GridTopAlone = 990f;
        const int Columns = 4;
        const float CardW = 240f, CardH = 284f, CardGap = 16f;
        // Cartes des emotes : plus hautes, le mini Basile y tient debout au-dessus de son nom.
        const float EmoteCardH = 330f, EmoteUnit = 38f;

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

        static int GroupOf(AvatarTab tab)
        {
            for (int g = 0; g < Groups.Length; g++) if (Array.IndexOf(Groups[g], tab) >= 0) return g;
            return 0;
        }

        AvatarTab _tab = AvatarTab.Skin;
        // Dernier sous-onglet ouvert de chaque grand onglet : on y revient en retouchant le grand onglet.
        readonly AvatarTab[] _lastSub = { AvatarTab.Skin, AvatarTab.Hair, AvatarTab.Top, AvatarTab.Accessory, AvatarTab.Plank, AvatarTab.Emote };
        RectTransform _stage, _figureHolder, _colors, _chips, _grid, _previewPill;
        GridLayoutGroup _gridLayout;
        Text _tabTitle, _tabCount, _coins, _seasonTier;
        RectTransform _seasonFill;
        MascotFigure _figure;
        string _figureCode;
        // Nouvelle tenue en cours de dessin (en arrière-plan) : l'ancienne reste affichée, un petit rond tourne.
        bool _figureWaiting, _emotesWaiting;
        float _waitSince, _figurePop;
        RectTransform _loading;
        sealed class CardRef { public AvatarItem Item; public PlankSkin Plank; public Image Bg; public RoundOutline Ring; public GameObject Footer; }
        readonly List<CardRef> _cards = new List<CardRef>();
        /// <summary>Au-delà, on dessine quand même tout de suite (appareil très lent, fil d'arrière-plan bloqué).</summary>
        const float MaxWait = 4f;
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
            _coins = MetaUi.CoinPill(Safe, Art, out var coinRt, 46, () => App.ShowShop("mon_basile"));
            Ui.Place(coinRt, 1, 1, -36, -60, 250, 96, 1, 1);

            // Podium : ombre ovale, disque lumineux et anneau doré.
            _stage = Ui.Rect("Podium", Safe);
            Ui.Place(_stage, 0.5f, 1, 0, StageFeetY, 10, 10);
            var podium = Ui.Image(_stage, Art.SoftDisc, new Color(0.04f, 0.02f, 0.12f, 0.7f), "Socle");
            Ui.Place(podium.rectTransform, 0.5f, 0.5f, 0, -6, 520, 120);
            var top = Ui.Image(_stage, Art.Circle, ArtCache.Hex("#3B2E8F"), "Disque");
            // Le disque s'arrête juste au-dessus des onglets (866) : son anneau n'est jamais coupé.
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
            _seasonTier = Ui.Title(Safe, "", 38, Palette.Accent, "Palier");
            Ui.Place(_seasonTier.rectTransform, 0, 1, 40, -488, 150, 52, 0, 1);
            _seasonFill = MetaUi.Bar(Safe, Art, Palette.Accent, "BarreSaison");
            var barRt = (RectTransform)_seasonFill.parent;
            Ui.Place(barRt, 0, 1, 46, -544, 138, 20, 0, 1);
            var seasonLabel = Ui.Label(Safe, Loc.Get("season_short"), 30, Palette.Soft);
            Ui.Place(seasonLabel.rectTransform, 0, 1, 40, -570, 150, 44, 0, 1);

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
                Ui.Stretch(ic.rectTransform, 12, 10, 12, 10);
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

            // Sous-onglets du grand onglet ouvert (visage : peau, forme, yeux, sourcils, nez, bouche).
            _chips = Ui.Rect("SousOnglets", Safe);
            Ui.Place(_chips, 0.5f, 1, 0, ChipsY, ChipsWidth, ChipH, 0.5f, 1);

            _colors = Ui.Rect("Couleurs", Safe);
            Ui.Place(_colors, 0.5f, 1, 0, ColorsY, 1032, 72, 0.5f, 1);

            var area = Ui.Rect("Zone", Safe);
            Ui.Stretch(area, 24, GridTop, 24, 20);
            _grid = Ui.Scroll(area, out _);
            var grid = _grid.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(CardW, CardH);
            grid.spacing = new Vector2(CardGap, CardGap);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = Columns;
            grid.childAlignment = TextAnchor.UpperCenter;
            grid.padding = new RectOffset(0, 0, 4, 60);
            _gridLayout = grid;
            var fit = _grid.gameObject.GetComponent<ContentSizeFitter>() ?? _grid.gameObject.AddComponent<ContentSizeFitter>();
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            // Les mini Basile des emotes bougent : la liste a son propre sous-canvas.
            Ui.Isolate(_grid.gameObject);
        }

        public override void Show()
        {
            _preview = null;
            base.Show();
        }

        public override void Hide()
        {
            // Les pièces vues pendant la visite ne sont plus « nouvelles ».
            if (Visible && App != null) MarkSeen(_tab);
            base.Hide();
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
            if (_tab == AvatarTab.Plank || _tab == AvatarTab.Emote) return;
            var colors = TabColors();
            if (colors != null) foreach (var it in colors) Warm(it);
            foreach (var it in AvatarCatalog.Pieces(_tab)) Warm(it);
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
                case 2: return Art.ItemIcon(AvatarCatalog.Get("top.1"));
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
            // Largeur de chaque pastille selon la longueur de son nom ; l'ensemble est centré.
            const float gap = 10f, pad = 44f, perChar = 25f;
            var w = new float[subs.Length];
            float total = gap * (subs.Length - 1);
            for (int i = 0; i < subs.Length; i++) { w[i] = pad + perChar * Loc.Get(TabKey(subs[i])).Length; total += w[i]; }
            float k = Mathf.Min(1f, ChipsWidth / total);
            float x = -total * k * 0.5f;
            for (int i = 0; i < subs.Length; i++)
            {
                var sub = subs[i];
                bool on = sub == _tab;
                float cw = w[i] * k;
                var chip = Ui.Image(_chips, Art.Pill, on ? Palette.Highlight : new Color(0.05f, 0.03f, 0.15f, 0.6f), "Sous_" + sub, true);
                Ui.Place(chip.rectTransform, 0.5f, 0.5f, x + cw * 0.5f, 0, cw, ChipH);
                chip.raycastTarget = true;
                chip.gameObject.AddComponent<Button>().onClick.AddListener(() => { Ui.Click?.Invoke(); SelectTab(sub); });
                var t = Ui.Label(chip.transform, Loc.Get(TabKey(sub)), 44, on ? Color.white : Palette.Soft);
                t.fontStyle = FontStyle.Bold;
                t.horizontalOverflow = HorizontalWrapMode.Overflow;
                Ui.Stretch(t.rectTransform, 14, 4, 14, 6);
                if (!on && NewCount(p, sub) > 0)
                {
                    var dot = Ui.Image(chip.transform, Art.Circle, Palette.Primary, "Nouveau");
                    Ui.Place(dot.rectTransform, 1, 1, 4, 4, 24, 24, 1, 1);
                }
                x += (w[i] + gap) * k;
            }
        }

        // ------------------------------------------------------------------ Podium

        AvatarState Shown => _preview ?? App.Profile.avatar;

        static string CodeOf(AvatarState a) => a.Code + "|" + a.emote;

        void RefreshFigure()
        {
            _previewPill.gameObject.SetActive(_preview != null);
            if (_figure != null && _figureCode == CodeOf(Shown)) { _figureWaiting = false; _loading.gameObject.SetActive(false); return; }
            if (!_figureWaiting) _waitSince = _clock;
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
            _loading.gameObject.SetActive(false);
            // Pas encore dessinée (pièce touchée juste après l'ouverture de l'onglet) : elle passe en tête de file, et
            // la tenue d'avant reste à l'écran jusque-là. Le jeu ne se fige jamais pour dessiner.
            var expression = StageExpression(a);
            if (_figure != null && !Art.LookReady(head, expression, false) && _clock - _waitSince <= MaxWait)
            {
                Art.PrepareLook(head, true, expression, false);
                _figureWaiting = true;
                return;
            }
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
            if (_emotesWaiting && (Art.LookReady(AvatarCatalog.MyHead(App.Profile)) || _clock - _waitSince > MaxWait)) BuildCards();
            if (_figure != null) _figure.Emote((EmotePose)Shown.emote, _clock);
            // Petit rebond quand la nouvelle tenue apparaît.
            if (_figurePop > 0f)
            {
                _figurePop = Mathf.Max(0f, _figurePop - dt * 4f);
                float k = Mathf.Sin(_figurePop * Mathf.PI) * 0.06f;
                _figureHolder.localScale = new Vector3(1f + k, 1f - k * 0.5f, 1f);
            }
            foreach (var (fig, pose) in _emoteCards) fig.Emote(pose, _clock);
        }

        // ------------------------------------------------------------------ Couleurs

        void BuildColors()
        {
            Ui.Clear(_colors);
            var list = TabColors();
            _colors.gameObject.SetActive(list != null && list.Count > 0);
            float gridTop = list != null && list.Count > 0 ? GridTop : Groups[GroupOf(_tab)].Length > 1 ? GridTopNoColors : GridTopAlone;
            ((RectTransform)_grid.parent.parent).offsetMax = new Vector2(-24, -gridTop);
            if (list == null || list.Count == 0) return;
            var p = App.Profile;
            float step = Mathf.Min(86f, 1032f / list.Count), size = Mathf.Min(70f, step - 10f);
            float x0 = -(list.Count - 1) * step * 0.5f;
            for (int i = 0; i < list.Count; i++)
            {
                var it = list[i];
                bool owned = AvatarCatalog.Owns(p, it), worn = AvatarCatalog.Worn(Shown, it);
                var dot = Ui.Image(_colors, Art.Circle, ArtCache.Hex(AvatarCatalog.ColorHex(it)), "Couleur");
                if (it.Key == "col.hat.0")
                {
                    // Le chapeau dans ses couleurs d'origine : pastille blanche barrée d'une petite croix.
                    var orig = Ui.Icon(dot.transform, Art.IconSprite(Icon.Close), "Origine");
                    Ui.Stretch(orig.rectTransform, 16, 16, 16, 16);
                    orig.color = new Color(0.17f, 0.18f, 0.26f, 0.7f);
                }
                Ui.Place(dot.rectTransform, 0.5f, 0.5f, x0 + i * step, 0, worn ? size + 8 : size, worn ? size + 8 : size);
                Ui.Ring(dot, worn ? Color.white : new Color(0, 0, 0, 0.35f), worn ? 6f : 2.5f);
                dot.raycastTarget = true;
                var item = it;
                dot.gameObject.AddComponent<Button>().onClick.AddListener(() => { Ui.Click?.Invoke(); Tap(item); });
                if (!owned)
                {
                    var lockIc = Ui.Icon(dot.transform, Art.IconSprite(it.Unlock == ItemUnlock.Coins ? Icon.Coin : Icon.Lock), "Cadenas");
                    Ui.Place(lockIc.rectTransform, 1, 0, 6, -6, 34, 34, 1, 0);
                }
            }
        }

        // ------------------------------------------------------------------ Cartes

        void BuildCards()
        {
            Ui.Clear(_grid);
            _emoteCards.Clear();
            _cards.Clear();
            var p = App.Profile;
            // Les mini Basile des emotes portent la tenue du joueur : on attend qu'elle soit dessinée (en arrière-plan).
            _emotesWaiting = false;
            if (_tab == AvatarTab.Emote && !Art.LookReady(AvatarCatalog.MyHead(p)) && _clock - _waitSince <= MaxWait)
            {
                Art.PrepareLook(AvatarCatalog.MyHead(p));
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
                    PlankCard(s, own, p.selectedPlank == s.Id);
                }
            }
            else
            {
                foreach (var it in AvatarCatalog.Pieces(_tab))
                {
                    total++;
                    if (AvatarCatalog.Owns(p, it)) owned++;
                    Card(it);
                }
            }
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

        CardRef CardBase(Rarity rarity, bool worn, out Image bg)
        {
            bg = Ui.Image(_grid, Art.Panel, RarityTint(rarity), "Carte", true);
            bg.raycastTarget = true;
            // Reflet en haut de la carte, plus clair : un relief simple.
            var shine = Ui.Image(bg.transform, Art.SoftDisc, new Color(1, 1, 1, 0.14f), "Reflet");
            Ui.Place(shine.rectTransform, 0.5f, 1, 0, -40, 220, 120);
            var r = new CardRef { Bg = bg };
            if (worn) r.Ring = Ui.Ring(bg, Color.white, 6f);
            _cards.Add(r);
            return r;
        }

        /// <summary>Bandeau du bas de la carte : une seule ligne (icône à gauche, texte qui rétrécit s'il le faut).</summary>
        GameObject Footer(Transform card, string text, Icon? icon, Color color)
        {
            var bar = Ui.Image(card, Art.Pill, new Color(0.05f, 0.03f, 0.15f, 0.55f), "Etat", true);
            Ui.Place(bar.rectTransform, 0.5f, 0, 0, 12, 216, 58, 0.5f, 0);
            float left = 14f;
            if (icon.HasValue)
            {
                var ic = Ui.Icon(bar.transform, Art.IconSprite(icon.Value));
                Ui.Place(ic.rectTransform, 0, 0.5f, 14, 0, 36, 36, 0, 0.5f);
                left = 54f;
            }
            var t = Ui.Label(bar.transform, text, 32, color);
            t.fontStyle = FontStyle.Bold;
            t.horizontalOverflow = HorizontalWrapMode.Overflow; // une ligne : le texte rétrécit au lieu de passer à la ligne
            Ui.Stretch(t.rectTransform, left, 4, 12, 4);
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
                SetRing(r, on);
                return;
            }
            var it = r.Item;
            bool owned = AvatarCatalog.Owns(p, it), worn = AvatarCatalog.Worn(p.avatar, it);
            r.Footer = worn ? Footer(card, Loc.Get("av_worn"), Icon.Check, Palette.Play)
                : owned ? Footer(card, Loc.Get("av_wear"), null, Palette.Ink)
                : it.Unlock == ItemUnlock.Coins ? Footer(card, Loc.FormatScore(it.UnlockValue), Icon.Coin, Palette.Accent)
                : Footer(card, Condition(it, true), Icon.Lock, Palette.Soft);
            SetRing(r, worn);
        }

        static void SetRing(CardRef r, bool on)
        {
            if (on && r.Ring == null) r.Ring = Ui.Ring(r.Bg, Color.white, 6f);
            else if (r.Ring != null) r.Ring.enabled = on;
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
            bool worn = AvatarCatalog.Worn(p.avatar, it);
            var cref = CardBase(it.Rarity, worn, out var bg);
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
                Ui.Place(holder, 0.5f, 0, 0, 114, 10, 10);
                var fig = new MascotFigure(holder, Art, AvatarCatalog.MyHead(p), MascotFigure.ExpressionOf((EmotePose)it.Value), EmoteUnit, 0.3f);
                fig.Emote((EmotePose)it.Value, 0f);
                _emoteCards.Add((fig, (EmotePose)it.Value));
            }
            else if (it.Key.EndsWith(".None", StringComparison.Ordinal) && it.Tab != AvatarTab.Hair)
            {
                var none = Ui.Icon(card, Art.IconSprite(Icon.Close), "Aucun");
                Ui.Place(none.rectTransform, 0.5f, 1, 0, -88, 96, 96);
                none.color = new Color(1, 1, 1, 0.6f);
            }
            else
            {
                var ic = Ui.Icon(card, Art.ItemIcon(it), "Objet");
                ic.preserveAspect = true;
                // L'image s'arrête au-dessus du nom. Les lunettes, toujours larges et basses, prennent toute la largeur.
                float box = it.Tab == AvatarTab.Eyewear ? 176f : 156f;
                Ui.Place(ic.rectTransform, 0.5f, 1, 0, -88, box, box);
                if (!owned) ic.color = new Color(1, 1, 1, 0.92f);
            }

            var name = Ui.Label(card, it.Name(Loc.Language), 30, Palette.Ink);
            name.horizontalOverflow = HorizontalWrapMode.Overflow;
            Ui.Place(name.rectTransform, 0.5f, 0, 0, 74, 228, 38, 0.5f, 0);
            ItemFooter(cref);

            if (owned && it.Unlock != ItemUnlock.Free && !p.seenItems.Contains(it.Key))
            {
                var tag = Ui.Image(card, Art.Pill, Palette.Primary, "Nouveau", true);
                Ui.Place(tag.rectTransform, 0, 1, 8, -8, 120, 44, 0, 1);
                var tt = Ui.Title(tag.transform, Loc.Get("new_tag"), 26);
                Ui.Stretch(tt.rectTransform, 8, 1, 8, 3);
            }
        }

        void PlankCard(PlankSkin s, bool owned, bool worn)
        {
            var rarity = s.IsLuxury ? Rarity.Legendary : s.Price >= 2000 ? Rarity.Epic : s.Price >= 600 ? Rarity.Rare : Rarity.Common;
            var cref = CardBase(rarity, worn, out var bg);
            cref.Plank = s;
            var card = bg.rectTransform;
            bg.gameObject.AddComponent<Button>().onClick.AddListener(() => { Ui.Click?.Invoke(); App.TapPlank(s); RefreshLight(); });
            var ic = Ui.Icon(card, MetaUi.PlankPreview(Art, s), "Planche");
            ic.preserveAspect = true;
            Ui.Place(ic.rectTransform, 0.5f, 1, 0, -90, 210, 140);
            ic.rectTransform.localRotation = Quaternion.Euler(0, 0, 6f);
            var name = Ui.Label(card, s.Name(Loc.Language), 30, Palette.Ink);
            name.horizontalOverflow = HorizontalWrapMode.Overflow;
            Ui.Place(name.rectTransform, 0.5f, 0, 0, 74, 228, 38, 0.5f, 0);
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
            App.OfferAvatarItem(it, () => { _preview = null; RefreshLight(); });
        }
    }
}
