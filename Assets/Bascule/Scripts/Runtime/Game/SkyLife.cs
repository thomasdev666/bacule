using System.Collections.Generic;
using Bascule.UI;
using UnityEngine;

namespace Bascule
{
    /// <summary>
    /// La vie du ciel, derrière les menus et la partie : de petits vols d'oiseaux qui traversent, une montgolfière qui
    /// dérive au loin. Tout passe derrière les collines. Rien de tout cela ne touche au jeu (aucune collision, aucun
    /// effet sur la planche) ; « Animations réduites » (<see cref="Juice.Calm"/>) le coupe. La nuit, les oiseaux dorment.
    /// Aucune image nouvelle : les ailes sont deux pastilles (Art.Pill), la montgolfière est celle du jeu (Art.Balloon).
    /// </summary>
    public sealed class SkyLife : MonoBehaviour
    {
        ArtCache _art;
        Camera _cam;
        Backdrop _back;

        sealed class Bird
        {
            public Transform Root, Left, Right;
            public Vector2 Offset;
            public float Phase;
        }

        readonly List<Bird> _birds = new List<Bird>();
        Transform _flock;
        float _flockDir = 1f, _flockSpeed, _flockY, _flockWait = 3.5f, _flockBob;
        bool _flying;

        SpriteRenderer _balloon;
        float _balloonDir = 1f, _balloonY, _balloonWait = 9f, _balloonClock;
        bool _drifting;

        const int Order = 3;                 // comme les nuages : derrière les collines (4 et plus)
        const float Wing = 0.24f, WingThick = 0.055f, BalloonHeight = 0.95f;
        static readonly Color BirdColor = new Color(0.13f, 0.14f, 0.3f, 0.78f);

        public void Init(ArtCache art, Camera cam, Backdrop back)
        {
            _art = art;
            _cam = cam;
            _back = back;
            _flock = new GameObject("Oiseaux").transform;
            _flock.SetParent(transform, false);
            for (int i = 0; i < 5; i++) _birds.Add(MakeBird(i));
            _flock.gameObject.SetActive(false);

            if (art.Balloon != null)
            {
                _balloon = SpriteUtil.Make("MontgolfiereAuLoin", transform, art.Balloon, new Color(1f, 1f, 1f, 0.92f), Order);
                float h = Mathf.Max(0.01f, art.Balloon.bounds.size.y);
                _balloon.transform.localScale = Vector3.one * (BalloonHeight / h);
                _balloon.gameObject.SetActive(false);
            }
        }

        Bird MakeBird(int index)
        {
            var b = new Bird { Root = new GameObject("Oiseau").transform, Phase = index * 1.7f };
            b.Root.SetParent(_flock, false);
            // Vol en V : le premier devant, les autres de part et d'autre, un peu plus bas.
            int rank = (index + 1) / 2;
            float side = index % 2 == 0 ? 1f : -1f;
            b.Offset = index == 0 ? Vector2.zero : new Vector2(-rank * 0.42f, side * rank * 0.2f - rank * 0.06f);
            b.Root.localPosition = b.Offset;
            b.Root.localScale = Vector3.one * (1f - rank * 0.08f);
            b.Left = MakeWing(b.Root, -1f);
            b.Right = MakeWing(b.Root, 1f);
            return b;
        }

        Transform MakeWing(Transform bird, float side)
        {
            // Un pivot au corps, l'aile décalée d'une demi-longueur : elle bat en tournant autour du corps.
            var pivot = new GameObject("Aile").transform;
            pivot.SetParent(bird, false);
            var sr = SpriteUtil.Make("Plume", pivot, _art.Pill, BirdColor, Order);
            var size = _art.Pill.bounds.size;
            sr.transform.localScale = new Vector3(Wing / Mathf.Max(0.01f, size.x), WingThick / Mathf.Max(0.01f, size.y), 1f);
            sr.transform.localPosition = new Vector3(side * Wing * 0.5f, 0f, 0f);
            return pivot;
        }

