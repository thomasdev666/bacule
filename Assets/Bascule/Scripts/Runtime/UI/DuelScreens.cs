using System.Collections.Generic;
using Bascule.Core;
using Bascule.Duel;
using Bascule.Services;
using UnityEngine;
using UnityEngine.UI;

namespace Bascule.UI
{
    static class DuelUi
    {
        // Bilan des duels : vert gagnés, gris nuls, rouge perdus ; plus foncés sur une carte claire.
        public const string Won = "#5BE07A", Drawn = "#B9C3DA", Lost = "#FF7A7F", WonDark = "#1F9A45", DrawnDark = "#7A8399", LostDark = "#D93B45";

        /// <summary>« 24 V · 15 D » en couleurs (le texte doit accepter les balises : <see cref="Rich"/>).</summary>
        public static string Record(DuelRecord r, bool dark = false, bool draws = false)
        {
            string dot = Tint("  ·  ", dark ? DrawnDark : Drawn);
            return Tint(Loc.Format("rec_w", r.Wins), dark ? WonDark : Won)
                + (draws ? dot + Tint(Loc.Format("rec_d", r.Draws), dark ? DrawnDark : Drawn) : "")
                + dot + Tint(Loc.Format("rec_l", r.Losses), dark ? LostDark : Lost);
        }

        public static string Tint(string text, string hex) => "<color=" + hex + ">" + text + "</color>";

        /// <summary>Un pseudo dans un texte à balises : sans chevrons (il ne doit pas pouvoir en ajouter), raccourci si besoin.</summary>
        public static string Plain(string name, int max)
        {
            name = (name ?? "").Replace("<", "").Replace(">", "");
            return name.Length > max ? name.Substring(0, max - 1).TrimEnd() + "." : name;
        }

        public static Text Rich(Text t) { t.supportRichText = true; return t; }

        /// <summary>Durée lisible : « 1:07 ».</summary>
        public static string Clock(float seconds)
        {
            int s = Mathf.Max(0, Mathf.FloorToInt(seconds));
            return (s / 60) + ":" + (s % 60).ToString("00");
        }

        /// <summary>
        /// Rectangle arrondi découpé en 9 : <paramref name="radius"/> = rayon des coins en unités d'interface.
        /// Le sprite « Rounded » a des coins de 25 unités à l'échelle 1 : on règle l'échelle pour obtenir le rayon voulu.
        /// Deux cadres concentriques (rayon R + marge, puis R) épousent exactement la même courbe.
        /// </summary>
        public static Image Rounded(Transform parent, Color color, float radius, string name)
        {
            var img = Ui.Image(parent, Ui.Art.Rounded, color, name, true);
            img.pixelsPerUnitMultiplier = 25f / Mathf.Max(4f, radius);
            return img;
        }

        /// <summary>
        /// Calque où poser des rayons qui tournent : découpé aux coins arrondis de la carte (Art.Panel, bord de 10, rayon
        /// 52). Un RectMask2D ne suffit pas : il coupe en rectangle et laisse dépasser les rayons isolés dans leur
        /// propre sous-canvas (Ui.Isolate).
        /// </summary>
        public static Transform RaysClip(Transform card, float inset = 10f, float radius = 52f)
        {
            var clip = Rounded(card, Color.white, radius, "Decoupe");
            Ui.Stretch(clip.rectTransform, inset, inset, inset, inset);
            clip.raycastTarget = false;
            clip.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            clip.transform.SetAsFirstSibling();
            return clip.transform;
        }

        /// <summary>Tête gagnée par les victoires en duel (la « Challenger »).</summary>
        public static HeadDef ChallengerHead()
        {
            foreach (var h in HeadCatalog.All) if (h.Unlock == UnlockKind.DuelWins) return h;
            return null;
        }

        /// <summary>Amis à afficher (pseudo et tête d'après le classement mondial), joueurs bloqués exclus.</summary>
        public static async System.Threading.Tasks.Task<System.Collections.Generic.List<(string id, string name, int head)>> LoadFriends(GameApp app)
        {
            var list = new System.Collections.Generic.List<(string, string, int)>();
            var friends = Friendship.ConfirmedFriends(app.Profile); // pas les demandes encore en attente
            var page = await app.Leaderboard.Service.GetFriendsAsync(Boards.World, friends);
            // Les plus récents d'abord : c'est souvent celui qu'on vient d'ajouter qu'on veut défier.
            for (int i = friends.Count - 1; i >= 0; i--)
            {
                var id = friends[i];
                if (Moderation.IsBlocked(app.Profile, id)) continue;
                var e = page?.Entries?.Find(x => x.PlayerId == id);
                string name = e != null ? PseudoFilter.Display(e.Name, Loc.Get("lb_player")) : Loc.Get("lb_player") + " " + FriendCode.Short(id);
                int head = e != null ? e.Head : 0;
                app.FriendHeads[id] = head;
                list.Add((id, name, head));
            }
            return list;
        }

        /// <summary>Ligne d'ami : portrait cerclé, pseudo, et un bouton d'action à droite.</summary>
        public static void FriendRow(GameApp app, RectTransform col, string id, string name, int head, string action, Color color, System.Action<Button> onTap)
        {
            var row = Ui.Image(col, Ui.Art.Well ?? Ui.Art.Pill, Color.white, "Ami", true);
            Ui.Size(row, 132);
            var face = Portrait(row.transform, Palette.Secondary, 108, "Tete");
            face.sprite = Ui.Art.Portrait(HeadCatalog.Get(head));
            Ui.Place((RectTransform)face.transform.parent, 0, 0.5f, 74, 0, 108, 108);
            var label = Ui.Plain(Ui.Label(row.transform, name, 44, Palette.Ink, TextAnchor.MiddleLeft));
            Ui.Stretch(label.rectTransform, 150, 8, 320, 8);
            Button btn = null;
            btn = Ui.Button(row.transform, action, color, () => onTap?.Invoke(btn), Icon.Swords, 40, "Action");
            Ui.Place((RectTransform)btn.transform, 1, 0.5f, -16, 0, 290, 108, 1, 0.5f);
        }

        /// <summary>Portrait rond cerclé de couleur.</summary>
        public static Image Portrait(Transform parent, Color ring, float size, string name = "Portrait")
        {
            var disc = Ui.Image(parent, Ui.Art.Circle, ring, name);
            disc.rectTransform.sizeDelta = new Vector2(size, size);
            var inner = Ui.Image(disc.transform, Ui.Art.Circle, Palette.Paper, "Fond");
            Ui.Place(inner.rectTransform, 0.5f, 0.5f, 0, 0, size - 14, size - 14);
            var face = Ui.Icon(disc.transform, null, "Tete");
            Ui.Place(face.rectTransform, 0.5f, 0.5f, 0, 2, size - 20, size - 20);
            return face;
        }
    }

    // ===================================================================== Salle d'attente

    /// <summary>Liste des amis à inviter au duel en cours (l'ami voit l'invitation sur son écran, en grand).</summary>
    public sealed class FriendPickerScreen : UiScreen
    {
        RectTransform _col;
        Text _status;
        int _request;

        protected override void Build()
        {
            var card = Ui.Card(Safe, "Fenetre");
            Ui.Place(card.rectTransform, 0.5f, 0.5f, 0, 20, 960, 1300);
            card.gameObject.AddComponent<PopIn>();
            var title = Ui.Title(card.transform, Loc.Get("duel_friends_title"), 72, Palette.Accent);
            Ui.Place(title.rectTransform, 0.5f, 1, 0, -90, 880, 110);
            _status = Ui.Label(card.transform, "", 40, Palette.Soft);
            Ui.Place(_status.rectTransform, 0.5f, 1, 0, -400, 840, 200);
            var area = Ui.Rect("Liste", card.transform);
            Ui.Place(area, 0.5f, 1, 0, -170, 880, 900, 0.5f, 1);
            _col = Ui.Scroll(area, out _);
            Ui.Column(_col, 14);
            var close = Ui.Button(card.transform, Loc.Get("back"), Palette.Muted, Hide, null, 46, "Fermer");
            Ui.Place((RectTransform)close.transform, 0.5f, 0, 0, 100, 520, 120);
        }

        public override async void Refresh()
        {
            Ui.Clear(_col);
            var friends = Friendship.ConfirmedFriends(App.Profile);
            if (friends.Count == 0) { _status.text = Loc.Get("duel_friends_none"); return; }
            if (!App.Leaderboard.Service.IsOnline) { _status.text = Loc.Get("lb_offline"); return; }
            _status.text = Loc.Get("lb_loading");
            int request = ++_request;
            var list = await DuelUi.LoadFriends(App);
            if (request != _request || !Visible) return;
            _status.text = "";
            foreach (var f in list)
                DuelUi.FriendRow(App, _col, f.id, f.name, f.head, Loc.Get("duel_friend_invite"), Palette.Play, async btn =>
                {
                    btn.interactable = false;
                    bool ok = await App.InviteFriendToDuel(f.id, f.name);
                    if (btn == null) return;
                    Ui.ButtonLabel(btn).text = Loc.Get(ok ? "duel_friend_sent" : "duel_friend_invite");
                    btn.interactable = !ok;
                    if (ok) Hide();
                });
        }
    }

    /// <summary>
    /// Entrée du duel, pensée pour donner envie : une bannière « VS » (toi à gauche en bleu, ton ami à droite en
    /// rouge, rayons qui tournent), les trois règles en pastilles, tes amis à défier en un geste, puis le code pour
    /// un ami pas encore ajouté. Ensuite, l'attente : le code en grandes tuiles, l'invitation, et l'ami qui arrive.
    /// </summary>
    public sealed class DuelLobbyScreen : UiScreen
    {
        RectTransform _choice, _hosting, _busy, _friendsCol, _codeTiles;
        Text _heroSub, _busyTitle, _busySub, _waitText, _theirName, _friendsStatus, _leagueDivision, _leagueLine, _leagueReset;
        Image _theirFace, _theirRing, _myFace;
        RectTransform _theirSlot, _searchFill;
        GameObject _searchBar;
        LeagueUi.Badge _leagueBadge;
        float _leagueClock;
        GameObject _question, _invitedTag;
        Text _invitedText;
        int _request;

        protected override void Build()
        {
            BackButton(App.DuelCancel);
            Header(Loc.Get("duel_title"));

            // ---- Bannière VS (commune aux trois états)
            var banner = Ui.Image(Safe, Art.Deep, Color.white, "Banniere", true);
            Ui.Place(banner.rectTransform, 0.5f, 1, 0, -250, 1000, 450, 0.5f, 1);
            // Bleu, rouge et rayons découpés aux coins arrondis du panneau (un RectMask2D les coupait en rectangle :
            // les coins de la carte étaient carrés).
            var clip = DuelUi.Rounded(banner.transform, Color.white, 52, "Decoupe");
            Ui.Stretch(clip.rectTransform, 10, 10, 10, 10);
            clip.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var blue = Ui.Image(clip.transform, null, new Color(0.29f, 0.61f, 1f, 0.55f), "Bleu");
            Ui.Place(blue.rectTransform, 0, 0.5f, -120, 0, 720, 900, 0, 0.5f);
            blue.rectTransform.localRotation = Quaternion.Euler(0, 0, -14f);
            var red = Ui.Image(clip.transform, null, new Color(1f, 0.35f, 0.37f, 0.55f), "Rouge");
            Ui.Place(red.rectTransform, 1, 0.5f, 120, 0, 720, 900, 1, 0.5f);
            red.rectTransform.localRotation = Quaternion.Euler(0, 0, -14f);
            var rays = Ui.Image(clip.transform, Art.Rays, new Color(1f, 0.85f, 0.4f, 0.35f), "Rayons");
            Ui.Place(rays.rectTransform, 0.5f, 0.5f, 0, 10, 900, 900);
            rays.gameObject.AddComponent<Spin>().Speed = 14f;
            Ui.Isolate(rays.gameObject);

            // Toi, à gauche.
            _myFace = DuelUi.Portrait(banner.transform, Palette.Secondary, 220, "Moi");
            Ui.Place((RectTransform)_myFace.transform.parent, 0.5f, 0.5f, -300, 56, 220, 220);
            var you = Ui.Title(banner.transform, Loc.Get("duel_you"), 46, ArtCache.Hex("#BFE0FF"));
            Ui.Place(you.rectTransform, 0.5f, 0.5f, -300, -92, 320, 60);
            // L'ami, à droite : point d'interrogation tant qu'il n'est pas là.
            _theirSlot = Ui.Rect("Ami", banner.transform);
            Ui.Place(_theirSlot, 0.5f, 0.5f, 300, 56, 220, 220);
            _theirRing = Ui.Image(_theirSlot, Art.Ring, Palette.Accent, "Attente");
            Ui.Place(_theirRing.rectTransform, 0.5f, 0.5f, 0, 0, 262, 262);
            _theirRing.type = Image.Type.Filled; _theirRing.fillMethod = Image.FillMethod.Radial360; _theirRing.fillAmount = 0.7f;
            _theirFace = DuelUi.Portrait(_theirSlot, Palette.Primary, 220, "Visage");
            Ui.Place((RectTransform)_theirFace.transform.parent, 0.5f, 0.5f, 0, 0, 220, 220);
            var q = Ui.Title(_theirFace.transform.parent, "?", 150, Color.white, "Question");
            Ui.Stretch(q.rectTransform, 0, 0, 0, 10);
            _question = q.gameObject;
            _theirName = Ui.Title(banner.transform, Loc.Get("duel_friend"), 46, ArtCache.Hex("#FFC2C4"));
            Ui.Place(_theirName.rectTransform, 0.5f, 0.5f, 300, -92, 340, 60);
            // VS au centre.
            var vsGlow = Ui.Image(banner.transform, Art.SoftDisc, new Color(1f, 0.8f, 0.3f, 0.6f), "Halo");
            Ui.Place(vsGlow.rectTransform, 0.5f, 0.5f, 0, 50, 300, 300);
            var vs = Ui.Title(banner.transform, "VS", 130, Palette.Accent, "VS");
            Ui.Place(vs.rectTransform, 0.5f, 0.5f, 0, 50, 260, 170);
            vs.gameObject.AddComponent<Pulse>().Amount = 0.06f;
            Ui.Isolate(vs.gameObject);
            var sub = DuelUi.Rich(Ui.Title(banner.transform, Loc.Get("duel_hero_sub"), 38, Color.white));
            _heroSub = sub;
            Ui.Place(sub.rectTransform, 0.5f, 0, 0, 22, 940, 54, 0.5f, 0);

            BuildChoice();
            BuildHosting();
            BuildBusy();
        }

