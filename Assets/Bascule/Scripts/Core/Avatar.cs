using System;
using System.Collections.Generic;

namespace Bascule.Core
{
    // =====================================================================================================================
    // Saison 1 (1.8) : Basile se personnalise pièce par pièce (docs/PERSONNALISATION.md). Les têtes ne se gagnent plus :
    // on débloque une coiffure, une couleur, un haut, un bas, des chaussures, un accessoire, une emote. Les pièces ne
    // s'achètent qu'avec des pièces de jeu (jamais en euros) et ne changent jamais le score.
    // Ne JAMAIS réordonner les listes : le code d'avatar sauvegardé (AvatarState) garde des positions dans ces listes.
    // =====================================================================================================================

    /// <summary>Onglets de « Mon Basile ».</summary>
    public enum AvatarTab { Skin, Hair, Top, Bottom, Shoes, Accessory, Plank, Emote }

    /// <summary>Comment une pièce se débloque.</summary>
    public enum ItemUnlock
    {
        Free,      // dans le kit de départ
        Coins,     // achetée avec des pièces (UnlockValue = prix)
        Level,     // atteindre le niveau UnlockValue
        Score,     // faire UnlockValue points en une partie
        DuelWins,  // gagner UnlockValue duels
        Season,    // palier UnlockValue du parcours de saison (gratuit)
        Golden,    // offre de départ (achat « Basile doré »)
        Legends,   // pack « Légendes »
    }

    public sealed class AvatarItem
    {
        public string Key;          // « hair.Afro », « top.3 », « acc.Viking », « emote.wave », « col.top.7 »…
        public AvatarTab Tab;
        public int Value;           // valeur de l'énumération (coiffure, bas, chaussure, accessoire) ou position (haut, couleur)
        public string NameFr, NameEn;
        public ItemUnlock Unlock;
        public int UnlockValue;
        public Rarity Rarity;
        public string Name(string lang) => lang == "en" ? NameEn : NameFr;
        public bool IsColor => Key.StartsWith("col.", StringComparison.Ordinal);
    }

    /// <summary>Un haut : coupe, motif et écusson.</summary>
    public sealed class TopDef
    {
        public Top Top;
        public Motif Motif;
        public Emblem Emblem;
    }

    /// <summary>Emote : la pose de Basile hors partie (accueil, Mon Basile, fin de partie, duel).</summary>
    public enum EmotePose { Victory, Standing, Relaxed, Wave, Strong, Crossed, Shrug }

    /// <summary>L'avatar porté (sauvegardé). Couleurs : positions dans les palettes d'AvatarCatalog.</summary>
    [Serializable]
    public class AvatarState
    {
        public int skin = 1;
        public int hair = (int)HairStyle.Short;
        public int hairColor;
        public int top;
        public int topColor;
        public int bottom = (int)Bottom.Shorts;
        public int bottomColor = 4;
        public int shoe = (int)Shoe.Sneakers;
        public int shoeColor = 1;
        public int accessory = (int)Accessory.None;
        public int emote = (int)EmotePose.Victory;

        public AvatarState Clone() => (AvatarState)MemberwiseClone();

        /// <summary>Code court et stable (nom de fichier des images en cache, comparaison) : chiffres et tirets seulement.</summary>
        public string Code => $"{skin}-{hair}-{hairColor}-{top}-{topColor}-{bottom}-{bottomColor}-{shoe}-{shoeColor}-{accessory}";
    }

    public static class AvatarCatalog
    {
        // ------------------------------------------------------------------ Palettes (toujours ajouter à la fin)
        public static readonly string[] Skins = { "#FFD9B3", "#F1C27D", "#E0AC69", "#C68642", "#8D5524", "#FFE7D1", "#5C3A21", "#FFD45A", "#A8E6CF" };
        /// <summary>Peaux réservées (doré, extraterrestre) : toutes les autres sont gratuites, jamais vendues.</summary>
        public const int GoldenSkin = 7, AlienSkin = 8;
        public static readonly string[] HairColors = { "#6B3E26", "#1B1B24", "#F4C430", "#C8551E", "#D9D9D9", "#12B5A6", "#F25CA2", "#9B5DE5", "#3A86FF", "#E9B824" };
        public static readonly string[] ClothColors =
        {
            "#E63946", "#3A86FF", "#06D6A0", "#FFB703", "#2B2D42", "#F1FAEE", "#6C757D",
            "#8338EC", "#FF006E", "#F77F00", "#3D5A80", "#FFD45A",
        };
        public const int GoldColor = 11;

