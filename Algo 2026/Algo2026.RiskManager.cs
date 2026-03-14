using System;
using cAlgo.API;

namespace cAlgo.Robots
{
    /// <summary>
    /// Gestion du risque : limites de trading, taille de position, SL/TP, validation RR.
    /// </summary>
    public partial class Algo2026
    {
        /// <summary>
        /// Vérifie les limites de trading (délai, positions ouvertes, jour, drawdown, max trades).
        /// </summary>
        private bool CheckTradingLimits()
        {
            var now = Server.Time;

            if (_lastTradeTime != DateTime.MinValue && (now - _lastTradeTime).TotalMinutes < 5)
            {
                if (DebugMode && _tickCount % 50 == 0)
                    Print("Trop tot: {0} min depuis dernier trade", (now - _lastTradeTime).TotalMinutes);
                return false;
            }

            var openPositions = Positions.FindAll("Bot2026", SymbolName);
            if (openPositions.Length > 0)
            {
                if (DebugMode && _tickCount % 50 == 0)
                    Print("Pas de trade: {0} positions deja ouvertes", openPositions.Length);
                return false;
            }

            var today = now.Date;

            if (today > _lastTradeDate)
            {
                _tradesToday = 0;
                _dailyProfit = 0;
                _lastTradeDate = today;
                _isDailyStop = false;
                _consecutiveLosses = 0;
                _peakEquity = Account.Equity;
                _currentEquity = Account.Equity;
                Print("Nouveau jour - Compteurs reset, PeakEquity={0}", _peakEquity);
            }

            if (_consecutiveLosses >= MaxConsecutiveLosses)
            {
                if (DebugMode && _tickCount % 50 == 0)
                    Print("Arret: {0} pertes consecutives", _consecutiveLosses);
                _isDailyStop = true;
                return false;
            }

            _currentEquity = Account.Equity;
            double drawdownPercent = (_peakEquity - _currentEquity) / _peakEquity * 100;

            if (drawdownPercent > MaxDailyDrawdown)
            {
                if (DebugMode)
                    Print("Arret drawdown: {0:F2}% > {1}%", drawdownPercent, MaxDailyDrawdown);
                _isDailyStop = true;
                return false;
            }

            if (_currentEquity > _peakEquity)
                _peakEquity = _currentEquity;

            if (_tradesToday >= MaxTradesPerDay)
            {
                if (DebugMode && _tickCount % 50 == 0)
                    Print("Limite trades/jour: {0}", _tradesToday);
                return false;
            }

            return true;
        }

        /// <summary>
        /// Calcule la taille de position (volume en unités) selon le risque ou lot fixe.
        /// </summary>
        private double CalculatePositionSize(double riskAmount)
        {
            var symbol = Symbol;

            if (LotFixe)
            {
                // Gestion dynamique des lots : on ajuste le lot fixe en fonction du niveau actuel
                double effectiveLot = LotInput;
                if (DynamicLotUp && LotStep > 0)
                {
                    double levelLot = LotBase + _lotLevel * LotStep;
                    // plafonné à 0.10 lot max
                    if (levelLot > 0.10)
                        levelLot = 0.10;
                    effectiveLot = Math.Max(effectiveLot, levelLot);
                }

                double fixedVolume = effectiveLot * 100;
                double volMin = symbol.VolumeInUnitsMin;
                double volMax = symbol.VolumeInUnitsMax;
                fixedVolume = Math.Max(fixedVolume, volMin);
                fixedVolume = Math.Min(fixedVolume, volMax);
                if (DebugMode)
                    Print("Volume Fixe: {0} lots (niveau {1}) = {2} units", effectiveLot, _lotLevel, fixedVolume);
                return fixedVolume;
            }

            double minVolume = symbol.VolumeInUnitsMin;
            // XAUUSD : valeur pip ~10 USD par 0.01 lot (1000 units) selon prix spot
            double pipValuePerLot = 10.0;
            double slPips = SLInputPips;
            double maxLossPerThousandUnits = pipValuePerLot * slPips; // ex: 10 * 200 = 2000 USD pour 1000 units
            if (maxLossPerThousandUnits <= 0) maxLossPerThousandUnits = 150;

            double volume = (riskAmount / maxLossPerThousandUnits) * 1000;
            volume = Math.Round(volume / minVolume) * minVolume;

            double maxVolume = Math.Min(symbol.VolumeInUnitsMax, 10000);
            volume = Math.Min(volume, maxVolume);
            volume = Math.Max(volume, minVolume);

            if (DebugMode && _tickCount % 100 == 0)
                Print("Volume: Balance={0} Risk={1} Volume={2} units",
                    Account.Balance, riskAmount, volume);

            return volume;
        }

