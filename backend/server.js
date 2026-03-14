const express = require('express');
const cors = require('cors');
const { CTraderConnection } = require('@reiryoku/ctrader-layer');

const app = express();
const PORT = process.env.PORT || 3000;

app.use(cors());
app.use(express.json());

// ---------------------------
// Configuration Open API
// ---------------------------

// NOTE: à remplir avec TES infos Open API
// - host/port : demo ou live
// - clientId / clientSecret : depuis https://openapi.ctrader.com
const OPENAPI_HOST = process.env.CTRADER_HOST || 'demo.ctraderapi.com';
const OPENAPI_PORT = Number(process.env.CTRADER_PORT || 5035);
const OPENAPI_CLIENT_ID = process.env.CTRADER_CLIENT_ID || '21805_9qJLxCQS23cF5rRV01yy9QsAiJJi8t5V7yPBajdEd5cyJS4gbS';
const OPENAPI_CLIENT_SECRET = process.env.CTRADER_CLIENT_SECRET || 'Iz3m2YmHTzCDH3VOnkW3K1tVP9SEO5F8ylrgabuSeaTirZIiPF';

// Id du compte à exposer aux investisseurs (lecture seule) + accessToken
// A définir en variables d'environnement avant de lancer le serveur :
//   $env:CTRADER_ACCESS_TOKEN="..."
//   $env:CTRADER_ACCOUNT_ID="123456789"
const OPENAPI_ACCESS_TOKEN = process.env.CTRADER_ACCESS_TOKEN || 'F4DA-EOepU1K_7e0CiObubyuddhywMmLnOWZxKK2MDE';
const OPENAPI_ACCOUNT_ID = Number(process.env.CTRADER_ACCOUNT_ID || 0);

const connection = new CTraderConnection({
  host: OPENAPI_HOST,
  port: OPENAPI_PORT
});

let isAppAuthed = false;
let isAccountAuthed = false;

async function connectOpenApi() {
  // Si tout est déjà auth, on ne refait rien
  if (connection.isOpen && isAppAuthed && (OPENAPI_ACCOUNT_ID === 0 || isAccountAuthed)) return;

  if (!connection.isOpen) {
    await connection.open();
  }

  // Authentification de l'application (une seule fois)
  if (!isAppAuthed) {
    await connection.sendCommand('ProtoOAApplicationAuthReq', {
      clientId: OPENAPI_CLIENT_ID,
      clientSecret: OPENAPI_CLIENT_SECRET
    });
    isAppAuthed = true;
    console.log('Connecté à cTrader Open API (application auth ok)');
  }

  // Authentification du compte (si infos fournies)
  if (!isAccountAuthed && OPENAPI_ACCOUNT_ID > 0 && OPENAPI_ACCESS_TOKEN !== 'A_REMPLIR_ACCESS_TOKEN') {
    await connection.sendCommand('ProtoOAAccountAuthReq', {
      ctidTraderAccountId: OPENAPI_ACCOUNT_ID,
      accessToken: OPENAPI_ACCESS_TOKEN
    });
    isAccountAuthed = true;
    console.log(`Compte cTrader authentifié (AccountId=${OPENAPI_ACCOUNT_ID})`);
  }
}

// Heartbeat pour garder la connexion vivante
setInterval(() => {
  if (connection.isOpen) {
    connection.sendHeartbeat();
  }
}, 25000);

// ---------------------------
// Endpoints API (pour l’instant mock)
// ---------------------------

// Santé de l’API / connexion OpenAPI
app.get('/api/health', (req, res) => {
  const openApiConnected = Boolean(connection.isOpen || connection.isConnected || connection.connected);
  res.json({
    status: 'ok',
    openApiConnected,
    openApiAppAuthed: isAppAuthed === true,
    openApiAccountAuthed: isAccountAuthed === true,
    accountId: OPENAPI_ACCOUNT_ID
  });
});

// Debug: info brute de compte depuis Open API (pour mise au point)
app.get('/api/debug/account', async (req, res) => {
  try {
    await connectOpenApi();
    if (!isAccountAuthed) {
      return res.status(500).json({
        error: 'Compte non authentifié. Définis CTRADER_ACCESS_TOKEN et CTRADER_ACCOUNT_ID puis redémarre le serveur.'
      });
    }

    const result = await connection.sendCommand('ProtoOAGetAccountInformationReq', {
      ctidTraderAccountId: OPENAPI_ACCOUNT_ID
    });

    res.json(result);
  } catch (e) {
    console.error('Erreur /api/debug/account:', e);
    res.status(500).json({ error: e.message || String(e) });
  }
});