        public static readonly TopDef[] Tops =
        {
            new TopDef { Top = Top.TShirt },                                         // 0 T-shirt
            new TopDef { Top = Top.Tank, Emblem = Emblem.B },                        // 1 Débardeur
            new TopDef { Top = Top.Hoodie, Emblem = Emblem.Bolt },                   // 2 Sweat éclair
            new TopDef { Top = Top.Sweater, Motif = Motif.Stripes },                 // 3 Pull rayé
            new TopDef { Top = Top.Jersey, Emblem = Emblem.Star },                   // 4 Maillot
            new TopDef { Top = Top.Shirt },                                          // 5 Chemise
            new TopDef { Top = Top.Shirt, Motif = Motif.Plaid },                     // 6 Chemise à carreaux
            new TopDef { Top = Top.Jacket },                                         // 7 Blouson
            new TopDef { Top = Top.Sweater, Motif = Motif.Stars },                   // 8 Pull étoilé
            new TopDef { Top = Top.TShirt, Motif = Motif.Dots },                     // 9 T-shirt à pois
            new TopDef { Top = Top.Space },                                          // 10 Combinaison spatiale
            new TopDef { Top = Top.Dress },                                          // 11 Robe de fête
            new TopDef { Top = Top.Robe, Motif = Motif.Stars },                      // 12 Robe de magicien
            new TopDef { Top = Top.Jersey, Emblem = Emblem.Crown },                  // 13 Maillot doré
            new TopDef { Top = Top.Suit, Motif = Motif.Pinstripe },                  // 14 Costume rayé
        };

        // ------------------------------------------------------------------ Pièces
        static readonly List<AvatarItem> _items = Build();
        public static IReadOnlyList<AvatarItem> All => _items;

        static AvatarItem I(string key, AvatarTab tab, int value, string fr, string en, ItemUnlock unlock = ItemUnlock.Free, int unlockValue = 0, Rarity? rarity = null)
        {
            var r = rarity ?? (unlock == ItemUnlock.Free ? Rarity.Common
                : unlock == ItemUnlock.Coins ? (unlockValue >= 1500 ? Rarity.Epic : unlockValue >= 700 ? Rarity.Rare : Rarity.Common)
                : unlock == ItemUnlock.Golden || unlock == ItemUnlock.Legends ? Rarity.Legendary
                : Rarity.Epic);
            return new AvatarItem { Key = key, Tab = tab, Value = value, NameFr = fr, NameEn = en, Unlock = unlock, UnlockValue = unlockValue, Rarity = r };
        }

