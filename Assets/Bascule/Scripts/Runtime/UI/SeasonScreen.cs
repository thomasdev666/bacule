using System;
using Bascule.Core;
using Bascule.Services;
using UnityEngine;
using UnityEngine.UI;

namespace Bascule.UI
{
    /// <summary>
    /// Parcours de la saison : 30 paliers gagnés avec l'XP des parties, entièrement gratuits (aucun passe payant).
    /// Chaque palier donne des pièces ou une pièce d'avatar exclusive ; « Récupérer » quand il est atteint.
    /// </summary>
    public sealed class SeasonScreen : UiScreen
    {
        RectTransform _col;
        Text _tier, _xp;
        RectTransform _fill;
        ScrollRect _scroll;
        bool _scrollToCurrent;

        protected override void Build()
        {
            var bg = Ui.Image(Root, null, ArtCache.Hex("#1A1440"), "Fond");
            Ui.Stretch(bg.rectTransform);
            bg.transform.SetAsFirstSibling();
            var halo = Ui.Image(Root, Art.SoftDisc, new Color(1f, 0.75f, 0.2f, 0.25f), "Halo");
            Ui.Place(halo.rectTransform, 0.5f, 1, 0, -300, 1300, 800);
            halo.transform.SetSiblingIndex(1);

            BackButton(App.ShowAvatar);
            var title = Ui.Title(Safe, Loc.Format("season_title", SeasonPath.Current), 76);
            Ui.Place(title.rectTransform, 0.5f, 1, 40, -112, 700, 120);

            // Carte du haut : palier atteint, barre de progression, rappel « gratuit ».
            var hero = Ui.Card(Safe, "Palier");
            Ui.Place(hero.rectTransform, 0.5f, 1, 0, -230, 1008, 250, 0.5f, 1);
            var crest = Ui.Image(hero.transform, Art.LeagueCrest(3), Color.white, "Blason");
            crest.preserveAspect = true;
            Ui.Place(crest.rectTransform, 0, 0.5f, 40, 0, 170, 190, 0, 0.5f);
            _tier = Ui.Title(hero.transform, "", 60, Palette.Accent, "Niveau");
            Ui.Place(_tier.rectTransform, 0, 1, 236, -30, 720, 80, 0, 1);
            _tier.alignment = TextAnchor.MiddleLeft;
            _fill = MetaUi.Bar(hero.transform, Art, Palette.Accent, "Barre");
            Ui.Place((RectTransform)_fill.parent, 0, 0.5f, 240, -8, 700, 34, 0, 0.5f);
            _xp = Ui.Label(hero.transform, "", 34, Palette.Soft, TextAnchor.MiddleLeft, "XP");
            Ui.Place(_xp.rectTransform, 0, 0, 240, 22, 720, 56, 0, 0);

            var area = Ui.Rect("Zone", Safe);
            Ui.Stretch(area, 24, 500, 24, 20);
            _col = Ui.Scroll(area, out _scroll);
            Ui.Column(_col, 14);
            _col.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(0, 0, 0, 40);
            Ui.ClearOfFade(_col.GetComponent<VerticalLayoutGroup>());
        }

        public override void Show()
        {
            _scrollToCurrent = true;
            base.Show();
        }

        public override void Refresh()
        {
            var p = App.Profile;
            int tier = SeasonPath.Tier(p);
            _tier.text = Loc.Format("season_tier_long", tier, SeasonPath.Tiers);
            MetaUi.SetFill(_fill, SeasonPath.TierFraction(p));
            _xp.text = tier >= SeasonPath.Tiers ? Loc.Get("season_done")
                : Loc.Format("season_xp", Loc.FormatScore(SeasonPath.XpPerTier - (Math.Max(0, p.seasonXp) % SeasonPath.XpPerTier)));

            Ui.Clear(_col);
            foreach (var r in SeasonPath.Rewards) Row(r, p, tier);
        }

