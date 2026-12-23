using System;
using Bascule.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Bascule.UI
{
    /// <summary>
    /// Mise à jour obligatoire (2.0) : une version plus récente est sur l'App Store. L'écran ferme l'entrée du jeu avec un
    /// seul bouton, « Mettre à jour ». « Continuer sans mettre à jour » n'apparaît que si le joueur est déjà allé deux
    /// fois sur l'App Store sans y arriver (voir <see cref="AppUpdate"/>) : on ne l'enferme jamais dehors.
    /// </summary>
    public sealed class UpdateGateScreen : UiScreen
    {
        static readonly Color Gold = ArtCache.Hex("#FFC93C"), GoldInk = ArtCache.Hex("#3A2440");

        Image _hero;
        Text _body;
        Button _skip;
        Action _onUpdate, _onSkip;

        protected override void Build()
        {
            Ambient(new Color(1f, 0.9f, 0.55f, 0.7f), 18);

            var rays = Ui.Image(Safe, Art.Rays, new Color(1f, 0.8f, 0.35f, 0.24f), "Rayons");
            Ui.Place(rays.rectTransform, 0.5f, 0.5f, 0, 300, 1900, 1900);
            rays.raycastTarget = false;
            rays.gameObject.AddComponent<Spin>().Speed = 8f;
            Ui.Isolate(rays.gameObject);
            var halo = Ui.Image(Safe, Art.SoftDisc, new Color(1f, 0.82f, 0.4f, 0.4f), "Halo");
            Ui.Place(halo.rectTransform, 0.5f, 0.5f, 0, 300, 900, 900);
            halo.raycastTarget = false;
            halo.gameObject.AddComponent<Pulse>().Amount = 0.06f;

            // Basile, les poings levés : la nouvelle version est une bonne nouvelle.
            _hero = Ui.Icon(Safe, null, "Basile");
            _hero.preserveAspect = true;
            _hero.raycastTarget = false;
            Ui.Place(_hero.rectTransform, 0.5f, 0.5f, 0, 300, 640, 640);
            var rock = _hero.gameObject.AddComponent<Rock>();
            rock.Angle = 1.8f; rock.Speed = 1.5f; rock.Bob = 10f;

            var ribbon = Ui.Image(Safe, Art.Pill, Gold, "Ruban", true);
            Ui.Place(ribbon.rectTransform, 0.5f, 0.5f, 0, -90, 560, 80);
            var rb = Ui.Plain(Ui.Title(ribbon.transform, Loc.Get("update_gate_ribbon"), 44, GoldInk));
            Ui.Stretch(rb.rectTransform, 20, 0, 20, 2);

            var title = Ui.Title(Safe, Loc.Get("update_gate_title"), 84, Color.white, "Titre");
            Ui.Place(title.rectTransform, 0.5f, 0.5f, 0, -210, 980, 120);
            _body = Ui.Label(Safe, "", 46, Color.white, TextAnchor.MiddleCenter, "Texte");
            Ui.Place(_body.rectTransform, 0.5f, 0.5f, 0, -370, 900, 170);
            var keep = Ui.Label(Safe, Loc.Get("update_gate_keep"), 36, new Color(1f, 1f, 1f, 0.75f), TextAnchor.MiddleCenter, "Garde");
            Ui.Place(keep.rectTransform, 0.5f, 0.5f, 0, -490, 900, 60);

            var go = Ui.Button(Safe, Loc.Get("update_yes"), Palette.Play, () => _onUpdate?.Invoke(), null, 66, "MettreAJour");
            Ui.Place((RectTransform)go.transform, 0.5f, 0, 0, 268, 840, 176);
            Juice.Sheen(go, 2.6f, 1.6f);
            go.gameObject.AddComponent<Pulse>().Amount = 0.03f;

            _skip = Ui.Button(Safe, Loc.Get("update_gate_skip"), Palette.Muted, () => _onSkip?.Invoke(), null, 36, "Continuer");
            Ui.Place((RectTransform)_skip.transform, 0.5f, 0, 0, 116, 700, 92);
            _skip.gameObject.SetActive(false);
        }

        /// <param name="version">La version à installer (affichée).</param>
        /// <param name="canSkip">Vrai si « Continuer sans mettre à jour » est proposé.</param>
        public void Open(string version, bool canSkip, Action onUpdate, Action onSkip)
        {
            _onUpdate = onUpdate;
            _onSkip = onSkip;
            if (_hero.sprite == null) _hero.sprite = Art.SeasonHero(1);
            _body.text = Loc.Format("update_gate_body", version);
            SetSkip(canSkip);
            Show();
        }

        public void SetSkip(bool on) { if (_skip != null) _skip.gameObject.SetActive(on); }
    }
}
