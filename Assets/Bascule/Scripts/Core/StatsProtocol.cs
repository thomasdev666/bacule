using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Bascule.Core
{
    /// <summary>
    /// Statistiques anonymes (docs/STATISTIQUES.md) : ce que le jeu envoie au module Cloud Code et ce que le module accepte.
    /// Fichier partagé avec Server/BasculePush : il ne dépend de rien d'autre dans Core.
    ///
    /// Le jeu n'envoie que des COMPTEURS (« +1 partie », « +1 joueur revenu le lendemain »), regroupés par jour. Le serveur
    /// les additionne dans des totaux par jour : aucun identifiant, aucune donnée par joueur n'est gardée. C'est de la
    /// mesure d'audience anonyme (exemptée de consentement par la CNIL), qui compte donc aussi les moins de 15 ans ; le
    /// joueur peut quand même la couper dans les réglages.
    ///
    /// Deux sortes de totaux :
    /// - « c » (cohorte) : rangés par JOUR D'INSTALLATION. Chaque étape n'est comptée qu'une fois par installation
    ///   (installé, 1re partie finie, revenu au jour 1…) : on en tire la rétention et l'entonnoir du début de jeu.
    /// - « j » (jour) : rangés par jour d'activité. Tout ce qui se répète (parties, pubs, minutes de jeu, écrans ouverts).
    /// </summary>
    public static class StatsProtocol
    {
        public const string Module = "BasculePush";
        public const string Function = "Stats";
        /// <summary>Paramètre unique de la fonction : les lignes à ajouter (format ci-dessous).</summary>
        public const string DataParam = "data";
        /// <summary>Totaux rangés dans les données privées du jeu (Cloud Save, élément personnalisé : le serveur seul les lit).</summary>
        public const string CustomId = "bascule_stats";

        public const char Cohort = 'c', Day = 'j';
        /// <summary>Totaux répartis sur plusieurs clés : deux joueurs qui envoient en même temps se gênent rarement.</summary>
        public const int Shards = 8;
        public const int MaxLines = 24, MaxPerCounter = 500, MaxPayloadChars = 6000;
        /// <summary>Plus vieux jour accepté : 1 an et un mois pour une cohorte (retour au jour 30 d'une vieille installation), 14 jours sinon.</summary>
        public const int MaxCohortAgeDays = 400, MaxDayAgeDays = 14;

        // ----------------------------------------------------------------- Étapes du début de jeu (une fois par installation)

        public const string Install = "install";
        public const string Welcome = "welcome", PseudoDone = "pseudo";
        public const string Game1Start = "game1_start", Game1End = "game1_end", Game1Quit = "game1_quit";
        public const string Game2Start = "game2_start", Game3End = "game3_end", Game5End = "game5_end", Game10End = "game10_end", Game25End = "game25_end";
        public const string TutoDone = "tuto_done", PrivacyDone = "privacy_done", Chest1 = "chest1", Gift1 = "gift1", Wheel1 = "wheel1";
        public const string Shop1 = "shop1", Heads1 = "heads1", Board1 = "board1", Duel1 = "duel1", Rewarded1 = "rewarded1", Buy1 = "buy1";
        public const string NotifYes = "notif_yes", Share1 = "share1", Revive1 = "revive1", Head2 = "head2";

        /// <summary>Jours de retour comptés (jour 1 = le lendemain de l'installation).</summary>
        public static readonly int[] ReturnDays = { 1, 2, 3, 7, 14, 30 };
        public static string Back(int day) => "back_d" + day.ToString(CultureInfo.InvariantCulture);

        /// <summary>Score et durée de la toute première partie, en tranches.</summary>
        public static readonly int[] FirstScoreSteps = { 200, 500, 1000, 2000, 4000 };
        public static readonly int[] FirstSecondsSteps = { 30, 60, 120, 240, 480 };
        public static string FirstScore(int score) => "g1_score" + Bucket(score, FirstScoreSteps);
        public static string FirstSeconds(float seconds) => "g1_time" + Bucket((int)seconds, FirstSecondsSteps);

        static int Bucket(int value, int[] steps)
        {
            for (int i = 0; i < steps.Length; i++) if (value < steps[i]) return i;
            return steps.Length;
        }

        // ----------------------------------------------------------------- Compteurs du jour

        public const string Dau = "dau", DauNew = "dau_new", Sessions = "sessions", Games = "games", GamesQuit = "games_quit";
        public const string Minutes = "minutes", Duels = "duels", DuelsRanked = "duels_ranked", Chests = "chests";
        public const string AdRewarded = "ad_rewarded", AdInterstitial = "ad_inter", BannerGames = "banner_games";
        public const string Buys = "buys", Revives = "revives", Shares = "shares";
        public const string ShopOpen = "shop_open", HeadsOpen = "heads_open", BoardOpen = "board_open", DuelOpen = "duel_open";
        public const string MissionsOpen = "missions_open", SettingsOpen = "settings_open", Gift = "gift", Wheel = "wheel";
        public const string HeadBought = "head_bought", PlankBought = "plank_bought", Surprise = "surprise";
        // Bouche-à-oreille (invitations et codes envoyés, jeu ouvert par un lien, amis ajoutés) et passe de saison.
        public const string Invites = "invites", LinkOpens = "link_opens", FriendAdds = "friend_adds";
        public const string PassOffers = "pass_offers", SeasonClaims = "season_claims";

        static readonly HashSet<string> CohortNames = Build(
            new[] { Install, Welcome, PseudoDone, Game1Start, Game1End, Game1Quit, Game2Start, Game3End, Game5End, Game10End, Game25End,
                    TutoDone, PrivacyDone, Chest1, Gift1, Wheel1, Shop1, Heads1, Board1, Duel1, Rewarded1, Buy1, NotifYes, Share1, Revive1, Head2 },
            ReturnDays, FirstScoreSteps.Length + 1, FirstSecondsSteps.Length + 1);

        static readonly HashSet<string> DayNames = new HashSet<string>(StringComparer.Ordinal)
        {
            Dau, DauNew, Sessions, Games, GamesQuit, Minutes, Duels, DuelsRanked, Chests, AdRewarded, AdInterstitial, BannerGames,
            Buys, Revives, Shares, ShopOpen, HeadsOpen, BoardOpen, DuelOpen, MissionsOpen, SettingsOpen, Gift, Wheel,
            HeadBought, PlankBought, Surprise, Invites, LinkOpens, FriendAdds, PassOffers, SeasonClaims,
        };

        static HashSet<string> Build(string[] names, int[] days, int scoreBuckets, int timeBuckets)
        {
            var set = new HashSet<string>(names, StringComparer.Ordinal);
            foreach (int d in days) set.Add(Back(d));
            for (int i = 0; i < scoreBuckets; i++) set.Add("g1_score" + i.ToString(CultureInfo.InvariantCulture));
            for (int i = 0; i < timeBuckets; i++) set.Add("g1_time" + i.ToString(CultureInfo.InvariantCulture));
            return set;
        }

        public static bool IsCohortName(string name) => name != null && CohortNames.Contains(name);
        public static bool IsDayName(string name) => name != null && DayNames.Contains(name);
        public static IEnumerable<string> AllCohortNames => CohortNames;
        public static IEnumerable<string> AllDayNames => DayNames;

        // ----------------------------------------------------------------- Format

        /// <summary>
        /// Une ligne par (sorte, jour) : « c|2026-11-27|install:1,game1_end:1 » ou « j|2026-11-28|games:3,minutes:12 ».
        /// Lignes séparées par « ; ».
        /// </summary>
        public sealed class Line
        {
            public char Kind;
            public string Date;
            public readonly Dictionary<string, int> Counts = new Dictionary<string, int>(StringComparer.Ordinal);
        }

        public static string DateKey(DateTime d) => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        public static bool TryDate(string s, out DateTime d) =>
            DateTime.TryParseExact(s ?? "", "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out d);

        public static string Format(IEnumerable<Line> lines)
        {
            var sb = new StringBuilder();
            foreach (var l in lines)
            {
                if (l == null || l.Counts.Count == 0) continue;
                if (sb.Length > 0) sb.Append(';');
                sb.Append(l.Kind).Append('|').Append(l.Date).Append('|');
                bool first = true;
                foreach (var kv in l.Counts)
                {
                    if (kv.Value <= 0) continue;
                    if (!first) sb.Append(',');
                    sb.Append(kv.Key).Append(':').Append(kv.Value.ToString(CultureInfo.InvariantCulture));
                    first = false;
                }
            }
            return sb.ToString();
        }

        /// <summary>Lit les lignes sans rien vérifier d'autre que la forme (les lignes mal formées sont ignorées).</summary>
        public static List<Line> Parse(string text)
        {
            var result = new List<Line>();
            if (string.IsNullOrEmpty(text)) return result;
            foreach (var raw in text.Split(';'))
            {
                var parts = raw.Split('|');
                if (parts.Length != 3 || parts[0].Length != 1) continue;
                var line = new Line { Kind = parts[0][0], Date = parts[1] };
                foreach (var pair in parts[2].Split(','))
                {
                    int colon = pair.IndexOf(':');
                    if (colon <= 0) continue;
                    if (!int.TryParse(pair.Substring(colon + 1), NumberStyles.Integer, CultureInfo.InvariantCulture, out int n)) continue;
                    string name = pair.Substring(0, colon);
                    line.Counts[name] = (line.Counts.TryGetValue(name, out int had) ? had : 0) + n;
                }
                if (line.Counts.Count > 0) result.Add(line);
            }
            return result;
        }

        /// <summary>
        /// Ce que le serveur garde d'un envoi : sorte et date valides (pas dans le futur, pas trop vieilles), noms connus,
        /// valeurs entre 1 et <see cref="MaxPerCounter"/>. Lignes du même jour fusionnées. Un envoi trafiqué ne peut donc
        /// ajouter que quelques centaines à des compteurs connus, rien d'autre.
        /// </summary>
        public static List<Line> Validate(string text, DateTime utcNow)
        {
            var merged = new Dictionary<string, Line>(StringComparer.Ordinal);
            if (string.IsNullOrEmpty(text) || text.Length > MaxPayloadChars) return new List<Line>();
            var today = utcNow.Date;
            int lines = 0;
            foreach (var l in Parse(text))
            {
                if (++lines > MaxLines) break;
                if (l.Kind != Cohort && l.Kind != Day) continue;
                if (!TryDate(l.Date, out var date)) continue;
                // Le jour du joueur est son jour local : jusqu'à 14 h d'avance sur l'heure universelle.
                if (date > today.AddDays(1)) continue;
                if (date < today.AddDays(-(l.Kind == Cohort ? MaxCohortAgeDays : MaxDayAgeDays))) continue;
                string key = l.Kind + DateKey(date);
                if (!merged.TryGetValue(key, out var into)) merged[key] = into = new Line { Kind = l.Kind, Date = DateKey(date) };
                foreach (var kv in l.Counts)
                {
                    if (kv.Value <= 0) continue;
                    if (l.Kind == Cohort ? !IsCohortName(kv.Key) : !IsDayName(kv.Key)) continue;
                    int had = into.Counts.TryGetValue(kv.Key, out int h) ? h : 0;
                    into.Counts[kv.Key] = Math.Min(MaxPerCounter, had + kv.Value);
                }
            }
            var result = new List<Line>();
            foreach (var l in merged.Values) if (l.Counts.Count > 0) result.Add(l);
            return result;
        }

        /// <summary>Clé Cloud Save d'un total : « c2026-11-27.3 ».</summary>
        public static string StoreKey(char kind, string date, int shard) =>
            kind + date + "." + shard.ToString(CultureInfo.InvariantCulture);

        /// <summary>Totaux en texte « nom:n,nom:n » (comme une ligne, sans sorte ni date).</summary>
        public static Dictionary<string, int> ParseTotals(string text)
        {
            var d = new Dictionary<string, int>(StringComparer.Ordinal);
            if (string.IsNullOrEmpty(text)) return d;
            foreach (var pair in text.Split(','))
            {
                int colon = pair.IndexOf(':');
                if (colon <= 0) continue;
                if (long.TryParse(pair.Substring(colon + 1), NumberStyles.Integer, CultureInfo.InvariantCulture, out long n))
                    d[pair.Substring(0, colon)] = (int)Math.Max(0, Math.Min(int.MaxValue, n));
            }
            return d;
        }

        public static string FormatTotals(Dictionary<string, int> totals)
        {
            var keys = new List<string>(totals.Keys);
            keys.Sort(StringComparer.Ordinal);
            var sb = new StringBuilder();
            foreach (var k in keys)
            {
                if (sb.Length > 0) sb.Append(',');
                sb.Append(k).Append(':').Append(totals[k].ToString(CultureInfo.InvariantCulture));
            }
            return sb.ToString();
        }

        public static string AddTotals(string stored, Dictionary<string, int> add)
        {
            var t = ParseTotals(stored);
            foreach (var kv in add)
            {
                long sum = (long)(t.TryGetValue(kv.Key, out int had) ? had : 0) + kv.Value;
                t[kv.Key] = (int)Math.Min(int.MaxValue, sum);
            }
            return FormatTotals(t);
        }
    }
}
