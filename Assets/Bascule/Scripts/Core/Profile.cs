using System;
using System.Collections.Generic;
using System.Globalization;

namespace Bascule.Core
{
    public enum GameMode { Infinite, Daily, Duel }

    /// <summary>Sauvegarde locale du joueur (collection, record, réglages). Sérialisée en JSON.</summary>
    [Serializable]
    public class Profile
    {
        public int version = 1;
        public string playerId = "";
        public string pseudo = "";
        public int bestScore;
        public int gamesPlayed;
        public int selectedHead;
        /// <summary>Tête au hasard : à chaque partie, Basile porte une autre tête de la collection.</summary>
        public bool randomHead;
        public List<int> unlockedHeads = new List<int> { 0 };
        /// <summary>Saison 1 (1.8) : l'avatar porté, les pièces possédées (hors gratuites), la saison et son parcours.</summary>
        public AvatarState avatar = new AvatarState();
        public List<string> avatarItems = new List<string>();
        /// <summary>Pièces vues dans Mon Basile (les autres possédées font la pastille « nouveau »).</summary>
        public List<string> seenItems = new List<string>();
        /// <summary>Boutique du jour : le jour du tirage et les pièces tirées (elles ne bougent plus jusqu'à minuit).</summary>
        public string shopDay = "";
        public List<string> shopKeys = new List<string>();
        public int avatarSeason;
        /// <summary>Tri choisi dans Mon Basile (<see cref="AvatarSort"/>).</summary>
        public int avatarSort;
        /// <summary>Remise à zéro de début de saison déjà faite (SeasonPath.ResetVersion).</summary>
        public int seasonReset;
        /// <summary>Records divisés pour la saison 1 déjà faits (<see cref="ScoreRebalance"/>). 0 : pas encore.</summary>
        public int scoreScale;
        public int seasonXp;
        public List<int> seasonClaimed = new List<int>();
        /// <summary>Passe Premium : numéro de la dernière saison dont le joueur a acheté la voie Premium (0 : aucune).</summary>
        public int seasonPass;
        /// <summary>Paliers de la voie Premium déjà récupérés.</summary>
        public List<int> seasonClaimedPremium = new List<int>();
        /// <summary>Pièces offertes au début de la saison (message de bienvenue, une fois) ; -1 = message déjà montré.</summary>
        public int seasonWelcomeCoins = -1;
        /// <summary>Têtes déjà vues dans la collection (les autres têtes débloquées font la pastille « nouveau »).</summary>
        public List<int> seenHeads = new List<int> { 0 };
        public bool seenHeadsInit;
        /// <summary>Planches achetées (la 0, en bois, est toujours là) et planche choisie : apparence seulement.</summary>
        public List<int> ownedPlanks = new List<int> { 0 };
        public int selectedPlank;
        /// <summary>Protège-séries en réserve (cadeau du jour) et machines à surprises ouvertes.</summary>
        public int streakShields;
        public int surprisesOpened;
        /// <summary>Tickets de la machine à surprises (cadeau du jour) : une ouverture gratuite chacun.</summary>
        public int surpriseTickets;
        public List<int> personalTop = new List<int>();
        public List<PendingScore> pendingScores = new List<PendingScore>();
        public DailyState daily = new DailyState();
        public Settings settings = new Settings();
        public bool adsRemoved;
        public List<string> ownedProducts = new List<string>();
        /// <summary>
        /// Achats de test effacés (version TestFlight, Shop.ClearTestPurchases) : ce que le magasin signale tout seul au
        /// lancement n'est plus repris, seulement un achat demandé ou « Restaurer mes achats ».
        /// </summary>
        public bool testPurchasesCleared;
        /// <summary>Codes de partenaires déjà utilisés (forme normalisée, Core/Promo.cs) : un code ne sert qu'une fois.</summary>
        public List<string> redeemedCodes = new List<string>();
        /// <summary>Version de l'écran d'information confidentialité accepté (0 = jamais vu).</summary>
        public int consentVersion;

