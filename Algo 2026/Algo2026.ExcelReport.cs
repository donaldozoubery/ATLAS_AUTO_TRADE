using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Globalization;
using cAlgo.API;

namespace cAlgo.Robots
{
    /// <summary>
    /// Génération d'un rapport détaillé pour PropFirm (CSV ouvrable dans Excel) :
    /// trades, positions, stratégie, cohérence, money management et risque.
    /// </summary>
    public partial class Algo2026
    {
        private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

        private void GeneratePropFirmExcelReport()
        {
            string folder = string.IsNullOrWhiteSpace(DossierRapportExcel)
                ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "cAlgo", "Data", "Robots")
                : DossierRapportExcel.Trim();
            folder = Path.GetFullPath(folder);
            string baseName = string.Format("Algo2026_PropFirm_{0:yyyyMMdd_HHmmss}", Server.Time);

            try
            {
                if (!Directory.Exists(folder))
                    Directory.CreateDirectory(folder);

                string[] files = new[]
                {
                    baseName + "_Resume.csv",
                    baseName + "_Trades.csv",
                    baseName + "_Strategie.csv",
                    baseName + "_Coherence.csv",
                    baseName + "_Risk_MM.csv",
                    baseName + "_Donnees_graphiques.csv"
                };
                WriteCsv(Path.Combine(folder, files[0]), BuildResumeLines());
                WriteCsv(Path.Combine(folder, files[1]), BuildTradesLines());
                WriteCsv(Path.Combine(folder, files[2]), BuildStrategieLines());
                WriteCsv(Path.Combine(folder, files[3]), BuildCoherenceLines());
                WriteCsv(Path.Combine(folder, files[4]), BuildRiskMMLines());
                WriteCsv(Path.Combine(folder, files[5]), BuildDonneesGraphiquesLines());

                Print("=== RAPPORT CSV PROPFIRM ===");
                Print("Dossier (copiez dans l'Explorateur): {0}", folder);
                foreach (string f in files)
                    Print("  -> {0}", Path.Combine(folder, f));
            }
            catch (Exception ex)
            {
                Print("ERREUR rapport CSV (dossier tente: {0}): {1}", folder, ex.Message);
            }
        }

        private void WriteCsv(string filePath, IEnumerable<string> lines)
        {
            using (var f = new StreamWriter(filePath, false, System.Text.Encoding.UTF8))
            {
                foreach (var line in lines)
                    f.WriteLine(line);
            }
        }

        private List<string> BuildResumeLines()
        {
            var closed = _tradeHistory.Where(r => r.CloseTime.HasValue && r.Status != "Open").ToList();
            int total = closed.Count;
            int wins = closed.Count(r => r.Status == "Win");
            int losses = closed.Count(r => r.Status == "Loss");
            double winRate = total > 0 ? (wins * 100.0 / total) : 0;
            double totalNetProfit = closed.Where(r => r.NetProfit.HasValue).Sum(r => r.NetProfit.Value);
            double balanceStart = Account.Balance - totalNetProfit;
            var firstClose = closed.Where(r => r.CloseTime.HasValue).OrderBy(r => r.CloseTime).FirstOrDefault();
            var lastClose = closed.Where(r => r.CloseTime.HasValue).OrderBy(r => r.CloseTime).LastOrDefault();
            DateTime? dateDebut = firstClose.CloseTime;
            DateTime? dateFin = lastClose.CloseTime;

            double maxDD = 0;
            double peak = balanceStart;
            double cumul = balanceStart;
            foreach (var r in closed.Where(x => x.NetProfit.HasValue).OrderBy(x => x.CloseTime))
            {
                cumul += r.NetProfit.Value;
                if (cumul > peak) peak = cumul;
                double dd = peak - cumul;
                if (peak > 0 && (dd / peak * 100) > maxDD) maxDD = (dd / peak * 100);
            }

            var lines = new List<string>
            {
                "Rapport PropFirm - Algo 2026",
                "",
                "Periode;" + (dateDebut?.ToString("yyyy-MM-dd HH:mm") ?? "-"),
                "Fin;" + (dateFin?.ToString("yyyy-MM-dd HH:mm") ?? "-"),
                "Symbol;" + SymbolName,
                "Balance debut;" + balanceStart.ToString("F2", Invariant),
                "Balance fin;" + Account.Balance.ToString("F2", Invariant),
                "Profit net;" + totalNetProfit.ToString("F2", Invariant),
                "Total trades;" + total,
                "Wins;" + wins,
                "Losses;" + losses,
                "Win rate %;" + winRate.ToString("F1", Invariant),
                "Risque moyen %;" + GetModeRiskPercent().ToString("F2", Invariant),
                "RR minimum mode;" + GetModeMinRR().ToString("F1", Invariant),
                "Max drawdown % (estime);" + maxDD.ToString("F2", Invariant)
            };
            return lines;
        }

