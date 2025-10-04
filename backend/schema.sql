-- expeditions table
CREATE TABLE IF NOT EXISTS expeditions (
  id INTEGER PRIMARY KEY AUTOINCREMENT,
  user_id TEXT,
  node_id TEXT,
  duration_seconds INTEGER,
  status TEXT,
  created_at TEXT
);

-- transactions table (记录奖励/支付流水)
CREATE TABLE IF NOT EXISTS transactions (
  id INTEGER PRIMARY KEY AUTOINCREMENT,
  expedition_id INTEGER,
  user_id TEXT,
  txn_type TEXT,
  amount INTEGER,
  currency TEXT,
  status TEXT,
  provider_txn_id TEXT,
  reward_json TEXT,
  created_at TEXT
);
