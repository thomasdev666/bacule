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
    public enum AvatarTab
    {
        Skin, Hair, Top, Bottom, Shoes,
        /// <summary>Chapeaux et coiffes (les autres accessoires ont leur propre onglet depuis la saison détaillée).</summary>
        Accessory,
        Plank, Emote,
        // Mon Basile détaillé : le visage pièce par pièce, puis barbe, lunettes et détails. Toujours ajouter à la fin.
        Face, Eyes, Brows, Nose, Mouth, Beard, Eyewear, Mark,
    }

    /// <summary>Comment une pièce se débloque.</summary>
    /// <summary>Ordre des pièces dans Mon Basile (sauvegardé : ajouter à la fin).</summary>
    public enum AvatarSort { Style, Owned, Rarity, Price }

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
        Chest,     // seulement dans les coffres légendaires
        Pass,      // palier UnlockValue de la voie Premium du passe de saison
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
    public enum EmotePose
    {
        Victory, Standing, Relaxed, Wave, Strong, Crossed, Shrug,
        // Passe de saison. Toujours ajouter à la fin : les valeurs sont sauvegardées.
        Peace, Heart, Salute, Dab, Hero,
    }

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
        // Mon Basile détaillé (0 = le visage de départ). Accessoires : valeurs d'Accessory, un par emplacement.
        public int eyewear, beard, mark;
        /// <summary>Couleur du chapeau : 0 = sa couleur d'origine, k = couleur de vêtement k − 1.</summary>
        public int hatColor;
        public int face, eyes, eyeColor, brows, browColor, nose, mouth, lipColor;

        public AvatarState Clone() => (AvatarState)MemberwiseClone();

        /// <summary>Code court et stable (nom de fichier des images en cache, comparaison) : chiffres et tirets seulement.</summary>
        public string Code => $"{skin}-{hair}-{hairColor}-{top}-{topColor}-{bottom}-{bottomColor}-{shoe}-{shoeColor}-{accessory}" +
            $"-{eyewear}-{beard}-{mark}-{hatColor}-{face}-{eyes}-{eyeColor}-{brows}-{browColor}-{nose}-{mouth}-{lipColor}";

        /// <summary>Code du corps seul (peau et tenue) : changer le visage ne redessine pas le corps.</summary>
        public string BodyCode => $"{skin}-0-0-{top}-{topColor}-{bottom}-{bottomColor}-{shoe}-{shoeColor}-0";
    }

    public static class AvatarCatalog
    {
        // ------------------------------------------------------------------ Palettes (toujours ajouter à la fin)
        public static readonly string[] Skins = { "#FFD9B3", "#F1C27D", "#E0AC69", "#C68642", "#8D5524", "#FFE7D1", "#5C3A21", "#FFD45A", "#A8E6CF",
            // Vestiaire 2.0 : sept teintes naturelles de plus, puis cinq peaux de fantaisie. Toujours ajouter à la fin.
            "#F6DFC8", "#F8C9A4", "#D8A878", "#B47848", "#9B5E38", "#734A2E", "#3F281B",
            "#9CCBFF", "#CDB7FF", "#FFB5D4", "#C9D3E0", "#F2836B" };
        /// <summary>Premières peaux de fantaisie (bleu, lilas, rose, robot, diablotin) : elles se gagnent en jouant, jamais avec des pièces.</summary>
        public const int FirstFancySkin = 16;
        /// <summary>Peaux réservées (doré, extraterrestre) : toutes les autres sont gratuites, jamais vendues.</summary>
        public const int GoldenSkin = 7, AlienSkin = 8;
        public static readonly string[] HairColors = { "#6B3E26", "#1B1B24", "#F4C430", "#C8551E", "#D9D9D9", "#12B5A6", "#F25CA2", "#9B5DE5", "#3A86FF", "#E9B824",
            "#A0673A", "#F2EAD8", "#8E1B2A", "#3DDC97" };
        /// <summary>Couleurs de cheveux offertes (les naturelles) ; les autres s'achètent en pièces.</summary>
        static bool FreeHairColor(int i) => i < 5 || i == 10 || i == 11;
        public static readonly string[] ClothColors =
        {
            "#E63946", "#3A86FF", "#06D6A0", "#FFB703", "#2B2D42", "#F1FAEE", "#6C757D",
            "#8338EC", "#FF006E", "#F77F00", "#3D5A80", "#FFD45A",
            "#F25CA2", "#3CC9C0", "#9BD34A", "#5B3FD9",
        };
        public const int GoldColor = 11;
        // Visage : la position 0 est toujours « de départ » (yeux marron, sourcils bruns, pas de rouge à lèvres).
        public static readonly string[] EyeColors = { "#7A4A2A", "#3B2314", "#2E9E5B", "#3A86FF", "#7FB7E6", "#8A8D91", "#C98B2B", "#9B5DE5", "#E63946" };
        public static readonly string[] BrowColors = { "#4A3426", "#1B1B24", "#8B5A2B", "#C8551E", "#E0B030", "#BFBFBF", "#F25CA2", "#3A86FF" };
        public static readonly string[] LipColors = { "#D9A08B", "#D7263D", "#E63973", "#C9184A", "#F77F00", "#8E2B5C", "#7B3F2A", "#2B2D42" };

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
            new TopDef { Top = Top.Hoodie, Emblem = Emblem.Heart },                  // 15 Sweat cœur
            new TopDef { Top = Top.Hoodie, Motif = Motif.Stars },                    // 16 Sweat étoilé
            new TopDef { Top = Top.TShirt, Emblem = Emblem.Star },                   // 17 T-shirt étoile
            new TopDef { Top = Top.TShirt, Motif = Motif.Stripes },                  // 18 Marinière
            new TopDef { Top = Top.Tank, Motif = Motif.Stripes },                    // 19 Débardeur rayé
            new TopDef { Top = Top.Sweater, Emblem = Emblem.Heart },                 // 20 Pull cœur
            new TopDef { Top = Top.Sweater, Motif = Motif.Plaid },                   // 21 Pull à carreaux
            new TopDef { Top = Top.Jersey, Emblem = Emblem.Bolt },                   // 22 Maillot éclair
            new TopDef { Top = Top.Jersey, Motif = Motif.Stripes },                  // 23 Maillot rayé
            new TopDef { Top = Top.Shirt, Motif = Motif.Dots },                      // 24 Chemise à pois
            new TopDef { Top = Top.Shirt, Motif = Motif.Pinstripe },                 // 25 Chemise rayée
            new TopDef { Top = Top.Jacket, Emblem = Emblem.Star },                   // 26 Blouson étoile
            new TopDef { Top = Top.Jacket, Motif = Motif.Plaid },                    // 27 Veste à carreaux
            new TopDef { Top = Top.Hoodie, Emblem = Emblem.Moon },                   // 28 Sweat lune
            new TopDef { Top = Top.Suit },                                           // 29 Costume
            new TopDef { Top = Top.Robe, Emblem = Emblem.Moon },                     // 30 Robe lunaire
            new TopDef { Top = Top.Dress, Motif = Motif.Dots },                      // 31 Robe à pois
            new TopDef { Top = Top.Jersey, Emblem = Emblem.Heart },                  // 32 Maillot cœur
            new TopDef { Top = Top.Space, Emblem = Emblem.Star },                    // 33 Combinaison étoile
            new TopDef { Top = Top.TShirt, Emblem = Emblem.Moon },                   // 34 T-shirt lune
            // Passes de saison : nouveaux motifs (chevrons, camouflage, flammes) et nouveaux écussons.
            new TopDef { Top = Top.TShirt, Motif = Motif.Flames },                   // 35 T-shirt flammes
            new TopDef { Top = Top.Hoodie, Motif = Motif.Camo },                     // 36 Sweat camouflage
            new TopDef { Top = Top.Sweater, Motif = Motif.Zigzag },                  // 37 Pull zigzag
            new TopDef { Top = Top.Jersey, Motif = Motif.Flames },                   // 38 Maillot flammes
            new TopDef { Top = Top.Jacket, Motif = Motif.Camo },                     // 39 Veste camouflage
            new TopDef { Top = Top.Hoodie, Emblem = Emblem.Flame },                  // 40 Sweat flamme
            new TopDef { Top = Top.TShirt, Emblem = Emblem.Diamond },                // 41 T-shirt diamant
            new TopDef { Top = Top.Sweater, Emblem = Emblem.Planet },                // 42 Pull planète
            new TopDef { Top = Top.Space, Emblem = Emblem.Planet },                  // 43 Tenue planète
            new TopDef { Top = Top.Shirt, Motif = Motif.Zigzag },                    // 44 Chemise zigzag
            new TopDef { Top = Top.Robe, Motif = Motif.Flames },                     // 45 Robe de feu
            new TopDef { Top = Top.Tank, Motif = Motif.Zigzag },                     // 46 Débardeur zigzag
            // Vestiaire 2.0 : damier, cœurs, vagues, losanges, léopard, fleurs, arc-en-ciel et huit nouveaux écussons.
            new TopDef { Top = Top.TShirt, Emblem = Emblem.Smiley },                 // 47 T-shirt smiley
            new TopDef { Top = Top.TShirt, Motif = Motif.Checker },                  // 48 T-shirt damier
            new TopDef { Top = Top.Shirt, Motif = Motif.Flowers },                   // 49 Chemise à fleurs
            new TopDef { Top = Top.Sweater, Motif = Motif.Argyle },                  // 50 Pull losanges
            new TopDef { Top = Top.Hoodie, Motif = Motif.Leopard },                  // 51 Sweat léopard
            new TopDef { Top = Top.TShirt, Motif = Motif.Waves },                    // 52 T-shirt vagues
            new TopDef { Top = Top.Sweater, Motif = Motif.Hearts },                  // 53 Pull à cœurs
            new TopDef { Top = Top.Jersey, Emblem = Emblem.Ball },                   // 54 Maillot ballon
            new TopDef { Top = Top.Hoodie, Emblem = Emblem.Paw },                    // 55 Sweat patte
            new TopDef { Top = Top.TShirt, Emblem = Emblem.Note },                   // 56 T-shirt musique
            new TopDef { Top = Top.Tank, Emblem = Emblem.Sun },                      // 57 Débardeur soleil
            new TopDef { Top = Top.Sweater, Emblem = Emblem.Anchor },                // 58 Pull marin
            new TopDef { Top = Top.Hoodie, Emblem = Emblem.Rocket },                 // 59 Sweat fusée
            new TopDef { Top = Top.TShirt, Emblem = Emblem.Clover },                 // 60 T-shirt trèfle
            new TopDef { Top = Top.TShirt, Motif = Motif.Rainbow },                  // 61 T-shirt arc-en-ciel
            new TopDef { Top = Top.Jacket, Motif = Motif.Leopard },                  // 62 Blouson léopard
            new TopDef { Top = Top.Dress, Motif = Motif.Hearts },                    // 63 Robe à cœurs
            new TopDef { Top = Top.Dress, Motif = Motif.Flowers },                   // 64 Robe à fleurs
            new TopDef { Top = Top.Jacket, Motif = Motif.Checker },                  // 65 Veste damier
            new TopDef { Top = Top.Tank, Motif = Motif.Rainbow },                    // 66 Débardeur arc-en-ciel
            new TopDef { Top = Top.Shirt, Motif = Motif.Hearts },                    // 67 Chemise à cœurs
            new TopDef { Top = Top.Jersey, Motif = Motif.Checker },                  // 68 Maillot damier
            new TopDef { Top = Top.Hoodie, Motif = Motif.Waves },                    // 69 Sweat vagues
            new TopDef { Top = Top.Sweater, Emblem = Emblem.Smiley },                // 70 Pull smiley
        };

        // ------------------------------------------------------------------ Pièces
        static readonly List<AvatarItem> _items = Build();
        public static IReadOnlyList<AvatarItem> All => _items;

        /// <summary>
        /// Prix en pièces : jusqu'à 500 un objet commun (un à deux jours de jeu), à partir de 1 000 un objet rare, à
        /// partir de 4 000 un objet épique (une dizaine de jours). Les couleurs : 600 pour une couleur vive, 1 500 pour
        /// une couleur originale, 2 000 pour des yeux d'une couleur qui n'existe pas.
        /// </summary>
        public const int RarePrice = 1000, EpicPrice = 4000;
        public const int ColorPrice = 600, SpecialColorPrice = 1500, EyeColorPrice = 2000;

        static AvatarItem I(string key, AvatarTab tab, int value, string fr, string en, ItemUnlock unlock = ItemUnlock.Free, int unlockValue = 0, Rarity? rarity = null)
        {
            var r = rarity ?? (unlock == ItemUnlock.Free ? Rarity.Common
                : unlock == ItemUnlock.Coins ? (unlockValue >= EpicPrice ? Rarity.Epic : unlockValue >= RarePrice ? Rarity.Rare : Rarity.Common)
                : unlock == ItemUnlock.Golden || unlock == ItemUnlock.Legends ? Rarity.Legendary
                : Rarity.Epic);
            return new AvatarItem { Key = key, Tab = tab, Value = value, NameFr = fr, NameEn = en, Unlock = unlock, UnlockValue = unlockValue, Rarity = r };
        }

        static List<AvatarItem> Build()
        {
            var l = new List<AvatarItem>();
            // Peaux : toutes gratuites (jamais vendues), sauf le doré (offre de départ) et l'extraterrestre (saison).
            string[] skinFr = { "Claire", "Dorée", "Miel", "Caramel", "Brune", "Rosée", "Ébène", "Or", "Extraterrestre",
                "Ivoire", "Pêche", "Sable", "Noisette", "Châtaigne", "Cacao", "Nuit", "Bleu ciel", "Lilas", "Rose bonbon", "Robot", "Diablotin" };
            string[] skinEn = { "Light", "Golden", "Honey", "Caramel", "Brown", "Rosy", "Ebony", "Gold", "Alien",
                "Ivory", "Peach", "Sand", "Hazelnut", "Chestnut", "Cocoa", "Night", "Sky blue", "Lilac", "Candy pink", "Robot", "Imp" };
            // Peaux de fantaisie : un niveau, un score ou des duels gagnés (dans l'ordre des teintes).
            var fancy = new[] { (ItemUnlock.Level, 9), (ItemUnlock.Level, 16), (ItemUnlock.Score, 6000), (ItemUnlock.DuelWins, 8), (ItemUnlock.Score, 12000) };
            for (int i = 0; i < Skins.Length; i++)
            {
                if (i >= FirstFancySkin) { l.Add(I("skin." + i, AvatarTab.Skin, i, skinFr[i], skinEn[i], fancy[i - FirstFancySkin].Item1, fancy[i - FirstFancySkin].Item2)); continue; }
                l.Add(I("skin." + i, AvatarTab.Skin, i, skinFr[i], skinEn[i],
                    i == GoldenSkin ? ItemUnlock.Golden : i == AlienSkin ? ItemUnlock.Season : ItemUnlock.Free, i == AlienSkin ? 30 : 0));
            }

            // Coiffures (valeur = HairStyle).
            l.Add(I("hair.Short", AvatarTab.Hair, (int)HairStyle.Short, "Court", "Short"));
            l.Add(I("hair.Swoosh", AvatarTab.Hair, (int)HairStyle.Swoosh, "Mèche", "Swoosh"));
            l.Add(I("hair.Curly", AvatarTab.Hair, (int)HairStyle.Curly, "Frisé", "Curly"));
            l.Add(I("hair.Long", AvatarTab.Hair, (int)HairStyle.Long, "Longs", "Long"));
            l.Add(I("hair.None", AvatarTab.Hair, (int)HairStyle.None, "Rasé", "Shaved"));
            l.Add(I("hair.Spiky", AvatarTab.Hair, (int)HairStyle.Spiky, "Hérissé", "Spiky", ItemUnlock.Coins, 800));
            l.Add(I("hair.Bun", AvatarTab.Hair, (int)HairStyle.Bun, "Chignon", "Bun", ItemUnlock.Coins, 800));
            l.Add(I("hair.Pigtails", AvatarTab.Hair, (int)HairStyle.Pigtails, "Couettes", "Pigtails", ItemUnlock.Coins, 1300));
            l.Add(I("hair.Curls", AvatarTab.Hair, (int)HairStyle.Curls, "Boucles", "Curls", ItemUnlock.Coins, 1300));
            l.Add(I("hair.Mohawk", AvatarTab.Hair, (int)HairStyle.Mohawk, "Iroquoise", "Mohawk", ItemUnlock.Level, 8));
            l.Add(I("hair.Afro", AvatarTab.Hair, (int)HairStyle.Afro, "Afro", "Afro", ItemUnlock.Score, 2500));
            l.Add(I("hair.Cascade", AvatarTab.Hair, (int)HairStyle.Cascade, "Tresse", "Braid", ItemUnlock.Season, 15, Rarity.Legendary));
            l.Add(I("hair.Bob", AvatarTab.Hair, (int)HairStyle.Bob, "Carré", "Bob"));
            l.Add(I("hair.Ponytail", AvatarTab.Hair, (int)HairStyle.Ponytail, "Queue de cheval", "Ponytail"));
            l.Add(I("hair.Buzz", AvatarTab.Hair, (int)HairStyle.Buzz, "Très court", "Buzz cut"));
            l.Add(I("hair.SidePart", AvatarTab.Hair, (int)HairStyle.SidePart, "Raie sur le côté", "Side part"));
            l.Add(I("hair.Wavy", AvatarTab.Hair, (int)HairStyle.Wavy, "Ondulés", "Wavy", ItemUnlock.Coins, 800));
            l.Add(I("hair.Quiff", AvatarTab.Hair, (int)HairStyle.Quiff, "Banane", "Quiff", ItemUnlock.Coins, 800));
            l.Add(I("hair.FlatTop", AvatarTab.Hair, (int)HairStyle.FlatTop, "Brosse", "Flat top", ItemUnlock.Coins, 1000));
            l.Add(I("hair.Emo", AvatarTab.Hair, (int)HairStyle.Emo, "Mèche longue", "Long fringe", ItemUnlock.Coins, 1000));
            l.Add(I("hair.Braids", AvatarTab.Hair, (int)HairStyle.Braids, "Nattes", "Braids", ItemUnlock.Coins, 1300));
            l.Add(I("hair.Bangs", AvatarTab.Hair, (int)HairStyle.Bangs, "Frange", "Bangs", ItemUnlock.Season, 2));
            l.Add(I("hair.Dreads", AvatarTab.Hair, (int)HairStyle.Dreads, "Locks", "Locs", ItemUnlock.Season, 17));
            l.Add(I("hair.SpaceBuns", AvatarTab.Hair, (int)HairStyle.SpaceBuns, "Macarons", "Space buns", ItemUnlock.Season, 23));

            // Hauts (valeur = position dans Tops).
            l.Add(I("top.0", AvatarTab.Top, 0, "T-shirt", "T-shirt"));
            l.Add(I("top.1", AvatarTab.Top, 1, "Débardeur", "Tank top"));
            l.Add(I("top.2", AvatarTab.Top, 2, "Sweat éclair", "Bolt hoodie"));
            l.Add(I("top.9", AvatarTab.Top, 9, "T-shirt à pois", "Polka-dot tee", ItemUnlock.Coins, 400));
            l.Add(I("top.3", AvatarTab.Top, 3, "Pull rayé", "Striped sweater", ItemUnlock.Coins, 500));
            l.Add(I("top.5", AvatarTab.Top, 5, "Chemise", "Shirt", ItemUnlock.Coins, 500));
            l.Add(I("top.4", AvatarTab.Top, 4, "Maillot", "Jersey", ItemUnlock.Coins, 800));
            l.Add(I("top.6", AvatarTab.Top, 6, "Bûcheron", "Plaid shirt", ItemUnlock.Coins, 1000));
            l.Add(I("top.7", AvatarTab.Top, 7, "Blouson", "Jacket", ItemUnlock.Coins, 1600));
            l.Add(I("top.11", AvatarTab.Top, 11, "Robe de fête", "Party dress", ItemUnlock.Coins, 2600));
            l.Add(I("top.8", AvatarTab.Top, 8, "Pull étoilé", "Starry sweater", ItemUnlock.Level, 5));
            l.Add(I("top.12", AvatarTab.Top, 12, "Robe magique", "Wizard robe", ItemUnlock.DuelWins, 10));
            l.Add(I("top.14", AvatarTab.Top, 14, "Costume rayé", "Pinstripe suit", ItemUnlock.DuelWins, 25, Rarity.Legendary));
            l.Add(I("top.10", AvatarTab.Top, 10, "Tenue spatiale", "Space suit", ItemUnlock.Season, 20, Rarity.Legendary));
            l.Add(I("top.13", AvatarTab.Top, 13, "Maillot doré", "Golden jersey", ItemUnlock.Golden));
            l.Add(I("top.17", AvatarTab.Top, 17, "T-shirt étoile", "Star tee"));
            l.Add(I("top.19", AvatarTab.Top, 19, "Débardeur rayé", "Striped tank", ItemUnlock.Coins, 300));
            l.Add(I("top.18", AvatarTab.Top, 18, "Marinière", "Sailor tee", ItemUnlock.Coins, 400));
            l.Add(I("top.15", AvatarTab.Top, 15, "Sweat cœur", "Heart hoodie", ItemUnlock.Coins, 500));
            l.Add(I("top.20", AvatarTab.Top, 20, "Pull cœur", "Heart sweater", ItemUnlock.Coins, 500));
            l.Add(I("top.21", AvatarTab.Top, 21, "Pull à carreaux", "Plaid sweater", ItemUnlock.Coins, 800));
            l.Add(I("top.22", AvatarTab.Top, 22, "Maillot éclair", "Bolt jersey", ItemUnlock.Coins, 800));
            l.Add(I("top.24", AvatarTab.Top, 24, "Chemise à pois", "Polka-dot shirt", ItemUnlock.Coins, 800));
            l.Add(I("top.25", AvatarTab.Top, 25, "Chemise rayée", "Striped shirt", ItemUnlock.Coins, 800));
            l.Add(I("top.16", AvatarTab.Top, 16, "Sweat étoilé", "Starry hoodie", ItemUnlock.Coins, 1000));
            l.Add(I("top.23", AvatarTab.Top, 23, "Maillot rayé", "Striped jersey", ItemUnlock.Coins, 1000));
            l.Add(I("top.26", AvatarTab.Top, 26, "Blouson étoile", "Star jacket", ItemUnlock.Coins, 2000));
            l.Add(I("top.27", AvatarTab.Top, 27, "Veste tartan", "Plaid jacket", ItemUnlock.Coins, 2300));
            l.Add(I("top.31", AvatarTab.Top, 31, "Robe à pois", "Polka-dot dress", ItemUnlock.Coins, 3000));
            l.Add(I("top.29", AvatarTab.Top, 29, "Costume", "Suit", ItemUnlock.Coins, 4000));
            l.Add(I("top.34", AvatarTab.Top, 34, "T-shirt lune", "Moon tee", ItemUnlock.Level, 3));
            l.Add(I("top.28", AvatarTab.Top, 28, "Sweat lune", "Moon hoodie", ItemUnlock.Season, 8));
            l.Add(I("top.32", AvatarTab.Top, 32, "Maillot cœur", "Heart jersey", ItemUnlock.Season, 19));
            l.Add(I("top.33", AvatarTab.Top, 33, "Tenue étoilée", "Star space suit", ItemUnlock.Season, 28, Rarity.Legendary));
            l.Add(I("top.30", AvatarTab.Top, 30, "Robe lunaire", "Moon robe", ItemUnlock.Chest));
            l.Add(I("top.35", AvatarTab.Top, 35, "T-shirt flammes", "Flame tee", ItemUnlock.Pass, 3));
            l.Add(I("top.36", AvatarTab.Top, 36, "Sweat camo", "Camo hoodie", ItemUnlock.Pass, 9));
            l.Add(I("top.37", AvatarTab.Top, 37, "Pull zigzag", "Zigzag sweater", ItemUnlock.Season, 3));
            l.Add(I("top.38", AvatarTab.Top, 38, "Maillot flammes", "Flame jersey", ItemUnlock.Pass, 14));
            l.Add(I("top.39", AvatarTab.Top, 39, "Veste camo", "Camo jacket", ItemUnlock.Coins, 1000));
            l.Add(I("top.40", AvatarTab.Top, 40, "Sweat flamme", "Flame hoodie", ItemUnlock.Coins, 800));
            l.Add(I("top.41", AvatarTab.Top, 41, "T-shirt diamant", "Diamond tee", ItemUnlock.Pass, 28, Rarity.Legendary));
            l.Add(I("top.42", AvatarTab.Top, 42, "Pull planète", "Planet sweater", ItemUnlock.Pass, 19));
            l.Add(I("top.43", AvatarTab.Top, 43, "Tenue planète", "Planet suit", ItemUnlock.Coins, 1600));
            l.Add(I("top.44", AvatarTab.Top, 44, "Chemise zigzag", "Zigzag shirt", ItemUnlock.Coins, 500));
            l.Add(I("top.45", AvatarTab.Top, 45, "Robe de feu", "Fire robe", ItemUnlock.Pass, 24));
            l.Add(I("top.46", AvatarTab.Top, 46, "Débardeur zig", "Zigzag tank", ItemUnlock.Coins, 300));
            // Vestiaire 2.0 (hauts).
            l.Add(I("top.47", AvatarTab.Top, 47, "T-shirt smiley", "Smiley tee", ItemUnlock.Coins, 400));
            l.Add(I("top.48", AvatarTab.Top, 48, "T-shirt damier", "Checker tee", ItemUnlock.Coins, 500));
            l.Add(I("top.49", AvatarTab.Top, 49, "Chemise à fleurs", "Flower shirt", ItemUnlock.Coins, 1000));
            l.Add(I("top.50", AvatarTab.Top, 50, "Pull losanges", "Argyle sweater", ItemUnlock.Coins, 800));
            l.Add(I("top.51", AvatarTab.Top, 51, "Sweat léopard", "Leopard hoodie", ItemUnlock.Coins, 1300));
            l.Add(I("top.52", AvatarTab.Top, 52, "T-shirt vagues", "Wave tee", ItemUnlock.Coins, 400));
            l.Add(I("top.53", AvatarTab.Top, 53, "Pull à cœurs", "Hearts sweater", ItemUnlock.Coins, 800));
            l.Add(I("top.54", AvatarTab.Top, 54, "Maillot ballon", "Ball jersey", ItemUnlock.DuelWins, 15));
            l.Add(I("top.55", AvatarTab.Top, 55, "Sweat patte", "Paw hoodie", ItemUnlock.Coins, 500));
            l.Add(I("top.56", AvatarTab.Top, 56, "T-shirt musique", "Music tee", ItemUnlock.Coins, 300));
            l.Add(I("top.57", AvatarTab.Top, 57, "Débardeur soleil", "Sun tank", ItemUnlock.Coins, 300));
            l.Add(I("top.58", AvatarTab.Top, 58, "Pull marin", "Sailor sweater", ItemUnlock.Coins, 500));
            l.Add(I("top.59", AvatarTab.Top, 59, "Sweat fusée", "Rocket hoodie", ItemUnlock.Level, 18));
            l.Add(I("top.60", AvatarTab.Top, 60, "T-shirt trèfle", "Clover tee", ItemUnlock.Coins, 400));
            l.Add(I("top.61", AvatarTab.Top, 61, "T-shirt arc-en-ciel", "Rainbow tee", ItemUnlock.Coins, 1000));
            l.Add(I("top.62", AvatarTab.Top, 62, "Blouson léopard", "Leopard jacket", ItemUnlock.Coins, 2600));
            l.Add(I("top.63", AvatarTab.Top, 63, "Robe à cœurs", "Hearts dress", ItemUnlock.Coins, 2000));
            l.Add(I("top.64", AvatarTab.Top, 64, "Robe à fleurs", "Flower dress", ItemUnlock.Coins, 2300));
            l.Add(I("top.65", AvatarTab.Top, 65, "Veste damier", "Checker jacket", ItemUnlock.Coins, 1600));
            l.Add(I("top.66", AvatarTab.Top, 66, "Débardeur arc-en-ciel", "Rainbow tank", ItemUnlock.Coins, 800));
            l.Add(I("top.67", AvatarTab.Top, 67, "Chemise à cœurs", "Hearts shirt", ItemUnlock.Coins, 800));
            l.Add(I("top.68", AvatarTab.Top, 68, "Maillot damier", "Checker jersey", ItemUnlock.Score, 15000));
            l.Add(I("top.69", AvatarTab.Top, 69, "Sweat vagues", "Wave hoodie", ItemUnlock.Coins, 800));
            l.Add(I("top.70", AvatarTab.Top, 70, "Pull smiley", "Smiley sweater", ItemUnlock.Level, 22));

            // Bas (valeur = Bottom).
            l.Add(I("bottom.Shorts", AvatarTab.Bottom, (int)Bottom.Shorts, "Short", "Shorts"));
            l.Add(I("bottom.Joggers", AvatarTab.Bottom, (int)Bottom.Joggers, "Jogging", "Joggers"));
            l.Add(I("bottom.Jeans", AvatarTab.Bottom, (int)Bottom.Jeans, "Jean", "Jeans", ItemUnlock.Coins, 400));
            l.Add(I("bottom.Trousers", AvatarTab.Bottom, (int)Bottom.Trousers, "Pantalon", "Trousers", ItemUnlock.Coins, 500));
            l.Add(I("bottom.Skirt", AvatarTab.Bottom, (int)Bottom.Skirt, "Jupe plissée", "Pleated skirt", ItemUnlock.Coins, 800));
            l.Add(I("bottom.Cargo", AvatarTab.Bottom, (int)Bottom.Cargo, "Bermuda cargo", "Cargo shorts", ItemUnlock.Season, 14));
            l.Add(I("bottom.Baggy", AvatarTab.Bottom, (int)Bottom.Baggy, "Pantalon large", "Baggy pants", ItemUnlock.Pass, 12));
            // Vestiaire 2.0 (bas).
            l.Add(I("bottom.RippedJeans", AvatarTab.Bottom, (int)Bottom.RippedJeans, "Jean troué", "Ripped jeans", ItemUnlock.Coins, 800));
            l.Add(I("bottom.TrackPants", AvatarTab.Bottom, (int)Bottom.TrackPants, "Survêtement", "Track pants", ItemUnlock.Coins, 500));
            l.Add(I("bottom.CamoPants", AvatarTab.Bottom, (int)Bottom.CamoPants, "Treillis", "Camo pants", ItemUnlock.Coins, 1000));
            l.Add(I("bottom.PlaidPants", AvatarTab.Bottom, (int)Bottom.PlaidPants, "Pantalon à carreaux", "Plaid pants", ItemUnlock.Coins, 800));
            l.Add(I("bottom.Pyjama", AvatarTab.Bottom, (int)Bottom.Pyjama, "Pyjama étoilé", "Star pyjamas", ItemUnlock.Coins, 500));
            l.Add(I("bottom.FlamePants", AvatarTab.Bottom, (int)Bottom.FlamePants, "Pantalon flammes", "Flame pants", ItemUnlock.Score, 20000));
            l.Add(I("bottom.LeopardPants", AvatarTab.Bottom, (int)Bottom.LeopardPants, "Pantalon léopard", "Leopard pants", ItemUnlock.Coins, 1600));
            l.Add(I("bottom.CheckerPants", AvatarTab.Bottom, (int)Bottom.CheckerPants, "Pantalon damier", "Checker pants", ItemUnlock.Coins, 1300));
            l.Add(I("bottom.DenimShorts", AvatarTab.Bottom, (int)Bottom.DenimShorts, "Short en jean", "Denim shorts", ItemUnlock.Coins, 400));
            l.Add(I("bottom.SwimShorts", AvatarTab.Bottom, (int)Bottom.SwimShorts, "Short hawaïen", "Hawaiian shorts", ItemUnlock.Coins, 500));
            l.Add(I("bottom.StarShorts", AvatarTab.Bottom, (int)Bottom.StarShorts, "Short étoilé", "Star shorts", ItemUnlock.Level, 7));
            l.Add(I("bottom.Kilt", AvatarTab.Bottom, (int)Bottom.Kilt, "Kilt", "Kilt", ItemUnlock.Coins, 1000));
            l.Add(I("bottom.DotSkirt", AvatarTab.Bottom, (int)Bottom.DotSkirt, "Jupe à pois", "Polka-dot skirt", ItemUnlock.Coins, 1000));

            // Chaussures (valeur = Shoe).
            l.Add(I("shoe.Sneakers", AvatarTab.Shoes, (int)Shoe.Sneakers, "Baskets", "Sneakers"));
            l.Add(I("shoe.HighTops", AvatarTab.Shoes, (int)Shoe.HighTops, "Montantes", "High-tops", ItemUnlock.Coins, 500));
            l.Add(I("shoe.Flats", AvatarTab.Shoes, (int)Shoe.Flats, "Ballerines", "Flats", ItemUnlock.Coins, 500));
            l.Add(I("shoe.Dress", AvatarTab.Shoes, (int)Shoe.Dress, "Souliers", "Dress shoes", ItemUnlock.Coins, 800));
            l.Add(I("shoe.Boots", AvatarTab.Shoes, (int)Shoe.Boots, "Bottes", "Boots", ItemUnlock.Coins, 1000));
            l.Add(I("shoe.Slides", AvatarTab.Shoes, (int)Shoe.Slides, "Claquettes", "Slides", ItemUnlock.Season, 9));
            l.Add(I("shoe.RainBoots", AvatarTab.Shoes, (int)Shoe.RainBoots, "Bottes de pluie", "Rain boots", ItemUnlock.Pass, 18));
            l.Add(I("shoe.Runners", AvatarTab.Shoes, (int)Shoe.Runners, "Running", "Running shoes", ItemUnlock.Pass, 7));
            // Vestiaire 2.0 (chaussures).
            l.Add(I("shoe.Skate", AvatarTab.Shoes, (int)Shoe.Skate, "Baskets de skate", "Skate shoes", ItemUnlock.Coins, 500));
            l.Add(I("shoe.Velcro", AvatarTab.Shoes, (int)Shoe.Velcro, "Baskets à scratch", "Velcro sneakers", ItemUnlock.Coins, 300));
            l.Add(I("shoe.FlameKicks", AvatarTab.Shoes, (int)Shoe.FlameKicks, "Baskets flammes", "Flame kicks", ItemUnlock.Coins, 2000));
            l.Add(I("shoe.Loafers", AvatarTab.Shoes, (int)Shoe.Loafers, "Mocassins", "Loafers", ItemUnlock.Coins, 800));
            l.Add(I("shoe.Cowboy", AvatarTab.Shoes, (int)Shoe.Cowboy, "Santiags", "Cowboy boots", ItemUnlock.Coins, 1300));
            l.Add(I("shoe.FurBoots", AvatarTab.Shoes, (int)Shoe.FurBoots, "Bottes fourrées", "Fur boots", ItemUnlock.Coins, 1000));
            l.Add(I("shoe.Bunny", AvatarTab.Shoes, (int)Shoe.Bunny, "Chaussons lapin", "Bunny slippers", ItemUnlock.Coins, 1600));
            l.Add(I("shoe.Winged", AvatarTab.Shoes, (int)Shoe.Winged, "Baskets ailées", "Winged sneakers", ItemUnlock.DuelWins, 40));

            // Chapeaux et coiffes (valeur = Accessory). Les clés gardent « acc. » : elles sont sauvegardées.
            l.Add(I("acc.None", AvatarTab.Accessory, (int)Accessory.None, "Aucun", "None"));
            l.Add(I("acc.Headband", AvatarTab.Accessory, (int)Accessory.Headband, "Bandeau", "Headband"));
            l.Add(I("acc.Cap", AvatarTab.Accessory, (int)Accessory.Cap, "Casquette", "Cap", ItemUnlock.Coins, 400));
            l.Add(I("acc.Beanie", AvatarTab.Accessory, (int)Accessory.Beanie, "Bonnet", "Beanie", ItemUnlock.Coins, 400));
            l.Add(I("acc.Bow", AvatarTab.Accessory, (int)Accessory.Bow, "Nœud", "Bow", ItemUnlock.Coins, 400));
            l.Add(I("acc.Flower", AvatarTab.Accessory, (int)Accessory.Flower, "Fleur", "Flower", ItemUnlock.Coins, 500));
            l.Add(I("acc.PartyHat", AvatarTab.Accessory, (int)Accessory.PartyHat, "Fête", "Party hat", ItemUnlock.Coins, 800));
            l.Add(I("acc.Headphones", AvatarTab.Accessory, (int)Accessory.Headphones, "Casque audio", "Headphones", ItemUnlock.Coins, 1000));
            l.Add(I("acc.CatEars", AvatarTab.Accessory, (int)Accessory.CatEars, "Oreilles de chat", "Cat ears", ItemUnlock.Coins, 1300));
            l.Add(I("acc.Chef", AvatarTab.Accessory, (int)Accessory.Chef, "Toque", "Chef hat", ItemUnlock.Coins, 1600));
            l.Add(I("acc.TopHat", AvatarTab.Accessory, (int)Accessory.TopHat, "Haut-de-forme", "Top hat", ItemUnlock.Coins, 2600));
            l.Add(I("acc.Pirate", AvatarTab.Accessory, (int)Accessory.Pirate, "Pirate", "Pirate hat", ItemUnlock.Coins, 4000));
            l.Add(I("acc.Clover", AvatarTab.Accessory, (int)Accessory.Clover, "Trèfle", "Clover", ItemUnlock.Coins, 6000));
            l.Add(I("acc.Wizard", AvatarTab.Accessory, (int)Accessory.Wizard, "Magicien", "Wizard hat", ItemUnlock.Score, 5000));
            l.Add(I("acc.Crown", AvatarTab.Accessory, (int)Accessory.Crown, "Couronne", "Crown", ItemUnlock.Score, 10000, Rarity.Legendary));
            l.Add(I("acc.Viking", AvatarTab.Accessory, (int)Accessory.Viking, "Casque viking", "Viking helmet", ItemUnlock.Season, 10, Rarity.Legendary));
            l.Add(I("acc.Astronaut", AvatarTab.Accessory, (int)Accessory.Astronaut, "Astronaute", "Astronaut helmet", ItemUnlock.Legends));
            l.Add(I("acc.Antennas", AvatarTab.Accessory, (int)Accessory.Antennas, "Antennes", "Antennas", ItemUnlock.Legends));
            l.Add(I("acc.Unicorn", AvatarTab.Accessory, (int)Accessory.Unicorn, "Corne de licorne", "Unicorn horn", ItemUnlock.Legends));
            l.Add(I("acc.DevilHorns", AvatarTab.Accessory, (int)Accessory.DevilHorns, "Cornes", "Horns", ItemUnlock.Legends));
            l.Add(I("acc.Halo", AvatarTab.Accessory, (int)Accessory.Halo, "Auréole", "Halo", ItemUnlock.Legends));
            l.Add(I("acc.Bandana", AvatarTab.Accessory, (int)Accessory.Bandana, "Bandana", "Bandana", ItemUnlock.Season, 4));
            l.Add(I("acc.BackCap", AvatarTab.Accessory, (int)Accessory.BackCap, "À l'envers", "Backwards cap", ItemUnlock.Coins, 500));
            l.Add(I("acc.Beret", AvatarTab.Accessory, (int)Accessory.Beret, "Béret", "Beret", ItemUnlock.Coins, 500));
            l.Add(I("acc.BucketHat", AvatarTab.Accessory, (int)Accessory.BucketHat, "Bob", "Bucket hat", ItemUnlock.Coins, 500));
            l.Add(I("acc.StrawHat", AvatarTab.Accessory, (int)Accessory.StrawHat, "Paille", "Straw hat", ItemUnlock.Coins, 800));
            l.Add(I("acc.FlowerCrown", AvatarTab.Accessory, (int)Accessory.FlowerCrown, "Fleurs", "Flower crown", ItemUnlock.Coins, 1000));
            l.Add(I("acc.BunnyEars", AvatarTab.Accessory, (int)Accessory.BunnyEars, "Oreilles de lapin", "Bunny ears", ItemUnlock.Coins, 1300));
            l.Add(I("acc.SantaHat", AvatarTab.Accessory, (int)Accessory.SantaHat, "Bonnet de Noël", "Santa hat", ItemUnlock.Coins, 1600));
            l.Add(I("acc.Cowboy", AvatarTab.Accessory, (int)Accessory.Cowboy, "Cow-boy", "Cowboy hat", ItemUnlock.Coins, 1600));
            l.Add(I("acc.GradCap", AvatarTab.Accessory, (int)Accessory.GradCap, "Diplômé", "Graduation cap", ItemUnlock.Level, 15));
            l.Add(I("acc.Propeller", AvatarTab.Accessory, (int)Accessory.Propeller, "Hélice", "Propeller cap", ItemUnlock.Season, 26));
            l.Add(I("acc.BearEars", AvatarTab.Accessory, (int)Accessory.BearEars, "Oreilles d'ours", "Bear ears", ItemUnlock.Chest));
            l.Add(I("acc.Tiara", AvatarTab.Accessory, (int)Accessory.Tiara, "Diadème", "Tiara", ItemUnlock.Chest, 0, Rarity.Legendary));
            // Passe de saison (déblocages provisoires).
            l.Add(I("acc.Laurel", AvatarTab.Accessory, (int)Accessory.Laurel, "Lauriers d'or", "Golden laurel", ItemUnlock.Pass, 30, Rarity.Legendary));
            l.Add(I("acc.Knight", AvatarTab.Accessory, (int)Accessory.Knight, "Heaume", "Knight helmet", ItemUnlock.Pass, 10, Rarity.Legendary));
            l.Add(I("acc.DragonHood", AvatarTab.Accessory, (int)Accessory.DragonHood, "Capuche dragon", "Dragon hood", ItemUnlock.Pass, 15, Rarity.Legendary));
            l.Add(I("acc.IceCrown", AvatarTab.Accessory, (int)Accessory.IceCrown, "Couronne gelée", "Ice crown", ItemUnlock.Pass, 20, Rarity.Legendary));
            l.Add(I("acc.Ninja", AvatarTab.Accessory, (int)Accessory.Ninja, "Bandeau ninja", "Ninja headband", ItemUnlock.Pass, 1));
            l.Add(I("acc.Jester", AvatarTab.Accessory, (int)Accessory.Jester, "Bouffon", "Jester hat", ItemUnlock.Pass, 25));
            // Vestiaire 2.0 (sur la tête).
            l.Add(I("acc.Antlers", AvatarTab.Accessory, (int)Accessory.Antlers, "Bois de renne", "Antlers", ItemUnlock.Coins, 1300));
            l.Add(I("acc.DogEars", AvatarTab.Accessory, (int)Accessory.DogEars, "Oreilles de chien", "Dog ears", ItemUnlock.Coins, 1000));
            l.Add(I("acc.Sprout", AvatarTab.Accessory, (int)Accessory.Sprout, "Petite pousse", "Little sprout", ItemUnlock.Coins, 800));
            l.Add(I("acc.Duck", AvatarTab.Accessory, (int)Accessory.Duck, "Canard", "Rubber duck", ItemUnlock.Coins, 3000));
            l.Add(I("acc.Cherries", AvatarTab.Accessory, (int)Accessory.Cherries, "Cerises", "Cherries", ItemUnlock.Coins, 1000));
            l.Add(I("acc.Pompoms", AvatarTab.Accessory, (int)Accessory.Pompoms, "Pompons", "Pompoms", ItemUnlock.Coins, 800));

            // Lunettes.
            l.Add(I("eyewear.None", AvatarTab.Eyewear, (int)Accessory.None, "Aucune", "None"));
            l.Add(I("acc.Glasses", AvatarTab.Eyewear, (int)Accessory.Glasses, "Lunettes rondes", "Round glasses"));
            l.Add(I("acc.SquareGlasses", AvatarTab.Eyewear, (int)Accessory.SquareGlasses, "Lunettes carrées", "Square glasses", ItemUnlock.Coins, 400));
            l.Add(I("acc.RoundGlasses", AvatarTab.Eyewear, (int)Accessory.RoundGlasses, "Lunettes dorées", "Golden glasses", ItemUnlock.Coins, 400));
            l.Add(I("acc.Sunglasses", AvatarTab.Eyewear, (int)Accessory.Sunglasses, "Solaires", "Sunglasses", ItemUnlock.Coins, 500));
            l.Add(I("acc.CatEyeGlasses", AvatarTab.Eyewear, (int)Accessory.CatEyeGlasses, "Papillon", "Cat-eye glasses", ItemUnlock.Coins, 800));
            l.Add(I("acc.Glasses3D", AvatarTab.Eyewear, (int)Accessory.Glasses3D, "Lunettes 3D", "3D glasses", ItemUnlock.Coins, 800));
            l.Add(I("acc.HeartGlasses", AvatarTab.Eyewear, (int)Accessory.HeartGlasses, "Lunettes cœur", "Heart glasses", ItemUnlock.Coins, 1000));
            l.Add(I("acc.EyePatch", AvatarTab.Eyewear, (int)Accessory.EyePatch, "Cache-œil", "Eye patch", ItemUnlock.Coins, 1000));
            l.Add(I("acc.Aviators", AvatarTab.Eyewear, (int)Accessory.Aviators, "Aviateur", "Aviators", ItemUnlock.Coins, 1300));
            l.Add(I("acc.Monocle", AvatarTab.Eyewear, (int)Accessory.Monocle, "Monocle", "Monocle", ItemUnlock.Level, 10));
            l.Add(I("acc.SkiGoggles", AvatarTab.Eyewear, (int)Accessory.SkiGoggles, "Masque de ski", "Ski goggles", ItemUnlock.Season, 13));
            l.Add(I("acc.StarGlasses", AvatarTab.Eyewear, (int)Accessory.StarGlasses, "Lunettes étoiles", "Star glasses", ItemUnlock.Season, 25));
            l.Add(I("acc.Visor", AvatarTab.Eyewear, (int)Accessory.Visor, "Visière du futur", "Future visor", ItemUnlock.Chest, 0, Rarity.Legendary));
            // Passe de saison (déblocages provisoires).
            l.Add(I("acc.NeonShades", AvatarTab.Eyewear, (int)Accessory.NeonShades, "Lunettes néon", "Neon shades", ItemUnlock.Pass, 8));
            l.Add(I("acc.HeroMask", AvatarTab.Eyewear, (int)Accessory.HeroMask, "Loup de héros", "Hero mask", ItemUnlock.Pass, 17));
            l.Add(I("acc.Pixel", AvatarTab.Eyewear, (int)Accessory.Pixel, "Lunettes pixel", "Pixel shades", ItemUnlock.Pass, 27));

            // Barbes et moustaches (couleur des cheveux).
            l.Add(I("beard.None", AvatarTab.Beard, (int)Accessory.None, "Aucune", "None"));
            l.Add(I("acc.Stubble", AvatarTab.Beard, (int)Accessory.Stubble, "Trois jours", "Stubble"));
            l.Add(I("acc.SoulPatch", AvatarTab.Beard, (int)Accessory.SoulPatch, "Mouche", "Soul patch", ItemUnlock.Coins, 300));
            l.Add(I("acc.Sideburns", AvatarTab.Beard, (int)Accessory.Sideburns, "Favoris", "Sideburns", ItemUnlock.Coins, 400));
            l.Add(I("acc.Goatee", AvatarTab.Beard, (int)Accessory.Goatee, "Bouc", "Goatee", ItemUnlock.Coins, 500));
            l.Add(I("acc.ChinStrap", AvatarTab.Beard, (int)Accessory.ChinStrap, "Collier", "Chin strap", ItemUnlock.Coins, 500));
            l.Add(I("acc.Handlebar", AvatarTab.Beard, (int)Accessory.Handlebar, "Guidon", "Handlebar mustache", ItemUnlock.Coins, 1300));
            l.Add(I("acc.FullBeard", AvatarTab.Beard, (int)Accessory.FullBeard, "Barbe pleine", "Full beard", ItemUnlock.Coins, 1600));
            l.Add(I("acc.Mustache", AvatarTab.Beard, (int)Accessory.Mustache, "Moustache", "Mustache", ItemUnlock.Level, 4));
            l.Add(I("acc.ThinMustache", AvatarTab.Beard, (int)Accessory.ThinMustache, "Fine moustache", "Thin mustache", ItemUnlock.Level, 12));
            l.Add(I("acc.LongBeard", AvatarTab.Beard, (int)Accessory.LongBeard, "Longue barbe", "Long beard", ItemUnlock.Season, 22, Rarity.Legendary));

            // Détails du visage.
            l.Add(I("mark.None", AvatarTab.Mark, (int)Accessory.None, "Aucun", "None"));
            l.Add(I("acc.RosyCheeks", AvatarTab.Mark, (int)Accessory.RosyCheeks, "Joues roses", "Rosy cheeks"));
            l.Add(I("acc.Mole", AvatarTab.Mark, (int)Accessory.Mole, "Grain de beauté", "Beauty mark"));
            l.Add(I("acc.Freckles", AvatarTab.Mark, (int)Accessory.Freckles, "Rousseur", "Freckles", ItemUnlock.Level, 2));
            l.Add(I("acc.Bandage", AvatarTab.Mark, (int)Accessory.Bandage, "Pansement", "Bandage", ItemUnlock.Coins, 300));
            l.Add(I("acc.StarPaint", AvatarTab.Mark, (int)Accessory.StarPaint, "Étoile peinte", "Painted star", ItemUnlock.Coins, 400));
            l.Add(I("acc.HeartPaint", AvatarTab.Mark, (int)Accessory.HeartPaint, "Cœur peint", "Painted heart", ItemUnlock.Coins, 400));
            l.Add(I("acc.Scar", AvatarTab.Mark, (int)Accessory.Scar, "Cicatrice", "Scar", ItemUnlock.Coins, 500));
            l.Add(I("acc.RedNose", AvatarTab.Mark, (int)Accessory.RedNose, "Nez rouge", "Red nose", ItemUnlock.Coins, 800));
            l.Add(I("acc.WarPaint", AvatarTab.Mark, (int)Accessory.WarPaint, "Champion", "Champion paint", ItemUnlock.DuelWins, 3));
            l.Add(I("acc.Glitter", AvatarTab.Mark, (int)Accessory.Glitter, "Paillettes", "Glitter", ItemUnlock.Season, 7));
            l.Add(I("acc.Whiskers", AvatarTab.Mark, (int)Accessory.Whiskers, "Petit chat", "Cat whiskers", ItemUnlock.Chest));
            // Passe de saison (déblocages provisoires).
            l.Add(I("acc.Lightning", AvatarTab.Mark, (int)Accessory.Lightning, "Éclair peint", "Painted bolt", ItemUnlock.Pass, 4));
            l.Add(I("acc.StarFreckles", AvatarTab.Mark, (int)Accessory.StarFreckles, "Rousseur étoiles", "Star freckles", ItemUnlock.Pass, 23));
            // Vestiaire 2.0 (maquillages).
            l.Add(I("acc.RainbowPaint", AvatarTab.Mark, (int)Accessory.RainbowPaint, "Arc-en-ciel", "Rainbow", ItemUnlock.Coins, 500));
            l.Add(I("acc.FlowerPaint", AvatarTab.Mark, (int)Accessory.FlowerPaint, "Fleur peinte", "Painted flower", ItemUnlock.Coins, 400));
            l.Add(I("acc.Kiss", AvatarTab.Mark, (int)Accessory.Kiss, "Bisou", "Kiss mark", ItemUnlock.Coins, 400));
            l.Add(I("acc.TigerStripes", AvatarTab.Mark, (int)Accessory.TigerStripes, "Rayures de tigre", "Tiger stripes", ItemUnlock.Coins, 800));
            l.Add(I("acc.FlagPaint", AvatarTab.Mark, (int)Accessory.FlagPaint, "Supporter", "Fan paint", ItemUnlock.Coins, 500));

            // Visage. Formes du visage et nez : tous offerts, comme les couleurs de peau (jamais vendus).
            string[] faceFr = { "Rond", "Ovale", "Carré", "Cœur", "Joufflu" }, faceEn = { "Round", "Oval", "Square", "Heart", "Chubby" };
            for (int i = 0; i < faceFr.Length; i++) l.Add(I("face." + i, AvatarTab.Face, i, faceFr[i], faceEn[i]));
            string[] noseFr = { "Rond", "Petit", "Bouton", "Large", "Pointu", "Long", "Discret" }, noseEn = { "Round", "Small", "Button", "Wide", "Pointed", "Long", "Subtle" };
            for (int i = 0; i < noseFr.Length; i++) l.Add(I("nose." + i, AvatarTab.Nose, i, noseFr[i], noseEn[i]));
            l.Add(I("eyes.0", AvatarTab.Eyes, (int)EyeShape.Round, "Ronds", "Round"));
            l.Add(I("eyes.1", AvatarTab.Eyes, (int)EyeShape.Big, "Grands", "Big"));
            l.Add(I("eyes.2", AvatarTab.Eyes, (int)EyeShape.Almond, "En amande", "Almond"));
            l.Add(I("eyes.3", AvatarTab.Eyes, (int)EyeShape.Lashes, "Longs cils", "Long lashes"));
            l.Add(I("eyes.4", AvatarTab.Eyes, (int)EyeShape.Soft, "Doux", "Soft"));
            l.Add(I("eyes.5", AvatarTab.Eyes, (int)EyeShape.Dot, "Petits points", "Dots", ItemUnlock.Coins, 300));
            l.Add(I("eyes.7", AvatarTab.Eyes, (int)EyeShape.Fox, "Malins", "Foxy", ItemUnlock.Coins, 500));
            l.Add(I("eyes.6", AvatarTab.Eyes, (int)EyeShape.Sparkle, "Étincelants", "Sparkling", ItemUnlock.Season, 12));
            l.Add(I("brows.0", AvatarTab.Brows, (int)BrowShape.Normal, "Classiques", "Classic"));
            l.Add(I("brows.1", AvatarTab.Brows, (int)BrowShape.Thick, "Épais", "Thick"));
            l.Add(I("brows.2", AvatarTab.Brows, (int)BrowShape.Thin, "Fins", "Thin"));
            l.Add(I("brows.3", AvatarTab.Brows, (int)BrowShape.Arched, "Arqués", "Arched"));
            l.Add(I("brows.4", AvatarTab.Brows, (int)BrowShape.Straight, "Droits", "Straight"));
            l.Add(I("brows.5", AvatarTab.Brows, (int)BrowShape.Bushy, "Broussailleux", "Bushy", ItemUnlock.Coins, 300));
            l.Add(I("brows.6", AvatarTab.Brows, (int)BrowShape.Short, "Courts", "Short", ItemUnlock.Coins, 300));
            l.Add(I("brows.7", AvatarTab.Brows, (int)BrowShape.Slit, "Rasés d'un trait", "Slit", ItemUnlock.Level, 6));
            l.Add(I("mouth.0", AvatarTab.Mouth, (int)MouthShape.Normal, "Classique", "Classic"));
            l.Add(I("mouth.1", AvatarTab.Mouth, (int)MouthShape.Small, "Petite", "Small"));
            l.Add(I("mouth.2", AvatarTab.Mouth, (int)MouthShape.Big, "Grande", "Big"));
            l.Add(I("mouth.3", AvatarTab.Mouth, (int)MouthShape.Gap, "Dents du bonheur", "Gap teeth", ItemUnlock.Coins, 300));
            l.Add(I("mouth.4", AvatarTab.Mouth, (int)MouthShape.Braces, "Bagues", "Braces", ItemUnlock.Coins, 400));
            l.Add(I("mouth.5", AvatarTab.Mouth, (int)MouthShape.Fangs, "Petits crocs", "Little fangs", ItemUnlock.Score, 4000));
            l.Add(I("mouth.6", AvatarTab.Mouth, (int)MouthShape.GoldTooth, "Dent en or", "Gold tooth", ItemUnlock.Chest, 0, Rarity.Legendary));

            // Couleurs : les premières sont gratuites ; quelques-unes s'achètent ; l'or vient de l'offre de départ.
            // Les couleurs originales (cheveux et sourcils de couleur vive, dernières teintes de vêtement) coûtent cher.
            for (int i = 0; i < HairColors.Length; i++)
                l.Add(I("col.hair." + i, AvatarTab.Hair, i, "Couleur", "Colour", FreeHairColor(i) ? ItemUnlock.Free : ItemUnlock.Coins, SpecialColorPrice));
            for (int i = 0; i < ClothColors.Length; i++)
                foreach (var t in new[] { "top", "bottom", "shoe" })
                {
                    var tab = t == "top" ? AvatarTab.Top : t == "bottom" ? AvatarTab.Bottom : AvatarTab.Shoes;
                    l.Add(I("col." + t + "." + i, tab, i, "Couleur", "Colour",
                        i == GoldColor ? ItemUnlock.Golden : i < 7 ? ItemUnlock.Free : ItemUnlock.Coins, i < GoldColor ? ColorPrice : SpecialColorPrice));
                }
            // Couleur du chapeau : 0 = d'origine, puis les couleurs de vêtement (mêmes règles).
            l.Add(I("col.hat.0", AvatarTab.Accessory, 0, "D'origine", "Original"));
            for (int i = 0; i < ClothColors.Length; i++)
                l.Add(I("col.hat." + (i + 1), AvatarTab.Accessory, i + 1, "Couleur", "Colour",
                    i == GoldColor ? ItemUnlock.Golden : i < 7 ? ItemUnlock.Free : ItemUnlock.Coins, i < GoldColor ? ColorPrice : SpecialColorPrice));
            // Yeux, sourcils, lèvres : les teintes naturelles sont offertes.
            for (int i = 0; i < EyeColors.Length; i++)
                l.Add(I("col.eye." + i, AvatarTab.Eyes, i, "Couleur", "Colour", i < 7 ? ItemUnlock.Free : ItemUnlock.Coins, EyeColorPrice));
            for (int i = 0; i < BrowColors.Length; i++)
                l.Add(I("col.brow." + i, AvatarTab.Brows, i, "Couleur", "Colour", i < 6 ? ItemUnlock.Free : ItemUnlock.Coins, SpecialColorPrice));
            for (int i = 0; i < LipColors.Length; i++)
                l.Add(I("col.lip." + i, AvatarTab.Mouth, i, i == 0 ? "Naturelles" : "Couleur", i == 0 ? "Natural" : "Colour", i < 4 ? ItemUnlock.Free : ItemUnlock.Coins, ColorPrice));

            // Emotes (valeur = EmotePose). Seule Victoire est offerte.
            l.Add(I("emote.Victory", AvatarTab.Emote, (int)EmotePose.Victory, "Victoire", "Victory"));
            l.Add(I("emote.Standing", AvatarTab.Emote, (int)EmotePose.Standing, "Debout", "Standing", ItemUnlock.Coins, 300));
            l.Add(I("emote.Relaxed", AvatarTab.Emote, (int)EmotePose.Relaxed, "À l'aise", "Relaxed", ItemUnlock.Coins, 300));
            l.Add(I("emote.Shrug", AvatarTab.Emote, (int)EmotePose.Shrug, "Bof", "Shrug", ItemUnlock.Coins, 400));
            l.Add(I("emote.Wave", AvatarTab.Emote, (int)EmotePose.Wave, "Coucou", "Wave", ItemUnlock.Coins, 500));
            l.Add(I("emote.Strong", AvatarTab.Emote, (int)EmotePose.Strong, "Costaud", "Strong", ItemUnlock.DuelWins, 5));
            l.Add(I("emote.Crossed", AvatarTab.Emote, (int)EmotePose.Crossed, "Bras croisés", "Arms crossed", ItemUnlock.Season, 5));
            // Emotes du passe de saison (déblocages provisoires).
            l.Add(I("emote.Peace", AvatarTab.Emote, (int)EmotePose.Peace, "Peace", "Peace", ItemUnlock.Season, 18));
            l.Add(I("emote.Heart", AvatarTab.Emote, (int)EmotePose.Heart, "Cœur", "Heart", ItemUnlock.Pass, 5));
            l.Add(I("emote.Salute", AvatarTab.Emote, (int)EmotePose.Salute, "Salut", "Salute", ItemUnlock.Pass, 13));
            l.Add(I("emote.Dab", AvatarTab.Emote, (int)EmotePose.Dab, "Dab", "Dab", ItemUnlock.Pass, 22));
            l.Add(I("emote.Hero", AvatarTab.Emote, (int)EmotePose.Hero, "Héros", "Hero", ItemUnlock.Pass, 29, Rarity.Legendary));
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

        /// <summary>
        /// Les pièces d'un onglet dans l'ordre choisi par le joueur (bouton « Tri » de Mon Basile). À égalité, l'ordre du
        /// catalogue départage : la liste ne se mélange jamais d'une ouverture à l'autre.
        /// Style = ordre du catalogue (pièces du même genre ensemble) ; Owned = mes pièces d'abord ; Rarity = les plus
        /// rares d'abord ; Price = les pièces offertes, puis du moins cher au plus cher, puis ce qui se gagne en jouant ;
        /// une pièce déjà achetée garde la place de son prix (on voit ce qu'on possède dans chaque gamme de prix).
        /// </summary>
        public static List<AvatarItem> Sorted(Profile p, AvatarTab tab, AvatarSort sort)
        {
            var list = Pieces(tab);
            if (sort == AvatarSort.Style || list.Count < 2) return list;
            var keyed = new List<(long key, int index, AvatarItem item)>(list.Count);
            for (int i = 0; i < list.Count; i++)
            {
                var it = list[i];
                bool own = Owns(p, it);
                long key;
                switch (sort)
                {
                    case AvatarSort.Owned: key = own ? 0 : 1; break;
                    case AvatarSort.Rarity: key = -(int)it.Rarity; break;
                    default:
                        key = it.Unlock == ItemUnlock.Free ? 0L : it.Unlock == ItemUnlock.Coins ? Math.Max(0, it.UnlockValue) : 1_000_000_000L;
                        break;
                }
                keyed.Add((key, i, it));
            }
            keyed.Sort((a, b) => a.key != b.key ? a.key.CompareTo(b.key) : a.index.CompareTo(b.index));
            var sorted = new List<AvatarItem>(list.Count);
            foreach (var k in keyed) sorted.Add(k.item);
            return sorted;
        }

        /// <summary>Famille de couleurs d'un onglet (« col.hair. », « col.eye. »…), ou null s'il n'en a pas.</summary>
        public static string ColorPrefix(AvatarTab tab)
        {
            switch (tab)
            {
                case AvatarTab.Hair: return "col.hair.";
                case AvatarTab.Top: return "col.top.";
                case AvatarTab.Bottom: return "col.bottom.";
                case AvatarTab.Shoes: return "col.shoe.";
                case AvatarTab.Accessory: return "col.hat.";
                case AvatarTab.Eyes: return "col.eye.";
                case AvatarTab.Brows: return "col.brow.";
                case AvatarTab.Mouth: return "col.lip.";
                default: return null;
            }
        }

        /// <summary>Couleurs d'un onglet (coiffure, haut, bas, chaussures, chapeau, yeux, sourcils, lèvres).</summary>
        public static List<AvatarItem> Colors(AvatarTab tab)
        {
            string prefix = ColorPrefix(tab);
            var l = new List<AvatarItem>();
            if (prefix == null) return l;
            foreach (var it in _items) if (it.Key.StartsWith(prefix, StringComparison.Ordinal)) l.Add(it);
            return l;
        }

        static bool Is(AvatarItem it, string prefix) => it.Key.StartsWith(prefix, StringComparison.Ordinal);

        /// <summary>Couleur de la pastille. « col.hat.0 » (couleur d'origine du chapeau) : blanc, la pastille porte un signe.</summary>
        public static string ColorHex(AvatarItem colorItem)
        {
            if (Is(colorItem, "col.hair.")) return HairColors[colorItem.Value];
            if (Is(colorItem, "col.eye.")) return EyeColors[colorItem.Value];
            if (Is(colorItem, "col.brow.")) return BrowColors[colorItem.Value];
            if (Is(colorItem, "col.lip.")) return LipColors[colorItem.Value];
            if (Is(colorItem, "col.hat.")) return colorItem.Value == 0 ? "#FFFFFF" : ClothColors[colorItem.Value - 1];
            return ClothColors[colorItem.Value];
        }

        /// <summary>Le chapeau porté change-t-il de couleur ? (sinon la ligne de couleurs du chapeau est cachée)</summary>
        public static bool HatTintable(AvatarState a) => Accessories.Tintable((Accessory)a.accessory);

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
                case AvatarTab.Accessory: return it.IsColor ? a.hatColor == it.Value : a.accessory == it.Value;
                case AvatarTab.Emote: return a.emote == it.Value;
                case AvatarTab.Eyewear: return a.eyewear == it.Value;
                case AvatarTab.Beard: return a.beard == it.Value;
                case AvatarTab.Mark: return a.mark == it.Value;
                case AvatarTab.Face: return a.face == it.Value;
                case AvatarTab.Nose: return a.nose == it.Value;
                case AvatarTab.Eyes: return it.IsColor ? a.eyeColor == it.Value : a.eyes == it.Value;
                case AvatarTab.Brows: return it.IsColor ? a.browColor == it.Value : a.brows == it.Value;
                case AvatarTab.Mouth: return it.IsColor ? a.lipColor == it.Value : a.mouth == it.Value;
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
                case AvatarTab.Accessory: if (it.IsColor) a.hatColor = it.Value; else a.accessory = it.Value; break;
                case AvatarTab.Emote: a.emote = it.Value; break;
                case AvatarTab.Eyewear: a.eyewear = it.Value; break;
                case AvatarTab.Beard: a.beard = it.Value; break;
                case AvatarTab.Mark: a.mark = it.Value; break;
                case AvatarTab.Face: a.face = it.Value; break;
                case AvatarTab.Nose: a.nose = it.Value; break;
                case AvatarTab.Eyes: if (it.IsColor) a.eyeColor = it.Value; else a.eyes = it.Value; break;
                case AvatarTab.Brows: if (it.IsColor) a.browColor = it.Value; else a.brows = it.Value; break;
                case AvatarTab.Mouth: if (it.IsColor) a.lipColor = it.Value; else a.mouth = it.Value; break;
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
            Migrate(a);
            a.hatColor = Clamp(a.hatColor, ClothColors.Length + 1); a.eyeColor = Clamp(a.eyeColor, EyeColors.Length);
            a.browColor = Clamp(a.browColor, BrowColors.Length); a.lipColor = Clamp(a.lipColor, LipColors.Length);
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
            if (!Owns(p, "col.hat." + a.hatColor)) a.hatColor = 0;
            if (!OwnsValue(p, AvatarTab.Eyewear, a.eyewear)) a.eyewear = 0;
            if (!OwnsValue(p, AvatarTab.Beard, a.beard)) a.beard = 0;
            if (!OwnsValue(p, AvatarTab.Mark, a.mark)) a.mark = 0;
            if (!OwnsValue(p, AvatarTab.Face, a.face)) a.face = 0;
            if (!OwnsValue(p, AvatarTab.Nose, a.nose)) a.nose = 0;
            if (!OwnsValue(p, AvatarTab.Eyes, a.eyes)) a.eyes = 0;
            if (!Owns(p, "col.eye." + a.eyeColor)) a.eyeColor = 0;
            if (!OwnsValue(p, AvatarTab.Brows, a.brows)) a.brows = 0;
            if (!Owns(p, "col.brow." + a.browColor)) a.browColor = 0;
            if (!OwnsValue(p, AvatarTab.Mouth, a.mouth)) a.mouth = 0;
            if (!Owns(p, "col.lip." + a.lipColor)) a.lipColor = 0;
        }

        /// <summary>
        /// Avant Mon Basile détaillé, lunettes, moustache et taches de rousseur se portaient à la place du chapeau :
        /// on les range dans leur emplacement.
        /// </summary>
        public static void Migrate(AvatarState a)
        {
            var acc = (Accessory)a.accessory;
            if (acc == Accessory.None) return;
            switch (Accessories.SlotOf(acc))
            {
                case AccessorySlot.Eyewear: if (a.eyewear == 0) a.eyewear = a.accessory; a.accessory = 0; break;
                case AccessorySlot.Beard: if (a.beard == 0) a.beard = a.accessory; a.accessory = 0; break;
                case AccessorySlot.Mark: if (a.mark == 0) a.mark = a.accessory; a.accessory = 0; break;
            }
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
        public static AvatarItem RandomCoinItem(Profile p, uint seed, int maxPrice = int.MaxValue)
        {
            var pool = new List<AvatarItem>();
            foreach (var it in _items)
                if (it.Unlock == ItemUnlock.Coins && !it.IsColor && it.UnlockValue <= maxPrice && !Owns(p, it)) pool.Add(it);
            if (pool.Count == 0) return null;
            return pool[(int)(new GameRng(seed).NextFloat() * pool.Count) % pool.Count];
        }

        /// <summary>Part des coffres légendaires qui donnent un objet réservé aux coffres (tant qu'il en reste).</summary>
        public const float ChestOnlyChance = 0.5f;
        /// <summary>Prix maximum d'un objet offert par un coffre épique.</summary>
        public const int EpicChestMaxPrice = 500;
        /// <summary>Prix maximal de l'objet d'un coffre rare.</summary>
        public const int RareChestMaxPrice = 400;

        /// <summary>
        /// L'objet d'un coffre légendaire : une fois sur deux un objet réservé aux coffres (ItemUnlock.Chest) que le joueur
        /// n'a pas, sinon un objet de la boutique. Jamais de doublon. Null s'il ne reste rien. Ne le donne pas.
        /// </summary>
        public static AvatarItem RandomChestItem(Profile p, uint seed)
        {
            var only = new List<AvatarItem>();
            foreach (var it in _items) if (it.Unlock == ItemUnlock.Chest && !Owns(p, it)) only.Add(it);
            var shop = RandomCoinItem(p, seed);
            var rng = new GameRng(seed ^ 0x9E3779B9u);
            bool wantOnly = rng.NextFloat() < ChestOnlyChance;
            if (only.Count > 0 && (wantOnly || shop == null)) return only[(int)(rng.NextFloat() * only.Count) % only.Count];
            return shop;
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

        /// <summary>
        /// Lit un code d'avatar (AvatarState.Code). Null s'il est mal formé. Les codes d'avant Mon Basile détaillé n'ont que
        /// dix champs : le visage reste celui de départ.
        /// </summary>
        public static AvatarState Parse(string code)
        {
            if (string.IsNullOrEmpty(code)) return null;
            var f = code.Split('-');
            if (f.Length < 10) return null;
            var v = new int[22];
            for (int i = 0; i < v.Length && i < f.Length; i++) if (!int.TryParse(f[i], out v[i]) || v[i] < 0) return null;
            var a = new AvatarState
            {
                skin = Clamp(v[0], Skins.Length), hair = Enum(v[1], typeof(HairStyle)), hairColor = Clamp(v[2], HairColors.Length), top = Clamp(v[3], Tops.Length),
                topColor = Clamp(v[4], ClothColors.Length), bottom = Enum(v[5], typeof(Bottom)), bottomColor = Clamp(v[6], ClothColors.Length),
                shoe = Enum(v[7], typeof(Shoe)), shoeColor = Clamp(v[8], ClothColors.Length), accessory = Enum(v[9], typeof(Accessory)),
                eyewear = Slot(v[10], AccessorySlot.Eyewear), beard = Slot(v[11], AccessorySlot.Beard), mark = Slot(v[12], AccessorySlot.Mark),
                hatColor = Clamp(v[13], ClothColors.Length + 1), face = Enum(v[14], typeof(FaceShape)), eyes = Enum(v[15], typeof(EyeShape)),
                eyeColor = Clamp(v[16], EyeColors.Length), brows = Enum(v[17], typeof(BrowShape)), browColor = Clamp(v[18], BrowColors.Length),
                nose = Enum(v[19], typeof(NoseShape)), mouth = Enum(v[20], typeof(MouthShape)), lipColor = Clamp(v[21], LipColors.Length),
            };
            Migrate(a);
            return a;
        }

        /// <summary>Valeur d'énumération connue, sinon 0 (code venu d'une version plus récente, ou abîmé).</summary>
        static int Enum(int v, Type t) => System.Enum.IsDefined(t, v) ? v : 0;

        static int Slot(int v, AccessorySlot slot) =>
            v != 0 && System.Enum.IsDefined(typeof(Accessory), v) && Accessories.SlotOf((Accessory)v) == slot ? v : 0;

        /// <summary>Premier identifiant des têtes « avatar » (au-delà de toutes les têtes du catalogue).</summary>
        public const int AvatarHeadBase = 1000000;

        /// <summary>
        /// La tête et le corps de l'avatar, sous la forme d'une HeadDef : tout le dessin existant (tête en calques, portrait,
        /// corps en pièces, mise en cache sur disque) s'en sert sans changement. Le corps a sa propre clé (peau + « _a » + code).
        /// </summary>
        public static HeadDef ToHead(AvatarState a)
        {
            var beard = (Accessory)a.beard;
            var eyes = (EyeShape)a.eyes;
            int bearded = HeadArtist.FaceGroup(beard);
            var look = new FaceLook
            {
                Eyes = eyes, EyeColor = a.eyeColor > 0 ? EyeColors[Clamp(a.eyeColor, EyeColors.Length)] : null,
                Brows = (BrowShape)a.brows, BrowColor = a.browColor > 0 ? BrowColors[Clamp(a.browColor, BrowColors.Length)] : null,
                Mouth = (MouthShape)a.mouth, LipColor = a.lipColor > 0 ? LipColors[Clamp(a.lipColor, LipColors.Length)] : null,
                Beard = beard,
            };
            // Noms des images en cache. Le visage de départ est dessiné à l'avance (« d »).
            bool plainFace = a.eyes == 0 && a.eyeColor == 0 && a.mouth == 0 && a.lipColor == 0 && bearded == 0;
            look.Key = plainFace ? "d" : $"{a.eyes}_{a.eyeColor}_{a.mouth}_{a.lipColor}_{bearded}";
            // Les sourcils montent un peu avec les grands yeux : c'est une autre image.
            bool high = eyes == EyeShape.Big || eyes == EyeShape.Sparkle;
            look.BrowKey = a.brows == 0 && a.browColor == 0 && !high ? "d" : $"{a.brows}_{a.browColor}_{(high ? 1 : 0)}";
            // Une grande mèche sur l'œil cache un sourcil : c'est encore une autre image.
            look.HiddenBrow = HeadArtist.CoveredBrow((HairStyle)a.hair);
            if (look.HiddenBrow != 0) look.BrowKey += look.HiddenBrow < 0 ? "_g" : "_dr";
            // Calques du fond et de devant : tout sauf les yeux, les sourcils et la bouche.
            string layers = $"{a.skin}-{a.hair}-{a.hairColor}-{a.accessory}-{a.eyewear}-{a.beard}-{a.mark}-{a.hatColor}-{a.face}-{a.nose}";
            // La barbe s'écarte d'une grande bouche, la moustache se creuse autour du nez.
            string beardFit = a.beard == 0 ? "" : $"-{a.nose}-{a.mouth}";
            layers += beardFit;
            // Le fond et les cheveux ne dépendent du chapeau que par la coupe des cheveux sous son bord (HairCutKey) ; ni les
            // lunettes ni la couleur du chapeau n'y sont dessinées. Changer de chapeau ne redessine donc, le plus souvent,
            // que le calque des objets : c'est ce qui rend le changement immédiat dans Mon Basile.
            // (Même forme de clé qu'avant, avec 0 à la place des lunettes et de la couleur : l'avatar de départ garde la sienne.)
            string cut = HeadArtist.HairCutKey((Accessory)a.accessory, (HairStyle)a.hair);
            string back = $"{a.skin}-{a.hair}-{a.hairColor}-{cut}-0-{a.beard}-{a.mark}-0-{a.face}-{a.nose}" + beardFit;
            // Objets : les branches et les sangles passent sous les mèches (la coiffure compte), et le nez rouge est posé devant les yeux.
            string worn = (a.eyewear != 0 ? "-c" + a.hair : "") + (a.mark == (int)Accessory.RedNose ? "-nez" : "");
            return new HeadDef
            {
                Id = AvatarHeadBase + (int)(GameRng.HashSeed("avatar-" + layers + "-" + look.Key + "-" + look.BrowKey) % 900000000u),
                LayerId = AvatarHeadBase + (int)(GameRng.HashSeed("calques-" + back) % 900000000u),
                HairId = AvatarHeadBase + (int)(GameRng.HashSeed($"cheveux-{a.hair}-{a.hairColor}-{cut}") % 900000000u),
                AccId = AvatarHeadBase + (int)(GameRng.HashSeed($"objets-{a.accessory}-{a.eyewear}-{a.beard}-{a.hatColor}-{a.hairColor}-{a.face}-{a.skin}-{(a.accessory == 0 ? 0 : HeadArtist.HatFit((HairStyle)a.hair))}{beardFit}{worn}") % 900000000u),
                NameFr = "Mon Basile", NameEn = "My Basile", Unlock = UnlockKind.Default,
                Skin = Skins[Clamp(a.skin, Skins.Length)], Hair = (HairStyle)a.hair, HairColor = HairColors[Clamp(a.hairColor, HairColors.Length)],
                Accessory = (Accessory)a.accessory, Eyewear = (Accessory)a.eyewear, Beard = beard, Mark = (Accessory)a.mark,
                HatColor = a.hatColor > 0 ? ClothColors[Clamp(a.hatColor - 1, ClothColors.Length)] : null,
                Shape = (FaceShape)a.face, Nose = (NoseShape)a.nose, Look = look,
                Expression = Expression.Grin,
                AvatarCode = a.Code, AvatarBody = a.BodyCode,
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
        /// <summary>
        /// Dosage du parcours (2.0). Un palier coûte de plus en plus d'XP : 150 pour le premier, 45 de plus à chaque
        /// palier, 1 455 pour le dernier, 24 075 en tout. L'XP de saison d'une partie ne suit pas le score en ligne
        /// droite (une très grosse partie donnait tout le parcours d'un coup) : 10 + racine du score, soit 32 XP à
        /// 500 points, 64 à 3 000, 174 à 27 000. Un joueur régulier (10 parties par jour) finit en un mois environ ;
        /// un très bon joueur en deux semaines ; un joueur occasionnel arrive à la moitié.
        /// </summary>
        public const int TierBaseXp = 150, TierStepXp = 45, MissionXp = 20;

        /// <summary>XP que coûte le palier <paramref name="tier"/> (1 = le premier).</summary>
        public static int XpForTier(int tier) => TierBaseXp + TierStepXp * (Math.Max(1, Math.Min(Tiers, tier)) - 1);

        /// <summary>XP de saison qu'il faut en tout pour avoir atteint le palier <paramref name="tier"/> (0 = départ).</summary>
        public static int XpToReach(int tier)
        {
            tier = Math.Max(0, Math.Min(Tiers, tier));
            return TierBaseXp * tier + TierStepXp * tier * (tier - 1) / 2;
        }

        /// <summary>XP de tout le parcours.</summary>
        public static int TotalXp => XpToReach(Tiers);

        /// <summary>XP de saison d'une partie, selon son score (sans les bonus).</summary>
        public static int GameXp(int score) => 10 + (int)Math.Sqrt(Math.Max(0, score));

        /// <summary>XP déjà gagnée dans le palier en cours, et XP que ce palier demande.</summary>
        public static int XpInTier(Profile p) => Math.Max(0, p.seasonXp) - XpToReach(Tier(p));
        public static int XpNeeded(Profile p) => XpForTier(Tier(p) + 1);

        public sealed class Reward
        {
            public int Tier;
            public int Coins;
            public string Item;   // clé d'AvatarItem, ou null
        }

        static readonly List<Reward> _rewards = BuildRewards(ItemUnlock.Season);
        static readonly List<Reward> _premium = BuildRewards(ItemUnlock.Pass);
        /// <summary>Voie gratuite : un lot par palier, pour tout le monde.</summary>
        public static IReadOnlyList<Reward> Rewards => _rewards;
        /// <summary>
        /// Voie Premium : un lot de plus par palier pour qui a le passe de la saison (achat unique). Uniquement du style
        /// et des pièces : jamais rien qui change le score.
        /// </summary>
        public static IReadOnlyList<Reward> PremiumRewards => _premium;

        static List<Reward> BuildRewards(ItemUnlock track)
        {
            bool premium = track == ItemUnlock.Pass;
            var l = new List<Reward>();
            for (int t = 1; t <= Tiers; t++)
            {
                string item = null;
                foreach (var it in AvatarCatalog.All) if (it.Unlock == track && it.UnlockValue == t) item = it.Key;
                int coins = premium ? (t % 10 == 0 ? 1000 : t % 5 == 0 ? 600 : 250) : (t % 5 == 0 ? 250 : t % 2 == 0 ? 100 : 60);
                l.Add(new Reward { Tier = t, Item = item, Coins = item != null ? 0 : coins });
            }
            return l;
        }

        /// <summary>Le joueur a le passe Premium de la saison en cours.</summary>
        public static bool HasPremium(Profile p) => p != null && p.seasonPass >= Current;

        public static bool CanClaimPremium(Profile p, int tier) =>
            HasPremium(p) && tier >= 1 && tier <= Tier(p) && !p.seasonClaimedPremium.Contains(tier);

        /// <summary>Lots Premium déjà atteints et pas encore pris (qu'on ait le passe ou non : ils attendent le joueur).</summary>
        public static int PremiumWaiting(Profile p)
        {
            int n = 0;
            for (int t = 1; t <= Tier(p); t++) if (!p.seasonClaimedPremium.Contains(t)) n++;
            return n;
        }

        /// <summary>Prend le lot Premium d'un palier atteint. Faux sans le passe, si déjà pris ou pas encore atteint.</summary>
        public static bool ClaimPremium(Profile p, int tier)
        {
            if (!CanClaimPremium(p, tier)) return false;
            var r = _premium[tier - 1];
            p.seasonClaimedPremium.Add(tier);
            if (r.Coins > 0) Wallet.Add(p, r.Coins);
            if (r.Item != null) AvatarCatalog.Grant(p, r.Item);
            return true;
        }

        public static int Tier(Profile p)
        {
            int xp = Math.Max(0, p.seasonXp), t = 0;
            while (t < Tiers && xp >= XpToReach(t + 1)) t++;
            return t;
        }

        public static float TierFraction(Profile p) => Tier(p) >= Tiers ? 1f : XpInTier(p) / (float)XpNeeded(p);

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
            if (HasPremium(p)) n += PremiumWaiting(p);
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

        /// <summary>Numéro de la remise à zéro de début de saison (à augmenter pour en refaire une).</summary>
        public const int ResetVersion = 2;

        /// <summary>Vrai tant que cette sauvegarde n'a pas commencé la saison, ou pas encore été remise à zéro.</summary>
        public static bool NeedsStart(Profile p) => p.avatarSeason < Current || p.seasonReset < ResetVersion;

        /// <summary>
        /// Début de la saison 1 pour cette sauvegarde (une seule fois) : tout le monde repart de zéro. Pièces, niveau,
        /// objets de Mon Basile, TOUTES les planches (achetées ou gagnées), protège-séries, tickets, parcours de saison,
        /// quête du débutant, vidéos comptées pour la planche offerte, coffres et cadeau du jour sont remis à zéro ; les
        /// têtes ne comptent plus. On garde le record (déjà divisé par 4, ScoreRebalance) et le classement, les achats (sans publicité, Basile doré,
        /// Légendes, passe Premium) et ce qui se gagne par un exploit (record, duels gagnés). La quête du débutant et les
        /// vidéos repartent : leurs planches se regagnent comme pour un nouveau joueur. Les pièces achetées avec de
        /// l'argent et pas encore dépensées restent.
        /// Renvoie les pièces gardées (0 presque toujours).
        /// </summary>
        public static int Start(Profile p)
        {
            if (!NeedsStart(p)) return 0;
            p.avatarSeason = Current;
            p.seasonReset = ResetVersion;
            p.seasonXp = 0;
            p.seasonClaimed.Clear();
            p.seasonClaimedPremium.Clear();
            p.avatarItems = new List<string>();
            if (p.seenItems != null) p.seenItems.Clear();
            p.shopDay = "";
            if (p.shopKeys != null) p.shopKeys.Clear();
            p.avatar = AvatarCatalog.Default;
            int kept = Seasons.UnspentBoughtCoins(p);
            p.coins = kept;
            p.level = 1;
            p.xp = 0;
            p.streakShields = 0;
            p.surpriseTickets = 0;
            p.coinBoostGames = 0;
            // Toutes les planches repartent, même celles gagnées sans pièces : leur parcours recommence avec elles.
            p.ownedPlanks = new List<int> { 0 };
            p.selectedPlank = 0;
            p.quest = new QuestState { baseGames = p.gamesPlayed };
            if (p.adRewards != null) { p.adRewards.headViews = 0; p.adRewards.plankViews = 0; }
            p.chestGames = 0;
            p.chestsOpened = 0;
            p.surprisesOpened = 0;
            p.gift = new GiftState();
            p.seasonWelcomeCoins = kept;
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
            return kept;
        }

        /// <summary>Ajoute de l'XP de saison (partie : GameXp ; cadeau du jour : le nombre écrit sur la tuile).</summary>
        public static void AddXp(Profile p, int xp)
        {
            if (p.avatarSeason >= 1) p.seasonXp += Math.Max(0, xp);
        }
    }

    // =====================================================================================================================
    // Saison 1 : les anciens records sont divisés par 4 (demande de Thomas, 25/12/2026), une seule fois. Le classement
    // mondial de la 2.0 est un nouveau classement en ligne (Boards.World), rempli avec les anciens records divisés pareil
    // (Tools/rebalance_scores.py). Les points gagnés en partie, le classement du jour et la ligue ne changent pas.
    // =====================================================================================================================
    public static class ScoreRebalance
    {
        public const int Version = 1, Divisor = 4;
        /// <summary>Classements mondiaux d'avant la saison 1 : un score encore en attente pour eux est un ancien score.</summary>
        public const string OldWorld = "bascule_monde", OlderWorld = "bascule_monde_s2";

        /// <summary>Arrondi à l'entier inférieur, comme le script. Un record d'au moins 1 point ne devient jamais 0.</summary>
        public static int Scale(int score) => score <= 0 ? 0 : Math.Max(1, score / Divisor);

        /// <summary>
        /// À appeler au chargement, AVANT SeasonPath.Start (les pièces gagnées par un record se jugent sur le nouveau) et
        /// avant toute partie. Renvoie vrai si le profil a changé.
        /// </summary>
        public static bool Apply(Profile p, string newWorld)
        {
            if (p.scoreScale >= Version) return false;
            p.scoreScale = Version;
            p.bestScore = Scale(p.bestScore);
            // Scores faits hors ligne, pas encore envoyés à l'ancien classement mondial : divisés, puis envoyés au nouveau.
            if (p.pendingScores != null)
                foreach (var s in p.pendingScores)
                    if (s != null && (s.board == OldWorld || s.board == OlderWorld)) { s.board = newWorld; s.score = Scale(s.score); }
            return true;
        }
    }

    // =====================================================================================================================
    // Boutique du jour : quatre pièces à acheter, tirées une fois par jour parmi celles que le joueur n'a pas.
    // Le tirage est gardé dans le profil : un achat ne change pas les trois autres offres, la pièce achetée reste
    // affichée « Acheté » jusqu'à minuit.
    // =====================================================================================================================
    public static class DailyShop
    {
        public const int Size = 4;

        /// <summary>Les offres du jour, tirées au premier appel de la journée puis inchangées.</summary>
        public static List<AvatarItem> Offers(Profile p, string dayKey)
        {
            if (p.shopKeys == null) p.shopKeys = new List<string>();
            if (p.shopDay != dayKey)
            {
                p.shopDay = dayKey;
                p.shopKeys.Clear();
                foreach (var it in Draw(p, dayKey)) p.shopKeys.Add(it.Key);
            }
            var offers = new List<AvatarItem>();
            foreach (var k in p.shopKeys)
            {
                var it = AvatarCatalog.Get(k);
                if (it != null) offers.Add(it);
            }
            return offers;
        }

        /// <summary>Vrai s'il reste au moins une offre du jour à acheter.</summary>
        public static bool AnyLeft(Profile p, string dayKey)
        {
            foreach (var it in Offers(p, dayKey)) if (!AvatarCatalog.Owns(p, it)) return true;
            return false;
        }

        static List<AvatarItem> Draw(Profile p, string dayKey)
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
