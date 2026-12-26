# SPDX-License-Identifier: LicenseRef-MITNC-1.0
"""从 v31 的右手源文件生成左手变体。须在 GUID 重映射及模块裁剪之前执行。"""

import re


# 对照原版 Full、Tool 两组左右手预制件。按 v31 组件的本地 fileID 限定修改范围，
# 尤其注意 UI 下有两个同名 Palette，第二个才是带接触器的交互面。
_PREFAB = {
    # 画笔指尖代理（食指末节）、手腕代理
    '4105600012285337873': [('m_LocalPosition: {x: 0.6945,', 'm_LocalPosition: {x: -0.6945,')],
    '4105600012285337874': [('boneReference: 44\n', 'boneReference: 29\n')],
    '1964144361574174956': [
        ('m_LocalRotation: {x: -0, y: -0, z: -0, w: 1}', 'm_LocalRotation: {x: 0, y: 0, z: 0, w: 1}'),
        ('m_LocalPosition: {x: 0.4849,', 'm_LocalPosition: {x: -0.4849,'),
    ],
    '1964144361574174957': [('boneReference: 18\n', 'boneReference: 17\n')],
    # UI 本体与父约束。平移偏移保持不变，只让旋转偏移绕 Y 轴转半圈。
    '4105600011789148393': [
        ('m_LocalRotation: {x: -0, y: -0, z: -0, w: 1}', 'm_LocalRotation: {x: -0, y: 1, z: -0, w: 0}'),
        ('m_LocalPosition: {x: 0.4849, y: 1.1839, z: 0.049999997}',
         'm_LocalPosition: {x: -0.4849, y: 1.1839, z: 0.05}'),
        ('m_LocalEulerAnglesHint: {x: 0, y: 0, z: 0}', 'm_LocalEulerAnglesHint: {x: 0, y: 180, z: 0}'),
    ],
    '4105600011789148390': [
        ('m_TranslationAtRest: {x: 0.5447764, y: 1.1841196, z: -0.018962145}',
         'm_TranslationAtRest: {x: -0.48490006, y: 1.1839, z: 0.049999997}'),
        ('m_RotationAtRest: {x: 0, y: 0, z: 0}', 'm_RotationAtRest: {x: 0, y: 180, z: 0}'),
        ('m_RotationOffsets:\n  - {x: 0, y: 0, z: 0}', 'm_RotationOffsets:\n  - {x: 0, y: 180, z: 0}'),
    ],
    # ColorBar、Palette、PaletteIcon、交互面。左手持笔时由右手食指调色。
    '4105600011477093769': [('m_LocalPosition: {x: -0.0012, y: 0, z: 0.0215}',
                             'm_LocalPosition: {x: -0.0012, y: 0, z: -0.0432}')],
    '4105600012088092198': [('m_LocalPosition: {x: 0, y: 0, z: 0.0298}',
                             'm_LocalPosition: {x: 0, y: 0, z: -0.0349}')],
    '4105600012425326387': [('m_LocalPosition: {x: 0.0517, y: 0, z: 0.0298}',
                             'm_LocalPosition: {x: 0.0517, y: 0, z: -0.0349}')],
    '4105600011654258513': [('m_LocalPosition: {x: -0.0517, y: 0, z: 0.03}',
                             'm_LocalPosition: {x: -0.0517, y: 0, z: -0.0347}')],
    '4105600011654258514': [('- FingerIndexL\n', '- FingerIndexR\n')],
    '4105600010663245330': [('- FingerIndexL\n', '- FingerIndexR\n')],
}


def _replace(src, old, new, context, count=1):
    if src.count(old) != count:
        raise ValueError(f'左手转换失败，{context} 与 v31 右手源不符，需检查 {old!r}')
    return src.replace(old, new)


