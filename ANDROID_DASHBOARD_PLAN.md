### Projet appli Android – Dashboard investisseur pour Algo2026

Ce document décrit le plan pour créer une appli Android (.apk) permettant aux investisseurs de **visualiser** les performances du bot Algo2026 (entrées, trades, historique, analyse, MM/risque), **sans pouvoir trader** ni modifier le bot.

---

### 1. Choix de la source de données

**Contexte :**

- Le bot Algo2026 tourne déjà **en cloud** (pas de fichiers CSV locaux).  
- On souhaite une appli Android **investisseur** (lecture seule), la plus proche possible du **temps réel**.

**Options étudiées :**

- **Open API cTrader (temps réel)**  
  - Avantages :  
    - Accès direct aux **positions**, **historique**, **équité**, **balance**, etc.  
    - Compatible avec une exécution du bot sur le cloud (cTrader ID + compte).  
  - Inconvénients :  
    - Nécessite un **service backend connecté en continu** à l’API cTrader (authentification, events, reconnections).

- **CSV / rapports générés par le bot**  
  - Non adapté ici : pas de fichiers CSV disponibles sur le cloud actuel.

**Choix validé pour la V1 :**

- **Source unique : Open API cTrader**.  
- Le backend jouera le rôle de “proxy” entre cTrader et l’appli Android :
  - Connexion à cTrader Open API avec ton compte.  
  - Lecture des données (positions, historique, stats) et exposition via une API REST **lecture seule**.

**Conséquence technique :**

- Un **backend** sera connecté à Open API cTrader (websocket / TCP selon le SDK choisi).  
- Il transformera les messages Open API en **objets métier** simples (trades, stats, equity curve).  
- L’appli Android consommera ces objets via une **API REST** sécurisée (lecture seule).

---

### 2. Schéma minimal d’API (à définir / implémenter)

**Endpoints envisagés :**

- `GET /api/investor/summary`  
  - Résumé : balance initiale/actuelle, profit net, winrate, max DD, RR moyen, nb trades.

- `GET /api/investor/trades`  
  - Liste paginée des trades (avec filtres par date, type, statut).

- `GET /api/investor/equity-curve`  
  - Points de la courbe d’équité (date, equity).

- `GET /api/investor/risk-mm`  
  - Statistiques de risque et MM (risque par trade, pertes consécutives, DD observé vs max, etc.).

Tous les endpoints sont **lecture seule** (aucune action de trading).

---

### 3. Squelette backend (à faire)

- **Technologie possible** :  
  - C# (.NET 6 minimal API) **ou** Node.js (Express/Fastify).  
- **Responsabilités** :  
- Se connecter à **cTrader Open API** (via SDK officiel ou client custom).
- Récupérer : comptes, positions ouvertes, historique de trades, équité/balance, puis transformer en objets simples (trades, stats, equity curve).
  - Exposer l’API REST lecture seule décrite plus haut.  
  - Gérer une simple authentification (token ou login/mot de passe).

---

### 4. Squelette appli Android (à faire)

**Écrans prévus :**

- **Dashboard**  
  - Profit net, winrate, DD, courbe d’équité simplifiée.

- **Trades**  
  - Liste des trades, détail par trade.

- **Historique / Analyse**  
  - Statistiques par période, distribution des R, jours gagnants/perdants.

- **Risque / MM**  
  - Règles du bot, respect des limites, résumé PropFirm.

**Contraintes :**

- L’app n’a **aucun bouton** de passage d’ordres ou de modification de paramètres.  
- Accès uniquement en **lecture** sur l’API backend.

---

### 5. Prochaines étapes

1. **[FAIT]** Valider le choix de la source de données → **Open API cTrader**.  
2. Définir le **format JSON exact** retourné par chaque endpoint (`summary`, `trades`, `equity-curve`, `risk-mm`) à partir des données Open API.  
3. Choisir le **SDK Open API** (C# ou Node) et esquisser la connexion (auth, souscription aux flux).  
4. Mettre en place un **backend minimal** (ex. .NET 6 minimal API) qui se connecte à Open API, lit quelques données de test et les expose en JSON.  
5. Créer un prototype d’app Android qui consomme ces endpoints et affiche les premières infos (écran Dashboard + Trades).