        /// <summary>
        /// Calcule le niveau Stop Loss selon les pips paramétrés.
        /// </summary>
        private double CalculateSL(TradeDirection direction)
        {
            if (_atr == null)
                return 0;

            double fixeDistance = SLInputPips * Symbol.PipSize;

            if (DebugMode && _tickCount % 500 == 0)
                Print("DEBUG SL: Pips={0} Distance={1}", SLInputPips, fixeDistance);

            if (direction == TradeDirection.Buy)
                return Symbol.Ask - fixeDistance;
            return Symbol.Bid + fixeDistance;
        }

        /// <summary>
        /// Calcule le Take Profit selon le RR minimum du mode.
        /// </summary>
        private double CalculateTP(TradeDirection direction, double sl)
        {
            var symbol = Symbol;
            // Distance SL = distance entrée → SL (Ask pour Buy, Bid pour Sell)
            double slDistance = direction == TradeDirection.Buy
                ? Math.Abs(symbol.Ask - sl)
                : Math.Abs(symbol.Bid - sl);
            double minRR = GetModeMinRR();
            double tpDistance = slDistance * minRR;

            if (direction == TradeDirection.Buy)
                return symbol.Ask + tpDistance;
            return symbol.Bid - tpDistance;
        }

        /// <summary>
        /// Valide que le signal respecte le ratio Risk-Reward minimum du mode.
        /// </summary>
        private bool ValidateRiskReward(EntrySignal signal)
        {
            if (!signal.IsValid)
                return false;

            double slDistance = Math.Abs(signal.EntryPrice - signal.SL);
            double tpDistance = Math.Abs(signal.TP - signal.EntryPrice);

            if (slDistance <= 0)
                return false;

            double rr = tpDistance / slDistance;
            double minRR = GetModeMinRR();

            if (rr < minRR)
            {
                if (DebugMode && _tickCount % 300 == 0)
                    Print("RR insuffisant: {0:F2} < {1}", rr, minRR);
                return false;
            }

            return true;
        }

