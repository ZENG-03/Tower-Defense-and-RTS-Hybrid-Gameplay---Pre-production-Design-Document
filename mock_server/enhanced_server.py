#!/usr/bin/env python3
"""
增强版Mock服务器，支持埋点事件表驱动发送和重试队列
运行: python mock_server/enhanced_server.py

功能:
- 基于埋点事件表的API响应
- 重试队列机制
- 数据持久化
- 更完整的API实现
"""

import json
import sqlite3
import threading
import time
import uuid
from datetime import datetime, timedelta
from http.server import BaseHTTPRequestHandler, HTTPServer
from urllib.parse import urlparse, parse_qs
from typing import Dict, List, Optional, Any
import logging

# 配置日志
logging.basicConfig(level=logging.INFO, format='%(asctime)s - %(levelname)s - %(message)s')
logger = logging.getLogger(__name__)

HOST = '0.0.0.0'
PORT = 8000

class AnalyticsEvent:
    """埋点事件数据结构"""
    def __init__(self, event_name: str, params: Dict[str, Any], timestamp: Optional[datetime] = None):
        self.event_name = event_name
        self.params = params
        self.timestamp = timestamp or datetime.now()
        self.id = str(uuid.uuid4())

class RetryQueue:
    """重试队列管理器"""
    def __init__(self, max_retries: int = 3, retry_delay: float = 1.0):
        self.max_retries = max_retries
        self.retry_delay = retry_delay
        self.queue = []
        self.lock = threading.Lock()
        self.running = False
        self.worker_thread = None

    def start(self):
        """启动重试队列工作线程"""
        if not self.running:
            self.running = True
            self.worker_thread = threading.Thread(target=self._worker, daemon=True)
            self.worker_thread.start()
            logger.info("重试队列已启动")

    def stop(self):
        """停止重试队列"""
        self.running = False
        if self.worker_thread:
            self.worker_thread.join()
        logger.info("重试队列已停止")

    def add_event(self, event: AnalyticsEvent, retry_count: int = 0):
        """添加事件到重试队列"""
        with self.lock:
            self.queue.append({
                'event': event,
                'retry_count': retry_count,
                'next_retry': datetime.now() + timedelta(seconds=self.retry_delay * (retry_count + 1))
            })
        logger.info(f"事件已添加到重试队列: {event.event_name}")

    def _worker(self):
        """重试队列工作线程"""
        while self.running:
            try:
                with self.lock:
                    current_time = datetime.now()
                    ready_events = [item for item in self.queue if item['next_retry'] <= current_time]
                    self.queue = [item for item in self.queue if item['next_retry'] > current_time]

                for item in ready_events:
                    self._process_retry(item)

                time.sleep(0.1)  # 避免CPU占用过高
            except Exception as e:
                logger.error(f"重试队列工作线程错误: {e}")

    def _process_retry(self, item: Dict):
        """处理重试事件"""
        event = item['event']
        retry_count = item['retry_count']

        try:
            # 模拟发送事件（实际项目中这里会调用真实的分析服务）
            success = self._send_analytics_event(event)
            
            if success:
                logger.info(f"事件发送成功: {event.event_name}")
            else:
                raise Exception("发送失败")

        except Exception as e:
            logger.warning(f"事件发送失败 (重试 {retry_count + 1}/{self.max_retries}): {event.event_name}, 错误: {e}")
            
            if retry_count < self.max_retries - 1:
                # 重新添加到队列
                self.add_event(event, retry_count + 1)
            else:
                logger.error(f"事件最终发送失败: {event.event_name}")

    def _send_analytics_event(self, event: AnalyticsEvent) -> bool:
        """模拟发送分析事件"""
        # 模拟网络延迟和偶尔的失败
        time.sleep(0.1)
        import random
        return random.random() > 0.2  # 80% 成功率

