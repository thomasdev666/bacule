using System;
using System.Collections.Generic;

namespace Bascule.Core
{
    /// <summary>
    /// Tenues des personnages (une par tête, Core/Outfits.cs) : t-shirt, pull à col roulé, sweat à capuche, maillot,
    /// chemise, blouson ouvert, costume, robe de mage ou de roi, combinaison spatiale ; short, pantalon, jean ou
    /// jogging ; baskets, montantes, bottes ou chaussures de ville. Mêmes tailles et mêmes pivots que le corps de
    /// Basile : le squelette ne change jamais, seule l'apparence change.
    /// </summary>
    public static partial class MascotArtist
    {
        static readonly Rgba Glove = Rgba.FromHex("#E9ECEF");
        static readonly Rgba Metal = Rgba.FromHex("#ADB5BD");
        static readonly Rgba Stitch = Rgba.FromHex("#E9A23B");
        static readonly Rgba Brass = Rgba.FromHex("#C9A227");
        static readonly Rgba PinLight = Rgba.FromHex("#B7C1EE").WithAlpha(0.34f);

        static bool LongSleeves(Top t) => t != Top.Tank && t != Top.TShirt && t != Top.Jersey;

        /// <summary>Le corps complet habillé de la tenue <paramref name="o"/>.</summary>
        public static Dictionary<string, Part> BuildOutfit(Rgba skin, OutfitDef o)
        {
            if (o.Top == Top.Dress) return BuildDress(skin, o);
            var main = Rgba.FromHex(o.Main);
            var accent = Rgba.FromHex(o.Accent);
            var bottom = Rgba.FromHex(o.BottomColor);
            var pin = o.Top == Top.Suit && o.Motif == Motif.Pinstripe ? PinLight : new Rgba(0, 0, 0, 0);
            var limbMotif = o.Motif == Motif.Stars ? Motif.None : o.Motif;

            Part upper = null, fore = null;
            if (!Wanted('U')) { }
            else if (o.Top == Top.Tank)
            {
                upper = Segment(MascotRig.UpperArm, 0.24f, 0.18f, skin, null, 1);
                fore = Forearm(skin, main, accent);
            }
            else if (!LongSleeves(o.Top))
            {
                // Manche courte sur le haut du bras, bras musclé dessous.
                upper = Segment(MascotRig.UpperArm, 0.24f, 0.18f, skin, (img, limb, ax, bx) =>
                {
                    float u = U, x1 = ax + (bx - ax) * 0.42f;
                    var sleeve = Shape.Intersect(limb.Grow((Frame.Natural ? Frame.Cloth : 0.035f) * u), Shape.HalfPlane(1, 0, x1));
                    if (Frame.Natural) NatPart(img, sleeve, NatBand.Grow(Frame.Cloth * u), main, 0.5f * u);
                    else Toon.Part(img, sleeve, main, 0.5f * u, Limb);
                    ApplyMotif(img, MotifArea(sleeve, limbMotif), limbMotif, main, accent, true, x1);
                    var hem = Shape.Intersect(sleeve.Grow(0.005f * u), Shape.HalfPlane(-1, 0, -(x1 - 0.07f * u)));
                    img.FillClipped(sleeve.Grow(0.005f * u), hem, Contrast(accent, main), 1f);
                    // Sans trait autour du membre, le bout de la manche garde le sien (tissu sur peau).
                    if (Frame.Natural && Frame.NoLine)
                        img.FillClipped(limb.Grow((Frame.Cloth + Frame.Line) * u), Shape.Box(x1 + 0.5f * Frame.Line * u, 0, 0.5f * Frame.Line * u, 10 * u), main.Outline(), 1f);
                }, 1);
                fore = Forearm(skin, main, accent);
            }
            else if (o.Top == Top.Suit)
            {
                upper = Segment(MascotRig.UpperArm, 0.26f, 0.2f, main, (img, limb, ax, bx) => Stripes(img, limb, true, pin), 0);
                fore = SuitForearm(main, pin);
            }
            else
            {
                upper = Segment(MascotRig.UpperArm, 0.26f, 0.2f, main, (img, limb, ax, bx) =>
                {
                    // Manche longue : les flammes montent du poignet et s'arrêtent sur l'avant-bras.
                    if (limbMotif != Motif.Flames) ApplyMotif(img, MotifArea(limb, limbMotif), limbMotif, main, accent, true);
                    if (o.Top == Top.Space)
                    {
                        float u = U, x = ax + (bx - ax) * 0.55f;
                        img.FillClipped(limb.Grow(0.01f * u), Shape.Box(x, img.Height * 0.5f, 0.06f * u, img.Height), accent, 1f);
                    }
                }, 0);
                fore = LongForearm(o.Top, main, accent, limbMotif);
            }

            // Un seul morceau demandé (MascotArtist.GroupKeys) : on ne dessine que lui.
            var d = new Dictionary<string, Part>();
            if (Wanted('U'))
            {
                d["torso"] = OutfitTorso(skin, o, main, accent, pin);
                d["upperArm"] = upper;
                d["forearm"] = fore;
                d["hand"] = Hand(o.Top == Top.Space ? Glove : skin);
                d["handOpen"] = HandOpen(o.Top == Top.Space ? Glove : skin);
                d["cushion"] = Cushion();
            }
            if (Wanted('L'))
            {
                // Robe de magicien : d'une seule pièce avec le buste (voir RobeCloth), portée sur le bas choisi.
                // Vestiaire 2.0 : la coupe donne la forme, le bas porté (_bottom) son décor.
                var cut = Bottoms.Cut(o.Bottom);
                _bottom = o.Bottom; _legSkin = skin;
                d["shorts"] = o.Top == Top.Robe && !Frame.Natural ? RobeSkirt(main, accent, o.Motif) : Hips(cut, bottom, accent, pin);
                if (cut == Bottom.Skirt) d["shorts"] = SkirtPart(bottom, pin, o.Top == Top.Robe);
                d["thigh"] = cut == Bottom.Skirt ? SkirtThigh(skin, bottom, o.Top == Top.Robe)
                    : BareLegs(cut) ? ShortsThigh(skin, bottom, cut)
                    : LegPart(MascotRig.Thigh, 0.3f, 0.25f, cut, bottom, pin, false);
                d["shin"] = BareLegs(cut)
                    // Ballerines, claquettes : cheville nue (on voit le dessus du pied), pas de chaussette.
                    ? Shin(skin, BareAnkles(o.Shoe) ? new Rgba(0, 0, 0, 0) : Rgba.FromHex(o.Sock), main)
                    : LegPart(MascotRig.Shin, 0.25f, 0.21f, cut, bottom, pin, true);
                if (cut == Bottom.Skirt) SkirtShin(d["shin"]);
                _bottom = cut;
                if (o.Shoe == Core.Shoe.RainBoots) BootShaft(d["shin"], Rgba.FromHex(o.ShoeColor));
            }
            if (Wanted('S')) d["shoe"] = ShoePart(o.Shoe, Rgba.FromHex(o.ShoeColor), skin);
            return d;
        }

        // ================================================================== Robe de fête (têtes de partenaires)

        /// <summary>
        /// Robe de fête : corsage ajusté à manches ballon et col à volant, ceinture nouée d'un gros nœud, jupe à trois
        /// volants. Silhouette fine : bras et jambes plus minces, sans les biceps de leveur de Basile ; bracelets dorés,
        /// ballerines. Même squelette et mêmes pivots que les autres corps.
        /// </summary>
        static Dictionary<string, Part> BuildDress(Rgba skin, OutfitDef o)
        {
            var main = Rgba.FromHex(o.Main);
            var accent = Rgba.FromHex(o.Accent);
            var shin = Segment(MascotRig.Shin, 0.19f, 0.14f, skin, null, 0);
            if (o.Shoe == Core.Shoe.RainBoots) BootShaft(shin, Rgba.FromHex(o.ShoeColor));
            return new Dictionary<string, Part>
            {
                ["torso"] = OutfitTorso(skin, o, main, accent, new Rgba(0, 0, 0, 0)),
                ["shorts"] = DressSkirt(main, accent, Rgba.FromHex(o.BottomColor), o.Motif),
                ["thigh"] = Segment(MascotRig.Thigh, 0.24f, 0.19f, skin, null, 0),
                ["shin"] = shin,
                ["upperArm"] = PuffSleeveArm(skin, main, accent, o.Motif),
                ["forearm"] = Segment(MascotRig.Forearm, 0.165f, 0.13f, skin, (img, limb, ax, bx) =>
                {
                    // Deux bracelets dorés au poignet.
                    float u = U;
                    for (int i = 0; i < 2; i++)
                    {
                        float x = ax + (bx - ax) * (0.8f + i * 0.09f);
                        var band = Shape.Intersect(limb.Grow(0.025f * u), Shape.Box(x, img.Height * 0.5f, 0.022f * u, u));
                        Toon.Part(img, band, Gold, 0.2f * u, Limb);
                    }
                }, 0),
                ["hand"] = Hand(skin),
                ["handOpen"] = HandOpen(skin),
                ["shoe"] = ShoePart(o.Shoe, Rgba.FromHex(o.ShoeColor), skin),
                ["cushion"] = Cushion(),
            };
        }

        /// <summary>Corsage ajusté : épaules arrondies, taille marquée, coutures princesse, col à volant, ceinture nouée.</summary>
        static Part DressTorso(Rgba skin, Rgba main, Rgba accent, Motif motif)
        {
            var part = Canvas(2.3f, 2.2f, out var img, out float cx, out float cy);
            float u = U;
            Toon.Part(img, Shape.Tapered(cx, cy + 0.5f * u, 0.21f * u, cx, cy + 0.95f * u, 0.19f * u), skin, u, Body);
            if (skin.a > 0) img.Fill(Shape.Ellipse(cx, cy + 0.82f * u, 0.25f * u, 0.1f * u), skin.Shadow(0.7f).WithAlpha(0.6f), 0.08f * u);
            var shoulders = Shape.Smooth(Shape.Circle(cx - 0.76f * u, cy + 0.54f * u, 0.27f * u), Shape.Circle(cx + 0.76f * u, cy + 0.54f * u, 0.27f * u), 0.2f * u);
            var bodice = Shape.Poly(cx - 0.6f * u, cy + 0.5f * u, cx + 0.6f * u, cy + 0.5f * u, cx + 0.52f * u, cy + 0.0f * u, cx + 0.36f * u, cy - 0.5f * u,
                cx + 0.42f * u, cy - 0.72f * u, cx - 0.42f * u, cy - 0.72f * u, cx - 0.36f * u, cy - 0.5f * u, cx - 0.52f * u, cy + 0.0f * u).Grow(0.05f * u);
            var neck = Shape.Ellipse(cx, cy + 0.68f * u, 0.27f * u, 0.25f * u);
            var cloth = Shape.Subtract(Shape.Smooth(shoulders, bodice, 0.22f * u), neck);
            if (Frame.Natural)
            {
                // Corps du jeu : l'épaule est celle du corps, sous la manche ballon. Aucun disque ne dépasse derrière elle.
                float c = Frame.Chest * u, w = 0.34f * u, hip = 0.4f * u;
                var fitted = Shape.Poly(cx - c, cy + 0.42f * u, cx + c, cy + 0.42f * u, cx + c * 0.94f, cy + 0.0f * u, cx + w, cy - 0.5f * u,
                    cx + hip, cy - 0.72f * u, cx - hip, cy - 0.72f * u, cx - w, cy - 0.5f * u, cx - c * 0.94f, cy + 0.0f * u).Grow(0.04f * u);
                cloth = Shape.Subtract(Shape.Smooth(NatShoulders(cx, cy, 0f), fitted, 0.12f * u), neck);
            }
            Toon.Part(img, cloth, main, 2 * u, Body);
            // Motif (pois…) : sur tout le tissu, trait compris, coupé net au bord.
            ApplyMotif(img, Full(cloth), motif, main, accent, false);
            for (int sd = -1; sd <= 1; sd += 2)
                img.FillClipped(cloth, Shape.Arc(cx + sd * 0.95f * u, cy - 0.05f * u, 0.62f * u, sd > 0 ? 150f : -30f, sd > 0 ? 210f : 30f, 0.014f * u), main.Shadow(0.7f).WithAlpha(0.55f), 1.5f);
            // Col à volant : petits ronds le long de l'encolure.
            Shape ruffle = null;
            for (int i = 0; i <= 10; i++)
            {
                double a = (195 + i * 15) * Math.PI / 180;
                var c = Shape.Circle(cx + (float)Math.Cos(a) * 0.33f * u, cy + 0.68f * u + (float)Math.Sin(a) * 0.3f * u, 0.075f * u);
                ruffle = ruffle == null ? c : Shape.Union(ruffle, c);
            }
            Toon.Part(img, Shape.Subtract(ruffle, neck), accent, 0.5f * u, Body);
            // Ceinture et gros nœud sur le côté, pans qui tombent sur la jupe.
            var sash = Shape.Intersect(Shape.Box(cx, cy - 0.6f * u, 0.55f * u, 0.09f * u, 0.05f * u), Full(cloth));
            Toon.Part(img, sash, accent, u, Body);
            float kx = cx - 0.34f * u, ky = cy - 0.6f * u;
            var tails = Shape.Union(Shape.Tapered(kx - 0.02f * u, ky - 0.04f * u, 0.05f * u, kx - 0.13f * u, ky - 0.34f * u, 0.035f * u),
                Shape.Tapered(kx + 0.02f * u, ky - 0.04f * u, 0.05f * u, kx + 0.1f * u, ky - 0.31f * u, 0.035f * u));
            Toon.Part(img, tails, accent.Shade(0.92f), 0.4f * u, Limb);
            var loops = Shape.Union(Shape.Ellipse(kx - 0.13f * u, ky + 0.05f * u, 0.14f * u, 0.085f * u, 25f), Shape.Ellipse(kx + 0.13f * u, ky + 0.05f * u, 0.14f * u, 0.085f * u, -25f));
            Toon.Part(img, loops, accent, 0.4f * u, Limb);
            Toon.Part(img, Shape.Circle(kx, ky + 0.02f * u, 0.055f * u), accent.Shade(0.9f), 0.2f * u, Limb);
            part.PivotY = cy;
            return part;
        }

