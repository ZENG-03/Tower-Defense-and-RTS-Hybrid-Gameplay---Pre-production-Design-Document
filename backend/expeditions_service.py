"""Simple Flask service to persist expeditions using SQLite or Postgres.
Run: python backend/expeditions_service.py

说明：
- 这是一个简单的 Flask 后端示例，用于保存和管理 "expeditions"（探索/远征）记录。
- 支持 SQLite（默认）或通过环境变量 DATABASE_URL 指定的 Postgres。
- 本文件中每个函数和关键步骤已添加中文注释以便团队理解实现细节。
"""
from flask import Flask, request, jsonify, g
import sqlite3
import os
# 使用时区感知的 UTC 时间以避免编辑器/库对 datetime.utcnow 的警告
from datetime import datetime, timezone
import json

# 数据库文件路径（默认使用位于同级目录下的 expeditions.db）
DB_PATH = os.path.join(os.path.dirname(__file__), 'expeditions.db')
# 如果设置了环境变量 DATABASE_URL，则使用该 URL 连接 Postgres
POSTGRES_URL = os.environ.get('DATABASE_URL')  # if provided, use Postgres

app = Flask(__name__)

# use_postgres: 是否使用 Postgres，而非 SQLite
use_postgres = False
pg_conn = None
try:
    if POSTGRES_URL:
        # 延迟导入 psycopg2，仅当提供 POSTGRES_URL 时尝试
        import psycopg2
        use_postgres = True
except Exception:
    # 若无法导入 psycopg2 或其它原因，回退到 SQLite
    use_postgres = False


def get_db():
    """
    获取数据库连接：
    - 如果使用 Postgres，返回单例连接 pg_conn（进程级），通过 psycopg2 连接
    - 否则在 Flask 应用上下文 g 中缓存 sqlite3 连接并返回

    返回值：数据库连接对象（sqlite3.Connection 或 psycopg2 connection）
    """
    global pg_conn
    if use_postgres:
        if pg_conn is None:
            # 创建并缓存 Postgres 连接（简单示例，真实应用建议使用连接池）
            pg_conn = psycopg2.connect(POSTGRES_URL)
        return pg_conn
    db = getattr(g, '_database', None)
    if db is None:
        # 仅在应用上下文中创建 sqlite 连接并设置 row_factory 方便以 dict 形式访问行
        db = g._database = sqlite3.connect(DB_PATH)
        db.row_factory = sqlite3.Row
    return db


def init_db():
    """
    初始化数据库 schema：
    - 从同级的 schema.sql 读取建表语句（使用 UTF-8 编码读取以兼容中文）
    - 对于 Postgres 使用 cursor.execute（schema 可能需适配），对于 sqlite 使用 executescript
    """
    schema_path = os.path.join(os.path.dirname(__file__), 'schema.sql')
    if use_postgres:
        conn = get_db()
        cur = conn.cursor()
        # 以显式 UTF-8 编码读取 schema 文件，避免因系统 locale 导致解码问题
        with open(schema_path, 'r', encoding='utf-8') as f:
            cur.execute(f.read())
        conn.commit()
    else:
        db = get_db()
        # 使用显式编码读取并一次性执行整个 SQL 脚本（支持多条语句）
        with open(schema_path, mode='r', encoding='utf-8') as f:
            db.executescript(f.read())
        db.commit()


@app.teardown_appcontext
def close_connection(exception):
    """
    Flask 应用上下文结束时关闭数据库连接：
    - 关闭 g._database（sqlite）
    - 若使用 Postgres，则尝试关闭全局 pg_conn 并清空缓存
    """
    global pg_conn
    db = getattr(g, '_database', None)
    if db is not None:
        db.close()
    if use_postgres and pg_conn is not None:
        try:
            pg_conn.close()
        except Exception:
            # 忽略关闭失败，主要用于进程退出前的清理
            pass
        pg_conn = None


@app.route('/expeditions', methods=['POST'])
def create_expedition():
    """
    创建一次远征记录（POST /expeditions）
    请求 JSON 字段示例：{ "userId": 123, "nodeId": "node_a", "durationSeconds": 60 }
    返回：包含 expeditionId 与状态的 JSON，HTTP 201
    """
    payload = request.get_json() or {}
    user_id = payload.get('userId')
    node_id = payload.get('nodeId')
    duration = int(payload.get('durationSeconds', 30))
    # 使用 timezone-aware 的 UTC 时间，避免未来的弃用警告并提高可移植性
    created_at = datetime.now(timezone.utc).isoformat()

    if use_postgres:
        # 使用 Postgres 占位符 %s
        conn = get_db()
        cur = conn.cursor()
        cur.execute('INSERT INTO expeditions (user_id, node_id, duration_seconds, status, created_at) VALUES (%s,%s,%s,%s,%s) RETURNING id',
                    (user_id, node_id, duration, 'running', created_at))
        eid = cur.fetchone()[0]
        conn.commit()
        return jsonify({'expeditionId': eid, 'status': 'running'}), 201
    else:
        # 使用 sqlite 占位符 ?
        db = get_db()
        cur = db.cursor()
        cur.execute('INSERT INTO expeditions (user_id, node_id, duration_seconds, status, created_at) VALUES (?,?,?,?,?)',
                    (user_id, node_id, duration, 'running', created_at))
        db.commit()
        eid = cur.lastrowid
        return jsonify({'expeditionId': eid, 'status': 'running'}), 201


