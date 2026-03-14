import pandas as pd
from sklearn.model_selection import train_test_split
from sklearn.ensemble import GradientBoostingClassifier
from sklearn.calibration import CalibratedClassifierCV
from sklearn.metrics import classification_report, roc_auc_score, roc_curve, confusion_matrix

try:
    from xgboost import XGBClassifier
except ImportError:
    XGBClassifier = None  # xgboost non installé, on l'ignorera

try:
    from lightgbm import LGBMClassifier
except ImportError:
    LGBMClassifier = None  # lightgbm non installé, on l'ignorera


def load_features(csv_path: str) -> pd.DataFrame:
    df = pd.read_csv(csv_path)
    # Ne garder que les trades avec un statut Win ou Loss (ignorer Open/BE éventuels)
    df = df[df["Status"].isin(["Win", "Loss"])]
    return df


FEATURE_COLS = [
    "EntryPrice", "StopLoss", "TakeProfit", "Volume", "RiskPercent",
    "EntrySpreadPips", "EmaFast", "EmaSlow", "Atr", "Rsi", "Volatility",
]
CAT_COLS = ["Direction", "Regime", "Trigger", "HtfTrendAtEntry", "AllowedDirectionAtEntry", "Session"]


def build_dataset(df: pd.DataFrame):
    # Label binaire : 1 = Win, 0 = Loss
    y = (df["Status"] == "Win").astype(int)

    X_num = df[FEATURE_COLS].copy()
    X_cat = pd.get_dummies(df[CAT_COLS], drop_first=True)
    X = pd.concat([X_num, X_cat], axis=1)

    return X, y


def train_and_eval(csv_path: str):
    df = load_features(csv_path)
    if df.empty:
        print("Pas de données dans le CSV (ou pas de trades Win/Loss).")
        return

    # Option : ne garder que les trades avec signal suffisamment "fort" en R
    if "RR" in df.columns:
        df = df[df["RR"].abs() >= 0.5]
        print(f"Trades après filtre |RR|>=0.5 : {len(df)}")
        if df.empty:
            print("Plus aucun trade après filtre RR, abandon.")
            return

    X, y = build_dataset(df)

    X_train, X_test, y_train, y_test = train_test_split(
        X, y, test_size=0.2, random_state=42, stratify=y
    )

    # Poids de classe pour modèles qui le supportent
    pos = y_train.sum()
    neg = len(y_train) - pos
    scale_pos_weight = float(neg) / float(pos) if pos > 0 else 1.0

    candidates = {}

    # 1) Gradient Boosting + calibration (toujours dispo)
    gb = GradientBoostingClassifier(
        n_estimators=300,
        learning_rate=0.05,
        max_depth=3,
        subsample=0.8,
        random_state=42,
    )
    candidates["gb_calib"] = CalibratedClassifierCV(gb, method="isotonic", cv=3)

    # 2) XGBoost (si dispo)
    if XGBClassifier is not None:
        xgb = XGBClassifier(
            n_estimators=400,
            learning_rate=0.05,
            max_depth=4,
            subsample=0.8,
            colsample_bytree=0.8,
            objective="binary:logistic",
            eval_metric="logloss",
            scale_pos_weight=scale_pos_weight,
            n_jobs=-1,
            random_state=42,
        )
        candidates["xgb"] = xgb
    else:
        print("xgboost non installé - modèle XGB ignoré.")

    # 3) LightGBM (si dispo)
    if LGBMClassifier is not None:
        lgbm = LGBMClassifier(
            n_estimators=400,
            learning_rate=0.05,
            max_depth=-1,
            subsample=0.8,
            colsample_bytree=0.8,
            objective="binary",
            class_weight="balanced",
            n_jobs=-1,
            random_state=42,
        )
        candidates["lgbm"] = lgbm
    else:
        print("lightgbm non installé - modèle LGBM ignoré.")

    best_model = None
    best_auc = -1.0
    best_threshold = 0.5

    for name, clf in candidates.items():
        print(f"\n=== Entraînement modèle: {name} ===")
        clf.fit(X_train, y_train)
        proba = clf.predict_proba(X_test)[:, 1]
        pred = (proba >= 0.5).astype(int)

        print("Rapport de classification (seuil=0.50):")
        print(classification_report(y_test, pred, digits=3))
        cm = confusion_matrix(y_test, pred)
        print("Matrice de confusion:")
        print(cm)

        try:
            auc = roc_auc_score(y_test, proba)
            fpr, tpr, thresholds = roc_curve(y_test, proba)
            youden = tpr - fpr
            idx = youden.argmax()
            thr = thresholds[idx]
            print(f"{name} ROC AUC: {auc:.3f} | Seuil optimum (Youden J): {thr:.2f}")
        except Exception as e:
            print(f"{name}: impossible de calculer ROC/AUC: {e}")
            auc = -1.0
            thr = 0.5

        if auc > best_auc:
            best_auc = auc
            best_model = clf
            best_threshold = thr

    if best_model is None:
        print("Aucun modèle n'a pu être entraîné correctement.")
        return

    print("\n=== Modèle choisi ===")
    print(f"Meilleur AUC: {best_auc:.3f}")
    print(f"Seuil optimum global: {best_threshold:.2f}")
    print("Utilise ce seuil dans MLMinProbability (par ex. arrondi à 0.05).")

    # Sauvegarde du modèle et des colonnes pour l'API de prédiction
    try:
        import joblib
        import os

        script_dir = os.path.dirname(os.path.abspath(__file__))
        model_path = os.path.join(script_dir, "algo2026_model.pkl")
        joblib.dump(best_model, model_path)
        print("Modèle sauvegardé dans algo2026_model.pkl")

        # Sauvegarder les noms des colonnes X (nécessaire pour l'API predict) + seuil recommandé
        meta = {
            "feature_columns": list(X_train.columns),
            "recommended_threshold": float(best_threshold),
            "best_auc": float(best_auc),
        }
        meta_path = os.path.join(script_dir, "algo2026_meta.pkl")
        joblib.dump(meta, meta_path)
        print("Métadonnées sauvegardées dans algo2026_meta.pkl")
    except ImportError:
        print("joblib non installé, modèle non sauvegardé. Installe-le avec: pip install joblib")


if __name__ == "__main__":
    import os

    # CSV dans le dossier ml à côté du script
    script_dir = os.path.dirname(os.path.abspath(__file__))
    csv_path = os.path.join(script_dir, "Algo2026_features.csv")

    if not os.path.isfile(csv_path):
        print(f"Fichier non trouve: {csv_path}")
        print("Place Algo2026_features.csv dans le dossier ml puis relance le script.")
    else:
        train_and_eval(csv_path)

