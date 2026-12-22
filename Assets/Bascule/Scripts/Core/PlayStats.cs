using System;
using System.Collections.Generic;

namespace Bascule.Core
{
    /// <summary>État des statistiques anonymes dans la sauvegarde (docs/STATISTIQUES.md).</summary>
    [Serializable]
    public class StatsState
    {
        /// <summary>Déjà démarrées sur ce téléphone (sinon : premier lancement avec la 1.6).</summary>
        public bool init;
        /// <summary>Jour local d'installation (yyyy-MM-dd), seulement si on a vu l'installation ; vide pour un ancien joueur.</summary>
        public string cohort = "";
        /// <summary>Étapes du début de jeu déjà comptées (chacune une seule fois).</summary>
        public List<string> steps = new List<string>();
        /// <summary>Dernier jour local compté comme jour d'activité.</summary>
        public string lastDay = "";
        /// <summary>Compteurs pas encore envoyés (format <see cref="StatsProtocol.Format"/>).</summary>
        public string pending = "";
    }

    /// <summary>
    /// Ce que le jeu compte, dans la sauvegarde, jusqu'à l'envoi (GameApp → module Cloud Code). Aucun identifiant n'est
    /// envoyé avec, seulement les compteurs. Réglage « Statistiques anonymes » coupé : rien n'est compté.
    /// </summary>
    public static class PlayStats
    {
        /// <summary>Taille maximale de ce qui attend (hors ligne longtemps) : on garde les jours les plus récents.</summary>
        public const int MaxPendingChars = StatsProtocol.MaxPayloadChars - 400;

        public static bool Enabled(Profile p) => p != null && p.stats != null && !p.settings.statsOff;

        /// <summary>
        /// À chaque lancement et retour dans l'appli. Premier passage : installation vue (nouveau joueur) ou ancien joueur
        /// (pas de cohorte : seuls les compteurs du jour). Puis : session, jour d'activité, retour au jour N.
        /// </summary>
        public static void OnSession(Profile p, DateTime localNow, bool freshInstall)
        {
            if (p == null) return;
            if (p.stats == null) p.stats = new StatsState();
            var s = p.stats;
            if (!s.init)
            {
                s.init = true;
                if (freshInstall) s.cohort = StatsProtocol.DateKey(localNow);
                Step(p, StatsProtocol.Install, localNow);
            }
            if (!Enabled(p)) return;
            Count(p, StatsProtocol.Sessions, 1, localNow);
            string today = StatsProtocol.DateKey(localNow);
            if (s.lastDay == today) return;
            s.lastDay = today;
            Count(p, StatsProtocol.Dau, 1, localNow);
            if (s.cohort == today) Count(p, StatsProtocol.DauNew, 1, localNow);
            if (StatsProtocol.TryDate(s.cohort, out var installed))
            {
                int day = (localNow.Date - installed.Date).Days;
                foreach (int d in StatsProtocol.ReturnDays)
                    if (d == day) Step(p, StatsProtocol.Back(d), localNow);
            }
        }

        /// <summary>Étape du début de jeu : comptée une fois, dans la cohorte du jour d'installation.</summary>
        public static void Step(Profile p, string name, DateTime localNow)
        {
            if (!Enabled(p) || string.IsNullOrEmpty(p.stats.cohort) || !StatsProtocol.IsCohortName(name)) return;
            if (p.stats.steps.Contains(name)) return;
            p.stats.steps.Add(name);
            Add(p, StatsProtocol.Cohort, p.stats.cohort, name, 1);
        }

        public static bool HasStep(Profile p, string name) => p?.stats?.steps != null && p.stats.steps.Contains(name);

        /// <summary>Compteur du jour (parties, pubs, minutes…).</summary>
        public static void Count(Profile p, string name, int n, DateTime localNow)
        {
            if (!Enabled(p) || n <= 0 || !StatsProtocol.IsDayName(name)) return;
            Add(p, StatsProtocol.Day, StatsProtocol.DateKey(localNow), name, n);
        }

