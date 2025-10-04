import sqlite3, os
p = os.path.join(os.path.dirname(__file__), 'expeditions.db')
# p: expeditions.db 的完整路径（基于当前文件位置），用于 sqlite3 连接
sqlf = os.path.join(os.path.dirname(__file__), 'schema.sql')
# sqlf: schema.sql 的完整路径，包含创建表/初始数据的 SQL 脚本
print('DB path:', p)
print('Schema file:', sqlf)
if not os.path.exists(sqlf):
    # 若找不到 schema.sql 文件，则退出并提示（防止执行空脚本导致不可预期行为）
    raise SystemExit('schema.sql not found')
with open(sqlf, 'r', encoding='utf-8') as f:
    # 以 UTF-8 编码读取 SQL 文件内容，兼容中文注释或字符
    sql = f.read()
conn = sqlite3.connect(p)
# 连接到 SQLite 数据库（文件不存在时会自动创建）
try:
    # 使用 executescript 一次性执行整个 SQL 脚本（支持多条语句）
    conn.executescript(sql)
    print('Applied schema.sql to', p)
except Exception as e:
    # 捕获并打印任何异常，便于调试（例如 SQL 语法错误或锁文件问题）
    print('Error applying schema:', e)
finally:
    # 确保数据库连接被关闭，避免文件句柄泄露
    conn.close()
