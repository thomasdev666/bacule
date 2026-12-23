using System;
using System.IO;
using System.IO.Compression;
using Bascule.Core;

// Exporte les visuels procéduraux de Bascule en PNG, pour les voir sans ouvrir Unity.
var outDir = args.Length > 0 ? args[0] : "Exports";
// Logos des partenaires (écusson ou broche sur la tenue) : à donner au dessin avant toute tenue.
SponsorLogos.Register(SponsorLogos.Root());
// « basile » en deuxième argument : seulement les images de l'écran Mon Basile (Tools/screens_preview_basile.py).
if (args.Length > 1 && args[1] == "basile") { BasileExport.Run(outDir); return; }
Directory.CreateDirectory(Path.Combine(outDir, "heads"));
Directory.CreateDirectory(Path.Combine(outDir, "layers"));
Directory.CreateDirectory(Path.Combine(outDir, "faces"));
const int N = 384;
foreach (var h in HeadCatalog.All)
{
    Png.Save(HeadArtist.Portrait(h, N), Path.Combine(outDir, "heads", $"{h.Id:00}.png"));
    Png.Save(HeadArtist.Back(h, N), Path.Combine(outDir, "layers", $"{h.Id:00}_back.png"));
    Png.Save(HeadArtist.Front(h, N), Path.Combine(outDir, "layers", $"{h.Id:00}_front.png"));
}
foreach (Expression e in Enum.GetValues(typeof(Expression)))
    Png.Save(HeadArtist.Face(e, N), Path.Combine(outDir, "faces", $"{e}.png"));
Directory.CreateDirectory(Path.Combine(outDir, "weights"));
foreach (var v in WeightCatalog.Values)
    Png.Save(WeightArtist.Draw(v, 256), Path.Combine(outDir, "weights", $"{v}.png"));