        static List<AvatarItem> Build()
        {
            var l = new List<AvatarItem>();
            // Peaux : toutes gratuites (jamais vendues), sauf le doré (offre de départ) et l'extraterrestre (saison).
            string[] skinFr = { "Claire", "Dorée", "Miel", "Caramel", "Brune", "Rosée", "Ébène", "Or", "Extraterrestre" };
            string[] skinEn = { "Light", "Golden", "Honey", "Caramel", "Brown", "Rosy", "Ebony", "Gold", "Alien" };
            for (int i = 0; i < Skins.Length; i++)
                l.Add(I("skin." + i, AvatarTab.Skin, i, skinFr[i], skinEn[i],
                    i == GoldenSkin ? ItemUnlock.Golden : i == AlienSkin ? ItemUnlock.Season : ItemUnlock.Free, i == AlienSkin ? 30 : 0));

            // Coiffures (valeur = HairStyle).
            l.Add(I("hair.Short", AvatarTab.Hair, (int)HairStyle.Short, "Court", "Short"));
            l.Add(I("hair.Swoosh", AvatarTab.Hair, (int)HairStyle.Swoosh, "Mèche", "Swoosh"));
            l.Add(I("hair.Curly", AvatarTab.Hair, (int)HairStyle.Curly, "Frisé", "Curly"));
            l.Add(I("hair.Long", AvatarTab.Hair, (int)HairStyle.Long, "Longs", "Long"));
            l.Add(I("hair.None", AvatarTab.Hair, (int)HairStyle.None, "Rasé", "Shaved"));
            l.Add(I("hair.Spiky", AvatarTab.Hair, (int)HairStyle.Spiky, "Hérissé", "Spiky", ItemUnlock.Coins, 600));
            l.Add(I("hair.Bun", AvatarTab.Hair, (int)HairStyle.Bun, "Chignon", "Bun", ItemUnlock.Coins, 600));
            l.Add(I("hair.Pigtails", AvatarTab.Hair, (int)HairStyle.Pigtails, "Couettes", "Pigtails", ItemUnlock.Coins, 800));
            l.Add(I("hair.Curls", AvatarTab.Hair, (int)HairStyle.Curls, "Boucles", "Curls", ItemUnlock.Coins, 800));
            l.Add(I("hair.Mohawk", AvatarTab.Hair, (int)HairStyle.Mohawk, "Iroquoise", "Mohawk", ItemUnlock.Level, 8));
            l.Add(I("hair.Afro", AvatarTab.Hair, (int)HairStyle.Afro, "Afro", "Afro", ItemUnlock.Score, 2500));
            l.Add(I("hair.Cascade", AvatarTab.Hair, (int)HairStyle.Cascade, "Tresse", "Braid", ItemUnlock.Season, 15, Rarity.Legendary));

            // Hauts (valeur = position dans Tops).
            l.Add(I("top.0", AvatarTab.Top, 0, "T-shirt", "T-shirt"));
            l.Add(I("top.1", AvatarTab.Top, 1, "Débardeur", "Tank top"));
            l.Add(I("top.2", AvatarTab.Top, 2, "Sweat éclair", "Bolt hoodie"));
            l.Add(I("top.9", AvatarTab.Top, 9, "T-shirt à pois", "Polka-dot tee", ItemUnlock.Coins, 400));
            l.Add(I("top.3", AvatarTab.Top, 3, "Pull rayé", "Striped sweater", ItemUnlock.Coins, 500));
            l.Add(I("top.5", AvatarTab.Top, 5, "Chemise", "Shirt", ItemUnlock.Coins, 500));
            l.Add(I("top.4", AvatarTab.Top, 4, "Maillot", "Jersey", ItemUnlock.Coins, 600));
            l.Add(I("top.6", AvatarTab.Top, 6, "Chemise à carreaux", "Plaid shirt", ItemUnlock.Coins, 700));
            l.Add(I("top.7", AvatarTab.Top, 7, "Blouson", "Jacket", ItemUnlock.Coins, 900));
            l.Add(I("top.11", AvatarTab.Top, 11, "Robe de fête", "Party dress", ItemUnlock.Coins, 1200));
            l.Add(I("top.8", AvatarTab.Top, 8, "Pull étoilé", "Starry sweater", ItemUnlock.Level, 5));
            l.Add(I("top.12", AvatarTab.Top, 12, "Robe de magicien", "Wizard robe", ItemUnlock.DuelWins, 10));
            l.Add(I("top.14", AvatarTab.Top, 14, "Costume rayé", "Pinstripe suit", ItemUnlock.DuelWins, 25, Rarity.Legendary));
            l.Add(I("top.10", AvatarTab.Top, 10, "Combinaison spatiale", "Space suit", ItemUnlock.Season, 20, Rarity.Legendary));
            l.Add(I("top.13", AvatarTab.Top, 13, "Maillot doré", "Golden jersey", ItemUnlock.Golden));

            // Bas (valeur = Bottom).
            l.Add(I("bottom.Shorts", AvatarTab.Bottom, (int)Bottom.Shorts, "Short", "Shorts"));
            l.Add(I("bottom.Joggers", AvatarTab.Bottom, (int)Bottom.Joggers, "Jogging", "Joggers"));
            l.Add(I("bottom.Jeans", AvatarTab.Bottom, (int)Bottom.Jeans, "Jean", "Jeans", ItemUnlock.Coins, 400));
            l.Add(I("bottom.Trousers", AvatarTab.Bottom, (int)Bottom.Trousers, "Pantalon", "Trousers", ItemUnlock.Coins, 500));

            // Chaussures (valeur = Shoe).
            l.Add(I("shoe.Sneakers", AvatarTab.Shoes, (int)Shoe.Sneakers, "Baskets", "Sneakers"));
            l.Add(I("shoe.HighTops", AvatarTab.Shoes, (int)Shoe.HighTops, "Montantes", "High-tops", ItemUnlock.Coins, 500));
            l.Add(I("shoe.Flats", AvatarTab.Shoes, (int)Shoe.Flats, "Ballerines", "Flats", ItemUnlock.Coins, 500));
            l.Add(I("shoe.Dress", AvatarTab.Shoes, (int)Shoe.Dress, "Chaussures de ville", "Dress shoes", ItemUnlock.Coins, 600));
            l.Add(I("shoe.Boots", AvatarTab.Shoes, (int)Shoe.Boots, "Bottes", "Boots", ItemUnlock.Coins, 700));

            // Accessoires (valeur = Accessory).
            l.Add(I("acc.None", AvatarTab.Accessory, (int)Accessory.None, "Aucun", "None"));
            l.Add(I("acc.Glasses", AvatarTab.Accessory, (int)Accessory.Glasses, "Lunettes", "Glasses"));
            l.Add(I("acc.Headband", AvatarTab.Accessory, (int)Accessory.Headband, "Bandeau", "Headband"));
            l.Add(I("acc.Freckles", AvatarTab.Accessory, (int)Accessory.Freckles, "Taches de rousseur", "Freckles", ItemUnlock.Level, 2));
            l.Add(I("acc.Cap", AvatarTab.Accessory, (int)Accessory.Cap, "Casquette", "Cap", ItemUnlock.Coins, 400));
            l.Add(I("acc.Beanie", AvatarTab.Accessory, (int)Accessory.Beanie, "Bonnet", "Beanie", ItemUnlock.Coins, 400));
            l.Add(I("acc.Bow", AvatarTab.Accessory, (int)Accessory.Bow, "Nœud", "Bow", ItemUnlock.Coins, 400));
            l.Add(I("acc.Sunglasses", AvatarTab.Accessory, (int)Accessory.Sunglasses, "Lunettes de soleil", "Sunglasses", ItemUnlock.Coins, 500));
            l.Add(I("acc.Flower", AvatarTab.Accessory, (int)Accessory.Flower, "Fleur", "Flower", ItemUnlock.Coins, 500));
            l.Add(I("acc.PartyHat", AvatarTab.Accessory, (int)Accessory.PartyHat, "Chapeau de fête", "Party hat", ItemUnlock.Coins, 600));
            l.Add(I("acc.Headphones", AvatarTab.Accessory, (int)Accessory.Headphones, "Casque audio", "Headphones", ItemUnlock.Coins, 700));
            l.Add(I("acc.CatEars", AvatarTab.Accessory, (int)Accessory.CatEars, "Oreilles de chat", "Cat ears", ItemUnlock.Coins, 800));
            l.Add(I("acc.Chef", AvatarTab.Accessory, (int)Accessory.Chef, "Toque", "Chef hat", ItemUnlock.Coins, 900));
            l.Add(I("acc.TopHat", AvatarTab.Accessory, (int)Accessory.TopHat, "Haut-de-forme", "Top hat", ItemUnlock.Coins, 1200));
            l.Add(I("acc.Pirate", AvatarTab.Accessory, (int)Accessory.Pirate, "Chapeau de pirate", "Pirate hat", ItemUnlock.Coins, 1500));
            l.Add(I("acc.Clover", AvatarTab.Accessory, (int)Accessory.Clover, "Trèfle", "Clover", ItemUnlock.Coins, 2000));
            l.Add(I("acc.Mustache", AvatarTab.Accessory, (int)Accessory.Mustache, "Moustache", "Mustache", ItemUnlock.Level, 4));
            l.Add(I("acc.ThinMustache", AvatarTab.Accessory, (int)Accessory.ThinMustache, "Fine moustache", "Thin mustache", ItemUnlock.Level, 12));
            l.Add(I("acc.Wizard", AvatarTab.Accessory, (int)Accessory.Wizard, "Chapeau de magicien", "Wizard hat", ItemUnlock.Score, 5000));
            l.Add(I("acc.Crown", AvatarTab.Accessory, (int)Accessory.Crown, "Couronne", "Crown", ItemUnlock.Score, 10000, Rarity.Legendary));
            l.Add(I("acc.Viking", AvatarTab.Accessory, (int)Accessory.Viking, "Casque viking", "Viking helmet", ItemUnlock.Season, 10, Rarity.Legendary));
            l.Add(I("acc.StarGlasses", AvatarTab.Accessory, (int)Accessory.StarGlasses, "Lunettes étoiles", "Star glasses", ItemUnlock.Season, 25));
            l.Add(I("acc.Astronaut", AvatarTab.Accessory, (int)Accessory.Astronaut, "Casque d'astronaute", "Astronaut helmet", ItemUnlock.Legends));
            l.Add(I("acc.Antennas", AvatarTab.Accessory, (int)Accessory.Antennas, "Antennes", "Antennas", ItemUnlock.Legends));
            l.Add(I("acc.Unicorn", AvatarTab.Accessory, (int)Accessory.Unicorn, "Corne de licorne", "Unicorn horn", ItemUnlock.Legends));
            l.Add(I("acc.DevilHorns", AvatarTab.Accessory, (int)Accessory.DevilHorns, "Cornes", "Horns", ItemUnlock.Legends));
            l.Add(I("acc.Halo", AvatarTab.Accessory, (int)Accessory.Halo, "Auréole", "Halo", ItemUnlock.Legends));

            // Couleurs : les premières sont gratuites ; quelques-unes s'achètent ; l'or vient de l'offre de départ.
            for (int i = 0; i < HairColors.Length; i++)
                l.Add(I("col.hair." + i, AvatarTab.Hair, i, "Couleur", "Colour", i < 5 ? ItemUnlock.Free : ItemUnlock.Coins, 250));
            for (int i = 0; i < ClothColors.Length; i++)
                foreach (var t in new[] { "top", "bottom", "shoe" })
                {
                    var tab = t == "top" ? AvatarTab.Top : t == "bottom" ? AvatarTab.Bottom : AvatarTab.Shoes;
                    l.Add(I("col." + t + "." + i, tab, i, "Couleur", "Colour",
                        i == GoldColor ? ItemUnlock.Golden : i < 7 ? ItemUnlock.Free : ItemUnlock.Coins, 250));
                }

            // Emotes (valeur = EmotePose). Seule Victoire est offerte.
            l.Add(I("emote.Victory", AvatarTab.Emote, (int)EmotePose.Victory, "Victoire", "Victory"));
            l.Add(I("emote.Standing", AvatarTab.Emote, (int)EmotePose.Standing, "Debout", "Standing", ItemUnlock.Coins, 300));
            l.Add(I("emote.Relaxed", AvatarTab.Emote, (int)EmotePose.Relaxed, "À l'aise", "Relaxed", ItemUnlock.Coins, 300));
            l.Add(I("emote.Shrug", AvatarTab.Emote, (int)EmotePose.Shrug, "Bof", "Shrug", ItemUnlock.Coins, 400));
            l.Add(I("emote.Wave", AvatarTab.Emote, (int)EmotePose.Wave, "Coucou", "Wave", ItemUnlock.Coins, 500));
            l.Add(I("emote.Strong", AvatarTab.Emote, (int)EmotePose.Strong, "Costaud", "Strong", ItemUnlock.DuelWins, 5));
            l.Add(I("emote.Crossed", AvatarTab.Emote, (int)EmotePose.Crossed, "Bras croisés", "Arms crossed", ItemUnlock.Season, 5));
            return l;
        }

