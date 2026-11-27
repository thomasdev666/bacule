using System;
using System.Collections.Generic;
using System.Linq;
using Bascule.Core;
using NUnit.Framework;

namespace Bascule.Core.Tests
{
    public class PlayStatsTests
    {
        static readonly DateTime Day0 = new DateTime(2026, 11, 28, 10, 0, 0);

        static int Pending(Profile p, char kind, string date, string name)
        {
            foreach (var l in StatsProtocol.Parse(p.stats.pending))
                if (l.Kind == kind && l.Date == date && l.Counts.TryGetValue(name, out int n)) return n;
            return 0;
        }

        [Test]
        public void NouvelleInstallationPuisRetourAuJour1()
        {
            var p = new Profile();
            PlayStats.OnSession(p, Day0, true);
            Assert.AreEqual("2026-11-28", p.stats.cohort);
            Assert.AreEqual(1, Pending(p, 'c', "2026-11-28", StatsProtocol.Install));
            Assert.AreEqual(1, Pending(p, 'j', "2026-11-28", StatsProtocol.Dau));
            Assert.AreEqual(1, Pending(p, 'j', "2026-11-28", StatsProtocol.DauNew));
            // Deuxième session le même jour : une session de plus, pas un joueur actif de plus.
            PlayStats.OnSession(p, Day0.AddHours(3), false);
            Assert.AreEqual(2, Pending(p, 'j', "2026-11-28", StatsProtocol.Sessions));
            Assert.AreEqual(1, Pending(p, 'j', "2026-11-28", StatsProtocol.Dau));
            // Le lendemain, même tard le soir : retour au jour 1, rangé dans la cohorte du jour d'installation.
            PlayStats.OnSession(p, Day0.Date.AddDays(1).AddHours(23), false);
            Assert.AreEqual(1, Pending(p, 'c', "2026-11-28", StatsProtocol.Back(1)));
            Assert.AreEqual(0, Pending(p, 'j', "2026-11-29", StatsProtocol.DauNew));
            // Jour 7 (pas de jour 4, 5, 6 dans la liste) ; puis jour 7 une deuxième fois : compté une seule fois.
            PlayStats.OnSession(p, Day0.AddDays(4), false);
            PlayStats.OnSession(p, Day0.AddDays(7), false);
            PlayStats.OnSession(p, Day0.AddDays(7).AddHours(2), false);
            Assert.AreEqual(1, Pending(p, 'c', "2026-11-28", StatsProtocol.Back(7)));
            Assert.AreEqual(0, Pending(p, 'c', "2026-11-28", "back_d4"));
        }

        [Test]
        public void AncienJoueurSansCohorte()
        {
            var p = new Profile { gamesPlayed = 40 };
            PlayStats.OnSession(p, Day0, false);
            Assert.AreEqual("", p.stats.cohort);
            PlayStats.OnRunEnd(p, Day0, 41, 3000, 200, false, false);
            // Pas d'étape du début de jeu (on n'a pas vu son installation), mais les compteurs du jour, oui.
            Assert.IsFalse(StatsProtocol.Parse(p.stats.pending).Any(l => l.Kind == StatsProtocol.Cohort));
            Assert.AreEqual(1, Pending(p, 'j', "2026-11-28", StatsProtocol.Games));
            Assert.AreEqual(1, Pending(p, 'j', "2026-11-28", StatsProtocol.Dau));
        }

        [Test]
        public void PremieresPartiesEtTranches()
        {
            var p = new Profile();
            PlayStats.OnSession(p, Day0, true);
            PlayStats.OnRunStart(p, Day0, 0);
            // 1re partie quittée en cours, reprise puis finie : les deux étapes, une seule fois chacune.
            PlayStats.OnRunEnd(p, Day0, 0, 300, 40, true, false);
            PlayStats.OnRunEnd(p, Day0, 1, 750, 95, false, true);
            PlayStats.OnRunEnd(p, Day0, 2, 5000, 400, false, true);
            Assert.AreEqual(1, Pending(p, 'c', "2026-11-28", StatsProtocol.Game1Start));
            Assert.AreEqual(1, Pending(p, 'c', "2026-11-28", StatsProtocol.Game1Quit));
            Assert.AreEqual(1, Pending(p, 'c', "2026-11-28", StatsProtocol.Game1End));
            Assert.AreEqual(1, Pending(p, 'c', "2026-11-28", "g1_score2"), "750 points : tranche 500-999");
            Assert.AreEqual(1, Pending(p, 'c', "2026-11-28", "g1_time2"), "95 s : tranche 60-119");
            Assert.AreEqual(0, Pending(p, 'c', "2026-11-28", "g1_score5"), "seule la 1re partie finie compte");
            Assert.AreEqual(2, Pending(p, 'j', "2026-11-28", StatsProtocol.Games));
            Assert.AreEqual(1, Pending(p, 'j', "2026-11-28", StatsProtocol.GamesQuit));
            Assert.AreEqual(2, Pending(p, 'j', "2026-11-28", StatsProtocol.BannerGames));
            Assert.AreEqual(10, Pending(p, 'j', "2026-11-28", StatsProtocol.Minutes), "40 s, 95 s et 400 s : 1 + 2 + 7 min arrondies");
            PlayStats.OnRunEnd(p, Day0, 3, 100, 10, false, false);
            Assert.AreEqual(1, Pending(p, 'c', "2026-11-28", StatsProtocol.Game3End));
        }

