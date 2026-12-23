using System.Collections.Generic;
using Bascule.Core;
using UnityEngine;

namespace Bascule
{
    /// <summary>
    /// Transforme les dessins de Bascule.Core (Raster) en sprites Unity, à la demande, et les garde en cache.
    /// Tous les visuels du jeu viennent d'ici : aucune image à importer.
    /// </summary>
    public sealed class ArtCache
    {
        public const int HeadSize = ArtCatalog.HeadSize;
        public const int PortraitSize = ArtCatalog.PortraitSize;
        /// <summary>
        /// Finesse de l'interface : textures dessinées 2 fois plus grandes que leur taille de référence (1080 px de large),
        /// pour rester nettes sur les écrans haute densité (iPhone Pro, iPad). Rien n'est compressé.
        /// </summary>
        public const float UiDensity = ArtCatalog.UiDensity;
        public const int WeightTexture = ArtCatalog.WeightTexture;

        public Sprite Circle { get; private set; }
        public Sprite SoftDisc { get; private set; }
        public Sprite Capsule { get; private set; }
        public Sprite Rounded { get; private set; }
        public Sprite Spark { get; private set; }
        public Sprite Ring { get; private set; }
        public Sprite Puff { get; private set; }
        public Sprite Sweat { get; private set; }
        public Sprite Confetti { get; private set; }
        public Sprite Balloon { get; private set; }
        /// <summary>Hauteur en unités du monde de la montgolfière du 128 (ses trois images partagent ce cadre).</summary>
        public const float BalloonHeight = 3.6f;
        public Sprite BalloonEnvelope { get; private set; }
        public Sprite BalloonBasket { get; private set; }
        public Sprite BalloonFlame { get; private set; }
        public Sprite Pixel { get; private set; }

        // Interface
        public Sprite Button { get; private set; }
        public Sprite Panel { get; private set; }
        public Sprite Pill { get; private set; }
        /// <summary>Verre liquide (à afficher en blanc) et reflet liquide des boutons.</summary>
        public Sprite Glass { get; private set; }
        public Sprite Gloss { get; private set; }
        /// <summary>Bouton rond à icône seule : trait de lumière court et pas de point de lumière sur l'icône.</summary>
        public Sprite ButtonIcon { get; private set; }
        public Sprite GlossIcon { get; private set; }
        public Sprite LevelTube { get; private set; }
        public Sprite Bubble { get; private set; }
        public Sprite Vignette { get; private set; }
        public Sprite Rays { get; private set; }
        /// <summary>Plateau de la roue de la chance (720 px).</summary>
        public Sprite WheelBoard { get; private set; }
        /// <summary>Petite roue du badge de l'accueil (dessinée à sa taille : nette, même en tournant).</summary>
        public Sprite WheelSmall { get; private set; }
        // Refonte premium (DeepArtist) : panneau bleu nuit, puits creusé, puce, barre du bas et onglet, fondu, pastille.
        public Sprite Deep { get; private set; }
        public Sprite Well { get; private set; }
        public Sprite Chip { get; private set; }
        public Sprite NavBar { get; private set; }
        public Sprite NavTab { get; private set; }
        /// <summary>Fondu vertical (transparent en haut, opaque en bas), à teinter.</summary>
        public Sprite Fade { get; private set; }
        /// <summary>Pastille ronde bombée en gris, à teinter (niveau, badges).</summary>
        public Sprite Orb { get; private set; }
        public Sprite Trophy { get; private set; }
        public Sprite Flag { get; private set; }
        public Sprite QuestBadge { get; private set; }
        public Sprite WeekBadge { get; private set; }
        readonly Sprite[] _crests = new Sprite[4];
        /// <summary>Blason d'une division de la ligue (0 Légende … 3 Espoir).</summary>
        public Sprite LeagueCrest(int division) => _crests[Mathf.Clamp(division, 0, _crests.Length - 1)];
        readonly Sprite[] _coinPiles = new Sprite[ArtCatalog.CoinPiles.Length];

        /// <summary>Tas de pièces pour un nombre de pièces gagnées : 1 pièce pour un petit lot, jusqu'à 6 pour un gros.</summary>
        public Sprite CoinPile(int coins)
        {
            int i = coins >= 1000 ? 3 : coins >= 200 ? 2 : coins >= 100 ? 1 : 0;
            return _coinPiles[i];
        }
        public Sprite ChestBase { get; private set; }
        public Sprite ChestLid { get; private set; }

        readonly Dictionary<int, Sprite> _weights = new Dictionary<int, Sprite>();
        readonly Dictionary<int, Sprite> _headBack = new Dictionary<int, Sprite>();
        readonly Dictionary<int, Sprite> _headFront = new Dictionary<int, Sprite>();
        readonly Dictionary<int, Sprite> _portrait = new Dictionary<int, Sprite>();
        readonly Dictionary<int, Sprite> _locked = new Dictionary<int, Sprite>();
        readonly Dictionary<Expression, Sprite> _faces = new Dictionary<Expression, Sprite>();
        readonly Dictionary<Icon, Sprite> _icons = new Dictionary<Icon, Sprite>();
        readonly Dictionary<string, Dictionary<string, Sprite>> _mascot = new Dictionary<string, Dictionary<string, Sprite>>();
        readonly Dictionary<string, Sprite> _scene = new Dictionary<string, Sprite>();

