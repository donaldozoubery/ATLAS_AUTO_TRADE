# Vérification SL / TP — Algo 2026

## 1. Où sont calculés SL et TP

| Étape | Fichier | Méthode | Rôle |
|-------|---------|---------|------|
| Calcul en **prix** | `Algo2026.RiskManager.cs` | `CalculateSL(direction)` | Niveau SL en prix (Ask − pips pour Buy, Bid + pips pour Sell) |
| Calcul en **prix** | `Algo2026.RiskManager.cs` | `CalculateTP(direction, sl)` | Niveau TP en prix à partir de la distance SL × RR min |
| Utilisation | `Algo2026.Strategy.cs` | `EvaluateEntrySignal()` | Appelle CalculateSL puis CalculateTP, remplit `signal.SL` et `signal.TP` (prix) |
| Envoi au broker | `Algo2026.Execution.cs` | `ExecuteTrade(signal)` | Passe **SL et TP en pips** à `ExecuteMarketOrder` |

---

## 2. Formules utilisées

### Stop Loss (prix)

- **Paramètre** : `SL en Pips` = `SLInputPips` (ex. 200).
- **Distance en prix** : `fixeDistance = SLInputPips * Symbol.PipSize`
- **Buy** : `SL = Symbol.Ask - fixeDistance`
- **Sell** : `SL = Symbol.Bid + fixeDistance`

Donc le SL est **fixe en pips** par rapport au prix d’entrée (Ask pour Buy, Bid pour Sell).

### Take Profit (prix)

- **Distance SL** (pour le calcul du RR) :
  - Buy : `slDistance = |Ask - sl|`
  - Sell : `slDistance = |Bid - sl|` (corrigé pour être cohérent avec l’entrée Sell)
- **RR minimum** : selon le mode (Scalp 1.0, Intraday 1.5, Swing 2.0) = `GetModeMinRR()`
- **TP** :
  - Buy : `TP = Ask + slDistance * minRR`
  - Sell : `TP = Bid - slDistance * minRR`

Donc le TP est dérivé du **même SL en pips** et du **RR minimum du mode**.

---

## 3. Ce qui est envoyé à cTrader

L’API `ExecuteMarketOrder` attend **SL et TP en pips** (pas en prix).

Dans `Algo2026.Execution.cs` :

```csharp
double slPips = SLInputPips;                    // ex. 200
double tpPips = slPips * GetModeMinRR();        // ex. 200 * 1.5 = 300
ExecuteMarketOrder(..., slPips, tpPips);
```

- **SL** = `SLInputPips` (valeur du paramètre).
- **TP** = `SLInputPips * GetModeMinRR()` (même base en pips, multipliée par le RR du mode).

Les niveaux **en prix** (`signal.SL`, `signal.TP`) servent au debug, au log et à l’enregistrement du trade, mais **ce sont bien les pips** qui sont envoyés au broker.

---

## 4. Correction effectuée

- **Avant** : Pour un **Sell**, la distance SL pour le TP était calculée avec `|Ask - sl|`, alors que l’entrée Sell est au **Bid**. Cela faussait légèrement le TP (et le RR réel) en cas de spread non nul.
- **Après** : Pour **Sell**, on utilise `|Bid - sl|` pour `slDistance` dans `CalculateTP`, pour rester cohérent avec l’entrée au Bid.

---

## 5. Résumé

| Élément | Fixation |
|--------|----------|
| **SL** | Paramètre **SL en Pips** → converti en prix pour les calculs, envoyé en **pips** à l’ordre. |
| **TP** | Déduit du **même SL (en pips)** et du **RR minimum** du mode → envoyé en **pips** à l’ordre (`slPips * GetModeMinRR()`). |
| **Cohérence** | SL et TP envoyés au broker sont toujours en **pips** ; les prix (signal.SL/TP) sont utilisés pour log et trailing. |
