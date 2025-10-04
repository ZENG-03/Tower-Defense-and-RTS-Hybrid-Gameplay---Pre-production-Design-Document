import os

# ROOT: 要扫描的文档目录（此脚本用于在设计文档中查找关键词重复出现的位置）
ROOT = os.path.join(os.path.dirname(__file__), '..', '01-核心设计文档')
# KEYWORDS: 需要搜索的中文关键词列表（根据项目术语调整）
KEYWORDS = ['机枪塔','防空塔','装甲车','步兵','轻型坦克','重型坦克','防空车','机器狗','支援无人机']

results = {}
for dirpath, dirs, files in os.walk(ROOT):
    for f in files:
        if f.endswith('.md'):
            path = os.path.join(dirpath, f)
            try:
                # 以 UTF-8 读取 Markdown 文件内容
                txt = open(path, 'r', encoding='utf-8').read()
            except Exception:
                # 若无法读取则跳过（例如编码不兼容或权限问题），继续下一个文件
                continue
            for kw in KEYWORDS:
                if kw in txt:
                    # 记录关键词出现的相对文件路径，便于审阅和合并文档时去重
                    results.setdefault(kw, []).append(os.path.relpath(path))

print('Duplicate keyword scan report:')
for kw, files in sorted(results.items()):
    print(f"\nKeyword: {kw}\n  Occurrences in {len(files)} file(s):")
    for fn in files:
        print('    - ' + fn)

if not results:
    print('No keywords found.')
# 脚本结束：打印结果到 stdout，适合在 CI 或手动运行时查看输出
