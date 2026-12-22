using System;
using System.Collections.Generic;
using Bascule.Core;
using Bascule.Services;
using UnityEngine;
using UnityEngine.UI;

namespace Bascule.UI
{
    /// <summary>
    /// Fenêtre du passe Premium : ce qu'on y gagne, montré avant le prix. Le plus beau lot en grand sur des rayons, quatre
    /// autres lots en vignettes, trois avantages en une ligne chacun, puis le bouton d'achat. Ouverte seulement quand le
    /// joueur touche le bandeau du passe ou un lot Premium verrouillé : jamais toute seule.
    /// </summary>
    public sealed class PassOfferScreen : UiScreen
    {
        const int Thumbs = 4;
        Image _hero;
        Text _heroName, _price, _perkReady;
        readonly Image[] _thumb = new Image[Thumbs];
        readonly Text[] _thumbTier = new Text[Thumbs];
        Text _perkItems, _perkCoins;
        Action _onBuy;

        static readonly Color Gold = ArtCache.Hex("#FFC93C"), GoldInk = ArtCache.Hex("#3A2440"), Night = ArtCache.Hex("#241854");

        protected override void Build()
        {
            var card = Ui.Card(Safe, "Fenetre");
            Ui.Place(card.rectTransform, 0.5f, 0.5f, 0, 10, 980, 1560);
            card.gameObject.AddComponent<PopIn>();
            card.gameObject.AddComponent<RectMask2D>();
            var clip = DuelUi.RaysClip(card.transform);
            var rays = Ui.Image(clip, Art.Rays, new Color(1f, 0.82f, 0.35f, 0.42f), "Rayons");
            Ui.Place(rays.rectTransform, 0.5f, 1, 0, -420, 1500, 1500);
            rays.gameObject.AddComponent<Spin>().Speed = 14f;
            Ui.Isolate(rays.gameObject);

            // Ruban de la saison, puis le titre.
            var ribbon = Ui.Image(card.transform, Art.Pill, Gold, "Saison", true);
            Ui.Place(ribbon.rectTransform, 0.5f, 1, 0, -74, 360, 70);
            var season = Ui.Plain(Ui.Title(ribbon.transform, Loc.Format("season_title", SeasonPath.Current).ToUpperInvariant(), 40, GoldInk));
            Ui.Stretch(season.rectTransform, 16, 0, 16, 2);
            var title = Ui.Title(card.transform, Loc.Get("pass_unlock"), 92, Gold);
            Ui.Place(title.rectTransform, 0.5f, 1, 0, -176, 900, 120);

            // Le plus beau lot, en grand.
            var glow = Ui.Image(card.transform, Art.SoftDisc, new Color(1f, 0.86f, 0.4f, 0.75f), "Halo");
            Ui.Place(glow.rectTransform, 0.5f, 1, 0, -430, 520, 520);
            glow.gameObject.AddComponent<Pulse>().Amount = 0.07f;
            _hero = Ui.Icon(card.transform, null, "Lot");
            Ui.Place(_hero.rectTransform, 0.5f, 1, 0, -430, 340, 340);
            _hero.preserveAspect = true;
            _hero.gameObject.AddComponent<Rock>().Angle = 5f;
            _heroName = Ui.Title(card.transform, "", 50, Color.white, "NomDuLot");
            Ui.Place(_heroName.rectTransform, 0.5f, 1, 0, -640, 860, 64);

            // Quatre autres lots, en vignettes cerclées d'or.
            const float T = 190f, Gap = 22f;
            for (int i = 0; i < Thumbs; i++)
            {
                var cell = Ui.Image(card.transform, Art.Panel, Night, "Vignette" + i, true);
                Ui.Place(cell.rectTransform, 0.5f, 1, (i - (Thumbs - 1) * 0.5f) * (T + Gap), -790, T, T);
                Ui.Ring(cell, Gold, 5f);
                _thumb[i] = Ui.Icon(cell.transform, null, "Objet");
                Ui.Place(_thumb[i].rectTransform, 0.5f, 0.5f, 0, 12, T - 54, T - 54);
                _thumb[i].preserveAspect = true;
                var w = _thumb[i].gameObject.AddComponent<Wiggle>();
                w.Angle = 7f; w.Period = 3.6f; w.Delay = 0.5f + i * 0.45f;
                var tag = Ui.Image(cell.transform, Art.Pill, Gold, "Palier", true);
                Ui.Place(tag.rectTransform, 0.5f, 0, 0, 4, 150, 40);
                _thumbTier[i] = Ui.Plain(Ui.Title(tag.transform, "", 26, GoldInk));
                Ui.Stretch(_thumbTier[i].rectTransform, 8, 0, 8, 1);
            }

            // Trois avantages, une ligne chacun.
            _perkItems = Perk(card.transform, -960);
            _perkCoins = Perk(card.transform, -1036);
            _perkReady = Perk(card.transform, -1112);

            var buy = Ui.Button(card.transform, Loc.Get("pass_buy"), Palette.Play, () => { var a = _onBuy; Hide(); a?.Invoke(); }, null, 64, "Acheter");
            Ui.Place((RectTransform)buy.transform, 0.5f, 0, 0, 290, 800, 170);
            _price = Ui.ButtonLabel(buy);
            Juice.Sheen(buy, 2.8f, 0.6f);
            buy.gameObject.AddComponent<Pulse>().Amount = 0.025f;
            var later = Ui.Button(card.transform, Loc.Get("later"), Palette.Muted, Hide, null, 44, "PlusTard");
            Ui.Place((RectTransform)later.transform, 0.5f, 0, 0, 150, 460, 104);
            var note = Ui.Label(card.transform, Loc.Get("pass_note"), 30, new Color(0.85f, 0.9f, 1f, 0.9f));
            Ui.Place(note.rectTransform, 0.5f, 0, 0, 60, 880, 44);
        }