        /// <summary>
        /// Fin d'une partie solo (finie ou quittée) : compteurs du jour et étapes des premières parties. <paramref name="gamesPlayed"/> :
        /// nombre de parties finies, celle-ci comprise.
        /// </summary>
        public static void OnRunEnd(Profile p, DateTime localNow, int gamesPlayed, int score, float seconds, bool quit, bool banner)
        {
            if (!Enabled(p)) return;
            Count(p, quit ? StatsProtocol.GamesQuit : StatsProtocol.Games, 1, localNow);
            Count(p, StatsProtocol.Minutes, (int)Math.Round(Math.Max(0f, seconds) / 60f), localNow);
            if (banner) Count(p, StatsProtocol.BannerGames, 1, localNow);
            if (quit)
            {
                // Quittée en cours (elle peut être reprise plus tard) : « 1re partie quittée » tant qu'aucune n'est finie.
                if (!HasStep(p, StatsProtocol.Game1End)) Step(p, StatsProtocol.Game1Quit, localNow);
            }
            else if (!HasStep(p, StatsProtocol.Game1End))
            {
                Step(p, StatsProtocol.Game1End, localNow);
                Step(p, StatsProtocol.FirstScore(score), localNow);
                Step(p, StatsProtocol.FirstSeconds(seconds), localNow);
            }
            if (quit) return;
            if (gamesPlayed >= 3) Step(p, StatsProtocol.Game3End, localNow);
            if (gamesPlayed >= 5) Step(p, StatsProtocol.Game5End, localNow);
            if (gamesPlayed >= 10) Step(p, StatsProtocol.Game10End, localNow);
            if (gamesPlayed >= 25) Step(p, StatsProtocol.Game25End, localNow);
        }

        /// <summary>Début d'une partie solo (<paramref name="gamesBefore"/> : parties finies avant celle-ci).</summary>
        public static void OnRunStart(Profile p, DateTime localNow, int gamesBefore)
        {
            if (!Enabled(p)) return;
            Step(p, StatsProtocol.Game1Start, localNow);
            if (gamesBefore >= 1) Step(p, StatsProtocol.Game2Start, localNow);
        }

