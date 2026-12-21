export const meta = {
  name: 'corrections-mon-basile',
  description: 'Six ateliers corrigent en parallèle les défauts confirmés par la revue de Mon Basile, chacun dans sa propre copie du dépôt (worktree git)',
  phases: [
    { title: 'Corriger', detail: 'un atelier par thème : corrige, redessine, regarde, recommence' },
  ],
}

const WT = '/tmp/claude-0/s/367082239100/scratchpad/wt'
const R = '/tmp/claude-0/s/367082239100/scratchpad/revue'
const S = '/tmp/claude-0/s/367082239100/scratchpad/sheet/out_rev'

const commun = (g) => `Tu es l'atelier « ${g.titre} » d'un chantier de finition graphique sur Bascule, un jeu mobile Unity (public jeune, style cartoon). Tous les dessins du jeu sont produits par du code C# pur (dossier Assets/Bascule/Scripts/Core). Une revue artistique a relevé des défauts, puis un contrôleur les a confirmés. Tu corriges ceux de ton thème. Le propriétaire du jeu exige un niveau « premium » : « chaque élément propre, bien travaillé, soigné et adapté », « que tous les accessoires soient parfaits, que tout aille bien ensemble ».

TON ESPACE DE TRAVAIL
- Ta copie du dépôt : ${WT}/${g.key} (worktree git, branche revue/${g.key}). Travaille UNIQUEMENT dedans. Commence chaque commande par « cd ${WT}/${g.key} && » (le répertoire courant ne se conserve pas entre deux commandes).
- Ne touche JAMAIS à /home/user/bacule (copie principale) ni aux autres dossiers de ${WT} : cinq autres ateliers travaillent en même temps, chacun dans sa copie, et un intégrateur fusionnera les six branches.
- Un premier passage a été interrompu en cours de route : ta copie peut contenir des modifications non validées (git status, git diff) et ton dossier APRÈS des images déjà dessinées. Commence par les examiner : garde ce qui est bon, reprends ou annule le reste, et ne considère aucun défaut comme corrigé sans l'avoir vu.
- Ta liste de défauts : ${R}/corrections/${g.key}.json (champs : id, image, element, probleme, ou, correction, code, gravite_controle, note_controle, plus « remarques » en tête). Lis-la en entier d'abord.
- Les images AVANT citées par la liste : ${S}/<nom>.png. Les planches de la revue : ${R}/*.png (index : ${R}/index.json) et les écrans : ${R}/ecrans/.
- Tes images APRÈS : écris-les dans ${R}/apres/${g.key}/ (hors du dépôt).

FICHIERS DONT TU ES RESPONSABLE
${g.fichiers}
Les autres fichiers de dessin appartiennent aux autres ateliers : n'y touche qu'en cas de nécessité absolue, au plus petit, et signale-le dans ton compte rendu. Dans les fichiers partagés, ne modifie que les fonctions ou les « case » de ton thème, sans reformater ni déplacer le reste (les fusions doivent rester simples).

MÉTHODE, POUR CHAQUE DÉFAUT (obligatoire)
1. Ouvre l'image AVANT avec l'outil Read pour voir le défaut de tes yeux.
2. Lis le code du dessin et corrige-le.
3. Redessine avec l'outil du dépôt :
   cd ${WT}/${g.key} && dotnet build Tools/RevueDessins -c Release 2>&1 | grep -E " error |Build succeeded" | sort -u
   cd ${WT}/${g.key} && dotnet run --project Tools/RevueDessins -c Release --no-build -- ${R}/apres/${g.key}/img 256 <préfixe>
   Le 3e argument ne dessine que les images dont le nom commence par ce préfixe ; le 2e est la taille des portraits (256 ; mets 384 ou 512 dans un autre dossier pour regarder de près). Préfixes utiles pour toi : ${g.prefixes}
   Tu peux ajouter des images de contrôle dans Tools/RevueDessins/Program.cs (des « jobs ») : place-les juste à côté des jobs de ton thème, pas à la fin du fichier.
   Planches étiquetées : cd ${WT}/${g.key} && python3 Tools/RevueDessins/planches.py ${R}/apres/${g.key}/img ${R}/apres/${g.key}/planches [thème]
4. Ouvre l'image APRÈS avec Read et juge honnêtement, comme un directeur artistique exigeant : est-ce net, beau, en volume, cohérent avec les meilleures pièces voisines ? Si non, recommence. Ne déclare jamais un défaut « corrigé » sans avoir regardé l'image après correction. Si une correction proposée par le relecteur donne un moins bon résultat qu'une autre idée, suis ton œil, pas la proposition.
5. À la fin, redessine tout ton thème et les combinaisons concernées, regarde les planches entières et corrige les régressions (une pièce voisine abîmée par ton changement compte comme un défaut).

STYLE À TENIR
Cartoon : gros contour sombre d'épaisseur régulière, aplats avec ombres douces et reflets nets, volumes lisibles à petite taille (la tête fait environ 300 pixels sur le podium et 150 dans une carte de boutique). Une pièce épouse la rondeur de la tête ou du corps, ne flotte jamais, ne laisse jamais dépasser ce qu'elle couvre, et se comprend seule dans son icône. Évite les détails plus fins qu'un pixel à la taille du jeu. Ne dessine rien qui ressemble à une marque connue ou à un personnage existant précis.

RÈGLES DU CODE
- Core est du C# pur (aucune référence à UnityEngine), C# 9 maximum. Commentaires en français.
- Ne renumérote et ne réordonne AUCUNE énumération ni liste de catalogue (HairStyle, Accessory, Top, AvatarCatalog…) : les valeurs sont sauvegardées chez les joueurs. N'ajoute pas de pièce au catalogue et ne change aucun prix.
- Les dessins tournent sur plusieurs fils : aucun état statique qui ne soit pas [ThreadStatic].
- La tête est dessinée en calques mis en cache séparément : fond (headback), visage (face_<expression>_<look.Key> : peau du visage, yeux, bouche), cheveux (headfront), sourcils (brow), objets (headacc : barbe, lunettes, chapeau). Chaque calque ne doit dépendre que de ce que contient sa clé (voir AvatarCatalog.ToHead dans Core/Avatar.cs : LayerId, HairId, AccId, look.Key, look.BrowKey). Si ta correction fait dépendre un calque d'une donnée de plus, ajoute cette donnée à la clé correspondante dans ToHead et dis-le dans ton compte rendu.
- Ne lance PAS Tools/ArtPack, ne modifie pas Assets/Bascule/Resources/ArtPack ni ArtCache.ArtVersion : l'intégrateur le fera une seule fois, après la fusion. Si tu ajoutes une image au jeu, déclare-la dans Core/ArtCatalog.cs et dis-le.
- Textes visibles : toujours via Loc.Get (FR et EN dans Core/Loc.cs).

${g.consignes}

POUR FINIR
1. cd ${WT}/${g.key} && dotnet build Tools/CompileCheck 2>&1 | grep -E " error |Build succeeded" | sort -u   (doit réussir : il compile Core et le code Unity)
2. cd ${WT}/${g.key} && dotnet build Tools/RevueDessins -c Release 2>&1 | grep -E " error |Build succeeded" | sort -u
3. cd ${WT}/${g.key} && git add -A && git commit -q -m "<résumé en français de tes corrections>"   (pas de push ; aucune image de contrôle dans le dépôt ; ne mentionne aucun nom de modèle d'IA dans le message ni dans le code)
4. Rends ton compte rendu : pour CHAQUE défaut de ta liste, son id, le statut (corrige, partiel ou non_corrige), ce que tu as changé en une ou deux phrases et le chemin de l'image APRÈS qui le montre ; la liste des fichiers modifiés ; le hash du commit ; et tout ce que l'intégrateur doit savoir (clés de cache modifiées, nouvelles images, code Unity touché, effets possibles sur les autres ateliers, ce qui reste imparfait). Sois exact : « partiel » ou « non corrigé » vaut mieux qu'un « corrigé » faux.`

