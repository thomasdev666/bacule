"""
Vérification obligatoire AVANT chaque envoi à Apple (docs/AVANT_PUBLICATION.md). Elle compare le code, l'export iOS
qui va partir (dépôt bacule-ios) et les serveurs Unity, pour attraper ce qui a déjà cassé une version publiée :
- 1.4 : classements renommés par rapport à la version en ligne (les records des joueurs avaient disparu) ;
- 1.4 build 21 : régies en bibliothèque dynamique non embarquées (plantage au lancement) ;
- 1.4 : numéro de build déjà utilisé (envoi refusé par Apple) ;
- 1.4 : duel qui ne démarre pas (Wi-Fi + 4G, retour de Snap, connexion lente) : scénarios simulés
  (Tests/Bascule.Duel.Tests, le vrai DuelController sur un faux réseau), duel classé et fantômes compris ;
- 1.5 : classement de la ligue absent ou sans remise à zéro le lundi (docs/LIGUES.md) ;
- 1.5 : notifications de duel activées dans l'export sans le module serveur, ou mal réglées (docs/NOTIFICATIONS.md).

  python3 Tools/verif_publication.py ../bacule-ios          # tout, tests et compilation compris (~5 min)
  python3 Tools/verif_publication.py ../bacule-ios --rapide # sans les tests ni la compilation

Le script crée un joueur anonyme temporaire pour lire les serveurs, puis le supprime.
"""
import json
import os
import plistlib
import re
import subprocess
import sys
import urllib.request

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
IOS = os.path.abspath(sys.argv[1]) if len(sys.argv) > 1 and not sys.argv[1].startswith("-") else os.path.join(os.path.dirname(ROOT), "bacule-ios")
RAPIDE = "--rapide" in sys.argv
PROJECT = "c644bd04-fe06-46bb-98bf-3a3296017e04"
ENV = "production"
# Régies dont le SDK est une bibliothèque DYNAMIQUE (vérifié sur les binaires le 13/11/2026) : elles doivent être dans
# la cible Unity-iPhone du Podfile (Editor/IosPodfileFix.cs), sinon iOS ferme le jeu au lancement.
DYNAMIC = {"IronSourceInMobiAdapter": "InMobiSDK", "IronSourceAppLovinAdapter": "AppLovinSDK"}
# Clés Cloud Save qui doivent être indexées (recherche entre joueurs).
INDEXES = ["friend_code", "link1", "link2", "link3", "link4", "link5", "duel_to"]

results = []
PUSH_EXPORT = False


def check(ok, label, detail=""):
    results.append((ok, label, detail))
    print(("  OK  " if ok else "  !!  ") + label + (" : " + detail if detail else ""), flush=True)
    return ok


def read(path):
    with open(path, encoding="utf-8", errors="replace") as f:
        return f.read()


def git(*args, cwd=IOS):
    return subprocess.run(["git", *args], cwd=cwd, capture_output=True, text=True).stdout


def http(url, method="GET", body=None, headers=None):
    req = urllib.request.Request(url, method=method, data=json.dumps(body).encode() if body is not None else None)
    for k, v in (headers or {}).items():
        req.add_header(k, v)
    if body is not None:
        req.add_header("Content-Type", "application/json")
    try:
        with urllib.request.urlopen(req, timeout=30) as r:
            raw = r.read()
            return r.status, json.loads(raw) if raw else {}
    except urllib.error.HTTPError as e:
        try:
            return e.code, json.loads(e.read() or b"{}")
        except Exception:
            return e.code, {}


# Anciens noms que le code ne fait que RENVOYER vers les classements actuels (LeaderboardSync : scores mis en attente par
# la version d'avant la 1.4). Ils apparaissent donc dans l'export sans être lus ni écrits : ce n'est pas un changement.
LEGACY_BOARDS = {"bascule_monde_s2", "bascule_jour_s2"}
# Saison 1 (2.0) : nouveau classement mondial, rempli avec les anciens records divisés par 4 (Tools/rebalance_scores.py).
# L'ancien nom reste cité par le code (scores en attente à convertir).
RENAMED = {"bascule_monde_s3": "bascule_monde"}


