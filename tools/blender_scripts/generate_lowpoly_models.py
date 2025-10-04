"""
Blender 批量生成低模（low-poly）塔和单位模型脚本（中文说明）

用法（在 Blender 中运行）：

blender --background --python generate_lowpoly_models.py -- --outdir "C:/path/to/output" --format fbx

脚本接受在 `--` 之后传入的命令行参数：
  --outdir PATH    输出文件夹（必需），生成的模型会写入此目录
  --format STR     导出格式：fbx 或 glb（默认：fbx）
  --variants N     每类模型生成的变体数量（默认：4）

脚本会使用 Blender 的基础几何体（primitive）生成简单网格，分配基础材质，
并把每个生成的模型导出为单独的文件（FBX 或 GLB）。

注意：该脚本依赖 Blender 的 bpy 模块，应在 Blender 环境中执行；
如果在常规 Python 解释器中运行，脚本会检测不到 bpy 并打印友好提示后退出。
"""

# 如果在非-Blender 环境导入此脚本（例如用普通 Python 解释器运行），不要直接抛出 ImportError，
# 而是设置标志并在主运行时给出可读提示。
try:
    import bpy
    IS_BLENDER = True
except ImportError:
    bpy = None
    IS_BLENDER = False

import sys
import os
import argparse
import math
import random
from types import SimpleNamespace

# 在 Blender 环境下禁用一些 UI 更新以提升速度（如果不可用则跳过）
if IS_BLENDER:
    try:
        bpy.context.preferences.experimental.use_scene_unit = True
    except Exception:
        pass
else:
    # 非 Blender 环境时，提供一个轻量级的 bpy 桩对象，包含常用属性，避免静态分析器/IDE 报错
    def _not_in_blender(*args, **kwargs):
        raise RuntimeError("bpy API is not available. Run this script with Blender (blender --background --python ...)")

    _ops = SimpleNamespace(
        object=SimpleNamespace(select_all=_not_in_blender, delete=_not_in_blender, empty_add=_not_in_blender),
        mesh=SimpleNamespace(primitive_cylinder_add=_not_in_blender, primitive_cube_add=_not_in_blender, primitive_uv_sphere_add=_not_in_blender),
        export_scene=SimpleNamespace(fbx=_not_in_blender, gltf=_not_in_blender)
    )
    _data = SimpleNamespace(meshes=[])
    _context = SimpleNamespace(preferences=SimpleNamespace(experimental=SimpleNamespace(use_scene_unit=False)), view_layer=SimpleNamespace(objects=SimpleNamespace()))
    bpy = SimpleNamespace(ops=_ops, data=_data, context=_context)


def clear_scene():
    if not IS_BLENDER:
        print("[generate_lowpoly_models] 未检测到 Blender 环境：clear_scene 已跳过。请在 Blender 中运行此脚本以实际生成模型。")
        return
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.object.delete(use_global=False)
    # 删除网格数据，防止内存/数据残留
    for block in bpy.data.meshes:
        bpy.data.meshes.remove(block)


def create_material(name, color):
    if not IS_BLENDER:
        print("[generate_lowpoly_models] 未检测到 Blender 环境：create_material 返回 None。")
        return None
    mat = bpy.data.materials.new(name)
    mat.diffuse_color = (color[0], color[1], color[2], 1.0)
    return mat


def create_parented_empty(objs, parent_name):
    """将 objs 列表中的对象设为一个新的空对象 parent 的子对象，返回 parent 对象。
    这个函数用于消除重复的创建空对象并将多个部件设为子对象的代码段。"""
    if not IS_BLENDER:
        print(f"[generate_lowpoly_models] 未检测到 Blender 环境：create_parented_empty({parent_name}) 已跳过。")
        return None
    bpy.ops.object.empty_add(type='PLAIN_AXES', location=(0,0,0))
    parent = bpy.context.active_object
    parent.name = parent_name
    for o in objs:
        o.parent = parent
    return parent


