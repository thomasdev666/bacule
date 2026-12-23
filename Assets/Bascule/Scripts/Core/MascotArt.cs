using System;
using System.Collections.Generic;

namespace Bascule.Core
{
    /// <summary>
    /// Squelette de la mascotte (unités monde, origine entre les pieds au sol).
    /// Partagé par le jeu Unity (MascotView) et les outils d'aperçu, pour que tout tombe juste.
    /// </summary>
    public static class MascotRig
    {
        // Saison 1 : carrure naturelle (MascotArtist.GameFrame) : épaules et hanches plus étroites, pieds moins écartés.
        // Recopié dans Tools/scene_preview.py (RIG).
        public const float HipX = 0.31f, HipY = 1.62f;
        public const float Thigh = 0.7f, Shin = 0.68f;
        public const float AnkleX = 0.42f, AnkleY = 0.34f;
        public const float ShortsY = 1.72f;
        public const float TorsoY = 2.62f;
        public const float ShoulderX = 0.58f, ShoulderY = 3.12f;
        public const float UpperArm = 1.2f, Forearm = 1.18f;
        public const float HeadY = 4.14f;
        /// <summary>Côté du sprite de tête en unités monde.</summary>
        public const float HeadSize = 2.3f;
        public const float CushionY = 4.86f;
        /// <summary>Point d'appui de la planche (dessous de la planche), sans tassement.</summary>
        public const float PivotHeight = 4.96f;
        /// <summary>Distance des mains au pivot le long de la planche.</summary>
        public const float HandReach = 1.02f;
        public const float HandBelow = 0.05f;

        /// <summary>
        /// Cinématique inverse à deux os (épaule → coude → main, hanche → genou → cheville).
        /// Renvoie la position de l'articulation du milieu ; « bendSign » choisit de quel côté elle plie.
        /// </summary>
        public static void TwoBone(float ax, float ay, float tx, float ty, float l1, float l2, float bendSign, out float jx, out float jy)
        {
            float dx = tx - ax, dy = ty - ay;
            float d = (float)Math.Sqrt(dx * dx + dy * dy);
            float maxReach = l1 + l2 - 1e-4f, minReach = Math.Abs(l1 - l2) + 1e-4f;
            float dc = d < minReach ? minReach : d > maxReach ? maxReach : d;
            float baseAngle = (float)Math.Atan2(dy, dx);
            float cos = (l1 * l1 + dc * dc - l2 * l2) / (2 * l1 * dc);
            cos = cos < -1 ? -1 : cos > 1 ? 1 : cos;
            float a = baseAngle + bendSign * (float)Math.Acos(cos);
            jx = ax + (float)Math.Cos(a) * l1;
            jy = ay + (float)Math.Sin(a) * l1;
        }
    }

    /// <summary>Un morceau de la mascotte : image, pivot (en pixels) et densité (pixels par unité).</summary>
    public sealed class Part
    {
        public Raster Image;
        public float PivotX, PivotY;
        public float PixelsPerUnit;
    }

    /// <summary>
    /// Corps de la mascotte : débardeur à l'emblème du jeu, ceinture d'haltérophile, short, chaussettes rayées,
    /// baskets, bras musclés avec bandeaux de poignet. Chaque membre est un sprite séparé articulé par MascotView.
    /// </summary>
    public static partial class MascotArtist
    {
        /// <summary>
        /// Pixels par unité monde : 160 dans le jeu. Seul Tools/ArtPreview le change (le temps d'un export en haute
        /// définition pour la fiche App Store), puis le remet.
        /// </summary>
        public static float U { get => _u > 0f ? _u : 160f; set => _u = value; }
        // Propre à chaque fil d'exécution : les icônes de la boutique (ItemArt) se dessinent à une autre densité pendant
        // qu'un corps se dessine sur un autre fil (ArtPack en parallèle, ArtCache.PrepareLook) ; une valeur partagée
        // donnait des corps dessinés à 160 px par unité mais déclarés à 104, donc trop gros dans le jeu.
        [ThreadStatic] static float _u;

        /// <summary>
        /// Carrure du corps. Par défaut (Natural = false) : le corps du jeu, dessiné à l'identique. Natural = true : la
        /// proposition de corps plus naturel (Tools/maquettes_perso/Rendu), où l'épaule est un rond centré sur
        /// l'articulation, de même rayon et de même trait sur le buste et sur le haut du bras : le bras s'emboîte dans
        /// l'épaule quelle que soit la pose. Le coude et le poignet se raccordent de la même façon.
        /// </summary>
        public sealed class BodyFrame
        {
            public bool Natural;
            /// <summary>Articulation de l'épaule (unités, comme MascotRig.ShoulderX / ShoulderY).</summary>
            public float ShoulderX = 0.58f, ShoulderY = 3.12f;
            /// <summary>Rayons du bras nu : épaule, coude, poignet.</summary>
            public float Cap = 0.215f, Elbow = 0.17f, Wrist = 0.135f;
            /// <summary>Épaisseur d'un vêtement par-dessus la peau.</summary>
            public float Cloth = 0.03f;
            /// <summary>Demi-largeur du buste nu sous les bras et à la taille.</summary>
            public float Chest = 0.55f, Waist = 0.49f;
            /// <summary>Épaisseur du trait, la même sur tout le corps.</summary>
            public float Line = 0.05f;
            /// <summary>Jambes et hanches par rapport au jeu.</summary>
            public float Legs = 0.9f, Hips = 0.86f;
            /// <summary>Dessine les membres sans leur trait (même taille) : la pièce « fondue » posée sur une articulation
            /// pour que le contour ne coupe pas le coude, le genou ni le dessus de l'épaule.</summary>
            public bool NoLine;
            /// <summary>Longueur des bras et des jambes par rapport au squelette (hors partie, sans planche à tenir
            /// au-dessus de la tête, les bras sont plus courts).</summary>
            public float ArmLength = 1f, LegLength = 1f;
        }

        // Propre à chaque fil d'exécution : un corps se dessine en arrière-plan (ArtCache.PrepareLook) pendant qu'un autre
        // se dessine ailleurs, chacun avec sa carrure.
        [ThreadStatic] static BodyFrame _frame;
        public static BodyFrame Frame { get => _frame ??= new BodyFrame(); set => _frame = value; }

        /// <summary>Carrure du jeu depuis la saison 1 : le corps naturel, membres sans trait (voir <see cref="BuildGame"/>).</summary>
        public static BodyFrame GameFrame() => new BodyFrame { Natural = true, NoLine = true, Legs = 1f, Hips = 0.92f };

        /// <summary>Suffixe des pièces « trait » : la silhouette de la pièce, un peu élargie, dans la couleur de son contour.</summary>
        public const string LineSuffix = "_line";

        /// <summary>Pièces qui reçoivent un trait commun (toutes sauf la serviette).</summary>
        public static readonly string[] LinedParts = { "torso", "shorts", "thigh", "shin", "upperArm", "forearm", "hand", "handOpen", "handPeace", "handFlat", "handHeart", "shoe" };

        /// <summary>
        /// Teinte et épaisseur du trait commun. Les mains et les chaussures ont déjà leur propre contour (0,04 environ) : leur
        /// trait ne fait que l'épaissir, dans la même couleur, pour arriver à la même épaisseur que le reste du corps (un seul
        /// contour net, au lieu de deux traits de deux couleurs l'un autour de l'autre).
        /// </summary>
        const float LineTint = 0.86f, OwnLine = 0.012f;
        static bool HasOwnLine(string part) => part == "shoe" || part.StartsWith("hand", StringComparison.Ordinal);

        /// <summary>
        /// Corps du jeu (saison 1) : la carrure naturelle d'un seul tenant. Chaque membre est dessiné sans trait, et chaque
        /// pièce a une seconde image, son trait (<see cref="LineSuffix"/>). Le jeu pose tous les traits d'un groupe (jambes,
        /// buste et haut des bras, avant-bras) sous les pièces de ce groupe : le contour n'apparaît qu'au bord du
        /// personnage, jamais au coude, au genou ni à l'épaule.
        /// </summary>
        public static Dictionary<string, Part> BuildGame(string bodyKey)
        {
            var keep = _frame;
            Frame = GameFrame();
            _trimThigh = _trimShin = _lineShin = _shoeUnder = null;
            try
            {
                var parts = Build(bodyKey);
                float line = Frame.Line * U;
                AddTrim(parts, "thigh", _trimThigh);
                AddTrim(parts, "shin", _trimShin);
                foreach (var key in LinedParts)
                    if (parts.TryGetValue(key, out var p) && p != null)
                    {
                        if (key == "shoe" && _shoeUnder != null && _shoeUnder.Pixels.Length == p.Image.Pixels.Length)
                        {
                            // Chaussure : son image « trait » passe sous la jambe. Elle porte donc aussi l'arrière du col et
                            // l'intérieur de la chaussure : la jambe descend entre l'arrière et le devant du col.
                            var whole = _shoeUnder.Clone();
                            whole.Composite(p.Image);
                            var under = LinePart(new Part { Image = whole, PivotX = p.PivotX, PivotY = p.PivotY, PixelsPerUnit = p.PixelsPerUnit }, OwnLine * U, 0f);
                            under.Image.CompositeAt(_shoeUnder, (int)(under.PivotX - p.PivotX), (int)(under.PivotY - p.PivotY));
                            parts[key + LineSuffix] = under;
                            continue;
                        }
                        if (HasOwnLine(key)) { parts[key + LineSuffix] = LinePart(p, OwnLine * U, 0f); continue; }
                        var src = key == "shin" && _lineShin != null && _lineShin.Pixels.Length == p.Image.Pixels.Length
                            ? new Part { Image = _lineShin, PivotX = p.PivotX, PivotY = p.PivotY, PixelsPerUnit = p.PixelsPerUnit } : p;
                        parts[key + LineSuffix] = LinePart(src, line);
                    }
                return parts;
            }
            finally { _frame = keep; _trimThigh = _trimShin = _lineShin = _shoeUnder = null; }
        }

        /// <summary>Suffixe des pièces « garniture » : ce qui court d'une pièce à l'autre par-dessus l'articulation (bande du jogging, couture du jean).</summary>
        public const string TrimSuffix = "_trim";

        /// <summary>Ajoute la garniture d'une pièce : même taille et même pivot, et jamais hors du tissu (ourlet compris).</summary>
        static void AddTrim(Dictionary<string, Part> parts, string key, Raster trim)
        {
            if (trim == null || !parts.TryGetValue(key, out var p) || p == null) return;
            var fill = p.Image.Pixels; var px = trim.Pixels;
            if (fill.Length != px.Length) return;
            for (int i = 0; i < px.Length; i++) if (px[i].a > fill[i].a) px[i].a = fill[i].a;
            parts[key + TrimSuffix] = new Part { Image = trim, PivotX = p.PivotX, PivotY = p.PivotY, PixelsPerUnit = p.PixelsPerUnit };
        }

