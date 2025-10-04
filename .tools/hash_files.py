import os
import hashlib
import json

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..'))
EXTS = ['.cs', '.md', '.json', '.yaml', '.yml', '.csv', '.sln', '.bat', '.txt']

file_info = []
for dirpath, dirnames, filenames in os.walk(ROOT):
    # skip .git and Library and Temp and Packages cache
    if any(part in ['.git', 'Library', 'Temp', 'Logs'] for part in dirpath.split(os.sep)):
        continue
    for f in filenames:
        fp = os.path.join(dirpath, f)
        rel = os.path.relpath(fp, ROOT)
        ext = os.path.splitext(f)[1].lower()
        if ext in EXTS:
            try:
                h = hashlib.sha256()
                with open(fp, 'rb') as fh:
                    while True:
                        chunk = fh.read(8192)
                        if not chunk:
                            break
                        h.update(chunk)
                file_info.append({'path': rel.replace('\\', '/'), 'size': os.path.getsize(fp), 'sha256': h.hexdigest(), 'ext': ext})
            except Exception as e:
                file_info.append({'path': rel.replace('\\', '/'), 'error': str(e)})

# group by hash
by_hash = {}
for fi in file_info:
    if 'sha256' not in fi:
        continue
    by_hash.setdefault(fi['sha256'], []).append(fi)

# filename duplicates
by_name = {}
for fi in file_info:
    name = os.path.basename(fi['path'])
    by_name.setdefault(name, []).append(fi)

# misplaced .cs heuristics: .cs files not under Assets/ or Packages/
misplaced_cs = []
for fi in file_info:
    if fi.get('ext') == '.cs':
        p = fi['path'].replace('/', os.sep)
        if not (p.startswith('Assets'+os.sep) or p.startswith('Packages'+os.sep)):
            misplaced_cs.append(fi)

report = {
    'root': ROOT,
    'scanned_count': len(file_info),
    'duplicate_content_groups': {h: [{'path': x['path'], 'size': x['size']} for x in lst] for h,lst in by_hash.items() if len(lst) > 1 for h,lst in [(h,lst)]},
    'same_name_groups': {name: [x['path'] for x in lst] for name,lst in by_name.items() if len(lst) > 1},
    'misplaced_cs': misplaced_cs,
    'all_files': file_info
}

outpath = os.path.join(ROOT, '.tools', 'file_hash_report.json')
with open(outpath, 'w', encoding='utf-8') as out:
    json.dump(report, out, ensure_ascii=False, indent=2)

print('Wrote report to', outpath)
print('Scanned', len(file_info), 'files')

