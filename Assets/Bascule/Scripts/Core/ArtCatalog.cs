using System;
using System.Collections.Generic;
using System.Globalization;

namespace Bascule.Core
{
    /// <summary>
    /// Liste de toutes les images du jeu, avec leur nom de cache. Elles sont dessinées à l'avance par
    /// Tools/ArtPack (dans Assets/Bascule/Resources/ArtPack) : au lancement, le jeu les charge au lieu de les
    /// dessiner, d'où un démarrage instantané et fluide (surtout en version web, sans fil d'arrière-plan).
    /// Les noms doivent rester identiques à ceux qu'utilise Runtime/Game/ArtCache.cs et Backdrop.cs.
    /// </summary>
    public static class ArtCatalog
    {
        public const int HeadSize = 384;
        public const int PortraitSize = 384;
        public const int WeightTexture = 256;
        /// <summary>Finesse de l'interface : textures 2 fois plus grandes que la référence 1080 px.</summary>
        public const float UiDensity = 2f;

        public struct Job
        {
            public string Key;
            public Func<Raster> Draw;
            public Job(string key, Func<Raster> draw) { Key = key; Draw = draw; }
        }

        /// <summary>Planche de l'écran de démarrage (BootCurtain), avec ses rebords : prête dans l'ArtPack.</summary>
        public const string BootPlankKey = "boot_plank";
        public const float BootPlankPpu = 200f;
        public const float PlankPreviewPpu = 96f;
        public static string PlankPreviewKey(int id) => "plank_preview_" + id;
        /// <summary>Aperçu d'une planche avec ses rebords : plus court et plus épais que la vraie planche.</summary>
        public static Raster PlankPreview(PlankSkin s) => SceneArtist.PlankPreview(s, 4.4f, 0.62f, PlankPreviewPpu, 0.2f, 0.36f);
        public static Raster BootPlank() => SceneArtist.PlankPreview(PlankCatalog.Get(0), 6.6f, 0.3f, BootPlankPpu, 0.12f, 0.22f);

        public static IEnumerable<Job> All()
        {
            foreach (var j in Shapes()) yield return j;
            foreach (var j in Ui()) yield return j;
            foreach (var j in Gameplay()) yield return j;
            foreach (var j in Heads()) yield return j;
            foreach (var j in AvatarItems()) yield return j;
            for (int i = 0; i < Theme.All.Length; i++) foreach (var j in Scene(i)) yield return j;
            foreach (var skin in Skins()) foreach (var j in Mascot(skin, out _)) yield return j;
        }

        public static IEnumerable<Job> Shapes()
        {
            yield return new Job("circle", () => ShapeArtist.Circle(128));
            yield return new Job("softdisc", () => ShapeArtist.SoftDisc(128));
            yield return new Job("capsule", () => ShapeArtist.Capsule(256, 64));
            yield return new Job("rounded", () => ShapeArtist.RoundedSquare(128, 0.25f));
            yield return new Job("spark", () => ShapeArtist.Spark(64));
            yield return new Job("ring", () => ShapeArtist.Ring(128));
            yield return new Job("puff", () => ShapeArtist.Puff(96));
            yield return new Job("sweat", () => ShapeArtist.SweatDrop(64));
            yield return new Job("confetti", () => ShapeArtist.Confetti(32));
            yield return new Job("balloon", () => ShapeArtist.Balloon(256, WeightCatalog.Color(128)));
            // Montgolfière du 128 en trois images superposables (même cadre), animées séparément.
            yield return new Job("balloon_env", () => BalloonArtist.Draw(BalloonSize, WeightCatalog.Color(128), BalloonArtist.Piece.Envelope));
            yield return new Job("balloon_basket", () => BalloonArtist.Draw(BalloonSize, WeightCatalog.Color(128), BalloonArtist.Piece.Basket));
            yield return new Job("balloon_flame", () => BalloonArtist.Draw(BalloonSize, WeightCatalog.Color(128), BalloonArtist.Piece.Flame));
        }

        public const int BalloonSize = 512;

        /// <summary>Tailles des tas de pièces dessinés (1, 2, 3 ou 6 pièces).</summary>
        public static readonly int[] CoinPiles = { 1, 2, 3, 6 };

