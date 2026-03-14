# 🧠 PILIER 2 — STRATEGY ENGINE

## Objectif
Implémenter le moteur de stratégie de trading basé sur la logique **Tendance → Pullback → Confirmation**.

---

## Logique retenue

> **TENDANCE → PULLBACK → CONFIRMATION**

### Pourquoi cette logique ?
- [ ] Fonctionne en scalp, intraday ET swing
- [ ] Très robuste sur XAUUSD
- [ ] Facile à backtester
- [ ] Compréhensible humainement

---

## ❌ Ce qu'on supprime

- [ ] **Mean reversion** — Trop instable sur Gold
- [ ] **Trop d'indicateurs empilés** — Bruit excessif
- [ ] **Logiques contradictoires** — Confusion dans les signaux

---

## 🧠 STRATEGY CORE — VERSION DÉFINITIVE

### 1️⃣ Détection du régime de marché (OBLIGATOIRE)

Avant tout trade, le bot pose cette question :
> **Le marché est-il exploitable ?**

#### Conditions requises :
- [ ] **EMA 50 ≠ EMA 200** — Pas collées (distance minimale requise)
- [ ] **ADX ou volatilité > seuil** — Force de tendance suffisante
- [ ] **Pas de range serré** — Éviter les marchés latéraux

#### Règle critique :
- [ ] **Si range → bot OFF**
- [ ] Cette étape évite **70 % des pertes inutiles**

---

### 2️⃣ Filtre de tendance (HTF)

#### Indicateurs à utiliser (un seul choix) :
- [ ] **EMA 50 / EMA 200** — Simple et efficace
- [ ] **SuperTrend** — Alternative moderne

#### Règle en béton :
- [ ] **Le bot ne trade JAMAIS contre la HTF**

---

### 3️⃣ Zone d'intervention

#### Une seule zone autorisée :
- [ ] **Pullback sur zone dynamique**
- [ ] **EMA 50**
- [ ] **VWAP** — PRIORITAIRE sur Gold

#### Règle :
- [ ] **Pas de zone = pas de trade**
- [ ] **Pas de FOMO algorithmique**

---

### 4️⃣ Trigger d'entrée (LTF)

#### Entrée uniquement si :
- [ ] **Rejet clair** — Mèche + clôture
- [ ] **Break & retest validé** — Structure confirmée
- [ ] **Momentum aligné avec HTF** — Direction correcte

#### Règle :
- [ ] **1 seule bougie = pas une entrée**
- [ ] Il faut une structure, pas un tic de marché

---

## Tests de validation

### Test 1 : Détection de régime
- [ ] Backtest sur 12+ mois de données XAUUSD
- [ ] Valider que le bot se désactive en range
- [ ] Confirmer la détection des tendances haussières/baissières

### Test 2 : Filtre de tendance
- [ ] Vérifier que les trades vont dans le sens HTF
- [ ] Tester les faux signaux en range
- [ ] Valider le choix EMA vs SuperTrend

### Test 3 : Zones
- [ ] Confirmer que les entrées se font sur les zones VWAP/EMA
- [ ] Vérifier l'absence d'entrées hors zone
- [ ] Tester la robustesse des zones sur différentes périodes

### Test 4 : Triggers
- [ ] Valider les signaux de rejet (pin bar, engulfing)
- [ ] Tester le break & retest
- [ ] Confirmer le alignement momentum HTF/LTF

---

## Checklist d'implémentation

### Phase 1 : Détection de régime
- [ ] Implémenter le calcul EMA 50 et EMA 200
- [ ] Ajouter le calcul ADX/volatility
- [ ] Créer la logique range detection
- [ ] Implémenter le bot OFF en range

### Phase 2 : Filtre de tendance
- [ ] Ajouter EMA ou SuperTrend
- [ ] Implémenter la direction de tendance HTF
- [ ] Créer le filtre anti-contre-tendance

### Phase 3 : Zones et triggers
- [ ] Implémenter VWAP et EMA 50 comme zones
- [ ] Ajouter les reconnaisances de chandeliers (rejet, engulfing)
- [ ] Créer la logique break & retest
- [ ] Valider l'alignement momentum

---

## Amélioration continue

### Métriques à suivre
- [ ] **Winrate** par type de signal
- [ ] **Profit factor** par régime de marché
- [ ] **Nombre de trades évités** par le filtre range

### Optimisations possibles
- [ ] Ajuster le seuil ADX si trop de faux signaux
- [ ] Tester VWAP vs EMA selon les conditions de marché
- [ ] Raffiner les triggers si winrate < 50%

---

## Retour au [Index](00-Index.md)