        // ------------------------------------------------------------------ Choix
        void BuildChoice()
        {
            _choice = Ui.Stretch(Ui.Rect("Choix", Safe));
            // De haut en bas (1.4) : la carte VS, la progression vers la tête Challenger juste dessous, les trois
            // règles, les amis à défier, puis le code tout en bas. La progression était collée aux boutons du code.

            // ---- Ma ligue (1.5) : écusson de ma division, ma place, mes points, et le classement.
            var league = Ui.Image(_choice, Art.Deep, Color.white, "Ligue", true);
            Ui.Place(league.rectTransform, 0.5f, 1, 0, -722, 1000, 190, 0.5f, 1);
            _leagueBadge = LeagueUi.MakeBadge(league.transform, 140);
            Ui.Place(_leagueBadge.Root, 0, 0.5f, 106, 0, 140, 140);
            _leagueDivision = Ui.Title(league.transform, "", 50, Color.white, "Division");
            Ui.Place(_leagueDivision.rectTransform, 0, 0.5f, 200, 56, 440, 60, 0, 0.5f);
            _leagueDivision.alignment = TextAnchor.MiddleLeft;
            // Ma place, ou « Joue un duel classé pour entrer dans la ligue » : sur deux lignes, assez grand pour se lire
            // (sur une seule, la phrase rétrécissait jusqu'à devenir minuscule).
            _leagueLine = Ui.Title(league.transform, "", 32, ArtCache.Hex("#FFE9A8"), "Place");
            Ui.Place(_leagueLine.rectTransform, 0, 0.5f, 200, -4, 440, 74, 0, 0.5f);
            _leagueLine.alignment = TextAnchor.MiddleLeft;
            _leagueLine.horizontalOverflow = HorizontalWrapMode.Wrap;
            _leagueLine.lineSpacing = 0.9f;
            _leagueReset = Ui.Title(league.transform, "", 28, ArtCache.Hex("#BFE0FF"), "Fin");
            Ui.Place(_leagueReset.rectTransform, 0, 0.5f, 200, -64, 440, 40, 0, 0.5f);
            _leagueReset.alignment = TextAnchor.MiddleLeft;
            // Assez large pour l'icône et le mot entier, sans rétrécir (contrôlé par Tools/screens_preview_v15.py).
            var open = Ui.Button(league.transform, Loc.Get("league_open"), Palette.Accent, App.OpenLeague, Icon.Trophy, 36, "Classement");
            Ui.Place((RectTransform)open.transform, 1, 0.5f, -24, 0, 330, 124, 1, 0.5f);

            // ---- Duel classé : le gros bouton, un adversaire trouvé tout seul.
            var ranked = Ui.Button(_choice, Loc.Get("ranked_button"), Palette.Play, App.DuelRanked, Icon.Swords, 70, "DuelClasse");
            Juice.Sheen(ranked, 3.2f, 1.2f);
            Ui.Place((RectTransform)ranked.transform, 0.5f, 1, 0, -936, 1000, 180, 0.5f, 1);
            ranked.gameObject.AddComponent<Pulse>().Amount = 0.02f;
            var rankedSub = Ui.Title(_choice, Loc.Format("ranked_sub", App.Tuning.league.winPoints), 34, ArtCache.Hex("#D8E9FF"));
            Ui.Place(rankedSub.rectTransform, 0.5f, 1, 0, -1150, 980, 50);

            // Amis à défier en un geste.
            var ft = Ui.Title(_choice, Loc.Get("duel_friends_section"), 52, Palette.Accent);
            Ui.Place(ft.rectTransform, 0, 1, 50, -1236, 700, 70, 0, 0.5f);
            ft.alignment = TextAnchor.MiddleLeft;
            var add = Ui.Button(_choice, "", Palette.Play, App.AskFriendCode, Icon.Plus, 44, "AjouterAmi");
            Ui.Place((RectTransform)add.transform, 1, 1, -40, -1236, 104, 104, 1, 0.5f);
            var area = Ui.Rect("Amis", _choice);
            Ui.Stretch(area, 40, 1296, 40, 400);
            _friendsCol = Ui.Scroll(area, out _);
            Ui.Column(_friendsCol, 14);
            _friendsStatus = Ui.Label(_choice, "", 40, ArtCache.Hex("#D8E9FF"));
            Ui.Stretch(_friendsStatus.rectTransform, 70, 1300, 70, 410);

            // Avec un code, tout en bas, avec de l'air autour.
            var or = Ui.Title(_choice, Loc.Get("duel_or_code"), 42, ArtCache.Hex("#BFE0FF"));
            Ui.Place(or.rectTransform, 0.5f, 0, 0, 342, 900, 60);
            var host = Ui.Button(_choice, Loc.Get("duel_new_code"), Palette.Purple, App.DuelHost, Icon.Plus, 50, "CreerCode");
            Ui.Place((RectTransform)host.transform, 0.5f, 0, -245, 200, 470, 150);
            var join = Ui.Button(_choice, Loc.Get("duel_enter_code"), Palette.Secondary, App.DuelJoinPrompt, Icon.Play, 50, "JaiUnCode");
            Ui.Place((RectTransform)join.transform, 0.5f, 0, 245, 200, 470, 150);
        }

        // ------------------------------------------------------------------ Attente (hôte)
        void BuildHosting()
        {
            _hosting = Ui.Stretch(Ui.Rect("Attente", Safe));
            var title = Ui.Title(_hosting, Loc.Get("duel_ready_title"), 64, Palette.Accent);
            Ui.Place(title.rectTransform, 0.5f, 1, 0, -775, 960, 90);
            var lbl = Ui.Title(_hosting, Loc.Get("duel_code_label"), 42, ArtCache.Hex("#BFE0FF"));
            Ui.Place(lbl.rectTransform, 0.5f, 1, 0, -855, 900, 60);
            // Le code en six tuiles blanches, bien lisibles à voix haute.
            _codeTiles = Ui.Rect("Code", _hosting);
            Ui.Place(_codeTiles, 0.5f, 1, 0, -980, 960, 170);
            _codeTiles.gameObject.AddComponent<PopIn>();

            var invite = Ui.Button(_hosting, Loc.Get("duel_invite"), Palette.Play, App.DuelShareInvite, Icon.Share, 58, "Inviter");
            Ui.Place((RectTransform)invite.transform, 0.5f, 1, 0, -1165, 900, 170);
            invite.gameObject.AddComponent<Pulse>().Amount = 0.025f;
            var copy = Ui.Button(_hosting, Loc.Get("duel_copy"), Palette.Secondary, App.DuelCopyCode, Icon.Check, 44, "Copier");
            Ui.Place((RectTransform)copy.transform, 0.5f, 1, -228, -1340, 430, 140);
            var friends = Ui.Button(_hosting, Loc.Get("duel_friends"), Palette.Purple, App.OpenFriendPicker, Icon.Face, 44, "Amis");
            Ui.Place((RectTransform)friends.transform, 0.5f, 1, 228, -1340, 430, 140);

            // Ami invité : son nom dans une pastille ; sinon, l'astuce.
            var tag = Ui.Image(_hosting, Art.Pill, Palette.Purple, "Invite", true);
            Ui.Place(tag.rectTransform, 0.5f, 1, 0, -1475, 820, 86);
            _invitedText = Ui.Title(tag.transform, "", 40, Color.white);
            Ui.Stretch(_invitedText.rectTransform, 24, 2, 24, 0);
            _invitedTag = tag.gameObject;
            _waitText = Ui.Label(_hosting, Loc.Get("duel_ready_hint"), 38, ArtCache.Hex("#D8E9FF"));
            Ui.Place(_waitText.rectTransform, 0.5f, 1, 0, -1490, 900, 110);

            var cancel = Ui.Button(_hosting, Loc.Get("duel_cancel"), Palette.Muted, App.DuelCancel, Icon.Close, 46, "Annuler");
            Ui.Place((RectTransform)cancel.transform, 0.5f, 0, 0, 90, 520, 130, 0.5f, 0);
        }

        // ------------------------------------------------------------------ Connexion
        void BuildBusy()
        {
            _busy = Ui.Stretch(Ui.Rect("Connexion", Safe));
            _busyTitle = Ui.Title(_busy, Loc.Get("duel_connecting"), 64, Color.white);
            Ui.Place(_busyTitle.rectTransform, 0.5f, 1, 0, -830, 960, 100);
            _busySub = Ui.Label(_busy, Loc.Get("duel_connecting_sub"), 40, ArtCache.Hex("#D8E9FF"));
            Ui.Place(_busySub.rectTransform, 0.5f, 1, 0, -920, 900, 70);
            // Duel classé : la recherche avance (au bout, on propose un fantôme).
            var bar = Ui.Rect("Recherche", _busy);
            Ui.Place(bar, 0.5f, 1, 0, -1010, 760, 34);
            _searchFill = MetaUi.Bar(bar, Art, Palette.Accent);
            Ui.Stretch((RectTransform)_searchFill.parent);
            _searchBar = bar.gameObject;
            var cancel = Ui.Button(_busy, Loc.Get("duel_cancel"), Palette.Muted, App.DuelCancel, Icon.Close, 46, "Annuler");
            Ui.Place((RectTransform)cancel.transform, 0.5f, 0, 0, 90, 520, 130, 0.5f, 0);
        }

        // ------------------------------------------------------------------ Mise à jour
        public override void Refresh()
        {
            var d = App.Duel;
            var phase = d.Current;
            bool choice = phase == DuelController.Phase.None, hosting = phase == DuelController.Phase.Hosting;
            bool searching = phase == DuelController.Phase.Searching;
            bool busy = phase == DuelController.Phase.Connecting || phase == DuelController.Phase.Greeting || searching;
            _choice.gameObject.SetActive(choice);
            _hosting.gameObject.SetActive(hosting);
            _busy.gameObject.SetActive(busy);

            var p = App.Profile;
            _myFace.sprite = Art.Portrait(AvatarCatalog.MyHead(p));
            // Mon bilan sous la carte VS, dès le premier duel compté.
            var mine = DuelRecord.Of(p);
            _heroSub.text = mine.Total > 0 ? Loc.Get("rec_mine") + DuelUi.Record(mine, false, true) : Loc.Get("duel_hero_sub");
            // L'ami : connu quand il est arrivé (ou invité) ; sinon un point d'interrogation.
            bool arrived = phase == DuelController.Phase.Greeting && !string.IsNullOrEmpty(d.TheirName);
            bool invited = hosting && !string.IsNullOrEmpty(App.InvitedName);
            _question.SetActive(!arrived && !invited);
            _theirFace.sprite = arrived ? Art.Portrait(d.TheirHeadDef) : invited ? Art.Portrait(HeadCatalog.Get(App.InvitedHead)) : null;
            _theirFace.color = _theirFace.sprite != null ? Color.white : new Color(1, 1, 1, 0);
            _theirName.text = arrived ? (d.VsGhost ? Loc.Format("ghost_of", d.TheirName) : d.TheirName) : invited ? App.InvitedName : Loc.Get(d.Ranked ? "ranked_opponent" : "duel_friend");
            _theirRing.gameObject.SetActive(!choice && !arrived);
            _busyTitle.text = arrived ? Loc.Format(d.Ranked ? "ranked_found" : "duel_found", d.TheirName) : Loc.Get(d.Ranked ? "ranked_searching" : "duel_connecting");
            _busySub.text = d.VsGhost ? Loc.Format("ghost_sub", d.TheirName) : Loc.Get(d.Ranked ? "ranked_searching_sub" : "duel_connecting_sub");
            _searchBar.SetActive(searching);

            if (hosting)
            {
                SetCode(App.DuelShareCode);
                _invitedTag.SetActive(invited);
                _invitedText.text = invited ? Loc.Format("duel_invited", App.InvitedName) : "";
                _waitText.gameObject.SetActive(!invited);
            }

            if (choice)
            {
                RefreshLeague();
                LoadFriends();
            }
        }

