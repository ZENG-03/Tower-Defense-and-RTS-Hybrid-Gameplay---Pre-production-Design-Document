import sqlite3, os
p = os.path.join(os.path.dirname(__file__), 'expeditions.db')
# p: expeditions.db 的路径，用于连接并检查数据库内容
print('DB path:', p)
print('Exists:', os.path.exists(p))
if not os.path.exists(p):
    # 若数据库文件不存在，退出并提示（此脚本用于快速查看本地 sqlite 数据库）
    raise SystemExit('DB not found')
conn = sqlite3.connect(p)
# 使用 sqlite3.Row 使得查询结果可以像字典一样通过列名访问
conn.row_factory = sqlite3.Row
cur = conn.cursor()
# 列出所有表名，便于快速确认 schema
cur.execute("SELECT name FROM sqlite_master WHERE type='table'")
print('Tables:', [r[0] for r in cur.fetchall()])
print('\nExpeditions:')
# 输出 expeditions 表的关键字段（按 id 排序），并以 dict 形式打印每一行
for r in cur.execute('SELECT id, user_id, node_id, duration_seconds, status, created_at FROM expeditions ORDER BY id'):
    print(dict(r))
print('\nTransactions:')
# 输出 transactions 表内容，包含 reward_json 字段（字符串形式），便于核对交易记录
for r in cur.execute('SELECT id, expedition_id, user_id, txn_type, amount, currency, status, reward_json, created_at FROM transactions ORDER BY id'):
    print(dict(r))
conn.close()
# 关闭连接，结束脚本
