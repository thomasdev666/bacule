using System;
using System.Collections.Generic;
using System.Text;

namespace Bascule.Core
{
    // =====================================================================================================
    // Duel en temps réel (1 contre 1, par code). Règles, messages réseau et lissage de la vue de l'adversaire.
    // Tout ici est du C# pur, testé sans Unity ; la partie réseau et l'affichage sont dans Runtime/Duel.
    //
    // Principe :
    // - les deux joueurs reçoivent la même graine : mêmes poids, dans le même ordre, et mêmes rafales au même moment ;
    // - chacun joue sa partie sur son téléphone (aucun décalage réseau dans sa propre physique) ;
    // - chacun envoie 15 fois par seconde une photo de sa partie (planche, poids, score) : l'autre la voit en direct ;
    // - le premier qui lâche perd. L'autre a encore quelques secondes pour poser un dernier poids, puis c'est fini ;
    // - la pression monte avec le temps (planche plus sensible, rafales plus fortes) ;
    // - un duel dure au plus 3 minutes (timeLimitSeconds) : si personne n'a lâché, le meilleur score gagne.
    // =====================================================================================================

    /// <summary>Réglages du duel (section « duel » de bascule_tuning.json).</summary>
    [Serializable]
    public class DuelTuning
    {
        /// <summary>Compte à rebours avant le début (secondes).</summary>
        public float countdownSeconds = 3f;
        /// <summary>
        /// Sablier de pose : en duel, un poids tenu plus longtemps tombe tout seul là où il est. Sans lui, la meilleure
        /// tactique serait d'attendre que l'autre tombe. 0 = pas de limite. Les duels solo et les fantômes enregistrés ne changent pas.
        /// </summary>
        public float holdSeconds = 6f;
        /// <summary>La planche devient plus sensible à partir de ce temps (s), de sensitivityPerMinute par minute, jusqu'à sensitivityMax.</summary>
        public float pressureFromSeconds = 20f;
        public float sensitivityPerMinute = 0.3f;
        public float sensitivityMax = 1.75f;
        /// <summary>Rafales communes : la première à firstGustSeconds, puis toutes les gustGapMin à gustGapMax secondes.</summary>
        public float firstGustSeconds = 25f;
        public float gustGapMin = 20f;
        public float gustGapMax = 28f;
        /// <summary>Force des rafales du duel : première, gain à chaque rafale, maximum (part du couple de défaite).</summary>
        public float gustStrengthStart = 0.3f;
        public float gustStrengthStep = 0.05f;
        public float gustStrengthMax = 0.64f;
        /// <summary>Le vent seul ne pousse jamais l'équilibre au-delà de cette part de l'angle max (équité, par joueur).</summary>
        public float gustMaxPeakRatio = 0.92f;
        /// <summary>Quand l'adversaire lâche : temps laissé pour poser un dernier poids (s).</summary>
        public float finalWindowSeconds = 3f;
        /// <summary>Deux chutes à moins de cet écart (s) sont simultanées : le meilleur score gagne.</summary>
        public float tieWindowSeconds = 0.3f;
        /// <summary>Durée maximale d'un duel (s, depuis « Partez ! ») : si personne n'a lâché, le meilleur score gagne. 0 = sans limite.</summary>
        public float timeLimitSeconds = 180f;
        /// <summary>Pièces : gagnant, perdant, égalité.</summary>
        public int coinsWin = 60;
        public int coinsLose = 25;
        public int coinsDraw = 40;
        /// <summary>Victoires pour la tête « Challenger ».</summary>
        public int challengerWins = 15;
        /// <summary>Photos de la partie envoyées par seconde.</summary>
        public int snapshotsPerSecond = 20;
        /// <summary>Sans nouvelles de l'adversaire pendant ce temps (s), il est considéré comme parti.</summary>
        public float timeoutSeconds = 8f;
        /// <summary>
        /// Temps laissé pour établir la liaison avec l'ami avant le premier message (s) : le relais de Unity peut mettre
        /// plusieurs secondes en 4G. Avant la 1.4.1, ce délai était timeoutSeconds (8 s) : « Connexion perdue » trop tôt.
        /// </summary>
        public float connectSeconds = 25f;
        /// <summary>
        /// Nouvelles tentatives automatiques de l'invité quand la partie est introuvable ou la liaison n'aboutit pas (l'hôte
        /// est encore dans Snap, puis recrée sa partie en revenant). Bornées aussi dans le temps (DuelController.JoinBudgetSeconds).
        /// </summary>
        public int joinRetries = 6;
    }

