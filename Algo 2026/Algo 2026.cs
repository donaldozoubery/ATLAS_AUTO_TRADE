using System;
using System.Collections.Generic;
using System.Linq;
using cAlgo.API;
using cAlgo.API.Indicators;
using cAlgo.API.Internals;

namespace cAlgo.Robots
{
    /// <summary>
    /// Robot Algo 2026 — Coeur : paramètres, indicateurs, boucle principale, événements.
    /// Les autres parties sont dans les classes partielles (MarketData, Strategy, RiskManager, Execution, Logger, TradingModes).
    /// Paramètres à chaud : le mode (Trading Mode) et tous les paramètres lus depuis les propriétés sont réutilisés à chaque tick ;
    /// après avoir modifié un paramètre dans cTrader, cliquer sur "Appliquer" pour que le bot prenne en compte la nouvelle valeur sans l'arrêter.
    /// </summary>
    [Robot(AccessRights = AccessRights.None, AddIndicators = true)]
    public partial class Algo2026 : Robot
    {
        #region Parameters

        [Parameter("Symbol", DefaultValue = "XAUUSD")]
        public new string SymbolName { get; set; }

        [Parameter("Trading Mode", DefaultValue = "Intraday")]
        public string TradingModeStr { get; set; }

        [Parameter("EMA Fast Period", DefaultValue = 50)]
        public int EMAFastPeriod { get; set; }

        [Parameter("EMA Slow Period", DefaultValue = 200)]
        public int EMASlowPeriod { get; set; }

        [Parameter("ADX Threshold", DefaultValue = 15.0)]
        public double ADXThreshold { get; set; }

        [Parameter("EMA Distance Min %", DefaultValue = 0.2)]
        public double EMADistanceMin { get; set; }

        [Parameter("Zone Distance %", DefaultValue = 0.5)]
        public double ZoneDistance { get; set; }

        [Parameter("Risk Per Trade %", DefaultValue = 0.5)]
        public double RiskPerTradePercent { get; set; }

        [Parameter("Scalp Risk %", DefaultValue = 0.25)]
        public double ScalpRiskPercent { get; set; }

        [Parameter("Intraday Risk %", DefaultValue = 0.5)]
        public double IntradayRiskPercent { get; set; }

        [Parameter("Swing Risk %", DefaultValue = 0.75)]
        public double SwingRiskPercent { get; set; }

        [Parameter("Min RR Intraday", DefaultValue = 1.5)]
        public double MinRRIntraday { get; set; }

        [Parameter("Min RR Scalp", DefaultValue = 1.0)]
        public double MinRRScalp { get; set; }

        [Parameter("Min RR Swing", DefaultValue = 2.0)]
        public double MinRRSwing { get; set; }

        [Parameter("Max Consecutive Losses", DefaultValue = 2)]
        public int MaxConsecutiveLosses { get; set; }

        [Parameter("Max Daily Drawdown %", DefaultValue = 15.0)]
        public double MaxDailyDrawdown { get; set; }

        [Parameter("Max Volatility to Trade", DefaultValue = 0.8)]
        public double MaxVolatilityToTrade { get; set; }

        [Parameter("Max Trades Per Day", DefaultValue = 2)]
        public int MaxTradesPerDay { get; set; }

        [Parameter("Max Scalp Per Session", DefaultValue = 3)]
        public int MaxScalpPerSession { get; set; }

        [Parameter("SL Buffer ATR Multiplier", DefaultValue = 0.5)]
        public double SLBufferATR { get; set; }

        [Parameter("Enable Logging", DefaultValue = true)]
        public bool EnableLogging { get; set; }

        [Parameter("Debug Mode", DefaultValue = true)]
        public bool DebugMode { get; set; }

        [Parameter("Lot Fixe", DefaultValue = false)]
        public bool LotFixe { get; set; }

        [Parameter("Lot Input", DefaultValue = 0.01)]
        public double LotInput { get; set; }

        [Parameter("SL en Pips", DefaultValue = 200)]
        public double SLInputPips { get; set; }

        [Parameter("SL géré par le bot", DefaultValue = true)]
        public bool SlGestionBot { get; set; }

        [Parameter("Multi-Timeframe (HTF tendance/zone)", DefaultValue = false)]
        public bool UseMultiTimeframe { get; set; }

        [Parameter("TimeFrame HTF (H1, H4, D)", DefaultValue = "H4")]
        public string TimeFrameHTFParam { get; set; }

        [Parameter("Max Spread Pips", DefaultValue = 50.0)]
        public double MaxSpreadPips { get; set; }

