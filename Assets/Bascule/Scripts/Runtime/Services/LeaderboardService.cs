using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Bascule.Core;
using UnityEngine;

namespace Bascule.Services
{
    public sealed class LeaderboardEntry
    {
        public int Rank;
        /// <summary>Identifiant du joueur (pour le bloquer ou le signaler). Vide hors ligne.</summary>
        public string PlayerId;
        public string Name;
        public int Score;
        public int Head;
        /// <summary>Code de son Basile (AvatarState.Code), envoyé avec le score depuis la 2.0 ; vide pour une version d'avant.</summary>
        public string Avatar;
        /// <summary>Bilan de ses duels (DuelRecord.Code), envoyé avec les points de ligue ; vide sinon.</summary>
        public string Duels;
        public bool IsMe;
    }

    /// <summary>
    /// Fiche publique d'un joueur (2.0) : son Basile, son emote et son niveau, publiés avec son code ami. Toujours à jour,
    /// contrairement à ce qui voyage avec un score (figé au jour du record). Vide pour un joueur d'une version d'avant.
    /// </summary>
    public sealed class PlayerCard
    {
        public string Avatar = "";
        public int Level, Emote;
        /// <summary>Bilan de ses duels ; null : inconnu (version d'avant).</summary>
        public DuelRecord Duels;
    }

    /// <summary>Invitation à un duel reçue d'un ami (Cloud Save, données publiques de l'ami).</summary>
    public sealed class DuelInvite
    {
        public string FromId, FromName, Code;
        /// <summary>Tête portée par l'ami (portrait de l'invitation).</summary>
        public int Head;
        /// <summary>Heure d'envoi (secondes Unix, horloge de l'ami).</summary>
        public long At;
    }

    public sealed class LeaderboardPage
    {
        public bool Online;
        public List<LeaderboardEntry> Entries = new List<LeaderboardEntry>();
        public LeaderboardEntry Me;
    }

    public static class Boards
    {
        /// <summary>
        /// Identifiants du tableau de bord Unity Gaming Services. Saison 1 (2.0) : nouveau classement mondial, rempli avec
        /// les records de « bascule_monde » divisés par 4 (Tools/rebalance_scores.py, à relancer après la sortie). L'ancien
        /// reste pour les joueurs qui ont encore la 1.5 : ils y renvoient leur record entier à chaque lancement, on ne
        /// pouvait donc pas le diviser sur place. Ne plus changer ces noms sans saison annoncée.
        /// </summary>
        public const string World = "bascule_monde_s3";
        /// <summary>Classement du défi du jour : remise à zéro quotidienne (00:00 UTC).</summary>
        public const string Daily = "bascule_jour";
    }

