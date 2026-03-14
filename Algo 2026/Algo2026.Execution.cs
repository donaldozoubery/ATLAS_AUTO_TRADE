using System;
using cAlgo.API;

namespace cAlgo.Robots
{
    /// <summary>
    /// Exécution des ordres : calcul du volume, envoi de l'ordre, enregistrement.
    /// </summary>
    public partial class Algo2026
    {
        /// <summary>
        /// Exécute un trade marché si le signal est valide et enregistre le trade.
        /// </summary>
        private void ExecuteTrade(EntrySignal signal)
        {
            if (!signal.IsValid)
                return;

            // Volume et spread pour le filtre ML et les vérifications
            double spreadPips = Symbol.Spread / Symbol.PipSize;
            double riskAmount = Account.Balance * (GetModeRiskPercent() / 100);
            double volume = CalculatePositionSize(riskAmount);

            // Filtre IA/ML : appeler l'API et ne trader que si proba Win >= seuil
            if (UseMLFilter)
            {
                double winProb = CallMLPredict(signal, volume);
                if (winProb < 0)
                {
                    if (DebugMode && _tickCount % 100 == 0)
                        Print("ML API indisponible - trade ignore");
                    return;
                }
                if (winProb < MLMinProbability)
                {
                    if (DebugMode)
                        Print("ML filtre: proba Win {0:F2} < seuil {1:F2} - trade ignore", winProb, MLMinProbability);
                    return;
                }
            }

            // Vérifier le spread avant d'entrer
            if (spreadPips > MaxSpreadPips)
            {
                if (DebugMode && _tickCount % 100 == 0)
                    Print("Spread trop large: {0:F1} pips > {1} pips", spreadPips, MaxSpreadPips);
                return;
            }

            if (volume < Symbol.VolumeInUnitsMin)
            {
                Print("Volume trop petit: {0} < {1}", volume, Symbol.VolumeInUnitsMin);
                return;
            }

            TradeType tradeType = _htfTrend == TradeDirection.Buy ? TradeType.Buy : TradeType.Sell;

            // cTrader attend le SL et le TP en PIPS (pas en prix) pour ExecuteMarketOrder
            double slPips = SLInputPips;
            double tpPips = slPips * GetModeMinRR();

            if (DebugMode)
            {
                double slPriceDistance = Math.Abs(signal.EntryPrice - signal.SL);
                double tpPriceDistance = Math.Abs(signal.TP - signal.EntryPrice);
                double rrSignal = slPriceDistance > 0 ? tpPriceDistance / slPriceDistance : 0;
                double slDollarValue = slPriceDistance * Symbol.PipValue * volume * 100;
                Print("Tentative trade: {0} {1} units | SL:{2} pips TP:{3} pips RR_signal:{4:F2} | SL_prix:{5} TP_prix:{6} | SL_estime:${7}",
                    tradeType == TradeType.Buy ? "BUY" : "SELL",
                    (long)volume,
                    slPips,
                    tpPips,
                    rrSignal,
                    signal.SL,
                    signal.TP,
                    slDollarValue);
            }

            var result = ExecuteMarketOrder(tradeType, SymbolName, (long)volume, "Bot2026", slPips, tpPips);

            if (result.IsSuccessful)
            {
                _lastTradeTime = Server.Time;
                var pos = result.Position;
                // Utiliser SL/TP réels du broker quand disponibles (cohérent backtest / logs)
                double slToRecord = pos.StopLoss ?? signal.SL;
                double tpToRecord = pos.TakeProfit ?? signal.TP;
                double entrySpreadPips = Symbol.Spread / Symbol.PipSize;
                RecordTrade(pos, signal.Type, slToRecord, tpToRecord, riskAmount, entrySpreadPips);
                _tradesToday++;

                if (_currentMode == TradingMode.Scalp)
                    _scalpTradesSession++;

                double entry = pos.EntryPrice;
                double slDist = Math.Abs(entry - slToRecord);
                double tpDist = Math.Abs(tpToRecord - entry);
                double rrActual = slDist > 0 ? tpDist / slDist : 0;
                Print("TRADE EXECUTE: {0} {1} @ Entry:{2:F2} SL:{3:F2} TP:{4:F2} RR:{5:F2} | Regime:{6} Trend:{7}",
                    tradeType == TradeType.Buy ? "BUY" : "SELL",
                    volume,
                    entry,
                    slToRecord,
                    tpToRecord,
                    rrActual,
                    _currentRegime,
                    _htfTrend);
            }
            else
            {
                Print("ECHEC trade: {0}", result.Error);
            }
        }
    }
}