        [Parameter("Direction autorisée", DefaultValue = AllowedTradeDirection.Both)]
        public AllowedTradeDirection AllowedDirection { get; set; }

        [Parameter("BE Offset Pips", DefaultValue = 2.0)]
        public double BEOffsetPips { get; set; }

        [Parameter("Générer rapport Excel PropFirm", DefaultValue = false)]
        public bool GenererRapportExcel { get; set; }

        [Parameter("Dossier rapport Excel (vide = Documents/cAlgo/Data/Robots)", DefaultValue = "")]
        public string DossierRapportExcel { get; set; }

        [Parameter("Dynamic Lot Up", DefaultValue = false)]
        public bool DynamicLotUp { get; set; }

        [Parameter("Dynamic Lot Down", DefaultValue = false)]
        public bool DynamicLotDown { get; set; }

        [Parameter("Lot Base", DefaultValue = 0.01)]
        public double LotBase { get; set; }

        [Parameter("Lot Step", DefaultValue = 0.01)]
        public double LotStep { get; set; }

        [Parameter("Lot Validation Trades", DefaultValue = 5)]
        public int LotValidationTrades { get; set; }

        [Parameter("Filtre IA/ML (nécessite API predict_api.py)", DefaultValue = false)]
        public bool UseMLFilter { get; set; }

        [Parameter("URL API ML (ex: http://127.0.0.1:5000)", DefaultValue = "http://127.0.0.1:5000")]
        public string MLPredictUrl { get; set; }

        [Parameter("Seuil proba Win minimum (0-1)", DefaultValue = 0.5)]
        public double MLMinProbability { get; set; }

        #endregion

        #region Variables

        private ExponentialMovingAverage _emaFast;
        private ExponentialMovingAverage _emaSlow;
        private AverageTrueRange _atr;
        private RelativeStrengthIndex _rsi;

        private TradingMode _currentMode;
        private MarketRegime _currentRegime;
        private TradeDirection _htfTrend;
        private bool _isBotActive = true;
        private bool _isDailyStop;

        private int _consecutiveLosses;
        private int _tradesToday;
        private int _scalpTradesSession;
        private DateTime _lastTradeTime;
        private double _dailyProfit;
        private double _peakEquity;
        private double _currentEquity;

        private DateTime _lastTradeDate;
        private string _currentSession;
        private List<TradeRecord> _tradeHistory;

        private int _tickCount;
        private DateTime _lastDebugLog;

        // Multi-Timeframe (tendance/zone sur timeframe supérieur)
        private Bars _barsHTF;
        private ExponentialMovingAverage _emaFastHTF;
        private ExponentialMovingAverage _emaSlowHTF;

        // Gestion dynamique des lots (par caps de profit)
        private double _lotEquityStart;
        private int _lotLevel;
        private int _lotMaxLevel;
        private double[] _lotProfitCaps;
        private int _lotCurrentCapIndex;
        private int _lotCapTestTrades;
        private int _lotCapTestLosses;
        private double _lotCapTestCumulativeR;
        private double _lotCapTestPeakR;
        private double _lotCapTestMaxDrawdownR;
        private int _lotDownConsecutiveLosses;

        #endregion

