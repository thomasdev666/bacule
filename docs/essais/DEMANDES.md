# Demandes d'essai (session cloud → session du PC)

**E1 à E12 traitées le 22 décembre 2026 : voir RESULTATS.md.** Ces essais se rejouent avec `Tools/Autopilot/essais.txt`.

Version à tester : dernier commit de `v1.1-poids-pubs-achats`. Mode Portrait 1080 × 1920 dans la vue Game.

- **E1 Lancement.** Lancer le jeu. Basile doit être visible en entier dès son entrée à l'écran, au-dessus des boutons ;
  le décor ne doit pas monter ni grossir pendant qu'il ramasse la planche. Capture pendant l'arrivée et après.
- **E2 Accueil vivant.** Rester 20 s sur l'accueil : fleurs qui se balancent, deux papillons, tuiles qui flottent,
  écusson qui se balance, reflet sur la barre de niveau et sur JOUER, icônes de la barre du bas qui sursautent.
  Dire ce qui ne bouge pas et ce qui bouge trop.
- **E3 Chapeaux.** Mon Basile → Accessoires → Chapeau. Attendre 3 s, puis toucher 8 chapeaux de suite. Mesurer le
  délai entre le toucher et l'affichage (en images ou en ms) et dire si le rond d'attente apparaît. Refaire en
  touchant un chapeau tout de suite à l'ouverture de l'onglet.
- **E4 Roue.** Ouvrir la roue et la faire tourner. Décrire ce qui s'anime ou non (la roue tourne-t-elle, la fenêtre du
  lot apparaît-elle avec ses rayons, le bouton « Super ! » est-il dans la fenêtre). Capture de la fenêtre du lot.
- **E5 Passe de saison.** Ouvrir le parcours : fond animé, « PREMIUM » lisible, titre non chevauché. Toucher un lot
  Premium verrouillé : capture de la fenêtre d'achat (rien ne doit déborder). Si des lots attendent : « Tout
  récupérer », vérifier que les lots apparaissent un par un avec un son.
- **E6 Partie.** Jouer une partie : médaillon doré au bout de la jauge, « Record dans … ! » près du record, fusion
  jusqu'à 128 si possible (la montgolfière doit décoller presque tout de suite), puis perdre : décrire les bras de
  Basile et la planche pendant la chute. Captures de la chute.
- **E7 Divers.** Cadeau du jour (tuile du jour 7 : le titre ne touche pas le coffre), message affiché après une partie
  (sous la barre du haut de l'accueil, pas derrière), pastille « Direct » dans le coin de la case Duel, icône
  chronomètre sur la mission « Tiens … ».
- **E8 Console.** Lister toutes les erreurs et avertissements nouveaux de la Console (texte exact, première ligne de pile).
- **E9 Fenêtres de question (ConfirmScreen refaite).** Mon Basile : toucher un objet trop cher (« Il te manque … pièces »),
  un objet qu'on peut payer, un objet de coffre ; Réglages : « Supprimer mes données en ligne » (sans valider) et
  « Statistiques ». Pour chacune, capture. Vérifier : la fenêtre a la hauteur de son contenu (pas de grand vide, rien
  qui déborde ni ne touche les boutons), rayons qui tournent derrière le médaillon, image bien centrée dans le
  médaillon, jauge de pièces « 201 / 1 000 » lisible, texte long (Statistiques) qui tient.
- **E10 Coffre de la roue sous la partie.** Thomas a vu l'écran « Coffre de la roue ! » resté ouvert sous une partie en
  cours (score, pause et poids suivant par-dessus). Désormais, StartRun ferme les fenêtres restées ouvertes. Vérifier :
  gagner un coffre à la roue, l'ouvrir normalement ; puis chercher comment une partie a pu démarrer coffre ouvert
  (touche du clavier, bouton encore cliquable dessous, pilote automatique ?) et le noter.
- **E11 Saison, haut de la liste (à corriger sur place).** Défaut relevé par la session du PC : sans Premium, le haut des
  cartes passe sous les pastilles « GRATUIT / PREMIUM » avec un bord net. D'après le code (`SeasonScreen.Refresh`), la
  zone de la liste commence 10 px sous les pastilles et son masque a un fondu de 30 px (`Ui.Scroll`, `ScrollFade`) :
  regarder dans la hiérarchie ce qui échappe au masque ou au fondu (sous-canvas créés par `Pulse`/`Spin`, éclats,
  `RaysClip`), corriger pour que les cartes s'effacent en fondu sous les pastilles, capture avant/après.
- **E12 Roue.** Pendant que la roue tourne, la ligne du haut doit afficher « Bonne chance ! » (plus « Prochain tour
  gratuit dans 24 h ») ; après la fermeture du lot, le compte à rebours revient.
