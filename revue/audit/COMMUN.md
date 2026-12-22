# Audit de Bascule : consignes communes

Bascule est un jeu mobile Unity 6 (portrait, iOS/Android, français, public jeune : beaucoup de moins de 15 ans). Dépôt : /home/user/bacule (lis CLAUDE.md, README.md, docs/DECISIONS.md et les docs utiles à ton thème). Règles en C# pur dans Assets/Bascule/Scripts/Core, jeu dans Assets/Bascule/Scripts/Runtime (tout est construit par le code, pas de scène ni de prefab), réglages dans Assets/Bascule/Resources/bascule_tuning.json, aperçus d'écrans dans docs/apercu (images PNG que tu peux regarder avec Read).

Le propriétaire veut que le jeu devienne « une masterclass » : agréable à jouer, à regarder, à partager entre amis, viral, riche en contenu, tout fonctionnel, des mécanismes intéressants, des détails soignés, de bonnes performances.

TON RÔLE : audit en LECTURE SEULE. Ne modifie AUCUN fichier de /home/user/bacule, ne lance ni build ni test dans ce dossier (d'autres équipes y travaillent), ne touche pas à git. Tu peux écrire des fichiers temporaires dans /tmp/claude-0/s/367082239100/scratchpad/audit/tmp_<ton thème>/.

MÉTHODE : lis vraiment le code (pas seulement les noms de fichiers), suis les parcours de bout en bout, cite fichier:ligne. Chaque constat doit être vérifié dans le code : pas d'hypothèse présentée comme un fait. Si tu n'as pas pu vérifier, dis-le. Cherche les vrais problèmes et les vraies opportunités, pas une liste générique de bonnes pratiques.

LIMITES À RESPECTER dans tes propositions : rien qui donne un avantage en partie contre de l'argent ; les pièces n'achètent que du style ; pas de passe payant ; pas de chat libre (réactions prédéfinies seulement) ; pas de ciblage publicitaire des mineurs ; pas de forte pression (FOMO) sur des enfants ; chances des coffres affichées et vraies ; peau, forme du visage et nez toujours gratuits ; textes via Loc.Get ; ne jamais renuméroter les catalogues sauvegardés ; pas de ressemblance avec une marque ou un jeu existant précis.

LIVRABLE : écris ton rapport en français dans /tmp/claude-0/s/367082239100/scratchpad/audit/<ton thème>.md :
1. Ce qui est déjà bon (court).
2. Constats classés par priorité (P0 bloquant / P1 fort impact / P2 finition). Pour chacun : titre, preuve (fichier:ligne, extrait court), effet pour le joueur, correction proposée concrète (quels fichiers, quoi changer), effort (S < 1 h, M quelques heures, L > 1 jour), risque.
3. Les 10 actions que tu ferais en premier, dans l'ordre, avec le rapport impact/effort.
Ta réponse finale : le chemin du rapport et un résumé des 10 actions (15 lignes maximum).