// Mascotte (pièces + pivots), décor, planche.
Directory.CreateDirectory(Path.Combine(outDir, "mascot"));
var pivots = new System.Text.StringBuilder("{");
foreach (var kv in MascotArtist.Build(Rgba.FromHex(HeadCatalog.Get(0).Skin)))
{
    Png.Save(kv.Value.Image, Path.Combine(outDir, "mascot", kv.Key + ".png"));
    pivots.Append($"\"{kv.Key}\":[{kv.Value.PivotX.ToString(System.Globalization.CultureInfo.InvariantCulture)},{kv.Value.PivotY.ToString(System.Globalization.CultureInfo.InvariantCulture)},{kv.Value.Image.Width},{kv.Value.Image.Height}],");
}
pivots.Length--; pivots.Append("}");
File.WriteAllText(Path.Combine(outDir, "mascot", "pivots.json"), pivots.ToString());
// Corps habillé de chaque tête (une tenue par tête, Core/Outfits.cs) : mascot_h/<id>/.
foreach (var h in HeadCatalog.All)
{
    var dir = Path.Combine(outDir, "mascot_h", h.Id.ToString());
    Directory.CreateDirectory(dir);
    var pv = new System.Text.StringBuilder("{");
    foreach (var kv in MascotArtist.Build(h.BodyKey))
    {
        Png.Save(kv.Value.Image, Path.Combine(dir, kv.Key + ".png"));
        pv.Append($"\"{kv.Key}\":[{kv.Value.PivotX.ToString(System.Globalization.CultureInfo.InvariantCulture)},{kv.Value.PivotY.ToString(System.Globalization.CultureInfo.InvariantCulture)},{kv.Value.Image.Width},{kv.Value.Image.Height}],");
    }
    pv.Length--; pv.Append("}");
    File.WriteAllText(Path.Combine(dir, "pivots.json"), pv.ToString());
}
Directory.CreateDirectory(Path.Combine(outDir, "scene"));
for (int ti = 0; ti < Theme.All.Length; ti++)
{
    var t = Theme.All[ti];
    Png.Save(SceneArtist.Sky(t), Path.Combine(outDir, "scene", $"sky{ti}.png"));
    Png.Save(SceneArtist.Sun(t), Path.Combine(outDir, "scene", $"sun{ti}.png"));
    Png.Save(SceneArtist.Hills(t, true, 768, 240), Path.Combine(outDir, "scene", $"far{ti}.png"));
    Png.Save(SceneArtist.Hills(t, false, 768, 240), Path.Combine(outDir, "scene", $"near{ti}.png"));
    Png.Save(SceneArtist.Ground(t, 512, 180), Path.Combine(outDir, "scene", $"ground{ti}.png"));
    for (int c = 0; c < 3; c++) Png.Save(SceneArtist.Cloud(c, t, 384, 192), Path.Combine(outDir, "scene", $"cloud{ti}_{c}.png"));
}
Png.Save(SceneArtist.Stars(), Path.Combine(outDir, "scene", "stars.png"));
Png.Save(SceneArtist.Plank(6.6f, 0.32f, 160f, out int plankBorder), Path.Combine(outDir, "scene", "plank.png"));
// Planches à collectionner (Core/Cosmetics.cs).
Directory.CreateDirectory(Path.Combine(outDir, "planches"));
foreach (var skin in PlankCatalog.All)
{
    Png.Save(SceneArtist.Plank(6.6f, 0.32f, 160f, out _, skin), Path.Combine(outDir, "planches", "planche_" + skin.Id + ".png"));
    Png.Save(SceneArtist.Plank(4.4f, 0.62f, 96f, out _, skin), Path.Combine(outDir, "planches", "apercu_" + skin.Id + ".png"));
    // Gros plan (bout de planche en haute définition) pour dessiner les rebords.
    Png.Save(SceneArtist.Plank(1.8f, 0.3f, 500f, out _, skin), Path.Combine(outDir, "planches", "zoom_" + skin.Id + ".png"));
    Png.Save(SceneArtist.PlankLip(skin, 0.12f, 0.22f, 500f), Path.Combine(outDir, "planches", "rebord_zoom_" + skin.Id + ".png"));
    Png.Save(SceneArtist.PlankLip(skin, 0.12f, 0.22f, 160f), Path.Combine(outDir, "planches", "rebord_" + skin.Id + ".png"));
    Png.Save(SceneArtist.PlankPreview(skin, 4.4f, 0.62f, 96f, 0.2f, 0.36f), Path.Combine(outDir, "planches", "apercu_rebords_" + skin.Id + ".png"));
    Png.Save(SceneArtist.PlankPreview(skin, 1.8f, 0.3f, 500f, 0.12f, 0.22f), Path.Combine(outDir, "planches", "jeu_zoom_" + skin.Id + ".png"));
    Png.Save(SceneArtist.PlankPreview(skin, 6.6f, 0.3f, 160f, 0.12f, 0.22f), Path.Combine(outDir, "planches", "jeu_" + skin.Id + ".png"));
}
File.WriteAllText(Path.Combine(outDir, "scene", "plank_border.txt"), plankBorder.ToString());
Directory.CreateDirectory(Path.Combine(outDir, "ui"));
Png.Save(UiArtist.Button(), Path.Combine(outDir, "ui", "button.png"));
Png.Save(UiArtist.WheelBoard(720), Path.Combine(outDir, "ui", "wheel.png"));
Png.Save(UiArtist.WheelBoard(256), Path.Combine(outDir, "ui", "wheel_small.png"));
Png.Save(UiArtist.QuestBadge(256), Path.Combine(outDir, "ui", "quest.png"));
Png.Save(UiArtist.WeekBadge(256), Path.Combine(outDir, "ui", "week.png"));
for (int d = 0; d < 4; d++) Png.Save(UiArtist.LeagueCrest(d, 256), Path.Combine(outDir, "ui", $"crest_{d}.png"));
foreach (int count in ArtCatalog.CoinPiles) Png.Save(UiArtist.CoinPile(count, 256), Path.Combine(outDir, "ui", $"coins_{count}.png"));
Png.Save(UiArtist.Panel(), Path.Combine(outDir, "ui", "panel.png"));
Png.Save(UiArtist.Pill(), Path.Combine(outDir, "ui", "pill.png"));
// Refonte premium (docs/DIRECTION_GRAPHIQUE.md).
Png.Save(DeepArtist.Panel(200, 2f), Path.Combine(outDir, "ui", "deep@2x.png"));
Png.Save(DeepArtist.Well(160, 128, 2f), Path.Combine(outDir, "ui", "well@2x.png"));
Png.Save(DeepArtist.Chip(160, 96, 2f), Path.Combine(outDir, "ui", "chip@2x.png"));
Png.Save(DeepArtist.NavBar(32, 200, 2f), Path.Combine(outDir, "ui", "navbar@2x.png"));
Png.Save(DeepArtist.NavTab(208, 220, 2f), Path.Combine(outDir, "ui", "navtab@2x.png"));
Png.Save(DeepArtist.Fade(8, 128), Path.Combine(outDir, "ui", "fade.png"));
Png.Save(DeepArtist.Orb(128), Path.Combine(outDir, "ui", "orb.png"));
Png.Save(DeepArtist.Trophy(256), Path.Combine(outDir, "ui", "trophy.png"));
Png.Save(DeepArtist.Flag(256), Path.Combine(outDir, "ui", "flag.png"));
Png.Save(UiArtist.Glass(), Path.Combine(outDir, "ui", "glass.png"));
Png.Save(UiArtist.ButtonGloss(), Path.Combine(outDir, "ui", "gloss.png"));
Png.Save(UiArtist.Button(iconOnly: true), Path.Combine(outDir, "ui", "button_icon.png"));
Png.Save(UiArtist.ButtonGloss(iconOnly: true), Path.Combine(outDir, "ui", "gloss_icon.png"));
Png.Save(UiArtist.Glass(160, 96, 2f), Path.Combine(outDir, "ui", "glass@2x.png"));
Png.Save(UiArtist.ButtonGloss(192, 200, 2f), Path.Combine(outDir, "ui", "gloss@2x.png"));
// Icône de l'application (copiée dans Assets/Bascule/Icone par la commande indiquée dans CLAUDE.md).
Directory.CreateDirectory(Path.Combine(outDir, "icone"));
Png.Save(IconArtist.AppIcon(1024), Path.Combine(outDir, "icone", "icone_1024.png"));
// Versions haute densité utilisées par le jeu (ArtCache.UiDensity = 2).
Png.Save(UiArtist.Button(192, 200, 2f), Path.Combine(outDir, "ui", "button@2x.png"));
Png.Save(UiArtist.Panel(200, 2f), Path.Combine(outDir, "ui", "panel@2x.png"));
Png.Save(UiArtist.LevelTube(640, 96, 2f), Path.Combine(outDir, "ui", "level@2x.png"));
Png.Save(SceneArtist.Ground(Theme.All[0], 1536, 540), Path.Combine(outDir, "ui", "ground@3x.png"));
Png.Save(SceneArtist.Hills(Theme.All[0], false, 1536, 480), Path.Combine(outDir, "ui", "hills@2x.png"));
Png.Save(UiArtist.LevelTube(), Path.Combine(outDir, "ui", "level.png"));
Png.Save(UiArtist.Bubble(), Path.Combine(outDir, "ui", "bubble.png"));
Png.Save(UiArtist.Vignette(), Path.Combine(outDir, "ui", "vignette.png"));
Png.Save(UiArtist.Rays(), Path.Combine(outDir, "ui", "rays.png"));
Png.Save(UiArtist.ChestBase(512), Path.Combine(outDir, "ui", "chest_base.png"));
Png.Save(UiArtist.ChestLid(512), Path.Combine(outDir, "ui", "chest_lid.png"));
Png.Save(UiArtist.Pill(160, 96, 2f), Path.Combine(outDir, "ui", "pill@2x.png"));
foreach (Icon ic in Enum.GetValues(typeof(Icon))) Png.Save(UiArtist.DrawIcon(ic), Path.Combine(outDir, "ui", $"icon_{ic}.png"));
Png.Save(HeadArtist.Flush(N), Path.Combine(outDir, "layers", "flush.png"));
Png.Save(ShapeArtist.Balloon(256, WeightCatalog.Color(128)), Path.Combine(outDir, "balloon.png"));
// Têtes de partenaires : portrait en haute définition pour les maquettes (Tools/sponsor_preview.py).
Directory.CreateDirectory(Path.Combine(outDir, "sponsors"));
foreach (var promo in PromoCodes.All)
    Png.Save(HeadArtist.Portrait(HeadCatalog.Get(promo.HeadId), 768), Path.Combine(outDir, "sponsors", promo.Patch + "_portrait.png"));
