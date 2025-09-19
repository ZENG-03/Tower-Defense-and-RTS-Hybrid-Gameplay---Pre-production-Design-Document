#!/usr/bin/env python3
"""
generate_credits.py
根据一个或多个 CSV/JSON 文件生成 Credits.md，合并字段：name,author,license,source,notes
用法：python generate_credits.py --input resources.csv --template Credits_Template.md --output Credits.md
"""
import csv
import json
import argparse
from collections import OrderedDict

def read_csv(path):
    items = []
    with open(path, newline='', encoding='utf-8') as f:
        reader = csv.DictReader(f)
        for row in reader:
            items.append({k: (v or '').strip() for k,v in row.items()})
    return items

def read_json(path):
    with open(path, 'r', encoding='utf-8') as f:
        data = json.load(f)
    if isinstance(data, list):
        return data
    if isinstance(data, dict) and 'items' in data:
        return data['items']
    return [data]

def merge_items(sources):
    merged = []
    seen = set()
    for s in sources:
        for it in s:
            key = (it.get('name',''), it.get('author',''))
            if key in seen:
                continue
            seen.add(key)
            merged.append(OrderedDict([
                ('name', it.get('name','')),
                ('author', it.get('author','')),
                ('license', it.get('license','')),
                ('source', it.get('source','')),
                ('notes', it.get('notes',''))
            ]))
    return merged

def render_markdown(template_path, items, output_path):
    with open(template_path, 'r', encoding='utf-8') as f:
        tpl = f.read()
    # build table rows
    rows = []
    for it in items:
        rows.append(f"| {it['name']} | {it['author']} | {it['license']} | {it['source']} | {it['notes']} |")
    table = '\n'.join(rows)
    content = tpl.replace('\n| 资源名称 | 作者 / 团队 | 许可证 | 来源链接 | 说明/替换版本 |\n|---|---|---:|---|---|\n', '\n| 资源名称 | 作者 / 团队 | 许可证 | 来源链接 | 说明/替换版本 |\n|---|---|---:|---|---|\n' + table + '\n')
    with open(output_path, 'w', encoding='utf-8') as f:
        f.write(content)
    print(f"Credits generated: {output_path}")

if __name__ == '__main__':
    parser = argparse.ArgumentParser()
    parser.add_argument('--input', '-i', action='append', required=True, help='Input CSV or JSON file(s)')
    parser.add_argument('--template', '-t', default='Credits_Template.md', help='Template file path')
    parser.add_argument('--output', '-o', default='Credits.md', help='Output markdown file')
    args = parser.parse_args()

    sources = []
    for p in args.input:
        if p.lower().endswith('.csv'):
            sources.append(read_csv(p))
        else:
            sources.append(read_json(p))

    items = merge_items(sources)
    render_markdown(args.template, items, args.output)