        /// <summary>Ma ligue : division (d'après ma dernière place connue), points de la semaine, temps avant le lundi.</summary>
        void RefreshLeague()
        {
            var t = App.Tuning.league;
            var s = App.Profile.league;
            League.Roll(s, League.WeekKey(System.DateTime.UtcNow));
            var div = League.DivisionOf(s.points > 0 ? s.rank : 0, t);
            _leagueBadge.Set(div);
            _leagueDivision.text = Loc.Format("league_division", LeagueUi.Name(div));
            _leagueDivision.color = LeagueUi.Tint(div);
            _leagueLine.text = s.points <= 0 ? Loc.Get("league_no_points")
                : s.rank > 0 ? Loc.Format("league_my_line", Loc.Rank(s.rank), Loc.FormatScore(s.points)) : Loc.Format("league_points_long", Loc.FormatScore(s.points));
            var now = System.DateTime.UtcNow;
            _leagueReset.text = Loc.Format("league_reset", LeagueUi.TimeLeft((League.NextReset(now) - now).TotalSeconds));
        }

        async void LoadFriends()
        {
            Ui.Clear(_friendsCol);
            var friends = Friendship.ConfirmedFriends(App.Profile);
            if (friends.Count == 0) { _friendsStatus.text = Loc.Get("duel_no_friends"); return; }
            if (!App.Leaderboard.Service.IsOnline) { _friendsStatus.text = Loc.Get("friend_offline"); return; }
            _friendsStatus.text = Loc.Get("lb_loading");
            int request = ++_request;
            var list = await DuelUi.LoadFriends(App);
            if (request != _request || !Visible || App.Duel.Current != DuelController.Phase.None) return;
            _friendsStatus.text = "";
            Ui.Clear(_friendsCol);
            foreach (var f in list)
                DuelUi.FriendRow(App, _friendsCol, f.id, f.name, f.head, Loc.Get("duel_friend_challenge"), Palette.Play, btn =>
                {
                    btn.interactable = false;
                    App.ChallengeFriend(f.id, f.name);
                });
        }

        void SetCode(string code)
        {
            Ui.Clear(_codeTiles);
            code = string.IsNullOrEmpty(code) ? "······" : code;
            int n = code.Length;
            float tile = Mathf.Min(140f, (940f - (n - 1) * 14f) / n), x0 = -(n * tile + (n - 1) * 14f) * 0.5f + tile * 0.5f;
            for (int i = 0; i < n; i++)
            {
                var t = Ui.Image(_codeTiles, Art.Deep, Color.white, "Tuile", true);
                // Petit écart au milieu : « K7Q M2X » se lit en deux moitiés.
                float gap = n == 6 ? (i < 3 ? -12f : 12f) : 0f;
                Ui.Place(t.rectTransform, 0.5f, 0.5f, x0 + i * (tile + 14f) + gap, 0, tile, 160);
                var c = Ui.Plain(Ui.Label(t.transform, code[i].ToString(), 104, Palette.Ink));
                Ui.Stretch(c.rectTransform, 0, 6, 0, 18);
                c.horizontalOverflow = HorizontalWrapMode.Overflow;
            }
        }

        public override void Tick(float dt)
        {
            if (_theirRing.gameObject.activeInHierarchy) _theirRing.rectTransform.Rotate(0, 0, -240f * dt);
            if (_searchBar.activeInHierarchy) MetaUi.SetFill(_searchFill, Mathf.Clamp01(App.Duel.SearchElapsed / Mathf.Max(1f, App.Duel.SearchLimit)));
            if (_choice.gameObject.activeInHierarchy)
            {
                _leagueClock -= dt;
                if (_leagueClock <= 0f)
                {
                    _leagueClock = 30f;
                    var now = System.DateTime.UtcNow;
                    _leagueReset.text = Loc.Format("league_reset", LeagueUi.TimeLeft((League.NextReset(now) - now).TotalSeconds));
                }
            }
            if (_hosting.gameObject.activeSelf && _waitText.gameObject.activeSelf)
            {
                int dots = 1 + (int)(Time.unscaledTime * 2.5f) % 3;
                _waitText.text = Loc.Get("duel_ready_hint") + "\n" + Loc.Get("duel_waiting_friend") + new string('.', dots);
            }
        }
    }

    /// <summary>
    /// Invitation d'un ami, en grand : son portrait face au tien, « Léa te défie ! », et deux boutons. Elle arrive
    /// sur n'importe quel menu (jamais pendant une partie), quelques secondes après l'envoi.
    /// </summary>
    public sealed class DuelInviteScreen : UiScreen
    {
        Text _title;
        Image _theirs, _mine;
        System.Action _accept;

        protected override void Build()
        {
            var card = Ui.Image(Safe, Art.Deep, Color.white, "Fenetre", true);
            Ui.Place(card.rectTransform, 0.5f, 0.5f, 0, 40, 980, 1180);
            card.gameObject.AddComponent<PopIn>();
            card.gameObject.AddComponent<RectMask2D>();
            var rays = Ui.Image(DuelUi.RaysClip(card.transform), Art.Rays, new Color(1f, 0.85f, 0.4f, 0.32f), "Rayons");
            Ui.Place(rays.rectTransform, 0.5f, 1, 0, -380, 1300, 1300);
            rays.gameObject.AddComponent<Spin>().Speed = 16f;
            Ui.Isolate(rays.gameObject);
            var swords = Ui.Icon(card.transform, Art.IconSprite(Icon.Swords), "Epees");
            swords.color = Palette.Accent;
            Ui.Place(swords.rectTransform, 0.5f, 1, 0, -110, 130, 130);
            swords.gameObject.AddComponent<Pulse>().Amount = 0.06f;
            _theirs = DuelUi.Portrait(card.transform, Palette.Primary, 250, "Ami");
            Ui.Place((RectTransform)_theirs.transform.parent, 0.5f, 1, -230, -380, 250, 250);
            _theirs.transform.parent.gameObject.AddComponent<Rock>().Angle = 5f;
            _mine = DuelUi.Portrait(card.transform, Palette.Secondary, 250, "Moi");
            Ui.Place((RectTransform)_mine.transform.parent, 0.5f, 1, 230, -380, 250, 250);
            var vs = Ui.Title(card.transform, "VS", 96, Palette.Accent);
            Ui.Place(vs.rectTransform, 0.5f, 1, 0, -380, 200, 130);
            _title = Ui.Title(card.transform, "", 70, Color.white);
            Ui.Place(_title.rectTransform, 0.5f, 1, 0, -600, 920, 110);
            var sub = Ui.Label(card.transform, Loc.Get("duel_inv_sub"), 38, ArtCache.Hex("#D8E9FF"));
            Ui.Place(sub.rectTransform, 0.5f, 1, 0, -700, 880, 110);
            var yes = Ui.Button(card.transform, Loc.Get("duel_inv_accept"), Palette.Play, () => { Hide(); var a = _accept; _accept = null; a?.Invoke(); }, Icon.Swords, 62, "Accepter");
            Ui.Place((RectTransform)yes.transform, 0.5f, 0, 0, 244, 800, 170);
            yes.gameObject.AddComponent<Pulse>().Amount = 0.03f;
            var no = Ui.Button(card.transform, Loc.Get("duel_inv_later"), Palette.Muted, () => { Hide(); _accept = null; }, null, 46, "PlusTard");
            Ui.Place((RectTransform)no.transform, 0.5f, 0, 0, 72, 520, 120);
        }

        public void Open(string name, int head, System.Action accept)
        {
            _accept = accept;
            Show();
            _title.text = Loc.Format("duel_inv_title", name);
            _theirs.sprite = Art.Portrait(HeadCatalog.Get(head));
            _mine.sprite = Art.Portrait(AvatarCatalog.MyHead(App.Profile));
        }
    }

    // ===================================================================== En partie

    /// <summary>
    /// Écran partagé (1.7), au-dessus de l'interface de jeu pendant un duel. En haut, la bande de l'adversaire : sa vraie
    /// partie, filmée en direct à la pleine résolution de l'écran (OpponentView.Frame), avec sa carte (portrait, nom,
    /// score), sa jauge d'équilibre, la pastille « en direct » ou « fantôme », le ruban « … va lâcher ! » et le K.O.
    /// Au milieu, la barre du duel : qui mène, l'écart, et le chrono doré (3, 2, 1 du départ ; anneau du dernier poids).
    /// Dessous, ma ligne : ma carte, mon niveau et « Suivant » (posés par HudScreen.SetDuelLayout aux mêmes hauteurs).
    /// Quand j'ai lâché et que l'adversaire tient encore, sa bande grandit : on le regarde en grand.
    /// Rien ici ne capte le doigt (sauf le petit bouton pour abandonner) : on vise et on lâche à travers.
    /// </summary>
    public sealed class DuelHudScreen : UiScreen
    {
        /// <summary>Hauteurs depuis le haut de la zone sûre (sous l'encoche), en unités d'interface.</summary>
        public const float BandHeight = 380f, SepHeight = 84f, RowTop = 472f, RowHeight = 120f;
        /// <summary>Bas de l'interface du haut en duel : le poids tenu se place dessous.</summary>
        public const float HudBottom = RowTop + RowHeight + 8f;
        const float Pad = 16f, ChronoWidth = 216f, ChronoHeight = 118f, FocusShare = 0.58f, QuitSize = 112f;
        static readonly Color SepColor = new Color(0.11f, 0.08f, 0.2f, 0.94f);
        static readonly Color Lead = ArtCache.Hex("#7CF29A"), Behind = ArtCache.Hex("#FF8A8E"), Hurry = ArtCache.Hex("#FF4D57");

        RectTransform _band, _bandUi, _sep, _mine, _myVeilRt, _chronoRt, _ringRt, _ribbonRt, _stampRt, _countRt, _rulesRt, _bannerRt, _gustRt, _statusRt;
        Image _glow, _veil, _myVeil, _sepBack, _chrono, _gaugeFill, _ringFill, _statusDot, _statusBack, _ribbon;
        Text _theirName, _theirScore, _myScore, _gaugeLabel, _left, _right, _clock, _ringNum, _status, _ribbonText, _stamp, _stampSub, _count, _rules, _banner, _bannerSub, _gust;
        Image _theirFace, _myFace;
        CanvasGroup _mineGroup, _bannerGroup, _gustGroup, _stampGroup;
        RectTransform _theirScoreRt, _myScoreRt;
        readonly Vector3[] _corners = new Vector3[4], _safeCorners = new Vector3[4];
        float _focus, _shownBand = -1f, _shownNotch = -1f, _countPop, _bannerPop, _bannerTimer, _stampPop, _timerPunch, _punchMine, _punchTheirs, _ribbonPop;
        int _shownCount = -99, _shownScoreMine = -1, _shownScoreTheirs = -1, _shownLead = int.MinValue, _shownState = -1, _shownGauge = -1;
        DuelController.Phase _shownPhase;
        bool _timeUpShown, _ribbonOn;
        string _nameSource, _name = "";