// Fiche App Store (Tools/store_listing_assets.py) : éléments en haute définition, jamais agrandis (donc nets).
Directory.CreateDirectory(Path.Combine(outDir, "hd"));
foreach (int id in new[] { 0, 67, 69, 71, 73, 76, 77 })
    Png.Save(HeadArtist.Portrait(HeadCatalog.Get(id), 1024), Path.Combine(outDir, "hd", $"head_{id:00}.png"));
foreach (int v in new[] { 4, 8, 16, 32, 64 })
    Png.Save(WeightArtist.Draw(v, 768), Path.Combine(outDir, "hd", $"weight_{v}.png"));
Png.Save(ShapeArtist.Balloon(1024, WeightCatalog.Color(128)), Path.Combine(outDir, "hd", "balloon.png"));
// Scène du jeu trois fois plus grande (image d'en-tête de la fiche, 5244 × 2950) : mêmes noms et même rangement que
// les images normales, dans hd/ (Tools/store_header.py).
{
    const int K = 3;
    string hdDir = Path.Combine(outDir, "hd");
    foreach (var sub in new[] { "mascot", "layers", "faces", "weights", "planches", "scene" }) Directory.CreateDirectory(Path.Combine(hdDir, sub));
    float oldU = MascotArtist.U;
    MascotArtist.U = oldU * K;
    var hp = new System.Text.StringBuilder("{");
    foreach (var kv in MascotArtist.Build(Rgba.FromHex(HeadCatalog.Get(0).Skin)))
    {
        Png.Save(kv.Value.Image, Path.Combine(hdDir, "mascot", kv.Key + ".png"));
        hp.Append($"\"{kv.Key}\":[{kv.Value.PivotX.ToString(System.Globalization.CultureInfo.InvariantCulture)},{kv.Value.PivotY.ToString(System.Globalization.CultureInfo.InvariantCulture)},{kv.Value.Image.Width},{kv.Value.Image.Height}],");
    }
    hp.Length--; hp.Append("}");
    File.WriteAllText(Path.Combine(hdDir, "mascot", "pivots.json"), hp.ToString());
    MascotArtist.U = oldU;
    Png.Save(HeadArtist.Back(HeadCatalog.Get(0), N * K), Path.Combine(hdDir, "layers", "00_back.png"));
    Png.Save(HeadArtist.Front(HeadCatalog.Get(0), N * K), Path.Combine(hdDir, "layers", "00_front.png"));
    foreach (var e in new[] { Expression.Happy, Expression.Tense, Expression.Effort, Expression.Grin })
        Png.Save(HeadArtist.Face(e, N * K), Path.Combine(hdDir, "faces", $"{e}.png"));
    foreach (int v in WeightCatalog.Values) if (v < 128) Png.Save(WeightArtist.Draw(v, 256 * K), Path.Combine(hdDir, "weights", $"{v}.png"));
    Png.Save(SceneArtist.PlankPreview(PlankCatalog.Get(0), 6.6f, 0.3f, 160f * K, 0.12f, 0.22f), Path.Combine(hdDir, "planches", "jeu_0.png"));
    var t0 = Theme.All[0];
    Png.Save(SceneArtist.Sky(t0, 1600), Path.Combine(hdDir, "scene", "sky0.png"));
    Png.Save(SceneArtist.Sun(t0, 384 * K), Path.Combine(hdDir, "scene", "sun0.png"));
    Png.Save(SceneArtist.Hills(t0, true, 5600, 1100), Path.Combine(hdDir, "scene", "far0.png"));
    Png.Save(SceneArtist.Hills(t0, false, 5600, 1100), Path.Combine(hdDir, "scene", "near0.png"));
    Png.Save(SceneArtist.Ground(t0, 5600, 1970), Path.Combine(hdDir, "scene", "ground0.png"));
    for (int c = 0; c < 3; c++) Png.Save(SceneArtist.Cloud(c, t0, 384 * K, 192 * K), Path.Combine(hdDir, "scene", $"cloud0_{c}.png"));
}
using (var w = new StreamWriter(Path.Combine(outDir, "heads.tsv")))
    foreach (var h in HeadCatalog.All)
        w.WriteLine($"{h.Id}\t{h.NameFr}\t{h.Unlock}\t{h.UnlockValue}\t{h.Expression}");