        // Progression et économie (Core/Economy.cs).
        public int coins;
        public int coinsEarned;
        public int coinsBought;
        public int level = 1;
        public int xp;
        public MissionState missions = new MissionState();
        public GiftState gift = new GiftState();
        public AdState ads = new AdState();
        public OfferState offers = new OfferState();
        /// <summary>Tutoriel de la première partie terminé.</summary>
        public bool tutorialDone;
        /// <summary>L'explication du 128 (« il s'envole : gros bonus… ») a déjà été montrée.</summary>
        public bool balloonTipShown;
        /// <summary>Nombre de parties où le conseil « deux 64 = un 128 » a été montré (jusqu'à 3, tant que le joueur n'en a pas fait).</summary>
        public int balloonTips;
        /// <summary>Première rafale : on explique quoi faire (une seule fois).</summary>
        public bool windTipShown;
        /// <summary>Code ami court publié en ligne (vide tant qu'il ne l'est pas : on partage alors le code long).</summary>
        public string friendCode = "";
        /// <summary>Duels en temps réel joués et gagnés (tête « Challenger » à 15 victoires).</summary>
        public int duelsPlayed;
        public int duelWins;
        /// <summary>Bilan des duels contre de vrais joueurs (<see cref="DuelRecord"/>) : nuls, perdus. Les gagnés : duelWins.</summary>
        public int duelDraws, duelLosses;
        /// <summary>Bilan déjà rempli avec les duels d'avant (les nuls n'étaient pas comptés à part : ils sont dans les perdus).</summary>
        public bool duelRecordInit;
        /// <summary>« Entre vous » : bilan contre chaque adversaire, les plus récents seulement.</summary>
        public List<DuelRival> rivals = new List<DuelRival>();
        /// <summary>Duel en cours contre un vrai joueur (son identifiant, ou « ? ») ; encore là au lancement : jeu fermé en plein duel.</summary>
        public string duelOpen = "";
        /// <summary>1.5 : duel classé (points de la semaine, division, récompense du lundi). Core/League.cs.</summary>
        public LeagueState league = new LeagueState();
        /// <summary>La demande d'autorisation des notifications a déjà été faite.</summary>
        public bool notificationsAsked;
        /// <summary>La demande de note sur le store a déjà été faite ; nombre de demandes et jour de la dernière (iPhone : 3 au plus).</summary>
        public bool ratingAsked;
        public int ratingAsks;
        public string ratingLastDay = "";
        /// <summary>Amis ajoutés par code (identifiants de joueur en ligne).</summary>
        public List<string> friends = new List<string>();
        /// <summary>
        /// Amis confirmés (1.5) : ceux qui m'ont aussi ajouté (ils ont accepté ma demande, ou j'ai accepté la leur).
        /// Les autres de <see cref="friends"/> sont des demandes envoyées, en attente : pas dans le classement Amis,
        /// pas dans les duels. Ancienne sauvegarde (friendsConfirmedInit faux) : tous ses amis, ajoutés avant les
        /// demandes, l'étaient des deux côtés : copiés une fois à l'ouverture.
        /// </summary>
        public List<string> friendsConfirmed = new List<string>();
        /// <summary>
        /// friendsConfirmed a été rempli une première fois. Un drapeau et non « liste null » : JsonUtility crée une liste
        /// vide pour un champ absent d'une ancienne sauvegarde (même principe que seenHeadsInit).
        /// </summary>
        public bool friendsConfirmedInit;
        /// <summary>Amis retirés : ils ne reviennent pas tout seuls par l'ajout réciproque.</summary>
        public List<string> friendsRemoved = new List<string>();
        /// <summary>Joueurs bloqués ou signalés : leurs pseudos ne s'affichent plus dans le classement.</summary>
        public List<string> blocked = new List<string>();
        /// <summary>Parties jouées depuis le dernier coffre, et coffres ouverts.</summary>
        public int chestGames;
        public int chestsOpened;
        /// <summary>Statistiques cumulées (écran « Mes stats » et analyse).</summary>
        public long totalScore;
        public int totalMerges;
        public int totalBalloons;
        public float totalSeconds;
        public string firstDay = "";
        public int daysPlayed;
        public string lastDay = "";
        /// <summary>Saison de la sauvegarde (Seasons.Current) : une ancienne saison repart à zéro au lancement.</summary>
        public int season;
        /// <summary>L'écran de bienvenue (lancement du jeu) reste à montrer à l'accueil.</summary>
        public bool welcomePending;
        /// <summary>1.4 : année de naissance (0 = pas encore demandée) et choix des pubs (AdChoice). Core/Privacy.cs.</summary>
        public int birthYear;
        public int adChoice;
        /// <summary>Le choix du pseudo a déjà été proposé au premier lancement (on ne le redemande pas).</summary>
        public bool pseudoAsked;
        /// <summary>Vidéos de la boutique : tête et planche exclusives, coffres (Core/AdRewards.cs).</summary>
        public AdRewardState adRewards = new AdRewardState();
        /// <summary>Dernières places connues au classement mondial et du jour (pour « +12 places » en fin de partie).</summary>
        public int worldRank;
        public int dailyRank;
        public string dailyRankDay = "";
        /// <summary>Quête du débutant, événement de la semaine, roue de la chance (Core/LiveOps.cs).</summary>
        public QuestState quest = new QuestState();
        public EventState week = new EventState();
        public WheelState wheel = new WheelState();
        /// <summary>Parties restantes avec les pièces doublées (lot de la roue). Ne change jamais le score.</summary>
        public int coinBoostGames;
        /// <summary>Mise à jour conseillée (Core/AppUpdate.cs) : version proposée, nombre de fois, dernier jour.</summary>
        public string updateAskVersion = "";
        public int updateAsks;
        public string updateAskDay = "";
        /// <summary>Dernière version vue sur l'App Store et système qu'elle demande : l'écran de mise à jour s'affiche dès l'ouverture, sans attendre le réseau.</summary>
        public string updateKnownVersion = "";
        public string updateKnownMinOs = "";
        /// <summary>Statistiques anonymes (1.6, Core/PlayStats.cs).</summary>
        public StatsState stats = new StatsState();