        public static AvatarItem Get(string key)
        {
            foreach (var it in _items) if (it.Key == key) return it;
            return null;
        }

        /// <summary>Pièces d'un onglet (sans les couleurs), dans l'ordre d'affichage.</summary>
        public static List<AvatarItem> Pieces(AvatarTab tab)
        {
            var l = new List<AvatarItem>();
            foreach (var it in _items) if (it.Tab == tab && !it.IsColor) l.Add(it);
            return l;
        }

        /// <summary>Couleurs d'un onglet (coiffure, haut, bas, chaussures).</summary>
        public static List<AvatarItem> Colors(AvatarTab tab)
        {
            string prefix = tab == AvatarTab.Hair ? "col.hair." : tab == AvatarTab.Top ? "col.top." : tab == AvatarTab.Bottom ? "col.bottom." : tab == AvatarTab.Shoes ? "col.shoe." : null;
            var l = new List<AvatarItem>();
            if (prefix == null) return l;
            foreach (var it in _items) if (it.Key.StartsWith(prefix, StringComparison.Ordinal)) l.Add(it);
            return l;
        }

        public static string ColorHex(AvatarItem colorItem) =>
            colorItem.Key.StartsWith("col.hair.", StringComparison.Ordinal) ? HairColors[colorItem.Value] : ClothColors[colorItem.Value];

