using System.Collections.Generic;
using Bascule.Core;
using UnityEngine;

namespace Bascule
{
    /// <summary>
    /// Décor : ciel en dégradé, soleil (ou lune), nuages qui dérivent, collines, prairie.
    /// L'ambiance avance dans la journée avec le score (matin → nuit) avec un fondu enchaîné.
    /// </summary>
    public sealed class Backdrop : MonoBehaviour
    {
        ArtCache _art;
        Camera _cam;
        Layer _current, _previous;
        /// <summary>Étape du décor (Difficulty.BackgroundIndex) : au-delà de la Lune, un monde déjà vu dans une autre teinte.</summary>
        int _theme = -1;
        float _fade, _lift;

        /// <summary>
        /// Décor plus large que sa caméra (nombre impair de largeurs) : la bande de l'adversaire en duel montre bien plus
        /// que la largeur d'un téléphone. Ciel et étoiles s'élargissent, collines et prairie sont répétées en miroir de
        /// chaque côté (raccord invisible), les nuages font le tour de toute la largeur. À régler avant Init.
        /// </summary>
        public int Wide = 1;

        /// <summary>La caméra descend de <paramref name="lift"/> unités (accueil) : la prairie s'agrandit pour couvrir le bas.</summary>
        public void SetLift(float lift)
        {
            if (Mathf.Abs(lift - _lift) < 0.001f) return;
            _lift = lift;
            Layout();
        }

        sealed class Layer
        {
            public Transform Root;
            public readonly List<SpriteRenderer> Renderers = new List<SpriteRenderer>();
            public readonly List<SpriteRenderer> Clouds = new List<SpriteRenderer>();
            public SpriteRenderer Stars, Sun, Ground;
            /// <summary>Fleurs vivantes : l'image, sa place sur la prairie (fractions de l'image de l'herbe), sa taille, sa phase.</summary>
            public readonly List<(SpriteRenderer sr, float fx, float fy, float size, float phase)> Flowers = new List<(SpriteRenderer, float, float, float, float)>();
            /// <summary>Papillons : le corps (parent des deux ailes), les ailes, la phase.</summary>
            public readonly List<(Transform body, Transform right, Transform left, float phase)> Butterflies = new List<(Transform, Transform, Transform, float)>();
            /// <summary>Copies en miroir des collines et de la prairie (décor large) : la copie, l'original, le décalage en largeurs.</summary>
            public readonly List<(SpriteRenderer copy, SpriteRenderer main, int offset)> Copies = new List<(SpriteRenderer, SpriteRenderer, int)>();
            public int Art;
            public Color Tint = Color.white;

            public void SetAlpha(float a)
            {
                var c = Tint; c.a = a;
                foreach (var r in Renderers) r.color = c;
            }
        }

        static readonly List<Backdrop> Live = new List<Backdrop>();
        /// <summary>Le décor affiché est une nuit (étoiles) : les oiseaux ne volent pas.</summary>
        public bool Night => _current != null && _current.Stars != null;

        void Awake() => Live.Add(this);
        void OnDestroy() => Live.Remove(this);

        public void Init(ArtCache art, Camera cam)
        {
            _art = art;
            _cam = cam;
            SetTheme(0, true);
            // La vie du ciel (oiseaux, montgolfière au loin) : un seul objet pour tout le décor.
            gameObject.AddComponent<SkyLife>().Init(art, cam, this);
        }

        public void SetTheme(int stage, bool instant = false)
        {
            stage = Mathf.Max(0, stage);
            if (stage == _theme) return;
            _theme = stage;
            if (_previous != null) Destroy(_previous.Root.gameObject);
            _previous = _current;
            if (_previous != null) foreach (var r in _previous.Renderers) r.sortingOrder -= 10; // l'ancien passe dessous
            int art = Theme.ArtOf(stage);
            _current = Build(Theme.All[art], art);
            var tint = Theme.TintOf(stage);
            _current.Tint = new Color(tint.r / 255f, tint.g / 255f, tint.b / 255f, 1f);
            _fade = instant ? 1f : 0f;
            _current.SetAlpha(_fade);
            if (instant && _previous != null) { Destroy(_previous.Root.gameObject); _previous = null; }
            Layout();
            ReleaseUnused();
        }