        /// <summary>Jupe à trois volants (alternance de deux couleurs), plis doux, bas festonné bordé d'un liseré.</summary>
        static Part DressSkirt(Rgba main, Rgba accent, Rgba piping, Motif motif)
        {
            var part = Canvas(2.3f, 1.4f, out var img, out float cx, out float cy);
            float u = U;
            Shape Tier(float top, float bottom, float wTop, float wBottom, int scallops)
            {
                var s = Shape.Poly(cx - wTop * u, cy + top * u, cx + wTop * u, cy + top * u, cx + wBottom * u, cy + bottom * u, cx - wBottom * u, cy + bottom * u);
                float rr = wBottom * u / scallops * 1.08f;
                for (int i = 0; i < scallops; i++)
                    s = Shape.Union(s, Shape.Circle(cx - wBottom * u + (i + 0.5f) * 2 * wBottom * u / scallops, cy + bottom * u, rr));
                return s;
            }
            void Draw(Shape tier, Rgba c, float top, float bottom, float wTop, float wBottom, int folds)
            {
                Toon.Part(img, tier, c, 1.4f * u, Body);
                // Motif sur les volants de la couleur principale seulement (pas sur le volant clair).
                if (c.Equals(main)) ApplyMotif(img, Full(tier), motif, main, accent, false);
                for (int i = 1; i < folds; i++)
                {
                    float t = i / (float)folds;
                    float xt = cx + (t * 2 - 1) * wTop * 0.9f * u, xb = cx + (t * 2 - 1) * wBottom * 0.95f * u;
                    img.FillClipped(tier, Shape.Capsule(xt, cy + (top - 0.06f) * u, xb, cy + (bottom + 0.02f) * u, 0.016f * u), c.Shadow(0.72f).WithAlpha(0.45f), 2.5f);
                }
            }
            var t3 = Tier(-0.12f, -0.56f, 0.74f, 0.98f, 9);
            Draw(t3, main, -0.12f, -0.56f, 0.74f, 0.98f, 8);
            img.FillClipped(t3, t3.Move(0, 0.05f * u).Not(), piping, 1f);
            var t2 = Tier(0.16f, -0.24f, 0.56f, 0.8f, 8);
            Draw(t2, accent, 0.16f, -0.24f, 0.56f, 0.8f, 7);
            var t1 = Tier(0.46f, 0.06f, 0.42f, 0.6f, 7);
            Draw(t1, main, 0.46f, 0.06f, 0.42f, 0.6f, 6);
            part.PivotY = cy;
            return part;
        }

        /// <summary>Bras fin (sans biceps) avec une manche ballon froncée, bordée d'un volant.</summary>
        static Part PuffSleeveArm(Rgba skin, Rgba main, Rgba accent, Motif motif)
        {
            float length = MascotRig.UpperArm, ra = 0.2f, rb = 0.155f, pad = 0.12f;
            var part = Canvas(length + ra + rb + pad * 2, 0.76f, out var img, out _, out float cy);
            float u = U, ax = (pad + ra) * u, bx = ax + length * u;
            Toon.Part(img, Shape.Tapered(ax, cy, ra * u, bx, cy, rb * u), skin, ra * 2.4f * u, Limb);
            var puff = Shape.Ellipse(ax + 0.12f * u, cy, 0.34f * u, 0.3f * u);
            Toon.Part(img, puff, main, 0.7f * u, Limb);
            ApplyMotif(img, puff, motif, main, accent, false);
            for (int k = -1; k <= 1; k++)
                img.FillClipped(puff, Shape.Arc(ax - 0.28f * u, cy + k * 0.1f * u, 0.52f * u, -18f, 18f, 0.014f * u), main.Shadow(0.72f).WithAlpha(0.5f), 1.5f);
            Shape ruffle = null;
            for (int k = -3; k <= 3; k++)
            {
                var c = Shape.Circle(ax + 0.42f * u - Math.Abs(k) * 0.025f * u, cy + k * 0.085f * u, 0.06f * u);
                ruffle = ruffle == null ? c : Shape.Union(ruffle, c);
            }
            Toon.Part(img, ruffle, accent, 0.4f * u, Limb);
            part.PivotX = ax; part.PivotY = cy;
            return part;
        }

        // ================================================================== Haut

        static Part OutfitTorso(Rgba skin, OutfitDef o, Rgba main, Rgba accent, Rgba pin)
        {
            var torso = OutfitTorsoCloth(skin, o, main, accent, pin);
            // Logo d'un partenaire, cousu en grand au milieu de la poitrine.
            if (o.Emblem == Emblem.Patch)
            {
                float x = torso.Image.Width * 0.5f, y = torso.Image.Height * 0.5f;
                var (dx, dy, r) = PatchSpot(o.Top);
                DrawPatch(torso.Image, o.Patch, x + dx * U, y + dy * U, r * U, o.Top == Top.Dress);
            }
            return torso;
        }

        /// <summary>Place de l'écusson de partenaire selon le haut (en unités, depuis le centre du torse) et son rayon.</summary>
        static (float dx, float dy, float r) PatchSpot(Top top)
        {
            switch (top)
            {
                case Top.Hoodie: return (0f, -0.12f, 0.3f);   // au-dessus de la poche
                case Top.Jacket: return (0f, -0.12f, 0.18f);  // sur le t-shirt, entre les pans
                case Top.Suit: case Top.Shirt: case Top.Space: return (0.36f, 0.02f, 0.17f);
                case Top.Robe: return (-0.36f, -0.05f, 0.17f);
                case Top.Dress: return (0f, -0.06f, 0.3f);    // broche dorée au milieu du corsage
                default: return (0f, -0.3f, 0.4f);            // débardeur, t-shirt, maillot, pull : en grand
            }
        }

