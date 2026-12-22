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
        Text _tier, _xp, _hint;
        Button _claimAll;
        RectTransform _fill;
        ScrollRect _scroll;
        bool _scrollToCurrent;

        const float RowH = 286f, RowClaimH = 386f, CardW = 424f, CardH = 250f, CardX = 292f;
        static readonly Color RailDark = ArtCache.Hex("#17134A"), OrbBlue = ArtCache.Hex("#3B3FC4"), CoinCard = ArtCache.Hex("#4F7BFF");

        protected override void Build()
        {
            // Fond bleu-violet de la direction graphique, halo et rayons qui tournent doucement.
            var bg = Ui.Image(Root, null, ArtCache.Hex("#2A2C9C"), "Fond");
            Ui.Stretch(bg.rectTransform);
            bg.transform.SetAsFirstSibling();
            var halo = Ui.Image(Root, Art.SoftDisc, new Color(0.5f, 0.56f, 1f, 0.5f), "Halo");
            Ui.Place(halo.rectTransform, 0.5f, 1, 0, -700, 1500, 1300);
            halo.transform.SetSiblingIndex(1);
            var rays = Ui.Image(Root, Art.Rays, new Color(1f, 1f, 1f, 0.07f), "Rayons");
            Ui.Place(rays.rectTransform, 0.5f, 1, 0, -700, 1900, 1900);
            rays.transform.SetSiblingIndex(2);
            rays.gameObject.AddComponent<Spin>().Speed = 4f;

            Ambient(new Color(1f, 0.95f, 0.75f, 0.5f));
            BackButton(App.LeaveSeason);
            var title = Ui.Title(Safe, Loc.Format("season_title", SeasonPath.Current), 84);
            Ui.Place(title.rectTransform, 0, 1, 170, -112, 600, 120, 0, 0.5f);
            title.alignment = TextAnchor.MiddleLeft;

            // Carte du haut : pastille ronde du palier, « 340 / 500 XP », barre dorée, rappel.
            var hero = Ui.Card(Safe, "Palier");
            Ui.Place(hero.rectTransform, 0.5f, 1, 0, -200, 1008, 236, 0.5f, 1);
            var orb = Ui.Image(hero.transform, Art.Orb ?? Art.Circle, Palette.Secondary, "Pastille");
            Ui.Place(orb.rectTransform, 0, 0.5f, 28, 0, 168, 168, 0, 0.5f);
            Ui.Ring(orb, Color.white, 5f);
            var niv = Ui.Title(orb.transform, Loc.Get("season_tier_abbr"), 30, Color.white, "Niv");
            Ui.Place(niv.rectTransform, 0.5f, 1, 0, -22, 140, 40, 0.5f, 1);
            _tier = Ui.Title(orb.transform, "", 86, Color.white, "Niveau");
            Ui.Place(_tier.rectTransform, 0.5f, 0.5f, 0, -16, 150, 100);
            _tier.horizontalOverflow = HorizontalWrapMode.Overflow;
            _xp = Ui.Title(hero.transform, "", 58, Color.white, "XP");
            Ui.Place(_xp.rectTransform, 0, 1, 226, -22, 740, 72, 0, 1);
            _xp.alignment = TextAnchor.MiddleLeft;
            _fill = MetaUi.Bar(hero.transform, Art, Palette.Accent, "Barre");
            Ui.Place((RectTransform)_fill.parent, 0, 0.5f, 226, -8, 740, 52, 0, 0.5f);
            var hint = Ui.Label(hero.transform, Loc.Get("season_hint"), 32, Palette.Soft, TextAnchor.MiddleLeft, "Rappel");
            Ui.Place(hint.rectTransform, 0, 0, 226, 22, 760, 48, 0, 0);
            _hint = hint;
            // Plusieurs paliers en attente : un seul bouton les prend tous (au lieu de trente touches).
            _claimAll = Ui.Button(hero.transform, Loc.Get("season_claim_all"), Palette.Play, () =>
            {
                Juice.BurstAt(Safe, _claimAll.transform, 22, new Color(1f, 0.86f, 0.32f, 1f), 900f, 60f);
                App.ClaimAllSeasonTiers();
            }, null, 44, "ToutRecuperer");
            Ui.Place((RectTransform)_claimAll.transform, 0, 0, 226, 10, 520, 84, 0, 0);
            Juice.Sheen(_claimAll, 2.6f, 0.6f);
            _claimAll.gameObject.SetActive(false);

            var area = Ui.Rect("Zone", Safe);
            Ui.Stretch(area, 0, 452, 0, 0);
            _col = Ui.Scroll(area, out _scroll);
            Ui.Column(_col, 0);
            _col.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(0, 0, 24, 80);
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
            _tier.text = tier.ToString();
            MetaUi.FillTo(_fill, SeasonPath.TierFraction(p));
            _xp.text = tier >= SeasonPath.Tiers ? Loc.Get("season_done")
                : Loc.Format("season_xp_count", Math.Max(0, p.seasonXp) % SeasonPath.XpPerTier, SeasonPath.XpPerTier);

            bool many = SeasonPath.Unclaimed(p) >= 2;
            _claimAll.gameObject.SetActive(many);
            _hint.gameObject.SetActive(!many);

            Ui.Clear(_col);
            foreach (var r in SeasonPath.Rewards) Row(r, p, tier);
            // À l'ouverture, les paliers visibles (à partir du palier en cours) arrivent l'un après l'autre.
            if (Opening) Juice.Cascade(_col, Math.Max(0, tier - 2), 0.07f, 7, 0.1f);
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

        /// <summary>
        /// Un palier du chemin : le rail au centre avec sa pastille numérotée (verte et cochée une fois récupéré, dorée
        /// quand il est à prendre), et la carte de la récompense tantôt à gauche, tantôt à droite, dans la couleur de sa
        /// rareté. L'objet est montré seul, en grand.
        /// </summary>
        void Row(SeasonPath.Reward r, Profile p, int tier)
        {
            bool reached = r.Tier <= tier, claimed = p.seasonClaimed.Contains(r.Tier), claim = reached && !claimed;
            var item = r.Item != null ? AvatarCatalog.Get(r.Item) : null;
            float h = claim ? RowClaimH : RowH;
            var row = Ui.Rect("Palier" + r.Tier, _col);
            var le = row.gameObject.AddComponent<LayoutElement>();
            le.minHeight = le.preferredHeight = h;

            // Rail : doré jusqu'au palier atteint, sombre ensuite.
            var rail = Ui.Image(row, Art.Pixel, r.Tier <= tier ? Palette.Accent : RailDark, "Rail");
            Ui.Place(rail.rectTransform, 0.5f, 0.5f, 0, 0, 26, h + 2);
            float cy = h * 0.5f - RowH * 0.5f; // la pastille et la carte restent en haut d'une ligne plus haute
            var disc = Ui.Image(row, Art.Orb ?? Art.Circle, claimed ? Palette.Play : claim ? Palette.Accent : OrbBlue, "Numero");
            Ui.Place(disc.rectTransform, 0.5f, 0.5f, 0, cy, claim ? 136 : 116, claim ? 136 : 116);
            Ui.Ring(disc, claim ? Color.white : RailDark, 5f);
            if (claim) disc.gameObject.AddComponent<Pulse>().Amount = 0.06f; // le palier à prendre bat doucement
            if (claimed)
            {
                var ok = Ui.Icon(disc.transform, Art.IconSprite(Icon.Check), "Fait");
                Ui.Place(ok.rectTransform, 0.5f, 0.5f, 0, 0, 64, 64);
            }
            else
            {
                var num = Ui.Title(disc.transform, r.Tier.ToString(), claim ? 68 : 58, Color.white);
                Ui.Stretch(num.rectTransform, 0, 0, 0, 4);
                num.horizontalOverflow = HorizontalWrapMode.Overflow;
            }

            // Carte de la récompense.
            float side = r.Tier % 2 == 1 ? -1f : 1f;
            var card = Ui.Card(row, "Carte");
            Ui.Place(card.rectTransform, 0.5f, 0.5f, side * CardX, cy, CardW, CardH);
            Color tint = item != null ? CollectionScreen.RarityColor(item.Rarity) : CoinCard;
            if (claimed) tint = Color.Lerp(tint, ArtCache.Hex("#2A2C6E"), 0.72f);
            Ui.Surface(card, tint);
            Sprite icon = item != null ? (Art.ItemIcon(item) ?? Art.IconSprite(Icon.Star)) : Art.CoinPile(r.Coins >= 400 ? 6 : r.Coins >= 150 ? 3 : 2);
            // Du relief : un reflet clair sur le haut de la carte et une lueur derrière l'objet, montré en grand.
            var shine = Ui.Image(card.transform, Art.Pill, new Color(1, 1, 1, claimed ? 0.05f : 0.16f), "Reflet", true);
            Ui.Place(shine.rectTransform, 0.5f, 1, 0, -10, CardW - 28, CardH * 0.42f, 0.5f, 1);
            var glow = Ui.Image(card.transform, Art.SoftDisc, new Color(1, 1, 1, claimed ? 0.06f : 0.28f), "Lueur");
            Ui.Place(glow.rectTransform, 0.5f, 1, 0, 6, 250, 190, 0.5f, 1);
            var ic = Ui.Icon(card.transform, icon, "Recompense");
            ic.preserveAspect = true;
            Ui.Place(ic.rectTransform, 0.5f, 1, 0, -14, 210, 156, 0.5f, 1);
            if (claimed) ic.color = new Color(1, 1, 1, 0.45f);
            string label = item != null ? item.Name(Loc.Language) : Loc.Format("wheel_prize_coins", Loc.FormatScore(r.Coins));
            var t = Ui.Title(card.transform, label, 44, claimed ? new Color(1, 1, 1, 0.55f) : Color.white, "Nom");
            Ui.Place(t.rectTransform, 0.5f, 0, 0, 16, CardW - 36, 56, 0.5f, 0);

            if (claimed)
            {
                var ok = Ui.Icon(card.transform, Art.IconSprite(Icon.Check), "Recupere");
                Ui.Place(ok.rectTransform, 0.5f, 1, 0, -48, 96, 96, 0.5f, 1);
            }
            else if (claim)
            {
                var bt = MetaUi.Badge(card.transform, Art, out var badge);
                Ui.Place((RectTransform)badge.transform, 1, 1, 14, 14, 58, 58, 1, 1);
                bt.text = "!";
                int tierNo = r.Tier;
                Button b = null;
                b = Ui.Button(row, Loc.Get("season_claim"), Palette.Play, () =>
                {
                    // Gerbe dorée à l'endroit de la carte, posée sur l'écran (la ligne est reconstruite juste après).
                    Juice.BurstAt(Safe, card.transform, 16, new Color(1f, 0.86f, 0.32f, 1f), 760f, 54f);
                    App.ClaimSeasonTier(tierNo);
                }, null, 44, "Recuperer");
                Juice.Sheen(b, 2.6f, 0.6f);
                // La récompense à prendre s'agite sur sa carte.
                var wg = ic.gameObject.AddComponent<Wiggle>(); wg.Period = 2.6f; wg.Angle = 7f;
                Ui.Place((RectTransform)b.transform, 0.5f, 0.5f, side * CardX, cy - CardH * 0.5f - 54, 300, 96);
                b.gameObject.AddComponent<Pulse>().Amount = 0.03f;
            }
            else
            {
                var lk = Ui.Image(card.transform, Art.Orb ?? Art.Circle, OrbBlue, "Verrou");
                Ui.Place(lk.rectTransform, 0, 1, -12, 12, 62, 62, 0, 1);
                Ui.Ring(lk, Color.white, 3f);
                var li = Ui.Icon(lk.transform, Art.IconSprite(Icon.Lock), "Cadenas");
                Ui.Place(li.rectTransform, 0.5f, 0.5f, 0, 0, 34, 34);
            }
        }
    }
}
