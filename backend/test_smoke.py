#!/usr/bin/env python3
import urllib.request, urllib.error, json
# 简单的 smoke 测试脚本，用于手动检查服务是否能响应基本的 POST/GET 请求
BASE = 'http://localhost:5001'


def post(path, data):
    """发送 JSON POST 请求并打印状态与响应体（用于快速手动验证）。"""
    req = urllib.request.Request(BASE+path, data=json.dumps(data).encode(), headers={'Content-Type':'application/json'})
    with urllib.request.urlopen(req) as r:
        print('POST', path, r.status, r.read().decode())


def get(path):
    """发送 GET 请求并打印状态与响应体（用于快速手动验证）。"""
    with urllib.request.urlopen(BASE+path) as r:
        print('GET', path, r.status, r.read().decode())


if __name__ == '__main__':
    # 运行示例：先创建一条远征记录，再列出所有远征，观察服务是否正确工作
    try:
        post('/expeditions', {'userId':'u_test','nodeId':'n1','durationSeconds':10})
        get('/expeditions')
    except Exception as e:
        # 打印错误便于调试（例如服务未启动或网络/请求异常）
        print('ERROR', e)