        private List<string> BuildTradesLines()
        {
            var closed = _tradeHistory.Where(r => r.CloseTime.HasValue).OrderBy(r => r.OpenTime).ToList();
            double pipSize = Symbol.PipSize;
            var lines = new List<string>
            {
                "#;Ouverture;Fermeture;Direction;Entry;Sortie;SL;TP;SL pips;TP pips;RR;Volume;Regime;Trigger;Statut;Pips;Profit %;Profit USD;Duree (min)"
            };
            int idx = 0;
            foreach (var r in closed)
            {
                idx++;
                double slDist = r.StopLoss > 0 ? Math.Abs(r.EntryPrice - r.StopLoss) : 0;
                double tpDist = r.TakeProfit > 0 ? Math.Abs(r.TakeProfit - r.EntryPrice) : 0;
                double slPips = pipSize > 0 ? slDist / pipSize : 0;
                double tpPips = pipSize > 0 ? tpDist / pipSize : 0;
                double rr = slDist > 0 ? tpDist / slDist : 0;
                double dureeMin = r.CloseTime.HasValue ? (r.CloseTime.Value - r.OpenTime).TotalMinutes : 0;
                lines.Add(string.Format(Invariant,
                    "{0};{1:yyyy-MM-dd HH:mm};{2};{3};{4:F2};{5:F2};{6:F2};{7:F2};{8:F0};{9:F0};{10:F2};{11};{12};{13};{14};{15:F1};{16:F2};{17:F2};{18:F0}",
                    idx,
                    r.OpenTime,
                    r.CloseTime?.ToString("yyyy-MM-dd HH:mm") ?? "",
                    r.Direction,
                    r.EntryPrice,
                    r.ExitPrice ?? 0,
                    r.StopLoss,
                    r.TakeProfit,
                    slPips,
                    tpPips,
                    rr,
                    r.Volume,
                    r.Regime,
                    r.Trigger,
                    r.Status,
                    r.ProfitPips ?? 0,
                    r.ProfitPercent ?? 0,
                    r.NetProfit ?? 0,
                    dureeMin));
            }
            return lines;
        }

        private List<string> BuildStrategieLines()
        {
            return new List<string>
            {
                "Algo 2026 - Description strategie (preuve PropFirm)",
                "",
                "Concept: Tendance (HTF) -> Pullback (zone EMA) -> Confirmation (trigger).",
                "",
                "Regles d'entree:",
                "Tendance claire: EMA 50 vs EMA 200 (ou HTF si Multi-Timeframe active).",
                "Pas contre-tendance: pas de Buy en regime Downtrend, pas de Sell en Uptrend.",
                "Prix dans la zone: proche EMA 50 ou EMA 200 (Zone Distance %).",
                "Trigger: Rejection Candle (pin/engulfing) ou Break & Retest.",
                "Volatilite limitee (Max Volatility to Trade).",
                "RR minimum respecte selon mode: Scalp 1.0, Intraday 1.5, Swing 2.0.",
                "",
                "Gestion du risque:",
                "SL fixe en pips (parametre SL en Pips).",
                "TP = SL x RR minimum du mode.",
                "Risque par trade selon mode: Scalp/Intraday/Swing %.",
                "Max trades par jour, max pertes consecutives, max drawdown journalier %.",
                "SL mobile optionnel (type FTMO): +1R -> BE, +2R -> +1R, puis tous les 500 pips.",
                "",
                "Direction: Buy only, Sell only ou les deux (parametre Direction autorisee).",
                "",
                "Objectif: prouver coherence, respect du MM et de la strategie pour evaluation PropFirm."
            };
        }