        public void Sanitize()
        {
            if (updateAskVersion == null) updateAskVersion = "";
            if (updateAskDay == null) updateAskDay = "";
            if (updateKnownVersion == null) updateKnownVersion = "";
            if (updateKnownMinOs == null) updateKnownMinOs = "";
            if (stats == null) stats = new StatsState();
            if (stats.steps == null) stats.steps = new List<string>();
            if (stats.cohort == null) stats.cohort = "";
            if (stats.lastDay == null) stats.lastDay = "";
            if (stats.pending == null || stats.pending.Length > PlayStats.MaxPendingChars) stats.pending = "";
            if (unlockedHeads == null) unlockedHeads = new List<int>();
            if (redeemedCodes == null) redeemedCodes = new List<string>();
            if (league == null) league = new LeagueState();
            league.Sanitize();
            if (ownedPlanks == null) ownedPlanks = new List<int>();
            if (!ownedPlanks.Contains(0)) ownedPlanks.Add(0);
            if (!ownedPlanks.Contains(selectedPlank)) selectedPlank = 0;
            streakShields = Math.Max(0, Math.Min(StreakShield.Max, streakShields));
            surprisesOpened = Math.Max(0, surprisesOpened);
            surpriseTickets = Math.Max(0, Math.Min(9, surpriseTickets));
            if (!unlockedHeads.Contains(0)) unlockedHeads.Insert(0, 0);
            // Sauvegarde abîmée ou venue d'une version plus récente : têtes en double ou inconnues retirées. Les têtes
            // retirées du jeu (HeadCatalog.RetiredIds, ex. Samb'bach) aussi : la tête portée redevient Basile.
            Clean(unlockedHeads, HeadCatalog.Exists);
            Clean(ownedPlanks, PlankCatalog.Exists);
            if (!ownedPlanks.Contains(selectedPlank)) selectedPlank = 0;
            if (seenHeads == null) seenHeads = new List<int>();
            // Mise à jour d'une ancienne sauvegarde : toutes les têtes déjà gagnées comptent comme vues (pas de pastille géante).
            if (!seenHeadsInit) { seenHeads = new List<int>(unlockedHeads); seenHeadsInit = true; }
            if (personalTop == null) personalTop = new List<int>();
            if (pendingScores == null) pendingScores = new List<PendingScore>();
            if (daily == null) daily = new DailyState();
            if (settings == null) settings = new Settings();
            if (ownedProducts == null) ownedProducts = new List<string>();
            if (avatar == null) avatar = new AvatarState();
            if (avatarItems == null) avatarItems = new List<string>();
            if (seenItems == null) seenItems = new List<string>();
            if (shopDay == null) shopDay = "";
            if (shopKeys == null) shopKeys = new List<string>();
            if (seasonClaimed == null) seasonClaimed = new List<int>();
            if (seasonClaimedPremium == null) seasonClaimedPremium = new List<int>();
            if (seasonPass < 0) seasonPass = 0;
            if (seasonXp < 0) seasonXp = 0;
            if (!unlockedHeads.Contains(selectedHead)) selectedHead = 0;
            if (string.IsNullOrEmpty(playerId)) playerId = Guid.NewGuid().ToString("N");
            // Pseudo : toujours conforme aux règles actuelles (longueur, filtre), même s'il date d'une ancienne version.
            if (pseudo == null) pseudo = "";
            if (pseudo.Length > 0) pseudo = PseudoFilter.Clean(pseudo) ?? "";
            if (friendCode == null) friendCode = "";
            if (firstDay == null) firstDay = "";
            if (lastDay == null) lastDay = "";
            if (bestScore < 0) bestScore = 0;
            if (gamesPlayed < 0) gamesPlayed = 0;
            if (daily.streak < 0) daily.streak = 0;
            if (duelWins < 0) duelWins = 0;
            if (duelsPlayed < duelWins) duelsPlayed = duelWins;
            if (rivals == null) rivals = new List<DuelRival>();
            rivals.RemoveAll(r => r == null || string.IsNullOrEmpty(r.id));
            if (duelOpen == null) duelOpen = "";
            DuelRecord.Init(this);
            settings.textScale = settings.textScale < 1f ? 1f : (settings.textScale > 1.6f ? 1.6f : settings.textScale);
            if (friends == null) friends = new List<string>();
            // Avant la 1.5, un ami ajouté l'était des deux côtés : tous comptent comme confirmés (une seule fois).
            if (friendsConfirmed == null) friendsConfirmed = new List<string>();
            if (!friendsConfirmedInit)
            {
                foreach (var id in friends) if (!friendsConfirmed.Contains(id)) friendsConfirmed.Add(id);
                friendsConfirmedInit = true;
            }
            if (friendsRemoved == null) friendsRemoved = new List<string>();
            if (blocked == null) blocked = new List<string>();
            if (missions == null) missions = new MissionState();
            if (missions.list == null) missions.list = new List<Mission>();
            if (gift == null) gift = new GiftState();
            if (ads == null) ads = new AdState();
            if (offers == null) offers = new OfferState();
            if (gift.streak < 0) gift.streak = 0;
            if (level < 1) level = 1;
            if (xp < 0) xp = 0;
            if (coins < 0) coins = 0;
            PrivacyRules.Sanitize(this);
            AdRewards.Sanitize(this);
            if (dailyRankDay == null) dailyRankDay = "";
            if (ratingLastDay == null) ratingLastDay = "";
            if (quest == null) quest = new QuestState();
            // Joueur déjà installé (avant la quête) : elle est considérée comme faite, elle ne s'affiche pas.
            if (quest.done == 0 && gamesPlayed >= BeginnerQuest.Steps[2].Target && bestScore >= BeginnerQuest.Steps[1].Target) quest.done = BeginnerQuest.Steps.Length;
            quest.done = Math.Max(0, Math.Min(BeginnerQuest.Steps.Length, quest.done));
            if (week == null) week = new EventState();
            if (week.week == null) week.week = "";
            if (wheel == null) wheel = new WheelState();
            if (wheel.adDay == null) wheel.adDay = "";
            coinBoostGames = Math.Max(0, Math.Min(Wheel.BoostMax, coinBoostGames));
            if (worldRank < 0) worldRank = 0;
            if (dailyRank < 0) dailyRank = 0;
            // Anciennes sauvegardes : les achats définitifs déjà faits gardent leurs effets.
            if (ownedProducts.Contains(Shop.RemoveAds) || ownedProducts.Contains(Shop.Starter)) adsRemoved = true;
            // Une tenue portée sans être possédée (sauvegarde abîmée, achats de test effacés) revient à la pièce de départ.
            if (avatarSeason >= 1) AvatarCatalog.Sanitize(this);
        }

