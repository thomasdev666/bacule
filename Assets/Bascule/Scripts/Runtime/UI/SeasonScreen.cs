using System;
using Bascule.Core;
using Bascule.Services;
using UnityEngine;
using UnityEngine.UI;

namespace Bascule.UI
{
    /// <summary>
    /// Passe de saison à deux voies : 30 paliers gagnés avec l'XP des parties. À gauche la voie gratuite (pour tout le
    /// monde), à droite la voie Premium (achat unique par saison, que du style). Chaque palier donne des pièces ou une
    /// pièce d'avatar ; « Récupérer » quand il est atteint.
    /// </summary>
    public sealed class SeasonScreen : UiScreen
    {
        RectTransform _col, _headers, _area;
        Text _tier, _xp, _hint, _passSub, _passPrice;
        Button _claimAll, _passBuy;
        GameObject _passOffer, _passActive, _premiumLock;
        RectTransform _fill;
        Image _orb, _nextIcon;
        Text _freeCount, _paidCount, _nextTag;
        GameObject _nextBox;
        int _nextTier;
        ScrollRect _scroll;
        bool _scrollToCurrent;

        const float RowH = 286f, RowClaimH = 386f, CardW = 424f, CardH = 250f, CardX = 292f, BarW = 540f;
        static readonly Color RailDark = ArtCache.Hex("#17134A"), OrbBlue = ArtCache.Hex("#3B3FC4"), CoinCard = ArtCache.Hex("#4F7BFF");
        // Voie Premium : or chaud (bandeau, liseré des cartes) et violet profond (cartes de pièces).
        static readonly Color Gold = ArtCache.Hex("#FFC93C"), GoldDeep = ArtCache.Hex("#E08A00"), PremiumCard = ArtCache.Hex("#7A3FE0"), GoldInk = ArtCache.Hex("#4A2A00");

