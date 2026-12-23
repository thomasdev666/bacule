using System;
using System.Collections.Generic;

namespace Bascule.Core
{
    /// <summary>
    /// Basile debout, en une seule image : la tête (ses calques) et le corps du jeu posés dans une pose d'emote. Sert aux
    /// aperçus (Tools/ArtPreview, Tools/screens_preview_basile.py) : même ordre de dessin et mêmes positions que le
    /// personnage des menus (Runtime/UI/HeadRevealScreen.cs, MascotFigure.Emote, au temps 0). À garder synchronisés pour les sept
    /// premières emotes ; celles du passe de saison sont décrites une seule fois (BodyOf, ArmOf), pour les deux.
    /// </summary>
    public static partial class MascotArtist
    {
        /// <summary>Largeur et hauteur de l'image de <see cref="Standing"/>, en unités du squelette ; le sol est à StandingGround.</summary>
        public const float StandingWidth = 5.6f, StandingHeight = 6.9f, StandingGround = 0.2f;

        /// <summary>Vrai si cette main (side : -1 à gauche de l'image, 1 à droite) est ouverte dans cette pose : la main qui salue, les deux mains du haussement d'épaules.</summary>
        public static bool OpenHand(EmotePose e, int side) => e == EmotePose.Shrug || (e == EmotePose.Wave && side > 0);

        /// <summary>
        /// Angle de la main (degrés) pour un avant-bras d'angle <paramref name="forearm"/> : dans son prolongement, sauf pour
        /// le haussement d'épaules, où la paume se tourne vers le ciel, doigts vers l'extérieur.
        /// </summary>
        public static float HandAngle(EmotePose e, int side, float forearm) =>
            e == EmotePose.Shrug ? (side > 0 ? ShrugHand : 180f - ShrugHand) - 90f : forearm - 90f;

        /// <summary>Direction des doigts (degrés) de la main droite de l'image dans le haussement d'épaules.</summary>
        const float ShrugHand = 12f;

        // ------------------------------------------------------------------ Emotes du passe de saison
        // Une seule description, lue par l'image fixe (Standing) et par le personnage animé (MascotFigure.Emote) : la
        // silhouette est la même partout. Au temps 0, tout ce qui bouge est à sa position de repos.

        /// <summary>Le corps dans une emote : décalages par rapport à Basile debout.</summary>
        public struct EmoteBody
        {
            /// <summary>Décalage du buste et des épaules (en plus de la respiration), hauteur des hanches comprise.</summary>
            public float Lift;
            /// <summary>Décalage de la tête et son inclinaison (degrés, positif : vers la gauche de l'image).</summary>
            public float HeadX, HeadY, Tilt;
            /// <summary>Écart de chaque pied au milieu (0 : celui de Basile debout).</summary>
            public float AnkleX;
            /// <summary>Largeur du buste (1 : normale), pour un torse bombé.</summary>
            public float Chest;
        }

        /// <summary>Un bras dans une emote.</summary>
        public struct EmoteArm
        {
            /// <summary>Position du poignet, en unités du squelette (épaules au repos).</summary>
            public float X, Y;
            /// <summary>Côté où part le coude : des deux pliages possibles, celui qui va le plus dans cette direction.</summary>
            public float ElbowX, ElbowY;
            /// <summary>
            /// Longueur du haut du bras et de l'avant-bras (part de celle de la partie ; 0 : celle de Basile debout). Un haut de
            /// bras plus court : il vient vers nous (raccourci).
            /// </summary>
            public float Upper, Fore;
            public float UpperOr(float rest) => Upper > 0f ? Upper : rest;
            public float ForeOr(float rest) => Fore > 0f ? Fore : rest;
            /// <summary>Pièce de la main : hand (poing), handOpen, handPeace, handFlat ou handHeart.</summary>
            public string Hand;
            /// <summary>Angle de la main, et vrai si c'est un angle fixe (sinon il s'ajoute à celui de l'avant-bras).</summary>
            public float HandAngle; public bool FixedAngle;
        }

        /// <summary>Vrai pour les emotes décrites par <see cref="BodyOf"/> et <see cref="ArmOf"/>.</summary>
        public static bool IsPosed(EmotePose e) => e >= EmotePose.Peace;

        static float Wave(float time, float speed) => (float)Math.Sin(time * speed);