        /// <summary>Retire les doublons et les identifiants inconnus, sans changer l'ordre.</summary>
        static void Clean(List<int> ids, Func<int, bool> exists)
        {
            var seen = new HashSet<int>();
            ids.RemoveAll(id => !exists(id) || !seen.Add(id));
        }
    }

    /// <summary>
    /// Saisons : pour le lancement officiel (version « mondes et tenues », bien plus exigeante), tout le monde repart à
    /// zéro (record, têtes, pièces, niveau, planches, missions, séries, statistiques) et les classements en ligne
    /// changent de nom (Boards). On garde seulement ce qui n'est pas de la progression : identité, pseudo, amis,
    /// joueurs bloqués, réglages, consentement, et les achats définitifs (sans pubs, packs de têtes), qu'Apple impose de
    /// ne jamais faire perdre. Pour une prochaine remise à zéro : augmenter Current (et les noms des classements).
    /// </summary>
    public static class Seasons
    {
        public const int Current = 2;

        /// <summary>
        /// Remise à zéro des sauvegardes d'une saison précédente. Désactivée depuis la 1.4 : les joueurs de la 1.2
        /// (sauvegardes sans saison) gardent TOUT (record, têtes, pièces, niveau, planches, missions…). Ne la remettre
        /// qu'avec une vraie nouvelle saison annoncée aux joueurs.
        /// </summary>
        public static readonly bool ResetOldSaves = false;

        /// <summary>Vrai si la sauvegarde date d'une saison précédente.</summary>
        public static bool IsOld(Profile p) => p != null && p.season < Current;

        /// <summary>
        /// Au chargement : une nouvelle sauvegarde est marquée de la saison en cours (avec l'écran de bienvenue) ; une
        /// ancienne est gardée telle quelle et simplement marquée (ResetOldSaves = false). Renvoie la sauvegarde à garder
        /// et si elle a changé (à enregistrer) ; <paramref name="wiped"/> vaut vrai seulement si elle a été remise à zéro.
        /// </summary>
        public static Profile OnLoad(Profile p, bool existed, out bool changed, out bool wiped)
        {
            changed = wiped = false;
            if (!existed)
            {
                p.season = Current;
                p.welcomePending = true; // écran de bienvenue pour un nouveau joueur
                changed = true;
                return p;
            }
            if (!IsOld(p)) return p;
            if (ResetOldSaves)
            {
                p = Reset(p);
                wiped = true;
            }
            p.season = Current;
            changed = true;
            return p;
        }