        static Part OutfitTorsoCloth(Rgba skin, OutfitDef o, Rgba main, Rgba accent, Rgba pin)
        {
            if (o.Top == Top.Dress) return DressTorso(skin, main, accent, o.Motif);
            if (o.Top == Top.Tank) return TankTorso(skin, main, accent, o.Emblem, o.Belt, o.Motif, accent);
            if (o.Top == Top.Suit)
            {
                var suit = SuitTorso(skin, main, pin);
                // Épinglette au revers (Légende…).
                if (o.Emblem != Emblem.None && o.Emblem != Emblem.Patch)
                {
                    float sx = suit.Image.Width * 0.5f, sy = suit.Image.Height * 0.5f;
                    DrawEmblem(suit.Image, o.Emblem, sx - (Frame.Natural ? 0.33f : 0.42f) * U, sy + 0.24f * U, 0.1f * U, accent, main);
                }
                return suit;
            }

            // Robe de magicien (corps du jeu) : le buste et le bas évasé sont une seule image, plus haute vers le bas ; le
            // centre du buste (pivot) reste à la même distance du haut que pour les autres vêtements.
            bool longRobe = o.Top == Top.Robe && Frame.Natural;
            var part = Canvas(2.3f, 2.2f + (longRobe ? RobeExtra : 0f), out var img, out float cx0, out float cy0);
            float u = U, cx = cx0, cy = longRobe ? img.Height - 1.1f * u : cy0;

            // Cou (peau) et ombre du menton.
            // (peau invisible = icône du vêtement seul : ni cou ni ombre)
            if (skin.a > 0)
            {
                Toon.Part(img, Shape.Tapered(cx, cy + 0.5f * u, 0.26f * u, cx, cy + 0.95f * u, 0.24f * u), skin, u, Body);
                if (skin.a > 0) img.Fill(Shape.Ellipse(cx, cy + 0.82f * u, 0.3f * u, 0.12f * u), skin.Shadow(0.7f).WithAlpha(0.6f), 0.08f * u);
            }

            // Silhouette commune : épaules couvertes, buste jusqu'à la taille (la robe descend un peu plus bas).
            float hemY = o.Top == Top.Robe ? -1.0f : -0.92f;
            var shoulders = Shape.Smooth(
                Shape.Smooth(Shape.Circle(cx - 0.8f * u, cy + 0.55f * u, 0.31f * u), Shape.Circle(cx + 0.8f * u, cy + 0.55f * u, 0.31f * u), 0.2f * u),
                Shape.Poly(cx - 0.86f * u, cy + 0.68f * u, cx + 0.86f * u, cy + 0.68f * u, cx + 0.66f * u, cy + 0.05f * u, cx - 0.66f * u, cy + 0.05f * u).Grow(0.08f * u), 0.25f * u);
            var body = Shape.Poly(cx - 0.66f * u, cy + 0.4f * u, cx + 0.66f * u, cy + 0.4f * u, cx + 0.64f * u, cy + hemY * u, cx - 0.64f * u, cy + hemY * u).Grow(0.05f * u);
            var cloth = Shape.Smooth(shoulders, body, 0.2f * u);
            if (Frame.Natural) cloth = NatBust(cx, cy, Frame.Cloth, hemY);
            var trim = Contrast(accent, main);

            switch (o.Top)
            {
                case Top.TShirt:
                {
                    cloth = Shape.Subtract(cloth, Shape.Ellipse(cx, cy + 0.68f * u, 0.28f * u, 0.24f * u));
                    Toon.Part(img, cloth, main, 2 * u, Body);
                    ApplyMotif(img, MotifArea(cloth, o.Motif), o.Motif, main, accent, false, FlameFoot(o.Top, cy, hemY));
                    var rib = Shape.Subtract(Shape.Ellipse(cx, cy + 0.68f * u, 0.35f * u, 0.31f * u), Shape.Ellipse(cx, cy + 0.68f * u, 0.28f * u, 0.24f * u));
                    img.FillClipped(cloth, rib, trim, 1f);
                    Folds(img, cloth, main, cx, cy);
                    Badge(img, o.Emblem, cx, cy - 0.12f * u, 0.25f * u, accent, main);
                    break;
                }
                case Top.Jersey:
                {
                    var vOut = Shape.Poly(cx - 0.3f * u, cy + 0.9f * u, cx + 0.3f * u, cy + 0.9f * u, cx, cy + 0.22f * u);
                    var vIn = Shape.Poly(cx - 0.22f * u, cy + 0.9f * u, cx + 0.22f * u, cy + 0.9f * u, cx, cy + 0.34f * u);
                    cloth = Shape.Subtract(cloth, vIn);
                    Toon.Part(img, cloth, main, 2 * u, Body);
                    ApplyMotif(img, MotifArea(cloth, o.Motif), o.Motif, main, accent, false, FlameFoot(o.Top, cy, hemY));
                    img.FillClipped(cloth, Shape.Subtract(vOut, vIn), trim, 1f);
                    // Bandes de côté et liseré des épaules.
                    for (int sgn = -1; sgn <= 1; sgn += 2)
                    {
                        img.FillClipped(MotifArea(cloth, o.Motif), Shape.Box(cx + sgn * 0.66f * u, cy - 0.3f * u, 0.09f * u, 0.75f * u), trim, 1f);
                        img.FillClipped(MotifArea(cloth, o.Motif), Shape.Capsule(cx + sgn * 0.42f * u, cy + 0.7f * u, cx + sgn * 1.0f * u, cy + 0.5f * u, 0.035f * u), trim, 1f);
                    }
                    Folds(img, cloth, main, cx, cy);
                    Badge(img, o.Emblem, cx, cy - 0.18f * u, 0.27f * u, accent, main);
                    break;
                }
                case Top.Sweater:
                {
                    Toon.Part(img, cloth, main, 2 * u, Body);
                    ApplyMotif(img, MotifArea(cloth, o.Motif), o.Motif, main, accent, false, FlameFoot(o.Top, cy, hemY));
                    Ribs(img, MotifArea(cloth, o.Motif), Shape.Box(cx, cy + (hemY - 0.01f) * u, 0.75f * u, 0.14f * u), main, cx);
                    // Col roulé.
                    var roll = Shape.Box(cx, cy + 0.6f * u, 0.27f * u, 0.17f * u, 0.12f * u);
                    Toon.Part(img, roll, main.Shade(0.95f), 0.6f * u, Body);
                    Ribs(img, roll, roll, main, cx);
                    Folds(img, cloth, main, cx, cy);
                    Badge(img, o.Emblem, cx, cy - 0.15f * u, 0.25f * u, accent, main);
                    break;
                }
                case Top.Hoodie:
                {
                    cloth = Shape.Subtract(cloth, Shape.Ellipse(cx, cy + 0.68f * u, 0.28f * u, 0.22f * u));
                    Toon.Part(img, cloth, main, 2 * u, Body);
                    ApplyMotif(img, MotifArea(cloth, o.Motif), o.Motif, main, accent, false, FlameFoot(o.Top, cy, hemY));
                    Ribs(img, MotifArea(cloth, o.Motif), Shape.Box(cx, cy + (hemY - 0.01f) * u, 0.75f * u, 0.14f * u), main, cx);
                    // Capuche tombée autour du cou.
                    var hood = Shape.Subtract(Shape.Ellipse(cx, cy + 0.6f * u, 0.5f * u, 0.3f * u), Shape.Ellipse(cx, cy + 0.68f * u, 0.29f * u, 0.22f * u));
                    Toon.Part(img, hood, main.Shade(0.9f), 0.8f * u, Body);
                    img.FillClipped(hood, Shape.Arc(cx, cy + 0.66f * u, 0.36f * u, 200f, 340f, 0.02f * u), main.Outline().WithAlpha(0.5f), 1.5f);
                    // Poche kangourou.
                    var pocket = Shape.Box(cx, cy - 0.58f * u, 0.4f * u, 0.17f * u, 0.1f * u);
                    if (MotifFull(o.Motif)) img.FillClipped(cloth, pocket, main.Shadow(0.55f), 1.5f, 0.22f);   // le motif continue sur la poche
                    else img.FillClipped(cloth, pocket, main.Shade(0.92f), 1.5f);
                    img.FillClipped(cloth, Shape.Subtract(pocket.Grow(0.015f * u), pocket), main.Outline().WithAlpha(0.6f), 1f);
                    Folds(img, cloth, main, cx, cy);
                    // Écusson au milieu de la poitrine, entre les cordons et la poche : jamais sous la manche. Les cordons
                    // sont plus courts quand il y en a un.
                    bool badge = o.Emblem != Emblem.None && o.Emblem != Emblem.Patch;
                    Badge(img, o.Emblem, cx, cy - 0.17f * u, 0.18f * u, accent, main);
                    float tip = badge ? 0.14f : 0.02f;
                    for (int sgn = -1; sgn <= 1; sgn += 2)
                    {
                        float x = cx + sgn * 0.13f * u;
                        var cord = Shape.Capsule(x, cy + 0.42f * u, x + sgn * 0.02f * u, cy + tip * u, 0.022f * u);
                        Toon.Part(img, cord, trim, 0.1f * u, Limb);
                        Toon.Part(img, Shape.Capsule(x + sgn * 0.02f * u, cy + (tip + 0.02f) * u, x + sgn * 0.02f * u, cy + (tip - 0.06f) * u, 0.03f * u), Metal, 0.1f * u, Limb);
                    }
                    break;
                }
                case Top.Shirt:
                {
                    var skinV = Shape.Poly(cx - 0.15f * u, cy + 0.78f * u, cx + 0.15f * u, cy + 0.78f * u, cx, cy + 0.38f * u);
                    cloth = Shape.Subtract(cloth, skinV);
                    Toon.Part(img, cloth, main, 2 * u, Body);
                    ApplyMotif(img, MotifArea(cloth, o.Motif), o.Motif, main, accent, false, FlameFoot(o.Top, cy, hemY));
                    // Patte de boutonnage et boutons.
                    img.FillClipped(cloth, Shape.Capsule(cx, cy + 0.38f * u, cx, cy + (hemY + 0.02f) * u, 0.012f * u), main.Outline().WithAlpha(0.6f), 1f);
                    for (int i = 0; i < 5; i++)
                        Toon.Part(img, Shape.Circle(cx + 0.04f * u, cy + (0.25f - i * 0.26f) * u, 0.032f * u), Rgba.FromHex("#F8F9FA"), 0.1f * u, Limb);
                    // Col à pointes.
                    for (int sgn = -1; sgn <= 1; sgn += 2)
                    {
                        var collar = Shape.Poly(cx + sgn * 0.15f * u, cy + 0.8f * u, cx + sgn * 0.36f * u, cy + 0.7f * u, cx + sgn * 0.26f * u, cy + 0.44f * u, cx + sgn * 0.05f * u, cy + 0.42f * u).Grow(0.02f * u);
                        Toon.Part(img, collar, main.Light(1.08f), 0.5f * u, new Toon.Style { Outline = 0.05f, Shade = 0.18f, Soft = 0.2f, Rim = 0f, Specular = false });
                    }
                    // Poche poitrine.
                    float px = cx + 0.38f * u, py = cy + 0.0f * u;
                    var pocket = Shape.Box(px, py, 0.14f * u, 0.15f * u, 0.03f * u);
                    img.FillClipped(cloth, Shape.Subtract(pocket.Grow(0.014f * u), pocket), main.Outline().WithAlpha(0.55f), 1f);
                    img.FillClipped(cloth, Shape.Box(px, py + 0.1f * u, 0.15f * u, 0.012f * u), main.Outline().WithAlpha(0.55f), 1f);
                    Folds(img, cloth, main, cx, cy);
                    break;
                }
                case Top.Jacket:
                {
                    // T-shirt dessous (couleur d'accent), col rond.
                    var tee = Shape.Subtract(Shape.Poly(cx - 0.34f * u, cy + 0.72f * u, cx + 0.34f * u, cy + 0.72f * u, cx + 0.3f * u, cy + hemY * u, cx - 0.3f * u, cy + hemY * u),
                        Shape.Ellipse(cx, cy + 0.7f * u, 0.27f * u, 0.22f * u));
                    Toon.Part(img, tee, accent, u, Body);
                    img.FillClipped(tee, Shape.Subtract(Shape.Ellipse(cx, cy + 0.7f * u, 0.32f * u, 0.27f * u), Shape.Ellipse(cx, cy + 0.7f * u, 0.27f * u, 0.22f * u)), accent.Shade(0.85f), 1f);
                    // Blouson ouvert.
                    var opening = Shape.Poly(cx - 0.24f * u, cy + 0.9f * u, cx + 0.24f * u, cy + 0.9f * u, cx + 0.2f * u, cy - 1.1f * u, cx - 0.2f * u, cy - 1.1f * u);
                    var jacket = Shape.Subtract(cloth, opening);
                    Toon.Part(img, jacket, main, 2 * u, Body);
                    ApplyMotif(img, MotifArea(jacket, o.Motif), o.Motif, main, accent, false, FlameFoot(o.Top, cy, hemY));
                    // Fermeture éclair le long des bords, col montant.
                    for (int sgn = -1; sgn <= 1; sgn += 2)
                    {
                        img.FillClipped(jacket, Shape.Capsule(cx + sgn * 0.235f * u, cy + 0.62f * u, cx + sgn * 0.205f * u, cy + (hemY - 0.05f) * u, 0.018f * u), Metal, 1f);
                        var collar = Shape.Poly(cx + sgn * 0.24f * u, cy + 0.6f * u, cx + sgn * 0.5f * u, cy + 0.72f * u, cx + sgn * 0.44f * u, cy + 0.92f * u, cx + sgn * 0.2f * u, cy + 0.82f * u).Grow(0.02f * u);
                        Toon.Part(img, collar, main.Shade(0.9f), 0.5f * u, Body);
                        img.FillClipped(jacket, Shape.Box(cx + sgn * 0.44f * u, cy - 0.5f * u, 0.15f * u, 0.016f * u, 0.006f * u, sgn * 25f), main.Outline().WithAlpha(0.7f), 1f);
                    }
                    Ribs(img, MotifArea(jacket, o.Motif), Shape.Box(cx, cy + (hemY - 0.01f) * u, 0.75f * u, 0.14f * u), main, cx);
                    Folds(img, jacket, main, cx, cy);
                    // Emblème (Blouson étoile…) : imprimé en grand sur le t-shirt, entre les deux pans, là où le bras ne
                    // le cache jamais. L'étoile est dessinée seule, sans rond, pour être la plus grande possible.
                    if (o.Emblem == Emblem.Star)
                    {
                        var ink = Contrast(main, accent);
                        img.FillClipped(tee, Star(cx, cy - 0.13f * u, 0.165f * u, 0.074f * u).Grow(0.022f * u), ink.Outline(), 1f);
                        img.FillClipped(tee, Star(cx, cy - 0.13f * u, 0.165f * u, 0.074f * u), ink, 1f);
                        img.FillClipped(tee, Star(cx - 0.01f * u, cy - 0.118f * u, 0.085f * u, 0.038f * u), ink.Light(1.25f), 0.03f * u, 0.6f);
                    }
                    else Badge(img, o.Emblem, cx, cy - 0.13f * u, 0.17f * u, main, accent);
                    break;
                }
                case Top.Robe:
                {
                    // Robe croisée : encolure en V bordée, ceinture d'étoffe.
                    var skinV = Shape.Poly(cx - 0.2f * u, cy + 0.82f * u, cx + 0.2f * u, cy + 0.82f * u, cx, cy + 0.3f * u);
                    if (longRobe)
                    {
                        // Une seule silhouette du col à l'ourlet : le buste se prolonge par un bas qui s'évase doucement
                        // jusqu'au genou. L'ourlet est bombé (plus bas au milieu), comme un tissu qui fait le tour des jambes.
                        float w0 = (Frame.Waist + Frame.Cloth) * u, w1 = RobeFlare * u, y1 = cy - (RobeLength - 0.05f) * u;
                        var flare = Shape.Poly(cx - w0, cy - 0.45f * u, cx + w0, cy - 0.45f * u, cx + w1 - 0.07f * u, y1 + 0.13f * u,
                            cx - w1 + 0.07f * u, y1 + 0.13f * u).Grow(0.07f * u);
                        cloth = Shape.Smooth(cloth, Shape.Smooth(flare, Shape.Ellipse(cx, y1 + 0.13f * u, w1 - 0.1f * u, 0.2f * u), 0.12f * u), 0.1f * u);
                    }
                    cloth = Shape.Subtract(cloth, skinV);
                    Toon.Part(img, cloth, main, 2 * u, Body);
                    var all = longRobe ? Full(cloth) : cloth;
                    ApplyMotif(img, longRobe ? all : MotifArea(all, o.Motif), o.Motif, main, accent, false, longRobe ? cy - (RobeLength - 0.02f) * u : cy + hemY * u);
                    float frontEnd = longRobe ? -(RobeLength + 0.3f) : hemY - 0.1f, frontX = longRobe ? 0.02f : 0.1f;
                    if (longRobe)
                    {
                        // Plis du bas : quatre plis en éventail sous la ceinture, chacun avec son creux d'ombre.
                        foreach (float f in new[] { -0.62f, -0.27f, 0.36f, 0.68f })
                        {
                            float xt = cx + f * 0.56f * u, xb = cx + f * RobeFlare * u, yt = cy - 0.66f * u, yb = cy - (RobeLength + 0.1f) * u;
                            float s = f < 0 ? -1f : 1f;
                            img.FillClipped(all, Shape.Poly(xt, yt, xb, yb, xb + s * 0.13f * u, yb), main.Shade(0.9f), 0.04f * u, 0.8f);
                            img.FillClipped(all, Shape.Capsule(xt, yt, xb, yb, 0.012f * u), main.Shadow(0.66f), 1.5f, 0.6f);
                        }
                        // Galon de l'ourlet : il suit le bord bombé.
                        img.FillClipped(all, Shape.Intersect(all.Move(0, 0.1f * u).Not(), Shape.HalfPlane(0, 1, cy - 1.2f * u)), trim, 1f);
                        img.FillClipped(all, Shape.Intersect(Shape.Subtract(all.Move(0, 0.115f * u).Not(), all.Move(0, 0.1f * u).Not()), Shape.HalfPlane(0, 1, cy - 1.2f * u)), main.Shadow(0.6f), 1f, 0.5f);
                    }
                    // Galon du col et du devant : une seule bande, droite et continue du col à l'ourlet.
                    var border = Shape.Union(
                        Shape.Capsule(cx - 0.2f * u, cy + 0.82f * u, cx + 0.02f * u, cy + 0.3f * u, 0.06f * u),
                        Shape.Capsule(cx + 0.2f * u, cy + 0.82f * u, cx - 0.02f * u, cy + 0.3f * u, 0.06f * u),
                        Shape.Capsule(cx + 0.02f * u, cy + 0.3f * u, cx + frontX * u, cy + frontEnd * u, 0.06f * u));
                    img.FillClipped(all, border, trim, 1f);
                    if (longRobe) img.FillClipped(all, Shape.Box(cx + 0.09f * u, cy - 1.0f * u, 0.008f * u, 0.9f * u), trim.Shadow(0.7f), 1f, 0.55f);
                    var sash = Shape.Box(cx, cy - 0.56f * u, 0.9f * u, 0.08f * u, 0.03f * u);
                    img.FillClipped(all, sash, trim.Shade(0.9f), 1f);
                    if (longRobe)
                    {
                        img.FillClipped(all, Shape.Box(cx, cy - 0.645f * u, 0.9f * u, 0.008f * u), main.Shadow(0.6f), 1f, 0.6f);
                        img.FillClipped(all, Shape.Box(cx, cy - 0.475f * u, 0.9f * u, 0.008f * u), main.Shadow(0.6f), 1f, 0.35f);
                    }
                    Toon.Part(img, Shape.Capsule(cx - 0.31f * u, cy - 0.6f * u, cx - 0.37f * u, cy - 0.86f * u, 0.04f * u), trim.Shade(0.9f), 0.2f * u, Limb);
                    Toon.Part(img, Shape.Capsule(cx - 0.27f * u, cy - 0.6f * u, cx - 0.25f * u, cy - 0.8f * u, 0.038f * u), trim.Shade(0.9f), 0.2f * u, Limb);
                    Toon.Part(img, Shape.Ellipse(cx - 0.3f * u, cy - 0.56f * u, 0.1f * u, 0.08f * u), trim.Shade(0.9f), 0.2f * u, Limb);
                    Folds(img, cloth, main, cx, cy);
                    Badge(img, o.Emblem, cx - 0.3f * u, cy - 0.02f * u, 0.16f * u, accent, main);
                    break;
                }
                case Top.Space:
                {
                    Toon.Part(img, cloth, main, 2 * u, Body);
                    // Coutures de la combinaison.
                    for (int sgn = -1; sgn <= 1; sgn += 2)
                        img.FillClipped(cloth, Shape.Capsule(cx + sgn * 0.5f * u, cy + 0.45f * u, cx + sgn * 0.48f * u, cy + hemY * u, 0.012f * u), main.Outline().WithAlpha(0.35f), 1f);
                    // Anneau du col (attache du casque).
                    var ring = Shape.Subtract(Shape.Ellipse(cx, cy + 0.62f * u, 0.44f * u, 0.22f * u), Shape.Ellipse(cx, cy + 0.66f * u, 0.3f * u, 0.14f * u));
                    Toon.Part(img, ring, Metal, 0.6f * u, new Toon.Style { Outline = 0.05f, Shade = 0.2f, Soft = 0.15f, Rim = 0.08f, RimOpacity = 0.6f, Specular = true, SpecSize = 0.1f });
                    // Boîtier de commande sur la poitrine.
                    var panel = Shape.Box(cx, cy - 0.28f * u, 0.3f * u, 0.19f * u, 0.05f * u);
                    Toon.Part(img, panel, Ink, 0.6f * u, new Toon.Style { Outline = 0.05f, Shade = 0.15f, Soft = 0.2f, Rim = 0.05f, RimOpacity = 0.4f, Specular = false });
                    string[] lights = { o.Accent, "#FFD60A", "#06D6A0" };
                    for (int i = 0; i < 3; i++)
                        Toon.Part(img, Shape.Circle(cx + (i - 1) * 0.16f * u, cy - 0.22f * u, 0.045f * u), Rgba.FromHex(lights[i]), 0.1f * u, Limb);
                    img.Fill(Shape.Box(cx, cy - 0.38f * u, 0.2f * u, 0.025f * u, 0.01f * u), Rgba.FromHex("#4CC9F0"));
                    // Ceinture technique.
                    img.FillClipped(cloth, Shape.Box(cx, cy - 0.78f * u, 0.8f * u, 0.07f * u), accent.Shade(0.8f), 1f);
                    // Écusson entre l'anneau du col et le boîtier, au milieu : jamais sous la manche.
                    Badge(img, o.Emblem, cx, cy + 0.14f * u, 0.15f * u, accent, main);
                    break;
                }
            }

            if (o.Belt) LifterBelt(img, cx, cy - 0.84f * u);
            part.PivotY = cy;
            return part;
        }

