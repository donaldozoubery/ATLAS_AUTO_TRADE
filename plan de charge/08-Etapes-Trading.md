# 📈 ÉTAPES DE TRADING

## Objectif
Définir les étapes détaillées du processus de trading de manière séquentielle.

---

## 🎯 Objectif global

> Identifier la tendance du jour, intervenir uniquement sur des zones à forte probabilité, avec une confirmation LTF, un SL logique, et des TP basés sur la liquidité.

---

## 📋 CONTEXTE GÉNÉRAL

### Paramètres globaux
- [ ] **Marchés** : XAUUSD + Forex majeur
- [ ] **Sessions** : London + New York (Scalp/Intraday), Tout le temps (Swing)
- [ ] **Risque max** : ≤ 1% par trade
- [ ] **Règle** : Pas de trade = position valide

---

## 1️⃣ ÉTAPE 1 — BIAIS DIRECTIONNEL

### Timeframe : D1 / H4
> **Objectif** : Identifier clairement la direction du marché du jour

### Analyse à effectuer
- [ ] Identifier Trend ou Range
- [ ] Identifier Swing High / Swing Low
- [ ] Identifier BOS (Break of Structure)
- [ ] Identifier CHOCH (Change of Character)

### Décision binaire (OBLIGATOIRE)
- [ ] **Trend haussière** → Buy only
- [ ] **Trend baissière** → Sell only
- [ ] **Range** → Setups spécifiques uniquement (mean reversion)

### Règle en béton
> **Si le biais HTF n'est pas clair → AUCUN TRADE**

> Cette étape élimine **50-60% des pertes inutiles**.

---

## 2️⃣ ÉTAPE 2 — ZONES CLÉS

### Timeframes : HTF + MTF
> **Objectif** : Savoir OÙ le prix a une raison de réagir

### Zones autorisées (utiliser 2-3 max)
- [ ] Supply / Demand
- [ ] Order block
- [ ] Zone de rejet
- [ ] Support / Résistance
- [ ] Liquidité (Swing high/low, Equal highs/lows)
- [ ] VWAP (PRIORITAIRE sur Gold)
- [ ] Moving Average clé (EMA 50 / 200)
- [ ] SuperTrend
- [ ] Confluences

> ⚠️ **Max 2-3 confluences, pas plus. Trop d'indicateurs = bruit.**

### Règle
> **Pas de zone claire = pas de trade**
> Le bot (ou toi) attend, il ne devine pas.

---

## 3️⃣ ÉTAPE 3 — TRIGGER D'ENTRÉE

### Timeframe : M15 / M5
> **Objectif** : Entrer avec précision, pas par anticipation

### ❌ Interdiction
- [ ] Entrer dès que le prix touche la zone

### ✅ Obligatoire : Confirmation LTF

#### Triggers valides (au moins 1 structure + 1 signal clair)

**Rejection candle**
- [ ] Pin bar
- [ ] Engulfing
- [ ] Avec clôture qui retourne dans la zone

**Break & Retest (M15 / M5)**
- [ ] Le prix prend les stops (haut/bas)
- [ ] Puis réintègre la zone

**Liquidity Sweep**
- [ ] Sweep des liquidity pools
- [ ] Retour vers la zone

### Définition du DP (Decision Point)
> **HTF zone + LTF sweep/rejection + retest = ENTRÉE**

> Pas les 3 = pas d'ordre.

---

## 4️⃣ ÉTAPE 4 — STOP LOSS

> **Objectif** : Invalider l'idée, pas protéger l'ego

### Placement du SL

#### BUY
- [ ] SL sous le swing low
- [ ] OU sous la zone demand

#### SELL
- [ ] SL au-dessus du swing high
- [ ] OU au-dessus de la zone supply

### Buffer obligatoire
- [ ] 0.2 – 0.5 ATR (LTF)
- [ ] OU quelques pips (selon l'actif)

### Règle clé
> Si le SL est touché mais que la structure reste valide, **le problème vient du SL, pas du setup**

---

## 5️⃣ ÉTAPE 5 — TAKE PROFIT

> **Objectif** : Prendre ce que le marché donne

### TP basés sur la structure
- [ ] Pas de TP "au hasard"
- [ ] Pas uniquement sur le ratio

### Priorité des cibles

#### TP1 : niveau proche
- [ ] Range mid
- [ ] Prior swing
- [ ] Imbalance / inefficiency

#### TP2 : prochaine liquidité
- [ ] Swing suivant
- [ ] Equal highs/lows

#### TP3 : gros niveau HTF

### Gestion professionnelle

#### À TP1
- [ ] SL → BE (Break Even)
- [ ] OU BE + spread
- [ ] OU partials

#### En range
- [ ] ❌ Pas de "home run"
- [ ] ✅ Prendre les extrêmes

---

## ⭐ BONUS — SETUP HAUTE PROBABILITÉ

### A) "SWEEP + REVERSAL" (Mean Reversion Intraday)

#### Contexte HTF
- [ ] Range
- [ ] OU pullback dans une tendance

#### Déroulement
- [ ] Le prix sweep un swing high/low (liquidity sweep)
- [ ] LTF : Engulfing/Rejection + retest

#### Entrée
- [ ] Sur le retest

#### SL
- [ ] Derrière le high/low sweepé

#### TP
- [ ] TP1 : range mid
- [ ] TP2 : côté opposé du range

> Setup très bon winrate, idéal intraday.

---

## ✅ CHECKLIST AVANT ENTRÉE (OBLIGATOIRE)

Avant chaque trade, tout doit être **OUI** :

- [ ] Trend / Range confirmé HTF ?
- [ ] Zone claire identifiée ?
- [ ] Trigger LTF présent (sweep / rejection / retest) ?
- [ ] SL sur invalidation (pas au milieu) ?
- [ ] TP sur next level / liquidité ?
- [ ] R:R ≥ 1:1.5 – 1:2 ?
- [ ] Risque ≤ 1% ?

> **Un seul "NON" → Pas de trade**

---

## Tests de validation

### Test 1 : Biais directionnel
- [ ] Confirmer détection trend/range
- [ ] Valider les décisions buy/sell only
- [ ] Tester le cas "pas de biais clair"

### Test 2 : Zones
- [ ] Valider identification des zones
- [ ] Tester le max de 2-3 confluences
- [ ] Confirmer "pas de zone = pas de trade"

### Test 3 : Triggers
- [ ] Valider les signaux de rejet
- [ ] Tester le break & retest
- [ ] Confirmer le DP complet

### Test 4 : SL/TP
- [ ] Valider le placement du SL
- [ ] Tester le buffer
- [ ] Confirmer les cibles de TP

### Test 5 : Checklist
- [ ] Vérifier tous les points de la checklist
- [ ] Tester le refus si un point non valide

---

## Retour au [Index](00-Index.md)