def boards_in(text):
    found = set(re.findall(r"bascule_(?:monde|jour)(?:_s\d+)?", text)) - LEGACY_BOARDS
    return sorted(found - {old for new, old in RENAMED.items() if new in found})


print("\n== Code et export iOS ==")
setup = read(os.path.join(ROOT, "Assets/Bascule/Scripts/Editor/BasculeSetup.cs"))
version = re.search(r'Version = "([^"]+)"', setup).group(1)
lb = read(os.path.join(ROOT, "Assets/Bascule/Scripts/Runtime/Services/LeaderboardService.cs"))
code_boards = sorted(re.findall(r'public const string (?:World|Daily) = "([^"]+)"', lb))
check(len(code_boards) == 2, "Classements du code", ", ".join(code_boards))

if not os.path.isdir(os.path.join(IOS, ".git")):
    check(False, "Export iOS introuvable", IOS + " (cloner thomasdev666/bacule-ios)")
else:
    git("fetch", "-q", "--depth=50", "origin", "main")
    head = git("rev-parse", "--short", "origin/main").strip()
    plist = plistlib.loads(subprocess.run(["git", "show", "origin/main:Info.plist"], cwd=IOS, capture_output=True).stdout)
    check(plist.get("CFBundleShortVersionString") == version, "Version de l'export = version du code",
          f"export {plist.get('CFBundleShortVersionString')} (commit {head}), code {version}")
    # 1.5 : un vrai export Unity du projet à jour contient la retouche de la boucle d'affichage (Editor/IosBuildPost.cs) ;
    # le 14/11, l'« Export iOS 1.5 » était l'ancien export 1.4 recopié (build Unity en échec), sans elle.
    rendering = git("show", "origin/main:Classes/UnityAppController+Rendering.mm")
    check("UIApplicationStateInactive /* Bascule */" in rendering, "Export fait par Unity avec le projet à jour",
          "retouche du Centre de contrôle présente" if "UIApplicationStateInactive /* Bascule */" in rendering
          else "retouche absente : ancien export recopié, ou build Unity en échec (refaire le build iOS)")
    meta = subprocess.run(["git", "show", "origin/main:Data/Managed/Metadata/global-metadata.dat"], cwd=IOS, capture_output=True).stdout.decode("latin-1")
    exp_boards = boards_in(meta)
    check(exp_boards == code_boards, "Classements dans l'export = ceux du code", ", ".join(exp_boards))
    # Classements de l'export précédent (la version probablement en ligne) : un changement efface les records affichés.
    prev = None
    for c in git("log", "--format=%h", "origin/main", "--", "Data/Managed/Metadata/global-metadata.dat").split()[1:]:
        b = boards_in(subprocess.run(["git", "show", f"{c}:Data/Managed/Metadata/global-metadata.dat"], cwd=IOS, capture_output=True).stdout.decode("latin-1"))
        if b:
            prev = (c, b)
            break
    if prev:
        same = prev[1] == exp_boards or sorted(prev[1]) == sorted(RENAMED.get(b, b) for b in exp_boards)
        check(same, "Mêmes classements que l'export précédent (ou renommés avec copie)", f"{prev[0]} : {', '.join(prev[1])}"
              + ("" if same else " → les records des joueurs ne s'afficheront plus : copier les scores (Tools/copy_leaderboards.py) ou garder les anciens noms"))
    podfile = git("show", "origin/main:Podfile")
    main_target = podfile.split("target 'Unity-iPhone' do", 1)[1].split("end", 1)[0] if "target 'Unity-iPhone' do" in podfile else ""
    for adapter, sdk in DYNAMIC.items():
        if f"'{adapter}'" in podfile:
            check(f"pod '{sdk}'" in main_target, f"{sdk} (dynamique) embarqué dans l'app", "Podfile, cible Unity-iPhone")
    if "IronSourceAdMobAdapter" in podfile:
        check(bool(plist.get("GADApplicationIdentifier")), "Identifiant AdMob dans Info.plist", plist.get("GADApplicationIdentifier", "absent : plantage au lancement"))
    check(bool(plist.get("NSUserTrackingUsageDescription")), "Texte de la demande de suivi (ATT)")
    # Modules natifs du jeu (Assets/Plugins/iOS) : sans eux, l'édition des liens échoue dans Codemagic.
    exported = set(git("ls-tree", "-r", "--name-only", "origin/main").split("\n"))
    for mm in sorted(f for f in os.listdir(os.path.join(ROOT, "Assets/Plugins/iOS")) if f.endswith(".mm")):
        check(f"Libraries/Plugins/iOS/{mm}" in exported, f"Module natif {mm} dans l'export", "" if f"Libraries/Plugins/iOS/{mm}" in exported else "absent : refaire le build iOS puis la copie")
    check(len(plist.get("SKAdNetworkItems", [])) > 50, "Identifiants SKAdNetwork", str(len(plist.get("SKAdNetworkItems", []))))
    cm = git("show", "origin/main:codemagic.yaml")
    check("100 + ${BUILD_NUMBER" in cm, "Numéro de build Codemagic unique", "100 + numéro du build")
    # Notifications de duel (1.5) : facultatives (interrupteur Bascule > Notifications de duel (iOS)), mais cohérentes.
    ent_files = [f for f in git("ls-tree", "-r", "--name-only", "origin/main").split("\n") if f.endswith(".entitlements")]
    aps = None
    for f in ent_files:
        try:
            ent = plistlib.loads(subprocess.run(["git", "show", "origin/main:" + f], cwd=IOS, capture_output=True).stdout)
        except Exception:
            continue
        if "aps-environment" in ent:
            aps = ent["aps-environment"]
    push_plist = bool(plist.get("UnityAddRemoteNotificationCapability", False))
    PUSH_EXPORT = aps is not None or push_plist
    if not PUSH_EXPORT:
        print("        notifications de duel : éteintes dans cet export (les rappels marchent ; docs/NOTIFICATIONS.md pour les allumer)")
    else:
        check(aps == "production", "Notifications de duel : environnement de production d'Apple", f"aps-environment = {aps}")
        check(push_plist, "Notifications de duel : inscription du téléphone chez Apple", "UnityAddRemoteNotificationCapability"
              + (" = true" if push_plist else " absent : refaire le build iOS avec l'interrupteur allumé"))
        fg = plist.get("UnityRemoteNotificationForegroundPresentationOptions")
        check(fg == 0, "Notifications de duel : rien par-dessus le jeu ouvert", f"options d'affichage = {fg}")

