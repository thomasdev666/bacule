# Statistiques anonymes (1.6)

But : savoir **où les joueurs décrochent** et **combien reviennent** (jour 1, jour 7, jour 30), pour améliorer le jeu et pouvoir montrer des chiffres sérieux à un éditeur (Voodoo, Homa…).

## Ce qui est compté

Le jeu ne garde et n'envoie que des **compteurs**, regroupés par jour. Aucun identifiant, pseudo ou appareil n'est gardé avec eux : le serveur additionne seulement des totaux. C'est de la **mesure d'audience anonyme** (exemptée de consentement par la CNIL quand elle ne sert qu'à l'éditeur, sans suivi) : elle compte donc aussi les moins de 15 ans. Le joueur peut quand même la couper : **Réglages → Statistiques anonymes**.

Deux sortes de totaux (`Core/StatsProtocol.cs`) :

| Sorte | Rangé par | Exemples |
|---|---|---|
| **Cohorte** (une fois par installation) | jour d'installation | installé, 1re partie lancée / quittée / finie, score et durée de la 1re partie (tranches), tutoriel fini, âge donné, 1er coffre, 3 / 5 / 10 / 25 parties finies, 1re boutique, 1er duel, 1re vidéo, 1er achat, rappels acceptés, **revenu au jour 1, 2, 3, 7, 14, 30** |
| **Jour** | jour d'activité | joueurs actifs, nouveaux, sessions, parties finies, parties quittées en cours, minutes de partie, vidéos, interstitielles, parties avec bannière, achats, écrans ouverts (boutique, têtes, classement, duel, missions, réglages), cadeaux, roue, coffres… |

Un ancien joueur (installé avant la 1.6) n'a pas de cohorte : seuls ses compteurs du jour sont comptés.

## Comment ça marche

1. Le journal d'événements du jeu (`Stats.Event`, déjà là depuis la 1.0) est traduit en compteurs par `Core/PlayStats.OnEvent`. Les compteurs attendent dans la sauvegarde (`Profile.stats.pending`).
2. Ils partent au lancement (une fois connecté), après chaque partie et en quittant l'appli : fonction **Stats** du module Cloud Code `BasculePush` (`Server/BasculePush/StatsService.cs`).
3. Le module vérifie tout (noms connus, dates plausibles, 500 au plus par compteur et par envoi) et ajoute aux totaux dans Cloud Save : élément personnalisé **privé** `bascule_stats` (seul le serveur le lit), une clé par sorte et par jour, répartie sur 8 parts pour que deux envois simultanés ne se bloquent pas.
4. Hors ligne ou module pas encore déployé : les compteurs restent dans le téléphone et repartent plus tard (les jours les plus anciens sont lâchés au-delà de 5,6 Ko). Un envoi réussi à moitié ne renvoie que ce qui manque : rien n'est compté deux fois.

## À faire une fois (Thomas)

1. **Redéployer le module** (il contient la nouvelle fonction) avec la clé du compte de service, comme pour les notifications :

   ```
   $env:UNITY_KEY_ID="..."; $env:UNITY_KEY_SECRET="..."; python Tools\deploy_push_module.py
   ```

   Rien d'autre à créer : l'élément `bascule_stats` apparaît tout seul au premier envoi.
2. Donner au compte de service le rôle **Cloud Save Viewer** (Unity Cloud → Administration → Service accounts → le compte → rôles du projet), pour lire le rapport.
3. Mettre la nouvelle page `docs/site/bascule/confidentialite.html` sur orpheex.fr, et dans App Store Connect → Confidentialité de l'app, la ligne « Interaction avec le produit » (`docs/APP_STORE.md`).

## Lire les chiffres

```
$env:UNITY_KEY_ID="..."; $env:UNITY_KEY_SECRET="..."; python Tools\stats_report.py 30
```

Le rapport affiche :
- **la rétention par jour d'installation** (J1, J2, J3, J7, J14, J30), avec le total et les objectifs d'un éditeur (J1 ≥ 35 %, J7 ≥ 12 %) ;
- **l'entonnoir du début de jeu** : sur 100 installations, combien lancent la 1re partie, la quittent en cours, la finissent, ouvrent le 1er coffre, font 3, 5, 10 parties… et la répartition du score et de la durée de la 1re partie ;
- **l'activité par jour** : joueurs actifs, sessions, parties et minutes par joueur, parties quittées, vidéos et interstitielles par joueur, part des parties avec bannière, achats.

`--csv` écrit aussi `Exports/stats_cohortes.csv` et `Exports/stats_jours.csv` pour Excel.

Les revenus restent dans LevelPlay (pubs) et App Store Connect / Play Console (achats) ; le revenu par joueur actif se calcule en divisant le revenu du jour par les « Actifs » du rapport.

## Ajouter un compteur

1. Le nom dans `Core/StatsProtocol.cs` (liste des étapes ou des compteurs du jour : le serveur refuse les noms inconnus).
2. Sa traduction dans `Core/PlayStats.OnEvent` (ou un appel direct à `PlayStats.Step` / `PlayStats.Count`).
3. Une ligne dans `Tools/stats_report.py` (`FUNNEL` pour une étape).
4. Redéployer le module (`Tools/deploy_push_module.py`) **avant** de publier la version du jeu qui l'envoie (sinon ce compteur est ignoré par l'ancien module, sans rien casser).

## Compteurs ajoutés avec la saison 1

Par jour, toujours sans identifiant : `invites` (invitations au duel et codes ami envoyés), `link_opens` (jeu ouvert par un lien d'invitation), `friend_adds` (amis ajoutés), `pass_offers` (ouvertures de la fenêtre du passe Premium), `season_claims` (lots de saison récupérés). Le rapport les affiche dans « Bouche-à-oreille et saison ». **Le module `BasculePush` doit être redéployé avant la sortie de cette version** (`python3 Tools/deploy_push_module.py`), sinon le serveur ignore ces noms.