        protected override void Build()
        {
            // Fond bleu-violet de la direction graphique, halo et rayons qui tournent doucement.
            var bg = Ui.Image(Root, null, ArtCache.Hex("#2A2C9C"), "Fond");
            Ui.Stretch(bg.rectTransform);
            bg.transform.SetAsFirstSibling();
            var halo = Ui.Image(Root, Art.SoftDisc, new Color(0.5f, 0.56f, 1f, 0.5f), "Halo");
            Ui.Place(halo.rectTransform, 0.5f, 1, 0, -700, 1500, 1300);
            halo.transform.SetSiblingIndex(1);
            var rays = Ui.Image(Root, Art.Rays, new Color(1f, 1f, 1f, 0.15f), "Rayons");
            halo.gameObject.AddComponent<Pulse>().Amount = 0.08f;
            Ui.Place(rays.rectTransform, 0.5f, 1, 0, -700, 1900, 1900);
            rays.transform.SetSiblingIndex(2);
            rays.gameObject.AddComponent<Spin>().Speed = 9f;

            // Fond vivant : beaucoup de poussières dorées qui montent, bien visibles.
            Ambient(new Color(1f, 0.93f, 0.6f, 0.9f), 34);
            BackButton(App.LeaveSeason);
            var title = Ui.Title(Safe, Loc.Format("season_title", SeasonPath.Current), 84);
            Ui.Place(title.rectTransform, 0, 1, 214, -116, 600, 120, 0, 0.5f);
            title.alignment = TextAnchor.MiddleLeft;

            // Carte du haut : pastille ronde du palier, « 340 / 500 XP », barre dorée, rappel.
            var hero = Ui.Card(Safe, "Palier");
            Ui.Place(hero.rectTransform, 0.5f, 1, 0, -200, 1008, 236, 0.5f, 1);
            var orb = Ui.Image(hero.transform, Art.Orb ?? Art.Circle, Palette.Secondary, "Pastille");
            Ui.Place(orb.rectTransform, 0, 0.5f, 28, 0, 168, 168, 0, 0.5f);
            Ui.Ring(orb, Color.white, 5f);
            _orb = orb;
            var niv = Ui.Title(orb.transform, Loc.Get("season_tier_abbr"), 30, Color.white, "Niv");
            Ui.Place(niv.rectTransform, 0.5f, 1, 0, -22, 140, 40, 0.5f, 1);
            _tier = Ui.Title(orb.transform, "", 86, Color.white, "Niveau");
            Ui.Place(_tier.rectTransform, 0.5f, 0.5f, 0, -16, 150, 100);
            _tier.horizontalOverflow = HorizontalWrapMode.Overflow;
            _xp = Ui.Title(hero.transform, "", 58, Color.white, "XP");
            Ui.Place(_xp.rectTransform, 0, 1, 226, -22, BarW, 72, 0, 1);
            _xp.alignment = TextAnchor.MiddleLeft;
            _fill = MetaUi.Bar(hero.transform, Art, Palette.Accent, "Barre");
            Ui.Place((RectTransform)_fill.parent, 0, 0.5f, 226, 4, BarW, 46, 0, 0.5f);
            var hint = Ui.Label(hero.transform, Loc.Get("season_hint"), 32, Palette.Soft, TextAnchor.MiddleLeft, "Rappel");
            Ui.Place(hint.rectTransform, 0, 0, 226, 22, BarW, 48, 0, 0);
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

            // Le prochain gros lot, mis en vitrine à droite : des rayons dorés tournent derrière, il se balance doucement.
            // Un toucher fait défiler le chemin jusqu'à son palier.
            var box = Ui.Rect("ProchainLot", hero.transform);
            Ui.Place(box, 1, 0.5f, -22, 0, 196, 204, 1, 0.5f);
            _nextBox = box.gameObject;
            var boxRays = Ui.Image(box, Art.Rays, new Color(1f, 0.86f, 0.35f, 0.5f), "Rayons");
            Ui.Place(boxRays.rectTransform, 0.5f, 0.5f, 0, 0, 230, 230);
            boxRays.gameObject.AddComponent<Spin>().Speed = 16f;
            var boxGlow = Ui.Image(box, Art.SoftDisc, new Color(1f, 0.93f, 0.6f, 0.55f), "Lueur");
            Ui.Place(boxGlow.rectTransform, 0.5f, 0.5f, 0, 0, 200, 200);
            boxGlow.gameObject.AddComponent<Pulse>().Amount = 0.07f;
            _nextIcon = Ui.Icon(box, Art.IconSprite(Icon.Star), "Lot");
            _nextIcon.preserveAspect = true;
            Ui.Place(_nextIcon.rectTransform, 0.5f, 0.5f, 0, 14, 156, 156);
            var nw = _nextIcon.gameObject.AddComponent<Wiggle>(); nw.Period = 3f; nw.Angle = 6f;
            // Étiquette : à quel palier on le gagne.
            var tag = Ui.Image(box, Art.Pill, GoldDeep, "Etiquette", true);
            Ui.Place(tag.rectTransform, 0.5f, 0, 0, -6, 184, 50, 0.5f, 0);
            Ui.Ring(tag, Color.white, 3f);
            _nextTag = Ui.Title(tag.transform, "Palier 10", 32, Color.white, "Palier");
            Ui.Stretch(_nextTag.rectTransform, 10, 0, 10, 2);
            var boxHit = Ui.Image(box, null, new Color(0, 0, 0, 0), "Toucher");
            Ui.Stretch(boxHit.rectTransform);
            boxHit.raycastTarget = true;
            var boxBtn = boxHit.gameObject.AddComponent<Button>();
            var bn = boxBtn.navigation; bn.mode = Navigation.Mode.None; boxBtn.navigation = bn;
            boxBtn.transition = Selectable.Transition.None;
            boxBtn.onClick.AddListener(() => { Ui.Click?.Invoke(); ScrollTo(_nextTier); });
            box.gameObject.AddComponent<PressScale>().Depth = 0.94f;

            // Bandeau du passe Premium : couronne, ce qu'il apporte, prix du magasin. Une fois acheté : « Premium actif ».
            var offer = Ui.Image(Safe, Art.Panel, GoldDeep, "PassePremium", true);
            Ui.Place(offer.rectTransform, 0.5f, 1, 0, -452, 1008, 168, 0.5f, 1);
            _passOffer = offer.gameObject;
            var offerShine = Ui.Image(offer.transform, Art.Pill, new Color(1f, 1f, 1f, 0.22f), "Reflet", true);
            Ui.Place(offerShine.rectTransform, 0.5f, 1, 0, -10, 980, 66, 0.5f, 1);
            var crownDisc = Ui.Image(offer.transform, Art.Orb ?? Art.Circle, Gold, "Couronne");
            Ui.Place(crownDisc.rectTransform, 0, 0.5f, 24, 0, 124, 124, 0, 0.5f);
            Ui.Ring(crownDisc, Color.white, 4f);
            var crown = Ui.Icon(crownDisc.transform, Art.IconSprite(Icon.Crown), "Icone");
            Ui.Place(crown.rectTransform, 0.5f, 0.5f, 0, 2, 78, 78);
            crown.color = GoldInk;
            var wig = crownDisc.gameObject.AddComponent<Wiggle>(); wig.Period = 3.4f; wig.Angle = 6f;
            var passTitle = Ui.Title(offer.transform, Loc.Get("pass_unlock"), 56, Color.white, "Titre");
            Ui.Place(passTitle.rectTransform, 0, 1, 170, -20, 470, 68, 0, 1);
            passTitle.alignment = TextAnchor.MiddleLeft;
            _passSub = Ui.Label(offer.transform, Loc.Get("pass_unlock_sub"), 34, new Color(1f, 0.97f, 0.86f, 1f), TextAnchor.MiddleLeft, "Detail");
            Ui.Place(_passSub.rectTransform, 0, 0, 170, 22, 480, 52, 0, 0);
            _passBuy = Ui.Button(offer.transform, "2,99 €", Palette.Play, App.OfferSeasonPass, null, 54, "Acheter");
            Ui.Place((RectTransform)_passBuy.transform, 1, 0.5f, -24, 0, 316, 132, 1, 0.5f);
            _passPrice = Ui.ButtonLabel(_passBuy);
            Juice.Sheen(_passBuy, 2.8f, 0.9f);
            _passBuy.gameObject.AddComponent<Pulse>().Amount = 0.03f;

            var active = Ui.Image(Safe, Art.Pill, GoldDeep, "PremiumActif", true);
            Ui.Place(active.rectTransform, 0.5f, 1, 0, -452, 1008, 84, 0.5f, 1);
            _passActive = active.gameObject;
            var activeIcon = Ui.Icon(active.transform, Art.IconSprite(Icon.Crown), "Icone");
            Ui.Place(activeIcon.rectTransform, 0.5f, 0.5f, -190, 0, 56, 56);
            var activeText = Ui.Title(active.transform, Loc.Get("pass_active"), 44, Color.white, "Texte");
            Ui.Place(activeText.rectTransform, 0.5f, 0.5f, 30, 0, 380, 60);

            // En-têtes des deux voies, au-dessus de la liste (leur position suit la hauteur du bandeau : voir Refresh).
            _headers = Ui.Rect("Voies", Safe);
            var free = Ui.Image(_headers, Art.Pill, OrbBlue, "Gratuit", true);
            Ui.Place(free.rectTransform, 0.5f, 0.5f, -CardX, 0, CardW, 68);
            Ui.Ring(free, new Color(1f, 1f, 1f, 0.5f), 3f);
            var freeText = Ui.Title(free.transform, Loc.Get("pass_free"), 40, Color.white);
            Ui.Stretch(freeText.rectTransform, 24, 0, 150, 2);
            _freeCount = Ui.Title(free.transform, "0/30", 36, new Color(1f, 1f, 1f, 0.85f), "Compte");
            Ui.Place(_freeCount.rectTransform, 1, 0.5f, -22, 2, 130, 52, 1, 0.5f);
            _freeCount.alignment = TextAnchor.MiddleRight;
            var prem = Ui.Image(_headers, Art.Pill, Gold, "Premium", true);
            Ui.Place(prem.rectTransform, 0.5f, 0.5f, CardX, 0, CardW, 68);
            Ui.Ring(prem, Color.white, 3f);
            var premText = Ui.Plain(Ui.Title(prem.transform, Loc.Get("pass_premium"), 40, GoldInk));
            Ui.Stretch(premText.rectTransform, 76, 0, 150, 2);
            _paidCount = Ui.Plain(Ui.Title(prem.transform, "0/30", 36, GoldInk, "Compte"));
            Ui.Place(_paidCount.rectTransform, 1, 0.5f, -22, 2, 130, 52, 1, 0.5f);
            _paidCount.alignment = TextAnchor.MiddleRight;
            var premCrown = Ui.Icon(prem.transform, Art.IconSprite(Icon.Crown), "Couronne");
            Ui.Place(premCrown.rectTransform, 0, 0.5f, 22, 0, 44, 44, 0, 0.5f);
            premCrown.color = GoldInk;
            var premLock = Ui.Icon(prem.transform, Art.IconSprite(Icon.Lock), "Cadenas");
            Ui.Place(premLock.rectTransform, 1, 0.5f, -22, 0, 38, 38, 1, 0.5f);
            premLock.color = GoldInk;
            _premiumLock = premLock.gameObject;

            _area = Ui.Rect("Zone", Safe);
            var area = _area;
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

            // Vitrine : le prochain gros lot (légendaire d'abord, sinon le prochain objet), et son palier dans le rappel.
            var next = NextBig(tier);
            _nextTier = next != null ? next.Tier : 0;
            _nextBox.SetActive(next != null);
            // Sans vitrine (chemin terminé), le texte reprend toute la largeur.
            Ui.Place(_xp.rectTransform, 0, 1, 226, -22, next != null ? BarW : 740, 72, 0, 1);
            if (next != null)
            {
                var it = AvatarCatalog.Get(next.Item);
                _nextIcon.sprite = Art.ItemIcon(it) ?? Art.IconSprite(Icon.Star);
                _hint.text = Loc.Format("season_next", next.Tier, it.Name(Loc.Language));
                _nextTag.text = Loc.Format("season_tier_tag", next.Tier);
            }
            else _hint.text = Loc.Get("season_hint");
            _freeCount.text = p.seasonClaimed.Count + "/" + SeasonPath.Tiers;
            // Lots en attente : le palier fête l'arrivée sur l'écran.
            if (Opening && SeasonPath.Unclaimed(p) > 0 && !Juice.Calm)
                Juice.BurstAt(Safe, _orb.transform, 18, new Color(1f, 0.86f, 0.32f, 1f), 700f, 50f);

            // Passe Premium : l'offre (avec le vrai prix du magasin) ou la bande « Premium actif », plus fine.
            bool premium = SeasonPath.HasPremium(p);
            _passOffer.SetActive(!premium);
            _passActive.SetActive(premium);
            _premiumLock.SetActive(!premium);
            _paidCount.gameObject.SetActive(premium);
            _paidCount.text = p.seasonClaimedPremium.Count + "/" + SeasonPath.Tiers;
            if (!premium)
            {
                int waiting = SeasonPath.PremiumWaiting(p);
                _passSub.text = waiting > 0 ? Loc.Format("pass_waiting", waiting) : Loc.Get("pass_unlock_sub");
                string price = App.Purchases.Price(Shop.CurrentPass);
                if (_passPrice != null && !string.IsNullOrEmpty(price)) _passPrice.text = price;
            }
            float top = 452f + (premium ? 84f : 168f) + 14f;
            Ui.Place(_headers, 0.5f, 1, 0, -top, 1008, 68, 0.5f, 1);
            Ui.Stretch(_area, 0, top + 78f, 0, 0);

            Ui.Clear(_col);
            for (int i = 0; i < SeasonPath.Rewards.Count; i++) Row(SeasonPath.Rewards[i], SeasonPath.PremiumRewards[i], p, tier, premium);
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

        /// <summary>Fait défiler le chemin jusqu'à un palier (vitrine du prochain gros lot).</summary>
        void ScrollTo(int tier)
        {
            if (_scroll == null || tier <= 0) return;
            _scroll.StopMovement();
            _scroll.verticalNormalizedPosition = 1f - Mathf.Clamp01((tier - 1.5f) / Math.Max(1, SeasonPath.Tiers - 1));
        }

        /// <summary>
        /// Le prochain gros lot après le palier atteint : le premier objet légendaire (voie Premium d'abord), sinon le
        /// premier objet tout court. Null quand tout le chemin est parcouru.
        /// </summary>
        static SeasonPath.Reward NextBig(int tier)
        {
            SeasonPath.Reward first = null;
            for (int i = tier; i < SeasonPath.Tiers; i++)
            {
                var paid = SeasonPath.PremiumRewards[i];
                var free = SeasonPath.Rewards[i];
                foreach (var r in new[] { paid, free })
                {
                    if (r.Item == null) continue;
                    var it = AvatarCatalog.Get(r.Item);
                    if (it == null) continue;
                    if (it.Rarity == Rarity.Legendary) return r;
                    if (first == null) first = r;
                }
            }
            return first;
        }

        /// <summary>
        /// Un palier du chemin : le rail au centre avec sa pastille numérotée (dorée quand il est atteint), le lot de la
        /// voie gratuite à gauche et celui de la voie Premium à droite, chacun dans la couleur de sa rareté.
        /// </summary>
        void Row(SeasonPath.Reward free, SeasonPath.Reward paid, Profile p, int tier, bool premium)
        {
            bool reached = free.Tier <= tier;
            bool freeClaimed = p.seasonClaimed.Contains(free.Tier), paidClaimed = p.seasonClaimedPremium.Contains(paid.Tier);
            bool freeClaim = reached && !freeClaimed, paidClaim = reached && premium && !paidClaimed;
            bool claim = freeClaim || paidClaim;
            float h = claim ? RowClaimH : RowH;
            var row = Ui.Rect("Palier" + free.Tier, _col);
            var le = row.gameObject.AddComponent<LayoutElement>();
            le.minHeight = le.preferredHeight = h;

            // Rail : doré jusqu'au palier atteint, sombre ensuite.
            var rail = Ui.Image(row, Art.Pixel, reached ? Palette.Accent : RailDark, "Rail");
            Ui.Place(rail.rectTransform, 0.5f, 0.5f, 0, 0, 22, h + 2);
            float cy = h * 0.5f - RowH * 0.5f; // la pastille et les cartes restent en haut d'une ligne plus haute
            bool milestone = free.Tier % 5 == 0, isNext = free.Tier == tier + 1;
            if (milestone)
            {
                // Palier d'étape (5, 10, 15…) : une bande de lumière dorée derrière toute la ligne.
                var band = Ui.Image(row, Art.SoftDisc, new Color(1f, 0.82f, 0.3f, reached ? 0.2f : 0.13f), "Etape");
                Ui.Place(band.rectTransform, 0.5f, 0.5f, 0, cy, 1240, CardH + 150);
                band.transform.SetAsFirstSibling();
            }
            if (isNext)
            {
                // Le rail se remplit vers le prochain palier, au rythme de l'XP : une tête lumineuse marque où on en est.
                float len = (h * 0.5f - cy) * Mathf.Clamp01(SeasonPath.TierFraction(p));
                var prog = Ui.Image(row, Art.Pixel, Palette.Accent, "Avance");
                Ui.Place(prog.rectTransform, 0.5f, 1, 0, 1, 22, len + 1, 0.5f, 1);
                var head = Ui.Image(row, Art.SoftDisc, new Color(1f, 0.95f, 0.6f, 0.95f), "Tete");
                Ui.Place(head.rectTransform, 0.5f, 1, 0, -len, 64, 64);
                head.gameObject.AddComponent<Pulse>().Amount = 0.18f;
            }
            bool done = freeClaimed && (paidClaimed || !premium);
            var disc = Ui.Image(row, Art.Orb ?? Art.Circle, done && reached ? Palette.Play : reached ? Palette.Accent : OrbBlue, "Numero");
            float ds = milestone ? 124 : claim ? 112 : 100;
            Ui.Place(disc.rectTransform, 0.5f, 0.5f, 0, cy, ds, ds);
            Ui.Ring(disc, reached ? Color.white : milestone ? Gold : RailDark, milestone ? 7f : 5f);
            if (claim) disc.gameObject.AddComponent<Pulse>().Amount = 0.06f; // le palier à prendre bat doucement
            else if (isNext) disc.gameObject.AddComponent<Pulse>().Amount = 0.035f; // le prochain palier aussi, plus discrètement
            // Toujours blanc à contour sombre : un chiffre brun à contour sombre sur la pastille dorée ne se lisait pas.
            var num = Ui.Title(disc.transform, free.Tier.ToString(), milestone ? 60 : claim ? 56 : 50, Color.white);
            Ui.Stretch(num.rectTransform, 0, 0, 0, 4);
            num.horizontalOverflow = HorizontalWrapMode.Overflow;

            RewardCard(row, free, -1f, cy, freeClaimed, freeClaim, false, false);
            RewardCard(row, paid, 1f, cy, paidClaimed, paidClaim, true, !premium);
        }

        /// <summary>
        /// La carte d'un lot. Premium : liseré doré et petite couronne ; sans le passe, la carte reste bien visible (on
        /// voit ce qu'on gagnerait) avec un cadenas doré, et un toucher ouvre l'offre du passe.
        /// </summary>
        void RewardCard(RectTransform row, SeasonPath.Reward r, float side, float cy, bool claimed, bool claim, bool premiumTrack, bool passLocked)
        {
            var item = r.Item != null ? AvatarCatalog.Get(r.Item) : null;
            if (claim)
            {
                // Lot à prendre : un halo doré bat derrière la carte.
                var halo = Ui.Image(row, Art.SoftDisc, new Color(1f, 0.86f, 0.35f, 0.6f), "Halo");
                Ui.Place(halo.rectTransform, 0.5f, 0.5f, side * CardX, cy, CardW + 150, CardH + 150);
                halo.gameObject.AddComponent<Pulse>().Amount = 0.06f;
            }
            if (premiumTrack)
            {
                // Liseré doré de la voie Premium : une seule plaque arrondie derrière la carte. Un Ui.Ring empile une
                // vingtaine de copies de la carte : au bord de la liste, elles se cumulaient et annulaient le fondu
                // (la carte arrivait d'un coup sous les pastilles).
                var rim = DuelUi.Rounded(row, claimed ? new Color(1f, 0.79f, 0.24f, 0.45f) : Gold, 67f, "Lisere");
                Ui.Place(rim.rectTransform, 0.5f, 0.5f, side * CardX, cy, CardW + 10, CardH + 10);
                rim.raycastTarget = false;
            }
            var card = Ui.Card(row, premiumTrack ? "CartePremium" : "Carte");
            Ui.Place(card.rectTransform, 0.5f, 0.5f, side * CardX, cy, CardW, CardH);
            Color tint = item != null ? CollectionScreen.RarityColor(item.Rarity) : premiumTrack ? PremiumCard : CoinCard;
            if (claimed) tint = Color.Lerp(tint, ArtCache.Hex("#2A2C6E"), 0.72f);
            Ui.Surface(card, tint);
            Sprite icon = item != null ? (Art.ItemIcon(item) ?? Art.IconSprite(Icon.Star)) : Art.CoinPile(r.Coins >= 400 ? 6 : r.Coins >= 150 ? 3 : 2);
            // Du relief : un reflet clair sur le haut de la carte et une lueur derrière l'objet, montré en grand.
            var shine = Ui.Image(card.transform, Art.Pill, new Color(1, 1, 1, claimed ? 0.05f : 0.16f), "Reflet", true);
            Ui.Place(shine.rectTransform, 0.5f, 1, 0, -10, CardW - 28, CardH * 0.42f, 0.5f, 1);
            var glow = Ui.Image(card.transform, Art.SoftDisc, premiumTrack ? new Color(1f, 0.9f, 0.55f, claimed ? 0.06f : 0.36f) : new Color(1, 1, 1, claimed ? 0.06f : 0.28f), "Lueur");
            Ui.Place(glow.rectTransform, 0.5f, 1, 0, 6, 250, 190, 0.5f, 1);
            if (item != null && item.Rarity == Rarity.Legendary && !claimed)
            {
                // Lot légendaire : des rayons dorés tournent derrière l'objet.
                var lr = Ui.Image(card.transform, Art.Rays, new Color(1f, 0.97f, 0.7f, 0.55f), "Rayons");
                Ui.Place(lr.rectTransform, 0.5f, 1, 0, -92, 196, 196);
                lr.gameObject.AddComponent<Spin>().Speed = 14f;
            }
            var ic = Ui.Icon(card.transform, icon, "Recompense");
            ic.preserveAspect = true;
            Ui.Place(ic.rectTransform, 0.5f, 1, 0, -14, 210, 156, 0.5f, 1);
            if (claimed) ic.color = new Color(1, 1, 1, 0.45f);
            string label = item != null ? item.Name(Loc.Language) : Loc.Format("wheel_prize_coins", Loc.FormatScore(r.Coins));
            var t = Ui.Title(card.transform, label, 44, claimed ? new Color(1, 1, 1, 0.55f) : Color.white, "Nom");
            Ui.Place(t.rectTransform, 0.5f, 0, 0, 16, CardW - 36, 56, 0.5f, 0);

            if (premiumTrack && !claimed)
            {
                // Petite couronne dans le coin : ce lot vient de la voie Premium.
                var cr = Ui.Image(card.transform, Art.Orb ?? Art.Circle, Gold, "Premium");
                Ui.Place(cr.rectTransform, 1, 1, 12, 12, 62, 62, 1, 1);
                Ui.Ring(cr, Color.white, 3f);
                var ci = Ui.Icon(cr.transform, Art.IconSprite(Icon.Crown), "Couronne");
                Ui.Place(ci.rectTransform, 0.5f, 0.5f, 0, 1, 38, 38);
                ci.color = GoldInk;
            }

            if (claimed)
            {
                var ok = Ui.Icon(card.transform, Art.IconSprite(Icon.Check), "Recupere");
                Ui.Place(ok.rectTransform, 0.5f, 1, 0, -48, 96, 96, 0.5f, 1);
            }
            else if (claim)
            {
                int tierNo = r.Tier;
                Button b = null;
                b = Ui.Button(row, Loc.Get("season_claim"), Palette.Play, () =>
                {
                    // Gerbe dorée à l'endroit de la carte, posée sur l'écran (la ligne est reconstruite juste après).
                    Juice.BurstAt(Safe, card.transform, 16, new Color(1f, 0.86f, 0.32f, 1f), 760f, 54f);
                    App.ClaimSeasonTier(tierNo, premiumTrack);
                }, null, 44, "Recuperer");
                Juice.Sheen(b, 2.6f, 0.6f);
                // La récompense à prendre s'agite sur sa carte.
                var wg = ic.gameObject.AddComponent<Wiggle>(); wg.Period = 2.6f; wg.Angle = 7f;
                Ui.Place((RectTransform)b.transform, 0.5f, 0.5f, side * CardX, cy - CardH * 0.5f - 54, 300, 96);
                b.gameObject.AddComponent<Pulse>().Amount = 0.03f;
            }
            else
            {
                // Pas encore atteint, ou voie Premium sans le passe : un cadenas (doré pour le Premium).
                var lk = Ui.Image(card.transform, Art.Orb ?? Art.Circle, passLocked ? GoldDeep : OrbBlue, "Verrou");
                Ui.Place(lk.rectTransform, 0, 1, -12, 12, 62, 62, 0, 1);
                Ui.Ring(lk, Color.white, 3f);
                var li = Ui.Icon(lk.transform, Art.IconSprite(Icon.Lock), "Cadenas");
                Ui.Place(li.rectTransform, 0.5f, 0.5f, 0, 0, 34, 34);
            }
            if (passLocked)
            {
                // Toucher un lot Premium sans le passe : l'offre s'ouvre (explication et prix), rien n'est acheté d'un toucher.
                card.raycastTarget = true;
                var open = card.gameObject.AddComponent<Button>();
                var nav = open.navigation; nav.mode = Navigation.Mode.None; open.navigation = nav;
                open.transition = Selectable.Transition.None;
                open.onClick.AddListener(() => { Ui.Click?.Invoke(); App.OfferSeasonPass(); });
                card.gameObject.AddComponent<PressScale>().Depth = 0.96f;
            }
        }
    }
}