        void Update()
        {
            if (_cam == null) return;
            if (Juice.Calm)
            {
                if (_flying) { _flying = false; _flock.gameObject.SetActive(false); }
                if (_drifting) { _drifting = false; _balloon.gameObject.SetActive(false); }
                return;
            }
            float dt = Time.unscaledDeltaTime, t = Time.unscaledTime;
            float hw = WorldLayout.HalfWidth(_cam) * Mathf.Max(1, _back != null ? _back.Wide : 1), size = _cam.orthographicSize;
            Birds(dt, t, hw, size);
            Balloon(dt, t, hw, size);
        }

        void Birds(float dt, float t, float hw, float size)
        {
            if (!_flying)
            {
                _flockWait -= dt;
                if (_flockWait > 0f || (_back != null && _back.Night)) return;
                // Un nouveau vol : de un à cinq oiseaux, d'un bord à l'autre, à une hauteur au hasard dans le ciel.
                _flying = true;
                _flockDir = Random.value < 0.5f ? 1f : -1f;
                _flockSpeed = Random.Range(0.9f, 1.5f);
                _flockY = size * Random.Range(0.28f, 0.72f);
                int count = Random.Range(1, _birds.Count + 1);
                for (int i = 0; i < _birds.Count; i++) _birds[i].Root.gameObject.SetActive(i < count);
                _flock.localScale = new Vector3(_flockDir, 1f, 1f);
                _flock.localPosition = new Vector3(-_flockDir * (hw + 2.4f), _flockY, 0f);
                _flock.gameObject.SetActive(true);
            }
            var p = _flock.localPosition;
            p.x += _flockDir * _flockSpeed * dt;
            _flockBob += dt;
            p.y = _flockY + Mathf.Sin(_flockBob * 0.7f) * 0.18f;
            _flock.localPosition = p;
            for (int i = 0; i < _birds.Count; i++)
            {
                var b = _birds[i];
                // Battement : les ailes montent et descendent ensemble, avec un petit temps plané en haut.
                float beat = Mathf.Sin(t * 9.5f + b.Phase);
                float angle = 12f + 34f * beat;
                b.Left.localRotation = Quaternion.Euler(0f, 0f, -angle);
                b.Right.localRotation = Quaternion.Euler(0f, 0f, angle);
                b.Root.localPosition = b.Offset + new Vector2(0f, -beat * 0.025f);
            }
            if (Mathf.Abs(p.x) > hw + 2.6f && Mathf.Sign(p.x) == _flockDir)
            {
                _flying = false;
                _flock.gameObject.SetActive(false);
                _flockWait = Random.Range(7f, 16f);
            }
        }

        void Balloon(float dt, float t, float hw, float size)
        {
            if (_balloon == null) return;
            if (!_drifting)
            {
                _balloonWait -= dt;
                if (_balloonWait > 0f) return;
                _drifting = true;
                _balloonClock = 0f;
                _balloonDir = Random.value < 0.5f ? 1f : -1f;
                _balloonY = size * Random.Range(0.18f, 0.5f);
                _balloon.transform.localPosition = new Vector3(-_balloonDir * (hw + 1.2f), _balloonY, 0f);
                _balloon.gameObject.SetActive(true);
            }
            _balloonClock += dt;
            var p = _balloon.transform.localPosition;
            p.x += _balloonDir * 0.22f * dt;
            p.y = _balloonY + _balloonClock * 0.035f + Mathf.Sin(t * 0.8f) * 0.07f; // elle monte doucement en dérivant
            _balloon.transform.localPosition = p;
            _balloon.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 0.6f) * 2.5f);
            if (Mathf.Abs(p.x) > hw + 1.4f && Mathf.Sign(p.x) == _balloonDir)
            {
                _drifting = false;
                _balloon.gameObject.SetActive(false);
                _balloonWait = Random.Range(28f, 55f);
            }
        }
    }
}
