using System;
using System.Collections.Generic;

namespace Bascule.Core
{
    /// <summary>
    /// Basile debout, en une seule image : la tête (ses calques) et le corps du jeu posés dans une pose d'emote. Sert aux
    /// aperçus (Tools/ArtPreview, Tools/screens_preview_basile.py) : même ordre de dessin et mêmes positions que le
    /// personnage des menus (Runtime/UI/HeadRevealScreen.cs, MascotFigure.Emote, au temps 0). À garder synchronisés.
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

        /// <param name="unit">Pixels par unité du squelette.</param>
        public static Raster Standing(HeadDef head, EmotePose e, float unit, Expression expression)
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

            const float lift = -0.025f;
            float shrug = e == EmotePose.Shrug ? 0.08f : 0f;
            // Jambes : presque tendues, pieds sous les hanches.
            var hipX = new float[2]; var kneeX = new float[2]; var kneeY = new float[2];
            for (int i = 0; i < 2; i++)
            {
                int side = i == 0 ? -1 : 1;
                hipX[i] = side * MascotRig.HipX;
                MascotRig.TwoBone(hipX[i], MascotRig.HipY + lift, side * RestAnkleX, MascotRig.AnkleY, MascotRig.Thigh * RestLeg, MascotRig.Shin * RestLeg, side, out kneeX[i], out kneeY[i]);
            }
            void Legs(string part, string suffix)
            {
                for (int i = 0; i < 2; i++)
                {
                    int side = i == 0 ? -1 : 1;
                    float hy = MascotRig.HipY + lift, ax = side * RestAnkleX, ay = MascotRig.AnkleY;
                    if (part == "thigh") Put(G(part + suffix), hipX[i], hy, Angle(hipX[i], hy, kneeX[i], kneeY[i]), flipY: i == 0, len: RestLeg);
                    else if (part == "shin") Put(G(part + suffix), kneeX[i], kneeY[i], Angle(kneeX[i], kneeY[i], ax, ay), flipY: i == 0, len: RestLeg);
                    else Put(G(part + suffix), ax, ay, 0f, flipX: i == 0);
                }
            }
            void Shorts(string suffix) => Put(G("shorts" + suffix), 0f, MascotRig.ShortsY + lift * 0.8f, 0f);

            // Bras : la main va chercher la position de l'emote, le coude part vers l'extérieur (ou vers le bas).
            var sX = new float[2]; var sY = new float[2]; var eX = new float[2]; var eY = new float[2]; var hX = new float[2]; var hY = new float[2];
            for (int i = 0; i < 2; i++)
            {
                int side = i == 0 ? -1 : 1;
                sX[i] = side * MascotRig.ShoulderX; sY[i] = MascotRig.ShoulderY + lift + shrug;
                bool down = false;
                float x, y;
                switch (e)
                {
                    case EmotePose.Victory: x = sX[i] + side * 0.62f; y = sY[i] + 1.36f; break;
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
            }
            void Arms(string part, string suffix)
            {
                for (int i = 0; i < 2; i++)
                {
                    if (part == "upperArm") Put(G(part + suffix), sX[i], sY[i], Angle(sX[i], sY[i], eX[i], eY[i]), flipY: i == 0, len: RestArm);
                    else if (part == "forearm") Put(G(part + suffix), eX[i], eY[i], Angle(eX[i], eY[i], hX[i], hY[i]), len: RestArm);
                    else
                    {
                        // Saluer, hausser les épaules : la main ouverte remplace le poing (voir OpenHand, HandAngle).
                        string key = OpenHand(e, i == 0 ? -1 : 1) ? "handOpen" : "hand";
                        Put(G(key + suffix), hX[i], hY[i], HandAngle(e, i == 0 ? -1 : 1, Angle(eX[i], eY[i], hX[i], hY[i])), flipX: i == 0);
                    }
                }
            }

            // Du fond vers l'avant, comme MascotFigure : les traits d'un groupe sous toutes ses pièces.
            Legs("thigh", LineSuffix); Legs("shin", LineSuffix); Legs("shoe", LineSuffix); Shorts(LineSuffix);
            if (LongLegs(head.BodyKey)) { Legs("shoe", ""); Shorts(""); Legs("thigh", ""); Legs("shin", ""); }
            else { Legs("thigh", ""); Legs("shin", ""); Legs("shoe", ""); Shorts(""); }
            Legs("thigh", TrimSuffix); Legs("shin", TrimSuffix);
            Put(G("torso" + LineSuffix), 0f, MascotRig.TorsoY + lift, 0f);
            Arms("upperArm", LineSuffix);
            Put(G("torso"), 0f, MascotRig.TorsoY + lift, 0f);
            // La tête : ses calques dans l'ordre du jeu (fond, visage, cheveux, sourcils, objets), en une image.
            const int headPx = 384;
            var headImg = HeadArtist.Portrait(head, headPx, expression);
            float tilt = e == EmotePose.Relaxed ? -4f : 0f;
            img.CompositeTransformed(headImg, headPx * 0.5f, headPx * 0.5f, StandingWidth * 0.5f * unit, (MascotRig.HeadY + lift + shrug * 0.5f + StandingGround) * unit, tilt,
                unit * MascotRig.HeadSize / headPx);
            Arms("forearm", LineSuffix);
            Arms("upperArm", ""); Arms("forearm", "");
            Arms("hand", LineSuffix); Arms("hand", "");
            return img;
        }
    }
}
