#!/usr/bin/env python3
import json
import urllib.request

# Mock server smoke test helpers for manual verification
BASE = 'http://localhost:8000'


def post(path, data=None, token=None):
    """
    发送 POST 请求并返回响应文本。
    - path: 路径（例如 '/auth/login'）
    - data: 可序列化为 JSON 的请求体（或 None）
    - token: 可选的 Bearer token，会被添加到 Authorization 头
    返回：响应字符串或错误信息字符串
    """
    url = BASE + path
    body = None
    if data is not None:
        body = json.dumps(data).encode('utf-8')
    req = urllib.request.Request(url, data=body, method='POST')
    req.add_header('Content-Type','application/json')
    if token:
        req.add_header('Authorization', 'Bearer ' + token)
    try:
        with urllib.request.urlopen(req, timeout=5) as resp:
            return resp.read().decode('utf-8')
    except Exception as e:
        # 返回错误信息字符串，便于调用方打印和手动调试
        return f'ERROR: {e}'


def get(path, token=None):
    """
    发送 GET 请求并返回响应文本，支持可选的 Bearer token。
    """
    url = BASE + path
    req = urllib.request.Request(url, method='GET')
    if token:
        req.add_header('Authorization', 'Bearer ' + token)
    try:
        with urllib.request.urlopen(req, timeout=5) as resp:
            return resp.read().decode('utf-8')
    except Exception as e:
        return f'ERROR: {e}'


if __name__ == '__main__':
    # 手动测试流程示例：登录 -> 使用 token 访问需要认证的接口 -> 检查公共接口
    print('-> POST /auth/login')
    r = post('/auth/login', {'username':'tester','password':'pass'})
    print(r)
    try:
        data = json.loads(r)
        token = data.get('token')
    except Exception:
        token = None
    print('\n-> GET /user/profile')
    print(get('/user/profile', token))
    print('\n-> POST /save/state')
    print(post('/save/state', {'levelId':'lvl_001','state':{'gold':100}}, token))
    print('\n-> GET /achievement/list')
    print(get('/achievement/list', token))
    print('\n-> POST /achievement/claim')
    print(post('/achievement/claim', {'achievementId':'achv_001'}, token))
    print('\n-> GET /leaderboard?mode=single')
    print(get('/leaderboard?mode=single'))
    print('\n-> POST /matchmaking/start')
    print(post('/matchmaking/start', None, token))
    print('\n-> GET /matchmaking/status?matchId=123')
    print(get('/matchmaking/status?matchId=123'))