        Text Perk(Transform card, float y)
        {
            var check = Ui.Image(card, Art.Circle, Palette.Play, "Coche");
            Ui.Place(check.rectTransform, 0.5f, 1, -350, y, 54, 54);
            var mark = Ui.Icon(check.transform, Art.IconSprite(Icon.Check), "V");
            Ui.Stretch(mark.rectTransform, 10, 10, 10, 10);
            var t = Ui.Title(card, "", 46, Color.white, "Avantage");
            t.alignment = TextAnchor.MiddleLeft;
            Ui.Place(t.rectTransform, 0.5f, 1, -300, y, 680, 60, 0, 0.5f);
            return t;
        }

        public void Open(Profile p, string price, Action onBuy)
        {
            Show();
            _onBuy = onBuy;
            // Les lots les plus rares d'abord ; le premier pas encore atteint est mis en grand.
            var picks = new List<SeasonPath.Reward>();
            int items = 0, coins = 0;
            foreach (var r in SeasonPath.PremiumRewards)
            {
                if (r.Item == null) { coins += r.Coins; continue; }
                items++;
                var it = AvatarCatalog.Get(r.Item);
                if (it != null && Art.ItemIcon(it) != null) picks.Add(r);
            }
            picks.Sort((a, b) =>
            {
                int ra = (int)AvatarCatalog.Get(a.Item).Rarity, rb = (int)AvatarCatalog.Get(b.Item).Rarity;
                return ra != rb ? rb.CompareTo(ra) : a.Tier.CompareTo(b.Tier);
            });
            if (picks.Count > 0)
            {
                var top = AvatarCatalog.Get(picks[0].Item);
                _hero.sprite = Art.ItemIcon(top);
                _heroName.text = top.Name(Loc.Language);
            }
            for (int i = 0; i < Thumbs; i++)
            {
                bool has = i + 1 < picks.Count;
                _thumb[i].transform.parent.gameObject.SetActive(has);
                if (!has) continue;
                _thumb[i].sprite = Art.ItemIcon(AvatarCatalog.Get(picks[i + 1].Item));
                _thumbTier[i].text = Loc.Format("season_tier_tag", picks[i + 1].Tier);
            }
            _perkItems.text = Loc.Format("pass_perk_items", items);
            _perkCoins.text = Loc.Format("pass_perk_coins", Loc.FormatScore(coins));
            int waiting = SeasonPath.PremiumWaiting(p);
            _perkReady.text = waiting > 0 ? Loc.Format("pass_perk_ready", waiting) : Loc.Get("pass_perk_once");
            _price.text = string.IsNullOrEmpty(price) ? Loc.Get("pass_buy") : Loc.Get("pass_buy") + "  " + price;
        }
    }

    /// <summary>
    /// « Tout récupérer » : une fenêtre montre tout ce qu'on vient de gagner, les lots apparaissent un par un, très vite,
    /// avec un petit son chacun. Les pièces sont regroupées en une seule vignette à la fin.
    /// </summary>
    public sealed class LootScreen : UiScreen
    {
        public struct Entry { public Sprite Icon; public string Name; public Color Tint; public bool Legendary; }