        // ------------------------------------------------------------------ Possession
        public static bool Owns(Profile p, AvatarItem it)
        {
            if (it == null) return false;
            if (it.Unlock == ItemUnlock.Free) return true;
            return p.avatarItems != null && p.avatarItems.Contains(it.Key);
        }

        public static bool Owns(Profile p, string key) => Owns(p, Get(key));

        /// <summary>Pièce portée dans l'onglet (pour la case « Équipé »).</summary>
        public static bool Worn(AvatarState a, AvatarItem it)
        {
            switch (it.Tab)
            {
                case AvatarTab.Skin: return a.skin == it.Value;
                case AvatarTab.Hair: return it.IsColor ? a.hairColor == it.Value : a.hair == it.Value;
                case AvatarTab.Top: return it.IsColor ? a.topColor == it.Value : a.top == it.Value;
                case AvatarTab.Bottom: return it.IsColor ? a.bottomColor == it.Value : a.bottom == it.Value;
                case AvatarTab.Shoes: return it.IsColor ? a.shoeColor == it.Value : a.shoe == it.Value;
                case AvatarTab.Accessory: return a.accessory == it.Value;
                case AvatarTab.Emote: return a.emote == it.Value;
            }
            return false;
        }

        /// <summary>Porte la pièce (sans vérifier qu'elle est possédée : l'aperçu essaie aussi les pièces verrouillées).</summary>
        public static void Wear(AvatarState a, AvatarItem it)
        {
            switch (it.Tab)
            {
                case AvatarTab.Skin: a.skin = it.Value; break;
                case AvatarTab.Hair: if (it.IsColor) a.hairColor = it.Value; else a.hair = it.Value; break;
                case AvatarTab.Top: if (it.IsColor) a.topColor = it.Value; else a.top = it.Value; break;
                case AvatarTab.Bottom: if (it.IsColor) a.bottomColor = it.Value; else a.bottom = it.Value; break;
                case AvatarTab.Shoes: if (it.IsColor) a.shoeColor = it.Value; else a.shoe = it.Value; break;
                case AvatarTab.Accessory: a.accessory = it.Value; break;
                case AvatarTab.Emote: a.emote = it.Value; break;
            }
        }

