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

        static string EditorFile => Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Temp", "Autopilot", "editor.txt");

        /// <summary>
        /// Commande d'éditeur déposée dans <c>Temp/Autopilot/editor.txt</c> (ligne 1 : « configure », ou « buildios » suivi
        /// du dossier de sortie sur la ligne 2). La réponse est écrite dans <c>editor_done.txt</c> : version, numéro de
        /// build, plateforme active, et pour un build son résultat avec les messages « [Bascule] » de la Console.
        /// </summary>
        static void RunEditorCommand()
        {
            var lines = File.ReadAllLines(EditorFile);
            File.Delete(EditorFile);
            var sb = new System.Text.StringBuilder();
            Application.LogCallback grab = (msg, stack, type) =>
            {
                if (type != LogType.Log || msg.StartsWith("[Bascule]") || msg.Contains("SDK")) sb.AppendLine("[" + type + "] " + msg.Split('\n')[0]);
            };
            Application.logMessageReceived += grab;
            try
            {
                string cmd = lines.Length > 0 ? lines[0].Trim() : "";
                if (cmd == "configure") BasculeSetup.ConfigureMenuSilent();
                else if (cmd == "buildios" && lines.Length > 1)
                {
                    BasculeSetup.ConfigureMenuSilent();
                    var scenes = new System.Collections.Generic.List<string>();
                    foreach (var sc in EditorBuildSettings.scenes) if (sc.enabled) scenes.Add(sc.path);
                    var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = scenes.ToArray(), locationPathName = lines[1].Trim(), target = BuildTarget.iOS, options = BuildOptions.None });
                    sb.AppendLine("build iOS : " + report.summary.result + ", " + report.summary.totalErrors + " erreur(s), " + report.summary.totalWarnings + " avertissement(s), "
                        + Mathf.RoundToInt((float)report.summary.totalTime.TotalSeconds) + " s, " + (report.summary.totalSize >> 20) + " Mo");
                }
                else sb.AppendLine("commande inconnue : " + cmd);
            }
            catch (System.Exception e) { sb.AppendLine("EXCEPTION " + e.GetType().Name + " : " + e.Message); }
            Application.logMessageReceived -= grab;
            sb.AppendLine("version " + PlayerSettings.bundleVersion + ", build iOS " + PlayerSettings.iOS.buildNumber + ", code Android " + PlayerSettings.Android.bundleVersionCode
                + ", plateforme active " + EditorUserBuildSettings.activeBuildTarget + ", scènes " + EditorBuildSettings.scenes.Length);
            File.WriteAllText(Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Temp", "Autopilot", "editor_done.txt"), sb.ToString());
        }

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
            if (File.Exists(EditorFile) && !EditorApplication.isCompiling && !EditorApplication.isUpdating) { RunEditorCommand(); return; }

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
