using System.IO;
using UnityEditor;
using UnityEngine;

namespace Bascule.EditorTools
{
    /// <summary>
    /// Reçoit les demandes d'essai automatique (pilote <c>Bascule.Autopilot</c>). Un outil extérieur écrit
    /// <c>Temp/Autopilot/request.txt</c> (ligne 1 : scénario, ligne 2 : dossier de sortie, ligne 3 facultative : format
    /// de la vue Game, 0 à 4 comme le menu Bascule/Format) ; Unity ouvert relit alors les fichiers modifiés, attend la
    /// compilation, règle la vue Game et lance le mode Play. Le pilote écrit <c>done.txt</c> dans le dossier de sortie à la fin.
    /// Sans demande, ce code ne fait rien.
    /// </summary>
    [InitializeOnLoad]
    public static class AutopilotHost
    {
        const string Pending = "Bascule.Autopilot.Pending";
        static double _next;

        static AutopilotHost() => EditorApplication.update += Poll;

        static string RequestFile => Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Temp", "Autopilot", "request.txt");

        static void Poll()
        {
            if (EditorApplication.timeSinceStartup < _next) return;
            _next = EditorApplication.timeSinceStartup + 1.0;
            // « Error Pause » de la Console met le jeu en pause à la première erreur : le pilote attendrait sans fin.
            // L'erreur est déjà notée dans son journal ; on relance.
            if (EditorApplication.isPlaying && EditorApplication.isPaused && Object.FindFirstObjectByType<Bascule.Autopilot>() != null)
            {
                EditorApplication.isPaused = false;
                return;
            }
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;

            string pending = SessionState.GetString(Pending, "");
            if (pending.Length == 0)
            {
                if (!File.Exists(RequestFile)) return;
                var lines = File.ReadAllLines(RequestFile);
                File.Delete(RequestFile);
                if (lines.Length < 2) return;
                SessionState.SetString(Pending, lines[0].Trim() + "|" + lines[1].Trim() + "|" + (lines.Length > 2 ? lines[2].Trim() : "2"));
                Debug.Log("[Autopilot] demande reçue : " + lines[0]);
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                return;
            }
            if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if (EditorUtility.scriptCompilationFailed)
            {
                var p = pending.Split('|');
                Directory.CreateDirectory(p[1]);
                File.WriteAllText(Path.Combine(p[1], "journal.txt"), "La compilation a échoué : voir la Console de Unity.\n");
                File.WriteAllText(Path.Combine(p[1], "done.txt"), "compile");
                SessionState.EraseString(Pending);
                return;
            }
            SessionState.EraseString(Pending);
            var parts = pending.Split('|');
            int.TryParse(parts.Length > 2 ? parts[2] : "2", out int device);
            PhoneView.Use(device);
            SessionState.SetString(Bascule.Autopilot.SessionKey, parts[0] + "|" + parts[1]);
            EditorApplication.isPlaying = true;
        }
    }
}