        /// <summary>
        /// Libère les images des mondes qui ne sont ni affichés ni le prochain : avec 14 mondes, tout garder en mémoire
        /// coûterait cher sur un petit téléphone.
        /// </summary>
        void ReleaseUnused()
        {
            if (_art == null) return;
            // Plusieurs décors partagent les images (le sien et celui de l'adversaire en duel) : on garde tout ce que
            // l'un d'eux affiche ou va afficher.
            var keep = KeepBuffer;
            keep.Clear();
            // Le premier monde (prairie du matin) reste toujours chargé : c'est celui de l'accueil et du début de chaque
            // partie. Sans cela, il était relu sur le disque d'un seul coup à chaque retour d'un monde lointain (à-coup).
            keep.Add(0);
            foreach (var b in Live)
            {
                if (b._current != null) keep.Add(b._current.Art);
                if (b._previous != null) keep.Add(b._previous.Art);
                if (b._theme >= 0) keep.Add(Theme.ArtOf(b._theme + 1));
            }
            for (int i = 0; i < Theme.All.Length; i++)
            {
                if (keep.Contains(i)) continue;
                foreach (var it in SceneItems(Theme.All[i], i))
                    if (it.Key != "stars") _art.ReleaseScene(it.Key);
            }
        }

        static readonly HashSet<int> KeepBuffer = new HashSet<int>();

        struct SceneItem { public string Name, Key; public System.Func<Raster> Draw; public float Ppu; public Vector2? Pivot; public int Order; }

        /// <summary>Les images d'une ambiance. Dessinées en haute résolution (2 à 3 fois la référence) : nettes sur les grands écrans.</summary>
        static List<SceneItem> SceneItems(Theme t, int index)
        {
            string k = "t" + index;
            var list = new List<SceneItem>
            {
                new SceneItem { Name = "Ciel", Key = k + "sky", Draw = () => SceneArtist.Sky(t, 1024), Ppu = 1024 / 5.12f, Pivot = new Vector2(0.5f, 0.5f), Order = 0 },
                new SceneItem { Name = "Soleil", Key = k + "sun", Draw = () => SceneArtist.Sun(t, 512), Ppu = 512 / 3.4f, Order = 2 },
            };
            if (t.Night) list.Add(new SceneItem { Name = "Etoiles", Key = "stars", Draw = () => SceneArtist.Stars(), Ppu = 100, Order = 1 });
            for (int i = 0; i < 3 && !t.Space; i++)
            {
                int ci = i;
                list.Add(new SceneItem { Name = "Nuage", Key = k + "cloud" + i, Draw = () => SceneArtist.Cloud(ci, t, 512, 256), Ppu = 512 / (3.4f - ci * 0.5f), Order = 3 });
            }
            list.Add(new SceneItem { Name = "CollinesLoin", Key = k + "far", Draw = () => SceneArtist.Hills(t, true, 1536, 480), Ppu = 200, Pivot = new Vector2(0.5f, 0f), Order = 4 });
            list.Add(new SceneItem { Name = "CollinesPres", Key = k + "near", Draw = () => SceneArtist.Hills(t, false, 1536, 480), Ppu = 200, Pivot = new Vector2(0.5f, 0f), Order = 5 });
            list.Add(new SceneItem { Name = "Prairie", Key = k + "ground", Draw = () => SceneArtist.Ground(t, 1536, 540), Ppu = 300, Pivot = new Vector2(0.5f, 0.82f), Order = 6 });
            if (SceneArtist.HasMeadowLife(t))
            {
                // Prairie vivante : fleurs qui se balancent et papillons (posés sur l'herbe, voir Build).
                for (int i = 0; i < SceneArtist.FlowerKinds; i++) { int fi = i; list.Add(new SceneItem { Name = "Fleur", Key = k + "flower" + i, Draw = () => SceneArtist.Flower(fi), Ppu = 128 / 0.26f, Pivot = new Vector2(0.5f, 0.04f), Order = 7 }); }
                for (int i = 0; i < SceneArtist.WingKinds; i++) { int fi = i; list.Add(new SceneItem { Name = "Aile", Key = k + "wing" + i, Draw = () => SceneArtist.ButterflyWing(fi), Ppu = 64 / 0.17f, Pivot = new Vector2(0.06f, 0.45f), Order = 8 }); }
            }
            return list;
        }

