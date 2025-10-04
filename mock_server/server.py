#!/usr/bin/env python3
"""Lightweight mock server for API endpoints (no external deps).
Run: python mock_server/server.py

说明：
- 使用 Python 内置的 http.server 提供一个轻量级的 mock API 服务器，返回固定结构的 JSON 响应，便于本地调试前端/客户端。
- 实现了简单的 Bearer token 验证、若干常用模拟端点（登录、保存进度、成就领取、匹配等）。
"""
import json
from http.server import BaseHTTPRequestHandler, HTTPServer
from urllib.parse import urlparse, parse_qs
import uuid

HOST = '0.0.0.0'
PORT = 8000

class Handler(BaseHTTPRequestHandler):
    """
    请求处理类：实现简单的路由和 JSON 请求/响应处理。
    - _set_headers: 设置响应头（包括 CORS）
    - _parse_json: 从请求体解析 JSON
    - _require_auth: 简单检查 Authorization 头是否为 Bearer token
    - do_POST / do_GET: 根据 path 返回模拟响应
    """
    def _set_headers(self, status=200, content_type='application/json'):
        # 统一设置响应状态、Content-Type 与 CORS 头，便于前端调试时绕过跨域限制
        self.send_response(status)
        self.send_header('Content-Type', content_type)
        self.send_header('Access-Control-Allow-Origin', '*')
        self.send_header('Access-Control-Allow-Methods', 'GET, POST, OPTIONS')
        self.send_header('Access-Control-Allow-Headers', 'Content-Type, Authorization')
        self.end_headers()

    def do_OPTIONS(self):
        # 处理预检请求（CORS）
        self._set_headers()

    def _parse_json(self):
        # 从请求体读取指定长度字节并尝试解析为 JSON，返回 None 表示无或解析失败
        length = int(self.headers.get('Content-Length', 0))
        if length:
            raw = self.rfile.read(length)
            try:
                return json.loads(raw.decode('utf-8'))
            except Exception:
                return None
        return None

    def _require_auth(self):
        # 简单的 Bearer token 验证：检查 Authorization 头是否存在并以 'Bearer ' 开头
        auth = self.headers.get('Authorization')
        if not auth or not auth.startswith('Bearer '):
            self._set_headers(401)
            self.wfile.write(json.dumps({'code':'unauthorized','message':'Missing or invalid Authorization header'}).encode())
            return False
        return True

    def do_POST(self):
        parsed = urlparse(self.path)
        path = parsed.path

        if path == '/auth/login':
            # 登录模拟：接受 username 字段并返回模拟 token 与用户信息
            body = self._parse_json() or {}
            username = body.get('username','')
            # simple mock token
            token = 'mock-token-' + (username or 'anon')
            resp = {'token': token, 'userId': str(uuid.uuid4()), 'profile': {'username': username}}
            self._set_headers(200)
            self.wfile.write(json.dumps(resp).encode())
            return

        if path == '/auth/refresh':
            # 刷新 token 的模拟接口
            resp = {'token': 'mock-refreshed-token'}
            self._set_headers(200)
            self.wfile.write(json.dumps(resp).encode())
            return

        if path == '/save/state':
            # 保存游戏状态（需要认证），简单回显并返回 saveId
            if not self._require_auth():
                return
            body = self._parse_json() or {}
            # echo back with a save id
            resp = {'status':'ok','saveId': str(uuid.uuid4()), 'received': bool(body)}
            self._set_headers(200)
            self.wfile.write(json.dumps(resp).encode())
            return

        if path == '/achievement/claim':
            # 成就领取接口（需要认证），返回奖励列表示例
            if not self._require_auth():
                return
            body = self._parse_json() or {}
            aid = body.get('achievementId','unknown')
            resp = {'success': True, 'rewards': [{'type':'gold','amount':100}], 'achievementId': aid}
            self._set_headers(200)
            self.wfile.write(json.dumps(resp).encode())
            return

        if path == '/matchmaking/start':
            # 启动匹配模拟（需要认证），返回 matchId 并标记为 searching
            if not self._require_auth():
                return
            match_id = str(uuid.uuid4())
            resp = {'matchId': match_id, 'status':'searching'}
            self._set_headers(200)
            self.wfile.write(json.dumps(resp).encode())
            return

        # default: 未知的 POST 路径返回 404
        self._set_headers(404)
        self.wfile.write(json.dumps({'code':'not_found','message':'Unknown POST endpoint'}).encode())

    def do_GET(self):
        parsed = urlparse(self.path)
        path = parsed.path
        qs = parse_qs(parsed.query)

        if path == '/user/profile':
            # 返回模拟用户信息（需要认证）
            if not self._require_auth():
                return
            resp = {'userId': 'user-mock', 'username': 'mockuser', 'level': 10, 'gold': 1000}
            self._set_headers(200)
            self.wfile.write(json.dumps(resp).encode())
            return

        if path == '/achievement/list':
            # 返回成就列表（需要认证）
            if not self._require_auth():
                return
            resp = {'achievements':[{'id':1,'key':'first_win','progress':100},{'id':2,'key':'build_10','progress':30}]}
            self._set_headers(200)
            self.wfile.write(json.dumps(resp).encode())
            return

        if path == '/leaderboard':
            # 根据查询参数返回排行榜示例
            mode = qs.get('mode',['single'])[0]
            resp = {'mode': mode, 'entries':[{'userId':'u1','score':12345},{'userId':'u2','score':10000}]}
            self._set_headers(200)
            self.wfile.write(json.dumps(resp).encode())
            return

        if path == '/matchmaking/status':
            # 返回匹配状态示例，支持通过 querystring 传入 matchId
            match_id = qs.get('matchId',[''])[0]
            resp = {'matchId': match_id or 'unknown', 'status':'searching', 'estimatedWaitSec': 20}
            self._set_headers(200)
            self.wfile.write(json.dumps(resp).encode())
            return

        # default: 未知 GET 路径返回 404
        self._set_headers(404)
        self.wfile.write(json.dumps({'code':'not_found','message':'Unknown GET endpoint'}).encode())

if __name__ == '__main__':
    server = HTTPServer((HOST, PORT), Handler)
    print(f"Mock server running at http://{HOST}:{PORT}")
    try:
        server.serve_forever()
    except KeyboardInterrupt:
        print('\nShutting down')
        server.server_close()
