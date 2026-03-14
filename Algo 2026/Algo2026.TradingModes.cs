namespace cAlgo.Robots
{
    /// <summary>
    /// Gestion des modes de trading (Scalp, Intraday, Swing) : risque et RR par mode.
    /// </summary>
    public partial class Algo2026
    {
        /// <summary>
        /// Parse le paramètre texte du mode de trading.
        /// </summary>
        private TradingMode ParseTradingMode(string mode)
        {
            switch (mode?.ToLowerInvariant())
            {
                case "scalp": return TradingMode.Scalp;
                case "intraday": return TradingMode.Intraday;
                case "swing": return TradingMode.Swing;
                default: return TradingMode.Intraday;
            }
        }

        /// <summary>
        /// Retourne le pourcentage de risque autorisé pour le mode actuel.
        /// </summary>
        private double GetModeRiskPercent()
        {
            switch (_currentMode)
            {
                case TradingMode.Scalp: return ScalpRiskPercent;
                case TradingMode.Intraday: return IntradayRiskPercent;
                case TradingMode.Swing: return SwingRiskPercent;
                default: return IntradayRiskPercent;
            }
        }

        /// <summary>
        /// Retourne le ratio Risk-Reward minimum pour le mode actuel.
        /// </summary>
        private double GetModeMinRR()
        {
            switch (_currentMode)
            {
                case TradingMode.Scalp: return MinRRScalp;
                case TradingMode.Intraday: return MinRRIntraday;
                case TradingMode.Swing: return MinRRSwing;
                default: return MinRRIntraday;
            }
        }
    }
}
