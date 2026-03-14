using System;
using System.Globalization;
using System.IO;
using System.Linq;
using cAlgo.API;

namespace cAlgo.Robots
{
    /// <summary>
    /// Journalisation des trades : enregistrement et export de l'historique.
    /// </summary>
    public partial class Algo2026
    {
        /// <summary>
        /// Enregistre un trade ouvert dans l'historique.
        /// </summary>
        private void RecordTrade(Position position, TriggerType trigger, double sl, double tp, double riskAmount, double entrySpreadPips)
        {
            double emaFast = _emaFast != null ? _emaFast.Result.LastValue : 0;
            double emaSlow = _emaSlow != null ? _emaSlow.Result.LastValue : 0;
            double atr = _atr != null ? _atr.Result.LastValue : 0;
            double rsi = _rsi != null ? _rsi.Result.LastValue : 0;
            double volatility = CalculateVolatility();

            var record = new TradeRecord
            {
                Id = position.Id.ToString(),
                OpenTime = position.EntryTime,
                Mode = _currentMode,
                Symbol = position.SymbolName,
                Direction = position.TradeType == TradeType.Buy ? TradeDirection.Buy : TradeDirection.Sell,
                EntryPrice = position.EntryPrice,
                StopLoss = sl,
                TakeProfit = tp,
                Volume = position.VolumeInUnits,
                RiskPercent = GetModeRiskPercent(),
                EntrySpreadPips = entrySpreadPips,
                EmaFast = emaFast,
                EmaSlow = emaSlow,
                Atr = atr,
                Rsi = rsi,
                Volatility = volatility,
                HtfTrendAtEntry = _htfTrend,
                AllowedDirectionAtEntry = AllowedDirection,
                UseMultiTimeframeAtEntry = UseMultiTimeframe,
                Reason = trigger.ToString(),
                Session = _currentSession,
                Regime = _currentRegime,
                Trigger = trigger,
                Status = "Open"
            };

            _tradeHistory.Add(record);
        }

        /// <summary>
        /// Met à jour un trade fermé dans l'historique avec le profit et le statut.
        /// </summary>
        private void UpdateTradeRecordOnClose(string positionId, double netProfit)
        {
            var record = _tradeHistory.FindLast(r => r.Id == positionId);
            if (record.Id == null)
                return;

            int index = _tradeHistory.FindLastIndex(r => r.Id == positionId);
            if (index < 0)
                return;

            record.CloseTime = Server.Time;
            record.ExitPrice = record.Direction == TradeDirection.Buy 
                ? Symbol.Bid 
                : Symbol.Ask;
            record.Status = netProfit > 0 ? "Win" : "Loss";
            record.NetProfit = netProfit;
            record.ProfitPips = Math.Abs(record.EntryPrice - record.ExitPrice.Value) / Symbol.PipSize;
            record.ProfitPercent = (netProfit / Account.Balance) * 100;

            if (record.StopLoss > 0)
            {
                double slDistance = Math.Abs(record.EntryPrice - record.StopLoss);
                double tpDistance = Math.Abs(record.TakeProfit - record.EntryPrice);
                if (slDistance > 0)
                    record.RR = tpDistance / slDistance;
            }

            _tradeHistory[index] = record;

            // Enregistrement d'une ligne de features pour IA / ML
            AppendFeatureRow(record);
        }

