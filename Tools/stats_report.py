"""
Rapport des statistiques anonymes du jeu (docs/STATISTIQUES.md) : rétention, début de jeu, activité, pubs.

  python Tools/stats_report.py              # 21 derniers jours
  python Tools/stats_report.py 60           # 60 derniers jours
  python Tools/stats_report.py 60 --csv     # écrit aussi Exports/stats_cohortes.csv et Exports/stats_jours.csv

Lit les totaux que le module Cloud Code « BasculePush » (fonction Stats) range dans Cloud Save (élément personnalisé
privé « bascule_stats »). Il faut une clé de compte de service Unity avec le rôle « Cloud Save Viewer » (ou Editor)
sur le projet, donnée par l'environnement, JAMAIS écrite dans le dépôt (la même que pour deploy_push_module.py,
avec ce rôle en plus) :
  PowerShell : $env:UNITY_KEY_ID="..."; $env:UNITY_KEY_SECRET="..."; python Tools/stats_report.py
Rien d'autre n'est lu : pas de joueur, pas d'identifiant, seulement des totaux par jour.
"""
import base64
import csv
import datetime as dt
import json
import os
import re
import sys
import urllib.error
import urllib.parse
import urllib.request

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
PROJECT = "c644bd04-fe06-46bb-98bf-3a3296017e04"
ENV_ID = "90b9209d-d93b-47cc-8c79-94a50d5fa045"  # « production »
CUSTOM_ID = "bascule_stats"  # = Core/StatsProtocol.CustomId
BASE = f"https://services.api.unity.com/cloud-save/v1/data/projects/{PROJECT}/environments/{ENV_ID}/custom/{CUSTOM_ID}/private/items"

RETURN_DAYS = [1, 2, 3, 7, 14, 30]  # = StatsProtocol.ReturnDays
# Étapes du début de jeu, dans l'ordre où un joueur les rencontre (noms de StatsProtocol).
FUNNEL = [("game1_start", "1re partie lancée"),
          ("game1_quit", "1re partie quittée en cours"), ("game1_end", "1re partie finie"), ("tuto_done", "Tutoriel fini"),
          ("privacy_done", "Âge donné"), ("chest1", "1er coffre ouvert"), ("game2_start", "2e partie lancée"),
          ("game3_end", "3 parties finies"), ("game5_end", "5 parties finies"), ("game10_end", "10 parties finies"),
          ("game25_end", "25 parties finies"), ("pseudo", "Pseudo choisi"), ("gift1", "1er cadeau du jour"), ("wheel1", "1re roue"),
          ("shop1", "Boutique ouverte"), ("heads1", "Têtes ouvertes"), ("board1", "Classement ouvert"), ("duel1", "1er duel"),
          ("rewarded1", "1re vidéo récompensée"), ("revive1", "1re seconde chance"), ("share1", "1er partage"),
          ("head2", "2e tête gagnée"), ("notif_yes", "Rappels acceptés"), ("buy1", "1er achat")]
SCORE_STEPS = [200, 500, 1000, 2000, 4000]  # = StatsProtocol.FirstScoreSteps
TIME_STEPS = [30, 60, 120, 240, 480]  # = StatsProtocol.FirstSecondsSteps


def auth_header():
    key_id, secret = os.environ.get("UNITY_KEY_ID", ""), os.environ.get("UNITY_KEY_SECRET", "")
    if not (key_id and secret) and not os.environ.get("HTTPS_PROXY"):
        sys.exit("ÉCHEC : clé du compte de service absente. Dans PowerShell :\n"
                 "  $env:UNITY_KEY_ID=\"...\"; $env:UNITY_KEY_SECRET=\"...\"; python Tools/stats_report.py")
    # Sans variables (session Claude Code dans le cloud) : valeur factice, remplacée par le proxy (network secret).
    raw = f"{key_id}:{secret}".encode() if key_id and secret else b"proxy:proxy"
    return "Basic " + base64.b64encode(raw).decode()


