# Audit Bascule : solidité (bugs) et richesse du contenu

Audit en lecture seule. Chaque constat ci-dessous a été vérifié en lisant le code (fichier:ligne). Ce que je n'ai pas pu vérifier est rangé à part, dans « À vérifier » (fin de la partie A). Aucun test ni build n'a été lancé dans le dépôt. Deux petits scripts Python (comptage du catalogue, reproduction de la boutique du jour) sont dans `/tmp/claude-0/s/367082239100/scratchpad/audit/tmp_solidite/`.

Chemins abrégés : `Core/` = `/home/user/bacule/Assets/Bascule/Scripts/Core/`, `Runtime/` = `/home/user/bacule/Assets/Bascule/Scripts/Runtime/`.

---

## 1. Ce qui est déjà bon

- **Les récompenses sont données avant les animations.** Coffre (`Chest.Roll`), roue (`Wheel.Spin` puis `SaveProfile`, `Runtime/GameApp.cs:2432-2434`), cadeau, machine à surprises : fermer l'appli pendant l'animation ne fait rien perdre, seule la mise en scène saute.
- **Double toucher sur un achat : sans effet.** La fenêtre de confirmation se ferme avant d'appeler l'action (`Runtime/UI/MetaScreens.cs:185`), et chaque achat revérifie la possession (`AvatarCatalog.Buy`, `Cosmetics.BuyPlank`, `SeasonPath.Claim`, `DailyGift.Claim`). Une seule pub à la fois (`AdBusy`, `GameApp.cs:2013`).
- **Partie en attente sur l'écran de fin** : la copie « partie comptée » est écrite sur le disque (`SavePendingCopy`, `GameApp.cs:1907`), la seconde chance la remplace proprement. Rien n'est compté deux fois.
- **Pièces jamais négatives** : `Wallet.Spend` refuse (`Core/Economy.cs:251`), `Profile.Sanitize` borne.
- **Pubs** : jamais d'interstitiel ni de bannière en duel (`BannerPolicy.ShouldShow`, `Economy.cs:698` ; l'interstitiel ne part que de `LeaveGameOver`, écran solo), jamais pour « sans pub » (`Economy.cs:645`). Vidéo indisponible : message, et le bouton « revivre » reste (`GameApp.cs:2012`, `2032`).
- **Sans doublon quand tout est possédé** : coffre légendaire ramené à épique (`Core/Engagement.cs:84`), événement et jackpot remplacés par des pièces (`Core/LiveOps.cs:298`, `459`), machine fermée (`Core/Cosmetics.cs:133`).
- **`Ui.ButtonLabel`** : les 13 usages portent tous sur des boutons créés avec un libellé non vide. Rien à corriger.
- **Images manquantes du pack** : redessinées à la volée (`ArtCache.Cached`, `Runtime/Game/ArtCache.cs:772-799`), pas de carré blanc.
- **Écritures disque hors du fil principal**, dans l'ordre, avec attente à la sortie (`Runtime/Services/SaveService.cs:116-162`). Le JSON est figé sur le fil principal : pas de course entre deux écritures.
- **Hors ligne** : scores en file dans le profil (`LeaderboardSync`), récompense de ligue redemandée plus tard si le serveur ne répond pas (`GameApp.cs:1210`).

---

## 2. Partie A : bugs et solidité

### P0

#### A1. Une sauvegarde illisible est remplacée par un profil neuf, sans copie de l'ancienne
- **Preuve** : `Runtime/Services/SaveService.cs:21-49`. Si `profile.json` est illisible, on essaie `profile.json.tmp` (qui n'existe plus en temps normal : il vient d'être renommé). Sinon `p = new Profile()`, puis `Seasons.OnLoad(..., existed: false)` renvoie `changed = true` et la ligne 48 écrit tout de suite le profil vide **par-dessus** le fichier abîmé. Aucune copie `.bak` nulle part. `File.WriteAllText` (ligne 144) ne force pas l'écriture sur le disque avant le renommage.
- **Scénario** : batterie vide ou appli tuée par le système pendant une écriture sur Android ; au redémarrage `profile.json` fait 0 octet. `JsonUtility.FromJson("")` renvoie null, le joueur repart de zéro et l'ancien fichier est écrasé.
- **Effet** : perte définitive du record, des pièces (y compris achetées), de la tenue.
- **Correction** (`SaveService.cs`) :
  1. garder une copie : `File.Replace(tmp, path, path + ".bak")` au lieu de `Delete` + `Move` ;
  2. ordre de lecture : `profile.json`, puis `.tmp`, puis `.bak` ;
  3. si un fichier existait mais qu'aucune lecture n'a marché, le renommer en `profile.corrompu-<date>.json` avant d'écrire le profil neuf, et envoyer un compteur anonyme `save_lost`.
- **Effort** S. **Risque** faible (ajouter un test de lecture des trois fichiers).

#### A2. Le parcours de saison se termine en 2 à 3 jours, et il n'y a plus rien ensuite
- **Preuve** : `Core/Avatar.cs:777-778` (`Tiers = 30`, `XpPerTier = 120`), `Core/Economy.cs:217` et `227` (XP de partie = `10 + score / 10`, versée telle quelle à la saison), tuning `xpPerGame 10`, `scorePerXp 10`, `missionXp 40`. Score médian d'une partie : 1 350 (`docs/RAPPORT.md:86`).
- **Calcul** : une partie médiane donne 145 XP, donc plus d'un palier (120). Les 30 paliers demandent 3 600 XP, soit environ 25 parties médianes (moins avec les missions et les parties « XP ×2 »), ou 12 parties à 3 000 points. À 10 parties par jour : 2 à 3 jours.
- **Ensuite** : `SeasonPath.Next` renvoie null (`Avatar.cs:806-810`), le bloc « prochain objectif » de l'accueil et de l'écran de fin est caché pour toujours (`Runtime/UI/Screens.cs:1411-1412`), l'XP continue de s'accumuler pour rien. La saison n'a ni date de fin ni suite prévue.
- **Effet** : les 18 objets de saison, dont 5 légendaires, sont distribués en un week-end. Le principal objectif à moyen terme disparaît dès la première semaine.
- **Correction** :
  1. **Paliers progressifs** : coût du palier t = `200 + 40 × t` XP (24 600 XP au total). Joueur régulier (environ 1 600 XP par jour) : 15 jours. Joueur occasionnel (environ 400 par jour) : 8 semaines. À faire dans `SeasonPath.Tier` et `TierFraction` (table de cumuls). Attention : convertir l'XP des joueurs déjà avancés sans leur reprendre un palier acquis (garder `max(palier actuel, nouveau calcul)`).
  2. **Après le palier 30** : paliers « bonus » sans fin, 100 pièces toutes les 1 000 XP, pour que la barre de l'accueil ne disparaisse jamais.
  3. **Fin de saison** : voir A7.
