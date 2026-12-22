using System;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using Bascule.Core;

// Bande-annonce : personnages et sons.
//   dotnet run --project Tools/Trailer/Export -c Release -- <dossier de sortie> Tools/Trailer/tenues.txt [pixels par unité]
// tenues.txt : une ligne par personnage, « nom;emote;visage;images;images par seconde;champ=valeur,champ=valeur… »
// (champs de AvatarState ; visage vide : celui de l'emote). Plusieurs images : l'emote animée (respiration, gestes).
// Emote « Walk » : la marche vue de face, un cycle complet sur le nombre d'images demandé (classe Walker).
// Emote « Head » : la tête seule, tournée de trois quarts vers la droite (pour les personnages vus de profil).
// Emote « Balance » : la pose du jeu, planche sur les bras ; l'image i penche de (i - (images - 1) / 2) degrés. Le corps
// va dans <nom>_NNN.png et les mains dans <nom>_mains_NNN.png : le montage glisse la planche et les poids entre les deux.
string outDir = args[0];
float unit = args.Length > 2 ? float.Parse(args[2], CultureInfo.InvariantCulture) : 180f;
Directory.CreateDirectory(Path.Combine(outDir, "fig"));
Directory.CreateDirectory(Path.Combine(outDir, "son"));
var jobs = new System.Collections.Generic.List<(string name, HeadDef head, EmotePose pose, Expression face, int index, float time, int kind)>();
foreach (var raw in File.ReadAllLines(args[1]))
{
    var line = raw.Trim();
    if (line.Length == 0 || line.StartsWith("#")) continue;
    var f = line.Split(';');
    var a = new AvatarState();
    foreach (var kv in f[5].Split(',', StringSplitOptions.RemoveEmptyEntries))
    {
        var p = kv.Split('=');
        var field = typeof(AvatarState).GetField(p[0].Trim()) ?? throw new Exception("champ inconnu : " + p[0]);
        field.SetValue(a, int.Parse(p[1]));
    }
    bool walk = f[1].Trim() == "Walk", balance = f[1].Trim() == "Balance", headOnly = f[1].Trim() == "Head";
    var pose = walk || balance || headOnly ? EmotePose.Standing : (EmotePose)Enum.Parse(typeof(EmotePose), f[1].Trim());
    var face = f[2].Trim().Length > 0 ? (Expression)Enum.Parse(typeof(Expression), f[2].Trim()) : walk ? Expression.Grin : MascotArtist.EmoteFace(pose);
    int frames = int.Parse(f[3]); float fps = float.Parse(f[4], CultureInfo.InvariantCulture);
    var head = AvatarCatalog.ToHead(a);
    for (int i = 0; i < frames; i++) jobs.Add((f[0].Trim(), head, pose, face, i, balance ? i - (frames - 1) / 2f : walk ? (float)(i * 2 * Math.PI / frames) : i / fps, headOnly ? 3 : balance ? 2 : walk ? 1 : 0));
}
var sw = System.Diagnostics.Stopwatch.StartNew();
System.Threading.Tasks.Parallel.ForEach(jobs, new System.Threading.Tasks.ParallelOptions { MaxDegreeOfParallelism = 4 }, j =>
{
    string file = Path.Combine(outDir, "fig", $"{j.name}_{j.index:000}.png");
    if (j.kind == 2)
    {
        Png.Save(Balancer.Draw(j.head, j.time, unit, false), file);
        Png.Save(Balancer.Draw(j.head, j.time, unit, true), Path.Combine(outDir, "fig", $"{j.name}_mains_{j.index:000}.png"));
    }
    else if (j.kind == 3) Png.Save(Turned.Draw(j.head, (int)Math.Round(unit * MascotRig.HeadSize), j.face), file);
    else Png.Save(j.kind == 1 ? Walker.Draw(j.head, j.time, unit, j.face) : MascotArtist.Standing(j.head, j.pose, unit, j.face, j.time), file);
});
Console.WriteLine($"{jobs.Count} image(s) en {sw.ElapsedMilliseconds / 1000f:0.0} s");
File.WriteAllText(Path.Combine(outDir, "fig", "taille.txt"), string.Format(CultureInfo.InvariantCulture, "{0} {1} {2} {3}", unit, MascotArtist.StandingWidth, MascotArtist.StandingHeight, MascotArtist.StandingGround));