BasileExport.Run(outDir);
Console.WriteLine($"Exporté dans {Path.GetFullPath(outDir)}");

/// <summary>
/// Images de l'écran Mon Basile pour son aperçu (Tools/screens_preview_basile.py) : l'icône de chaque pièce, des Basile
/// d'exemple debout (MascotArtist.Standing, le personnage des menus) et la liste des pièces (catalogue.json).
/// </summary>
static class BasileExport
{
    // Basile d'exemple : chacun montre un sous-onglet (les noms servent à l'aperçu).
    static readonly (string name, Action<AvatarState> edit)[] Looks =
    {
        ("depart", a => { }),
        ("yeux", a => { a.skin = 1; a.hair = (int)HairStyle.Wavy; a.hairColor = 3; a.face = (int)FaceShape.Heart; a.eyes = (int)EyeShape.Lashes; a.eyeColor = 2;
            a.brows = (int)BrowShape.Arched; a.browColor = 3; a.nose = (int)NoseShape.Button; a.mouth = (int)MouthShape.Small; a.lipColor = 2; a.mark = (int)Accessory.Freckles;
            a.top = 20; a.topColor = 12; a.bottom = (int)Bottom.Jeans; a.bottomColor = 10; a.shoe = (int)Shoe.Sneakers; a.shoeColor = 5; a.emote = (int)EmotePose.Wave; }),
        ("barbe", a => { a.skin = 3; a.hair = (int)HairStyle.Quiff; a.hairColor = 1; a.beard = (int)Accessory.FullBeard; a.eyewear = (int)Accessory.Aviators; a.face = (int)FaceShape.Square;
            a.brows = (int)BrowShape.Bushy; a.browColor = 1; a.nose = (int)NoseShape.Wide; a.top = 7; a.topColor = 4; a.bottom = (int)Bottom.Trousers; a.bottomColor = 6;
            a.shoe = (int)Shoe.Boots; a.shoeColor = 9; a.emote = (int)EmotePose.Crossed; }),
        ("chapeau", a => { a.skin = 4; a.hair = (int)HairStyle.Dreads; a.hairColor = 1; a.accessory = (int)Accessory.BucketHat; a.hatColor = 4; a.eyes = (int)EyeShape.Almond; a.eyeColor = 1;
            a.brows = (int)BrowShape.Thick; a.browColor = 1; a.beard = (int)Accessory.Goatee; a.top = 2; a.topColor = 3; a.bottom = (int)Bottom.Joggers; a.bottomColor = 4;
            a.shoe = (int)Shoe.HighTops; a.shoeColor = 0; a.emote = (int)EmotePose.Relaxed; }),
        ("tenue", a => { a.skin = 5; a.hair = (int)HairStyle.SpaceBuns; a.hairColor = 6; a.eyes = (int)EyeShape.Sparkle; a.eyeColor = 7; a.brows = (int)BrowShape.Thin; a.browColor = 6;
            a.mark = (int)Accessory.Glitter; a.eyewear = (int)Accessory.HeartGlasses; a.top = 16; a.topColor = 7; a.bottom = (int)Bottom.Shorts; a.bottomColor = 8;
            a.shoe = (int)Shoe.Flats; a.shoeColor = 12; a.emote = (int)EmotePose.Victory; }),
        // Trois Basile habillés avec les lots de la voie Premium (image du passe pour les stores).
        ("passe1", a => { a.skin = 2; a.hair = (int)HairStyle.Quiff; a.hairColor = 2; a.accessory = (int)Accessory.IceCrown; a.eyewear = (int)Accessory.NeonShades;
            a.top = 41; a.topColor = 5; a.bottom = (int)Bottom.Baggy; a.bottomColor = 6; a.shoe = (int)Shoe.Runners; a.shoeColor = 0; a.emote = (int)EmotePose.Hero; }),
        ("passe2", a => { a.skin = 4; a.hair = (int)HairStyle.Short; a.hairColor = 1; a.accessory = (int)Accessory.DragonHood; a.mark = (int)Accessory.Lightning;
            a.top = 45; a.bottom = (int)Bottom.Joggers; a.bottomColor = 4; a.shoe = (int)Shoe.RainBoots; a.shoeColor = 3; a.emote = (int)EmotePose.Dab; }),
        ("passe3", a => { a.skin = 1; a.hair = (int)HairStyle.Wavy; a.hairColor = 5; a.accessory = (int)Accessory.Laurel; a.mark = (int)Accessory.StarFreckles;
            a.eyes = (int)EyeShape.Sparkle; a.eyeColor = 2; a.top = 42; a.topColor = 10; a.bottom = (int)Bottom.Baggy; a.bottomColor = 2; a.shoe = (int)Shoe.Runners; a.shoeColor = 7;
            a.emote = (int)EmotePose.Heart; }),
    };

