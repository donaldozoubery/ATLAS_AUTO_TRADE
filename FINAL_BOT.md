## Final Bot — Configurer Algo 2026 pour utiliser l’IA/ML hébergée

Ce guide explique comment configurer le cBot **Algo 2026** pour appeler l’API ML hébergée sur un VPS (voir `FINAL_ML.md`).

---

## 1) À savoir (important)

- Le bot appelle l’API via l’interface réseau de cTrader (`Http.Send`).
- En cas d’API indisponible / erreur HTTP, le bot **ignore le trade** (sécurité).
- Le filtrage ML se fait **juste avant l’entrée en position**, dans `ExecuteTrade`.

---

## 2) Paramètres à régler dans cTrader

Dans les paramètres du cBot :

- **`Filtre IA/ML (nécessite API predict_api.py)`** : `true`
- **`URL API ML (ex: http://127.0.0.1:5000)`** :
  - En local: `http://127.0.0.1:5000`
  - Sur VPS: `http://IP_DU_VPS:5000` (ou ton domaine)
- **`Seuil proba Win minimum (0-1)`** :
  - Valeur de départ conseillée : **0.20**
  - Puis ajuste en backtest : 0.20 / 0.25 / 0.30

Astuce :
- Si tu mets le seuil trop haut (ex: 0.50), tu risques de **bloquer 100% des trades**.

---

## 3) Vérifier que l’API répond

Avant de lancer le bot, vérifie que l’API est démarrée sur le VPS :

- Endpoint santé : `GET /health`
  - URL exemple : `http://IP_DU_VPS:5000/health`

Réponse attendue :

```json
{"status":"ok"}
```

---

## 4) Logs côté bot (ce que tu dois voir)

Quand un trade est filtré ML :

- `ML Predict: Win prob=0.xx`
- `ML filtre: proba Win 0.xx < seuil 0.yy - trade ignore`

Quand l’API ne répond pas :

- `ML API indisponible - trade ignore`

---

## 5) Conseils de réglage (pratique)

- **Commence sans ML** pour valider la stratégie (mettre `Filtre IA/ML = false`).
- Active ensuite ML avec **un seuil bas** (0.20) et augmente progressivement :
  - Seuil plus haut = moins de trades, en théorie meilleure qualité (à vérifier)
  - Seuil plus bas = plus de trades, plus proche du bot “brut”

---

## 6) Notes VPS / réseau

- Si ton VPS est derrière un firewall strict, ouvre le port et teste depuis l’extérieur.
- Pour la prod, privilégie HTTPS via un reverse proxy (Nginx) et un domaine.

---

## 7) Fichiers et points techniques (référence)

- **Paramètres ML du bot** : `Algo 2026/Algo 2026.cs`
  - `UseMLFilter`
  - `MLPredictUrl`
  - `MLMinProbability`
- **Appel API ML** : `Algo 2026/Algo2026.ML.cs`
  - `POST {MLPredictUrl}/predict`
  - Header : `Content-Type: application/json`
  - Lit `win_probability` dans la réponse JSON
- **Moment du filtrage** : `Algo 2026/Algo2026.Execution.cs` (avant `ExecuteMarketOrder`)

