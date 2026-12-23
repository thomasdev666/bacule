using System;
using System.Linq;
using Bascule.Core;
using Bascule.Services;
using UnityEngine;
using UnityEngine.UI;

namespace Bascule.UI
{
    /// <summary>
    /// Annonce de la saison, une fois, au premier lancement de la nouvelle version (joueurs qui avaient déjà joué).
    /// Plein écran : le titre claque, trois Basile habillés arrivent sur le podium dans un éclat de confettis, puis trois
    /// lignes disent ce qui change. Mêmes positions dans `Tools/screens_preview_saison.py` (`season_intro`).
    /// </summary>
    public sealed class SeasonIntroScreen : UiScreen
    {
        static readonly Color Gold = ArtCache.Hex("#FFC93C"), GoldInk = ArtCache.Hex("#3A2440"), Night = ArtCache.Hex("#241854");
        static readonly Color[] Confetti = { ArtCache.Hex("#FFC93C"), ArtCache.Hex("#FF5D8F"), ArtCache.Hex("#3CC9C0"), ArtCache.Hex("#8E6BFF"), Color.white };

        // Podium : position (x, y depuis le haut) et taille de chaque Basile. Celui du milieu est devant, plus grand.
        // Images carrées, le personnage occupe toute la hauteur : les pieds sont en bas de la case.
        static readonly float[] HeroX = { -305f, 0f, 305f }, HeroY = { -755f, -720f, -755f }, HeroS = { 470f, 580f, 470f };
        static readonly float[] HeroAt = { 0.62f, 0.34f, 0.80f };
        const float RowsAt = 1.15f, RowStep = 0.14f;

        readonly Image[] _hero = new Image[ArtCatalog.SeasonHeroes];
        readonly RectTransform[] _row = new RectTransform[3];
        Text _reset;
        RectTransform _title;
        Action _onGo;
        float _t;
        int _beat;

        protected override void Build()
        {
            Ambient(new Color(1f, 0.9f, 0.55f, 0.75f), 22);

            // Fond : grands rayons dorés qui tournent derrière le podium, et un halo qui bat.
            var rays = Ui.Image(Safe, Art.Rays, new Color(1f, 0.8f, 0.35f, 0.26f), "Rayons");
            Ui.Place(rays.rectTransform, 0.5f, 1, 0, -700, 2100, 2100);
            rays.raycastTarget = false;
            rays.gameObject.AddComponent<Spin>().Speed = 9f;
            Ui.Isolate(rays.gameObject);
            var halo = Ui.Image(Safe, Art.SoftDisc, new Color(1f, 0.82f, 0.4f, 0.42f), "Halo");
            Ui.Place(halo.rectTransform, 0.5f, 1, 0, -700, 980, 980);
            halo.raycastTarget = false;
            halo.gameObject.AddComponent<Pulse>().Amount = 0.06f;

            // Ruban, puis « SAISON 1 » en très grand.
            var ribbon = Ui.Image(Safe, Art.Pill, Gold, "Ruban", true);
            Ui.Place(ribbon.rectTransform, 0.5f, 1, 0, -128, 560, 80);
            ribbon.gameObject.AddComponent<PopIn>();
            var rb = Ui.Plain(Ui.Title(ribbon.transform, Loc.Get("season_intro_ribbon"), 44, GoldInk));
            Ui.Stretch(rb.rectTransform, 20, 0, 20, 2);
            var title = Ui.Title(Safe, Loc.Format("season_title", SeasonPath.Current).ToUpperInvariant(), 176, Gold, "Saison");
            _title = title.rectTransform;
            Ui.Place(_title, 0.5f, 1, 0, -262, 1000, 200);
            PopIn.After(title.gameObject, 0.12f);
            title.gameObject.AddComponent<Pulse>().Amount = 0.018f;
            var tag = Ui.Title(Safe, Loc.Get("season_intro_tag"), 60, Color.white, "Accroche");
            Ui.Place(tag.rectTransform, 0.5f, 1, 0, -386, 980, 80);
            PopIn.After(tag.gameObject, 0.26f);

            // Podium et ses trois Basile : les deux des côtés d'abord, celui du milieu devant.
            var floor = Ui.Image(Safe, Art.Circle, new Color(0.25f, 0.17f, 0.6f, 0.92f), "Podium");
            Ui.Place(floor.rectTransform, 0.5f, 1, 0, -1000, 900, 130);
            floor.raycastTarget = false;
            var shine = Ui.Image(floor.transform, Art.Circle, new Color(1f, 0.85f, 0.45f, 0.22f), "Reflet");
            Ui.Place(shine.rectTransform, 0.5f, 0.5f, 0, 8, 700, 82);
            foreach (int i in new[] { 0, 2, 1 })
            {
                _hero[i] = Ui.Icon(Safe, null, "Basile" + i);
                _hero[i].preserveAspect = true;
                _hero[i].raycastTarget = false;
                Ui.Place(_hero[i].rectTransform, 0.5f, 1, HeroX[i], HeroY[i], HeroS[i], HeroS[i]);
                PopIn.After(_hero[i].gameObject, HeroAt[i]);
                var rock = _hero[i].gameObject.AddComponent<Rock>();
                rock.Angle = i == 1 ? 1.6f : 2.4f; rock.Speed = 1.5f + i * 0.2f; rock.Phase = i * 1.7f; rock.Bob = i == 1 ? 10f : 7f;
            }

            // Ce qui change, en trois lignes.
            int pieces = AvatarCatalog.All.Count(it => !it.IsColor) / 10 * 10;
            _row[0] = Row(0, Art.TabOutfit, Loc.Get("season_intro_f1"), Loc.Format("season_intro_f1b", pieces), out _);
            _row[1] = Row(1, Art.IconSprite(Icon.Star), Loc.Get("season_intro_f2"), Loc.Format("season_intro_f2b", SeasonPath.Tiers), out _);
            _row[2] = Row(2, Art.IconSprite(Icon.Replay), Loc.Get("season_intro_f3"), Loc.Get("season_intro_f3b"), out _reset);

            var go = Ui.Button(Safe, Loc.Get("season_new_ok"), Palette.Play, () => { var a = _onGo; Hide(); a?.Invoke(); }, null, 66, "Creer");
            Ui.Place((RectTransform)go.transform, 0.5f, 0, 0, 236, 840, 176);
            Juice.Sheen(go, 2.6f, 1.6f);
            go.gameObject.AddComponent<Pulse>().Amount = 0.03f;
            PopIn.After(go.gameObject, RowsAt + 3 * RowStep);
            var later = Ui.Button(Safe, Loc.Get("later"), Palette.Muted, Hide, null, 42, "PlusTard");
            Ui.Place((RectTransform)later.transform, 0.5f, 0, 0, 84, 400, 96);
            PopIn.After(later.gameObject, RowsAt + 4 * RowStep);
        }