        /// <summary>Toutes les ambiances, pour les dessiner en arrière-plan au lancement.</summary>
        public static IEnumerable<KeyValuePair<string, System.Func<Raster>>> AllSceneJobs()
        {
            for (int i = 0; i < Theme.All.Length; i++)
                foreach (var it in SceneItems(Theme.All[i], i))
                    yield return new KeyValuePair<string, System.Func<Raster>>("scene_" + it.Key, it.Draw);
        }

        /// <summary>Charge en mémoire les images d'une étape du décor (sans l'afficher), pour qu'elle apparaisse sans à-coup.</summary>
        public System.Collections.IEnumerator Preload(int stage)
        {
            int index = Theme.ArtOf(Mathf.Max(0, stage));
            var t = Theme.All[index];
            foreach (var it in SceneItems(t, index))
            {
                _art.Scene(it.Key, it.Draw, it.Ppu, it.Pivot);
                yield return null;
            }
        }

        Layer Build(Theme t, int index)
        {
            var layer = new Layer { Root = new GameObject("Decor " + t.Name).transform, Art = index };
            layer.Root.SetParent(transform, false);
            // Le nouveau décor se dessine par-dessus l'ancien pendant le fondu.
            int o = Layers.Background + 10;

            SpriteRenderer Add(string name, Sprite sprite, int order)
            {
                var sr = SpriteUtil.Make(name, layer.Root, sprite, Color.white, order);
                layer.Renderers.Add(sr);
                return sr;
            }

            int flowerKind = 0, wingKind = 0;
            foreach (var it in SceneItems(t, index))
            {
                if (it.Name == "Fleur")
                {
                    // Cinq fleurs de chaque couleur, semées sur l'herbe (toujours aux mêmes places).
                    var seed = new GameRng((uint)(911 + flowerKind * 37));
                    var sprite = _art.Scene(it.Key, it.Draw, it.Ppu, it.Pivot);
                    for (int n = 0; n < 5; n++)
                    {
                        float fy = 0.30f + seed.NextFloat() * 0.46f;
                        var f = Add("Fleur", sprite, o + it.Order);
                        // Plus bas dans l'image = plus près de nous = plus grande.
                        layer.Flowers.Add((f, 0.04f + seed.NextFloat() * 0.92f, fy, Mathf.Lerp(1.5f, 0.8f, (fy - 0.30f) / 0.46f), seed.NextFloat() * 6.28f));
                    }
                    flowerKind++;
                    continue;
                }
                if (it.Name == "Aile")
                {
                    var sprite = _art.Scene(it.Key, it.Draw, it.Ppu, it.Pivot);
                    var body = new GameObject("Papillon").transform;
                    body.SetParent(layer.Root, false);
                    var right = Add("Aile", sprite, o + it.Order);
                    var left = Add("Aile", sprite, o + it.Order);
                    right.transform.SetParent(body, false);
                    left.transform.SetParent(body, false);
                    layer.Butterflies.Add((body, right.transform, left.transform, wingKind * 2.4f));
                    wingKind++;
                    continue;
                }
                var sr = Add(it.Name, _art.Scene(it.Key, it.Draw, it.Ppu, it.Pivot), o + it.Order);
                if (it.Name == "Prairie") layer.Ground = sr;
                if (it.Name == "Etoiles") layer.Stars = sr;
                if (it.Name == "Soleil") layer.Sun = sr;
                if (it.Name == "Nuage") layer.Clouds.Add(sr);
                bool repeat = it.Name == "CollinesLoin" || it.Name == "CollinesPres" || it.Name == "Prairie";
                for (int k = 1; repeat && k <= (Wide - 1) / 2; k++)
                    for (int side = -1; side <= 1; side += 2)
                    {
                        // Une copie sur deux en miroir : chaque bord touche le même bord de l'image voisine.
                        var copy = Add(it.Name + (side < 0 ? "<" : ">") + k, sr.sprite, o + it.Order);
                        copy.flipX = k % 2 == 1;
                        layer.Copies.Add((copy, sr, side * k));
                    }
            }
            return layer;
        }

