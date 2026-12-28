using System.Collections.Generic;
using System.Linq;
using Bascule.Core;
using NUnit.Framework;

namespace Bascule.Core.Tests
{
    /// <summary>Saison 1 : Mon Basile, parcours de saison, boutique du jour, coffres et machine à surprises.</summary>
    public class AvatarTests
    {
        static Profile Fresh()
        {
            var p = new Profile();
            p.Sanitize();
            return p;
        }

        static Profile InSeason()
        {
            var p = Fresh();
            SeasonPath.Start(p);
            return p;
        }

        [Test]
        public void CatalogKeysAreUniqueAndOnlyVictoryIsAFreeEmote()
        {
            var keys = AvatarCatalog.All.Select(i => i.Key).ToList();
            Assert.AreEqual(keys.Count, keys.Distinct().Count(), "clés en double");
            var freeEmotes = AvatarCatalog.All.Where(i => i.Tab == AvatarTab.Emote && i.Unlock == ItemUnlock.Free).ToList();
            Assert.AreEqual(1, freeEmotes.Count, "une seule emote gratuite");
            Assert.AreEqual((int)EmotePose.Victory, freeEmotes[0].Value);
        }

        [Test]
        public void SkinsAreNeverSold()
        {
            var skins = AvatarCatalog.All.Where(i => i.Tab == AvatarTab.Skin).ToList();
            Assert.AreEqual(AvatarCatalog.Skins.Length, skins.Count, "une carte par peau");
            foreach (var it in skins)
            {
                // Aucune peau ne s'achète, ni en pièces, ni en coffre, ni dans le passe Premium.
                Assert.That(it.Unlock, Is.Not.EqualTo(ItemUnlock.Coins).And.Not.EqualTo(ItemUnlock.Chest).And.Not.EqualTo(ItemUnlock.Pass), it.Key);
                // Les teintes naturelles sont offertes ; seules le doré, l'extraterrestre et les peaux de fantaisie se gagnent.
                if (it.Value < AvatarCatalog.FirstFancySkin && it.Value != AvatarCatalog.GoldenSkin && it.Value != AvatarCatalog.AlienSkin)
                    Assert.AreEqual(ItemUnlock.Free, it.Unlock, it.Key);
            }
            Assert.GreaterOrEqual(skins.Count(i => i.Unlock == ItemUnlock.Free), 14, "au moins quatorze teintes naturelles offertes");
        }

        [Test]
        public void Wardrobe20IsComplete()
        {
            // Chaque bas et chaque chaussure a sa carte, et chaque nouveau bas reprend la coupe d'un bas d'origine.
            foreach (Bottom b in System.Enum.GetValues(typeof(Bottom)))
            {
                Assert.IsNotNull(AvatarCatalog.All.FirstOrDefault(i => i.Tab == AvatarTab.Bottom && !i.IsColor && i.Value == (int)b), "bas sans carte : " + b);
                Assert.LessOrEqual((int)Bottoms.Cut(b), (int)Bottom.Baggy, "coupe inconnue : " + b);
                Assert.AreEqual(Bottoms.Cut(b), Bottoms.Cut(Bottoms.Cut(b)));
            }
            foreach (Shoe sh in System.Enum.GetValues(typeof(Shoe)))
                Assert.IsNotNull(AvatarCatalog.All.FirstOrDefault(i => i.Tab == AvatarTab.Shoes && !i.IsColor && i.Value == (int)sh), "chaussure sans carte : " + sh);
            for (int t = 0; t < AvatarCatalog.Tops.Length; t++)
                Assert.IsNotNull(AvatarCatalog.All.FirstOrDefault(i => i.Tab == AvatarTab.Top && !i.IsColor && i.Value == t), "haut sans carte : " + t);
            // Un bas à motif ne change pas les règles des jambes nues.
            Assert.IsTrue(MascotArtist.BareLegs(Bottom.DenimShorts));
            Assert.IsTrue(MascotArtist.BareLegs(Bottom.Kilt));
            Assert.IsFalse(MascotArtist.BareLegs(Bottom.RippedJeans));
            // Le vestiaire est fourni : hauts, bas et chaussures.
            Assert.GreaterOrEqual(AvatarCatalog.Tops.Length, 71);
            Assert.GreaterOrEqual(System.Enum.GetValues(typeof(Bottom)).Length, 20);
            Assert.GreaterOrEqual(System.Enum.GetValues(typeof(Shoe)).Length, 16);
        }

        [Test]
        public void AvatarCodeRoundTrips()
        {
            var a = new AvatarState
            {
                skin = 3, hair = 2, hairColor = 4, top = 5, topColor = 6, bottom = 1, bottomColor = 2, shoe = 3, shoeColor = 7,
                accessory = (int)Accessory.Cap, eyewear = (int)Accessory.RoundGlasses, beard = (int)Accessory.Goatee, mark = (int)Accessory.Freckles,
                hatColor = 3, face = (int)FaceShape.Heart, eyes = (int)EyeShape.Almond, eyeColor = 2, brows = (int)BrowShape.Thick, browColor = 1,
                nose = (int)NoseShape.Button, mouth = (int)MouthShape.Gap, lipColor = 2,
            };
            var b = AvatarCatalog.Parse(a.Code);
            Assert.IsNotNull(b);
            Assert.AreEqual(a.Code, b.Code);
            Assert.IsNull(AvatarCatalog.Parse("n'importe quoi"));
            Assert.IsNull(AvatarCatalog.Parse(""));
            // Valeurs hors limites : ramenées dans les palettes, jamais d'exception.
            Assert.IsNotNull(AvatarCatalog.Parse("999-0-999-999-999-0-999-0-999-0"));
        }