def get(url, auth):
    req = urllib.request.Request(url, headers={"Authorization": auth})
    try:
        with urllib.request.urlopen(req, timeout=60) as r:
            return r.status, json.loads(r.read().decode("utf-8", "replace") or "{}")
    except urllib.error.HTTPError as e:
        return e.code, e.read().decode("utf-8", "replace")


def load_items():
    """Toutes les clés « c2026-11-27.3 » / « j2026-11-28.0 » → totaux (les parts additionnées)."""
    auth, after, totals = auth_header(), None, {}
    for _ in range(200):
        url = BASE + ("?after=" + urllib.parse.quote(after) if after else "")
        status, data = get(url, auth)
        if status == 404:
            return totals  # rien encore (module pas déployé, ou aucun joueur avec la nouvelle version)
        if status != 200:
            hint = {401: "clé de service absente ou fausse (UNITY_KEY_ID / UNITY_KEY_SECRET)",
                    403: "la clé n'a pas le rôle « Cloud Save Viewer » sur le projet"}
            sys.exit(f"ÉCHEC de la lecture ({status}) : {hint.get(status, str(data)[:300])}")
        results = data.get("results") or []
        for item in results:
            m = re.fullmatch(r"([cj])(\d{4}-\d{2}-\d{2})\.\d+", item.get("key", ""))
            if not m:
                continue
            day = totals.setdefault((m.group(1), m.group(2)), {})
            for pair in str(item.get("value", "")).split(","):
                name, _, n = pair.partition(":")
                if name and n.lstrip("-").isdigit():
                    day[name] = day.get(name, 0) + int(n)
        nxt = (data.get("links") or {}).get("next")
        if not results or not nxt:
            return totals
        after = results[-1]["key"]
    return totals


def pct(a, b):
    return f"{100.0 * a / b:5.1f} %" if b else "    – "


