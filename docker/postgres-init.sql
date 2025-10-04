-- init SQL for mock/dev database (creates core tables)
CREATE EXTENSION IF NOT EXISTS pgcrypto;

CREATE TABLE IF NOT EXISTS users (
  id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
  username VARCHAR(64) NOT NULL UNIQUE,
  email VARCHAR(128),
  hashed_password VARCHAR(256),
  created_at TIMESTAMPTZ DEFAULT now(),
  last_login TIMESTAMPTZ,
  is_active BOOLEAN DEFAULT true
);

CREATE TABLE IF NOT EXISTS user_profile (
  user_id UUID PRIMARY KEY REFERENCES users(id),
  level INTEGER DEFAULT 1,
  exp BIGINT DEFAULT 0,
  gold BIGINT DEFAULT 0,
  tech_points BIGINT DEFAULT 0,
  settings JSONB,
  updated_at TIMESTAMPTZ DEFAULT now()
);

CREATE TABLE IF NOT EXISTS achievements (
  id SERIAL PRIMARY KEY,
  key VARCHAR(64) UNIQUE,
  name VARCHAR(128),
  description TEXT,
  reward JSONB,
  created_at TIMESTAMPTZ DEFAULT now()
);

CREATE TABLE IF NOT EXISTS user_achievements (
  id SERIAL PRIMARY KEY,
  user_id UUID REFERENCES users(id),
  achievement_id INTEGER REFERENCES achievements(id),
  progress JSONB,
  completed_at TIMESTAMPTZ,
  UNIQUE(user_id, achievement_id)
);

CREATE TABLE IF NOT EXISTS leaderboard (
  id SERIAL PRIMARY KEY,
  user_id UUID REFERENCES users(id),
  mode VARCHAR(32),
  score BIGINT,
  recorded_at TIMESTAMPTZ DEFAULT now()
);

CREATE TABLE IF NOT EXISTS matches (
  match_id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
  players JSONB,
  result JSONB,
  status VARCHAR(32),
  created_at TIMESTAMPTZ DEFAULT now(),
  finished_at TIMESTAMPTZ
);

CREATE TABLE IF NOT EXISTS transactions (
  id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
  user_id UUID REFERENCES users(id),
  txn_type VARCHAR(32),
  amount BIGINT,
  currency VARCHAR(8),
  status VARCHAR(16),
  provider_txn_id VARCHAR(128),
  created_at TIMESTAMPTZ DEFAULT now()
);