print("\n== Serveurs Unity ==")
st, auth = http("https://player-auth.services.api.unity.com/v1/authentication/anonymous", "POST", {},
                {"ProjectId": PROJECT, "UnityEnvironment": ENV})
if check(st == 200, "Connexion anonyme (comme un joueur)", f"HTTP {st}"):
    tok, uid = auth["idToken"], auth["userId"]
    H = {"Authorization": "Bearer " + tok, "ProjectId": PROJECT, "UnityEnvironment": ENV}
    try:
        for b in code_boards:
            st, d = http(f"https://leaderboards.services.api.unity.com/v1/projects/{PROJECT}/leaderboards/{b}/scores?limit=1", headers=H)
            check(st == 200, f"Classement {b} existe", f"{d.get('total', '?')} joueurs" if st == 200 else f"HTTP {st}"
                  + (" : lancer Tools/rebalance_scores.py" if b in RENAMED else ""))
            if st == 200 and b in RENAMED:
                so, do = http(f"https://leaderboards.services.api.unity.com/v1/projects/{PROJECT}/leaderboards/{RENAMED[b]}/scores?limit=1", headers=H)
                old, new = do.get("total", 0), d.get("total", 0)
                check(so == 200 and new >= old, f"Records de {RENAMED[b]} copiés dans {b}", f"{new} joueurs sur {old}"
                      + ("" if new >= old else " : relancer Tools/rebalance_scores.py"))
        # Ligue (1.5) : classement hebdomadaire, remis à zéro le lundi 00:00 UTC, semaines finies gardées en archive.
        st, d = http(f"https://leaderboards.services.api.unity.com/v1/projects/{PROJECT}/leaderboards/bascule_ligue/versions", headers=H)
        if check(st == 200, "Classement bascule_ligue existe", "OK" if st == 200 else f"HTTP {st} : le créer (docs/LIGUES.md)"):
            nxt = d.get("nextReset", "")
            try:
                import datetime
                when = datetime.datetime.fromisoformat(nxt.replace("Z", "+00:00"))
                check(when.weekday() == 0 and when.hour == 0 and when.minute == 0, "bascule_ligue : remise à zéro le lundi 00:00 UTC", nxt)
            except Exception:
                check(False, "bascule_ligue : remise à zéro le lundi 00:00 UTC", "aucune remise à zéro programmée (docs/LIGUES.md)")
            print(f"        archives : {d.get('totalArchivedVersions', 0)} semaine(s) (0 est normal la première semaine ; ensuite, 0 = archive non cochée)")
        # Fantômes : tirés par l'index friend_code avec l'opérateur « supérieur ou égal ».
        st, d = http(f"https://cloud-save.services.api.unity.com/v1/data/projects/{PROJECT}/players/public/query", "POST",
                     {"fields": [{"key": "friend_code", "value": "0", "op": "GE", "asc": True}], "returnKeys": ["friend_code", "ghost_at"], "offset": 0, "limit": 100}, H)
        ghosts = sum(1 for r in d.get("results", []) if any(i.get("key") == "ghost_at" for i in r.get("data", []))) if st == 200 else 0
        check(st == 200, "Fantômes : recherche par l'index friend_code", f"{ghosts} fantôme(s) publié(s) parmi {len(d.get('results', []))} joueurs" if st == 200 else f"HTTP {st}")
        # Module des notifications de duel : déployé et qui répond (s'inviter soi-même → « invalid », rien n'est écrit).
        st, d = http(f"https://cloud-code.services.api.unity.com/v1/projects/{PROJECT}/modules/BasculePush/DuelInvite", "POST",
                     {"params": {"targetId": uid}}, H)
        deployed = st == 200 and d.get("output") == "invalid"
        detail = "répond" if deployed else f"HTTP {st} {str(d)[:120]} : python Tools/deploy_push_module.py (docs/NOTIFICATIONS.md)"
        if PUSH_EXPORT or deployed:
            check(deployed, "Module Cloud Code BasculePush (notifications de duel)", detail)
        else:
            print("        module BasculePush : pas encore déployé (normal tant que les notifications de duel sont éteintes)")
        if deployed:
            # Auto-test : envoi à un faux jeton ; Apple ne le refuse comme « mauvais jeton » que si la clé, l'équipe, l'app
            # et la sortie de Cloud Code vers Apple sont bonnes (au plus une fois toutes les 5 minutes : sinon « wait »).
            st, d = http(f"https://cloud-code.services.api.unity.com/v1/projects/{PROJECT}/modules/BasculePush/DuelPushCheck", "POST",
                         {"params": {}}, H)
            out = d.get("output", f"HTTP {st}") if st == 200 else f"HTTP {st}"
            if out == "wait":
                print("        liaison avec Apple : testée il y a moins de 5 minutes, relancer plus tard pour la revérifier")
            else:
                meaning = {"ok": "clé, équipe, app et réseau bons", "nokey": "secrets APNS_* absents ou clé .p8 illisible (docs/NOTIFICATIONS.md, étape 4)"}
                check(out == "ok", "Notifications de duel : liaison avec Apple", out + " : " + meaning.get(out, "voir le tableau Diagnostic de docs/NOTIFICATIONS.md"))
        # Statistiques anonymes (1.6, docs/STATISTIQUES.md) : la fonction Stats existe dans le module déployé. Envoi vide
        # (rien n'est compté) : le nouveau module répond « empty » ; l'ancien n'a pas la fonction.
        st, d = http(f"https://cloud-code.services.api.unity.com/v1/projects/{PROJECT}/modules/BasculePush/Stats", "POST",
                     {"params": {"data": ""}}, H)
        stats_ok = st == 200 and d.get("output") == "empty"
        check(stats_ok, "Statistiques anonymes : fonction Stats déployée",
              "répond" if stats_ok else f"HTTP {st} : redéployer le module (python Tools/deploy_push_module.py)")
        for k in INDEXES:
            st, _ = http(f"https://cloud-save.services.api.unity.com/v1/data/projects/{PROJECT}/players/public/query", "POST",
                         {"fields": [{"key": k, "value": "zz", "op": "EQ", "asc": True}], "returnKeys": [k], "offset": 0, "limit": 1}, H)
            check(st == 200, f"Index Cloud Save « {k} »", "OK" if st == 200 else f"HTTP {st} : créer l'index (docs/INTEGRATIONS.md)")
    finally:
        http(f"https://player-auth.services.api.unity.com/v1/users/{uid}", "DELETE", headers=H)