        [Test]
        public void EvenementsDuJournal()
        {
            var p = new Profile();
            PlayStats.OnSession(p, Day0, true);
            PlayStats.OnEvent(p, Day0, "run_start", new Dictionary<string, object> { { "mode", "Infinite" }, { "n", 1 } });
            PlayStats.OnEvent(p, Day0, "run_end", new Dictionary<string, object> { { "mode", "Infinite" }, { "n", 1 }, { "score", 1200 }, { "seconds", 70f }, { "banner", 1 } });
            PlayStats.OnEvent(p, Day0, "run_end", new Dictionary<string, object> { { "mode", "Duel" }, { "n", 1 }, { "score", 99 } });
            PlayStats.OnEvent(p, Day0, "run_left", new Dictionary<string, object> { { "mode", "Duel" }, { "score", 50 }, { "seconds", 20f } });
            Assert.AreEqual(0, Pending(p, 'j', "2026-11-28", StatsProtocol.GamesQuit), "un duel quitté n'est pas une partie solo quittée");
            PlayStats.OnEvent(p, Day0, "shop_open", new Dictionary<string, object> { { "from", "accueil" } });
            PlayStats.OnEvent(p, Day0, "shop_open", null);
            PlayStats.OnEvent(p, Day0, "notif_permission", new Dictionary<string, object> { { "granted", true } });
            PlayStats.OnEvent(p, Day0, "inconnu", null);
            Assert.AreEqual(1, Pending(p, 'j', "2026-11-28", StatsProtocol.Games), "le duel n'est pas une partie solo");
            Assert.AreEqual(1, Pending(p, 'c', "2026-11-28", "g1_score3"));
            Assert.AreEqual(2, Pending(p, 'j', "2026-11-28", StatsProtocol.ShopOpen));
            Assert.AreEqual(1, Pending(p, 'c', "2026-11-28", StatsProtocol.Shop1));
            Assert.AreEqual(1, Pending(p, 'c', "2026-11-28", StatsProtocol.NotifYes));
        }

        [Test]
        public void ReglageCoupeOublieTout()
        {
            var p = new Profile();
            PlayStats.OnSession(p, Day0, true);
            PlayStats.SetEnabled(p, false);
            Assert.AreEqual("", p.stats.pending);
            PlayStats.OnRunEnd(p, Day0, 1, 100, 10, false, false);
            PlayStats.OnSession(p, Day0.AddDays(1), false);
            Assert.AreEqual("", p.stats.pending);
            Assert.AreEqual("", PlayStats.Batch(p));
        }

        [Test]
        public void EnvoiReussiEnvoiPartielEtEchec()
        {
            var p = new Profile();
            PlayStats.OnSession(p, Day0, true);
            string batch = PlayStats.Batch(p);
            Assert.IsNotEmpty(batch);
            // Une partie se termine pendant l'envoi : elle reste pour le prochain.
            PlayStats.OnRunEnd(p, Day0, 1, 100, 10, false, false);
            PlayStats.OnReply(p, batch, "ok");
            Assert.AreEqual(0, Pending(p, 'c', "2026-11-28", StatsProtocol.Install));
            Assert.AreEqual(1, Pending(p, 'j', "2026-11-28", StatsProtocol.Games));
            // Échec réseau : rien ne bouge.
            batch = PlayStats.Batch(p);
            PlayStats.OnReply(p, batch, "");
            Assert.AreEqual(batch, PlayStats.Batch(p));
            // Envoi partiel : seule la ligne renvoyée revient.
            PlayStats.OnSession(p, Day0.AddDays(1), false);
            batch = PlayStats.Batch(p);
            PlayStats.OnReply(p, batch, "retry:c|2026-11-28|back_d1:1");
            Assert.AreEqual(1, Pending(p, 'c', "2026-11-28", StatsProtocol.Back(1)));
            Assert.AreEqual(0, Pending(p, 'j', "2026-11-28", StatsProtocol.Games));
            Assert.AreEqual(0, Pending(p, 'j', "2026-11-29", StatsProtocol.Dau));
        }