        public void Build()
        {
            Circle = Cached("circle", () => ShapeArtist.Circle(128), 128, Vector4.zero);
            SoftDisc = Cached("softdisc", () => ShapeArtist.SoftDisc(128), 128, Vector4.zero);
            // Capsule horizontale 9-slice : les bouts restent ronds quand on l'étire.
            Capsule = Cached("capsule", () => ShapeArtist.Capsule(256, 64), 64, new Vector4(32, 0, 32, 0));
            Rounded = Cached("rounded", () => ShapeArtist.RoundedSquare(128, 0.25f), 128, new Vector4(40, 40, 40, 40));
            Spark = Cached("spark", () => ShapeArtist.Spark(64), 64, Vector4.zero);
            Ring = Cached("ring", () => ShapeArtist.Ring(128), 128, Vector4.zero);
            Puff = Cached("puff", () => ShapeArtist.Puff(96), 96, Vector4.zero);
            Sweat = Cached("sweat", () => ShapeArtist.SweatDrop(64), 64 / 0.22f, Vector4.zero);
            Confetti = Cached("confetti", () => ShapeArtist.Confetti(32), 32 / 0.18f, Vector4.zero);
            Balloon = Cached("balloon", () => ShapeArtist.Balloon(256, WeightCatalog.Color(128)), 256 / 2.8f, Vector4.zero);
            float bppu = ArtCatalog.BalloonSize / BalloonHeight;
            BalloonEnvelope = Cached("balloon_env", () => BalloonArtist.Draw(ArtCatalog.BalloonSize, WeightCatalog.Color(128), BalloonArtist.Piece.Envelope), bppu, Vector4.zero);
            BalloonBasket = Cached("balloon_basket", () => BalloonArtist.Draw(ArtCatalog.BalloonSize, WeightCatalog.Color(128), BalloonArtist.Piece.Basket), bppu, Vector4.zero);
            BalloonFlame = Cached("balloon_flame", () => BalloonArtist.Draw(ArtCatalog.BalloonSize, WeightCatalog.Color(128), BalloonArtist.Piece.Flame), bppu, Vector4.zero);
            var px = new Raster(4, 4); px.Fill(Rgba.White);
            Pixel = ToSprite(px, 4, Vector4.zero);

            // Les sprites d'interface sont en « pixels de référence » (Canvas 1080 de large) : 100 px par unité.
            const float k = UiDensity, ppu = 100 * UiDensity;
            Button = Cached("ui_button", () => UiArtist.Button(192, 200, k), ppu, new Vector4(64, 66, 64, 64) * k);
            Panel = Cached("ui_panel", () => UiArtist.Panel(200, k), ppu, new Vector4(70, 70, 70, 70) * k);
            Pill = Cached("ui_pill", () => UiArtist.Pill(160, 96, k), ppu, new Vector4(46, 46, 46, 46) * k);
            Glass = Cached("ui_glass", () => UiArtist.Glass(160, 96, k), ppu, new Vector4(46, 46, 46, 46) * k);
            Gloss = Cached("ui_gloss", () => UiArtist.ButtonGloss(192, 200, k), ppu, new Vector4(64, 66, 64, 64) * k);
            ButtonIcon = Cached("ui_button_icon", () => UiArtist.Button(192, 200, k, iconOnly: true), ppu, new Vector4(64, 66, 64, 64) * k);
            GlossIcon = Cached("ui_gloss_icon", () => UiArtist.ButtonGloss(192, 200, k, iconOnly: true), ppu, new Vector4(64, 66, 64, 64) * k);
            LevelTube = Cached("ui_level", () => UiArtist.LevelTube(640, 96, k), ppu, Vector4.zero);
            Bubble = Cached("ui_bubble", () => UiArtist.Bubble((int)(96 * k)), ppu, Vector4.zero);
            Vignette = Cached("ui_vignette", () => UiArtist.Vignette(), 100, Vector4.zero);
            Rays = Cached("ui_rays", () => UiArtist.Rays(), 100, Vector4.zero);
            WheelBoard = Cached("ui_wheel", () => UiArtist.WheelBoard(720), 100, Vector4.zero);
            WheelSmall = Cached("ui_wheel_small", () => UiArtist.WheelBoard(256), 100, Vector4.zero);
            Deep = Cached("ui_deep", () => DeepArtist.Panel(200, k), ppu, new Vector4(62, 74, 62, 62) * k);
            Well = Cached("ui_well", () => DeepArtist.Well(160, 128, k), ppu, new Vector4(42, 42, 42, 42) * k);
            Chip = Cached("ui_chip", () => DeepArtist.Chip(160, 96, k), ppu, new Vector4(46, 46, 46, 46) * k);
            NavBar = Cached("ui_navbar", () => DeepArtist.NavBar(32, 200, k), ppu, Vector4.zero);
            NavTab = Cached("ui_navtab", () => DeepArtist.NavTab(208, 220, k), ppu, new Vector4(44, 0, 44, 44) * k);
            Fade = Cached("ui_fade", () => DeepArtist.Fade(8, 128), 100, Vector4.zero);
            Orb = Cached("ui_orb", () => DeepArtist.Orb(128), 100, Vector4.zero);
            Trophy = Cached("ui_trophy", () => DeepArtist.Trophy(256), 100, Vector4.zero);
            Flag = Cached("ui_flag", () => DeepArtist.Flag(256), 100, Vector4.zero);
            QuestBadge = Cached("ui_quest", () => UiArtist.QuestBadge(256), 100, Vector4.zero);
            WeekBadge = Cached("ui_week", () => UiArtist.WeekBadge(256), 100, Vector4.zero);
            for (int d = 0; d < _crests.Length; d++) { int division = d; _crests[d] = Cached("ui_crest" + d, () => UiArtist.LeagueCrest(division, 256), 100, Vector4.zero); }
            for (int i = 0; i < _coinPiles.Length; i++)
            {
                int count = ArtCatalog.CoinPiles[i];
                _coinPiles[i] = Cached("ui_coins" + count, () => UiArtist.CoinPile(count, 256), 100, Vector4.zero);
            }
            ChestBase = Cached("ui_chest_base", () => UiArtist.ChestBase(512), 100, Vector4.zero);
            ChestLid = Cached("ui_chest_lid", () => UiArtist.ChestLid(512), 100, Vector4.zero, new Vector2(0.5f, 0.03f / 0.42f));
        }

        // ------------------------------------------------------------------ Poids

        /// <summary>Sprite du poids : 1 unité = largeur de la texture ; pivot au centre du corps.</summary>
        public Sprite Weight(int value)
        {
            value = WeightCatalog.Normalize(value);
            if (_weights.TryGetValue(value, out var s)) return s;
            s = Cached("weight" + value, () => WeightArtist.Draw(value, WeightTexture), WeightTexture, Vector4.zero, new Vector2(0.5f, WeightArtist.BodyCenterY));
            _weights[value] = s;
            return s;
        }

        // ------------------------------------------------------------------ Têtes

        float HeadPpu => HeadSize / MascotRig.HeadSize;

        // Calques d'une tête, du fond vers l'avant. Ancienne tête : fond, visage commun, devant. Tête de Mon Basile :
        // fond (peau, nez, détails, barbe du menton), visage choisi, cheveux, sourcils, puis moustache-lunettes-chapeau.
        // Chaque calque a son propre nom : changer de coiffure ne redessine ni le chapeau ni les lunettes.
        public Sprite HeadBack(HeadDef h) => Get(_headBack, "headback", h.LayerKey, () => HeadArtist.Back(h, HeadSize), HeadPpu);
        public Sprite HeadFront(HeadDef h) => Get(_headFront, "headfront", h.HairKey, () => HeadArtist.Front(h, HeadSize, h.Look != null ? 1 : 0), HeadPpu);
        /// <summary>Moustache, lunettes et chapeau d'une tête de Mon Basile ; null s'il n'y en a pas (ou ancienne tête).</summary>
        public Sprite HeadAcc(HeadDef h) => h == null || !h.HasAccLayer ? null : Get(_headAcc, "headacc", h.AccKey, () => HeadArtist.Front(h, HeadSize, 2), HeadPpu);
        readonly Dictionary<int, Sprite> _headAcc = new Dictionary<int, Sprite>();
        /// <summary>Portrait déjà en mémoire, ou null (la collection l'affichera dès qu'il sera prêt, sans bloquer).</summary>
        public Sprite PortraitIfLoaded(HeadDef h, bool locked) => (locked ? _locked : _portrait).TryGetValue(h.Id, out var s) ? s : null;

        /// <summary>Prêt à charger sans dessin (en mémoire ou dans le cache disque).</summary>
        public bool PortraitReady(HeadDef h, bool locked) => PortraitIfLoaded(h, locked) != null || IsReady((locked ? "locked" : "portrait") + h.Id);

        readonly Dictionary<string, Sprite> _items = new Dictionary<string, Sprite>();

