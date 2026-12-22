using System;
using System.Collections.Generic;
using Bascule.Core;
using Bascule.Services;
using UnityEngine;
using UnityEngine.UI;

namespace Bascule.UI
{
    /// <summary>
    /// Le personnage complet dans l'interface, avec les mêmes images et le même squelette que dans la partie
    /// (Core/MascotRig) : jambes, tenue, tête en trois calques, bras levés qui tiennent la planche et ses rebords.
    /// Pose() plie les genoux (atterrissage, respiration) et penche un peu la planche.
    /// </summary>
    public sealed class MascotFigure
    {
        public readonly RectTransform Root;
        readonly float _u;
        readonly float _thickness;
        readonly ArtCache _art;
        readonly Image _shadow, _torso, _back, _face, _front, _brow, _acc, _cushion, _plank;
        readonly HeadDef _head;
        Image _shorts;
        readonly Image[] _thigh = new Image[2], _shin = new Image[2], _shoe = new Image[2], _upper = new Image[2], _fore = new Image[2], _hand = new Image[2], _handOpen = new Image[2], _handOpenLine = new Image[2];
        readonly string[] _handKey = { "handOpen", "handOpen" };
        // Traits du corps d'un seul tenant : chaque trait est une image sœur posée AVANT les pièces de son groupe dans la
        // hiérarchie (donc dessinée dessous), recalée sur sa pièce après chaque pose.
        readonly List<(Image fill, Image line)> _lines = new List<(Image, Image)>();
        // Hors partie (emotes) : bras raccourcis et jambes presque tendues, comme dans les maquettes.
        const float GameLeg = 0.94f;
        const float RestArm = 0.69f, RestLeg = 0.905f, RestAnkleX = 0.36f;

