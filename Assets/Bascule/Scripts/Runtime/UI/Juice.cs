using System.Collections.Generic;
using Bascule.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Bascule.UI
{
    /// <summary>
    /// Ce qui rend les écrans vivants, partagé par tous : listes qui arrivent en cascade, éclats quand on gagne ou porte
    /// quelque chose, reflet qui passe sur les gros boutons, poussières de lumière dans le fond, compteur de pièces qui
    /// défile, barres qui se remplissent. Tout ce qui bouge en continu vit dans son propre sous-canvas (Ui.Isolate), et
    /// rien ne bouge avec le réglage « Animations réduites » (<see cref="Calm"/>).
    /// </summary>
    public static class Juice
    {
        /// <summary>Réglage « Animations réduites » : les effets d'ambiance sont coupés, le contenu apparaît tout de suite.</summary>
        public static bool Calm;

        /// <summary>
        /// Les enfants de <paramref name="container"/> arrivent l'un après l'autre (fondu et léger rebond), à partir de
        /// <paramref name="from"/>. Au-delà de <paramref name="max"/> éléments, les suivants sont déjà là (hors écran).
        /// </summary>
        public static void Cascade(Transform container, int from = 0, float step = 0.045f, int max = 12, float start = 0f)
        {
            if (Calm || container == null) return;
            int n = 0;
            for (int i = from; i < container.childCount && n < max; i++)
            {
                var child = container.GetChild(i);
                if (!child.gameObject.activeSelf) continue;
                var rise = child.GetComponent<RiseIn>();
                if (rise == null) rise = child.gameObject.AddComponent<RiseIn>();
                rise.Restart(start + n * step);
                n++;
            }
        }

        /// <summary>Gerbe d'éclats partant de <paramref name="at"/> (position ancrée au centre de <paramref name="parent"/>).</summary>
        public static void Burst(Transform parent, Vector2 at, int count, Color color, float speed = 620f, float size = 46f, Sprite sprite = null)
        {
            if (Calm || parent == null || Ui.Art == null) return;
            Sparks.Emit(parent, at, count, color, speed, size, sprite ?? Ui.Art.Spark ?? Ui.Art.SoftDisc);
        }

        /// <summary>Gerbe d'éclats à l'endroit (à l'écran) de <paramref name="source"/>, posée dans <paramref name="space"/> qui, lui, reste là.</summary>
        public static void BurstAt(RectTransform space, Transform source, int count, Color color, float speed = 620f, float size = 46f)
        {
            if (space == null || source == null) return;
            Vector3 local = space.InverseTransformPoint(source.position);
            // Position ancrée au centre de l'espace, quel que soit son pivot.
            var r = space.rect;
            Burst(space, new Vector2(local.x - r.center.x, local.y - r.center.y), count, color, speed, size);
        }

        /// <summary>
        /// Poussières de lumière qui montent doucement dans le fond d'un écran, posées juste derrière
        /// <paramref name="before"/> (la zone du contenu).
        /// </summary>
        public static void Ambient(RectTransform root, Transform before, Color color, int count = 16)
        {
            if (root == null || Ui.Art == null) return;
            var holder = Ui.Stretch(Ui.Rect("Ambiance", root));
            if (before != null) holder.SetSiblingIndex(before.GetSiblingIndex());
            Ui.Isolate(holder.gameObject);
            // Un sous-canvas créé pour l'ambiance ne doit jamais capter un toucher.
            var ray = holder.GetComponent<GraphicRaycaster>();
            if (ray != null) ray.enabled = false;
            holder.gameObject.AddComponent<Drift>().Init(count, color);
        }

        /// <summary>Un reflet clair traverse le bouton de temps en temps : l'œil va vers l'action principale.</summary>
        public static void Sheen(Button button, float period = 3.6f, float delay = 1.2f)
        {
            if (button == null || Ui.Art == null) return;
            var bg = button.GetComponent<Image>();
            if (bg == null || bg.sprite == null) return;
            var root = Ui.Stretch(Ui.Rect("Eclat", button.transform));
            var content = button.transform.Find("Contenu");
            if (content != null) root.SetSiblingIndex(content.GetSiblingIndex());
            Ui.Isolate(root.gameObject);
            var ray = root.GetComponent<GraphicRaycaster>();
            if (ray != null) ray.enabled = false;
            // Découpe à la forme du bouton (coins arrondis), invisible.
            var clip = Ui.Image(root, bg.sprite, Color.white, "Decoupe", bg.type == Image.Type.Sliced);
            Ui.Stretch(clip.rectTransform);
            clip.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var band = Ui.Image(clip.transform, Ui.Art.SoftDisc, new Color(1f, 1f, 1f, 0.55f), "Bande");
            band.rectTransform.anchorMin = band.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            band.rectTransform.localRotation = Quaternion.Euler(0, 0, -24f);
            var s = root.gameObject.AddComponent<Sheen>();
            s.Band = band; s.Period = period; s.Delay = delay;
        }
    }

    /// <summary>Apparition d'un élément de liste : fondu, et léger rebond s'il n'a pas déjà sa propre animation d'échelle.</summary>
    public sealed class RiseIn : MonoBehaviour
    {
        float _t = 2f, _delay;
        CanvasGroup _group;
        bool _scale;

        public void Restart(float delay)
        {
            _delay = delay;
            if (_group == null) _group = GetComponent<CanvasGroup>();
            if (_group == null) _group = gameObject.AddComponent<CanvasGroup>();
            // Un bouton qui s'enfonce ou qui pulse règle déjà sa taille : on ne touche alors qu'à l'opacité.
            _scale = GetComponent<PressScale>() == null && GetComponent<Pulse>() == null && GetComponent<PopIn>() == null;
            _t = -delay / Duration;
            enabled = true;
            Apply();
        }

        const float Duration = 0.3f;

        void OnDisable() { Finish(); }

        void Update()
        {
            if (_t >= 1f) { Finish(); return; }
            _t += Time.unscaledDeltaTime / Duration;
            Apply();
        }

        void Apply()
        {
            float x = Mathf.Clamp01(_t);
            if (_group != null) _group.alpha = Mathf.Clamp01(x * 1.8f);
            if (!_scale) return;
            // Léger dépassement (ease-out-back) : l'élément se pose.
            const float c1 = 1.4f, c3 = c1 + 1f;
            float e = 1f + c3 * Mathf.Pow(x - 1f, 3) + c1 * Mathf.Pow(x - 1f, 2);
            float s = Mathf.Lerp(0.86f, 1f, e);
            transform.localScale = new Vector3(s, s, 1f);
        }

        void Finish()
        {
            _t = 2f;
            if (_group != null) _group.alpha = 1f;
            if (_scale) transform.localScale = Vector3.one;
            enabled = false;
        }
    }

    /// <summary>Gerbe d'éclats : ils partent en étoile, retombent un peu, rapetissent et s'effacent ; puis tout se détruit.</summary>
    public sealed class Sparks : MonoBehaviour
    {
        struct Bit { public RectTransform Rt; public Image Img; public Vector2 V; public float Spin, Life, Size; }
        readonly List<Bit> _bits = new List<Bit>();
        float _age, _maxLife;
        Color _color;

        public static void Emit(Transform parent, Vector2 at, int count, Color color, float speed, float size, Sprite sprite)
        {
            var root = Ui.Rect("Eclats", parent);
            root.anchorMin = root.anchorMax = new Vector2(0.5f, 0.5f);
            root.anchoredPosition = at;
            root.sizeDelta = Vector2.zero;
            Ui.Isolate(root.gameObject);
            var ray = root.GetComponent<GraphicRaycaster>();
            if (ray != null) ray.enabled = false;
            var s = root.gameObject.AddComponent<Sparks>();
            s._color = color;
            for (int i = 0; i < count; i++)
            {
                float a = (i + Random.value * 0.8f) / count * Mathf.PI * 2f;
                var img = Ui.Image(root, sprite, color, "Eclat");
                float sz = size * Random.Range(0.55f, 1.15f);
                img.rectTransform.sizeDelta = new Vector2(sz, sz);
                var b = new Bit
                {
                    Rt = img.rectTransform, Img = img, Size = sz,
                    V = new Vector2(Mathf.Cos(a), Mathf.Sin(a) * 0.9f + 0.25f) * speed * Random.Range(0.55f, 1.1f),
                    Spin = Random.Range(-260f, 260f), Life = Random.Range(0.5f, 0.85f),
                };
                s._maxLife = Mathf.Max(s._maxLife, b.Life);
                s._bits.Add(b);
            }
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _age += dt;
            for (int i = 0; i < _bits.Count; i++)
            {
                var b = _bits[i];
                b.V.y -= 1100f * dt;
                b.V *= 1f - Mathf.Clamp01(2.2f * dt);
                b.Rt.anchoredPosition += b.V * dt;
                b.Rt.Rotate(0, 0, b.Spin * dt);
                float k = Mathf.Clamp01(_age / b.Life);
                float s = k < 0.15f ? k / 0.15f : 1f - (k - 0.15f) / 0.85f * 0.7f;
                b.Rt.localScale = new Vector3(s, s, 1f);
                b.Img.color = new Color(_color.r, _color.g, _color.b, _color.a * (1f - k * k));
                _bits[i] = b;
            }
            if (_age >= _maxLife) Destroy(gameObject);
        }
    }

    /// <summary>Poussières de lumière du fond : elles montent lentement, se balancent et scintillent.</summary>
    public sealed class Drift : MonoBehaviour
    {
        RectTransform[] _rt;
        Image[] _img;
        float[] _x, _y, _speed, _phase, _alpha;
        Color _color;
        const float W = 1160f, H = 2300f;

        public void Init(int count, Color color)
        {
            _color = color;
            _rt = new RectTransform[count]; _img = new Image[count];
            _x = new float[count]; _y = new float[count]; _speed = new float[count]; _phase = new float[count]; _alpha = new float[count];
            for (int i = 0; i < count; i++)
            {
                // Deux tiers de points flous, un tiers d'étincelles à quatre branches.
                bool spark = i % 3 == 2 && Ui.Art.Spark != null;
                var img = Ui.Image(transform, spark ? Ui.Art.Spark : Ui.Art.SoftDisc, color, "Poussiere");
                float size = spark ? Random.Range(26f, 54f) : Random.Range(12f, 44f);
                img.rectTransform.anchorMin = img.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                img.rectTransform.sizeDelta = new Vector2(size, size);
                _rt[i] = img.rectTransform; _img[i] = img;
                _x[i] = Random.Range(-W * 0.5f, W * 0.5f);
                _y[i] = Random.Range(-H * 0.5f, H * 0.5f);
                _speed[i] = Random.Range(14f, 46f) * (spark ? 0.6f : 1f);
                _phase[i] = Random.value * 20f;
                _alpha[i] = spark ? 0.9f : Random.Range(0.35f, 0.8f);
                Place(i, 0f);
            }
        }

        void Place(int i, float t)
        {
            _rt[i].anchoredPosition = new Vector2(_x[i] + Mathf.Sin(t * 0.35f + _phase[i]) * 46f, _y[i]);
            float tw = 0.55f + 0.45f * Mathf.Sin(t * 1.25f + _phase[i] * 3f);
            _img[i].color = new Color(_color.r, _color.g, _color.b, _color.a * _alpha[i] * tw);
        }

        void Update()
        {
            if (Juice.Calm || _rt == null) return;
            float dt = Time.unscaledDeltaTime, t = Time.unscaledTime;
            for (int i = 0; i < _rt.Length; i++)
            {
                _y[i] += _speed[i] * dt;
                if (_y[i] > H * 0.5f + 60f) { _y[i] = -H * 0.5f - 60f; _x[i] = Random.Range(-W * 0.5f, W * 0.5f); }
                Place(i, t);
            }
        }
    }

    /// <summary>Le reflet d'un bouton : une bande claire qui le traverse en biais, puis attend.</summary>
    public sealed class Sheen : MonoBehaviour
    {
        public Image Band;
        public float Period = 3.6f, Delay = 1.2f;
        float _t;
        const float Sweep = 0.75f;

        void OnEnable() { _t = -Delay; if (Band != null) Band.enabled = false; }

        void Update()
        {
            if (Band == null) return;
            if (Juice.Calm) { Band.enabled = false; return; }
            _t += Time.unscaledDeltaTime;
            if (_t < 0f) return;
            float c = Mathf.Repeat(_t, Period);
            if (c > Sweep) { if (Band.enabled) Band.enabled = false; return; }
            var area = ((RectTransform)transform).rect;
            float w = area.width, h = area.height;
            if (w < 2f) return;
            Band.enabled = true;
            float x = c / Sweep, e = x * x * (3f - 2f * x);
            var rt = Band.rectTransform;
            rt.sizeDelta = new Vector2(Mathf.Max(90f, h * 0.9f), h * 3.2f);
            rt.anchoredPosition = new Vector2(Mathf.Lerp(-w * 0.5f - 160f, w * 0.5f + 160f, e), 0f);
        }
    }

    /// <summary>Petit sursaut de temps en temps (icône d'une tuile, récompense à prendre) : seulement une rotation, sans toucher à la mise en page.</summary>
    public sealed class Wiggle : MonoBehaviour
    {
        public float Angle = 9f, Period = 4f, Delay;
        float _t;
        void OnEnable() { _t = -Delay; transform.localRotation = Quaternion.identity; }
        void Update()
        {
            if (Juice.Calm) return;
            _t += Time.unscaledDeltaTime;
            float c = _t < 0f ? 1f : Mathf.Repeat(_t, Period);
            const float Len = 0.7f;
            float a = c < Len ? Mathf.Sin(c / Len * Mathf.PI * 4f) * (1f - c / Len) * Angle : 0f;
            transform.localRotation = Quaternion.Euler(0, 0, a);
        }
    }

    /// <summary>
    /// Compteur de pièces vivant : quand le montant affiché change, il défile jusqu'à la nouvelle valeur et la pièce
    /// sursaute (avec quelques éclats quand on en gagne). Le reste du jeu continue d'écrire simplement le texte.
    /// </summary>
    public sealed class CoinTicker : MonoBehaviour
    {
        public Transform Coin;
        Text _text;
        string _mine, _targetText;
        int _from, _to, _shown = -1;
        float _t = 1f, _bump;

        void Awake() { _text = GetComponent<Text>(); }

        void OnEnable()
        {
            // Écran qui s'ouvre : la valeur est déjà la bonne, pas d'animation.
            _shown = -1; _t = 1f; _bump = 0f;
            if (Coin != null) Coin.localScale = Vector3.one;
        }

        static int Digits(string s)
        {
            long v = 0; bool any = false;
            if (s != null) foreach (char ch in s) if (ch >= '0' && ch <= '9') { v = v * 10 + (ch - '0'); any = true; if (v > int.MaxValue) return -1; }
            return any ? (int)v : -1;
        }

        void LateUpdate()
        {
            if (_text == null) return;
            string now = _text.text;
            if (_shown < 0) { _shown = Digits(now); _mine = now; _t = 1f; return; }
            if (now != _mine)
            {
                // Le jeu vient d'écrire un montant.
                if (_t < 1f && now == _targetText) _text.text = _mine; // même cible réécrite pendant le défilement
                else
                {
                    int v = Digits(now);
                    if (v < 0 || _shown < 0 || Juice.Calm || v == _shown) { _shown = v; _t = 1f; _mine = now; }
                    else
                    {
                        _from = _shown; _to = v; _t = 0f; _targetText = now; _bump = 1f;
                        if (v > _from && Coin != null) Juice.Burst(Coin, Vector2.zero, 6, new Color(1f, 0.86f, 0.3f, 1f), 380f, 30f);
                    }
                }
            }
            if (_t < 1f)
            {
                _t += Time.unscaledDeltaTime / 0.55f;
                float e = 1f - Mathf.Pow(1f - Mathf.Clamp01(_t), 3);
                _shown = Mathf.RoundToInt(Mathf.Lerp(_from, _to, e));
                _mine = _t >= 1f ? _targetText : Loc.FormatScore(_shown);
                if (_t >= 1f) _shown = _to;
                _text.text = _mine;
            }
            if (Coin != null && _bump > 0f)
            {
                _bump = Mathf.Max(0f, _bump - Time.unscaledDeltaTime * 3.2f);
                float s = 1f + 0.28f * Mathf.Sin(_bump * Mathf.PI);
                Coin.localScale = new Vector3(s, s, 1f);
            }
        }
    }

    /// <summary>Barre qui se remplit : elle part de zéro à l'ouverture de l'écran, puis suit sa valeur en douceur.</summary>
    public sealed class BarEase : MonoBehaviour
    {
        public float Target;
        float _cur;
        void OnEnable() { _cur = 0f; Apply(); }
        void Update()
        {
            if (Juice.Calm) _cur = Target;
            else _cur = Mathf.Lerp(_cur, Target, 1f - Mathf.Exp(-7f * Time.unscaledDeltaTime));
            if (Mathf.Abs(_cur - Target) < 0.002f) _cur = Target;
            Apply();
        }
        void Apply() => MetaUi.SetFill((RectTransform)transform, _cur);
    }
}
