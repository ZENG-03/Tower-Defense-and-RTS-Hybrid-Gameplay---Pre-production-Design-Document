-- Migration: add reward_json column to transactions
-- Compatible with SQLite and Postgres
ALTER TABLE transactions ADD COLUMN reward_json TEXT;