        public static IEnumerable<Job> Ui()
        {
            const float k = UiDensity;
            yield return new Job("ui_button", () => UiArtist.Button(192, 200, k));
            yield return new Job("ui_panel", () => UiArtist.Panel(200, k));
            yield return new Job("ui_pill", () => UiArtist.Pill(160, 96, k));
            yield return new Job("ui_glass", () => UiArtist.Glass(160, 96, k));
            yield return new Job("ui_gloss", () => UiArtist.ButtonGloss(192, 200, k));
            yield return new Job("ui_button_icon", () => UiArtist.Button(192, 200, k, iconOnly: true));
            yield return new Job("ui_gloss_icon", () => UiArtist.ButtonGloss(192, 200, k, iconOnly: true));
            yield return new Job("ui_level", () => UiArtist.LevelTube(640, 96, k));
            yield return new Job("scene_" + BootPlankKey, BootPlank);
            // Aperçus des planches (boutique, cadeau du jour, fenêtres) : dessinés à l'ouverture de la boutique, ils la
            // figeaient plus d'une seconde la première fois.
            foreach (var plank in PlankCatalog.All)
            {
                var skin = plank;
                yield return new Job(PlankPreviewKey(skin.Id), () => PlankPreview(skin));
            }
            yield return new Job("ui_chest_base", () => UiArtist.ChestBase(512));
            yield return new Job("ui_chest_lid", () => UiArtist.ChestLid(512));
            yield return new Job("ui_bubble", () => UiArtist.Bubble((int)(96 * k)));
            yield return new Job("ui_vignette", () => UiArtist.Vignette());
            yield return new Job("ui_rays", () => UiArtist.Rays());
            yield return new Job("ui_wheel", () => UiArtist.WheelBoard(720));
            // 1.3 : petite roue et badges des rendez-vous de l'accueil, tas de pièces de la roue.
            yield return new Job("ui_wheel_small", () => UiArtist.WheelBoard(256));
            // Refonte premium : panneau bleu nuit, puits, puce, barre du bas et son onglet, fondu, pastille, coupe, fanion.
            yield return new Job("ui_deep", () => DeepArtist.Panel(200, k));
            yield return new Job("ui_well", () => DeepArtist.Well(160, 128, k));
            yield return new Job("ui_chip", () => DeepArtist.Chip(160, 96, k));
            yield return new Job("ui_navbar", () => DeepArtist.NavBar(32, 200, k));
            yield return new Job("ui_navtab", () => DeepArtist.NavTab(208, 220, k));
            yield return new Job("ui_fade", () => DeepArtist.Fade(8, 128));
            yield return new Job("ui_orb", () => DeepArtist.Orb(128));
            yield return new Job("ui_trophy", () => DeepArtist.Trophy(256));
            yield return new Job("ui_flag", () => DeepArtist.Flag(256));
            yield return new Job("ui_quest", () => UiArtist.QuestBadge(256));
            yield return new Job("ui_week", () => UiArtist.WeekBadge(256));
            for (int d = 0; d < 4; d++) { int division = d; yield return new Job("ui_crest" + d, () => UiArtist.LeagueCrest(division, 256)); }
            foreach (int count in CoinPiles) yield return new Job("ui_coins" + count, () => UiArtist.CoinPile(count, 256));
            foreach (Icon icon in Enum.GetValues(typeof(Icon)))
            {
                var ic = icon;
                yield return new Job("icon_" + ic, () => UiArtist.DrawIcon(ic, (int)(128 * UiDensity)));
            }
        }

        public static IEnumerable<Job> Gameplay()
        {
            foreach (var v in WeightCatalog.Values)
            {
                int value = v;
                yield return new Job("weight" + value, () => WeightArtist.Draw(value, WeightTexture));
            }
            foreach (Expression e in Enum.GetValues(typeof(Expression)))
            {
                var ex = e;
                yield return new Job("face_" + ex, () => HeadArtist.Face(ex, HeadSize));
            }
            foreach (FaceShape f in Enum.GetValues(typeof(FaceShape)))
            {
                var shape = f;
                yield return new Job(FlushKey(shape), () => HeadArtist.Flush(HeadSize, shape));
            }
        }

        // ------------------------------------------------------------------ Noms des calques d'une tête
        // Ancienne tête : fond, visage commun (face_<expression>), devant. Tête de Mon Basile (Look non nul) : fond, visage
        // choisi, cheveux, sourcils, puis barbe-lunettes-chapeau.
        public static string FaceKey(Expression e, FaceLook look) => look == null ? "face_" + e : "face_" + e + "_" + look.Key;
        public static string BrowKey(Expression e, FaceLook look) => "brow_" + e + "_" + look.BrowKey;
        public static string FlushKey(FaceShape shape) => shape == FaceShape.Round ? "flush" : "flush_" + shape;
        public static string HeadBackKey(HeadDef h) => "headback" + h.LayerKey;
        /// <summary>Devant d'une ancienne tête, ou cheveux de devant d'une tête de Mon Basile.</summary>
        public static string HeadFrontKey(HeadDef h) => "headfront" + h.HairKey;
        /// <summary>Barbe, lunettes et chapeau d'une tête de Mon Basile (par-dessus les sourcils).</summary>
        public static string HeadAccKey(HeadDef h) => "headacc" + h.AccKey;

