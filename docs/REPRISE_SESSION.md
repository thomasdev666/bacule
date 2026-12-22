# Reprise du travail dans une session sur le PC (avec Unity)

Note de passage pour Claude Code lancé **sur l'ordinateur de Thomas** (appli Claude de bureau, dossier `Documents\bacule`).
La session d'avant tournait dans le cloud : elle ne pouvait ni ouvrir Unity ni voir le jeu tourner.

## Travail à deux sessions
La session cloud continue d'écrire le code. Le rôle de la session du PC est décrit dans `docs/essais/README.md` :
faire les essais de `docs/essais/DEMANDES.md` dans Unity et pousser `docs/essais/RESULTATS.md`.

## Où en est le code
- Branche de travail : `v1.1-poids-pubs-achats` (tout est poussé). Lire `CLAUDE.md` d'abord.
- Projet Unity : `%USERPROFILE%\Downloads\Bascule_V20.5\Bascule` (Unity 6000.0, version corrigée 58f2 ou plus récente).
  Le dépôt se recopie dedans, Unity fermé :
  - `robocopy "%USERPROFILE%\Documents\bacule\Assets" "%USERPROFILE%\Downloads\Bascule_V20.5\Bascule\Assets" /E`
  - `robocopy "%USERPROFILE%\Documents\bacule\Assets\Bascule\Resources" "%USERPROFILE%\Downloads\Bascule_V20.5\Bascule\Assets\Bascule\Resources" /MIR /XF *.meta`
- Export iOS : `Documents\bacule-ios`, dépôt git `Documents\bacule-ios-git` (ne pousser que si Thomas le demande).

## Saison 1 : ce qui est en place, jamais vu tourner par Claude
Mon Basile (avatar à pièces, emotes), passe de saison à deux voies (produit `bascule.pass.s1`, 2,99 €), économie
rééquilibrée, coffres et machine à surprises, accueil au nouveau style, duel en direct (sablier de pose),
montgolfière du 128, chute de dessin animé, prairie vivante (fleurs, papillons), fenêtres `PassOfferScreen` et
`LootScreen` (`UI/PassScreens.cs`).

## À vérifier en premier dans Unity (retours de Thomas pas encore confirmés)
1. Lancement : Basile visible dès son entrée, le décor ne glisse plus (GameSession.Update, `SnapLift`).
2. Mon Basile : changer de chapeau doit être immédiat (préchauffage `AvatarScreen.Prewarm`, files de `ArtCache`).
3. Roue de la chance : Thomas dit que « l'animation ne marche pas » ; cause non trouvée, à observer.
4. Accueil : dosage des animations du bas (tuiles, barre de niveau, barre de navigation, fleurs).
5. Passe : fenêtre d'achat, « Tout récupérer » (lots un par un), contraste de PREMIUM, fond animé.
6. Défaite : bras de Basile pendant la chute, planche ; montgolfière qui décolle tout de suite.
7. Cadeau du jour 7, bouton de la roue, message sous la barre du haut, pastille « Direct ».

## Règles à garder
- Répondre en français, simplement : Thomas n'est pas développeur.
- Ne rien publier, dépenser ou modifier sur un compte sans son accord.
- Rien de payant qui change le score ; chances des coffres affichées et vraies ; public jeune.
- Après un changement de dessin : ArtPack + `ArtCache.ArtVersion` ; tests `Tests/Bascule.Core.Tests` et `Tests/Bascule.Duel.Tests`.

## À faire par Thomas avant de publier
Créer le produit `bascule.pass.s1`, mettre en ligne `docs/site/bascule`, redéployer le module `BasculePush`.
