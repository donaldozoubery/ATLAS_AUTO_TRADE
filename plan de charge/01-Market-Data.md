# 📊 PILIER 1 — MARKET DATA

## Objectif
Collecter et gérer les données de marché nécessaires au fonctionnement du bot de trading.

---

## Données nécessaires (strict minimum)

- [ ] **OHLC** — Données de prix (Open, High, Low, Close)
- [ ] **Volume** — Volume réel ou tick volume
- [ ] **Spread** — Spread en temps réel
- [ ] **Timeframes** — Hiérarchisation HTF + LTF

---

## Sources recommandées

### Forex / Gold
- [ ] **cTrader Open API** — Top fiabilité (prioritaire)
- [ ] **MT5** — Acceptable mais moins propre

### Crypto / Actions
- [ ] **Hors scope** — Focus sur XAUUSD uniquement

---

## 🎯 Décision clé
> Un bot performant est mono-marché ou très peu multi-marchés
> **XAUUSD = priorité absolue**

---

## Timeframes à implémenter

### HTF (Higher Timeframe) — Analyse de contexte
- [ ] **D1** — Daily pour tendance principale
- [ ] **H4** — 4 heures pour tendance secondaire

### MTF (Middle Timeframe) — Zones
- [ ] **H1** — Heures pour structures intermédiaires
- [ ] **M15** — 15 minutes pour triggers

### LTF (Lower Timeframe) — Entrées
- [ ] **M5** — 5 minutes pour scalping
- [ ] **M1** — 1 minute pour scalping ultra-court

---

## Tests de validation

### Test 1 : Qualité des données
- [ ] Vérifier que les données OHLC sont complètes
- [ ] Valider l'absence de gaps importants
- [ ] Confirmer la précision des timestamps

### Test 2 : Latence
- [ ] Mesurer le temps de récupération des données
- [ ] Vérifier que la latence est acceptable (< 100ms pour données temps réel)

### Test 3 : Sources alternatives
- [ ] Tester basculement automatique si source principale fail
- [ ] Valider la cohérence des données entre sources

---

## Checklist d'implémentation

### Phase 1 : Setup initial
- [ ] Configurer la connexion API principale (cTrader)
- [ ] Implémenter la récupération des données OHLC
- [ ] Mettre en place le cache local des données

### Phase 2 : Données avancées
- [ ] Intégrer le volume/tick volume
- [ ] Calculer et stocker le spread en temps réel
- [ ] Implémenter le multi-timeframe

### Phase 3 : Optimisation
- [ ] Réduire la latence de récupération
- [ ] Ajouter la gestion des déconnexions
- [ ] Implémenter le backup de données

---

## Amélioration continue

### Métriques à suivre
- [ ] **Uptime** — Pourcentage de temps avec données disponibles
- [ ] **Latence moyenne** — Temps de réponse de l'API
- [ ] **Qualité des données** — Taux d'erreur dans les données

### Actions correctives
- [ ] Ajuster la fréquence de récupération si latence trop élevée
- [ ] Implémenter des redundances si uptime < 99.5%
- [ ] Mettre à jour vers de nouvelles versions d'API si disponibles

---

## Retour au [Index](00-Index.md)
