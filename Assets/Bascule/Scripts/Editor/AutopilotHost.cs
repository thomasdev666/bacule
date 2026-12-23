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
        /// Commande d'éditeur déposée dans <c>Temp/Autopilot/editor.txt</c> (ligne 1 : « configure », « android », « ios », « cle », « essaiaab », « playaab », ou « buildios » suivi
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
                else if (cmd == "android")
                    // À part du build : le code d'éditeur propre à Android (AndroidAdsPost, identifiant AdMob) n'existe
                    // qu'une fois les scripts recompilés pour cette plateforme.
                    sb.AppendLine("passage sur Android : " + EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android));
                else if (cmd == "ios")
                    sb.AppendLine("passage sur iOS : " + EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.iOS, BuildTarget.iOS));
                else if (cmd == "essaiaab" && lines.Length > 1) TrialBundle(lines[1].Trim(), sb);
                else if (cmd == "playaab")
                {
                    // Le vrai fichier Google Play, signé avec la clé dont Thomas a tapé les mots de passe (jamais écrits ici).
                    if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android) sb.AppendLine("Unity n'est pas sur Android : commande « android » d'abord");
                    else
                    {
                        DeviceBuilds.Quiet = true;
                        try { DeviceBuilds.BuildPlayBundle(); } finally { DeviceBuilds.Quiet = false; }
                    }
                }
                else if (cmd == "cle" && lines.Length > 2)
                {
                    // Choisit la clé d'envoi Google Play ; les mots de passe se tapent à la main dans Unity.
                    PlayerSettings.Android.useCustomKeystore = true;
                    PlayerSettings.Android.keystoreName = lines[1].Trim();
                    PlayerSettings.Android.keyaliasName = lines[2].Trim();
                    AssetDatabase.SaveAssets();
                    SettingsService.OpenProjectSettings("Project/Player");
                    sb.AppendLine("clé choisie : " + PlayerSettings.Android.keystoreName + " / " + PlayerSettings.Android.keyaliasName);
                }
                else sb.AppendLine("commande inconnue : " + cmd);
            }
            catch (System.Exception e) { sb.AppendLine("EXCEPTION " + e.GetType().Name + " : " + e.Message); }
            Application.logMessageReceived -= grab;
            sb.AppendLine("version " + PlayerSettings.bundleVersion + ", build iOS " + PlayerSettings.iOS.buildNumber + ", code Android " + PlayerSettings.Android.bundleVersionCode
                + ", plateforme active " + EditorUserBuildSettings.activeBuildTarget + ", scènes " + EditorBuildSettings.scenes.Length);
            File.WriteAllText(Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Temp", "Autopilot", "editor_done.txt"), sb.ToString());
        }

        /// <summary>
        /// Fichier .aab d'essai, signé avec la clé de débogage : dit si le build Android passe, sans la clé d'envoi ni
        /// changer le numéro de version. Google Play le refuse : le vrai se fait par le menu Bascule.
        /// </summary>
        static void TrialBundle(string path, System.Text.StringBuilder sb)
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android) { sb.AppendLine("Unity n'est pas sur Android : commande « android » d'abord"); return; }
            bool custom = PlayerSettings.Android.useCustomKeystore, bundle = EditorUserBuildSettings.buildAppBundle;
            BasculeSetup.ConfigureMenuSilent();
            try
            {
                PlayerSettings.Android.useCustomKeystore = false;
                EditorUserBuildSettings.buildAppBundle = true;
                EditorUserBuildSettings.development = false;
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = System.Array.ConvertAll(EditorBuildSettings.scenes, x => x.path), locationPathName = path, target = BuildTarget.Android,
                });
                sb.AppendLine("essai aab : " + report.summary.result + ", " + report.summary.totalErrors + " erreur(s), "
                    + Mathf.RoundToInt((float)report.summary.totalTime.TotalSeconds) + " s, " + (report.summary.totalSize >> 20) + " Mo");
            }
            finally { PlayerSettings.Android.useCustomKeystore = custom; EditorUserBuildSettings.buildAppBundle = bundle; }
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