def create_tower_variant(index, base_scale=1.6):
    if not IS_BLENDER:
        print(f"[generate_lowpoly_models] 未检测到 Blender 环境：create_tower_variant({index}) 已跳过。")
        return None

    objs = []
    # 底座（圆柱体）
    bpy.ops.mesh.primitive_cylinder_add(radius=base_scale, depth=1.0, enter_editmode=False, location=(0,0,0.5))
    base = bpy.context.active_object
    base.name = f"TowerBase_{index}"
    objs.append(base)

    # 城垛（在顶部周围生成若干方块）
    count = random.randint(4,8)
    radius = base_scale * 0.8
    for i in range(count):
        angle = i * 2 * math.pi / count
        x = math.cos(angle) * radius
        y = math.sin(angle) * radius
        z = 1.05
        bpy.ops.mesh.primitive_cube_add(size=0.4, location=(x,y,z))
        cube = bpy.context.active_object
        cube.name = f"Battlement_{index}_{i}"
        cube.scale[0] *= 0.6 + random.random() * 0.6
        cube.scale[1] *= 0.6 + random.random() * 0.6
        cube.scale[2] *= 0.6 + random.random() * 0.6
        objs.append(cube)

    # 屋顶（用 UV 球体缩放来近似穹顶）
    bpy.ops.mesh.primitive_uv_sphere_add(radius=base_scale*0.9, location=(0,0,1.6), segments=16, ring_count=8)
    roof = bpy.context.active_object
    roof.name = f"Roof_{index}"
    roof.scale[2] = 0.6
    objs.append(roof)

    # 把所有对象设为一个空对象的子对象，便于整体移动与导出（使用共用函数）
    return create_parented_empty(objs, f"Procedural_Tower_Var_{index}")


def create_unit_variant(index, body_height=1.0):
    if not IS_BLENDER:
        print(f"[generate_lowpoly_models] 未检测到 Blender 环境：create_unit_variant({index}) 已跳过。")
        return None

    objs = []
    # 身体（圆柱）
    bpy.ops.mesh.primitive_cylinder_add(radius=0.35, depth=body_height, location=(0,0,body_height/2))
    body = bpy.context.active_object
    body.name = f"UnitBody_{index}"
    objs.append(body)

    # 头部（球体）
    bpy.ops.mesh.primitive_uv_sphere_add(radius=0.25, location=(0,0,body_height + 0.25), segments=16, ring_count=8)
    head = bpy.context.active_object
    head.name = f"UnitHead_{index}"
    objs.append(head)

    # 武器（立方体）
    weapon_len = 0.6 + random.random() * 0.8
    bpy.ops.mesh.primitive_cube_add(size=0.1, location=(0.35,0,body_height*0.7))
    weapon = bpy.context.active_object
    weapon.name = f"Weapon_{index}"
    weapon.scale[2] = weapon_len / 0.1
    objs.append(weapon)

    # 使用通用函数创建父对象并设置父子关系
    return create_parented_empty(objs, f"Procedural_Unit_Var_{index}")


def export_object(obj, out_path, fmt='fbx'):
    if not IS_BLENDER:
        print(f"[generate_lowpoly_models] 未检测到 Blender 环境：无法导出 {out_path}，请在 Blender 中运行脚本。")
        return
    # 取消全部选中，确保只导出目标对象
    bpy.ops.object.select_all(action='DESELECT')
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj

    # 确保输出目录存在
    os.makedirs(os.path.dirname(out_path), exist_ok=True)

    if fmt == 'fbx':
        bpy.ops.export_scene.fbx(filepath=out_path, use_selection=True, apply_unit_scale=True, bake_space_transform=True)
    elif fmt in ('glb', 'gltf'):
        bpy.ops.export_scene.gltf(filepath=out_path, export_format='GLB', use_selection=True)
    else:
        raise ValueError('Unsupported format: ' + fmt)


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument('--outdir', required=True)
    parser.add_argument('--format', default='fbx', choices=['fbx','glb'])
    parser.add_argument('--variants', type=int, default=4)
    args, unknown = parser.parse_known_args(sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else [])

    outdir = os.path.abspath(args.outdir)
    fmt = args.format
    variants = args.variants

    print('Blender generator starting. 输出目录:', outdir, 'Format:', fmt, 'Variants:', variants)

    if not IS_BLENDER:
        print('[generate_lowpoly_models] 未检测到 Blender 的 bpy 模块。请使用 Blender 运行此脚本，例如：')
        print('blender --background --python generate_lowpoly_models.py -- --outdir "C:/path/to/output" --format fbx')
        return

    # 清空当前场景，准备生成
    clear_scene()

    # 生成并导出变体
    for i in range(variants):
        t = create_tower_variant(i, base_scale=1.0 + random.random() * 1.2)
        out_path = os.path.join(outdir, f'Procedural_Tower_Var_{i}.{fmt}')
        export_object(t, out_path, fmt=fmt)
        clear_scene()

    for i in range(variants):
        u = create_unit_variant(i, body_height=0.8 + random.random() * 0.6)
        out_path = os.path.join(outdir, f'Procedural_Unit_Var_{i}.{fmt}')
        export_object(u, out_path, fmt=fmt)
        clear_scene()

    print('Generation finished.')

if __name__ == '__main__':
    # 在 Blender 中运行脚本时执行
    main()