        /// <summary>
        /// Traduit un événement du journal du jeu (Runtime/Services/EngagementServices.cs, <c>Stats.Event</c>) en compteurs.
        /// Les événements sans compteur sont ignorés. <paramref name="banner"/> : la partie qui se termine avait une bannière.
        /// </summary>
        public static void OnEvent(Profile p, DateTime localNow, string name, IReadOnlyDictionary<string, object> data)
        {
            if (!Enabled(p) || string.IsNullOrEmpty(name)) return;
            switch (name)
            {
                case "run_start":
                    if (Text(data, "mode") != "Duel") OnRunStart(p, localNow, Math.Max(0, Int(data, "n") - 1));
                    break;
                case "run_end":
                    if (Text(data, "mode") != "Duel")
                        OnRunEnd(p, localNow, Int(data, "n"), Int(data, "score"), Float(data, "seconds"), false, Int(data, "banner") > 0);
                    break;
                case "run_left":
                    if (Text(data, "mode") == "Duel") break;
                    OnRunEnd(p, localNow, p.gamesPlayed, Int(data, "score"), Float(data, "seconds"), true, Int(data, "banner") > 0);
                    break;
                case "tutorial_done": Step(p, StatsProtocol.TutoDone, localNow); break;
                case "welcome_shown": Step(p, StatsProtocol.Welcome, localNow); break;
                case "pseudo_set": Step(p, StatsProtocol.PseudoDone, localNow); break;
                case "privacy_done": Step(p, StatsProtocol.PrivacyDone, localNow); break;
                case "shop_open": Count(p, StatsProtocol.ShopOpen, 1, localNow); Step(p, StatsProtocol.Shop1, localNow); break;
                case "collection_open": Count(p, StatsProtocol.HeadsOpen, 1, localNow); Step(p, StatsProtocol.Heads1, localNow); break;
                case "leaderboard_open": Count(p, StatsProtocol.BoardOpen, 1, localNow); Step(p, StatsProtocol.Board1, localNow); break;
                case "missions_open": Count(p, StatsProtocol.MissionsOpen, 1, localNow); break;
                case "settings_open": Count(p, StatsProtocol.SettingsOpen, 1, localNow); break;
                case "duel_open": Count(p, StatsProtocol.DuelOpen, 1, localNow); break;
                case "duel_end": Count(p, StatsProtocol.Duels, 1, localNow); Step(p, StatsProtocol.Duel1, localNow); break;
                case "ranked_end": Count(p, StatsProtocol.DuelsRanked, 1, localNow); break;
                case "chest_open": Count(p, StatsProtocol.Chests, 1, localNow); Step(p, StatsProtocol.Chest1, localNow); break;
                case "gift_claim": Count(p, StatsProtocol.Gift, 1, localNow); Step(p, StatsProtocol.Gift1, localNow); break;
                case "wheel_spin": Count(p, StatsProtocol.Wheel, 1, localNow); Step(p, StatsProtocol.Wheel1, localNow); break;
                case "ad_rewarded": Count(p, StatsProtocol.AdRewarded, 1, localNow); Step(p, StatsProtocol.Rewarded1, localNow); break;
                case "ad_interstitial": Count(p, StatsProtocol.AdInterstitial, 1, localNow); break;
                case "iap_done": Count(p, StatsProtocol.Buys, 1, localNow); Step(p, StatsProtocol.Buy1, localNow); break;
                case "revive": Count(p, StatsProtocol.Revives, 1, localNow); Step(p, StatsProtocol.Revive1, localNow); break;
                case "share_score": Count(p, StatsProtocol.Shares, 1, localNow); Step(p, StatsProtocol.Share1, localNow); break;
                case "head_buy": Count(p, StatsProtocol.HeadBought, 1, localNow); break;
                case "plank_buy": Count(p, StatsProtocol.PlankBought, 1, localNow); break;
                case "surprise_open": Count(p, StatsProtocol.Surprise, 1, localNow); break;
                case "duel_invite":
                case "duel_invite_friend":
                case "duel_challenge_friend":
                case "friend_share": Count(p, StatsProtocol.Invites, 1, localNow); break;
                case "duel_link": Count(p, StatsProtocol.LinkOpens, 1, localNow); break;
                case "friend_add": Count(p, StatsProtocol.FriendAdds, 1, localNow); break;
                case "pass_offer": Count(p, StatsProtocol.PassOffers, 1, localNow); break;
                case "pass_claim":
                case "season_claim": Count(p, StatsProtocol.SeasonClaims, 1, localNow); break;
                case "head_unlocked": Step(p, StatsProtocol.Head2, localNow); break;
                case "notif_permission": if (Truthy(data, "granted")) Step(p, StatsProtocol.NotifYes, localNow); break;
            }
        }

        static object Get(IReadOnlyDictionary<string, object> d, string k) => d != null && d.TryGetValue(k, out var v) ? v : null;
        static string Text(IReadOnlyDictionary<string, object> d, string k) => Get(d, k)?.ToString() ?? "";

        static int Int(IReadOnlyDictionary<string, object> d, string k)
        {
            var v = Get(d, k);
            if (v is bool b) return b ? 1 : 0;
            try { return v == null ? 0 : (int)Math.Round(Convert.ToDouble(v, System.Globalization.CultureInfo.InvariantCulture)); }
            catch (Exception) { return 0; }
        }

        static float Float(IReadOnlyDictionary<string, object> d, string k)
        {
            var v = Get(d, k);
            try { return v == null ? 0f : (float)Convert.ToDouble(v, System.Globalization.CultureInfo.InvariantCulture); }
            catch (Exception) { return 0f; }
        }