        protected override void Build()
        {
            // ---- Bande de l'adversaire : sa caméra y dessine (encoche comprise) ; ces voiles passent par-dessus.
            _band = Ui.Rect("BandeAdversaire", Root);
            _band.anchorMin = new Vector2(0, 1); _band.anchorMax = new Vector2(1, 1); _band.pivot = new Vector2(0.5f, 1);
            _band.anchoredPosition = Vector2.zero;
            _band.sizeDelta = new Vector2(0, BandHeight);
            _band.SetAsFirstSibling(); // sous la zone sûre et tout ce qu'elle contient
            _veil = Ui.Image(_band, null, new Color(0.08f, 0.05f, 0.18f, 0f), "Voile");
            Ui.Stretch(_veil.rectTransform);
            _veil.enabled = false;
            _glow = Ui.Image(_band, Art.Vignette, new Color(1f, 0.2f, 0.2f, 0f), "Danger");
            Ui.Stretch(_glow.rectTransform);
            _glow.enabled = false;
            Ui.Isolate(_band.gameObject);

            // Voile sur ma moitié quand j'ai lâché (sa bande grandit) : « Tu as lâché… » se lit par-dessus mon Basile.
            _myVeil = Ui.Image(Root, null, new Color(0.08f, 0.05f, 0.18f, 0f), "VoileMoi");
            _myVeilRt = _myVeil.rectTransform;
            Ui.Stretch(_myVeilRt);
            _myVeilRt.SetSiblingIndex(1); // juste après sa bande, sous la zone sûre (le bouton Abandonner reste dessus)
            _myVeil.enabled = false;

            _bandUi = TopStrip("Adversaire", 0f, BandHeight);

            // Sa carte : portrait dans le bout rond, nom, score.
            var card = Ui.Glass(_bandUi, "Carte");
            Ui.Place(card.rectTransform, 0, 1, Pad, -Pad, 400, 130, 0, 1);
            _theirFace = DuelUi.Portrait(card.transform, Palette.Primary, 104);
            Ui.Place((RectTransform)_theirFace.transform.parent, 0, 0.5f, 65, 0, 104, 104);
            _theirName = Ui.Title(card.transform, "", 44, Behind, "Nom");
            Ui.Place(_theirName.rectTransform, 0, 1, 124, -6, 264, 56, 0, 1);
            _theirScore = Ui.Title(card.transform, "0", 60, Color.white, "Score");
            _theirScoreRt = _theirScore.rectTransform;
            Ui.Place(_theirScoreRt, 0, 0, 124, 4, 264, 76, 0, 0);
            Ui.Isolate(card.gameObject);

            // Sa jauge d'équilibre : se remplit et rougit quand sa planche penche.
            var gauge = Ui.Glass(_bandUi, "Jauge");
            Ui.Place(gauge.rectTransform, 1, 1, -Pad, -Pad, 320, 130, 1, 1);
            _gaugeLabel = Ui.Title(gauge.transform, Loc.Get("duel_balance"), 44, Color.white, "Titre");
            Ui.Place(_gaugeLabel.rectTransform, 0.5f, 1, 0, -8, 280, 58, 0.5f, 1);
            var rail = Ui.Image(gauge.transform, Art.Pill, new Color(0.06f, 0.04f, 0.14f, 0.75f), "Rail", true);
            Ui.Place(rail.rectTransform, 0.5f, 0, 0, 22, 260, 40, 0.5f, 0);
            _gaugeFill = Ui.Image(rail.transform, Art.Pill, Palette.Play, "Remplissage", true);
            var fr = _gaugeFill.rectTransform;
            fr.anchorMin = new Vector2(0, 0); fr.anchorMax = new Vector2(0, 1); fr.pivot = new Vector2(0, 0.5f);
            fr.anchoredPosition = new Vector2(5, 0); fr.sizeDelta = new Vector2(30, -10);
            Ui.Isolate(gauge.gameObject);

            // Pastille « en direct » (point rouge qui clignote), « fantôme » ou « connexion… », en bas à gauche de sa bande.
            _statusBack = Ui.Image(_bandUi, Art.Pill, new Color(0.1f, 0.08f, 0.22f, 0.78f), "EnDirect", true);
            _statusRt = _statusBack.rectTransform;
            Ui.Place(_statusRt, 0, 0, Pad, Pad, 370, 66, 0, 0);
            _statusDot = Ui.Image(_statusRt, Art.Circle, Palette.Primary, "Point");
            Ui.Place(_statusDot.rectTransform, 0, 0.5f, 34, 0, 24, 24);
            _status = Ui.Title(_statusRt, Loc.Get("duel_live_wait"), 44, Color.white, "Texte");
            Ui.Stretch(_status.rectTransform, 52, 0, 16, 0);
            Ui.Isolate(_statusRt.gameObject);

            // Ruban « LÉA VA LÂCHER ! » au bas de sa bande (sur ses jambes : sa planche et ses poids restent visibles).
            _ribbon = Ui.Image(_bandUi, Art.Pill, ArtCache.Hex("#E8323C"), "VaLacher", true);
            _ribbonRt = _ribbon.rectTransform;
            Ui.Place(_ribbonRt, 0.5f, 0, 0, 22, 900, 88, 0.5f, 0);
            Ui.Ring(_ribbon, Palette.Outline, 5f);
            _ribbonText = Ui.Title(_ribbonRt, "", 52, Color.white, "Texte");
            Ui.Stretch(_ribbonText.rectTransform, 30, 0, 30, 4);
            Ui.Isolate(_ribbonRt.gameObject);

            // K.O. : tampon dans le bas de sa bande (sous sa carte et sa jauge), sur un voile sombre.
            _stampRt = Ui.Rect("KO", _bandUi);
            Ui.Place(_stampRt, 0.5f, 0, 0, 140, 1000, 220);
            _stampGroup = _stampRt.gameObject.AddComponent<CanvasGroup>();
            _stampGroup.blocksRaycasts = false;
            _stamp = Ui.Title(_stampRt, Loc.Get("duel_ko"), 130, Palette.Accent, "Titre");
            Ui.Place(_stamp.rectTransform, 0.5f, 1, 0, 0, 1000, 140, 0.5f, 1);
            _stampSub = Ui.Title(_stampRt, "", 52, Color.white, "Sous");
            Ui.Place(_stampSub.rectTransform, 0.5f, 0, 0, 0, 1000, 72, 0.5f, 0);
            Ui.Isolate(_stampRt.gameObject);

            // ---- Barre du duel : qui mène, l'écart, le chrono doré au milieu.
            _sep = TopStrip("BarreDuel", BandHeight, SepHeight);
            _sepBack = Ui.Image(_sep, null, SepColor, "Fond");
            Ui.Stretch(_sepBack.rectTransform);
            var lineTop = Ui.Image(_sep, null, Palette.Accent, "LigneHaut");
            Ui.Place(lineTop.rectTransform, 0.5f, 1, 0, 0, 0, 5, 0.5f, 1);
            lineTop.rectTransform.anchorMin = new Vector2(0, 1); lineTop.rectTransform.anchorMax = new Vector2(1, 1);
            var lineBottom = Ui.Image(_sep, null, Palette.Accent, "LigneBas");
            Ui.Place(lineBottom.rectTransform, 0.5f, 0, 0, 0, 0, 5, 0.5f, 0);
            lineBottom.rectTransform.anchorMin = new Vector2(0, 0); lineBottom.rectTransform.anchorMax = new Vector2(1, 0);
            _left = DuelUi.Rich(SideText(-1));
            _right = DuelUi.Rich(SideText(1));

            var chrono = Ui.Image(_sep, Art.Button, Palette.Accent, "Chrono", true);
            _chrono = chrono;
            _chronoRt = chrono.rectTransform;
            Ui.Place(_chronoRt, 0.5f, 0.5f, 0, 0, ChronoWidth, ChronoHeight);
            _clock = Ui.Title(_chronoRt, "3:00", 60, Color.white, "Temps");
            Ui.Stretch(_clock.rectTransform, 10, 6, 10, 14);
            Ui.Isolate(_chronoRt.gameObject);

            // Dernier poids : un anneau qui se vide remplace le chrono.
            _ringRt = Ui.Rect("DernierPoids", _sep);
            Ui.Place(_ringRt, 0.5f, 0.5f, 0, 0, 150, 150);
            var disc = Ui.Image(_ringRt, Art.Circle, ArtCache.Hex("#2A1E3D"), "Fond");
            Ui.Stretch(disc.rectTransform, 12, 12, 12, 12);
            _ringFill = Ui.Image(_ringRt, Art.Ring, Palette.Accent, "Anneau");
            Ui.Stretch(_ringFill.rectTransform);
            _ringFill.type = Image.Type.Filled; _ringFill.fillMethod = Image.FillMethod.Radial360;
            _ringFill.fillOrigin = (int)Image.Origin360.Top; _ringFill.fillClockwise = false;
            _ringNum = Ui.Title(_ringRt, "3", 80, Color.white, "Secondes");
            Ui.Stretch(_ringNum.rectTransform, 20, 20, 20, 26);
            Ui.Isolate(_ringRt.gameObject);

            // ---- Ma carte (à gauche de ma ligne ; le niveau et « Suivant » sont ceux de l'interface de jeu).
            _mine = Ui.Glass(Safe, "Moi").rectTransform;
            Ui.Place(_mine, 0, 1, Pad, -RowTop, 320, RowHeight, 0, 1);
            _mineGroup = _mine.gameObject.AddComponent<CanvasGroup>();
            _mineGroup.blocksRaycasts = false;
            _myFace = DuelUi.Portrait(_mine, Palette.Secondary, 96);
            Ui.Place((RectTransform)_myFace.transform.parent, 0, 0.5f, 60, 0, 96, 96);
            var me = Ui.Title(_mine, Loc.Get("duel_you"), 44, ArtCache.Hex("#7CC4FF"), "Nom");
            Ui.Place(me.rectTransform, 0, 1, 116, -4, 192, 56, 0, 1);
            _myScore = Ui.Title(_mine, "0", 60, Color.white, "Score");
            _myScoreRt = _myScore.rectTransform;
            Ui.Place(_myScoreRt, 0, 0, 116, 2, 192, 76, 0, 0);
            Ui.Isolate(_mine.gameObject);

            // ---- Départ : « 3, 2, 1, Partez ! » au milieu de mon écran, la règle entre le poids tenu et le chiffre.
            _rulesRt = Ui.Rect("Regle", Safe);
            Ui.Place(_rulesRt, 0.5f, 0.5f, 0, 165, 740, 90);
            var rulesBack = Ui.Image(_rulesRt, Art.Pill, new Color(0.1f, 0.08f, 0.22f, 0.78f), "Fond", true);
            Ui.Stretch(rulesBack.rectTransform);
            _rules = Ui.Title(_rulesRt, Loc.Get("duel_first_falls"), 48, Color.white, "Texte");
            Ui.Stretch(_rules.rectTransform, 30, 0, 30, 4);

            _countRt = Ui.Rect("Compte", Safe);
            Ui.Place(_countRt, 0.5f, 0.5f, 0, -40, 900, 360);
            _count = Ui.Title(_countRt, "3", 300, Palette.Accent);
            Ui.Stretch(_count.rectTransform);
            _count.horizontalOverflow = HorizontalWrapMode.Overflow;
            // Contour fin : celui d'un titre (6 % de la taille) rendait les gros chiffres pâteux.
            foreach (var sh in _count.GetComponents<Shadow>()) UnityEngine.Object.DestroyImmediate(sh);
            Ui.Outlined(_count, 6f);
            Ui.Isolate(_countRt.gameObject);

            // ---- Bandeau (temps écoulé, j'ai lâché) : sur mon écran, sous la barre du duel.
            _bannerRt = Ui.Rect("Bandeau", Safe);
            Ui.Place(_bannerRt, 0.5f, 0.5f, 0, 0, 1000, 280);
            _bannerGroup = _bannerRt.gameObject.AddComponent<CanvasGroup>();
            _bannerGroup.blocksRaycasts = false;
            _banner = Ui.Title(_bannerRt, "", 120, Palette.Accent, "Titre");
            Ui.Place(_banner.rectTransform, 0.5f, 1, 0, 0, 1000, 160, 0.5f, 1);
            _bannerSub = Ui.Title(_bannerRt, "", 52, Color.white, "Sous");
            Ui.Place(_bannerSub.rectTransform, 0.5f, 0, 0, 20, 1000, 80, 0.5f, 0);
            Ui.Isolate(_bannerRt.gameObject);

            // ---- Rafale commune bientôt (en bas, sur l'herbe, sans toucher le bouton Abandonner)
            _gustRt = Ui.Rect("RafaleBientot", Safe);
            Ui.Place(_gustRt, 0.5f, 0, 0, 110, 760, 96, 0.5f, 0);
            _gustGroup = _gustRt.gameObject.AddComponent<CanvasGroup>();
            _gustGroup.blocksRaycasts = false;
            var gp = Ui.Image(_gustRt, Art.Pill, ArtCache.Hex("#2F7BEA"), "Fond", true);
            Ui.Stretch(gp.rectTransform);
            _gust = Ui.Title(_gustRt, "", 44);
            Ui.Stretch(_gust.rectTransform, 30, 0, 30, 4);

            // ---- Abandonner (seul élément touchable, en bas à gauche) : un vrai rond, sombre et translucide comme les
            // pastilles du duel, cerclé de blanc, la croix blanche bien au centre. Le bouton « bonbon » rond (sprite
            // découpé en 9, plus haut que large à cause de son relief) faisait une tache lourde et un peu ovale sur l'herbe.
            var quit = Ui.Image(Safe, Art.Circle, new Color(0.1f, 0.08f, 0.22f, 0.78f), "Abandonner");
            Ui.Place(quit.rectTransform, 0, 0, 24, 24, QuitSize, QuitSize, 0, 0);
            Ui.Ring(quit, new Color(1f, 1f, 1f, 0.9f), 4f);
            quit.raycastTarget = true;
            var quitBtn = quit.gameObject.AddComponent<Button>();
            quitBtn.transition = Selectable.Transition.None;
            var nav = quitBtn.navigation; nav.mode = Navigation.Mode.None; quitBtn.navigation = nav;
            quitBtn.onClick.AddListener(() => { Ui.Click?.Invoke(); App.DuelAskQuit(); });
            quit.gameObject.AddComponent<PressScale>();
            var cross = Ui.Image(quit.rectTransform, Art.IconSprite(Icon.Close), Color.white, "Croix");
            cross.preserveAspect = true;
            Ui.Place(cross.rectTransform, 0.5f, 0.5f, 0, 0, 64, 64);
        }