        /// <summary>Le corps de l'emote à l'instant <paramref name="time"/> (secondes).</summary>
        public static EmoteBody BodyOf(EmotePose e, float time)
        {
            var b = new EmoteBody { Chest = 1f };
            switch (e)
            {
                case EmotePose.Peace: b.Tilt = -6f + 2.5f * Wave(time, 3f); b.HeadX = 0.03f; break;
                case EmotePose.Heart: b.Tilt = 5f * Wave(time, 2f); b.HeadY = 0.02f * Wave(time, 4f); break;
                case EmotePose.Salute: b.AnkleX = 0.3f; b.HeadY = 0.03f; break;
                case EmotePose.Dab: b.Tilt = 18f; b.HeadX = -0.26f; b.HeadY = -0.14f + 0.025f * Wave(time, 6f); b.AnkleX = 0.46f; break;
                case EmotePose.Hero: b.AnkleX = 0.56f; b.Lift = -0.02f; b.HeadY = 0.09f; b.Chest = 1.1f + 0.015f * Wave(time, 2.4f); break;
            }
            return b;
        }

        /// <summary>Le bras de l'emote (side : -1 à gauche de l'image, 1 à droite) à l'instant <paramref name="time"/>.</summary>
        public static EmoteArm ArmOf(EmotePose e, int side, float time)
        {
            var a = new EmoteArm { X = side * (MascotRig.ShoulderX + 0.08f), Y = MascotRig.ShoulderY - 1.57f, ElbowX = side, Hand = "hand" };
            switch (e)
            {
                case EmotePose.Peace:
                    // La main au V à côté de la joue, l'autre poing sur la hanche.
                    if (side > 0) { a.X = 1.3f; a.Y = 3.82f; a.ElbowX = 1f; a.ElbowY = -1f; a.Hand = "handPeace"; a.FixedAngle = true; a.HandAngle = -8f + 7f * Wave(time, 5f); }
                    else { a.X = -0.62f; a.Y = 2.0f; }
                    break;
                case EmotePose.Heart:
                    a.X = side * 0.39f; a.Y = 2.72f + 0.03f * Wave(time, 4f); a.ElbowX = side; a.ElbowY = -0.4f; a.Hand = "handHeart"; a.FixedAngle = true;
                    break;
                case EmotePose.Salute:
                    if (side > 0) { a.X = 0.93f; a.Y = 4.2f; a.ElbowX = 1f; a.Hand = "handFlat"; a.FixedAngle = true; a.HandAngle = 52f; }
                    else { a.X = -(MascotRig.ShoulderX + 0.12f); a.Y = MascotRig.ShoulderY - 1.63f; a.Hand = "handFlat"; }
                    break;
                case EmotePose.Dab:
                    a.Hand = "handFlat";
                    if (side > 0) { a.X = 2.03f; a.Y = 4.14f + 0.03f * Wave(time, 6f); a.Upper = a.Fore = 0.737f; a.ElbowY = -1f; }
                    else { a.X = -0.05f; a.Y = 4.23f + 0.025f * Wave(time, 6f); a.Upper = 0.56f; a.Fore = 0.92f; a.ElbowX = -1f; a.ElbowY = 0.5f; }
                    break;
                case EmotePose.Hero:
                    a.X = side * 0.7f; a.Y = 2.0f; a.ElbowX = side;
                    break;
            }
            return a;
        }

        /// <summary>Visage de chaque emote (celui des maquettes).</summary>
        public static Expression EmoteFace(EmotePose e)
        {
            switch (e)
            {
                case EmotePose.Victory: return Expression.Happy;
                case EmotePose.Standing: return Expression.Calm;
                case EmotePose.Relaxed: return Expression.Smirk;
                case EmotePose.Wave: return Expression.Grin;
                case EmotePose.Strong: return Expression.Effort;
                case EmotePose.Crossed: return Expression.Smirk;
                case EmotePose.Shrug: return Expression.Tongue;
                case EmotePose.Peace: return Expression.Wink;
                case EmotePose.Heart: return Expression.Happy;
                case EmotePose.Salute: return Expression.Calm;
                case EmotePose.Dab: return Expression.Happy;
                case EmotePose.Hero: return Expression.Smirk;
                default: return Expression.Grin;
            }
        }

        /// <summary>Le coude d'un bras d'emote : le pliage qui va le plus dans la direction voulue.</summary>
        public static void ElbowOf(EmoteArm a, float shoulderX, float shoulderY, float handX, float handY, float rest, out float x, out float y)
        {
            float upper = MascotRig.UpperArm * a.UpperOr(rest), fore = MascotRig.Forearm * a.ForeOr(rest);
            MascotRig.TwoBone(shoulderX, shoulderY, handX, handY, upper, fore, 1f, out float ax, out float ay);
            MascotRig.TwoBone(shoulderX, shoulderY, handX, handY, upper, fore, -1f, out float bx, out float by);
            bool first = ax * a.ElbowX + ay * a.ElbowY >= bx * a.ElbowX + by * a.ElbowY;
            x = first ? ax : bx; y = first ? ay : by;
        }