        /// <summary>Plis du tissu sur la poitrine.</summary>
        static void Folds(Raster img, Shape clip, Rgba main, float cx, float cy)
        {
            float u = U;
            var c = main.Shadow(0.7f).WithAlpha(0.5f);
            img.FillClipped(clip, Shape.Arc(cx - 0.36f * u, cy - 0.1f * u, 0.32f * u, 200f, 300f, 0.022f * u), c, 2f);
            img.FillClipped(clip, Shape.Arc(cx + 0.36f * u, cy - 0.1f * u, 0.32f * u, 240f, 340f, 0.022f * u), c, 2f);
        }

        /// <summary>Bord côtelé (bas du pull, col roulé, poignets) : fines lignes verticales.</summary>
        static void Ribs(Raster img, Shape clip, Shape band, Rgba main, float cx)
        {
            float u = U;
            var region = Shape.Intersect(clip, band);
            img.FillClipped(clip, band, main.Shade(0.9f), 1f);
            for (int i = -14; i <= 14; i++)
                img.FillClipped(region, Shape.Box(cx + i * 0.06f * u, img.Height * 0.5f, 0.008f * u, img.Height), main.Outline().WithAlpha(0.35f), 1f);
        }

        /// <summary>Avant-bras à manche longue, poignet selon le vêtement.</summary>
        static Part LongForearm(Top top, Rgba main, Rgba accent, Motif motif) =>
            Segment(MascotRig.Forearm, 0.21f, 0.17f, main, (img, limb, ax, bx) =>
            {
                float u = U;
                float x0 = ax + (bx - ax) * 0.84f;
                ApplyMotif(img, MotifArea(limb, motif), motif, main, accent, true, x0);
                var cuff = Shape.Intersect(limb.Grow(0.015f * u), Shape.HalfPlane(-1, 0, -x0));
                switch (top)
                {
                    case Top.Shirt:
                        Toon.Part(img, cuff, main.Light(1.08f), 0.4f * u, Limb);
                        img.FillClipped(cuff, Shape.Circle(x0 + 0.07f * u, img.Height * 0.5f - 0.05f * u, 0.022f * u), Rgba.FromHex("#F8F9FA"), 1f);
                        break;
                    case Top.Robe:
                        // Manche évasée bordée.
                        var flare = Shape.Intersect(Shape.Tapered(x0 - 0.1f * u, img.Height * 0.5f, 0.16f * u, bx + 0.08f * u, img.Height * 0.5f, 0.24f * u), Shape.HalfPlane(-1, 0, -x0));
                        Toon.Part(img, flare, Contrast(accent, main), 0.4f * u, Limb);
                        break;
                    case Top.Space:
                        Toon.Part(img, cuff, accent, 0.4f * u, Limb);
                        img.FillClipped(cuff, Shape.Box(x0 + 0.04f * u, img.Height * 0.5f, 0.012f * u, img.Height), Metal, 1f);
                        break;
                    default:
                        Toon.Part(img, cuff, main.Shade(0.9f), 0.4f * u, Limb);
                        for (int i = 0; i < 4; i++)
                            img.FillClipped(cuff, Shape.Box(img.Width * 0.5f, img.Height * 0.5f + (i - 1.5f) * 0.06f * u, img.Width, 0.008f * u), main.Outline().WithAlpha(0.35f), 1f);
                        break;
                }
            }, 0);

        // ================================================================== Bas

        static Shape TrouserShape(float cx, float cy)
        {
            float u = U, hx = (Frame.Natural ? Frame.Hips : 1f) * u;   // hx : largeur des hanches
            var waist = Shape.Box(cx, cy + 0.2f * u, 0.66f * hx, 0.22f * u, 0.1f * u);
            var legL = Shape.Box(cx - 0.36f * hx, cy - 0.12f * u, 0.33f * hx, 0.32f * u, 0.1f * u, -8f);
            var legR = Shape.Box(cx + 0.36f * hx, cy - 0.12f * u, 0.33f * hx, 0.32f * u, 0.1f * u, 8f);
            return Shape.Smooth(waist, Shape.Union(legL, legR), 0.15f * u);
        }