const GROUPES = [
  { key: 'chapeaux', titre: 'Chapeaux et accessoires de tête',
    fichiers: `- Core/HatArt.cs (en entier).
- Core/Art.cs : seulement les « case Accessory.* » des chapeaux et accessoires de tête dans Back() et Front() (astronaute, casque audio, couronne, trèfle, licorne, chapeau de fête, auréole, oreilles, cornes, antennes…), et la coupe des cheveux sous un chapeau (HairCut, img.Erase).
- Core/ItemArt.cs : seulement AccessoryOnly() pour les icônes de l'onglet Chapeau (pièces en deux morceaux, astronaute, trèfle…).`,
    prefixes: `W (chaque chapeau porté sur 3 têtes : a cheveux courts, b cheveux longs, c crâne rasé), H (chapeaux sur d'autres coiffures), 9chapeau_, 9teinte_ (chapeaux teints), I05 (icônes des chapeaux, 192 px), X (72 combinaisons chapeau + coiffure + lunettes + barbe). Thèmes de planches : chapeaux, combinaisons.`,
    consignes: `CONSIGNES PROPRES À TON ATELIER
- Un autre atelier (« cheveux ») redessine les coiffures elles-mêmes (calotte commune Cap(), mèche, crête, etc.) : ne change pas la forme des coiffures. Toi, tu règles la façon dont un chapeau coupe, cache et écrase les cheveux, pour n'importe quelle coiffure : fais en sorte que ta coupe reste juste si le volume des cheveux change un peu (cheveux plus hauts ou plus larges de 0,1 r).
- Cache-œil du chapeau Pirate : ne le dessine pas quand une paire de lunettes est portée (la clé AccId contient déjà les lunettes).
- Casque d'astronaute : rien ne doit sortir de la bulle, le visage ne doit pas être délavé, et l'icône doit se comprendre seule.
- Pense aux trois têtes (cheveux courts, longs, crâne rasé) pour chaque chapeau, et aux coiffures volumineuses (Afro, Curly, SpaceBuns, Ponytail).`,
  },
  { key: 'cheveux', titre: 'Coiffures',
    fichiers: `- Core/Art.cs : seulement les coiffures (les « case HairStyle.* » de Front() et de Back(), la calotte commune Cap(), les mèches).
- Core/FaceArt.cs : seulement HairBackExtra et HairFrontExtra.
- Core/ItemArt.cs : seulement HairOnly() et l'icône des coiffures (case AvatarTab.Hair).
- Core/ArtCatalog.cs : seulement TabHair (l'icône de l'onglet Cheveux).`,
    prefixes: `0coiffure_ (chaque coiffure portée), T_ (coiffure seule, sans visage), I01 (icônes des coiffures), 4sourcils_ (les sourcils doivent rester lisibles), xexpr_ (12 expressions), W et H (chapeaux portés sur des cheveux : non-régression), X (combinaisons). Thèmes de planches : cheveux_barbes, visage, chapeaux, combinaisons.`,
    consignes: `CONSIGNES PROPRES À TON ATELIER
- Le reproche numéro un du propriétaire : des coiffures « plates », des « bandeaux » ou des « bérets » qui aplatissent la tête. Chaque coiffure doit avoir une silhouette propre à elle, du volume, une raie ou des mèches dessinées, une ligne de front nette et des pattes devant les oreilles quand c'est naturel.
- Les sourcils sont un calque posé PAR-DESSUS les cheveux : la ligne de front doit laisser une bande de peau au-dessus des sourcils (sauf vraies franges, où il faut que les sourcils restent lisibles ou soient franchement couverts de façon propre).
- Ces coiffures servent aussi aux 80 anciennes têtes du jeu (HeadCatalog) : elles changeront avec, c'est voulu, mais rien ne doit casser.
- Un autre atelier (« chapeaux ») règle la coupe des cheveux sous les chapeaux. Les chapeaux supposent des cheveux d'environ 1,04 r de demi-largeur et d'un sommet vers 1,3 à 1,39 r au-dessus du centre de la tête : si tu changes nettement ce volume pour une coiffure, redessine W et X, regarde, et signale-le dans ton compte rendu. Ne modifie pas HatArt.cs.
- La crête (Mohawk) doit partir du haut du crâne, avec les côtés rasés.
- Icône de l'onglet Cheveux (TabHair) : une coiffure qui se comprend seule, sans trou ni croissant blanc, sans visage (le propriétaire a trouvé confus d'y voir une deuxième tête).`,
  },
  { key: 'barbes_visage', titre: 'Barbes, moustaches et visage',
    fichiers: `- Core/BeardArt.cs (en entier).
- Core/FaceArt.cs : seulement FaceOutline (forme du visage) et, si nécessaire, le dessin des bouches et des nez.
- Core/Art.cs : seulement les appels Drop(…) des gouttes de sueur dans les expressions.
- Core/ItemArt.cs : seulement les icônes des onglets Visage, Yeux, Sourcils, Nez, Bouche et Barbe (Medallion, CloseUp et leurs « case »).`,
    prefixes: `6barbe_ et 6barbf_ (chaque barbe sur deux têtes), 5bouche_ et 5bouchf_ (bouches), 1forme_ (formes de visage), 2nez_, 3yeux_, xexpr_ (12 expressions), I08 à I13 (icônes : visage, yeux, sourcils, nez, bouche, barbe), X (combinaisons). Thèmes de planches : cheveux_barbes, visage, combinaisons.`,
    consignes: `CONSIGNES PROPRES À TON ATELIER
- Le propriétaire : « Les barbes, je veux pas juste que ça soit un trait, je veux que ça soit vraiment réaliste, que ça soit beau. »
- La moustache doit tenir entre le nez et la lèvre et laisser le sourire (les dents) visible. La bouche est dans le calque du visage et la barbe dans le calque des objets, posé par-dessus : la moustache doit rester juste pour TOUTES les formes de bouche (MouthShape) et toutes les expressions (la bouche bouge et s'ouvre). Ajoute des images de contrôle qui croisent chaque moustache avec plusieurs bouches et expressions, et regarde-les.
- Un autre atelier (« lunettes ») travaille dans FaceArt.cs sur DrawAccessoryExtra et DrawMark, et dans ItemArt.cs sur les icônes des lunettes et des détails : n'y touche pas.
- Les gouttes de sueur doivent se voir entières, quelle que soit la coiffure (elles sont dans le calque du visage, sous les cheveux : place-les là où aucune coiffure ne les couvre, ou hors de la tête).`,
  },
  { key: 'lunettes', titre: 'Lunettes et détails du visage',
    fichiers: `- Core/EyewearArt.cs (en entier).
- Core/FaceArt.cs : seulement DrawAccessoryExtra (cache-œil, monocle, masque de ski, visière…) et DrawMark (pansement, nez rouge, peintures…).
- Core/Art.cs : seulement les « case » de lunettes et de détails restés là (par exemple Accessory.StarGlasses).
- Core/ItemArt.cs : seulement les icônes des onglets Lunettes et Détails (AccessoryOnly pour les lunettes, Medallion pour les détails).`,
    prefixes: `7lunettes_ (chaque paire portée), 8detail_ (chaque détail porté), 3yeux_ et 3yeuy_ (formes d'yeux), xexpr_ (expressions), I14 (icônes des lunettes), I15 (icônes des détails), X (combinaisons). Thèmes de planches : lunettes_details, combinaisons.`,
    consignes: `CONSIGNES PROPRES À TON ATELIER
- Les yeux sont dans le calque du visage, mis en cache sans connaître les lunettes : ne fais pas dépendre ce calque des lunettes. Un verre opaque doit donc être réellement opaque et assez grand pour couvrir l'œil en entier, pour TOUTES les formes d'yeux (EyeShape, dont Big et Sparkle, plus hauts) et toutes les expressions (yeux écarquillés de Surprised). Ajoute des images de contrôle qui croisent chaque paire opaque avec chaque forme d'yeux et quelques expressions, et regarde-les.
- Toute paire a des branches qui rejoignent les oreilles (ou disparaissent proprement sous les cheveux), un pont posé sur le nez, et le même soin que les lunettes rondes et carrées, qui sont réussies.
- Sangles (cache-œil, masque de ski) : elles suivent l'arrondi de la tête et ne finissent jamais dans le vide.
- Monocle : une vraie chaînette, dans la silhouette de la tête, et une icône centrée dans son carré (192 px, marge d'environ 12 %).
- Icônes des détails (médaillons) : le détail entier, bien visible, sans bord crénelé.
- Un autre atelier (« barbes_visage ») travaille dans FaceArt.cs sur FaceOutline et dans ItemArt.cs sur les icônes Visage, Yeux, Sourcils, Nez, Bouche, Barbe ; un autre (« chapeaux ») sur le chapeau Pirate et son cache-œil intégré : n'y touche pas.`,
  },
  { key: 'tenues', titre: 'Vêtements, chaussures et poses',
    fichiers: `- Core/OutfitArt.cs, Core/MascotArt.cs, Core/FigureArt.cs (en entier).
- Core/ItemArt.cs : seulement TopOnly, BottomOnly, ShoesOnly et les icônes d'emote.
- Runtime/UI/HeadRevealScreen.cs (classe MascotFigure : Basile hors partie, dans une pose) et Runtime/Game/MascotView.cs / Runtime/Game/ArtCache.cs, seulement si une nouvelle pièce du corps le demande.`,
    prefixes: `V_top_ (chaque haut porté, Basile debout), V_bas_ (chaque bas en 3 couleurs), V_chaussure_ (chaque chaussure avec 3 bas), V_emote_ (chaque pose), Z_short_ (zoom sur les jambes en short), G_pose_ (poses de jeu, jambes pliées, pour chaque bas), I02 (icônes des hauts), I03 (bas), I04 (chaussures). Thème de planches : tenues.`,
    consignes: `CONSIGNES PROPRES À TON ATELIER
- Le corps est « d'un seul tenant » : chaque membre est dessiné sans trait, et son trait est une seconde image (suffixe _line) posée sous tout le groupe ; les bandes et coutures qui passent une articulation sont une troisième image (suffixe _trim). Lis MascotArtist.BuildGame, NatPart, LegPart et SideLine avant de toucher aux jambes. Vérifie TOUJOURS aussi les poses de jeu (G_pose_ : jambes pliées), pas seulement Basile debout.
- En partie, les mains serrent une planche : garde le poing (« hand ») tel quel pour le jeu. Pour les emotes « Coucou » et « Bof », une main ouverte est attendue : si tu ajoutes une pièce (par exemple « handOpen »), elle doit sortir de BuildGame avec son trait, être dessinée à l'avance comme les autres pièces du corps (regarde comment ArtCatalog et ArtCache traitent « hand » et LinedParts), et servir aux DEUX endroits qui posent les poses : Core/FigureArt.cs (Standing : icônes et aperçus) et Runtime/UI/HeadRevealScreen.cs (MascotFigure : le jeu). Ces deux codes doivent donner la même pose.
- Ne change pas les constantes du squelette (MascotRig) : elles sont recopiées dans des outils Python.
- Les ordres de calques des jambes (LongLegs) existent à trois endroits : FigureArt.Standing, MascotView, MascotFigure. Si tu en changes un, change les trois.
- Icônes : une robe se montre entière ; un vêtement se reconnaît à son nom (étoile du Blouson étoile, pois de la Robe à pois).`,
  },
  { key: 'ecrans', titre: 'Écrans de Mon Basile',
    fichiers: `- Runtime/UI/AvatarScreen.cs (en entier).
- Tools/screens_preview_basile.py (la maquette, qui doit reprendre exactement les positions du code).
- Core/Loc.cs pour un nouveau texte (FR et EN) ; Core/Avatar.cs seulement pour raccourcir un NOM de pièce (NameFr / NameEn), rien d'autre.
- Runtime/UI/MetaScreens.cs (MetaUi.Bar) seulement si nécessaire, en vérifiant ses autres usages.`,
    prefixes: `(pour toi, l'outil principal est la maquette des écrans, voir plus bas) I14 pour l'icône du monocle si besoin.`,
    consignes: `CONSIGNES PROPRES À TON ATELIER
- Ta boucle de contrôle n'est pas RevueDessins mais la maquette des écrans, composée avec les vrais dessins du jeu :
   cd ${WT}/ecrans && dotnet run --project Tools/ArtPreview -c Release -- Exports/art basile   (refait Exports/art/basile : icônes, Basile debout, catalogue.json ; le reste d'Exports/art est déjà copié dans ta copie)
   cd ${WT}/ecrans && python3 Tools/screens_preview_basile.py Exports/art ${R}/apres/ecrans
  Le script doit finir par « 0 élément(s) trop serré(s) ». Regarde ensuite chaque écran avec Read (1080 × 1920 ; recadre avec Python/PIL pour voir un détail de près).
- La maquette et le code doivent rester synchronisés : toute position changée dans AvatarScreen.cs est changée à l'identique dans screens_preview_basile.py, et inversement. Si un défaut vient seulement de la maquette (faux gras, fondu du bas de la liste absent), corrige la maquette pour qu'elle montre ce que fait le jeu, et corrige aussi le jeu quand le défaut y existe.
- Interface du jeu : UI/Ui.cs (Ui.Label, Ui.Place(rt, ax, ay, x, y, w, h, px, py), taille de texte au moins Ui.MinFont, référence 1080 × 1920). Chaque texte reçoit FitText, qui réduit jusqu'à tenir : un nom doit tenir sur une ligne dans sa zone sans réduction (c'est ce que mesure « SERRÉ »). Un bouton dont le texte change ensuite doit être créé avec un libellé non vide. Animations : UI/Juice.cs.
- Les dessins des icônes appartiennent aux autres ateliers (le monocle sera redessiné et recentré par l'atelier « lunettes », l'icône de l'onglet Cheveux par l'atelier « cheveux ») : toi, tu règles la place des icônes dans leurs cartes et leurs boutons, les marges, les textes, les états (porté, essayé, à acheter), la ligne des couleurs.
- Le défaut ecrans-10 a été réfuté : n'y touche pas.
- Vérifie aussi que le personnage reste entièrement visible, et que rien d'autre ne se touche après tes changements.`,
  },
]

const COMPTE_RENDU = {
  type: 'object',
  properties: {
    defauts: { type: 'array', items: { type: 'object', properties: {
      id: { type: 'string' }, statut: { type: 'string', enum: ['corrige', 'partiel', 'non_corrige'] },
      changement: { type: 'string' }, image_apres: { type: 'string' },
    }, required: ['id', 'statut', 'changement'] } },
    fichiers: { type: 'array', items: { type: 'string' } },
    commit: { type: 'string' },
    compile: { type: 'boolean' },
    a_savoir: { type: 'string' },
  },
  required: ['defauts', 'fichiers', 'commit', 'compile', 'a_savoir'],
}

const res = await parallel(GROUPES.map(g => () =>
  agent(commun(g), { label: `corriger:${g.key}`, phase: 'Corriger', schema: COMPTE_RENDU, model: 'claude-opus-5-6', effort: 'high' })
    .then(r => ({ atelier: g.key, ...r }), e => ({ atelier: g.key, erreur: e.message }))))
return res.filter(Boolean)