        /// <summary>Tout ce qui est porté est possédé (sinon, on revient à une pièce gratuite).</summary>
        public static void Sanitize(Profile p)
        {
            if (p.avatar == null) p.avatar = new AvatarState();
            var a = p.avatar;
            a.skin = Clamp(a.skin, Skins.Length); a.hairColor = Clamp(a.hairColor, HairColors.Length);
            a.top = Clamp(a.top, Tops.Length); a.topColor = Clamp(a.topColor, ClothColors.Length);
            a.bottomColor = Clamp(a.bottomColor, ClothColors.Length); a.shoeColor = Clamp(a.shoeColor, ClothColors.Length);
            var def = new AvatarState();
            if (!Owns(p, "skin." + a.skin)) a.skin = def.skin;
            if (!OwnsValue(p, AvatarTab.Hair, a.hair)) a.hair = def.hair;
            if (!Owns(p, "col.hair." + a.hairColor)) a.hairColor = def.hairColor;
            if (!Owns(p, "top." + a.top)) a.top = def.top;
            if (!Owns(p, "col.top." + a.topColor)) a.topColor = def.topColor;
            if (!OwnsValue(p, AvatarTab.Bottom, a.bottom)) a.bottom = def.bottom;
            if (!Owns(p, "col.bottom." + a.bottomColor)) a.bottomColor = def.bottomColor;
            if (!OwnsValue(p, AvatarTab.Shoes, a.shoe)) a.shoe = def.shoe;
            if (!Owns(p, "col.shoe." + a.shoeColor)) a.shoeColor = def.shoeColor;
            if (!OwnsValue(p, AvatarTab.Accessory, a.accessory)) a.accessory = def.accessory;
            if (!OwnsValue(p, AvatarTab.Emote, a.emote)) a.emote = def.emote;
        }

        static int Clamp(int v, int n) => v < 0 || v >= n ? 0 : v;

        static bool OwnsValue(Profile p, AvatarTab tab, int value)
        {
            foreach (var it in Pieces(tab)) if (it.Value == value) return Owns(p, it);
            return false;
        }

        /// <summary>Donne une pièce (achat, palier, récompense). Faux si elle était déjà là.</summary>
        public static bool Grant(Profile p, string key)
        {
            var it = Get(key);
            if (it == null || Owns(p, it)) return false;
            p.avatarItems.Add(key);
            return true;
        }

        /// <summary>Achat avec des pièces de jeu. Faux si pas assez de pièces ou pièce pas à vendre.</summary>
        public static bool Buy(Profile p, AvatarItem it)
        {
            if (it == null || it.Unlock != ItemUnlock.Coins || Owns(p, it)) return false;
            if (!Wallet.Spend(p, it.UnlockValue)) return false;
            p.avatarItems.Add(it.Key);
            return true;
        }

        /// <summary>
        /// Pièces gagnées en jouant (niveau, score, duels) et par les achats (offre de départ, Légendes) : à appeler après
        /// chaque partie et chaque achat. Renvoie les pièces nouvellement débloquées.
        /// </summary>
        public static List<AvatarItem> CheckEarned(Profile p)
        {
            var fresh = new List<AvatarItem>();
            foreach (var it in _items)
            {
                if (Owns(p, it)) continue;
                bool ok;
                switch (it.Unlock)
                {
                    case ItemUnlock.Level: ok = p.level >= it.UnlockValue; break;
                    case ItemUnlock.Score: ok = p.bestScore >= it.UnlockValue; break;
                    case ItemUnlock.DuelWins: ok = p.duelWins >= it.UnlockValue; break;
                    case ItemUnlock.Golden: ok = p.ownedProducts.Contains(Shop.Starter); break;
                    case ItemUnlock.Legends: ok = p.ownedProducts.Contains(Shop.Legends); break;
                    default: ok = false; break;
                }
                if (!ok) continue;
                p.avatarItems.Add(it.Key);
                fresh.Add(it);
            }
            return fresh;
        }

        /// <summary>
        /// Une pièce à vendre en pièces de jeu (pas une couleur) que le joueur n'a pas, tirée avec <paramref name="seed"/> :
        /// le lot rare des coffres légendaires, du jackpot de la roue et du dernier palier de l'événement. Null s'il n'en
        /// reste plus. Ne la donne pas (voir <see cref="Grant"/>).
        /// </summary>
        public static AvatarItem RandomCoinItem(Profile p, uint seed)
        {
            var pool = new List<AvatarItem>();
            foreach (var it in _items)
                if (it.Unlock == ItemUnlock.Coins && !it.IsColor && !Owns(p, it)) pool.Add(it);
            if (pool.Count == 0) return null;
            return pool[(int)(new GameRng(seed).NextFloat() * pool.Count) % pool.Count];
        }