        /// <summary>Bande pleine largeur, accrochée en haut de la zone sûre (y vers le bas).</summary>
        RectTransform TopStrip(string name, float top, float height)
        {
            var rt = Ui.Rect(name, Safe);
            rt.anchorMin = new Vector2(0, 1); rt.anchorMax = new Vector2(1, 1); rt.pivot = new Vector2(0.5f, 1);
            rt.anchoredPosition = new Vector2(0, -top);
            rt.sizeDelta = new Vector2(0, height);
            return rt;
        }

        /// <summary>Texte d'un côté de la barre du duel, centré dans sa moitié (le chrono occupe le milieu).</summary>
        Text SideText(int side)
        {
            var t = Ui.Title(_sep, "", 48, Color.white, side < 0 ? "Gauche" : "Droite");
            var rt = t.rectTransform;
            float inner = ChronoWidth * 0.5f + 16f;
            rt.anchorMin = new Vector2(side < 0 ? 0f : 0.5f, 0f);
            rt.anchorMax = new Vector2(side < 0 ? 0.5f : 1f, 1f);
            rt.offsetMin = new Vector2(side < 0 ? 20f : inner, 4f);
            rt.offsetMax = new Vector2(side < 0 ? -inner : -20f, -4f);
            return t;
        }

        public override void Show()
        {
            Root.gameObject.SetActive(true);
            Refresh();
        }

        public override void Refresh()
        {
            var d = App.Duel;
            _myFace.sprite = Art.Portrait(AvatarCatalog.MyHead(App.Profile));
            _theirFace.sprite = Art.Portrait(d.TheirHeadDef);
            _nameSource = d.TheirName;
            _name = (d.TheirName ?? "").ToUpperInvariant();
            _theirName.text = _name;
            _shownPhase = (DuelController.Phase)(-1);
            _shownCount = -99;
            _shownScoreMine = _shownScoreTheirs = -1;
            _shownLead = int.MinValue;
            _shownState = -1;
            _shownGauge = -1;
            _timeUpShown = false;
            _timerPunch = 0f;
            _focus = 0f;
            _shownBand = -1f;
            _bannerTimer = 0f;
            _stampPop = 0f;
            _ribbonOn = false;
            _bannerRt.gameObject.SetActive(false);
            _stampRt.gameObject.SetActive(false);
            _ribbonRt.gameObject.SetActive(false);
            _ringRt.gameObject.SetActive(false);
            _countRt.gameObject.SetActive(false);
            _rulesRt.gameObject.SetActive(false);
            _gustRt.gameObject.SetActive(false);
            _veil.enabled = false;
            _myVeil.enabled = false;
            _sepBack.color = SepColor;
            _stampSub.text = "";
            _gaugeLabel.text = Loc.Get("duel_balance");
            _gaugeLabel.color = Color.white;
        }

        void ShowBanner(string title, string sub, Color color, float seconds)
        {
            _banner.text = title;
            _banner.color = color;
            _bannerSub.text = sub;
            _bannerPop = 1f;
            _bannerTimer = seconds;
            _bannerRt.gameObject.SetActive(true);
        }

        public override void Tick(float dt)
        {
            var d = App.Duel;
            var s = App.Session;
            var phase = d.Current;
            bool playing = phase == DuelController.Phase.Playing;
            bool counting = phase == DuelController.Phase.Countdown;
            bool last = phase == DuelController.Phase.LastWeight;
            // Son nom en capitales, recalculé seulement s'il change (pas de texte créé à chaque image).
            if (!ReferenceEquals(d.TheirName, _nameSource)) { _nameSource = d.TheirName; _name = (d.TheirName ?? "").ToUpperInvariant(); _theirName.text = _name; }
            string name = _name;
            if (phase != _shownPhase)
            {
                if (last)
                {
                    // K.O. : le tampon claque sur sa bande, la barre du duel devient dorée.
                    _stampSub.text = Loc.Format("duel_they_fell", name);
                    _stampPop = 1f;
                    _stampRt.gameObject.SetActive(true);
                    App.PlaySfx(Sfx.Lift);
                    App.HapticMedium();
                }
                else if (phase == DuelController.Phase.Waiting && d.IFell && !d.TheyFell)
                    ShowBanner(Loc.Get("duel_you_fell"), Loc.Format("duel_wait_them", d.TheirName), Color.white, 99f);
                else if (playing && _shownPhase == DuelController.Phase.Countdown)
                    _countPop = 1f;
                _shownPhase = phase;
            }

            UpdateBand(d, dt);
            UpdateClock(d, phase, dt);

            // Temps écoulé : les deux parties s'arrêtent, le meilleur score gagne.
            if (d.TimeUp && !_timeUpShown)
            {
                _timeUpShown = true;
                ShowBanner(Loc.Get("duel_time_up"), Loc.Get("duel_time_up_sub"), ArtCache.Hex("#FF8A3D"), 99f);
                App.PlaySfx(Sfx.Chime, 4);
                App.HapticMedium();
            }

            // Scores : ils bondissent quand ils montent.
            int mine = s.Score;
            if (mine != _shownScoreMine) { if (_shownScoreMine >= 0 && mine > _shownScoreMine) _punchMine = 1f; _shownScoreMine = mine; _myScore.text = Loc.FormatScore(mine); }
            int theirs = d.Opponent != null ? d.Opponent.Score : 0;
            if (theirs != _shownScoreTheirs) { if (_shownScoreTheirs >= 0 && theirs > _shownScoreTheirs) _punchTheirs = 1f; _shownScoreTheirs = theirs; _theirScore.text = Loc.FormatScore(theirs); }
            _punchMine = Mathf.MoveTowards(_punchMine, 0f, dt * 4f);
            _punchTheirs = Mathf.MoveTowards(_punchTheirs, 0f, dt * 4f);
            _myScoreRt.localScale = Vector3.one * (1f + 0.18f * _punchMine);
            _theirScoreRt.localScale = Vector3.one * (1f + 0.18f * _punchTheirs);

            UpdateSides(d, phase, mine, theirs);
            UpdateOpponent(d, phase, name, dt);

            // Compte à rebours : 3, 2, 1, Partez ! (la règle du duel au-dessus).
            bool count = counting || _countPop > 0f;
            if (_countRt.gameObject.activeSelf != count) _countRt.gameObject.SetActive(count);
            if (_rulesRt.gameObject.activeSelf != counting) _rulesRt.gameObject.SetActive(counting);
            if (count)
            {
                int n = counting ? Mathf.CeilToInt(d.Countdown) : 0;
                if (n != _shownCount)
                {
                    _shownCount = n;
                    _count.text = n > 0 ? n.ToString() : Loc.Get("duel_go");
                    _count.fontSize = Mathf.RoundToInt((n > 0 ? 300 : 190) * Ui.TextScale);
                    _count.color = n > 0 ? Palette.Accent : Palette.Play;
                    _countRt.localScale = Vector3.one * 1.6f;
                    App.PlaySfx(n > 0 ? Sfx.Click : Sfx.Lift, n > 0 ? 3 - n : 0, n > 0 ? 0.9f : 1f);
                    if (n <= 0) { _countPop = 0.9f; App.HapticMedium(); }
                }
                _countRt.localScale = Vector3.Lerp(_countRt.localScale, Vector3.one, 1f - Mathf.Exp(-dt * 10f));
                if (!counting)
                {
                    _countPop = Mathf.MoveTowards(_countPop, 0f, dt);
                    var c = _count.color; c.a = Mathf.Clamp01(_countPop / 0.4f); _count.color = c;
                }
            }

            // Bandeau : sous la barre du duel (qui descend quand sa bande grandit).
            if (_bannerRt.gameObject.activeSelf)
            {
                if (phase == DuelController.Phase.Results || counting) _bannerTimer = 0f;
                _bannerTimer -= dt;
                _bannerPop = Mathf.MoveTowards(_bannerPop, 0f, dt * 3f);
                _bannerRt.localScale = Vector3.one * (1f + 0.5f * _bannerPop * _bannerPop);
                _bannerGroup.alpha = Mathf.Clamp01(_bannerTimer / 0.3f);
                float below = _shownBand + SepHeight;
                float rest = Safe.rect.height - below;
                _bannerRt.anchoredPosition = new Vector2(0, Safe.rect.height * 0.5f - below - rest * 0.42f);
                if (_bannerTimer <= 0f) _bannerRt.gameObject.SetActive(false);
            }

            // Rafale commune bientôt
            float next = s.NextGustIn;
            bool gust = playing && next > 0f && next <= 8f && s.WindPhase == WindPhase.None;
            if (_gustRt.gameObject.activeSelf != gust) _gustRt.gameObject.SetActive(gust);
            if (gust)
            {
                _gust.text = Loc.Format("duel_gust_soon", DuelUi.Clock(Mathf.Ceil(next)));
                _gustGroup.alpha = Mathf.Clamp01((8f - next) / 0.4f);
            }
        }

        /// <summary>
        /// Taille de sa bande (elle grandit quand j'ai lâché et qu'il tient encore) et cadrage de sa caméra, à chaque image.
        /// </summary>
        void UpdateBand(DuelController d, float dt)
        {
            var phase = d.Current;
            bool focus = d.IFell && !d.TheyFell && (phase == DuelController.Phase.Waiting || phase == DuelController.Phase.Playing || phase == DuelController.Phase.LastWeight);
            _focus = Mathf.MoveTowards(_focus, focus ? 1f : 0f, dt * 1.8f);
            float f = Mathf.SmoothStep(0f, 1f, _focus);
            float safeH = Safe.rect.height;
            float visible = Mathf.Lerp(BandHeight, Mathf.Max(BandHeight, safeH * FocusShare), f);
            float notch = Mathf.Max(0f, Root.rect.height * (1f - Safe.anchorMax.y));
            if (Mathf.Abs(visible - _shownBand) > 0.5f || Mathf.Abs(notch - _shownNotch) > 0.5f)
            {
                _shownBand = visible;
                _shownNotch = notch;
                _band.sizeDelta = new Vector2(0, notch + visible);
                _bandUi.sizeDelta = new Vector2(0, visible);
                _sep.anchoredPosition = new Vector2(0, -visible);
                _myVeilRt.offsetMax = new Vector2(0, -(notch + visible + SepHeight));
            }
            _mineGroup.alpha = 1f - f;
            bool veil = f > 0.01f;
            if (_myVeil.enabled != veil) _myVeil.enabled = veil;
            if (veil) _myVeil.color = new Color(0.08f, 0.05f, 0.18f, 0.45f * f);

            if (d.View == null) return;
            _band.GetWorldCorners(_corners);
            Safe.GetWorldCorners(_safeCorners);
            // Canvas en superposition : les coins sont directement en pixels d'écran.
            var rect = new Rect(_corners[0].x, _corners[0].y, _corners[2].x - _corners[0].x, _corners[2].y - _corners[0].y);
            d.View.Frame(rect, _safeCorners[1].y);
        }