        public static IEnumerable<Job> Heads()
        {
            foreach (var h in HeadCatalog.All)
            {
                var head = h;
                yield return new Job("headback" + head.Id, () => HeadArtist.Back(head, HeadSize));
                yield return new Job("headfront" + head.Id, () => HeadArtist.Front(head, HeadSize));
                yield return new Job("portrait" + head.Id, () => HeadArtist.Portrait(head, PortraitSize));
                yield return new Job("locked" + head.Id, () => HeadArtist.Portrait(head, PortraitSize).Silhouette(Rgba.FromHex("#2B2D42", 80)));
            }
        }

        /// <summary>Images d'une ambiance du décor (mêmes noms et tailles que Backdrop.SceneItems).</summary>
        public static IEnumerable<Job> Scene(int index)
        {
            var t = Theme.All[index];
            string k = "scene_t" + index;
            yield return new Job(k + "sky", () => SceneArtist.Sky(t, 1024));
            yield return new Job(k + "sun", () => SceneArtist.Sun(t, 512));
            if (t.Night) yield return new Job("scene_stars", () => SceneArtist.Stars());
            for (int i = 0; i < 3 && !t.Space; i++)
            {
                int ci = i;
                yield return new Job(k + "cloud" + ci, () => SceneArtist.Cloud(ci, t, 512, 256));
            }
            yield return new Job(k + "far", () => SceneArtist.Hills(t, true, 1536, 480));
            yield return new Job(k + "near", () => SceneArtist.Hills(t, false, 1536, 480));
            yield return new Job(k + "ground", () => SceneArtist.Ground(t, 1536, 540));
            if (SceneArtist.HasMeadowLife(t))
            {
                for (int f = 0; f < SceneArtist.FlowerKinds; f++) { int fi = f; yield return new Job(k + "flower" + fi, () => SceneArtist.Flower(fi)); }
                for (int f = 0; f < SceneArtist.WingKinds; f++) { int fi = f; yield return new Job(k + "wing" + fi, () => SceneArtist.ButterflyWing(fi)); }
            }
        }

        /// <summary>Toutes les couleurs de peau des têtes (le corps de Basile prend celle de la tête portée).</summary>
        public static IEnumerable<string> Skins()
        {
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var h in HeadCatalog.All) if (seen.Add(h.BodyKey)) yield return h.BodyKey;
            // Le Basile de départ de la saison : prêt dès le premier lancement.
            // (en trois morceaux, comme tous les avatars : MascotArtist.GroupKeys).
            foreach (var g in MascotArtist.GroupKeys(AvatarStart.BodyKey)) if (seen.Add(g)) yield return g;
        }

        /// <summary>Taille des icônes d'objets (écran Mon Basile, boutique du jour).</summary>
        public const int ItemIconSize = 192;

        /// <summary>Couleurs de présentation des icônes : chaque pièce est montrée dans ces couleurs.</summary>
        public static readonly AvatarState ItemShowcase = new AvatarState { topColor = 2, bottomColor = 1, shoeColor = 1 };

        public static string ItemIconKey(AvatarItem it) => "item_" + it.Key.Replace('.', '_');

        /// <summary>Icônes des grands onglets de Mon Basile qui ne sont pas une pièce : une coiffure seule, un Basile qui pose.</summary>
        public const string TabHairKey = "tab_hair", TabEmoteKey = "tab_emote";
        public static Raster TabHair() => MascotArtist.HairOnly(HairStyle.Wavy, 3, ItemIconSize, false);
        public static Raster TabEmote() => MascotArtist.Standing(AvatarStart, EmotePose.Victory, 96f, Expression.Happy).FitSquare(ItemIconSize, 0.02f);

        /// <summary>Icône de l'onglet Tenue : un haut sans la lueur claire des cartes, comme les autres onglets.</summary>
        public const string TabOutfitKey = "tab_outfit";
        public static Raster TabOutfit() => MascotArtist.TopFlat(1, ItemIconSize);

        public static HeadDef AvatarStart => AvatarCatalog.ToHead(AvatarCatalog.Default);