        /// <param name="unitPixels">Pixels d'interface par unité monde (le personnage et sa planche font environ 5,4 unités de haut).</param>
        public MascotFigure(Transform parent, ArtCache art, HeadDef head, Expression expression, float unitPixels, float plankThickness)
        {
            Root = Ui.Rect("Personnage", parent);
            Root.anchorMin = Root.anchorMax = new Vector2(0.5f, 0.5f);
            Root.sizeDelta = Vector2.zero; // origine : entre les pieds, au sol
            _u = unitPixels;
            _thickness = plankThickness;
            _art = art;
            _head = head;
            var parts = art.MascotParts(head.BodyKey);
            Sprite P(string k) => parts.TryGetValue(k, out var s) ? s : null;

            // Même ordre de dessin que dans la partie (MascotView) : du fond vers l'avant. Les traits d'un groupe passent
            // sous toutes ses pièces : on ne voit ni genou, ni coude, ni épaule, seulement le bord du personnage.
            _shadow = Ui.Image(Root, art.SoftDisc, new Color(0.12f, 0.08f, 0.25f, 0.35f), "Ombre");
            Image[] Lines(string key, int n, string suffix = MascotArtist.LineSuffix) { var a = new Image[n]; for (int i = 0; i < n; i++) a[i] = Part(P(key + suffix), "Trait"); return a; }
            var thighL = Lines("thigh", 2); var shinL = Lines("shin", 2); var shoeL = Lines("shoe", 2); var shortsL = Lines("shorts", 1);
            if (MascotArtist.LongLegs(head.BodyKey))
            {
                // Pantalon : la chaussure dessous, la jambe du pantalon tombe dessus.
                for (int i = 0; i < 2; i++) _shoe[i] = Part(P("shoe"), "Chaussure");
                _shorts = Part(P("shorts"), "Bas");   // le bassin sous les cuisses : une seule pièce à l'œil
                for (int i = 0; i < 2; i++) _thigh[i] = Part(P("thigh"), "Cuisse");
                for (int i = 0; i < 2; i++) _shin[i] = Part(P("shin"), "Jambe");
            }
            else
            {
                for (int i = 0; i < 2; i++) _thigh[i] = Part(P("thigh"), "Cuisse");
                for (int i = 0; i < 2; i++) _shin[i] = Part(P("shin"), "Jambe");
                for (int i = 0; i < 2; i++) _shoe[i] = Part(P("shoe"), "Chaussure");
            }
            if (_shorts == null) _shorts = Part(P("shorts"), "Bas");
            // Garnitures du pantalon : au-dessus des cuisses et des tibias, elles passent le genou d'un seul trait.
            var thighT = Lines("thigh", 2, MascotArtist.TrimSuffix); var shinT = Lines("shin", 2, MascotArtist.TrimSuffix);
            var torsoL = Lines("torso", 1); var upperL = Lines("upperArm", 2);
            _torso = Part(P("torso"), "Torse");
            _back = Part(art.HeadBack(head), "TeteArriere");
            _face = Part(art.Face(expression, head), "Visage");
            _front = Part(art.HeadFront(head), "TeteAvant");
            // Tête de Mon Basile : sourcils sur les cheveux, puis moustache, lunettes et chapeau (rien pour une ancienne tête).
            _brow = Part(art.Brows(expression, head), "Sourcils");
            _acc = Part(art.HeadAcc(head), "TeteObjets");
            var foreL = Lines("forearm", 2);
            for (int i = 0; i < 2; i++) _upper[i] = Part(P("upperArm"), "Bras");
            for (int i = 0; i < 2; i++) _fore[i] = Part(P("forearm"), "AvantBras");
            _cushion = Part(P("cushion"), "Serviette");
            // La planche de l'écran de démarrage : bois et rebords dessinés ensemble, déjà dans l'ArtPack.
            _plank = Part(art.Scene(ArtCatalog.BootPlankKey, ArtCatalog.BootPlank, ArtCatalog.BootPlankPpu), "Planche");
            if (_plank.sprite != null)
            {
                // Pivot au centre du bois (la planche est en bas de l'image, les rebords au-dessus).
                var r = _plank.sprite.rect;
                _plank.rectTransform.pivot = new Vector2(0.5f, (_thickness * ArtCatalog.BootPlankPpu + 12f) * 0.5f / r.height);
            }
            var handL = Lines("hand", 2);
            for (int i = 0; i < 2; i++) _hand[i] = Part(P("hand"), "Main");
            // Main des emotes (ouverte, V, à plat, demi-cœur : voir ShowHand) : elle remplace le poing, au même endroit.
            var openL = Lines("handOpen", 2);
            for (int i = 0; i < 2; i++) { _handOpen[i] = Part(P("handOpen"), "MainOuverte"); _handOpen[i].enabled = false; _handOpenLine[i] = openL[i]; }
            for (int i = 0; i < 2; i++)
            {
                _lines.Add((_thigh[i], thighL[i])); _lines.Add((_shin[i], shinL[i])); _lines.Add((_shoe[i], shoeL[i]));
                _lines.Add((_thigh[i], thighT[i])); _lines.Add((_shin[i], shinT[i]));
                _lines.Add((_upper[i], upperL[i])); _lines.Add((_fore[i], foreL[i])); _lines.Add((_hand[i], handL[i]));
                _lines.Add((_handOpen[i], openL[i]));
            }
            _lines.Add((_shorts, shortsL[0])); _lines.Add((_torso, torsoL[0]));
            // Côté gauche : images en miroir, comme les SpriteRenderer du jeu (flipY du bras, flipX du pied et de la main).
            _upper[0].rectTransform.localScale = new Vector3(1f, -1f, 1f);
            _thigh[0].rectTransform.localScale = new Vector3(1f, -1f, 1f);
            _shin[0].rectTransform.localScale = new Vector3(1f, -1f, 1f);
            _shoe[0].rectTransform.localScale = new Vector3(-1f, 1f, 1f);
            _hand[0].rectTransform.localScale = new Vector3(-1f, 1f, 1f);
            _handOpen[0].rectTransform.localScale = new Vector3(-1f, 1f, 1f);
            Pose(0.06f, 0f);
        }