        /// <summary>
        /// Pièces achetées avec de l'argent et encore en poche : au plus le total acheté, au plus le solde actuel
        /// (ce qui a été dépensé l'a été, quelle que soit l'origine des pièces).
        /// </summary>
        public static int UnspentBoughtCoins(Profile old) => Math.Max(0, Math.Min(old.coins, old.coinsBought));

        /// <summary>Nouvelle sauvegarde de la saison en cours, qui garde de l'ancienne ce qui n'est pas de la progression.</summary>
        public static Profile Reset(Profile old)
        {
            var fresh = new Profile();
            fresh.playerId = old.playerId;
            fresh.pseudo = old.pseudo;
            fresh.friendCode = old.friendCode;
            fresh.friends = old.friends ?? new List<string>();
            fresh.friendsConfirmed = old.friendsConfirmedInit && old.friendsConfirmed != null ? old.friendsConfirmed : new List<string>(fresh.friends);
            fresh.friendsConfirmedInit = true;
            fresh.friendsRemoved = old.friendsRemoved ?? new List<string>();
            fresh.blocked = old.blocked ?? new List<string>();
            fresh.settings = old.settings ?? new Settings();
            fresh.consentVersion = old.consentVersion;
            // Âge et choix des pubs : ce n'est pas de la progression, on ne redemande pas.
            fresh.birthYear = old.birthYear;
            fresh.adChoice = old.adChoice;
            fresh.pseudoAsked = old.pseudoAsked;
            fresh.wheel = old.wheel ?? new WheelState(); // l'heure du dernier tour gratuit n'est pas de la progression
            fresh.notificationsAsked = old.notificationsAsked;
            fresh.ratingAsked = old.ratingAsked;
            fresh.ratingAsks = old.ratingAsks;
            fresh.ratingLastDay = old.ratingLastDay ?? "";
            // Ce qui s'apprend une fois pour toutes : pas besoin de le réexpliquer.
            fresh.tutorialDone = old.tutorialDone;
            fresh.balloonTipShown = old.balloonTipShown;
            fresh.balloonTips = old.balloonTips;
            fresh.windTipShown = old.windTipShown;
            // Achats définitifs rendus (sans pubs, têtes premium) ; les pièces, elles, repartent toutes de zéro.
            foreach (var id in old.ownedProducts ?? new List<string>()) Shop.Grant(fresh, id);
            if (old.adsRemoved) fresh.adsRemoved = true;
            fresh.testPurchasesCleared = old.testPurchasesCleared;
            // Codes de partenaires : le code reste utilisé et sa tête reste acquise (comme un achat).
            fresh.redeemedCodes = new List<string>(old.redeemedCodes ?? new List<string>());
            PromoCodes.Regrant(fresh);
            // Les pièces repartent toutes de zéro : au lancement officiel, personne n'a encore acheté de pièces (le jeu
            // n'était pas encore distribué). Pour une prochaine saison avec de vrais achats, rendre UnspentBoughtCoins(old).
            fresh.coins = 0;
            fresh.coinsBought = 0;
            fresh.season = Current;
            fresh.welcomePending = true;
            fresh.Sanitize();
            fresh.seenHeads = new List<int>(fresh.unlockedHeads);
            fresh.seenHeadsInit = true;
            return fresh;
        }
    }

    [Serializable]
    public class Settings
    {
        public bool sound = true;
        public bool music = true;
        public bool vibration = true;
        /// <summary>"fr", "en" ou vide (langue du téléphone).</summary>
        public string language = "";
        /// <summary>Taille du texte : 1, 1.25 ou 1.5.</summary>
        public float textScale = 1f;
        /// <summary>Prototype : 0 = suivre le fichier de réglages, 1 = naturel, -1 = inversé.</summary>
        public int tiltDirectionOverride;
        public bool reducedMotion;
        /// <summary>Rappels (notifications locales) : activés seulement si le joueur l'a accepté.</summary>
        public bool notifications;
        /// <summary>
        /// 1.5 : le jeton de notification de ce téléphone est rangé en ligne (invitations au duel, Core/DuelPush.cs). Il est
        /// effacé dès que les rappels sont coupés ou refusés.
        /// </summary>
        public bool pushShared;
        /// <summary>120 images/s sur les écrans qui le permettent (plus fluide, mais le téléphone chauffe plus).</summary>
        public bool highFrameRate;
        /// <summary>Mode vidéo : filigrane « BASCULE · défi XXXX » pendant la partie, conseils masqués (pour filmer son écran).</summary>
        public bool creatorMode;
        /// <summary>Statistiques anonymes coupées par le joueur (Réglages → Confidentialité).</summary>
        public bool statsOff;
    }