        /// <summary>
        /// SL mobile par paliers en R (méthode FTMO) :
        /// +1R -> SL à BE, +2R -> SL à +1R, +3R -> SL à +2R.
        /// </summary>
        private void ManageTrailingStops()
        {
            if (!SlGestionBot)
                return;

            // On gère les positions sur ce symbole :
            //  - label \"Bot2026\" (prises par le bot)
            //  - label vide (positions manuelles sur le compte), pour que le bot puisse aussi les gérer
            if (Positions == null || Positions.Count == 0)
                return;

            foreach (var position in Positions)
            {
                if (position.SymbolName != SymbolName)
                    continue;

                // On ignore les positions d'autres bots (labels différents)
                if (position.Label != "Bot2026" && !string.IsNullOrEmpty(position.Label))
                    continue;

                // Retrouver l'enregistrement du trade pour avoir le SL initial (R)
                var record = _tradeHistory.FindLast(r => r.Id == position.Id.ToString());
                if (record.Id == null)
                {
                    // Position ouverte manuellement ou avant le démarrage : on crée un enregistrement minimal
                    double slDistance = SLInputPips * Symbol.PipSize;
                    double initialSL = position.TradeType == TradeType.Buy
                        ? position.EntryPrice - slDistance
                        : position.EntryPrice + slDistance;
                    double initialTP = position.TradeType == TradeType.Buy
                        ? position.EntryPrice + slDistance * GetModeMinRR()
                        : position.EntryPrice - slDistance * GetModeMinRR();
                    double spreadAtAttachPips = Symbol.Spread / Symbol.PipSize;

                    record = new TradeRecord
                    {
                        Id = position.Id.ToString(),
                        OpenTime = position.EntryTime,
                        Mode = _currentMode,
                        Symbol = position.SymbolName,
                        Direction = position.TradeType == TradeType.Buy ? TradeDirection.Buy : TradeDirection.Sell,
                        EntryPrice = position.EntryPrice,
                        StopLoss = initialSL,
                        TakeProfit = position.TakeProfit ?? initialTP,
                        Volume = position.VolumeInUnits,
                        RiskPercent = GetModeRiskPercent(),
                        EntrySpreadPips = spreadAtAttachPips,
                        Reason = string.IsNullOrEmpty(position.Label) ? "ManualAttached" : "Reattached",
                        Session = _currentSession,
                        Regime = _currentRegime,
                        Trigger = TriggerType.None,
                        Status = "Open"
                    };
                    _tradeHistory.Add(record);
                }

                double entry = record.EntryPrice;
                double initialSLFromRecord = record.StopLoss;
                double R = Math.Abs(entry - initialSLFromRecord);

                // R trop petit ou non défini
                if (R <= Symbol.PipSize)
                    continue;

                double currentPrice = position.TradeType == TradeType.Buy ? Symbol.Bid : Symbol.Ask;
                double moveInFavor = position.TradeType == TradeType.Buy
                    ? currentPrice - entry
                    : entry - currentPrice;

                var timeInPosition = Server.Time - position.EntryTime;
                double? currentSL = position.StopLoss;

                // Règle 30 min : si la position est ouverte depuis 30 min,
                // mettre le SL à BE (compensé du spread) dès que le marché est positif,
                // puis laisser les autres règles (RR1, RR2, etc.) prendre le relais.
                if (timeInPosition.TotalMinutes >= 30)
                {
                    double spreadPipsForRecord = record.EntrySpreadPips ?? 0;
                    // Pour la règle 30 min, on ne garde que le spread pour éviter les petits négatifs,
                    // sans ajouter BEOffsetPips (qui reste utilisé pour le trailing classique RR1).
                    double offsetPipsForBE = spreadPipsForRecord;
                    bool slNotAtBE = position.TradeType == TradeType.Buy
                        ? (!currentSL.HasValue || currentSL.Value < entry - Symbol.PipSize)
                        : (!currentSL.HasValue || currentSL.Value > entry + Symbol.PipSize);

                    if (slNotAtBE && moveInFavor > 0)
                    {
                        double beOffsetPrice = offsetPipsForBE * Symbol.PipSize;
                        double bePrice = position.TradeType == TradeType.Buy
                            ? entry + beOffsetPrice
                            : entry - beOffsetPrice;
                        ModifyPosition(position, bePrice, position.TakeProfit);
                        if (DebugMode)
                            Print("30min BE -> Pos {0} | SL à BE+offset (temps: {1:F0} min)", position.Id, timeInPosition.TotalMinutes);
                        continue;
                    }
                }

                if (moveInFavor <= 0)
                    continue;

                double multiple = moveInFavor / R;

                // Règles de base :
                //  - RR1 : SL à BE
                //  - RR2 : SL à RR1
                double baseSL;

                if (multiple >= 2.0)
                {
                    // RR2 -> SL à +1R
                    baseSL = position.TradeType == TradeType.Buy
                        ? entry + R
                        : entry - R;
                }
                else if (multiple >= 1.0)
                {
                    // RR1 -> SL à BE (+ offset pour compenser le spread)
                    double spreadPipsForRecord = record.EntrySpreadPips ?? 0;
                    double offsetPipsForBE = spreadPipsForRecord + BEOffsetPips;
                    double beOffsetPrice = offsetPipsForBE * Symbol.PipSize;
                    baseSL = position.TradeType == TradeType.Buy
                        ? entry + beOffsetPrice
                        : entry - beOffsetPrice;
                }
                else
                {
                    continue;
                }

                // A partir de RR1 atteint, on décale le SL tous les 500 pips supplémentaires
                double pipSize = Symbol.PipSize;
                double profitPips = moveInFavor / pipSize;
                double rPips = R / pipSize;

                // baseSL exprimé en pips par rapport à l'entrée (0 ou R)
                double baseSlPips = position.TradeType == TradeType.Buy
                    ? (baseSL - entry) / pipSize
                    : (entry - baseSL) / pipSize;

                double targetSlPips = baseSlPips;

                if (profitPips > rPips)
                {
                    double extraPipsAfterR1 = profitPips - rPips;
                    int steps = (int)(extraPipsAfterR1 / 500.0);
                    if (steps > 0)
                        targetSlPips = baseSlPips + steps * 500.0;
                }

                double newSL = position.TradeType == TradeType.Buy
                    ? entry + targetSlPips * pipSize
                    : entry - targetSlPips * pipSize;

                // Ne jamais desserrer le SL (on ne le déplace que dans le sens du gain)
                if (currentSL.HasValue)
                {
                    if (position.TradeType == TradeType.Buy && newSL <= currentSL.Value + Symbol.PipSize)
                        continue;
                    if (position.TradeType == TradeType.Sell && newSL >= currentSL.Value - Symbol.PipSize)
                        continue;
                }

                ModifyPosition(position, newSL, position.TakeProfit);

                if (DebugMode)
                    Print("Trailing SL -> Pos {0} | R={1:F2} | Multiple={2:F2} | SL:{3} -> {4}",
                        position.Id, R, multiple, currentSL, newSL);
            }
        }
    }
}