        // ------------------------------------------------------------------ Dessin
        /// <summary>Tenue complète de l'avatar (pour MascotArtist.BuildOutfit).</summary>
        public static OutfitDef OutfitOf(AvatarState a)
        {
            var t = Tops[Clamp(a.top, Tops.Length)];
            string main = ClothColors[Clamp(a.topColor, ClothColors.Length)];
            bool light = Rgba.FromHex(main).Luminance() > 0.75f;
            return new OutfitDef
            {
                Top = t.Top, Main = main, Accent = light ? "#2B2D42" : "#FFFFFF", Motif = t.Motif, Emblem = t.Emblem,
                Bottom = (Bottom)a.bottom, BottomColor = ClothColors[Clamp(a.bottomColor, ClothColors.Length)],
                Shoe = (Shoe)a.shoe, ShoeColor = ClothColors[Clamp(a.shoeColor, ClothColors.Length)],
            };
        }

        /// <summary>Lit un code d'avatar (AvatarState.Code). Null s'il est mal formé.</summary>
        public static AvatarState Parse(string code)
        {
            if (string.IsNullOrEmpty(code)) return null;
            var f = code.Split('-');
            if (f.Length < 10) return null;
            var v = new int[10];
            for (int i = 0; i < 10; i++) if (!int.TryParse(f[i], out v[i])) return null;
            return new AvatarState
            {
                skin = Clamp(v[0], Skins.Length), hair = v[1], hairColor = Clamp(v[2], HairColors.Length), top = Clamp(v[3], Tops.Length),
                topColor = Clamp(v[4], ClothColors.Length), bottom = v[5], bottomColor = Clamp(v[6], ClothColors.Length), shoe = v[7],
                shoeColor = Clamp(v[8], ClothColors.Length), accessory = v[9],
            };
        }

        /// <summary>Premier identifiant des têtes « avatar » (au-delà de toutes les têtes du catalogue).</summary>
        public const int AvatarHeadBase = 1000000;

        /// <summary>
        /// La tête et le corps de l'avatar, sous la forme d'une HeadDef : tout le dessin existant (tête en calques, portrait,
        /// corps en pièces, mise en cache sur disque) s'en sert sans changement. Le corps a sa propre clé (peau + « _a » + code).
        /// </summary>
        public static HeadDef ToHead(AvatarState a)
        {
            string code = a.Code;
            return new HeadDef
            {
                Id = AvatarHeadBase + (int)(GameRng.HashSeed("avatar-" + a.skin + "-" + a.hair + "-" + a.hairColor + "-" + a.accessory) % 900000000u),
                NameFr = "Mon Basile", NameEn = "My Basile", Unlock = UnlockKind.Default,
                Skin = Skins[Clamp(a.skin, Skins.Length)], Hair = (HairStyle)a.hair, HairColor = HairColors[Clamp(a.hairColor, HairColors.Length)],
                Accessory = (Accessory)a.accessory, Expression = Expression.Grin,
                AvatarCode = code,
            };
        }

        /// <summary>Avatar de départ (celui de la saison 1, dessiné à l'avance dans l'ArtPack).</summary>
        public static AvatarState Default => new AvatarState();

        static string _myCode;
        static HeadDef _myHead;

        /// <summary>
        /// La tête affichée pour le joueur : son avatar dès que la saison a commencé, sinon sa tête choisie (sauvegarde
        /// d'avant la saison). Gardée en mémoire tant que l'avatar ne change pas.
        /// </summary>
        public static HeadDef MyHead(Profile p)
        {
            if (p == null || p.avatarSeason < 1 || p.avatar == null) return HeadCatalog.Get(p != null ? p.selectedHead : 0);
            string code = p.avatar.Code;
            if (_myHead == null || _myCode != code) { _myCode = code; _myHead = ToHead(p.avatar); }
            return _myHead;
        }

        /// <summary>Tête d'un autre joueur : son avatar s'il en a envoyé un, sinon sa tête du catalogue.</summary>
        public static HeadDef HeadOf(int legacyHead, string avatarCode)
        {
            var a = Parse(avatarCode);
            return a != null ? ToHead(a) : HeadCatalog.Get(legacyHead);
        }

        /// <summary>
        /// Tête « ancienne » envoyée aux versions d'avant la saison (elles ne connaissent pas les avatars) : Basile doré
        /// pour la peau dorée, sinon Basile.
        /// </summary>
        public static int LegacyHead(Profile p) =>
            p.avatarSeason >= 1 ? (p.avatar != null && p.avatar.skin == GoldenSkin ? 61 : 0) : p.selectedHead;
    }

    // =====================================================================================================================
    // Parcours de saison : gratuit, des paliers gagnés en jouant (l'XP des parties). Aucun passe payant.
    // =====================================================================================================================
    public static class SeasonPath
    {
        public const int Current = 1;
        public const int Tiers = 30;
        public const int XpPerTier = 120;

        public sealed class Reward
        {
            public int Tier;
            public int Coins;
            public string Item;   // clé d'AvatarItem, ou null
        }

        static readonly List<Reward> _rewards = BuildRewards();
        public static IReadOnlyList<Reward> Rewards => _rewards;