        [Test]
        public void OldAvatarCodesStillReadAndTheirAccessoryFindsItsSlot()
        {
            // Code d'avant Mon Basile détaillé : dix champs, un seul accessoire (ici des lunettes, puis une moustache).
            var glasses = AvatarCatalog.Parse("1-2-0-3-4-0-1-2-3-" + (int)Accessory.Glasses);
            Assert.IsNotNull(glasses);
            Assert.AreEqual(0, glasses.accessory, "les lunettes ne sont plus un chapeau");
            Assert.AreEqual((int)Accessory.Glasses, glasses.eyewear);
            var mustache = AvatarCatalog.Parse("1-2-0-3-4-0-1-2-3-" + (int)Accessory.Mustache);
            Assert.AreEqual((int)Accessory.Mustache, mustache.beard);
            var cap = AvatarCatalog.Parse("1-2-0-3-4-0-1-2-3-" + (int)Accessory.Cap);
            Assert.AreEqual((int)Accessory.Cap, cap.accessory, "un chapeau reste un chapeau");
            // Valeurs inconnues (version plus récente, code abîmé) : ramenées à une valeur sûre, jamais d'exception.
            Assert.IsNotNull(AvatarCatalog.Parse("1-999-0-3-4-0-1-2-3-999-999-999-999-999-999-999-999-999-999-999-999-999"));
            Assert.DoesNotThrow(() => HeadArtist.Portrait(AvatarCatalog.ToHead(AvatarCatalog.Parse("1-999-0-3-4-0-1-2-3-999-999-999-999-999-999-999-999-999-999-999-999-999")), 48));
        }

        [Test]
        public void TheFaceIsFreeAndEveryPieceHasItsTab()
        {
            // La forme du visage, le nez et la peau de départ ne se vendent pas : chacun peut se ressembler.
            foreach (var it in AvatarCatalog.All)
            {
                if (it.Tab == AvatarTab.Face || it.Tab == AvatarTab.Nose) Assert.AreEqual(ItemUnlock.Free, it.Unlock, it.Key);
                if (it.IsColor) continue;
                // Une pièce se porte puis se lit comme portée, dans son onglet.
                var a = new AvatarState();
                AvatarCatalog.Wear(a, it);
                Assert.IsTrue(AvatarCatalog.Worn(a, it), it.Key);
            }
            // Chaque emplacement a son « rien », gratuit.
            foreach (var key in new[] { "acc.None", "eyewear.None", "beard.None", "mark.None" })
                Assert.AreEqual(ItemUnlock.Free, AvatarCatalog.Get(key).Unlock, key);
            // On porte un chapeau, des lunettes, une barbe et un détail en même temps.
            var all = new AvatarState();
            foreach (var key in new[] { "acc.Cap", "acc.RoundGlasses", "acc.Goatee", "acc.Freckles" }) AvatarCatalog.Wear(all, AvatarCatalog.Get(key));
            var head = AvatarCatalog.ToHead(all);
            Assert.AreEqual(Accessory.Cap, head.Accessory);
            Assert.AreEqual(Accessory.RoundGlasses, head.Eyewear);
            Assert.AreEqual(Accessory.Goatee, head.Beard);
            Assert.AreEqual(Accessory.Freckles, head.Mark);
        }

        [Test]
        public void HeadImagesAreSharedWhenOnlyOneLayerChanges()
        {
            var a = new AvatarState();
            var hair = a.Clone(); hair.hair = (int)HairStyle.Afro;
            var eyes = a.Clone(); eyes.eyes = (int)EyeShape.Almond;
            var hat = a.Clone(); hat.accessory = (int)Accessory.Cap;
            var ha = AvatarCatalog.ToHead(a);
            // Changer d'yeux ne redessine que le visage ; changer de coiffure ne redessine pas le chapeau ni les lunettes.
            Assert.AreEqual(ha.LayerKey, AvatarCatalog.ToHead(eyes).LayerKey);
            Assert.AreEqual(ha.HairKey, AvatarCatalog.ToHead(eyes).HairKey);
            Assert.AreNotEqual(ha.Look.Key, AvatarCatalog.ToHead(eyes).Look.Key);
            Assert.AreEqual(ha.AccKey, AvatarCatalog.ToHead(hair).AccKey);
            Assert.AreNotEqual(ha.HairKey, AvatarCatalog.ToHead(hair).HairKey);
            Assert.AreNotEqual(ha.AccKey, AvatarCatalog.ToHead(hat).AccKey);
            Assert.IsFalse(ha.HasAccLayer);
            Assert.IsTrue(AvatarCatalog.ToHead(hat).HasAccLayer);
            // Un chapeau se resserre sur un crâne nu : c'est un autre dessin ; entre deux coiffures avec cheveux, le même.
            var hatBuzz = hat.Clone(); hatBuzz.hair = (int)HairStyle.Buzz;
            var hatAfro = hat.Clone(); hatAfro.hair = (int)HairStyle.Afro;
            Assert.AreNotEqual(AvatarCatalog.ToHead(hat).AccKey, AvatarCatalog.ToHead(hatBuzz).AccKey);
            Assert.AreEqual(AvatarCatalog.ToHead(hat).AccKey, AvatarCatalog.ToHead(hatAfro).AccKey);
        }