def main():
    days = int(sys.argv[1]) if len(sys.argv) > 1 and sys.argv[1].isdigit() else 21
    want_csv = "--csv" in sys.argv
    totals = load_items()
    today = dt.date.today()
    since = today - dt.timedelta(days=days - 1)
    cohorts = {d: v for (k, d), v in totals.items() if k == "c" and dt.date.fromisoformat(d) >= since}
    active = {d: v for (k, d), v in totals.items() if k == "j" and dt.date.fromisoformat(d) >= since}
    if not cohorts and not active:
        print("Aucune statistique pour ces jours (module pas encore déployé, ou personne n'a encore la version 1.6).")
        return

    # ---------------------------------------------------------------- Rétention par jour d'installation
    print(f"\n=== Rétention (joueurs installés depuis le {since:%d/%m}) ===")
    print("Installé le   Install. " + "".join(f"  J{d:<5}" for d in RETURN_DAYS))
    sums = {d: [0, 0] for d in RETURN_DAYS}  # revenus, installés assez vieux
    for d in sorted(cohorts):
        c = cohorts[d]
        n = c.get("install", 0)
        age = (today - dt.date.fromisoformat(d)).days
        cells = []
        for r in RETURN_DAYS:
            if age < r + 1:  # le jour r n'est pas encore fini partout
                cells.append("    · ")
                continue
            back = c.get(f"back_d{r}", 0)
            sums[r][0] += back
            sums[r][1] += n
            cells.append(pct(back, n))
        print(f"{d}   {n:7d}  " + "  ".join(cells))
    print("Total                  " + "  ".join(pct(sums[r][0], sums[r][1]) for r in RETURN_DAYS))
    print("(objectif d'un éditeur : J1 ≥ 35 %, J7 ≥ 12 %, J30 ≥ 4 %)")

    # ---------------------------------------------------------------- Début de jeu
    installs = sum(c.get("install", 0) for c in cohorts.values())
    if installs:
        print(f"\n=== Début de jeu ({installs} installations) ===")
        for name, label in FUNNEL:
            n = sum(c.get(name, 0) for c in cohorts.values())
            bar = "█" * int(round(30 * n / installs)) if installs else ""
            print(f"{label:<28} {n:6d}  {pct(n, installs)}  {bar}")
        firsts = sum(c.get("game1_end", 0) for c in cohorts.values())
        if firsts:
            print("\nScore de la 1re partie finie :")
            edges = ["< 200"] + [f"{a}-{b - 1}" for a, b in zip(SCORE_STEPS, SCORE_STEPS[1:])] + [f"≥ {SCORE_STEPS[-1]}"]
            for i, e in enumerate(edges):
                n = sum(c.get(f"g1_score{i}", 0) for c in cohorts.values())
                print(f"  {e:<12} {n:6d}  {pct(n, firsts)}")
            print("Durée de la 1re partie finie :")
            edges = ["< 30 s"] + [f"{a}-{b - 1} s" for a, b in zip(TIME_STEPS, TIME_STEPS[1:])] + [f"≥ {TIME_STEPS[-1]} s"]
            for i, e in enumerate(edges):
                n = sum(c.get(f"g1_time{i}", 0) for c in cohorts.values())
                print(f"  {e:<12} {n:6d}  {pct(n, firsts)}")

    # ---------------------------------------------------------------- Activité du jour
    if active:
        print("\n=== Activité par jour ===")
        print("Jour         Actifs Nouv. Sess/j Parties/j Min/j Quittées Vidéos/j Interst./j Bannière Achats")
        for d in sorted(active):
            a = active[d]
            dau = a.get("dau", 0) or 1
            games = a.get("games", 0)
            quit_ = a.get("games_quit", 0)
            print(f"{d}  {a.get('dau', 0):6d} {a.get('dau_new', 0):5d} {a.get('sessions', 0) / dau:6.1f} {games / dau:9.1f} "
                  f"{a.get('minutes', 0) / dau:5.1f} {pct(quit_, games + quit_):>8} {a.get('ad_rewarded', 0) / dau:8.2f} "
                  f"{a.get('ad_inter', 0) / dau:10.2f} {pct(a.get('banner_games', 0), games + quit_):>8} {a.get('buys', 0):6d}")
        print("(Min/j : minutes de partie par joueur actif ; Bannière : parties avec bannière)")

        # Bouche-à-oreille et passe de saison (compteurs ajoutés avec la saison 1 : 0 avant).
        print("\n=== Bouche-à-oreille et saison, par jour ===")
        print("Jour         Partages Invitations Liens ouverts Amis ajoutés Offres passe Lots saison")
        for d in sorted(active):
            a = active[d]
            print(f"{d}  {a.get('shares', 0):8d} {a.get('invites', 0):11d} {a.get('link_opens', 0):13d} {a.get('friend_adds', 0):12d} "
                  f"{a.get('pass_offers', 0):12d} {a.get('season_claims', 0):11d}")
        print("(Invitations : invitations au duel et codes ami envoyés ; Liens ouverts : jeu ouvert par un lien d'invitation ;")
        print(" Offres passe : ouvertures de la fenêtre du passe Premium)")

    if want_csv:
        os.makedirs(os.path.join(ROOT, "Exports"), exist_ok=True)
        for kind, rows, name in (("c", cohorts, "stats_cohortes.csv"), ("j", active, "stats_jours.csv")):
            cols = sorted({k for v in rows.values() for k in v})
            with open(os.path.join(ROOT, "Exports", name), "w", newline="", encoding="utf-8") as f:
                w = csv.writer(f, delimiter=";")
                w.writerow(["jour"] + cols)
                for d in sorted(rows):
                    w.writerow([d] + [rows[d].get(k, 0) for k in cols])
        print("\nCSV : Exports/stats_cohortes.csv et Exports/stats_jours.csv (à ouvrir dans Excel)")


if __name__ == "__main__":
    main()