        [Test]
        public void HorsLigneLongtempsLimiteLaTaille()
        {
            var p = new Profile();
            PlayStats.OnSession(p, Day0, true);
            for (int d = 0; d < 400; d++)
            {
                PlayStats.OnSession(p, Day0.AddDays(d), false);
                PlayStats.OnRunEnd(p, Day0.AddDays(d), 5 + d, 100, 60, false, true);
            }
            Assert.LessOrEqual(p.stats.pending.Length, PlayStats.MaxPendingChars);
            // Les jours les plus récents sont gardés, et la cohorte aussi.
            Assert.AreEqual(1, Pending(p, 'j', StatsProtocol.DateKey(Day0.AddDays(399)), StatsProtocol.Games));
            Assert.AreEqual(1, Pending(p, 'c', "2026-11-28", StatsProtocol.Install));
        }

        [Test]
        public void FormatAllerRetourEtValidation()
        {
            var now = new DateTime(2026, 11, 28, 12, 0, 0, DateTimeKind.Utc);
            var lines = StatsProtocol.Validate("j|2026-11-28|games:2,games:3,dau:1;j|2026-11-28|games:1;c|2026-11-20|install:1,back_d7:1,hack:5", now);
            Assert.AreEqual(2, lines.Count);
            var day = lines.First(l => l.Kind == 'j');
            Assert.AreEqual(6, day.Counts["games"]);
            var coh = lines.First(l => l.Kind == 'c');
            Assert.IsFalse(coh.Counts.ContainsKey("hack"));
            string again = StatsProtocol.Format(lines);
            Assert.AreEqual(2, StatsProtocol.Validate(again, now).Count);
            Assert.AreEqual("a:1,b:5", StatsProtocol.AddTotals("b:2", new Dictionary<string, int> { { "b", 3 }, { "a", 1 } }));
            // Tous les noms tiennent dans ce que le jeu accepte d'envoyer (lettres, chiffres, « _ »).
            foreach (var n in StatsProtocol.AllCohortNames.Concat(StatsProtocol.AllDayNames))
                Assert.IsTrue(n.All(ch => char.IsLetterOrDigit(ch) || ch == '_'), n);
        }

        [Test]
        public void SauvegardeAncienneSansStatistiques()
        {
            var p = new Profile { stats = null };
            p.Sanitize();
            Assert.IsNotNull(p.stats);
            Assert.IsNotNull(p.stats.steps);
            PlayStats.OnSession(p, Day0, false);
            Assert.IsTrue(p.stats.init);
        }
    }
}

namespace Bascule.Core.Tests
{
    public class FirstGameOpeningTests
    {
        [Test]
        public void OuverturePuisMemeSuiteQueSansOuverture()
        {
            var t = new SpawnTuning();
            var opening = t.firstGameOpening;
            Assert.Greater(opening.Length, 4);
            var with = new SpawnSequence(1234u, t, opening);
            var without = new SpawnSequence(1234u, t);
            var got = new System.Collections.Generic.List<int>();
            for (int i = 0; i < opening.Length; i++) { got.Add(with.Current); with.Advance(); without.Advance(); }
            CollectionAssert.AreEqual(opening, got, "les premiers poids sont ceux de l'ouverture");
            for (int i = 0; i < 50; i++)
            {
                Assert.AreEqual(without.Current, with.Current, "après l'ouverture : la suite normale de la graine");
                with.Advance(); without.Advance();
            }
        }

        [Test]
        public void OuvertureDuFichierDeReglages()
        {
            var dir = new System.IO.DirectoryInfo(TestContext.CurrentContext.TestDirectory);
            while (dir != null && !System.IO.Directory.Exists(System.IO.Path.Combine(dir.FullName, "Assets"))) dir = dir.Parent;
            Assert.NotNull(dir, "racine du projet introuvable");
            var json = System.IO.File.ReadAllText(System.IO.Path.Combine(dir.FullName, "Assets/Bascule/Resources/bascule_tuning.json"));
            StringAssert.Contains("\"firstGameOpening\"", json);
            // Deux mêmes poids d'affilée dès le début : une fusion dans les premières secondes.
            var t = new SpawnTuning();
            Assert.AreEqual(t.firstGameOpening[0], t.firstGameOpening[1]);
        }
    }
}