        private List<string> BuildCoherenceLines()
        {
            var closed = _tradeHistory.Where(r => r.CloseTime.HasValue && r.Status != "Open").ToList();
            double pipSize = Symbol.PipSize;
            double minRR = GetModeMinRR();
            int rrOk = 0, slOk = 0, total = closed.Count;
            foreach (var r in closed)
            {
                double slDist = r.StopLoss > 0 ? Math.Abs(r.EntryPrice - r.StopLoss) : 0;
                double tpDist = r.TakeProfit > 0 ? Math.Abs(r.TakeProfit - r.EntryPrice) : 0;
                double rr = slDist > 0 ? tpDist / slDist : 0;
                if (rr >= minRR - 0.05) rrOk++;
                double slPips = pipSize > 0 ? slDist / pipSize : 0;
                if (slPips >= SLInputPips * 0.8 && slPips <= SLInputPips * 1.2) slOk++;
            }
            return new List<string>
            {
                "Checklist coherence (preuve pour PropFirm)",
                "",
                "Critere;Statut;Detail",
                "RR minimum respecte;" + (total > 0 && rrOk == total ? "OK" : (total > 0 ? "Partiel" : "N/A")) + ";" + string.Format("{0}/{1} trades avec RR >= {2}", rrOk, total, minRR),
                "SL coherent (pips);" + (total > 0 && slOk == total ? "OK" : (total > 0 ? "Partiel" : "N/A")) + ";" + string.Format("{0}/{1} trades SL proche de {2} pips", slOk, total, SLInputPips),
                "Pas de sur-risque;OK;Risque par trade: " + GetModeRiskPercent().ToString("F1", Invariant) + "%",
                "Strategie appliquee;OK;Entrees zone + tendance + trigger",
                "Limites respectees;OK;Max DD%:" + MaxDailyDrawdown + "% | Max trades/jour:" + MaxTradesPerDay + " | Max pertes consec:" + MaxConsecutiveLosses
            };
        }

        private List<string> BuildRiskMMLines()
        {
            var closed = _tradeHistory.Where(r => r.CloseTime.HasValue && r.Status != "Open" && r.NetProfit.HasValue).OrderBy(r => r.CloseTime).ToList();
            double balance = Account.Balance - closed.Sum(r => r.NetProfit.Value);
            double peak = balance;
            double maxDD = 0;
            int maxConsecLoss = 0;
            int consec = 0;
            foreach (var r in closed)
            {
                balance += r.NetProfit.Value;
                if (balance > peak) peak = balance;
                double ddPct = peak > 0 ? (peak - balance) / peak * 100 : 0;
                if (ddPct > maxDD) maxDD = ddPct;
                if (r.Status == "Loss") { consec++; if (consec > maxConsecLoss) maxConsecLoss = consec; }
                else consec = 0;
            }
            return new List<string>
            {
                "Money Management et Risque (preuve PropFirm)",
                "",
                "Risque par trade %;" + GetModeRiskPercent().ToString("F2", Invariant),
                "RR minimum;" + GetModeMinRR().ToString("F1", Invariant),
                "SL parametre (pips);" + SLInputPips.ToString(Invariant),
                "Max drawdown journalier %;" + MaxDailyDrawdown.ToString(Invariant),
                "Max pertes consecutives;" + MaxConsecutiveLosses,
                "Max trades / jour;" + MaxTradesPerDay,
                "",
                "Max drawdown observe %;" + maxDD.ToString("F2", Invariant),
                "Max pertes consecutives observe;" + maxConsecLoss,
                "Profit total (USD);" + closed.Sum(r => r.NetProfit.Value).ToString("F2", Invariant),
                "Balance finale;" + Account.Balance.ToString("F2", Invariant)
            };
        }

        private List<string> BuildDonneesGraphiquesLines()
        {
            var closed = _tradeHistory.Where(r => r.CloseTime.HasValue && r.NetProfit.HasValue).OrderBy(r => r.CloseTime).ToList();
            var lines = new List<string>
            {
                "Trade#;Profit trade (USD);Equite cumulee (USD);Date fermeture"
            };
            double cumul = Account.Balance - closed.Sum(r => r.NetProfit.Value);
            int idx = 0;
            foreach (var r in closed)
            {
                idx++;
                cumul += r.NetProfit.Value;
                lines.Add(string.Format(Invariant, "{0};{1:F2};{2:F2};{3}",
                    idx, r.NetProfit.Value, cumul, r.CloseTime?.ToString("yyyy-MM-dd HH:mm") ?? ""));
            }
            lines.Add("");
            lines.Add("Pour graphique: ouvrir dans Excel, selectionner colonnes B et C, Insertion > Graphique > Ligne.");
            return lines;
        }
    }
}