    public static void Run(string outDir)
    {
        string dir = Path.Combine(outDir, "basile");
        Directory.CreateDirectory(Path.Combine(dir, "items"));
        var items = new System.Collections.Generic.List<AvatarItem>();
        foreach (var it in AvatarCatalog.All) if (!it.IsColor && it.Tab != AvatarTab.Plank && it.Tab != AvatarTab.Emote) items.Add(it);
        System.Threading.Tasks.Parallel.ForEach(items, it =>
            Png.Save(MascotArtist.ItemIcon(it, ArtCatalog.ItemShowcase, ArtCatalog.ItemIconSize), Path.Combine(dir, "items", it.Key.Replace('.', '_') + ".png")));

        Png.Save(ArtCatalog.TabHair(), Path.Combine(dir, "onglet_cheveux.png"));
        Png.Save(ArtCatalog.TabEmote(), Path.Combine(dir, "onglet_emotes.png"));
        Png.Save(ArtCatalog.TabOutfit(), Path.Combine(dir, "onglet_tenue.png"));
        // Catalogue : ce que l'aperçu doit savoir de chaque pièce (onglet, nom, déblocage, rareté, couleur).
        var sb = new System.Text.StringBuilder("{\n\"items\": [\n");
        string Q(string t) => "\"" + (t ?? "").Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
        bool first = true;
        foreach (var it in AvatarCatalog.All)
        {
            if (!first) sb.Append(",\n");
            first = false;
            sb.Append($"  {{\"key\": {Q(it.Key)}, \"tab\": {Q(it.Tab.ToString())}, \"value\": {it.Value}, \"name\": {Q(it.NameFr)}, \"card\": {Q(Loc.HasKey("av_card_" + it.Key) ? Loc.Get("av_card_" + it.Key) : it.NameFr)}, \"unlock\": {Q(it.Unlock.ToString())}, " +
                $"\"unlockValue\": {it.UnlockValue}, \"rarity\": {Q(it.Rarity.ToString())}, \"color\": {(it.IsColor ? Q(AvatarCatalog.ColorHex(it)) : "null")}}}");
        }
        sb.Append("\n],\n\"looks\": {\n");
        for (int i = 0; i < Looks.Length; i++)
        {
            var a = new AvatarState();
            Looks[i].edit(a);
            var f = new System.Text.StringBuilder();
            foreach (var field in typeof(AvatarState).GetFields()) if (field.FieldType == typeof(int)) f.Append($"{(f.Length > 0 ? ", " : "")}\"{field.Name}\": {field.GetValue(a)}");
            sb.Append($"  {Q(Looks[i].name)}: {{{f}, \"hatTintable\": {(AvatarCatalog.HatTintable(a) ? "true" : "false")}}}{(i < Looks.Length - 1 ? "," : "")}\n");
        }
        sb.Append($"}},\n\"standing\": [{MascotArtist.StandingWidth.ToString(System.Globalization.CultureInfo.InvariantCulture)}, " +
            $"{MascotArtist.StandingHeight.ToString(System.Globalization.CultureInfo.InvariantCulture)}, {MascotArtist.StandingGround.ToString(System.Globalization.CultureInfo.InvariantCulture)}]\n}}\n");
        File.WriteAllText(Path.Combine(dir, "catalogue.json"), sb.ToString());

        // Les Basile d'exemple, debout dans leur emote (200 pixels par unité : deux fois la taille de l'écran).
        System.Threading.Tasks.Parallel.ForEach(Looks, look =>
        {
            var a = new AvatarState();
            look.edit(a);
            var head = AvatarCatalog.ToHead(a);
            var pose = (EmotePose)a.emote;
            Png.Save(MascotArtist.Standing(head, pose, 200f, Expr(pose)), Path.Combine(dir, "debout_" + look.name + ".png"));
            Png.Save(HeadArtist.Portrait(head, 256), Path.Combine(dir, "portrait_" + look.name + ".png"));
        });
        // Les emotes, portées par le premier Basile d'exemple habillé (cartes de l'onglet Emotes).
        var mine = new AvatarState();
        Looks[1].edit(mine);
        System.Threading.Tasks.Parallel.ForEach((EmotePose[])Enum.GetValues(typeof(EmotePose)), pose =>
            Png.Save(MascotArtist.Standing(AvatarCatalog.ToHead(mine), pose, 120f, Expr(pose)), Path.Combine(dir, "emote_" + pose + ".png")));
        // Basile de départ, bras levés, avec les visages de l'effort : pour l'icône et les visuels de la fiche (docs/store).
        var start = new AvatarState();
        Looks[0].edit(start);
        foreach (var e in new[] { Expression.Grimace, Expression.Effort, Expression.Tense, Expression.Surprised })
            Png.Save(MascotArtist.Standing(AvatarCatalog.ToHead(start), EmotePose.Victory, 200f, e), Path.Combine(dir, "effort_" + e + ".png"));
        // Basile de départ, souriant, bras levés, dans plusieurs hauts du jeu : essais de tenue pour l'icône.
        var tries = new (int top, int color)[] { (2, 3), (22, 9), (35, 0), (13, 0), (10, 0), (26, 5), (37, 7), (17, 9), (8, 5), (34, 6), (38, 3), (3, 9) };
        System.Threading.Tasks.Parallel.ForEach(tries, t =>
        {
            var a = new AvatarState { top = t.top, topColor = t.color };
            Png.Save(MascotArtist.Standing(AvatarCatalog.ToHead(a), EmotePose.Victory, 200f, Expression.Happy), Path.Combine(dir, "tenue_" + t.top + "_" + t.color + ".png"));
        });
        // Basile stylé pour l'icône : tenue + accessoires, un bras un peu plus haut (la planche penche de 3,8°).
        var styles = new (string name, Action<AvatarState> edit)[]
        {
            ("sweat_aviateur", x => { x.top = 2; x.topColor = 3; x.accessory = (int)Accessory.Headband; x.eyewear = (int)Accessory.Aviators; }),
            ("blouson_casquette", x => { x.top = 26; x.topColor = 5; x.accessory = (int)Accessory.BackCap; x.hatColor = 3; x.eyewear = (int)Accessory.Sunglasses; }),
            ("maillot_bandeau", x => { x.top = 22; x.topColor = 9; x.accessory = (int)Accessory.Headband; x.mark = (int)Accessory.Lightning; }),
            ("zigzag_neon", x => { x.top = 37; x.topColor = 7; x.hair = (int)HairStyle.Quiff; x.eyewear = (int)Accessory.NeonShades; }),
            ("sweat_casque", x => { x.top = 2; x.topColor = 3; x.accessory = (int)Accessory.Headphones; x.eyewear = (int)Accessory.StarGlasses; }),
            ("flammes_bandana", x => { x.top = 38; x.topColor = 3; x.accessory = (int)Accessory.Bandana; x.eyewear = (int)Accessory.Sunglasses; }),
            ("blouson_banane", x => { x.top = 26; x.topColor = 5; x.hair = (int)HairStyle.Quiff; x.eyewear = (int)Accessory.Aviators; x.beard = (int)Accessory.Stubble; }),
            ("sweat_bandeau", x => { x.top = 2; x.topColor = 3; x.accessory = (int)Accessory.Headband; x.mark = (int)Accessory.StarPaint; }),
        };
        System.Threading.Tasks.Parallel.ForEach(styles, st =>
        {
            var x = new AvatarState();
            st.edit(x);
            Png.Save(MascotArtist.Standing(AvatarCatalog.ToHead(x), EmotePose.Victory, 200f, Expression.Happy, 0f, 0.08f), Path.Combine(dir, "style_" + st.name + ".png"));
        });
        // Icône officielle 2.0 : Basile de départ en chemise blanche, souriant, la main gauche un peu plus haute
        // (la planche penche de 3,8° vers la droite). Le pull noué sur les épaules est ajouté par Tools/icone_v20.py.
        foreach (var col in new[] { 5, 1 })
            Png.Save(MascotArtist.Standing(AvatarCatalog.ToHead(new AvatarState { top = 5, topColor = col }), EmotePose.Victory, 200f, Expression.Happy, 0f, -0.08f, 0.14f),
                Path.Combine(dir, "icone_chemise_" + col + ".png"));
        // Icône : le Basile de départ (t-shirt rouge), la main gauche un peu plus haute.
        Png.Save(MascotArtist.Standing(AvatarCatalog.ToHead(new AvatarState()), EmotePose.Victory, 200f, Expression.Happy, 0f, -0.08f), Path.Combine(dir, "icone_normal.png"));
        // Icône avec la tenue de Thomas : couronne, lunettes 3D, moustache, cheveux verts, robe étoilée jaune.
        // Tête un peu baissée et mains bien levées : la planche repose sur les pointes de la couronne.
        foreach (var hl in new[] { 0.42f })
            Png.Save(MascotArtist.Standing(AvatarCatalog.ToHead(new AvatarState { skin = 3, hair = (int)HairStyle.Swoosh, hairColor = 13, top = 12, topColor = 3,
                accessory = (int)Accessory.Crown, eyewear = (int)Accessory.Glasses3D, beard = (int)Accessory.Mustache }), EmotePose.Victory, 200f, Expression.Happy, 0f, -0.08f, -0.08f, hl + 0.08f),
                Path.Combine(dir, "icone_roi.png"));
        // Les mêmes, un bras plus tendu que l'autre (planche qui penche vers la gauche de l'image).
        foreach (var e in new[] { Expression.Grimace, Expression.Effort, Expression.Tense })
            Png.Save(MascotArtist.Standing(AvatarCatalog.ToHead(start), EmotePose.Victory, 200f, e, 0f, 0.13f), Path.Combine(dir, "penche_" + e + ".png"));
    }