- **Effort** M. **Risque** moyen (migration de l'XP, à couvrir par un test Core).

### P1

#### A3. Cadeau du jour et roue : l'horloge du téléphone suffit pour tout reprendre, et un retour en arrière casse la série
- **Preuve** : `Core/Economy.cs:280` : `Available(g, today) => g.lastDay != today`. N'importe quelle date différente rend le cadeau disponible, même une date passée. `GameApp.cs:68` : `LocalDay` est l'heure locale du téléphone. Roue : `Core/LiveOps.cs:372-378`, un tour gratuit si `now - lastFree >= 24 h` ; si l'heure recule, `lastFree` est ramené à `now`, et avancer d'un jour rend un tour.
- **Scénarios** :
  1. Alterner la date du téléphone entre deux jours : à chaque aller-retour, un cadeau « jour 1 » (un coffre pour une semaine sur quatre : `"chest|coins:100|..."`). Coffres illimités, hors ligne.
  2. Avancer d'un jour, sept fois : toute la semaine de cadeaux, planche comprise. Même chose pour la roue (jackpot : un objet jusqu'à 2 000 pièces).
  3. Sans tricher : un enfant qui voyage vers l'ouest, ou dont le téléphone corrige son heure, voit la date locale reculer. `StreakShield.Continues` renvoie faux (écart négatif, `Core/Cosmetics.cs:205-207`) : sa série retombe au jour 1.
- **Effet** : les pièces se vendent en euros. Entre enfants, l'astuce circule vite et enlève leur valeur aux coffres, donc aux objets réservés aux coffres.
- **Correction** :
  1. ajouter `Profile.maxDaySeen` (plus grand jour local vu) et `maxNowSeen` ; `DailyGift.Available` et `Wheel.FreeReady` renvoient faux si `today < maxDaySeen` (rien n'est perdu, on attend) ;
  2. en ligne, comparer avec l'heure du serveur (en-tête `Date` d'une réponse UGS) et ignorer l'horloge locale si l'écart dépasse 26 h ;
  3. plafonner : un seul cadeau par jour **réel écoulé** depuis le dernier (via `Time.realtimeSinceStartup` pendant la séance, et l'heure serveur quand elle est connue).
- **Effort** M. **Risque** faible. Ne jamais punir : on attend, on ne retire rien.

#### A4. L'avatar n'est transmis qu'en duel direct : classement, amis, invitations et fantômes montrent le Basile de départ
- **Preuve** :
  - classement : `Leaderboard.Enqueue(..., AvatarCatalog.LegacyHead(Profile), ...)` (`GameApp.cs:415`, `1671`, `1751-1753`). `LegacyHead` vaut 0, ou 61 pour la peau dorée (`Core/Avatar.cs:767-768`). La seule métadonnée envoyée est `"head"` (`Runtime/Services/UgsLeaderboardService.cs:58`), relue ligne 680 ; les lignes s'affichent avec `HeadCatalog.Get(e.Head)` (`Runtime/UI/Screens.cs:2303`).
  - profil d'ami : `PublishFriendCodeAsync(pseudo, LegacyHead)` (`GameApp.cs:427`).
  - invitation au duel : `Art.Portrait(HeadCatalog.Get(head))` (`Runtime/UI/DuelScreens.cs:500`, `Screens.cs:2753`, `2832`) ; fenêtre d'abandon : `Duel.TheirHead` (`GameApp.cs:1561`).
  - fantômes du duel classé : l'enregistrement ne garde que `Name, Head, Plank` (`Core/League.cs:356`, relu ligne 311) ; le champ `Avatar` de `DuelHello` est perdu.
- **Effet** : depuis la saison, tous les joueurs à jour ont la même tête dans le classement, la liste d'amis, les invitations et contre les fantômes (l'adversaire le plus fréquent en classé quand peu de joueurs sont en ligne). Les joueurs restés sur une ancienne version y gardent leur ancienne tête. Le travail sur Mon Basile ne se voit que chez soi et en duel direct : il perd son intérêt social.
- **Correction** :
  - classement : ajouter `"av": code` aux métadonnées (64 caractères environ), `LeaderboardEntry.Avatar`, et afficher avec `AvatarCatalog.HeadOf(e.Head, e.Avatar)`. `PendingScore` reçoit un champ `avatar` ;
  - profil public, invitation : même champ ;
  - fantôme : écrire l'avatar à la fin de l'enregistrement, comme dans `DuelHello` (`Core/Duel.cs:351`, `394`), pour que les anciens fantômes restent lisibles ;
  - portraits d'avatars inconnus : les dessiner en arrière-plan (`PortraitIfLoaded` puis file d'attente, déjà en place à `Screens.cs:2303-2305`).
- **Effort** M à L. **Risque** moyen : format du fantôme (ajouter un scénario dans `Tests/Bascule.Duel.Tests`), taille des métadonnées.

