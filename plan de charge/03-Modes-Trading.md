# ⏱️ PILIER 3 — MODES DE TRADING

## Objectif
Implémenter les trois modes de trading distincts avec des règles spécifiques pour chaque.

---

## Modes disponibles

### 🔥 MODE SCALP

#### Configuration
- [ ] **Timeframe** : M1 / M5
- [ ] **Sessions** : London + New York uniquement
- [ ] **Max trades** : 3 trades / session
- [ ] **Spread** : < seuil strict (à définir)

#### Objectif
> **Précision, pas volume**

#### Paramètres recommandés
- [ ] Risque par trade : 0.25–0.5%
- [ ] RR minimum : ≥ 1:1

---

### ⚔️ MODE INTRADAY (MODE PRINCIPAL)

#### Configuration
- [ ] **Timeframe** : M15 / M30
- [ ] **Max trades** : 1 à 2 trades max / jour
- [ ] **Mode** : Par défaut du bot

> **💡 C'est le cœur du bot 2026**

#### Paramètres recommandés
- [ ] Risque par trade : 0.5%
- [ ] RR minimum : ≥ 1:2

---

### 🧘 MODE SWING

#### Configuration
- [ ] **Timeframe** : H1 / H4
- [ ] **Stops** : Larges
- [ ] **TP** : Ambitieux
- [ ] **Fréquence** : Peu de trades

> **⚠️ À activer seulement après validation intraday**

#### Paramètres recommandés
- [ ] Risque par trade : 0.75–1%
- [ ] RR minimum : ≥ 1:3

---

## Sessions de trading

### Sessions actives
- [ ] **London** : 08:00 – 12:00 GMT
- [ ] **New York** : 13:00 – 17:00 GMT

### Sessions swing
- [ ] **Tout le temps** — Selon conditions de marché

---

## Tests de validation

### Test 1 : Mode Scalp
- [ ] Valider les entrées sur M1/M5
- [ ] Tester la limite de 3 trades/session
- [ ] Vérifier le spread maximum
- [ ] Confirmer le RR ≥ 1:1

### Test 2 : Mode Intraday
- [ ] Valider les entrées sur M15/M30
- [ ] Tester la limite de 2 trades/jour
- [ ] Confirmer le RR ≥ 1:2
- [ ] Vérifier que c'est bien le mode par défaut

### Test 3 : Mode Swing
- [ ] Valider les entrées sur H1/H4
- [ ] Tester les stops larges
- [ ] Confirmer le RR ≥ 1:3
- [ ] Vérifier le faible nombre de trades

### Test 4 : Transitions
- [ ] Tester le passage intraday → swing
- [ ] Valider les conditions d'activation swing
- [ ] Confirmer que scalp ne se mélange pas aux autres

---

## Checklist d'implémentation

### Phase 1 : Structure des modes
- [ ] Créer l'énumération des modes (Scalp, Intraday, Swing)
- [ ] Implémenter la configuration par défaut (Intraday)
- [ ] Ajouter le sélecteur de mode manuel/automatique

### Phase 2 : Paramètres par mode
- [ ] Définir les timeframes par mode
- [ ] Implémenter les limites de trades (session/jour)
- [ ] Ajouter les contrôles de spread

### Phase 3 : Validation
- [ ] Créer les conditions d'activation pour chaque mode
- [ ] Implémenter les règles RR par mode
- [ ] Ajouter les guards (interdiction swing avant validation intraday)

---

## Amélioration continue

### Métriques à suivre
- [ ] **Profit par mode** — Comparer la performance
- [ ] **Winrate par mode** — Identifier le plus profitable
- [ ] **Temps moyen par trade** — Optimiser l'efficacité

### Ajustements possibles
- [ ] Ajuster les limites de trades si trop/peu d'opportunités
- [ ] Raffiner les timeframes selon les résultats
- [ ] Tester des hybrides (scalp+intraday)

---

## Retour au [Index](00-Index.md)