        protected override void OnStart()
        {
            _tradeHistory = new List<TradeRecord>();
            _isBotActive = true;
            _isDailyStop = false;
            _consecutiveLosses = 0;
            _tradesToday = 0;
            _scalpTradesSession = 0;
            _lastTradeTime = DateTime.MinValue;
            _dailyProfit = 0;
            _peakEquity = Account.Balance;
            _currentEquity = Account.Balance;
            _lastTradeDate = Server.Time.Date;
            _tickCount = 0;
            _lastDebugLog = Server.Time;

            _currentMode = ParseTradingMode(TradingModeStr);

            // Initialisation gestion dynamique des lots
            _lotEquityStart = Account.Equity;
            _lotLevel = 0;
            _lotCurrentCapIndex = 0;
            _lotCapTestTrades = 0;
            _lotCapTestLosses = 0;
            _lotCapTestCumulativeR = 0;
            _lotCapTestPeakR = 0;
            _lotCapTestMaxDrawdownR = 0;
            _lotDownConsecutiveLosses = 0;
            // séquence de caps de profit cumulés par rapport à _lotEquityStart
            _lotProfitCaps = new double[] { 100, 300, 1000, 3000, 6000, 10000, 15000, 21000, 28000 };
            // nombre maximal de niveaux de lot jusqu’à 0.10
            _lotMaxLevel = 0;
            if (LotStep > 0)
            {
                double maxLot = 0.10;
                while (LotBase + (_lotMaxLevel + 1) * LotStep <= maxLot && _lotMaxLevel + 1 < _lotProfitCaps.Length)
                    _lotMaxLevel++;
            }

            // Initialisation Multi-Timeframe (tendance et zone sur HTF)
            if (UseMultiTimeframe)
            {
                var tf = ParseTimeFrame(TimeFrameHTFParam);
                _barsHTF = MarketData.GetBars(tf);
                if (_barsHTF != null && _barsHTF.Count > EMASlowPeriod)
                {
                    _emaFastHTF = Indicators.ExponentialMovingAverage(_barsHTF.ClosePrices, EMAFastPeriod);
                    _emaSlowHTF = Indicators.ExponentialMovingAverage(_barsHTF.ClosePrices, EMASlowPeriod);
                    Print("MTF actif - Tendance/Zone: {0}", TimeFrameHTFParam);
                }
                else
                {
                    _barsHTF = null;
                    _emaFastHTF = null;
                    _emaSlowHTF = null;
                    Print("MTF non disponible - utilisation du TF du graphique");
                }
            }

            Print("=== BOT 2026 Demarre ===");
            Print("Mode: {0}", _currentMode);
            Print("Symbol: {0}", SymbolName);
            Print("Risk: {0}%", RiskPerTradePercent);
            Print("ADX Threshold: {0}", ADXThreshold);
            Print("SL en Pips: {0}", SLInputPips);
            Print("Max Daily Drawdown: {0}%", MaxDailyDrawdown);
            Print("SL géré par bot: {0}", SlGestionBot);
            Print("Multi-Timeframe: {0}", UseMultiTimeframe);
            Print("Direction autorisée: {0}", AllowedDirection);

            _emaFast = Indicators.ExponentialMovingAverage(Bars.ClosePrices, EMAFastPeriod);
            _emaSlow = Indicators.ExponentialMovingAverage(Bars.ClosePrices, EMASlowPeriod);
            _atr = Indicators.AverageTrueRange(14, MovingAverageType.Simple);
            _rsi = Indicators.RelativeStrengthIndex(Bars.ClosePrices, 14);

            Positions.Closed += OnPositionClosed;
            Timer.Start(60);

            // Après redémarrage : reprendre le trailing des positions déjà ouvertes (sinon elles ne sont pas dans _tradeHistory)
            ReattachOpenPositionsToHistory();
        }

        /// <summary>
        /// Met à jour le niveau de lot dynamique en fonction des caps de profit et des trades récents.
        /// </summary>
        private void UpdateDynamicLotState(Position position)
        {
            // Profit cumulé depuis le démarrage du bot
            double profitSinceStart = Account.Equity - _lotEquityStart;

            // Détection d'un trade BE (petit profit/perte) à exclure des stats
            bool isBreakEven = Math.Abs(position.NetProfit) < 0.5;
            // Calcul approximatif du R réalisé sur ce trade (en pips) par rapport au SL "théorique"
            double tradeR = 0;
            if (!isBreakEven && SLInputPips > 0)
            {
                var record = _tradeHistory.FindLast(r => r.Id == position.Id.ToString());
                if (record.Id != null && record.ProfitPips.HasValue)
                    tradeR = record.ProfitPips.Value / SLInputPips;
            }

            // Gestion montée de lot
            if (DynamicLotUp && _lotLevel < _lotMaxLevel && _lotProfitCaps != null && _lotCurrentCapIndex < _lotProfitCaps.Length)
            {
                double targetProfit = _lotProfitCaps[_lotCurrentCapIndex];
                if (profitSinceStart >= targetProfit)
                {
                    if (!isBreakEven)
                    {
                        _lotCapTestTrades++;
                        // suivi cumulatif en R pour ce cap
                        _lotCapTestCumulativeR += tradeR;
                        if (_lotCapTestCumulativeR > _lotCapTestPeakR)
                            _lotCapTestPeakR = _lotCapTestCumulativeR;
                        double ddLocal = _lotCapTestPeakR - _lotCapTestCumulativeR;
                        if (ddLocal > _lotCapTestMaxDrawdownR)
                            _lotCapTestMaxDrawdownR = ddLocal;
                        if (position.NetProfit < 0)
                            _lotCapTestLosses++;
                    }

                    if (_lotCapTestTrades >= LotValidationTrades)
                    {
                        // Validation du cap basée sur R :
                        // - Somme des R >= +2R
                        // - Max drawdown local <= 1R
                        const double minTotalRForCap = 2.0;
                        const double maxLocalDrawdownR = 1.0;

                        bool capValide = _lotCapTestCumulativeR >= minTotalRForCap &&
                                         _lotCapTestMaxDrawdownR <= maxLocalDrawdownR &&
                                         _lotLevel < _lotMaxLevel;

                        if (capValide)
                        {
                            _lotLevel++;
                            if (_lotCurrentCapIndex < _lotProfitCaps.Length - 1)
                                _lotCurrentCapIndex++;
                            if (DebugMode)
                                Print("DynamicLot UP -> Niveau {0}, ProfitCumule={1:F2}, R_cumule={2:F2}, DD_local_R={3:F2}",
                                      _lotLevel, profitSinceStart, _lotCapTestCumulativeR, _lotCapTestMaxDrawdownR);
                        }
                        // Reset phase de test (on pourra re-tester plus tard si le cap est dépassé à nouveau)
                        _lotCapTestTrades = 0;
                        _lotCapTestLosses = 0;
                        _lotCapTestCumulativeR = 0;
                        _lotCapTestPeakR = 0;
                        _lotCapTestMaxDrawdownR = 0;
                    }
                }
            }

            // Gestion descente de lot (sécurité)
            if (DynamicLotDown && _lotLevel > 0)
            {
                if (!isBreakEven)
                {
                    if (position.NetProfit < 0)
                        _lotDownConsecutiveLosses++;
                    else
                        _lotDownConsecutiveLosses = 0;
                }

                // Exemple : après 4 pertes nettes consécutives on redescend d'un niveau
                if (_lotDownConsecutiveLosses >= 4)
                {
                    _lotLevel--;
                    _lotDownConsecutiveLosses = 0;
                    if (_lotCurrentCapIndex > 0)
                        _lotCurrentCapIndex--;
                    if (DebugMode)
                        Print("DynamicLot DOWN -> Niveau {0} (sécurité après pertes)", _lotLevel);
                }
            }
        }

