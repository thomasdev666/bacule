using System; using System.IO; using System.IO.Compression; using System.Linq; using System.Collections.Generic; using System.Threading.Tasks; using Bascule.Core;
string outDir = args[0]; Directory.CreateDirectory(outDir);
int N = args.Length > 1 ? int.Parse(args[1]) : 256; string only = args.Length > 2 ? args[2] : "";
HeadDef Base() => new HeadDef { Id = 1, Skin = "#F1C27D", Hair = HairStyle.Short, HairColor = "#6B3E26", Expression = Expression.Grin, Look = new FaceLook() };
var jobs = new List<(string name, Func<Raster> draw)>();
void Add(string name, Action<HeadDef> edit, Expression e = Expression.Grin) => jobs.Add((name, () => { var h = Base(); edit(h); if (h.Look != null) { h.Look.HiddenBrow = HeadArtist.CoveredBrow(h.Hair); h.Look.Beard = h.Beard; } return HeadArtist.Portrait(h, N, e); }));
FaceLook L(Action<FaceLook> f) { var l = new FaceLook(); f(l); return l; }
foreach (Expression x in Enum.GetValues(typeof(Expression))) { var v = x; Add("xexpr_" + (int)v + "_" + v, h => { h.Hair = (int)v % 2 == 0 ? HairStyle.Short : HairStyle.Bangs; h.Look = L(l => { l.Brows = (int)v % 3 == 0 ? BrowShape.Normal : (int)v % 3 == 1 ? BrowShape.Thick : BrowShape.Arched; }); }, v); }
// Contrôle : les gouttes de sueur avec chaque coiffure et chaque forme de visage.
foreach (HairStyle s in Enum.GetValues(typeof(HairStyle))) { var v = s; Add("xsueur_" + ((int)v).ToString("00") + "_" + v, h => { h.Hair = v; h.Shape = (FaceShape)((int)v % 5); }, (int)v % 3 == 0 ? Expression.Effort : (int)v % 3 == 1 ? Expression.Grimace : Expression.Tense); }
foreach (FaceShape s in Enum.GetValues(typeof(FaceShape))) { var v = s; Add("1forme_" + (int)v + "_" + v, h => { h.Shape = v; h.Hair = HairStyle.None; }); }
foreach (NoseShape s in Enum.GetValues(typeof(NoseShape))) { var v = s; Add("2nez_" + (int)v + "_" + v, h => h.Nose = v); }
foreach (EyeShape s in Enum.GetValues(typeof(EyeShape))) { var v = s; Add("3yeux_" + (int)v + "_" + v, h => h.Look = L(l => { l.Eyes = v; l.EyeColor = "#3A86FF"; })); }
foreach (EyeShape s in Enum.GetValues(typeof(EyeShape))) { var v = s; Add("3yeuy_" + (int)v + "_" + v + "_tense", h => h.Look = L(l => { l.Eyes = v; l.EyeColor = "#2E9E5B"; }), (int)v % 2 == 0 ? Expression.Tense : Expression.Sleepy); }
foreach (BrowShape s in Enum.GetValues(typeof(BrowShape))) { var v = s; Add("4sourcils_" + (int)v + "_" + v, h => h.Look = L(l => l.Brows = v)); }
foreach (MouthShape s in Enum.GetValues(typeof(MouthShape))) { var v = s; Add("5bouche_" + (int)v + "_" + v, h => h.Look = L(l => l.Mouth = v)); }
foreach (MouthShape s in Enum.GetValues(typeof(MouthShape))) { var v = s; Add("5bouchf_" + (int)v + "_" + v + "_grim", h => h.Look = L(l => { l.Mouth = v; l.LipColor = "#D7263D"; }), (int)v % 2 == 0 ? Expression.Grimace : Expression.Smirk); }
foreach (Accessory a in Enum.GetValues(typeof(Accessory)))
{
    var v = a; if (v == Accessory.None) continue;
    var slot = Accessories.SlotOf(v);
    if (slot == AccessorySlot.Beard) { Add("6barbe_" + v, h => { h.Beard = v; h.Shape = (int)v % 2 == 0 ? FaceShape.Square : FaceShape.Round; });
        Add("6barbf_" + v, h => { h.Beard = v; h.HairColor = (int)v % 3 == 0 ? "#1B1B24" : (int)v % 3 == 1 ? "#C8551E" : "#E9E4DA"; h.Hair = HairStyle.Quiff; h.Skin = (int)v % 2 == 0 ? "#C68642" : "#FFD9B3"; h.Shape = (int)v % 2 == 0 ? FaceShape.Oval : FaceShape.Chubby; }, Expression.Grin); }
    else if (slot == AccessorySlot.Eyewear) Add("7lunettes_" + v, h => h.Eyewear = v);
    else if (slot == AccessorySlot.Mark) Add("8detail_" + v, h => { h.Mark = v; h.Hair = HairStyle.Buzz; });
    else if ((int)v >= (int)Accessory.Beret) Add("9chapeau_" + v, h => h.Accessory = v);
}
// Verres opaques × formes d'yeux × expressions : aucun morceau d'œil ne doit dépasser (images 7opaque_, mesure « couverture »).
var opaques = new[] { Accessory.Sunglasses, Accessory.Aviators, Accessory.HeartGlasses, Accessory.StarGlasses, Accessory.Glasses3D, Accessory.SkiGoggles, Accessory.Visor, Accessory.EyePatch, Accessory.NeonShades, Accessory.Pixel };
foreach (var v0 in opaques) foreach (EyeShape s0 in Enum.GetValues(typeof(EyeShape))) foreach (var x0 in new[] { Expression.Calm, Expression.Surprised, Expression.Tense })
{ var v = v0; var s = s0; var x = x0; Add("7opaque_" + v + "_" + (int)s + s + "_" + x, h => { h.Eyewear = v; h.Hair = (int)s % 2 == 0 ? HairStyle.None : HairStyle.Short; h.Look = L(l => l.Eyes = s); }, x); }
// Lunettes sur plusieurs coiffures : branches, sangles et chaînette rejoignent la tête ou passent sous les mèches.
foreach (Accessory a in Enum.GetValues(typeof(Accessory))) if (a != Accessory.None && Accessories.SlotOf(a) == AccessorySlot.Eyewear)
    foreach (var hs0 in new[] { HairStyle.None, HairStyle.Afro, HairStyle.Bob, HairStyle.Long, HairStyle.Curly })
    { var v = a; var hs = hs0; Add("7coiffe_" + v + "_" + hs, h => { h.Eyewear = v; h.Hair = hs; h.Skin = hs == HairStyle.Afro ? "#8D5524" : "#FFD9B3"; h.HairColor = hs == HairStyle.Afro ? "#1B1B24" : "#C8551E"; h.Shape = hs == HairStyle.Bob ? FaceShape.Oval : FaceShape.Round; }, Expression.Calm); }