class DatabaseManager:
    """数据库管理器"""
    def __init__(self, db_path: str = "mock_server.db"):
        self.db_path = db_path
        self.init_database()

    def init_database(self):
        """初始化数据库表"""
        with sqlite3.connect(self.db_path) as conn:
            cursor = conn.cursor()
            
            # 用户表
            cursor.execute('''
                CREATE TABLE IF NOT EXISTS users (
                    id TEXT PRIMARY KEY,
                    username TEXT UNIQUE NOT NULL,
                    password_hash TEXT,
                    created_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
                    last_login TIMESTAMP,
                    profile_data TEXT
                )
            ''')
            
            # 存档表
            cursor.execute('''
                CREATE TABLE IF NOT EXISTS save_states (
                    id TEXT PRIMARY KEY,
                    user_id TEXT NOT NULL,
                    level_id TEXT,
                    snapshot TEXT,
                    checksum TEXT,
                    created_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
                    FOREIGN KEY (user_id) REFERENCES users (id)
                )
            ''')
            
            # 成就表
            cursor.execute('''
                CREATE TABLE IF NOT EXISTS achievements (
                    id TEXT PRIMARY KEY,
                    user_id TEXT NOT NULL,
                    achievement_id TEXT NOT NULL,
                    progress INTEGER DEFAULT 0,
                    completed BOOLEAN DEFAULT FALSE,
                    claimed BOOLEAN DEFAULT FALSE,
                    created_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
                    FOREIGN KEY (user_id) REFERENCES users (id)
                )
            ''')
            
            # 排行榜表
            cursor.execute('''
                CREATE TABLE IF NOT EXISTS leaderboard (
                    id TEXT PRIMARY KEY,
                    user_id TEXT NOT NULL,
                    mode TEXT NOT NULL,
                    score INTEGER NOT NULL,
                    created_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
                    FOREIGN KEY (user_id) REFERENCES users (id)
                )
            ''')
            
            # 分析事件表
            cursor.execute('''
                CREATE TABLE IF NOT EXISTS analytics_events (
                    id TEXT PRIMARY KEY,
                    event_name TEXT NOT NULL,
                    params TEXT,
                    timestamp TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
                    sent BOOLEAN DEFAULT FALSE
                )
            ''')
            
            conn.commit()
            logger.info("数据库初始化完成")

    def get_connection(self):
        """获取数据库连接"""
        return sqlite3.connect(self.db_path)