        /// <summary>Icône d'une pièce de l'avatar (objet seul), prête dans l'ArtPack. Null pour les couleurs, planches et emotes.</summary>
        Sprite _tabHair, _tabEmote;
        /// <summary>Icône de l'onglet Cheveux de Mon Basile : une coiffure seule.</summary>
        public Sprite TabHair => _tabHair != null ? _tabHair : _tabHair = Cached(ArtCatalog.TabHairKey, ArtCatalog.TabHair, 100f, Vector4.zero);
        /// <summary>Icône de l'onglet Emotes : un Basile qui lève les poings.</summary>
        public Sprite TabEmote => _tabEmote != null ? _tabEmote : _tabEmote = Cached(ArtCatalog.TabEmoteKey, ArtCatalog.TabEmote, 100f, Vector4.zero);

        readonly Sprite[] _seasonHero = new Sprite[ArtCatalog.SeasonHeroes];
        /// <summary>Un des trois Basile de l'annonce de saison (image prête dans l'ArtPack).</summary>
        public Sprite SeasonHero(int i) => _seasonHero[i] != null ? _seasonHero[i] : _seasonHero[i] = Cached(ArtCatalog.SeasonHeroKey(i), () => ArtCatalog.SeasonHero(i), 100f, Vector4.zero);

        Sprite _tabOutfit;
        /// <summary>Icône de l'onglet Tenue : un haut, sans la lueur des cartes.</summary>
        public Sprite TabOutfit => _tabOutfit != null ? _tabOutfit : _tabOutfit = Cached(ArtCatalog.TabOutfitKey, ArtCatalog.TabOutfit, 100f, Vector4.zero);

        public Sprite ItemIcon(AvatarItem it)
        {
            if (it == null || it.IsColor || it.Tab == AvatarTab.Plank || it.Tab == AvatarTab.Emote) return null;
            string key = ArtCatalog.ItemIconKey(it);
            if (_items.TryGetValue(key, out var s)) return s;
            s = Cached(key, () => MascotArtist.ItemIcon(it, ArtCatalog.ItemShowcase, ArtCatalog.ItemIconSize), 100f, Vector4.zero);
            _items[key] = s;
            return s;
        }

        readonly HashSet<int> _askedPortraits = new HashSet<int>();

        /// <summary>
        /// Les portraits des Basile vus dans les classements s'accumulent sur le disque (un par joueur croisé) : au
        /// lancement, on ne garde que les plus récents. Hors du fil principal ; un portrait effacé est redessiné au besoin.
        /// </summary>
        public static void TrimPlayerPortraits(int keep = 150)
        {
            string dir = CacheDir;
            System.Threading.Tasks.Task.Run(() =>
            {
                try
                {
                    var files = new List<System.IO.FileInfo>();
                    foreach (var f in new System.IO.DirectoryInfo(dir).GetFiles("portrait*.rgbz"))
                    {
                        string id = f.Name.Substring(8, f.Name.Length - 8 - 5);
                        if (int.TryParse(id, out int n) && n >= AvatarCatalog.AvatarHeadBase) files.Add(f);
                    }
                    if (files.Count <= keep) return;
                    files.Sort((x, y) => y.LastWriteTimeUtc.CompareTo(x.LastWriteTimeUtc));
                    for (int i = keep; i < files.Count; i++) files[i].Delete();
                }
                catch (System.Exception) { /* dossier absent ou fichier pris : rien de grave */ }
            });
        }

        /// <summary>
        /// Portraits des lignes d'un classement, chargés au fur et à mesure (jamais cinquante dessins d'un coup). Le Basile
        /// d'un joueur n'est pas dans le pack : il est dessiné hors du fil principal, sa ligne garde son rond en attendant.
        /// </summary>
        public void LoadPortraits(List<(UnityEngine.UI.Image image, HeadDef head)> pending, int budget = 2)
        {
            for (int i = 0; i < pending.Count && budget > 0;)
            {
                var (image, head) = pending[i];
                if (image == null || head == null) { pending.RemoveAt(i); continue; }
                bool ready = PortraitReady(head, false);
                if (!ready)
                {
                    if (head.AvatarCode != null && _askedPortraits.Add(head.Id))
                    {
                        PrepareInBackground(new[] { PortraitJob(head, false) });
                        i++; continue;
                    }
                    if (Preparing) { i++; continue; }
                }
                Sprite s;
                try { s = Portrait(head); }
                catch (System.Exception) { s = Portrait(HeadCatalog.Get(0)); }
                image.sprite = s;
                image.color = Color.white;
                pending.RemoveAt(i);
                budget -= ready ? 1 : 2;
            }
        }

        public Sprite Portrait(HeadDef h) => Get(_portrait, "portrait", h.Id, () => HeadArtist.Portrait(h, PortraitSize), 100 * PortraitSize / 256f);
        public Sprite Locked(HeadDef h) => Get(_locked, "locked", h.Id, () => HeadArtist.Portrait(h, PortraitSize).Silhouette(Rgba.FromHex("#2B2D42", 80)), 100 * PortraitSize / 256f);

        public Sprite Flush => FlushOf(null);

        /// <summary>Rougeur de l'effort, à la forme du visage de cette tête.</summary>
        public Sprite FlushOf(HeadDef h)
        {
            var shape = h != null ? h.Shape : FaceShape.Round;
            string key = ArtCatalog.FlushKey(shape);
            if (_looks.TryGetValue(key, out var s)) return s;
            s = Cached(key, () => HeadArtist.Flush(HeadSize, shape), HeadPpu, Vector4.zero);
            _looks[key] = s;
            return s;
        }

        public Sprite Face(Expression e)
        {
            if (_faces.TryGetValue(e, out var s)) return s;
            s = Cached("face_" + e, () => HeadArtist.Face(e, HeadSize), HeadPpu, Vector4.zero);
            _faces[e] = s;
            return s;
        }

        // Visages et sourcils choisis dans Mon Basile, par nom d'image (« face_Grin_3_2_0_0_0 », « brow_Grin_d »).
        readonly Dictionary<string, Sprite> _looks = new Dictionary<string, Sprite>();

        /// <summary>Visage de cette tête pour une expression : le visage de toujours, ou celui choisi dans Mon Basile.</summary>
        public Sprite Face(Expression e, HeadDef h)
        {
            if (h == null || h.Look == null) return Face(e);
            var look = h.Look;
            string key = ArtCatalog.FaceKey(e, look);
            if (_looks.TryGetValue(key, out var s)) return s;
            s = Cached(key, () => HeadArtist.Face(e, HeadSize, look), HeadPpu, Vector4.zero);
            _looks[key] = s;
            return s;
        }

        /// <summary>Sourcils d'une tête de Mon Basile (par-dessus les cheveux) ; null pour une ancienne tête.</summary>
        public Sprite Brows(Expression e, HeadDef h)
        {
            if (h == null || h.Look == null) return null;
            var look = h.Look;
            string key = ArtCatalog.BrowKey(e, look);
            if (_looks.TryGetValue(key, out var s)) return s;
            s = Cached(key, () => HeadArtist.Brows(e, HeadSize, look), HeadPpu, Vector4.zero);
            _looks[key] = s;
            return s;
        }

        Sprite Get(Dictionary<int, Sprite> cache, string kind, int id, System.Func<Raster> draw, float ppu)
        {
            if (cache.TryGetValue(id, out var s)) return s;
            s = Cached(kind + id, draw, ppu, Vector4.zero);
            cache[id] = s;
            return s;
        }

