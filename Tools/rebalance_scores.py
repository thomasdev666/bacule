"""
Saison 1 (2.0) : remplit le nouveau classement mondial (bascule_monde_s3) avec les records de l'ancien (bascule_monde)
divisés par 4, comme le jeu le fait dans le téléphone (Core/Avatar.cs, ScoreRebalance).

  python Tools/rebalance_scores.py            essai : lit, calcule et affiche, n'écrit RIEN
  python Tools/rebalance_scores.py --ecrire   crée le classement s'il manque (mêmes réglages que l'ancien), puis copie

L'ancien classement n'est jamais modifié : les joueurs restés en 1.5 continuent de l'utiliser.
Sans danger à relancer (à faire le jour de la sortie, puis quelques jours après) : seuls les records absents ou plus bas sont écrits, et le
classement garde de toute façon le meilleur score.

Clé de compte de service Unity Cloud (rôle « Leaderboards Admin ») dans l'environnement, jamais dans le dépôt :
  UNITY_KEY_ID et UNITY_KEY_SECRET
"""
import base64
import json
import os
import sys
import urllib.error
import urllib.request

PROJECT = "c644bd04-fe06-46bb-98bf-3a3296017e04"
ENV_ID = "90b9209d-d93b-47cc-8c79-94a50d5fa045"  # « production »
OLD, NEW, NEW_NAME, DIVISOR = "bascule_monde", "bascule_monde_s3", "Bascule Monde saison 1", 4
LB = f"https://leaderboards.services.api.unity.com/v1/projects/{PROJECT}/leaderboards"
ADMIN = f"https://services.api.unity.com/leaderboards/v1/projects/{PROJECT}/environments/{ENV_ID}/leaderboards"


def scale(score):
    """Même arrondi que ScoreRebalance.Scale : entier inférieur, jamais 0 pour un record d'au moins 1."""
    score = int(score)
    return 0 if score <= 0 else max(1, score // DIVISOR)


def plan(old, have):
    """Records à écrire, du premier au dernier (à égalité, l'ordre de l'ancien classement est gardé)."""
    todo = []
    for x in sorted(old, key=lambda e: e["rank"]):
        s = scale(x["score"])
        if s > 0 and have.get(x["playerId"], -1) < s:
            todo.append((x, s))
    return todo


def call(url, method="GET", token=None, basic=None, body=None):
    req = urllib.request.Request(url, method=method, data=json.dumps(body).encode() if body is not None else None)
    if token or basic:
        req.add_header("Authorization", "Bearer " + token if token else "Basic " + basic)
    if body is not None:
        req.add_header("Content-Type", "application/json")
    with urllib.request.urlopen(req, timeout=30) as r:
        return json.loads(r.read() or b"{}")


def read_all(board, token):
    out = []
    while True:
        page = call(f"{LB}/{board}/scores?offset={len(out)}&limit=1000&includeMetadata=true", token=token)["results"]
        out += page
        if len(page) < 1000:
            return out


def main(write):
    key_id, secret = os.environ.get("UNITY_KEY_ID"), os.environ.get("UNITY_KEY_SECRET")
    if not key_id or not secret:
        sys.exit("Clé absente : définir UNITY_KEY_ID et UNITY_KEY_SECRET.")
    basic = base64.b64encode(f"{key_id}:{secret}".encode()).decode()
    token = call(f"https://services.api.unity.com/auth/v1/token-exchange?projectId={PROJECT}&environmentId={ENV_ID}", "POST", basic=basic)["accessToken"]
    try:
        call(f"{ADMIN}/{NEW}", basic=basic)
        exists = True
    except urllib.error.HTTPError as e:
        if e.code != 404:
            raise
        exists = False
    if not exists:
        src = call(f"{ADMIN}/{OLD}", basic=basic)
        body = {"id": NEW, "name": NEW_NAME, "sortOrder": src["sortOrder"], "updateType": src["updateType"]}
        if body["sortOrder"] != "desc" or body["updateType"] != "keepBest" or src.get("resetConfig") or src.get("tieringConfig") or src.get("bucketSize"):
            sys.exit(f"Réglages inattendus de {OLD}, rien n'est fait : {src}")
        print(f"Classement {NEW} : absent, {'créé' if write else 'sera créé'} (meilleur score gardé, sans remise à zéro).")
        if write:
            call(ADMIN, "POST", basic=basic, body=body)
    old = read_all(OLD, token)
    have = {x["playerId"]: x["score"] for x in read_all(NEW, token)} if exists or write else {}
    todo = plan(old, have)
    print(f"{OLD} : {len(old)} joueurs. À écrire dans {NEW} : {len(todo)}.")
    for x, s in todo[:10]:
        print(f"   place {x['rank'] + 1:>3} : {int(x['score']):>7} -> {s}")
    if not write:
        print("Essai seulement : rien n'a été écrit. Relancer avec --ecrire.")
        return
    for x, s in todo:
        call(f"{LB}/{NEW}/scores/players/{x['playerId']}", "POST", token=token, body={"score": s, "metadata": x.get("metadata") or {}})
    after = {x["playerId"]: x["score"] for x in read_all(NEW, token)}
    missing = [x for x in old if scale(x["score"]) > after.get(x["playerId"], 0)]
    print(f"Écrits : {len(todo)}. Contrôle : {len(after)} joueurs dans {NEW}, {len(missing)} manquant(s).")
    if missing:
        sys.exit("Copie incomplète : relancer.")


if __name__ == "__main__":
    main("--ecrire" in sys.argv)
