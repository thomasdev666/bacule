# Avant chaque envoi à Apple : vérification obligatoire

Après la 1.4 (classement vide, plantage au lancement du build 21, duel qui coupe), plus aucune version ne part sans ces deux étapes. Compter 30 minutes.

## 1. Vérification automatique (Claude la lance, 5 minutes)

```
python3 Tools/verif_publication.py ../bacule-ios
```

Elle compare le code, l'export iOS qui va partir et les serveurs Unity :
- version de l'export = version du code ;
- **mêmes classements que la version précédente** (sinon les records des joueurs disparaissent) ;
- régies à bibliothèque dynamique embarquées (sinon plantage au lancement), identifiant AdMob, texte du suivi, SKAdNetwork ;
- numéro de build Codemagic unique ;
- classements et index Cloud Save présents sur le serveur ;
- tests des règles et compilation iOS / Android avec tous les paquets ;
- notifications de duel : tests du module serveur, compilation avec l'interrupteur, et, si elles sont allumées dans l'export, environnement de production d'Apple, module déployé qui répond et auto-test de la liaison avec Apple ;
- **179 duels simulés** (`Tests/Bascule.Duel.Tests`) : le vrai code du duel sur un faux réseau (Wi-Fi, 4G lente,
  Wi-Fi + 4G, relais lent, liaison qui n'aboutit jamais, hôte parti 4 à 40 s dans Snap, Centre de contrôle pendant la
  partie, appli quittée, téléphone éteint, abandon, attente du score, fin au temps, revanche, mauvais code puis bon
  code, 120 duels tirés au hasard). Les deux téléphones doivent toujours finir avec le même résultat.

Tout doit être « OK ». Un « !! » se corrige avant d'aller plus loin.

## 2. Tests sur iPhone avec le build TestFlight (Thomas, 25 minutes)

Toujours sur le build qui sera soumis (même numéro), pas sur un autre.

**L'essentiel pour la 2.0 (15 minutes, obligatoire avant l'envoi)**
- [ ] Installer par-dessus la 1.5 : le jeu **s'ouvre**, l'annonce « Saison 1 » s'affiche **une seule fois**. Le record est **divisé par 4** (à l'accueil et dans Classement → Monde, le même chiffre), une seule fois : fermer et rouvrir le jeu, il ne rebouge pas. Amis et achats (« Sans publicité », Basile doré) sont gardés ; pièces, niveau, objets et planches **repartent de zéro**, c'est voulu.
- [ ] Mon Basile : acheter un chapeau, puis lancer une partie tout de suite. Pas d'écran figé.
- [ ] 5 parties de suite : aucune pub plein écran entre les parties, la bannière ne gêne pas.
- [ ] Une vidéo choisie (coffre ou roue) donne sa récompense.
- [ ] Acheter le **passe Premium** (gratuit dans TestFlight) : la voie Premium s'ouvre. Fermer et rouvrir le jeu : elle est toujours là.
- [ ] **Un duel avec un autre iPhone**, les deux avec ce build : par code, jusqu'au résultat, puis revanche.
- [ ] Réglages, tout en bas : « Sur l'App Store : 1.5 » apparaît sous la version.

**Mise à jour et lancement**
- [ ] Installer par-dessus la version de l'App Store : voir « L'essentiel pour la 2.0 ».
- [ ] Classement → Monde : les **vrais joueurs** sont là, « Ta place » s'affiche sans rejouer.
- [ ] Passer de Monde à Jour à Amis et revenir : chaque onglet s'affiche tout de suite (pas de « Chargement… » à chaque fois).
- [ ] Une partie complète, puis le classement du jour.

**Duel (deux iPhone, les deux avec ce build)**
- [ ] Côte à côte, même Wi-Fi : « Défier un ami » → l'autre tape le code → départ en moins de 5 s → duel **jusqu'au résultat**.
- [ ] Revanche depuis l'écran de résultat.
- [ ] **Un en Wi-Fi, l'autre en 4G** (couper le Wi-Fi d'un téléphone).
- [ ] En **4G des deux côtés**.
- [ ] L'hôte envoie le code **par Snap ou Messages**, y reste 30 s, revient dans le jeu ; l'ami touche le lien : le duel part.
- [ ] Invitation depuis la liste d'amis (l'ami la reçoit sur l'accueil).
- [ ] Pendant le duel, ouvrir le Centre de contrôle et **lancer l'enregistrement de l'écran** (10 à 15 s en tout) : le duel continue, l'adversaire voit toujours ta partie bouger, personne ne gagne par abandon.
- [ ] Toucher « Quitter » pendant le duel : la fenêtre « Abandonner le duel ? » (deux portraits, drapeau blanc) ; « Continuer le duel » la ferme, « Abandonner » donne la victoire à l'autre.
- [ ] Un joueur quitte l'appli pendant le duel (plus de 10 s) : l'autre gagne, celui qui est parti voit « défaite ».