        [Test]
        public void ChangingHatKeepsBackAndHairImagesWhenTheCutIsTheSame()
        {
            // Changer de chapeau (ou sa couleur, ou de lunettes) ne redessine que le calque des objets, sauf si le chapeau
            // coupe les cheveux autrement. Sinon, dans Mon Basile, chaque chapeau faisait attendre trois dessins au lieu d'un.
            var bare = new AvatarState();
            var crown = bare.Clone(); crown.accessory = (int)Accessory.Crown;
            var tinted = crown.Clone(); tinted.hatColor = 3; tinted.eyewear = (int)Accessory.Glasses;
            var cap = bare.Clone(); cap.accessory = (int)Accessory.Cap;
            var backCap = bare.Clone(); backCap.accessory = (int)Accessory.BackCap;
            var hb = AvatarCatalog.ToHead(bare);
            foreach (var same in new[] { crown, tinted })
            {
                Assert.AreEqual(hb.LayerKey, AvatarCatalog.ToHead(same).LayerKey);
                Assert.AreEqual(hb.HairKey, AvatarCatalog.ToHead(same).HairKey);
                Assert.AreNotEqual(hb.AccKey, AvatarCatalog.ToHead(same).AccKey);
            }
            Assert.AreNotEqual(hb.HairKey, AvatarCatalog.ToHead(cap).HairKey);
            Assert.AreEqual(AvatarCatalog.ToHead(cap).HairKey, AvatarCatalog.ToHead(backCap).HairKey);
            Assert.AreEqual(AvatarCatalog.ToHead(cap).LayerKey, AvatarCatalog.ToHead(backCap).LayerKey);

            // La preuve par le dessin : pour chaque coiffure, deux chapeaux de même coupe donnent le même fond et les mêmes cheveux.
            const int n = 48;
            // Toutes les coiffures : une image partagée à tort montrerait les cheveux d'un autre chapeau.
            foreach (HairStyle hair in System.Enum.GetValues(typeof(HairStyle)))
            {
                var first = new Dictionary<string, (Accessory hat, Raster back, Raster front)>();
                foreach (Accessory hat in System.Enum.GetValues(typeof(Accessory)))
                {
                    var st = new AvatarState { hair = (int)hair, accessory = (int)hat };
                    var h = AvatarCatalog.ToHead(st);
                    h.Accessory = hat; // tous les chapeaux, même ceux qu'un autre emplacement porterait
                    string key = HeadArtist.HairCutKey(hat, hair);
                    var back = HeadArtist.Back(h, n);
                    var front = HeadArtist.Front(h, n, 1);
                    if (!first.TryGetValue(key, out var f)) { first[key] = (hat, back, front); continue; }
                    Assert.IsTrue(SamePixels(f.back, back), $"fond différent : {f.hat} et {hat}, coiffure {hair}");
                    Assert.IsTrue(SamePixels(f.front, front), $"cheveux différents : {f.hat} et {hat}, coiffure {hair}");
                }
            }

            // Lunettes et couleur du chapeau : elles ne sont pas dans la clé du fond ni des cheveux, donc elles ne doivent
            // rien y dessiner, quelles que soient la coiffure et les lunettes.
            foreach (HairStyle hair in System.Enum.GetValues(typeof(HairStyle)))
            {
                var plain = AvatarCatalog.ToHead(new AvatarState { hair = (int)hair, accessory = (int)Accessory.Cap });
                Raster back0 = HeadArtist.Back(plain, n), front0 = HeadArtist.Front(plain, n, 1);
                foreach (Accessory eye in System.Enum.GetValues(typeof(Accessory)))
                {
                    var st = new AvatarState { hair = (int)hair, accessory = (int)Accessory.Cap, eyewear = (int)eye, hatColor = 3 };
                    var h = AvatarCatalog.ToHead(st);
                    if (h.LayerKey != plain.LayerKey || h.HairKey != plain.HairKey) continue; // clé différente : image à part
                    Assert.IsTrue(SamePixels(back0, HeadArtist.Back(h, n)), $"fond différent avec {eye}, coiffure {hair}");
                    Assert.IsTrue(SamePixels(front0, HeadArtist.Front(h, n, 1)), $"cheveux différents avec {eye}, coiffure {hair}");
                }
            }
        }

        static bool SamePixels(Raster a, Raster b)
        {
            if (a.Pixels.Length != b.Pixels.Length) return false;
            for (int i = 0; i < a.Pixels.Length; i++) if (!a.Pixels[i].Equals(b.Pixels[i])) return false;
            return true;
        }

        [Test]
        public void ChestsAndSeasonGiveCustomisationItems()
        {
            // Le parcours de saison : plus d'un palier sur deux donne un objet pour Basile.
            int items = 0;
            foreach (var r in SeasonPath.Rewards) if (r.Item != null) items++;
            Assert.GreaterOrEqual(items, SeasonPath.Tiers / 2);
            // Coffre légendaire : un objet jamais possédé, et les objets réservés aux coffres finissent tous par sortir.
            var p = InSeason();
            var seen = new HashSet<string>();
            for (uint i = 0; i < 400; i++)
            {
                var it = AvatarCatalog.RandomChestItem(p, i * 7919u + 3u);
                if (it == null) break;
                Assert.IsFalse(AvatarCatalog.Owns(p, it), it.Key);
                Assert.IsTrue(it.Unlock == ItemUnlock.Chest || it.Unlock == ItemUnlock.Coins, it.Key);
                AvatarCatalog.Grant(p, it.Key);
                seen.Add(it.Key);
            }
            foreach (var it in AvatarCatalog.All)
                if (it.Unlock == ItemUnlock.Chest) Assert.IsTrue(seen.Contains(it.Key), it.Key + " ne sort jamais des coffres");
            // Coffre épique : seulement un petit objet de la boutique.
            var q = InSeason();
            var small = AvatarCatalog.RandomCoinItem(q, 12345u, AvatarCatalog.EpicChestMaxPrice);
            Assert.IsNotNull(small);
            Assert.LessOrEqual(small.UnlockValue, AvatarCatalog.EpicChestMaxPrice);
        }