    [Serializable]
    public class DailyState
    {
        public string lastPlayedDate = "";
        public int streak;
        public int bestStreak;
        public string bestDate = "";
        public int bestScoreToday;
        /// <summary>Jour où l'objectif du défi du jour a été réussi.</summary>
        public string objectiveDate = "";
    }

    /// <summary>Score joué hors ligne, envoyé au classement plus tard.</summary>
    [Serializable]
    public class PendingScore
    {
        public string board;
        public int score;
        public int head;
        public string date;
        /// <summary>Code du Basile du joueur au moment du score (2.0).</summary>
        public string avatar;
        /// <summary>Bilan de ses duels au même moment (<see cref="DuelRecord.Code"/>), pour la ligue.</summary>
        public string duels;
    }

    /// <summary>Ce que la partie a rapporté, pour l'écran de fin.</summary>
    public sealed class RunRewards
    {
        public bool NewBest;
        public int PreviousBest;
        public List<HeadDef> NewHeads = new List<HeadDef>();
        /// <summary>Pièces d'avatar gagnées par la partie (saison).</summary>
        public List<AvatarItem> NewItems = new List<AvatarItem>();
        public HeadDef NextHead;
        public int DailyStreak;
    }

    public static class Progress
    {
        /// <summary>Note un jour d'ouverture de l'appli (jours joués, premier jour).</summary>
        public static void TouchDay(Profile p, string localDay)
        {
            if (string.IsNullOrEmpty(p.firstDay)) p.firstDay = localDay;
            if (p.lastDay == localDay) return;
            p.lastDay = localDay;
            p.daysPlayed++;
        }

        public const int PersonalTopSize = 10;

        /// <summary>Met à jour le profil après une partie et renvoie les récompenses (record, nouvelles têtes).</summary>
        public static RunRewards ApplyRun(Profile p, GameMode mode, RunAchievements run, string todayKey)
        {
            var r = new RunRewards { PreviousBest = p.bestScore };
            p.gamesPlayed++;
            if (run.Score > p.bestScore) { p.bestScore = run.Score; r.NewBest = run.Score > 0; }

            p.personalTop.Add(run.Score);
            p.personalTop.Sort((a, b) => b.CompareTo(a));
            if (p.personalTop.Count > PersonalTopSize) p.personalTop.RemoveRange(PersonalTopSize, p.personalTop.Count - PersonalTopSize);

            if (mode == GameMode.Daily) Daily.RegisterPlay(p.daily, todayKey);
            // Meilleur score de la journée (classement du jour) : toutes les parties solo comptent, pas seulement le défi.
            if (mode != GameMode.Duel)
            {
                if (p.daily.bestDate != todayKey) { p.daily.bestDate = todayKey; p.daily.bestScoreToday = 0; }
                if (run.Score > p.daily.bestScoreToday) p.daily.bestScoreToday = run.Score;
            }
            run.DailyStreak = p.daily.streak;
            r.DailyStreak = p.daily.streak;

            // Saison : plus de têtes, des pièces d'avatar (niveau, score, duels gagnés).
            if (p.avatarSeason >= 1)
            {
                r.NewItems = AvatarCatalog.CheckEarned(p);
                r.NextHead = null;
                return r;
            }
            // Toutes les têtes atteintes par la partie : un exploit (20 000 points) débloque tout ce qu'il mérite.
            foreach (var h in HeadCatalog.All)
            {
                if (p.unlockedHeads.Contains(h.Id)) continue;
                if (HeadCatalog.IsEarned(h, run)) { p.unlockedHeads.Add(h.Id); r.NewHeads.Add(h); }
            }
            r.NextHead = HeadCatalog.NextScoreHead(p.unlockedHeads);
            return r;
        }
    }

    /// <summary>
    /// Têtes gagnées que le joueur n'a pas encore regardées : une pastille rouge sur « Têtes » (et sur chaque onglet)
    /// qui ne disparaît qu'une fois qu'il les a vues dans la collection. Il découvre ainsi chaque tête gagnée.
    /// </summary>
    public static class HeadNews
    {
        public static bool IsNew(Profile p, int id) => p.unlockedHeads.Contains(id) && !p.seenHeads.Contains(id);

        public static int Count(Profile p)
        {
            int n = 0;
            foreach (var id in p.unlockedHeads) if (!p.seenHeads.Contains(id)) n++;
            return n;
        }

        public static int Count(Profile p, Func<HeadDef, bool> filter)
        {
            int n = 0;
            foreach (var h in HeadCatalog.All) if (filter(h) && IsNew(p, h.Id)) n++;
            return n;
        }

