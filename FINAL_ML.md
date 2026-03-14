## Final ML — Déployer l’API ML sur un VPS (Algo2026)

Ce guide explique comment **héberger l’API de prédiction** (`ml/predict_api.py`) sur un VPS et la rendre accessible au bot cTrader.

---

## Prérequis

- **VPS Windows ou Linux**
- **Python 3.10+** (idéalement 3.11/3.12)
- Accès réseau entrant sur un port (ex: **5000** ou **80/443**)
- Les fichiers du dossier `ml/` :
  - `predict_api.py`
  - `train_model.py`
  - `requirements.txt`
  - **+ tes fichiers modèle**: `algo2026_model.pkl` et `algo2026_meta.pkl` (générés par `train_model.py`)

---

## Étape 1 — Installer les dépendances Python

Place-toi dans le dossier `ml/` sur le VPS.

### Windows (PowerShell)

```powershell
cd C:\chemin\vers\Algo 2026\ml
python -m pip install -r requirements.txt
```

### Linux (bash)

```bash
cd /opt/algo2026/ml
python3 -m pip install -r requirements.txt
```

---

## Étape 2 — Entraîner (ou copier) le modèle

Tu as 2 options :

- **Option A (recommandé)** : copier `algo2026_model.pkl` et `algo2026_meta.pkl` depuis ta machine vers le VPS.
- **Option B** : réentraîner sur le VPS si tu y as `Algo2026_features.csv`.

### Réentraîner sur le VPS

```bash
python train_model.py
```

À la fin tu dois obtenir :
- `algo2026_model.pkl`
- `algo2026_meta.pkl`

---

## Étape 3 — Lancer l’API

Toujours dans `ml/` :

```bash
python -m uvicorn predict_api:app --host 0.0.0.0 --port 5000
```

### Vérification rapide

Depuis le VPS :

```bash
curl http://127.0.0.1:5000/health
```

Réponse attendue :

```json
{"status":"ok"}
```

---

## Étape 4 — Ouvrir le firewall du VPS

### Windows Server

- Autoriser un port entrant TCP **5000** (ou le port choisi).

### Linux (exemple UFW)

```bash
sudo ufw allow 5000/tcp
sudo ufw status
```

---

## Étape 5 — URL publique à utiliser côté bot

Tu vas renseigner dans le bot :

- `MLPredictUrl = http://IP_DU_VPS:5000`

Exemples :
- `http://203.0.113.10:5000`
- ou avec un DNS : `http://ml.mondomaine.com:5000`

---

## (Optionnel) Production propre (recommandé)

### A) Utiliser un reverse proxy (Nginx) en 80/443

Objectif : exposer l’API en HTTPS et éviter d’ouvrir un port exotique.

Schéma :
- Internet → `https://ml.mondomaine.com` → Nginx → `http://127.0.0.1:5000`

### B) Démarrage automatique (service)

#### Linux (systemd)

Créer `/etc/systemd/system/algo2026-ml.service` :

```ini
[Unit]
Description=Algo2026 ML API
After=network.target

[Service]
WorkingDirectory=/opt/algo2026/ml
ExecStart=/usr/bin/python3 -m uvicorn predict_api:app --host 0.0.0.0 --port 5000
Restart=always

[Install]
WantedBy=multi-user.target
```

Puis :

```bash
sudo systemctl daemon-reload
sudo systemctl enable --now algo2026-ml
sudo systemctl status algo2026-ml
```

#### Windows (simple)

Le plus simple est de lancer la commande au démarrage via :
- Planificateur de tâches (Task Scheduler)
- ou un outil de service (NSSM) si tu veux quelque chose de “propre”.

---

## Dépannage

- **Erreur `422 Unprocessable Entity`** :
  - Le bot n’envoie pas les champs attendus, ou le `Content-Type` est manquant.
  - Sur ce projet, le bot envoie `Content-Type: application/json` et doit recevoir `win_probability`.

- **Le modèle n’est pas trouvé** :
  - `algo2026_model.pkl` / `algo2026_meta.pkl` absents dans `ml/`.
  - Relancer `python train_model.py` ou recopier les `.pkl`.

- **Le bot ne peut pas joindre le VPS** :
  - Firewall / port fermé / IP incorrecte.
  - Tester depuis un autre PC : `curl http://IP:5000/health`.