// Sons : la musique du jeu (deux couches à 96 battements par minute) et les bruitages, un fichier chacun.
string S(string n) => Path.Combine(outDir, "son", n + ".wav");
Wav.Save(S("musique_douce"), Music.CalmLoop(), Music.SampleRate);
Wav.Save(S("musique_tendue"), Music.TenseLoop(), Music.SampleRate);
foreach (var v in new[] { 8, 64 }) Wav.Save(S("choc" + v), Synth.Thud(v), Synth.SampleRate);
foreach (var v in WeightCatalog.Values) if (v > 1) Wav.Save(S("pop" + v), Synth.Pop(v), Synth.SampleRate);
for (int c = 1; c <= 6; c++) Wav.Save(S("carillon" + c), Synth.Chime(c), Synth.SampleRate);
Wav.Save(S("ouf"), Synth.Phew(), Synth.SampleRate); Wav.Save(S("leve"), Synth.Lift(), Synth.SampleRate);
Wav.Save(S("clic"), Synth.Click(), Synth.SampleRate); Wav.Save(S("ouvre"), Synth.UiOpen(), Synth.SampleRate);
Wav.Save(S("achat"), Synth.UiBuy(), Synth.SampleRate); Wav.Save(S("porte"), Synth.UiEquip(), Synth.SampleRate);
Wav.Save(S("vent"), Synth.Wind(), Synth.SampleRate);
Console.WriteLine($"Sons exportés ({Music.Bpm} bpm, boucle de {Music.LoopSeconds:0.0} s)");

