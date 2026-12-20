using System;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text;
using Bascule.Core;

// Maquettes « Mon Basile » (proposition, rien dans le jeu) : dessine des avatars composés librement avec le vrai code
// de dessin (HeadArtist, MascotArtist.BuildOutfit), dans le dossier des exports (Exports/art) :
//   layers/<clé>_back.png, layers/<clé>_front.png  (tête : utilisable par Tools/scene_preview.py)
//   perso/portraits/<clé>.png                     (portrait)
//   perso/<clé>/<pièce>.png + pivots.json           (corps habillé)
// dotnet run --project Tools/maquettes_perso/Rendu -- Exports/art
var art = args.Length > 0 ? args[0] : "Exports/art";
SponsorLogos.Register(SponsorLogos.Root());
Directory.CreateDirectory(Path.Combine(art, "layers"));
Directory.CreateDirectory(Path.Combine(art, "perso", "portraits"));
const int N = 384;

const string S1 = "#FFD9B3", S2 = "#F1C27D", S4 = "#C68642", S5 = "#8D5524", S6 = "#FFE7D1";
const string Teal = "#12B5A6", Pink = "#F25CA2", Red = "#E4572E", Blue = "#3A86FF", Black = "#1B1B24";

void Head(string key, string skin, HairStyle hair, string hc, Accessory acc, Expression ex, bool lashes = false)
{
    var h = new HeadDef { Id = 900, NameFr = key, NameEn = key, Skin = skin, Hair = hair, HairColor = hc, Accessory = acc, Expression = ex, Lashes = lashes };
    Png.Save(HeadArtist.Back(h, N), Path.Combine(art, "layers", key + "_back.png"));
    Png.Save(HeadArtist.Front(h, N), Path.Combine(art, "layers", key + "_front.png"));
    Png.Save(HeadArtist.Portrait(h, N), Path.Combine(art, "perso", "portraits", key + ".png"));
}

void Body(string key, string skin, Top top, string main, string accent, Motif motif, Emblem emblem, Bottom bottom, string bottomColor, Shoe shoe, string shoeColor, bool belt = false)
{
    var o = new OutfitDef { Top = top, Main = main, Accent = accent, Motif = motif, Emblem = emblem, Bottom = bottom, BottomColor = bottomColor, Shoe = shoe, ShoeColor = shoeColor, Belt = belt };
    var dir = Path.Combine(art, "perso", key);
    Directory.CreateDirectory(dir);
    var pv = new StringBuilder("{");
    foreach (var kv in MascotArtist.BuildOutfit(Rgba.FromHex(skin), o))
    {
        Png.Save(kv.Value.Image, Path.Combine(dir, kv.Key + ".png"));
        pv.Append($"\"{kv.Key}\":[{kv.Value.PivotX.ToString(CultureInfo.InvariantCulture)},{kv.Value.PivotY.ToString(CultureInfo.InvariantCulture)},{kv.Value.Image.Width},{kv.Value.Image.Height}],");
    }
    pv.Length--; pv.Append('}');
    File.WriteAllText(Path.Combine(dir, "pivots.json"), pv.ToString());
}

// ---- Mon Basile (l'avatar du joueur dans les maquettes)
Head("moi", S4, HairStyle.Swoosh, Teal, Accessory.Headphones, Expression.Happy);
Head("moi_magicien", S4, HairStyle.Swoosh, Teal, Accessory.Wizard, Expression.Grin);
Head("moi_afro", S4, HairStyle.Afro, Teal, Accessory.Headphones, Expression.Happy);
Body("moi", S4, Top.Hoodie, "#FF6B6B", "#FFFFFF", Motif.None, Emblem.Bolt, Bottom.Joggers, "#2B2D42", Shoe.HighTops, "#FFC93C");

// ---- Coiffures (même peau, même couleur) et accessoires
foreach (HairStyle s in Enum.GetValues(typeof(HairStyle)))
    Head("ch_" + s, S4, s, Teal, Accessory.None, Expression.Happy);
foreach (var a in new[] { Accessory.Beanie, Accessory.CatEars, Accessory.Crown, Accessory.Sunglasses, Accessory.Cap, Accessory.Glasses, Accessory.Viking, Accessory.Flower, Accessory.Astronaut })
    Head("acc_" + a, S4, HairStyle.Swoosh, Teal, a, Expression.Happy);

// ---- Hauts (mêmes couleurs que Mon Basile)
foreach (Top t in Enum.GetValues(typeof(Top)))
    Body("haut_" + t, S4, t, "#FF6B6B", "#FFFFFF", Motif.None, Emblem.Bolt, Bottom.Joggers, "#2B2D42", Shoe.HighTops, "#FFC93C");
Body("haut_Hoodie_Stars", S4, Top.Hoodie, "#FF6B6B", "#FFFFFF", Motif.Stars, Emblem.Bolt, Bottom.Joggers, "#2B2D42", Shoe.HighTops, "#FFC93C");

// ---- D'autres joueurs (écran « Nouvelle saison »)
Head("v1", S1, HairStyle.Curly, Red, Accessory.Glasses, Expression.Grin);
Body("v1", S1, Top.Jersey, Blue, "#FFFFFF", Motif.Stripes, Emblem.Star, Bottom.Shorts, "#2B2D42", Shoe.Sneakers, "#FFFFFF");
Head("v2", S5, HairStyle.Afro, Black, Accessory.Headband, Expression.Happy);
Body("v2", S5, Top.Tank, "#06D6A0", "#FFFFFF", Motif.None, Emblem.Heart, Bottom.Shorts, "#2B2D42", Shoe.HighTops, Pink);
Head("v3", S6, HairStyle.Pigtails, Pink, Accessory.Bow, Expression.Wink, true);
Body("v3", S6, Top.Sweater, "#9B5DE5", "#FFC93C", Motif.Dots, Emblem.None, Bottom.Jeans, "#3A5A8C", Shoe.Sneakers, "#FFFFFF");
Head("v4", S2, HairStyle.Mohawk, Blue, Accessory.Sunglasses, Expression.Smirk);
Body("v4", S2, Top.Jacket, "#2B2D42", "#FFC93C", Motif.None, Emblem.Star, Bottom.Trousers, "#6C757D", Shoe.Boots, "#6B3E26");
Console.WriteLine("ok");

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