// Debug: liste des comptes accessibles via accessToken (utile si plusieurs comptes)
app.get('/api/debug/accounts', async (req, res) => {
  try {
    await connectOpenApi();

    if (OPENAPI_ACCESS_TOKEN === 'A_REMPLIR_ACCESS_TOKEN') {
      return res.status(500).json({
        error: "AccessToken manquant. Définis CTRADER_ACCESS_TOKEN puis redémarre le serveur."
      });
    }

    const result = await connection.sendCommand('ProtoOAGetAccountListByAccessTokenReq', {
      accessToken: OPENAPI_ACCESS_TOKEN
    });

    res.json(result);
  } catch (e) {
    console.error('Erreur /api/debug/accounts:', e);
    res.status(500).json({ error: e.message || String(e) });
  }
});

// GET /api/investor/summary
app.get('/api/investor/summary', async (req, res) => {
  // TODO: remplacer par lecture réelle via Open API
  res.json({
    accountId: "123456",
    accountCurrency: "USD",
    symbol: "XAUUSD",
    botName: "Algo2026",
    balance: 10000.0,
    equity: 11250.5,
    profitNet: 1250.5,
    profitNetPercent: 12.5,
    tradesTotal: 120,
    tradesWin: 78,
    tradesLoss: 42,
    winRatePercent: 65.0,
    maxDrawdownPercent: 6.8,
    maxConsecutiveLosses: 3,
    currentMode: "Intraday",
    currentRiskPerTradePercent: 0.5,
    currentMinRR: 1.5,
    periodStart: "2026-02-01T00:00:00Z",
    periodEnd: "2026-02-21T23:59:59Z"
  });
});

// GET /api/investor/trades
app.get('/api/investor/trades', async (req, res) => {
  // TODO: brancher sur historique Open API (deals / positions fermées)
  res.json({
    page: 1,
    pageSize: 50,
    total: 1,
    items: [
      {
        tradeId: "987654321",
        positionId: "123456789",
        symbol: "XAUUSD",
        side: "Buy",
        volume: 1000,
        mode: "Intraday",
        openTime: "2026-02-20T08:15:00Z",
        closeTime: "2026-02-20T10:45:00Z",
        durationMinutes: 150,
        entryPrice: 2015.5,
        exitPrice: 2028.0,
        stopLoss: 1995.5,
        takeProfit: 2035.5,
        profit: 125.0,
        profitPips: 125.0,
        profitPercent: 1.2,
        rr: 1.6,
        status: "Win",
        trigger: "RejectionCandle",
        regime: "Uptrend",
        session: "London"
      }
    ]
  });
});

// GET /api/investor/equity-curve
app.get('/api/investor/equity-curve', async (req, res) => {
  // TODO: construire la courbe d’équité à partir des données Open API
  res.json({
    accountId: "123456",
    symbol: "XAUUSD",
    points: [
      { time: "2026-02-01T00:00:00Z", balance: 10000, equity: 10000, drawdownPercent: 0 },
      { time: "2026-02-05T12:00:00Z", balance: 10250, equity: 10280, drawdownPercent: 1.0 },
      { time: "2026-02-10T18:30:00Z", balance: 9800, equity: 9780, drawdownPercent: 4.5 }
    ]
  });
});

// GET /api/investor/risk-mm
app.get('/api/investor/risk-mm', async (req, res) => {
  // TODO: croiser config Algo2026 et stats réelles Open API
  res.json({
    accountId: "123456",
    symbol: "XAUUSD",
    config: {
      maxDailyDrawdownPercent: 15.0,
      maxConsecutiveLosses: 2,
      maxTradesPerDay: 2,
      slPips: 200,
      minRRScalp: 1.0,
      minRRIntraday: 1.5,
      minRRSwing: 2.0,
      riskPerTradeScalpPercent: 0.25,
      riskPerTradeIntradayPercent: 0.5,
      riskPerTradeSwingPercent: 0.75
    },
    observed: {
      maxDrawdownPercent: 6.8,
      maxConsecutiveLosses: 3,
      avgRiskPerTradePercent: 0.48,
      avgRRRealized: 1.65,
      tradesTotal: 120,
      rrBelowMinCount: 4,
      rrBelowMinPercent: 3.3
    }
  });
});

// ---------------------------
// Démarrage du serveur
// ---------------------------

app.listen(PORT, async () => {
  console.log(`Investor API listening on port ${PORT}`);
  try {
    await connectOpenApi();
  } catch (e) {
    console.error('Erreur connexion Open API:', e.message);
  }
});