        // ------------------------------------------------------------------ Mascotte

        readonly Dictionary<string, int> _mascotUsers = new Dictionary<string, int>();
        readonly List<string> _mascotSpare = new List<string>();
        /// <summary>Corps gardés en mémoire sans être affichés (retour rapide à la tenue précédente).</summary>
        const int SpareBodies = 2;

        /// <summary>
        /// Corps (tenue) affiché par une mascotte : <paramref name="previous"/> n'est plus utilisé par elle. Avec 63 tenues,
        /// on ne garde en mémoire que les corps affichés et les deux derniers quittés ; les autres sont libérés.
        /// </summary>
        public Dictionary<string, Sprite> UseMascot(string bodyKey, string previous)
        {
            var parts = MascotParts(bodyKey);
            _mascotUsers.TryGetValue(bodyKey, out int n);
            _mascotUsers[bodyKey] = n + 1;
            _mascotSpare.Remove(bodyKey);
            if (!string.IsNullOrEmpty(previous) && previous != bodyKey && _mascotUsers.TryGetValue(previous, out int m))
            {
                if (m <= 1) { _mascotUsers.Remove(previous); _mascotSpare.Add(previous); }
                else _mascotUsers[previous] = m - 1;
            }
            while (_mascotSpare.Count > SpareBodies)
            {
                var old = _mascotSpare[0];
                _mascotSpare.RemoveAt(0);
                if (_mascotUsers.ContainsKey(old) || !_mascot.TryGetValue(old, out var set)) continue;
                _mascot.Remove(old);
                // Avatar : ses images appartiennent à ses trois morceaux (haut, bas, chaussures), que d'autres tenues
                // partagent. On ne libère un morceau que si plus aucune tenue en mémoire ne s'en sert.
                var oldGroups = MascotArtist.GroupKeys(old);
                if (oldGroups != null)
                {
                    var freed = new Dictionary<string, Sprite>();
                    foreach (var g in oldGroups)
                    {
                        bool shared = false;
                        foreach (var other in _mascot.Keys)
                        {
                            var og = MascotArtist.GroupKeys(other);
                            if (og != null && System.Array.IndexOf(og, g) >= 0) { shared = true; break; }
                        }
                        if (shared || !_mascot.TryGetValue(g, out var gs)) continue;
                        _mascot.Remove(g);
                        foreach (var kv in gs) freed[g + "/" + kv.Key] = kv.Value;
                    }
                    set = freed;
                }
                foreach (var sp in set.Values)
                {
                    if (sp == null) continue;
                    var tex = sp.texture;
                    Object.Destroy(sp);
                    if (tex == null) continue;
                    if (tex.name.StartsWith("Bascule_")) Object.Destroy(tex); // créée par le jeu
                    else Resources.UnloadAsset(tex);                          // chargée depuis l'ArtPack
                }
            }
            return parts;
        }

        /// <summary>Pièces du corps pour une couleur de peau (bras, jambes, torse…), pivot sur l'articulation.</summary>
        public Dictionary<string, Sprite> MascotParts(string skinHex)
        {
            if (_mascot.TryGetValue(skinHex, out var parts))
            {
                // Une image détruite (corps libéré) : on recharge ce corps au lieu d'afficher un trou ou un bloc blanc.
                bool alive = true;
                foreach (var sp in parts.Values) if (sp == null) { alive = false; break; }
                if (alive) return parts;
                _mascot.Remove(skinHex);
            }
            // Avatar : le corps s'assemble de trois morceaux (haut, bas, chaussures), chacun gardé à part.
            var groups = MascotArtist.GroupKeys(skinHex);
            if (groups != null)
            {
                parts = new Dictionary<string, Sprite>();
                foreach (var g in groups) foreach (var kv in MascotParts(g)) parts[kv.Key] = kv.Value;
                _mascot[skinHex] = parts;
                return parts;
            }
            parts = new Dictionary<string, Sprite>();
            string skin = skinHex.TrimStart('#');
            // Images dessinées à l'avance, avec leurs pivots.
            var pivots = Resources.Load<TextAsset>("ArtPack/mascot_" + skin + "_pivots");
            if (pivots != null)
            {
                foreach (var line in pivots.text.Split('\n'))
                {
                    var f = line.Trim().Split(' ');
                    if (f.Length < 4) continue;
                    var ci = System.Globalization.CultureInfo.InvariantCulture;
                    var s = FromPack(ArtCatalog.MascotKey(skinHex, f[0]), float.Parse(f[3], ci), Vector4.zero, new Vector2(float.Parse(f[1], ci), float.Parse(f[2], ci)));
                    if (s == null) { parts.Clear(); break; }
                    parts[f[0]] = s;
                }
                if (parts.Count > 0) { _mascot[skinHex] = parts; return parts; }
            }
            // Déjà dessiné (fichiers et pivots en cache) : on recharge sans rien redessiner.
            string meta = System.IO.Path.Combine(CacheDir, "mascot_" + skin + ".meta");
            try
            {
                if (System.IO.File.Exists(meta))
                {
                    foreach (var line in System.IO.File.ReadAllLines(meta))
                    {
                        var f = line.Split(' ');
                        if (f.Length < 4) continue;
                        float px = float.Parse(f[1], System.Globalization.CultureInfo.InvariantCulture);
                        float py = float.Parse(f[2], System.Globalization.CultureInfo.InvariantCulture);
                        float ppu = float.Parse(f[3], System.Globalization.CultureInfo.InvariantCulture);
                        var s = TryLoad("mascot_" + skin + "_" + f[0], ppu, Vector4.zero, new Vector2(px, py));
                        if (s == null) { parts = null; break; }
                        parts[f[0]] = s;
                    }
                    if (parts != null && parts.Count > 0) { _mascot[skinHex] = parts; return parts; }
                    parts = new Dictionary<string, Sprite>();
                }
            }
            catch (System.Exception) { parts = new Dictionary<string, Sprite>(); }

            var lines = new List<string>();
            EnsureSponsorLogos();
            foreach (var kv in MascotArtist.BuildGame(skinHex))
            {
                var p = kv.Value;
                var pivot = new Vector2(p.PivotX / p.Image.Width, p.PivotY / p.Image.Height);
                parts[kv.Key] = Cached("mascot_" + skin + "_" + kv.Key, () => p.Image, p.PixelsPerUnit, Vector4.zero, pivot);
                lines.Add(string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0} {1} {2} {3}", kv.Key, pivot.x, pivot.y, p.PixelsPerUnit));
            }
            try { System.IO.File.WriteAllLines(meta, lines); } catch (System.Exception) { }
            _mascot[skinHex] = parts;
            return parts;
        }

        static bool _sponsorLogos;