/// <summary>
/// La marche, vue de face : un pied se lève pendant que le corps passe sur l'autre jambe, les bras se balancent à
/// l'opposé, la tête penche un peu. Même ordre des calques que MascotArtist.Standing (traits d'un groupe sous ses pièces).
/// </summary>
static class Walker
{
    public static Raster Draw(HeadDef head, float phase, float unit, Expression face)
    {
        const float RestArm = 0.69f, RestLeg = 0.905f, AnkleX = 0.36f;
        float SW = MascotArtist.StandingWidth, SG = MascotArtist.StandingGround;
        var parts = MascotArtist.BuildGame(head.BodyKey);
        var img = new Raster((int)(SW * unit), (int)(MascotArtist.StandingHeight * unit));
        Part G(string k) => parts.TryGetValue(k, out var p) ? p : null;
        float Ang(float x0, float y0, float x1, float y1) => (float)(Math.Atan2(y1 - y0, x1 - x0) * 180.0 / Math.PI);
        void Put(Part p, float wx, float wy, float angle, bool flipY = false, bool flipX = false, float len = 1f)
        {
            if (p == null || p.Image == null) return;
            var src = p.Image;
            float px = p.PivotX, py = p.PivotY;
            if (len != 1f) { src = src.Resized(Math.Max(1, (int)Math.Round(src.Width * len)), src.Height); px *= len; }
            if (flipY) { src = src.FlippedY(); py = src.Height - py; }
            if (flipX) { src = src.FlippedX(); px = src.Width - px; }
            img.CompositeTransformed(src, px, py, (wx + SW * 0.5f) * unit, (wy + SG) * unit, angle, unit / p.PixelsPerUnit);
        }
        float s = (float)Math.Sin(phase);
        float sway = 0.07f * s;                                          // le corps passe sur la jambe d'appui
        float lift = -0.07f + 0.06f * (float)Math.Abs(Math.Cos(phase));   // et monte entre deux pas
        var hipX = new float[2]; var ankX = new float[2]; var ankY = new float[2]; var kneeX = new float[2]; var kneeY = new float[2];
        for (int i = 0; i < 2; i++)
        {
            int side = i == 0 ? -1 : 1;
            float step = Math.Max(0f, side * -s);                        // le pied opposé à l'appui se lève
            hipX[i] = side * MascotRig.HipX + sway;
            ankX[i] = side * AnkleX + sway * 0.3f; ankY[i] = MascotRig.AnkleY + 0.32f * step;
            MascotRig.TwoBone(hipX[i], MascotRig.HipY + lift, ankX[i], ankY[i], MascotRig.Thigh * RestLeg, MascotRig.Shin * RestLeg, side, out kneeX[i], out kneeY[i]);
        }
        void Legs(string part, string suffix)
        {
            for (int i = 0; i < 2; i++)
            {
                float hy = MascotRig.HipY + lift;
                if (part == "thigh") Put(G(part + suffix), hipX[i], hy, Ang(hipX[i], hy, kneeX[i], kneeY[i]), flipY: i == 0, len: RestLeg);
                else if (part == "shin") Put(G(part + suffix), kneeX[i], kneeY[i], Ang(kneeX[i], kneeY[i], ankX[i], ankY[i]), flipY: i == 0, len: RestLeg);
                else Put(G(part + suffix), ankX[i], ankY[i], 0f, flipX: i == 0);
            }
        }
        void Shorts(string suffix) => Put(G("shorts" + suffix), sway, MascotRig.ShortsY + lift * 0.8f, 0f);
        var sX = new float[2]; var sY = new float[2]; var eX = new float[2]; var eY = new float[2]; var hX = new float[2]; var hY = new float[2];
        for (int i = 0; i < 2; i++)
        {
            int side = i == 0 ? -1 : 1;
            sX[i] = side * MascotRig.ShoulderX + sway; sY[i] = MascotRig.ShoulderY + lift;
            float swing = Math.Max(0f, side * s);                        // le bras avance avec la jambe opposée
            hX[i] = sX[i] + side * (0.1f + 0.12f * swing); hY[i] = sY[i] - 1.52f + 0.36f * swing;
            MascotRig.TwoBone(sX[i], sY[i], hX[i], hY[i], MascotRig.UpperArm * RestArm, MascotRig.Forearm * RestArm, 1f, out float ax, out float ay);
            MascotRig.TwoBone(sX[i], sY[i], hX[i], hY[i], MascotRig.UpperArm * RestArm, MascotRig.Forearm * RestArm, -1f, out float bx, out float by);
            bool pickA = ax * side > bx * side;
            eX[i] = pickA ? ax : bx; eY[i] = pickA ? ay : by;
        }
        void Arms(string part, string suffix)
        {
            for (int i = 0; i < 2; i++)
            {
                if (part == "upperArm") Put(G(part + suffix), sX[i], sY[i], Ang(sX[i], sY[i], eX[i], eY[i]), flipY: i == 0, len: RestArm);
                else if (part == "forearm") Put(G(part + suffix), eX[i], eY[i], Ang(eX[i], eY[i], hX[i], hY[i]), len: RestArm);
                else Put(G("hand" + suffix), hX[i], hY[i], Ang(eX[i], eY[i], hX[i], hY[i]) + 90f, flipX: i == 0);
            }
        }
        string L = MascotArtist.LineSuffix, T = MascotArtist.TrimSuffix;
        Legs("thigh", L); Legs("shin", L); Legs("shoe", L); Shorts(L);
        if (MascotArtist.LongLegs(head.BodyKey)) { Legs("shoe", ""); Shorts(""); Legs("thigh", ""); Legs("shin", ""); }
        else { Legs("thigh", ""); Legs("shin", ""); Legs("shoe", ""); Shorts(""); }
        Legs("thigh", T); Legs("shin", T);
        Put(G("torso" + L), sway, MascotRig.TorsoY + lift, 0f);
        Arms("upperArm", L);
        Put(G("torso"), sway, MascotRig.TorsoY + lift, 0f);
        const int headPx = 384;
        var headImg = HeadArtist.Portrait(head, headPx, face);
        img.CompositeTransformed(headImg, headPx * 0.5f, headPx * 0.5f, (SW * 0.5f + sway * 1.3f) * unit, (MascotRig.HeadY + lift + SG) * unit, -4.5f * s, unit * MascotRig.HeadSize / headPx);
        Arms("forearm", L);
        Arms("upperArm", ""); Arms("forearm", "");
        Arms("hand", L); Arms("hand", "");
        return img;
    }
}