        /// <summary>
        /// Au redémarrage, enregistre les positions déjà ouvertes dans _tradeHistory pour que le trailing SL continue.
        /// </summary>
        private void ReattachOpenPositionsToHistory()
        {
            var positions = Positions.FindAll("Bot2026", SymbolName);
            if (positions == null || positions.Length == 0)
                return;
            foreach (var pos in positions)
            {
                if (_tradeHistory.Any(r => r.Id == pos.Id.ToString()))
                    continue;
                double slPips = SLInputPips * Symbol.PipSize;
                double initialSL = pos.TradeType == TradeType.Buy ? pos.EntryPrice - slPips : pos.EntryPrice + slPips;
                double initialTP = pos.TradeType == TradeType.Buy ? pos.EntryPrice + slPips * GetModeMinRR() : pos.EntryPrice - slPips * GetModeMinRR();
                var record = new TradeRecord
                {
                    Id = pos.Id.ToString(),
                    OpenTime = pos.EntryTime,
                    Mode = _currentMode,
                    Symbol = pos.SymbolName,
                    Direction = pos.TradeType == TradeType.Buy ? TradeDirection.Buy : TradeDirection.Sell,
                    EntryPrice = pos.EntryPrice,
                    StopLoss = initialSL,
                    TakeProfit = pos.TakeProfit ?? initialTP,
                    Volume = pos.VolumeInUnits,
                    RiskPercent = GetModeRiskPercent(),
                    Reason = "Reattached",
                    Session = _currentSession,
                    Regime = _currentRegime,
                    Trigger = TriggerType.None,
                    Status = "Open"
                };
                _tradeHistory.Add(record);
                Print("Position reattachee au demarrage: {0} {1} @ {2} (trailing actif)", pos.TradeType, pos.VolumeInUnits, pos.EntryPrice);
            }
        }

        protected override void OnStop()
        {
            Print("=== BOT 2026 Arrete ===");
            Print("Total Trades: {0}", _tradeHistory.Count);

            Positions.Closed -= OnPositionClosed;

            if (EnableLogging)
                ExportTradeHistory();

            if (GenererRapportExcel && _tradeHistory != null)
                GeneratePropFirmExcelReport();
        }

        /// <summary>
        /// Gère la fermeture d'une position : met à jour pertes consécutives et profit journalier.
        /// </summary>
        private void OnPositionClosed(PositionClosedEventArgs args)
        {
            var position = args.Position;

            // Mettre à jour l'enregistrement du trade
            UpdateTradeRecordOnClose(position.Id.ToString(), position.NetProfit);

            // Mise à jour de la gestion dynamique des lots (caps de profit)
            if (LotFixe && (DynamicLotUp || DynamicLotDown) && LotStep > 0)
            {
                UpdateDynamicLotState(position);
            }

            if (position.NetProfit < 0)
            {
                _consecutiveLosses++;
                Print("PERTE - Pertes consecutives: {0}", _consecutiveLosses);

                if (_consecutiveLosses >= MaxConsecutiveLosses)
                {
                    _isDailyStop = true;
                    Print("ARRET JOURNEL - {0} pertes consecutives", _consecutiveLosses);
                }
            }
            else
            {
                _consecutiveLosses = 0;
                Print("GAIN - Pertes consecutives reset");
            }

            _dailyProfit += position.NetProfit;
        }