        /// <summary>Chrono à rebours (3:00 → 0:00), « VS » pendant le départ, anneau qui se vide au dernier poids.</summary>
        void UpdateClock(DuelController d, DuelController.Phase phase, float dt)
        {
            bool last = phase == DuelController.Phase.LastWeight;
            if (_ringRt.gameObject.activeSelf != last) _ringRt.gameObject.SetActive(last);
            if (_chronoRt.gameObject.activeSelf == last) _chronoRt.gameObject.SetActive(!last);
            if (last)
            {
                float left = d.LastWeightLeft, total = Mathf.Max(0.1f, d.LastWeightTotal);
                _ringFill.fillAmount = left / total;
                string txt = Mathf.CeilToInt(left).ToString();
                if (_ringNum.text != txt) { _ringNum.text = txt; _ringRt.localScale = Vector3.one * 1.25f; }
                _ringRt.localScale = Vector3.Lerp(_ringRt.localScale, Vector3.one, 1f - Mathf.Exp(-dt * 9f));
                return;
            }
            if (phase == DuelController.Phase.Countdown)
            {
                string vs = Loc.Get("duel_vs");
                if (_clock.text != vs) _clock.text = vs;
                _clock.color = Color.white;
                _chronoRt.localScale = Vector3.one;
                return;
            }
            float time = d.Elapsed;
            if (d.HasTimeLimit)
            {
                float left = d.TimeLeft;
                int sec = Mathf.CeilToInt(left);
                string clock = DuelUi.Clock(sec);
                if (_clock.text != clock)
                {
                    _clock.text = clock;
                    // Les 10 dernières secondes en rouge, qui battent et cliquettent.
                    bool playing = phase == DuelController.Phase.Playing && !d.IFell;
                    if (playing && sec <= 10 && sec > 0) { _timerPunch = 1f; App.PlaySfx(Sfx.Click, 10 - sec, sec <= 5 ? 0.8f : 0.5f); }
                }
                bool hurry = left <= 10.5f && phase == DuelController.Phase.Playing;
                _clock.color = hurry ? Hurry : Color.white;
            }
            else
            {
                string clock = DuelUi.Clock(time);
                if (_clock.text != clock) _clock.text = clock;
            }
            _timerPunch = Mathf.MoveTowards(_timerPunch, 0f, dt * 3f);
            // Le chrono bat doucement quand la pression monte (la planche devient plus sensible).
            float pressure = Mathf.Clamp01((time - App.Tuning.duel.pressureFromSeconds) / 60f);
            _chronoRt.localScale = Vector3.one * (1f + 0.22f * _timerPunch + pressure * 0.05f * Mathf.Sin(Time.unscaledTime * 6f));
        }

        /// <summary>Barre du duel : départ (mêmes poids, durée), partie (qui mène, écart), dernier poids (doré).</summary>
        void UpdateSides(DuelController d, DuelController.Phase phase, int mine, int theirs)
        {
            int state = phase == DuelController.Phase.Countdown ? 0
                : phase == DuelController.Phase.LastWeight ? 1
                : d.IFell && !d.TheyFell ? 2
                : 3;
            int lead = state == 3 ? mine - theirs : 0;
            if (state == _shownState && (state != 3 || lead == _shownLead)) return;
            _shownState = state;
            _shownLead = lead;
            _sepBack.color = state == 1 ? Palette.Accent : SepColor;
            switch (state)
            {
                case 0 when !d.VsGhost && d.Them != null && d.Them.Record != null:
                    // Avant le départ : son bilan et le mien, comme aux échecs (adversaire d'une version d'avant : voir plus bas).
                    SetSide(_left, DuelUi.Tint(DuelUi.Plain(_name, 9), DuelUi.Lost) + "  " + DuelUi.Record(d.Them.Record), Color.white);
                    SetSide(_right, DuelUi.Tint(Loc.Get("duel_you"), "#8CC8FF") + "  " + DuelUi.Record(DuelRecord.Of(App.Profile)), Color.white);
                    break;
                case 0:
                    SetSide(_left, Loc.Get("duel_same_weights"), Color.white);
                    SetSide(_right, d.HasTimeLimit ? Loc.Format("duel_minutes", Mathf.RoundToInt(App.Tuning.duel.timeLimitSeconds / 60f)) : Loc.Get("duel_no_limit"), Color.white);
                    break;
                case 1:
                    SetSide(_left, Loc.Get("duel_last_weight_short"), Color.white);
                    SetSide(_right, Loc.Get("duel_drop_it"), Color.white);
                    break;
                case 2:
                    SetSide(_left, Loc.Get("duel_you_fell_short"), Behind);
                    SetSide(_right, Loc.FormatScore(mine), Color.white);
                    break;
                default:
                    if (lead > 0) { SetSide(_left, Loc.Get("duel_lead_me"), Lead); SetSide(_right, "+" + Loc.FormatScore(lead), Lead); }
                    else if (lead < 0) { SetSide(_left, Loc.Get("duel_lead_them"), Behind); SetSide(_right, "-" + Loc.FormatScore(-lead), Behind); }
                    else { SetSide(_left, Loc.Get("duel_lead_tie"), Color.white); SetSide(_right, "0", Color.white); }
                    break;
            }
        }

        static void SetSide(Text t, string text, Color color)
        {
            t.text = text;
            t.color = color;
        }

        /// <summary>Sa bande : jauge d'équilibre, voile rouge du danger, pastille en direct, ruban « va lâcher », K.O.</summary>
        void UpdateOpponent(DuelController d, DuelController.Phase phase, string name, float dt)
        {
            bool fell = d.TheyFell;
            float raw = d.Opponent != null && !fell ? Mathf.Clamp01(d.Opponent.Danger) : 0f;
            float danger = Mathf.Clamp01((raw - 0.55f) / 0.45f);
            float beat = danger > 0.6f ? 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 10f) : 1f;
            _glow.color = new Color(1f, 0.22f, 0.22f, danger * 0.85f * beat);
            bool glowOn = danger > 0.01f;
            if (_glow.enabled != glowOn) _glow.enabled = glowOn;

            // Jauge : remplie de son danger, du vert au rouge ; le titre passe à « DANGER ! ».
            int gauge = Mathf.RoundToInt(raw * 100f);
            if (gauge != _shownGauge)
            {
                bool wasDanger = _shownGauge >= 70;
                _shownGauge = gauge;
                float w = Mathf.Max(30f, (260f - 10f) * raw);
                _gaugeFill.rectTransform.sizeDelta = new Vector2(w, -10f);
                _gaugeFill.color = raw < 0.5f ? Color.Lerp(Palette.Play, Palette.Accent, raw / 0.5f) : Color.Lerp(Palette.Accent, Hurry, (raw - 0.5f) / 0.5f);
                bool isDanger = gauge >= 70;
                if (isDanger != wasDanger || _gaugeLabel.text.Length == 0)
                {
                    _gaugeLabel.text = Loc.Get(isDanger ? "duel_danger" : "duel_balance");
                    _gaugeLabel.color = isDanger ? ArtCache.Hex("#FF6B73") : Color.white;
                }
            }

            // Ruban « … VA LÂCHER ! » quand sa planche est au bord ; il remplace la pastille le temps du danger.
            bool ribbon = phase == DuelController.Phase.Playing && !fell && raw >= 0.8f;
            if (ribbon != _ribbonOn)
            {
                _ribbonOn = ribbon;
                _ribbonRt.gameObject.SetActive(ribbon);
                if (ribbon) { _ribbonText.text = Loc.Format("duel_will_fall", name); _ribbonPop = 1f; }
            }
            if (ribbon)
            {
                _ribbonPop = Mathf.MoveTowards(_ribbonPop, 0f, dt * 4f);
                _ribbonRt.localScale = Vector3.one * (1f + 0.25f * _ribbonPop + 0.03f * Mathf.Sin(Time.unscaledTime * 12f));
            }
            bool status = !ribbon && !fell;
            if (_statusRt.gameObject.activeSelf != status) _statusRt.gameObject.SetActive(status);
            if (status)
            {
                bool live = d.Live;
                string text = d.VsGhost ? Loc.Get("duel_ghost_tag") : live ? Loc.Get("duel_live_tag") : Loc.Get("duel_live_wait");
                if (_status.text != text) _status.text = text;
                _statusBack.color = d.VsGhost ? new Color(0.4f, 0.24f, 0.7f, 0.85f) : new Color(0.1f, 0.08f, 0.22f, 0.78f);
                _statusDot.color = d.VsGhost ? Color.white
                    : live ? new Color(1f, 0.3f, 0.3f, Mathf.PingPong(Time.unscaledTime * 1.6f, 1f) > 0.35f ? 1f : 0.25f) : Palette.Muted;
            }