        /// <summary>
        /// Logos des partenaires (Resources/Sponsors/&lt;clé&gt;_logo.bytes, PNG) donnés au dessin des tenues. Seulement si un
        /// corps doit être dessiné ici : l'ArtPack contient déjà les tenues avec leur logo (rien à faire au lancement).
        /// </summary>
        static void EnsureSponsorLogos()
        {
            if (_sponsorLogos) return;
            _sponsorLogos = true;
            foreach (var promo in PromoCodes.All)
            {
                if (string.IsNullOrEmpty(promo.Patch) || MascotArtist.HasPatch(promo.Patch)) continue;
                var data = Resources.Load<TextAsset>("Sponsors/" + promo.Patch + "_logo");
                if (data == null) continue;
                var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (tex.LoadImage(data.bytes))
                {
                    // Unity et le Raster ont tous deux l'origine en bas à gauche : copie ligne pour ligne.
                    var px = tex.GetPixels32();
                    var logo = new Raster(tex.width, tex.height);
                    for (int i = 0; i < px.Length; i++) logo.Pixels[i] = new Rgba(px[i].r, px[i].g, px[i].b, px[i].a);
                    MascotArtist.RegisterPatch(promo.Patch, logo);
                }
                Object.Destroy(tex);
                Resources.UnloadAsset(data);
            }
        }

        // ------------------------------------------------------------------ Préparation en arrière-plan

        System.Threading.Tasks.Task _worker = System.Threading.Tasks.Task.CompletedTask;
        int _pendingJobs;

        /// <summary>Vrai tant que des images sont en train d'être dessinées en arrière-plan.</summary>
        public bool Preparing => System.Threading.Volatile.Read(ref _pendingJobs) > 0;

        /// <summary>
        /// Dessine en arrière-plan (sur un autre cœur du processeur) les images pas encore en cache, et les enregistre.
        /// Ensuite, les charger ne coûte presque rien : plus de calcul d'image au milieu d'une partie.
        /// </summary>
        /// <param name="urgent">Vrai : sur un fil à part, sans attendre la file principale (ce que l'écran affiché attend).</param>
        public void PrepareInBackground(IEnumerable<KeyValuePair<string, System.Func<Raster>>> items, bool urgent = false)
        {
            string dir = CacheDir;
#if UNITY_WEBGL && !UNITY_EDITOR
            return; // pas de fils d'exécution sur le web : les images se dessinent à la demande
#else
            var todo = new List<KeyValuePair<string, System.Func<Raster>>>();
            foreach (var it in items)
                if (!InPack(it.Key) && !System.IO.File.Exists(System.IO.Path.Combine(dir, it.Key + ".rgbz"))) todo.Add(it);
            if (todo.Count == 0) return;
            System.Threading.Interlocked.Add(ref _pendingJobs, todo.Count);
            System.Action work = () =>
            {
                foreach (var it in todo)
                {
                    try
                    {
                        string file = System.IO.Path.Combine(dir, it.Key + ".rgbz");
                        if (!System.IO.File.Exists(file))
                        {
                            var r = it.Value();
                            r.BleedEdges();
                            WriteRaw(file, r.Width, r.Height, ToBytes(r));
                        }
                    }
                    catch (System.Exception) { /* l'image sera dessinée à la demande */ }
                    finally { System.Threading.Interlocked.Decrement(ref _pendingJobs); }
                }
            };
            if (urgent) System.Threading.Tasks.Task.Run(work);
            else _worker = _worker.ContinueWith(_ => work(), System.Threading.Tasks.TaskScheduler.Default);
#endif
        }

        // ------------------------------------------------------------------ Avatar : tenue préparée en arrière-plan
        // Changer de tenue dans « Mon Basile » demande un nouveau corps (une douzaine d'images), parfois une nouvelle tête
        // et un nouveau portrait. Les dessiner sur le fil principal bloquait l'écran plusieurs dixièmes de seconde à chaque
        // toucher : on les dessine sur un autre cœur, et l'écran garde l'ancienne tenue jusqu'à ce que la nouvelle soit prête.

        readonly HashSet<string> _bodyBusy = new HashSet<string>();

        /// <summary>Corps prêt à charger sans dessin (en mémoire, dans l'ArtPack ou dans le cache disque).</summary>
        // Corps déjà vérifiés comme prêts : évite de retourner voir le disque à chaque toucher (Mon Basile prépare
        // une vingtaine de tenues à la fois).
        readonly HashSet<string> _bodyKnown = new HashSet<string>();

        public bool BodyReady(string bodyKey)
        {
            if (_bodyKnown.Contains(bodyKey)) return true;
            bool ok = BodyReadyNow(bodyKey);
            if (ok) _bodyKnown.Add(bodyKey);
            return ok;
        }

        bool BodyReadyNow(string bodyKey)
        {
            if (_mascot.ContainsKey(bodyKey)) return true;
            var groups = MascotArtist.GroupKeys(bodyKey);
            if (groups != null)
            {
                foreach (var g in groups) if (!BodyReady(g)) return false;
                return true;
            }
            if (_mascot.ContainsKey(bodyKey) || InPack(ArtCatalog.MascotKey(bodyKey, "torso"))) return true;
            return System.IO.File.Exists(System.IO.Path.Combine(CacheDir, "mascot_" + bodyKey.TrimStart('#') + ".meta"));
        }

        /// <summary>Tête (deux calques), portrait et corps de cette tête : tout se charge sans rien dessiner.</summary>
        /// <param name="only">Une seule expression suffit (le podium de Mon Basile) ; sinon toutes (la partie).</param>
        /// <param name="portrait">Faux : le portrait n'est pas demandé (pièce seulement essayée).</param>
        public bool LookReady(HeadDef h, Expression? only = null, bool portrait = true)
        {
            if (h == null) return true;
            if (!Stored(ArtCatalog.HeadBackKey(h)) || !Stored(ArtCatalog.HeadFrontKey(h))) return false;
            if (h.HasAccLayer && !Stored(ArtCatalog.HeadAccKey(h))) return false;
            if (h.Look != null)
            {
                if (!Stored(ArtCatalog.FlushKey(h.Shape))) return false;
                if (only.HasValue) { if (!FaceStored(only.Value, h.Look)) return false; }
                else foreach (var e in AllExpressions) if (!FaceStored(e, h.Look)) return false;
            }
            if (portrait && !_portrait.ContainsKey(h.Id) && !Stored("portrait" + h.Id)) return false;
            return BodyReady(h.BodyKey);
        }

        static readonly Expression[] AllExpressions = (Expression[])System.Enum.GetValues(typeof(Expression));
        // Images déjà vues prêtes (ArtPack ou cache disque) : on ne retourne pas voir le disque à chaque image affichée.
        readonly HashSet<string> _stored = new HashSet<string>();

        bool Stored(string key)
        {
            if (_stored.Contains(key)) return true;
            if (!IsReady(key)) return false;
            _stored.Add(key);
            return true;
        }

        bool FaceStored(Expression e, FaceLook look) => Stored(ArtCatalog.FaceKey(e, look)) && Stored(ArtCatalog.BrowKey(e, look));