if (only == "enveloppe")
{
    // Étendue des yeux (côté droit), toutes formes et expressions confondues : sert à dimensionner les verres opaques.
    HeadArtist.Geometry(N, out float cx, out float cy, out float r);
    var lo = new float[30]; var hi = new float[30];
    for (int i = 0; i < 30; i++) { lo[i] = 9; hi[i] = -9; }
    foreach (EyeShape s in Enum.GetValues(typeof(EyeShape))) foreach (Expression x in Enum.GetValues(typeof(Expression)))
    {
        if (x == Expression.Grimace || x == Expression.Effort) continue;
        var eyes = HeadArtist.Face(x, N, L(l => l.Eyes = s));
        for (int py = 0; py < N; py++) for (int px = 0; px < N; px++)
        {
            float ux = (px + 0.5f - cx) / r, uy = (py + 0.5f - cy) / r - 0.12f;
            if (ux < 0 || ux > 0.95f || uy < -0.5f || uy > 0.55f || (x == Expression.Surprised ? ux < 0.2f && uy < -0.3f : uy < -0.26f)) continue;
            var p = eyes.Get(px, py); if (p.a < 128 || (p.b > 150 && p.b > p.r + 40)) continue;
            int i = (int)((uy + 0.6f) / 0.04f); if (ux < lo[i]) lo[i] = ux; if (ux > hi[i]) hi[i] = ux;
        }
    }
    for (int i = 29; i >= 0; i--) if (hi[i] > -9) Console.WriteLine($"uy {i * 0.04f - 0.6f:0.00}..{i * 0.04f - 0.56f:0.00} : ux {lo[i]:0.00} à {hi[i]:0.00}");
    return;
}
if (only == "couverture")
{
    // Pixels de l'œil (calque du visage) qui restent visibles autour ou à travers les verres opaques.
    foreach (var v in opaques) foreach (EyeShape s in Enum.GetValues(typeof(EyeShape))) foreach (Expression x in Enum.GetValues(typeof(Expression)))
    {
        if (x == Expression.Grimace || x == Expression.Effort) continue; // yeux fermés : seules les dents et la veine dépasseraient
        var h = Base(); h.Eyewear = v; h.Hair = HairStyle.None; h.Look = L(l => l.Eyes = s);
        var eyes = HeadArtist.Face(x, N, h.Look); var acc = HeadArtist.Front(h, N, 2);
        HeadArtist.Geometry(N, out float cx, out float cy, out float r);
        int bad = 0; float x0 = 9, x1 = -9, y0 = 9, y1 = -9;
        for (int py = 0; py < N; py++) for (int px = 0; px < N; px++)
        {
            float ux = (px + 0.5f - cx) / r, uy = (py + 0.5f - cy) / r - 0.12f;
            if (Math.Abs(ux) > 0.86f || uy < -0.41f || uy > 0.5f || (v == Accessory.EyePatch && ux < 0)) continue;
            var p = eyes.Get(px, py); bool drop = p.b > 150 && p.b > p.r + 40; // les gouttes et larmes ont le droit de dépasser
            bool eye = p.a > 200 && !drop && !(uy < -0.38f && Math.Abs(ux) < 0.5f && x != Expression.Surprised) && !(uy < -0.3f && Math.Abs(ux) < 0.16f);
            if (eye && acc.Get(px, py).a < 200) { bad++; x0 = Math.Min(x0, ux); x1 = Math.Max(x1, ux); y0 = Math.Min(y0, uy); y1 = Math.Max(y1, uy); }
        }
        if (bad > 0) Console.WriteLine($"{v} {s} {x} : {bad} pixels, x {x0:0.00} à {x1:0.00}, y {y0:0.00} à {y1:0.00}");
    }
    Console.WriteLine("couverture vérifiée"); return;
}
foreach (var v0 in new[] { Accessory.Cap, Accessory.Beanie, Accessory.Headband, Accessory.Bow, Accessory.PartyHat, Accessory.Pirate, Accessory.Wizard, Accessory.Headphones, Accessory.TopHat, Accessory.Beret, Accessory.Cowboy, Accessory.BucketHat, Accessory.Bandana, Accessory.BackCap, Accessory.StrawHat, Accessory.Tiara, Accessory.DragonHood, Accessory.Ninja, Accessory.Jester })
{ var v = v0; Add("9teinte_" + v, h => { h.Accessory = v; h.HatColor = "#7B2CBF"; }); }
foreach (HairStyle s in Enum.GetValues(typeof(HairStyle))) { var v = s; Add("0coiffure_" + ((int)v).ToString("00") + "_" + v, h => { h.Hair = v; h.HairColor = (int)v % 3 == 0 ? "#1B1B24" : (int)v % 3 == 1 ? "#C8551E" : "#F4C430"; h.Shape = (int)v % 2 == 0 ? FaceShape.Oval : FaceShape.Round; }); }
// Coiffures : en brun sur le visage de départ (les sourcils restent-ils lisibles ?), en noir sur peau foncée, en clair et en couleur vive.
foreach (HairStyle s in Enum.GetValues(typeof(HairStyle))) { var v = s; string id = ((int)v).ToString("00") + "_" + v;
  Add("0coifbrun_" + id, h => { h.Hair = v; }, Expression.Calm);
  Add("0coifnoir_" + id, h => { h.Hair = v; h.HairColor = "#1B1B24"; h.Skin = "#8D5524"; h.Shape = FaceShape.Square; h.Look = L(l => { l.Brows = BrowShape.Thick; l.BrowColor = "#1B1B24"; }); }, Expression.Happy);
  Add("0coifclair_" + id, h => { h.Hair = v; h.HairColor = (int)v % 2 == 0 ? "#F2EAD8" : "#F25CA2"; h.Skin = "#FFD9B3"; h.Shape = FaceShape.Heart; h.Look = L(l => { l.Eyes = EyeShape.Big; l.Brows = BrowShape.Arched; }); }, Expression.Surprised); }
