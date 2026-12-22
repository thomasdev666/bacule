# Pages du jeu pour orpheex.fr

Mettre ces trois fichiers sur le site, dans un dossier `bascule` :

- `https://orpheex.fr/bascule/` → `index.html` (aide et contact : c'est l'« URL d'assistance » demandée par les stores)
- `https://orpheex.fr/bascule/confidentialite` → `confidentialite.html` (l'« URL de politique de confidentialité ») ; si le site n'enlève pas l'extension, utiliser `https://orpheex.fr/bascule/confidentialite.html` et changer `GameApp.PrivacyUrl`.
- `style.css`
- `https://orpheex.fr/bascule/duel.html` → `duel.html` (page du lien d'invitation au duel : `…/duel.html?c=CODE`). Elle ouvre le jeu (`bascule://duel/CODE`), sinon l'App Store, et garde le code à copier. L'adresse est dans `Core/Duel.cs` (`DuelRules.InviteUrl`) : la changer là aussi si le dossier change.

Avant de publier, remplir les passages surlignés en jaune (adresse e-mail, forme juridique, adresse, SIREN, date, durée de conservation). Ce texte est un modèle sérieux mais pas un avis juridique : le faire relire si possible.

## Page d'arrivée (liens de partage)

`index.html` est la page où mènent tous les partages du jeu (`orpheex.fr/bascule`) : logo, image, bouton de store, puis l'aide. Mettre aussi en ligne `partage.jpg` (image de l'aperçu du lien dans WhatsApp, iMessage…) et `icone.png`.

Le jour où le jeu est **public** sur Google Play : passer `PLAY_READY` à `true` dans `index.html` **et** dans `duel.html`. Avant, un visiteur Android voit « Bascule arrive bientôt sur Android » au lieu d'un lien cassé.