        [Test]
        public void SameHeadIsSharedByOutfits()
        {
            var a = new AvatarState();
            var b = a.Clone(); b.top = 4; b.bottomColor = 9;
            Assert.AreEqual(AvatarCatalog.ToHead(a).Id, AvatarCatalog.ToHead(b).Id, "la tête ne dépend pas de la tenue");
            Assert.AreNotEqual(AvatarCatalog.ToHead(a).BodyKey, AvatarCatalog.ToHead(b).BodyKey, "le corps, si");
            Assert.GreaterOrEqual(AvatarCatalog.ToHead(a).Id, AvatarCatalog.AvatarHeadBase);
        }

        [Test]
        public void SeasonStartResetsEverythingButRecordAndPurchases()
        {
            var p = Fresh();
            p.unlockedHeads.AddRange(new[] { 1, 2, 3, 4, 5 });
            p.ownedProducts.Add(Shop.Starter);
            p.adsRemoved = true;
            p.coins = 35000;
            p.level = 49;
            p.xp = 1394;
            p.bestScore = 26939;
            p.streakShields = 2;
            p.surpriseTickets = 3;
            p.ownedPlanks.AddRange(new[] { BeginnerQuest.BambooPlank, 4, 6 });
            p.selectedPlank = 6;
            p.gamesPlayed = 240;
            p.quest.done = BeginnerQuest.Steps.Length;
            p.adRewards.plankViews = 7;
            p.chestsOpened = 31;
            int kept = SeasonPath.Start(p);
            Assert.AreEqual(0, kept);
            Assert.AreEqual(0, p.coins, "les pièces repartent de zéro");
            Assert.AreEqual(1, p.level);
            Assert.AreEqual(0, p.xp);
            Assert.AreEqual(0, p.seasonXp);
            Assert.AreEqual(0, p.streakShields);
            Assert.AreEqual(0, p.surpriseTickets);
            Assert.AreEqual(26939, p.bestScore, "le record reste");
            Assert.IsTrue(p.adsRemoved, "un achat ne se perd jamais");
            CollectionAssert.AreEquivalent(new[] { 0 }, p.ownedPlanks, "toutes les planches repartent, même celles gagnées sans pièces");
            Assert.AreEqual(0, p.selectedPlank);
            // La quête du débutant et les vidéos repartent : leurs planches se regagnent comme pour un nouveau joueur.
            Assert.IsTrue(BeginnerQuest.Active(p));
            Assert.AreEqual(0, BeginnerQuest.Value(p, BeginnerQuest.Steps[0]), "les parties d'avant ne comptent plus pour la quête");
            Assert.AreEqual(0, p.adRewards.plankViews);
            Assert.AreEqual(0, p.chestsOpened);
            Assert.AreEqual(AvatarCatalog.GoldenSkin, p.avatar.skin, "Basile doré garde sa peau dorée");
            Assert.AreEqual(61, AvatarCatalog.LegacyHead(p));
            Assert.AreEqual(0, p.seasonWelcomeCoins, "fenêtre d'accueil à montrer, sans pièces");
            p.coins = 500;
            Assert.AreEqual(0, SeasonPath.Start(p), "une seule fois");
            Assert.AreEqual(500, p.coins);

            // Un joueur déjà passé à Mon Basile pendant les essais (avant la remise à zéro) repart de zéro lui aussi.
            var tester = InSeason();
            tester.seasonReset = 0;
            tester.coins = 32023;
            tester.level = 49;
            AvatarCatalog.Grant(tester, "acc.Cap");
            Assert.IsTrue(SeasonPath.NeedsStart(tester));
            SeasonPath.Start(tester);
            Assert.AreEqual(0, tester.coins);
            Assert.AreEqual(1, tester.level);
            Assert.IsFalse(AvatarCatalog.Owns(tester, "acc.Cap"));
            Assert.IsFalse(SeasonPath.NeedsStart(tester));

            // Les pièces achetées avec de l'argent et pas encore dépensées ne se perdent pas.
            var buyer = Fresh();
            buyer.coins = 9000;
            buyer.coinsBought = 2200;
            Assert.AreEqual(2200, SeasonPath.Start(buyer));
            Assert.AreEqual(2200, buyer.coins);

            var n = InSeason();
            Assert.AreEqual(0, n.seasonWelcomeCoins);
            Assert.AreEqual(0, AvatarCatalog.LegacyHead(n));
        }