// Anciennes têtes du catalogue (elles portent les mêmes coiffures, sourcils dans le calque du visage).
foreach (var head in HeadCatalog.All) { var hd = head; jobs.Add(("K" + hd.Id.ToString("000") + "_" + hd.Hair + "_" + hd.Accessory, () => HeadArtist.Portrait(hd, N))); }
// Contrôle : chaque barbe avec toutes les bouches, toutes les expressions, tous les nez et toutes les formes de visage.
foreach (var v0 in new[] { Accessory.Mustache, Accessory.ThinMustache, Accessory.Handlebar, Accessory.Goatee, Accessory.FullBeard, Accessory.LongBeard, Accessory.Sideburns, Accessory.SoulPatch, Accessory.Stubble, Accessory.ChinStrap })
{
    var v = v0;
    foreach (MouthShape m0 in Enum.GetValues(typeof(MouthShape))) { var m = m0;
        Add("6mb_" + v + "_" + (int)m + "_" + m, h => { h.Beard = v; h.Look.Mouth = m; });
        Add("6mg_" + v + "_" + (int)m + "_" + m + "_grim", h => { h.Beard = v; h.Look.Mouth = m; h.Look.LipColor = "#D7263D"; }, Expression.Grimace); }
    foreach (Expression e0 in Enum.GetValues(typeof(Expression))) { var x = e0; Add("6me_" + v + "_" + ((int)x).ToString("00") + "_" + x, h => { h.Beard = v; h.HairColor = "#C8551E"; h.Skin = "#FFD9B3"; }, x); }
    foreach (NoseShape n0 in Enum.GetValues(typeof(NoseShape))) { var ns = n0; Add("6mn_" + v + "_" + (int)ns + "_" + ns, h => { h.Beard = v; h.Nose = ns; h.HairColor = "#1B1B24"; }, Expression.Calm); }
    foreach (FaceShape f0 in Enum.GetValues(typeof(FaceShape))) { var fs = f0; Add("6mf_" + v + "_" + (int)fs + "_" + fs, h => { h.Beard = v; h.Shape = fs; h.Hair = HairStyle.None; h.HairColor = "#E9E4DA"; }, Expression.Happy); }
}
// Anciennes têtes à moustache (visage commun, sans FaceLook).
foreach (var old in HeadCatalog.All.Where(x => x.Accessory == Accessory.Mustache || x.Accessory == Accessory.ThinMustache)) { var o = old; jobs.Add(("6mo_" + o.Id + "_" + o.NameFr, () => HeadArtist.Portrait(o, N))); jobs.Add(("6mo_" + o.Id + "_" + o.NameFr + "_grin", () => HeadArtist.Portrait(o, N, Expression.Grin))); }
// Mélanges
Add("zmix_1", h => { h.Skin = "#8D5524"; h.Hair = HairStyle.Dreads; h.HairColor = "#1B1B24"; h.Beard = Accessory.Goatee; h.Eyewear = Accessory.RoundGlasses; h.Shape = FaceShape.Oval; h.Nose = NoseShape.Wide; h.Look = L(l => { l.Eyes = EyeShape.Almond; l.Brows = BrowShape.Thick; l.BrowColor = "#1B1B24"; l.EyeColor = "#4A2C1A"; }); });
Add("zmix_2", h => { h.Skin = "#FFE7D1"; h.Hair = HairStyle.SpaceBuns; h.HairColor = "#F25CA2"; h.Mark = Accessory.Glitter; h.Shape = FaceShape.Heart; h.Nose = NoseShape.Button; h.Look = L(l => { l.Eyes = EyeShape.Sparkle; l.EyeColor = "#9B5DE5"; l.Brows = BrowShape.Thin; l.BrowColor = "#F25CA2"; l.LipColor = "#E63973"; }); });
Add("zmix_3", h => { h.Skin = "#E0AC69"; h.Hair = HairStyle.Quiff; h.HairColor = "#1B1B24"; h.Beard = Accessory.FullBeard; h.Eyewear = Accessory.Aviators; h.Shape = FaceShape.Square; h.Nose = NoseShape.Long; h.Look = L(l => { l.Brows = BrowShape.Bushy; l.BrowColor = "#1B1B24"; l.Mouth = MouthShape.GoldTooth; }); });
Add("zmix_4", h => { h.Skin = "#FFD9B3"; h.Hair = HairStyle.Bob; h.HairColor = "#C8551E"; h.Mark = Accessory.Freckles; h.Accessory = Accessory.Beret; h.Shape = FaceShape.Round; h.Nose = NoseShape.Small; h.Look = L(l => { l.Eyes = EyeShape.Lashes; l.EyeColor = "#2E9E5B"; l.Brows = BrowShape.Arched; l.BrowColor = "#C8551E"; l.LipColor = "#C9184A"; l.Mouth = MouthShape.Small; }); });
Add("zmix_5", h => { h.Skin = "#C68642"; h.Hair = HairStyle.Buzz; h.HairColor = "#1B1B24"; h.Beard = Accessory.Stubble; h.Mark = Accessory.Scar; h.Accessory = Accessory.Bandana; h.Shape = FaceShape.Chubby; h.Look = L(l => { l.Eyes = EyeShape.Dot; l.Brows = BrowShape.Slit; l.BrowColor = "#1B1B24"; l.Mouth = MouthShape.Fangs; }); });
Add("zmix_6", h => { h.Skin = "#5C3A21"; h.Hair = HairStyle.Braids; h.HairColor = "#1B1B24"; h.Eyewear = Accessory.HeartGlasses; h.Accessory = Accessory.FlowerCrown; h.Nose = NoseShape.Wide; h.Look = L(l => { l.Mouth = MouthShape.Braces; l.Brows = BrowShape.Short; l.BrowColor = "#1B1B24"; }); });
// Chapeaux sur plusieurs coiffures
var hats = new[] { Accessory.Cap, Accessory.BackCap, Accessory.Propeller, Accessory.Beanie, Accessory.Bandana, Accessory.Pirate, Accessory.SantaHat, Accessory.Beret, Accessory.BucketHat, Accessory.Cowboy, Accessory.StrawHat, Accessory.TopHat, Accessory.Wizard, Accessory.Viking, Accessory.Chef, Accessory.GradCap, Accessory.FlowerCrown, Accessory.Tiara, Accessory.BunnyEars, Accessory.BearEars };
var hairs = new[] { HairStyle.Short, HairStyle.Afro, HairStyle.Long, HairStyle.Quiff, HairStyle.Wavy, HairStyle.Spiky, HairStyle.None, HairStyle.Bob };
for (int i = 0; i < hats.Length; i++) { var v = hats[i]; var hs = hairs[i % hairs.Length]; var hs2 = hairs[(i + 3) % hairs.Length];
  Add("H" + i.ToString("00") + "a_" + v + "_" + hs, h => { h.Accessory = v; h.Hair = hs; });
  Add("H" + i.ToString("00") + "b_" + v + "_" + hs2, h => { h.Accessory = v; h.Hair = hs2; h.HairColor = "#1B1B24"; h.HatColor = Accessories.Tintable(v) ? "#2E9E5B" : null; }); }
