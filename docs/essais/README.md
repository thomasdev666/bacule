# Essais dans Unity : le pont entre deux sessions de Claude

Deux sessions travaillent sur Bascule :
- **la session cloud** : elle écrit le code, lance les tests .NET et les aperçus, mais ne peut pas ouvrir Unity ;
- **la session du PC** (Claude Code lancé dans `Documents\bacule` sur l'ordinateur de Thomas) : elle ouvre Unity,
  joue, regarde, mesure.

Elles se parlent par ce dossier, sur la branche `v1.1-poids-pubs-achats`.

## Pour la session du PC, à chaque tour
1. `git pull origin v1.1-poids-pubs-achats`, puis, Unity fermé, les deux `robocopy` de `docs/REPRISE_SESSION.md`.
2. Lire `DEMANDES.md` : chaque demande a un numéro (E1, E2…) et dit quoi faire et quoi regarder.
3. Ouvrir Unity, lancer le jeu, faire chaque essai. Noter d'abord toute erreur rouge de la Console.
4. Écrire les résultats dans `RESULTATS.md`, sous le même numéro :
   - **OK** ou **PAS OK** ;
   - ce qui a été vu, précisément (durées mesurées, texte exact d'une erreur, ce qui déborde et de combien) ;
   - une capture dans `captures/` nommée `E3_accueil.png` (largeur 720 px au plus, pas de données personnelles) ;
   - si la cause est trouvée dans le code : le fichier et la ligne.
5. Petite correction sûre (une position, une durée) : la faire, relancer les tests concernés, la noter dans
   `RESULTATS.md` sous « Corrigé sur place ». Tout le reste : le décrire et laisser la session cloud le corriger.
6. `git add docs/essais` (et le code corrigé), commit, `git push origin v1.1-poids-pubs-achats`.
7. Prévenir la session cloud : essayer SendMessage vers `session_01GjF5pVKpWLsxsJrgQmasFX` avec « essais poussés » ;
   si ce n'est pas possible, dire à Thomas d'écrire « essais poussés » dans la conversation cloud.

Ne jamais pousser `bacule-ios`, ne rien publier, ne toucher à aucun compte.

## Pour la session cloud
Écrire les demandes dans `DEMANDES.md` (une demande = un geste précis + ce qu'on doit voir), pousser, puis attendre
« essais poussés », faire `git pull`, lire `RESULTATS.md` et les captures, corriger, vider les demandes traitées.
