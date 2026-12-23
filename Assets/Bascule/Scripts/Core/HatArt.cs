using System;

namespace Bascule.Core
{
    /// <summary>
    /// Chapeaux de Mon Basile. Un chapeau « couvrant » a une assise : la courbe de son bord sur la tête. Les cheveux sont
    /// coupés au-dessus de cette courbe (HairCut), comme rentrés sous le chapeau, et le chapeau porte son ombre sur le
    /// front. Chaque chapeau est dessiné avec ses coutures, sa bande et ses reflets.
    /// Repère de la tête : centre (cx, cy), rayon r, y vers le haut ; sommet du crâne à +1,02 r, sourcils vers +0,55 r.
    /// </summary>
    public static partial class HeadArtist
    {
        /// <summary>
        /// Crâne nu sous un chapeau (rien, tondu, crête) : les chapeaux enveloppants se resserrent sur la tête. Compte dans
        /// la clé du calque des objets (AvatarCatalog.ToHead, par HatFit).
        /// </summary>
        public static bool BareSkull(HairStyle s) => s == HairStyle.None || s == HairStyle.Buzz || s == HairStyle.Mohawk;

        /// <summary>
        /// Ce que le dessin d'un chapeau retient de la coiffure : 0 des cheveux (il s'élargit et se pose dessus), 1 un crâne
        /// tondu ou une crête, 2 aucun cheveu. Seule donnée de coiffure dans la clé du calque des objets : changer de
        /// coiffure sans changer de catégorie ne redessine pas le chapeau.
        /// </summary>
        public static int HatFit(HairStyle s) => s == HairStyle.None ? 2 : BareSkull(s) ? 1 : 0;

        /// <summary>
        /// Tout ce qui est au-dessus d'un bord de chapeau : à la hauteur k sur les côtés (à w rayons du milieu) et k - d au
        /// milieu. d positif : bord vu d'un peu au-dessus (chapeaux à bord) ; d négatif : bord qui descend sur les tempes
        /// (chapeaux enveloppants).
        /// </summary>
        static Shape Above(float cx, float cy, float r, float k, float d, float w = 1.15f)
        {
            float hw = w * r, y0 = cy + k * r, dip = d * r;
            return new Shape((x, y) =>
            {
                float u = (x - cx) / hw;
                if (u <= -1f || u >= 1f) return y0 - y;
                // Le bord rejoint en douceur le milieu du front.
                float yc = y0 - dip * (1f - u * u), slope = dip * 2f * u / hw;
                return (yc - y) / (float)Math.Sqrt(1f + slope * slope);
            }, -1e5f, Math.Min(y0, y0 - dip) - 2f, 1e5f, 1e5f);
        }

        /// <summary>Hauteur dont les chapeaux à bord sont relevés (comprise dans HatSeat).</summary>
        const float SeatLift = 0.08f;

        /// <summary>
        /// Assise d'un chapeau couvrant : hauteur du bord sur les côtés (k), creux au milieu (d) et demi-largeur (w), en
        /// rayons. Un chapeau enveloppant (d négatif) descend sur les tempes et serre le crâne quand il n'y a pas de cheveux.
        /// </summary>
        static bool HatSeat(Accessory hat, bool bare, out float k, out float d, out float w)
        {
            // Les cheveux de devant et des tempes vont jusqu'à 1,1 rayon ; le crâne nu s'arrête avant 1.
            w = bare ? 0.97f : 1.11f;
            switch (hat)
            {
                case Accessory.Cap: case Accessory.BackCap: case Accessory.Propeller: k = 0.55f; d = -0.17f; return true;
                case Accessory.Beanie: k = 0.47f; d = -0.26f; return true;
                case Accessory.Bandana: case Accessory.Pirate: k = 0.5f; d = -0.22f; return true;
                case Accessory.SantaHat: k = 0.5f; d = -0.24f; return true;
                case Accessory.Jester: k = 0.48f; d = -0.25f; return true;
                case Accessory.Viking: k = 0.52f; d = -0.2f; return true;
                case Accessory.Chef: k = 0.55f; d = -0.19f; return true;
                case Accessory.GradCap: k = 0.58f; d = -0.17f; return true;
                case Accessory.Beret: k = 0.6f; d = -0.15f; return true;
                case Accessory.BucketHat: k = 0.98f; d = 0.26f; w = 1.3f; return true;
                case Accessory.Cowboy: k = 0.92f; d = 0.2f; w = 1.3f; return true;
                case Accessory.StrawHat: k = 0.92f; d = 0.22f; w = 1.36f; return true;
                case Accessory.Wizard: k = 0.92f; d = 0.19f; w = 1.18f; return true;
                case Accessory.TopHat: k = 0.94f; d = 0.16f; w = bare ? 1.02f : 1.12f; return true;
            }
            k = d = 0f;
            return false;
        }

        /// <summary>
        /// Zone où les cheveux disparaissent sous le chapeau (null : le chapeau se pose sur les cheveux). Au-delà du bord du
        /// chapeau, la coupe plonge en arrondi : les cheveux plus larges que lui ressortent dessous, écrasés, sans jamais
        /// former d'épaulette à côté. Elle ne dépend que du chapeau et de la coiffure (clé HairId).
        /// </summary>
        static Shape HairCut(HeadDef h, float cx, float cy, float r)
        {
            // La crête ne se montre qu'au-dessus du bandeau : rien ne ressort dessous, sur le front.
            if (h.Hair == HairStyle.Mohawk && h.Accessory == Accessory.Headband) return Above(cx, cy, r, 0.95f, 0.22f).Not();
            // Casque d'astronaute : rien ne sort de la bulle (la coupe passe sous son cerclage).
            if (h.Accessory == Accessory.Astronaut) return Shape.Circle(cx, cy + AstroY * r, (AstroR - 0.07f) * r).Not();
            // Heaume et capuche : tous les cheveux sont dedans. Seule la grande mèche sur l'œil reste visible dans l'ouverture
            // (son sourcil n'est pas dessiné : CoveredBrow).
            if (IsHood(h.Accessory)) return CoveredBrow(h.Hair) != 0 ? HoodLock(cx, cy, r).Not() : new Shape((x, y) => -1e4f, -1e5f, -1e5f, 1e5f, 1e5f);
            if (!HatSeat(h.Accessory, BareSkull(h.Hair), out float k, out float d, out float w)) return null;
            // Crête rentrée tout entière sous un chapeau couvrant : rien ne doit en ressortir sur le front.
            if (h.Hair == HairStyle.Mohawk) return new Shape((x, y) => -1e4f, -1e5f, -1e5f, 1e5f, 1e5f);
            const float flare = 0.42f, fall = 0.5f;
            bool brim = d > 0f;
            float lift = 0.05f, cw = brim ? 1.15f : w, edge = w - 0.05f;
            return new Shape((x, y) =>
            {
                float ax = Math.Abs(x - cx) / r, u = Math.Min(1f, ax / cw);
                float yc = k + lift - d * (1f - u * u), slope = u < 1f ? 2f * d * u / cw : 0f;
                if (ax > edge)
                {
                    float t = Math.Min(1f, (ax - edge) / flare);
                    yc -= fall * t * t * (3f - 2f * t);
                    slope -= fall * 6f * t * (1f - t) / flare;
                }
                return (cy + yc * r - y) / (float)Math.Sqrt(1f + slope * slope);
            }, -1e5f, cy + (Math.Min(k, k - d) - fall) * r - 2f, 1e5f, 1e5f);
        }

        /// <summary>
        /// Nom de la coupe que <see cref="HairCut"/> applique pour ce chapeau sur cette coiffure : « 0 » quand le chapeau se
        /// pose sur les cheveux sans rien couper (ou qu'il n'y a pas de chapeau). Deux chapeaux qui donnent le même nom
        /// laissent le fond de la tête et les cheveux identiques : leurs images sont partagées (AvatarCatalog.ToHead).
        /// À tenir à jour avec HairCut (vérifié par un test).
        /// </summary>
        public static string HairCutKey(Accessory hat, HairStyle hair)
        {
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            // Ancienne tête : les taches de rousseur sont peintes sur le fond.
            if (hat == Accessory.Freckles) return "r";
            if (hair == HairStyle.Mohawk && hat == Accessory.Headband) return "b";
            if (hat == Accessory.Astronaut) return "a";
            if (IsHood(hat)) return "h";
            if (!HatSeat(hat, BareSkull(hair), out float k, out float d, out float w)) return "0";
            if (hair == HairStyle.Mohawk) return "m";
            return "s" + k.ToString("0.###", inv) + "_" + d.ToString("0.###", inv) + "_" + w.ToString("0.###", inv);
        }

        /// <summary>Bulle du casque d'astronaute : hauteur du centre et rayon, en rayons de tête.</summary>
        const float AstroY = 0.2f, AstroR = 1.45f;

        /// <summary>Vrai si les cheveux sont écrasés sous un chapeau couvrant (l'afro et les boucles n'en montrent que le bord).</summary>
        static bool HairUnderHat(HeadDef h) => HatSeat(h.Accessory, BareSkull(h.Hair), out _, out _, out _);

        /// <summary>Pièce de cheveux, coupée sous le chapeau (les coins de la coupe sont arrondis).</summary>
        static void HairPart(Raster img, Shape s, Rgba c, float size, Toon.Style st, Shape cut) =>
            Toon.Part(img, cut == null ? s : Carve(s, cut, 0.13f * img.Width * 0.29f), c, size, st);

        /// <summary>Forme a privée de b, avec des coins arrondis sur une largeur k.</summary>
        static Shape Carve(Shape a, Shape b, float k) => new Shape((x, y) =>
        {
            float da = a.D(x, y), db = -b.D(x, y), m = Math.Max(k - Math.Abs(da - db), 0f) / k;
            return Math.Max(da, db) + m * m * k * 0.25f;
        }, a.X0, a.Y0, a.X1, a.Y1);

        /// <summary>Partie commune à deux formes, avec des coins arrondis sur une largeur k.</summary>
        static Shape Round(Shape a, Shape b, float k)
        {
            var s = Carve(a, b.Not(), k);
            return new Shape(s.D, Math.Max(a.X0, b.X0), Math.Max(a.Y0, b.Y0), Math.Min(a.X1, b.X1), Math.Min(a.Y1, b.Y1));
        }

        /// <summary>
        /// Bande visible entre deux anneaux vus d'un peu au-dessus (bandeau de couronne, rayure de cône) : centre, demi-axes
        /// de l'anneau du bas (a) et de celui du haut (b).
        /// </summary>
        static Shape RingBand(float ax, float ay, float arx, float ary, float bx, float by, float brx, float bry)
        {
            const int n = 14;
            var v = new float[(n + 1) * 4];
            for (int i = 0; i <= n; i++)
            {
                double t = (-90 + 180.0 * i / n) * Math.PI / 180;
                float sn = (float)Math.Sin(t), cs = (float)Math.Cos(t);
                v[i * 2] = ax + arx * sn; v[i * 2 + 1] = ay - ary * cs;
                int j = 2 * n + 1 - i;
                v[j * 2] = bx + brx * sn; v[j * 2 + 1] = by - bry * cs;
            }
            return Shape.Poly(v);
        }

        /// <summary>Trait courbe (du point a au point c, tiré vers b), d'épaisseur ra à rc.</summary>
        static Shape Curve(float ax, float ay, float bx, float by, float ex, float ey, float ra, float re)
        {
            const int n = 8;
            Shape s = null;
            float px = ax, py = ay, pr = ra;
            for (int i = 1; i <= n; i++)
            {
                float t = i / (float)n, q = 1f - t, rr = ra + (re - ra) * t;
                float x = q * q * ax + 2f * q * t * bx + t * t * ex, y = q * q * ay + 2f * q * t * by + t * t * ey;
                var seg = Shape.Tapered(px, py, pr, x, y, rr);
                s = s == null ? seg : Shape.Union(s, seg);
                px = x; py = y; pr = rr;
            }
            return s;
        }

