using System;
using System.Collections.Generic;
using System.Net;
using System.Threading.Tasks;
using Bascule.Core;
using Unity.Services.CloudCode.Apis;
using Unity.Services.CloudCode.Core;
using Unity.Services.CloudCode.Shared;
using Unity.Services.CloudSave.Model;

namespace BasculePush
{
    /// <summary>Totaux des statistiques (données privées du jeu dans Cloud Save : le serveur seul les lit et les écrit).</summary>
    public interface IStatsStore
    {
        /// <summary>null si la clé n'existe pas encore.</summary>
        Task<StoredItem> GetAsync(string key);
        /// <summary>Écrit si la valeur n'a pas changé depuis la lecture (verrou lu, ou null si elle était absente). false : conflit.</summary>
        Task<bool> TrySetAsync(string key, string value, string writeLock);
    }

    /// <summary>
    /// Ajoute les compteurs envoyés par le jeu aux totaux du jour (docs/STATISTIQUES.md). Aucun identifiant n'est gardé :
    /// seul le total change. Chaque total est réparti sur <see cref="StatsProtocol.Shards"/> clés tirées au hasard, et
    /// réécrit avec son verrou (deux envois simultanés ne s'écrasent jamais : celui qui perd relit et recommence).
    /// </summary>
    public sealed class StatsService
    {
        /// <summary>
        /// Réponses : « ok » (tout est compté), « empty » (rien de valable), ou « retry:… » suivi des lignes qui n'ont pas pu
        /// être comptées (Cloud Save occupé ou en panne). Le jeu retire tout l'envoi et remet seulement ces lignes : rien
        /// n'est compté deux fois.
        /// </summary>
        public const string Ok = "ok", Empty = "empty", RetryPrefix = "retry:";
        public const int Attempts = 6;

        readonly IStatsStore _store;
        readonly Random _random;

        public StatsService(IStatsStore store, Random random = null)
        {
            _store = store;
            _random = random ?? new Random();
        }

        public async Task<string> AddAsync(string data, DateTime utcNow)
        {
            var lines = StatsProtocol.Validate(data, utcNow);
            if (lines.Count == 0) return Empty;
            var failed = new List<StatsProtocol.Line>();
            foreach (var line in lines)
            {
                bool done;
                try { done = await AddLineAsync(line); }
                catch (Exception) { done = false; }
                if (!done) failed.Add(line);
            }
            return failed.Count == 0 ? Ok : RetryPrefix + StatsProtocol.Format(failed);
        }

        async Task<bool> AddLineAsync(StatsProtocol.Line line)
        {
            int shard;
            lock (_random) shard = _random.Next(StatsProtocol.Shards);
            for (int attempt = 0; attempt < Attempts; attempt++)
            {
                // Après un conflit, on essaie une autre part du total : elle est sans doute libre.
                string key = StatsProtocol.StoreKey(line.Kind, line.Date, (shard + attempt) % StatsProtocol.Shards);
                var item = await _store.GetAsync(key);
                string value = StatsProtocol.AddTotals(item?.Value, line.Counts);
                if (await _store.TrySetAsync(key, value, item?.WriteLock)) return true;
            }
            return false;
        }
    }

    /// <summary>Cloud Save : élément personnalisé privé <see cref="StatsProtocol.CustomId"/>, avec le jeton du service.</summary>
    public sealed class CloudSaveStatsStore : IStatsStore
    {
        readonly IExecutionContext _context;
        readonly IGameApiClient _api;

        public CloudSaveStatsStore(IExecutionContext context, IGameApiClient api)
        {
            _context = context;
            _api = api;
        }

        public async Task<StoredItem> GetAsync(string key)
        {
            try
            {
                var items = CloudSaveStore.ToItems((await _api.CloudSaveData.GetPrivateCustomItemsAsync(_context, _context.ServiceToken,
                    _context.ProjectId, StatsProtocol.CustomId, new List<string> { key })).Data);
                return items.TryGetValue(key, out var item) ? item : null;
            }
            catch (ApiException e) when (e.Response != null && e.Response.StatusCode == HttpStatusCode.NotFound) { return null; }
        }

        public async Task<bool> TrySetAsync(string key, string value, string writeLock)
        {
            try
            {
                // Sans verrou (première écriture de cette part) : deux premières écritures simultanées peuvent se croiser,
                // une seule fois par part et par jour ; on l'accepte (une poignée de compteurs au pire).
                await _api.CloudSaveData.SetPrivateCustomItemAsync(_context, _context.ServiceToken, _context.ProjectId,
                    StatsProtocol.CustomId, new SetItemBody(key, value ?? "", writeLock));
                return true;
            }
            catch (ApiException e) when (e.Response != null && e.Response.StatusCode == HttpStatusCode.Conflict) { return false; }
        }
    }
}