        Image Part(Sprite s, string name)
        {
            var img = Ui.Image(Root, s, Color.white, name);
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            if (s == null) { img.enabled = false; return img; }
            rt.pivot = new Vector2(s.pivot.x / s.rect.width, s.pivot.y / s.rect.height);
            rt.sizeDelta = s.rect.size / s.pixelsPerUnit * _u;
            return img;
        }

        void At(Image img, Vector2 world, float angle)
        {
            var rt = img.rectTransform;
            rt.anchoredPosition = world * _u;
            rt.localEulerAngles = new Vector3(0, 0, angle);
        }

        /// <param name="length">Échelle dans la longueur du membre (1 en partie ; plus court hors partie).</param>
        void Bone(Image img, Vector2 from, Vector2 to, float length = 1f)
        {
            var d = to - from;
            At(img, from, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            var sc = img.rectTransform.localScale;
            img.rectTransform.localScale = new Vector3(length, sc.y, 1f);
        }

        /// <summary>Recale chaque trait sur sa pièce (position, angle, miroir, longueur) ; il s'éteint avec elle.</summary>
        void SyncLines()
        {
            foreach (var (fill, line) in _lines)
            {
                var f = fill.rectTransform; var l = line.rectTransform;
                l.anchoredPosition = f.anchoredPosition;
                l.localRotation = f.localRotation;
                l.localScale = f.localScale;
                line.enabled = fill.enabled && line.sprite != null;
            }
        }

        /// <summary>Change l'expression du visage.</summary>
        public void SetExpression(Expression e)
        {
            var s = _art.Face(e, _head);
            if (s != null) _face.sprite = s;
            var b = _art.Brows(e, _head);
            if (b != null) { _brow.sprite = b; _brow.enabled = true; }
        }

        /// <summary>Visage de chaque emote (celui des maquettes).</summary>
        public static Expression ExpressionOf(EmotePose e) => MascotArtist.EmoteFace(e);

        /// <summary>
        /// Main d'une emote : le poing, ou une main dessinée pour l'emote (posée sur la même image, qui change de dessin). Si
        /// ce corps n'a pas cette main (images d'une version plus ancienne), on garde le poing.
        /// </summary>
        void ShowHand(int i, string key, Vector2 at, float angle)
        {
            bool special = key != "hand";
            if (special && _handKey[i] != key)
            {
                var parts = _art.MascotParts(_head.BodyKey);
                if (parts.TryGetValue(key, out var s) && s != null)
                {
                    parts.TryGetValue(key + MascotArtist.LineSuffix, out var line);
                    Swap(_handOpen[i], s);
                    Swap(_handOpenLine[i], line);
                    _handKey[i] = key;
                }
                else special = false;
            }
            special = special && _handOpen[i].sprite != null;
            _hand[i].enabled = !special && _hand[i].sprite != null;
            _handOpen[i].enabled = special;
            At(_hand[i], at, angle);
            At(_handOpen[i], at, angle);
        }

        /// <summary>Change le dessin d'une pièce : pivot et taille suivent.</summary>
        void Swap(Image img, Sprite s)
        {
            img.sprite = s;
            if (s == null) return;
            img.rectTransform.pivot = new Vector2(s.pivot.x / s.rect.width, s.pivot.y / s.rect.height);
            img.rectTransform.sizeDelta = s.rect.size / s.pixelsPerUnit * _u;
        }

        /// <summary>
        /// Pose d'emote, sans planche : les bras vont chercher la position de la main propre à chaque emote (le coude
        /// part vers l'extérieur, ou vers le bas pour le haussement d'épaules). <paramref name="time"/> anime la pose
        /// (respiration, main qui salue, poings qui s'agitent).
        /// </summary>
        public void Emote(EmotePose e, float time)
        {
            _plank.enabled = false;
            _cushion.enabled = false;
            float breathe = 0.025f + 0.02f * Mathf.Sin(time * 2.4f);
            // Emotes du passe de saison : la pose est décrite une seule fois, dans Core (MascotArtist.BodyOf et ArmOf).
            bool posed = MascotArtist.IsPosed(e);
            var body = posed ? MascotArtist.BodyOf(e, time) : new MascotArtist.EmoteBody { Chest = 1f };
            float lift = -breathe + body.Lift;
            float ankleX = body.AnkleX > 0f ? body.AnkleX : RestAnkleX;
            for (int i = 0; i < 2; i++)
            {
                int side = i == 0 ? -1 : 1;
                var hip = new Vector2(side * MascotRig.HipX, MascotRig.HipY + lift);
                // Debout : jambes presque tendues, pieds sous les hanches.
                var ankle = new Vector2(side * ankleX, MascotRig.AnkleY);
                MascotRig.TwoBone(hip.x, hip.y, ankle.x, ankle.y, MascotRig.Thigh * RestLeg, MascotRig.Shin * RestLeg, side, out float kx, out float ky);
                var knee = new Vector2(kx, ky);
                Bone(_thigh[i], hip, knee, RestLeg);
                Bone(_shin[i], knee, ankle, RestLeg);
                At(_shoe[i], ankle, 0f);
            }
            float shrug = e == EmotePose.Shrug ? 0.08f + 0.04f * Mathf.Sin(time * 3f) : 0f;
            At(_shorts, new Vector2(0, MascotRig.ShortsY + lift * 0.8f), 0f);
            At(_torso, new Vector2(0, MascotRig.TorsoY + lift), 0f);
            _torso.rectTransform.localScale = new Vector3(body.Chest, 1f, 1f);
            float tilt = e == EmotePose.Shrug ? 6f * Mathf.Sin(time * 1.5f) : e == EmotePose.Relaxed ? -4f : body.Tilt;
            var headPos = new Vector2(body.HeadX, MascotRig.HeadY + body.HeadY + lift + shrug * 0.5f);
            At(_back, headPos, tilt); At(_face, headPos, tilt); At(_front, headPos, tilt); At(_brow, headPos, tilt); At(_acc, headPos, tilt);
            for (int i = 0; i < 2; i++)
            {
                int side = i == 0 ? -1 : 1;
                var shoulder = new Vector2(side * MascotRig.ShoulderX, MascotRig.ShoulderY + lift + shrug);
                if (posed)
                {
                    var arm = MascotArtist.ArmOf(e, side, time);
                    var wrist = new Vector2(arm.X, arm.Y + lift);
                    MascotArtist.ElbowOf(arm, shoulder.x, shoulder.y, wrist.x, wrist.y, RestArm, out float jx, out float jy);
                    var joint = new Vector2(jx, jy);
                    Bone(_upper[i], shoulder, joint, arm.UpperOr(RestArm));
                    Bone(_fore[i], joint, wrist, arm.ForeOr(RestArm));
                    float along = arm.FixedAngle ? 0f : Mathf.Atan2(wrist.y - jy, wrist.x - jx) * Mathf.Rad2Deg - 90f;
                    ShowHand(i, arm.Hand, wrist, along + side * arm.HandAngle);
                    continue;
                }
                Vector2 hand; bool down = false;
                // Positions des mains reprises des maquettes (Tools/maquettes_da/corps.py), relatives à l'épaule.
                var hanging = shoulder + new Vector2(side * 0.08f, -1.57f);
                switch (e)
                {
                    case EmotePose.Victory: hand = shoulder + new Vector2(side * (0.62f + 0.05f * Mathf.Sin(time * 7f + i)), 1.36f + 0.07f * Mathf.Sin(time * 7f + i)); break;
                    case EmotePose.Relaxed: hand = side < 0 ? new Vector2(-0.6f, 1.98f + lift) : shoulder + new Vector2(0.3f, -1.44f); break;
                    case EmotePose.Wave: hand = side > 0 ? shoulder + new Vector2(0.98f + 0.16f * Mathf.Sin(time * 9f), 0.98f) : shoulder + new Vector2(-0.2f, -1.5f); break;
                    case EmotePose.Strong: hand = shoulder + new Vector2(side * 0.74f, 0.74f + 0.05f * Mathf.Sin(time * 5f)); break;
                    case EmotePose.Crossed: hand = new Vector2(-side * 0.34f, 2.6f + (side > 0 ? 0.06f : 0f) + lift); down = true; break;
                    case EmotePose.Shrug: hand = shoulder + new Vector2(side * 0.74f, -0.3f); down = true; break;
                    default: hand = hanging; break;
                }
                var elbow = Elbow(shoulder, hand, side, down, RestArm);
                Bone(_upper[i], shoulder, elbow, RestArm);
                Bone(_fore[i], elbow, hand, RestArm);
                var d = hand - elbow;
                // Même main et même angle que les aperçus (MascotArtist.Standing) : ouverte pour saluer et hausser les épaules.
                float handAngle = MascotArtist.HandAngle(e, side, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
                ShowHand(i, MascotArtist.OpenHand(e, side) ? "handOpen" : "hand", hand, handAngle);
            }
            var sh = _shadow.rectTransform;
            sh.anchoredPosition = new Vector2(0, 0.05f * _u);
            sh.sizeDelta = new Vector2(2.4f * _u, 0.45f * _u);
            SyncLines();
        }

        /// <summary>Coude vers l'extérieur du corps (ou vers le bas) : des deux pliages possibles, on garde le plus naturel.</summary>
        static Vector2 Elbow(Vector2 shoulder, Vector2 hand, int side, bool down, float k)
        {
            MascotRig.TwoBone(shoulder.x, shoulder.y, hand.x, hand.y, MascotRig.UpperArm * k, MascotRig.Forearm * k, 1f, out float ax, out float ay);
            MascotRig.TwoBone(shoulder.x, shoulder.y, hand.x, hand.y, MascotRig.UpperArm * k, MascotRig.Forearm * k, -1f, out float bx, out float by);
            bool pickA = down ? ay < by : ax * side > bx * side;
            return pickA ? new Vector2(ax, ay) : new Vector2(bx, by);
        }

        /// <summary>Remet la planche (après une emote).</summary>
        public void ShowPlank(bool on) { _plank.enabled = on && _plank.sprite != null; _cushion.enabled = on && _cushion.sprite != null; }

        /// <param name="squash">Genoux pliés (unités ; 0,06 au repos).</param>
        /// <param name="plankAngle">Angle de la planche en degrés (positif = droite en bas).</param>
        public void Pose(float squash, float plankAngle)
        {
            float lift = -squash;
            for (int i = 0; i < 2; i++)
            {
                int side = i == 0 ? -1 : 1;
                var hip = new Vector2(side * MascotRig.HipX, MascotRig.HipY + lift);
                var ankle = new Vector2(side * MascotRig.AnkleX, MascotRig.AnkleY);
                MascotRig.TwoBone(hip.x, hip.y, ankle.x, ankle.y, MascotRig.Thigh * GameLeg, MascotRig.Shin * GameLeg, side, out float kx, out float ky);
                var knee = new Vector2(kx, ky);
                Bone(_thigh[i], hip, knee, GameLeg);
                Bone(_shin[i], knee, ankle, GameLeg);
                At(_shoe[i], ankle, 0f);
            }
            At(_shorts, new Vector2(0, MascotRig.ShortsY + lift * 0.8f), 0f);
            At(_torso, new Vector2(0, MascotRig.TorsoY + lift), 0f);
            _torso.rectTransform.localScale = Vector3.one;
            float tilt = Mathf.Clamp(plankAngle * 0.15f, -6f, 6f);
            var headPos = new Vector2(0, MascotRig.HeadY + lift);
            At(_back, headPos, tilt); At(_face, headPos, tilt); At(_front, headPos, tilt); At(_brow, headPos, tilt); At(_acc, headPos, tilt);

            float rad = -plankAngle * Mathf.Deg2Rad;
            var along = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
            var normal = new Vector2(-along.y, along.x);
            var pivot = new Vector2(0, MascotRig.PivotHeight + lift);
            At(_cushion, pivot - normal * 0.07f, -plankAngle);
            At(_plank, pivot + normal * (_thickness * 0.5f), -plankAngle);
            for (int i = 0; i < 2; i++)
            {
                int side = i == 0 ? -1 : 1;
                var shoulder = new Vector2(side * MascotRig.ShoulderX, MascotRig.ShoulderY + lift);
                var hand = pivot + along * (side * MascotRig.HandReach) - normal * MascotRig.HandBelow;
                MascotRig.TwoBone(shoulder.x, shoulder.y, hand.x, hand.y, MascotRig.UpperArm, MascotRig.Forearm, -side, out float ex, out float ey);
                var elbow = new Vector2(ex, ey);
                Bone(_upper[i], shoulder, elbow);
                Bone(_fore[i], elbow, hand);
                At(_hand[i], hand, -plankAngle);
                // La planche se tient à pleine main : toujours le poing.
                _hand[i].enabled = _hand[i].sprite != null;
                _handOpen[i].enabled = false;
            }
            var sh = _shadow.rectTransform;
            sh.anchoredPosition = new Vector2(0, 0.05f * _u);
            sh.sizeDelta = new Vector2((2.5f + squash * 0.8f) * _u, 0.45f * _u);
            SyncLines();
        }
    }

    /// <summary>
    /// Une nouvelle tête apparaît en grand (code promo) : le personnage complet, avec sa tenue et sa planche, tombe du
    /// ciel sur un fond de rayons qui tournent, atterrit en pliant les genoux dans une pluie de confettis aux couleurs
    /// du partenaire, puis son nom s'affiche. « La porter » l'équipe tout de suite ; « Plus tard » ferme.
    /// </summary>
    public sealed class HeadRevealScreen : UiScreen
    {
        const float Unit = 150f, FallTime = 0.42f, FeetY = -560f;
        RectTransform _stage, _kicker, _title, _sub, _buttons;
        Text _kickerText, _titleText, _subText;
        Image _flash, _glow;
        MascotFigure _figure;
        Action _onWear;
        float _t = -1f, _squash, _squashVel, _clock;
        bool _landed;
        readonly List<(RectTransform rt, Image img, Vector2 v, float spin, float age)> _confetti = new List<(RectTransform, Image, Vector2, float, float)>();

        static readonly Color[] Party =
        {
            ArtCache.Hex("#00A651"), ArtCache.Hex("#FFD60A"), ArtCache.Hex("#2F6FE0"), Color.white, ArtCache.Hex("#FF8FB8"),
        };

        protected override void Build()
        {
            // Fond chaud, comme la carte de présentation : jaune pâle, orangé vers le bas, rayons blancs qui tournent.
            var bg = Ui.Image(Root, null, ArtCache.Hex("#FFE7A8"), "Fond");
            Ui.Stretch(bg.rectTransform);
            bg.transform.SetAsFirstSibling();
            var low = Ui.Image(Root, Art.SoftDisc, new Color(1f, 0.6f, 0.18f, 0.6f), "Couchant");
            Ui.Place(low.rectTransform, 0.5f, 0, 0, -200, 2400, 1700);
            low.transform.SetSiblingIndex(1);
            var rays = Ui.Image(Root, Art.Rays, new Color(1f, 1f, 1f, 0.42f), "Rayons");
            Ui.Place(rays.rectTransform, 0.5f, 0.5f, 0, -60, 2800, 2800);
            rays.transform.SetSiblingIndex(2);
            rays.gameObject.AddComponent<Spin>().Speed = 9f;
            _glow = Ui.Image(Root, Art.SoftDisc, new Color(1f, 1f, 1f, 0.75f), "Halo");
            Ui.Place(_glow.rectTransform, 0.5f, 0.5f, 0, -120, 1150, 1150);
            _glow.transform.SetSiblingIndex(3);

            _stage = Ui.Rect("Scene", Safe);
            Ui.Place(_stage, 0.5f, 0.5f, 0, FeetY, 10, 10);

            // Bandeau « Code accepté ! », nom de la tête en grand, ligne du partenaire.
            var kick = Ui.Image(Safe, Art.Pill, ArtCache.Hex("#00A651"), "Bandeau", true);
            _kicker = kick.rectTransform;
            Ui.Place(_kicker, 0.5f, 1, 0, -130, 560, 96);
            _kickerText = Ui.Title(kick.transform, "", 46);
            Ui.Stretch(_kickerText.rectTransform, 24, 2, 24, 6);
            _titleText = Ui.Title(Safe, "", 128, ArtCache.Hex("#00A651"), "Nom");
            _title = _titleText.rectTransform;
            Ui.Place(_title, 0.5f, 1, 0, -290, 1000, 170);
            _subText = Ui.Title(Safe, "", 48, Color.white, "Partenaire");
            _sub = _subText.rectTransform;
            Ui.Place(_sub, 0.5f, 1, 0, -405, 980, 70);

            var buttons = Ui.Rect("Boutons", Safe);
            _buttons = buttons;
            Ui.Place(_buttons, 0.5f, 0, 0, 0, 1080, 380, 0.5f, 0);
            var wear = Ui.Button(buttons, Loc.Get("promo_wear"), Palette.Play, () => { var a = _onWear; Close(); a?.Invoke(); }, Icon.Face, 60, "LaPorter");
            Ui.Place((RectTransform)wear.transform, 0.5f, 0, 0, 272, 760, 166);
            wear.gameObject.AddComponent<Pulse>().Amount = 0.03f;
            var later = Ui.Button(buttons, Loc.Get("later"), Palette.Muted, Close, null, 46, "PlusTard");
            Ui.Place((RectTransform)later.transform, 0.5f, 0, 0, 88, 520, 116); // 43 px d'écart avec « La porter »

            _flash = Ui.Image(Root, null, new Color(1, 1, 1, 0), "Eclair");
            Ui.Stretch(_flash.rectTransform);
            _flash.raycastTarget = false;
        }

        /// <param name="kicker">Petit bandeau du haut (« Code accepté ! »).</param>
        /// <param name="subtitle">Ligne sous le nom (« Offerte par le club X »).</param>
        public void Show(HeadDef head, string kicker, string subtitle, Action onWear) => Show(head, null, kicker, subtitle, onWear);

        /// <summary>
        /// Révélation d'un objet de Mon Basile : <paramref name="head"/> est Basile qui porte déjà l'objet, et
        /// <paramref name="title"/> le nom de l'objet (null : le nom de la tête).
        /// </summary>
        public void Show(HeadDef head, string title, string kicker, string subtitle, Action onWear)
        {
            Show();
            // Le personnage est reconstruit à chaque fois : ses images peuvent avoir été libérées entre-temps.
            if (_figure != null) UnityEngine.Object.Destroy(_figure.Root.gameObject);
            _figure = new MascotFigure(_stage, Art, head, Expression.Happy, Unit, App.Tuning.plank.thickness);
            Ui.Isolate(_figure.Root.gameObject);
            _kickerText.text = kicker;
            _titleText.text = title ?? head.Name(Loc.Language);
            _subText.text = subtitle ?? "";
            _onWear = onWear;
            _t = 0f;
            _landed = false;
            _squash = 0.06f;
            _squashVel = 0f;
            foreach (var c in _confetti) if (c.rt != null) UnityEngine.Object.Destroy(c.rt.gameObject);
            _confetti.Clear();
            _flash.transform.SetAsLastSibling();
            App.PlaySfx(Sfx.Lift, 0, 0.8f);
            Tick(0f);
        }

        void Close()
        {
            _t = -1f;
            Hide();
        }

        public void Back() => Close();

        public override void Tick(float dt)
        {
            if (_t < 0f || _figure == null) return;
            _t += dt;
            _clock += dt;
            bool reduced = App.Profile.settings.reducedMotion;

            // Éclair blanc du début.
            _flash.color = new Color(1, 1, 1, reduced ? 0f : Mathf.Clamp01(0.8f - _t * 3f));

            // Chute (elle accélère), puis atterrissage : genoux pliés, rebond, confettis, son.
            float drop = 0f;
            if (!_landed)
            {
                float k = Mathf.Clamp01(_t / FallTime);
                drop = reduced ? 0f : (1f - k * k) * 1300f;
                if (k >= 1f)
                {
                    _landed = true;
                    _squashVel = reduced ? 0f : -3.4f;
                    Burst(reduced ? 0 : 70);
                    App.PlaySfx(Sfx.Thud, 0, 1f);
                    App.PlaySfx(Sfx.Chime, 10, 0.9f);
                    App.HapticMedium();
                }
            }
            float target = 0.06f + (reduced ? 0f : Mathf.Sin(_clock * 2.2f) * 0.025f);
            _squashVel += ((target - _squash) * 70f - _squashVel * 8f) * dt;
            _squash = Mathf.Clamp(_squash + _squashVel * dt, -0.15f, 0.45f);
            _figure.Root.anchoredPosition = new Vector2(0, drop);
            _figure.Pose(_squash, reduced ? 0f : Mathf.Sin(_clock * 1.6f) * 1.5f);
            _glow.rectTransform.localScale = Vector3.one * (1f + 0.05f * Mathf.Sin(_clock * 3f));

            // Puis le bandeau, le nom, le partenaire et les boutons, l'un après l'autre, avec un petit rebond.
            Pop(_kicker, _t - 0.2f, reduced);
            Pop(_title, _t - 0.5f, reduced);
            Pop(_sub, _t - 0.7f, reduced);
            Pop(_buttons, _t - 0.95f, reduced);
            TickConfetti(dt);
        }

        static void Pop(RectTransform rt, float t, bool reduced)
        {
            bool on = t > 0f;
            if (rt.gameObject.activeSelf != on) rt.gameObject.SetActive(on);
            if (!on) return;
            float k = Mathf.Clamp01(t / 0.35f);
            const float c1 = 1.9f, c3 = c1 + 1f;
            float e = reduced ? 1f : 1f + c3 * Mathf.Pow(k - 1f, 3) + c1 * Mathf.Pow(k - 1f, 2);
            rt.localScale = Vector3.one * Mathf.Max(0.01f, e);
        }

        /// <summary>Confettis aux couleurs du Brésil qui jaillissent des pieds du personnage.</summary>
        void Burst(int n)
        {
            for (int i = 0; i < n; i++)
            {
                var col = Party[UnityEngine.Random.Range(0, Party.Length)];
                var img = Ui.Image(Safe, Art.Pixel, col, "Confetti");
                var rt = img.rectTransform;
                Ui.Place(rt, 0.5f, 0.5f, UnityEngine.Random.Range(-120f, 120f), FeetY + 220f, UnityEngine.Random.Range(14f, 26f), UnityEngine.Random.Range(8f, 14f));
                float a = UnityEngine.Random.Range(0.08f, 0.92f) * Mathf.PI;
                float sp = UnityEngine.Random.Range(0.5f, 1f) * 1900f;
                _confetti.Add((rt, img, new Vector2(Mathf.Cos(a) * sp, Mathf.Sin(a) * sp), UnityEngine.Random.Range(-720f, 720f), 0f));
            }
        }

        void TickConfetti(float dt)
        {
            for (int i = _confetti.Count - 1; i >= 0; i--)
            {
                var c = _confetti[i];
                c.age += dt;
                if (c.rt == null) { _confetti.RemoveAt(i); continue; }
                c.v.y -= 2200f * dt;
                c.v *= 1f - 0.8f * dt;
                c.rt.anchoredPosition += c.v * dt;
                c.rt.localEulerAngles = new Vector3(0, 0, c.rt.localEulerAngles.z + c.spin * dt);
                c.rt.localScale = new Vector3(1f, Mathf.Abs(Mathf.Cos(c.age * 9f + i)), 1f);
                if (c.age > 2f) { var col = c.img.color; col.a = Mathf.Clamp01(1f - (c.age - 2f) / 0.4f); c.img.color = col; }
                if (c.age > 2.4f) { UnityEngine.Object.Destroy(c.rt.gameObject); _confetti.RemoveAt(i); continue; }
                _confetti[i] = c;
            }
        }
    }
}
