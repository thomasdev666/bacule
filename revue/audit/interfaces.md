# Audit « interfaces » de Bascule

Lecture seule. Code lu : `Assets/Bascule/Scripts/Runtime/UI/*.cs` (Ui, Juice, Screens, MetaScreens, AvatarScreen, SeasonScreen, LeagueScreens, parties utiles de DuelScreens, LiveOpsScreens, OnboardScreens, HeadRevealScreen), `GameApp.cs` (création des écrans, navigation, retour Android, sons), `Core/DeepArt.cs`, `Core/Loc.cs`, `docs/DIRECTION_GRAPHIQUE.md`, images de `docs/apercu` et `docs/maquettes/da`.

Abréviations : `S.cs` = `UI/Screens.cs`, `M.cs` = `UI/MetaScreens.cs`, `A.cs` = `UI/AvatarScreen.cs`, `L.cs` = `UI/LeagueScreens.cs`, `D.cs` = `UI/DuelScreens.cs`, `G.cs` = `GameApp.cs`.

Repère pour les zones tactiles : l'interface est en 1080 px de large. Sur un iPhone de 375 à 430 points de large, les 44 points recommandés par Apple font 110 à 127 px de cette référence.

## Limites de l'audit

- **Les aperçus `docs/apercu/ecran_*.png` sont presque tous périmés.** J'ai regardé `ecran_accueil`, `ecran_fin_de_partie`, `ecran_reglages`, `ecran_classement_podium`, `ecran_ligue_classement`, `ecran_boutique` : tous montrent encore les cartes crème, l'ancien accueil (roue dentée, « Défi du jour » en bouton, barre du bas à 5 ronds) et 3 onglets au classement (le code en a 4). Je me suis donc fié au code. Conséquence : aucun rendu fidèle du style bleu nuit actuel n'existe pour ces écrans, et les contrôles « SERRÉ » des scripts `screens_preview_*` tournent sur d'anciennes mises en page. Les contrastes ci-dessous sont calculés à partir des couleurs du code, pas vus à l'écran.
- Je n'ai pas lancé le jeu. Les constats sur le rendu (barres invisibles, recouvrement sur iPad) viennent de calculs sur les positions et les couleurs.
- Lus seulement en structure (boutons, animations, sons) : `ChestScreen`, `SurpriseScreen`, `WheelScreen`, `DuelHudScreen`, `DuelResultScreen`, `HeadRevealScreen`, `BootCurtain`.

## 1. Ce qui est déjà bon

- Une vraie fabrique commune (`Ui.Button`, `Ui.Card`, `Ui.Title`, `FitText`, `SafeArea`, `CapsuleSlice`) : tous les boutons s'enfoncent (`PressScale`), cliquent et vibrent (`Ui.Click`, `G.cs:189`).
- La palette est presque entièrement passée au bleu nuit : `Palette.InkDark` ne reste que sur des surfaces claires voulues (champ de saisie, poids, carte de partage).
- Les moments forts sont riches : coffre (tapotements, rareté qui monte, sons, vibrations, chances affichées), machine à surprises, roue, résultat de duel, révélation d'une tête.
- Fin de partie : la barre d'XP qui s'arrête à chaque niveau avec sa récompense (`S.cs:1345-1403`) est une bonne idée, bien réalisée.
- États réseau du classement : hors ligne, chargement, vide, cache par onglet (`S.cs:1969-1986`).
- `Juice.cs` existe et respecte « Animations réduites » pour ses propres effets.

## 2. Constats

Aucun P0 (rien ne bloque le joueur).

### P1 : fort impact