    // Visage de chaque emote : celui du jeu.
    static Expression Expr(EmotePose e) => MascotArtist.EmoteFace(e);
}

static class Png
{
    public static void Save(Raster r, string path)
    {
        // Lignes de haut en bas (le Raster a l'origine en bas à gauche).
        var raw = new byte[(r.Width * 4 + 1) * r.Height];
        int k = 0;
        for (int y = r.Height - 1; y >= 0; y--)
        {
            raw[k++] = 0;
            for (int x = 0; x < r.Width; x++)
            {
                var p = r.Get(x, y);
                raw[k++] = p.r; raw[k++] = p.g; raw[k++] = p.b; raw[k++] = p.a;
            }
        }
        using var fs = File.Create(path);
        fs.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });
        var ihdr = new byte[13];
        BE(ihdr, 0, r.Width); BE(ihdr, 4, r.Height); ihdr[8] = 8; ihdr[9] = 6;
        Chunk(fs, "IHDR", ihdr);
        using (var ms = new MemoryStream())
        {
            using (var z = new ZLibStream(ms, CompressionLevel.Optimal, true)) z.Write(raw);
            Chunk(fs, "IDAT", ms.ToArray());
        }
        Chunk(fs, "IEND", Array.Empty<byte>());
    }

    static void BE(byte[] b, int o, int v) { b[o] = (byte)(v >> 24); b[o + 1] = (byte)(v >> 16); b[o + 2] = (byte)(v >> 8); b[o + 3] = (byte)v; }

    static void Chunk(Stream s, string type, byte[] data)
    {
        var len = new byte[4]; BE(len, 0, data.Length); s.Write(len);
        var t = System.Text.Encoding.ASCII.GetBytes(type);
        s.Write(t); s.Write(data);
        uint crc = Crc(t, 0xFFFFFFFF); crc = Crc(data, crc) ^ 0xFFFFFFFF;
        var c = new byte[4]; BE(c, 0, (int)crc); s.Write(c);
    }

    static uint Crc(byte[] d, uint c)
    {
        foreach (var b in d)
        {
            c ^= b;
            for (int i = 0; i < 8; i++) c = (c & 1) != 0 ? 0xEDB88320 ^ (c >> 1) : c >> 1;
        }
        return c;
    }
}