        /// <summary>
        /// Vrai si ce corps porte un pantalon (jambe couverte jusqu'à la cheville) : la chaussure se pose alors sous la
        /// jambe et le pantalon tombe par-dessus, avec son ourlet. Jambe nue (short, robe) : la chaussure est par-dessus.
        /// </summary>
        public static bool LongLegs(string bodyKey)
        {
            if (string.IsNullOrEmpty(bodyKey)) return false;
            int av = bodyKey.IndexOf("_a", StringComparison.Ordinal);
            if (av >= 0)
            {
                var a = AvatarCatalog.Parse(bodyKey.Substring(av + 2));
                if (a == null || BareLegs((Bottom)a.bottom)) return false;
                // Robe de fête : sa jupe passe par-dessus les jambes nues, comme un short. (La robe de magicien est une
                // seule pièce avec le buste : dessous, le bas se porte comme d'habitude.)
                var t = AvatarCatalog.Tops[Math.Max(0, Math.Min(AvatarCatalog.Tops.Length - 1, a.top))].Top;
                return t != Top.Dress;
            }
            int h = bodyKey.IndexOf("_h", StringComparison.Ordinal);
            if (h >= 0 && int.TryParse(bodyKey.Substring(h + 2), out int id))
            {
                var o = OutfitCatalog.For(id);
                return o != null && !BareLegs(o.Bottom) && o.Top != Top.Dress;
            }
            return bodyKey.EndsWith("_suit", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Bas porté jambes nues (short, jupe, bermuda) : la chaussure passe par-dessus la jambe, le mollet se voit.</summary>
        public static bool BareLegs(Bottom b) { b = Bottoms.Cut(b); return b == Bottom.Shorts || b == Bottom.Skirt || b == Bottom.Cargo; }

        /// <summary>Chaussures portées pieds nus (ballerines, claquettes) ou qui cachent la chaussette (bottes de pluie).</summary>
        static bool BareAnkles(Core.Shoe s) => s == Core.Shoe.Flats || s == Core.Shoe.Slides || s == Core.Shoe.RainBoots;

        /// <summary>Trait d'une pièce : sa silhouette élargie de <paramref name="width"/> pixels, couleur du bord le plus proche assombrie.</summary>
        static Part LinePart(Part p, float width, float tint = LineTint)
        {
            int pad = (int)Math.Ceiling(width) + 2;
            var img = p.Image.OutlineLayer(width, pad, tint);
            return new Part { Image = img, PivotX = p.PivotX + pad, PivotY = p.PivotY + pad, PixelsPerUnit = p.PixelsPerUnit };
        }

        /// <summary>Le membre en cours, prolongé au-delà de ses deux bouts (voir NatPart).</summary>
        [ThreadStatic] static Shape NatBand;

        /// <summary>
        /// Dessine un membre du corps naturel (ou une manche posée dessus) : trait de l'épaisseur commune, ombre le long du
        /// bord bas et lumière le long du bord haut. Ombre et lumière sont calculées sur le membre prolongé (band) : elles ne
        /// marquent pas ses bouts ronds, donc pas les articulations.
        /// </summary>
        static void NatPart(Raster img, Shape s, Shape band, Rgba color, float size)
        {
            // Sans trait : la forme prend la place du trait, avec la même ombre (aucun liseré ne marque l'articulation).
            if (Frame.NoLine) s = s.Grow(Frame.Line * U);
            else img.Fill(s.Grow(Frame.Line * U), color.Outline());
            if (Toon.Aplat) { img.Fill(s, color); return; }
            img.Fill(s, Paint.Linear(color.Light(1.07f), 0, s.Y1, color.Shade(0.97f), 0, s.Y0));
            img.FillClipped(s, band.Move(0, 0.3f * size).Not(), color.Shadow(0.8f), 0.3f * size);
            img.FillClipped(s, band.Move(0, -0.08f * size).Not(), color.Light(1.35f), 0.15f * size, 0.35f);
        }

        /// <summary>
        /// Une pièce de tissu du buste. Corps du jeu : la forme prend aussi la place du trait et devient la zone où l'on dessine
        /// ensuite (motif, bord côtelé, liseré) : le motif va jusqu'au contour, sans cadre uni autour. Renvoie cette zone.
        /// </summary>
        static Shape Cloth(Raster img, Shape s, Rgba color)
        {
            if (!(Frame.Natural && Frame.NoLine)) { Toon.Part(img, s, color, 2 * U, Body); return s; }
            s = s.Grow(Frame.Line * U);
            Toon.Part(img, s, color, 2 * U, ClothFill);
            return s;
        }

        /// <summary>Toute la largeur d'un membre : place du trait comprise pour le corps du jeu (voir <see cref="Cloth"/>).</summary>
        static Shape Full(Shape limb) => Frame.Natural && Frame.NoLine ? limb.Grow(Frame.Line * U) : limb;

        /// <summary>Centre de l'épaule dans l'image du buste (cx, cy = centre du buste) et rayon du rond d'épaule.</summary>
        static void NatShoulder(float cy, float pad, out float jx, out float jy, out float r)
        {
            jx = Frame.ShoulderX * U; jy = cy + (Frame.ShoulderY - MascotRig.TorsoY) * U; r = (Frame.Cap + pad) * U;
        }

        /// <summary>Épaules du corps naturel : les deux ronds d'épaule et la pente du trapèze jusqu'au cou.</summary>
        static Shape NatShoulders(float cx, float cy, float pad)
        {
            float u = U;
            NatShoulder(cy, pad, out float jx, out float jy, out float r);
            var caps = Shape.Union(Shape.Circle(cx - jx, jy, r), Shape.Circle(cx + jx, jy, r));
            var trap = Shape.Poly(cx - 0.17f * u, cy + 0.9f * u + pad * u, cx + 0.17f * u, cy + 0.9f * u + pad * u, cx + jx, jy + r, cx - jx, jy + r);
            return Shape.Union(caps, trap, Shape.Box(cx, jy, jx, r));
        }

        /// <summary>Buste du corps naturel, des épaules à l'ourlet : plus étroit que les épaules, creux sous les bras.</summary>
        static Shape NatBust(float cx, float cy, float pad, float hemY)
        {
            float u = U;
            NatShoulder(cy, pad, out _, out float jy, out _);
            float c = (Frame.Chest + pad) * u, w = (Frame.Waist + pad) * u;
            var chest = Shape.Poly(cx - c, jy, cx + c, jy, cx + w, cy + hemY * u, cx - w, cy + hemY * u).Grow(0.04f * u);
            return Shape.Smooth(NatShoulders(cx, cy, pad), chest, 0.1f * u);
        }

        public static readonly Rgba Tank = Rgba.FromHex("#E63946");
        public static readonly Rgba ShortsColor = Rgba.FromHex("#2B3A67");
        public static readonly Rgba Leather = Rgba.FromHex("#8B5A2B");
        public static readonly Rgba Gold = Rgba.FromHex("#FFC93C");
        public static readonly Rgba ShoeColor = Rgba.FromHex("#3A86FF");
        public static readonly Rgba Sock = Rgba.FromHex("#FFFFFF");
        public static readonly Rgba Ink = Rgba.FromHex("#2B2D42");

        static readonly Toon.Style BodyNat = new Toon.Style { Outline = 0.025f, Shade = 0.18f, Soft = 0.14f, ShadeStrength = 0.8f, Rim = 0.04f, RimOpacity = 0.45f, Specular = false };
        static Toon.Style Body => Frame.Natural ? (Frame.NoLine ? BodyFill : BodyNat) : BodyGame;
        /// <summary>Buste sans trait (corps d'un seul tenant) : la forme prend la place du trait, dans sa couleur.</summary>
        static readonly Toon.Style BodyFill = new Toon.Style { Outline = 0.025f, LineIsFill = true, Specular = false };
        /// <summary>Tissu du buste : ombre douce sur le côté droit et fine en bas, sans grande bande sombre en travers.</summary>
        static readonly Toon.Style ClothFill = new Toon.Style { Outline = 0f, Shade = 0.05f, ShadeX = -2.3f, Soft = 0.08f, ShadeStrength = 0.82f, Rim = 0.04f, RimOpacity = 0.4f, Specular = false };
        static readonly Toon.Style BodyGame = new Toon.Style { Outline = 0.03f, Shade = 0.18f, Soft = 0.14f, ShadeStrength = 0.8f, Rim = 0.04f, RimOpacity = 0.45f, Specular = false };
        static readonly Toon.Style Limb = new Toon.Style { Outline = 0.06f, Shade = 0.3f, Soft = 0.25f, ShadeStrength = 0.8f, Rim = 0.08f, RimOpacity = 0.4f, Specular = false };

        /// <summary>
        /// Corps pour une clé « peau » ou « peau_suit » (HeadDef.BodyKey) : débardeur de Basile ou costume croisé.
        /// </summary>
        public static Dictionary<string, Part> Build(string bodyKey)
        {
            bool suit = bodyKey.EndsWith("_suit", StringComparison.OrdinalIgnoreCase);
            int cut = bodyKey.IndexOf('_');
            var skin = Rgba.FromHex(cut >= 0 ? bodyKey.Substring(0, cut) : bodyKey);
            // « peau_gU1-0-… » : un seul morceau de la tenue d'un avatar (voir GroupKeys).
            int g = bodyKey.IndexOf("_g", StringComparison.Ordinal);
            if (g >= 0 && bodyKey.Length > g + 3)
            {
                var state = AvatarCatalog.Parse(bodyKey.Substring(g + 3));
                if (state != null)
                {
                    char keep = _only;
                    _only = bodyKey[g + 2];
                    try
                    {
                        var all = AddEmoteHands(BuildOutfit(skin, AvatarCatalog.OutfitOf(state)), skin, state);
                        var mine = new Dictionary<string, Part>();
                        foreach (var kv in all) if (kv.Value != null && GroupOf(kv.Key) == _only) mine[kv.Key] = kv.Value;
                        return mine;
                    }
                    finally { _only = keep; }
                }
            }
            // « peau_a1-0-… » : la tenue d'un avatar (saison 1, AvatarCatalog).
            int av = bodyKey.IndexOf("_a", StringComparison.Ordinal);
            if (av >= 0)
            {
                var state = AvatarCatalog.Parse(bodyKey.Substring(av + 2));
                if (state != null) return AddEmoteHands(BuildOutfit(skin, AvatarCatalog.OutfitOf(state)), skin, state);
            }
            // « peau_h12 » : la tenue de la tête 12.
            int h = bodyKey.IndexOf("_h", StringComparison.Ordinal);
            if (h >= 0 && int.TryParse(bodyKey.Substring(h + 2), out int headId)) return BuildOutfit(skin, OutfitCatalog.For(headId));
            return suit ? BuildSuit(skin) : Build(skin);
        }

        /// <summary>Morceau en cours de dessin ('U' haut, 'L' bas, 'S' chaussures) ; '\0' = le corps entier.</summary>
        [ThreadStatic] static char _only;
        static bool Wanted(char group) => _only == '\0' || _only == group;
        static char GroupOf(string part) =>
            part == "shoe" ? 'S' : part == "shorts" || part.StartsWith("thigh", StringComparison.Ordinal) || part.StartsWith("shin", StringComparison.Ordinal) ? 'L' : 'U';

        /// <summary>
        /// Les trois morceaux du corps d'un avatar, chacun avec sa propre clé : le haut (buste, bras, mains), le bas (bassin,
        /// jambes) et les chaussures. Une clé ne garde que ce dont son morceau dépend : changer de chaussures ne redessine
        /// que les chaussures, et deux tenues qui partagent un haut partagent ses images. Null si ce n'est pas un avatar.
        /// </summary>
        public static string[] GroupKeys(string bodyKey)
        {
            if (string.IsNullOrEmpty(bodyKey)) return null;
            int av = bodyKey.IndexOf("_a", StringComparison.Ordinal);
            if (av < 0) return null;
            var a = AvatarCatalog.Parse(bodyKey.Substring(av + 2));
            if (a == null) return null;
            string skin = bodyKey.Substring(0, av);
            var top = AvatarCatalog.Tops[Math.Max(0, Math.Min(AvatarCatalog.Tops.Length - 1, a.top))].Top;
            // Le bas dépend du haut seulement quand il se voit dessus : chaussettes aux couleurs du haut (short), robes, costume.
            // (la jupe se resserre aussi sous une robe de magicien, voir SkirtPart ; c'est une jambe nue.)
            bool lowerNeedsTop = BareLegs((Bottom)a.bottom) || top == Top.Dress || top == Top.Suit;
            // Jambe nue avec des ballerines ou des claquettes : pas de chaussette, le bas dépend alors de la chaussure.
            bool bareAnkle = BareLegs((Bottom)a.bottom) && top != Top.Dress && BareAnkles((Core.Shoe)a.shoe);
            // Bottes de pluie : leur tige est dessinée sur la jambe (BootShaft), dans la couleur de la chaussure.
            bool shaft = (Core.Shoe)a.shoe == Core.Shoe.RainBoots;
            string Code(int t, int tc, int b, int bc, int s, int sc) => $"{a.skin}-0-0-{t}-{tc}-{b}-{bc}-{s}-{sc}-0";
            return new[]
            {
                skin + "_gU" + Code(a.top, a.topColor, 0, 0, 0, 0),
                skin + "_gL" + Code(lowerNeedsTop ? a.top : 0, lowerNeedsTop ? a.topColor : 0, a.bottom, a.bottomColor, bareAnkle || shaft ? a.shoe : 0, shaft ? a.shoeColor : 0),
                skin + "_gS" + Code(0, 0, 0, 0, a.shoe, a.shoeColor),
            };
        }

        public static Dictionary<string, Part> Build(Rgba skin)
        {
            return new Dictionary<string, Part>
            {
                ["torso"] = Torso(skin),
                // Corps du jeu : le short d'une seule pièce (bassin + jambe du short sur la cuisse), comme celui des avatars.
                ["shorts"] = Frame.Natural && Frame.NoLine ? Hips(Bottom.Shorts, ShortsColor, Rgba.White, new Rgba(0, 0, 0, 0)) : Shorts(),
                ["thigh"] = Frame.Natural && Frame.NoLine ? ShortsThigh(skin, ShortsColor) : Segment(MascotRig.Thigh, 0.29f, 0.22f, skin, null, 0),
                ["shin"] = Shin(skin),
                ["upperArm"] = Segment(MascotRig.UpperArm, 0.24f, 0.18f, skin, null, 1),
                ["forearm"] = Forearm(skin),
                ["hand"] = Hand(skin),
                ["handOpen"] = HandOpen(skin),
                ["shoe"] = Shoe(),
                ["cushion"] = Cushion(),
            };
        }

        static Part Canvas(float wUnits, float hUnits, out Raster img, out float cx, out float cy)
        {
            int w = (int)Math.Ceiling(wUnits * U), h = (int)Math.Ceiling(hUnits * U);
            img = new Raster(w, h);
            cx = w * 0.5f; cy = h * 0.5f;
            return new Part { Image = img, PivotX = cx, PivotY = cy, PixelsPerUnit = U };
        }

        static Part Torso(Rgba skin) => TankTorso(skin, Tank, Rgba.White, Emblem.B, true, Motif.None, Rgba.White);

        /// <summary>Débardeur (couleur, liseré, écusson, ceinture, motif).</summary>
        static Part TankTorso(Rgba skin, Rgba Tank, Rgba trim, Emblem emblem, bool withBelt, Motif motif, Rgba accent)
        {
            var part = Canvas(2.3f, 2.2f, out var img, out float cx, out float cy);
            float u = U;

            // Cou et épaules (peau).
            Toon.Part(img, Shape.Tapered(cx, cy + 0.5f * u, 0.26f * u, cx, cy + 0.95f * u, 0.24f * u), skin, u, Body);
            var shoulders = Shape.Smooth(
                Shape.Smooth(Shape.Circle(cx - 0.78f * u, cy + 0.55f * u, 0.3f * u), Shape.Circle(cx + 0.78f * u, cy + 0.55f * u, 0.3f * u), 0.2f * u),
                Shape.Poly(cx - 0.82f * u, cy + 0.66f * u, cx + 0.82f * u, cy + 0.66f * u, cx + 0.6f * u, cy + 0.05f * u, cx - 0.6f * u, cy + 0.05f * u).Grow(0.08f * u), 0.3f * u);
            if (Frame.Natural) shoulders = NatBust(cx, cy, 0f, 0.1f);
            Cloth(img, shoulders, skin);
            // Ombre du menton sur le cou.
            if (skin.a > 0) img.Fill(Shape.Ellipse(cx, cy + 0.82f * u, 0.3f * u, 0.12f * u), skin.Shadow(0.7f).WithAlpha(0.6f), 0.08f * u);

            // Débardeur.
            var tank = Shape.Smooth(
                Shape.Poly(cx - 0.6f * u, cy + 0.45f * u, cx + 0.6f * u, cy + 0.45f * u, cx + 0.62f * u, cy - 0.86f * u, cx - 0.62f * u, cy - 0.86f * u).Grow(0.06f * u),
                Shape.Union(Shape.Capsule(cx - 0.42f * u, cy + 0.4f * u, cx - 0.46f * u, cy + 0.68f * u, 0.14f * u),
                    Shape.Capsule(cx + 0.42f * u, cy + 0.4f * u, cx + 0.46f * u, cy + 0.68f * u, 0.14f * u)), 0.12f * u);
            if (Frame.Natural)
            {
                // Débardeur du corps naturel : le buste jusqu'aux emmanchures, deux bretelles sur le trapèze.
                NatShoulder(cy, 0f, out _, out float jy, out float r);
                float c = (Frame.Chest + 0.02f) * u, w = (Frame.Waist + 0.02f) * u;
                tank = Shape.Smooth(
                    Shape.Poly(cx - c, jy - r * 0.55f, cx + c, jy - r * 0.55f, cx + w, cy - 0.86f * u, cx - w, cy - 0.86f * u).Grow(0.04f * u),
                    Shape.Union(Shape.Capsule(cx - 0.36f * u, jy - r * 0.5f, cx - 0.34f * u, cy + 0.66f * u, 0.125f * u),
                        Shape.Capsule(cx + 0.36f * u, jy - r * 0.5f, cx + 0.34f * u, cy + 0.66f * u, 0.125f * u)), 0.12f * u);
            }
            tank = Shape.Subtract(tank, Shape.Ellipse(cx, cy + 0.62f * u, 0.3f * u, 0.36f * u));
            tank = Cloth(img, tank, Tank);
            ApplyMotif(img, tank, motif, Tank, accent, false, cy - 0.95f * u);
            // Liseré blanc autour de l'encolure (par-dessus le motif), jusqu'au bord du tissu.
            img.FillClipped(tank, Shape.Ellipse(cx, cy + 0.62f * u, 0.37f * u, 0.43f * u), trim, 1f);
            Folds(img, tank, Tank, cx, cy);

            // Emblème : un « B » dans un rond blanc.
            float ey = cy - 0.18f * u;
            if (emblem != Emblem.B && emblem != Emblem.Patch && emblem != Emblem.None) DrawEmblem(img, emblem, cx, ey, 0.29f * u, trim, Tank);
            if (emblem == Emblem.B) {
            Toon.Part(img, Shape.Circle(cx, ey, 0.29f * u), trim, 0.6f * u, new Toon.Style { Outline = 0.05f, OutlineColor = Tank.Outline(), Shade = 0.15f, Soft = 0.2f, Rim = 0f, Specular = false });
            var stem = Shape.Box(cx - 0.07f * u, ey, 0.045f * u, 0.17f * u, 0.015f * u);
            var bowlTop = Shape.Subtract(Shape.Box(cx + 0.0f * u, ey + 0.08f * u, 0.12f * u, 0.09f * u, 0.08f * u), Shape.Box(cx - 0.0f * u, ey + 0.08f * u, 0.045f * u, 0.025f * u, 0.02f * u));
            var bowlBot = Shape.Subtract(Shape.Box(cx + 0.01f * u, ey - 0.075f * u, 0.135f * u, 0.095f * u, 0.085f * u), Shape.Box(cx + 0.005f * u, ey - 0.075f * u, 0.055f * u, 0.03f * u, 0.025f * u));
            var letter = Shape.Union(stem, Shape.Intersect(Shape.Union(bowlTop, bowlBot), Shape.HalfPlane(-1, 0, -(cx - 0.11f * u))));
            img.Fill(letter, Tank.Shade(0.95f));
            }

            if (withBelt) LifterBelt(img, cx, cy - 0.84f * u);
            part.PivotY = cy;
            return part;
        }

        /// <summary>Ceinture d'haltérophile en cuir, boucle dorée.</summary>
        static void LifterBelt(Raster img, float cx, float by)
        {
            float u = U;
            var belt = Shape.Box(cx, by, (Frame.Natural ? Frame.Waist + 0.09f : 0.7f) * u, 0.17f * u, 0.07f * u);
            Toon.Part(img, belt, Leather, u, new Toon.Style { Outline = 0.05f, Shade = 0.25f, Soft = 0.2f, Rim = 0.06f, RimOpacity = 0.5f, Specular = false });
            for (int i = -6; i <= 6; i++)
            {
                if (Math.Abs(i) <= 1) continue;
                img.FillClipped(belt, Shape.Box(cx + i * 0.1f * u, by + 0.11f * u, 0.025f * u, 0.008f * u), Leather.Light(1.4f).WithAlpha(0.8f), 1f);
                img.FillClipped(belt, Shape.Box(cx + i * 0.1f * u, by - 0.11f * u, 0.025f * u, 0.008f * u), Leather.Light(1.4f).WithAlpha(0.8f), 1f);
            }
            var buckle = Shape.Subtract(Shape.Box(cx, by, 0.2f * u, 0.15f * u, 0.04f * u), Shape.Box(cx, by, 0.11f * u, 0.07f * u, 0.02f * u));
            Toon.Part(img, buckle, Gold, 0.5f * u, new Toon.Style { Outline = 0.06f, Shade = 0.2f, Soft = 0.15f, Rim = 0.06f, RimOpacity = 0.6f, Specular = true, SpecSize = 0.1f });
            img.Fill(Shape.Box(cx + 0.02f * u, by, 0.12f * u, 0.02f * u, 0.01f * u), Gold.Shade(0.7f));
        }

        static Part Shorts() => Shorts(ShortsColor);

        static Part Shorts(Rgba ShortsColor)
        {
            var part = Canvas(1.9f, 1.2f, out var img, out float cx, out float cy);
            float u = U;
            float hx = (Frame.Natural ? Frame.Hips : 1f) * u;   // largeur des hanches
            var waist = Shape.Box(cx, cy + 0.2f * u, 0.64f * hx, 0.22f * u, 0.12f * u);
            var legL = Shape.Box(cx - 0.36f * hx, cy - 0.12f * u, 0.32f * hx, 0.3f * u, 0.12f * u, -10f);
            var legR = Shape.Box(cx + 0.36f * hx, cy - 0.12f * u, 0.32f * hx, 0.3f * u, 0.12f * u, 10f);
            var shorts = Shape.Smooth(waist, Shape.Union(legL, legR), 0.15f * u);
            Toon.Part(img, shorts, ShortsColor, 1.4f * u, Body);
            // Bandes blanches sur les côtés et pli entre les jambes.
            img.FillClipped(shorts, Shape.Capsule(cx - 0.62f * hx, cy + 0.3f * u, cx - 0.74f * hx, cy - 0.38f * u, 0.04f * u), Rgba.White, 1f);
            img.FillClipped(shorts, Shape.Capsule(cx + 0.62f * hx, cy + 0.3f * u, cx + 0.74f * hx, cy - 0.38f * u, 0.04f * u), Rgba.White, 1f);
            img.FillClipped(shorts, Shape.Capsule(cx, cy - 0.05f * u, cx, cy - 0.45f * u, 0.03f * u), ShortsColor.Outline(), 2f);
            part.PivotY = cy;
            return part;
        }

        /// <summary>Membre dessiné à l'horizontale, articulation de départ au pivot.</summary>
        static Part Segment(float length, float ra, float rb, Rgba skin, Action<Raster, Shape, float, float> extra, int bicep)
        {
            if (Frame.Natural)
            {
                // Corps naturel : les rayons viennent de la carrure, pour que chaque pièce se raccorde à la suivante
                // (épaule = rond du buste, coude et poignet de même rayon des deux côtés) ; pas de biceps.
                bool upper = length == MascotRig.UpperArm, fore = length == MascotRig.Forearm;
                if (upper) { float t = ra > 0.25f ? Frame.Cloth : 0f; ra = Frame.Cap + t; rb = Frame.Elbow + t; }
                else if (fore) { float t = ra > 0.2f ? Frame.Cloth : 0f; ra = Frame.Elbow + t; rb = Frame.Wrist + t; }
                else { ra *= Frame.Legs; rb *= Frame.Legs; }
                length *= upper || fore ? Frame.ArmLength : Frame.LegLength;
                float padN = 0.1f;
                var partN = Canvas(length + ra + rb + padN * 2, Math.Max(ra, rb) * 2 + padN * 2, out var imgN, out _, out float cyN);
                float axN = (padN + ra) * U, bxN = axN + length * U;
                var limbN = Shape.Tapered(axN, cyN, ra * U, bxN, cyN, rb * U);
                float ext = 2f * U, slope = (rb - ra) / length;
                NatBand = Shape.Poly(axN - ext, cyN + (ra * U - slope * ext), bxN + ext, cyN + (rb * U + slope * ext), bxN + ext, cyN - (rb * U + slope * ext), axN - ext, cyN - (ra * U - slope * ext));
                NatPart(imgN, limbN, NatBand, skin, ra * 2.4f * U);
                extra?.Invoke(imgN, limbN, axN, bxN);
                partN.PivotX = axN; partN.PivotY = cyN;
                return partN;
            }
            float pad = 0.08f;
            float w = length + ra + rb + pad * 2, h = Math.Max(ra, rb) * 2 + pad * 2 + (bicep > 0 ? 0.12f : 0f);
            var part = Canvas(w, h, out var img, out _, out float cy);
            float u = U;
            float ax = (pad + ra) * u, bx = ax + length * u;
            var limb = Shape.Tapered(ax, cy, ra * u, bx, cy, rb * u);
            if (bicep > 0) limb = Shape.Smooth(limb, Shape.Ellipse(ax + length * 0.42f * u, cy + 0.06f * u, 0.32f * u, ra * 0.95f * u), 0.12f * u);
            Toon.Part(img, limb, skin, ra * 2.4f * u, Limb);
            extra?.Invoke(img, limb, ax, bx);
            part.PivotX = ax; part.PivotY = cy;
            return part;
        }

        static Part Shin(Rgba skin) => Shin(skin, Sock, Tank);

        /// <summary>Rayon de la cheville nue du corps du jeu (sans le trait) : plus étroite que le col des chaussures.</summary>
        const float BareAnkle = 0.115f;

        static Part Shin(Rgba skin, Rgba Sock, Rgba Tank) =>
            // Corps du jeu : la cheville est plus fine, elle entre dans le col de la chaussure.
            Segment(MascotRig.Shin, 0.22f, Frame.Natural && Frame.NoLine ? BareAnkle : 0.16f, skin, (img, limb, ax, bx) =>
            {
                float u = U;
                if (Frame.Natural && Frame.NoLine) { if (Sock.a > 0) NatSock(img, limb, ax, bx, skin, Sock, Tank); return; }
                var sock = Shape.Intersect(limb.Grow(0.01f * u), Shape.HalfPlane(-1, 0, -(ax + (bx - ax) * 0.45f)));
                Toon.Part(img, Shape.Intersect(limb, Shape.HalfPlane(-1, 0, -(ax + (bx - ax) * 0.45f))), Sock, 0.4f * u, Limb);
                for (int i = 0; i < 2; i++)
                {
                    float x = ax + (bx - ax) * (0.52f + i * 0.1f);
                    img.FillClipped(sock, Shape.Box(x, 0, 0.025f * u, 10 * u), Tank, 1f);
                }
            }, 0);

        /// <summary>
        /// Tout ce qui est après la ligne arrondie qui coupe un membre à l'abscisse x (membre dessiné à l'horizontale) :
        /// la ligne descend de <paramref name="sag"/> au milieu, comme le bord d'un tube vu d'un peu au-dessus (haut d'une
        /// chaussette, ourlet d'un short). half : demi-largeur du membre à cet endroit.
        /// </summary>
        static Shape RoundCut(float x, float mid, float half, float sag)
        {
            float r = (half * half + sag * sag) / (2f * sag);
            return Shape.Circle(x + sag - r, mid, r).Not();
        }

        /// <summary>Image dont on tire le trait du tibia quand il porte une chaussette (voir NatSock) ; null sinon.</summary>
        [ThreadStatic] static Raster _lineShin;

        /// <summary>
        /// Chaussette du corps du jeu : un tube de tricot un peu plus épais que la jambe (son contour est celui de la jambe,
        /// rien ne dépasse), bord du haut arrondi qui fait le tour du mollet, bord côtelé à deux bandes de la couleur du
        /// haut, ombre de volume du côté intérieur. Elle descend dans la chaussure.
        /// </summary>
        static void NatSock(Raster img, Shape limb, float ax, float bx, Rgba skin, Rgba sock, Rgba stripe)
        {
            float u = U, mid = img.Height * 0.5f, line = Frame.Line * u, knit = 0.016f * u;
            float x0 = ax + (bx - ax) * 0.43f, half = 0.26f * u, sag = 0.045f * u;
            var leg = limb.Grow(line + knit);
            var tube = Shape.Intersect(leg, RoundCut(x0, mid, half, sag));
            // Le trait de la jambe garde sa couleur le long de la chaussette (un seul contour sombre du genou à la
            // chaussure, au lieu d'un trait gris clair autour du blanc) : il est calculé sur la jambe sans le tricot.
            if (skin.a > 0) { _lineShin = img.Clone(); _lineShin.Fill(tube, skin); }
            img.Fill(tube, sock);
            // Volume : même ombre que la jambe (côté intérieur), en plus doux, et un peu de lumière de l'autre côté.
            var band = NatBand.Grow(line + knit);
            img.FillClipped(tube, band.Move(0, 0.13f * u).Not(), sock.Shadow(0.74f), 0.13f * u);
            img.FillClipped(tube, band.Move(0, -0.045f * u).Not(), sock.Light(1.2f), 0.06f * u, 0.5f);
            // Bord côtelé : deux bandes de couleur qui suivent l'arrondi, sans toucher le contour.
            var c = Contrast(stripe, sock);
            var inside = Shape.Intersect(limb.Grow(line + knit - 0.012f * u), tube);
            for (int i = 0; i < 2; i++)
            {
                float a = x0 + (0.06f + i * 0.085f) * u;
                img.FillClipped(inside, Shape.Subtract(RoundCut(a, mid, half, sag), RoundCut(a + 0.046f * u, mid, half, sag)), c, 1f);
                img.FillClipped(inside, Shape.Intersect(Shape.Subtract(RoundCut(a, mid, half, sag), RoundCut(a + 0.046f * u, mid, half, sag)), band.Move(0, 0.13f * u).Not()), c.Shadow(0.8f), 0.13f * u);
            }
            // Fin du bord côtelé : une maille plus sombre.
            float cuff = x0 + 0.215f * u;
            img.FillClipped(tube, Shape.Subtract(RoundCut(cuff, mid, half, sag), RoundCut(cuff + 0.014f * u, mid, half, sag)), sock.Shadow(0.7f), 1f, 0.7f);
            // Le bord net du tricot sur la peau, de l'épaisseur des autres traits intérieurs du corps.
            img.FillClipped(Shape.Union(limb.Grow(line), tube), Shape.Subtract(RoundCut(x0 - 0.6f * line, mid, half, sag), RoundCut(x0, mid, half, sag)), sock.Outline(), 1f);
        }

        static Part Forearm(Rgba skin) => Forearm(skin, Tank, Rgba.White);

        static Part Forearm(Rgba skin, Rgba Tank, Rgba stripe) =>
            Segment(MascotRig.Forearm, 0.19f, 0.15f, skin, (img, limb, ax, bx) =>
            {
                float u = U;
                float x0 = ax + (bx - ax) * 0.78f, x1 = ax + (bx - ax) * 0.98f;
                var band = Shape.Intersect(limb.Grow(0.02f * u), Shape.Intersect(Shape.HalfPlane(-1, 0, -x0), Shape.HalfPlane(1, 0, x1)));
                Toon.Part(img, band, Tank, 0.4f * u, Limb);
                img.FillClipped(band, Shape.Box((x0 + x1) * 0.5f, 0, 0.022f * u, 10 * u), stripe, 1f);
            }, 0);

        /// <summary>Main qui agrippe la planche (vue de face, poing fermé dessus).</summary>
        static Part Hand(Rgba skin)
        {
            var part = Canvas(0.7f, 0.6f, out var img, out float cx, out float cy);
            float u = U;
            var palm = Shape.Box(cx, cy - 0.02f * u, 0.2f * u, 0.17f * u, 0.12f * u);
            var st = new Toon.Style { Outline = 0.06f, Shade = 0.25f, Soft = 0.2f, ShadeStrength = 0.8f, Rim = 0.06f, RimOpacity = 0.4f, Specular = false };
            // Corps naturel : le trait de la main se rapproche de celui du corps (il était trois fois plus fin sur les doigts).
            var doigt = Frame.Natural ? new Toon.Style { Outline = 0.15f, Shade = 0.25f, Soft = 0.2f, ShadeStrength = 0.8f, Rim = 0.06f, RimOpacity = 0.4f, Specular = false } : st;
            if (Frame.Natural) st = new Toon.Style { Outline = 0.08f, Shade = 0.25f, Soft = 0.2f, ShadeStrength = 0.8f, Rim = 0.06f, RimOpacity = 0.4f, Specular = false };
            Toon.Part(img, palm, skin, 0.5f * u, st);
            for (int i = 0; i < 4; i++)
            {
                float fx = cx - 0.15f * u + i * 0.1f * u;
                Toon.Part(img, Shape.Capsule(fx, cy + 0.08f * u, fx, cy + 0.15f * u, 0.058f * u), skin, 0.18f * u, doigt);
            }
            Toon.Part(img, Shape.Capsule(cx - 0.2f * u, cy - 0.04f * u, cx - 0.08f * u, cy + 0.05f * u, 0.065f * u), skin.Shade(0.95f), 0.2f * u, doigt);
            return part;
        }

        /// <summary>
        /// Main ouverte, paume de face, pour les emotes (saluer, hausser les épaules) : quatre doigts écartés, le pouce vers la
        /// tête. Même pivot, même taille de paume et même trait que le poing : elle le remplace au bout de l'avant-bras.
        /// </summary>
        static Part HandOpen(Rgba skin)
        {
            var part = Canvas(1.0f, 1.0f, out var img, out float cx, out float cy);
            float u = U;
            // Doigts : base sur le haut de la paume, bout écarté en éventail ; le majeur est le plus long.
            var fingers = new (float x, float y, float tx, float ty, float r)[]
            {
                (-0.115f, 0.1f, -0.185f, 0.315f, 0.055f), (-0.04f, 0.12f, -0.062f, 0.375f, 0.057f),
                (0.04f, 0.12f, 0.062f, 0.36f, 0.056f), (0.115f, 0.09f, 0.178f, 0.28f, 0.052f),
            };
            var palm = Shape.Smooth(Shape.Ellipse(cx, cy + 0.02f * u, 0.185f * u, 0.18f * u), Shape.Box(cx, cy + 0.09f * u, 0.17f * u, 0.07f * u, 0.06f * u), 0.05f * u);
            var thumb = Shape.Union(Shape.Tapered(cx - 0.08f * u, cy - 0.05f * u, 0.085f * u, cx - 0.2f * u, cy + 0.045f * u, 0.064f * u),
                Shape.Tapered(cx - 0.2f * u, cy + 0.045f * u, 0.064f * u, cx - 0.275f * u, cy + 0.15f * u, 0.054f * u));
            Shape hand = Shape.Smooth(palm, thumb, 0.04f * u);
            foreach (var f in fingers) hand = Shape.Smooth(hand, Shape.Tapered(cx + f.x * u, cy + f.y * u, f.r * u, cx + f.tx * u, cy + f.ty * u, f.r * 0.92f * u), 0.025f * u);
            Toon.Part(img, hand, skin, 0.5f * u, new Toon.Style { Outline = 0.08f, Shade = 0.07f, Soft = 0.12f, ShadeStrength = 0.82f, Rim = 0.05f, RimOpacity = 0.45f, Specular = false });
            // Creux de la paume et pli du pouce, base des doigts : des traits doux de la couleur de l'ombre.
            var fold = skin.Shadow(0.6f);
            img.FillClipped(hand, Shape.Ellipse(cx + 0.025f * u, cy + 0.01f * u, 0.09f * u, 0.07f * u), skin.Shadow(0.86f), 0.07f * u, 0.7f);
            img.FillClipped(hand, Shape.Arc(cx - 0.135f * u, cy - 0.055f * u, 0.13f * u, -35f, 62f, 0.02f * u), fold, 1.5f, 0.75f);
            for (int i = 0; i < 3; i++)
            {
                float x = cx + (-0.079f + i * 0.079f) * u, y = cy + (i == 1 ? 0.155f : 0.14f) * u;
                img.FillClipped(hand, Shape.Tapered(x, y + 0.03f * u, 0.011f * u, x * 0.93f + cx * 0.07f, y - 0.03f * u, 0.005f * u), fold, 1.5f, 0.75f);
            }
            return part;
        }

        /// <summary>
        /// Les mains des emotes du passe de saison (V, main à plat, demi-cœur) : pour les avatars seulement, les anciennes
        /// têtes ne font pas d'emote. Rien à faire si le haut n'est pas dessiné (bas ou chaussures seuls).
        /// </summary>
        static Dictionary<string, Part> AddEmoteHands(Dictionary<string, Part> d, Rgba skin, AvatarState a)
        {
            if (!Wanted('U')) return d;
            var color = AvatarCatalog.OutfitOf(a).Top == Top.Space ? Glove : skin;
            d["handPeace"] = HandPeace(color);
            d["handFlat"] = HandFlat(color);
            d["handHeart"] = HandHeart(color);
            return d;
        }

        static readonly Toon.Style EmoteHand = new Toon.Style { Outline = 0.08f, Shade = 0.07f, Soft = 0.12f, ShadeStrength = 0.82f, Rim = 0.05f, RimOpacity = 0.45f, Specular = false };
        /// <summary>Doigts repliés et pouce posés sur la paume : trait un peu plus fin que celui du bord de la main.</summary>
        static readonly Toon.Style EmoteFinger = new Toon.Style { Outline = 0.06f, Shade = 0.05f, Soft = 0.1f, ShadeStrength = 0.82f, Rim = 0.04f, RimOpacity = 0.45f, Specular = false };

        /// <summary>
        /// Main qui fait le V, paume de face : l'index et le majeur écartés, les deux autres doigts repliés sur la paume, le
        /// pouce posé dessus. Même pivot (le poignet) et même paume que la main ouverte.
        /// </summary>
        static Part HandPeace(Rgba skin)
        {
            var part = Canvas(1.1f, 1.3f, out var img, out float cx, out float cy);
            float u = U;
            Shape F(float x, float y, float r, float tx, float ty, float tr) => Shape.Tapered(cx + x * u, cy + y * u, r * u, cx + tx * u, cy + ty * u, tr * u);
            var palm = Shape.Smooth(Shape.Ellipse(cx, cy + 0.02f * u, 0.19f * u, 0.18f * u), Shape.Box(cx, cy + 0.09f * u, 0.17f * u, 0.08f * u, 0.07f * u), 0.05f * u);
            var hand = Shape.Smooth(Shape.Smooth(palm, F(-0.085f, 0.12f, 0.07f, -0.2f, 0.47f, 0.064f), 0.03f * u), F(0.03f, 0.13f, 0.07f, 0.115f, 0.5f, 0.064f), 0.03f * u);
            Toon.Part(img, hand, skin, 0.5f * u, EmoteHand);
            // Annulaire et auriculaire repliés, puis le pouce par-dessus.
            Toon.Part(img, F(0.145f, 0.15f, 0.056f, 0.135f, 0.03f, 0.052f), skin, 0.5f * u, EmoteFinger);
            Toon.Part(img, F(0.045f, 0.17f, 0.058f, 0.045f, 0.03f, 0.054f), skin, 0.5f * u, EmoteFinger);
            Toon.Part(img, Shape.Smooth(F(-0.13f, -0.06f, 0.08f, -0.05f, 0.03f, 0.064f), F(-0.05f, 0.03f, 0.064f, 0.075f, 0.055f, 0.054f), 0.03f * u), skin, 0.5f * u, EmoteFinger);
            return part;
        }

        /// <summary>Main à plat, doigts joints, pouce serré contre l'index (salut militaire, dab).</summary>
        static Part HandFlat(Rgba skin)
        {
            var part = Canvas(1.0f, 1.2f, out var img, out float cx, out float cy);
            float u = U;
            var fingers = new (float x, float tx, float ty, float r)[] { (-0.115f, -0.1f, 0.35f, 0.058f), (-0.038f, -0.033f, 0.42f, 0.06f), (0.04f, 0.036f, 0.4f, 0.058f), (0.115f, 0.1f, 0.32f, 0.054f) };
            Shape hand = Shape.Smooth(Shape.Ellipse(cx, cy + 0.01f * u, 0.175f * u, 0.17f * u), Shape.Box(cx, cy + 0.1f * u, 0.17f * u, 0.09f * u, 0.06f * u), 0.05f * u);
            foreach (var f in fingers) hand = Shape.Smooth(hand, Shape.Tapered(cx + f.x * u, cy + 0.1f * u, f.r * u, cx + f.tx * u, cy + f.ty * u, f.r * 0.92f * u), 0.02f * u);
            var thumb = Shape.Union(Shape.Tapered(cx - 0.1f * u, cy - 0.05f * u, 0.08f * u, cx - 0.185f * u, cy + 0.07f * u, 0.062f * u),
                Shape.Tapered(cx - 0.185f * u, cy + 0.07f * u, 0.062f * u, cx - 0.2f * u, cy + 0.17f * u, 0.052f * u));
            hand = Shape.Smooth(hand, thumb, 0.03f * u);
            Toon.Part(img, hand, skin, 0.5f * u, EmoteHand);
            // Les doigts se touchent : un trait doux entre deux.
            var fold = skin.Shadow(0.6f);
            for (int i = 0; i < 3; i++)
            {
                float x0 = (fingers[i].x + fingers[i + 1].x) * 0.5f, x1 = (fingers[i].tx + fingers[i + 1].tx) * 0.5f;
                float top = Math.Min(fingers[i].ty, fingers[i + 1].ty) + 0.03f;
                img.FillClipped(hand, Shape.Tapered(cx + x0 * u, cy + 0.13f * u, 0.007f * u, cx + x1 * u, cy + top * u, 0.013f * u), fold, 1.5f, 0.85f);
            }
            return part;
        }

        /// <summary>
        /// La moitié droite d'un cœur fait avec les mains : les doigts montent et se courbent jusqu'au creux du haut, le pouce
        /// descend jusqu'à la pointe. L'autre main est son miroir. Un cœur rose remplit le vide entre les doigts. Le pivot est
        /// le poignet ; le milieu du cœur est à HeartReach vers le centre.
        /// </summary>
        static Part HandHeart(Rgba skin)
        {
            var part = Canvas(1.3f, 1.3f, out var img, out float cx, out float cy);
            float k = HeartScale * U, mx = cx - HeartReach * U, my = cy + 0.07f * U;
            Shape F(float x, float y, float r, float tx, float ty, float tr) => Shape.Tapered(mx + x * k, my + y * k, r * k, mx + tx * k, my + ty * k, tr * k);
            // Le cœur entre les mains : la moitié droite, qui ne dépasse le milieu qu'entre les doigts et les pouces (pas de
            // couture entre les deux moitiés, et le trait des doigts de l'autre main reste entier).
            var lobe = Shape.Union(Shape.Circle(mx + 0.13f * k, my + 0.09f * k, 0.18f * k), Shape.Poly(mx - 0.1f * k, my + 0.13f * k, mx + 0.29f * k, my + 0.02f * k, mx, my - 0.32f * k, mx - 0.1f * k, my - 0.32f * k));
            var fill = Shape.Intersect(lobe, Shape.Union(Shape.HalfPlane(-1, 0, -mx), Shape.Box(mx, my - 0.085f * k, 0.035f * k, 0.155f * k)));
            img.Fill(fill, Rgba.FromHex("#FF4D7E"));
            // Doigts : du poignet au creux du haut du cœur. Pouce : du poignet à la pointe.
            var hand = Shape.Smooth(F(0.32f, -0.07f, 0.12f, 0.365f, 0.1f, 0.105f), F(0.365f, 0.1f, 0.105f, 0.275f, 0.285f, 0.09f), 0.07f * k);
            hand = Shape.Smooth(hand, F(0.275f, 0.285f, 0.09f, 0.14f, 0.32f, 0.08f), 0.07f * k);
            hand = Shape.Smooth(hand, F(0.14f, 0.32f, 0.08f, 0.066f, 0.2f, 0.064f), 0.07f * k);
            var thumb = Shape.Smooth(F(0.29f, -0.1f, 0.105f, 0.175f, -0.235f, 0.074f), F(0.175f, -0.235f, 0.074f, 0.06f, -0.34f, 0.06f), 0.03f * k);
            hand = Shape.Smooth(hand, thumb, 0.04f * k);
            Toon.Part(img, hand, skin, 0.5f * U, EmoteHand);
            // Les doigts serrés l'un derrière l'autre : deux traits doux qui suivent leur courbe, et le pli du pouce.
            var fold = skin.Shadow(0.6f);
            var inner = hand.Grow(-0.015f * k);
            img.FillClipped(inner, Shape.Arc(mx + 0.2f * k, my + 0.12f * k, 0.2f * k, -5f, 100f, 0.012f * k), fold, 1.5f, 0.6f);
            img.FillClipped(inner, F(0.33f, -0.12f, 0.007f, 0.235f, -0.11f, 0.014f), fold, 1.5f, 0.75f);
            return part;
        }

        /// <summary>Distance du poignet au milieu du cœur (voir <see cref="HandHeart"/>).</summary>
        const float HeartReach = 0.39f;
        const float HeartScale = 1.12f;

        // ------------------------------------------------------------------ Chaussures : outils communs
        // Une chaussure est vue de trois quarts (le bout vers l'avant et vers l'extérieur), la cheville au pivot
        // (cx - 0,08 ; cy + 0,1). Le col est une vraie ouverture : la jambe y entre. Le dessin a trois versions :
        // complète (le jeu actuel, posée par-dessus la jambe), arrière (le bord arrière du col et l'intérieur, à poser
        // sous la jambe) et avant (tout le reste, par-dessus la jambe) pour le corps d'un seul tenant.

        /// <summary>0 : chaussure complète ; 1 : arrière du col seulement ; 2 : avant seulement.</summary>
        public static int ShoeLayer;

        static readonly Toon.Style ShoeStyle = new Toon.Style { Outline = 0.05f, Shade = 0.22f, Soft = 0.18f, Rim = 0.05f, RimOpacity = 0.45f, Specular = true, SpecSize = 0.045f };
        static readonly Toon.Style SoleStyle = new Toon.Style { Outline = 0.05f, Shade = 0.1f, Soft = 0.1f, Rim = 0f, Specular = false };
        static readonly Rgba ShoeInside = Rgba.FromHex("#2A2238");

        /// <summary>Sommets d'un polygone donnés en unités autour du centre (x vers l'avant, y vers le haut).</summary>
        static float[] Pts(float cx, float cy, float u, params float[] p)
        {
            var v = new float[p.Length];
            for (int i = 0; i < p.Length; i += 2) { v[i] = cx + p[i] * u; v[i + 1] = cy + p[i + 1] * u; }
            return v;
        }

        /// <summary>
        /// Corps d'une chaussure de trois quarts : talon sous la cheville, bout arrondi devant, bord du col autour de
        /// l'ouverture (centrée sur la cheville, à la hauteur colY). heel : hauteur de la tige (montante, botte).
        /// </summary>
        static Shape ShoeBody(float cx, float cy, float u, float colY, float toeLen = 1f, float toeH = 1f)
        {
            var heel = Shape.Box(cx - 0.08f * u, cy + (colY - 0.15f) * 0.5f * u - 0.04f * u, 0.165f * u, (colY + 0.15f) * 0.5f * u + 0.02f * u, 0.1f * u);
            var toe = Shape.Ellipse(cx + (0.03f + 0.11f * toeLen) * u, cy - 0.08f * u, (0.14f + 0.11f * toeLen) * u, 0.12f * toeH * u);
            var rim = Shape.Ellipse(cx - 0.08f * u, cy + colY * u, 0.18f * u, 0.065f * u);
            return Shape.Smooth(Shape.Smooth(heel, toe, 0.1f * u), rim, 0.05f * u);
        }

        /// <summary>Ouverture du col, centrée sur la cheville.</summary>
        static Shape Opening(float cx, float cy, float u, float colY, float rx = 0.15f, float ry = 0.04f) =>
            Shape.Ellipse(cx - 0.08f * u, cy + colY * u, rx * u, ry * u);

        /// <summary>Demi-hauteur de l'ouverture (la boîte d'une ellipse est un carré : on la mesure sur sa distance).</summary>
        static float OpeningDepth(Shape opening) => -opening.D((opening.X0 + opening.X1) * 0.5f, (opening.Y0 + opening.Y1) * 0.5f);

        /// <summary>Vrai le temps de dessiner une chaussure seule (icône) : entière, avec l'arrière du col et l'intérieur.</summary>
        [ThreadStatic] static bool _shoeWhole;

        /// <summary>
        /// Ce qui passe SOUS la jambe quand la chaussure est portée : l'arrière du col et l'intérieur. BuildGame le pose sur
        /// l'image « trait » de la chaussure (dessinée sous les jambes). Null si la chaussure a été dessinée entière.
        /// </summary>
        [ThreadStatic] static Raster _shoeUnder;

        /// <summary>
        /// Dessine une chaussure autour de son ouverture. Portée (le jeu), elle se pose par-dessus la jambe : on ne dessine
        /// que la semelle et l'avant, dont le bord du haut est le devant du col. La jambe descend donc DANS la chaussure,
        /// serrée entre les deux côtés du col, au lieu d'être recouverte par une chaussure posée devant elle. Seule (icône,
        /// <see cref="_shoeWhole"/>) : l'arrière du col et l'intérieur sont dessinés aussi. open : l'ouverture laisse voir le
        /// dessus du pied (ballerine), toujours peint. Selon ShoeLayer (maquettes), une seule des deux pièces.
        /// </summary>
        static void LayeredShoe(Raster img, float u, Shape body, Shape opening, Rgba color, Rgba inside, Toon.Style st,
            Action<Shape> sole, Action<Shape> details, bool open = false)
        {
            float top = opening.Y1 - (opening.Y1 - opening.Y0) * 0.5f;   // centre de l'ouverture
            var above = Shape.Union(opening, Shape.Box((opening.X0 + opening.X1) * 0.5f, top + u, (opening.X1 - opening.X0) * 0.5f, u));
            bool back = ShoeLayer == 1 || (ShoeLayer == 0 && _shoeWhole);
            if (!back)
            {
                // Portée : le devant du col est un seul bord arrondi, d'un côté à l'autre de la chaussure. Rien ne remonte
                // derrière la cheville (sinon deux bosses sombres apparaissent de part et d'autre de la jambe).
                float lip = 0.03f * u;
                above = Shape.Union(Shape.Ellipse((opening.X0 + opening.X1) * 0.5f, top, (opening.X1 - opening.X0) * 0.5f + lip, OpeningDepth(opening) + 0.05f * u), Shape.HalfPlane(0, -1, -top));
            }
            if (back) Toon.Part(img, Shape.Intersect(body, above), color.Shade(0.9f), 0.8f * u, st);
            else if (ShoeLayer == 0)
            {
                // L'arrière du col et l'intérieur sombre, sur une image à part qui passera sous la jambe.
                _shoeUnder = new Raster(img.Width, img.Height);
                Toon.Part(_shoeUnder, body, color.Shade(0.9f), 0.8f * u, st);
                Toon.Part(_shoeUnder, opening, open ? ShoeInside : inside, 0.3f * u, new Toon.Style { Outline = 0f, Shade = 0.4f, Soft = 0.3f, Rim = 0f, Specular = false });
            }
            if (back || open) Toon.Part(img, opening, inside, 0.3f * u, new Toon.Style { Outline = 0f, Shade = 0.4f, Soft = 0.3f, Rim = 0f, Specular = false });
            if (ShoeLayer != 1)
            {
                var front = Shape.Subtract(body, above);
                Toon.Part(img, front, color, 0.8f * u, st);
                // Portée : le trait du devant s'arrête à la hauteur du col (au-dessus, c'est l'arrière du col, sous la jambe).
                if (!back && ShoeLayer == 0) img.Erase(Shape.HalfPlane(0, -1, -top), 1f);
                details(front);
                sole(body);   // par-dessus le bas de la tige, comme une semelle de basket
            }
        }

        /// <summary>
        /// Semelle vue de trois quarts : une lentille sous le pied (talon et bout), posée par-dessus le bas de la tige.
        /// toeLen : longueur du bout (comme ShoeBody) ; y et ry : hauteur du milieu et demi-épaisseur, en unités.
        /// </summary>
        static Shape SoleShape(float cx, float cy, float u, float toeLen = 1f, float y = -0.2f, float ry = 0.05f) =>
            Shape.Tapered(cx + (-0.225f + ry) * u, cy + y * u, ry * u, cx + (0.2f + 0.22f * toeLen - ry * 0.85f) * u, cy + (y + 0.022f) * u, ry * 0.85f * u);

        static void SneakerSole(Raster img, float cx, float cy, float u, Shape body, Rgba color, Rgba stripe)
        {
            var sole = SoleShape(cx, cy, u);
            // Même contour que la tige : la semelle fait corps avec la chaussure.
            Toon.Part(img, sole, color, 0.8f * u, new Toon.Style { Outline = 0.05f, Shade = 0.1f, Soft = 0.1f, Rim = 0f, Specular = false, OutlineColor = stripe.Outline() });
            img.FillClipped(sole, Shape.Subtract(sole, sole.Move(0, 0.018f * u)), Rgba.Lerp(color, Rgba.FromHex("#8E93A8"), 0.45f), 1f); // usure
            if (stripe.a > 0) img.FillClipped(sole, Shape.Subtract(sole.Move(0, -0.016f * u), sole.Move(0, -0.027f * u)), stripe, 1f);   // liseré
        }

        /// <summary>
        /// Lacets : une bande d'œillets plus foncée (si band est donné) traversée de courtes barrettes, du col (ax, ay)
        /// vers le bout (bx, by), en unités autour du centre.
        /// </summary>
        static void Laces(Raster img, Shape clip, float cx, float cy, float u, float ax, float ay, float bx, float by, int rows, Rgba color, Rgba? band = null)
        {
            float dx = bx - ax, dy = by - ay, l = (float)Math.Sqrt(dx * dx + dy * dy);
            float nx = -dy / l, ny = dx / l;   // perpendiculaire au cou-de-pied
            if (band.HasValue)
                img.FillClipped(clip, Shape.Capsule(cx + ax * u, cy + ay * u, cx + (bx + dx * 0.15f) * u, cy + (by + dy * 0.15f) * u, 0.036f * u), band.Value, 1f);
            for (int i = 0; i < rows; i++)
            {
                float t = rows == 1 ? 0.5f : i / (float)(rows - 1);
                float px = ax + dx * t, py = ay + dy * t, h = 0.032f;
                img.FillClipped(clip, Shape.Capsule(cx + (px - nx * h) * u, cy + (py - ny * h) * u, cx + (px + nx * h) * u, cy + (py + ny * h) * u, 0.015f * u), color, 1f);
            }
        }

        static Part Shoe() => Shoe(ShoeColor);

        /// <summary>
        /// Basket basse de trois quarts : la jambe entre dans le col, languette qui dépasse devant, lacets, bout un ton
        /// plus foncé, bande latérale blanche, semelle blanche qui suit le pied.
        /// </summary>
        static Part Shoe(Rgba ShoeColor)
        {
            var part = Canvas(1.0f, 0.7f, out var img, out float cx, out float cy);
            float u = U, col = 0.115f;
            var body = ShoeBody(cx, cy, u, col);
            LayeredShoe(img, u, body, Opening(cx, cy, u, col), ShoeColor, ShoeInside, ShoeStyle,
                b => SneakerSole(img, cx, cy, u, b, Rgba.White, ShoeColor.Shade(0.9f)),
                front =>
                {
                    img.FillClipped(front, Shape.Ellipse(cx + 0.34f * u, cy - 0.13f * u, 0.17f * u, 0.1f * u), ShoeColor.Shade(0.86f), 1f);   // bout
                    img.FillClipped(front, Shape.Tapered(cx - 0.19f * u, cy - 0.05f * u, 0.022f * u, cx + 0.06f * u, cy - 0.13f * u, 0.01f * u), Rgba.White.WithAlpha(0.85f), 1f);
                    Laces(img, front, cx, cy, u, -0.03f, 0.055f, 0.1f, -0.02f, 3, Rgba.White, ShoeColor.Shade(0.72f));
                    // Languette : elle dépasse du col, devant la jambe.
                    Toon.Part(img, Shape.Box(cx - 0.07f * u, cy + 0.09f * u, 0.095f * u, 0.034f * u, 0.03f * u, -5f), ShoeColor.Light(1.06f), 0.3f * u, ShoeStyle);
                });
            part.PivotX = cx - 0.08f * u; part.PivotY = cy + 0.1f * u;
            return part;
        }

        // ================================================================== Costume croisé (tête Challenger)

        public static readonly Rgba Navy = Rgba.FromHex("#1F2645");
        static readonly Rgba Pinstripe = Rgba.FromHex("#B7C1EE").WithAlpha(0.34f);
        static readonly Rgba Shirt = Rgba.FromHex("#F8F7F2");
        static readonly Rgba DressShoe = Rgba.FromHex("#1C1B22");
        static readonly Rgba ButtonColor = Rgba.FromHex("#10131F");
        const float StripeGap = 0.085f;

        /// <summary>
        /// Costume croisé bleu marine à fines rayures, chemise blanche col ouvert, pantalon assorti, chaussures de ville
        /// noires. Mêmes tailles et mêmes pivots que le corps de Basile : le squelette ne change pas.
        /// </summary>
        public static Dictionary<string, Part> BuildSuit(Rgba skin)
        {
            return new Dictionary<string, Part>
            {
                ["torso"] = SuitTorso(skin, Navy, Pinstripe),
                ["shorts"] = SuitHips(Navy, Pinstripe),
                ["thigh"] = Segment(MascotRig.Thigh, 0.3f, 0.25f, Navy, (img, limb, ax, bx) => Stripes(img, limb, true, Pinstripe), 0),
                ["shin"] = Segment(MascotRig.Shin, 0.25f, 0.21f, Navy, (img, limb, ax, bx) => Stripes(img, limb, true, Pinstripe), 0),
                ["upperArm"] = Segment(MascotRig.UpperArm, 0.26f, 0.2f, Navy, (img, limb, ax, bx) => Stripes(img, limb, true, Pinstripe), 0),
                ["forearm"] = SuitForearm(Navy, Pinstripe),
                ["hand"] = Hand(skin),
                ["handOpen"] = HandOpen(skin),
                ["shoe"] = DressShoes(DressShoe),
                ["cushion"] = Cushion(),
            };
        }

        /// <summary>Fines rayures claires : verticales sur le buste, dans la longueur sur les membres (dessinés à l'horizontale).</summary>
        /// <summary>Fines rayures ; une couleur transparente (alpha 0) n'en dessine aucune.</summary>
        static void Stripes(Raster img, Shape clip, bool alongX, Rgba Pinstripe)
        {
            if (Pinstripe.a == 0) return;
            float u = U, gap = StripeGap * u;
            int n = (int)Math.Ceiling((alongX ? img.Height : img.Width) / gap) + 1;
            for (int i = 0; i < n; i++)
            {
                float p = i * gap + gap * 0.5f;
                var line = alongX ? Shape.Box(img.Width * 0.5f, p, img.Width, 0.0075f * u) : Shape.Box(p, img.Height * 0.5f, 0.0075f * u, img.Height);
                img.FillClipped(clip, line, Pinstripe, 1f);
            }
        }

        static Part SuitTorso(Rgba skin, Rgba Navy, Rgba Pinstripe)
        {
            var part = Canvas(2.3f, 2.2f, out var img, out float cx, out float cy);
            float u = U;

            // Cou (peau).
            Toon.Part(img, Shape.Tapered(cx, cy + 0.5f * u, 0.26f * u, cx, cy + 0.95f * u, 0.24f * u), skin, u, Body);
            if (skin.a > 0) img.Fill(Shape.Ellipse(cx, cy + 0.82f * u, 0.3f * u, 0.12f * u), skin.Shadow(0.7f).WithAlpha(0.6f), 0.08f * u);

            // Chemise blanche, col ouvert : on voit un peu de peau en V sous le cou.
            var shirt = Shape.Poly(cx - 0.34f * u, cy + 0.7f * u, cx + 0.34f * u, cy + 0.7f * u, cx + 0.12f * u, cy - 0.3f * u, cx - 0.12f * u, cy - 0.3f * u);
            Toon.Part(img, shirt, Shirt, u, Body);
            var skinV = Shape.Poly(cx - 0.13f * u, cy + 0.72f * u, cx + 0.13f * u, cy + 0.72f * u, cx, cy + 0.36f * u).Grow(0.02f * u);
            img.FillClipped(shirt, skinV, skin, 1.5f);
            img.FillClipped(shirt, Shape.Capsule(cx, cy + 0.36f * u, cx, cy - 0.3f * u, 0.012f * u), Shirt.Shade(0.8f), 1f); // patte de boutonnage
            // Pointes du col, posées sur le revers.
            for (int sgn = -1; sgn <= 1; sgn += 2)
            {
                var collar = Shape.Poly(cx + sgn * 0.13f * u, cy + 0.74f * u, cx + sgn * 0.34f * u, cy + 0.66f * u, cx + sgn * 0.24f * u, cy + 0.42f * u, cx + sgn * 0.06f * u, cy + 0.5f * u).Grow(0.02f * u);
                Toon.Part(img, collar, Shirt, 0.5f * u, new Toon.Style { Outline = 0.05f, Shade = 0.18f, Soft = 0.2f, Rim = 0f, Specular = false });
            }

            // Veste : épaules carrées (épaulettes), buste, bas de veste qui couvre la taille.
            var shoulders = Shape.Smooth(
                Shape.Smooth(Shape.Circle(cx - 0.8f * u, cy + 0.55f * u, 0.31f * u), Shape.Circle(cx + 0.8f * u, cy + 0.55f * u, 0.31f * u), 0.2f * u),
                Shape.Poly(cx - 0.86f * u, cy + 0.7f * u, cx + 0.86f * u, cy + 0.7f * u, cx + 0.66f * u, cy + 0.05f * u, cx - 0.66f * u, cy + 0.05f * u).Grow(0.08f * u), 0.25f * u);
            var body = Shape.Poly(cx - 0.68f * u, cy + 0.4f * u, cx + 0.68f * u, cy + 0.4f * u, cx + 0.66f * u, cy - 0.98f * u, cx - 0.66f * u, cy - 0.98f * u).Grow(0.06f * u);
            var jacket = Shape.Smooth(shoulders, body, 0.2f * u);
            // Corps du jeu : la carrure des autres hauts (le rond d'épaule est celui du bras, rien ne dépasse derrière lui).
            // k : revers, poches et pochette resserrés d'autant, pour rester sur le buste, hors de la manche.
            float k = 1f;
            if (Frame.Natural) { jacket = NatBust(cx, cy, Frame.Cloth, -0.98f); k = 0.8f; }
            // Ouverture en V jusqu'au boutonnage croisé.
            var opening = Shape.Poly(cx - 0.36f * u, cy + 0.8f * u, cx + 0.36f * u, cy + 0.8f * u, cx + 0.03f * u, cy - 0.3f * u, cx - 0.03f * u, cy - 0.3f * u);
            jacket = Shape.Subtract(jacket, opening);
            Toon.Part(img, jacket, Navy, 2 * u, Body);
            Stripes(img, jacket, false, Pinstripe);

            // Revers à cran pointu (« peak lapels »), un peu plus sombres, avec leur couture.
            for (int sgn = -1; sgn <= 1; sgn += 2)
            {
                var lapel = Shape.Poly(
                    cx + sgn * 0.36f * u, cy + 0.8f * u,
                    cx + sgn * 0.52f * k * u, cy + 0.5f * u,
                    cx + sgn * 0.62f * k * u, cy + 0.56f * u, // pointe du revers
                    cx + sgn * 0.5f * k * u, cy + 0.32f * u,
                    cx + sgn * 0.04f * u, cy - 0.32f * u,
                    cx + sgn * 0.03f * u, cy - 0.3f * u);
                var l = Shape.Intersect(lapel.Grow(0.01f * u), jacket.Grow(0.02f * u));
                Toon.Part(img, l, Navy.Shade(0.86f), u, new Toon.Style { Outline = 0.03f, Shade = 0.12f, Soft = 0.2f, Rim = 0.05f, RimOpacity = 0.35f, Specular = false });
                Stripes(img, l, false, Pinstripe);
            }

            // Plis du tissu.
            img.FillClipped(jacket, Shape.Arc(cx - 0.42f * k * u, cy - 0.1f * u, 0.32f * u, 200f, 300f, 0.022f * u), Navy.Outline().WithAlpha(0.5f), 2f);
            img.FillClipped(jacket, Shape.Arc(cx + 0.42f * k * u, cy - 0.1f * u, 0.32f * u, 240f, 340f, 0.022f * u), Navy.Outline().WithAlpha(0.5f), 2f);

            // Poche poitrine et pochette blanche (côté gauche du personnage, à droite de l'image).
            // Corps du jeu : contre le revers, entièrement visible quand le bras tombe le long du corps.
            float px = cx + (Frame.Natural ? 0.33f : 0.4f) * u, py = cy + (Frame.Natural ? 0.0f : 0.05f) * u;
            img.FillClipped(jacket, Shape.Box(px, py, 0.14f * u, 0.014f * u, 0.005f * u, -6f), Navy.Outline().WithAlpha(0.8f), 1f);
            Toon.Part(img, Shape.Poly(px - 0.1f * u, py + 0.02f * u, px - 0.02f * u, py + 0.11f * u, px + 0.04f * u, py + 0.04f * u, px + 0.1f * u, py + 0.1f * u, px + 0.12f * u, py + 0.02f * u),
                Shirt, 0.3f * u, new Toon.Style { Outline = 0.06f, Shade = 0.12f, Soft = 0.2f, Rim = 0f, Specular = false });
            // Poches basses à rabat.
            for (int sgn = -1; sgn <= 1; sgn += 2)
                img.FillClipped(jacket, Shape.Box(cx + sgn * 0.42f * k * u, cy - 0.66f * u, 0.17f * k * u, 0.016f * u, 0.006f * u), Navy.Outline().WithAlpha(0.75f), 1f);

            // Six boutons du croisé (deux colonnes de trois).
            for (int row = 0; row < 3; row++)
                for (int sgn = -1; sgn <= 1; sgn += 2)
                {
                    float bx = cx + sgn * (0.2f - row * 0.015f) * u, by = cy - (0.34f + row * 0.19f) * u;
                    Toon.Part(img, Shape.Circle(bx, by, 0.042f * u), ButtonColor, 0.12f * u,
                        new Toon.Style { Outline = 0.08f, Shade = 0.2f, Soft = 0.2f, Rim = 0.1f, RimOpacity = 0.6f, Specular = true, SpecSize = 0.12f });
                }
            // Bord croisé : le pan droit passe sur le pan gauche.
            img.FillClipped(jacket, Shape.Capsule(cx + 0.03f * u, cy - 0.3f * u, cx + 0.05f * u, cy - 0.98f * u, 0.014f * u), Navy.Outline().WithAlpha(0.85f), 1f);

            part.PivotY = cy;
            return part;
        }

        /// <summary>Haut du pantalon (à la place du short).</summary>
        static Part SuitHips(Rgba Navy, Rgba Pinstripe)
        {
            var part = Canvas(1.9f, 1.2f, out var img, out float cx, out float cy);
            float u = U;
            var waist = Shape.Box(cx, cy + 0.2f * u, 0.66f * u, 0.22f * u, 0.1f * u);
            var legL = Shape.Box(cx - 0.36f * u, cy - 0.12f * u, 0.33f * u, 0.32f * u, 0.1f * u, -8f);
            var legR = Shape.Box(cx + 0.36f * u, cy - 0.12f * u, 0.33f * u, 0.32f * u, 0.1f * u, 8f);
            var trousers = Shape.Smooth(waist, Shape.Union(legL, legR), 0.15f * u);
            Toon.Part(img, trousers, Navy, 1.4f * u, Body);
            Stripes(img, trousers, false, Pinstripe);
            img.FillClipped(trousers, Shape.Capsule(cx, cy - 0.05f * u, cx, cy - 0.45f * u, 0.025f * u), Navy.Outline(), 2f);
            part.PivotY = cy;
            return part;
        }

        /// <summary>Manche de veste, poignet de chemise blanc qui dépasse.</summary>
        static Part SuitForearm(Rgba Navy, Rgba Pinstripe) =>
            Segment(MascotRig.Forearm, 0.21f, 0.17f, Navy, (img, limb, ax, bx) =>
            {
                float u = U;
                Stripes(img, limb, true, Pinstripe);
                float x0 = ax + (bx - ax) * 0.86f;
                var cuff = Shape.Intersect(limb.Grow(0.01f * u), Shape.HalfPlane(-1, 0, -x0));
                Toon.Part(img, cuff, Shirt, 0.4f * u, Limb);
                img.FillClipped(cuff, Shape.Circle(x0 + 0.06f * u, 0.5f * img.Height - 0.05f * u, 0.022f * u), Rgba.FromHex("#C9CED8"), 1f); // bouton de manchette
            }, 0);

        /// <summary>Chaussures de ville de trois quarts : cuir brillant, bout allongé, couture, semelle fine et talon.</summary>
        static Part DressShoes(Rgba DressShoe)
        {
            var part = Canvas(1.0f, 0.7f, out var img, out float cx, out float cy);
            float u = U, col = 0.09f;
            var body = ShoeBody(cx, cy, u, col, 1.12f, 0.85f);
            LayeredShoe(img, u, body, Opening(cx, cy, u, col), DressShoe, ShoeInside, new Toon.Style { Outline = 0.05f, Shade = 0.2f, Soft = 0.18f, Rim = 0.08f, RimOpacity = 0.6f, Specular = true, SpecSize = 0.07f },
                b =>
                {
                    var sole = Shape.Union(SoleShape(cx, cy, u, 1.12f, -0.2f, 0.028f), Shape.Box(cx - 0.12f * u, cy - 0.215f * u, 0.08f * u, 0.032f * u, 0.012f * u));
                    Toon.Part(img, sole, Rgba.FromHex("#3A2A20"), 0.8f * u, SoleStyle);
                },
                front =>
                {
                    img.FillClipped(front, Shape.Arc(cx + 0.1f * u, cy - 0.02f * u, 0.15f * u, 230f, 320f, 0.011f * u), Rgba.White.WithAlpha(0.22f), 1f); // couture
                    Laces(img, front, cx, cy, u, -0.04f, 0.035f, 0.04f, -0.005f, 2, DressShoe.Light(1.8f).WithAlpha(0.55f));
                });
            part.PivotX = cx - 0.08f * u; part.PivotY = cy + 0.1f * u;
            return part;
        }

        /// <summary>Serviette roulée posée sur la tête, sous la planche.</summary>
        static Part Cushion()
        {
            var part = Canvas(1.2f, 0.4f, out var img, out float cx, out float cy);
            float u = U;
            var towel = Shape.Box(cx, cy, 0.5f * u, 0.1f * u, 0.1f * u);
            Toon.Part(img, towel, Rgba.FromHex("#F4F1EA"), 0.4f * u, new Toon.Style { Outline = 0.08f, Shade = 0.3f, Soft = 0.25f, Rim = 0.06f, RimOpacity = 0.5f, Specular = false });
            for (int i = -1; i <= 1; i += 2)
                img.FillClipped(towel, Shape.Box(cx + i * 0.3f * u, cy, 0.035f * u, u), Rgba.FromHex("#3A86FF"), 1f);
            return part;
        }
    }
}