/// <summary>
/// La pose du jeu : jambes fléchies, bras levés, les mains tiennent la planche qui penche de « angle » degrés (même
/// calcul que MascotView). Le visage suit l'effort. handsOnly : seulement les mains, à poser par-dessus la planche.
/// </summary>
static class Balancer
{
    public const float Drop = 0.1f;
    public static Raster Draw(HeadDef head, float angle, float unit, bool handsOnly)
    {
        float SW = MascotArtist.StandingWidth, SG = MascotArtist.StandingGround;
        var parts = MascotArtist.BuildGame(head.BodyKey);
        var img = new Raster((int)(SW * unit), (int)(MascotArtist.StandingHeight * unit));
        Part G(string k) => parts.TryGetValue(k, out var p) ? p : null;
        float Ang(float x0, float y0, float x1, float y1) => (float)(Math.Atan2(y1 - y0, x1 - x0) * 180.0 / Math.PI);
        void Put(Part p, float wx, float wy, float a, bool flipY = false, bool flipX = false)
        {
            if (p == null || p.Image == null) return;
            var src = p.Image;
            float px = p.PivotX, py = p.PivotY;
            if (flipY) { src = src.FlippedY(); py = src.Height - py; }
            if (flipX) { src = src.FlippedX(); px = src.Width - px; }
            img.CompositeTransformed(src, px, py, (wx + SW * 0.5f) * unit, (wy + SG) * unit, a, unit / p.PixelsPerUnit);
        }
        float lean = angle * 0.004f;                                   // le corps part un peu du côté qui descend
        float drop = Drop + Math.Abs(angle) * 0.004f;
        double rad = -angle * Math.PI / 180.0;
        float alX = (float)Math.Cos(rad), alY = (float)Math.Sin(rad);
        float pivX = 0f, pivY = MascotRig.PivotHeight - Drop;
        var sX = new float[2]; var sY = new float[2]; var eX = new float[2]; var eY = new float[2]; var hX = new float[2]; var hY = new float[2];
        for (int i = 0; i < 2; i++)
        {
            int side = i == 0 ? -1 : 1;
            sX[i] = side * MascotRig.ShoulderX + lean; sY[i] = MascotRig.ShoulderY - drop;
            hX[i] = pivX + alX * side * MascotRig.HandReach + alY * MascotRig.HandBelow;
            hY[i] = pivY + alY * side * MascotRig.HandReach - alX * MascotRig.HandBelow;
            MascotRig.TwoBone(sX[i], sY[i], hX[i], hY[i], MascotRig.UpperArm, MascotRig.Forearm, side > 0 ? -1f : 1f, out eX[i], out eY[i]);
        }
        void Arms(string part, string suffix)
        {
            for (int i = 0; i < 2; i++)
            {
                if (part == "upperArm") Put(G(part + suffix), sX[i], sY[i], Ang(sX[i], sY[i], eX[i], eY[i]), flipY: i == 0);
                else if (part == "forearm") Put(G(part + suffix), eX[i], eY[i], Ang(eX[i], eY[i], hX[i], hY[i]));
                else Put(G("hand" + suffix), hX[i], hY[i], -angle, flipX: i == 0);
            }
        }
        string L = MascotArtist.LineSuffix, T = MascotArtist.TrimSuffix;
        if (handsOnly) { Arms("hand", L); Arms("hand", ""); return img; }
        var kneeX = new float[2]; var kneeY = new float[2];
        for (int i = 0; i < 2; i++)
        {
            int side = i == 0 ? -1 : 1;
            MascotRig.TwoBone(side * MascotRig.HipX + lean, MascotRig.HipY - drop, side * MascotRig.AnkleX, MascotRig.AnkleY, MascotRig.Thigh, MascotRig.Shin, side, out kneeX[i], out kneeY[i]);
        }
        void Legs(string part, string suffix)
        {
            for (int i = 0; i < 2; i++)
            {
                int side = i == 0 ? -1 : 1;
                float hx = side * MascotRig.HipX + lean, hy = MascotRig.HipY - drop, ax = side * MascotRig.AnkleX, ay = MascotRig.AnkleY;
                if (part == "thigh") Put(G(part + suffix), hx, hy, Ang(hx, hy, kneeX[i], kneeY[i]), flipY: i == 0);
                else if (part == "shin") Put(G(part + suffix), kneeX[i], kneeY[i], Ang(kneeX[i], kneeY[i], ax, ay), flipY: i == 0);
                else Put(G(part + suffix), ax, ay, 0f, flipX: i == 0);
            }
        }
        void Shorts(string suffix) => Put(G("shorts" + suffix), lean, MascotRig.ShortsY - drop, 0f);
        Legs("thigh", L); Legs("shin", L); Legs("shoe", L); Shorts(L);
        if (MascotArtist.LongLegs(head.BodyKey)) { Legs("shoe", ""); Shorts(""); Legs("thigh", ""); Legs("shin", ""); }
        else { Legs("thigh", ""); Legs("shin", ""); Legs("shoe", ""); Shorts(""); }
        Legs("thigh", T); Legs("shin", T);
        Put(G("torso" + L), lean, MascotRig.TorsoY - drop, 0f);
        Arms("upperArm", L);
        Put(G("torso"), lean, MascotRig.TorsoY - drop, 0f);
        float a = Math.Abs(angle);
        var face = a < 4f ? Expression.Grin : a < 8f ? Expression.Effort : a < 13f ? Expression.Tense : Expression.Grimace;
        const int headPx = 384;
        var headImg = HeadArtist.Portrait(head, headPx, face);
        img.CompositeTransformed(headImg, headPx * 0.5f, headPx * 0.5f, (SW * 0.5f + lean) * unit, (MascotRig.HeadY - drop + SG) * unit, Math.Max(-6f, Math.Min(6f, angle * 0.15f)), unit * MascotRig.HeadSize / headPx);
        Arms("forearm", L);
        Arms("upperArm", ""); Arms("forearm", "");
        return img;
    }
}

