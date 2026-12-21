# Nouvelle direction graphique (proposition)

Ce document décrit une proposition. Rien de ce qu'il contient n'est encore dans le jeu.
Maquettes : `docs/maquettes/da` (`planche.jpg` : les 4 écrans ; `avant_apres.jpg` : accueil et boutique avant / après).

```
python3 Tools/maquettes_da/scenes.py
python3 Tools/maquettes_da/build.py
node Tools/maquettes_da/shot.js
```

## Ce qui faisait « bas de gamme »

- Des aplats : panneaux crème et cases blanches sans lumière ni volume.
- Un gros contour presque noir autour de tout, textes compris.
- Des icônes blanches au trait pour tout, même pour ce qui a de la valeur (pièces, coffre).
- Une seule taille de titre et peu de hiérarchie : tout a le même poids.
- Chaque écran a son fond et sa mise en page : rien ne relie les écrans entre eux.

## Les règles de la nouvelle direction

1. **Une lumière qui vient d'en haut, partout.** Chaque élément a un reflet clair en haut, une tranche plus foncée en bas
   et une ombre douce dessous. Les boutons ont une vraie épaisseur.
2. **Plus de noir.** Les contours sont en bleu nuit (`#14104A`) ou dans une teinte plus foncée de l'élément
   (vert foncé autour du bouton vert, brun autour de l'or).
3. **Un fond qui a de la profondeur** : bleu profond, halo de projecteur derrière le sujet, trame discrète, vignette.
   L'accueil garde le monde du jeu, avec un voile en haut et en bas pour que l'interface se lise.
4. **De vrais dessins pour ce qui a de la valeur** : la pièce d'or, le coffre, les écussons, Basile lui-même.
   Les icônes au trait restent pour les actions (retour, partager, hasard).
5. **La rareté se lit de deux façons** : la couleur de la carte (gris-bleu, bleu, violet, or) et son nom écrit
   quand l'objet est mis en avant. La couleur seule ne suffit pas pour tout le monde.
6. **Une hiérarchie nette** : un seul bouton vert par écran (l'action principale), l'or pour la valeur
   (pièces, légendaire, offre), le bleu nuit pour tout le reste.
7. **Une barre du bas commune** : Boutique, Mon Basile, Accueil, Duel, Classement. L'onglet ouvert monte et s'éclaire.
   On sait toujours où l'on est, et le bouton JOUER est sous le pouce.
8. **Deux polices** : Lilita One pour les titres, les boutons et les nombres ; Fredoka pour les textes secondaires.
   Les deux sont libres (OFL).

## Les briques (toutes réutilisées d'un écran à l'autre)

| Brique | Où | Dans `build.py` |
|---|---|---|
| Bouton en relief (vert, or, bleu, violet, rouge, nuit) | partout | `btn` |
| Panneau bleu et zone en creux | Mon Basile, boutique | `pan`, `well` |
| Compteur de pièces (la pièce déborde, « + » vert) | en-tête | `coins` |
| Carte d'objet par rareté, avec étiquette d'état | Mon Basile, boutique | `carte`, `etiquette` |
| Onglets accrochés au panneau | Mon Basile | `onglets` |
| Barre du bas | tous les écrans | `nav` |
| Ruban (promotion, rareté) | boutique, récompense | `ruban` |
| Podium et fond de scène | Mon Basile, récompense | `podium`, `fond_scene` |

Tout est fait de dégradés, de reflets et d'ombres simples : chaque brique peut devenir une image étirable (9-slice)
dessinée par `Core/UiArt.cs` et rangée dans l'ArtPack, comme les boutons actuels.

## Les écrans

1. **Accueil** : le monde du jeu, Basile au centre, le logo aux couleurs de la marque avec un double contour,
   les raccourcis en tuiles avec de vrais dessins, la saison au-dessus d'un seul gros bouton JOUER.
2. **Mon Basile** : Basile sur un podium éclairé, les onglets accrochés au panneau, les couleurs en billes brillantes,
   les cartes par rareté avec leur état (équipé, prix, défi, événement).
3. **Boutique** : une offre vedette avec un vrai visuel (Basile doré qui sort du cadre), la boutique du jour,
   « Sans publicité » et les pièces gratuites, puis les lots de pièces. Les offres et les prix sont ceux du jeu actuel.
4. **Nouvel objet** : la carte légendaire, les rayons dorés, Basile qui porte déjà l'objet, un bouton « Équiper ».

## Ce que la recherche a apporté

- La profondeur et une logique de lumière font la différence entre une interface plate et une interface soignée.
- La clarté passe avant la décoration : une action principale par écran, peu d'éléments, bien rangés.
- Dans une boutique : une offre vedette avec un visuel propre (pas une icône agrandie), puis une grille ;
  le compteur de pièces toujours visible ; les chances affichées pour tout tirage au sort.
- Dans un écran de personnalisation : le personnage prend le plus de place possible et les onglets
  sont visiblement reliés à ce qu'ils commandent.

## La suite

1. Valider la direction sur ces 4 écrans (ou la corriger).
2. Décliner les autres écrans : partie en cours, fin de partie, duel, classement, saison, réglages.
3. Décider du style des personnages (garder le dessin actuel ou le retravailler).
4. Dans le jeu : redessiner les briques dans `Core/UiArt.cs`, ajouter la police, refaire les écrans un par un,
   avec les aperçus et le contrôle « 0 élément trop serré ».