        [Test]
        public void SeasonPassIsPacedOverWeeksNotOneGame()
        {
            // Une énorme partie (27 000 points, XP doublée) ne donne plus que le début du parcours.
            var t = new EconomyTuning();
            var p = InSeason();
            EconomyRun.Apply(t, p, new RunStats { Score = 27000, Special = SpecialKind.DoubleXp }, "2027-01-01");
            Assert.That(SeasonPath.Tier(p), Is.InRange(1, 2));
            // Les paliers coûtent de plus en plus cher, et les totaux tombent juste.
            Assert.AreEqual(150, SeasonPath.XpForTier(1));
            Assert.Greater(SeasonPath.XpForTier(30), 8 * SeasonPath.XpForTier(1));
            int sum = 0;
            for (int i = 1; i <= SeasonPath.Tiers; i++) { sum += SeasonPath.XpForTier(i); Assert.AreEqual(sum, SeasonPath.XpToReach(i)); }
            Assert.AreEqual(sum, SeasonPath.TotalXp);
            // Juste avant et juste après un palier.
            var q = InSeason();
            q.seasonXp = SeasonPath.XpToReach(5) - 1;
            Assert.AreEqual(4, SeasonPath.Tier(q));
            Assert.AreEqual(SeasonPath.XpForTier(5) - 1, SeasonPath.XpInTier(q));
            q.seasonXp++;
            Assert.AreEqual(5, SeasonPath.Tier(q));
            Assert.AreEqual(0, SeasonPath.XpInTier(q));
            Assert.AreEqual(SeasonPath.XpForTier(6), SeasonPath.XpNeeded(q));
            q.seasonXp = SeasonPath.TotalXp + 500;
            Assert.AreEqual(SeasonPath.Tiers, SeasonPath.Tier(q));
            Assert.AreEqual(1f, SeasonPath.TierFraction(q));
            // Un joueur régulier (10 parties de 3 000 points par jour) met entre trois et six semaines.
            int perDay = 10 * SeasonPath.GameXp(3000);
            Assert.That(SeasonPath.TotalXp / perDay, Is.InRange(21, 42));
        }

        [Test]
        public void ColoursAndBigItemsAreExpensive()
        {
            // Les petits objets restent abordables au début ; les couleurs originales et les beaux objets coûtent cher.
            int cheap = 0;
            foreach (var it in AvatarCatalog.All)
            {
                if (it.Unlock != ItemUnlock.Coins) continue;
                if (it.IsColor) Assert.GreaterOrEqual(it.UnlockValue, AvatarCatalog.ColorPrice, it.Key);
                else if (it.UnlockValue <= 500) cheap++;
                if (it.Rarity == Rarity.Epic) Assert.GreaterOrEqual(it.UnlockValue, AvatarCatalog.EpicPrice, it.Key);
            }
            Assert.GreaterOrEqual(cheap, 30, "assez de petits objets pour les premiers jours");
            Assert.AreEqual(AvatarCatalog.SpecialColorPrice, AvatarCatalog.Get("col.hair.6").UnlockValue);
            Assert.AreEqual(AvatarCatalog.EyeColorPrice, AvatarCatalog.Get("col.eye.8").UnlockValue);
        }

        [Test]
        public void PremiumTrackNeedsThePassAndIsClaimedOncePerTier()
        {
            var p = InSeason();
            SeasonPath.AddXp(p, SeasonPath.XpToReach(3) + 5);
            Assert.AreEqual(3, SeasonPath.Tier(p));
            // Sans le passe : la voie gratuite seule compte, les lots Premium attendent.
            Assert.IsFalse(SeasonPath.HasPremium(p));
            Assert.AreEqual(3, SeasonPath.Unclaimed(p));
            Assert.AreEqual(3, SeasonPath.PremiumWaiting(p));
            Assert.IsFalse(SeasonPath.ClaimPremium(p, 1), "pas de lot Premium sans le passe");
            Assert.IsTrue(SeasonPath.Claim(p, 1), "la voie gratuite reste ouverte à tous");

            // Achat du passe : les paliers déjà atteints s'ouvrent aussi.
            int coins = p.coins;
            Assert.IsTrue(Shop.Grant(p, Shop.CurrentPass));
            Assert.IsTrue(SeasonPath.HasPremium(p));
            Assert.AreEqual(coins, p.coins, "le passe ne donne rien d'autre que la voie Premium");
            Assert.AreEqual(2 + 3, SeasonPath.Unclaimed(p));
            var first = SeasonPath.PremiumRewards[0];
            int items = p.avatarItems.Count;
            Assert.IsTrue(SeasonPath.ClaimPremium(p, 1));
            if (first.Item != null) { Assert.AreEqual(items + 1, p.avatarItems.Count); Assert.IsTrue(AvatarCatalog.Owns(p, first.Item)); }
            else Assert.AreEqual(coins + first.Coins, p.coins);
            Assert.IsFalse(SeasonPath.ClaimPremium(p, 1), "une seule fois");
            Assert.IsFalse(SeasonPath.ClaimPremium(p, 4), "palier pas encore atteint");
            // Restauration : le passe n'est donné qu'une fois, et rien n'est remis à zéro.
            Assert.IsFalse(Shop.Grant(p, Shop.CurrentPass));
            Assert.IsTrue(p.seasonClaimedPremium.Contains(1));
        }

