import os
import sys
import sqlite3
import json
import pytest

# 确保项目根目录在 sys.path 中，这样在任何工作目录下运行 pytest 时都能导入 backend 包
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
if ROOT not in sys.path:
    sys.path.insert(0, ROOT)

import backend.expeditions_service as svc


@pytest.fixture()
def temp_db_path(tmp_path):
    # 使用临时路径创建测试用 sqlite 数据库文件路径，避免污染本地开发数据库
    p = tmp_path / "test_expeditions.db"
    return str(p)


def test_complete_writes_reward_json(temp_db_path):
    """
    集成测试：
    - 将服务的 DB_PATH 指向临时文件并初始化 schema
    - 使用 Flask 测试客户端创建一条远征并标记为完成
    - 断言 HTTP 响应以及数据库中 transactions.reward_json 字段已写入并可解析为 JSON
    """
    # Point the service to a temporary DB and initialize schema
    svc.DB_PATH = temp_db_path
    svc.use_postgres = False
    # ensure no lingering global connection
    try:
        with svc.app.app_context():
            svc.init_db()
    except Exception as e:
        pytest.fail(f"init_db failed: {e}")

    client = svc.app.test_client()

    # Create an expedition
    create_resp = client.post('/expeditions', json={'userId': 'test_user', 'nodeId': 'n1', 'durationSeconds': 1})
    assert create_resp.status_code == 201
    j = create_resp.get_json()
    eid = j.get('expeditionId')
    assert eid is not None

    # Complete the expedition
    complete_resp = client.post(f'/expeditions/{eid}/complete')
    assert complete_resp.status_code == 200
    cj = complete_resp.get_json()
    assert cj.get('status') == 'completed'
    assert 'reward' in cj

    # Inspect DB to ensure transactions.reward_json saved
    conn = sqlite3.connect(temp_db_path)
    conn.row_factory = sqlite3.Row
    cur = conn.cursor()
    cur.execute('SELECT id, expedition_id, user_id, txn_type, amount, currency, status, reward_json FROM transactions WHERE expedition_id = ?', (eid,))
    rows = cur.fetchall()
    conn.close()

    assert len(rows) >= 1, 'No transaction row found for expedition'
    row = rows[0]
    reward_json = row['reward_json']
    assert reward_json is not None
    # parse json
    parsed = json.loads(reward_json)
    assert 'gold' in parsed and 'items' in parsed