def _documents(src):
    """保留 Unity YAML 文档头、顺序和未知字段，不重序列化浮点数或动画曲线。"""
    pieces = re.split(r'(?m)(?=^--- !u!\d+ &-?\d+)', src)
    docs = {'head': pieces[0]}
    for chunk in pieces[1:]:
        key = chunk.split('&', 1)[1].split('\n', 1)[0].split()[0]
        if key in docs:
            raise ValueError(f'Unity YAML 包含重复 fileID {key}')
        docs[key] = chunk
    return docs


def _prefab(src):
    docs = _documents(src)
    for key, edits in _PREFAB.items():
        for old, new in edits:
            docs[key] = _replace(docs[key], old, new, 'ABT.prefab #' + key)
    return ''.join(docs.values())


def _gesture(src, assets):
    def mask(hand):
        path = f'Animation/Marker/{hand}Hand.mask'
        if path not in assets:
            raise ValueError(f'缺少 {path}')
        return re.search(rb'(?m)^guid: ([0-9a-f]{32})', assets[path + '.meta'])[1].decode()

    src = _replace(src, 'guid: ' + mask('Right'), 'guid: ' + mask('Left'), 'Gesture 遮罩')
    for mode in (1, 2):
        src = _replace(src, f'trackingLeftFingers: 0\n  trackingRightFingers: {mode}',
                       f'trackingLeftFingers: {mode}\n  trackingRightFingers: 0', 'Gesture 手指追踪')
    return _replace(src, 'm_Name: PenHandRight\n', 'm_Name: PenHandLeft\n', 'Gesture 图层', 2)


def _fx(src):
    # 原版右手笔在桌面模式使用左手手势，在 VR 模式使用右手手势。
    # 左手笔两种模式均使用左手手势，保留原 VR 分支的顺序并移除重复分支。
    docs = _documents(src)
    pen_id, = [k for k, s in docs.items()
               if s.startswith('--- !u!1107 ') and '\n  m_Name: AvatarPen\n' in s]
    pen = docs[pen_id]
    transitions = pen.split('  m_AnyStateTransitions:\n', 1)[1].split('  m_EntryTransitions:', 1)[0]
    condition = '  - m_ConditionMode: 6\n    m_ConditionEvent: VRMode\n    m_EventTreshold: '
    left = 'm_ConditionEvent: GestureLeft\n'
    right = 'm_ConditionEvent: GestureRight\n'
    converted, removed = 0, []
    for key in re.findall(r'^  - \{fileID: (-?\d+)\}$', transitions, re.M):
        doc = docs[key]
        if 'm_ConditionEvent: ABT/Pen/Pen_Active\n' not in doc:
            continue
        if right in doc:
            doc = _replace(doc, condition + '1\n', '', 'AvatarPen VR #' + key)
            docs[key] = _replace(doc, right, left, 'AvatarPen 手势 #' + key)
            converted += 1
        elif left in doc and condition + '0\n' in doc:
            pen = _replace(pen, '  - {fileID: ' + key + '}\n', '', 'AvatarPen 桌面 #' + key)
            removed.append(key)
            del docs[key]
    if converted != 7 or len(removed) != 7:
        raise ValueError(f'AvatarPen 转换数量异常，VR {converted}，桌面 {len(removed)}')
    docs[pen_id] = pen
    result = ''.join(docs.values())
    if any('{fileID: ' + key + '}' in result for key in removed):
        raise ValueError('仍有其他 FX 状态机引用原 AvatarPen 桌面分支')
    return result


def make_left(assets: dict[str, bytes]) -> dict[str, bytes]:
    """输入为 AvatarBasicTool 目录下的 v31 右手文件，路径用 / 分隔，返回独立副本。"""
    result = assets.copy()
    for path, transform in (
        ('ABT.prefab', _prefab),
        ('Animator/Gesture.controller', lambda src: _gesture(src, assets)),
        ('Animator/FX.controller', _fx),
    ):
        source = assets[path].decode('utf-8')
        text = transform(source.replace('\r\n', '\n'))
        if '\r\n' in source:
            text = text.replace('\n', '\r\n')
        result[path] = text.encode('utf-8')
    return result
