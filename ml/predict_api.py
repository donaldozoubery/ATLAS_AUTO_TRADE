"""
API FastAPI pour prédire Win/Loss à partir des features d'un signal Algo2026.
Lance avec: uvicorn predict_api:app --host 0.0.0.0 --port 5000
"""
import os
import numpy as np
from fastapi import FastAPI, HTTPException
from pydantic import BaseModel
from typing import Optional

app = FastAPI(title="Algo2026 ML Predict API")

_model = None
_meta = None
_script_dir = os.path.dirname(os.path.abspath(__file__))


def load_model():
    global _model, _meta
    if _model is not None:
        return
    try:
        import joblib
        model_path = os.path.join(_script_dir, "algo2026_model.pkl")
        meta_path = os.path.join(_script_dir, "algo2026_meta.pkl")
        if not os.path.isfile(model_path) or not os.path.isfile(meta_path):
            raise FileNotFoundError(
                "algo2026_model.pkl ou algo2026_meta.pkl manquant. Lance d'abord: python train_model.py"
            )
        _model = joblib.load(model_path)
        _meta = joblib.load(meta_path)
    except ImportError:
        raise ImportError("joblib et scikit-learn requis: pip install joblib scikit-learn")


class PredictRequest(BaseModel):
    EntryPrice: float
    StopLoss: float
    TakeProfit: float
    Volume: float
    RiskPercent: float
    EntrySpreadPips: float
    EmaFast: float
    EmaSlow: float
    Atr: float
    Rsi: float
    Volatility: float
    Direction: str  # "Buy" ou "Sell"
    Regime: str  # "Uptrend", "Downtrend", "Range", etc.
    Trigger: str  # "BreakAndRetest", "RejectionCandle", etc.
    HtfTrendAtEntry: str
    AllowedDirectionAtEntry: str  # "Both", "BuyOnly", "SellOnly"
    Session: str  # "London", "NY", "Asia", "Other"


@app.get("/health")
def health():
    return {"status": "ok"}


def _build_feature_row(req: PredictRequest, cols: list):
    """Construit un vecteur de features aligné sur les colonnes du modèle."""
    import pandas as pd

    row_num = {
        "EntryPrice": req.EntryPrice,
        "StopLoss": req.StopLoss,
        "TakeProfit": req.TakeProfit,
        "Volume": req.Volume,
        "RiskPercent": req.RiskPercent,
        "EntrySpreadPips": req.EntrySpreadPips,
        "EmaFast": req.EmaFast,
        "EmaSlow": req.EmaSlow,
        "Atr": req.Atr,
        "Rsi": req.Rsi,
        "Volatility": req.Volatility,
    }
    row_cat = {
        "Direction": req.Direction,
        "Regime": req.Regime,
        "Trigger": req.Trigger,
        "HtfTrendAtEntry": req.HtfTrendAtEntry,
        "AllowedDirectionAtEntry": req.AllowedDirectionAtEntry,
        "Session": req.Session,
    }

    values = []
    for c in cols:
        if c in row_num:
            values.append(row_num[c])
        elif "_" in c:
            # Colonne one-hot: "Category_Value" -> 1 si row_cat[Category]==Value
            cat, val = c.split("_", 1)
            if cat in row_cat:
                values.append(1.0 if str(row_cat[cat]) == val else 0.0)
            else:
                values.append(0.0)
        else:
            values.append(0.0)

    return pd.DataFrame([values], columns=cols)


@app.post("/predict")
def predict(req: PredictRequest):
    load_model()
    cols = _meta["feature_columns"]
    X = _build_feature_row(req, cols)

    pred = int(_model.predict(X)[0])
    proba = _model.predict_proba(X)[0]
    win_prob = float(proba[1])

    return {
        "prediction": pred,
        "win_probability": win_prob,
        "recommendation": "take" if win_prob >= 0.5 else "skip",
    }