        /// <summary>Adapte le décor à la taille de l'écran.</summary>
        public void Layout()
        {
            for (int pass = 0; pass < 2; pass++)
            {
                var layer = pass == 0 ? _previous : _current;
                if (layer == null) continue;
                float hw = WorldLayout.HalfWidth(_cam), size = _cam.orthographicSize, ground = WorldLayout.GroundY(_cam);
                float span = hw * Mathf.Max(1, Wide);
                foreach (var r in layer.Renderers)
                {
                    var sp = r.sprite;
                    float sw = sp.bounds.size.x, sh = sp.bounds.size.y;
                    switch (r.name)
                    {
                        case "Ciel":
                            r.transform.localPosition = Vector3.zero;
                            r.transform.localScale = new Vector3((span * 2f + 1f) / sw, (size * 2f + 1f) / sh, 1);
                            break;
                        case "Etoiles":
                            r.transform.localPosition = new Vector3(0, size * 0.45f, 0);
                            r.transform.localScale = Vector3.one * (span * 2f / sw);
                            break;
                        case "Soleil":
                            r.transform.localPosition = new Vector3(hw * 0.45f, size * 0.68f, 0);
                            break;
                        case "CollinesLoin":
                            r.transform.localPosition = new Vector3(0, ground + 1.0f, 0);
                            r.transform.localScale = Vector3.one * (hw * 2f / sw);
                            break;
                        case "CollinesPres":
                            r.transform.localPosition = new Vector3(0, ground - 0.6f, 0);
                            r.transform.localScale = Vector3.one * (hw * 2.2f / sw);
                            break;
                        case "Prairie":
                            r.transform.localPosition = new Vector3(0, ground + 0.35f, 0);
                            r.transform.localScale = Vector3.one * ((hw * 2f + 0.5f) / sw) * (1f + 0.4f * Mathf.Max(0f, _lift));
                            break;
                    }
                }
                if (layer.Ground != null)
                {
                    // Les fleurs suivent la prairie (elle grandit quand le décor monte sur l'accueil).
                    var g = layer.Ground.transform;
                    var gb = layer.Ground.sprite.bounds.size;
                    float gs = g.localScale.x;
                    foreach (var f in layer.Flowers)
                    {
                        f.sr.transform.localPosition = g.localPosition + new Vector3((f.fx - 0.5f) * gb.x, (f.fy - 0.82f) * gb.y, 0) * gs;
                        f.sr.transform.localScale = Vector3.one * (gs * f.size);
                    }
                }
                foreach (var (copy, main, offset) in layer.Copies)
                {
                    var tr = main.transform;
                    copy.transform.localScale = tr.localScale;
                    copy.transform.localPosition = tr.localPosition + Vector3.right * (offset * main.sprite.bounds.size.x * tr.localScale.x);
                }
                for (int i = 0; i < layer.Clouds.Count; i++)
                    layer.Clouds[i].transform.localPosition = new Vector3((i == 1 ? 0.3f : -0.35f) * span * 2f * (i == 2 ? 0.6f : 1f), size * (0.8f - i * 0.4f), 0);
            }
        }