**Duel classé et ligue (1.5 ; deux iPhone, le classement `bascule_ligue` créé : docs/LIGUES.md)**
- [ ] Les deux touchent « Duel classé » à quelques secondes d'écart : ils se trouvent en moins de 10 s, sans code.
- [ ] Les deux touchent **en même temps** : ils se trouvent quand même (moins de 15 s).
- [ ] Fin du duel : « +30 points de ligue » chez le gagnant, « +8 » chez le perdant ; pas de bouton Revanche, mais « Nouveau duel classé ».
- [ ] Écran Duel → Classement : les deux joueurs y sont, avec leurs points et leur division.
- [ ] Un seul téléphone cherche : au bout d'environ 8 s, le duel contre le fantôme de l'autre joueur démarre tout seul (après un premier duel classé perdu par cet autre joueur).
- [ ] Duel contre le fantôme : pastille « FANTÔME » sur sa bande, il bouge en haut de l'écran, il lâche, le résultat s'affiche avec « +10 points de ligue ».
- [ ] Annuler pendant la recherche, puis relancer : ça repart normalement.
- [ ] Un duel entre amis (par code) ne donne **aucun** point de ligue.

**Amis**
- [ ] A ajoute B avec son code : B voit la fenêtre « A veut t'ajouter en ami » avec Accepter / Refuser ; après Accepter, chacun voit l'autre dans ses amis, même sans score.
- [ ] Avant que B accepte, A voit B dans « Demandes envoyées » (avec Annuler), **pas** dans le classement Amis ; après l'acceptation, A reçoit « B a accepté ta demande d'ami ! » et B passe dans le classement.
- [ ] B refuse : A ne reçoit rien, la demande ne revient pas chez B.
- [ ] Toucher un joueur du classement mondial : son profil s'ouvre (tête, place, record), « Ajouter en ami » lui envoie une demande.

