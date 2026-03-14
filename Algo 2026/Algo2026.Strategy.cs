using System;
using System.Linq;
using cAlgo.API;

namespace cAlgo.Robots
{
    /// <summary>
    /// Moteur de stratégie : régime de marché, tendance HTF, zones, signaux et triggers.
    /// </summary>
    public partial class Algo2026
    {
        /// <summary>
        /// Détecte le régime de marché (Uptrend, Downtrend, Range) à partir des EMAs et de la volatilité.
        /// </summary>
        private MarketRegime DetectMarketRegime()
        {
            if (_emaFast == null || _emaSlow == null)
                return MarketRegime.Unknown;

            var emaFastValue = _emaFast.Result.LastValue;
            var emaSlowValue = _emaSlow.Result.LastValue;
            double volatility = CalculateVolatility();

            double emaDistance = Math.Abs(emaFastValue - emaSlowValue) / emaSlowValue * 100;

            if (emaDistance < EMADistanceMin * 0.3)
                return MarketRegime.Range;

            if (volatility < ADXThreshold * 0.3)
                return MarketRegime.Range;

            if (emaFastValue > emaSlowValue)
                return MarketRegime.Uptrend;
            return MarketRegime.Downtrend;
        }

        /// <summary>
        /// Calcule la volatilité normalisée (ATR en % du prix, scaled).
        /// </summary>
        private double CalculateVolatility()
        {
            if (_atr == null) return 0;

            var atr = _atr.Result.LastValue;
            var close = Bars.ClosePrices.LastValue;
            if (close == 0) return 0;

            double normalizedATR = (atr / close) * 100;
            return normalizedATR * 10;
        }

        /// <summary>
        /// Détecte la tendance HTF (Buy/Sell/None) via EMA 50 vs EMA 200 sur le TF du graphique.
        /// </summary>
        private TradeDirection DetectHTFTrend()
        {
            if (_emaFast == null || _emaSlow == null)
                return TradeDirection.None;

            var emaFastValue = _emaFast.Result.LastValue;
            var emaSlowValue = _emaSlow.Result.LastValue;

            if (emaFastValue > emaSlowValue)
                return TradeDirection.Buy;
            if (emaFastValue < emaSlowValue)
                return TradeDirection.Sell;
            return TradeDirection.None;
        }

        /// <summary>
        /// Retourne la tendance utilisée pour les signaux : HTF si Multi-Timeframe activé, sinon TF du graphique.
        /// </summary>
        private TradeDirection GetEffectiveHTFTrend()
        {
            if (UseMultiTimeframe && _emaFastHTF != null && _emaSlowHTF != null)
            {
                var emaFastValue = _emaFastHTF.Result.LastValue;
                var emaSlowValue = _emaSlowHTF.Result.LastValue;
                if (emaFastValue > emaSlowValue) return TradeDirection.Buy;
                if (emaFastValue < emaSlowValue) return TradeDirection.Sell;
                return TradeDirection.None;
            }
            return DetectHTFTrend();
        }

        /// <summary>
        /// Vérifie si le prix est dans la zone d'intervention (proche EMA 50 ou EMA 200).
        /// </summary>
        private bool IsInZone(double price)
        {
            if (_emaFast != null)
            {
                var emaValue = _emaFast.Result.LastValue;
                double emaDistance = Math.Abs(price - emaValue) / price * 100;
                if (emaDistance < ZoneDistance)
                    return true;
            }

            if (_emaSlow != null)
            {
                var emaValue = _emaSlow.Result.LastValue;
                double emaDistance = Math.Abs(price - emaValue) / price * 100;
                if (emaDistance < ZoneDistance * 2)
                    return true;
            }

            return false;
        }