        [Test]
        public void BothTracksGiveSomethingAtEveryTierAndOnlyStyle()
        {
            Assert.AreEqual(SeasonPath.Tiers, SeasonPath.Rewards.Count);
            Assert.AreEqual(SeasonPath.Tiers, SeasonPath.PremiumRewards.Count);
            int premiumItems = 0;
            var seen = new HashSet<string>();
            for (int i = 0; i < SeasonPath.Tiers; i++)
            {
                foreach (var r in new[] { SeasonPath.Rewards[i], SeasonPath.PremiumRewards[i] })
                {
                    Assert.AreEqual(i + 1, r.Tier);
                    Assert.IsTrue(r.Item != null || r.Coins > 0, "palier " + r.Tier + " vide");
                    if (r.Item == null) continue;
                    Assert.NotNull(AvatarCatalog.Get(r.Item), r.Item);
                    Assert.IsTrue(seen.Add(r.Item), r.Item + " donné deux fois");
                }
                if (SeasonPath.PremiumRewards[i].Item != null) premiumItems++;
                // Le lot Premium d'un palier vaut au moins celui de la voie gratuite quand ce sont des pièces.
                if (SeasonPath.PremiumRewards[i].Item == null && SeasonPath.Rewards[i].Item == null)
                    Assert.GreaterOrEqual(SeasonPath.PremiumRewards[i].Coins, SeasonPath.Rewards[i].Coins);
            }
            // Une pièce de la voie Premium ne peut s'obtenir que par le passe (ni boutique, ni coffre).
            foreach (var it in AvatarCatalog.All)
                if (it.Unlock == ItemUnlock.Pass) Assert.IsTrue(it.UnlockValue >= 1 && it.UnlockValue <= SeasonPath.Tiers, it.Key);
            // Peaux, formes du visage et nez restent gratuits : jamais dans la voie payante.
            foreach (var it in AvatarCatalog.All)
                if (it.Tab == AvatarTab.Skin || it.Tab == AvatarTab.Face || it.Tab == AvatarTab.Nose) Assert.AreNotEqual(ItemUnlock.Pass, it.Unlock, it.Key);
            var pass = Shop.Get(Shop.CurrentPass);
            Assert.NotNull(pass);
            Assert.AreEqual(ProductKind.NonConsumable, pass.Kind);
            Assert.AreEqual(SeasonPath.Current, pass.SeasonPass);
            Assert.AreEqual(0, pass.Coins);
            Assert.IsFalse(pass.RemovesAds);
        }

        [Test]
        public void SeasonPathIsClaimedOncePerTier()
        {
            var p = InSeason();
            Assert.AreEqual(0, SeasonPath.Tier(p));
            Assert.IsFalse(SeasonPath.Claim(p, 1));
            SeasonPath.AddXp(p, SeasonPath.XpToReach(2) + 10);
            Assert.AreEqual(2, SeasonPath.Tier(p));
            Assert.AreEqual(2, SeasonPath.Unclaimed(p));
            Assert.IsTrue(SeasonPath.Claim(p, 1));
            Assert.IsFalse(SeasonPath.Claim(p, 1), "pas deux fois");
            Assert.IsFalse(SeasonPath.Claim(p, 3), "palier pas atteint");
            Assert.AreEqual(1, SeasonPath.Unclaimed(p));
            SeasonPath.AddXp(p, 1000000);
            Assert.AreEqual(SeasonPath.Tiers, SeasonPath.Tier(p));
            Assert.AreEqual(1f, SeasonPath.TierFraction(p));
        }

        [Test]
        public void NoSeasonXpBeforeTheSeason()
        {
            var p = Fresh();
            SeasonPath.AddXp(p, 500);
            Assert.AreEqual(0, p.seasonXp);
        }

        [Test]
        public void BuyingNeedsCoinsAndOnlyCoinItemsAreSold()
        {
            var p = InSeason();
            var it = AvatarCatalog.All.First(i => i.Unlock == ItemUnlock.Coins && !i.IsColor);
            p.coins = it.UnlockValue - 1;
            Assert.IsFalse(AvatarCatalog.Buy(p, it));
            p.coins = it.UnlockValue;
            Assert.IsTrue(AvatarCatalog.Buy(p, it));
            Assert.AreEqual(0, p.coins);
            Assert.IsTrue(AvatarCatalog.Owns(p, it));
            Assert.IsFalse(AvatarCatalog.Buy(p, it), "déjà à lui");
            var golden = AvatarCatalog.All.FirstOrDefault(i => i.Unlock == ItemUnlock.Golden);
            if (golden != null) { p.coins = 1000000; Assert.IsFalse(AvatarCatalog.Buy(p, golden), "jamais avec des pièces"); }
        }

        [Test]
        public void DailyShopIsStableForADayAndOnlyUnownedItems()
        {
            var p = InSeason();
            var a = DailyShop.Offers(p, "2026-12-21");
            var b = DailyShop.Offers(p, "2026-12-21");
            Assert.AreEqual(DailyShop.Size, a.Count);
            CollectionAssert.AreEqual(a.Select(i => i.Key), b.Select(i => i.Key));
            Assert.AreEqual(a.Count, a.Select(i => i.Key).Distinct().Count());
            foreach (var it in a) { Assert.AreEqual(ItemUnlock.Coins, it.Unlock); Assert.IsFalse(it.IsColor); }
            // Un achat ne change pas les offres du jour : la pièce reste affichée (« Acheté »), les autres ne bougent pas.
            AvatarCatalog.Grant(p, a[0].Key);
            CollectionAssert.AreEqual(a.Select(i => i.Key), DailyShop.Offers(p, "2026-12-21").Select(i => i.Key));
            Assert.IsTrue(DailyShop.AnyLeft(p, "2026-12-21"));
            // Le lendemain : un nouveau tirage, sans la pièce déjà possédée.
            var next = DailyShop.Offers(p, "2026-12-22");
            Assert.AreEqual(DailyShop.Size, next.Count);
            Assert.IsFalse(next.Any(i => i.Key == a[0].Key), "plus proposée une fois à lui");
        }