    public enum DuelOutcome { Win, Lose, Draw }

    /// <summary>Une rafale du duel, identique pour les deux joueurs.</summary>
    public struct DuelGust
    {
        public float At;       // secondes depuis le début du duel
        public int Direction;  // +1 vers la droite
        public float Strength; // part du couple de défaite
    }

    public static class DuelRules
    {
        /// <summary>Secondes restantes avant que le poids tenu tombe tout seul (sablier de pose). Infini sans limite.</summary>
        public static float HoldLeft(float heldSeconds, DuelTuning t) =>
            t == null || t.holdSeconds <= 0f ? float.PositiveInfinity : Math.Max(0f, t.holdSeconds - Math.Max(0f, heldSeconds));

        /// <summary>Le poids tenu doit tomber maintenant.</summary>
        public static bool HoldExpired(float heldSeconds, DuelTuning t) => HoldLeft(heldSeconds, t) <= 0f;

        /// <summary>Sensibilité de la planche selon le temps de duel (la pression monte, même si on ne marque pas).</summary>
        public static float Sensitivity(float seconds, DuelTuning t)
        {
            if (seconds <= t.pressureFromSeconds) return 1f;
            float s = 1f + t.sensitivityPerMinute * ((seconds - t.pressureFromSeconds) / 60f);
            return s > t.sensitivityMax ? t.sensitivityMax : s;
        }

        /// <summary>Rafales du duel, tirées de la graine : les deux téléphones calculent exactement la même liste.</summary>
        public static List<DuelGust> GustSchedule(uint seed, DuelTuning t, float untilSeconds = 900f)
        {
            var rng = new GameRng(seed ^ 0xD0E1A5u);
            var list = new List<DuelGust>();
            float at = t.firstGustSeconds;
            int n = 0;
            while (at < untilSeconds && n < 200)
            {
                list.Add(new DuelGust
                {
                    At = at,
                    Direction = rng.NextFloat() < 0.5f ? -1 : 1,
                    Strength = Math.Min(t.gustStrengthMax, t.gustStrengthStart + t.gustStrengthStep * n),
                });
                at += t.gustGapMin + (t.gustGapMax - t.gustGapMin) * rng.NextFloat();
                n++;
            }
            return list;
        }

        /// <summary>
        /// Qui gagne ? Le premier qui lâche perd. Deux chutes presque en même temps (moins de tieWindow) : le meilleur
        /// score gagne ; même score : égalité. Null = pas encore tombé.
        /// </summary>
        public static DuelOutcome Decide(float? myFall, float? theirFall, int myScore, int theirScore, DuelTuning t)
        {
            if (myFall == null && theirFall == null) return myScore > theirScore ? DuelOutcome.Win : myScore < theirScore ? DuelOutcome.Lose : DuelOutcome.Draw;
            if (myFall == null) return DuelOutcome.Win;
            if (theirFall == null) return DuelOutcome.Lose;
            if (Math.Abs(myFall.Value - theirFall.Value) <= t.tieWindowSeconds)
                return myScore > theirScore ? DuelOutcome.Win : myScore < theirScore ? DuelOutcome.Lose : DuelOutcome.Draw;
            return myFall.Value > theirFall.Value ? DuelOutcome.Win : DuelOutcome.Lose;
        }

        /// <summary>Temps restant avant la fin du duel (s) ; infini s'il n'y a pas de limite.</summary>
        public static float TimeLeft(float elapsed, DuelTuning t) =>
            t.timeLimitSeconds > 0f ? Math.Max(0f, t.timeLimitSeconds - elapsed) : float.PositiveInfinity;

        /// <summary>Le temps du duel est écoulé.</summary>
        public static bool TimeUp(float elapsed, DuelTuning t) => t.timeLimitSeconds > 0f && elapsed >= t.timeLimitSeconds;

        public static int Coins(DuelOutcome o, DuelTuning t) => o == DuelOutcome.Win ? t.coinsWin : o == DuelOutcome.Lose ? t.coinsLose : t.coinsDraw;

        /// <summary>Enregistre un duel terminé dans le profil ; renvoie les pièces gagnées.</summary>
        public static int Record(Profile p, DuelOutcome o, DuelTuning t)
        {
            DuelRecord.Init(p);
            p.duelsPlayed++;
            if (o == DuelOutcome.Win) p.duelWins++;
            else if (o == DuelOutcome.Draw) p.duelDraws++;
            else p.duelLosses++;
            int coins = Coins(o, t);
            Wallet.Add(p, coins);
            return coins;
        }