        /// <summary>Haut du bas (à la place du short) : short, pantalon, jean ou jogging.</summary>
        static Part Hips(Bottom kind, Rgba color, Rgba accent, Rgba pin)
        {
            if (kind == Bottom.Shorts && !(Frame.Natural && Frame.NoLine)) return Shorts(color);
            if (pin.a > 0 && kind != Bottom.Cargo && kind != Bottom.Baggy) return SuitHips(color, pin);
            var part = Canvas(1.9f, 1.2f, out var img, out float cx, out float cy);
            float u = U;
            if (Frame.Natural && Frame.NoLine)
            {
                // Pantalon d'une seule pièce : le bassin n'est qu'un bloc uni, de la taille aux hanches, posé SOUS les
                // cuisses. Leur haut arrondi le recouvre : aucune marche, aucun ourlet entre le bassin et la jambe, et
                // la bande du jogging (dessinée sur la jambe) court d'un seul trait de la hanche à la cheville.
                float hw = (MascotRig.HipX + (kind == Bottom.Baggy ? BagHip : 0.325f)) * u;
                // Étroit à la taille (il ne dépasse jamais du haut porté), il ne s'évase qu'aux hanches, sous le vêtement.
                float tw = (Frame.Waist - 0.05f) * u, mw = hw - 0.09f * u;
                var pelvis = Shape.Poly(cx - tw, cy + 0.44f * u, cx + tw, cy + 0.44f * u, cx + mw, cy + 0.02f * u, cx + mw, cy - 0.16f * u, cx - mw, cy - 0.16f * u, cx - mw, cy + 0.02f * u);
                img.Fill(pelvis.Grow(Frame.Line * u), color);
                BottomMotif(img, pelvis.Grow(Frame.Line * u), color, false, float.NaN);
                // Short en jean : la taille d'un jean (surpiqûre, bouton), pas une ceinture élastique.
                switch (_bottom == Bottom.DenimShorts ? Bottom.Jeans : kind)
                {
                    case Bottom.Trousers:
                        img.FillClipped(pelvis.Grow(Frame.Line * u), Shape.Box(cx, cy + 0.36f * u, hw, 0.05f * u), Rgba.FromHex("#3A2A20"), 1f);
                        Toon.Part(img, Shape.Subtract(Shape.Box(cx, cy + 0.36f * u, 0.07f * u, 0.06f * u, 0.015f * u), Shape.Box(cx, cy + 0.36f * u, 0.035f * u, 0.025f * u)), Metal, 0.2f * u, Limb);
                        break;
                    case Bottom.Jeans:
                        img.FillClipped(pelvis, Shape.Box(cx, cy + 0.32f * u, hw, 0.006f * u), Stitch, 1f);
                        Toon.Part(img, Shape.Circle(cx, cy + 0.38f * u, 0.04f * u), Brass, 0.12f * u, Limb);
                        break;
                    case Bottom.Joggers:
                        img.FillClipped(pelvis.Grow(Frame.Line * u), Shape.Box(cx, cy + 0.37f * u, hw + u, 0.08f * u), color.Shade(0.88f), 1f);
                        break;
                    case Bottom.Cargo:
                    {
                        // Ceinture de toile à passants, bouton, et la braguette surpiquée jusqu'à l'entrejambe.
                        var all = pelvis.Grow(Frame.Line * u);
                        img.FillClipped(all, Shape.Box(cx, cy + 0.375f * u, hw + u, 0.07f * u), color.Shade(0.86f), 1f);
                        img.FillClipped(all, Shape.Box(cx, cy + 0.302f * u, hw + u, 0.008f * u), color.Shade(0.6f), 1f, 0.8f);
                        foreach (float bx in new[] { -0.36f, -0.17f, 0.17f, 0.36f })
                            Toon.Part(img, Shape.Box(cx + bx * u, cy + 0.375f * u, 0.026f * u, 0.085f * u, 0.012f * u), color.Shade(0.96f), 0.25f * u, new Toon.Style { Outline = 0.05f, Shade = 0.05f, Soft = 0.1f, Rim = 0f, Specular = false });
                        img.FillClipped(all, Shape.Capsule(cx, cy + 0.3f * u, cx, cy - 0.3f * u, 0.011f * u), color.Shade(0.62f), 1f, 0.85f);
                        img.FillClipped(all, Shape.Arc(cx - 0.02f * u, cy + 0.1f * u, 0.1f * u, 270f, 360f, 0.012f * u), color.Shade(0.62f), 1f, 0.85f);
                        img.FillClipped(all, Shape.Capsule(cx + 0.08f * u, cy + 0.3f * u, cx + 0.08f * u, cy + 0.1f * u, 0.006f * u), color.Shade(0.62f), 1f, 0.85f);
                        // Poches de devant, en biais.
                        for (int s = -1; s <= 1; s += 2)
                            img.FillClipped(all, Shape.Capsule(cx + s * 0.26f * u, cy + 0.29f * u, cx + s * 0.48f * u, cy + 0.1f * u, 0.011f * u), color.Shade(0.62f), 1f, 0.85f);
                        Toon.Part(img, Shape.Circle(cx, cy + 0.375f * u, 0.036f * u), Brass, 0.12f * u, Limb);
                        break;
                    }
                    case Bottom.Baggy:
                        // Large ceinture élastique côtelée et son cordon.
                        img.FillClipped(pelvis.Grow(Frame.Line * u), Shape.Box(cx, cy + 0.37f * u, hw + u, 0.085f * u), color.Shade(0.86f), 1f);
                        for (int i = -9; i <= 9; i++)
                            img.FillClipped(pelvis.Grow(Frame.Line * u), Shape.Box(cx + i * 0.056f * u, cy + 0.375f * u, 0.007f * u, 0.07f * u), color.Shade(0.62f), 1f, 0.55f);
                        for (int s = -1; s <= 1; s += 2)
                            img.FillClipped(pelvis, Shape.Capsule(cx + s * 0.03f * u, cy + 0.32f * u, cx + s * 0.08f * u, cy + 0.1f * u, 0.016f * u), Contrast(Rgba.White, color), 1f);
                        break;
                    case Bottom.Shorts:
                        // Ceinture élastique, son cordon, et la couture de l'entrejambe.
                        img.FillClipped(pelvis.Grow(Frame.Line * u), Shape.Box(cx, cy + 0.37f * u, hw + u, 0.075f * u), color.Shade(0.86f), 1f);
                        for (int s = -1; s <= 1; s += 2)
                            img.FillClipped(pelvis, Shape.Capsule(cx + s * 0.03f * u, cy + 0.33f * u, cx + s * 0.07f * u, cy + 0.16f * u, 0.014f * u), Contrast(Rgba.White, color), 1f);
                        img.FillClipped(pelvis, Shape.Capsule(cx, cy - 0.02f * u, cx, cy - 0.3f * u, 0.012f * u), color.Shade(0.72f), 1.5f);
                        break;
                }
                part.PivotY = cy;
                return part;
            }
            var pants = TrouserShape(cx, cy);
            Toon.Part(img, pants, color, 1.4f * u, Body);
            img.FillClipped(pants, Shape.Capsule(cx, cy - 0.05f * u, cx, cy - 0.45f * u, 0.025f * u), color.Outline(), 2f);
            switch (kind)
            {
                case Bottom.Trousers:
                    // Ceinture fine et boucle.
                    img.FillClipped(pants, Shape.Box(cx, cy + 0.36f * u, 0.7f * u, 0.05f * u), Rgba.FromHex("#3A2A20"), 1f);
                    Toon.Part(img, Shape.Subtract(Shape.Box(cx, cy + 0.36f * u, 0.07f * u, 0.06f * u, 0.015f * u), Shape.Box(cx, cy + 0.36f * u, 0.035f * u, 0.025f * u)), Metal, 0.2f * u, Limb);
                    break;
                case Bottom.Jeans:
                    img.FillClipped(pants, Shape.Box(cx, cy + 0.3f * u, 0.7f * u, 0.006f * u), Stitch, 1f);
                    for (int sgn = -1; sgn <= 1; sgn += 2)
                        img.FillClipped(pants, Shape.Arc(cx + sgn * 0.62f * u, cy + 0.4f * u, 0.26f * u, sgn < 0 ? 270f : 180f, sgn < 0 ? 360f : 270f, 0.008f * u), Stitch, 1f);
                    img.FillClipped(pants, Shape.Arc(cx + 0.06f * u, cy + 0.06f * u, 0.12f * u, 180f, 300f, 0.008f * u), Stitch, 1f);
                    Toon.Part(img, Shape.Circle(cx, cy + 0.36f * u, 0.04f * u), Brass, 0.12f * u, Limb);
                    break;
                case Bottom.Joggers:
                    var band = Shape.Box(cx, cy + 0.34f * u, 0.7f * u, 0.08f * u);
                    img.FillClipped(pants, band, color.Shade(0.88f), 1f);
                    for (int i = -11; i <= 11; i++)
                        img.FillClipped(Shape.Intersect(pants, band), Shape.Box(cx + i * 0.06f * u, cy + 0.34f * u, 0.008f * u, 0.1f * u), color.Outline().WithAlpha(0.3f), 1f);
                    for (int sgn = -1; sgn <= 1; sgn += 2)
                    {
                        Toon.Part(img, Shape.Capsule(cx + sgn * 0.06f * u, cy + 0.3f * u, cx + sgn * 0.09f * u, cy + 0.08f * u, 0.018f * u), Rgba.White, 0.1f * u, Limb);
                        img.FillClipped(pants, Shape.Capsule(cx + sgn * 0.64f * (Frame.Natural ? Frame.Hips : 1f) * u, cy + 0.26f * u, cx + sgn * 0.74f * (Frame.Natural ? Frame.Hips : 1f) * u, cy - 0.4f * u, 0.035f * u), Contrast(Rgba.White, color), 1f);
                    }
                    break;
            }
            part.PivotY = cy;
            return part;
        }

        /// <summary>
        /// Robe de magicien du corps du jeu : longueur sous le centre du buste (jusqu'au genou), demi-largeur de l'ourlet,
        /// et hauteur ajoutée à l'image du buste pour la contenir (unités).
        /// </summary>
        const float RobeLength = 1.58f, RobeFlare = 0.84f, RobeExtra = 0.75f;

        /// <summary>Bas de la robe (ancienne carrure seulement) : jupe évasée qui couvre le haut des cuisses.</summary>
        static Part RobeSkirt(Rgba main, Rgba accent, Motif motif)
        {
            var part = Canvas(1.9f, 1.2f, out var img, out float cx, out float cy);
            float u = U;
            var skirt = Shape.Poly(cx - 0.6f * u, cy + 0.44f * u, cx + 0.6f * u, cy + 0.44f * u, cx + 0.84f * u, cy - 0.48f * u, cx - 0.84f * u, cy - 0.48f * u).Grow(0.06f * u);
            Toon.Part(img, skirt, main, 1.6f * u, Body);
            ApplyMotif(img, skirt, motif, main, accent, false);
            var trim = Contrast(accent, main);
            img.FillClipped(skirt, Shape.Box(cx, cy - 0.5f * u, u, 0.06f * u), trim, 1f);
            img.FillClipped(skirt, Shape.Capsule(cx + 0.1f * u, cy + 0.5f * u, cx + 0.16f * u, cy - 0.6f * u, 0.06f * u), trim, 1f);
            for (int sgn = -1; sgn <= 1; sgn += 2)
                img.FillClipped(skirt, Shape.Capsule(cx + sgn * 0.3f * u, cy + 0.2f * u, cx + sgn * 0.48f * u, cy - 0.45f * u, 0.018f * u), main.Outline().WithAlpha(0.4f), 2f);
            part.PivotY = cy;
            return part;
        }

        /// <summary>Cuisse ou tibia couvert par le pantalon (dessiné à l'horizontale, pivot à l'articulation de départ).</summary>
        /// <summary>Part de la cuisse couverte par le short (le reste est la jambe nue).</summary>
        const float ShortsLength = 0.74f, CargoLength = 1.0f;

        /// <summary>
        /// Cuisse sous un short. Corps du jeu : la jambe du short est dessinée SUR la cuisse, avec le gabarit du pantalon
        /// (même largeur à la hanche que le bassin), jusqu'à un ourlet au-dessus du genou. Elle plie donc avec la jambe :
        /// le short est une seule pièce avec le bassin, quel que soit le geste, et il s'ouvre un peu autour de la cuisse.
        /// L'ourlet est arrondi (plus bas au milieu) : on voit que le tissu fait le tour de la jambe.
        /// </summary>
        static Part ShortsThigh(Rgba skin, Rgba color, Bottom kind = Bottom.Shorts) =>
            Segment(MascotRig.Thigh, 0.29f, 0.22f, skin, (img, limb, ax, bx) =>
            {
                if (!(Frame.Natural && Frame.NoLine)) return;
                float u = U, mid = img.Height * 0.5f, line = Frame.Line * u;
                bool cargo = kind == Bottom.Cargo;
                float cut = ax + (bx - ax) * (cargo ? CargoLength : ShortsLength), round = 0.05f * u;
                // Le tube du pantalon (rayons 0,325 → 0,29, trait compris), gardé jusqu'à l'ourlet arrondi.
                var leg = Shape.Tapered(ax, mid, 0.325f * u + line, bx, mid, 0.29f * u + line);
                var tube = Shape.Subtract(leg, RoundCut(cut - round, mid, 0.36f * u, round));
                // Bermuda : il tombe droit entre les jambes, qui se séparent à mi-cuisse (deux jambes, pas une jupe).
                if (cargo) leg = Shape.Intersect(leg, Shape.HalfPlane(0.135f, -1f, -(mid - 0.385f * u) + 0.135f * ax));
                if (cargo) tube = Shape.Subtract(leg, RoundCut(cut - round, mid, 0.36f * u, round));
                // Ombre portée du short sur la cuisse, juste sous l'ourlet.
                if (skin.a > 0)
                    img.FillClipped(limb.Grow(line), Shape.Box(cut + 0.05f * u, mid, 0.06f * u, 10 * u), skin.Shadow(0.72f), 0.08f * u, 0.5f);
                img.Fill(tube, color);
                BottomMotif(img, tube, color, true, float.NaN);
                bool denim = _bottom == Bottom.DenimShorts;
                // Bord un peu plus sombre le long des deux côtés (un tube de tissu), effacé vers la hanche.
                float ext = 2f * u, slope = (0.29f - 0.325f) * u / (bx - ax);
                float r0 = 0.325f * u + line - 0.07f * u;
                var core = Shape.Poly(ax - ext, mid + (r0 - slope * ext), bx + ext, mid + (r0 + slope * (bx - ax + ext)), bx + ext, mid - (r0 + slope * (bx - ax + ext)), ax - ext, mid - (r0 - slope * ext));
                img.FillClipped(tube, Shape.Intersect(core.Not(), Shape.HalfPlane(-1, 0, -(ax + 0.22f * u))), color.Shade(0.8f), 0.16f * u, 0.75f);
                // Ourlet : un revers plus sombre qui suit l'arrondi, puis le bord net du tissu.
                var inner = Shape.Subtract(leg, RoundCut(cut - round - 0.075f * u, mid, 0.36f * u, round));
                // Short en jean : un revers retroussé, plus clair (l'envers du tissu).
                img.FillClipped(tube, inner.Not(), denim ? color.Light(1.22f) : color.Shade(0.84f), 1f);
                img.FillClipped(tube, Shape.Subtract(inner.Grow(0.014f * u), inner), color.Shade(0.66f).WithAlpha(0.75f), 1f);
                var edge = Shape.Intersect(leg, Shape.Subtract(RoundCut(cut - round, mid, 0.36f * u, round), RoundCut(cut - round + 0.7f * line, mid, 0.36f * u, round)));
                img.FillClipped(leg, edge, color.Outline(), 1f);
                // Le bas de la jambe du short est recopié sur une image à part (TrimSuffix), posée au-dessus de la cuisse ET
                // du tibia : le rond du genou ne mord jamais sur l'ourlet, la jambe sort de sous le short.
                var trim = _trimThigh ??= new Raster(img.Width, img.Height);
                var over = Shape.Intersect(Shape.Union(tube, edge), Shape.HalfPlane(-1, 0, -(ax + 0.2f * u)));
                for (int y = 0; y < img.Height; y++)
                    for (int x = 0; x < img.Width; x++)
                    {
                        float k = 0.5f - over.D(x + 0.5f, y + 0.5f);
                        if (k <= 0f) continue;
                        var c = img.Pixels[y * img.Width + x];
                        trim.Pixels[y * img.Width + x] = c.WithAlpha(c.a / 255f * Math.Min(1f, k));
                    }
                if (cargo) { CargoLeg(trim, Shape.Intersect(tube, inner), ax, cut, mid, round, color); return; }
                // Bande claire sur le côté : sur la même image, au-dessus du bassin, de la taille au revers.
                float x0 = ax - u;
                if (Bottoms.MotifOf(_bottom) != Motif.None) return;   // tissu imprimé : pas de bande
                var band = Shape.Capsule(x0, mid + SideAt(x0, ax, bx, false) * 0.66f * u, bx, mid + SideAt(bx, ax, bx, false) * 0.66f * u, denim ? 0.011f * u : 0.03f * u);
                trim.FillClipped(Shape.Intersect(tube, inner), band, denim ? Stitch : Contrast(Rgba.White, color), 1f);
            }, 0);

