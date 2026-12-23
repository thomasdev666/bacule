using Bascule.Core;
using Bascule.Services;
using UnityEngine;
using UnityEngine.UI;

namespace Bascule.UI
{
    /// <summary>
    /// Gestes de navigation, comme dans les applis du téléphone :
    /// - glisser depuis le bord gauche vers la droite ferme la page ou la fenêtre ouverte (même effet que la flèche
    ///   « retour ») ; le contenu suit le doigt et une pastille « retour » sort du bord ;
    /// - balayer vers la gauche ou la droite change d'onglet sur les écrans à onglets (Mon Basile, classement).
    /// Rien pendant une partie (le doigt y déplace le poids), ni sur un coffre ou une récompense qui s'ouvre.
    /// </summary>
    public sealed class SwipeNav
    {
        /// <summary>Largeur du bord gauche d'où part le geste de retour (part de la largeur de l'écran).</summary>
        public const float EdgeZone = 0.11f;
        /// <summary>Distance à tirer pour que le retour soit pris au lâcher.</summary>
        public const float ArmPull = 0.24f;
        /// <summary>Déplacement à partir duquel le geste est reconnu (en dessous, c'est un toucher qui a un peu bougé).</summary>
        public const float LockMove = 0.06f;
        /// <summary>Balayage d'onglet : distance et durée maximales.</summary>
        public const float FlickDistance = 0.2f, FlickSeconds = 0.6f;

        Canvas _canvas;
        RectTransform _bubble;
        Image _bubbleBg, _shield;
        bool _down, _edge, _locked, _dead, _armed;
        Vector2 _start;
        float _startTime;
        UiScreen _target, _tabs, _settling;
        float _settleFrom, _settleT;
        int _shieldOff;

        static readonly Color Idle = new Color(0.09f, 0.11f, 0.26f, 0.94f);

        public void Build(Canvas canvas, ArtCache art)
        {
            _canvas = canvas;
            // Au-dessus de tous les écrans, dans son propre canvas : la pastille ne fait rien redessiner d'autre.
            var layer = Ui.Stretch(Ui.Rect("Gestes", canvas.transform));
            var c = layer.gameObject.AddComponent<Canvas>();
            c.overrideSorting = true;
            c.sortingOrder = 900;
            layer.gameObject.AddComponent<GraphicRaycaster>();

            // Pendant un geste reconnu, ce voile prend le « lâcher » : le bouton sous le doigt n'est pas cliqué.
            _shield = Ui.Image(layer, null, new Color(0, 0, 0, 0), "Voile");
            Ui.Stretch(_shield.rectTransform);
            _shield.raycastTarget = true;
            _shield.gameObject.SetActive(false);

            _bubbleBg = Ui.Image(layer, art.Circle, Idle, "Retour");
            _bubbleBg.raycastTarget = false;
            _bubble = _bubbleBg.rectTransform;
            _bubble.anchorMin = _bubble.anchorMax = Vector2.zero;
            _bubble.pivot = new Vector2(0.5f, 0.5f);
            _bubble.sizeDelta = new Vector2(136, 136);
            var arrow = Ui.Icon(_bubble, art.IconSprite(Icon.Back), "Fleche");
            arrow.raycastTarget = false;
            Ui.Place(arrow.rectTransform, 0.5f, 0.5f, -4, 0, 76, 76);
            _bubble.gameObject.SetActive(false);
        }