    /// <summary>Classement mondial et du jour. Connexion anonyme, pas de compte obligatoire.</summary>
    public interface ILeaderboardService
    {
        bool IsOnline { get; }
        Task<bool> InitializeAsync();
        Task<bool> SetPseudoAsync(string pseudo);
        /// <summary>Envoie un score. Renvoie le rang obtenu (1 = premier), 0 si inconnu, -1 en cas d'échec.</summary>
        Task<int> SubmitAsync(string board, int score, int head, string avatar = null, string duels = null);
        /// <summary>Scores à partir de la place <paramref name="offset"/> + 1 (0 = les premiers), au plus <paramref name="limit"/>.</summary>
        Task<LeaderboardPage> GetTopAsync(string board, int limit, int offset = 0);
        /// <summary>Les joueurs juste devant et juste derrière soi (<paramref name="range"/> de chaque côté), soi compris.</summary>
        Task<List<LeaderboardEntry>> GetAroundMeAsync(string board, int range);
        /// <summary>Identifiant de joueur en ligne (sert de code ami). Vide hors ligne.</summary>
        string PlayerId { get; }
        /// <summary>Scores de ces joueurs (et du joueur lui-même), classés entre eux.</summary>
        Task<LeaderboardPage> GetFriendsAsync(string board, IList<string> playerIds);
        /// <summary>Efface le compte en ligne (pseudo, scores). Droit à l'effacement (RGPD) et règle de l'App Store.</summary>
        Task<bool> DeleteAccountAsync();
        /// <summary>
        /// Publie le code ami court du joueur (Cloud Save, donnée publique indexée) pour qu'on puisse le retrouver.
        /// Renvoie le code, ou null si les codes courts ne sont pas disponibles (paquet Cloud Save absent, hors ligne).
        /// </summary>
        Task<string> PublishFriendCodeAsync(string pseudo = "", int head = 0, string avatar = null, int level = 0, int emote = 0, string duels = null);
        /// <summary>Fiche publique d'un joueur (Basile, emote, niveau) ; null hors ligne ou en cas d'erreur.</summary>
        Task<PlayerCard> GetPlayerCardAsync(string playerId);
        /// <summary>Pseudo public d'un joueur (publié avec son code ami) ; vide s'il est inconnu.</summary>
        Task<string> GetPlayerNameAsync(string playerId);
        /// <summary>Pseudo et tête publics d'un joueur (publiés avec son code ami) ; ("", 0) s'ils sont inconnus.</summary>
        Task<(string name, int head)> GetPublicProfileAsync(string playerId);
        /// <summary>
        /// Ligue : ma place finale (1 = premier) dans la semaine archivée qui a commencé le <paramref name="weekStartUtc"/>.
        /// 0 : pas classé cette semaine-là (ou au-delà des 100 premiers) ; -1 : réponse impossible pour l'instant (on redemandera).
        /// </summary>
        Task<int> GetArchivedRankAsync(string board, DateTime weekStartUtc);
        /// <summary>Fantôme : publie ma dernière partie classée complète (remplace la précédente).</summary>
        Task<bool> PublishGhostAsync(string data);
        /// <summary>Fantôme d'un autre joueur, tiré au hasard (jamais le mien ni ceux de <paramref name="avoid"/>) ; null s'il n'y en a pas.</summary>
        Task<GhostRecording> FindGhostAsync(ICollection<string> avoid, int maxAgeDays);
        /// <summary>Retrouve un joueur par son code court ; null s'il est introuvable (ou ambigu).</summary>
        Task<string> FindPlayerByCodeAsync(string code);
        /// <summary>
        /// Amis réciproques : publie « j'ai ajouté ce joueur » (donnée publique indexée, case <paramref name="slot"/> de 1 à
        /// FriendLinkSlots). L'autre joueur le retrouve avec FindPlayersWhoAddedMeAsync et nous ajoute à son tour.
        /// </summary>
        Task<bool> PublishFriendLinkAsync(string friendId, int slot);
        /// <summary>
        /// Republie d'un coup les derniers amis ajoutés (cases 1 à FriendLinkSlots ; les cases en trop sont vidées).
        /// Au lancement : un ajout fait hors ligne, ou par une ancienne version du jeu, finit ainsi par arriver.
        /// </summary>
        Task<bool> PublishFriendLinksAsync(IList<string> friendIds);
        /// <summary>Joueurs qui nous ont ajouté en ami (récemment).</summary>
        Task<List<string>> FindPlayersWhoAddedMeAsync();
        /// <summary>Invite un ami au duel <paramref name="code"/> (il le voit sur son écran d'accueil).</summary>
        Task<bool> SendDuelInviteAsync(string friendId, string code, string myName, int myHead);
        /// <summary>Retire l'invitation en cours (duel commencé ou annulé).</summary>
        Task<bool> ClearDuelInviteAsync();
        /// <summary>
        /// Duel ouvert (code de session Unity) publié sous mon code ami, pour qu'un ami le rejoigne avec mon code ami même si
        /// la session a été recréée entre-temps (retour dans l'appli). Code vide : plus de duel ouvert.
        /// </summary>
        Task<bool> PublishOpenDuelAsync(string sessionCode);
        /// <summary>Code de session du duel ouvert par le joueur qui a ce code ami ; null s'il n'y en a pas (ou trop ancien).</summary>
        Task<string> FindOpenDuelAsync(string friendShortCode);
        /// <summary>Invitations au duel adressées à ce joueur.</summary>
        Task<List<DuelInvite>> FindDuelInvitesAsync();
        /// <summary>
        /// Notification de duel (1.5, docs/NOTIFICATIONS.md) : range dans MES données privées (moi et le serveur seulement)
        /// le jeton de notification du téléphone, les amis qui peuvent m'en envoyer et mon fuseau horaire. Jeton vide :
        /// plus aucune notification de duel.
        /// </summary>
        Task<bool> UpdatePushAsync(string token, string friendsCsv, string tz);
        /// <summary>
        /// Demande au serveur (module Cloud Code BasculePush) de prévenir l'ami que je viens d'inviter. Renvoie sa réponse
        /// (« sent », « off »…, Server/BasculePush/DuelPushService.cs), « http:404 » s'il n'est pas joignable, vide hors ligne.
        /// </summary>
        Task<string> SendDuelPushAsync(string friendId);
        /// <summary>
        /// Statistiques anonymes (docs/STATISTIQUES.md) : envoie les compteurs au module Cloud Code. Renvoie sa réponse
        /// (« ok », « retry:… »), ou "" si l'envoi n'a pas pu se faire (hors ligne, module pas déployé).
        /// </summary>
        Task<string> SendStatsAsync(string data);
    }