**Rappels et notifications de duel (1.5)**
- [ ] Après le premier coffre (ou une fois pour un joueur déjà installé) : « Un petit rappel ? » (avec les duels seulement si l'interrupteur était allumé) ; « Oui » ouvre la demande d'iOS, une seule fois.
- [ ] Réglages → Notifications → « Rappels » (« Rappels et duels » avec l'interrupteur) : le couper puis le rallumer ne rouvre pas de fenêtre en boucle.
- [ ] Si l'interrupteur « Notifications de duel » était allumé pour ce build (`docs/NOTIFICATIONS.md`) : B ferme le jeu, A le défie depuis la liste d'amis, B reçoit « A te défie en duel. Viens vite ! » ; la toucher ouvre le jeu sur l'invitation. Jeu ouvert chez B : pas de bandeau iOS, seulement l'invitation dans le jeu.

**Pubs et achats**
- [ ] Test Suite LevelPlay (7 + 7 touches sur la version) : toutes les régies sans point rouge.
- [ ] Une vidéo récompensée (coffre ou roue) donne bien la récompense.
- [ ] Coffre de fin de partie : le 1er coup le charge, les suivants font monter la rareté (étiquette sous le coffre), puis il s'ouvre ; un coffre légendaire donne une tête ; les chances sont lisibles en bas.
- [ ] Bannière (si le bloc est rempli dans `GameApp.AdIds`) : relancer l'appli, 1re partie sans bannière, 2e partie avec, en bas, sans toucher les pieds de Basile ; elle disparaît en pause, à la chute et sur l'écran de fin ; jamais en duel ; pas de pub imposée juste après cette partie.
- [ ] Restaurer mes achats.
- Achats faits dans TestFlight (gratuits, impossibles à effacer chez Apple, gardés par le jeu) : 7 touches sur la version dans les réglages, puis **Achats de test** > Effacer. Le téléphone redevient celui d'un joueur qui n'a rien acheté (offres Légendes, Sans pub, Pack de départ, pubs) ; « Restaurer mes achats » les redonne. Ce bouton n'existe pas dans la version de l'App Store.

**Sorties de l'appli (1.5, réglage iOS « Custom » : un iPhone sous iOS 17 ou plus, et un sous iOS 16 si possible)**
- [ ] En pleine partie : retour à l'écran d'accueil du téléphone, fermer le jeu dans le sélecteur d'applis, relancer : « Reprendre » remet la partie et le score.
- [ ] Battre son record, puis sur l'écran de fin : retour à l'accueil du téléphone, fermer le jeu, relancer : record et pièces sont gardés.
- [ ] La musique s'arrête dès qu'on quitte le jeu et revient au retour (pas de sons en rafale au retour d'un duel avec le Centre de contrôle).

**Nouveautés 1.7 (saison 1) : à faire en premier**
- [ ] Réglages : « Animations réduites » est **coupé** (sinon presque rien ne bouge, c'est voulu).
- [ ] Installer par-dessus la 1.6 : l'annonce plein écran de la saison, **une seule fois**, sans pièces offertes ; record divisé par 4 ; « sans pubs » et Basile doré gardés si tu les avais.
- [ ] Lancement : Basile arrive et ramasse sa planche **au-dessus des boutons**, le décor ne glisse pas.
- [ ] Accueil : fleurs qui se balancent, papillons, tuiles qui flottent, barre du bas animée. Fluide, pas de saccade.
- [ ] Mon Basile : changer 6 chapeaux de suite : **immédiat**, pas de rond d'attente, corps toujours entier. Essayer aussi un pantalon, des lunettes, une barbe, une emote.
- [ ] Toucher un objet trop cher : fenêtre avec la jauge de pièces, rien ne déborde.
- [ ] Saison : la liste défile bien, « Tout récupérer » montre les lots un par un. Toucher un lot Premium verrouillé : fenêtre du passe (le prix peut manquer tant que le produit n'est pas créé chez Apple).
- [ ] Partie : médaillon doré au bout de la jauge, « Record dans … ! » près du record. Si tu atteins 128 : la montgolfière décolle tout de suite.
- [ ] Défaite : Basile mouline des bras, tombe et reste à l'écran ; la planche reste au sol. « Revivre » remet tout en place.
- [ ] Roue : « Bonne chance ! » pendant le tour, le lot, puis le coffre s'il y en a un.
- [ ] Coffres : sur quelques coffres, un objet sort de temps en temps (plus seulement des pièces).
- [ ] Duel classé : garder un poids sans le lâcher : il tombe seul après 6 s, avec un décompte.
- [ ] Le téléphone ne chauffe pas et la batterie ne fond pas après 10 minutes de jeu.

**Nouveautés 1.6**
- [ ] Cadeau du jour : les 7 cases s'affichent (pièces, coffre, ticket, planche ; certains jours 7 : une tête Trésor). Le réclamer donne bien ce qui est écrit ; un jour « coffre + pièces » annonce les pièces après le coffre.
- [ ] Coffre : le bandeau « Chances » en bas a 4 pastilles (Commun 56 %, Rare 28 %, Épique 10 %, Légendaire 6 %) ; à chaque tap, la pastille de la rareté atteinte s'allume ; le bandeau disparaît à l'ouverture.
- [ ] Récompense de ligue (lundi, ou en revenant dans l'appli) : elle ne s'ouvre jamais par-dessus un coffre, un cadeau ou une tête gagnée ; elle arrive après leur fermeture.
- [ ] Boutique : raccourcis « Têtes · Planches · Pièces » en haut ; section Luxe (têtes et planches à 10 000 pièces et plus) ; les têtes Trésor n'ont pas de prix (« à gagner »).
- [ ] Collection : carte « Ta planche » en haut, son bouton « Planches » mène aux planches de la boutique.
- [ ] Événement de la semaine : avec un gros record, l'objectif est plus grand qu'avant (record 15 000 → environ 110 000 points).
- [ ] Classement : toucher un joueur depuis l'onglet Jour affiche « Place du jour » et « Score du jour » ; depuis Monde, « Place mondiale ».
- [ ] Bannière : dès la 1re partie après le lancement (si elle a eu le temps de charger), en bas, sans toucher les pieds de Basile ; jamais en duel.
- [ ] Nouveau joueur (supprimer l'appli et la réinstaller, ou « Achats de test » puis effacer les données) : la 1re partie démarre toute seule, sans écran de bienvenue ni pseudo ; les premiers poids sont 2, 2, 4… et fusionnent tout de suite ; pas de bannière pendant cette partie ; l'âge est demandé après ; le pseudo après la 3e partie.
- [ ] Réglages → Statistiques anonymes : l'interrupteur se coupe et se rallume.
- [ ] Le lendemain (ou après 2 parties), `python Tools/stats_report.py 3` montre des chiffres (installation, parties) : le module redéployé reçoit bien les compteurs.

**Duel en écran partagé (1.7 ; deux iPhone, dont un avec encoche ou Dynamic Island)**
- [ ] Pendant le duel, l'autre joueur est en haut : son décor descend jusque sous l'encoche, sa carte, sa jauge et « EN DIRECT » ne passent jamais sous l'encoche ; sa planche, ses poids et le poids qu'il tient bougent en même temps que chez lui.
- [ ] Départ : « MÊMES POIDS | 3 MINUTES », « VS » au chrono, la règle entre mon poids tenu et le « 3 », puis 3, 2, 1, Partez !
- [ ] En partie : la barre dit « TU MÈNES +… » en vert quand je suis devant, « TU ES DERRIÈRE -… » en rouge sinon ; le chrono rougit et cliquette les 10 dernières secondes.
- [ ] Ma ligne : ma carte à gauche, le niveau au milieu, « Suivant » à droite, tous les trois alignés ; mon poids tenu juste dessous, jamais caché par l'interface.
- [ ] L'autre penche fort : sa jauge passe à « DANGER ! » en rouge, sa bande rougit, le ruban « … VA LÂCHER ! » apparaît.
- [ ] L'autre lâche : « K.O. ! » sous sa carte (sans la recouvrir), barre dorée « DERNIER POIDS | POSE-LE ! » et anneau qui se vide.
- [ ] Je lâche le premier : sa bande grandit (plus de la moitié de l'écran), ma moitié s'assombrit sous « Tu as lâché… » ; on le voit continuer jusqu'à la fin.
- [ ] Rafale annoncée : la pastille bleue en bas ne touche pas le bouton ✕ ; ✕ ouvre bien « Abandonner le duel ? ».
- [ ] iPhone tourné ou iPad : la bande reste en haut de la colonne de jeu, rien ne déborde.

**Finitions graphiques (1.5)**
- [ ] Accueil : roue crantée sans tache blanche ; lettres du logo au contour rond et régulier, aucune lettre mordue par sa voisine quand elles se balancent (regarder le A et le S de près, capture zoomée).
- [ ] Roue de la chance : l'ombre reste en bas pendant et après le tour ; pastilles rouges (menu, Têtes) avec un liseré blanc bien rond.

Si une case ne passe pas : on ne soumet pas, on envoie une capture à Claude.

### Mise à jour obligatoire (2.0)
- Réglages, tout en bas : sous « Version 2.0 » la ligne « Sur l'App Store : 1.5 » (ou la version en ligne) doit
  apparaître quelques secondes après le lancement. C'est la preuve que le téléphone lit bien la version de l'App Store.
  Si elle n'apparaît pas avec du réseau, ne pas envoyer : la mise à jour obligatoire ne marcherait pas.
- Toucher 5 fois « Version 2.0 » (TestFlight seulement) : l'écran « Mise à jour disponible » s'ouvre. « Mettre à jour »
  ouvre la page de Bascule dans l'App Store ; revenir dans le jeu : l'écran est toujours là ; « Continuer sans mettre à
  jour » le ferme.
- Ce que ça donne chez les joueurs : ceux qui ont la 1.5 voient seulement la fenêtre « Nouvelle version » avec « Plus
  tard » (leur version ne sait pas faire plus). À partir de la 2.0, toute version suivante est obligatoire : l'écran
  arrive à l'ouverture ou au retour dans l'appli, quelques heures au plus après la mise en ligne (le temps que les
  serveurs d'Apple annoncent la nouvelle version).

## 3. Après l'envoi

- [ ] Version publiée **manuellement** (pas automatiquement), le soir de la vidéo.
- [ ] Le lendemain : relancer la partie « Serveurs Unity » du script et regarder le classement dans le jeu.