        /// <summary>Dessine en arrière-plan ce qui manque pour afficher cette tête et sa tenue (voir <see cref="LookReady"/>).</summary>
        /// <param name="only">Expression à dessiner (les autres ne le sont pas) ; null = toutes, la demandée d'abord.</param>
        public void PrepareLook(HeadDef h, bool urgent = false, Expression? only = null, bool portrait = true)
        {
            if (h == null || LookReady(h, only, portrait)) return;
            var head = h;
            var jobs = new List<KeyValuePair<string, System.Func<Raster>>>
            {
                new KeyValuePair<string, System.Func<Raster>>(ArtCatalog.HeadBackKey(head), () => HeadArtist.Back(head, HeadSize)),
                new KeyValuePair<string, System.Func<Raster>>(ArtCatalog.HeadFrontKey(head), () => HeadArtist.Front(head, HeadSize, head.Look != null ? 1 : 0)),
            };
            if (head.HasAccLayer) jobs.Add(new KeyValuePair<string, System.Func<Raster>>(ArtCatalog.HeadAccKey(head), () => HeadArtist.Front(head, HeadSize, 2)));
            if (head.Look != null)
            {
                var look = head.Look;
                var shape = head.Shape;
                // L'expression affichée d'abord : le podium n'attend qu'elle.
                var first = only ?? head.Expression;
                void Add(Expression e)
                {
                    jobs.Add(new KeyValuePair<string, System.Func<Raster>>(ArtCatalog.FaceKey(e, look), () => HeadArtist.Face(e, HeadSize, look)));
                    jobs.Add(new KeyValuePair<string, System.Func<Raster>>(ArtCatalog.BrowKey(e, look), () => HeadArtist.Brows(e, HeadSize, look)));
                }
                Add(first);
                jobs.Add(new KeyValuePair<string, System.Func<Raster>>(ArtCatalog.FlushKey(shape), () => HeadArtist.Flush(HeadSize, shape)));
                if (!only.HasValue) foreach (var e in AllExpressions) if (e != first) Add(e);
            }
            if (portrait) jobs.Add(new KeyValuePair<string, System.Func<Raster>>("portrait" + head.Id, () => HeadArtist.Portrait(head, PortraitSize)));
            QueueImages(jobs, urgent);
            var groups = MascotArtist.GroupKeys(h.BodyKey);
            if (groups == null) PrepareBody(h.BodyKey, urgent);
            else foreach (var g in groups) PrepareBody(g, urgent);
        }

        // ------------------------------------------------------------------ File des calques de tête
        // Une seule file, deux fils au plus : ce que l'écran attend (« urgent ») passe toujours devant le préchauffage,
        // et le préchauffage devenu inutile (le joueur a touché autre chose) s'annule avant d'être dessiné. Avant,
        // chaque tenue lançait son propre fil : la pièce touchée attendait derrière des dizaines de dessins.
        readonly List<KeyValuePair<string, System.Func<Raster>>> _imgUrgent = new List<KeyValuePair<string, System.Func<Raster>>>();
        readonly List<KeyValuePair<string, System.Func<Raster>>> _imgBack = new List<KeyValuePair<string, System.Func<Raster>>>();
        readonly HashSet<string> _imgBusy = new HashSet<string>();
        readonly object _imgLock = new object();
        int _imgWorkers;
        // Autant de fils que le téléphone en laisse de libres (2 à 4) : le préchauffage d'un onglet finit deux fois plus vite.
        static readonly int ImgWorkers = Mathf.Clamp(SystemInfo.processorCount - 2, 2, 4);

        void QueueImages(List<KeyValuePair<string, System.Func<Raster>>> jobs, bool urgent)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return; // pas de fils d'exécution sur le web : les images se dessinent à la demande
#else
            string dir = CacheDir;
            int start = 0;
            lock (_imgLock)
            {
                foreach (var it in jobs)
                {
                    if (Stored(it.Key)) continue;
                    if (_imgBusy.Add(it.Key))
                    {
                        System.Threading.Interlocked.Increment(ref _pendingJobs);
                        (urgent ? _imgUrgent : _imgBack).Add(it);
                    }
                    else if (urgent)
                    {
                        // Déjà en attente dans le préchauffage : elle passe devant.
                        int i = _imgBack.FindIndex(x => x.Key == it.Key);
                        if (i >= 0) { _imgUrgent.Add(_imgBack[i]); _imgBack.RemoveAt(i); }
                    }
                }
                int waiting = _imgUrgent.Count + _imgBack.Count;
                while (_imgWorkers < ImgWorkers && _imgWorkers + start < waiting) { _imgWorkers++; start++; }
            }
            for (int w = 0; w < start; w++)
                System.Threading.Tasks.Task.Run(() =>
                {
                    while (true)
                    {
                        KeyValuePair<string, System.Func<Raster>> next;
                        lock (_imgLock)
                        {
                            var list = _imgUrgent.Count > 0 ? _imgUrgent : _imgBack;
                            if (list.Count == 0) { _imgWorkers--; return; }
                            next = list[0];
                            list.RemoveAt(0);
                            // Un fil reste toujours libre pour l'urgent ; le préchauffage prend les autres (un seul fil mettait
                            // plusieurs secondes à préparer un onglet : la pièce touchée n'était presque jamais prête).
                            if (list == _imgBack && _imgWorkers > Mathf.Max(1, ImgWorkers - 1)) { _imgBack.Insert(0, next); _imgWorkers--; return; }
                        }
                        try
                        {
                            string file = System.IO.Path.Combine(dir, next.Key + ".rgbz");
                            if (!System.IO.File.Exists(file))
                            {
                                var r = next.Value();
                                r.BleedEdges();
                                WriteRaw(file, r.Width, r.Height, ToBytes(r));
                            }
                        }
                        catch (System.Exception) { /* l'image sera dessinée à la demande */ }
                        finally
                        {
                            lock (_imgLock) _imgBusy.Remove(next.Key);
                            System.Threading.Interlocked.Decrement(ref _pendingJobs);
                        }
                    }
                });
#endif
        }

        /// <summary>
        /// Oublie le préchauffage pas encore commencé (têtes et corps) : le joueur a touché autre chose, ces images ne
        /// correspondent plus à sa tenue. Ce qui est « urgent » ou déjà en cours de dessin continue.
        /// </summary>
        public void DropBackground()
        {
            lock (_imgLock)
            {
                foreach (var it in _imgBack) { _imgBusy.Remove(it.Key); System.Threading.Interlocked.Decrement(ref _pendingJobs); }
                _imgBack.Clear();
            }
            lock (_bodyLock)
            {
                foreach (var k in _bodyQueue) { _bodyBusy.Remove(k); System.Threading.Interlocked.Decrement(ref _pendingJobs); }
                _bodyQueue.Clear();
            }
        }

        // Les corps se dessinent en arrière-plan sur deux fils au plus (le jeu garde les autres cœurs pour rester
        // fluide). Ceux demandés « en urgence » (la pièce que le joueur vient de toucher) passent devant les autres.
        readonly List<string> _bodyQueue = new List<string>();
        readonly List<string> _bodyUrgent = new List<string>();
        readonly object _bodyLock = new object();
        int _bodyWorkers;
        static readonly int BodyWorkers = Mathf.Clamp(SystemInfo.processorCount - 3, 2, 3);