    /// <summary>Sans backend : rien n'est envoyé, les scores attendent dans le profil (pendingScores).</summary>
    public sealed class OfflineLeaderboardService : ILeaderboardService
    {
        public bool IsOnline => false;
        public Task<bool> InitializeAsync() => Task.FromResult(false);
        public Task<bool> SetPseudoAsync(string pseudo) => Task.FromResult(false);
        public Task<int> SubmitAsync(string board, int score, int head, string avatar = null, string duels = null) => Task.FromResult(-1);
        public Task<LeaderboardPage> GetTopAsync(string board, int limit, int offset = 0) => Task.FromResult(new LeaderboardPage { Online = false });
        public Task<List<LeaderboardEntry>> GetAroundMeAsync(string board, int range) => Task.FromResult(new List<LeaderboardEntry>());
        public string PlayerId => "";
        public Task<LeaderboardPage> GetFriendsAsync(string board, IList<string> playerIds) => Task.FromResult(new LeaderboardPage { Online = false });
        public Task<bool> DeleteAccountAsync() => Task.FromResult(false);
        public Task<string> PublishFriendCodeAsync(string pseudo = "", int head = 0, string avatar = null, int level = 0, int emote = 0, string duels = null) => Task.FromResult<string>(null);
        public Task<PlayerCard> GetPlayerCardAsync(string playerId) => Task.FromResult<PlayerCard>(null);
        public Task<string> GetPlayerNameAsync(string playerId) => Task.FromResult("");
        public Task<(string name, int head)> GetPublicProfileAsync(string playerId) => Task.FromResult(("", 0));
        public Task<int> GetArchivedRankAsync(string board, DateTime weekStartUtc) => Task.FromResult(-1);
        public Task<bool> PublishGhostAsync(string data) => Task.FromResult(false);
        public Task<GhostRecording> FindGhostAsync(ICollection<string> avoid, int maxAgeDays) => Task.FromResult<GhostRecording>(null);
        public Task<string> FindPlayerByCodeAsync(string code) => Task.FromResult<string>(null);
        public Task<bool> PublishFriendLinkAsync(string friendId, int slot) => Task.FromResult(false);
        public Task<bool> PublishFriendLinksAsync(IList<string> friendIds) => Task.FromResult(false);
        public Task<List<string>> FindPlayersWhoAddedMeAsync() => Task.FromResult(new List<string>());
        public Task<bool> SendDuelInviteAsync(string friendId, string code, string myName, int myHead) => Task.FromResult(false);
        public Task<bool> ClearDuelInviteAsync() => Task.FromResult(false);
        public Task<bool> PublishOpenDuelAsync(string sessionCode) => Task.FromResult(false);
        public Task<string> FindOpenDuelAsync(string friendShortCode) => Task.FromResult<string>(null);
        public Task<List<DuelInvite>> FindDuelInvitesAsync() => Task.FromResult(new List<DuelInvite>());
        public Task<bool> UpdatePushAsync(string token, string friendsCsv, string tz) => Task.FromResult(false);
        public Task<string> SendDuelPushAsync(string friendId) => Task.FromResult("");
        public Task<string> SendStatsAsync(string data) => Task.FromResult("");
    }