        public void Tick(GameApp app, float dt)
        {
            if (_canvas == null) return;
            if (_shieldOff > 0 && --_shieldOff == 0) _shield.gameObject.SetActive(false);
            Settle(dt);

            if (!PointerInput.Read(out var pos, out bool pressed, out bool held, out bool released)) { Drop(); return; }
            if (pressed)
            {
                Drop();
                _down = true; _dead = _locked = _armed = false;
                _start = pos;
                _startTime = Time.unscaledTime;
                _target = pos.x <= Screen.width * EdgeZone ? app.SwipeBackTarget() : null;
                _edge = _target != null;
                _tabs = _edge ? null : app.SwipeTabTarget();
                // Une réglette ou une liste qui défile de côté garde son geste.
                if ((!_edge && _tabs == null) || PointerInput.OverHorizontalControl(pos, !_edge)) _dead = true;
                return;
            }
            if (!_down) return;
            bool up = released || !held;
            if (_dead) { if (up) _down = false; return; }

            var d = pos - _start;
            float w = Mathf.Max(1f, Screen.width);
            if (!_locked && d.magnitude > w * LockMove)
            {
                // De côté (et vers la droite pour le retour) : c'est notre geste. Sinon, c'est la liste qui défile.
                if (Mathf.Abs(d.x) > Mathf.Abs(d.y) * 1.7f && (!_edge || d.x > 0))
                {
                    _locked = true;
                    _shieldOff = 0;
                    _shield.gameObject.SetActive(true);
                }
                else _dead = true;
            }

            if (_locked && _edge)
            {
                if (_target == null || !_target.Visible) { Drop(); return; } // fermé entre-temps (fin d'une attente…)
                float pull = Mathf.Clamp01(d.x / (w * ArmPull));
                bool armed = pull >= 1f;
                if (armed != _armed) { _armed = armed; if (armed) app.HapticLight(); }
                float scale = Mathf.Max(0.01f, _canvas.scaleFactor);
                if (!Juice.Calm) _target.SlideContent(Mathf.Max(0f, d.x) / scale * 0.9f);
                float e = 1f - (1f - pull) * (1f - pull);
                _bubble.gameObject.SetActive(true);
                _bubble.anchoredPosition = new Vector2(Mathf.Lerp(-80f, 104f, e), Mathf.Clamp(pos.y, 120f, Screen.height - 120f) / scale);
                _bubble.localScale = Vector3.one * (Mathf.Lerp(0.6f, 1f, e) * (armed ? 1.14f : 1f));
                _bubbleBg.color = armed ? Palette.Primary : Idle;
            }

            if (!up) return;
            _down = false;
            if (!_locked) { _target = _tabs = null; return; }
            _shieldOff = 2;
            if (_edge)
            {
                _bubble.gameObject.SetActive(false);
                var t = _target;
                bool quick = d.x > w * 0.13f && Time.unscaledTime - _startTime < 0.28f;
                if ((_armed || quick) && t != null && t == app.SwipeBackTarget())
                {
                    Ui.Sound?.Invoke(Sfx.Back);
                    app.BackOne();
                    // Fermé : il s'efface là où le doigt l'a laissé (remis en place à sa prochaine ouverture). Refusé : il revient.
                    if (t.Visible) StartSettle(t);
                }
                else StartSettle(t);
            }
            else if (_tabs != null && _tabs == app.SwipeTabTarget()
                     && Mathf.Abs(d.x) > w * FlickDistance && Time.unscaledTime - _startTime < FlickSeconds)
            {
                // Doigt vers la gauche : onglet suivant, comme on tourne une page.
                if (_tabs.Swipe(d.x < 0 ? 1 : -1)) Ui.Click?.Invoke();
            }
            _target = _tabs = null;
        }

        void StartSettle(UiScreen s)
        {
            if (s == null) return;
            _settling = s;
            _settleFrom = s.ContentSlide;
            _settleT = 0f;
        }

        void Settle(float dt)
        {
            if (_settling == null) return;
            _settleT += dt / 0.16f;
            float k = Mathf.Clamp01(_settleT), e = 1f - (1f - k) * (1f - k);
            _settling.SlideContent(Mathf.Lerp(_settleFrom, 0f, e));
            if (k >= 1f) _settling = null;
        }

        /// <summary>Geste abandonné (doigt perdu, écran fermé) : tout revient en place.</summary>
        void Drop()
        {
            if (_locked && _edge && _target != null) StartSettle(_target);
            if (_bubble != null) _bubble.gameObject.SetActive(false);
            if (_shield != null && _shield.gameObject.activeSelf && _shieldOff == 0) _shieldOff = 2;
            _down = _locked = _armed = false;
            _target = _tabs = null;
        }
    }
}
