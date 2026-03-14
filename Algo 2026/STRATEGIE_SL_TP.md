# Comment le bot choisit et place le SL et le TP (niveau stratégie)

## 1. Où ça se décide

Tout se passe dans **EvaluateEntrySignal()** (`Algo2026.Strategy.cs`) :

1. Le bot a déjà décidé **le sens** du trade : **Buy** ou **Sell** (via `_htfTrend`).
2. Il appelle alors **CalculateSL(direction)** puis **CalculateTP(direction, sl)**.
3. Les niveaux **SL** et **TP** (en prix) sont mis dans le signal : `result.SL`, `result.TP`.
4. Ce signal est ensuite utilisé pour **valider le RR** puis **exécuter l’ordre** (SL/TP envoyés en pips au broker).

Donc, au niveau stratégie :
- le **choix** du SL/TP = paramètres (pips, mode) + formules dans RiskManager ;
- le **placement** = remplir le signal en stratégie, puis envoyer les pips en exécution.

---

## 2. Choix du Stop Loss (SL)

- **Qui décide ?**  
  La stratégie ne “choisit” pas une logique (type ATR, structure, etc.) : elle utilise **un seul paramètre** du bot.

- **Paramètre utilisé** : **« SL en Pips »** (`SLInputPips`).

- **Comment c’est placé** (dans `CalculateSL`, RiskManager) :
  - **Buy** : SL = **Ask − (SLInputPips × PipSize)** → sous le prix d’entrée.
  - **Sell** : SL = **Bid + (SLInputPips × PipSize)** → au-dessus du prix d’entrée.

Donc au niveau stratégie : **le bot place le SL à X pips du prix d’entrée**, X = « SL en Pips ». Pas de choix selon la structure du marché ou les chandeliers, uniquement ce paramètre fixe.

---

## 3. Choix du Take Profit (TP)

- **Qui décide ?**  
  La stratégie impose un **ratio Risk-Reward minimum** selon le **mode** (Scalp / Intraday / Swing). Le TP est dérivé du SL pour respecter ce RR.

- **Paramètres utilisés** :
  - **SL** : même que ci-dessus (distance = `SLInputPips`).
  - **RR minimum du mode** : `GetModeMinRR()`  
    - Scalp → `MinRRScalp` (ex. 1.0)  
    - Intraday → `MinRRIntraday` (ex. 1.5)  
    - Swing → `MinRRSwing` (ex. 2.0)

- **Comment c’est placé** (dans `CalculateTP`, RiskManager) :
  - On calcule la **distance entrée → SL** (en prix) :
    - Buy : `|Ask - sl|`
    - Sell : `|Bid - sl|`
  - **Distance TP** = cette distance × **GetModeMinRR()**.
  - **Buy** : TP = **Ask + distance_TP**.
  - **Sell** : TP = **Bid − distance_TP**.

Donc au niveau stratégie : **le bot place le TP à (distance SL × RR min) du prix d’entrée**, avec un RR min qui dépend du mode. Pas de TP “à un niveau technique” (résistance, etc.), uniquement dérivé du SL et du mode.

---

## 4. Résumé en chaîne (stratégie → placement)

| Étape | Où | Ce qui est choisi / placé |
|-------|-----|----------------------------|
| 1 | Stratégie | Sens du trade (Buy/Sell) = `_htfTrend`. |
| 2 | Stratégie | Appel `CalculateSL(direction)` → niveau **SL en prix** (fixe en pips). |
| 3 | Stratégie | Appel `CalculateTP(direction, sl)` → niveau **TP en prix** (SL × RR du mode). |
| 4 | Stratégie | `result.SL` et `result.TP` remplis → signal prêt. |
| 5 | RiskManager | `ValidateRiskReward(signal)` vérifie que le RR du signal ≥ RR min. |
| 6 | Execution | Envoi au broker : **SL = SLInputPips**, **TP = SLInputPips × GetModeMinRR()** (en pips). |

En résumé : **au niveau stratégie**, le bot ne “cherche” pas un niveau de SL/TP sur le graphique ; il **fixe** le SL avec « SL en Pips » et **place** le TP pour respecter le RR minimum du mode (Scalp / Intraday / Swing).