        /// <summary>
        /// Les trois Basile de l'annonce de saison (`SeasonIntroScreen`) : habillés avec des pièces du vestiaire, chacun
        /// dans sa pose. Dessinés à l'avance : l'écran s'ouvre au lancement, rien ne doit se dessiner à ce moment-là.
        /// </summary>
        public const int SeasonHeroes = 3, SeasonHeroSize = 640;
        public static string SeasonHeroKey(int i) => "season_hero" + i;
        static readonly AvatarState[] HeroLooks =
        {
            new AvatarState { skin = 12, hair = (int)HairStyle.SpaceBuns, hairColor = 6, top = 64, topColor = 8, shoe = (int)Shoe.Bunny, shoeColor = 12,
                accessory = (int)Accessory.Cherries, mark = (int)Accessory.RosyCheeks },
            new AvatarState { skin = 1, hair = (int)HairStyle.Quiff, hairColor = 1, top = 62, topColor = 3, bottom = (int)Bottom.FlamePants, bottomColor = 4,
                shoe = (int)Shoe.Winged, shoeColor = 1, accessory = (int)Accessory.Crown, eyewear = (int)Accessory.Aviators },
            new AvatarState { skin = 14, hair = (int)HairStyle.Dreads, hairColor = 1, top = 61, topColor = 13, bottom = (int)Bottom.CheckerPants, bottomColor = 7,
                shoe = (int)Shoe.FlameKicks, shoeColor = 3, accessory = (int)Accessory.Duck, beard = (int)Accessory.Goatee },
        };
        static readonly EmotePose[] HeroPoses = { EmotePose.Wave, EmotePose.Victory, EmotePose.Peace };
        public static Raster SeasonHero(int i) =>
            MascotArtist.Standing(AvatarCatalog.ToHead(HeroLooks[i]), HeroPoses[i], 120f, MascotArtist.EmoteFace(HeroPoses[i])).FitSquare(SeasonHeroSize, 0.01f);

        /// <summary>Icônes des pièces de l'avatar (sauf couleurs, planches et emotes, dessinées autrement) et tête de départ.</summary>
        public static IEnumerable<Job> AvatarItems()
        {
            foreach (var item in AvatarCatalog.All)
            {
                if (item.IsColor || item.Tab == AvatarTab.Plank || item.Tab == AvatarTab.Emote) continue;
                var it = item;
                yield return new Job(ItemIconKey(it), () => MascotArtist.ItemIcon(it, ItemShowcase, ItemIconSize));
            }
            yield return new Job(TabHairKey, TabHair);
            yield return new Job(TabEmoteKey, TabEmote);
            yield return new Job(TabOutfitKey, TabOutfit);
            for (int i = 0; i < SeasonHeroes; i++) { int k = i; yield return new Job(SeasonHeroKey(k), () => SeasonHero(k)); }
            var start = AvatarStart;
            yield return new Job(HeadBackKey(start), () => HeadArtist.Back(start, HeadSize));
            yield return new Job(HeadFrontKey(start), () => HeadArtist.Front(start, HeadSize, 1));
            if (start.HasAccLayer) yield return new Job(HeadAccKey(start), () => HeadArtist.Front(start, HeadSize, 2));
            yield return new Job("portrait" + start.Id, () => HeadArtist.Portrait(start, PortraitSize));
            // Le visage de départ, pour chaque expression : prêt dès le premier lancement.
            foreach (Expression e in Enum.GetValues(typeof(Expression)))
            {
                var ex = e;
                yield return new Job(FaceKey(ex, start.Look), () => HeadArtist.Face(ex, HeadSize, start.Look));
                yield return new Job(BrowKey(ex, start.Look), () => HeadArtist.Brows(ex, HeadSize, start.Look));
            }
        }

        public static string MascotKey(string skinHex, string part) => "mascot_" + skinHex.TrimStart('#') + "_" + part;

        /// <summary>Parties du corps pour une peau ; meta reçoit les lignes « partie pivotX pivotY ppu » (fichier .meta).</summary>
        public static IEnumerable<Job> Mascot(string skinHex, out List<string> meta)
        {
            var jobs = new List<Job>();
            meta = new List<string>();
            foreach (var kv in MascotArtist.BuildGame(skinHex))
            {
                var p = kv.Value;
                var img = p.Image;
                jobs.Add(new Job(MascotKey(skinHex, kv.Key), () => img));
                meta.Add(string.Format(CultureInfo.InvariantCulture, "{0} {1} {2} {3}", kv.Key, p.PivotX / p.Image.Width, p.PivotY / p.Image.Height, p.PixelsPerUnit));
            }
            return jobs;
        }
    }
}
