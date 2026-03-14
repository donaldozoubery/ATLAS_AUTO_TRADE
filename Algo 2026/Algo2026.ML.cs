using System;
using System.Globalization;
using System.Text;
using cAlgo.API;

namespace cAlgo.Robots
{
    /// <summary>
    /// Intégration IA/ML : appel à l'API de prédiction avant d'exécuter un trade.
    /// </summary>
    public partial class Algo2026
    {
        /// <summary>
        /// Demande une prédiction Win à l'API ML. Retourne la probabilité Win (0-1) ou -1 en cas d'erreur.
        /// </summary>
        private double CallMLPredict(EntrySignal signal, double volume)
        {
            if (!UseMLFilter || string.IsNullOrWhiteSpace(MLPredictUrl))
                return 1.0;

            try
            {
                string dir = _htfTrend == TradeDirection.Buy ? "Buy" : "Sell";
                string regime = _currentRegime.ToString();
                string trigger = signal.Type.ToString();
                string htf = _htfTrend == TradeDirection.Buy ? "Buy" : "Sell";
                var json = new StringBuilder();
                json.Append("{");
                json.AppendFormat(CultureInfo.InvariantCulture, "\"EntryPrice\":{0},", signal.EntryPrice);
                json.AppendFormat(CultureInfo.InvariantCulture, "\"StopLoss\":{0},", signal.SL);
                json.AppendFormat(CultureInfo.InvariantCulture, "\"TakeProfit\":{0},", signal.TP);
                json.AppendFormat(CultureInfo.InvariantCulture, "\"Volume\":{0},", volume);
                json.AppendFormat(CultureInfo.InvariantCulture, "\"RiskPercent\":{0},", GetModeRiskPercent());
                json.AppendFormat(CultureInfo.InvariantCulture, "\"EntrySpreadPips\":{0},", Symbol.Spread / Symbol.PipSize);
                json.AppendFormat(CultureInfo.InvariantCulture, "\"EmaFast\":{0},", _emaFast?.Result.LastValue ?? 0);
                json.AppendFormat(CultureInfo.InvariantCulture, "\"EmaSlow\":{0},", _emaSlow?.Result.LastValue ?? 0);
                json.AppendFormat(CultureInfo.InvariantCulture, "\"Atr\":{0},", _atr?.Result.LastValue ?? 0);
                json.AppendFormat(CultureInfo.InvariantCulture, "\"Rsi\":{0},", _rsi?.Result.LastValue ?? 0);
                json.AppendFormat(CultureInfo.InvariantCulture, "\"Volatility\":{0},", CalculateVolatility());
                json.AppendFormat("\"Direction\":\"{0}\",", dir);
                json.AppendFormat("\"Regime\":\"{0}\",", regime);
                json.AppendFormat("\"Trigger\":\"{0}\",", trigger);
                json.AppendFormat("\"HtfTrendAtEntry\":\"{0}\",", htf);
                json.AppendFormat("\"AllowedDirectionAtEntry\":\"{0}\",", AllowedDirection);
                json.AppendFormat("\"Session\":\"{0}\"", _currentSession ?? "Other");
                json.Append("}");

                string url = MLPredictUrl.TrimEnd('/') + "/predict";
                var request = new HttpRequest(new Uri(url))
                {
                    Method = HttpMethod.Post,
                    Body = json.ToString(),
                };
                // Indiquer à l'API que le corps est en JSON
                request.Headers.Add("Content-Type", "application/json");

                var response = Http.Send(request);

                if (!response.IsSuccessful)
                {
                    Print("ML API erreur HTTP");
                    return -1;
                }

                string body = response.Body ?? "";
                int probStart = body.IndexOf("\"win_probability\":", StringComparison.Ordinal);
                if (probStart < 0)
                {
                    Print("ML API: reponse invalide (pas de win_probability)");
                    return -1;
                }

                probStart += 18;
                int probEnd = body.IndexOf(",", probStart, StringComparison.Ordinal);
                if (probEnd < 0)
                    probEnd = body.IndexOf("}", probStart, StringComparison.Ordinal);
                if (probEnd < 0)
                    return -1;

                string probStr = body.Substring(probStart, probEnd - probStart).Trim();
                if (double.TryParse(probStr, NumberStyles.Float, CultureInfo.InvariantCulture, out double prob))
                {
                    if (DebugMode)
                        Print("ML Predict: Win prob={0:F2}", prob);
                    return prob;
                }

                return -1;
            }
            catch (Exception ex)
            {
                Print("ML API erreur: {0}", ex.Message);
                return -1;
            }
        }
    }
}