@app.route('/expeditions/<int:eid>', methods=['GET'])
def get_expedition(eid):
    """
    获取单个远征详情（GET /expeditions/<id>）
    - 若记录不存在，返回 404
    - 对 Postgres/SQLite 使用不同的查询占位符，并统一返回 JSON
    """
    if use_postgres:
        conn = get_db()
        cur = conn.cursor()
        cur.execute('SELECT id, user_id, node_id, duration_seconds, status, created_at FROM expeditions WHERE id = %s', (eid,))
        row = cur.fetchone()
        if not row:
            return jsonify({'error':'not found'}), 404
        keys = ['id','user_id','node_id','duration_seconds','status','created_at']
        return jsonify(dict(zip(keys, row)))
    else:
        db = get_db()
        cur = db.cursor()
        cur.execute('SELECT * FROM expeditions WHERE id = ?', (eid,))
        row = cur.fetchone()
        if not row:
            return jsonify({'error':'not found'}), 404
        # sqlite3.Row 可直接转换为 dict
        return jsonify(dict(row))


@app.route('/expeditions', methods=['GET'])
def list_expeditions():
    """
    列出最近的远征（GET /expeditions）
    - 返回按创建时间降序的最多 100 条记录
    """
    if use_postgres:
        conn = get_db()
        cur = conn.cursor()
        cur.execute('SELECT id, user_id, node_id, duration_seconds, status, created_at FROM expeditions ORDER BY created_at DESC LIMIT 100')
        rows = cur.fetchall()
        keys = ['id','user_id','node_id','duration_seconds','status','created_at']
        return jsonify([dict(zip(keys, r)) for r in rows])
    else:
        db = get_db()
        cur = db.cursor()
        cur.execute('SELECT * FROM expeditions ORDER BY created_at DESC LIMIT 100')
        rows = cur.fetchall()
        return jsonify([dict(r) for r in rows])


@app.route('/expeditions/<int:eid>/complete', methods=['POST'])
def complete_expedition(eid):
    """
    将远征标记为完成并插入一条交易（reward）记录，返回示例奖励结构。
    - 真实场景中奖励计算会更复杂，这里返回一个示例静态奖励
    """
    # Mark expedition completed and return reward sample
    completed_at = datetime.now(timezone.utc).isoformat()
    # richer reward structure
    reward = {
        'gold': 100,
        'tech': 5,
        'items': [
            {'id': 'ancient_relic', 'count': 1}
        ]
    }
    reward_json = json.dumps(reward)

    if use_postgres:
        conn = get_db()
        cur = conn.cursor()
        # update expedition status
        cur.execute('UPDATE expeditions SET status = %s WHERE id = %s', ('completed', eid))
        # fetch expedition to get user_id
        cur.execute('SELECT user_id FROM expeditions WHERE id = %s', (eid,))
        row = cur.fetchone()
        user_id = row[0] if row else None
        # insert transaction record with reward_json
        cur.execute('INSERT INTO transactions (expedition_id, user_id, txn_type, amount, currency, status, provider_txn_id, reward_json, created_at) VALUES (%s,%s,%s,%s,%s,%s,%s,%s,%s)',
                    (eid, user_id, 'reward', reward['gold'], 'gold', 'confirmed', None, reward_json, completed_at))
        conn.commit()
    else:
        db = get_db()
        cur = db.cursor()
        cur.execute('UPDATE expeditions SET status = ? WHERE id = ?', ('completed', eid))
        cur.execute('SELECT user_id FROM expeditions WHERE id = ?', (eid,))
        row = cur.fetchone()
        user_id = row['user_id'] if row else None
        cur.execute('INSERT INTO transactions (expedition_id, user_id, txn_type, amount, currency, status, provider_txn_id, reward_json, created_at) VALUES (?,?,?,?,?,?,?,?,?)',
                    (eid, user_id, 'reward', reward['gold'], 'gold', 'confirmed', None, reward_json, completed_at))
        db.commit()
    return jsonify({'expeditionId': eid, 'status': 'completed', 'reward': reward})


@app.route('/expeditions/<int:eid>/cancel', methods=['POST'])
def cancel_expedition(eid):
    """
    取消远征：将状态置为 cancelled 并返回新的状态
    """
    # mark expedition cancelled
    if use_postgres:
        conn = get_db()
        cur = conn.cursor()
        cur.execute('UPDATE expeditions SET status = %s WHERE id = %s', ('cancelled', eid))
        conn.commit()
    else:
        db = get_db()
        cur = db.cursor()
        cur.execute('UPDATE expeditions SET status = ? WHERE id = ?', ('cancelled', eid))
        db.commit()
    return jsonify({'expeditionId': eid, 'status': 'cancelled'})


if __name__ == '__main__':
    # ensure DB exists or migrations applied
    if use_postgres:
        # For Postgres we assume the container init sets up schema; attempt to create if missing
        try:
            conn = get_db()
            cur = conn.cursor()
            # try a simple select
            cur.execute("SELECT 1")
        except Exception:
            with app.app_context():
                init_db()
            print('Initialized Postgres DB via schema.sql')
    else:
        if not os.path.exists(DB_PATH):
            with app.app_context():
                init_db()
            print('Initialized SQLite DB at', DB_PATH)
    app.run(host='0.0.0.0', port=5001)