        /// <summary>
        /// Gabarit du pantalon du jeu (unités). Côté extérieur : hanche, genou, cheville. Côté intérieur (entre les jambes) :
        /// genou et cheville. La jambe s'affine vers la cheville par l'extérieur ; à l'intérieur elle tombe droit (elle couvre
        /// la tige d'une chaussure montante même jambe pliée), et l'entrejambe s'ouvre haut,
        /// juste sous le bassin : debout, on voit deux jambes de pantalon, pas un bloc.
        /// </summary>
        const float LegHip = 0.325f, LegKnee = 0.275f, LegAnkle = 0.225f, LegInKnee = 0.215f, LegInAnkle = 0.245f;

        /// <summary>
        /// Tout ce qui est du côté extérieur de la ligne intérieure de la jambe de pantalon (membre à l'horizontale, côté
        /// intérieur vers le bas de l'image), décalée de <paramref name="grow"/> vers l'entrejambe.
        /// </summary>
        static Shape InnerSide(float ax, float bx, float mid, bool shin, float grow)
        {
            float u = U, r0 = (shin ? LegInKnee : LegInKnee + 0.01f) * u + grow, r1 = (shin ? LegInAnkle : LegInKnee) * u + grow;
            float dx = bx - ax, dy = r0 - r1, l = (float)Math.Sqrt(dx * dx + dy * dy);
            float nx = -dy / l, ny = dx / l;   // normale vers l'extérieur de la jambe (haut de l'image)
            return Shape.HalfPlane(-nx, -ny, -(nx * ax + ny * (mid - r0)));
        }

        /// <summary>Ligne arrondie de l'ourlet du pantalon (plus bas au milieu : le tissu fait le tour de la cheville), remontée de <paramref name="up"/>.</summary>
        static Shape HemCut(float bx, float mid, float up)
        {
            float u = U, line = Frame.Line * u;
            return RoundCut(bx - (Hem + 0.012f) * u - up, mid + (LegAnkle - LegInAnkle) * 0.5f * u, (LegAnkle + LegInAnkle) * 0.5f * u + line, 0.042f * u);
        }

        /// <summary>Jambe de pantalon du corps du jeu : voir <see cref="LegPart"/>.</summary>
        static void GameLeg(Raster img, Shape limb, float ax, float bx, Bottom kind, Rgba color, Rgba pin, bool shin)
        {
            float u = U, mid = img.Height * 0.5f, line = Frame.Line * u;
            // Un vrai vêtement : le tissu est uni, avec seulement un bord un peu plus sombre tout autour de la jambe (comme
            // un tube). Cette ombre ne dépend pas de l'angle : au genou, la cuisse et le tibia ont exactement la même
            // teinte, on ne voit plus de pièce posée sur l'autre. Vers la hanche, le bord s'efface : la cuisse se fond
            // dans le bassin.
            var keep = InnerSide(ax, bx, mid, shin, line);
            // Cuisse : le rond de la hanche reste entier (il couvre le bassin), puis l'intérieur de la jambe se creuse en
            // un arrondi : c'est l'entrejambe.
            if (!shin) keep = Shape.Smooth(keep, Shape.Circle(ax, mid, LegHip * u + line), 0.16f * u);
            var cloth = Shape.Intersect(limb.Grow(line), keep);
            img.Erase(keep.Not(), 1f);
            img.Fill(cloth, color);
            // Le bord sombre suit les côtés de la jambe prolongée, pas ses bouts ronds : rien ne dessine le genou.
            var core = Shape.Intersect(NatBand.Grow(-0.07f * u), InnerSide(ax, bx, mid, shin, -0.07f * u));
            var rim = core.Not();
            if (!shin) rim = Shape.Intersect(rim, Shape.HalfPlane(-1, 0, -(ax + 0.22f * u)));
            img.FillClipped(cloth, rim, color.Shade(0.8f), 0.16f * u, 0.75f);
            Stripes(img, cloth, true, pin);
            // Les flammes montent de l'ourlet : sur le tibia seulement.
            if (Bottoms.MotifOf(_bottom) != Motif.Flames || shin) BottomMotif(img, cloth, color, true, bx - Hem * u);
            var fold = color.Shade(0.68f);
            float inK = (shin ? LegInKnee : LegInKnee + 0.01f) * u, inA = (shin ? LegInAnkle : LegInKnee) * u;
            if (shin)
            {
                // Cassure du tissu sur la chaussure : deux petits plis en biais au-dessus de l'ourlet.
                float hx = bx - Hem * u;
                img.FillClipped(cloth, Shape.Capsule(hx - 0.085f * u, mid - inA - line, hx - 0.14f * u, mid + 0.03f * u, 0.012f * u), fold, 1.5f, 0.6f);
                img.FillClipped(cloth, Shape.Capsule(hx - 0.17f * u, mid + LegAnkle * u + line, hx - 0.205f * u, mid + 0.08f * u, 0.012f * u), fold, 1.5f, 0.55f);
            }
            switch (kind)
            {
                case Bottom.Jeans:
                    // Surpiqûre du côté : des points épais, tout près du bord extérieur.
                    SideLine(img, cloth, ax, bx, mid, shin, 0.78f, 0.011f * u, Stitch, 0.075f * u);
                    if (_bottom == Bottom.RippedJeans) Rips(img, cloth, ax, bx, mid, shin, color);
                    if (shin)
                    {
                        // Revers clair, sa surpiqûre et son ombre.
                        img.FillClipped(cloth, HemCut(bx, mid, 0.1f * u), color.Light(1.16f), 1f);
                        img.FillClipped(cloth, Shape.Subtract(HemCut(bx, mid, 0.118f * u), HemCut(bx, mid, 0.1f * u)), color.Shade(0.62f), 1f, 0.8f);
                        img.FillClipped(cloth, Shape.Subtract(HemCut(bx, mid, 0.07f * u), HemCut(bx, mid, 0.052f * u)), Stitch, 1f, 0.9f);
                    }
                    break;
                case Bottom.Joggers:
                    // Bande latérale : elle suit le bord extérieur de la jambe, à la même distance sur la cuisse et le
                    // tibia, pour ne pas casser au genou.
                    if (_bottom == Bottom.TrackPants)
                    {
                        // Survêtement : deux fines bandes côte à côte.
                        SideLine(img, cloth, ax, bx, mid, shin, 0.74f, 0.015f * u, Contrast(Rgba.White, color));
                        SideLine(img, cloth, ax, bx, mid, shin, 0.58f, 0.015f * u, Contrast(Rgba.White, color));
                    }
                    else if (_bottom != Bottom.Pyjama) SideLine(img, cloth, ax, bx, mid, shin, 0.66f, 0.032f * u, Contrast(Rgba.White, color));
                    if (shin)
                    {
                        // Bord côtelé resserré à la cheville.
                        var cuff = Shape.Intersect(cloth, HemCut(bx, mid, 0.12f * u));
                        img.FillClipped(cloth, cuff, color.Shade(0.86f), 1f);
                        for (int i = -4; i <= 4; i++)
                            img.FillClipped(cuff, Shape.Box(img.Width * 0.5f, mid + 0.02f * u + i * 0.062f * u, img.Width, 0.011f * u), color.Shade(0.6f), 1f, 0.5f);
                        img.FillClipped(cloth, Shape.Subtract(HemCut(bx, mid, 0.136f * u), HemCut(bx, mid, 0.12f * u)), color.Shade(0.6f), 1f, 0.75f);
                    }
                    break;
                default:
                    // Pli du pantalon, d'un trait de la hanche à l'ourlet (pas sur les rayures du costume).
                    if (pin.a == 0 && Bottoms.MotifOf(_bottom) == Motif.None) SideLine(img, cloth, ax, bx, mid, shin, 0.1f, 0.011f * u, color.Shade(0.72f).WithAlpha(0.5f));
                    if (shin) img.FillClipped(cloth, Shape.Subtract(HemCut(bx, mid, 0.085f * u), HemCut(bx, mid, 0.068f * u)), color.Shade(0.66f), 1f, 0.7f);
                    break;
            }
            // Ourlet arrondi juste au-dessus de la cheville : le pantalon tombe sur la chaussure sans la cacher. Le trait
            // du corps suit ensuite ce bord net.
            if (shin) img.Erase(HemCut(bx, mid, 0f), 1f);
        }

        static Part LegPart(float length, float ra, float rb, Bottom kind, Rgba color, Rgba pin, bool shin) =>
            // Corps naturel : même gabarit pour tous les pantalons, une jambe de pantalon qui a de la carrure, plus large
            // à la cheville que la tige d'une chaussure montante.
            Segment(length, Frame.Natural ? (kind == Bottom.Baggy ? BagKnee : shin ? LegKnee : LegHip) : ra, Frame.Natural ? (kind == Bottom.Baggy ? BagKnee : shin ? LegAnkle : LegKnee) : rb, color, (img, limb, ax, bx) =>
            {
                if (Frame.Natural && Frame.NoLine) { if (kind == Bottom.Baggy) BaggyLeg(img, ax, bx, color, pin, shin); else GameLeg(img, limb, ax, bx, kind, color, pin, shin); return; }
                float u = U, mid = img.Height * 0.5f;
                Stripes(img, limb, true, pin);
                switch (kind)
                {
                    case Bottom.Jeans:
                        if (Frame.Natural) SideLine(img, limb, ax, bx, mid, shin, 0.62f, 0.006f * u, Stitch);
                        else img.FillClipped(limb, Shape.Box(img.Width * 0.5f, mid + rb * 0.55f * u, img.Width, 0.006f * u), Stitch, 1f);
                        if (shin)
                        {
                            var hem = Shape.Intersect(limb.Grow(0.02f * u), Shape.HalfPlane(-1, 0, -(ax + (bx - ax) * 0.88f)));
                            Toon.Part(img, hem, color.Light(1.15f), 0.3f * u, Limb);
                        }
                        break;
                    case Bottom.Joggers:
                        // Bande latérale : elle suit le bord extérieur de la jambe, à la même distance sur la cuisse et le
                        // tibia, pour ne pas casser au genou.
                        if (Frame.Natural) SideLine(img, limb, ax, bx, mid, shin, 0.66f, 0.032f * u, Contrast(Rgba.White, color));
                        else img.FillClipped(limb, Shape.Box(img.Width * 0.5f, mid + rb * 0.7f * u, img.Width, 0.03f * u), Contrast(Rgba.White, color), 1f);
                        if (shin)
                        {
                            var cuff = Shape.Intersect(limb.Grow(0.01f * u), Shape.HalfPlane(-1, 0, -(ax + (bx - ax) * 0.86f)));
                            Toon.Part(img, cuff, color.Shade(0.88f), 0.3f * u, Limb);
                            for (int i = 0; i < 4; i++)
                                img.FillClipped(cuff, Shape.Box(img.Width * 0.5f, mid + (i - 1.5f) * 0.06f * u, img.Width, 0.008f * u), color.Outline().WithAlpha(0.35f), 1f);
                        }
                        break;
                    default:
                        // Pli du pantalon.
                        img.FillClipped(limb, Shape.Box(img.Width * 0.5f, mid + 0.02f * u, img.Width, 0.008f * u), color.Outline().WithAlpha(0.35f), 1f);
                        break;
                }
            }, 0);