        protected override void OnTick()
        {
            _tickCount++;

            // Paramètres à chaud : relecture du mode (et autres si besoin) pour prendre en compte les changements sans redémarrer le bot
            _currentMode = ParseTradingMode(TradingModeStr);

            if (DebugMode && _tickCount % 100 == 0)
            {
                var timeSinceLastLog = (Server.Time - _lastDebugLog).TotalMinutes;
                if (timeSinceLastLog >= 5)
                {
                    LogDebugInfo();
                    _lastDebugLog = Server.Time;
                }
            }

            if (!_isBotActive || _isDailyStop)
                return;

            if (!IsMarketOpen())
                return;

            if (Bars.Count < EMASlowPeriod + 10)
            {
                if (DebugMode && _tickCount % 500 == 0)
                    Print("Pas assez de donnees: {0} bars", Bars.Count);
                return;
            }

            if (UseMultiTimeframe && _barsHTF != null && _barsHTF.Count < EMASlowPeriod + 10)
            {
                if (DebugMode && _tickCount % 500 == 0)
                    Print("Pas assez de donnees HTF: {0} bars", _barsHTF.Count);
                return;
            }

            _currentRegime = DetectMarketRegime();

            double currentVolatility = CalculateVolatility();
            if (currentVolatility > MaxVolatilityToTrade)
            {
                if (DebugMode && _tickCount % 200 == 0)
                    Print("Pas de trade: Volatilite trop elevee - {0:F2} > {1}", currentVolatility, MaxVolatilityToTrade);
                return;
            }

            if (_currentRegime == MarketRegime.Range)
            {
                if (_rsi != null)
                {
                    var rsi = _rsi.Result.LastValue;
                    if (rsi < 35 || rsi > 65)
                    {
                        if (DebugMode && _tickCount % 200 == 0)
                            Print("Range avec momentum - RSI: {0}", rsi);
                    }
                    else
                    {
                        if (DebugMode && _tickCount % 200 == 0)
                            Print("Range etroit - pas de trade");
                        return;
                    }
                }
                else
                {
                    if (DebugMode && _tickCount % 200 == 0)
                        Print("Range detecte - pas de trade");
                    return;
                }
            }

            _htfTrend = GetEffectiveHTFTrend();

            // Ne prendre que les signaux dans la direction autorisée
            if (AllowedDirection == AllowedTradeDirection.BuyOnly && _htfTrend != TradeDirection.Buy)
                return;
            if (AllowedDirection == AllowedTradeDirection.SellOnly && _htfTrend != TradeDirection.Sell)
                return;

            // Gestion du SL mobile (FTMO style) sur les positions déjà ouvertes
            ManageTrailingStops();

            if (!CheckTradingLimits())
                return;

            var signal = EvaluateEntrySignal();

            if (signal.IsValid && ValidateRiskReward(signal))
                ExecuteTrade(signal);
        }

        /// <summary>
        /// Log des infos de debug (EMA, volatilité, régime, tendance, nombre de trades).
        /// </summary>
        private void LogDebugInfo()
        {
            if (_emaFast == null || _emaSlow == null || _atr == null)
                return;

            var emaFast = _emaFast.Result.LastValue;
            var emaSlow = _emaSlow.Result.LastValue;
            var volatility = CalculateVolatility();
            var regime = DetectMarketRegime();
            var trend = DetectHTFTrend();

            Print("DEBUG - EMA:{0:F2}/{1:F2} | Vol:{2:F2} | Regime:{3} | Trend:{4} | Trades:{5}",
                emaFast, emaSlow, volatility, regime, trend, _tradesToday);
        }

        protected override void OnTimer()
        {
            var now = Server.Time.Date;

            if (now > _lastTradeDate)
            {
                _tradesToday = 0;
                _dailyProfit = 0;
                _isDailyStop = false;
                _consecutiveLosses = 0;
                _lastTradeDate = now;
                _peakEquity = Account.Equity;
                _currentEquity = Account.Equity;
                Print("Nouveau jour - PeakEquity={0}", _peakEquity);
            }

            var hour = Server.Time.Hour;
            if (hour == 8 || hour == 13)
                _scalpTradesSession = 0;
        }
    }
}