            // K.O. : voile sombre et tampon qui claque, puis reste.
            bool ko = phase == DuelController.Phase.LastWeight || (fell && phase == DuelController.Phase.Waiting);
            if (_stampRt.gameObject.activeSelf != ko) _stampRt.gameObject.SetActive(ko);
            if (_veil.enabled != ko) _veil.enabled = ko;
            if (ko)
            {
                if (string.IsNullOrEmpty(_stampSub.text)) _stampSub.text = Loc.Format("duel_they_fell", name);
                _stampPop = Mathf.MoveTowards(_stampPop, 0f, dt * 3f);
                _stampRt.localScale = Vector3.one * (1f + 0.6f * _stampPop * _stampPop);
                _stampGroup.alpha = 1f - 0.5f * _stampPop;
                var v = _veil.color; v.a = Mathf.MoveTowards(v.a, 0.5f, dt * 2f); _veil.color = v;
            }
            else if (_veil.color.a > 0f) { var v = _veil.color; v.a = 0f; _veil.color = v; }
        }
    }

    // ===================================================================== Résultat

    /// <summary>
    /// Fin du duel (1.4), dans le style de l'entrée du duel : le titre (Victoire / Défaite / Égalité) qui claque, des
    /// rayons et des confettis pour une victoire, puis une carte VS aux coins arrondis : toi en bleu à gauche, l'ami en
    /// rouge à droite, avec portrait, nom, score en grand et temps tenu. Le gagnant porte la couronne et flotte dans un
    /// halo doré ; le perdant pâlit. Duel fini au temps (3 minutes, personne n'a lâché) : étiquette « Temps écoulé ».
    /// Dessous : les pièces gagnées qui défilent, la progression vers la tête Challenger, Revanche, Accueil, Inviter.
    /// </summary>
    public sealed class DuelResultScreen : UiScreen
    {
        const float CardTop = -430f, CardHeight = 560f, ColX = 250f, FaceY = -165f, CrownY = -44f; // couronne recentrée dans son image (1.5) : remontée d'autant

        sealed class Side
        {
            public RectTransform Col, Crown;
            public Image Halo, Face, Disc;
            public Text Name, Score, Time, Record;
        }

        Text _title, _sub, _coins, _wins, _record, _timeTag, _leagueGain, _leagueTotal;
        GameObject _leagueBand, _challengerBand;
        LeagueUi.Badge _leagueBadge;
        GameObject _between;
        Text _betweenScore;
        Image _rays, _challenger, _coinPile;
        RectTransform _winsFill, _tagRt, _confettiRoot, _coinRow;
        Side _me, _them;
        Button _rematch;
        float _t;
        int _coinsTarget, _coinsShown = -1;
        bool _coinsDone;
        readonly List<(RectTransform rt, Image img, Vector2 v, float spin, float age)> _confetti = new List<(RectTransform, Image, Vector2, float, float)>();

        protected override void Build()
        {
            _rays = Ui.Image(Safe, Art.Rays, new Color(1, 0.9f, 0.5f, 0.35f), "Rayons");
            Ui.Place(_rays.rectTransform, 0.5f, 1, 0, -260, 1400, 1400);
            _rays.gameObject.AddComponent<Spin>().Speed = 14f;
            Ui.Isolate(_rays.gameObject);
            _title = Ui.Title(Safe, "", 130, Palette.Accent);
            Ui.Place(_title.rectTransform, 0.5f, 1, 0, -190, 1000, 170);
            _title.horizontalOverflow = HorizontalWrapMode.Overflow;
            _sub = Ui.Title(Safe, "", 46);
            Ui.Place(_sub.rectTransform, 0.5f, 1, 0, -308, 980, 70);

            // « Temps écoulé » : le duel s'est fini au temps, le meilleur score a gagné.
            var tag = Ui.Image(Safe, Art.Pill, ArtCache.Hex("#FF8A3D"), "TempsEcoule", true);
            _tagRt = tag.rectTransform;
            Ui.Place(_tagRt, 0.5f, 1, 0, -380, 560, 64);
            _timeTag = Ui.Title(tag.transform, "", 34, Color.white);
            Ui.Stretch(_timeTag.rectTransform, 24, 2, 24, 0);

            // ---- Carte VS : bleu à gauche, rouge à droite, rayons, découpés aux coins arrondis.
            var card = Ui.Image(Safe, Art.Deep, Color.white, "Duel", true);
            Ui.Place(card.rectTransform, 0.5f, 1, 0, CardTop, 1000, CardHeight, 0.5f, 1);
            var clip = DuelUi.Rounded(card.transform, Color.white, 52, "Decoupe");
            Ui.Stretch(clip.rectTransform, 10, 10, 10, 10);
            clip.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var blue = Ui.Image(clip.transform, null, new Color(0.29f, 0.61f, 1f, 0.55f), "Bleu");
            Ui.Place(blue.rectTransform, 0, 0.5f, -120, 0, 720, 1000, 0, 0.5f);
            blue.rectTransform.localRotation = Quaternion.Euler(0, 0, -14f);
            var red = Ui.Image(clip.transform, null, new Color(1f, 0.35f, 0.37f, 0.55f), "Rouge");
            Ui.Place(red.rectTransform, 1, 0.5f, 120, 0, 720, 1000, 1, 0.5f);
            red.rectTransform.localRotation = Quaternion.Euler(0, 0, -14f);
            var cardRays = Ui.Image(clip.transform, Art.Rays, new Color(1f, 0.85f, 0.4f, 0.3f), "Rayons");
            Ui.Place(cardRays.rectTransform, 0.5f, 1, 0, FaceY, 900, 900);
            cardRays.gameObject.AddComponent<Spin>().Speed = -10f;
            Ui.Isolate(cardRays.gameObject);

            _me = Column(card.transform, -ColX, Palette.Secondary, ArtCache.Hex("#BFE0FF"));
            _them = Column(card.transform, ColX, Palette.Primary, ArtCache.Hex("#FFC2C4"));
            var vsGlow = Ui.Image(card.transform, Art.SoftDisc, new Color(1f, 0.8f, 0.3f, 0.55f), "Halo");
            Ui.Place(vsGlow.rectTransform, 0.5f, 1, 0, FaceY, 260, 260);
            var vs = Ui.Title(card.transform, "VS", 104, Palette.Accent, "VS");
            Ui.Place(vs.rectTransform, 0.5f, 1, 0, FaceY, 220, 140);

            // « Entre vous 3 - 1 » : nos duels l'un contre l'autre, sous le VS.
            var between = Ui.Rect("EntreVous", card.transform);
            Ui.Place(between, 0.5f, 1, 0, -280, 220, 136);
            _between = between.gameObject;
            var bl = Ui.Title(between, Loc.Get("rec_between"), 28, ArtCache.Hex("#FFE9A8"));
            Ui.Place(bl.rectTransform, 0.5f, 1, 0, -20, 220, 40);
            var bp = Ui.Image(between, Art.Pill, new Color(0.1f, 0.08f, 0.2f, 0.92f), "Score", true);
            Ui.Place(bp.rectTransform, 0.5f, 0, 0, 46, 190, 92);
            _betweenScore = Ui.Title(bp.transform, "", 54, Palette.Accent);
            Ui.Stretch(_betweenScore.rectTransform, 14, 2, 14, 0);

            // ---- Pièces gagnées : un tas de pièces et le gain qui défile.
            var coinRow = Ui.Glass(Safe, "Pieces");
            _coinRow = coinRow.rectTransform;
            Ui.Place(_coinRow, 0.5f, 1, 0, CardTop - CardHeight - 92, 460, 124);
            _coinPile = Ui.Icon(coinRow.transform, Art.CoinPile(3), "Tas");
            Ui.Place(_coinPile.rectTransform, 0.5f, 0.5f, -120, 2, 120, 120);
            _coins = Ui.Title(coinRow.transform, "+0", 70, Palette.Accent);
            Ui.Place(_coins.rectTransform, 0.5f, 0.5f, 60, 0, 260, 100);
            _coins.horizontalOverflow = HorizontalWrapMode.Overflow;

            // ---- Vers la tête Challenger (même bandeau que l'entrée du duel).
            // ---- Duel classé : les points de ligue gagnés, le total de la semaine, ma place et ma division.
            var lg = Ui.Image(Safe, Art.Deep, Color.white, "Ligue", true);
            Ui.Place(lg.rectTransform, 0.5f, 1, 0, CardTop - CardHeight - 184, 1000, 150, 0.5f, 1);
            _leagueBand = lg.gameObject;
            _leagueBadge = LeagueUi.MakeBadge(lg.transform, 116);
            Ui.Place(_leagueBadge.Root, 0, 0.5f, 88, 0, 116, 116);
            _leagueGain = Ui.Title(lg.transform, "", 50, Palette.Accent, "Gain");
            Ui.Place(_leagueGain.rectTransform, 0, 0.5f, 172, 30, 470, 64, 0, 0.5f);
            _leagueGain.alignment = TextAnchor.MiddleLeft;
            _leagueTotal = Ui.Title(lg.transform, "", 32, ArtCache.Hex("#D8E9FF"), "Total");
            Ui.Place(_leagueTotal.rectTransform, 0, 0.5f, 172, -32, 470, 46, 0, 0.5f);
            _leagueTotal.alignment = TextAnchor.MiddleLeft;
            var board = Ui.Button(lg.transform, Loc.Get("league_open"), Palette.Accent, App.OpenLeague, Icon.Trophy, 36, "Classement");
            Ui.Place((RectTransform)board.transform, 1, 0.5f, -20, 0, 330, 116, 1, 0.5f);

            var ch = Ui.Glass(Safe, "Challenger");
            _challengerBand = ch.gameObject;
            Ui.Place(ch.rectTransform, 0.5f, 1, 0, CardTop - CardHeight - 184, 1000, 140, 0.5f, 1);
            _challenger = DuelUi.Portrait(ch.transform, Palette.Primary, 116);
            Ui.Place((RectTransform)_challenger.transform.parent, 0, 0.5f, 84, 0, 116, 116);
            _wins = Ui.Title(ch.transform, "", 42, Color.white, "Victoires");
            Ui.Place(_wins.rectTransform, 0, 0.5f, 170, 36, 790, 54, 0, 0.5f);
            _wins.alignment = TextAnchor.MiddleLeft;
            var bar = Ui.Rect("Jauge", ch.transform);
            Ui.Place(bar, 0, 0.5f, 170, -6, 780, 30, 0, 0.5f);
            _winsFill = MetaUi.Bar(bar, Art, Palette.Primary);
            Ui.Stretch((RectTransform)_winsFill.parent);
            _record = Ui.Title(ch.transform, "", 32, ArtCache.Hex("#BFE0FF"), "Bilan");
            Ui.Place(_record.rectTransform, 0, 0.5f, 170, -44, 790, 44, 0, 0.5f);
            _record.alignment = TextAnchor.MiddleLeft;

            _rematch = Ui.Button(Safe, Loc.Get("duel_rematch"), Palette.Play, App.DuelRematchOrRanked, Icon.Replay, 60, "Revanche");
            Juice.Sheen(_rematch, 3.2f, 1.2f);
            Ui.Place((RectTransform)_rematch.transform, 0.5f, 0, 0, 300, 860, 180, 0.5f, 0);
            _rematch.gameObject.AddComponent<Pulse>().Amount = 0.02f;
            var home = Ui.Button(Safe, Loc.Get("home"), Palette.Muted, App.DuelHome, Icon.Home, 50, "Accueil");
            Ui.Place((RectTransform)home.transform, 0.5f, 0, -232, 120, 440, 140, 0.5f, 0);
            // Parrainage : défier un autre ami (code ami et lien du jeu), surtout après une victoire.
            var invite = Ui.Button(Safe, Loc.Get("duel_brag"), Palette.Purple, App.ShareDuelBrag, Icon.Share, 46, "Inviter");
            Ui.Place((RectTransform)invite.transform, 0.5f, 0, 232, 120, 440, 140, 0.5f, 0);

            _confettiRoot = Ui.Stretch(Ui.Rect("Confettis", Safe));
            Ui.Isolate(_confettiRoot.gameObject);
        }

        Side Column(Transform card, float x, Color ring, Color nameColor)
        {
            var s = new Side();
            s.Col = Ui.Rect("Joueur", card);
            Ui.Place(s.Col, 0.5f, 1, x, 0, 440, CardHeight, 0.5f, 1);
            s.Halo = Ui.Image(s.Col, Art.SoftDisc, new Color(1f, 0.82f, 0.3f, 0f), "Halo");
            Ui.Place(s.Halo.rectTransform, 0.5f, 1, 0, FaceY, 360, 360);
            s.Face = DuelUi.Portrait(s.Col, ring, 210, "Portrait");
            s.Disc = s.Face.transform.parent.GetComponent<Image>();
            Ui.Place((RectTransform)s.Face.transform.parent, 0.5f, 1, 0, FaceY, 210, 210);
            // Couronne du gagnant, posée de travers sur le portrait.
            var crown = Ui.Icon(s.Col, Art.IconSprite(Icon.Crown), "Couronne");
            crown.color = Palette.Accent;
            s.Crown = crown.rectTransform;
            Ui.Place(s.Crown, 0.5f, 1, x < 0 ? -34 : 34, CrownY, 124, 124);
            Ui.Ring(crown, Palette.Outline, 4.5f);
            s.Name = Ui.Title(s.Col, "", 44, nameColor, "Nom");
            Ui.Place(s.Name.rectTransform, 0.5f, 1, 0, -305, 420, 56);
            s.Record = DuelUi.Rich(Ui.Title(s.Col, "", 54, Color.white, "Bilan"));
            Ui.Place(s.Record.rectTransform, 0.5f, 1, 0, -392, 420, 80);
            s.Score = Ui.Title(s.Col, "", 84, Color.white, "Score");
            Ui.Place(s.Score.rectTransform, 0.5f, 1, 0, -392, 420, 100);
            s.Score.horizontalOverflow = HorizontalWrapMode.Overflow;
            s.Time = Ui.Title(s.Col, "", 34, ArtCache.Hex("#D8E9FF"), "Temps");
            Ui.Place(s.Time.rectTransform, 0.5f, 1, 0, -478, 420, 50);
            return s;
        }

        public override void Show()
        {
            _t = 0f;
            _coinsShown = -1;
            _coinsDone = false;
            ClearConfetti();
            base.Show();
            if (App.Duel.Outcome == DuelOutcome.Win && !App.Profile.settings.reducedMotion) Burst(70);
        }

        public override void Hide()
        {
            ClearConfetti();
            base.Hide();
        }

        public override void Refresh()
        {
            var d = App.Duel;
            var o = d.Outcome;
            _title.text = Loc.Get(o == DuelOutcome.Win ? "duel_win" : o == DuelOutcome.Lose ? "duel_lose" : "duel_draw");
            _title.color = o == DuelOutcome.Win ? Palette.Accent : o == DuelOutcome.Lose ? ArtCache.Hex("#BFE0FF") : Color.white;
            _rays.gameObject.SetActive(o != DuelOutcome.Lose);
            // Fini au temps : personne n'a lâché pendant les 3 minutes, le meilleur score gagne.
            bool byTime = !d.ByForfeit && (d.TimeUp || (!d.IFell && !d.TheyFell));
            string sub;
            if (d.ByForfeit) sub = o == DuelOutcome.Win ? Loc.Format("duel_forfeit_sub", d.TheirName) : Loc.Get("duel_gave_up_sub");
            else if (byTime) sub = Loc.Format(o == DuelOutcome.Win ? "duel_time_win_sub" : o == DuelOutcome.Lose ? "duel_time_lose_sub" : "duel_time_draw_sub", d.TheirName);
            else sub = Loc.Format(o == DuelOutcome.Win ? "duel_win_sub" : o == DuelOutcome.Lose ? "duel_lose_sub" : "duel_draw_sub", d.TheirName);
            _sub.text = sub;
            string theirLabel = d.VsGhost ? Loc.Format("ghost_of", d.TheirName) : d.TheirName;
            _tagRt.gameObject.SetActive(byTime);
            if (byTime) _timeTag.text = Loc.Format("duel_time_tag", DuelUi.Clock(App.Tuning.duel.timeLimitSeconds));

            Fill(_me, AvatarCatalog.MyHead(App.Profile), Loc.Get("duel_you"), d.MyScore, d.MySeconds, o == DuelOutcome.Win, o == DuelOutcome.Lose);
            Fill(_them, d.TheirHeadDef, theirLabel, d.TheirScore, d.TheirSeconds, o == DuelOutcome.Lose, o == DuelOutcome.Win);

            // Bilans des deux joueurs à la place des gros scores (qui passent dessous, en petit). Pas contre un fantôme (il ne
            // compte pas), ni face à une version d'avant qui n'envoie pas le sien.
            bool records = !d.VsGhost && d.Them != null && d.Them.Record != null;
            var rival = d.VsGhost || d.Them == null ? null : DuelRival.Find(App.Profile, d.Them.Id);
            ShowRecord(_me, records ? DuelRecord.Of(App.Profile) : null, d.MyScore, d.MySeconds);
            ShowRecord(_them, records ? d.Them.Record : null, d.TheirScore, d.TheirSeconds);
            _between.SetActive(rival != null);
            if (rival != null) _betweenScore.text = rival.wins + " - " + rival.losses;

            _coinsTarget = d.CoinsWon;
            _coinPile.sprite = Art.CoinPile(d.CoinsWon);
            if (_coinsShown < 0) _coins.text = "+0";

            var p = App.Profile;
            var head = DuelUi.ChallengerHead();
            int need = head != null ? head.UnlockValue : App.Tuning.duel.challengerWins;
            bool done = head != null && p.unlockedHeads.Contains(head.Id);
            if (head != null) _challenger.sprite = done ? Art.Portrait(head) : Art.Locked(head);
            _wins.text = done ? Loc.Get("duel_challenger_done") : Loc.Format("duel_challenger", Mathf.Min(p.duelWins, need), need);
            var mine = DuelRecord.Of(p);
            _record.text = mine.Total > 0 ? Loc.Format("duel_record", mine.Percent, mine.Total) : Loc.Get("rec_none");
            Canvas.ForceUpdateCanvases();
            MetaUi.SetFill(_winsFill, need > 0 ? p.duelWins / (float)need : 1f);

            // Duel classé : la bande de la ligue remplace celle de la tête Challenger.
            _leagueBand.SetActive(d.Ranked);
            _challengerBand.SetActive(!d.Ranked);
            if (d.Ranked)
            {
                var lt = App.Tuning.league;
                var ls = p.league;
                var div = League.DivisionOf(ls.points > 0 ? ls.rank : 0, lt);
                _leagueBadge.Set(div);
                _leagueGain.text = d.IForfeited ? Loc.Get("league_gain_none") : Loc.Format("league_gain", App.LastLeaguePoints);
                _leagueGain.color = d.IForfeited ? ArtCache.Hex("#BFE0FF") : Palette.Accent;
                _leagueTotal.text = Loc.Format("league_week_total", Loc.FormatScore(ls.points))
                    + (ls.rank > 0 && ls.points > 0 ? "  ·  " + Loc.Rank(ls.rank) : "");
            }

            var label = Ui.ButtonLabel(_rematch);
            if (label != null)
                label.text = d.Ranked ? Loc.Get("ranked_again")
                    : d.IWantRematch ? Loc.Format("duel_rematch_wait", d.TheirName)
                    : d.TheyWantRematch ? Loc.Format("duel_rematch_asked", d.TheirName) : Loc.Get("duel_rematch");
            _rematch.interactable = d.Ranked || !d.IWantRematch;
        }

        void ShowRecord(Side s, DuelRecord r, int score, float seconds)
        {
            s.Record.gameObject.SetActive(r != null);
            s.Score.gameObject.SetActive(r == null);
            if (r == null) return;
            s.Record.text = DuelUi.Record(r);
            s.Time.text = Loc.Format("rec_score_time", Loc.FormatScore(score), DuelUi.Clock(seconds));
        }

        void Fill(Side s, HeadDef head, string name, int score, float seconds, bool winner, bool loser)
        {
            s.Face.sprite = Art.Portrait(head);
            // Le perdant pâlit un peu ; le gagnant a la couronne, le halo doré et son score en or.
            s.Face.color = loser ? new Color(0.68f, 0.68f, 0.76f, 1f) : Color.white;
            s.Disc.transform.localScale = Vector3.one * (loser ? 0.9f : 1f);
            s.Crown.gameObject.SetActive(winner);
            s.Halo.gameObject.SetActive(winner);
            s.Name.text = name;
            s.Score.text = Loc.FormatScore(score);
            s.Score.color = winner ? Palette.Accent : loser ? ArtCache.Hex("#D8E9FF") : Color.white;
            s.Time.text = Loc.Format("duel_held", DuelUi.Clock(seconds));
        }

        public override void Tick(float dt)
        {
            _t += dt;
            var o = App.Duel.Outcome;
            bool reduced = App.Profile.settings.reducedMotion;
            // Le titre claque, le gagnant flotte dans son halo, sa couronne se balance.
            float pop = Mathf.Clamp01(_t / 0.35f);
            _title.rectTransform.localScale = Vector3.one * (reduced ? 1f : 1f + 0.4f * (1f - pop) * (1f - pop));
            Animate(_me, o == DuelOutcome.Win, reduced, 0f);
            Animate(_them, o == DuelOutcome.Lose, reduced, 1.3f);

            // Pièces : le gain défile, puis un petit tintement.
            float k = Mathf.Clamp01((_t - 0.45f) / 0.9f);
            int shown = Mathf.RoundToInt(_coinsTarget * (1f - (1f - k) * (1f - k)));
            if (shown != _coinsShown) { _coinsShown = shown; _coins.text = "+" + shown; }
            float punch = !_coinsDone ? 0f : Mathf.Clamp01(1f - (_t - 1.35f) / 0.3f);
            if (!_coinsDone && k >= 1f)
            {
                _coinsDone = true;
                if (_coinsTarget > 0) App.PlaySfx(Sfx.Chime, 6, 0.6f);
            }
            _coinRow.localScale = Vector3.one * (1f + 0.08f * punch);
            TickConfetti(dt);
        }

        void Animate(Side s, bool winner, bool reduced, float phase)
        {
            float bob = winner && !reduced ? 10f + Mathf.Sin(_t * 3f + phase) * 8f : 0f;
            s.Col.anchoredPosition = new Vector2(s.Col.anchoredPosition.x, bob);
            if (!winner) return;
            float glow = reduced ? 0.5f : 0.42f + 0.16f * Mathf.Sin(_t * 4f);
            s.Halo.color = new Color(1f, 0.82f, 0.3f, glow);
            // La couronne tombe sur la tête au début, puis se balance.
            float drop = reduced ? 1f : Mathf.Clamp01((_t - 0.3f) / 0.35f);
            float tilt = s.Col.anchoredPosition.x < 0 ? 14f : -14f;
            float sx = s.Crown.anchoredPosition.x;
            s.Crown.anchoredPosition = new Vector2(sx, CrownY + (1f - drop) * (1f - drop) * 260f);
            s.Crown.localEulerAngles = new Vector3(0, 0, tilt + (reduced ? 0f : Mathf.Sin(_t * 2.2f) * 5f));
            s.Crown.localScale = Vector3.one * (drop < 1f ? 1f : 1f + 0.05f * Mathf.Sin(_t * 5f));
        }

        // ------------------------------------------------------------------ Confettis (victoire)

        static readonly Color[] Party =
        {
            new Color(1f, 0.79f, 0.24f), new Color(1f, 0.36f, 0.4f), new Color(0.29f, 0.61f, 1f), new Color(0.36f, 0.82f, 0.43f), new Color(0.66f, 0.42f, 1f),
        };

        void Burst(int n)
        {
            for (int i = 0; i < n; i++)
            {
                var img = Ui.Image(_confettiRoot, Art.Pixel, Party[UnityEngine.Random.Range(0, Party.Length)], "Confetti");
                var rt = img.rectTransform;
                Ui.Place(rt, 0.5f, 1, UnityEngine.Random.Range(-160f, 160f), -190f, UnityEngine.Random.Range(14f, 26f), UnityEngine.Random.Range(8f, 14f));
                float a = UnityEngine.Random.Range(0.1f, 0.9f) * Mathf.PI;
                float sp = UnityEngine.Random.Range(0.45f, 1f) * 1700f;
                _confetti.Add((rt, img, new Vector2(Mathf.Cos(a) * sp, Mathf.Sin(a) * sp), UnityEngine.Random.Range(-720f, 720f), 0f));
            }
        }

        void TickConfetti(float dt)
        {
            for (int i = _confetti.Count - 1; i >= 0; i--)
            {
                var c = _confetti[i];
                c.age += dt;
                if (c.rt == null) { _confetti.RemoveAt(i); continue; }
                c.v.y -= 2000f * dt;
                c.v *= 1f - 0.9f * dt;
                c.rt.anchoredPosition += c.v * dt;
                c.rt.localEulerAngles = new Vector3(0, 0, c.rt.localEulerAngles.z + c.spin * dt);
                c.rt.localScale = new Vector3(1f, Mathf.Abs(Mathf.Cos(c.age * 9f + i)), 1f);
                if (c.age > 2.2f) { var col = c.img.color; col.a = Mathf.Clamp01(1f - (c.age - 2.2f) / 0.4f); c.img.color = col; }
                if (c.age > 2.6f) { UnityEngine.Object.Destroy(c.rt.gameObject); _confetti.RemoveAt(i); continue; }
                _confetti[i] = c;
            }
        }

        void ClearConfetti()
        {
            foreach (var c in _confetti) if (c.rt != null) UnityEngine.Object.Destroy(c.rt.gameObject);
            _confetti.Clear();
        }
    }

    /// <summary>
    /// Abandonner le duel ? (1.5, à la place de la fenêtre générique) : dans le style du duel, mon portrait et celui de
    /// l'adversaire avec un drapeau blanc entre les deux, ce que l'abandon change (il gagne ; en classé, 0 point), et
    /// le rappel que le duel continue pendant qu'on choisit. Le gros bouton est « Continuer » : on n'abandonne pas
    /// par erreur.
    /// </summary>
    public sealed class DuelQuitScreen : UiScreen
    {
        Text _body;
        Image _mine, _theirs;
        System.Action _onQuit;

        protected override void Build()
        {
            var card = Ui.Image(Safe, Art.Deep, Color.white, "Fenetre", true);
            Ui.Place(card.rectTransform, 0.5f, 0.52f, 0, 0, 960, 1080);
            card.gameObject.AddComponent<PopIn>();
            var rays = Ui.Image(DuelUi.RaysClip(card.transform), Art.Rays, new Color(1f, 0.45f, 0.45f, 0.22f), "Rayons");
            Ui.Place(rays.rectTransform, 0.5f, 1, 0, -280, 1300, 1300);
            rays.gameObject.AddComponent<Spin>().Speed = 10f;
            Ui.Isolate(rays.gameObject);
            _mine = DuelUi.Portrait(card.transform, Palette.Secondary, 240, "Moi");
            Ui.Place((RectTransform)_mine.transform.parent, 0.5f, 1, -215, -270, 240, 240);
            _theirs = DuelUi.Portrait(card.transform, Palette.Primary, 240, "Adversaire");
            Ui.Place((RectTransform)_theirs.transform.parent, 0.5f, 1, 215, -270, 240, 240);
            // Le drapeau blanc entre les deux.
            var disc = Ui.Image(card.transform, Art.Circle, Color.white, "Pastille");
            Ui.Place(disc.rectTransform, 0.5f, 1, 0, -290, 132, 132);
            var flag = Ui.Icon(disc.transform, Art.IconSprite(Icon.Flag), "Drapeau");
            flag.color = Palette.Dark;
            Ui.Stretch(flag.rectTransform, 24, 24, 24, 24);
            disc.gameObject.AddComponent<Rock>().Angle = 6f;
            Ui.Isolate(disc.gameObject);
            var title = Ui.Title(card.transform, Loc.Get("duel_quit_title"), 66, Color.white);
            Ui.Place(title.rectTransform, 0.5f, 1, 0, -480, 880, 110);
            _body = Ui.Label(card.transform, "", 40, ArtCache.Hex("#D8E9FF"));
            Ui.Place(_body.rectTransform, 0.5f, 1, 0, -620, 840, 170);
            var keep = Ui.Button(card.transform, Loc.Get("duel_quit_no"), Palette.Play, Hide, Icon.Play, 62, "Continuer");
            Ui.Place((RectTransform)keep.transform, 0.5f, 0, 0, 270, 820, 176);
            keep.gameObject.AddComponent<Pulse>().Amount = 0.025f;
            var quit = Ui.Button(card.transform, Loc.Get("duel_quit_ok"), Palette.Primary, () => { Hide(); var q = _onQuit; _onQuit = null; q?.Invoke(); }, Icon.Flag, 46, "Abandonner");
            Ui.Place((RectTransform)quit.transform, 0.5f, 0, 0, 100, 560, 124);
        }

        public void Open(string theirName, int theirHead, bool ranked, System.Action onQuit)
        {
            Show();
            Root.SetAsLastSibling();
            _onQuit = onQuit;
            string who = string.IsNullOrEmpty(theirName) ? Loc.Get("ranked_opponent") : theirName;
            _body.text = Loc.Format("duel_quit_body", who) + "\n" + Loc.Get(ranked ? "duel_quit_ranked" : "duel_quit_running");
            _mine.sprite = Art.Portrait(AvatarCatalog.MyHead(App.Profile));
            _theirs.sprite = Art.Portrait(HeadCatalog.Get(theirHead));
        }
    }
}