        /// <summary>
        /// Bande ou couture le long du bord extérieur de la jambe. Sur le tibia, elle tourne autour du genou (un arc centré
        /// sur l'articulation, au même écart que sur la cuisse) : quel que soit l'angle du genou, la bande de la cuisse et
        /// celle du tibia se rejoignent sans cassure, comme sur un vrai pantalon qui plie.
        /// </summary>
        /// <param name="dash">Longueur d'un point de couture (0 : trait continu) ; l'écart entre deux points fait les deux tiers.</param>
        static void SideLine(Raster img, Shape limb, float ax, float bx, float mid, bool shin, float at, float half, Rgba c, float dash = 0f)
        {
            float u = U;
            // Au genou, chaque bande dépasse un peu de son os : quand la jambe plie, les deux bandes se croisent en un
            // seul coin au lieu de s'écarter. Jambe tendue, les deux bouts se superposent exactement.
            float over = SideAt(shin ? ax : bx, ax, bx, shin) * at * 0.5f * u;
            float x0 = shin ? ax - over : ax - u, x1 = shin ? bx + u : bx + over;
            var band = Shape.Capsule(x0, mid + SideAt(x0, ax, bx, shin) * at * u, x1, mid + SideAt(x1, ax, bx, shin) * at * u, half);
            if (dash > 0f)
            {
                // Pointillé : on ne garde de la bande que des tronçons réguliers, arrondis aux deux bouts.
                var solid = band; float period = dash * 1.67f, start = ax;
                band = new Shape((x, y) =>
                {
                    float m = (x - start) % period; if (m < 0) m += period;
                    return Math.Max(solid.D(x, y), Math.Abs(m - period * 0.5f) - dash * 0.5f);
                }, solid.X0, solid.Y0, solid.X1, solid.Y1);
            }
            if (!(Frame.Natural && Frame.NoLine)) { img.FillClipped(limb, band, c, 1f); return; }
            // Corps du jeu : la bande est une image à part (TrimSuffix), posée au-dessus de la cuisse ET du tibia. Le rond du
            // genou ne la recouvre donc jamais : elle court d'un trait de la hanche à la cheville, comme sur un vrai vêtement.
            var trim = shin ? (_trimShin ??= new Raster(img.Width, img.Height)) : (_trimThigh ??= new Raster(img.Width, img.Height));
            trim.FillClipped(limb, band, c, 1f);
        }

        [ThreadStatic] static Raster _trimThigh, _trimShin;

        // ------------------------------------------------------------------ Vestiaire 2.0 : décor des bas

        /// <summary>Le bas porté (son décor), pendant qu'on dessine ses pièces avec la coupe d'un bas d'origine.</summary>
        [ThreadStatic] static Bottom _bottom;
        [ThreadStatic] static Rgba _legSkin;

        /// <summary>Imprimé du bas porté sur une de ses pièces (bassin à la verticale, jambe à l'horizontale).</summary>
        static void BottomMotif(Raster img, Shape clip, Rgba color, bool limb, float foot)
        {
            var m = Bottoms.MotifOf(_bottom);
            if (m == Motif.None || (m == Motif.Flames && float.IsNaN(foot))) return;
            ApplyMotif(img, MotifArea(clip, m), m, color, Rgba.White, limb, foot);
        }

        /// <summary>
        /// Jean troué : une déchirure en travers de la cuisse (au-dessus du genou) et une plus petite sur le tibia. On voit
        /// la peau, des fils blancs restent tendus en travers, et le bord du trou est effiloché (plus clair).
        /// </summary>
        static void Rips(Raster img, Shape cloth, float ax, float bx, float mid, bool shin, Rgba color)
        {
            float u = U;
            float x = ax + (bx - ax) * (shin ? 0.36f : 0.66f), y = mid + (shin ? -0.02f : 0.03f) * u;
            float rx = (shin ? 0.032f : 0.045f) * u, ry = (shin ? 0.085f : 0.13f) * u;
            var skin = _legSkin.a > 0 ? _legSkin : new Rgba(224, 172, 105, 255);
            var hole = Shape.Ellipse(x, y, rx, ry, shin ? 8f : -6f);
            img.FillClipped(cloth, hole.Grow(0.02f * u), color.Light(1.3f), 0.012f * u);
            img.FillClipped(cloth, hole, skin.Shadow(0.9f), 1f);
            img.FillClipped(cloth, Shape.Intersect(hole, hole.Move(0.018f * u, 0).Not()), skin.Shadow(0.6f), 0.02f * u, 0.6f);
            // Fils restés en travers du trou.
            for (int i = -1; i <= 1; i++)
                img.FillClipped(Shape.Intersect(cloth, hole.Grow(0.012f * u)), Shape.Capsule(x - rx * 1.4f, y + i * ry * 0.5f + 0.01f * u, x + rx * 1.4f, y + i * ry * 0.5f - 0.012f * u, 0.006f * u), Rgba.White, 1f, 0.9f);
        }

        /// <summary>Demi-largeur de la jambe du pantalon (unités) à l'abscisse x de l'image, prolongée au-delà des bouts.</summary>
        static float SideAt(float x, float ax, float bx, bool shin)
        {
            float ra = shin ? LegKnee : LegHip, rb = shin ? LegAnkle : LegKnee;
            return ra + (rb - ra) * (x - ax) / (bx - ax);
        }

        /// <summary>Hauteur de l'ourlet du pantalon au-dessus de la cheville (unités).</summary>
        const float Hem = 0.055f;

        // ================================================================== Chaussures

        static Part ShoePart(Core.Shoe kind, Rgba color, Rgba skin)
        {
            switch (kind)
            {
                case Core.Shoe.Flats: return Flats(color, skin);
                case Core.Shoe.HighTops: return HighTops(color);
                case Core.Shoe.Boots: return Boots(color);
                case Core.Shoe.Dress: return DressShoes(color);
                case Core.Shoe.Slides: return Slides(color, skin);
                case Core.Shoe.RainBoots: return RainBoots(color);
                case Core.Shoe.Runners: return Runners(color);
                case Core.Shoe.Skate: return SkateShoes(color);
                case Core.Shoe.Velcro: return VelcroShoes(color);
                case Core.Shoe.FlameKicks: return FlameKicks(color);
                case Core.Shoe.Loafers: return Loafers(color);
                case Core.Shoe.Cowboy: return CowboyBoots(color);
                case Core.Shoe.FurBoots: return FurBoots(color);
                case Core.Shoe.Bunny: return BunnySlippers(color);
                case Core.Shoe.Winged: return WingedShoes(color);
                default: return Shoe(color);
            }
        }

        /// <summary>Ballerines de trois quarts : grande ouverture où l'on voit le dessus du pied, petit nœud, semelle fine.</summary>
        static Part Flats(Rgba color, Rgba skin)
        {
            var part = Canvas(1.0f, 0.7f, out var img, out float cx, out float cy);
            float u = U, col = 0.02f;
            var body = ShoeBody(cx, cy, u, col, 1f, 0.8f);
            var open = Shape.Ellipse(cx - 0.03f * u, cy + col * u, 0.19f * u, 0.062f * u, -5f);
            LayeredShoe(img, u, body, open, color, skin, ShoeStyle,
                b => Toon.Part(img, SoleShape(cx, cy, u, 1f, -0.19f, 0.025f), color.Shade(0.6f), 0.8f * u, SoleStyle),
                front =>
                {
                    float bx = cx + 0.13f * u, by = cy - 0.035f * u;
                    Toon.Part(img, Shape.Union(Shape.Ellipse(bx - 0.045f * u, by, 0.05f * u, 0.028f * u, 20f), Shape.Ellipse(bx + 0.045f * u, by, 0.05f * u, 0.028f * u, -20f)), color.Shade(0.82f), 0.2f * u, ShoeStyle);
                    img.Fill(Shape.Circle(bx, by, 0.018f * u), color.Shade(0.7f));
                }, true);
            part.PivotX = cx - 0.08f * u; part.PivotY = cy + 0.1f * u;
            return part;
        }

        /// <summary>Baskets montantes de trois quarts : tige jusqu'au-dessus de la cheville, bout en caoutchouc blanc, lacets, pastille étoilée.</summary>
        static Part HighTops(Rgba color)
        {
            var part = Canvas(1.0f, 0.7f, out var img, out float cx, out float cy);
            float u = U, col = 0.255f;
            var body = ShoeBody(cx, cy, u, col);
            LayeredShoe(img, u, body, Opening(cx, cy, u, col), color, ShoeInside, ShoeStyle,
                b => SneakerSole(img, cx, cy, u, b, Rgba.White, color),
                front =>
                {
                    img.FillClipped(front, Shape.Ellipse(cx + 0.35f * u, cy - 0.13f * u, 0.15f * u, 0.11f * u), Rgba.White, 1f);   // bout blanc
                    img.FillClipped(front, Shape.Arc(cx + 0.35f * u, cy - 0.13f * u, 0.15f * u, 90f, 250f, 0.012f * u), Rgba.FromHex("#C9CCD6"), 1f);
                    Laces(img, front, cx, cy, u, -0.05f, 0.2f, 0.09f, -0.01f, 4, Rgba.White, color.Shade(0.72f));
                    Toon.Part(img, Shape.Circle(cx - 0.17f * u, cy + 0.06f * u, 0.058f * u), Rgba.White, 0.15f * u, Limb);
                    img.Fill(Star(cx - 0.17f * u, cy + 0.06f * u, 0.04f * u, 0.018f * u), color);
                    Toon.Part(img, Shape.Box(cx - 0.07f * u, cy + 0.23f * u, 0.095f * u, 0.034f * u, 0.03f * u, -5f), color.Light(1.06f), 0.3f * u, ShoeStyle);
                });
            part.PivotX = cx - 0.08f * u; part.PivotY = cy + 0.1f * u;
            return part;
        }

        /// <summary>Bottes en cuir de trois quarts : tige haute au revers plus foncé, crochets dorés, semelle crantée et talon.</summary>
        static Part Boots(Rgba color)
        {
            var part = Canvas(1.0f, 0.7f, out var img, out float cx, out float cy);
            float u = U, col = 0.255f;
            var body = ShoeBody(cx, cy, u, col);
            LayeredShoe(img, u, body, Opening(cx, cy, u, col), color, ShoeInside, new Toon.Style { Outline = 0.05f, Shade = 0.22f, Soft = 0.18f, Rim = 0.07f, RimOpacity = 0.5f, Specular = true, SpecSize = 0.06f },
                b =>
                {
                    var sole = Shape.Union(SoleShape(cx, cy, u, 1f, -0.2f, 0.045f), Shape.Box(cx - 0.12f * u, cy - 0.225f * u, 0.09f * u, 0.04f * u, 0.015f * u));
                    Toon.Part(img, sole, Rgba.FromHex("#2B1D14"), 0.8f * u, SoleStyle);
                    for (int i = 0; i < 7; i++)
                        img.FillClipped(sole, Shape.Box(cx + (-0.2f + i * 0.09f) * u, cy - 0.235f * u, 0.02f * u, 0.02f * u), Rgba.FromHex("#4A3528"), 1f);
                },
                front =>
                {
                    img.FillClipped(front, Shape.Box(cx - 0.08f * u, cy + 0.23f * u, 0.3f * u, 0.045f * u), color.Shade(0.72f), 1f);                    // revers
                    img.FillClipped(front, Shape.Ellipse(cx + 0.35f * u, cy - 0.13f * u, 0.16f * u, 0.11f * u), color.Shade(0.85f), 1f);             // bout
                    Laces(img, front, cx, cy, u, -0.05f, 0.17f, 0.07f, 0.0f, 3, color.Shade(0.45f));
                    for (int i = 0; i < 3; i++)
                        img.Fill(Shape.Circle(cx + (-0.005f + i * 0.04f) * u, cy + (0.18f - i * 0.07f) * u, 0.018f * u), Brass);
                });
            part.PivotX = cx - 0.08f * u; part.PivotY = cy + 0.1f * u;
            return part;
        }

        // ================================================================== Motifs et écussons