        /// <summary>
        /// Missions de duel (jouer, gagner) : avance, pièces des missions réussies et bonus des 3 missions du jour.
        /// Renvoie les pièces gagnées ainsi ; <paramref name="done"/> reçoit les missions réussies.
        /// </summary>
        public static int ApplyMissions(Profile p, DuelOutcome o, EconomyTuning t, out List<Mission> done)
        {
            done = Missions.ApplyDuel(p.missions, o == DuelOutcome.Win);
            int coins = 0;
            foreach (var m in done) coins += m.reward;
            if (done.Count > 0 && !p.missions.bonusClaimed && Missions.AllDone(p.missions))
            {
                p.missions.bonusClaimed = true;
                coins += t.missionsBonus;
            }
            Wallet.Add(p, coins);
            return coins;
        }

        /// <summary>Têtes débloquées par les victoires en duel (la « Challenger ») : ajoutées au profil, renvoyées pour l'annonce.</summary>
        public static List<HeadDef> UnlockHeads(Profile p)
        {
            var list = new List<HeadDef>();
            if (p.avatarSeason >= 1) return list; // saison : les victoires donnent des pièces d'avatar (CheckEarned)
            var run = new RunAchievements { DuelWins = p.duelWins };
            foreach (var h in HeadCatalog.All)
            {
                if (h.Unlock != UnlockKind.DuelWins || p.unlockedHeads.Contains(h.Id)) continue;
                if (HeadCatalog.IsEarned(h, run)) { p.unlockedHeads.Add(h.Id); list.Add(h); }
            }
            return list;
        }

        /// <summary>Nom de l'adversaire tel qu'on l'affiche : pseudo filtré, sinon <paramref name="fallback"/>.</summary>
        public static string CleanName(string name, string fallback)
        {
            var c = PseudoFilter.Clean(name);
            return string.IsNullOrEmpty(c) ? fallback : c.Replace('_', ' ');
        }

        /// <summary>Lien d'invitation (page web) : https://orpheex.fr/bascule/duel.html?c=CODE.</summary>
        public const string InviteUrl = "https://orpheex.fr/bascule/duel.html";
        /// <summary>Lien qui ouvre directement le jeu (schéma déclaré dans l'application) : bascule://duel/CODE.</summary>
        public const string AppScheme = "bascule";

        /// <summary>
        /// Lien d'invitation : …/duel.html?c=SESSION&amp;f=CODEAMI. Le code de la partie (c) est lu par toutes les versions ;
        /// le code ami de l'hôte (f, 1.4.1) mène toujours à sa partie du moment, même recréée après un passage dans Snap.
        /// </summary>
        public static string InviteLink(string session, string friendCode = null)
        {
            string link = InviteUrl + "?c=" + Uri.EscapeDataString(session ?? "");
            return string.IsNullOrEmpty(friendCode) ? link : link + "&f=" + Uri.EscapeDataString(friendCode);
        }

        /// <summary>
        /// Code de duel contenu dans un lien (bascule://duel/CODE, …/duel.html?c=CODE&amp;f=AMI) ; null si ce n'est pas un
        /// lien de duel. Le code ami de l'hôte (f) passe en premier : il suit la partie même si elle a été recréée.
        /// </summary>
        public static string CodeFromLink(string url) => LinkCode(url, "f") ?? SessionFromLink(url);

        /// <summary>Code de la partie seul (c=, ou bascule://duel/CODE) : repli si le code ami ne mène à aucune partie.</summary>
        public static string SessionFromLink(string url)
        {
            if (string.IsNullOrEmpty(url) || url.IndexOf("duel", StringComparison.OrdinalIgnoreCase) < 0) return null;
            string raw = Param(url, "c");
            if (raw == null)
            {
                string path = url;
                int cut = path.IndexOfAny(new[] { '?', '#' });
                if (cut >= 0) path = path.Substring(0, cut);
                path = path.TrimEnd('/');
                int slash = path.LastIndexOf('/');
                if (slash >= 0) raw = path.Substring(slash + 1);
                if (raw != null && (raw.Equals("duel", StringComparison.OrdinalIgnoreCase) || raw.IndexOf('.') >= 0)) raw = null;
            }
            return Valid(raw);
        }

        static string LinkCode(string url, string name)
        {
            if (string.IsNullOrEmpty(url) || url.IndexOf("duel", StringComparison.OrdinalIgnoreCase) < 0) return null;
            return Valid(Param(url, name));
        }