        RectTransform Row(int index, Sprite icon, string title, string line, out Text lineText)
        {
            var row = Ui.Image(Safe, Art.Panel, Night, "Ligne" + index, true);
            Ui.Place(row.rectTransform, 0.5f, 1, 0, -1146 - index * 138, 960, 124);
            Ui.Ring(row, new Color(1f, 0.79f, 0.24f, 0.55f), 3f);
            var disc = Ui.Image(row.transform, Art.Circle, Gold, "Pastille");
            Ui.Place(disc.rectTransform, 0, 0.5f, 74, 0, 92, 92);
            var pic = Ui.Icon(disc.transform, icon, "Dessin");
            pic.preserveAspect = true;
            Ui.Stretch(pic.rectTransform, 14, 14, 14, 14);
            var w = pic.gameObject.AddComponent<Wiggle>();
            w.Angle = 10f; w.Period = 3.4f; w.Delay = 2f + index * 0.5f;
            var t = Ui.Title(row.transform, title, 46, Gold, "Titre");
            t.alignment = TextAnchor.MiddleLeft;
            Ui.Place(t.rectTransform, 0, 0.5f, 144, 24, 790, 58, 0, 0.5f);
            lineText = Ui.Label(row.transform, line, 34, Color.white, TextAnchor.MiddleLeft, "Detail");
            Ui.Place(lineText.rectTransform, 0, 0.5f, 144, -28, 790, 46, 0, 0.5f);
            PopIn.After(row.gameObject, RowsAt + index * RowStep);
            return row.rectTransform;
        }

        /// <summary><paramref name="keptCoins"/> : pièces achetées gardées malgré la remise à zéro (0 = aucune).</summary>
        public void Open(int keptCoins, Action onGo)
        {
            _onGo = onGo;
            for (int i = 0; i < _hero.Length; i++) _hero[i].sprite = Art.SeasonHero(i);
            _reset.text = keptCoins > 0 ? Loc.Format("season_intro_f3c", Loc.FormatScore(keptCoins)) : Loc.Get("season_intro_f3b");
            _t = 0f; _beat = 0;
            // Au lancement, l'accueil est prêt avant la fin de l'écran de chargement : on attend qu'il s'efface, sinon
            // l'entrée (titre, Basile un par un, confettis) se jouait derrière lui et l'annonce arrivait déjà installée.
            if (BootCurtain.Hiding) { Held = true; return; }
            Show();
        }

        /// <summary>L'annonce attend la fin de l'écran de chargement pour s'ouvrir.</summary>
        public bool Held { get; private set; }

        /// <summary>Les temps forts : le titre claque, chaque Basile arrive avec son éclat de confettis, puis les lignes.</summary>
        public override void Tick(float dt)
        {
            if (Held)
            {
                if (BootCurtain.Hiding) return;
                Held = false;
                Show();
            }
            _t += Time.unscaledDeltaTime;
            if (_beat == 0 && _t >= 0.12f) { _beat = 1; App.PlaySfx(Sfx.Chime, 4, 0.8f); App.HapticMedium(); Burst(_title, 26, 900f); }
            for (int k = 0; k < 3; k++)
            {
                int i = k == 0 ? 1 : k == 1 ? 0 : 2; // ordre d'arrivée : milieu, gauche, droite
                if (_beat != 1 + k || _t < HeroAt[i]) continue;
                _beat++;
                App.PlaySfx(Sfx.Pop, 3 + k * 2, 0.7f);
                App.HapticLight();
                Burst(_hero[i].transform, 16, 760f);
            }
            if (_beat == 4 && _t >= RowsAt + 3 * RowStep) { _beat = 5; App.PlaySfx(Sfx.Chime, 8, 0.7f); }
        }

        /// <summary>Confettis de plusieurs couleurs, à l'endroit de <paramref name="source"/>.</summary>
        void Burst(Transform source, int count, float speed)
        {
            if (Juice.Calm) return;
            int per = Mathf.Max(1, count / Confetti.Length);
            foreach (var c in Confetti) Juice.BurstAt(Safe, source, per, c, speed, 40f);
        }
    }
}