        /// <summary>Petite pièce au contour choisi en rayons de tête (le trait des petites pièces reste aussi gros que celui des chapeaux).</summary>
        static void Piece(Raster img, Shape s, Rgba c, float r, float size, float line = 0.045f, bool shine = true) =>
            Toon.Part(img, s, c, size * r, new Toon.Style { Outline = line / size, Shade = 0.15f, Soft = 0.1f, Rim = 0.05f, RimOpacity = 0.55f, Specular = shine, SpecSize = 0.1f });

        /// <summary>Ombre douce d'un objet posé sur la tête (rien dans une icône : il n'y a pas de tête dessous).</summary>
        static void HeadShadow(Raster img, HeadDef h, float cx, float cy, float r, Shape s, float opacity = 0.3f)
        {
            if (HatShadowOff) return;
            var skull = FaceOutline(cx, cy, r, h.Shape);
            var head = BareSkull(h.Hair) ? skull : Shape.Union(skull, Shape.Oval(cx, cy + 0.86f * r, 1.0f * r, 0.42f * r));
            img.FillClipped(head, s, Rgba.FromHex("#2A1836").WithAlpha(opacity), 0.09f * r);
        }

        /// <summary>
        /// Serre-tête qui porte des oreilles, des cornes ou des antennes : un arceau posé sur la tête. Dans une icône, il se
        /// montre en entier (ses branches ne sont plus cachées par les cheveux) : la pièce se comprend seule.
        /// </summary>
        static void Hoop(Raster img, HeadDef h, float cx, float cy, float r, Rgba c, float w = 0.085f, float span = 48f)
        {
            var arc = Shape.Arc(cx, cy + 0.12f * r, 0.96f * r, 90f - (HatShadowOff ? 84f : span), 90f + (HatShadowOff ? 84f : span), w * r);
            HeadShadow(img, h, cx, cy, r, arc.Move(0.01f * r, -0.07f * r), 0.28f);
            Piece(img, arc, c, r, 0.5f, 0.045f, false);
        }

        /// <summary>Petit détail dessiné dans une pièce (couture, pli, motif) : ne calcule que la zone du détail.</summary>
        static void Detail(Raster img, Shape clip, Shape s, Paint p, float feather = 1f, float opacity = 1f) =>
            img.FillClipped(Shape.Intersect(clip, s.Grow(feather + 1f)), s, p, feather, opacity);

        /// <summary>Points de couture : des tirets le long d'une ellipse, de a0 à a1 degrés.</summary>
        static void StitchArc(Raster img, Shape clip, float ex, float ey, float rx, float ry, float a0, float a1, int n, float w, Rgba c)
        {
            for (int i = 0; i < n; i++)
            {
                double t0 = (a0 + (a1 - a0) * (i + 0.2) / n) * Math.PI / 180, t1 = (a0 + (a1 - a0) * (i + 0.72) / n) * Math.PI / 180;
                Detail(img, clip, Shape.Capsule(ex + (float)Math.Cos(t0) * rx, ey + (float)Math.Sin(t0) * ry, ex + (float)Math.Cos(t1) * rx, ey + (float)Math.Sin(t1) * ry, w), c);
            }
        }

        /// <summary>Trait fin le long du bord d'une forme (pli, couture continue).</summary>
        static Shape Edge(Shape s, float w) => Shape.Subtract(s.Grow(w), s.Grow(-w));

        /// <summary>Couture d'un panneau : un demi-arc d'ellipse sombre, doublé d'un filet clair.</summary>
        static void SeamArc(Raster img, Shape clip, float ex, float ey, float rx, float ry, int side, float w, Rgba dark, Rgba light)
        {
            var half = side > 0 ? Shape.HalfPlane(-1, 0, -ex) : Shape.HalfPlane(1, 0, ex);
            var line = Shape.Intersect(Edge(Shape.Oval(ex, ey, rx, ry), w), half);
            Detail(img, clip, line.Move(-side * w * 2.2f, 0), light);
            Detail(img, clip, line, dark);
        }

        /// <summary>Volume refait sur une pièce à motifs (les aplats de couleur effacent l'ombre de la pièce).</summary>
        static void Relight(Raster img, Shape s, float r, float strength = 1f)
        {
            Detail(img, s, s.Move(-0.1f * r, 0.2f * r).Not(), Rgba.FromHex("#2A1F4A").WithAlpha(0.24f * strength), 0.14f * r);
            Detail(img, s, s.Move(0.07f * r, -0.09f * r).Not(), Rgba.White.WithAlpha(0.28f * strength), 0.06f * r);
        }

        /// <summary>Pompon ou fourrure : une boule cotonneuse avec quelques mèches.</summary>
        static void Fluff(Raster img, float x, float y, float rad, Rgba c, float sz, Toon.Style acc, uint seed)
        {
            var puff = Puff(x, y, rad, 9, rad * 0.3f);
            Toon.Part(img, puff, c, sz, acc);
            var rng = new GameRng(seed);
            for (int i = 0; i < 16; i++)
            {
                double a = rng.NextFloat() * Math.PI * 2;
                float d0 = rng.NextFloat() * rad * 0.6f, len = rad * 0.3f;
                float px = x + (float)Math.Cos(a) * d0, py = y + (float)Math.Sin(a) * d0;
                Detail(img, puff, Shape.Tapered(px, py, rad * 0.045f, px + (float)Math.Cos(a) * len, py + (float)Math.Sin(a) * len, rad * 0.012f), c.Shadow(0.78f).WithAlpha(0.55f));
            }
        }

        /// <summary>
        /// Dessine un chapeau de la garde-robe. Renvoie faux si ce n'en est pas un (l'accessoire est alors dessiné par
        /// l'ancien code de Front).
        /// </summary>
        /// <summary>Icône d'un chapeau seul : pas d'ombre portée (il n'y a pas de front dessous). Propre à chaque fil.</summary>
        [System.ThreadStatic] internal static bool HatShadowOff;