        /// <summary>Couleur d'accent, remplacée par du blanc ou un ton foncé si elle se distingue mal du tissu.</summary>
        static Rgba Contrast(Rgba accent, Rgba main)
        {
            if (Math.Abs(Luma(accent) - Luma(main)) > 0.12f || ColorDistance(accent, main) > 0.3f) return accent;
            return Luma(main) > 0.6f ? main.Shade(0.6f) : Rgba.White;
        }

        static float Luma(Rgba c) => (0.299f * c.r + 0.587f * c.g + 0.114f * c.b) / 255f;
        static float ColorDistance(Rgba a, Rgba b) => (Math.Abs(a.r - b.r) + Math.Abs(a.g - b.g) + Math.Abs(a.b - b.b)) / 765f;

        /// <summary>Motif du tissu : sur le buste à la verticale, sur les membres (dessinés à l'horizontale) dans la longueur.</summary>
        static void ApplyMotif(Raster img, Shape clip, Motif motif, Rgba main, Rgba accent, bool limb, float foot = float.NaN)
        {
            if (motif == Motif.None) return;
            float u = U, w = img.Width, h = img.Height;
            var c = Contrast(accent, main);
            switch (motif)
            {
                case Motif.Stripes:
                    // Rayures de marinière : en travers du buste, en travers des membres.
                    for (float p = 0.1f * u; p < (limb ? w : h); p += 0.2f * u)
                        img.FillClipped(clip, limb ? Shape.Box(p, h * 0.5f, 0.035f * u, h) : Shape.Box(w * 0.5f, p, w, 0.035f * u), c, 1f);
                    break;
                case Motif.Pinstripe:
                    Stripes(img, clip, limb, c.WithAlpha(0.34f));
                    break;
                case Motif.Dots:
                {
                    int row = 0;
                    for (float y = 0.1f * u; y < h; y += 0.18f * u, row++)
                        for (float x = (row % 2) * 0.1f * u + 0.05f * u; x < w; x += 0.2f * u)
                            img.FillClipped(clip, Shape.Circle(x, y, 0.035f * u), c, 1f);
                    break;
                }
                case Motif.Stars:
                {
                    int row = 0;
                    for (float y = 0.15f * u; y < h; y += 0.32f * u, row++)
                        for (float x = (row % 2) * 0.17f * u + 0.1f * u; x < w; x += 0.34f * u)
                            img.FillClipped(clip, Star(x, y, 0.065f * u, 0.028f * u), c.WithAlpha(0.9f), 1f);
                    break;
                }
                case Motif.Zigzag: Zigzag(img, clip, main, c, limb); break;
                case Motif.Camo: Camo(img, clip, main); break;
                case Motif.Flames: Flames(img, clip, main, limb, float.IsNaN(foot) ? (limb ? clip.X1 : clip.Y0) : foot); break;
                case Motif.Checker: Checker(img, clip, c); break;
                case Motif.Hearts: Hearts(img, clip, c, limb); break;
                case Motif.Waves: Waves(img, clip, c, limb); break;
                case Motif.Argyle: Argyle(img, clip, main, c, limb); break;
                case Motif.Leopard: Leopard(img, clip, main); break;
                case Motif.Flowers: Flowers(img, clip, main, c); break;
                case Motif.Rainbow: Rainbow(img, clip, limb); break;
                case Motif.Plaid:
                    for (float p = 0.12f * u; p < Math.Max(w, h); p += 0.3f * u)
                    {
                        img.FillClipped(clip, Shape.Box(w * 0.5f, p, w, 0.05f * u), c.WithAlpha(0.35f), 1f);
                        img.FillClipped(clip, Shape.Box(p, h * 0.5f, 0.05f * u, h), c.WithAlpha(0.35f), 1f);
                        img.FillClipped(clip, Shape.Box(w * 0.5f, p + 0.12f * u, w, 0.008f * u), main.Outline().WithAlpha(0.4f), 1f);
                        img.FillClipped(clip, Shape.Box(p + 0.12f * u, h * 0.5f, 0.008f * u, h), main.Outline().WithAlpha(0.4f), 1f);
                    }
                    break;
            }
        }

        static void Badge(Raster img, Emblem e, float x, float y, float r, Rgba accent, Rgba main)
        {
            if (e != Core.Emblem.None && e != Core.Emblem.Patch) DrawEmblem(img, e, x, y, r, accent, main);
        }

        // ------------------------------------------------------------------ Écussons de partenaires

        /// <summary>Logos des partenaires (Emblem.Patch). Core ne lit pas de fichier : le jeu ou l'outil de dessin les fournit.</summary>
        static readonly Dictionary<string, Raster> PatchImages = new Dictionary<string, Raster>();
        static readonly Rgba PatchRing = Rgba.FromHex("#F7A23B");

        /// <summary>Enregistre l'image (carrée, détourée en rond) d'un logo de partenaire, avant de dessiner les tenues.</summary>
        public static void RegisterPatch(string key, Raster logo)
        {
            if (!string.IsNullOrEmpty(key) && logo != null) PatchImages[key] = logo;
        }

        public static bool HasPatch(string key) => !string.IsNullOrEmpty(key) && PatchImages.ContainsKey(key);

        /// <summary>
        /// Écusson brodé : bord orange épais (le cercle du logo, élargi pour rester lisible en petit), points de couture,
        /// le logo dedans, et une ombre douce en bas à droite comme un écusson cousu sur le tissu.
        /// </summary>
        static void DrawPatch(Raster img, string key, float x, float y, float r, bool jewel = false)
        {
            float u = U, rim = Math.Max(0.045f * u, r * 0.17f);
            var outer = Shape.Circle(x, y, r + rim);
            int n = Math.Max(16, (int)(r / u * 70));
            float rr = r + rim * 0.5f;
            if (jewel)
            {
                // Broche : monture dorée brillante, perles d'or tout autour.
                Toon.Part(img, outer, Gold, 2 * (r + rim), new Toon.Style { Outline = 0.04f, Shade = 0.08f, Soft = 0.08f, ShadeStrength = 0.85f, Rim = 0.06f, RimOpacity = 0.8f, Specular = true, SpecSize = 0.08f });
                int beads = Math.Max(12, n / 2);
                for (int i = 0; i < beads; i++)
                {
                    double a = i * 2 * Math.PI / beads;
                    Toon.Part(img, Shape.Circle(x + (float)Math.Cos(a) * rr, y + (float)Math.Sin(a) * rr, rim * 0.3f), Gold.Light(1.25f), rim, new Toon.Style { Outline = 0f, Shade = 0.2f, Soft = 0.2f, Rim = 0f, Specular = true, SpecSize = 0.25f });
                }
            }
            else
            {
                Toon.Part(img, outer, PatchRing, 2 * (r + rim), new Toon.Style { Outline = 0.04f, Shade = 0.06f, Soft = 0.08f, ShadeStrength = 0.85f, Rim = 0.04f, RimOpacity = 0.6f, Specular = false });
                for (int i = 0; i < n; i++)
                {
                    double a = i * 2 * Math.PI / n, b = a + Math.PI / n;
                    img.Fill(Shape.Capsule(x + (float)Math.Cos(a) * rr, y + (float)Math.Sin(a) * rr, x + (float)Math.Cos(b) * rr, y + (float)Math.Sin(b) * rr, 0.009f * u), Rgba.White.WithAlpha(0.7f));
                }
            }
            var disc = Shape.Circle(x, y, r);
            if (key != null && PatchImages.TryGetValue(key, out var logo)) img.DrawImage(logo, x, y, 2 * r, disc);
            else
            {
                // Image absente (jamais dans le jeu publié) : un écusson neutre plutôt qu'un trou.
                img.Fill(disc, Rgba.FromHex("#FFE89A"));
                img.Fill(Star(x, y, 0.62f * r, 0.26f * r), Rgba.FromHex("#00A651"));
            }
            img.FillClipped(disc, disc.Move(-0.03f * u, 0.05f * u).Not(), Rgba.FromHex("#4A2A00").WithAlpha(0.2f), 0.05f * u);
            img.Fill(Shape.Subtract(disc.Grow(1.5f), disc), (jewel ? Gold : PatchRing).Shade(0.75f));
        }

        /// <summary>Écusson rond (couleur d'accent) avec un symbole de la couleur du tissu.</summary>
        static void DrawEmblem(Raster img, Emblem e, float x, float y, float r, Rgba badge, Rgba symbol)
        {
            badge = Contrast(badge, symbol);
            Toon.Part(img, Shape.Circle(x, y, r), badge, 2 * r, new Toon.Style { Outline = 0.05f, OutlineColor = symbol.Outline(), Shade = 0.15f, Soft = 0.2f, Rim = 0f, Specular = false });
            Shape s;
            switch (e)
            {
                case Core.Emblem.Flame: FlameEmblem(img, x, y, r, badge, symbol); return;
                case Core.Emblem.Diamond: DiamondEmblem(img, x, y, r, badge, symbol); return;
                case Core.Emblem.Planet: PlanetEmblem(img, x, y, r, badge, symbol); return;
                case Core.Emblem.Smiley: case Core.Emblem.Paw: case Core.Emblem.Note: case Core.Emblem.Sun:
                case Core.Emblem.Anchor: case Core.Emblem.Ball: case Core.Emblem.Clover: case Core.Emblem.Rocket:
                    s = SymbolShape(e, x, y, r); break;
                case Core.Emblem.Star: s = Star(x, y, 0.72f * r, 0.3f * r); break;
                case Core.Emblem.Heart:
                    s = Shape.Smooth(Shape.Union(Shape.Circle(x - 0.28f * r, y + 0.14f * r, 0.32f * r), Shape.Circle(x + 0.28f * r, y + 0.14f * r, 0.32f * r)),
                        Shape.Poly(x - 0.56f * r, y + 0.04f * r, x + 0.56f * r, y + 0.04f * r, x, y - 0.6f * r), 0.06f * r);
                    break;
                case Core.Emblem.Bolt:
                    s = Shape.Poly(x + 0.18f * r, y + 0.72f * r, x - 0.42f * r, y - 0.06f * r, x - 0.02f * r, y - 0.06f * r, x - 0.2f * r, y - 0.72f * r, x + 0.42f * r, y + 0.1f * r, x + 0.02f * r, y + 0.1f * r);
                    break;
                case Core.Emblem.Moon: s = Shape.Subtract(Shape.Circle(x, y, 0.6f * r), Shape.Circle(x + 0.32f * r, y + 0.2f * r, 0.5f * r)); break;
                case Core.Emblem.Crown:
                    s = Shape.Poly(x - 0.6f * r, y - 0.42f * r, x + 0.6f * r, y - 0.42f * r, x + 0.62f * r, y + 0.45f * r, x + 0.3f * r, y + 0.05f * r,
                        x, y + 0.56f * r, x - 0.3f * r, y + 0.05f * r, x - 0.62f * r, y + 0.45f * r);
                    break;
                case Core.Emblem.Ring: s = Shape.Subtract(Shape.Circle(x, y, 0.56f * r), Shape.Circle(x, y, 0.32f * r)); break;
                default:
                {
                    // « B » du jeu.
                    float k = r / 0.29f;
                    var stem = Shape.Box(x - 0.07f * k, y, 0.045f * k, 0.17f * k, 0.015f * k);
                    var top = Shape.Subtract(Shape.Box(x, y + 0.08f * k, 0.12f * k, 0.09f * k, 0.08f * k), Shape.Box(x, y + 0.08f * k, 0.045f * k, 0.025f * k, 0.02f * k));
                    var bot = Shape.Subtract(Shape.Box(x + 0.01f * k, y - 0.075f * k, 0.135f * k, 0.095f * k, 0.085f * k), Shape.Box(x + 0.005f * k, y - 0.075f * k, 0.055f * k, 0.03f * k, 0.025f * k));
                    s = Shape.Union(stem, Shape.Intersect(Shape.Union(top, bot), Shape.HalfPlane(-1, 0, -(x - 0.11f * k))));
                    break;
                }
            }
            img.Fill(s, symbol.Shade(0.95f));
        }

        /// <summary>Étoile à 5 branches.</summary>
        static Shape Star(float cx, float cy, float ro, float ri)
        {
            var pts = new float[20];
            for (int i = 0; i < 10; i++)
            {
                double a = Math.PI / 2 + i * Math.PI / 5;
                float r = i % 2 == 0 ? ro : ri;
                pts[i * 2] = cx + (float)Math.Cos(a) * r; pts[i * 2 + 1] = cy + (float)Math.Sin(a) * r;
            }
            return Shape.Poly(pts);
        }
    }
}