        public override void Tick(float dt)
        {
            if (!_scrollToCurrent || _scroll == null) return;
            _scrollToCurrent = false;
            // On arrive sur le prochain palier à récupérer (ou à atteindre).
            int target = Math.Max(0, Math.Min(SeasonPath.Tiers - 1, SeasonPath.Tier(App.Profile) - 1));
            Canvas.ForceUpdateCanvases();
            _scroll.verticalNormalizedPosition = 1f - target / (float)Math.Max(1, SeasonPath.Tiers - 1);
        }

        void Row(SeasonPath.Reward r, Profile p, int tier)
        {
            bool reached = r.Tier <= tier, claimed = p.seasonClaimed.Contains(r.Tier);
            var item = r.Item != null ? AvatarCatalog.Get(r.Item) : null;
            var card = Ui.Card(_col, "Palier" + r.Tier);
            Ui.Size(card, 170);
            if (reached && !claimed) Ui.Surface(card, Palette.Now);
            else if (item != null) Ui.Surface(card, ArtCache.Hex("#5A3FC0"));

            // Numéro du palier dans une pastille.
            var disc = Ui.Image(card.transform, Art.Circle, reached ? Palette.Accent : ArtCache.Hex("#3A3F72"), "Numero");
            Ui.Place(disc.rectTransform, 0, 0.5f, 30, 0, 104, 104, 0, 0.5f);
            Ui.Ring(disc, Color.white, 3.5f);
            var num = Ui.Title(disc.transform, r.Tier.ToString(), 46, reached ? Palette.InkDark : Palette.Ink);
            Ui.Stretch(num.rectTransform);

            // La récompense : la pièce seule, ou le tas de pièces.
            Sprite icon = item != null ? (Art.ItemIcon(item) ?? Art.IconSprite(Icon.Star)) : Art.CoinPile(r.Coins >= 400 ? 6 : r.Coins >= 150 ? 3 : 2);
            var ic = Ui.Icon(card.transform, icon, "Recompense");
            ic.preserveAspect = true;
            Ui.Place(ic.rectTransform, 0, 0.5f, 160, 0, 130, 130, 0, 0.5f);
            string label = item != null ? item.Name(Loc.Language) : Loc.Format("wheel_prize_coins", Loc.FormatScore(r.Coins));
            var t = Ui.Label(card.transform, label, 44, Palette.Ink, TextAnchor.MiddleLeft, "Nom");
            t.fontStyle = FontStyle.Bold;
            Ui.Place(t.rectTransform, 0, 0.5f, 310, item != null ? 18 : 0, 380, 64, 0, 0.5f);
            if (item != null)
            {
                var ex = Ui.Label(card.transform, Loc.Get("season_exclusive"), 30, Palette.Accent, TextAnchor.MiddleLeft, "Exclusif");
                Ui.Place(ex.rectTransform, 0, 0.5f, 310, -30, 380, 44, 0, 0.5f);
            }

            if (claimed)
            {
                var ok = Ui.Icon(card.transform, Art.IconSprite(Icon.Check), "Recupere");
                Ui.Place(ok.rectTransform, 1, 0.5f, -70, 0, 84, 84, 1, 0.5f);
            }
            else if (reached)
            {
                int tierNo = r.Tier;
                var b = Ui.Button(card.transform, Loc.Get("season_claim"), Palette.Play, () => App.ClaimSeasonTier(tierNo), null, 40, "Recuperer");
                Ui.Place((RectTransform)b.transform, 1, 0.5f, -20, 0, 280, 120, 1, 0.5f);
                b.gameObject.AddComponent<Pulse>().Amount = 0.03f;
            }
            else
            {
                var lk = Ui.Icon(card.transform, Art.IconSprite(Icon.Lock), "Verrou");
                Ui.Place(lk.rectTransform, 1, 0.5f, -76, 0, 70, 70, 1, 0.5f);
                lk.color = new Color(1, 1, 1, 0.55f);
            }
        }
    }
}