**P1-1. Barres de progression, séparateurs et états « chargement » presque invisibles (restes du thème crème).**
Preuve : `M.cs:88` `MetaUi.Bar` : rail `new Color(0.17f, 0.18f, 0.26f, 0.22f)`. Le panneau `Art.Deep` va de `#3D44C0` à `#2C3098` (`Core/DeepArt.cs:44`) : un gris-bleu foncé à 22 % par-dessus donne un rail au contraste d'environ 1,1:1. Mêmes couleurs : `S.cs:1124` (rail « prochain objectif » du bilan), `S.cs:2520` (séparateurs des réglages, 8 %), `S.cs:2576` (pastilles « A » non choisies, 10 %), `S.cs:1796, 2170, 2199, 2305, 2359` et `L.cs:263` (disque d'attente des portraits, 12 %). Les commentaires parlent encore de « cartes crème » (`S.cs:2404, 2501, 2726, 2881`, `Ui.cs:41`).
Effet : une barre vide ne montre pas ce qui reste à remplir (XP du bilan, missions, saison, collection) ; les réglages sont une liste sans lignes ; un portrait en chargement est un trou.
Correction : dans `Palette`, ajouter `Track` (par exemple `#14104A` à 55 %), `Divider` (blanc à 10 %), `Placeholder` (blanc à 12 %) et remplacer les 11 occurrences. Donner au rail un liseré clair d'un pixel comme le fait déjà le HUD (`S.cs:550-556`).
Effort S. Risque faible (l'accueil force déjà son rail transparent, `S.cs:247`).

**P1-2. Fin de partie : la hiérarchie des boutons contredit la direction graphique du jeu.**
Preuve : `S.cs:1144-1149` : « Revivre (pub) » est vert, pulse, et se trouve au-dessus de « Rejouer », qui est rouge (`Palette.Primary`). `docs/DIRECTION_GRAPHIQUE.md` règle 6 : « un seul bouton vert par écran (l'action principale) » et écran 7 : « une seule grande action (REJOUER), Revivre en second ». La maquette `docs/maquettes/da/7_fin_de_partie.jpg` montre REJOUER vert et Revivre violet. Jusqu'à 7 boutons à l'écran (coffre, Voir, x2, Revivre, Rejouer, Partager, Accueil), dont 3 qui pulsent.
Effet : pour un enfant, le bouton le plus attirant mène à une publicité ; le rouge de « Rejouer » se lit comme un danger. Écran chargé, sans action évidente.
Correction : `Rejouer` en `Palette.Play` avec le reflet ; `Revivre` en `Palette.Purple` (la couleur déjà utilisée pour toutes les vidéos : x2, doubler, changer de mission), plus bas ou plus petit, sans `Pulse` ; un seul élément qui pulse à la fois (coffre s'il attend, sinon Partager si la partie le mérite).
Effort S. Risque : moins de vidéos « revivre » vues ; à suivre dans les statistiques.

**P1-3. Mon Basile : essayer une pièce ouvre aussitôt une fenêtre qui cache l'essai.**
Preuve : `A.cs:701-705` : `_preview` est posé sur le podium puis `App.OfferAvatarItem` ouvre `ConfirmScreen`. Cette fenêtre fait 920 × 1140, centrée 40 px au-dessus du milieu (`M.cs:174-175`), sous un voile à 62 % (`Palette.Shade`). Basile occupe environ 256 à 836 px depuis le haut (`StageFeetY = -836`, `A.cs:20`). Sur un écran 16:9, la fenêtre commence à 350 px : elle couvre le corps de Basile ; sur un écran allongé, la moitié.
Effet : « je l'essaie avant d'acheter » ne se voit pas. C'est le principal écran de dépense des pièces.
Correction : pour une pièce non possédée, ne pas ouvrir `ConfirmScreen`. Afficher sous le podium une barre d'achat (nom, rareté écrite, condition ou prix, bouton « Acheter » / « Voir l'offre », croix pour annuler l'aperçu), à la place de la ligne `_tabTitle` / `_tabCount`. Garder `ConfirmScreen` seulement pour confirmer l'achat après le toucher sur « Acheter ».
Effort M. Risque : moyen (parcours d'achat à retester, aperçu `screens_preview_basile.py` à synchroniser).

**P1-4. La rareté se lit seulement à la couleur, et avec trois jeux de couleurs différents.**
Preuve : `S.cs:1552-1553` `RarityColor` (`#8D99AE`, `#4A9BFF`, `#A66CFF`, `#FFB627`) ; `A.cs:509-518` `RarityTint` et `M.cs:852-853` (`#566089`, `#3A7BE0`, `#8A4BE8`, `#E0A21E`) ; `M.cs:1250` `TierColor` (mélange vers le blanc). La saison utilise `RarityColor` (`SeasonScreen.cs:140`) : le même objet n'a pas le même bleu dans Mon Basile et dans la saison. Les cartes de Mon Basile (`A.cs:597-651`) et de la boutique du jour (`M.cs:849-876`) n'écrivent pas le nom de la rareté. Règle 5 de la direction graphique : « La couleur seule ne suffit pas pour tout le monde. »
Effet : rare et épique (bleu et violet) se confondent pour un joueur daltonien ; incohérence entre écrans.
Correction : une seule classe `RarityStyle` (couleur de carte, couleur de texte, nom, et un signe : 1 à 4 étoiles ou une forme de coin) utilisée par les cinq écrans. Sur les cartes, un petit signe en haut à gauche suffit.
Effort M. Risque faible.

**P1-5. Zones tactiles trop petites dans Mon Basile et quelques fenêtres.**
Preuve : pastilles de couleur 70 px au mieux (`A.cs:441, 455`), soit 24 à 28 points ; sous-onglets hauts de 68 px (`A.cs:22`) ; interrupteur « tête au hasard » 140 × 78 seul (`S.cs:1600`) ; croix de fermeture de la fiche joueur 104 px (`S.cs:2712`) ; pastilles « A » 96 × 84 (`S.cs:2577`).
Effet : touches ratées, surtout pour des enfants ; mauvaise couleur choisie.
Correction : garder le dessin, agrandir la zone qui capte le doigt (image transparente de 120 px parente du bouton, comme `barHit` à `S.cs:261`). Couleurs : deux rangées quand il y en a plus de 8, pastilles de 96 px.
Effort S à M. Risque faible.

**P1-6. Navigation : barre du bas seulement sur l'accueil, retours incohérents, bouton retour Android oublié.**
Preuve : `BuildNav` n'existe que dans `HomeScreen` (`S.cs:294`) alors que la règle 7 de la direction graphique prévoit une barre commune « sur tous les écrans ». Passer de Boutique à Classement demande retour puis onglet. `SeasonScreen.cs:39` : le retour va toujours à Mon Basile, même quand on vient de la barre de niveau de l'accueil (`S.cs:264`). `G.cs:3232-3256` : le retour Android ne traite ni `_avatar`, ni `_season`, ni `_friendPicker` (il ne se passe rien). Le portrait de l'accueil ouvre les réglages sans aucune icône d'engrenage (`S.cs:137-143`).
Effet : sensation de profondeur inutile, impasse sur Android, réglages introuvables (couper le son).
Correction : sortir la barre du bas dans une classe `NavBar` posée au-dessus des cinq écrans principaux (Boutique, Mon Basile, Accueil, Duel, Classement) avec l'onglet ouvert surélevé ; `App.ShowSeason(origine)` pour que le retour revienne d'où l'on vient ; ajouter les trois écrans au retour Android ; petit engrenage rond à côté du portrait.
Effort L pour la barre commune (S pour les trois autres points). Risque moyen (hauteur des listes, bannière de pub).

**P1-7. Récompenses trop plates : palier de saison, objet gagné ou acheté, fin de semaine de ligue.**
Preuve : `G.cs:837-850` : récupérer un palier de saison, même une pièce exclusive, donne un bandeau en haut de l'écran et le son `Click`. `G.cs:813-823` : acheter une pièce avec des pièces de jeu : un bandeau, aucun son propre. `HeadRevealScreen` n'est appelé que pour les têtes (`G.cs:2156, 2315`), alors que les joueurs actuels sont sur le système de pièces d'avatar ; la maquette `4_nouvel_objet.jpg` n'a pas d'écran correspondant. `L.cs:300-346` : l'écran du lundi est une carte fixe (un carillon à l'ouverture, `G.cs:1241`) : pas de compteur qui défile, pas d'éclats, pas de partage. Aucun moment n'existe quand on monte de division en cours de semaine (aucune occurrence de « promotion » dans le code).
Effet : les récompenses pour lesquelles on a joué des jours passent presque inaperçues, alors qu'un coffre ordinaire a droit à tout le spectacle.
Correction : généraliser `HeadRevealScreen` en `RevealScreen` (tête, pièce d'avatar, planche) avec Basile qui porte l'objet et un bouton « Équiper » ; l'appeler pour un palier de saison avec objet, un objet épique ou légendaire gagné, un achat. Lundi de ligue : écusson qui tombe, `CountUp` sur les pièces, `Juice.Burst`, bouton Partager. Montée de division constatée à l'ouverture de la ligue ou après un duel classé : bandeau animé avec l'ancien et le nouvel écusson.
Effort M (révélation) + M (ligue). Risque faible.

**P1-8. « Animations réduites » ne coupe que les effets de `Juice.cs`.**
Preuve : `PopIn` (`Ui.cs:614-631`, départ à l'échelle 0,01 avec dépassement), `ScreenIntro` (`Ui.cs:541-563`), `Pulse` (`Ui.cs:756-765`), `Spin` (`Ui.cs:768-773`), `Rock` (`Ui.cs:821-834`), `PressScale` n'ont aucun test de `Juice.Calm`. Les rayons tournent, les boutons pulsent et les fenêtres rebondissent sur une vingtaine d'écrans.
Effet : le réglage d'accessibilité ne tient pas sa promesse (mal des transports, enfants sensibles).
Correction : dans `PopIn` et `ScreenIntro`, si `Juice.Calm` : échelle 1 tout de suite et simple fondu de 0,12 s ; `Pulse`, `Spin`, `Rock` : `if (Juice.Calm) return;` après remise à l'état neutre.
Effort S. Risque faible.

**P1-9. Un seul son d'interface.**
Preuve : `Services/FeedbackServices.cs:8` : `Thud, Pop, Lift, Fall, Chime, Phew, Lost, Click, Wind`. Tout bouton joue `Click` (`G.cs:189`) : retour, onglet, interrupteur, achat, refus. `GameApp.cs` ne joue un son que 5 fois (lignes 189, 846, 1241, 1503, 1700). Aucun son pour : achat réussi, pas assez de pièces, équiper une pièce, ouverture ou fermeture d'un écran, interrupteur, mission réussie dans un menu, cadeau récupéré.
Effet : interface « morte » à l'oreille ; un achat ne s'entend pas.
Correction : ajouter à `Sfx` et à `Core/Synth` six sons courts : `Open` (souffle montant), `Back` (souffle descendant), `Toggle`, `Buy` (deux notes et pièces), `Deny` (note basse sourde), `Equip` (froissement et pop). `Ui.Button` reçoit un paramètre facultatif de son ; `UiScreen.Show` joue `Open` pour les écrans avec fond.
Effort M. Risque faible (volume à régler, `demo` audio à réécouter).

**P1-10. Aucune animation de sortie, et la moitié des écrans n'utilisent pas `Juice`.**
Preuve : `UiScreen.Hide` = `SetActive(false)` (`S.cs:51`) ; le bandeau disparaît sec (`S.cs:3041`). Utilisent `Juice` (cascade, ambiance, éclats, reflet) : accueil, fin de partie (reflet seulement), classement, réglages (ambiance seulement), missions, boutique, saison, Mon Basile, ligue (ambiance seulement). N'utilisent rien de `Juice` : pause, collection des têtes, défi du jour, cadeau du jour, bienvenue, premier lancement, quête, événement, entrée du duel, choix d'un ami, invitation, fiche joueur, demande d'ami, fenêtre de confirmation, saisie, fin de semaine de ligue. La ligue et les réglages reconstruisent leurs listes sans cascade.
Effet : les fenêtres « claquent » à la fermeture ; les écrans de rendez-vous (cadeau, défi, événement) sont les plus statiques alors qu'on les voit chaque jour.
Correction : `UiScreen.Hide` lance un fondu inverse de 0,14 s (composant `ScreenOutro` qui désactive à la fin ; immédiat si `Juice.Calm`). Cadeau du jour : `Juice.Cascade` sur les 7 tuiles, `Juice.Burst` sur la tuile du jour au toucher de « Récupérer », pièces qui volent vers le compteur. Défi du jour et événement : `Juice.Sheen` sur « Jouer », `BarEase` sur l'avancement. Ligue : `Juice.Cascade(_list)`.
Effort M. Risque : `Hide` suivi d'un `Show` immédiat du même écran (à gérer dans `ScreenOutro`).

### P2 : finition

**P2-1. La taille des textes déclarée sous 44 ne sert à rien, et « Taille du texte » agit peu.** `Ui.cs:122` : `Mathf.Max(MinFont, size) * TextScale`. Les 28, 30, 34, 38 écrits partout valent 44, puis `FitText` réduit jusqu'à la hauteur de la zone (plancher : moitié de la taille, `Ui.cs:441`). La hiérarchie vient donc des hauteurs de zones, pas des tailles. Avec le réglage à 1,5, un texte placé dans une zone de 50 px de haut est ramené à sa taille d'avant. Correction : une échelle de 5 styles nommés (`Ui.Text.Caption 36`, `Body 44`, `Lead 52`, `H2 64`, `H1 84`) avec la hauteur de zone qui suit `TextScale`. Effort L. Risque moyen.

**P2-2. Contrastes faibles sur le panneau bleu.** Texte violet `Palette.Purple` sur panneau (environ 2,7:1) : `M.cs:522` (légende du grand cadeau), `M.cs:1059`. « Jour 7 · Aujourd'hui » en rouge sur tuile orange (`M.cs:453` et `466`). Ma ligne du classement : texte clair sans contour sur `Palette.Secondary` (`S.cs:1915-1930`, environ 2,8:1). Ligne « Supprimer mes données » rouge sur panneau (`S.cs:2530`, environ 3,1:1). Correction : texte blanc ou `Palette.Accent` sur les tuiles colorées, version claire du rouge (`#FF8A8E`) pour le danger. Effort S.

**P2-3. Bandeau court encore crème.** `S.cs:2905, 2915` : pilule `Palette.Paper` et texte foncé, alors que le bandeau de récompense est bleu nuit (`S.cs:2919`). Deux styles pour le même objet. Correction : pilule `Art.Chip` et texte `Palette.Ink`. Effort S.

**P2-4. Boutique : une seule longue colonne, vert partout, achat sans état d'attente.** Douze blocs empilés (`M.cs:734-822`). Boutons verts : `M.cs:774, 913, 968, 1010, 1020, 1184`, dont deux qui pulsent. Un prix en euros et un prix en pièces ont le même bouton vert. `G.cs:2365-2375` : pendant l'achat, le bouton reste actif, sans indicateur ; un second toucher relance `Buy`. Correction : trois onglets collants (Du jour, Gratuit, Pièces et offres) à la place de la barre de raccourcis ; vert pour l'argent réel uniquement avec le prix seul, or pour les prix en pièces, violet pour les vidéos ; bouton grisé avec anneau qui tourne (celui de `A.cs:107-113`) tant que `_buying` contient le produit. Effort M.

**P2-5. Accueil : niveau affiché trois fois, écusson trompeur.** `S.cs:147` (« Niveau 7 » sous le pseudo), `S.cs:159` (pastille sur le portrait), `S.cs:248` (barre). L'icône de la barre est `Art.LeagueCrest(1)` fixe (`S.cs:257`) : l'écusson de ligue sert d'icône de niveau, et la barre d'XP ouvre la saison. Correction : sous le pseudo, mettre la division de ligue ou le titre du joueur ; icône de saison propre sur la barre, avec « Saison 1 · palier 4 ». Effort S.

**P2-6. Pas de fiche « moi ».** Le portrait ouvre les réglages ; « Mes statistiques » est une fenêtre de confirmation avec six lignes de texte (`G.cs:3005-3017`). La fiche d'un autre joueur ne montre que place et record (`S.cs:2708-2709`). Correction : un écran Profil (Basile en pied, pseudo, niveau, division, record, série du défi, duels gagnés, objets possédés, bouton Partager ma fiche) utilisé aussi pour les autres joueurs. Bon support de partage entre amis. Effort L.

**P2-7. États de chargement et vides réduits à une phrase.** `S.cs` (classement : `lb_loading`, `lb_empty`, `friends_empty`), `L.cs:187-193, 209`. Correction : 6 lignes fantômes qui scintillent pendant le chargement ; état vide avec Basile et un bouton d'action (« Ajouter un ami », « Jouer un duel classé »). Effort M.

**P2-8. Retour au toucher manquant sur des zones cliquables.** Lignes des réglages (`S.cs:2540`, transition coupée, pas de `PressScale`), cartes et onglets de Mon Basile (`A.cs:148, 459, 605`), cartes de la boutique du jour (`M.cs:856`), lignes de la ligue (`L.cs:282`). Correction : un `PressTint` commun (assombrit de 8 % et réduit à 0,97 pendant l'appui). Effort S.

**P2-9. Collection des têtes (anciens profils) : tout est reconstruit à chaque toucher.** `G.cs:2160-2169` appelle `_collection.Refresh()`, qui vide et recrée la grille (`S.cs:1682-1745`), sans éclat ni son. Mon Basile fait mieux (`RefreshLight`, `A.cs:264`). Correction : même principe, plus `Juice.Burst` sur la tête portée. Effort M. À ne faire que si des joueurs restent sur `avatarSeason < 1`.

**P2-10. Réglages : icônes répétées.** `Icon.Star` pour Musique, Taille du texte, Statistiques et Noter (`S.cs:2431, 2455, 2467, 2567`) ; `Icon.Play` pour Animations réduites ; `Icon.Bell` pour l'aide. Correction : dessiner note de musique, « Aa », graphique, bulle d'aide dans `Core/UiArt.cs` (puis ArtPack et `ArtVersion`). Effort M.

**P2-11. Fin de partie sur iPad : recouvrement probable.** La pastille des pièces est ancrée en haut (`S.cs:1138`, de 1097 à 1213 px), « Revivre » en bas (`S.cs:1145`, bord haut à 690 px du bas). Sur 16:9 il reste 17 px ; sur un iPad (hauteur de référence 1920 moins les marges sûres), ils se recouvrent d'environ 60 px. Non vérifié sur appareil. Correction : ancrer pièces et x2 en bas, au-dessus de « Revivre ». Effort S.

**P2-12. Premier lancement, choix des pubs.** `OnboardScreens.cs:235-237` : « Accepter » vert avec coche, « Refuser » bleu avec croix, même taille. La couleur pousse vers « Accepter ». Correction : deux boutons de la même couleur neutre. Effort S. (Question de conformité à confirmer par l'audit concerné.)

**P2-13. Textes peu clairs pour un enfant.** `league_rule` : « Victoire +30 · Égalité +15 · Défaite +8 · Fantôme : +10 / +5 / +2 » (`Loc.cs:826`) ; « Statistiques anonymes », « Mode vidéo » sans explication dans les réglages ; « Hors ligne : le classement se synchronisera plus tard » (`Loc.cs:297`). Correction : un petit tableau avec icônes pour la règle de ligue, une ligne d'explication sous les deux réglages, « Pas d'Internet : tes scores partiront plus tard ». Effort S.

## 3. Note par écran

| Écran | Note | Ce qui manque | Correction |
|---|---|---|---|
| Accueil (`HomeScreen`) | 8 | engrenage, niveau en triple, écusson trompeur | P1-6, P2-5 |
| Partie (`HudScreen`) | 8 | rien de bloquant relevé dans le code ; non comparé à la maquette `6_partie` | |
| Pause | 6 | fenêtre fixe, « Accueil » sans confirmation de perte, aucun `Juice` | sortie animée, cascade des 3 boutons |
| Fin de partie | 6,5 | hiérarchie des boutons, rail invisible, trop de choses qui pulsent | P1-2, P1-1, P2-11 |
| Coffre | 9 | rien | |
| Machine à surprises | 8,5 | rareté à unifier | P1-4 |
| Boutique | 6 | colonne unique, vert partout, attente d'achat | P2-4, P1-4 |
| Mon Basile | 7 | essai caché, petites cibles, rareté non écrite, pas de retour au toucher | P1-3, P1-5, P1-4, P2-8 |
| Collection des têtes (anciens profils) | 6 | reconstruction complète, aucun `Juice` | P2-9 |
| Saison | 7,5 | récupération plate, retour vers Mon Basile, rail de la barre | P1-7, P1-6, P1-1 |
| Classement | 7,5 | chargement en texte, contraste de ma ligne | P2-7, P2-2 |
| Ligue | 7 | pas de cascade, règle illisible, pas de montée de division | P1-10, P2-13, P1-7 |
| Fin de semaine de ligue | 5,5 | carte fixe | P1-7 |
| Entrée du duel, recherche, invitation | 8 | états bien couverts ; pas de `Juice` | reflet sur « Duel classé » |
| Duel en direct, résultat | 8,5 | non relu en détail | |
| Cadeau du jour | 6,5 | statique, contrastes du jour 7, récupération sans effet | P1-10, P2-2 |
| Défi du jour | 6,5 | statique | P1-10 |
| Missions | 7 | rails invisibles, mission réussie sans son hors partie | P1-1, P1-9 |
| Roue | 8 | non relue en détail | |
| Quête, événement | 6,5 | fenêtres fixes | P1-10 |
| Fiche joueur, demande d'ami | 7 | croix trop petite, peu de contenu | P1-5, P2-6 |
| Réglages | 6 | séparateurs et pastilles invisibles, icônes répétées, lignes sans retour au toucher | P1-1, P2-10, P2-8 |
| Premier lancement (pseudo, âge, pubs) | 7 | couleur des deux choix | P2-12 |
| Bienvenue | 6,5 | texte dense, aucun `Juice` | cascade des 4 atouts |
| Fenêtre de confirmation, saisie | 6 | générique, sert à tout (achat, statistiques, saison) | P1-3, P2-6 |
| Bandeaux (`Toast`) | 6,5 | pilule crème, disparition sèche | P2-3, P1-10 |
| Révélation d'une tête | 8,5 | réservée aux têtes | P1-7 |

## 4. Les 10 premières actions

| # | Action | Constat | Effort | Impact |
|---|---|---|---|---|
| 1 | Couleurs `Track`, `Divider`, `Placeholder` dans `Palette` et remplacement des 11 restes crème | P1-1 | S | fort, visible sur 8 écrans |
| 2 | Fin de partie : REJOUER vert, Revivre violet en second, un seul élément qui pulse | P1-2 | S | fort |
| 3 | « Animations réduites » respecté par `PopIn`, `ScreenIntro`, `Pulse`, `Spin`, `Rock` | P1-8 | S | moyen, accessibilité |
| 4 | Retour Android sur Mon Basile, Saison, choix d'un ami ; retour de la Saison vers l'écran d'origine ; engrenage sur l'accueil | P1-6 | S | moyen |
| 5 | Zones tactiles de 120 px (couleurs, sous-onglets, croix, interrupteurs) | P1-5 | S à M | fort pour les enfants |
| 6 | Mon Basile : barre d'achat sous le podium à la place de la fenêtre | P1-3 | M | fort, conversion des pièces |
| 7 | `RarityStyle` unique, rareté écrite ou marquée par un signe | P1-4 | M | moyen, cohérence et daltonisme |
| 8 | Six sons d'interface (ouvrir, retour, interrupteur, achat, refus, équiper) | P1-9 | M | fort, « vivant » |
| 9 | Sortie animée des écrans, `Juice` sur cadeau, défi, événement, ligue ; bandeau court en bleu nuit | P1-10, P2-3 | M | fort |
| 10 | `RevealScreen` pour les pièces d'avatar (saison, achat, objet rare) et fin de semaine de ligue animée avec partage | P1-7 | M + M | fort, partage entre amis |

Ensuite : barre du bas commune (P1-6, L), onglets de la boutique (P2-4), fiche Profil (P2-6), refaire les aperçus au style actuel.

## 5. Règles de style à appliquer partout

1. **Un seul vert par écran** : l'action principale. Or = valeur en pièces. Violet = vidéo. Bleu nuit (`Palette.Dark`) = secondaire. Gris (`Palette.Muted`) = renoncer. Rouge = danger seulement, jamais « Rejouer ».
2. **Un seul élément qui pulse par écran**, et un seul reflet (`Juice.Sheen`) : sur l'action principale.
3. **Aucune couleur écrite en dur dans un écran** : tout passe par `Palette` (rail, séparateur, attente, rareté). Interdire `new Color(0.17f, 0.18f, 0.26f, …)`.
4. **Rareté** : une classe, quatre couleurs, toujours doublée d'un nom ou d'un signe.
5. **Texte** : cinq styles nommés ; texte sans contour seulement en `Ink` ou `Soft` sur panneau bleu ; sur une tuile colorée, blanc avec contour.
6. **Zone tactile** : au moins 120 × 120 px de référence, même si le dessin est plus petit.
7. **Toute zone cliquable réagit** : `PressScale` ou `PressTint`, plus un son.
8. **Tout écran a une entrée et une sortie** ; toute liste arrive en cascade à l'ouverture ; tout cela s'efface derrière `Juice.Calm`.
9. **Tout gain se voit et s'entend** : éclats à l'endroit du gain, pièces vers le compteur, son `Buy` ou `Chime`, vibration. Un objet épique ou légendaire passe par `RevealScreen`.
10. **Trois états pour toute liste en ligne** : chargement (lignes fantômes), vide (dessin et action), hors ligne (phrase simple et « Réessayer »).
11. **Navigation** : barre du bas sur les cinq écrans principaux ; retour vers l'écran d'où l'on vient ; retour Android traité pour chaque écran et fenêtre.
12. **Aperçus** : un aperçu refait au style actuel pour chaque écran, sinon le supprimer ; un écran modifié = son aperçu régénéré dans le même commit.