        void PrepareBody(string key, bool urgent = false)
        {
            if (BodyReady(key)) return;
#if UNITY_WEBGL && !UNITY_EDITOR
            // pas de fils d'exécution sur le web : le corps se dessinera à la demande
#else
            EnsureSponsorLogos(); // fonctions de Unity : sur le fil principal, avant le dessin
            string dir = CacheDir;
            lock (_bodyLock)
            {
                if (_bodyBusy.Add(key))
                {
                    System.Threading.Interlocked.Increment(ref _pendingJobs);
                    (urgent ? _bodyUrgent : _bodyQueue).Add(key);
                }
                else if (urgent && _bodyQueue.Remove(key)) _bodyUrgent.Add(key);
                if (_bodyWorkers >= BodyWorkers || _bodyQueue.Count + _bodyUrgent.Count == 0) return;
                _bodyWorkers++;
            }
            System.Threading.Tasks.Task.Run(() =>
            {
                while (true)
                {
                    string next;
                    lock (_bodyLock)
                    {
                        var list = _bodyUrgent.Count > 0 ? _bodyUrgent : _bodyQueue;
                        if (list.Count == 0) { _bodyWorkers--; return; }
                        // Urgent : le dernier demandé d'abord (la pièce que l'on vient de toucher). Fond : dans l'ordre.
                        int at = list == _bodyUrgent ? list.Count - 1 : 0;
                        next = list[at];
                        list.RemoveAt(at);
                    }
                    DrawBody(next, dir);
                }
            });
#endif
        }

        void DrawBody(string key, string dir)
        {
            string skin = key.TrimStart('#');
            try
            {
                var ci = System.Globalization.CultureInfo.InvariantCulture;
                var lines = new List<string>();
                foreach (var kv in MascotArtist.BuildGame(key))
                {
                    var part = kv.Value;
                    var img = part.Image;
                    float px = part.PivotX / img.Width, py = part.PivotY / img.Height;
                    img.BleedEdges();
                    WriteRaw(System.IO.Path.Combine(dir, "mascot_" + skin + "_" + kv.Key + ".rgbz"), img.Width, img.Height, ToBytes(img));
                    lines.Add(string.Format(ci, "{0} {1} {2} {3}", kv.Key, px, py, part.PixelsPerUnit));
                }
                // Le fichier des pivots en dernier : il dit que toutes les images du corps sont écrites.
                string meta = System.IO.Path.Combine(dir, "mascot_" + skin + ".meta");
                string tmp = meta + ".tmp" + System.Threading.Thread.CurrentThread.ManagedThreadId;
                System.IO.File.WriteAllLines(tmp, lines);
                if (System.IO.File.Exists(meta)) System.IO.File.Delete(tmp); else System.IO.File.Move(tmp, meta);
            }
            catch (System.Exception) { /* le corps sera dessiné à la demande */ }
            finally { System.Threading.Interlocked.Decrement(ref _pendingJobs); }
        }

        /// <summary>Les images de la partie : poids, expressions, rougeur (dessins indépendants de la tête portée).</summary>
        public IEnumerable<KeyValuePair<string, System.Func<Raster>>> GameplayJobs()
        {
            foreach (var v in WeightCatalog.Values)
            {
                int value = v;
                yield return new KeyValuePair<string, System.Func<Raster>>("weight" + value, () => WeightArtist.Draw(value, WeightTexture));
            }
            foreach (Expression e in System.Enum.GetValues(typeof(Expression)))
            {
                var ex = e;
                yield return new KeyValuePair<string, System.Func<Raster>>("face_" + ex, () => HeadArtist.Face(ex, HeadSize));
            }
            foreach (FaceShape f in System.Enum.GetValues(typeof(FaceShape)))
            {
                var shape = f;
                yield return new KeyValuePair<string, System.Func<Raster>>(ArtCatalog.FlushKey(shape), () => HeadArtist.Flush(HeadSize, shape));
            }
        }

        public static KeyValuePair<string, System.Func<Raster>> PortraitJob(HeadDef head, bool locked) => locked
            ? new KeyValuePair<string, System.Func<Raster>>("locked" + head.Id, () => HeadArtist.Portrait(head, PortraitSize).Silhouette(Rgba.FromHex("#2B2D42", 80)))
            : new KeyValuePair<string, System.Func<Raster>>("portrait" + head.Id, () => HeadArtist.Portrait(head, PortraitSize));

        public IEnumerable<KeyValuePair<string, System.Func<Raster>>> HeadJobs(bool portraitsOnly)
        {
            foreach (var h in HeadCatalog.All)
            {
                var head = h;
                yield return new KeyValuePair<string, System.Func<Raster>>("portrait" + head.Id, () => HeadArtist.Portrait(head, PortraitSize));
                yield return new KeyValuePair<string, System.Func<Raster>>("locked" + head.Id, () => HeadArtist.Portrait(head, PortraitSize).Silhouette(Rgba.FromHex("#2B2D42", 80)));
                if (portraitsOnly) continue;
                yield return new KeyValuePair<string, System.Func<Raster>>("headback" + head.Id, () => HeadArtist.Back(head, HeadSize));
                yield return new KeyValuePair<string, System.Func<Raster>>("headfront" + head.Id, () => HeadArtist.Front(head, HeadSize));
            }
        }

        /// <summary>Charge en mémoire une image déjà en cache (null si absente).</summary>
        static Sprite TryLoad(string key, float ppu, Vector4 border, Vector2? pivot)
        {
            if (!IsReady(key)) return null;
            return Cached(key, () => null, ppu, border, pivot);
        }

        // ------------------------------------------------------------------ Décor

        /// <summary>Oublie une image du décor (elle sera rechargée si on en a de nouveau besoin).</summary>
        public void ReleaseScene(string key)
        {
            if (!_scene.TryGetValue(key, out var s)) return;
            _scene.Remove(key);
            if (s == null) return;
            var tex = s.texture;
            Object.Destroy(s);
            if (tex == null) return;
            if (tex.name.StartsWith("Bascule_")) Object.Destroy(tex);
            else Resources.UnloadAsset(tex);
        }

        public Sprite Scene(string key, System.Func<Raster> draw, float ppu, Vector2? pivot = null, Vector4? border = null)
        {
            if (_scene.TryGetValue(key, out var s)) return s;
            s = Cached("scene_" + key, draw, ppu, border ?? Vector4.zero, pivot);
            _scene[key] = s;
            return s;
        }

        // ------------------------------------------------------------------ Icônes

        public Sprite IconSprite(Icon icon)
        {
            if (_icons.TryGetValue(icon, out var s)) return s;
            s = Cached("icon_" + icon, () => UiArtist.DrawIcon(icon, (int)(128 * UiDensity)), 100 * UiDensity, Vector4.zero);
            _icons[icon] = s;
            return s;
        }

        // ------------------------------------------------------------------ Cache disque

        /// <summary>
        /// À augmenter à chaque modification des dessins (Core/*Art*.cs) : les images en cache sont alors redessinées.
        /// </summary>
        public const int ArtVersion = 45;

        static string _cacheDir;

        public static string CacheDir
        {
            get
            {
                if (_cacheDir != null) return _cacheDir;
                _cacheDir = System.IO.Path.Combine(Application.persistentDataPath, "art_v" + ArtVersion);
                try
                {
                    System.IO.Directory.CreateDirectory(_cacheDir);
                    // Nettoie les anciennes versions.
                    foreach (var dir in System.IO.Directory.GetDirectories(Application.persistentDataPath, "art_v*"))
                        if (dir != _cacheDir) System.IO.Directory.Delete(dir, true);
                }
                catch (System.Exception e) { Debug.LogWarning("[Bascule] Cache d'images indisponible : " + e.Message); }
                return _cacheDir;
            }
        }