        /// <summary>Marque ces têtes comme vues ; renvoie vrai si quelque chose a changé.</summary>
        public static bool MarkSeen(Profile p, IEnumerable<int> ids)
        {
            bool changed = false;
            foreach (var id in ids)
                if (p.unlockedHeads.Contains(id) && !p.seenHeads.Contains(id)) { p.seenHeads.Add(id); changed = true; }
            return changed;
        }
    }

    /// <summary>
    /// Défi du jour : un exploit bien plus dur qu'une mission, le même pour tout le monde ce jour-là, à réussir
    /// en une seule partie (souvent deux conditions à la fois). 28 défis différents qui tournent dans un ordre fixe :
    /// aucun ne revient avant 4 semaines. 150 pièces, une fois par jour. Le vent reste à partir de 5 000 points.
    /// </summary>
    public static class DailyChallenge
    {
        public const int Reward = 150;
        /// <summary>
        /// Défis « propres » : on peut perdre au plus ce nombre de poids. « Aucun poids perdu » n'arrivait dans aucune
        /// partie simulée : un défi jugé impossible fait décrocher du rendez-vous quotidien. Le nombre est écrit dans
        /// les textes « dc_clean_… » et « m_CleanScore » (Loc) : garder les deux synchronisés.
        /// </summary>
        public const int CleanMax = 3;

        /// <summary>Un défi : texte (clé Loc « dc_… » et ses deux nombres) et condition de réussite.</summary>
        public sealed class Def
        {
            public string Key;
            public int A, B;
            public int Reward = DailyChallenge.Reward;
            public Func<RunStats, bool> Met;
        }

        static Def D(string key, int a, int b, Func<RunStats, bool> met) => new Def { Key = key, A = a, B = b, Met = met };

        /// <summary>
        /// Les 28 défis, dans l'ordre où ils passent (types alternés : score, endurance, précision, combos, 128…).
        /// Ne pas réordonner sans raison : les joueurs verraient deux fois le même défi en peu de temps.
        /// </summary>
        public static readonly Def[] All =
        {
            D("combo", 4, 0, r => r.BestChain >= 4),
            D("clean_score", 3000, 0, r => r.Score >= 3000 && r.LostWeights <= CleanMax),
            D("hold", 180, 0, r => r.Seconds >= 180),
            D("score", 5000, 0, r => r.Score >= 5000),
            D("balloon", 1, 0, r => r.Balloons >= 1),
            D("merges", 60, 0, r => r.Merges >= 60),
            D("save", 95, 0, r => r.BestSave >= 0.95f),
            D("score_combo", 4000, 4, r => r.Score >= 4000 && r.BestChain >= 4),
            D("clean_value", 64, 0, r => r.MaxValue >= 64 && r.LostWeights <= CleanMax),
            D("drops", 110, 0, r => r.Drops >= 110),
            D("clean_hold", 150, 0, r => r.Seconds >= 150 && r.LostWeights <= CleanMax),
            D("combo", 5, 0, r => r.BestChain >= 5),
            D("gust", 1, 0, r => r.Gusts >= 1),
            D("score_save", 3000, 90, r => r.Score >= 3000 && r.BestSave >= 0.9f),
            D("merges", 80, 0, r => r.Merges >= 80),
            D("clean_combo", 4, 0, r => r.BestChain >= 4 && r.LostWeights <= CleanMax),
            D("hold", 200, 0, r => r.Seconds >= 200),
            D("score", 6000, 0, r => r.Score >= 6000),
            D("clean_balloon", 1, 0, r => r.Balloons >= 1 && r.LostWeights <= CleanMax),
            D("clean_merges", 50, 0, r => r.Merges >= 50 && r.LostWeights <= CleanMax),
            D("hold_combo", 120, 4, r => r.Seconds >= 120 && r.BestChain >= 4),
            D("balloon", 2, 0, r => r.Balloons >= 2),
            D("clean_score", 4500, 0, r => r.Score >= 4500 && r.LostWeights <= CleanMax),
            D("drops_clean", 100, 0, r => r.Drops >= 100 && r.LostWeights <= CleanMax),
            D("score_save", 4500, 90, r => r.Score >= 4500 && r.BestSave >= 0.9f),
            D("value_combo", 64, 5, r => r.MaxValue >= 64 && r.BestChain >= 5),
            D("score_combo", 3000, 5, r => r.Score >= 3000 && r.BestChain >= 5),
            D("clean_hold", 200, 0, r => r.Seconds >= 200 && r.LostWeights <= CleanMax),
        };

        static readonly DateTime Origin = new DateTime(2026, 1, 1);