        static bool DrawHat(Raster img, HeadDef h, Accessory which, float cx, float cy, float r, Rgba hair, Rgba? tint, Toon.Style acc)
        {
            if (DrawPassHat(img, h, which, cx, cy, r, tint, acc)) return true;
            if (DrawWardrobeHat(img, h, which, cx, cy, r, tint, acc)) return true;
            float sz = r * 2f;
            float X(float a) => cx + a * r;
            float R(float a) => a * r;
            // Une icône montre le chapeau sur le crâne nu ; portée, la pièce s'élargit pour couvrir les cheveux.
            bool bare = BareSkull(h.Hair);
            bool seated = HatSeat(which, bare, out float k, out float d, out float w);
            bool snug = seated && d < 0f;
            // Les chapeaux à bord sont posés un peu haut, pour laisser voir les sourcils : tout leur dessin monte avec eux.
            float up = seated && !snug ? SeatLift : 0f, k0 = k - up, sw = snug ? w : 1.15f;
            float Y(float b) => cy + (b + up) * r;
            Shape Ab(float kk, float dd) => Above(cx, cy, r, kk + up, dd);
            Shape Seat(float lift) => Above(cx, cy, r, k + lift, d, sw);
            Shape above = seated ? Seat(0f) : null;
            // Calotte d'un chapeau enveloppant : verticale sur les tempes, coins du bas arrondis.
            Shape DomeOf(float top, float half) => Round(Shape.Oval(cx, Y(k0), R(half), R(top - k0)), above, R(0.07f));
            // Bande qui suit le bord du chapeau, haute de hgt, large de 2 half, aux bouts arrondis.
            Shape BandOf(float hgt, float half, float from = 0f, float round = 0.09f) =>
                Round(Shape.Subtract(Seat(from), Seat(from + hgt)), Shape.Box(cx, Y(k0), R(half), R(1.2f)), R(round));
            // Hauteur du bord à la distance x du milieu.
            float RimAt(float x) { float u = Math.Min(1f, Math.Abs(x) / sw); return k0 - d * (1f - u * u); }
            if (seated && !HatShadowOff)
            {
                // Ombre du chapeau sur le front et la frange.
                var face = FaceOutline(cx, cy, r, h.Shape);
                img.FillClipped(face, Seat(-0.14f), Rgba.FromHex("#3A2A50").WithAlpha(0.24f), R(0.1f));
            }
            var white = Rgba.FromHex("#FFFDF7");

            switch (which)
            {
                // ------------------------------------------------------ Casquettes
                case Accessory.Cap:
                case Accessory.BackCap:
                {
                    bool back = which == Accessory.BackCap;
                    var c = tint ?? (back ? Blue : Accent);
                    const float top = 1.38f;
                    var dome = DomeOf(top, w);
                    float bx = back ? 0f : 0.12f;
                    // Trou de réglage de la casquette à l'envers : on y voit les cheveux, ou le crâne dans l'ombre.
                    var hole = Shape.Oval(cx, Y(k0 - d + 0.02f), R(0.3f), R(0.22f));
                    if (back)
                    {
                        // La visière dépasse derrière la tête.
                        var bill = Shape.Oval(X(-w + 0.02f), Y(0.66f), R(0.42f), R(0.12f), 16f);
                        Toon.Part(img, bill, c.Shade(0.8f), sz, acc);
                        Detail(img, bill, bill.Move(R(0.05f), R(0.07f)).Not(), c.Shadow(0.55f), R(0.03f));
                        var under = HatShadowOff ? c.Shadow(0.4f) : bare ? Rgba.FromHex(h.Skin).Shade(0.86f) : hair.Shade(0.9f);
                        var lid = Shape.Intersect(hole.Grow(R(0.05f)), above);
                        img.Fill(lid, Paint.Linear(under.Shadow(0.6f), 0, Y(k0 - d + 0.24f), under, 0, Y(k0 - d + 0.02f)));
                    }
                    else
                    {
                        // Visière tournée de trois quarts, avec son dessous dans l'ombre et sa piqûre.
                        var bill = Shape.Oval(X(0.9f), Y(0.6f), R(0.68f), R(0.165f), -9f);
                        Toon.Part(img, bill, c.Shade(0.9f), sz, acc);
                        Detail(img, bill, bill.Move(R(-0.05f), R(0.08f)).Not(), c.Shadow(0.6f), R(0.03f));
                        Detail(img, bill, Seat(-0.07f), c.Shadow(0.55f).WithAlpha(0.6f), R(0.08f));
                    }
                    var body = back ? Shape.Subtract(dome, hole) : dome;
                    Toon.Part(img, body, c, sz, acc);
                    // Panneaux cousus qui se rejoignent au bouton.
                    foreach (var a in back ? new[] { -0.76f, -0.36f, 0.36f, 0.76f } : new[] { -0.72f, -0.28f, 0.38f, 0.8f })
                        SeamArc(img, body, X(bx), Y(k0), R(Math.Abs(a) * w / 1.07f), R(top - k0), a > 0 ? 1 : -1, R(0.009f), c.Shadow(0.6f).WithAlpha(0.85f), c.Light(1.35f).WithAlpha(0.4f));
                    // Bandeau du bas et sa piqûre.
                    Detail(img, body, Seat(0.085f).Not(), c.Shade(0.82f));
                    Detail(img, body, Edge(Seat(0.085f), R(0.007f)), c.Shadow(0.6f).WithAlpha(0.7f));
                    // Œillets.
                    foreach (var (ox, oy) in new[] { (bx - 0.5f, 1.08f), (bx + 0.58f, 1.05f) })
                    {
                        Detail(img, body, Shape.Circle(X(ox), Y(oy), R(0.034f)), c.Light(1.4f).WithAlpha(0.8f));
                        Detail(img, body, Shape.Circle(X(ox), Y(oy), R(0.02f)), c.Shadow(0.45f));
                    }
                    Toon.Part(img, Shape.Oval(X(bx), Y(top + 0.01f), R(0.1f), R(0.06f)), c.Shade(0.86f), sz * 0.4f, acc);
                    if (back)
                    {
                        // Languette de réglage et ses pressions.
                        var strap = BandOf(0.085f, 0.36f, 0f, 0.05f);
                        Toon.Part(img, strap, c.Shade(0.78f), sz * 0.45f, acc);
                        for (int i = -2; i <= 2; i++) Detail(img, strap, Shape.Circle(X(i * 0.12f), Y(RimAt(i * 0.12f) + 0.042f), R(0.019f)), white);
                    }
                    else
                    {
                        // Écusson brodé.
                        var patch = Shape.Box(X(0.2f), Y(1.0f), R(0.17f), R(0.13f), R(0.05f), -3f);
                        Toon.Part(img, patch, white, sz * 0.35f, acc);
                        Detail(img, patch, StarShape(X(0.2f), Y(0.995f), R(0.095f), R(0.043f), -3f), c.Shade(0.92f));
                    }
                    break;
                }
                case Accessory.Propeller:
                {
                    var red = Rgba.FromHex("#E63946");
                    const float crownTop = 1.34f;
                    var dome = DomeOf(crownTop, w);
                    var bill = Shape.Oval(X(0.88f), Y(0.61f), R(0.56f), R(0.14f), -9f);
                    Toon.Part(img, bill, red.Shade(0.9f), sz, acc);
                    Detail(img, bill, bill.Move(R(-0.05f), R(0.07f)).Not(), red.Shadow(0.6f), R(0.03f));
                    Detail(img, bill, Seat(-0.07f), red.Shadow(0.55f).WithAlpha(0.6f), R(0.08f));
                    Toon.Part(img, dome, red, sz, acc);
                    // Quartiers de couleur.
                    var left = Shape.Intersect(dome, Shape.HalfPlane(1, 0, cx));
                    var right = Shape.Intersect(dome, Shape.HalfPlane(-1, 0, -cx));
                    float top = R(crownTop - k0), q = w / 1.07f;
                    img.FillClipped(left, Shape.Oval(cx, Y(k0), R(0.74f * q), top), Rgba.FromHex("#FFD45A"), 1f);
                    img.FillClipped(left, Shape.Oval(cx, Y(k0), R(0.38f * q), top), Rgba.FromHex("#3A86FF"), 1f);
                    img.FillClipped(right, Shape.Oval(cx, Y(k0), R(1.2f), top * 1.1f), Rgba.FromHex("#FFD45A"), 1f);
                    img.FillClipped(right, Shape.Oval(cx, Y(k0), R(0.74f * q), top), Rgba.FromHex("#06D6A0"), 1f);
                    img.FillClipped(right, Shape.Oval(cx, Y(k0), R(0.38f * q), top), red, 1f);
                    Relight(img, dome, r);
                    foreach (var a in new[] { -0.74f, -0.38f, 0.38f, 0.74f })
                        SeamArc(img, dome, cx, Y(k0), R(Math.Abs(a) * q), top, a > 0 ? 1 : -1, R(0.01f), Ink.WithAlpha(0.55f), Rgba.White.WithAlpha(0.3f));
                    Detail(img, dome, Shape.Box(cx, Y(1.0f), R(0.01f), R(0.5f)), Ink.WithAlpha(0.55f));
                    Detail(img, dome, Seat(0.08f).Not(), Ink.WithAlpha(0.18f));
                    // Tige et hélice.
                    Toon.Part(img, Shape.Capsule(cx, Y(1.36f), cx, Y(1.56f), R(0.04f)), Rgba.FromHex("#AAB4C3"), sz * 0.35f, acc);
                    Toon.Part(img, Shape.Oval(X(-0.31f), Y(1.6f), R(0.31f), R(0.095f), -9f), Gold, sz * 0.45f, acc);
                    Toon.Part(img, Shape.Oval(X(0.31f), Y(1.6f), R(0.31f), R(0.095f), 9f), Blue, sz * 0.45f, acc);
                    Toon.Part(img, Shape.Circle(cx, Y(1.59f), R(0.085f)), red, sz * 0.35f, acc);
                    break;
                }

                // ------------------------------------------------------ Bonnets et foulards
                case Accessory.Beanie:
                {
                    var c = tint ?? Teal;
                    const float crownTop = 1.46f;
                    var dome = DomeOf(crownTop, w);
                    Toon.Part(img, dome, c, sz, acc);
                    // Mailles : des côtes qui suivent la forme du bonnet.
                    float top = R(crownTop - k0);
                    Detail(img, dome, Shape.Box(cx, Y(1.1f), R(0.009f), R(0.6f)), c.Shadow(0.7f).WithAlpha(0.5f));
                    for (int i = 1; i <= 4; i++)
                        for (int sd = -1; sd <= 1; sd += 2)
                            SeamArc(img, dome, cx, Y(k0), R(w * (float)Math.Sin(i * 0.33f)), top, sd, R(0.009f), c.Shadow(0.7f).WithAlpha(0.5f), c.Light(1.3f).WithAlpha(0.22f));
                    // Ombre du revers sur les mailles.
                    Detail(img, dome, Seat(0.32f).Not(), c.Shadow(0.6f).WithAlpha(0.4f), R(0.08f));
                    // Revers côtelé, roulé sur le front et les tempes : ses bouts arrondis rejoignent la tête.
                    var cuff = BandOf(0.26f, w + 0.04f, -0.02f, 0.13f);
                    Toon.Part(img, cuff, c.Shade(0.92f), sz, acc);
                    for (int i = -7; i <= 7; i++)
                    {
                        float a = i * 0.205f, fx = (w + 0.04f) * (float)Math.Sin(a), y0 = RimAt(fx);
                        Detail(img, cuff, Shape.Capsule(X(fx), Y(y0 + 0.02f), X(fx * 0.985f), Y(y0 + 0.2f), R(0.011f)), c.Shadow(0.62f).WithAlpha(0.65f));
                    }
                    Detail(img, cuff, Shape.Subtract(Seat(0.16f), Seat(0.21f)), c.Light(1.35f).WithAlpha(0.35f), R(0.03f));
                    Fluff(img, cx, Y(1.56f), R(0.23f), white, sz * 0.55f, acc, 3);
                    break;
                }
                case Accessory.Bandana:
                case Accessory.Pirate:
                {
                    // Foulard noué : il enveloppe tout le dessus de la tête (les cheveux sont dessous, il garde leur
                    // volume) et se noue sur le côté. Jamais un couvercle plat posé sur le crâne.
                    var c = tint ?? Rgba.FromHex("#D7263D");
                    float domeW = w, domeH = 0.82f;
                    var dome = DomeOf(k0 + domeH, w);
                    // Nœud et pans du foulard, derrière l'oreille.
                    float kx = w - 0.03f, ky = k0 + 0.09f;
                    Toon.Part(img, Shape.Smooth(Shape.Tapered(X(kx), Y(ky), R(0.07f), X(kx + 0.36f), Y(ky - 0.36f), R(0.13f)),
                        Shape.Circle(X(kx + 0.4f), Y(ky - 0.44f), R(0.07f)), R(0.05f)), c.Shade(0.82f), sz * 0.4f, acc);
                    Toon.Part(img, Shape.Tapered(X(kx), Y(ky + 0.02f), R(0.07f), X(kx + 0.4f), Y(ky + 0.1f), R(0.12f)), c.Shade(0.92f), sz * 0.4f, acc);
                    Toon.Part(img, dome, c, sz, acc);
                    // Pois : resserrés et aplatis vers les bords, comme sur une boule (c'est ce qui donne le volume).
                    float Seam(float x) => RimAt(x);
                    float Crown(float x) { float u = x / domeW; // haut du foulard à la distance x
                        return k0 + domeH * (float)Math.Sqrt(Math.Max(0f, 1f - u * u)); }
                    for (int row = 0; row < 4; row++)
                    {
                        float t = 0.2f + row * 0.215f;
                        for (int i = -4; i <= 4; i++)
                        {
                            double ang = (i + (row % 2) * 0.5) * 21.0 * Math.PI / 180.0;
                            float px = (float)Math.Sin(ang) * domeW * (1f - 0.3f * t), flat = (float)Math.Cos(ang);
                            float py = Seam(px) + t * (Crown(px) - Seam(px));
                            Detail(img, dome, Shape.Oval(X(px), Y(py), R(0.012f + 0.03f * flat), R(0.042f - 0.016f * t)), white.WithAlpha(0.92f));
                        }
                    }
                    Relight(img, dome, r, 0.75f);
                    // Plis du tissu, tirés vers le nœud.
                    for (int i = 0; i < 3; i++)
                        Detail(img, dome, Shape.Tapered(X(kx - 0.08f), Y(ky + 0.08f), R(0.014f), X(0.3f - i * 0.28f), Y(k0 + 0.42f + i * 0.13f), R(0.003f)),
                            c.Shadow(0.62f).WithAlpha(0.5f), R(0.012f));
                    // Bord roulé sur le front.
                    var roll = Shape.Subtract(Seat(-0.05f), Seat(0.12f));
                    Detail(img, dome, roll, c.Shade(0.86f));
                    Detail(img, dome, Edge(Seat(0.12f), R(0.008f)), c.Shadow(0.6f).WithAlpha(0.8f));
                    Detail(img, dome, Seat(0.03f).Not(), c.Light(1.3f).WithAlpha(0.35f), R(0.02f));
                    Toon.Part(img, Shape.Oval(X(kx), Y(ky + 0.01f), R(0.1f), R(0.125f), 10f), c.Shade(0.8f), sz * 0.25f, acc);
                    // Cache-œil : seulement si l'œil est libre (jamais par-dessus une paire de lunettes).
                    if (which == Accessory.Pirate && h.Eyewear == Accessory.None)
                    {
                        // Le cordon sort de sous le foulard, suit la rondeur du front et disparaît derrière l'oreille.
                        float px = cx + 0.37f * r, py = cy + 0.12f * r;
                        var skin = HatShadowOff ? above.Not() : Shape.Intersect(FaceOutline(cx, cy, r, h.Shape).Grow(0.03f * r), above.Not());
                        var cord = Shape.Union(Curve(X(-0.98f), Y(0.6f), X(-0.3f), Y(0.62f), px, py + 0.12f * r, R(0.034f), R(0.034f)),
                            Curve(px, py + 0.12f * r, X(0.72f), Y(0.12f), X(1.02f), Y(-0.08f), R(0.034f), R(0.034f)));
                        img.FillClipped(skin, cord.Move(0, -0.03f * r), Rgba.FromHex("#2A1836").WithAlpha(0.25f), 0.03f * r);
                        img.FillClipped(skin, cord, Ink, 1f);
                        var patch = Shape.Smooth(Shape.Oval(px, py, R(0.29f), R(0.26f)), Shape.Box(px, py + 0.1f * r, R(0.23f), R(0.1f), R(0.08f), -8f), R(0.1f));
                        var dark = Rgba.FromHex("#3A3D57");
                        Toon.Part(img, patch, dark, sz * 0.6f, acc);
                        Detail(img, patch, Edge(patch.Grow(R(-0.055f)), R(0.009f)), dark.Light(1.7f).WithAlpha(0.7f));
                    }
                    break;
                }
                case Accessory.Headband:
                {
                    // Bandeau de sport : il fait le tour de la tête en suivant son arrondi (plus bas au milieu du front,
                    // comme le bord des chapeaux) et s'arrête au bord de la tête ou des cheveux. Jamais une barre droite.
                    var c = tint ?? Accent;
                    const float kb = 0.84f, db = 0.22f, hb = 0.2f;
                    var skull = FaceOutline(cx, cy, r, h.Shape);
                    var head = bare ? skull.Grow(R(0.03f)) : Shape.Union(skull, Shape.Ellipse(cx, cy + 0.86f * r, 1.06f * r, 0.52f * r));
                    var band = Shape.Intersect(Shape.Subtract(Above(cx, cy, r, kb, db), Above(cx, cy, r, kb + hb, db)), head);
                    // Nœud sur le côté, avec ses deux pans qui retombent derrière l'oreille.
                    float kx = bare ? 0.63f : 1.0f, u = kx / 1.15f, ky = kb - db * (1f - u * u) + hb * 0.5f;
                    Toon.Part(img, Shape.Tapered(X(kx), Y(ky), R(0.06f), X(kx + 0.3f), Y(ky - 0.34f), R(0.1f)), c.Shade(0.82f), sz * 0.35f, acc);
                    Toon.Part(img, Shape.Tapered(X(kx), Y(ky), R(0.06f), X(kx + 0.36f), Y(ky - 0.06f), R(0.095f)), c.Shade(0.92f), sz * 0.35f, acc);
                    Toon.Part(img, band, c, sz, acc);
                    // Liseré blanc au milieu du bandeau, puis le volume : plus sombre vers les bords de la tête.
                    Detail(img, band, Edge(Above(cx, cy, r, kb + hb * 0.5f, db), R(0.028f)), white.WithAlpha(0.95f));
                    Detail(img, band, Shape.Ellipse(cx - 0.12f * r, cy + 0.6f * r, (bare ? 0.5f : 0.78f) * r, 0.7f * r).Not(), c.Shadow(0.55f).WithAlpha(0.45f), R(0.16f));
                    Detail(img, band, Above(cx, cy, r, kb + hb * 0.78f, db), Rgba.White.WithAlpha(0.22f), R(0.02f));
                    Toon.Part(img, Shape.Oval(X(kx), Y(ky), R(0.085f), R(0.11f), 12f), c.Shade(0.8f), sz * 0.22f, acc);
                    break;
                }
                case Accessory.SantaHat:
                {
                    var red = Rgba.FromHex("#D7263D");
                    // Le bonnet part de la fourrure, monte en cône mou et retombe sur le côté.
                    var cone = Shape.Smooth(DomeOf(1.3f, w - 0.02f), Shape.Tapered(X(0.18f), Y(1.2f), R(0.42f), X(0.42f), Y(1.5f), R(0.17f)), R(0.3f));
                    cone = Shape.Smooth(cone, Shape.Tapered(X(0.42f), Y(1.49f), R(0.18f), X(1.16f), Y(1.1f), R(0.09f)), R(0.12f));
                    Toon.Part(img, cone, red, sz, acc);
                    // Plis du bonnet qui retombe.
                    Detail(img, cone, Curve(X(0.0f), Y(1.05f), X(0.45f), Y(1.3f), X(1.0f), Y(1.03f), R(0.05f), R(0.02f)), red.Shadow(0.6f).WithAlpha(0.55f), R(0.06f));
                    Detail(img, cone, Curve(X(0.1f), Y(1.5f), X(0.3f), Y(1.36f), X(0.62f), Y(1.32f), R(0.016f), R(0.006f)), red.Shadow(0.55f).WithAlpha(0.6f), R(0.02f));
                    Fluff(img, X(1.24f), Y(1.0f), R(0.21f), white, sz * 0.55f, acc, 5);
                    // Bord de fourrure : des boules qui suivent le bord jusque sur les tempes.
                    Shape fur = BandOf(0.2f, w + 0.02f, 0f, 0.1f);
                    for (int i = -5; i <= 5; i++)
                    {
                        float a = i * 0.29f, fx = (w - 0.01f) * (float)Math.Sin(a);
                        fur = Shape.Smooth(fur, Shape.Circle(X(fx), Y(RimAt(fx) + 0.17f), R(0.125f)), R(0.03f));
                        if (i < 5)
                        {
                            fx = (w - 0.01f) * (float)Math.Sin(a + 0.145f);
                            fur = Shape.Smooth(fur, Shape.Circle(X(fx), Y(RimAt(fx) + 0.04f), R(0.11f)), R(0.03f));
                        }
                    }
                    Toon.Part(img, fur, white, sz, new Toon.Style { Outline = acc.Outline, Shade = 0.05f, Soft = 0.05f, ShadeStrength = 0.92f, Rim = 0f, Specular = false });
                    var rng = new GameRng(9);
                    for (int i = 0; i < 26; i++)
                    {
                        float fx = (rng.NextFloat() * 2f - 1f) * w, px = X(fx), py = Y(RimAt(fx) + 0.02f + rng.NextFloat() * 0.2f);
                        Detail(img, fur, Curve(px - R(0.035f), py, px, py - R(0.035f), px + R(0.035f), py, R(0.009f), R(0.009f)), Rgba.FromHex("#AEB9D6").WithAlpha(0.8f));
                    }
                    break;
                }
                case Accessory.Beret:
                {
                    var c = tint ?? Rgba.FromHex("#D7263D");
                    // Bandeau serré sur la tête, puis la galette de feutre, bombée, qui déborde et retombe d'un côté.
                    Toon.Part(img, Curve(X(0.0f), Y(1.34f), X(0.02f), Y(1.46f), X(0.1f), Y(1.52f), R(0.045f), R(0.035f)), c.Shade(0.75f), sz * 0.45f, acc);
                    var band = DomeOf(1.1f, w - 0.02f);
                    Toon.Part(img, band, c.Shade(0.62f), sz, acc);
                    var body = Shape.Smooth(Shape.Oval(X(-0.08f), Y(1.03f), R(w + 0.13f), R(0.36f), 9f), Shape.Oval(X(-w + 0.12f), Y(0.86f), R(0.42f), R(0.25f), 28f), R(0.16f));
                    Toon.Part(img, body, c, sz, new Toon.Style { Outline = acc.Outline, Shade = 0.17f, Soft = 0.16f, Rim = 0.05f, RimOpacity = 0.45f, Specular = false });
                    // Plis du feutre, tirés vers la queue du béret, et reflet doux.
                    Detail(img, body, Curve(X(-0.95f), Y(0.86f), X(-0.62f), Y(1.12f), X(-0.12f), Y(1.24f), R(0.022f), R(0.006f)), c.Shadow(0.62f).WithAlpha(0.6f), R(0.025f));
                    Detail(img, body, Curve(X(0.9f), Y(1.02f), X(0.6f), Y(1.16f), X(0.24f), Y(1.27f), R(0.02f), R(0.006f)), c.Shadow(0.62f).WithAlpha(0.5f), R(0.025f));
                    Detail(img, body, Shape.Oval(X(-0.42f), Y(1.2f), R(0.3f), R(0.075f), 14f), Rgba.White.WithAlpha(0.26f), R(0.06f));
                    break;
                }

                // ------------------------------------------------------ Chapeaux à bord
                case Accessory.BucketHat:
                {
                    var c = tint ?? Blue;
                    var brim = Shape.Intersect(Shape.Oval(cx, Y(0.9f), R(1.38f), R(0.27f)), Shape.HalfPlane(0, 1, Y(0.95f)));
                    var crown = Shape.Intersect(Shape.Intersect(Shape.Oval(cx, Y(0.84f), R(0.94f), R(0.72f)), Shape.Box(cx, Y(1.14f), R(1.2f), R(0.3f), R(0.24f))), Shape.HalfPlane(0, -1, -Y(0.9f)));
                    Toon.Part(img, brim, c.Shade(0.9f), sz, acc);
                    // Rangs de piqûres du bord.
                    foreach (var f in new[] { 0.93f, 0.81f, 0.69f })
                        StitchArc(img, brim, cx, Y(0.9f), R(1.38f * f), R(0.27f * f), 186f, 354f, (int)(34 * f), R(0.008f), c.Light(1.5f).WithAlpha(0.6f));
                    Detail(img, brim, Shape.Oval(cx, Y(0.92f), R(0.95f), R(0.1f)), c.Shadow(0.6f).WithAlpha(0.6f), R(0.07f));
                    Toon.Part(img, crown, c, sz, acc);
                    Detail(img, crown, Shape.Box(cx, Y(0.935f), R(1f), R(0.035f)), c.Shade(0.8f));
                    StitchArc(img, crown, cx, Y(1.0f), R(4f), R(0.001f), 167f, 193f, 18, R(0.008f), c.Light(1.5f).WithAlpha(0.6f));
                    // Œillets et étiquette.
                    foreach (var ox in new[] { -0.5f, -0.36f })
                    {
                        Detail(img, crown, Shape.Circle(X(ox), Y(1.2f), R(0.028f)), c.Light(1.45f).WithAlpha(0.8f));
                        Detail(img, crown, Shape.Circle(X(ox), Y(1.2f), R(0.016f)), c.Shadow(0.45f));
                    }
                    var tag = Shape.Box(X(0.5f), Y(1.1f), R(0.11f), R(0.075f), R(0.02f));
                    Toon.Part(img, tag, white, sz * 0.15f, acc);
                    Detail(img, tag, Shape.Box(X(0.5f), Y(1.1f), R(0.07f), R(0.012f)), c.Shade(0.9f));
                    break;
                }
                case Accessory.Cowboy:
                {
                    var leather = Rgba.FromHex("#A46B3C");
                    var brim = Shape.Smooth(Shape.Oval(cx, Y(0.84f), R(1.4f), R(0.2f)),
                        Shape.Union(Shape.Oval(X(-1.3f), Y(0.99f), R(0.19f), R(0.15f), -32f), Shape.Oval(X(1.3f), Y(0.99f), R(0.19f), R(0.15f), 32f)), R(0.16f));
                    var crown = Shape.Smooth(Shape.Box(cx, Y(1.14f), R(0.6f), R(0.3f), R(0.2f)), Shape.Oval(cx, Y(1.38f), R(0.67f), R(0.2f)), R(0.1f));
                    crown = Shape.Intersect(Shape.Subtract(crown, Shape.Circle(cx, Y(1.78f), R(0.25f))), Ab(0.9f, 0.1f));
                    Toon.Part(img, brim, leather.Shade(0.9f), sz, acc);
                    // Dessus du bord relevé, ombre de la calotte, piqûre du bord.
                    Detail(img, brim, Shape.Oval(cx, Y(0.92f), R(0.95f), R(0.1f)), leather.Shadow(0.55f).WithAlpha(0.7f), R(0.08f));
                    StitchArc(img, brim, cx, Y(0.84f), R(1.32f), R(0.155f), 192f, 348f, 26, R(0.008f), leather.Light(1.6f).WithAlpha(0.65f));
                    Toon.Part(img, crown, leather, sz, acc);
                    // Pincements du haut.
                    for (int sd = -1; sd <= 1; sd += 2)
                        Detail(img, crown, Shape.Tapered(X(sd * 0.2f), Y(1.5f), R(0.03f), X(sd * 0.3f), Y(1.08f), R(0.008f)), leather.Shadow(0.6f).WithAlpha(0.55f), R(0.02f));
                    Detail(img, crown, Shape.Oval(X(-0.3f), Y(1.3f), R(0.1f), R(0.2f), 8f), Rgba.White.WithAlpha(0.16f), R(0.06f));
                    // Ruban et étoile de shérif.
                    var band = Shape.Intersect(crown, Shape.Subtract(Ab(0.9f, 0.1f), Ab(1.05f, 0.1f)));
                    var bandColor = tint ?? Rgba.FromHex("#4A2C1A");
                    img.Fill(band, Paint.Linear(bandColor.Light(1.15f), 0, Y(1.05f), bandColor.Shade(0.85f), 0, Y(0.8f)));
                    Detail(img, crown, Edge(Ab(1.05f, 0.1f), R(0.007f)), bandColor.Shadow(0.6f));
                    Toon.Part(img, StarShape(cx, Y(0.875f), R(0.105f), R(0.046f), 0f), Gold, sz * 0.14f, acc);
                    break;
                }
                case Accessory.StrawHat:
                {
                    var straw = Rgba.FromHex("#F2D27E");
                    var line = straw.Shadow(0.72f).WithAlpha(0.55f);
                    var brim = Shape.Oval(cx, Y(0.84f), R(1.46f), R(0.22f));
                    var crown = Shape.Intersect(Shape.Oval(cx, Y(0.9f), R(0.74f), R(0.6f)), Ab(0.9f, 0.1f));
                    Toon.Part(img, brim, straw.Shade(0.93f), sz, acc);
                    // Paille tressée : des rangs et des brins.
                    foreach (var f in new[] { 0.9f, 0.78f, 0.66f, 0.54f })
                        Detail(img, brim, Edge(Shape.Oval(cx, Y(0.84f), R(1.46f * f), R(0.22f * f)), R(0.006f)), line);
                    for (int i = 0; i < 40; i++)
                    {
                        double a = (184 + i * 4.4) * Math.PI / 180;
                        float c0 = (float)Math.Cos(a), s0 = (float)Math.Sin(a);
                        Detail(img, brim, Shape.Capsule(X(c0 * 1.46f * 0.56f), Y(0.84f + s0 * 0.22f * 0.56f), X(c0 * 1.46f * 0.97f), Y(0.84f + s0 * 0.22f * 0.97f), R(0.005f)), line);
                    }
                    Detail(img, brim, Shape.Oval(cx, Y(0.92f), R(0.98f), R(0.1f)), straw.Shadow(0.55f).WithAlpha(0.6f), R(0.08f));
                    Toon.Part(img, crown, straw, sz, acc);
                    for (int i = 1; i <= 4; i++)
                        Detail(img, crown, Edge(Ab(1.0f + i * 0.1f, 0.1f), R(0.006f)), line);
                    // Ruban et son nœud.
                    var ribbon = tint ?? Rgba.FromHex("#D7263D");
                    var band = Shape.Intersect(crown, Shape.Subtract(Ab(0.9f, 0.1f), Ab(1.07f, 0.1f)));
                    img.Fill(band, Paint.Linear(ribbon.Light(1.15f), 0, Y(1.07f), ribbon.Shade(0.82f), 0, Y(0.8f)));
                    Detail(img, crown, Edge(Ab(1.07f, 0.1f), R(0.007f)), ribbon.Shadow(0.6f));
                    float kx = X(0.56f), ky = Y(0.95f);
                    Toon.Part(img, Shape.Poly(kx, ky, kx - R(0.2f), ky + R(0.14f), kx - R(0.22f), ky - R(0.1f)).Grow(R(0.02f)), ribbon, sz * 0.2f, acc);
                    Toon.Part(img, Shape.Poly(kx, ky, kx + R(0.2f), ky + R(0.16f), kx + R(0.22f), ky - R(0.08f)).Grow(R(0.02f)), ribbon, sz * 0.2f, acc);
                    Toon.Part(img, Shape.Circle(kx, ky, R(0.055f)), ribbon.Shade(0.8f), sz * 0.12f, acc);
                    break;
                }
                case Accessory.TopHat:
                {
                    var felt = Rgba.FromHex("#34364F");
                    // Bord roulé, plus large que les cheveux quand il y en a.
                    float bw = bare ? 1.04f : 1.17f;
                    var brim = Shape.Smooth(Shape.Oval(cx, Y(0.86f), R(bw), R(0.17f)),
                        Shape.Union(Shape.Circle(X(-bw + 0.08f), Y(0.93f), R(0.1f)), Shape.Circle(X(bw - 0.08f), Y(0.93f), R(0.1f))), R(0.1f));
                    // Tube évasé : ses bords rejoignent exactement les deux bouts de l'ovale du dessus (pas de cran aux coins).
                    var tube = Shape.Union(RingBand(cx, Y(0.92f), R(0.57f), R(0.08f), cx, Y(1.62f), R(0.67f), R(0.1f)), Shape.Oval(cx, Y(1.62f), R(0.67f), R(0.1f)));
                    tube = Shape.Intersect(tube, Ab(0.92f, 0.08f));
                    Toon.Part(img, brim, felt.Shade(0.9f), sz, acc);
                    Detail(img, brim, Shape.Oval(cx, Y(0.92f), R(0.7f), R(0.07f)), Ink.WithAlpha(0.5f), R(0.05f));
                    Toon.Part(img, tube, felt, sz, acc);
                    // Dessus du chapeau, reflet du satin, ruban et boucle.
                    Detail(img, tube, Shape.Oval(cx, Y(1.62f), R(0.61f), R(0.07f)), felt.Light(1.45f));
                    Detail(img, tube, Shape.Box(X(-0.36f), Y(1.3f), R(0.06f), R(0.3f), R(0.06f), -3f), Rgba.White.WithAlpha(0.2f), R(0.05f));
                    Detail(img, tube, Shape.Box(X(-0.22f), Y(1.3f), R(0.02f), R(0.26f), R(0.02f), -3f), Rgba.White.WithAlpha(0.14f), R(0.03f));
                    var ribbon = tint ?? Accent;
                    var band = Shape.Intersect(tube, Shape.Subtract(Ab(0.92f, 0.08f), Ab(1.12f, 0.08f)));
                    img.Fill(band, Paint.Linear(ribbon.Light(1.12f), 0, Y(1.12f), ribbon.Shade(0.8f), 0, Y(0.84f)));
                    Detail(img, tube, Edge(Ab(1.12f, 0.08f), R(0.007f)), ribbon.Shadow(0.55f));
                    var buckle = Shape.Box(cx, Y(0.94f), R(0.1f), R(0.085f), R(0.02f));
                    Toon.Part(img, Shape.Subtract(buckle, Shape.Box(cx, Y(0.94f), R(0.055f), R(0.042f), R(0.01f))), Gold, sz * 0.12f, acc);
                    break;
                }
                case Accessory.Wizard:
                {
                    var robe = tint ?? Rgba.FromHex("#5B3FD9");
                    var brim = Shape.Smooth(Shape.Oval(cx, Y(0.84f), R(1.22f), R(0.19f)),
                        Shape.Union(Shape.Circle(X(-1.14f), Y(0.9f), R(0.1f)), Shape.Circle(X(1.14f), Y(0.92f), R(0.1f))), R(0.1f));
                    var cone = Shape.Smooth(Shape.Poly(X(-0.68f), Y(0.84f), X(0.68f), Y(0.84f), X(0.1f), Y(1.62f)),
                        Shape.Tapered(X(0.1f), Y(1.56f), R(0.1f), X(0.6f), Y(1.74f), R(0.03f)), R(0.08f));
                    cone = Shape.Intersect(cone, Ab(0.9f, 0.1f));
                    Toon.Part(img, brim, robe.Shade(0.86f), sz, acc);
                    Detail(img, brim, Shape.Oval(cx, Y(0.92f), R(0.75f), R(0.08f)), robe.Shadow(0.5f).WithAlpha(0.7f), R(0.06f));
                    Toon.Part(img, cone, robe, sz, acc);
                    // Plis du cône, ruban et boucle.
                    Detail(img, cone, Shape.Arc(X(-0.5f), Y(1.62f), R(0.6f), 290f, 335f, R(0.016f)), robe.Shadow(0.6f).WithAlpha(0.55f), R(0.02f));
                    Detail(img, cone, Shape.Arc(X(0.75f), Y(1.3f), R(0.5f), 140f, 185f, R(0.016f)), robe.Shadow(0.6f).WithAlpha(0.45f), R(0.02f));
                    var band = Shape.Intersect(cone, Shape.Subtract(Ab(0.9f, 0.1f), Ab(1.04f, 0.1f)));
                    img.Fill(band, Paint.Linear(Gold.Light(1.1f), 0, Y(1.04f), Gold.Shade(0.78f), 0, Y(0.8f)));
                    var buckle = Shape.Box(cx, Y(0.875f), R(0.095f), R(0.08f), R(0.02f));
                    Toon.Part(img, Shape.Subtract(buckle, Shape.Box(cx, Y(0.875f), R(0.05f), R(0.038f), R(0.01f))), white, sz * 0.12f, acc);
                    // Étoiles et croissant de lune.
                    foreach (var (sx, sy, sr, rot) in new[] { (-0.22f, 1.13f, 0.085f, 10f), (0.26f, 1.2f, 0.06f, -15f), (0.04f, 1.42f, 0.05f, 5f) })
                        Detail(img, cone, StarShape(X(sx), Y(sy), R(sr), R(sr * 0.44f), rot), Gold);
                    Detail(img, cone, Shape.Subtract(Shape.Circle(X(0.02f), Y(1.2f), R(0.07f)), Shape.Circle(X(0.05f), Y(1.22f), R(0.058f))), Gold.Light(1.2f));
                    break;
                }

                // ------------------------------------------------------ Casque, toque, mortier
                case Accessory.Viking:
                {
                    var steel = Rgba.FromHex("#AAB4C3");
                    var horn = Rgba.FromHex("#FFF1D6");
                    var brass = Gold.Shade(0.92f);
                    for (int sd = -1; sd <= 1; sd += 2)
                    {
                        // Cornes recourbées, striées, dans leur bague.
                        var hs = Shape.Smooth(Shape.Tapered(X(sd * 0.84f), Y(1.02f), R(0.24f), X(sd * 1.3f), Y(1.16f), R(0.18f)),
                            Shape.Tapered(X(sd * 1.3f), Y(1.16f), R(0.18f), X(sd * 1.38f), Y(1.66f), R(0.025f)), R(0.1f));
                        Toon.Part(img, hs, horn, sz * 0.5f, acc);
                        for (int i = 0; i < 4; i++)
                            Detail(img, hs, Shape.Capsule(X(sd * 1.12f), Y(1.28f + i * 0.1f), X(sd * 1.5f), Y(1.22f + i * 0.1f), R(0.011f)), horn.Shadow(0.72f).WithAlpha(0.7f));
                        Toon.Part(img, Shape.Oval(X(sd * 0.93f), Y(1.04f), R(0.1f), R(0.26f), sd * -22f), brass, sz * 0.3f, acc);
                    }
                    var dome = DomeOf(1.42f, 1.06f);
                    Toon.Part(img, dome, steel, sz, new Toon.Style { Outline = acc.Outline, Shade = 0.17f, Soft = 0.1f, Rim = 0.05f, RimOpacity = 0.7f, Specular = true, SpecSize = 0.13f });
                    Detail(img, dome, Shape.Oval(X(-0.45f), Y(1.12f), R(0.1f), R(0.24f), 22f), Rgba.White.WithAlpha(0.4f), R(0.05f));
                    // Renforts : bande du milieu, bord riveté, nasal.
                    Toon.Part(img, Shape.Intersect(dome, Shape.Box(cx, Y(1.1f), R(0.085f), R(0.7f))), brass, sz * 0.4f, acc);
                    var rim = BandOf(0.15f, 1.09f, -0.01f).Grow(R(0.012f));
                    Toon.Part(img, Shape.Box(cx, Y(k0 - d - 0.1f), R(0.075f), R(0.17f), R(0.06f)), brass, sz * 0.4f, acc);
                    Toon.Part(img, rim, brass, sz, acc);
                    for (int i = -4; i <= 4; i++)
                    {
                        float fx = i * 0.24f, dip = d * (float)Math.Sqrt(Math.Max(0f, 1f - fx * fx / 1.21f));
                        Detail(img, rim, Shape.Circle(X(fx), Y(k0 - dip + 0.065f), R(0.036f)), Gold.Light(1.35f));
                    }
                    break;
                }
                case Accessory.Chef:
                {
                    // Toque : un haut ballon plissé qui s'évase et déborde, au-dessus d'une bande qui entoure le front.
                    var fold = Rgba.FromHex("#AEB9D6");
                    float q = w / 0.97f;
                    Shape puff = Shape.Smooth(Shape.Box(cx, Y(1.0f), R(0.8f * q), R(0.2f), R(0.1f)), Shape.Box(cx, Y(1.32f), R(0.9f * q), R(0.2f), R(0.18f)), R(0.2f));
                    for (int i = -2; i <= 2; i++)
                        puff = Shape.Smooth(puff, Shape.Circle(X(i * 0.39f * q), Y(1.52f - 0.05f * i * i), R(0.32f)), R(0.05f));
                    Toon.Part(img, puff, white, sz, new Toon.Style { Outline = acc.Outline, Shade = 0.1f, Soft = 0.1f, ShadeStrength = 0.9f, Rim = 0f, Specular = false });
                    // Gros plis : ils partent de la bande et s'ouvrent vers les bosses du haut.
                    foreach (var f in new[] { -1.5f, -0.5f, 0.5f, 1.5f })
                    {
                        Detail(img, puff, Shape.Tapered(X(f * 0.3f * q), Y(1.0f), R(0.05f), X(f * 0.39f * q), Y(1.62f - 0.07f * f * f), R(0.012f)), fold.WithAlpha(0.8f), R(0.04f));
                        Detail(img, puff, Shape.Tapered(X(f * 0.3f * q), Y(1.0f), R(0.016f), X(f * 0.39f * q), Y(1.66f - 0.07f * f * f), R(0.008f)), fold.Shadow(0.8f).WithAlpha(0.9f));
                    }
                    // Ombre du ballon qui déborde sur lui-même, côté droit.
                    Detail(img, puff, puff.Move(-R(0.12f), R(0.1f)).Not(), fold.WithAlpha(0.55f), R(0.1f));
                    var band = BandOf(0.27f, w + 0.03f, -0.01f, 0.1f);
                    Toon.Part(img, band, white, sz, new Toon.Style { Outline = acc.Outline, Shade = 0.05f, Soft = 0.05f, ShadeStrength = 0.9f, Rim = 0f, Specular = false });
                    Detail(img, band, Seat(0.2f), fold.WithAlpha(0.5f), R(0.05f));
                    Detail(img, band, Edge(Seat(0.045f), R(0.008f)), fold.Shadow(0.85f).WithAlpha(0.8f));
                    break;
                }
                case Accessory.GradCap:
                {
                    var cloth = Rgba.FromHex("#34364F");
                    var cap = DomeOf(1.08f, 1.0f);
                    Toon.Part(img, cap, cloth, sz, acc);
                    Detail(img, cap, Seat(0.07f).Not(), cloth.Shade(0.75f));
                    // Planche carrée vue d'en haut, bouton et pompon.
                    var board = Shape.Poly(X(-1.12f), Y(1.2f), X(0f), Y(1.46f), X(1.12f), Y(1.2f), X(0f), Y(0.98f)).Grow(R(0.03f));
                    Toon.Part(img, board, cloth.Light(1.18f), sz, acc);
                    Detail(img, board, Shape.Poly(X(-1.12f), Y(1.2f), X(0f), Y(0.98f), X(1.12f), Y(1.2f), X(1.12f), Y(1.14f), X(0f), Y(0.92f), X(-1.12f), Y(1.14f)), cloth.Shade(0.7f));
                    img.Fill(Shape.Capsule(cx, Y(1.22f), X(0.8f), Y(1.13f), R(0.02f)), Gold);
                    img.Fill(Shape.Capsule(X(0.8f), Y(1.13f), X(0.82f), Y(0.74f), R(0.02f)), Gold);
                    var tassel = Shape.Tapered(X(0.82f), Y(0.76f), R(0.04f), X(0.82f), Y(0.5f), R(0.08f));
                    Toon.Part(img, tassel, Gold, sz * 0.15f, acc);
                    for (int i = -1; i <= 1; i++)
                        Detail(img, tassel, Shape.Capsule(X(0.82f + i * 0.03f), Y(0.7f), X(0.82f + i * 0.045f), Y(0.46f), R(0.006f)), Gold.Shade(0.7f));
                    Toon.Part(img, Shape.Oval(cx, Y(1.225f), R(0.07f), R(0.05f)), Gold, sz * 0.1f, acc);
                    break;
                }

                // ------------------------------------------------------ Posés sur les cheveux
                case Accessory.FlowerCrown:
                {
                    string[] petals = { "#FF8FB8", "#FFFFFF", "#FFD45A", "#B79CFF", "#FF8FB8", "#FFFFFF", "#FFD45A" };
                    // La tige tressée, puis feuilles et fleurs.
                    img.Fill(Shape.Arc(cx, Y(0.2f), R(0.86f), 30f, 150f, R(0.05f)), Rgba.FromHex("#2D6A4F"));
                    for (int i = 0; i < 7; i++)
                    {
                        double a = (155 - i * 21.7) * Math.PI / 180;
                        float fx = cx + (float)Math.Cos(a) * R(0.98f), fy = Y(0.5f) + (float)Math.Sin(a) * R(0.52f);
                        Toon.Part(img, Shape.Oval(fx - R(0.1f), fy - R(0.1f), R(0.13f), R(0.06f), i * 40f), Rgba.FromHex("#4CB944"), sz * 0.15f, acc);
                        var petal = Rgba.FromHex(petals[i]);
                        for (int p = 0; p < 5; p++)
                        {
                            double b = p * 2 * Math.PI / 5 + i;
                            Toon.Part(img, Shape.Circle(fx + (float)Math.Cos(b) * R(0.095f), fy + (float)Math.Sin(b) * R(0.095f), R(0.078f)), petal, sz * 0.12f, acc);
                        }
                        Toon.Part(img, Shape.Circle(fx, fy, R(0.058f)), i % 3 == 2 ? Rgba.FromHex("#F77F00") : Gold, sz * 0.08f, acc);
                    }
                    break;
                }
                case Accessory.Tiara:
                {
                    var silver = Rgba.FromHex("#DCE3EE");
                    var band = Shape.Arc(cx, Y(0.18f), R(0.84f), 50f, 130f, R(0.07f));
                    var peaks = Shape.Union(
                        Shape.Poly(X(-0.17f), Y(0.98f), X(0.17f), Y(0.98f), cx, Y(1.38f)),
                        Shape.Poly(X(-0.46f), Y(0.9f), X(-0.17f), Y(0.98f), X(-0.32f), Y(1.22f)),
                        Shape.Poly(X(0.46f), Y(0.9f), X(0.17f), Y(0.98f), X(0.32f), Y(1.22f))).Grow(R(0.025f));
                    Toon.Part(img, Shape.Union(band, peaks), silver, sz * 0.5f, new Toon.Style { Outline = 0.05f, Shade = 0.15f, Soft = 0.1f, Rim = 0.06f, RimOpacity = 0.8f, Specular = true, SpecSize = 0.1f });
                    Toon.Part(img, Shape.Poly(cx, Y(1.2f), X(0.07f), Y(1.1f), cx, Y(1.0f), X(-0.07f), Y(1.1f)), tint ?? Pink, sz * 0.14f, acc);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Toon.Part(img, Shape.Circle(X(s * 0.32f), Y(1.04f), R(0.05f)), Blue, sz * 0.1f, acc);
                        Detail(img, band, Shape.Circle(X(s * 0.6f), Y(0.82f), R(0.025f)), Rgba.White);
                    }
                    img.Fill(Sparkle(X(0.03f), Y(1.42f), R(0.07f)), Rgba.White);
                    break;
                }
                case Accessory.BunnyEars:
                {
                    for (int sd = -1; sd <= 1; sd += 2)
                    {
                        var ear = Shape.Oval(X(sd * 0.42f), Y(1.36f), R(0.18f), R(0.5f), -sd * 10f);
                        Toon.Part(img, ear, white, sz * 0.5f, acc);
                        Detail(img, ear, Shape.Oval(X(sd * 0.42f), Y(1.32f), R(0.085f), R(0.36f), -sd * 10f), Pink.Light(1.25f), R(0.03f));
                    }
                    Hoop(img, h, cx, cy, r, white.Shade(0.9f));
                    break;
                }
                case Accessory.BearEars:
                {
                    var fur = Rgba.FromHex("#8B5E3C");
                    Hoop(img, h, cx, cy, r, fur.Shade(0.8f));
                    for (int sd = -1; sd <= 1; sd += 2)
                    {
                        var ear = Shape.Circle(X(sd * 0.58f), Y(1.1f), R(0.29f));
                        Toon.Part(img, ear, fur, sz * 0.4f, acc);
                        Detail(img, ear, Shape.Circle(X(sd * 0.58f), Y(1.07f), R(0.165f)), Rgba.FromHex("#E9C9A0"), R(0.02f));
                    }
                    break;
                }
                // ------------------------------------------------------ Serre-têtes : oreilles, cornes, antennes
                case Accessory.CatEars:
                {
                    var fur = h.Hair == HairStyle.None ? Rgba.FromHex("#4A4A63") : hair;
                    Hoop(img, h, cx, cy, r, fur.Shade(0.8f));
                    for (int sd = -1; sd <= 1; sd += 2)
                    {
                        float bx = cx + sd * 0.56f * r, by = cy + 0.88f * r;
                        var ear = Shape.Poly(bx - sd * 0.3f * r, by - 0.02f * r, bx + sd * 0.32f * r, by - 0.14f * r, bx + sd * 0.16f * r, by + 0.66f * r).Grow(0.05f * r);
                        Piece(img, ear, fur, r, 0.6f, 0.05f, false);
                        img.FillClipped(ear, Shape.Poly(bx - sd * 0.12f * r, by + 0.03f * r, bx + sd * 0.19f * r, by - 0.03f * r, bx + sd * 0.12f * r, by + 0.46f * r).Grow(0.015f * r), Pink.Light(1.15f), 2f);
                    }
                    // Moustaches de chat, sur les joues (pas dans l'icône : il n'y a pas de joues).
                    if (!HatShadowOff)
                        for (int sd = -1; sd <= 1; sd += 2)
                            for (int i = -1; i <= 1; i++)
                                img.Fill(Shape.Capsule(cx + sd * 0.42f * r, cy - 0.2f * r + i * 0.06f * r, cx + sd * 0.9f * r, cy - 0.16f * r + i * 0.14f * r, 0.014f * r), Ink.WithAlpha(0.8f));
                    break;
                }
                case Accessory.DevilHorns:
                {
                    var red = Rgba.FromHex("#D21F2B");
                    Hoop(img, h, cx, cy, r, Rgba.FromHex("#3A2030"));
                    for (int sd = -1; sd <= 1; sd += 2)
                    {
                        var horn = Shape.Smooth(Shape.Tapered(X(sd * 0.5f), Y(0.96f), R(0.17f), X(sd * 0.78f), Y(1.3f), R(0.085f)),
                            Shape.Tapered(X(sd * 0.78f), Y(1.3f), R(0.085f), X(sd * 0.62f), Y(1.62f), R(0.015f)), R(0.05f));
                        Piece(img, horn, red, r, 0.5f, 0.05f, false);
                        // Anneaux de la corne et reflet.
                        for (int i = 0; i < 2; i++)
                            Detail(img, horn, Curve(X(sd * (0.3f + i * 0.1f)), Y(1.08f + i * 0.13f), X(sd * (0.5f + i * 0.1f)), Y(1.0f + i * 0.13f), X(sd * (0.72f + i * 0.08f)), Y(1.06f + i * 0.13f), R(0.014f), R(0.014f)), red.Shadow(0.6f).WithAlpha(0.7f));
                        Detail(img, horn, Curve(X(sd * 0.5f - 0.07f), Y(1.12f), X(sd * 0.72f - 0.07f), Y(1.3f), X(sd * 0.66f - 0.04f), Y(1.5f), R(0.03f), R(0.008f)), Rgba.White.WithAlpha(0.45f), R(0.02f));
                    }
                    break;
                }
                case Accessory.Antennas:
                {
                    var metal = Rgba.FromHex("#C9D2E0");
                    Hoop(img, h, cx, cy, r, Rgba.FromHex("#5A6080"));
                    for (int sd = -1; sd <= 1; sd += 2)
                    {
                        // Tige souple plantée dans son embase, boule lumineuse au bout.
                        var stem = Curve(X(sd * 0.34f), Y(1.04f), X(sd * 0.3f), Y(1.38f), X(sd * 0.58f), Y(1.5f), R(0.04f), R(0.032f));
                        Piece(img, stem, metal, r, 0.3f, 0.045f, false);
                        Piece(img, Shape.Oval(X(sd * 0.34f), Y(1.05f), R(0.1f), R(0.065f)), Rgba.FromHex("#5A6080"), r, 0.25f, 0.045f, false);
                        var ball = Shape.Circle(X(sd * 0.61f), Y(1.52f), R(0.13f));
                        Piece(img, ball, Gold, r, 0.35f, 0.05f, false);
                        Detail(img, ball, Shape.Oval(X(sd * 0.61f - 0.045f), Y(1.565f), R(0.045f), R(0.03f), 25f), Rgba.White.WithAlpha(0.8f), R(0.015f));
                    }
                    break;
                }
                case Accessory.Unicorn:
                {
                    Hoop(img, h, cx, cy, r, Rgba.FromHex("#EADCF7"));
                    // Corne torsadée et nacrée.
                    var ivory = Rgba.FromHex("#FFE9A8");
                    var horn = Shape.Tapered(cx, Y(1.04f), R(0.165f), X(0.1f), Y(1.8f), R(0.025f));
                    Piece(img, horn, ivory, r, 0.6f, 0.05f, false);
                    for (int i = 0; i < 5; i++)
                    {
                        float t = i / 5f, gy = 1.04f + 0.7f * (1f - (1f - t) * (1f - t) * 0.9f) - 0.07f, gw = 0.24f * (1f - t * 0.75f), gx = 0.1f * t;
                        Detail(img, horn, Curve(X(gx - gw), Y(gy - 0.02f), X(gx), Y(gy - 0.05f), X(gx + gw), Y(gy + 0.1f), R(0.02f), R(0.02f)), Gold.Shadow(0.72f).WithAlpha(0.85f));
                        Detail(img, horn, Curve(X(gx - gw), Y(gy + 0.025f), X(gx), Y(gy - 0.005f), X(gx + gw), Y(gy + 0.145f), R(0.012f), R(0.012f)), Rgba.White.WithAlpha(0.55f));
                    }
                    Detail(img, horn, Shape.Tapered(X(-0.06f), Y(1.08f), R(0.03f), X(0.06f), Y(1.62f), R(0.008f)), Rgba.White.WithAlpha(0.4f), R(0.02f));
                    // Petites fleurs et feuilles au pied de la corne.
                    foreach (var (fx, fy, fr, col, rot) in new[] { (-0.33f, 1.0f, 0.085f, "#FF8FB8", 0.3f), (0.33f, 1.0f, 0.085f, "#B79CFF", 1.1f), (0f, 0.93f, 0.07f, "#7FD6FF", 0.7f) })
                    {
                        if (fx != 0f) Piece(img, Shape.Oval(X(fx * 1.62f), Y(fy - 0.08f), R(0.11f), R(0.055f), fx > 0 ? -32f : 32f), Rgba.FromHex("#4CB944"), r, 0.2f, 0.04f, false);
                        Shape petals = null;
                        for (int p = 0; p < 5; p++)
                        {
                            double b = p * 2 * Math.PI / 5 + rot;
                            var one = Shape.Circle(X(fx) + (float)Math.Cos(b) * R(fr), Y(fy) + (float)Math.Sin(b) * R(fr), R(fr * 0.82f));
                            petals = petals == null ? one : Shape.Union(petals, one);
                        }
                        var petal = Rgba.FromHex(col);
                        Piece(img, petals, petal, r, 0.3f, 0.04f, false);
                        for (int p = 0; p < 5; p++)
                        {
                            double b = (p + 0.5) * 2 * Math.PI / 5 + rot;
                            Detail(img, petals, Shape.Capsule(X(fx), Y(fy), X(fx) + (float)Math.Cos(b) * R(fr * 1.3f), Y(fy) + (float)Math.Sin(b) * R(fr * 1.3f), R(0.009f)), petal.Shadow(0.7f).WithAlpha(0.7f));
                        }
                        Piece(img, Shape.Circle(X(fx), Y(fy), R(fr * 0.55f)), Gold, r, 0.12f, 0.03f, false);
                    }
                    break;
                }

                // ------------------------------------------------------ Posés sur le dessus de la tête
                case Accessory.Crown:
                {
                    // Couronne vue d'un peu au-dessus : bandeau courbe, cinq pointes à boule devant, l'arrière visible entre elles.
                    float yb = bare ? 0.84f : 1.0f, rx = 0.6f, ry = 0.13f, hb = 0.2f, rx2 = 0.66f;
                    float Mid(float x) => yb + hb - ry * (float)Math.Sqrt(Math.Max(0f, 1f - x * x / (rx2 * rx2)));
                    float BackY(float x) => yb + hb + ry * (float)Math.Sqrt(Math.Max(0f, 1f - x * x / (rx2 * rx2)));
                    HeadShadow(img, h, cx, cy, r, Shape.Oval(cx, Y(yb - 0.09f), R(rx + 0.04f), R(ry + 0.03f)), 0.32f);
                    // Arrière : l'intérieur du cercle et ses pointes, dans l'ombre.
                    Shape back = Shape.Oval(cx, Y(yb + hb), R(rx2), R(ry));
                    foreach (var bxp in new[] { -0.52f, -0.19f, 0.19f, 0.52f })
                        back = Shape.Union(back, Shape.Poly(X(bxp - 0.15f), Y(BackY(bxp - 0.15f) - 0.03f), X(bxp + 0.15f), Y(BackY(bxp + 0.15f) - 0.03f), X(bxp * 1.04f), Y(yb + hb + (Math.Abs(bxp) < 0.3f ? 0.44f : 0.36f))));
                    Piece(img, back.Grow(R(0.015f)), Gold.Shadow(0.62f), r, 1.2f, 0.05f, false);
                    // Devant : bandeau et pointes d'un seul tenant.
                    var tips = new[] { (-0.75f, 0.5f), (-0.38f, 0.58f), (0f, 0.74f), (0.38f, 0.58f), (0.75f, 0.5f) };
                    var pts = new System.Collections.Generic.List<float>();
                    for (int i = 0; i <= 12; i++)
                    {
                        double t = (-90 + 180.0 * i / 12) * Math.PI / 180;
                        pts.Add(X(rx * (float)Math.Sin(t))); pts.Add(Y(yb - ry * (float)Math.Cos(t)));
                    }
                    for (int i = tips.Length - 1; i >= 0; i--)
                    {
                        pts.Add(X(tips[i].Item1)); pts.Add(Y(yb + tips[i].Item2));
                        if (i > 0) { float vx = (tips[i].Item1 + tips[i - 1].Item1) * 0.5f; pts.Add(X(vx)); pts.Add(Y(Mid(vx) + 0.03f)); }
                    }
                    var front = Shape.Poly(pts.ToArray()).Grow(R(0.02f));
                    Toon.Part(img, front, Gold, sz * 0.8f, new Toon.Style { Outline = 0.05f / 1.6f, Shade = 0.14f, Soft = 0.1f, Rim = 0.04f, RimOpacity = 0.6f, Specular = false });
                    // Liserés du bandeau, reflet de l'or.
                    var bandTop = RingBand(cx, Y(yb + hb - 0.03f), R(rx2), R(ry), cx, Y(yb + hb + 0.015f), R(rx2), R(ry));
                    var bandLow = RingBand(cx, Y(yb + 0.03f), R(rx), R(ry), cx, Y(yb + 0.075f), R(rx), R(ry));
                    Detail(img, front, bandTop, Gold.Shadow(0.62f).WithAlpha(0.9f));
                    Detail(img, front, bandLow, Gold.Shadow(0.62f).WithAlpha(0.9f));
                    Detail(img, front, bandTop.Move(0, R(0.035f)), Gold.Light(1.5f).WithAlpha(0.7f));
                    Detail(img, front, Shape.Box(X(-0.43f), Y(yb + 0.2f), R(0.045f), R(0.36f), R(0.04f), -6f), Rgba.White.WithAlpha(0.42f), R(0.03f));
                    Detail(img, front, Shape.Box(X(-0.32f), Y(yb + 0.2f), R(0.015f), R(0.3f), R(0.015f), -6f), Rgba.White.WithAlpha(0.3f), R(0.02f));
                    // Gemmes serties.
                    float gy0 = yb + hb * 0.5f;
                    var ruby = Shape.Oval(cx, Y(gy0 - ry + 0.005f), R(0.085f), R(0.095f));
                    Piece(img, ruby, Accent, r, 0.22f, 0.04f, false);
                    Detail(img, ruby, Shape.Oval(X(-0.025f), Y(gy0 - ry + 0.04f), R(0.03f), R(0.022f), 25f), Rgba.White.WithAlpha(0.85f));
                    for (int sd = -1; sd <= 1; sd += 2)
                    {
                        float gx = sd * 0.37f, gyy = gy0 - ry * (float)Math.Sqrt(1f - gx * gx / (rx * rx)) + 0.01f;
                        var gem = Shape.Circle(X(gx), Y(gyy), R(0.06f));
                        Piece(img, gem, Blue, r, 0.16f, 0.035f, false);
                        Detail(img, gem, Shape.Circle(X(gx - 0.02f), Y(gyy + 0.022f), R(0.018f)), Rgba.White.WithAlpha(0.85f));
                    }
                    // Boules d'or au bout des pointes.
                    foreach (var (tx, th) in tips)
                    {
                        var ball = Shape.Circle(X(tx), Y(yb + th + 0.02f), R(0.065f));
                        Piece(img, ball, Gold.Light(1.12f), r, 0.18f, 0.04f, false);
                        Detail(img, ball, Shape.Circle(X(tx - 0.02f), Y(yb + th + 0.045f), R(0.02f)), Rgba.White.WithAlpha(0.8f));
                    }
                    break;
                }
                case Accessory.PartyHat:
                {
                    var c = tint ?? Blue;
                    // Cône de carton vu d'un peu au-dessus : ouverture en ellipse sur la tête, bandes qui tournent autour.
                    float bx0 = 0.02f, yb = bare ? 0.9f : 1.0f, rx = 0.62f, ry = 0.15f, ax = 0.14f, ay = yb + (bare ? 0.8f : 0.68f);
                    Shape Ring(float t0, float t1) => RingBand(X(bx0 + (ax - bx0) * t0), Y(yb + (ay - yb) * t0), R(rx * (1f - t0)), R(ry * (1f - t0)),
                        X(bx0 + (ax - bx0) * t1), Y(yb + (ay - yb) * t1), R(rx * (1f - t1)), R(ry * (1f - t1)));
                    HeadShadow(img, h, cx, cy, r, Shape.Oval(X(bx0), Y(yb - 0.08f), R(rx + 0.05f), R(ry + 0.03f)), 0.32f);
                    var cone = Ring(0f, 0.985f).Grow(R(0.02f));
                    Toon.Part(img, cone, c, sz * 0.8f, new Toon.Style { Outline = 0.06f / 1.6f, Shade = 0.15f, Soft = 0.1f, Rim = 0.04f, RimOpacity = 0.5f, Specular = false });
                    Detail(img, cone, Ring(0.22f, 0.37f), Gold);
                    Detail(img, cone, Ring(0.53f, 0.66f), Gold);
                    foreach (var (px, pt) in new[] { (-0.5f, 0.12f), (0f, 0.08f), (0.5f, 0.12f), (-0.3f, 0.45f), (0.35f, 0.45f), (0f, 0.76f) })
                        Detail(img, cone, Shape.Circle(X(bx0 + (ax - bx0) * pt + px * rx * (1f - pt)), Y(yb + (ay - yb) * pt - ry * (1f - pt) * 0.6f), R(0.035f)), white.WithAlpha(0.95f));
                    Relight(img, cone, r, 0.9f);
                    // Bord roulé et pompon.
                    Piece(img, Ring(-0.035f, 0.065f).Grow(R(0.012f)), Gold.Light(1.1f), r, 0.3f, 0.045f, false);
                    Fluff(img, X(ax), Y(ay + 0.03f), R(0.115f), Accent, sz * 0.3f, new Toon.Style { Outline = 0.045f / 0.6f, Shade = 0.15f, Soft = 0.1f, Rim = 0.04f, Specular = false }, 7);
                    break;
                }
                case Accessory.Halo:
                {
                    // Anneau de lumière : creux (on voit au travers), l'arrière plus sombre, la lueur autour du tube seulement.
                    const float yh = 1.5f;
                    var outer = Shape.Oval(cx, Y(yh), R(0.64f), R(0.2f));
                    var hole = Shape.Oval(cx, Y(yh + 0.012f), R(0.46f), R(0.1f));
                    var ring = Shape.Subtract(outer, hole);
                    var glow = new Raster(img.Width, img.Height);
                    glow.Fill(ring.Grow(R(0.05f)), Rgba.FromHex("#FFE27A").WithAlpha(0.6f));
                    glow.Blur((int)R(0.06f) + 1, 2);
                    glow.Erase(hole.Grow(-R(0.03f)), R(0.03f));
                    img.Composite(glow);
                    img.Fill(Shape.Subtract(outer.Grow(R(0.04f)), hole), Rgba.FromHex("#C07A12"));
                    img.Fill(ring, Gold);
                    var upper = Shape.HalfPlane(0, -1, -Y(yh + 0.02f));
                    Detail(img, ring, upper, Gold.Shade(0.8f), R(0.05f));
                    Detail(img, ring, Shape.Intersect(Edge(hole, R(0.014f)), upper), Rgba.FromHex("#C07A12").WithAlpha(0.9f));
                    var core = Edge(Shape.Oval(cx, Y(yh + 0.006f), R(0.55f), R(0.15f)), R(0.022f));
                    Detail(img, ring, Shape.Subtract(core, upper), Rgba.FromHex("#FFF8D0"), R(0.012f));
                    Detail(img, ring, Shape.Intersect(core, upper), Rgba.FromHex("#FFF8D0").WithAlpha(0.55f), R(0.012f));
                    img.Fill(Sparkle(X(0.52f), Y(yh + 0.2f), R(0.07f)), Rgba.White);
                    break;
                }
                case Accessory.Clover:
                {
                    // Chanceux : un trèfle à quatre feuilles en cœur, piqué au-dessus de la tempe gauche.
                    float tx = X(-0.39f), ty = Y(0.92f), L = R(0.24f);
                    var green = Rgba.FromHex("#52B788");
                    const double turn = 215 * Math.PI / 180;
                    Piece(img, Curve(tx, ty, tx - R(0.12f), ty - R(0.03f), tx - R(0.27f), ty - R(0.22f), R(0.036f), R(0.028f)), Rgba.FromHex("#2D6A4F"), r, 0.3f, 0.045f, false);
                    for (int i = 0; i < 4; i++)
                    {
                        double a = turn + Math.PI / 4 + i * Math.PI / 2;
                        float ox = tx + (float)Math.Cos(a) * L * 0.1f, oy = ty + (float)Math.Sin(a) * L * 0.1f;
                        Shape Lobe(double b) => Shape.Tapered(ox, oy, L * 0.06f, tx + (float)Math.Cos(b) * L * 0.62f, ty + (float)Math.Sin(b) * L * 0.62f, L * 0.33f);
                        var leaf = Shape.Union(Lobe(a - 0.42), Lobe(a + 0.42));
                        Piece(img, leaf, green, r, 0.35f, 0.045f, false);
                        Detail(img, leaf, Shape.Tapered(ox, oy, L * 0.045f, tx + (float)Math.Cos(a) * L * 0.6f, ty + (float)Math.Sin(a) * L * 0.6f, L * 0.012f), Rgba.FromHex("#B7E4C7").WithAlpha(0.9f));
                    }
                    break;
                }

                // ------------------------------------------------------ Casque audio, casque d'astronaute
                case Accessory.Headphones:
                {
                    var c = tint ?? Accent;
                    var shell = Rgba.FromHex("#4A4D68");
                    // Arceau passé par-dessus les cheveux (il les écrase un peu), ou posé sur le crâne nu.
                    float top = bare ? 1.15f : 1.4f, side = bare ? 1.12f : 1.2f, th = 0.14f;
                    var upper = Shape.HalfPlane(0, -1, -Y(0.2f));
                    float corner = bare ? 1.0f : 0.8f;
                    var inner = Shape.Box(cx, Y(0.1f), R(side - th), R(top - 0.1f - th), R(corner - th));
                    var band = Shape.Intersect(Shape.Subtract(Shape.Box(cx, Y(0.1f), R(side), R(top - 0.1f), R(corner)), inner), upper);
                    HeadShadow(img, h, cx, cy, r, band.Move(0, -R(0.08f)), 0.3f);
                    Toon.Part(img, band, shell, sz, new Toon.Style { Outline = acc.Outline, Shade = 0.05f, Soft = 0.05f, Rim = 0.02f, RimOpacity = 0.6f, Specular = false });
                    // Coussin du dessus, à la couleur du casque.
                    var pad = Shape.Intersect(band, Shape.Box(cx, Y(top), R(0.46f), R(0.5f), R(0.1f)));
                    Detail(img, band, pad, c);
                    Detail(img, pad, inner.Grow(R(0.045f)), c.Shadow(0.7f).WithAlpha(0.6f), R(0.02f));
                    Detail(img, band, Edge(Shape.Box(cx, Y(top), R(0.46f), R(0.5f), R(0.1f)), R(0.012f)), Ink.WithAlpha(0.7f));
                    for (int sd = -1; sd <= 1; sd += 2)
                    {
                        // Coussinet sombre contre l'oreille, coque et pastille de couleur.
                        Piece(img, Shape.Box(X(sd * 1.0f), Y(-0.02f), R(0.12f), R(0.3f), R(0.11f)), Rgba.FromHex("#2E3047"), r, 0.5f, 0.05f, false);
                        var cup = Shape.Box(X(sd * 1.15f), Y(-0.02f), R(0.15f), R(0.35f), R(0.14f));
                        Piece(img, cup, shell, r, 0.7f, 0.05f, false);
                        var plate = Shape.Box(X(sd * 1.18f), Y(-0.02f), R(0.07f), R(0.22f), R(0.07f));
                        Detail(img, cup, plate.Grow(R(0.02f)), Ink.WithAlpha(0.6f));
                        Detail(img, cup, plate, c);
                        Detail(img, cup, Shape.Box(X(sd * 1.18f - 0.02f), Y(0.07f), R(0.018f), R(0.09f), R(0.018f)), Rgba.White.WithAlpha(0.5f));
                    }
                    break;
                }
                case Accessory.Astronaut:
                {
                    // Bulle de verre qui enferme toute la tête (les cheveux sont coupés par HairCut), col de scaphandre, antenne.
                    var glass = Shape.Circle(cx, Y(AstroY), R(AstroR));
                    var steel = Rgba.FromHex("#E8EEF7");
                    var dark = Rgba.FromHex("#3A4666");
                    bool icon = HatShadowOff;
                    // Antenne, plantée sur le cerclage.
                    Piece(img, Shape.Capsule(X(0.9f), Y(AstroY + 1.15f), X(1.1f), Y(AstroY + 1.4f), R(0.03f)), Rgba.FromHex("#AAB4C3"), r, 0.3f, 0.045f, false);
                    Piece(img, Shape.Circle(X(1.13f), Y(AstroY + 1.44f), R(0.075f)), Accent, r, 0.2f, 0.045f, true);
                    // Verre : presque invisible au centre (le visage garde ses couleurs), bleuté vers le bord.
                    float gx = cx, gyc = Y(AstroY), gr = R(AstroR);
                    var c0 = Rgba.FromHex("#D6EEFF"); var c1 = Rgba.FromHex("#5FA8FF");
                    img.Fill(glass, Paint.Custom((x, y) =>
                    {
                        float t = Math.Min(1f, (float)Math.Sqrt((x - gx) * (x - gx) + (y - gyc) * (y - gyc)) / gr), t4 = t * t * t * t;
                        return Rgba.Lerp(c0, c1, t4).WithAlpha(icon ? 0.5f + 0.4f * t4 : 0.02f + 0.5f * t4 * t4);
                    }));
                    Detail(img, glass, Shape.Arc(cx, Y(AstroY), R(AstroR - 0.2f), 108f, 150f, R(0.1f)), Rgba.White.WithAlpha(0.85f));
                    Detail(img, glass, Shape.Arc(cx, Y(AstroY), R(AstroR - 0.2f), 157f, 167f, R(0.085f)), Rgba.White.WithAlpha(0.75f));
                    Detail(img, glass, Shape.Arc(cx, Y(AstroY), R(AstroR - 0.15f), 296f, 328f, R(0.05f)), Rgba.White.WithAlpha(0.35f));
                    // Cerclage.
                    var hoop = Shape.Subtract(glass.Grow(R(0.075f)), glass);
                    img.Fill(Shape.Subtract(glass.Grow(R(0.13f)), glass.Grow(-R(0.045f))), dark);
                    img.Fill(hoop, steel);
                    Detail(img, hoop, glass.Move(-R(0.05f), R(0.07f)).Grow(R(0.04f)).Not(), steel.Shadow(0.72f), R(0.03f));
                    // Col annelé du scaphandre : il ferme la bulle sur le cou.
                    var metal = Rgba.FromHex("#B8C2D3");
                    var wall = Shape.Union(RingBand(cx, Y(-1.27f), R(1.0f), R(0.15f), cx, Y(-1.13f), R(1.0f), R(0.15f)), Shape.Oval(cx, Y(-1.13f), R(1.0f), R(0.15f)));
                    Toon.Part(img, wall, metal.Shade(0.86f), sz, new Toon.Style { Outline = acc.Outline, Shade = 0.04f, Soft = 0.04f, Rim = 0f, Specular = false });
                    var lip = Shape.Oval(cx, Y(-1.13f), R(1.0f), R(0.15f));
                    Detail(img, wall, lip, steel);
                    Detail(img, wall, Edge(lip, R(0.012f)), dark.WithAlpha(0.8f));
                    Detail(img, wall, Shape.Oval(cx, Y(-1.12f), R(0.84f), R(0.09f)), metal.Shade(0.8f), R(0.02f));
                    // Cannelures, rivets et voyant du col.
                    foreach (var gxv in new[] { -0.78f, -0.4f, 0.4f, 0.78f })
                    {
                        float gyv = -1.2f - 0.15f * (float)Math.Sqrt(1f - gxv * gxv);
                        Detail(img, wall, Shape.Circle(X(gxv), Y(gyv), R(0.04f)), dark.WithAlpha(0.85f));
                        Detail(img, wall, Shape.Circle(X(gxv - 0.008f), Y(gyv + 0.008f), R(0.022f)), steel);
                    }
                    Piece(img, Shape.Circle(cx, Y(-1.35f), R(0.05f)), Rgba.FromHex("#3DDC97"), r, 0.12f, 0.035f, false);
                    break;
                }
                default:
                    return false;
            }
            return true;
        }
    }
}
