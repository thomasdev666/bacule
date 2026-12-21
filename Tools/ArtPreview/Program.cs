using System;
using System.IO;
using System.IO.Compression;
using Bascule.Core;

// Exporte les visuels procéduraux de Bascule en PNG, pour les voir sans ouvrir Unity.
var outDir = args.Length > 0 ? args[0] : "Exports";
// Logos des partenaires (écusson ou broche sur la tenue) : à donner au dessin avant toute tenue.
SponsorLogos.Register(SponsorLogos.Root());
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
Console.WriteLine($"Exporté dans {Path.GetFullPath(outDir)}");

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
