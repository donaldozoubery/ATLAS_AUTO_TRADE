using System;

namespace cAlgo.Robots
{
    /// <summary>
    /// Types partagés du robot Algo 2026 (enums et structures).
    /// </summary>
    #region Enums

    public enum TradingMode
    {
        Scalp,
        Intraday,
        Swing
    }

    public enum MarketRegime
    {
        Unknown,
        Uptrend,
        Downtrend,
        Range,
        Volatile
    }

    public enum TradeDirection
    {
        None,
        Buy,
        Sell
    }

    public enum TriggerType
    {
        None,
        RejectionCandle,
        BreakAndRetest,
        LiquiditySweep
    }

    /// <summary>
    /// Direction autorisée pour les trades : les deux, uniquement Buy ou uniquement Sell.
    /// </summary>
    public enum AllowedTradeDirection
    {
        Both,
        BuyOnly,
        SellOnly
    }

    #endregion

    /// <summary>
    /// Enregistrement d'un trade pour l'historique et l'analyse.
    /// </summary>
    public struct TradeRecord
    {
        public string Id;
        public DateTime OpenTime;
        public DateTime? CloseTime;
        public TradingMode Mode;
        public string Symbol;
        public TradeDirection Direction;
        public double EntryPrice;
        public double? ExitPrice;
        public double StopLoss;
        public double TakeProfit;
        public double Volume;
        public double RiskPercent;
        public double? EntrySpreadPips;
        public double EmaFast;
        public double EmaSlow;
        public double Atr;
        public double Rsi;
        public double Volatility;
        public TradeDirection HtfTrendAtEntry;
        public AllowedTradeDirection AllowedDirectionAtEntry;
        public bool UseMultiTimeframeAtEntry;
        public double? ProfitPips;
        public double? ProfitPercent;
        public double? NetProfit;
        public double? RR;
        public string Reason;
        public string Session;
        public MarketRegime Regime;
        public TriggerType Trigger;
        public string Status;
    }

    /// <summary>
    /// Résultat de l'évaluation d'un signal d'entrée.
    /// </summary>
    public struct EntrySignal
    {
        public bool IsValid;
        public TriggerType Type;
        public double EntryPrice;
        public double SL;
        public double TP;
    }
}