        /// <summary>Valeur du paramètre « name= » d'une adresse (après ? ou &amp;) ; null s'il n'y est pas.</summary>
        static string Param(string url, string name)
        {
            int from = 0;
            while (true)
            {
                int q = url.IndexOf(name + "=", from, StringComparison.OrdinalIgnoreCase);
                if (q < 0) return null;
                if (q > 0 && (url[q - 1] == '?' || url[q - 1] == '&'))
                {
                    string raw = url.Substring(q + name.Length + 1);
                    int amp = raw.IndexOfAny(new[] { '&', '#' });
                    return amp >= 0 ? raw.Substring(0, amp) : raw;
                }
                from = q + 1;
            }
        }

        static string Valid(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return null;
            var code = NormalizeCode(Uri.UnescapeDataString(raw));
            return code != null && code.Length >= 4 && code.Length <= 12 ? code : null;
        }

        /// <summary>Code de duel lisible : majuscules, sans espaces ni tirets.</summary>
        public static string NormalizeCode(string text)
        {
            if (string.IsNullOrEmpty(text)) return null;
            var sb = new StringBuilder();
            foreach (char raw in text)
            {
                char c = char.ToUpperInvariant(raw);
                if ((c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9')) sb.Append(c);
            }
            // Un lien « …/duel?c=ABC123 » ou un message entier : on garde le dernier mot de 6 à 8 caractères.
            string s = sb.ToString();
            return s.Length >= 4 && s.Length <= 12 ? s : ExtractCode(text);
        }

        static string ExtractCode(string text)
        {
            string best = null;
            var cur = new StringBuilder();
            foreach (char raw in text + " ")
            {
                char c = char.ToUpperInvariant(raw);
                if ((c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9')) cur.Append(c);
                else
                {
                    if (cur.Length >= 5 && cur.Length <= 10) best = cur.ToString();
                    cur.Clear();
                }
            }
            return best;
        }
    }

    // =====================================================================================================
    // Messages réseau. Format binaire compact, petit-boutiste, versionné (DuelProtocol.Version).
    // =====================================================================================================

    public enum DuelMsg : byte
    {
        Hello = 1,     // fiable : qui je suis (pseudo, tête, planche)
        Start = 2,     // fiable, de l'hôte : graine + compte à rebours
        Snapshot = 3,  // non fiable, 15/s : photo de ma partie
        Fell = 4,      // fiable : j'ai lâché (temps, score)
        Finished = 5,  // fiable : ma partie est finie (score final)
        Rematch = 6,   // fiable : je veux une revanche
        Leave = 7,     // fiable : je quitte
    }

    /// <summary>Un poids vu dans la photo : identifiant stable (pour le lissage), valeur, position par rapport au pivot.</summary>
    public struct DuelWeight
    {
        public ushort Id;
        public int Value;
        public float X, Y, Rotation;
    }

    /// <summary>Photo d'une partie à un instant (envoyée 15 fois par seconde).</summary>
    public sealed class DuelSnapshot
    {
        public uint TimeMs;
        public int Score;
        public float Angle;      // degrés, + = côté droit en bas
        public float Danger;     // 0..2
        public int HeldValue;    // 0 = aucun
        public float HeldX;      // position du poids tenu (par rapport au pivot)
        public float Wind;       // -1..1 : vent ressenti (signe = direction)
        public readonly List<DuelWeight> Weights = new List<DuelWeight>();

        public DuelSnapshot Clone()
        {
            var c = new DuelSnapshot { TimeMs = TimeMs, Score = Score, Angle = Angle, Danger = Danger, HeldValue = HeldValue, HeldX = HeldX, Wind = Wind };
            c.Weights.AddRange(Weights);
            return c;
        }
    }

    public sealed class DuelHello
    {
        public string Name = "";
        public int Head;
        public int Plank;
        /// <summary>Code de l'avatar (saison), ou vide : ajouté à la fin du message, ignoré par les anciennes versions.</summary>
        public string Avatar = "";
        /// <summary>Identifiant public du joueur (« Entre vous ») et bilan de ses duels ; vide et null pour une version d'avant.</summary>
        public string Id = "";
        public DuelRecord Record;
    }

    /// <summary>
    /// Bilan des duels d'un joueur : gagnés, nuls, perdus. Seuls comptent les duels contre un vrai joueur : ni les fantômes,
    /// ni les victoires « creuses » (adversaire parti aussitôt, ou gagnées sans jouer). Un abandon est un duel perdu.
    /// </summary>
    public sealed class DuelRecord
    {
        public int Wins, Draws, Losses;
        public DuelRecord() { }
        public DuelRecord(int wins, int draws, int losses) { Wins = Math.Max(0, wins); Draws = Math.Max(0, draws); Losses = Math.Max(0, losses); }
        public int Total => Wins + Draws + Losses;
        /// <summary>Part de victoires, de 0 à 100 (0 sans duel). 100 seulement si tout est gagné.</summary>
        public int Percent => Total == 0 ? 0 : Losses + Draws > 0 ? Math.Min(99, (int)Math.Round(100.0 * Wins / Total)) : 100;
        public string Code => Wins + "-" + Draws + "-" + Losses;

        /// <summary>Lit « gagnés-nuls-perdus » (donnée écrite par un autre joueur) ; null si elle est absente ou invalide.</summary>
        public static DuelRecord Parse(string code)
        {
            if (string.IsNullOrEmpty(code) || code.Length > 30) return null;
            var parts = code.Split('-');
            if (parts.Length != 3) return null;
            var n = new int[3];
            for (int i = 0; i < 3; i++)
                if (!int.TryParse(parts[i], System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out n[i]) || n[i] > 99999) return null;
            return new DuelRecord(n[0], n[1], n[2]);
        }

        public static DuelRecord Of(Profile p) { Init(p); return new DuelRecord(p.duelWins, p.duelDraws, p.duelLosses); }

        public void Add(DuelOutcome o) { if (o == DuelOutcome.Win) Wins++; else if (o == DuelOutcome.Draw) Draws++; else Losses++; }

        /// <summary>Le même duel, vu par l'adversaire.</summary>
        public static DuelOutcome Mirror(DuelOutcome o) => o == DuelOutcome.Win ? DuelOutcome.Lose : o == DuelOutcome.Lose ? DuelOutcome.Win : DuelOutcome.Draw;

        /// <summary>Une seule fois : les duels joués avant ce bilan. On ne connaissait que joués et gagnés, le reste est compté perdu.</summary>
        public static void Init(Profile p)
        {
            if (p.duelRecordInit) { p.duelDraws = Math.Max(0, p.duelDraws); p.duelLosses = Math.Max(0, p.duelLosses); return; }
            p.duelRecordInit = true;
            p.duelDraws = 0;
            p.duelLosses = Math.Max(0, p.duelsPlayed - p.duelWins);
        }
    }

    /// <summary>Mon bilan contre un adversaire précis (« Entre vous 3 - 1 »).</summary>
    [Serializable]
    public sealed class DuelRival
    {
        /// <summary>Adversaires gardés : au-delà, celui qu'on n'a pas affronté depuis le plus longtemps est oublié.</summary>
        public const int Max = 100;
        public string id = "";
        public int wins, draws, losses;

        /// <summary>Ajoute un duel ; la liste va du plus ancien au plus récent.</summary>
        public static void Record(Profile p, string id, DuelOutcome o)
        {
            if (string.IsNullOrEmpty(id)) return;
            var r = Find(p, id) ?? new DuelRival { id = id };
            if (o == DuelOutcome.Win) r.wins++; else if (o == DuelOutcome.Draw) r.draws++; else r.losses++;
            p.rivals.Remove(r);
            p.rivals.Add(r);
            while (p.rivals.Count > Max) p.rivals.RemoveAt(0);
        }

        public static DuelRival Find(Profile p, string id) => string.IsNullOrEmpty(id) ? null : p.rivals.Find(r => r.id == id);
    }

    public static class DuelProtocol
    {
        public const byte Version = 1;
        /// <summary>Au plus autant de poids dans une photo (au-delà, les plus bas ne sont pas envoyés).</summary>
        public const int MaxWeights = 120;

        static int Exp(int value) { int e = 0; while ((1 << e) < value && e < 15) e++; return value <= 0 ? 0 : e + 1; }
        static int FromExp(int e) => e <= 0 ? 0 : 1 << (e - 1);
        static short Q(float v, float scale) => (short)Math.Max(short.MinValue, Math.Min(short.MaxValue, Math.Round(v * scale)));

        public static byte[] Hello(DuelHello h)
        {
            var w = new ByteWriter();
            w.U8((byte)DuelMsg.Hello); w.U8(Version);
            w.Str(h.Name ?? "", 24); w.U16((ushort)Math.Max(0, Math.Min(65535, h.Head))); w.U8((byte)Math.Max(0, h.Plank));
            // Champs ajoutés à la fin, dans l'ordre : une version d'avant s'arrête à ceux qu'elle connaît.
            bool more = h.Record != null || !string.IsNullOrEmpty(h.Id);
            if (more || !string.IsNullOrEmpty(h.Avatar)) w.Str(h.Avatar ?? "", 96);
            if (more) { w.Str(h.Id ?? "", 40); w.Str(h.Record != null ? h.Record.Code : "", 30); }
            return w.ToArray();
        }

        public static byte[] Start(uint seed, float countdown)
        {
            var w = new ByteWriter();
            w.U8((byte)DuelMsg.Start); w.U8(Version);
            w.U32(seed); w.U16((ushort)Math.Max(0, Math.Min(60000, countdown * 1000f)));
            return w.ToArray();
        }

        public static byte[] Snapshot(DuelSnapshot s)
        {
            var w = new ByteWriter();
            w.U8((byte)DuelMsg.Snapshot); w.U8(Version);
            w.U32(s.TimeMs); w.I32(s.Score);
            w.I16(Q(s.Angle, 100f));
            w.U8((byte)Math.Max(0, Math.Min(255, Math.Round(s.Danger * 127f))));
            w.U8((byte)Exp(s.HeldValue)); w.I16(Q(s.HeldX, 100f));
            w.I8((sbyte)Math.Max(-127, Math.Min(127, Math.Round(s.Wind * 127f))));
            int n = Math.Min(MaxWeights, s.Weights.Count);
            w.U8((byte)n);
            for (int i = 0; i < n; i++)
            {
                var d = s.Weights[i];
                w.U16(d.Id); w.U8((byte)Exp(d.Value));
                w.I16(Q(d.X, 100f)); w.I16(Q(d.Y, 100f)); w.I16(Q(d.Rotation, 10f));
            }
            return w.ToArray();
        }

        public static byte[] Fell(uint timeMs, int score) { var w = new ByteWriter(); w.U8((byte)DuelMsg.Fell); w.U8(Version); w.U32(timeMs); w.I32(score); return w.ToArray(); }
        public static byte[] Finished(int score, uint survivedMs) { var w = new ByteWriter(); w.U8((byte)DuelMsg.Finished); w.U8(Version); w.I32(score); w.U32(survivedMs); return w.ToArray(); }
        public static byte[] Simple(DuelMsg kind) { var w = new ByteWriter(); w.U8((byte)kind); w.U8(Version); return w.ToArray(); }

        /// <summary>Type du message, ou 0 s'il est invalide ou d'une autre version.</summary>
        public static DuelMsg Kind(byte[] data) => data != null && data.Length >= 2 && data[1] == Version ? (DuelMsg)data[0] : 0;

        public static DuelHello ReadHello(byte[] data)
        {
            var r = new ByteReader(data, 2);
            var h = new DuelHello { Name = r.Str(), Head = r.U16(), Plank = r.U8() };
            if (!r.Truncated && !r.AtEnd) { string a = r.Str(); if (!r.Truncated) h.Avatar = a; }
            if (!r.Truncated && !r.AtEnd)
            {
                string id = r.Str(), rec = r.Str();
                if (!r.Truncated) { h.Id = CleanId(id); h.Record = DuelRecord.Parse(rec); }
            }
            return h;
        }

        /// <summary>Identifiant reçu d'un autre téléphone : lettres, chiffres, tirets, sinon ignoré.</summary>
        static string CleanId(string id)
        {
            foreach (char c in id) if (!(c >= '0' && c <= '9' || c >= 'a' && c <= 'z' || c >= 'A' && c <= 'Z' || c == '-' || c == '_')) return "";
            return id;
        }

        public static void ReadStart(byte[] data, out uint seed, out float countdown)
        {
            var r = new ByteReader(data, 2);
            seed = r.U32(); countdown = r.U16() / 1000f;
        }

        public static DuelSnapshot ReadSnapshot(byte[] data, DuelSnapshot into = null)
        {
            var r = new ByteReader(data, 2);
            var s = into ?? new DuelSnapshot();
            s.Weights.Clear();
            s.TimeMs = r.U32(); s.Score = r.I32();
            s.Angle = r.I16() / 100f;
            s.Danger = r.U8() / 127f;
            s.HeldValue = FromExp(r.U8()); s.HeldX = r.I16() / 100f;
            s.Wind = r.I8() / 127f;
            int n = r.U8();
            for (int i = 0; i < n; i++)
                s.Weights.Add(new DuelWeight { Id = r.U16(), Value = FromExp(r.U8()), X = r.I16() / 100f, Y = r.I16() / 100f, Rotation = r.I16() / 10f });
            return s;
        }

        public static void ReadFell(byte[] data, out uint timeMs, out int score) { var r = new ByteReader(data, 2); timeMs = r.U32(); score = r.I32(); }
        public static void ReadFinished(byte[] data, out int score, out uint survivedMs) { var r = new ByteReader(data, 2); score = r.I32(); survivedMs = r.U32(); }
    }

    /// <summary>Écriture binaire petit-boutiste, sans allocation par valeur.</summary>
    public sealed class ByteWriter
    {
        byte[] _buf = new byte[256];
        int _len;

        void Need(int n)
        {
            if (_len + n <= _buf.Length) return;
            var b = new byte[Math.Max(_buf.Length * 2, _len + n)];
            Buffer.BlockCopy(_buf, 0, b, 0, _len);
            _buf = b;
        }

        public void U8(byte v) { Need(1); _buf[_len++] = v; }
        public void I8(sbyte v) => U8(unchecked((byte)v));
        public void U16(ushort v) { Need(2); _buf[_len++] = (byte)v; _buf[_len++] = (byte)(v >> 8); }
        public void I16(short v) => U16(unchecked((ushort)v));
        public void U32(uint v) { Need(4); for (int i = 0; i < 4; i++) _buf[_len++] = (byte)(v >> (8 * i)); }
        public void I32(int v) => U32(unchecked((uint)v));

        /// <summary>Texte UTF-8 (au plus <paramref name="maxBytes"/> octets), précédé de sa longueur.</summary>
        public void Str(string s, int maxBytes)
        {
            var b = Encoding.UTF8.GetBytes(s ?? "");
            int n = Math.Min(Math.Min(maxBytes, 255), b.Length);
            // Ne pas couper un caractère accentué en deux.
            while (n > 0 && n < b.Length && (b[n] & 0xC0) == 0x80) n--;
            U8((byte)n); Need(n); Buffer.BlockCopy(b, 0, _buf, _len, n); _len += n;
        }

        public byte[] ToArray() { var r = new byte[_len]; Buffer.BlockCopy(_buf, 0, r, 0, _len); return r; }
    }

    /// <summary>Lecture binaire petit-boutiste ; lit des zéros au-delà de la fin (message tronqué) au lieu de planter.</summary>
    public sealed class ByteReader
    {
        readonly byte[] _d;
        int _p;
        public ByteReader(byte[] data, int offset = 0) { _d = data ?? new byte[0]; _p = offset; }
        public bool Truncated { get; private set; }
        public bool AtEnd => _p >= _d.Length;
        public byte U8() { if (_p >= _d.Length) { Truncated = true; return 0; } return _d[_p++]; }
        public sbyte I8() => unchecked((sbyte)U8());
        public ushort U16() => (ushort)(U8() | (U8() << 8));
        public short I16() => unchecked((short)U16());
        public uint U32() { uint v = 0; for (int i = 0; i < 4; i++) v |= (uint)U8() << (8 * i); return v; }
        public int I32() => unchecked((int)U32());
        public string Str()
        {
            int n = U8();
            if (_p + n > _d.Length) { Truncated = true; n = Math.Max(0, _d.Length - _p); }
            var s = Encoding.UTF8.GetString(_d, _p, n);
            _p += n;
            return s;
        }
    }

    /// <summary>
    /// Lissage de la vue de l'adversaire. Les photos arrivent 15 fois par seconde, avec un peu d'irrégularité :
    /// on affiche la partie avec un léger retard (~120 ms) et on interpole entre deux photos, pour un mouvement
    /// aussi fluide que si on jouait soi-même. Les poids sont suivis par identifiant (un poids qui vient d'apparaître
    /// ou de fusionner n'est pas « glissé » depuis un autre).
    /// </summary>
    public sealed class SnapshotBuffer
    {
        readonly List<DuelSnapshot> _snaps = new List<DuelSnapshot>();
        readonly List<float> _arrivals = new List<float>();
        readonly DuelSnapshot _out = new DuelSnapshot();
        readonly Dictionary<ushort, DuelWeight> _prev = new Dictionary<ushort, DuelWeight>();
        float _offset = float.MaxValue;
        public float DelaySeconds = 0.12f;
        /// <summary>
        /// Délai adaptatif : il suit l'irrégularité du réseau (photos qui arrivent en avance ou en retard). Assez long
        /// pour toujours avoir une photo d'avance (pas d'image figée puis qui saute), le plus court possible sinon.
        /// </summary>
        public bool Adaptive;
        public float MinDelay = 0.08f, MaxDelay = 0.35f;
        float _jitter, _interval = 1f / 15f;
        public int Count => _snaps.Count;
        public DuelSnapshot Latest => _snaps.Count > 0 ? _snaps[_snaps.Count - 1] : null;
        /// <summary>Heure locale de la dernière photo reçue.</summary>
        public float LastArrival { get; private set; } = -1f;

        public void Clear() { _snaps.Clear(); _arrivals.Clear(); _offset = float.MaxValue; LastArrival = -1f; _jitter = 0f; }

        /// <summary>Ajoute une photo reçue à l'heure locale <paramref name="localTime"/> (s). Les photos en retard sont ignorées.</summary>
        public void Add(DuelSnapshot s, float localTime)
        {
            if (_snaps.Count > 0 && s.TimeMs <= _snaps[_snaps.Count - 1].TimeMs) return;
            if (_snaps.Count > 0)
            {
                float gap = (s.TimeMs - _snaps[_snaps.Count - 1].TimeMs) / 1000f;
                if (gap > 0f && gap < 0.5f) _interval += (gap - _interval) * 0.1f;
            }
            _snaps.Add(s);
            _arrivals.Add(localTime);
            LastArrival = localTime;
            // Décalage horloge locale - horloge de l'adversaire : le plus petit observé (le trajet le plus rapide).
            float off = localTime - s.TimeMs / 1000f;
            if (off < _offset) _offset = off;
            // Le décalage peut dériver un peu : on le laisse remonter très lentement.
            else _offset += (off - _offset) * 0.002f;
            if (Adaptive && _offset < float.MaxValue)
            {
                // Retard de cette photo par rapport au trajet le plus rapide : monte vite, redescend lentement.
                float late = off - _offset;
                _jitter = late > _jitter ? _jitter + (late - _jitter) * 0.5f : _jitter + (late - _jitter) * 0.02f;
                float want = _interval * 1.6f + _jitter * 1.3f;
                want = want < MinDelay ? MinDelay : (want > MaxDelay ? MaxDelay : want);
                // Le délai change en douceur : l'adversaire ne fait jamais de saut en avant ou en arrière.
                DelaySeconds += (want - DelaySeconds) * 0.08f;
            }
            while (_snaps.Count > 40) { _snaps.RemoveAt(0); _arrivals.RemoveAt(0); }
        }

        /// <summary>Partie de l'adversaire à afficher maintenant (interpolée). Null tant qu'aucune photo n'est arrivée.</summary>
        public DuelSnapshot Sample(float localTime)
        {
            if (_snaps.Count == 0) return null;
            float remote = localTime - _offset - DelaySeconds;
            uint target = remote <= 0 ? 0 : (uint)(remote * 1000f);
            int i = _snaps.Count - 1;
            while (i > 0 && _snaps[i - 1].TimeMs > target) i--;
            var b = _snaps[i];
            var a = i > 0 ? _snaps[i - 1] : b;
            float k = b.TimeMs == a.TimeMs ? 1f : Clamp01((target - (float)a.TimeMs) / (b.TimeMs - a.TimeMs));
            if (target >= _snaps[_snaps.Count - 1].TimeMs) { a = b = _snaps[_snaps.Count - 1]; k = 1f; }

            _out.TimeMs = (uint)(a.TimeMs + (b.TimeMs - a.TimeMs) * k);
            _out.Score = k < 0.5f ? a.Score : b.Score;
            _out.Angle = a.Angle + (b.Angle - a.Angle) * k;
            _out.Danger = a.Danger + (b.Danger - a.Danger) * k;
            _out.HeldValue = b.HeldValue;
            _out.HeldX = a.HeldValue == b.HeldValue ? a.HeldX + (b.HeldX - a.HeldX) * k : b.HeldX;
            _out.Wind = a.Wind + (b.Wind - a.Wind) * k;
            _out.Weights.Clear();
            _prev.Clear();
            foreach (var w in a.Weights) _prev[w.Id] = w;
            foreach (var w in b.Weights)
            {
                if (_prev.TryGetValue(w.Id, out var p) && p.Value == w.Value)
                    _out.Weights.Add(new DuelWeight
                    {
                        Id = w.Id, Value = w.Value,
                        X = p.X + (w.X - p.X) * k, Y = p.Y + (w.Y - p.Y) * k,
                        Rotation = p.Rotation + DeltaAngle(p.Rotation, w.Rotation) * k,
                    });
                else _out.Weights.Add(w);
            }
            return _out;
        }

        static float DeltaAngle(float a, float b)
        {
            float d = (b - a) % 360f;
            if (d > 180f) d -= 360f;
            if (d < -180f) d += 360f;
            return d;
        }

        static float Clamp01(float v) => v < 0f ? 0f : (v > 1f ? 1f : v);
    }
}