        const float Step = 0.11f;
        RectTransform _grid, _card;
        Text _sub;
        float _t;
        int _count, _shown;
        Action _onClose;

        protected override void Build()
        {
            var card = Ui.Card(Safe, "Fenetre");
            _card = card.rectTransform;
            Ui.Place(_card, 0.5f, 0.5f, 0, 10, 980, 1500);
            card.gameObject.AddComponent<PopIn>();
            var title = Ui.Title(card.transform, Loc.Get("loot_title"), 84, Palette.Accent);
            Ui.Place(title.rectTransform, 0.5f, 1, 0, -100, 900, 120);
            _sub = Ui.Label(card.transform, "", 40, ArtCache.Hex("#D8E9FF"));
            Ui.Place(_sub.rectTransform, 0.5f, 1, 0, -184, 900, 56);
            _grid = Ui.Rect("Lots", card.transform);
            Ui.Stretch(_grid, 40, 240, 40, 250);
            var ok = Ui.Button(card.transform, Loc.Get("chest_ok"), Palette.Play, Close, Icon.Check, 58, "Super");
            Ui.Place((RectTransform)ok.transform, 0.5f, 0, 0, 140, 640, 150);
        }

        void Close() { var a = _onClose; Hide(); a?.Invoke(); }

        public void Open(List<Entry> entries, string subtitle, Action onClose = null)
        {
            Show();
            _onClose = onClose;
            _sub.text = subtitle ?? "";
            for (int i = _grid.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(_grid.GetChild(i).gameObject);
            int n = entries.Count;
            const float W = 900f, H = 1010f, Gap = 16f;
            // Le moins de colonnes possible (vignettes les plus grandes) pour que tous les lots tiennent : avec trois
            // colonnes seulement, le dixième lot (souvent les pièces) restait caché derrière un « +2 ».
            int cols = n <= 4 ? Mathf.Max(1, n) : 3, rows;
            float tile, th;
            while (true)
            {
                tile = Mathf.Min((W - (cols - 1) * Gap) / cols, 270f);
                th = tile * 1.08f;
                rows = Mathf.Max(1, Mathf.FloorToInt((H + Gap) / (th + Gap)));
                if (rows * cols >= n || cols >= 5) break;
                cols++;
            }
            rows = Mathf.Min(rows, (n + cols - 1) / cols);
            int shown = Mathf.Min(n, rows * cols);
            float total = rows * th + (rows - 1) * Gap;
            for (int i = 0; i < shown; i++)
            {
                var e = entries[i];
                int c = i % cols, r = i / cols;
                int inRow = Mathf.Min(cols, shown - r * cols);
                var cell = Ui.Image(_grid, Art.Panel, e.Tint, "Lot" + i, true);
                Ui.Place(cell.rectTransform, 0.5f, 0.5f, (c - (inRow - 1) * 0.5f) * (tile + Gap), total * 0.5f - th * 0.5f - r * (th + Gap), tile, th);
                if (e.Legendary) Ui.Ring(cell, ArtCache.Hex("#FFC93C"), 5f);
                var icon = Ui.Icon(cell.transform, e.Icon, "Image");
                icon.preserveAspect = true;
                Ui.Place(icon.rectTransform, 0.5f, 0.5f, 0, tile * 0.1f, tile * 0.62f, tile * 0.62f);
                var name = Ui.Title(cell.transform, i == shown - 1 && shown < n ? "+" + (n - shown + 1) : e.Name, Mathf.RoundToInt(Mathf.Clamp(tile * 0.15f, 26f, 38f)));
                Ui.Place(name.rectTransform, 0.5f, 0, 0, tile * 0.15f, tile - 20, tile * 0.24f);
                PopIn.After(cell.gameObject, 0.3f + i * Step); // en même temps que son petit son (Tick)
            }
            _count = shown; _shown = 0; _t = -0.3f;
        }

        public override void Tick(float dt)
        {
            if (_shown >= _count) return;
            _t += Time.unscaledDeltaTime;
            while (_shown < _count && _t >= _shown * Step)
            {
                App.PlaySfx(Sfx.Pop, Mathf.Min(8, 1 + _shown), 0.5f);
                if (_shown % 2 == 0) App.HapticLight();
                _shown++;
            }
        }
    }
}