        /// <param name="unit">Pixels par unité du squelette.</param>
        /// <param name="time">Instant de l'animation (secondes) : seules les emotes du passe de saison bougent dans cette image.</param>
        public static Raster Standing(HeadDef head, EmotePose e, float unit, Expression expression, float time = 0f, float armTilt = 0f, float headLift = 0f, float handLift = 0f)
        {
            const float RestArm = 0.69f, RestLeg = 0.905f, RestAnkleX = 0.36f;
            var parts = BuildGame(head.BodyKey);
            var img = new Raster((int)(StandingWidth * unit), (int)(StandingHeight * unit));
            Part G(string k) => parts.TryGetValue(k, out var p) ? p : null;

            void Put(Part p, float wx, float wy, float angle, bool flipY = false, bool flipX = false, float len = 1f)
            {
                if (p == null || p.Image == null) return;
                var src = p.Image;
                float px = p.PivotX, py = p.PivotY;
                if (len != 1f) { src = src.Resized(Math.Max(1, (int)Math.Round(src.Width * len)), src.Height); px *= len; }
                if (flipY) { src = src.FlippedY(); py = src.Height - py; }
                if (flipX) { src = src.FlippedX(); px = src.Width - px; }
                img.CompositeTransformed(src, px, py, (wx + StandingWidth * 0.5f) * unit, (wy + StandingGround) * unit, angle, unit / p.PixelsPerUnit);
            }

            var body = IsPosed(e) ? BodyOf(e, time) : new EmoteBody { Chest = 1f };
            float lift = -0.025f - 0.02f * Wave(time, 2.4f) + body.Lift;
            float ankleX = body.AnkleX > 0f ? body.AnkleX : RestAnkleX;
            float shrug = e == EmotePose.Shrug ? 0.08f : 0f;
            // Jambes : presque tendues, pieds sous les hanches.
            var hipX = new float[2]; var kneeX = new float[2]; var kneeY = new float[2];
            for (int i = 0; i < 2; i++)
            {
                int side = i == 0 ? -1 : 1;
                hipX[i] = side * MascotRig.HipX;
                MascotRig.TwoBone(hipX[i], MascotRig.HipY + lift, side * ankleX, MascotRig.AnkleY, MascotRig.Thigh * RestLeg, MascotRig.Shin * RestLeg, side, out kneeX[i], out kneeY[i]);
            }
            void Legs(string part, string suffix)
            {
                for (int i = 0; i < 2; i++)
                {
                    int side = i == 0 ? -1 : 1;
                    float hy = MascotRig.HipY + lift, ax = side * ankleX, ay = MascotRig.AnkleY;
                    if (part == "thigh") Put(G(part + suffix), hipX[i], hy, Angle(hipX[i], hy, kneeX[i], kneeY[i]), flipY: i == 0, len: RestLeg);
                    else if (part == "shin") Put(G(part + suffix), kneeX[i], kneeY[i], Angle(kneeX[i], kneeY[i], ax, ay), flipY: i == 0, len: RestLeg);
                    else Put(G(part + suffix), ax, ay, 0f, flipX: i == 0);
                }
            }
            void Shorts(string suffix) => Put(G("shorts" + suffix), 0f, MascotRig.ShortsY + lift * 0.8f, 0f);

            // Bras : la main va chercher la position de l'emote, le coude part vers l'extérieur (ou vers le bas).
            var sX = new float[2]; var sY = new float[2]; var eX = new float[2]; var eY = new float[2]; var hX = new float[2]; var hY = new float[2];
            var upperLen = new float[2]; var foreLen = new float[2]; var hand = new string[2]; var handAngle = new float[2];
            for (int i = 0; i < 2; i++)
            {
                int side = i == 0 ? -1 : 1;
                sX[i] = side * MascotRig.ShoulderX; sY[i] = MascotRig.ShoulderY + lift + shrug;
                bool down = false;
                float x, y;
                upperLen[i] = foreLen[i] = RestArm;
                if (IsPosed(e))
                {
                    var arm = ArmOf(e, side, time);
                    upperLen[i] = arm.UpperOr(RestArm); foreLen[i] = arm.ForeOr(RestArm);
                    hX[i] = arm.X; hY[i] = arm.Y + lift;
                    ElbowOf(arm, sX[i], sY[i], hX[i], hY[i], RestArm, out eX[i], out eY[i]);
                    float fore = Angle(eX[i], eY[i], hX[i], hY[i]);
                    hand[i] = G(arm.Hand) != null ? arm.Hand : "hand";
                    handAngle[i] = arm.FixedAngle ? side * arm.HandAngle : fore - 90f + side * arm.HandAngle;
                    continue;
                }
                switch (e)
                {
                    // armTilt et headLift (icône de l'appli seulement, 0 dans le jeu) : une main plus haute que l'autre, pour tenir une
                    // planche qui penche ; la tête remontée, pour dégager le cou ; handLift : les mains plus haut encore (planche posée sur un chapeau).
                    case EmotePose.Victory: x = sX[i] + side * 0.62f; y = sY[i] + 1.36f + side * armTilt - Math.Abs(armTilt) * 0.3f + headLift + handLift; break;
                    case EmotePose.Relaxed: if (side < 0) { x = -0.6f; y = 1.98f + lift; } else { x = sX[i] + 0.3f; y = sY[i] - 1.44f; } break;
                    case EmotePose.Wave: if (side > 0) { x = sX[i] + 0.98f; y = sY[i] + 0.98f; } else { x = sX[i] - 0.2f; y = sY[i] - 1.5f; } break;
                    case EmotePose.Strong: x = sX[i] + side * 0.74f; y = sY[i] + 0.74f; break;
                    case EmotePose.Crossed: x = -side * 0.34f; y = 2.6f + (side > 0 ? 0.06f : 0f) + lift; down = true; break;
                    case EmotePose.Shrug: x = sX[i] + side * 0.74f; y = sY[i] - 0.3f; down = true; break;
                    default: x = sX[i] + side * 0.08f; y = sY[i] - 1.57f; break;
                }
                hX[i] = x; hY[i] = y;
                MascotRig.TwoBone(sX[i], sY[i], x, y, MascotRig.UpperArm * RestArm, MascotRig.Forearm * RestArm, 1f, out float ax, out float ay);
                MascotRig.TwoBone(sX[i], sY[i], x, y, MascotRig.UpperArm * RestArm, MascotRig.Forearm * RestArm, -1f, out float bx, out float by);
                bool pickA = down ? ay < by : ax * side > bx * side;
                eX[i] = pickA ? ax : bx; eY[i] = pickA ? ay : by;
                // Saluer, hausser les épaules : la main ouverte remplace le poing (voir OpenHand, HandAngle).
                hand[i] = OpenHand(e, side) ? "handOpen" : "hand";
                handAngle[i] = HandAngle(e, side, Angle(eX[i], eY[i], hX[i], hY[i]));
            }
            void Arms(string part, string suffix)
            {
                for (int i = 0; i < 2; i++)
                {
                    if (part == "upperArm") Put(G(part + suffix), sX[i], sY[i], Angle(sX[i], sY[i], eX[i], eY[i]), flipY: i == 0, len: upperLen[i]);
                    else if (part == "forearm") Put(G(part + suffix), eX[i], eY[i], Angle(eX[i], eY[i], hX[i], hY[i]), len: foreLen[i]);
                    else Put(G(hand[i] + suffix), hX[i], hY[i], handAngle[i], flipX: i == 0);
                }
            }

            // Du fond vers l'avant, comme MascotFigure : les traits d'un groupe sous toutes ses pièces.
            Legs("thigh", LineSuffix); Legs("shin", LineSuffix); Legs("shoe", LineSuffix); Shorts(LineSuffix);
            if (LongLegs(head.BodyKey)) { Legs("shoe", ""); Shorts(""); Legs("thigh", ""); Legs("shin", ""); }
            else { Legs("thigh", ""); Legs("shin", ""); Legs("shoe", ""); Shorts(""); }
            Legs("thigh", TrimSuffix); Legs("shin", TrimSuffix);
            Put(G("torso" + LineSuffix), 0f, MascotRig.TorsoY + lift, 0f, len: body.Chest);
            Arms("upperArm", LineSuffix);
            Put(G("torso"), 0f, MascotRig.TorsoY + lift, 0f, len: body.Chest);
            // La tête : ses calques dans l'ordre du jeu (fond, visage, cheveux, sourcils, objets), en une image.
            const int headPx = 384;
            var headImg = HeadArtist.Portrait(head, headPx, expression);
            float tilt = e == EmotePose.Relaxed ? -4f : body.Tilt;
            img.CompositeTransformed(headImg, headPx * 0.5f, headPx * 0.5f, (StandingWidth * 0.5f + body.HeadX) * unit, (MascotRig.HeadY + body.HeadY + headLift + lift + shrug * 0.5f + StandingGround) * unit, tilt,
                unit * MascotRig.HeadSize / headPx);
            Arms("forearm", LineSuffix);
            Arms("upperArm", ""); Arms("forearm", "");
            Arms("hand", LineSuffix); Arms("hand", "");
            return img;
        }
    }
}