        static bool Truthy(IReadOnlyDictionary<string, object> d, string k) => Int(d, k) > 0;

        /// <summary>Réglage coupé : on oublie aussi ce qui attendait.</summary>
        public static void SetEnabled(Profile p, bool on)
        {
            if (p == null) return;
            p.settings.statsOff = !on;
            if (!on && p.stats != null) p.stats.pending = "";
        }

        static void Add(Profile p, char kind, string date, string name, int n)
        {
            var lines = StatsProtocol.Parse(p.stats.pending);
            StatsProtocol.Line line = null;
            foreach (var l in lines) if (l.Kind == kind && l.Date == date) { line = l; break; }
            if (line == null) { line = new StatsProtocol.Line { Kind = kind, Date = date }; lines.Add(line); }
            line.Counts[name] = (line.Counts.TryGetValue(name, out int had) ? had : 0) + n;
            string text = StatsProtocol.Format(lines);
            // Très longtemps hors ligne : on lâche les jours les plus anciens (les étapes de la cohorte restent en tête).
            while (text.Length > MaxPendingChars && lines.Count > 1)
            {
                int drop = -1;
                for (int i = 0; i < lines.Count; i++)
                    if (lines[i].Kind == StatsProtocol.Day && (drop < 0 || string.CompareOrdinal(lines[i].Date, lines[drop].Date) < 0)) drop = i;
                if (drop < 0) drop = 0;
                lines.RemoveAt(drop);
                text = StatsProtocol.Format(lines);
            }
            p.stats.pending = text.Length > MaxPendingChars ? "" : text;
        }

        /// <summary>Ce qu'il y a à envoyer (vide : rien).</summary>
        public static string Batch(Profile p) => Enabled(p) ? p.stats.pending ?? "" : "";

        /// <summary>
        /// Réponse du serveur à un envoi : « ok » ou « empty » (tout est réglé), « retry:… » (ces lignes-là n'ont pas pu être
        /// comptées). Toute autre réponse (réseau, module absent) : on ne touche à rien, tout repartira.
        /// </summary>
        public static void OnReply(Profile p, string batch, string reply)
        {
            if (p?.stats == null || string.IsNullOrEmpty(batch) || string.IsNullOrEmpty(reply)) return;
            if (reply == "ok" || reply == "empty") { Sent(p, batch); return; }
            if (!reply.StartsWith(RetryPrefix, StringComparison.Ordinal)) return;
            Sent(p, batch);
            // Les lignes renvoyées reviennent dans l'attente (elles n'ont pas été comptées).
            foreach (var l in StatsProtocol.Parse(reply.Substring(RetryPrefix.Length)))
                foreach (var kv in l.Counts) Add(p, l.Kind, l.Date, kv.Key, kv.Value);
        }

        public const string RetryPrefix = "retry:";

        /// <summary>Envoi réussi : on retire ce qui est parti (ce qui a été compté pendant l'envoi reste pour la fois suivante).</summary>
        public static void Sent(Profile p, string batch)
        {
            if (p?.stats == null || string.IsNullOrEmpty(batch)) return;
            var left = StatsProtocol.Parse(p.stats.pending);
            foreach (var sent in StatsProtocol.Parse(batch))
                foreach (var l in left)
                {
                    if (l.Kind != sent.Kind || l.Date != sent.Date) continue;
                    foreach (var kv in sent.Counts)
                        if (l.Counts.TryGetValue(kv.Key, out int had)) l.Counts[kv.Key] = had - kv.Value;
                }
            foreach (var l in left)
            {
                var gone = new List<string>();
                foreach (var kv in l.Counts) if (kv.Value <= 0) gone.Add(kv.Key);
                foreach (var g in gone) l.Counts.Remove(g);
            }
            p.stats.pending = StatsProtocol.Format(left);
        }
    }
}