// Pièces du passe de saison : chaque coiffe avec TOUTES les coiffures (PC_), chaque barbe (PB_) et chaque forme de visage (PV_) ;
// chaque paire de lunettes et chaque détail sur toutes les formes d'yeux et expressions (PL_), et avec les coiffes (PX_).
{
    var passHats = new[] { Accessory.Laurel, Accessory.Knight, Accessory.DragonHood, Accessory.IceCrown, Accessory.Ninja, Accessory.Jester };
    var passFace = new[] { Accessory.NeonShades, Accessory.HeroMask, Accessory.Pixel, Accessory.Lightning, Accessory.StarFreckles };
    void Wear(HeadDef h, Accessory v) { if (Accessories.SlotOf(v) == AccessorySlot.Eyewear) h.Eyewear = v; else h.Mark = v; }
    foreach (var v0 in passHats)
    {
        var v = v0;
        foreach (HairStyle s0 in Enum.GetValues(typeof(HairStyle))) { var s = s0; int c = (int)s;
            Add("PC_" + v + "_" + c.ToString("00") + "_" + s, h => { h.Accessory = v; h.Hair = s; h.HairColor = new[] { "#1B1B24", "#C8551E", "#F4C430", "#F25CA2" }[c % 4]; h.Skin = new[] { "#F1C27D", "#8D5524", "#FFD9B3" }[c % 3]; }, c % 2 == 0 ? Expression.Grin : Expression.Calm); }
        foreach (var b0 in new[] { Accessory.FullBeard, Accessory.LongBeard, Accessory.Sideburns, Accessory.Handlebar }) { var b = b0; Add("PB_" + v + "_" + b, h => { h.Accessory = v; h.Beard = b; h.HairColor = "#C8551E"; }); }
        foreach (FaceShape f0 in Enum.GetValues(typeof(FaceShape))) { var f = f0; Add("PV_" + v + "_" + f, h => { h.Accessory = v; h.Shape = f; h.Hair = (int)f % 2 == 0 ? HairStyle.None : HairStyle.Emo; h.Look = L(l => { l.Eyes = EyeShape.Big; l.Brows = BrowShape.Bushy; }); }, (int)f % 2 == 0 ? Expression.Surprised : Expression.Happy); }
        foreach (var g0 in passFace) { var g = g0; Add("PX_" + v + "_" + g, h => { h.Accessory = v; Wear(h, g); }); }
    }
    foreach (var v0 in passFace)
    {
        var v = v0;
        foreach (EyeShape s0 in Enum.GetValues(typeof(EyeShape))) foreach (var x0 in new[] { Expression.Calm, Expression.Surprised, Expression.Tense, Expression.Happy })
        { var s = s0; var x = x0; Add("PL_" + v + "_" + (int)s + s + "_" + x, h => { Wear(h, v); h.Hair = (int)s % 2 == 0 ? HairStyle.None : HairStyle.Short; h.Skin = new[] { "#F1C27D", "#8D5524", "#FFD9B3" }[(int)s % 3]; h.Look = L(l => { l.Eyes = s; l.Brows = (BrowShape)(int)s; }); }, x); }
        foreach (HairStyle s0 in Enum.GetValues(typeof(HairStyle))) { var s = s0; Add("PM_" + v + "_" + ((int)s).ToString("00") + "_" + s, h => { Wear(h, v); h.Hair = s; h.HairColor = (int)s % 2 == 0 ? "#C8551E" : "#1B1B24"; }); }
    }
}
// Pièces posées sur la tête (casque audio, bulle, couronne…) sur les coiffures volumineuses.
{ var tops = new[] { Accessory.Headphones, Accessory.Astronaut, Accessory.Crown, Accessory.PartyHat, Accessory.CatEars, Accessory.Unicorn };
  var bigs = new[] { HairStyle.Afro, HairStyle.Curly, HairStyle.SpaceBuns, HairStyle.Ponytail, HairStyle.Quiff, HairStyle.Mohawk };
  for (int i = 0; i < tops.Length; i++) for (int j = 0; j < bigs.Length; j++) { var v = tops[i]; var hs = bigs[j]; int c = j;
    Add("K" + i + j + "_" + v + "_" + hs, h => { h.Accessory = v; h.Hair = hs; h.HairColor = new[] { "#1B1B24", "#C8551E", "#F25CA2", "#6B3E26", "#F4C430", "#2E9E5B" }[c]; }); } }