        /// <summary>
        /// Évalue un signal d'entrée : tendance, régime, zone, trigger, SL/TP.
        /// </summary>
        private EntrySignal EvaluateEntrySignal()
        {
            var result = new EntrySignal { IsValid = false, Type = TriggerType.None, EntryPrice = 0, SL = 0, TP = 0 };

            if (_htfTrend == TradeDirection.None)
            {
                if (DebugMode && _tickCount % 200 == 0)
                    Print("Pas de tendance claire");
                return result;
            }

            if (_currentRegime == MarketRegime.Downtrend && _htfTrend == TradeDirection.Buy)
            {
                if (DebugMode && _tickCount % 200 == 0)
                    Print("Pas de trade: Regime Downtrend + Trend Buy = CONTRE TENDANCE");
                return result;
            }

            if (_currentRegime == MarketRegime.Uptrend && _htfTrend == TradeDirection.Sell)
            {
                if (DebugMode && _tickCount % 200 == 0)
                    Print("Pas de trade: Regime Uptrend + Trend Sell = CONTRE TENDANCE");
                return result;
            }

            var currentPrice = Symbol.Bid;

            // Stratégie : pas de zone = pas de trade (pullback sur EMA 50 / zone)
            if (!IsInZone(currentPrice))
            {
                if (DebugMode && _tickCount % 300 == 0)
                    Print("Pas dans zone - prix: {0}", currentPrice);
                return result;
            }

            var trigger = DetectTrigger();
            if (trigger == TriggerType.None)
                trigger = TriggerType.BreakAndRetest;

            double sl, tp;
            // Prix d'entrée cohérent avec SL/TP : Ask pour Buy (exécution au Ask), Bid pour Sell (exécution au Bid)
            double entryPriceForSignal = _htfTrend == TradeDirection.Buy ? Symbol.Ask : Symbol.Bid;
            if (_htfTrend == TradeDirection.Buy)
            {
                sl = CalculateSL(TradeDirection.Buy);
                tp = CalculateTP(TradeDirection.Buy, sl);
            }
            else
            {
                sl = CalculateSL(TradeDirection.Sell);
                tp = CalculateTP(TradeDirection.Sell, sl);
            }

            if (sl <= 0 || tp <= 0)
            {
                if (DebugMode && _tickCount % 300 == 0)
                    Print("SL/TP invalide: SL={0}, TP={1}", sl, tp);
                return result;
            }

            result.IsValid = true;
            result.Type = trigger;
            result.EntryPrice = entryPriceForSignal;
            result.SL = sl;
            result.TP = tp;
            return result;
        }

        /// <summary>
        /// Détecte le type de trigger d'entrée (rejet, break & retest).
        /// </summary>
        private TriggerType DetectTrigger()
        {
            var bars = Bars;
            if (bars.Count < 5)
                return TriggerType.None;

            var lastBar = bars.Last(1);
            var secondLastBar = bars.Last(2);

            if (IsRejectionCandle(lastBar, secondLastBar))
                return TriggerType.RejectionCandle;
            if (IsBreakAndRetest())
                return TriggerType.BreakAndRetest;

            return TriggerType.BreakAndRetest;
        }

        /// <summary>
        /// Détecte une bougie de rejet (pin bar ou engulfing).
        /// </summary>
        private bool IsRejectionCandle(Bar lastBar, Bar secondLastBar)
        {
            double body = Math.Abs(lastBar.Close - lastBar.Open);
            if (body == 0) return false;

            double upperWick = lastBar.High - Math.Max(lastBar.Close, lastBar.Open);
            double lowerWick = Math.Min(lastBar.Close, lastBar.Open) - lastBar.Low;

            if (upperWick > body * 1.5 || lowerWick > body * 1.5)
                return true;

            bool isBullishEngulfing = lastBar.Close > secondLastBar.Open &&
                                      lastBar.Open < secondLastBar.Close &&
                                      lastBar.Close > lastBar.Open &&
                                      secondLastBar.Close < secondLastBar.Open;

            bool isBearishEngulfing = lastBar.Close < secondLastBar.Open &&
                                      lastBar.Open > secondLastBar.Close &&
                                      lastBar.Close < lastBar.Open &&
                                      secondLastBar.Close > secondLastBar.Open;

            return isBullishEngulfing || isBearishEngulfing;
        }

        /// <summary>
        /// Vérifie une structure break & retest (mouvement récent significatif).
        /// </summary>
        private bool IsBreakAndRetest()
        {
            var bars = Bars;
            if (bars.Count < 20)
                return false;

            var close = Bars.ClosePrices.LastValue;
            var open = Bars.OpenPrices.Last(5);
            if (open == 0) return false;

            double movePercent = Math.Abs(close - open) / open * 100;
            return movePercent > 0.1;
        }
    }
}