        /// <summary>Vent (unités/s, signé) : les nuages filent plus vite dans son sens pendant une rafale.</summary>
        public float Wind;
        float _wind;

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _wind = Mathf.Lerp(_wind, Wind, 1f - Mathf.Exp(-dt * 2.5f));
            if (_fade < 1f)
            {
                _fade = Mathf.MoveTowards(_fade, 1f, dt / 1.8f);
                _current.SetAlpha(_fade);
                if (_fade >= 1f && _previous != null) { Destroy(_previous.Root.gameObject); _previous = null; ReleaseUnused(); }
            }
            float hw = WorldLayout.HalfWidth(_cam) * Mathf.Max(1, Wide) + 2.5f;
            // Pas de tableau créé à chaque image (deux décors tournent pendant un duel).
            for (int pass = 0; pass < 2; pass++)
            {
                var layer = pass == 0 ? _previous : _current;
                if (layer == null) continue;
                for (int i = 0; i < layer.Clouds.Count; i++)
                {
                    var p = layer.Clouds[i].transform.localPosition;
                    p.x += dt * (0.12f + i * 0.06f + _wind * (1f + i * 0.35f));
                    if (p.x > hw) p.x = -hw;
                    else if (p.x < -hw) p.x = hw;
                    layer.Clouds[i].transform.localPosition = p;
                }
                // Fleurs : elles se balancent, et se couchent dans le sens du vent pendant une rafale.
                bool calm = Bascule.UI.Juice.Calm;
                float now = Time.unscaledTime;
                float lean = Mathf.Clamp(-_wind * 9f, -22f, 22f);
                foreach (var f in layer.Flowers)
                    f.sr.transform.localRotation = calm ? Quaternion.identity
                        : Quaternion.Euler(0, 0, lean + Mathf.Sin(now * 1.7f + f.phase) * 7f + Mathf.Sin(now * 3.1f + f.phase * 2f) * 2f);
                // Papillons : ils volettent d'une fleur à l'autre au-dessus de l'herbe, en battant des ailes.
                if (layer.Ground != null)
                    foreach (var b in layer.Butterflies)
                    {
                        b.body.gameObject.SetActive(!calm);
                        if (calm) continue;
                        var g = layer.Ground.transform;
                        var gb = layer.Ground.sprite.bounds.size;
                        float gs = g.localScale.x, t = now * 0.23f + b.phase;
                        float fx = 0.5f + Mathf.Sin(t) * 0.36f + Mathf.Sin(t * 2.7f) * 0.06f;
                        float fy = 0.62f + Mathf.Sin(t * 1.9f + 1f) * 0.16f + Mathf.Sin(now * 5f + b.phase) * 0.012f;
                        b.body.localPosition = g.localPosition + new Vector3((fx - 0.5f) * gb.x, (fy - 0.82f) * gb.y, 0) * gs;
                        b.body.localScale = Vector3.one * gs;
                        // Il regarde dans le sens où il vole.
                        b.body.localRotation = Quaternion.Euler(0, 0, Mathf.Cos(t) >= 0 ? -18f : 18f);
                        float flap = 0.25f + 0.75f * Mathf.Abs(Mathf.Sin(now * 13f + b.phase));
                        b.right.localScale = new Vector3(flap, 1f, 1f);
                        b.left.localScale = new Vector3(-flap, 1f, 1f);
                    }
                // Le soleil (ou la lune) respire doucement.
                if (layer.Sun != null && !Bascule.UI.Juice.Calm)
                    layer.Sun.transform.localScale = Vector3.one * (1f + Mathf.Sin(Time.unscaledTime * 0.9f) * 0.025f);
                if (layer.Stars != null)
                    layer.Stars.transform.localScale = Vector3.one * (WorldLayout.HalfWidth(_cam) * Mathf.Max(1, Wide) * 2f / layer.Stars.sprite.bounds.size.x) * (1f + Mathf.Sin(Time.unscaledTime * 1.3f) * 0.01f);
            }
        }
    }
}