// Tous les chapeaux du catalogue, portés : cheveux courts, cheveux longs, sans cheveux.
{ int wi = 0;
foreach (var item in AvatarCatalog.All)
{
    if (item.IsColor || item.Tab != AvatarTab.Accessory || item.Value == 0) continue;
    var v = (Accessory)item.Value; int k = wi++;
    Add("W" + k.ToString("00") + "a_" + v, h => { h.Accessory = v; h.Hair = HairStyle.Short; }, Expression.Calm);
    Add("W" + k.ToString("00") + "b_" + v + "_long", h => { h.Accessory = v; h.Hair = HairStyle.Wavy; h.HairColor = "#C8551E"; h.Skin = "#C68642"; }, Expression.Grin);
    Add("W" + k.ToString("00") + "c_" + v + "_chauve", h => { h.Accessory = v; h.Hair = HairStyle.None; h.Shape = FaceShape.Oval; }, Expression.Calm);
} }
foreach (var hs in new[] { HairStyle.Bob, HairStyle.Wavy, HairStyle.Quiff, HairStyle.Short, HairStyle.Long, HairStyle.Curly, HairStyle.Spiky, HairStyle.Afro })
  for (int c = 0; c < 3; c++) { var v = hs; int col = new[] { 0, 2, 3 }[c]; jobs.Add(("T_" + v + "_" + col, () => MascotArtist.HairOnly(v, col, 192))); }