#### A5. Les emotes ne se voient nulle part ailleurs que dans Mon Basile
- **Preuve** : `Core/Avatar.cs:59` annonce « accueil, Mon Basile, fin de partie, duel ». Or `a.emote` n'est lu que dans `Runtime/UI/AvatarScreen.cs` (lignes 285, 374, 407, 419, 619) ; `MascotFigure.Emote` n'a aucun autre appelant ; `AvatarState.Code` ne contient pas l'emote (`Avatar.cs:86-87`), donc l'adversaire ne peut pas la recevoir.
- **Effet** : 7 emotes, dont 4 vendues 300 à 500 pièces, une à 5 victoires en duel et une au palier 5, ne servent à rien en dehors de l'écran où on les choisit.
- **Correction** : (1) ajouter l'emote à `DuelHello` (un octet à la fin) et la jouer sur l'écran de résultat du duel et pendant le salut d'avant-match ; (2) la jouer sur l'écran de fin (record) et sur la carte de partage ; (3) à terme, des emotes à déclencher en duel (réactions prédéfinies, jamais de texte libre).
- **Effort** M. **Risque** faible.

#### A6. Boutique du jour : les offres bougent après un achat, la boutique ne se vide jamais, et elle n'offre rien de plus que le catalogue
- **Preuve** : `Core/Avatar.cs:880-894` tire 4 objets parmi ceux **que le joueur n'a pas**, avec des indices qui dépendent de la taille de cette liste. `Runtime/UI/MetaScreens.cs:836` refait le tirage à chaque rafraîchissement, et l'achat rafraîchit (`MetaScreens.cs:856`). Reproduction fidèle en Python (`tmp_solidite/shop.py`, 200 joueurs) : après l'achat de la première offre, une cinquième prend sa place tout de suite, et dans 137 cas sur 200 une des trois autres offres change aussi. Exemple : `[Pirate, Nattes, Oreilles de chat, Robe à pois]` devient `[Trèfle, Nattes, Casque audio, Robe à pois]`.
- **Deuxième défaut** : les prix sont ceux du catalogue (`MetaScreens.cs:874` affiche `it.UnlockValue`), et tout le catalogue est disponible en permanence dans Mon Basile. La boutique du jour n'apporte ni rabais ni exclusivité. Un objet gagné dans un coffre change aussi les offres du jour.
- **Effet** : l'objet repéré disparaît après un autre achat ; aucune raison de revenir « voir la boutique du jour ».
- **Correction** : (1) tirer sur le catalogue entier avec la graine du jour, puis afficher « Acheté » sur les objets possédés (4 cases fixes jusqu'à minuit) ; (2) donner un intérêt : un objet à −30 % par jour (prix barré), et un emplacement « objet de la boutique du jour » pris dans une réserve d'objets qui ne se vendent que là (voir partie B) ; (3) texte quand tout est possédé : « Tu as tout ! » (aujourd'hui « Reviens demain », `Core/Loc.cs:142`).
- **Effort** S (stabilité) + M (rabais et réserve). **Risque** faible.

#### A7. Passer à la saison 2 remettrait la tenue à zéro et redonnerait les pièces d'accueil
- **Preuve** : `Core/Avatar.cs:838-862`. `Start` s'exécute si `avatarSeason < Current`. Avec `Current = 2` et un joueur en saison 1 : `p.avatar = AvatarCatalog.Default` (ligne 845, la tenue est défaite), `gift = têtes × 150` redonné (lignes 846-848, jusqu'à 6 000 pièces une deuxième fois), `seasonClaimed.Clear()` (les paliers atteints et pas encore récupérés sont perdus), et la fenêtre « Les têtes laissent la place à Mon Basile » revient (`GameApp.cs:670-680`).
- **Effet** : bug latent, mais bloquant pour toute saison 2. Aucune règle de fin de saison n'existe.
- **Correction** : séparer en deux fonctions. `MigrateFromHeads(p)` : une seule fois, si `avatarSeason == 0`. `BeginSeason(p, n)` : récupère d'abord automatiquement les paliers atteints non pris, remet `seasonXp` à 0, garde la tenue. Ajouter une table de saisons datées dans le tuning (début, fin, liste des récompenses), avec un décompte discret et sans pression : les objets d'une saison finie reviennent plus tard (boutique du jour ou saison suivante), comme prévu dans `docs/PERSONNALISATION.md:72-73`.
- **Effort** M. **Risque** moyen (à couvrir par des tests Core : saison 0 vers 1, 1 vers 2, 0 vers 2).

#### A8. Compensation des anciens joueurs : 150 pièces par tête, quel que soit le prix payé
- **Preuve** : `Core/Avatar.cs:846-847` et `864` : `min(6000, (têtes − 1) × 150)`. Les têtes de la boutique coûtaient 600 à 8 000 pièces, les têtes de luxe 10 000 à 30 000 (`docs/ECONOMIE.md`, section 3). Les pièces pouvaient venir d'un paquet payé en euros.
- **Scénario** : un joueur a acheté « Basile de platine » 30 000 pièces (plusieurs paquets à 6,99 €). À la mise à jour, la tête disparaît et il reçoit 150 pièces.
- **Effet** : sentiment de vol chez les joueurs les plus investis ; risque de demandes de remboursement et d'avis à une étoile. Les têtes d'exploit (top 100 mondial, séries, sauvetages) n'ont, elles, aucun équivalent dans Mon Basile.
- **Correction** : `unlockedHeads` n'est pas effacé par `Start` : on peut donc corriger après coup. Ajouter `Profile.seasonRefundDone` ; à la prochaine version, donner `somme des prix des têtes Shop possédées − ce qui a déjà été donné` (sans plafond pour les têtes payées), et un objet souvenir par tête d'exploit (par exemple « Couronne de Légende » pour l'ancien top 100). Annoncer le rattrapage par une fenêtre.
- **Effort** S à M. **Risque** faible. La décision (montant) revient au propriétaire.

#### A9. Achats : l'achat est confirmé au magasin avant d'être écrit sur le disque
- **Preuve** : `Runtime/Services/MonetizationServices.cs` (`ProcessPurchase`) : `Purchased?.Invoke(id)` puis `return PurchaseProcessingResult.Complete`. `OnPurchased` (`GameApp.cs:2378-2397`) appelle `SaveProfile()`, qui met l'écriture en file sur un autre fil (`SaveService.cs:116-126`). Le magasin considère le consommable livré avant que le fichier soit écrit.
- **Scénario** : paquet de 6 000 pièces payé, l'appli est tuée dans la demi-seconde (retour de la feuille de paiement, mémoire pleine). La transaction est close, les pièces ne sont pas sur le disque : perdues.
- **Deuxième défaut, même fonction** : `GameApp.cs:2382` ignore un achat quand `testPurchasesCleared` est vrai et que l'achat n'a pas été demandé dans cette séance, mais `ProcessPurchase` renvoie quand même `Complete`. Ne touche que les versions de test.
- **Correction** : dans `ProcessPurchase`, renvoyer `Pending`, donner le produit, appeler `SaveService.Flush()` (ou une écriture synchrone pour ce cas), puis `ConfirmPendingPurchase`. Garder dans le profil les 20 derniers identifiants de transaction pour ne jamais donner deux fois un consommable re-livré.
- **Effort** M. **Risque** moyen : à tester sur appareil, y compris « Demander à acheter » (achat validé par un parent des heures après, cas courant avec ce public).

#### A10. Textes et images qui parlent encore de « têtes » pendant la saison
Tous affichés à un joueur en saison :
- `surprise_none` : « Tu as toutes les têtes de la boutique, bravo ! » (`Core/Loc.cs:345`), utilisé par `GameApp.cs:2233` et `MetaScreens.cs:1052`.
- `p_coins_desc` : « Pour des têtes, des planches et la machine à surprises » (`Loc.cs:594`), affiché dans « Il te manque X pièces » (`GameApp.cs:2200`) et sous les paquets de pièces payants : la description d'un produit vendu est fausse.
- `promo_note` : « …t'offre une tête introuvable ailleurs » (`Loc.cs:640`, `GameApp.cs:2135`).
- `notif_event_body` : « …pour gagner la tête de la semaine » (`Loc.cs:932`, notification programmée à `GameApp.cs:2580`).
- **Roue** : la part du gros lot montre toujours le portrait de la tête « Chanceux » (`Runtime/UI/LiveOpsScreens.cs:239-241`, sans test de saison), alors qu'on y gagne un objet (`Core/LiveOps.cs:456`).
- `welcome_f2` « 81 têtes à gagner » (`Loc.cs:453`) et `delete_body` (`Loc.cs:322`) : à relire.
- **Correction** : variantes de saison pour ces clés, icône d'objet (étoile ou cadeau) sur la part du gros lot. **Effort** S. **Risque** nul.

#### A11. Codes promo : un prochain code donnerait une tête impossible à porter
- **Preuve** : `PromoCodes.Redeem` débloque `promo.HeadId` (`Core/Promo.cs:71`) ; `RedeemPromoCode` ouvre l'écran « La porter » qui appelle `SelectHead` (`GameApp.cs:2156`), lequel sort tout de suite en saison (`GameApp.cs:2162`).
- **État** : `PromoCodes.All` est vide (`Promo.cs:36`), donc aucun joueur n'est touché aujourd'hui. Mais la ligne « Code promo » reste dans les réglages (`Screens.cs:2458`) et la procédure décrite (`Promo.cs:27-29`) est fausse en saison.
- **Correction** : `PromoCode.ItemKey` (clé d'`AvatarItem`, nouveau `ItemUnlock.Code` ajouté en fin d'énumération), `Redeem` donne l'objet quand `avatarSeason >= 1`, l'écran ouvre Mon Basile sur l'onglet de l'objet (`AvatarScreen.Open` existe mais n'est appelé nulle part).
- **Effort** S. **Risque** nul. À faire avant le prochain partenariat.

#### A12. Aucune sauvegarde en ligne du profil
- **Preuve** : Cloud Save ne sert qu'au code ami, au fantôme et au jeton de notification (`UgsLeaderboardService.cs:195`, `432`, `651`). Le profil n'existe que dans `profile.json`.
- **Effet** : changement de téléphone ou réinstallation : record local, pièces (même achetées), tenue et objets perdus. Seuls les achats définitifs reviennent (`OnInitialized`, `RestoreTransactions`).
- **Correction** : copie du profil dans Cloud Save (clé privée, à chaque fin de séance, limitée à une par 5 minutes), restauration proposée à l'installation si un profil plus avancé existe. Demande de lier le compte anonyme à Game Center ou Google Play Jeux, sinon l'identifiant est perdu avec l'appli.
- **Effort** L. **Risque** moyen (conflits entre appareils : garder le profil au plus grand `coinsEarned + gamesPlayed`, jamais de fusion). Ne pas renommer de clé existante.

### P2

| # | Constat | Preuve | Correction | Effort |
|---|---|---|---|---|
| A13 | Une pub imposée peut suivre le gain d'un objet d'avatar ou un coffre légendaire : `_celebration` ne regarde que le record et les têtes, toujours vides en saison | `GameApp.cs:1787` | ajouter `rewards.NewItems.Count > 0`, niveau gagné, coffre épique ou légendaire | S |
| A14 | Planche achetée depuis Mon Basile : la carte garde son prix jusqu'au changement d'onglet (l'achat ne rafraîchit que la boutique) | `AvatarScreen.cs:659`, `GameApp.cs:2219-2227` | `if (_avatar.Visible) _avatar.Refresh();` dans la confirmation de `TapPlank` | S |
| A15 | Palier 30 atteint avec des paliers non récupérés : le bloc d'objectif est caché | `Screens.cs:1411-1412` | tester `Unclaimed(p) > 0` avant de cacher | S |
| A16 | 30 touches pour récupérer 30 paliers | `SeasonScreen.cs:171-178` | bouton « Tout récupérer » dès 2 paliers en attente | S |
| A17 | `AvatarCatalog.Sanitize` n'est appelé qu'à la migration, jamais au chargement : une tenue portée mais non possédée (sauvegarde abîmée, version plus récente, achats de test effacés) reste portée ; valeurs d'énumération inconnues non vérifiées | appels : seulement `Avatar.cs:860` ; `Profile.Sanitize` (`Profile.cs:147-235`) ne l'appelle pas | l'appeler à la fin de `Profile.Sanitize` quand `avatarSeason >= 1`, y valider les énumérations comme dans `Parse` | S |
| A18 | `ClearTestPurchases` laisse la peau dorée et les 5 accessoires Légendes dans `avatarItems` | `Economy.cs:819-836` | retirer les objets `Golden` et `Legends`, puis `Sanitize` | S |
| A19 | Minuit entre l'écran de fin et la sortie : l'aperçu a compté les missions d'hier, l'enregistrement tire celles d'aujourd'hui ; le total affiché diffère du total donné | `GameApp.cs:1786` puis `1839`, `Economy.cs:551` | figer le jour à la fin de la partie (`RunResult.LocalDay`) et le passer à `ApplyRunTo` | S |
| A20 | Deux « jours » différents : missions, cadeau et boutique changent à minuit heure locale, défi du jour et classement du jour à minuit UTC (1 h ou 2 h en France) | `GameApp.cs:66-68` | l'écrire sur l'écran du défi (« nouveau défi à 1 h »), ou tout passer sur le même jour | S |
| A21 | `seenItems` reçoit des doublons | `GameApp.cs:817`, `2257` | tester `Contains` avant `Add` | S |
| A22 | Code mort : les paliers multiples de 5 portent tous un objet, la branche « 400 pièces » ne sert jamais ; le parcours ne donne que 1 450 pièces au total | `Avatar.cs:797` | revoir avec A2 | S |
| A23 | Partie finie hors de l'écran de jeu (lien de duel) : le coffre est donné sans être montré | `GameApp.cs:1772-1778` | mettre le butin dans `_bonusChests` | S |
| A24 | Plafond de vidéos atteint : le message est « plus de pièces gratuites » ; vidéo fermée avant la fin : « vidéo indisponible » | `GameApp.cs:2011`, `2018` | deux textes dédiés | S |
| A25 | Même couleur vendue 4 fois (haut, bas, chaussures, chapeau), 250 pièces chacune | `Avatar.cs:364-375` | une couleur de tissu achetée vaut pour les quatre emplacements (garder les clés : accorder les quatre d'un coup) | S |
| A26 | Raretés peu lisibles : « Rousseur » (niveau 2) et « T-shirt lune » (niveau 3) sont Épiques, parce que la rareté par défaut suit le mode de déblocage | `Avatar.cs:160-163` | fixer la rareté à la main pour les objets gagnés tôt | S |
| A27 | Chaque sauvegarde sur l'écran de fin refait une copie JSON complète du profil et rejoue la partie dessus, sur le fil principal | `GameApp.cs:3166`, `1907-1915` | garder la copie tant que le profil n'a pas changé | S |

### À vérifier (lu, mais pas prouvé)

- **Récompense de ligue et horloge** : si la date du téléphone avance d'une semaine, `RewardPending` devient vrai (`League.cs:156-160`) ; si `GetArchivedRankAsync` renvoie 0 pour une semaine pas encore archivée, `League.Claim` solde la semaine sans pièces (`League.cs:166-172`). Je n'ai pas lu ce que renvoie le service dans ce cas.
- **Portrait d'un avatar adverse** : `Art.Portrait(d.TheirHeadDef)` (`DuelScreens.cs:354`, `756`) semble dessiner sur le fil principal si l'image n'est pas en cache : à-coup possible à l'arrivée de l'adversaire. Non mesuré.
- **Pub juste avant un duel** : un lien d'invitation reçu sur l'écran de fin passe par `GoHome`, donc par `LeaveGameOver`, qui peut lancer un interstitiel pendant que l'ami attend. Chemin non suivi jusqu'au bout.
- **Sauvegarde du téléphone** : `persistentDataPath` est en principe inclus dans la sauvegarde iCloud ; sur Android cela dépend de `allowBackup` dans le manifeste, que je n'ai pas lu.
- **Duel** (pause, reprise, abandon, appel entrant) : couvert par `Tests/Bascule.Duel.Tests` ; je ne l'ai pas rejoué (interdit de lancer les tests ici) ni relu en détail.
- **Restauration sur Android** : `Restore` répond toujours « réussi » sans rien faire (`MonetizationServices.cs`, branche non iOS) ; le message « Achats restaurés » peut s'afficher alors que rien n'a été rendu.

---

## 3. Partie B : richesse du contenu

### 3.1 Ce qui existe (compté dans le code)

**Mon Basile** (`Core/Avatar.cs`, comptage `tmp_solidite/count.py`) : 191 pièces hors couleurs.

| Onglet | Total | Gratuites | À pièces | Niveau | Score | Duels | Saison | Achat € | Coffre seul | Prix cumulé |
|---|---|---|---|---|---|---|---|---|---|---|
| Hauts | 35 | 4 | 21 | 2 | 0 | 2 | 4 | 1 (doré) | 1 | 15 200 |
| Chapeaux | 35 | 3 | 19 | 1 | 2 | 0 | 3 | 5 (Légendes) | 2 | 14 800 |
| Coiffures | 24 | 9 | 9 | 1 | 1 | 0 | 4 | 0 | 0 | 6 200 |
| Lunettes | 14 | 2 | 8 | 1 | 0 | 0 | 2 | 0 | 1 | 4 700 |
| Détails du visage | 12 | 3 | 5 | 1 | 0 | 1 | 1 | 0 | 1 | 2 200 |
| Barbes | 11 | 2 | 6 | 2 | 0 | 0 | 1 | 0 | 0 | 3 400 |
| Yeux | 8 | 5 | 2 | 0 | 0 | 0 | 1 | 0 | 0 | 800 |
| Sourcils | 8 | 5 | 2 | 1 | 0 | 0 | 0 | 0 | 0 | 600 |
| Bouches | 7 | 3 | 2 | 0 | 1 | 0 | 0 | 0 | 1 | 700 |
| **Emotes** | **7** | 1 | 4 | 0 | 0 | 1 | 1 | 0 | 0 | 1 500 |
| **Chaussures** | **5** | 1 | 4 | 0 | 0 | 0 | 0 | 0 | 0 | 2 300 |
| **Bas** | **4** | 2 | 2 | 0 | 0 | 0 | 0 | 0 | 0 | 900 |
| Peaux, visages, nez | 9 + 5 + 7 | 19 | 0 | 0 | 0 | 0 | 1 | 1 | 0 | 0 |
| **Total** | **191** | **59** | **84** | **9** | **4** | **4** | **18** | **7** | **6** | **53 300** |

- Raretés : 113 communes, 27 rares, 34 épiques, 17 légendaires.
- Couleurs : 14 cheveux, 16 tissus (× haut, bas, chaussures, chapeau), 9 yeux, 8 sourcils, 8 lèvres. 47 pastilles payantes à 250 pièces, soit 11 750 pièces.
- **Planches** (`Core/Cosmetics.cs`) : 14. Une gratuite, 6 normales (800 à 10 000 ; 24 800 au total), une en vidéos, 6 de luxe (12 000 à 35 000 ; 128 000 au total). Seulement 8 motifs dessinés : les 6 de luxe sont des recolorations.
- **Mondes** : 14 ambiances (5 heures de la prairie et 9 lieux, `Core/SceneArt.cs:31-44`).
- **Missions** : 14 types tirés (`Core/Economy.cs:436-449`), 3 par jour, 50 à 150 pièces, +100 pour les trois.
- **Défis du jour** : 28 dans un cycle fixe (12 formes différentes), 150 pièces (`Core/Profile.cs:516-546`).
- **Événement de la semaine** : 5 objectifs qui tournent, 9 mondes à l'honneur, 3 paliers (150 pièces, un ticket, un objet au hasard) (`Core/LiveOps.cs:143-149`).
- **Saison** : 30 paliers, dont 18 objets et 12 paliers de pièces (1 450 pièces au total).
- **Ligues** : 4 divisions (Légende : 3 places, Élite : 7, Challenger : 20, Espoir), récompense du lundi en pièces seulement (500, 250, 100) (`Core/League.cs:39-45`).
- **Roue** : 8 parts. **Cadeau du jour** : 4 semaines qui tournent. **Coffres** : 4 raretés. **Quête du débutant** : 3 étapes.

### 3.2 Où le contenu est trop mince

1. **Bas (4) et chaussures (5)**, face à 35 hauts. Aucun n'est rare, aucun ne se gagne : deux achats pour les bas, quatre pour les chaussures, et l'onglet est fini. C'est le trou le plus visible du créateur.
2. **Emotes (7)**, et invisibles ailleurs (A5).
3. **Tout ce qui se gagne sans payer en pièces est épuisé en une semaine** : 18 objets de saison en 2 à 3 jours (A2) ; 9 objets de niveau, le dernier au niveau 15, soit 6 300 XP cumulés (`Levels.XpToNext`), environ 45 parties médianes ; 4 objets de score (2 500, 4 000, 5 000, 10 000) et 4 de duels (3, 5, 10, 25 victoires).
4. **Les exploits ont disparu.** Les têtes se gagnaient de 14 façons (série de jours, sauvetage de justesse, 128 envolé, combo, top mondial, ami ajouté, vidéos, roue, trésor…). Mon Basile n'en garde que 4 par le jeu (niveau, score, duels, saison). Série de 14 jours, sauvetage à 97 %, top 100, parrainage d'un ami : plus aucune récompense visible.
5. **Ligues sans prestige** : des pièces seulement. `docs/PERSONNALISATION.md:66` prévoyait des « pièces de prestige (Élite, Top 100) » : absentes du catalogue.
6. **Vidéos** : la tête exclusive « Superstar » est masquée en saison (`Core/AdRewards.cs:53`) et n'a pas de remplaçant ; il reste la planche et les coffres.
7. **Cadeau du jour** : deux semaines sur quatre, le jour 7 est « tête Trésor ». En saison il donne des pièces à la place (`Economy.cs:360`, `387` : 800 de repli + 200 ou 300). Le meilleur jour de la semaine n'est plus un objet.
8. **Récompenses qui se répètent** : événement, gros lot de la roue, coffre épique, coffre légendaire (une fois sur deux) et machine à surprises puisent tous dans le même réservoir : les 84 objets en vente. Chaque gain raccourcit simplement la liste des achats ; seuls 6 objets « coffre seul » sont de vraies surprises.
9. **Planches de luxe** : 128 000 pièces pour 6 recolorations de motifs existants. C'est un puits à pièces, pas du contenu.
10. **Après la saison** : rien (A2).

### 3.3 Prix et gains : cohérence et durée

**Gains par jour (estimation, d'après les règles du code ; sans vidéo)**

| Source | Joueur régulier (10 parties, 1 500 pts) | Joueur occasionnel (6 parties, 800 pts) |
|---|---|---|
| Pièces de partie (score ÷ 40) | 375 | 120 |
| Objectif de partie (+25) | 125 | 75 |
| Missions (3 + bonus 100) | 325 | 250 |
| Coffres de partie (1 pour 3 parties, 137 pièces en moyenne) | 455 | 270 |
| Niveaux | 200 | 120 |
| Cadeau du jour (moyenne) | 135 | 135 |
| Roue (moyenne) | 100 | 100 |
| Défi du jour (150) | 100 | 50 |
| Événement de la semaine | 20 | 20 |
| **Total** | **environ 1 850** | **environ 1 150** |

S'ajoutent des objets offerts : environ 0,6 par jour pour le régulier (coffres épiques 9 % et légendaires 6 %, événement, roue), 0,35 pour l'occasionnel. Avec les vidéos (pièces gratuites 5 × 60, 3 coffres, doublages), compter 700 à 900 pièces de plus par jour.

`docs/ECONOMIE.md` annonce « 800 à 1 200 par jour » : c'est plutôt 1 150 à 1 850.

**Temps pour tout débloquer (estimation)**

| Contenu | Coût | Régulier | Occasionnel |
|---|---|---|---|
| Saison (18 objets) | 3 600 XP | 2 à 3 jours | 6 à 8 jours |
| Objets de niveau (9) | niveau 15 | 4 à 5 jours | 10 à 12 jours |
| 84 objets en vente + 47 couleurs | 65 050 pièces | environ 30 jours | environ 50 jours |
| 6 objets « coffre seul » | 3 % par coffre | environ 50 jours | environ 80 jours |
| Planches normales | 24 800 | + 13 jours | + 22 jours |
| Planches de luxe | 128 000 | + 70 jours | + 110 jours |

En clair : après une semaine, il ne reste que des achats en pièces. Après un mois environ, un joueur régulier n'a plus que les planches de luxe et la chance des coffres.

**Cohérence des prix**
- Objets : 300 à 2 000 pièces, médiane 600. Un joueur régulier en achète 2 à 3 par jour. C'est généreux et agréable au début, mais rien n'est vraiment désirable longtemps : seuls 3 objets coûtent 1 500 ou plus.
- Écart brutal avec les planches : l'objet le plus cher vaut 2 000, la planche suivante 2 500, puis jusqu'à 35 000. Il manque un étage « objets de prestige » entre 3 000 et 8 000.
- Paquet de 600 pièces à 0,99 € : c'est la médiane d'un seul objet, et une demi-journée de jeu. Le paquet est cohérent, mais peu tentant face à des gains à 1 850 par jour.
- Machine à surprises à 1 000 pièces : la valeur moyenne des objets qu'elle donne est inférieure à son prix tant qu'il reste des objets bon marché (tirage en 1/prix, `Cosmetics.cs:150`). Acheter directement est presque toujours plus avantageux. À 600 pièces, ou avec des objets réservés à la machine, elle retrouverait un intérêt.

**Outils et documents désynchronisés**
- `Tools/player_sim.py` ne connaît pas la saison : aucune mention de l'avatar, du parcours ou de la boutique du jour ; il simule encore l'achat de têtes, et `SURPRISE_PRICE = 600` (ligne 98) alors que le code dit 1 000 (`Cosmetics.cs:115` ; le script ne passe à 1 000 qu'en mode « rare », ligne 188). La consigne de CLAUDE.md (« garder synchronisé ») n'est plus respectée : les chiffres de rétention et de revenu qu'il produit ne décrivent plus le jeu.
- `docs/ECONOMIE.md` décrit toujours la V18 : « score ÷ 25 » (le code : 40), « +150 pour les trois missions » (100), « 50 + 10 × niveau » (40 + 8 × niveau), têtes de la boutique, têtes Trésor. À réécrire pour la saison.
- L'aide du tuning dit encore « Les pièces n'achètent que des têtes » (`bascule_tuning.json:83`).

### 3.4 Contenu à ajouter : liste chiffrée

Objectif : passer de 191 à environ 300 pièces, sans rien vendre qui change le score, avec des façons de gagner variées. Toujours ajouter en fin de liste et en fin d'énumération (codes d'avatar sauvegardés). Rien ne reprend une marque ou un personnage existant. Peau, forme du visage et nez : rien à ajouter de payant.

**Nouvelles façons de gagner (`ItemUnlock`, à ajouter à la fin)** : `Streak` (jours de suite), `Balloons` (128 envolés cumulés), `Combo`, `Save` (sauvetage de justesse), `Friends` (ami confirmé), `League` (division atteinte), `WorldTop`, `Ads` (vidéos), `Event` (réserve de l'événement), `DailyShopOnly`, `Challenges` (défis du jour réussis, cumulés), `Merges` (fusions cumulées). `CheckEarned` les gère déjà sur le même modèle ; les compteurs existent dans le profil (`totalBalloons`, `totalMerges`, `daily.bestStreak`, `league.bestDivision`, `friendsConfirmed`).

| Onglet | Aujourd'hui | Ajouts | Idées concrètes | Comment les obtenir |
|---|---|---|---|---|
| **Bas** | 4 | **+12** | Bermuda, short de bain à motifs, jupe plissée, jupe à volants, salopette, legging, pantalon cargo, baggy, pantalon à pois, pantalon de pirate rayé, jogging à bandes, pantalon d'astronaute | 6 à pièces (300 à 900), 2 saison, 1 niveau 20, 1 série de 7 jours, 1 coffre seul, 1 boutique du jour seule |
| **Chaussures** | 5 | **+12** | Tongs, sandales, bottes de pluie, chaussons lapin, chaussons monstre, patins à roulettes, crampons de foot, palmes, bottes de cow-boy, bottes lunaires, baskets lumineuses, sabots | 6 à pièces (300 à 1 000), 2 saison, 1 événement, 1 à 500 fusions cumulées, 1 coffre seul, 1 vidéos (remplace la Superstar) |
| **Emotes** | 7 | **+10** | Danse du robot, moonwalk, salto, dab, cœur avec les mains, applaudir, pouce levé, facepalm, dodo, « chut » | 4 à pièces (400 à 1 200), 2 saison, 1 à 10 duels joués, 1 ligue Élite, 1 ami confirmé, 1 coffre seul. À ne faire qu'avec A5 |
| **Hauts** | 35 | **+8**, de prestige | Kimono, armure de chevalier, cape de super-héros (sans emblème connu), doudoune, ciré jaune, blouse de savant, maillot « Légende » (ligue), veste de chef d'orchestre | 3 à pièces (3 000 à 6 000 : l'étage qui manque), 1 ligue Légende, 1 top 100, 1 score 15 000, 1 événement, 1 série de 14 jours |
| **Chapeaux** | 35 | **+8** | Casque de chevalier, chapeau de sorcière, bonnet à pompon géant, casque de chantier, couronne de laurier (ligue), chapeau champignon, bob ananas, casquette à hélice dorée | 3 à pièces, 1 ligue Challenger, 1 à 5 « 128 » envolés, 1 événement, 1 boutique du jour seule, 1 sauvetage à 95 % |
| **Lunettes** | 14 | **+5** | Lunettes de plongée, lunettes de natation, lunettes pixel, masque de super-héros (bandeau), lunettes de soudeur | 3 à pièces, 1 à 20 défis du jour réussis, 1 coffre seul |
| **Détails** | 12 | **+6** | Peinture de tigre, moustaches de lapin, arc-en-ciel sur la joue, larme de clown, éclair, pansement cœur | 3 à pièces, 1 événement, 1 combo ×5, 1 saison |
| **Coiffures** | 24 | **+6** | Chignon haut, tresses africaines, crête colorée, palmier, couettes basses, cheveux mi-longs | 3 à pièces, 2 saison, 1 niveau 25 |
| **Yeux, sourcils, bouches** | 23 | **+6** | Yeux étoilés, yeux endormis ; sourcils en éclair ; grand sourire, langue tirée, bouche en cœur | 4 à pièces (300 à 500), 2 niveaux |
| **Nouvel onglet « Dos »** | 0 | **+10** | Sac à dos, cape, ailes de papillon, ailes d'ange, carapace de tortue, réacteur dorsal, guitare, planche de surf, bouclier, ballons | 4 à pièces, 2 saison, 1 ligue, 1 coffre seul, 1 événement, 1 ami. Coût de dessin élevé : à décider après les bas et les chaussures |
| **Nouvel onglet « Sillage »** (effet derrière les poids ou sous la planche, visible en partie et en duel) | 0 | **+8** | Étoiles, bulles, confettis, feuilles, flocons, cœurs, notes de musique, éclairs | 4 à pièces (1 500 à 4 000), 1 saison (palier 30), 1 top 100, 1 ligue Légende, 1 série de 30 jours. Purement visuel, n'affecte ni la physique ni la lisibilité |
| **Planches** | 14 | **+6 vrais motifs** | Clavier de piano, tablette de chocolat, pastèque, règle d'écolier, serpent, arc-en-ciel | 3 à pièces (3 000 à 8 000), 1 événement, 1 saison, 1 série de jours |
| **Total** | 191 + 14 | **environ +97** | | |

**Répartition par source après ajout** (aujourd'hui entre parenthèses) : pièces environ 125 (84), saison 30 (18) grâce à deux récompenses de plus par tranche de 10 paliers, exploits 25 (8), ligue et classement 7 (0), événement 8 réservés (0), coffre seul 12 (6), boutique du jour seule 6 (0), vidéos 2 (0), amis 2 (0).

**Les sources, une par une**
- **Saison** : 30 paliers plus lents (A2), chaque palier multiple de 5 donnant un objet rare ou mieux, palier 30 : un sillage. Thème par saison (« Espace », « Pirates », « Sports d'hiver »), 6 semaines. Les objets reviennent plus tard dans la boutique du jour : pas de « maintenant ou jamais ».
- **Événement de la semaine** : remplacer « un objet au hasard du catalogue » par une réserve de 8 objets à thème (celui du monde à l'honneur), sans doublon ; un objet manqué revient au cycle suivant.
- **Ligues** : Challenger, Élite et Légende donnent chacun un objet à la première fois qu'on atteint la division (`league.bestDivision` existe déjà), en plus des pièces. La fierté, pas la puissance.
- **Défis** : séries (7, 14, 30 jours), défis du jour cumulés (5, 20, 50), exploits de partie (combo ×5, sauvetage à 95 %, 128 envolé) : un objet chacun. Cela rend aux missions un but au-delà des pièces.
- **Coffres** : passer de 6 à 12 objets « coffre seul », répartis dans tous les onglets. Chances affichées inchangées.
- **Boutique du jour** : 6 objets « boutique seule », qui y reviennent tous les 10 jours environ, un objet à −30 % par jour (A6).
- **Amis** : premier ami confirmé (un objet), premier duel avec un ami (une emote). Remplace la tête « Duo ».
- **Vidéos** : une paire de chaussures et un haut après 8 vidéos chacun, toujours au choix du joueur, comme l'ancienne Superstar.
- **Cadeau du jour** : remplacer `head` par `item` (objet d'une petite réserve de 4, puis pièces) dans `dailyGiftWeeks`.

**Effet attendu sur la durée** (même estimation) : catalogue en vente à environ 110 000 pièces, soit 8 à 10 semaines pour un joueur régulier ; objets d'exploit et de ligue étalés sur 2 à 3 mois ; une saison neuve toutes les 6 semaines. À chiffrer pour de bon avec `player_sim.py` une fois remis à jour.

---

## 4. Les 10 actions à faire en premier

| # | Action | Constat | Impact | Effort |
|---|---|---|---|---|
| 1 | Sauvegarde : copie `.bak`, lecture en trois temps, ne jamais écraser un fichier illisible | A1 | très fort (perte totale évitée) | S |
| 2 | Parcours de saison : paliers progressifs, paliers bonus après le 30, bloc d'objectif toujours visible, « Tout récupérer » | A2, A15, A16 | très fort (le but principal dure 3 à 8 semaines au lieu de 3 jours) | M |
| 3 | Envoyer l'avatar au classement, aux amis, aux invitations et dans les fantômes | A4 | très fort (Mon Basile devient visible des autres) | M à L |
| 4 | Bas et chaussures : +12 chacun, avec des sources variées | 3.2, 3.4 | fort (le trou le plus visible du créateur) | L (dessin) |
| 5 | Cadeau et roue : garde-fou d'horloge, sans jamais punir | A3 | fort (économie protégée, séries préservées en voyage) | M |
| 6 | Boutique du jour stable, avec un rabais et des objets réservés | A6 | fort (une vraie raison de revenir) | S + M |
| 7 | Textes « têtes », part du gros lot de la roue, codes promo en objets | A10, A11 | moyen, immédiat (cohérence, description d'un produit vendu) | S |
| 8 | Achats : confirmer après l'écriture sur le disque, journal des transactions | A9 | fort pour ceux qui paient | M |
| 9 | Emotes montrées en duel, sur l'écran de fin et la carte de partage ; puis +10 emotes | A5 | fort (partage, viralité) | M |
| 10 | Séparer migration et début de saison ; rattrapage des anciens joueurs ; remettre `player_sim.py` et `docs/ECONOMIE.md` à jour avant de fixer les nouveaux prix | A7, A8, 3.3 | fort à moyen terme (saison 2 possible, prix réglés sur des chiffres justes) | M |

Les petites corrections du tableau P2 (A13, A14, A17, A21, A24, A25) tiennent chacune en moins d'une heure et peuvent accompagner l'action 7.