        [Test]
        public void LegendaryChestsGiveAvatarItemsInSeasonNotHeads()
        {
            var p = InSeason();
            int heads = p.unlockedHeads.Count;
            int items = 0;
            for (uint s = 1; s < 4000 && items < 3; s++)
            {
                var loot = Chest.Roll(p, s);
                Assert.IsNull(loot.Head, "plus de têtes en saison");
                if (loot.Tier == Rarity.Legendary) { Assert.IsNotNull(loot.Item); Assert.IsTrue(AvatarCatalog.Owns(p, loot.Item)); items++; }
            }
            Assert.Greater(items, 0);
            Assert.AreEqual(heads, p.unlockedHeads.Count);
        }

        [Test]
        public void SurpriseMachineGivesItemsWithoutDuplicates()
        {
            var p = InSeason();
            var odds = SurpriseBox.Odds(p);
            Assert.IsFalse(odds.Any(o => o.Kind == PrizeKind.Head));
            Assert.IsTrue(odds.Any(o => o.Kind == PrizeKind.Item));
            Assert.AreEqual(1f, odds.Sum(o => o.Chance), 1e-3);
            var seen = new HashSet<string>();
            for (uint s = 1; s < 60; s++)
            {
                p.coins = SurpriseBox.Price;
                var prize = SurpriseBox.Open(p, s);
                if (prize == null) break;
                if (prize.Kind == PrizeKind.Item) Assert.IsTrue(seen.Add(prize.Item.Key), "doublon : " + prize.Item.Key);
            }
        }

        [Test]
        public void DuelHelloCarriesTheAvatarAndStaysReadableWithout()
        {
            var a = new AvatarState { top = 3, hair = 2 };
            var h = DuelProtocol.ReadHello(DuelProtocol.Hello(new DuelHello { Name = "Léa", Head = 61, Plank = 2, Avatar = a.Code }));
            Assert.AreEqual("Léa", h.Name);
            Assert.AreEqual(61, h.Head);
            Assert.AreEqual(a.Code, h.Avatar);
            var old = DuelProtocol.ReadHello(DuelProtocol.Hello(new DuelHello { Name = "Tom", Head = 4, Plank = 1 }));
            Assert.AreEqual(4, old.Head);
            Assert.IsTrue(string.IsNullOrEmpty(old.Avatar));
            Assert.AreEqual(HeadCatalog.Get(4).Id, AvatarCatalog.HeadOf(4, old.Avatar).Id);
        }

        [Test]
        public void SortKeepsEveryPieceAndPutsTheRightOnesFirst()
        {
            var p = new Profile();
            var pieces = AvatarCatalog.Pieces(AvatarTab.Top);
            // J'achète la pièce à pièces la plus chère de l'onglet.
            AvatarItem dear = null;
            foreach (var it in pieces) if (it.Unlock == ItemUnlock.Coins && (dear == null || it.UnlockValue > dear.UnlockValue)) dear = it;
            Assert.NotNull(dear);
            p.avatarItems.Add(dear.Key);

            foreach (AvatarSort sort in System.Enum.GetValues(typeof(AvatarSort)))
            {
                var sorted = AvatarCatalog.Sorted(p, AvatarTab.Top, sort);
                Assert.AreEqual(pieces.Count, sorted.Count, sort.ToString());
                CollectionAssert.AreEquivalent(pieces, sorted, sort + " : aucune pièce perdue ni en double");
            }
            CollectionAssert.AreEqual(pieces, AvatarCatalog.Sorted(p, AvatarTab.Top, AvatarSort.Style), "style = ordre du catalogue");

            var owned = AvatarCatalog.Sorted(p, AvatarTab.Top, AvatarSort.Owned);
            bool seenLocked = false;
            foreach (var it in owned)
            {
                if (!AvatarCatalog.Owns(p, it)) seenLocked = true;
                else Assert.False(seenLocked, "une pièce acquise après une pièce pas encore acquise");
            }

            var rare = AvatarCatalog.Sorted(p, AvatarTab.Top, AvatarSort.Rarity);
            for (int k = 1; k < rare.Count; k++) Assert.GreaterOrEqual((int)rare[k - 1].Rarity, (int)rare[k].Rarity);

            var price = AvatarCatalog.Sorted(p, AvatarTab.Top, AvatarSort.Price);
            int last = -1; bool pastCoins = false;
            foreach (var it in price)
            {
                if (it.Unlock != ItemUnlock.Free && it.Unlock != ItemUnlock.Coins) { pastCoins = true; continue; }
                Assert.False(pastCoins, "une pièce à prix après celles qui se gagnent en jouant");
                int cost = it.Unlock == ItemUnlock.Free ? 0 : it.UnlockValue;
                Assert.GreaterOrEqual(cost, last);
                last = cost;
            }
            CollectionAssert.AreEqual(AvatarCatalog.Sorted(new Profile(), AvatarTab.Top, AvatarSort.Price), price, "acheter une pièce ne la déplace pas");
        }

