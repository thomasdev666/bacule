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
    /// <c>doigt pose x y</c> / <c>doigt va x y durée</c> / <c>doigt leve</c> (un doigt simulé, pour les gestes),
    /// <c>scroll Chemin v</c> (place une liste : 1 = haut, 0 = bas), <c>tree</c> (liste des boutons visibles), <c>clip Chemin</c> (dessins qui échappent au masque d'une liste), <c>fps s</c>, <c>bot s</c> (joue une partie en équilibrant), <c>fpsscroll Chemin s</c> (fait défiler une liste en mesurant), <c>mem</c> (mémoire), <c>tapall ouverture</c> (touche chaque bouton de l'écran, un par un), <c>back</c> (touche retour), <c>texts</c> (textes qui dépassent, clés brutes), <c>chests n</c> / <c>surprises n</c> (tirages), <c>timescale v</c>, <c>eval Chemin</c> (lit une valeur depuis
    /// GameApp, ex. « Profile.coins »), <c>set Chemin valeur</c> (la change), <c>invoke Chemin.Méthode</c> (méthode sans
    /// argument, même privée, ex. « Session.BeginLose »), <c>film nom intervalle</c> / <c>film stop</c> (captures en continu).
    /// </summary>
    public sealed class Autopilot : MonoBehaviour
    {
        public const string SessionKey = "Bascule.Autopilot.Run";

        string _out, _mark = "début";
        StringBuilder _log = new StringBuilder();
        float _start;
        int _errors, _gcSeen;

        static string _spec = "";

        /// <summary>
        /// Un scénario est en train d'être joué. GameApp s'en sert pour couper le jeu des classements en ligne : les
        /// parties d'essai (scores, pseudo, points de ligue, statistiques) ne doivent rien écrire chez les vrais joueurs.
        /// </summary>
        public static bool Active => _spec.Length > 0;

        /// <summary>Scénario dont le nom contient « _reseau » : le duel garde son vrai réseau (essai du code entre amis).</summary>
        public static bool RealNetwork => _spec.Contains("_reseau");

        // Lu avant la création de GameApp (qui choisit alors ses services), effacé pour ne valoir qu'une fois.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ReadRequest()
        {
            _spec = UnityEditor.SessionState.GetString(SessionKey, "");
            UnityEditor.SessionState.EraseString(SessionKey);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            string spec = _spec;
            if (string.IsNullOrEmpty(spec)) return;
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
            // Un ramassage de mémoire pendant l'image : c'est lui qui bloque (à dire dans le journal).
            int gc = GC.CollectionCount(0);
            if (Time.frameCount > 30 && dt > 0.05f) Note("à-coup " + Mathf.RoundToInt(dt * 1000) + " ms (" + _mark + ")" + (gc != _gcSeen ? " [mémoire ramassée ×" + (gc - _gcSeen) + "]" : "")
                + (ArtCache.DrawnOnTheSpot.Length > 0 ? " [dessiné sur place : " + ArtCache.DrawnOnTheSpot + "]" : ""));
            ArtCache.DrawnOnTheSpot = "";
            _gcSeen = gc;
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
                // Arrêt demandé de l'extérieur (scénario coincé) : un fichier « stop.txt » dans le dossier de sortie.
                if (File.Exists(Path.Combine(_out, "stop.txt"))) { Note("arrêt demandé"); break; }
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
                case "grand": return Shot(arg, true); // pleine résolution (images des stores)
                case "burst": return Burst(a[0], int.Parse(a[1]), float.Parse(a[2], inv));
                case "call": Call(a.Length > 0 ? a[0] : "", a.Length > 1 ? arg.Substring(a[0].Length).Trim() : null); return null;
                case "eval": Note(arg + " = " + Eval(arg)); return null;
                case "set": Note("réglé " + a[0] + " = " + Set(a[0], a[1])); return null;
                case "tap": return Tap(arg);
                case "doigt": return Finger(a[0], a.Length > 2 ? float.Parse(a[1], inv) : 0f, a.Length > 2 ? float.Parse(a[2], inv) : 0f, a.Length > 3 ? float.Parse(a[3], inv) : 0.2f);
                case "tapat": return TapAt(float.Parse(a[0], inv), float.Parse(a[1], inv));
                case "drop": return Drop(float.Parse(a[0], inv));
                case "drops": return Drops(int.Parse(a[0]));
                case "scroll": ScrollTo(a[0], float.Parse(a[1], inv)); return null;
                case "tree": Tree(); return null;
                case "clip": Clip(arg); return null;
                case "bot": return Bot(float.Parse(a[0], inv));
                case "fpsscroll": return FpsScroll(a[0], float.Parse(a[1], inv));
                case "mem": Mem(); return null;
                case "ghostduel": GhostDuel(float.Parse(a[0], inv), a.Length > 1 ? a[1] : null); return null;
                case "fiche": PlayerCardShown(int.Parse(a[0], inv), int.Parse(a[1], inv)); return null;
                case "texts": ScanTexts(arg.Length > 0 ? arg : _mark); return null;
                case "tapall": return TapAll(arg);
                case "back": BackRequested = true; Note("touche retour"); return null;
                case "chests": Chests(int.Parse(a[0])); return null;
                case "surprises": Surprises(int.Parse(a[0])); return null;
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

        IEnumerator Shot(string name, bool fullSize = false)
        {
            yield return new WaitForEndOfFrame();
            // Le module ScreenCapture n'est pas activé dans le projet : on relit l'image affichée à la fin de l'image.
            var full = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
            full.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0);
            full.Apply();
            int w = fullSize ? full.width : Mathf.Min(540, full.width), h = Mathf.RoundToInt(full.height * (w / (float)full.width));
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

        /// <summary>« fiche niveau emote » : donne au profil ouvert la fiche publique d'un joueur (mon Basile), comme en ligne.</summary>
        void PlayerCardShown(int level, int emote)
        {
            var app = GameApp.Instance;
            const BindingFlags any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            var menu = (Bascule.UI.PlayerMenuScreen)typeof(GameApp).GetField("_playerMenu", any).GetValue(app);
            var code = (string)typeof(GameApp).GetProperty("MyAvatarCode", any).GetValue(app);
            menu.SetCard(string.IsNullOrEmpty(code) ? null : Bascule.Core.AvatarCatalog.HeadOf(0, code), level, emote, new Bascule.Core.DuelRecord(24, 3, 15));
            Note("fiche montrée : niveau " + level + ", emote " + emote);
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
                // « call Méthode » sans argument sur une méthode qui attend un texte : texte vide (ex. DebugStoreVersion).
                if (argText == null && needed == 1 && ps[0].ParameterType == typeof(string)) argText = "";
                // Plusieurs arguments séparés par « ; » (ex. « call ShowPlayerProfile abc;Zoé;12;3;4200 »).
                if (argText != null && argText.Contains(";") && ps.Length > 1)
                {
                    var parts = argText.Split(';');
                    if (parts.Length < needed || parts.Length > ps.Length) continue;
                    var many = new object[ps.Length];
                    for (int i = 0; i < ps.Length; i++)
                        many[i] = i < parts.Length ? Convert(parts[i].Trim(), ps[i].ParameterType) : ps[i].DefaultValue;
                    m.Invoke(app, many);
                    Note("appel " + method + "(" + argText + ")");
                    return;
                }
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

        // Un doigt simulé, en trois temps, pour les gestes (retour par le bord, onglets balayés) : il nourrit PointerInput
        // (jeu et SwipeNav) et envoie aussi les événements de l'interface, clic compris si le doigt est relevé sur le
        // bouton où il s'est posé (c'est ce que ferait Unity : on voit ainsi un « clic fantôme »).
        // Le glissement (début, suite, fin) va à l'élément qui l'attend sous le doigt : notifications à chasser, listes.
        GameObject _fingerDown; GameObject _fingerClick; GameObject _fingerDrag; bool _fingerDragging; PointerEventData _fingerData;

        void DragTo(Vector2 pos)
        {
            if (_fingerData == null) return;
            _fingerData.delta = pos - _fingerData.position;
            _fingerData.position = pos;
            if (_fingerDrag == null) return;
            if (!_fingerDragging)
            {
                if ((pos - _fingerData.pressPosition).magnitude < EventSystem.current.pixelDragThreshold) return;
                _fingerDragging = true; _fingerData.dragging = true; _fingerData.pointerDrag = _fingerDrag;
                ExecuteEvents.Execute(_fingerDrag, _fingerData, ExecuteEvents.beginDragHandler);
            }
            ExecuteEvents.Execute(_fingerDrag, _fingerData, ExecuteEvents.dragHandler);
        }

        static GameObject TopHit(Vector2 pos, PointerEventData data)
        {
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(data, hits);
            if (hits.Count == 0) return null;
            data.pointerCurrentRaycast = hits[0];
            return hits[0].gameObject;
        }

        IEnumerator Finger(string what, float fx, float fy, float seconds)
        {
            var pos = new Vector2(fx * Screen.width, fy * Screen.height);
            if (what == "pose")
            {
                _fingerData = new PointerEventData(EventSystem.current) { position = pos, pressPosition = pos };
                var go = TopHit(pos, _fingerData);
                _fingerDown = go != null ? ExecuteEvents.ExecuteHierarchy(go, _fingerData, ExecuteEvents.pointerDownHandler) : null;
                _fingerClick = go != null ? ExecuteEvents.GetEventHandler<IPointerClickHandler>(go) : null;
                _fingerDrag = go != null ? ExecuteEvents.GetEventHandler<IDragHandler>(go) : null; _fingerDragging = false;
                PointerInput.FakeActive = true; PointerInput.FakePos = pos;
                PointerInput.FakePressed = true; PointerInput.FakeHeld = true; PointerInput.FakeReleased = false;
                yield return null;
                PointerInput.FakePressed = false;
                Note("doigt posé à " + fx + "," + fy + " sur " + (go != null ? PathOf(go.transform) : "rien"));
            }
            else if (what == "va")
            {
                var from = PointerInput.FakePos;
                for (float t = 0; t < seconds; t += Time.unscaledDeltaTime)
                {
                    PointerInput.FakePos = Vector2.Lerp(from, pos, t / seconds);
                    DragTo(PointerInput.FakePos);
                    yield return null;
                }
                PointerInput.FakePos = pos;
                DragTo(pos);
                yield return null;
            }
            else
            {
                PointerInput.FakeHeld = false; PointerInput.FakeReleased = true;
                var end = PointerInput.FakePos;
                string clicked = "aucun clic";
                if (_fingerData != null)
                {
                    _fingerData.position = end;
                    var go = TopHit(end, _fingerData);
                    if (_fingerDown != null) ExecuteEvents.Execute(_fingerDown, _fingerData, ExecuteEvents.pointerUpHandler);
                    var click = go != null ? ExecuteEvents.GetEventHandler<IPointerClickHandler>(go) : null;
                    if (click != null && click == _fingerClick)
                    {
                        ExecuteEvents.Execute(click, _fingerData, ExecuteEvents.pointerClickHandler);
                        clicked = "CLIC sur " + click.name;
                    }
                    if (_fingerDragging && _fingerDrag != null)
                    {
                        ExecuteEvents.Execute(_fingerDrag, _fingerData, ExecuteEvents.endDragHandler);
                        clicked += ", glissement fini sur " + _fingerDrag.name;
                    }
                }
                yield return null;
                PointerInput.FakeReleased = false;
                yield return null;
                PointerInput.FakeActive = false;
                _fingerDown = _fingerClick = _fingerDrag = null; _fingerDragging = false; _fingerData = null;
                Note("doigt levé : " + clicked);
            }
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

        /// <summary>
        /// Joue une partie « correctement » pendant au plus s secondes (ou jusqu'à la défaite) : le poids tenu va sur un
        /// poids pareil s'il y en a un (fusion), sinon du côté qui rééquilibre la planche. Pour des parties longues.
        /// </summary>
        IEnumerator Bot(float seconds)
        {
            var session = GameApp.Instance.Session;
            var cam = Camera.main != null ? Camera.main : FindFirstObjectByType<Camera>();
            float end = Time.realtimeSinceStartup + seconds;
            int n = 0;
            while (Time.realtimeSinceStartup < end && session.HasRun && session.Current != GameSession.State.Losing && session.Current != GameSession.State.Over)
            {
                if (session.Paused) { Note("bot : partie en pause, j'arrête"); break; }
                if (session.Current != GameSession.State.Aiming) { yield return null; continue; }
                int held = session.HeldValue;
                float torque = 0f, same = 9f;
                foreach (var w in FindObjectsByType<WeightBody>(FindObjectsSortMode.None))
                {
                    if (!w.Landed || w.Merging) continue;
                    float sx = cam.WorldToViewportPoint(w.transform.position).x - 0.5f;
                    if (Mathf.Abs(sx) > 0.45f) continue;
                    torque += w.Value * sx;
                    if (w.Value == held && Mathf.Abs(sx) < Mathf.Abs(same)) same = sx;
                }
                float x = same < 8f ? same : -torque / Mathf.Max(1, held);
                x = Mathf.Clamp(x, -0.3f, 0.3f);
                var d = Drop(0.5f + x);
                while (d.MoveNext()) yield return d.Current;
                n++;
                var w2 = Wait(0.55f);
                while (w2.MoveNext()) yield return w2.Current;
            }
            Note("bot : " + n + " poids posés, score " + session.Score + ", " + session.RunTime.ToString("0", CultureInfo.InvariantCulture) + " s de partie, état " + session.Current);
        }

        /// <summary>Fait défiler une liste (ScrollRect, chemin depuis GameApp) du haut en bas en s secondes et mesure les images.</summary>
        /// <summary>« scroll Chemin v » : place la liste qui contient cet objet à la hauteur v (1 = haut, 0 = bas).</summary>
        void ScrollTo(string path, float v)
        {
            object cur = GameApp.Instance;
            const BindingFlags f = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            foreach (var part in path.Split('.'))
            {
                var t = cur.GetType();
                var p = t.GetProperty(part, f);
                cur = p != null ? p.GetValue(cur) : t.GetField(part, f)?.GetValue(cur);
                if (cur == null) { Note("scroll : introuvable " + part); return; }
            }
            var scroll = cur as ScrollRect ?? ((Component)cur).GetComponentInParent<ScrollRect>();
            if (scroll == null) { Note("scroll : pas de liste à " + path); return; }
            scroll.verticalNormalizedPosition = v;
            Note("liste " + path + " placée à " + v);
        }

        IEnumerator FpsScroll(string path, float s)
        {
            object cur = GameApp.Instance;
            const BindingFlags f = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            foreach (var part in path.Split('.'))
            {
                var t = cur.GetType();
                var p = t.GetProperty(part, f);
                cur = p != null ? p.GetValue(cur) : t.GetField(part, f)?.GetValue(cur);
                if (cur == null) { Note("fpsscroll : introuvable " + part); yield break; }
            }
            var scroll = cur as ScrollRect ?? ((Component)cur).GetComponentInParent<ScrollRect>();
            if (scroll == null) { Note("fpsscroll : pas de liste à " + path); yield break; }
            int frames = 0, jolts = 0; float worst = 0, t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < s)
            {
                scroll.verticalNormalizedPosition = 1f - Mathf.PingPong((Time.realtimeSinceStartup - t0) / s * 2f, 1f);
                yield return null;
                frames++;
                float dt = Time.unscaledDeltaTime;
                if (dt > 0.05f) jolts++;
                worst = Mathf.Max(worst, dt);
            }
            Note("défilement " + path + " : images/s " + (frames / s).ToString("0", CultureInfo.InvariantCulture) + ", pire image " + Mathf.RoundToInt(worst * 1000) + " ms, à-coups > 50 ms : " + jolts);
        }

        /// <summary>Mémoire utilisée (Mo) : total Unity, C#, textures chargées.</summary>
        void Mem()
        {
            long total = UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() >> 20;
            long mono = UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong() >> 20;
            int tex = Resources.FindObjectsOfTypeAll<Texture2D>().Length;
            int gos = FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;
            Note("mémoire (" + _mark + ") : total " + total + " Mo, C# " + mono + " Mo, textures " + tex + ", objets " + gos);
        }

        /// <summary>
        /// Ouvre n coffres sur le profil de test (vraie règle, Core.Chest.Roll) et relève la répartition des raretés,
        /// puis 4 000 coffres sur des profils neufs pour comparer aux chances affichées.
        /// </summary>
        void Chests(int n)
        {
            var p = GameApp.Instance.Profile;
            int[] tiers = new int[4]; int rare = 0, rareItem = 0, coins = 0;
            var sb = new StringBuilder();
            for (int i = 0; i < n; i++)
            {
                var loot = Bascule.Core.Chest.Roll(p, Bascule.Core.GameRng.RandomSeed());
                tiers[(int)loot.Tier]++;
                coins += loot.Coins;
                if (loot.Tier == Bascule.Core.Rarity.Rare) { rare++; if (loot.Item != null) rareItem++; }
                sb.Append(loot.Tier).Append(' ').Append(loot.Coins).Append(loot.Item != null ? " + " + loot.Item.Key : "").Append(loot.Head != null ? " + tête " + loot.Head.Id : "").Append(" ; ");
            }
            Note("coffres ×" + n + " : commun " + tiers[0] + ", rare " + tiers[1] + ", épique " + tiers[2] + ", légendaire " + tiers[3]
                + " ; rares avec objet " + rareItem + "/" + rare + " ; pièces " + coins + " ; affiché " + string.Join("/", Bascule.Core.Chest.TierOdds));
            Note("détail : " + sb);
            int[] big = new int[4]; int bigRare = 0, bigRareItem = 0; const int N = 4000;
            for (int i = 0; i < N; i++)
            {
                var q = new Bascule.Core.Profile { avatarSeason = 1, chestsOpened = 5 };
                var loot = Bascule.Core.Chest.Roll(q, Bascule.Core.GameRng.RandomSeed());
                big[(int)loot.Tier]++;
                if (loot.Tier == Bascule.Core.Rarity.Rare) { bigRare++; if (loot.Item != null) bigRareItem++; }
            }
            Note("coffres ×" + N + " (profils neufs) : " + (big[0] * 100f / N).ToString("0.0", CultureInfo.InvariantCulture) + " / " + (big[1] * 100f / N).ToString("0.0", CultureInfo.InvariantCulture)
                + " / " + (big[2] * 100f / N).ToString("0.0", CultureInfo.InvariantCulture) + " / " + (big[3] * 100f / N).ToString("0.0", CultureInfo.InvariantCulture)
                + " % ; rares avec objet " + (bigRareItem * 100f / Mathf.Max(1, bigRare)).ToString("0", CultureInfo.InvariantCulture) + " %");
        }

        /// <summary>n tirages de la machine à surprises sur le profil de test : lots, doublons, pièces reçues, chances affichées.</summary>
        void Surprises(int n)
        {
            var p = GameApp.Instance.Profile;
            var odds = Bascule.Core.SurpriseBox.Odds(p);
            float sum = 0, item = 0, plank = 0, coin = 0;
            foreach (var o in odds) { sum += o.Chance; if (o.Kind == Bascule.Core.PrizeKind.Coins) coin += o.Chance; else if (o.Kind == Bascule.Core.PrizeKind.Plank) plank += o.Chance; else item += o.Chance; }
            Note("machine : " + odds.Count + " lots, somme des chances " + sum.ToString("0.000", CultureInfo.InvariantCulture) + " (objets " + (item * 100).ToString("0.0", CultureInfo.InvariantCulture)
                + " %, planches " + (plank * 100).ToString("0.0", CultureInfo.InvariantCulture) + " %, pièces " + (coin * 100).ToString("0.0", CultureInfo.InvariantCulture) + " %)");
            var seen = new HashSet<string>(); int dup = 0, minCoins = int.MaxValue; var sb = new StringBuilder();
            for (int i = 0; i < n; i++)
            {
                if (p.coins < Bascule.Core.SurpriseBox.Price) p.coins += Bascule.Core.SurpriseBox.Price;
                var w = Bascule.Core.SurpriseBox.Open(p, Bascule.Core.GameRng.RandomSeed());
                if (w == null) { sb.Append("(rien) ; "); continue; }
                string key = w.Kind == Bascule.Core.PrizeKind.Coins ? "pièces " + w.Coins : w.Kind == Bascule.Core.PrizeKind.Plank ? "planche " + w.Plank.Id : w.Kind == Bascule.Core.PrizeKind.Item ? w.Item.Key : "tête " + w.Head.Id;
                if (w.Kind == Bascule.Core.PrizeKind.Coins) minCoins = Mathf.Min(minCoins, w.Coins);
                else if (!seen.Add(key)) dup++;
                sb.Append(key).Append(" ; ");
            }
            Note("machine ×" + n + " : doublons " + dup + ", plus petit lot de pièces " + (minCoins == int.MaxValue ? "aucun" : minCoins.ToString()) + " ; " + sb);
        }

        /// <summary>
        /// Lance un duel classé contre un fantôme fabriqué sur place (il lâche après s secondes), sans passer par le
        /// réseau : même chemin que le jeu quand personne n'attend (GameApp.StartGhostDuel).
        /// </summary>
        void GhostDuel(float seconds, string who = null)
        {
            var g = new Bascule.Core.GhostRecording { Seed = Bascule.Core.GameRng.RandomSeed() | 1u, Countdown = 3f };
            g.Who.Name = "Fantôme d'essai";
            if (who != null)
            {
                // « ghostduel secondes nom » : adversaire habillé (images de la fiche des stores).
                g.Who.Name = who;
                g.Who.Avatar = new Bascule.Core.AvatarState
                {
                    skin = 12, hair = (int)Bascule.Core.HairStyle.SpaceBuns, hairColor = 6, top = 64, topColor = 8, accessory = (int)Bascule.Core.Accessory.Cherries,
                }.Code;
            }
            uint end = (uint)(seconds * 1000f);
            for (uint t = 0; t <= end; t += 200)
            {
                float u = t / 1000f;
                var snap = new Bascule.Core.DuelSnapshot { TimeMs = t, Score = (int)(u * 14f), Angle = Mathf.Sin(u * 0.9f) * 6f, Danger = 0.25f + 0.2f * Mathf.Sin(u * 0.5f), HeldValue = 2, HeldX = Mathf.Sin(u * 1.7f) * 1.2f };
                int n = Mathf.Min(6, 1 + (int)(u / 4f));
                for (int k = 0; k < n; k++) snap.Weights.Add(new Bascule.Core.DuelWeight { Id = (ushort)(k + 1), Value = 2 << (k % 4), X = (k - n * 0.5f) * 0.55f, Y = 0.3f, Rotation = 0f });
                g.Snapshots.Add(snap);
            }
            g.FellMs = end; g.FellScore = (int)(seconds * 14f);
            g.EndMs = end + 1500; g.FinalScore = g.FellScore; g.SurvivedMs = end;
            var app = GameApp.Instance;
            bool usable = g.Usable(app.Tuning.duel, app.Tuning.league);
            var m = typeof(GameApp).GetMethod("StartGhostDuel", BindingFlags.Instance | BindingFlags.NonPublic);
            m.Invoke(app, new object[] { g });
            Note("duel contre un fantôme d'essai (" + seconds + " s, utilisable : " + usable + "), phase " + app.Duel.Current);
        }

        readonly HashSet<string> _textSeen = new HashSet<string>();

        /// <summary>
        /// Passe en revue les textes visibles : clé de texte brute (« av_… »), texte qui dépasse de sa zone ou qui est
        /// coupé, texte plus petit que Ui.MinFont. Écrit <c>textes.txt</c> (chaque défaut une seule fois).
        /// </summary>
        void ScanTexts(string where)
        {
            var root = GameObject.Find("Interface");
            if (root == null) return;
            var sb = new StringBuilder();
            foreach (var t in root.GetComponentsInChildren<Text>(false))
            {
                if (string.IsNullOrEmpty(t.text) || !t.enabled) continue;
                var cg = t.GetComponentInParent<CanvasGroup>();
                if (cg != null && cg.alpha < 0.05f) continue;
                var rect = t.rectTransform.rect;
                string flaw = null;
                string txt = t.text.Trim();
                if (System.Text.RegularExpressions.Regex.IsMatch(txt, "^[a-z]+(_[a-z0-9]+)+$")) flaw = "CLÉ BRUTE";
                else if (t.horizontalOverflow == HorizontalWrapMode.Wrap && t.preferredHeight > rect.height + 6f) flaw = "DÉPASSE en hauteur (" + Mathf.RoundToInt(t.preferredHeight) + " pour " + Mathf.RoundToInt(rect.height) + ")";
                else if (t.horizontalOverflow == HorizontalWrapMode.Overflow && t.preferredWidth > rect.width + 6f) flaw = "DÉPASSE en largeur (" + Mathf.RoundToInt(t.preferredWidth) + " pour " + Mathf.RoundToInt(rect.width) + ")";
                else if (t.fontSize < Bascule.UI.Ui.MinFont - 1) flaw = "TROP PETIT (" + t.fontSize + ")";
                if (flaw == null) continue;
                string key = PathOf(t.transform) + "|" + flaw.Split(' ')[0] + "|" + txt;
                if (!_textSeen.Add(key)) continue;
                sb.AppendLine("  " + flaw + " : « " + txt.Replace("\n", " / ") + " »  @ " + PathOf(t.transform) + " (taille " + t.fontSize + ")");
            }
            if (sb.Length > 0) File.AppendAllText(Path.Combine(_out, "textes.txt"), "== " + where + "\n" + sb);
        }

        /// <summary>La touche « retour » (Échap, bouton Android) est demandée pour la prochaine image (lu par GameApp).</summary>
        public static bool BackRequested;

        /// <summary>Écran du dessus : le dernier enfant actif de Interface/Cadre qui a au moins un bouton visible.</summary>
        static Transform TopScreen(List<Button> buttons)
        {
            Transform best = null;
            foreach (var b in buttons)
            {
                Transform t = b.transform;
                while (t.parent != null && t.parent.name != "Cadre") t = t.parent;
                if (t.parent == null) continue;
                if (best == null || t.GetSiblingIndex() > best.GetSiblingIndex()) best = t;
            }
            return best;
        }

        static string KeyOf(Button b, Transform screen)
        {
            string rel = b.name;
            for (var t = b.transform.parent; t != null && t != screen; t = t.parent) rel = t.name + "/" + rel;
            return rel + " « " + LabelOf(b) + " »";
        }

        /// <summary>Ce qu'on voit, résumé : écran du dessus, boutons visibles, textes (sans les chiffres : les comptes à rebours bougent tout seuls).</summary>
        static string Signature(out string top)
        {
            var buttons = VisibleButtons();
            var screen = TopScreen(buttons);
            top = screen != null ? screen.name : "(aucun)";
            var parts = new List<string>();
            foreach (var b in buttons) parts.Add(PathOf(b.transform) + LabelOf(b));
            var root = GameObject.Find("Interface");
            if (root != null)
                foreach (var t in root.GetComponentsInChildren<Text>(false))
                {
                    var cg = t.GetComponentInParent<CanvasGroup>();
                    if (cg != null && cg.alpha < 0.05f) continue;
                    var sb = new StringBuilder();
                    foreach (char c in t.text) if (!char.IsDigit(c)) sb.Append(c);
                    parts.Add(sb.ToString());
                }
            parts.Sort(StringComparer.Ordinal);
            return top + "|" + string.Join("|", parts);
        }

        static readonly string[] NeverTap = { "En savoir plus", "Confidentialité", "Aide", "Assistance", "Noter", "Nous écrire", "Contact", "Signaler", "Conditions", "Site" };

        /// <summary>
        /// Touche un par un tous les boutons de l'écran du dessus. Avant chaque bouton, on revient à l'accueil et on
        /// rejoue « ouverture » (actions séparées par « ; », ex. « call ShowSettings ; wait 1 »). Note pour chacun ce
        /// qui a changé (autre écran, textes, pièces) ou « SANS EFFET », et prend une capture quand un écran s'ouvre.
        /// Les boutons qui ouvrent le navigateur ou la messagerie ne sont pas touchés (liste NeverTap).
        /// </summary>
        IEnumerator TapAll(string opener)
        {
            var open = opener.Split(';');
            IEnumerator Reopen()
            {
                BackRequested = false;
                GameApp.Instance.GoHome();
                var w0 = Wait(0.35f);
                while (w0.MoveNext()) yield return w0.Current;
                foreach (var raw in open)
                {
                    string line = raw.Trim();
                    if (line.Length == 0) continue;
                    int sp = line.IndexOf(' ');
                    IEnumerator st = null;
                    try { st = Step(sp < 0 ? line : line.Substring(0, sp), sp < 0 ? "" : line.Substring(sp + 1).Trim()); }
                    catch (Exception e) { Note("ÉCHEC " + line + " : " + e.Message); }
                    if (st != null) while (st.MoveNext()) yield return st.Current;
                }
            }
            var r = Reopen();
            while (r.MoveNext()) yield return r.Current;
            var first = VisibleButtons();
            var screen0 = TopScreen(first);
            if (screen0 == null) { Note("tapall : aucun bouton"); yield break; }
            string screenName = screen0.name;
            var keys = new List<string>();
            foreach (var b in first) if (b.transform.IsChildOf(screen0)) keys.Add(KeyOf(b, screen0));
            Note("tapall " + screenName + " : " + keys.Count + " boutons");
            ScanTexts(screenName);
            var log = new StringBuilder("== " + _mark + " : " + screenName + " (" + keys.Count + " boutons)\n");
            int none = 0;
            for (int i = 0; i < keys.Count; i++)
            {
                if (File.Exists(Path.Combine(_out, "stop.txt"))) break;
                bool skip = false;
                foreach (var n in NeverTap) if (keys[i].IndexOf(n, StringComparison.OrdinalIgnoreCase) >= 0) skip = true;
                if (skip) { log.AppendLine("  " + keys[i] + " : non touché (ouvre le navigateur ou la messagerie)"); continue; }
                r = Reopen();
                while (r.MoveNext()) yield return r.Current;
                var now = VisibleButtons();
                var screen = TopScreen(now);
                Button target = null; int same = 0, want = 0;
                for (int k = 0; k < i; k++) if (keys[k] == keys[i]) want++;
                if (screen != null)
                    foreach (var b in now)
                        if (b.transform.IsChildOf(screen) && KeyOf(b, screen) == keys[i]) { if (same == want) { target = b; break; } same++; }
                if (target == null) { log.AppendLine("  " + keys[i] + " : plus là au passage suivant"); continue; }
                string before = Signature(out string topBefore);
                int coins = GameApp.Instance.Profile.coins;
                var es = EventSystem.current;
                var data = new PointerEventData(es) { position = RectTransformUtility.WorldToScreenPoint(null, target.transform.position) };
                ExecuteEvents.Execute(target.gameObject, data, ExecuteEvents.pointerDownHandler);
                yield return null;
                if (target != null)
                {
                    ExecuteEvents.Execute(target.gameObject, data, ExecuteEvents.pointerUpHandler);
                    ExecuteEvents.Execute(target.gameObject, data, ExecuteEvents.pointerClickHandler);
                }
                var w = Wait(0.9f);
                while (w.MoveNext()) yield return w.Current;
                string after = Signature(out string topAfter);
                ScanTexts(screenName + " > " + keys[i]);
                int delta = GameApp.Instance.Profile.coins - coins;
                string what;
                if (after == before && delta == 0) { what = "SANS EFFET"; none++; }
                else if (topAfter != topBefore) what = "ouvre " + topAfter;
                else what = "change l'écran";
                if (delta != 0) what += " (pièces " + (delta > 0 ? "+" : "") + delta + ")";
                log.AppendLine("  " + keys[i] + " : " + what);
                if (topAfter != topBefore || what.StartsWith("SANS"))
                {
                    var sh = Shot("ta_" + screenName + "_" + i.ToString("00"));
                    while (sh.MoveNext()) yield return sh.Current;
                }
            }
            File.AppendAllText(Path.Combine(_out, "tapall.txt"), log + "\n");
            Note("tapall " + screenName + " : terminé, " + none + " sans effet");
            GameApp.Instance.GoHome();
        }

        IEnumerator Fps(float s)
        {
            int frames = 0; float worst = 0, end = Time.realtimeSinceStartup + s, t0 = Time.realtimeSinceStartup;
            int jolts = 0;
            while (Time.realtimeSinceStartup < end) { yield return null; frames++; worst = Mathf.Max(worst, Time.unscaledDeltaTime); if (Time.unscaledDeltaTime > 0.05f) jolts++; }
            Note("images/s (" + _mark + ") " + (frames / (Time.realtimeSinceStartup - t0)).ToString("0", CultureInfo.InvariantCulture) + ", pire image " + Mathf.RoundToInt(worst * 1000) + " ms, à-coups > 50 ms : " + jolts);
        }
    }
}
#endif
