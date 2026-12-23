using System;

namespace Bascule.Core
{
    /// <summary>
    /// Mise à jour du jeu.
    /// Jusqu'à la 1.6, elle était seulement conseillée (<see cref="ShouldSuggest"/> : une fenêtre « Plus tard » possible,
    /// une fois par jour, trois fois par version). Depuis la 2.0 elle est obligatoire (<see cref="MustUpdate"/>) : dès
    /// qu'une version plus récente est sur l'App Store, un écran « Mettre à jour » ferme l'entrée du jeu, à l'ouverture
    /// et à chaque retour dans l'appli. Jamais au milieu d'une partie ou d'un duel, jamais hors ligne, jamais si le
    /// téléphone est trop ancien pour la nouvelle version. Soupape : si le joueur est allé
    /// <see cref="StoreVisitsBeforeSkip"/> fois sur l'App Store sans pouvoir mettre à jour, il peut continuer à jouer.
    /// </summary>
    public static class AppUpdate
    {
        public const int MaxAsksPerVersion = 3;

        /// <summary>Compare deux versions « 1.4 », « 1.4.1 », « 1.10 » chiffre par chiffre (−1, 0 ou 1). Texte illisible = 0.</summary>
        public static int Compare(string a, string b)
        {
            var pa = (a ?? "").Trim().Split('.');
            var pb = (b ?? "").Trim().Split('.');
            int n = Math.Max(pa.Length, pb.Length);
            for (int i = 0; i < n; i++)
            {
                int x = i < pa.Length ? Num(pa[i]) : 0;
                int y = i < pb.Length ? Num(pb[i]) : 0;
                if (x < 0 || y < 0) return 0;
                if (x != y) return x < y ? -1 : 1;
            }
            return 0;
        }

        static int Num(string s)
        {
            s = (s ?? "").Trim();
            if (s.Length == 0) return 0;
            return int.TryParse(s, out int v) && v >= 0 ? v : -1;
        }

        /// <summary>Visites de l'App Store sans mise à jour après lesquelles « Continuer sans mettre à jour » apparaît.</summary>
        public const int StoreVisitsBeforeSkip = 2;

        /// <summary>La plus récente de deux versions (une version vide ou illisible ne compte pas).</summary>
        public static string Newest(string a, string b)
        {
            if (!Readable(a)) return Readable(b) ? b.Trim() : "";
            if (!Readable(b)) return a.Trim();
            return Compare(a, b) >= 0 ? a.Trim() : b.Trim();
        }

        static bool Readable(string v)
        {
            if (string.IsNullOrWhiteSpace(v)) return false;
            foreach (var part in v.Trim().Split('.')) if (Num(part) < 0) return false;
            return true;
        }

        /// <summary>Numéro de version du système dans le texte donné par le téléphone (« iOS 17.4.1 », « iPhone OS 16.2 ») ; vide si absent.</summary>
        public static string OsVersion(string operatingSystem)
        {
            if (string.IsNullOrEmpty(operatingSystem)) return "";
            int start = -1;
            for (int i = 0; i < operatingSystem.Length; i++)
                if (char.IsDigit(operatingSystem[i])) { start = i; break; }
            if (start < 0) return "";
            int end = start;
            while (end < operatingSystem.Length && (char.IsDigit(operatingSystem[end]) || operatingSystem[end] == '.')) end++;
            return operatingSystem.Substring(start, end - start).TrimEnd('.');
        }

        /// <summary>
        /// Vrai si la version <paramref name="storeVersion"/> de l'App Store doit être installée avant de jouer : elle est
        /// plus récente que celle du joueur, et son téléphone peut l'installer (système au moins <paramref name="minOs"/> ;
        /// inconnu = on suppose que oui). Un téléphone trop ancien n'est jamais bloqué : il ne pourrait plus jouer du tout.
        /// </summary>
        public static bool MustUpdate(string currentVersion, string storeVersion, string deviceOs, string minOs)
        {
            if (!Readable(storeVersion) || !Readable(currentVersion)) return false;
            if (Compare(storeVersion, currentVersion) <= 0) return false;
            if (Readable(minOs) && Readable(deviceOs) && Compare(deviceOs, minOs) < 0) return false;
            return true;
        }

        /// <summary>Le joueur est allé sur l'App Store pour cette version (bouton « Mettre à jour »).</summary>
        public static void MarkStoreVisit(Profile p, string storeVersion)
        {
            if (p.updateAskVersion != storeVersion) { p.updateAskVersion = storeVersion; p.updateAsks = 0; }
            p.updateAsks++;
        }

        /// <summary>Vrai quand « Continuer sans mettre à jour » peut apparaître : il a essayé, ça n'a pas marché.</summary>
        public static bool CanSkip(Profile p, string storeVersion) =>
            p != null && p.updateAskVersion == storeVersion && p.updateAsks >= StoreVisitsBeforeSkip;

        /// <summary>Vrai s'il faut proposer la mise à jour vers <paramref name="storeVersion"/> aujourd'hui (versions jusqu'à la 1.6).</summary>
        public static bool ShouldSuggest(Profile p, string currentVersion, string storeVersion, string today)
        {
            if (p == null || string.IsNullOrEmpty(storeVersion) || string.IsNullOrEmpty(currentVersion)) return false;
            if (p.gamesPlayed < 1) return false; // un nouveau joueur vient de télécharger la dernière version
            if (Compare(storeVersion, currentVersion) <= 0) return false;
            if (p.updateAskDay == today) return false;
            int asks = p.updateAskVersion == storeVersion ? p.updateAsks : 0;
            return asks < MaxAsksPerVersion;
        }

        /// <summary>À appeler quand la fenêtre est montrée.</summary>
        public static void MarkSuggested(Profile p, string storeVersion, string today)
        {
            if (p.updateAskVersion != storeVersion) { p.updateAskVersion = storeVersion; p.updateAsks = 0; }
            p.updateAsks++;
            p.updateAskDay = today;
        }
    }
}
