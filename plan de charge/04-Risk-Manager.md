# 💣 PILIER 4 — RISK MANAGER

## Objectif
Implémenter une gestion du risque de niveau professionnel (compatible Prop Firm comme FTMO).

---

## Règles fixes (non négociables)

### Risque par trade

| Mode | Risque max |
|------|------------|
| [ ] Scalp | 0.25–0.5% |
| [ ] Intraday | 0.5% |
| [ ] Swing | 0.75–1% |

### Stop Loss (SL)
- [ ] **SL obligatoire** — Toujours présent
- [ ] Pas de trade sans SL défini

### Risk-Reward minimum

| Mode | RR minimum |
|------|------------|
| [ ] Scalp | ≥ 1:1 |
| [ ] Intraday | ≥ 1:2 |
| [ ] Swing | ≥ 1:3 |

---

## 🛑 Coupe-circuits intelligents

### 1️⃣ Limite journalière
- [ ] **2 pertes consécutives → STOP JOURNALIER**
- [ ] Le bot s'arrête pour la journée

### 2️⃣ Drawdown journalier
- [ ] **Drawdown journalier > seuil → BOT OFF**
- [ ] Seuil à définir (ex: 2-3%)

### 3️⃣ Drawdown global
- [ ] **Drawdown global max → arrêt total**
- [ ] Seuil critique (ex: 10%)

---

## Principe fondamental

> **Le bot survit avant de gagner**
> 
> C'est exactement ce que veulent FTMO et les prop firms.

---

## Tests de validation

### Test 1 : Risque par trade
- [ ] Valider que le risque ne dépasse pas 0.5% en intraday
- [ ] Tester le calcul de taille de position
- [ ] Confirmer l'application du risque par mode

### Test 2 : Stop Loss
- [ ] Vérifier que tout trade a un SL
- [ ] Tester le placement logique du SL (pas au milieu)
- [ ] Confirmer le RR minimum

### Test 3 : Coupe-circuits
- [ ] Simuler 2 pertes consécutives → bot OFF
- [ ] Tester le drawdown journalier
- [ ] Valider le drawdown global

### Test 4 : Prop Firm
- [ ] Vérifier la conformité avec les règles FTMO
- [ ] Tester les limites de drawdown journalier
- [ ] Confirmer le respect des règles de risque

---

## Checklist d'implémentation

### Phase 1 : Calcul du risque
- [ ] Implémenter le calcul de taille de position
- [ ] Ajouter le risque par mode
- [ ] Valider le RR minimum avant entrée

### Phase 2 : Stop Loss
- [ ] Créer le placement logique du SL
- [ ] Implémenter le buffer (0.2-0.5 ATR)
- [ ] Ajouter la validation SL obligatoire

### Phase 3 : Coupe-circuits
- [ ] Compteur de pertes consécutives
- [ ] Calcul du drawdown journalier
- [ ] Calcul du drawdown global
- [ ] Logique d'arrêt automatique

### Phase 4 : Conformité
- [ ] Paramètres ajustables (seuils)
- [ ] Logging des arrêts
- [ ] Notifications (si possible)

---

## Amélioration continue

### Métriques à suivre
- [ ] **Max drawdown** — Valeur maximale atteinte
- [ ] **Nombre d'arrêts** — Fréquence des coupe-circuits
- [ ] **Récupération** — Temps pour revenir au peak

### Optimisations possibles
- [ ] Ajuster les seuils si trop d'arrêts
- [ ] Raffiner le buffer SL selon la volatilité
- [ ] Tester des règles plus strictes/progressives

---

## Retour au [Index](00-Index.md)