print("\n== Réglages ==")
try:
    json.load(open(os.path.join(ROOT, "Assets/Bascule/Resources/bascule_tuning.json"), encoding="utf-8"))
    check(True, "bascule_tuning.json lisible")
except Exception as e:
    check(False, "bascule_tuning.json lisible", str(e))

if not RAPIDE:
    print("\n== Tests et compilation (quelques minutes) ==")
    r = subprocess.run(["dotnet", "test", "Tests/Bascule.Core.Tests"], cwd=ROOT, capture_output=True, text=True)
    m = re.search(r"(Passed!|Failed!).*", r.stdout)
    check(r.returncode == 0, "Tests des règles", m.group(0)[:120] if m else r.stdout[-200:])
    r = subprocess.run(["dotnet", "test", "Tests/Bascule.Duel.Tests"], cwd=ROOT, capture_output=True, text=True)
    m = re.search(r"(Passed!|Failed!).*", r.stdout)
    failed = re.findall(r"^\s+Failed (\S+)", r.stdout, re.M)
    check(r.returncode == 0, "Duel : scénarios simulés (amis, classé, fantômes, Wi-Fi, 4G, Snap, pauses, abandons…)",
          (m.group(0)[:120] if m else r.stdout[-200:]) + (" ; en échec : " + ", ".join(failed[:6]) if failed else ""))
    r = subprocess.run(["dotnet", "test", "Server/BasculePush.Tests"], cwd=ROOT, capture_output=True, text=True)
    m = re.search(r"(Passed!|Failed!).*", r.stdout)
    check(r.returncode == 0, "Notifications de duel : module serveur", m.group(0)[:120] if m else r.stdout[-200:])
    # LevelPlay (pubs, bannière) : c'est la régie qui part chez Apple, compilée avec ses vraies signatures (stubs).
    pkgs = "BASCULE_STUBS;{ads};BASCULE_IAP;BASCULE_NOTIFICATIONS;BASCULE_UGS;BASCULE_CLOUDSAVE;BASCULE_MULTIPLAYER;{os}"
    for label, defs in [("sans paquets", ""),
                        ("UNITY_IOS", pkgs.format(ads="BASCULE_UNITYADS", os="UNITY_IOS")),
                        ("UNITY_IOS avec LevelPlay", pkgs.format(ads="BASCULE_LEVELPLAY", os="UNITY_IOS")),
                        ("UNITY_IOS avec notifications de duel", pkgs.format(ads="BASCULE_LEVELPLAY", os="UNITY_IOS;BASCULE_PUSH")),
                        ("UNITY_ANDROID", pkgs.format(ads="BASCULE_UNITYADS", os="UNITY_ANDROID"))]:
        r = subprocess.run(["dotnet", "build", "Tools/CompileCheck", "-p:ExtraDefines=" + defs.replace(";", "%3B")], cwd=ROOT, capture_output=True, text=True)
        check(r.returncode == 0 and " error " not in r.stdout, "Compilation " + label)

bad = [r for r in results if not r[0]]
print(f"\n{len(results) - len(bad)}/{len(results)} vérifications OK.")
if bad:
    print("À CORRIGER AVANT L'ENVOI À APPLE :")
    for _, label, detail in bad:
        print(" - " + label + (" : " + detail if detail else ""))
print("Ensuite : les tests sur iPhone de docs/AVANT_PUBLICATION.md (obligatoires, le script ne remplace pas deux vrais téléphones).")
sys.exit(1 if bad else 0)
