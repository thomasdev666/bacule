using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Bascule.Core;
using NUnit.Framework;

namespace BasculePush.Tests
{
    /// <summary>Totaux en mémoire, avec verrou d'écriture comme Cloud Save ; Interleave fait se croiser les appels simultanés.</summary>
    sealed class MemoryStatsStore : IStatsStore
    {
        readonly object _lock = new object();
        public readonly Dictionary<string, StoredItem> Data = new Dictionary<string, StoredItem>();
        int _version;
        public int Conflicts;
        public bool Interleave, Fail;

        public async Task<StoredItem> GetAsync(string key)
        {
            if (Interleave) await Task.Yield();
            if (Fail) throw new InvalidOperationException("Cloud Save indisponible");
            lock (_lock) return Data.TryGetValue(key, out var v) ? new StoredItem { Value = v.Value, WriteLock = v.WriteLock } : null;
        }

        public async Task<bool> TrySetAsync(string key, string value, string writeLock)
        {
            if (Interleave) await Task.Yield();
            lock (_lock)
            {
                Data.TryGetValue(key, out var had);
                if (writeLock != null && (had == null || had.WriteLock != writeLock)) { Conflicts++; return false; }
                if (writeLock == null && had != null) { Conflicts++; return false; }
                Data[key] = new StoredItem { Value = value, WriteLock = "v" + (++_version) };
                return true;
            }
        }

        /// <summary>Total d'un compteur, toutes parts additionnées.</summary>
        public int Total(char kind, string date, string name)
        {
            int sum = 0;
            lock (_lock)
                for (int s = 0; s < StatsProtocol.Shards; s++)
                    if (Data.TryGetValue(StatsProtocol.StoreKey(kind, date, s), out var v) &&
                        StatsProtocol.ParseTotals(v.Value).TryGetValue(name, out int n)) sum += n;
            return sum;
        }
    }

    public class StatsServiceTests
    {
        static readonly DateTime Now = new DateTime(2026, 11, 28, 12, 0, 0, DateTimeKind.Utc);

        [Test]
        public async Task AjouteLesCompteursAuxTotaux()
        {
            var store = new MemoryStatsStore();
            var svc = new StatsService(store, new Random(1));
            Assert.AreEqual(StatsService.Ok, await svc.AddAsync("c|2026-11-27|install:1,game1_end:1;j|2026-11-28|games:3,minutes:7", Now));
            Assert.AreEqual(StatsService.Ok, await svc.AddAsync("j|2026-11-28|games:2", Now));
            Assert.AreEqual(1, store.Total('c', "2026-11-27", "install"));
            Assert.AreEqual(1, store.Total('c', "2026-11-27", "game1_end"));
            Assert.AreEqual(5, store.Total('j', "2026-11-28", "games"));
            Assert.AreEqual(7, store.Total('j', "2026-11-28", "minutes"));
        }

        [Test]
        public async Task RefuseNomsInconnusDatesFuturesEtTropVieilles()
        {
            var store = new MemoryStatsStore();
            var svc = new StatsService(store, new Random(2));
            Assert.AreEqual(StatsService.Empty, await svc.AddAsync("j|2026-11-28|pirate:99", Now));
            Assert.AreEqual(StatsService.Empty, await svc.AddAsync("j|2026-12-05|games:1", Now));
            Assert.AreEqual(StatsService.Empty, await svc.AddAsync("j|2026-10-01|games:1", Now));
            Assert.AreEqual(StatsService.Empty, await svc.AddAsync("x|2026-11-28|games:1", Now));
            Assert.AreEqual(StatsService.Empty, await svc.AddAsync("c|2026-11-28|games:1", Now), "un compteur du jour n'est pas une étape");
            Assert.AreEqual(StatsService.Empty, await svc.AddAsync("", Now));
            Assert.AreEqual(StatsService.Empty, await svc.AddAsync(new string('a', StatsProtocol.MaxPayloadChars + 1), Now));
            Assert.AreEqual(0, store.Data.Count);
            // Une vieille cohorte reste acceptée (retour au jour 30).
            Assert.AreEqual(StatsService.Ok, await svc.AddAsync("c|2026-10-01|back_d30:1", Now));
        }

        [Test]
        public async Task ValeursPlafonnees()
        {
            var store = new MemoryStatsStore();
            await new StatsService(store, new Random(3)).AddAsync("j|2026-11-28|games:100000,minutes:-5", Now);
            Assert.AreEqual(StatsProtocol.MaxPerCounter, store.Total('j', "2026-11-28", "games"));
            Assert.AreEqual(0, store.Total('j', "2026-11-28", "minutes"));
        }

        [Test]
        public async Task EnvoisSimultanesNePerdentRien()
        {
            var store = new MemoryStatsStore { Interleave = true };
            var tasks = Enumerable.Range(0, 60).Select(i => new StatsService(store, new Random(i)).AddAsync("j|2026-11-28|games:1;c|2026-11-27|install:1", Now)).ToList();
            var results = await Task.WhenAll(tasks);
            int ok = results.Count(r => r == StatsService.Ok);
            // Chaque ligne réussie est comptée exactement une fois ; une ligne renvoyée (« retry: ») reste dans le téléphone.
            int installsOk = results.Count(r => r == StatsService.Ok || (r.StartsWith(StatsService.RetryPrefix) && !r.Contains("install")));
            Assert.AreEqual(installsOk, store.Total('c', "2026-11-27", "install"));
            Assert.Greater(ok, 40, "60 envois au même instant : la plupart passent du premier coup");
        }

        [Test]
        public async Task CloudSaveEnPanneRenvoieErreur()
        {
            var store = new MemoryStatsStore { Fail = true };
            Assert.AreEqual("retry:j|2026-11-28|games:1", await new StatsService(store).AddAsync("j|2026-11-28|games:1", Now));
        }
    }
}