// Vêtements portés, Basile debout (revue).
foreach (var item in AvatarCatalog.All)
{
    if (item.IsColor) continue;
    var it = item;
    if (it.Tab == AvatarTab.Top) jobs.Add(("V_top_" + it.Value.ToString("00") + "_" + it.NameFr.Replace(' ', '-'), () => { var a = new AvatarState { top = it.Value, topColor = (it.Value * 5 + 1) % 11, bottom = it.Value % 4, bottomColor = (it.Value * 3) % 7, shoe = it.Value % 5, shoeColor = it.Value % 7 }; return MascotArtist.Standing(AvatarCatalog.ToHead(a), EmotePose.Standing, 120f, Expression.Grin); }));
    if (it.Tab == AvatarTab.Bottom) for (int c = 0; c < 3; c++) { int col = new[] { 1, 4, 6 }[c]; jobs.Add(("V_bas_" + it.Value + "_" + it.NameFr.Replace(' ', '-') + "_c" + col, () => { var a = new AvatarState { top = 0, topColor = 2, bottom = it.Value, bottomColor = col, shoe = c, shoeColor = 0 }; return MascotArtist.Standing(AvatarCatalog.ToHead(a), c == 1 ? EmotePose.Relaxed : EmotePose.Standing, 120f, Expression.Calm); })); }
    if (it.Tab == AvatarTab.Shoes) for (int c = 0; c < 3; c++) { int col = new[] { 0, 3, 5 }[c]; int bot = c; jobs.Add(("V_chaussure_" + it.Value + "_" + it.NameFr.Replace(' ', '-') + "_bas" + bot, () => { var a = new AvatarState { top = 3, topColor = 1, bottom = bot, bottomColor = 4, shoe = it.Value, shoeColor = col }; return MascotArtist.Standing(AvatarCatalog.ToHead(a), EmotePose.Standing, 120f, Expression.Calm); })); }
    if (it.Tab == AvatarTab.Emote) jobs.Add(("V_emote_" + it.Value + "_" + it.NameFr.Replace(' ', '-'), () => { var a = new AvatarState { top = 7, topColor = 3, bottom = 2, bottomColor = 5, shoe = 1, shoeColor = 2, hair = (int)HairStyle.Quiff, beard = (int)Accessory.Goatee }; return MascotArtist.Standing(AvatarCatalog.ToHead(a), (EmotePose)it.Value, 120f, MascotArtist.EmoteFace((EmotePose)it.Value)); }));
}
// Combinaisons : chapeau + lunettes + barbe + coiffure + forme de visage (est-ce que tout va ensemble ?).
{
    List<AvatarItem> P(AvatarTab t) { var l = new List<AvatarItem>(); foreach (var it in AvatarCatalog.Pieces(t)) if (it.Value != 0 || t == AvatarTab.Hair || t == AvatarTab.Face) l.Add(it); return l; }
    var hatsAll = P(AvatarTab.Accessory); var glassesAll = P(AvatarTab.Eyewear); var beardsAll = P(AvatarTab.Beard); var marksAll = P(AvatarTab.Mark);
    var hairsAll = P(AvatarTab.Hair); var facesAll = P(AvatarTab.Face); var eyesAll = P(AvatarTab.Eyes); var browsAll = P(AvatarTab.Brows); var mouthsAll = P(AvatarTab.Mouth); var nosesAll = P(AvatarTab.Nose);
    for (int i = 0; i < 72; i++)
    {
        int k = i;
        var hat = hatsAll[k % hatsAll.Count]; var gl = glassesAll[(k * 5 + 1) % glassesAll.Count]; var bd = beardsAll[(k * 3 + 2) % beardsAll.Count]; var mk = marksAll[(k * 7) % marksAll.Count];
        var hs = hairsAll[(k * 11 + 3) % hairsAll.Count]; var fc = facesAll[k % facesAll.Count];
        bool withBeard = k % 3 != 0, withGlasses = k % 4 != 1, withMark = k % 5 == 0;
        var st = new AvatarState { skin = k % 6, hair = hs.Value, hairColor = (k * 5) % 8, accessory = hat.Value, face = fc.Value,
            eyes = eyesAll[(k * 3) % eyesAll.Count].Value, brows = browsAll[(k * 2 + 1) % browsAll.Count].Value, mouth = mouthsAll[(k * 5 + 2) % mouthsAll.Count].Value, nose = nosesAll[(k * 3 + 1) % nosesAll.Count].Value,
            eyewear = withGlasses ? gl.Value : 0, beard = withBeard ? bd.Value : 0, mark = withMark ? mk.Value : 0, hatColor = k % 4 == 3 ? 1 + k % 9 : 0 };
        string nm = "X" + k.ToString("00") + "_" + (Accessory)hat.Value + "+" + (HairStyle)hs.Value + (withGlasses ? "+" + (Accessory)gl.Value : "") + (withBeard ? "+" + (Accessory)bd.Value : "") + (withMark ? "+" + (Accessory)mk.Value : "");
        var ex = k % 5 == 0 ? Expression.Grin : k % 5 == 1 ? Expression.Calm : k % 5 == 2 ? Expression.Happy : k % 5 == 3 ? Expression.Smirk : Expression.Grin;
        jobs.Add((nm, () => HeadArtist.Portrait(AvatarCatalog.ToHead(st), N, ex)));
    }
}
// Zoom sur le short et les chaussettes (unité 220).
for (int z = 0; z < 4; z++) { int zz = z; jobs.Add(("Z_short_" + zz, () => { var a = new AvatarState { top = new[] { 0, 3, 5, 9 }[zz], topColor = new[] { 2, 5, 0, 8 }[zz], bottom = 0, bottomColor = new[] { 4, 1, 6, 2 }[zz], shoe = zz, shoeColor = new[] { 1, 0, 3, 5 }[zz], skin = new[] { 1, 3, 0, 4 }[zz] }; return MascotArtist.Standing(AvatarCatalog.ToHead(a), zz == 3 ? EmotePose.Relaxed : EmotePose.Standing, 220f, Expression.Grin); })); }
// Pièces du corps seules (contrôle) : P_<pièce>, pour une tenue en short et une en pantalon.
foreach (var pk in new[] { "thigh", "thigh_trim", "shin", "shin_line", "shoe", "shoe_line", "shorts", "hand", "handOpen", "handOpen_line", "handPeace", "handFlat", "handHeart", "torso" })
    for (int v = 0; v < 3; v++)
    {
        string key = pk; int vv = v;
        jobs.Add(("P_" + key + "_" + vv, () => { var a = new AvatarState { top = vv == 0 ? 0 : 29, topColor = 2, bottom = vv == 0 ? 0 : 3, bottomColor = 4, shoe = vv, shoeColor = 1 + vv * 2 }; var ps = MascotArtist.BuildGame(AvatarCatalog.ToHead(a).BodyKey); return ps.TryGetValue(key, out var p) && p != null ? p.Image : new Raster(4, 4); }));
    }