        [Test]
        public void OldRecordsAreDividedByFourExactlyOnce()
        {
            const string world = "monde_neuf";
            var p = Fresh();
            p.bestScore = 26939;
            p.pendingScores.Add(new PendingScore { board = ScoreRebalance.OldWorld, score = 8003 });
            p.pendingScores.Add(new PendingScore { board = ScoreRebalance.OlderWorld, score = 3 });
            p.pendingScores.Add(new PendingScore { board = "bascule_jour", score = 5000 });
            p.pendingScores.Add(new PendingScore { board = League.Board, score = 120 });
            Assert.IsTrue(ScoreRebalance.Apply(p, world));
            Assert.AreEqual(6734, p.bestScore);
            Assert.AreEqual(world, p.pendingScores[0].board);
            Assert.AreEqual(2000, p.pendingScores[0].score);
            Assert.AreEqual(1, p.pendingScores[1].score, "un record ne disparaît pas");
            Assert.AreEqual(5000, p.pendingScores[2].score, "le classement du jour ne change pas");
            Assert.AreEqual(120, p.pendingScores[3].score, "la ligue ne change pas");

            // Les pièces gagnées par un record se jugent sur le record divisé.
            SeasonPath.Start(p);
            Assert.AreEqual(6734, p.bestScore);
            foreach (var it in AvatarCatalog.All)
                if (it.Unlock == ItemUnlock.Score) Assert.AreEqual(it.UnlockValue <= 6734, AvatarCatalog.Owns(p, it), it.Key);

            // Jamais deux fois, même après un nouveau record ou un nouveau score en attente.
            p.bestScore = 9000;
            p.pendingScores.Add(new PendingScore { board = world, score = 9000 });
            Assert.IsFalse(ScoreRebalance.Apply(p, world));
            Assert.AreEqual(9000, p.bestScore);
            Assert.AreEqual(9000, p.pendingScores[4].score);

            // Un nouveau joueur est marqué dès le premier lancement : son premier record n'est jamais divisé.
            var fresh = new Profile();
            ScoreRebalance.Apply(fresh, world);
            fresh.bestScore = 1200;
            Assert.IsFalse(ScoreRebalance.Apply(fresh, world));
            Assert.AreEqual(1200, fresh.bestScore);
        }

        [Test]
        public void DuelRecordCountsWinsDrawsAndLosses()
        {
            // Duels d'avant : joués et gagnés seulement ; le reste est compté perdu, une seule fois.
            var p = new Profile { duelsPlayed = 40, duelWins = 24 };
            p.Sanitize();
            Assert.AreEqual("24-0-16", DuelRecord.Of(p).Code);
            var t = new DuelTuning();
            DuelRules.Record(p, DuelOutcome.Win, t);
            DuelRules.Record(p, DuelOutcome.Draw, t);
            DuelRules.Record(p, DuelOutcome.Lose, t);
            p.duelsPlayed += 3; // victoires creuses : jouées, mais pas dans le bilan
            p.Sanitize();
            Assert.AreEqual("25-1-17", DuelRecord.Of(p).Code);
            Assert.AreEqual(58, DuelRecord.Of(p).Percent);
            Assert.AreEqual(100, new DuelRecord(3, 0, 0).Percent);
            Assert.AreEqual(99, new DuelRecord(999, 0, 1).Percent);
            Assert.AreEqual(0, new DuelRecord().Percent);
            Assert.AreEqual("25-1-17", DuelRecord.Parse("25-1-17").Code);
            foreach (var bad in new[] { null, "", "1-2", "1-2-3-4", "a-1-2", "1--2", "999999-0-0", "+1-0-0" }) Assert.IsNull(DuelRecord.Parse(bad), bad);
        }

        [Test]
        public void RivalsKeepTheLatestOpponents()
        {
            var p = new Profile();
            DuelRival.Record(p, "", DuelOutcome.Win);
            Assert.AreEqual(0, p.rivals.Count, "adversaire inconnu : rien à retenir");
            DuelRival.Record(p, "lea", DuelOutcome.Win);
            for (int i = 0; i < DuelRival.Max - 1; i++) DuelRival.Record(p, "j" + i, DuelOutcome.Lose);
            DuelRival.Record(p, "lea", DuelOutcome.Lose);
            DuelRival.Record(p, "nouveau", DuelOutcome.Draw);
            Assert.AreEqual(DuelRival.Max, p.rivals.Count);
            Assert.AreEqual(1, DuelRival.Find(p, "lea").wins);
            Assert.AreEqual(1, DuelRival.Find(p, "lea").losses);
            Assert.IsNull(DuelRival.Find(p, "j0"), "le plus ancien est oublié");
        }

        [Test]
        public void DuelHelloCarriesTheRecord()
        {
            var h = DuelProtocol.ReadHello(DuelProtocol.Hello(new DuelHello { Name = "Léa", Head = 4, Plank = 2, Id = "Ab3-x_9", Record = new DuelRecord(18, 2, 21) }));
            Assert.AreEqual("Léa", h.Name); Assert.AreEqual(2, h.Plank); Assert.AreEqual("", h.Avatar);
            Assert.AreEqual("Ab3-x_9", h.Id); Assert.AreEqual("18-2-21", h.Record.Code);
            Assert.AreEqual("", DuelProtocol.ReadHello(DuelProtocol.Hello(new DuelHello { Id = "<b>", Record = new DuelRecord() })).Id);
            var old = DuelProtocol.ReadHello(DuelProtocol.Hello(new DuelHello { Name = "Tom", Avatar = "1-2" }));
            Assert.IsNull(old.Record); Assert.AreEqual("", old.Id); Assert.AreEqual("1-2", old.Avatar);
        }
    }
}