        static List<Reward> BuildRewards()
        {
            var l = new List<Reward>();
            for (int t = 1; t <= Tiers; t++)
            {
                string item = null;
                foreach (var it in AvatarCatalog.All) if (it.Unlock == ItemUnlock.Season && it.UnlockValue == t) item = it.Key;
                l.Add(new Reward { Tier = t, Item = item, Coins = item != null ? 0 : (t % 5 == 0 ? 400 : t % 2 == 0 ? 150 : 100) });
            }
            return l;
        }

        public static int Tier(Profile p) => Math.Min(Tiers, Math.Max(0, p.seasonXp) / XpPerTier);
        public static float TierFraction(Profile p) => Tier(p) >= Tiers ? 1f : (Math.Max(0, p.seasonXp) % XpPerTier) / (float)XpPerTier;

        /// <summary>Prochaine récompense pas encore atteinte (pour la barre de l'accueil), ou null en fin de saison.</summary>
        public static Reward Next(Profile p)
        {
            int t = Tier(p);
            return t >= Tiers ? null : _rewards[t];
        }

        public static bool CanClaim(Profile p, int tier) => tier >= 1 && tier <= Tier(p) && !p.seasonClaimed.Contains(tier);

        public static int Unclaimed(Profile p)
        {
            int n = 0;
            for (int t = 1; t <= Tier(p); t++) if (!p.seasonClaimed.Contains(t)) n++;
            return n;
        }

        /// <summary>Prend la récompense d'un palier atteint. Faux si déjà prise ou pas encore atteinte.</summary>
        public static bool Claim(Profile p, int tier)
        {
            if (!CanClaim(p, tier)) return false;
            var r = _rewards[tier - 1];
            p.seasonClaimed.Add(tier);
            if (r.Coins > 0) Wallet.Add(p, r.Coins);
            if (r.Item != null) AvatarCatalog.Grant(p, r.Item);
            return true;
        }

        /// <summary>
        /// Début de la saison 1 pour cette sauvegarde (une seule fois). Les têtes ne comptent plus : on part du Basile de
        /// départ. On garde les achats (sans publicité, Basile doré, Légendes : leurs pièces sont données) et le classement.
        /// Les anciens joueurs reçoivent des pièces selon les têtes qu'ils avaient (pour ne pas avoir l'impression de tout perdre).
        /// Renvoie les pièces données (0 pour un nouveau joueur).
        /// </summary>
        public static int Start(Profile p)
        {
            if (p.avatarSeason >= Current) return 0;
            p.avatarSeason = Current;
            p.seasonXp = 0;
            p.seasonClaimed.Clear();
            if (p.avatarItems == null) p.avatarItems = new List<string>();
            p.avatar = AvatarCatalog.Default;
            int heads = p.unlockedHeads != null ? Math.Max(0, p.unlockedHeads.Count - 1) : 0;
            int gift = Math.Min(MaxWelcomeCoins, heads * WelcomeCoinsPerHead);
            if (gift > 0) Wallet.Add(p, gift);
            p.seasonWelcomeCoins = gift;
            AvatarCatalog.CheckEarned(p);
            // Basile doré : il garde son look doré dès le départ.
            if (p.ownedProducts.Contains(Shop.Starter))
            {
                p.avatar.skin = AvatarCatalog.GoldenSkin;
                p.avatar.top = 13;
                p.avatar.topColor = AvatarCatalog.GoldColor;
                p.avatar.accessory = (int)Accessory.Sunglasses;
                AvatarCatalog.Grant(p, "acc.Sunglasses");
            }
            AvatarCatalog.Sanitize(p);
            return gift;
        }

        public const int WelcomeCoinsPerHead = 150, MaxWelcomeCoins = 6000;

        /// <summary>XP de partie : elle fait aussi avancer la saison.</summary>
        public static void AddXp(Profile p, int xp)
        {
            if (p.avatarSeason >= 1) p.seasonXp += Math.Max(0, xp);
        }
    }

    // =====================================================================================================================
    // Boutique du jour : quatre pièces à acheter, tirées chaque jour parmi celles que le joueur n'a pas.
    // =====================================================================================================================
    public static class DailyShop
    {
        public const int Size = 4;

        public static List<AvatarItem> Offers(Profile p, string dayKey)
        {
            var pool = new List<AvatarItem>();
            foreach (var it in AvatarCatalog.All)
                if (it.Unlock == ItemUnlock.Coins && !it.IsColor && !AvatarCatalog.Owns(p, it)) pool.Add(it);
            var rng = new GameRng(GameRng.HashSeed("daily-shop-" + dayKey + "-" + p.playerId));
            var pick = new List<AvatarItem>();
            while (pick.Count < Size && pool.Count > 0)
            {
                int i = (int)(rng.NextFloat() * pool.Count) % pool.Count;
                pick.Add(pool[i]);
                pool.RemoveAt(i);
            }
            return pick;
        }
    }
}
