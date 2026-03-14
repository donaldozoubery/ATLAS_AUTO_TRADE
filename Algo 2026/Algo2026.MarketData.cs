using System;
using cAlgo.API;

namespace cAlgo.Robots
{
    /// <summary>
    /// Gestion des données de marché : horaires, sessions, disponibilité.
    /// </summary>
    public partial class Algo2026
    {
        /// <summary>
        /// Parse le paramètre texte du timeframe HTF (H1, H4, D).
        /// </summary>
        private TimeFrame ParseTimeFrame(string s)
        {
            switch (s?.ToUpperInvariant())
            {
                case "H1": return TimeFrame.Hour;
                case "H4": return TimeFrame.Hour4;
                case "D":
                case "DAILY": return TimeFrame.Daily;
                default: return TimeFrame.Hour4;
            }
        }

        /// <summary>
        /// Indique si le marché est ouvert (hors week-end) et met à jour la session courante.
        /// </summary>
        private bool IsMarketOpen()
        {
            var time = Server.Time;
            var day = time.DayOfWeek;

            if (day == DayOfWeek.Saturday || day == DayOfWeek.Sunday)
            {
                if (DebugMode && _tickCount % 500 == 0)
                    Print("Weekend ferme");
                return false;
            }

            var hour = time.Hour;
            _currentSession = GetCurrentSession(hour);
            return true;
        }

        /// <summary>
        /// Retourne le nom de la session de trading selon l'heure (London, NewYork, Other).
        /// </summary>
        private string GetCurrentSession(int hour)
        {
            if (hour >= 8 && hour < 12) return "London";
            if (hour >= 13 && hour < 17) return "NewYork";
            return "Other";
        }
    }
}