        /// <summary>
        /// Exporte un résumé de l'historique des trades (logs) avec détail par trade pour vérification backtest.
        /// </summary>
        private void ExportTradeHistory()
        {
            if (_tradeHistory.Count == 0)
                return;

            Print("=== TRADE HISTORY ===");

            int idx = 0;
            foreach (var r in _tradeHistory)
            {
                double slDist = r.StopLoss > 0 ? Math.Abs(r.EntryPrice - r.StopLoss) : 0;
                double tpDist = r.TakeProfit > 0 ? Math.Abs(r.TakeProfit - r.EntryPrice) : 0;
                double rr = slDist > 0 ? tpDist / slDist : 0;
                double slPips = slDist > 0 ? slDist / Symbol.PipSize : 0;
                double tpPips = tpDist > 0 ? tpDist / Symbol.PipSize : 0;
                Print("  #{0} {1} Entry:{2:F2} SL:{3:F2} TP:{4:F2} SL_pips:{5:F0} TP_pips:{6:F0} RR:{7:F2} | {8} | {9}",
                    ++idx,
                    r.Direction,
                    r.EntryPrice,
                    r.StopLoss,
                    r.TakeProfit,
                    slPips,
                    tpPips,
                    rr,
                    r.Status,
                    r.Trigger);
            }

            double totalWins = _tradeHistory.Count(r => r.Status == "Win");
            double totalLosses = _tradeHistory.Count(r => r.Status == "Loss");
            double winRate = _tradeHistory.Count > 0 ? (totalWins / _tradeHistory.Count * 100) : 0;

            Print("Total: {0}, Wins: {1}, Losses: {2}, WinRate: {3:F1}%",
                _tradeHistory.Count, totalWins, totalLosses, winRate);
        }

        /// <summary>
        /// Ajoute une ligne de features dans un fichier CSV pour analyse IA/ML (Python).
        /// </summary>
        private void AppendFeatureRow(TradeRecord record)
        {
            try
            {
                var inv = CultureInfo.InvariantCulture;
                string folder = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                    "cAlgo",
                    "Data",
                    "Robots",
                    "Algo 2026",
                    "features");

                if (!Directory.Exists(folder))
                    Directory.CreateDirectory(folder);

                string filePath = Path.Combine(folder, "Algo2026_features.csv");
                bool fileExists = File.Exists(filePath);

                using (var sw = new StreamWriter(filePath, true))
                {
                    if (!fileExists)
                    {
                        sw.WriteLine(string.Join(",",
                            "Id",
                            "OpenTime",
                            "CloseTime",
                            "Symbol",
                            "Direction",
                            "Mode",
                            "Regime",
                            "Trigger",
                            "Session",
                            "EntryPrice",
                            "StopLoss",
                            "TakeProfit",
                            "Volume",
                            "RiskPercent",
                            "EntrySpreadPips",
                            "EmaFast",
                            "EmaSlow",
                            "Atr",
                            "Rsi",
                            "Volatility",
                            "HtfTrendAtEntry",
                            "AllowedDirectionAtEntry",
                            "UseMultiTimeframeAtEntry",
                            "ProfitPips",
                            "ProfitPercent",
                            "NetProfit",
                            "RR",
                            "Status"
                        ));
                    }

                    sw.WriteLine(string.Join(",",
                        record.Id ?? "",
                        record.OpenTime.ToString("o"),
                        record.CloseTime.HasValue ? record.CloseTime.Value.ToString("o") : "",
                        record.Symbol ?? "",
                        record.Direction.ToString(),
                        record.Mode.ToString(),
                        record.Regime.ToString(),
                        record.Trigger.ToString(),
                        record.Session ?? "",
                        record.EntryPrice.ToString(inv),
                        record.StopLoss.ToString(inv),
                        record.TakeProfit.ToString(inv),
                        record.Volume.ToString(inv),
                        record.RiskPercent.ToString(inv),
                        (record.EntrySpreadPips ?? 0).ToString(inv),
                        record.EmaFast.ToString(inv),
                        record.EmaSlow.ToString(inv),
                        record.Atr.ToString(inv),
                        record.Rsi.ToString(inv),
                        record.Volatility.ToString(inv),
                        record.HtfTrendAtEntry.ToString(),
                        record.AllowedDirectionAtEntry.ToString(),
                        record.UseMultiTimeframeAtEntry ? "1" : "0",
                        (record.ProfitPips ?? 0).ToString(inv),
                        (record.ProfitPercent ?? 0).ToString(inv),
                        (record.NetProfit ?? 0).ToString(inv),
                        (record.RR ?? 0).ToString(inv),
                        record.Status ?? ""
                    ));
                }
            }
            catch (Exception e)
            {
                if (DebugMode)
                    Print("Erreur AppendFeatureRow: {0}", e.Message);
            }
        }
    }
}