        /// <summary>
        /// Dessine une image une seule fois : au premier lancement elle est calculée puis enregistrée en PNG,
        /// ensuite elle est simplement rechargée (lancement rapide même sur un téléphone d'entrée de gamme).
        /// </summary>
        // ------------------------------------------------------------------ Images dessinées à l'avance (ArtPack)
        // Tools/ArtPack dessine toutes les images une fois pour toutes dans Resources/ArtPack. Le jeu les charge
        // directement : aucun dessin au lancement (démarrage instantané, pas de pic de mémoire, même sur le web).

        static HashSet<string> _pack;

        static HashSet<string> Pack
        {
            get
            {
                if (_pack != null) return _pack;
                _pack = new HashSet<string>();
                var manifest = Resources.Load<TextAsset>("ArtPack/manifest");
                if (manifest != null)
                    foreach (var line in manifest.text.Split('\n'))
                    {
                        var k = line.Trim();
                        if (k.Length > 0) _pack.Add(k);
                    }
                return _pack;
            }
        }

        public static bool InPack(string key) => Pack.Contains(key);

        static Sprite FromPack(string key, float ppu, Vector4 border, Vector2? pivot)
        {
            if (!InPack(key)) return null;
            var tex = Resources.Load<Texture2D>("ArtPack/" + key);
            if (tex == null) return null;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), pivot ?? new Vector2(0.5f, 0.5f), ppu, 0, SpriteMeshType.FullRect, border);
        }

#if UNITY_EDITOR
        /// <summary>Éditeur seulement : images dessinées sur le fil principal depuis la dernière lecture (pilote d'essais).</summary>
        public static string DrawnOnTheSpot = "";
#endif

        public static Sprite Cached(string key, System.Func<Raster> draw, float pixelsPerUnit, Vector4 border, Vector2? pivot = null)
        {
            var packed = FromPack(key, pixelsPerUnit, border, pivot);
            if (packed != null) return packed;
            Texture2D tex = null;
            string file = FileOf(key);
            try
            {
                if (System.IO.File.Exists(file) && ReadRaw(file, out int w, out int h, out var bytes))
                {
                    tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
                    tex.LoadRawTextureData(bytes);
                    tex.Apply(false, true);
                }
            }
            catch (System.Exception) { tex = null; }

            if (tex == null)
            {
#if UNITY_EDITOR
                var watch = System.Diagnostics.Stopwatch.StartNew();
#endif
                var r = draw();
#if UNITY_EDITOR
                // Pilote d'essais : une image dessinée sur place fige le jeu, on note laquelle.
                DrawnOnTheSpot += key + " " + watch.ElapsedMilliseconds + " ms ; ";
#endif
                if (r == null) return null;
                r.BleedEdges();
                var bytes = ToBytes(r);
                tex = new Texture2D(r.Width, r.Height, TextureFormat.RGBA32, false);
                tex.LoadRawTextureData(bytes);
                tex.Apply(false, true);
                WriteRaw(file, r.Width, r.Height, bytes);
            }
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.name = "Bascule_" + key;
            return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), pivot ?? new Vector2(0.5f, 0.5f), pixelsPerUnit, 0, SpriteMeshType.FullRect, border);
        }

        // ------------------------------------------------------------------ Fichiers du cache
        // Format sans perte : largeur, hauteur, puis les pixels RVBA compressés (Deflate). Lecture et écriture en C# pur :
        // utilisable depuis un fil d'arrière-plan (aucune fonction de Unity), et rechargement sans décodage d'image.

        public static string FileOf(string key) => System.IO.Path.Combine(CacheDir, key + ".rgbz");

        public static bool IsReady(string key) => InPack(key) || System.IO.File.Exists(FileOf(key));

        static byte[] ToBytes(Raster r)
        {
            var bytes = new byte[r.Pixels.Length * 4];
            for (int i = 0; i < r.Pixels.Length; i++)
            {
                var p = r.Pixels[i];
                bytes[4 * i] = p.r; bytes[4 * i + 1] = p.g; bytes[4 * i + 2] = p.b; bytes[4 * i + 3] = p.a;
            }
            return bytes;
        }

        static void WriteRaw(string file, int w, int h, byte[] bytes)
        {
            string tmp = file + "." + System.Threading.Thread.CurrentThread.ManagedThreadId + ".tmp";
            try
            {
                using (var fs = System.IO.File.Create(tmp))
                {
                    var header = new byte[8];
                    System.BitConverter.GetBytes(w).CopyTo(header, 0);
                    System.BitConverter.GetBytes(h).CopyTo(header, 4);
                    fs.Write(header, 0, 8);
                    using (var z = new System.IO.Compression.DeflateStream(fs, System.IO.Compression.CompressionLevel.Fastest))
                        z.Write(bytes, 0, bytes.Length);
                }
                if (System.IO.File.Exists(file)) System.IO.File.Delete(tmp);
                else System.IO.File.Move(tmp, file);
            }
            catch (System.Exception)
            {
                try { if (System.IO.File.Exists(tmp)) System.IO.File.Delete(tmp); } catch (System.Exception) { }
            }
        }

        static bool ReadRaw(string file, out int w, out int h, out byte[] bytes)
        {
            w = h = 0; bytes = null;
            using (var fs = System.IO.File.OpenRead(file))
            {
                var header = new byte[8];
                if (fs.Read(header, 0, 8) != 8) return false;
                w = System.BitConverter.ToInt32(header, 0);
                h = System.BitConverter.ToInt32(header, 4);
                if (w <= 0 || h <= 0 || w > 8192 || h > 8192) return false;
                bytes = new byte[w * h * 4];
                using (var z = new System.IO.Compression.DeflateStream(fs, System.IO.Compression.CompressionMode.Decompress))
                {
                    int read = 0;
                    while (read < bytes.Length)
                    {
                        int n = z.Read(bytes, read, bytes.Length - read);
                        if (n <= 0) return false;
                        read += n;
                    }
                }
            }
            return true;
        }

        static Color32[] ToColors(Raster r)
        {
            var px = new Color32[r.Pixels.Length];
            for (int i = 0; i < px.Length; i++)
            {
                var p = r.Pixels[i];
                px[i] = new Color32(p.r, p.g, p.b, p.a);
            }
            return px;
        }

        // ------------------------------------------------------------------ Conversion

        public static Texture2D ToTexture(Raster r)
        {
            r.BleedEdges();
            var tex = new Texture2D(r.Width, r.Height, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                name = "Bascule_Generated",
            };
            var px = new Color32[r.Pixels.Length];
            for (int i = 0; i < px.Length; i++)
            {
                var p = r.Pixels[i];
                px[i] = new Color32(p.r, p.g, p.b, p.a);
            }
            tex.SetPixels32(px);
            tex.Apply(false, true); // libère la copie mémoire CPU
            return tex;
        }

        public static Sprite ToSprite(Raster r, float pixelsPerUnit, Vector4 border, Vector2? pivot = null)
        {
            var tex = ToTexture(r);
            return Sprite.Create(tex, new Rect(0, 0, r.Width, r.Height), pivot ?? new Vector2(0.5f, 0.5f), pixelsPerUnit, 0,
                SpriteMeshType.FullRect, border);
        }

        public static Color ToColor(Rgba c) => new Color32(c.r, c.g, c.b, c.a);

        public static Color Hex(string hex) => ToColor(Rgba.FromHex(hex));
    }
}