class MockServerHandler(BaseHTTPRequestHandler):
    """增强版Mock服务器处理器"""
    
    def __init__(self, *args, **kwargs):
        self.db_manager = DatabaseManager()
        self.retry_queue = RetryQueue()
        self.retry_queue.start()
        super().__init__(*args, **kwargs)

    def _set_headers(self, status=200, content_type='application/json'):
        """设置响应头"""
        self.send_response(status)
        self.send_header('Content-Type', content_type)
        self.send_header('Access-Control-Allow-Origin', '*')
        self.send_header('Access-Control-Allow-Methods', 'GET, POST, OPTIONS, PUT, DELETE')
        self.send_header('Access-Control-Allow-Headers', 'Content-Type, Authorization')
        self.end_headers()

    def do_OPTIONS(self):
        """处理预检请求"""
        self._set_headers()

    def _parse_json(self) -> Optional[Dict]:
        """解析JSON请求体"""
        length = int(self.headers.get('Content-Length', 0))
        if length:
            raw = self.rfile.read(length)
            try:
                return json.loads(raw.decode('utf-8'))
            except Exception as e:
                logger.error(f"JSON解析失败: {e}")
                return None
        return None

    def _require_auth(self) -> Optional[str]:
        """验证Bearer token"""
        auth = self.headers.get('Authorization')
        if not auth or not auth.startswith('Bearer '):
            self._set_headers(401)
            self.wfile.write(json.dumps({
                'code': 'unauthorized',
                'message': 'Missing or invalid Authorization header'
            }).encode())
            return None
        return auth[7:]  # 移除 'Bearer ' 前缀

    def _track_analytics_event(self, event_name: str, params: Dict[str, Any]):
        """跟踪分析事件"""
        event = AnalyticsEvent(event_name, params)
        
        # 保存到数据库
        with self.db_manager.get_connection() as conn:
            cursor = conn.cursor()
            cursor.execute('''
                INSERT INTO analytics_events (id, event_name, params, timestamp)
                VALUES (?, ?, ?, ?)
            ''', (event.id, event.event_name, json.dumps(event.params), event.timestamp))
            conn.commit()
        
        # 添加到重试队列
        self.retry_queue.add_event(event)
        
        logger.info(f"分析事件已记录: {event_name}")

    def do_POST(self):
        """处理POST请求"""
        parsed = urlparse(self.path)
        path = parsed.path

        if path == '/auth/login':
            self._handle_login()
        elif path == '/auth/refresh':
            self._handle_refresh()
        elif path == '/save/state':
            self._handle_save_state()
        elif path == '/achievement/claim':
            self._handle_achievement_claim()
        elif path == '/matchmaking/start':
            self._handle_matchmaking_start()
        elif path == '/analytics/track':
            self._handle_analytics_track()
        else:
            self._set_headers(404)
            self.wfile.write(json.dumps({
                'code': 'not_found',
                'message': 'Unknown POST endpoint'
            }).encode())

    def do_GET(self):
        """处理GET请求"""
        parsed = urlparse(self.path)
        path = parsed.path
        qs = parse_qs(parsed.query)

        if path == '/user/profile':
            self._handle_user_profile()
        elif path == '/achievement/list':
            self._handle_achievement_list()
        elif path == '/leaderboard':
            self._handle_leaderboard(qs)
        elif path == '/matchmaking/status':
            self._handle_matchmaking_status(qs)
        elif path == '/analytics/events':
            self._handle_analytics_events(qs)
        else:
            self._set_headers(404)
            self.wfile.write(json.dumps({
                'code': 'not_found',
                'message': 'Unknown GET endpoint'
            }).encode())

    def _handle_login(self):
        """处理登录请求"""
        body = self._parse_json() or {}
        username = body.get('username', '')
        password = body.get('password', '')

        # 模拟用户验证
        if username and password:
            user_id = str(uuid.uuid4())
            token = f"mock-token-{user_id}"
            
            # 保存用户到数据库
            with self.db_manager.get_connection() as conn:
                cursor = conn.cursor()
                cursor.execute('''
                    INSERT OR REPLACE INTO users (id, username, password_hash, last_login)
                    VALUES (?, ?, ?, ?)
                ''', (user_id, username, f"hash_{password}", datetime.now()))
                conn.commit()
            
            # 跟踪登录事件
            self._track_analytics_event('session_start', {
                'user_id': user_id,
                'username': username,
                'timestamp': datetime.now().isoformat()
            })
            
            resp = {
                'token': token,
                'userId': user_id,
                'profile': {
                    'username': username,
                    'level': 1,
                    'gold': 1000
                }
            }
            self._set_headers(200)
            self.wfile.write(json.dumps(resp).encode())
        else:
            self._set_headers(400)
            self.wfile.write(json.dumps({
                'code': 'invalid_credentials',
                'message': 'Username and password are required'
            }).encode())

    def _handle_refresh(self):
        """处理token刷新"""
        token = self._require_auth()
        if not token:
            return
        
        new_token = f"refreshed-{token}"
        resp = {'token': new_token}
        self._set_headers(200)
        self.wfile.write(json.dumps(resp).encode())

    def _handle_save_state(self):
        """处理存档保存"""
        token = self._require_auth()
        if not token:
            return
        
        body = self._parse_json() or {}
        user_id = body.get('userId', '')
        level_id = body.get('levelId', '')
        snapshot = body.get('snapshot', {})
        checksum = body.get('checksum', '')
        
        if user_id:
            save_id = str(uuid.uuid4())
            
            # 保存到数据库
            with self.db_manager.get_connection() as conn:
                cursor = conn.cursor()
                cursor.execute('''
                    INSERT INTO save_states (id, user_id, level_id, snapshot, checksum)
                    VALUES (?, ?, ?, ?, ?)
                ''', (save_id, user_id, level_id, json.dumps(snapshot), checksum))
                conn.commit()
            
            # 跟踪存档事件
            self._track_analytics_event('level_complete', {
                'user_id': user_id,
                'level_id': level_id,
                'save_id': save_id,
                'timestamp': datetime.now().isoformat()
            })
            
            resp = {
                'status': 'ok',
                'saveId': save_id,
                'received': True
            }
            self._set_headers(200)
            self.wfile.write(json.dumps(resp).encode())
        else:
            self._set_headers(400)
            self.wfile.write(json.dumps({
                'code': 'invalid_request',
                'message': 'userId is required'
            }).encode())

    def _handle_achievement_claim(self):
        """处理成就领取"""
        token = self._require_auth()
        if not token:
            return
        
        body = self._parse_json() or {}
        achievement_id = body.get('achievementId', '')
        
        if achievement_id:
            # 更新成就状态
            with self.db_manager.get_connection() as conn:
                cursor = conn.cursor()
                cursor.execute('''
                    UPDATE achievements 
                    SET claimed = TRUE 
                    WHERE achievement_id = ? AND user_id = ?
                ''', (achievement_id, token))
                conn.commit()
            
            # 跟踪成就事件
            self._track_analytics_event('achievement_claimed', {
                'achievement_id': achievement_id,
                'user_id': token,
                'timestamp': datetime.now().isoformat()
            })
            
            resp = {
                'success': True,
                'rewards': [{'type': 'gold', 'amount': 100}],
                'achievementId': achievement_id
            }
            self._set_headers(200)
            self.wfile.write(json.dumps(resp).encode())
        else:
            self._set_headers(400)
            self.wfile.write(json.dumps({
                'code': 'invalid_request',
                'message': 'achievementId is required'
            }).encode())

    def _handle_matchmaking_start(self):
        """处理匹配开始"""
        token = self._require_auth()
        if not token:
            return
        
        match_id = str(uuid.uuid4())
        
        # 跟踪匹配事件
        self._track_analytics_event('matchmaking_start', {
            'user_id': token,
            'match_id': match_id,
            'timestamp': datetime.now().isoformat()
        })
        
        resp = {
            'matchId': match_id,
            'status': 'searching',
            'estimatedWaitSec': 30
        }
        self._set_headers(200)
        self.wfile.write(json.dumps(resp).encode())

    def _handle_analytics_track(self):
        """处理分析事件跟踪"""
        body = self._parse_json() or {}
        event_name = body.get('event_name', '')
        params = body.get('params', {})
        
        if event_name:
            self._track_analytics_event(event_name, params)
            resp = {'status': 'ok', 'event_id': str(uuid.uuid4())}
            self._set_headers(200)
            self.wfile.write(json.dumps(resp).encode())
        else:
            self._set_headers(400)
            self.wfile.write(json.dumps({
                'code': 'invalid_request',
                'message': 'event_name is required'
            }).encode())

    def _handle_user_profile(self):
        """处理用户信息获取"""
        token = self._require_auth()
        if not token:
            return
        
        # 从数据库获取用户信息
        with self.db_manager.get_connection() as conn:
            cursor = conn.cursor()
            cursor.execute('''
                SELECT id, username, profile_data FROM users WHERE id = ?
            ''', (token,))
            user = cursor.fetchone()
        
        if user:
            profile_data = json.loads(user[2]) if user[2] else {}
            resp = {
                'userId': user[0],
                'username': user[1],
                'level': profile_data.get('level', 1),
                'gold': profile_data.get('gold', 1000),
                'profile': profile_data
            }
        else:
            resp = {
                'userId': token,
                'username': 'mockuser',
                'level': 1,
                'gold': 1000
            }
        
        self._set_headers(200)
        self.wfile.write(json.dumps(resp).encode())

    def _handle_achievement_list(self):
        """处理成就列表获取"""
        token = self._require_auth()
        if not token:
            return
        
        # 从数据库获取成就列表
        with self.db_manager.get_connection() as conn:
            cursor = conn.cursor()
            cursor.execute('''
                SELECT achievement_id, progress, completed, claimed 
                FROM achievements WHERE user_id = ?
            ''', (token,))
            achievements = cursor.fetchall()
        
        if not achievements:
            # 初始化默认成就
            default_achievements = [
                ('first_win', 0, False, False),
                ('build_10', 0, False, False),
                ('level_5', 0, False, False)
            ]
            
            with self.db_manager.get_connection() as conn:
                cursor = conn.cursor()
                for achievement_id, progress, completed, claimed in default_achievements:
                    cursor.execute('''
                        INSERT INTO achievements (id, user_id, achievement_id, progress, completed, claimed)
                        VALUES (?, ?, ?, ?, ?, ?)
                    ''', (str(uuid.uuid4()), token, achievement_id, progress, completed, claimed))
                conn.commit()
            
            achievements = default_achievements
        
        resp = {
            'achievements': [
                {
                    'id': i + 1,
                    'key': achievement[0],
                    'progress': achievement[1],
                    'completed': achievement[2],
                    'claimed': achievement[3]
                }
                for i, achievement in enumerate(achievements)
            ]
        }
        
        self._set_headers(200)
        self.wfile.write(json.dumps(resp).encode())

    def _handle_leaderboard(self, qs: Dict):
        """处理排行榜获取"""
        mode = qs.get('mode', ['single'])[0]
        limit = int(qs.get('limit', ['10'])[0])
        
        # 从数据库获取排行榜数据
        with self.db_manager.get_connection() as conn:
            cursor = conn.cursor()
            cursor.execute('''
                SELECT user_id, score FROM leaderboard 
                WHERE mode = ? 
                ORDER BY score DESC 
                LIMIT ?
            ''', (mode, limit))
            entries = cursor.fetchall()
        
        if not entries:
            # 生成模拟数据
            entries = [
                ('user1', 12345),
                ('user2', 10000),
                ('user3', 9500)
            ]
        
        resp = {
            'mode': mode,
            'entries': [
                {'userId': entry[0], 'score': entry[1]}
                for entry in entries
            ]
        }
        
        self._set_headers(200)
        self.wfile.write(json.dumps(resp).encode())

    def _handle_matchmaking_status(self, qs: Dict):
        """处理匹配状态查询"""
        match_id = qs.get('matchId', [''])[0]
        
        # 模拟匹配状态
        statuses = ['searching', 'matched', 'in_game', 'completed']
        import random
        status = random.choice(statuses)
        
        resp = {
            'matchId': match_id or 'unknown',
            'status': status,
            'estimatedWaitSec': 20 if status == 'searching' else 0
        }
        
        self._set_headers(200)
        self.wfile.write(json.dumps(resp).encode())

    def _handle_analytics_events(self, qs: Dict):
        """处理分析事件查询"""
        limit = int(qs.get('limit', ['100'])[0])
        event_name = qs.get('event_name', [None])[0]
        
        # 从数据库获取分析事件
        with self.db_manager.get_connection() as conn:
            cursor = conn.cursor()
            
            if event_name:
                cursor.execute('''
                    SELECT id, event_name, params, timestamp, sent 
                    FROM analytics_events 
                    WHERE event_name = ? 
                    ORDER BY timestamp DESC 
                    LIMIT ?
                ''', (event_name, limit))
            else:
                cursor.execute('''
                    SELECT id, event_name, params, timestamp, sent 
                    FROM analytics_events 
                    ORDER BY timestamp DESC 
                    LIMIT ?
                ''', (limit,))
            
            events = cursor.fetchall()
        
        resp = {
            'events': [
                {
                    'id': event[0],
                    'event_name': event[1],
                    'params': json.loads(event[2]) if event[2] else {},
                    'timestamp': event[3],
                    'sent': bool(event[4])
                }
                for event in events
            ],
            'total': len(events)
        }
        
        self._set_headers(200)
        self.wfile.write(json.dumps(resp).encode())

    def log_message(self, format, *args):
        """重写日志方法，使用我们的logger"""
        logger.info(f"{self.address_string()} - {format % args}")

if __name__ == '__main__':
    server = HTTPServer((HOST, PORT), MockServerHandler)
    logger.info(f"增强版Mock服务器运行在 http://{HOST}:{PORT}")
    logger.info("支持的功能:")
    logger.info("- 基于埋点事件表的API响应")
    logger.info("- 重试队列机制")
    logger.info("- 数据持久化")
    logger.info("- 完整的API实现")
    
    try:
        server.serve_forever()
    except KeyboardInterrupt:
        logger.info("正在关闭服务器...")
        server.server_close()
