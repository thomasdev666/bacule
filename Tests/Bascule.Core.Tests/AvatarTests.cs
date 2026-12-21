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
            // Toutes les couleurs de peau sont gratuites (jamais vendues), sauf la peau dorée (offre de départ).
            foreach (var it in AvatarCatalog.All.Where(i => i.Tab == AvatarTab.Skin && i.IsColor && i.Value != AvatarCatalog.GoldenSkin))
                Assert.AreEqual(ItemUnlock.Free, it.Unlock, it.Key);
        }

        [Test]
        public void AvatarCodeRoundTrips()
        {
            var a = new AvatarState { skin = 3, hair = 2, hairColor = 4, top = 5, topColor = 6, bottom = 1, bottomColor = 2, shoe = 3, shoeColor = 7, accessory = 2 };
            var b = AvatarCatalog.Parse(a.Code);
            Assert.IsNotNull(b);
            Assert.AreEqual(a.Code, b.Code);
            Assert.IsNull(AvatarCatalog.Parse("n'importe quoi"));
            Assert.IsNull(AvatarCatalog.Parse(""));
            // Valeurs hors limites : ramenées dans les palettes, jamais d'exception.
            Assert.IsNotNull(AvatarCatalog.Parse("999-0-999-999-999-0-999-0-999-0"));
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
        public void SeasonStartKeepsPurchasesAndThanksOldPlayers()
        {
            var p = Fresh();
            p.unlockedHeads.AddRange(new[] { 1, 2, 3, 4, 5 });
            p.ownedProducts.Add(Shop.Starter);
            int coins = p.coins;
            int gift = SeasonPath.Start(p);
            Assert.Greater(gift, 0);
            Assert.AreEqual(coins + gift, p.coins);
            Assert.AreEqual(AvatarCatalog.GoldenSkin, p.avatar.skin, "Basile doré garde sa peau dorée");
            Assert.AreEqual(61, AvatarCatalog.LegacyHead(p));
            Assert.AreEqual(0, SeasonPath.Start(p), "une seule fois");

            var n = InSeason();
            Assert.AreEqual(0, n.seasonWelcomeCoins, "nouveau joueur : pas de cadeau");
            Assert.AreEqual(0, AvatarCatalog.LegacyHead(n));
        }

        [Test]
        public void SeasonPathIsClaimedOncePerTier()
        {
            var p = InSeason();
            Assert.AreEqual(0, SeasonPath.Tier(p));
            Assert.IsFalse(SeasonPath.Claim(p, 1));
            SeasonPath.AddXp(p, SeasonPath.XpPerTier * 2 + 10);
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
            AvatarCatalog.Grant(p, a[0].Key);
            Assert.IsFalse(DailyShop.Offers(p, "2026-12-21").Any(i => i.Key == a[0].Key), "plus proposée une fois à lui");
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
    }
}