// Poses de jeu (jambes pliées, bras levés) : le bas du corps tel qu'il plie en partie.
{
    Raster Game(AvatarState a, float drop, float ankle, float unit, bool arms = false, float leg = 1f)
    {
        var head = AvatarCatalog.ToHead(a);
        var parts = MascotArtist.BuildGame(head.BodyKey);
        float W = 5.6f, H = 6.9f, G = 0.2f;
        var img = new Raster((int)(W * unit), (int)(H * unit));
        Part P(string k) => parts.TryGetValue(k, out var p) ? p : null;
        void Put(Part p, float wx, float wy, float angle, bool flipY = false, bool flipX = false, float len = 1f)
        {
            if (p == null || p.Image == null) return;
            var src = p.Image; float px = p.PivotX, py = p.PivotY;
            if (len != 1f) { src = src.Resized((int)Math.Round(src.Width * len), src.Height); px *= len; }
            if (flipY) { src = src.FlippedY(); py = src.Height - py; }
            if (flipX) { src = src.FlippedX(); px = src.Width - px; }
            img.CompositeTransformed(src, px, py, (wx + W * 0.5f) * unit, (wy + G) * unit, angle, unit / p.PixelsPerUnit);
        }
        float Ang(float x0, float y0, float x1, float y1) => (float)(Math.Atan2(y1 - y0, x1 - x0) * 180 / Math.PI);
        var kx = new float[2]; var ky = new float[2];
        for (int i = 0; i < 2; i++) { int side = i == 0 ? -1 : 1; MascotRig.TwoBone(side * MascotRig.HipX, MascotRig.HipY - drop, side * ankle, MascotRig.AnkleY, MascotRig.Thigh * leg, MascotRig.Shin * leg, side, out kx[i], out ky[i]); }
        void Legs(string part, string suffix)
        {
            for (int i = 0; i < 2; i++)
            {
                int side = i == 0 ? -1 : 1; float hx = side * MascotRig.HipX, hy = MascotRig.HipY - drop, ax = side * ankle, ay = MascotRig.AnkleY;
                if (part == "thigh") Put(P(part + suffix), hx, hy, Ang(hx, hy, kx[i], ky[i]), flipY: i == 0, len: leg);
                else if (part == "shin") Put(P(part + suffix), kx[i], ky[i], Ang(kx[i], ky[i], ax, ay), flipY: i == 0, len: leg);
                else Put(P(part + suffix), ax, ay, 0f, flipX: i == 0);
            }
        }
        void Shorts(string suffix) => Put(P("shorts" + suffix), 0f, MascotRig.ShortsY - drop, 0f);
        Legs("thigh", "_line"); Legs("shin", "_line"); Legs("shoe", "_line"); Shorts("_line");
        if (MascotArtist.LongLegs(head.BodyKey)) { Legs("shoe", ""); Shorts(""); Legs("thigh", ""); Legs("shin", ""); }
        else { Legs("thigh", ""); Legs("shin", ""); Legs("shoe", ""); Shorts(""); }
        Legs("thigh", "_trim"); Legs("shin", "_trim");
        // Bras levés vers la planche (les mains à la hauteur du jeu), quand on contrôle un vêtement entier.
        void Arms(string part, string suffix)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                float sx = side * MascotRig.ShoulderX, sy = MascotRig.ShoulderY - drop, hx = side * MascotRig.HandReach, hy = MascotRig.PivotHeight - drop - MascotRig.HandBelow;
                MascotRig.TwoBone(sx, sy, hx, hy, MascotRig.UpperArm, MascotRig.Forearm, -side, out float ex, out float ey);
                if (part == "upperArm") Put(P(part + suffix), sx, sy, Ang(sx, sy, ex, ey), flipY: side < 0);
                else if (part == "forearm") Put(P(part + suffix), ex, ey, Ang(ex, ey, hx, hy));
                else Put(P(part + suffix), hx, hy, 0f, flipX: side < 0);
            }
        }
        Put(P("torso_line"), 0f, MascotRig.TorsoY - drop, 0f);
        if (arms) Arms("upperArm", "_line");
        Put(P("torso"), 0f, MascotRig.TorsoY - drop, 0f);
        if (!arms) return img;
        var tete = HeadArtist.Portrait(head, 384, Expression.Tense);
        img.CompositeTransformed(tete, 192, 192, W * 0.5f * unit, (MascotRig.HeadY - drop + G) * unit, 0f, unit * MascotRig.HeadSize / 384f);
        Arms("forearm", "_line"); Arms("upperArm", ""); Arms("forearm", ""); Arms("hand", "_line"); Arms("hand", "");
        return img;
    }
    for (int b = 0; b < 4; b++) for (int k = 0; k < 3; k++)
    {
        int bb = b, kk = k;
        jobs.Add(("G_pose_" + bb + "_" + kk, () => Game(new AvatarState { top = bb == 0 ? 0 : 3, topColor = 2 + bb, bottom = bb, bottomColor = new[] { 4, 1, 6, 2 }[bb], shoe = bb, shoeColor = bb }, new[] { 0.02f, 0.3f, 0.55f }[kk], new[] { 0.42f, 0.55f, 0.7f }[kk], 170f)));
    }
    // Vêtements des passes de saison (images N_…) : chaque nouveau bas avec deux chaussures, chaque nouvelle chaussure sous
    // un short et sous un pantalon, chaque nouveau haut ; debout (hors partie) puis dans trois poses de jeu.
    AvatarState Look(int top, int topColor, Bottom b, int bc, Shoe sh, int sc, int skin = 1) => new AvatarState { top = top, topColor = topColor, bottom = (int)b, bottomColor = bc, shoe = (int)sh, shoeColor = sc, skin = skin };
    void Suite(string nom, AvatarState a)
    {
        jobs.Add((nom + "_1debout", () => MascotArtist.Standing(AvatarCatalog.ToHead(a), EmotePose.Victory, 170f, Expression.Calm)));
        for (int k = 0; k < 3; k++) { int kk = k; jobs.Add((nom + "_2jeu" + kk, () => Game(a, new[] { 0.06f, 0.25f, 0.42f }[kk], MascotRig.AnkleX, 170f, false, 0.94f))); }   // 0,94 : MascotView.LegScale
    }
    foreach (var (b, c1, c2) in new[] { (Bottom.Skirt, 12, 4), (Bottom.Cargo, 6, 9), (Bottom.Baggy, 13, 4) })
    {
        Suite("N_bas_" + (int)b + b + "_a", Look(0, 5, b, c1, Shoe.Sneakers, 1));
        Suite("N_bas_" + (int)b + b + "_b", Look(3, 0, b, c2, b == Bottom.Skirt ? Shoe.Flats : Shoe.HighTops, 0, 4));
    }
    foreach (var (sh, c1, c2) in new[] { (Shoe.Slides, 12, 1), (Shoe.RainBoots, 3, 14), (Shoe.Runners, 1, 7) })
    {
        Suite("N_chaussure_" + (int)sh + sh + "_short", Look(0, 2, Bottom.Shorts, 4, sh, c1));
        Suite("N_chaussure_" + (int)sh + sh + "_pantalon", Look(0, 2, Bottom.Joggers, 10, sh, c2, 3));
    }
    Suite("N_mele_1", Look(12, 7, Bottom.Skirt, 3, Shoe.RainBoots, 0));       // jupe sous une robe de magicien
    Suite("N_mele_2", Look(11, 1, Bottom.Shorts, 3, Shoe.RainBoots, 3));      // robe de fête et bottes
    Suite("N_mele_3", Look(14, 10, Bottom.Baggy, 10, Shoe.Runners, 5));       // costume rayé, pantalon large
    Suite("N_mele_4", Look(14, 4, Bottom.Cargo, 4, Shoe.RainBoots, 14, 6));   // costume rayé, bermuda, bottes
    Suite("N_mele_5", Look(2, 8, Bottom.Baggy, 5, Shoe.RainBoots, 1));        // pantalon large rentré dans les bottes
    Suite("N_mele_6", Look(5, 5, Bottom.Skirt, 5, Shoe.Slides, 4, 6));        // jupe blanche, claquettes noires, peau ébène
    foreach (var item in AvatarCatalog.All)
        if (!item.IsColor && item.Tab == AvatarTab.Top && item.Value >= 35)
            for (int c = 0; c < 3; c++)
            {
                int v = item.Value, cc = c; string nom = "N_haut_" + v + "_" + item.NameFr.Replace(' ', '-');
                // Deux couleurs debout, puis en partie, bras levés.
                var a = Look(v, cc == 1 ? (MascotArtist.TopColorShown(v) + 3) % 12 : MascotArtist.TopColorShown(v), Bottom.Joggers, 4, Shoe.Runners, 5, v % 6);
                if (cc < 2) jobs.Add((nom + (cc == 0 ? "_1debout" : "_2couleur"), () => MascotArtist.Standing(AvatarCatalog.ToHead(a), EmotePose.Standing, 170f, Expression.Calm)));
                else jobs.Add((nom + "_3jeu", () => Game(a, 0.25f, MascotRig.AnkleX, 170f, true, 0.94f)));
            }
}
// Icônes des pièces de Mon Basile, telles que le jeu les montre sur les cartes (192 px).
foreach (var item in AvatarCatalog.All)
{
    if (item.IsColor || item.Tab == AvatarTab.Plank || item.Tab == AvatarTab.Emote) continue;
    var it = item;
    jobs.Add(("I" + ((int)it.Tab).ToString("00") + "_" + it.Key.Replace('.', '-'), () => MascotArtist.ItemIcon(it, ArtCatalog.ItemShowcase, 192)));
}
if (only != "") jobs = jobs.Where(j => j.name.StartsWith(only)).ToList();
Parallel.ForEach(jobs, j => Png.Save(j.draw(), Path.Combine(outDir, j.name + ".png")));
Console.WriteLine(jobs.Count + " images");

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
        uint crc = Crc(t, 0xFFFFFFFF); crc = Crc(data, crc) ^ 0xFFFFFFFF;
        var c = new byte[4]; BE(c, 0, (int)crc); s.Write(c);
    }
    static uint Crc(byte[] d, uint c)
    {
        foreach (var b in d) { c ^= b; for (int i = 0; i < 8; i++) c = (c & 1) != 0 ? 0xEDB88320 ^ (c >> 1) : c >> 1; }
        return c;
    }
}
