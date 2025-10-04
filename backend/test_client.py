import urllib.request
import urllib.parse
import json
import time
import sqlite3
import os

# BASE: 后端服务地址（在本地运行 expeditions_service.py 时为 http://localhost:5001）
BASE = 'http://localhost:5001'


def post(path, data=None):
    """
    发送 POST 请求的简单封装：
    - 如果 data 为 None，发送空 body
    - 否则将数据以 JSON 编码并设置 Content-Type
    返回响应 body 的字符串形式
    """
    url = BASE + path
    if data is None:
        data = ''
        req = urllib.request.Request(url, data=data.encode('utf-8'), method='POST')
    else:
        payload = json.dumps(data).encode('utf-8')
        req = urllib.request.Request(url, data=payload, headers={'Content-Type':'application/json'}, method='POST')
    with urllib.request.urlopen(req, timeout=10) as resp:
        return resp.read().decode('utf-8')


def get(path):
    """简单的 GET 请求封装，返回响应文本。"""
    url = BASE + path
    with urllib.request.urlopen(url, timeout=10) as resp:
        return resp.read().decode('utf-8')


if __name__ == '__main__':
    # 简单的手动测试脚本：
    # 1) 创建远征
    # 2) 等待短时间
    # 3) 标记完成并打印响应
    # 4) 如果本地存在 SQLite DB，则打印最近的 transactions
    print('Creating expedition...')
    try:
        resp = post('/expeditions', {'userId':'u_test', 'nodeId':'n1', 'durationSeconds':2})
        print('Create response:', resp)
        j = json.loads(resp)
        eid = j.get('expeditionId')
        time.sleep(1)

        print('Completing expedition id', eid)
        resp2 = post(f'/expeditions/{eid}/complete')
        print('Complete response:', resp2)

        # inspect SQLite DB
        db_path = os.path.join(os.path.dirname(__file__), 'expeditions.db')
        print('Inspecting DB at', db_path)
        if os.path.exists(db_path):
            conn = sqlite3.connect(db_path)
            cur = conn.cursor()
            cur.execute('SELECT id, expedition_id, user_id, txn_type, amount, currency, status, reward_json, created_at FROM transactions ORDER BY id DESC LIMIT 5')
            rows = cur.fetchall()
            print('Recent transactions:')
            for r in rows:
                print(r)
            conn.close()
        else:
            print('DB file not found')
    except Exception as e:
        # 打印异常（网络错误、解析错误等），便于手动调试服务）
        print('ERROR:', e)