/// <summary>
/// La tête tournée de trois quarts vers la droite : les calques du jeu (fond, visage, cheveux, sourcils, accessoires),
/// le visage et ce qu'il porte décalés du côté où le personnage regarde.
/// </summary>
static class Turned
{
    public static Raster Draw(HeadDef h, int n, Expression e)
    {
        var img = HeadArtist.Back(h, n);
        float c = n * 0.5f, dx = n * 0.085f;
        void Add(Raster layer, float shift) => img.CompositeTransformed(layer, c, c, c + shift, c, 0f, 1f);
        Add(HeadArtist.Face(e, n, h.Look), dx);
        if (h.Look == null) { Add(HeadArtist.Front(h, n), dx * 0.4f); return img; }
        Add(HeadArtist.Front(h, n, 1), dx * 0.2f);
        Add(HeadArtist.Brows(e, n, h.Look), dx);
        Add(HeadArtist.Front(h, n, 2), dx * 0.75f);
        return img;
    }
}

static class Wav
{
    public static void Save(string path, float[] data, int rate)
    {
        using var w = new BinaryWriter(File.Create(path));
        int bytes = data.Length * 2;
        w.Write(System.Text.Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + bytes); w.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));
        w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(rate); w.Write(rate * 2); w.Write((short)2); w.Write((short)16);
        w.Write(System.Text.Encoding.ASCII.GetBytes("data")); w.Write(bytes);
        foreach (var v in data) w.Write((short)(Math.Max(-1f, Math.Min(1f, v)) * 32767));
    }
}

static class Png
{
    public static void Save(Raster r, string path)
    {
        var raw = new byte[(r.Width * 4 + 1) * r.Height];
        int k = 0;
        for (int y = r.Height - 1; y >= 0; y--)
        {
            raw[k++] = 0;
            for (int x = 0; x < r.Width; x++) { var p = r.Get(x, y); raw[k++] = p.r; raw[k++] = p.g; raw[k++] = p.b; raw[k++] = p.a; }
        }
        using var fs = File.Create(path);
        fs.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });
        var ihdr = new byte[13];
        BE(ihdr, 0, r.Width); BE(ihdr, 4, r.Height); ihdr[8] = 8; ihdr[9] = 6;
        Chunk(fs, "IHDR", ihdr);
        using (var ms = new MemoryStream())
        {
            using (var z = new ZLibStream(ms, CompressionLevel.Fastest, true)) z.Write(raw);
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
        var crc = new byte[4]; BE(crc, 0, (int)Crc(t, data)); s.Write(crc);
    }
    static uint Crc(byte[] a, byte[] b)
    {
        uint c = 0xFFFFFFFF;
        foreach (var arr in new[] { a, b })
            foreach (var x in arr) { c ^= x; for (int i = 0; i < 8; i++) c = (c & 1) != 0 ? (c >> 1) ^ 0xEDB88320 : c >> 1; }
        return ~c;
    }
}
