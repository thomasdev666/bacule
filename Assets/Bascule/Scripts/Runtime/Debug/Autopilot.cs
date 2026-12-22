#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Bascule
{
    /// <summary>
    /// Pilote d'essais (éditeur seulement, jamais dans le jeu publié). Lancé par <c>Bascule.EditorTools.AutopilotHost</c> :
    /// il lit un scénario (une action par ligne), joue le jeu tout seul, prend des captures et écrit un journal
    /// (erreurs de la Console, à-coups de plus de 50 ms) dans un dossier de sortie, puis quitte le mode Play.
    ///
    /// Actions : <c>wait s</c>, <c>shot nom</c>, <c>burst nom n intervalle</c>, <c>call Méthode [argument]</c> (méthode
    /// publique de GameApp), <c>tap NomOuTexte [n°]</c> (bouton visible), <c>tapat x y</c> (fractions de l'écran, vrai toucher
    /// de l'interface), <c>drop x</c> (lâche un poids à cette fraction de largeur), <c>drops n</c>, <c>mark titre</c>,
    /// <c>tree</c> (liste des boutons visibles), <c>clip Chemin</c> (dessins qui échappent au masque d'une liste), <c>fps s</c>, <c>timescale v</c>, <c>eval Chemin</c> (lit une valeur depuis
    /// GameApp, ex. « Profile.coins »), <c>set Chemin valeur</c> (la change), <c>invoke Chemin.Méthode</c> (méthode sans
    /// argument, même privée, ex. « Session.BeginLose »), <c>film nom intervalle</c> / <c>film stop</c> (captures en continu).
    /// </summary>
    public sealed class Autopilot : MonoBehaviour
    {
        public const string SessionKey = "Bascule.Autopilot.Run";

        string _out, _mark = "début";
        StringBuilder _log = new StringBuilder();
        float _start;
        int _errors;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            string spec = UnityEditor.SessionState.GetString(SessionKey, "");
            if (string.IsNullOrEmpty(spec)) return;
            UnityEditor.SessionState.EraseString(SessionKey);
            var parts = spec.Split('|');
            var go = new GameObject("Autopilot");
            DontDestroyOnLoad(go);
            var a = go.AddComponent<Autopilot>();
            a._out = parts[1];
            a.StartCoroutine(a.Run(parts[0]));
        }

        void Awake()
        {
            Application.runInBackground = true;
            Application.logMessageReceived += OnLog;
            _start = Time.realtimeSinceStartup;
        }

        void OnDestroy() => Application.logMessageReceived -= OnLog;

        void Note(string s)
        {
            string line = (Time.realtimeSinceStartup - _start).ToString("0.00", CultureInfo.InvariantCulture) + "s  " + s;
            _log.AppendLine(line);
            Flush();
        }

        void Flush()
        {
            try { File.WriteAllText(Path.Combine(_out, "journal.txt"), _log.ToString()); } catch { }
        }

        void OnLog(string msg, string stack, LogType type)
        {
            if (type == LogType.Log) return;
            if (type != LogType.Warning) _errors++;
            string first = stack == null ? "" : stack.Split('\n')[0];
            Note("[" + type + "] (" + _mark + ") " + msg.Split('\n')[0] + (first.Length > 0 ? "  @ " + first : ""));
        }

        float _worst;
        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (Time.frameCount > 30 && dt > 0.05f) Note("à-coup " + Mathf.RoundToInt(dt * 1000) + " ms (" + _mark + ")");
            if (dt > _worst) _worst = dt;
        }

        IEnumerator Run(string scenario)
        {
            Directory.CreateDirectory(_out);
            Note("scénario " + scenario + ", écran " + Screen.width + "×" + Screen.height);
            float t0 = Time.realtimeSinceStartup;
            while (GameApp.Instance == null && Time.realtimeSinceStartup - t0 < 20f) yield return null;
            string[] lines;
            try { lines = File.ReadAllLines(scenario); }
            catch (Exception e) { Note("scénario illisible : " + e.Message); Finish(); yield break; }

            foreach (var raw in lines)
            {
                string line = raw.Trim();
                if (line.Length == 0 || line.StartsWith("#")) continue;
                int sp = line.IndexOf(' ');
                string cmd = sp < 0 ? line : line.Substring(0, sp);
                string arg = sp < 0 ? "" : line.Substring(sp + 1).Trim();
                IEnumerator step = null;
                try { step = Step(cmd, arg); }
                catch (Exception e) { Note("ÉCHEC " + line + " : " + e.Message); }
                if (step == null) continue;
                while (true)
                {
                    object cur;
                    try { if (!step.MoveNext()) break; cur = step.Current; }
                    catch (Exception e) { Note("ÉCHEC " + line + " : " + e.GetType().Name + " " + e.Message); break; }
                    yield return cur;
                }
            }
            Note("fin : " + _errors + " erreur(s), pire image " + Mathf.RoundToInt(_worst * 1000) + " ms");
            Finish();
        }

        void Finish()
        {
            Flush();
            try { File.WriteAllText(Path.Combine(_out, "done.txt"), _errors.ToString()); } catch { }
            UnityEditor.EditorApplication.isPlaying = false;
        }

        IEnumerator Step(string cmd, string arg)
        {
            var inv = CultureInfo.InvariantCulture;
            string[] a = arg.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            switch (cmd)
            {
                case "mark": _mark = arg; Note("== " + arg); return null;
                case "wait": return Wait(float.Parse(a[0], inv));
                case "shot": return Shot(arg);
                case "burst": return Burst(a[0], int.Parse(a[1]), float.Parse(a[2], inv));
                case "call": Call(a.Length > 0 ? a[0] : "", a.Length > 1 ? arg.Substring(a[0].Length).Trim() : null); return null;
                case "eval": Note(arg + " = " + Eval(arg)); return null;
                case "set": Note("réglé " + a[0] + " = " + Set(a[0], a[1])); return null;
                case "tap": return Tap(arg);
                case "tapat": return TapAt(float.Parse(a[0], inv), float.Parse(a[1], inv));
                case "drop": return Drop(float.Parse(a[0], inv));
                case "drops": return Drops(int.Parse(a[0]));
                case "tree": Tree(); return null;
                case "clip": Clip(arg); return null;
                case "invoke": Note("appel " + arg + " : " + Invoke(arg)); return null;
                case "film": if (a.Length > 0 && a[0] == "stop") { _film = null; Note("film arrêté"); } else { _film = a[0]; StartCoroutine(Film(a[0], float.Parse(a[1], inv))); } return null;
                case "fps": return Fps(float.Parse(a[0], inv));
                case "timescale": Time.timeScale = float.Parse(a[0], inv); return null;
                default: Note("action inconnue : " + cmd); return null;
            }
        }

        static IEnumerator Wait(float s)
        {
            float end = Time.realtimeSinceStartup + s;
            while (Time.realtimeSinceStartup < end) yield return null;
        }

        IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            // Le module ScreenCapture n'est pas activé dans le projet : on relit l'image affichée à la fin de l'image.
            var full = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
            full.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0);
            full.Apply();
            int w = Mathf.Min(540, full.width), h = Mathf.RoundToInt(full.height * (w / (float)full.width));
            var rt = RenderTexture.GetTemporary(w, h, 0);
            Graphics.Blit(full, rt);
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var small = new Texture2D(w, h, TextureFormat.RGB24, false);
            small.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            small.Apply();
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            File.WriteAllBytes(Path.Combine(_out, name + ".png"), small.EncodeToPNG());
            Destroy(full); Destroy(small);
            Note("capture " + name);
        }

        IEnumerator Burst(string name, int n, float every)
        {
            for (int i = 0; i < n; i++)
            {
                var s = Shot(name + "_" + i.ToString("00"));
                while (s.MoveNext()) yield return s.Current;
                var w = Wait(every);
                while (w.MoveNext()) yield return w.Current;
            }
        }

        void Call(string method, string argText)
        {
            var app = GameApp.Instance;
            foreach (var m in typeof(GameApp).GetMethods(BindingFlags.Instance | BindingFlags.Public))
            {
                if (m.Name != method) continue;
                var ps = m.GetParameters();
                int needed = 0;
                foreach (var p in ps) if (!p.IsOptional) needed++;
                int given = argText == null ? 0 : 1;
                if (given < needed || given > ps.Length) continue;
                var args = new object[ps.Length];
                for (int i = 0; i < ps.Length; i++)
                {
                    if (i == 0 && given == 1) args[0] = Convert(argText, ps[0].ParameterType);
                    else args[i] = ps[i].IsOptional ? ps[i].DefaultValue : null;
                }
                m.Invoke(app, args);
                Note("appel " + method + (argText != null ? "(" + argText + ")" : "()"));
                return;
            }
            Note("méthode introuvable : " + method);
        }

        static object Convert(string s, Type t)
        {
            if (t == typeof(string)) return s;
            if (t.IsEnum) return Enum.Parse(t, s, true);
            if (t == typeof(int)) return int.Parse(s, CultureInfo.InvariantCulture);
            if (t == typeof(bool)) return bool.Parse(s);
            if (t == typeof(float)) return float.Parse(s, CultureInfo.InvariantCulture);
            if (t == typeof(double)) return double.Parse(s, CultureInfo.InvariantCulture);
            if (t == typeof(long)) return long.Parse(s, CultureInfo.InvariantCulture);
            throw new ArgumentException("argument non géré : " + t.Name);
        }

        /// <summary>Lit une propriété ou un champ, chemin à points depuis GameApp (ex. « Profile.coins »).</summary>
        static string Eval(string path)
        {
            object cur = GameApp.Instance;
            foreach (var part in path.Split('.'))
            {
                if (cur == null) return "null";
                var t = cur.GetType();
                const BindingFlags f = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
                var p = t.GetProperty(part, f);
                if (p != null) { cur = p.GetValue(cur); continue; }
                var fi = t.GetField(part, f);
                if (fi != null) { cur = fi.GetValue(cur); continue; }
                return "(introuvable : " + part + ")";
            }
            return cur == null ? "null" : cur.ToString();
        }

        /// <summary>Change un champ du profil de test (chemin à points depuis GameApp, ex. « Profile.wheel.lastFree »).</summary>
        static string Set(string path, string value)
        {
            int dot = path.LastIndexOf('.');
            object owner = GameApp.Instance;
            if (dot > 0)
            {
                const BindingFlags f0 = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
                foreach (var part in path.Substring(0, dot).Split('.'))
                {
                    var t0 = owner.GetType();
                    var p0 = t0.GetProperty(part, f0);
                    owner = p0 != null ? p0.GetValue(owner) : t0.GetField(part, f0)?.GetValue(owner);
                    if (owner == null) return "(introuvable : " + part + ")";
                }
            }
            string last = path.Substring(dot + 1);
            const BindingFlags f = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            var fi = owner.GetType().GetField(last, f);
            if (fi != null) { fi.SetValue(owner, Convert(value, fi.FieldType)); return value; }
            var p = owner.GetType().GetProperty(last, f);
            if (p != null && p.CanWrite) { p.SetValue(owner, Convert(value, p.PropertyType)); return value; }
            return "(introuvable : " + last + ")";
        }

        /// <summary>Appelle une méthode sans argument, même privée, par un chemin depuis GameApp (ex. « Session.BeginLose »).</summary>
        static string Invoke(string path)
        {
            int dot = path.LastIndexOf('.');
            object owner = GameApp.Instance;
            const BindingFlags f = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            if (dot > 0)
                foreach (var part in path.Substring(0, dot).Split('.'))
                {
                    var t0 = owner.GetType();
                    var p0 = t0.GetProperty(part, f);
                    owner = p0 != null ? p0.GetValue(owner) : t0.GetField(part, f)?.GetValue(owner);
                    if (owner == null) return "introuvable : " + part;
                }
            var m = owner.GetType().GetMethod(path.Substring(dot + 1), f, null, Type.EmptyTypes, null);
            if (m == null) return "méthode introuvable";
            m.Invoke(owner, null);
            return "fait";
        }

        static List<Button> VisibleButtons()
        {
            var list = new List<Button>();
            foreach (var b in FindObjectsByType<Button>(FindObjectsSortMode.InstanceID))
            {
                if (!b.isActiveAndEnabled || !b.interactable) continue;
                var cg = b.GetComponentInParent<CanvasGroup>();
                if (cg != null && (cg.alpha < 0.05f || !cg.interactable)) continue;
                list.Add(b);
            }
            return list;
        }

        static string LabelOf(Component c)
        {
            var t = c.GetComponentInChildren<Text>();
            return t == null ? "" : t.text.Replace("\n", " ");
        }

        static string PathOf(Transform t)
        {
            var sb = new StringBuilder(t.name);
            for (var p = t.parent; p != null; p = p.parent) sb.Insert(0, p.name + "/");
            return sb.ToString();
        }

        IEnumerator Tap(string arg)
        {
            int pick = 0;
            int sp = arg.LastIndexOf(' ');
            if (sp > 0 && int.TryParse(arg.Substring(sp + 1), out int n)) { pick = n; arg = arg.Substring(0, sp); }
            var found = new List<Button>();
            foreach (var b in VisibleButtons())
                if (b.name == arg || PathOf(b.transform).EndsWith("/" + arg) || LabelOf(b).IndexOf(arg, StringComparison.OrdinalIgnoreCase) >= 0)
                    found.Add(b);
            if (found.Count == 0) { Note("bouton introuvable : " + arg); yield break; }
            var btn = found[Mathf.Clamp(pick, 0, found.Count - 1)];
            Note("touche " + PathOf(btn.transform) + " « " + LabelOf(btn) + " »" + (found.Count > 1 ? " (" + found.Count + " candidats)" : ""));
            var es = EventSystem.current;
            var data = new PointerEventData(es) { position = RectTransformUtility.WorldToScreenPoint(null, btn.transform.position) };
            ExecuteEvents.Execute(btn.gameObject, data, ExecuteEvents.pointerDownHandler);
            yield return null;
            ExecuteEvents.Execute(btn.gameObject, data, ExecuteEvents.pointerUpHandler);
            ExecuteEvents.Execute(btn.gameObject, data, ExecuteEvents.pointerClickHandler);
        }

        IEnumerator TapAt(float fx, float fy)
        {
            var es = EventSystem.current;
            var pos = new Vector2(fx * Screen.width, fy * Screen.height);
            var data = new PointerEventData(es) { position = pos };
            var hits = new List<RaycastResult>();
            es.RaycastAll(data, hits);
            if (hits.Count == 0) { Note("rien sous " + fx + "," + fy); yield break; }
            var go = hits[0].gameObject;
            data.pointerCurrentRaycast = hits[0];
            data.pointerPressRaycast = hits[0];
            var down = ExecuteEvents.ExecuteHierarchy(go, data, ExecuteEvents.pointerDownHandler);
            yield return null;
            var target = ExecuteEvents.GetEventHandler<IPointerClickHandler>(go);
            ExecuteEvents.ExecuteHierarchy(down ?? go, data, ExecuteEvents.pointerUpHandler);
            if (target != null) ExecuteEvents.Execute(target, data, ExecuteEvents.pointerClickHandler);
            Note("toucher à " + fx + "," + fy + " → " + PathOf(go.transform) + (target != null ? " (clic : " + target.name + ")" : " (rien de cliquable)"));
        }

        IEnumerator Drop(float fx)
        {
            // Appui et lâcher tenus sur quelques images : si le poids suivant n'était pas encore prêt à l'image près,
            // un geste d'une seule image était perdu.
            var pos = new Vector2(fx * Screen.width, 0.62f * Screen.height);
            PointerInput.FakeActive = true;
            PointerInput.FakePos = pos;
            PointerInput.FakePressed = true; PointerInput.FakeHeld = true; PointerInput.FakeReleased = false;
            for (int i = 0; i < 3; i++) yield return null;
            PointerInput.FakePressed = false;
            var w = Wait(0.3f);
            while (w.MoveNext()) yield return w.Current;
            PointerInput.FakeHeld = false; PointerInput.FakeReleased = true;
            for (int i = 0; i < 3; i++) yield return null;
            PointerInput.FakeReleased = false;
            yield return null;
            PointerInput.FakeActive = false;
        }
        /// <summary>Lâche n poids à des places qui alternent (pour faire avancer une partie sans viser).</summary>
        IEnumerator Drops(int n)
        {
            float[] xs = { 0.5f, 0.42f, 0.58f, 0.36f, 0.64f, 0.5f, 0.46f, 0.54f };
            for (int i = 0; i < n; i++)
            {
                var d = Drop(xs[i % xs.Length]);
                while (d.MoveNext()) yield return d.Current;
                var w = Wait(0.9f);
                while (w.MoveNext()) yield return w.Current;
            }
        }

        string _film;

        /// <summary>Captures régulières en tâche de fond (« film nom intervalle », « film stop »), pendant les autres actions.</summary>
        IEnumerator Film(string name, float every)
        {
            int i = 0;
            while (_film == name && i < 400)
            {
                var s = Shot(name + "_" + i.ToString("000"));
                while (s.MoveNext()) yield return s.Current;
                i++;
                var w = Wait(every);
                while (w.MoveNext()) yield return w.Current;
            }
        }

        void Tree()
        {
            var sb = new StringBuilder();
            foreach (var b in VisibleButtons()) sb.AppendLine(PathOf(b.transform) + "  « " + LabelOf(b) + " »");
            File.AppendAllText(Path.Combine(_out, "boutons.txt"), "== " + _mark + "\n" + sb + "\n");
            Note("liste des boutons écrite (" + _mark + ")");
        }

        /// <summary>
        /// Liste, sous un élément (chemin depuis GameApp, ex. « _season._col »), les dessins qui échappent au masque
        /// d'une liste : pas de découpe, pas de fondu, ou posés dans un sous-canvas. Écrit <c>clip.txt</c>.
        /// </summary>
        void Clip(string path)
        {
            object cur = GameApp.Instance;
            const BindingFlags f = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            foreach (var part in path.Split('.'))
            {
                var t = cur.GetType();
                var p = t.GetProperty(part, f);
                cur = p != null ? p.GetValue(cur) : t.GetField(part, f)?.GetValue(cur);
                if (cur == null) { Note("clip : introuvable " + part); return; }
            }
            var root = ((Component)cur).transform;
            var sb = new StringBuilder();
            int total = 0, odd = 0;
            foreach (var g in root.GetComponentsInChildren<Graphic>(false))
            {
                total++;
                var cr = g.canvasRenderer;
                int canvases = 0;
                for (var t = g.transform; t != null && t != root; t = t.parent) if (t.GetComponent<Canvas>() != null) canvases++;
                bool soft = cr.clippingSoftness.y > 0.5f;
                if (cr.hasRectClipping && soft && canvases == 0) continue;
                odd++;
                string rel = g.name;
                for (var t = g.transform.parent; t != null && t != root; t = t.parent) rel = t.name + "/" + rel;
                sb.AppendLine(rel + "  découpe=" + cr.hasRectClipping + " fondu=" + cr.clippingSoftness + " sous-canvas=" + canvases
                    + " matériau=" + (g.materialForRendering != null ? g.materialForRendering.shader.name : "?") + " masquable=" + ((g as MaskableGraphic)?.maskable.ToString() ?? "non"));
            }
            File.AppendAllText(Path.Combine(_out, "clip.txt"), "== " + _mark + " : " + odd + " sur " + total + "\n" + sb + "\n");
            Note("clip " + path + " : " + odd + " dessin(s) à part sur " + total);
        }

        IEnumerator Fps(float s)
        {
            int frames = 0; float worst = 0, end = Time.realtimeSinceStartup + s, t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup < end) { yield return null; frames++; worst = Mathf.Max(worst, Time.unscaledDeltaTime); }
            Note("images/s " + (frames / (Time.realtimeSinceStartup - t0)).ToString("0", CultureInfo.InvariantCulture) + ", pire image " + Mathf.RoundToInt(worst * 1000) + " ms");
        }
    }
}
#endif