        /// <summary>Numéro du jour (depuis le 1er janvier 2026), d'après la clé « aaaa-mm-jj ».</summary>
        public static int DayIndex(string dayKey)
        {
            if (!DateTime.TryParseExact(dayKey ?? "", "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d)) return 0;
            return (int)Math.Floor((d - Origin).TotalDays);
        }

        /// <summary>Défi du jour (identique pour tous les joueurs ce jour-là ; le même revient tous les 28 jours).</summary>
        public static Def For(string dayKey)
        {
            int n = All.Length, i = DayIndex(dayKey) % n;
            return All[i < 0 ? i + n : i];
        }

        public static bool Met(Def d, RunStats r) => d != null && d.Met(r);

        /// <summary>Avancement d'un défi pendant la partie (barre « 32 / 60 » du HUD).</summary>
        public struct Progress
        {
            public int Current, Target;
            /// <summary>Valeurs en secondes (afficher en durée).</summary>
            public bool Time;
            /// <summary>Défi « sans perdre un poids » : un poids est tombé, c'est raté pour cette partie.</summary>
            public bool Failed;
            public bool Done;
            public float Fraction => Done ? 1f : Target <= 0 ? 0f : Math.Min(1f, Current / (float)Target);
        }

        /// <summary>Où en est la partie <paramref name="r"/> pour le défi <paramref name="d"/> (première condition du défi).</summary>
        public static Progress Track(Def d, RunStats r)
        {
            var p = new Progress { Target = d.A };
            string k = d.Key;
            if (k.Contains("score")) p.Current = r.Score;
            else if (k.Contains("hold")) { p.Current = (int)r.Seconds; p.Time = true; }
            else if (k.Contains("value")) p.Current = r.MaxValue;
            else if (k.Contains("drops")) p.Current = r.Drops;
            else if (k.Contains("merges")) p.Current = r.Merges;
            else if (k.Contains("balloon")) p.Current = r.Balloons;
            else if (k.Contains("gust")) p.Current = r.Gusts;
            else if (k.Contains("save")) p.Current = (int)(r.BestSave * 100f);
            else if (k.Contains("combo")) p.Current = r.BestChain;
            p.Current = Math.Min(p.Current, p.Target);
            p.Failed = k.Contains("clean") && r.LostWeights > CleanMax;
            p.Done = Met(d, r);
            if (p.Done) p.Failed = false;
            return p;
        }

        public static bool DoneToday(Profile p, string dayKey) => p.daily.objectiveDate == dayKey;
    }

    /// <summary>Défi du jour : graine commune à tous les joueurs pour la journée (UTC), série de jours consécutifs.</summary>
    public static class Daily
    {
        public static string Key(DateTime utcNow) => utcNow.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        public static uint Seed(string dayKey) => GameRng.HashSeed("bascule-daily-" + dayKey);

        public static void RegisterPlay(DailyState d, string todayKey)
        {
            if (d.lastPlayedDate == todayKey) return;
            d.streak = IsDayBefore(d.lastPlayedDate, todayKey) ? d.streak + 1 : 1;
            if (d.streak > d.bestStreak) d.bestStreak = d.streak;
            d.lastPlayedDate = todayKey;
        }

        /// <summary>Série affichée sur l'accueil : retombe à 0 si un jour a été manqué.</summary>
        public static int CurrentStreak(DailyState d, string todayKey)
        {
            if (d.lastPlayedDate == todayKey || IsDayBefore(d.lastPlayedDate, todayKey)) return d.streak;
            return 0;
        }

        public static bool PlayedToday(DailyState d, string todayKey) => d.lastPlayedDate == todayKey;

        static bool IsDayBefore(string previous, string today) => Dates.IsDayBefore(previous, today);
    }

    /// <summary>Photo d'une partie en cours, pour reprendre au même endroit après avoir quitté l'application.</summary>
    [Serializable]
    public class RunSnapshot
    {
        public int version = 1;
        public GameMode mode;
        public uint seed;
        public string dayKey = "";
        public uint rngState;
        public int dropIndex;
        public int current;
        public int next;
        public float plankAngle;
        public float plankVelocity;
        public float strainTime;
        public int score;
        public int bestChain;
        public int merges;
        public int balloons;
        public int maxValue;
        public float bestSave;
        public int saves;
        public bool revived;
        public float elapsed;
        public int lostWeights;
        /// <summary>Rafales déjà traversées dans cette partie.</summary>
        public int gusts;
        public int goal;
        public int special;
        /// <summary>Renfort après un 128 (1.5) : vérifications et renforts encore possibles.</summary>
        public int rescueChecks;
        public int rescueLeft;
        public List<WeightState> weights = new List<WeightState>();
    }

    [Serializable]
    public class WeightState
    {
        public int value;
        public float x, y, rotation, vx, vy, angularVelocity;
        public bool landed;
    }
}