    /// <summary>
    /// File d'attente hors ligne : chaque score est d'abord rangé dans le profil, puis envoyé dès que possible.
    /// Le jeu reste jouable sans connexion (section 12).
    /// </summary>
    public sealed class LeaderboardSync
    {
        readonly ILeaderboardService _service;
        readonly Profile _profile;
        readonly Action _save;
        bool _busy;

        /// <summary>Appelé quand un rang mondial est connu (pour la tête « Légende »).</summary>
        public event Action<string, int> RankKnown;

        public LeaderboardSync(ILeaderboardService service, Profile profile, Action save)
        {
            _service = service;
            _profile = profile;
            _save = save;
        }

        public ILeaderboardService Service => _service;

        public void Enqueue(string board, int score, int head, string dayKey, string avatar = null, string duels = null)
        {
            if (score <= 0) return;
            // On ne garde que le meilleur score en attente par classement (et par jour pour le défi).
            var existing = _profile.pendingScores.Find(p => p.board == board && p.date == dayKey);
            if (existing != null)
            {
                if (score <= existing.score) return;
                existing.score = score; existing.head = head; existing.avatar = avatar; existing.duels = duels;
            }
            else _profile.pendingScores.Add(new PendingScore { board = board, score = score, head = head, date = dayKey, avatar = avatar, duels = duels });
            _save();
        }

        public async void Flush(string todayKey) => await FlushAsync(todayKey);

        /// <summary>Envoie les scores en attente ; si un envoi est déjà en cours, attend qu'il se termine.</summary>
        public async System.Threading.Tasks.Task FlushAsync(string todayKey)
        {
            for (int i = 0; _busy && i < 50; i++) await System.Threading.Tasks.Task.Delay(100);
            if (_busy || !_service.IsOnline || _profile.pendingScores.Count == 0) return;
            _busy = true;
            try
            {
                // Un score du défi d'un autre jour n'a plus de sens dans le classement du jour.
                // Scores mis en attente par l'ancienne version sous les noms _s2 : envoyés aux classements actuels.
                foreach (var p in _profile.pendingScores)
                {
                    // (Les anciens scores du classement mondial sont divisés et redirigés au chargement : ScoreRebalance.)
                    if (p.board == "bascule_jour_s2") p.board = Boards.Daily;
                }
                _profile.pendingScores.RemoveAll(p => p.board == Boards.Daily && p.date != todayKey);
                // Points de ligue d'une semaine finie : le classement en ligne est reparti de zéro, ils n'y vont plus.
                string week = League.WeekKey(DateTime.UtcNow);
                _profile.pendingScores.RemoveAll(p => p.board == League.Board && p.date != week);
                var failed = new HashSet<string>();
                foreach (var p in _profile.pendingScores.ToArray())
                {
                    // Un classement qui refuse (pas encore créé, panne) ne retient pas les scores des autres.
                    if (failed.Contains(p.board)) continue;
                    int sent = p.score;
                    int rank = await _service.SubmitAsync(p.board, sent, p.head, p.avatar, p.duels);
                    if (rank < 0) { failed.Add(p.board); continue; }
                    // Un meilleur score est arrivé pendant l'envoi : il reste en attente et partira au prochain passage.
                    if (p.score == sent) _profile.pendingScores.Remove(p);
                    if (rank > 0) RankKnown?.Invoke(p.board, rank);
                }
                _save();
            }
            catch (Exception e) { Debug.LogWarning("[Bascule] Synchronisation du classement : " + e.Message); }
            finally { _busy = false; }
        }
    }
}
