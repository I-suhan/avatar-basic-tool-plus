# SPDX-License-Identifier: LicenseRef-MITNC-1.0
"""Avatar Basic Tool Plus v3.0 Unity package builder. Python 3.10+. Reads the source Unity project without modifying it."""
from pathlib import Path, PurePosixPath
import re, gzip, json, hashlib, io, uuid, tarfile, zlib, shutil, argparse, zipfile, time
from hand import make_left

HOME = Path(__file__).resolve().parents[1]
OUT = HOME/'Release'
ROOT = 'Assets/ABT v3.0'
LICENSE_NAME = '文档/MITNC-1.0.txt'
SPDX = b'SPDX-License-Identifier: LicenseRef-MITNC-1.0'
# Only the four project-authored LocalABT shaders in the v31 baseline are
# authorized here. A same-named replacement must never inherit a new license.
V31_SHADERS = {
    'Material/ABTAtlas.shader': 'ec26f7eb9ee31d8ef2b86ac2bcf435f4e9c137ec54b99281d3708a59bbda8560',
    'Material/ABTAtlasTransfer.shader': '3a6b4b69f370bf97ae61be60a0b40ee06d011fb18037c87730cbc2b28440bbb5',
    'Material/ABTFlight.shader': 'b58226c185dd17a6c10a674f23bb762cfd02a2cb5e9cdc8a153c0bbac7278592',
    'Material/ABTProbe.shader': '75846df2869d7285a2b375d2dedd1ed8eb12e9a73474b8f5de14164dec5ffa8e',
}

def release_shader(path, data):
    header = b'// '+SPDX
    if data.splitlines()[:1] == [header]:
        return data
    if hashlib.sha256(data.replace(b'\r\n',b'\n')).hexdigest() != V31_SHADERS[path]:
        raise ValueError(f'{path} 内容与 v31 不同，需先核对该版本的许可。')
    return header + data[len(data.splitlines()[0]):]

TITLES = dict(Full='全包', Tools='工具包', Poses='姿势包')
LABELS = json.loads((HOME/'Localization/zh-CN.json').read_text('utf-8-sig'))
GUID = re.compile(rb'(?<=guid: )[a-f0-9]{32}')
EXT = set('''67cc4cb7839cd3741b63733d5adf0442 7ef83cb0c23d4d7c9d41021e544a1978
71a96d4ea0c344f39e277d82035bf9bd 80f1b8067b0760e4bb45023bc2e9de66
1bb122659f724ebf85fe095ac02dc339 58e2f01a24261a14cb82e6d3399e8b16
42581d8044b64899834d3d515ab3a144'''.encode().split())
POSE, VISION, MAP, PORT, LIGHT, FLY, PEN, PIN, CORE = (
    '02 姿势','03 透视','04 小地图','05 传送与座位','06 光源','07 飞行','08 画笔与轨迹','09 标记','10 共用')
GROUP = {s:key for key,ls in {
    POSE:'Locomotion FixedPose SittingPose VRSleep', VISION:'Clairvoyance ClEnhance',
    MAP:'MapSystem AtlasDisplay AtlasLayers AtlasFloor AtlasPosition', PORT:'Station',
    LIGHT:'Light', FLY:'Colider', PEN:'Marker', PIN:'Pin'}.items() for s in ls.split()}
def uid(path):
    return uuid.uuid5(uuid.NAMESPACE_URL, 'abt-modular-3/'+path).hex.encode()
def newmeta(dst, importer='DefaultImporter'):
    s = 'fileFormatVersion: 2\nguid: '+uid(dst).decode()+'\n'
    if importer=='dir': s+='folderAsset: yes\n'; importer='DefaultImporter'
    s+=importer+':\n  externalObjects: {}\n'
    if importer=='MonoImporter':
        s+='''  serializedVersion: 2
  defaultReferences: []
  executionOrder: 0
  icon: {instanceID: 0}
'''
    if importer=='TextureImporter':
        s+='''  serializedVersion: 12
  mipmaps:
    mipMapMode: 0
    enableMipMap: 0
    sRGBTexture: 1
  isReadable: 0
  streamingMipmaps: 0
  maxTextureSize: 128
  alphaIsTransparency: 1
  textureType: 0
  textureShape: 1
  textureSettings:
    serializedVersion: 2
    filterMode: 1
    aniso: 1
    mipBias: 0
    wrapU: 1
    wrapV: 1
    wrapW: 1
  textureCompression: 0
'''
    return (s+'  userData: \n  assetBundleName: \n  assetBundleVariant: \n').encode()

def docs(raw):
    return re.split(r'(?m)(?=^--- !u!)',raw.decode('utf-8-sig').replace('\r\n','\n'))
def prefab(raw,mode):
    # Retire the disabled legacy Map_Monitor and its camera. Retain the two transforms
    # animated by the shared Constraint clips. The active Atlas has its own cameras.
    header,*allblocks=docs(raw)
    retired={4105600011155186492,4105600011155186493,4105600011155186494,4105600011155186495,4105600011859377524}
    live=[]
    for v in allblocks:
        if int(re.search(r'&(-?\d+)',v)[1]) in retired:continue
        v=v.replace('  - component: {fileID: 4105600011859377524}\n','')
        v=v.replace('  m_Children:\n  - {fileID: 4105600011155186493}\n','  m_Children: []\n')
        live.append(v)
    assert len(allblocks)-len(live)==len(retired)
    raw=(header+''.join(live)).encode()
    assert all(str(n).encode() not in raw for n in retired)
    if mode=='Full': return raw
    root,tf,pa=4105600011986467023,4105600011456163883,6752510958487885421
    base={4105600011986467028,1678462961426109436}
    pose=mode=='Poses'
    def keep(n):
        return n in base|{root,tf,pa,4608780685134986248} if pose else n not in base
    h,*blocks=docs(raw)
    result=[h]
    for block in blocks:
        i=int(re.search(r'&(-?\d+)',block)[1])
        if not keep(i):continue
        if i==root:
            block=re.sub(r'(?m)^  - component: \{fileID: (\d+)\}\n',lambda m:m[0] if keep(int(m[1])) else '',block)
            if pose: block=block.replace('  m_Name: ABT\n','  m_Name: ABT_Pose\n')
        if i==tf and pose:
            block=re.sub(r'  m_Children:\n(  - \{fileID: -?\d+\}\n)+','  m_Children: []\n',block)
        if i==pa:
            pre,*parts=re.split(r'(?m)(?=^  - nameOrPrefix: )',block)
            assert len(parts)==67
            parts=[v for v in parts if bool(re.match('  - nameOrPrefix: (CC2/Locomotion/|ABT/HandLock\n)',v))==pose]
            assert len(parts)==(6 if pose else 61)
            block=pre+''.join(parts)
        result.append(block)
    return ''.join(result).encode()

def fix_blue(raw):
    h,*items=docs(raw)
    for i,v in enumerate(items):
        if v.startswith('--- !u!206 &2832298352143645414\n'):
            assert 'ABT/Teleport/Teleport_B' in v
            old='876e62fa998af794db0cadcdb1d38151'
            new='66688a686a71a5e44816892406a821f7'
            assert v.count(old)+v.count(new)==1
            items[i]=v.replace(old,new)
            return (h+''.join(items)).encode()
    raise ValueError('Missing blue mark blend tree')

def menu(raw,stem,mode,ids):
    pre,*items=re.split(r'(?m)(?=^  - name: )',raw.decode('utf-8-sig').replace('\r\n','\n'))
    assert len(items)==len(LABELS[stem]),stem
    result=[pre]
    for i,(v,label) in enumerate(zip(items,LABELS[stem])):
        icon=f'{stem}_{i}'
        if stem=='MenuList' and i==0 and mode=='Tools':continue
        if stem=='Menu' and mode!='Full':
            label='ABT 工具' if mode=='Tools' else 'ABT 姿势'
            if mode=='Poses':
                v=v.replace(ids['Expression/SubMenu/MenuList.asset'].decode(),ids['Expression/SubMenu/Locomotion.asset'].decode())
                icon='MenuList_0'
        v='  - name: '+json.dumps(label,ensure_ascii=True)+'\n'+v.split('\n',1)[1]
        v,c=re.subn(r'    icon: \{[^}]*\}','    icon: {fileID: 2800000, guid: '+ids['Icons/'+icon+'.png'].decode()+', type: 3}',v,count=1)
        assert c==1,icon
        result.append(v)
    return ''.join(result).encode()

def relocate(src,mode,hand):
    p=PurePosixPath(src)
    stem=p.stem
    tag=TITLES[mode]
    if src=='ABT.prefab':
        file='ABT_Pose.prefab' if mode=='Poses' else hand+'/ABT.prefab'
        return f'00 快速安装/{tag}/{file}'
    if src.startswith('Expression/'):
        return f'{GROUP.get(stem,"01 组装/"+tag)}/菜单/{p.name}'
    if src.startswith('Icons/'):
        return f'{GROUP.get(stem.rsplit("_",1)[0],"01 组装")}/图标/{p.name}'
    if src.startswith('Animator/'):
        if stem in ('FX','Gesture'):return '01 组装/'+hand+'/'+p.name
        return POSE+('/独立控制器/' if mode=='Poses' else '/组合控制器/')+p.name
    if stem=='Empty' and p.suffix=='.anim':return CORE+'/动画/Empty.anim'
    if stem=='AvatarPen':return PEN+'/动画/'+p.name
    if src.startswith('Animation/'):
        if stem.startswith('Wait_') and mode=='Poses': return POSE+'/独立控制器/'+p.name
        key={'Base':POSE,'Atlas':MAP,'ClObjectLayers':VISION,'Colider':FLY,'Constraint':CORE,'Light':LIGHT,
             'Marker':PEN,'SitPoint':PORT,'Teleport':PORT,'MapSystem':PIN}.get(p.parts[1],CORE)
        if stem.startswith('HereMarker'): key=PIN
        return key+'/动画/'+src[10:]
    key=CORE
    if 'Material/Atlas/' in src or re.search('Atlas|^Map_|MapTextureMask|PlayerPoint',stem):key=MAP
    elif re.search('Probe|^Cl|Split',stem) and 'Close' not in stem:key=VISION
    elif stem=='Collider' or 'Flight' in stem:key=FLY
    elif re.search('Beam|Lightmask',stem):key=LIGHT
    elif re.search('UI|Pen|Palette|pen_|Eraser|Line|ColorBar|Particle[1-8]|CloseButton|Circle[1-5]',stem):key=PEN
    elif re.search('HereMarker|PinRing|TeleportPin|PointParticle|WorldPoint',stem):key=PIN
    elif 'Teleport' in stem:key=PORT
    if stem in ('Panel','Readout','WorldPoint','TeleportPinSquare'):key=CORE
    if stem in ('Particle1','Particle2','Particle3','Particle6','Circle1','Circle2','Circle3'):key=PORT
    if stem in ('MarkerParticle','Particle7'):key=PIN
    if stem in ('Mark','Mark_Transparent'):key=PEN
    return key+'/'+src

def load(project):
    path=project/'Assets/CHILD WITCH/AvatarBasicTool'
    files={f.relative_to(path).as_posix():f.read_bytes() for f in path.rglob('*') if f.is_file()}
    left=make_left(files)
    for png in (HOME/'Design/png').glob('*.png'):
        name='Icons/'+png.name
        files[name]=left[name]=png.read_bytes()
        files[name+'.meta']=left[name+'.meta']=newmeta(name,'TextureImporter')
    ids={k:GUID.search(files[k+'.meta'])[0] for k in files if k+'.meta' in files}
    assert len(ids)==len(set(ids.values()))
    return {'右手':files,'左手':left},ids

def collect(files,ids,mode,hand):
    # Follow serialized references *after* pruning. Unreferenced editor scripts, unused icons and
    # the old hand-authored parameters asset must never enter a distribution.
    sources={v:k for k,v in ids.items()}
    dest={v:ROOT+'/'+relocate(k,mode,hand) for k,v in ids.items()}
    pending=[ids['ABT.prefab']]
    tree={}
    while pending:
        guid=pending.pop()
        dst=dest[guid]
        if dst in tree: continue
        k=sources[guid]
        blob=files[k]
        if k in V31_SHADERS:blob=release_shader(k,blob)
        if k=='ABT.prefab':blob=prefab(blob,mode)
        if k=='Animator/FX.controller':blob=fix_blue(blob)
        if k.startswith('Expression/'):blob=menu(blob,PurePosixPath(k).stem,mode,ids)
        if mode=='Poses' and PurePosixPath(k).stem.startswith('Wait_'):
            assert zlib.crc32(b'ABT')==542148239
            blob=blob.replace(b'path: ABT',b'path: ABT_Pose').replace(b'path: 542148239',b'path: %d'%zlib.crc32(b'ABT_Pose'))
        def link(m):
            ref=m[0]
            if ref not in sources:
                if ref not in EXT and not ref.startswith(b'0000000000000000'):
                    raise ValueError((k,'unknown dependency',ref))
                return ref
            if ref!=guid:pending.append(ref)
            return uid(dest[ref])
        tree[dst]=(GUID.sub(link,blob),GUID.sub(link,files[k+'.meta']))
    return tree

def pack(path,tree,build_time):
    for f in list(tree):
        for parent in PurePosixPath(f).parents:
            if str(parent)=='Assets':break
            key=str(parent)
            tree[key]=(None,newmeta(key,'dir'))
    # Unity can restore the times from both asset and asset.meta on import.
    # TarInfo defaults to the Unix epoch, even for entries inside a dated gzip.
    def entry(name):
        info=tarfile.TarInfo(name)
        info.mtime=build_time
        return info
    with path.open('wb') as fp,gzip.GzipFile(filename='',mode='wb',fileobj=fp,mtime=build_time,compresslevel=6) as gz,tarfile.open(fileobj=gz, mode='w|') as tar:
        for dst,(asset,meta) in sorted(tree.items()):
            name=uid(dst).decode()
            assert GUID.search(meta)[0].decode()==name
            info=entry(name+'/')
            info.type=tarfile.DIRTYPE;info.mode=0o755
            tar.addfile(info)
            for sub,raw in [('pathname',dst.encode()),('asset.meta',meta),('asset',asset)]:
                if raw is None:continue
                info=entry(name+'/'+sub)
                info.size=len(raw)
                tar.addfile(info,io.BytesIO(raw))
def main(project):
    license_text=(HOME/'LICENSE').read_bytes()
    if license_text.splitlines()[:2]!=[b'MIT + NO CLAUDE License (MITNC-1.0)',SPDX]:
        raise ValueError('需要项目根目录 LICENSE 中的 MITNC-1.0 文本。')
    OUT.mkdir(exist_ok=True)
    hands,ids=load(project)
    editor=HOME/'Build/ABTModuleBuilder.cs'
    build_time=int(time.time())
    allfiles={}
    hashes=[]
    op=(HOME/'Localization/操作说明.md').read_text('utf-8-sig')
    intro,rest=op.split('## 姿势\n',1)
    pose,tool=rest.split('## 工具\n',1)
    for mode,tag in TITLES.items():
        tree={}
        def add(dst,data,importer='TextScriptImporter'):
            path=ROOT+'/'+dst
            tree[path]=(data,newmeta(path,importer))
        for hand,files in hands.items():
            if hand=='左手' and mode=='Poses':continue
            for path,item in collect(files,ids,mode,hand).items():
                assert path not in tree or tree[path]==item,path
                tree[path]=item
        if mode!='Poses':add('Editor/'+editor.name,editor.read_bytes(),'MonoImporter')
        add(LICENSE_NAME,license_text)
        add('文档/Apache-2.0.txt',(HOME/'Apache-2.0.txt').read_bytes())
        manual=intro+('## 姿势\n'+pose if mode!='Tools' else '')+('## 工具\n'+tool if mode!='Poses' else '')
        add('文档/'+tag+'操作说明.txt',manual.encode())
        add('文档/安装与拆分.txt',(HOME/'安装与拆分.md').read_bytes())
        for path,item in tree.items():
            assert path not in allfiles or allfiles[path]==item,path
            allfiles[path]=item
        filename='ABT-v3.0-'+mode+'.unitypackage'
        pack(OUT/filename,tree,build_time)
        hashes.append(hashlib.sha256((OUT/filename).read_bytes()).hexdigest()+'  '+filename)
        print(mode,len([k for k in tree if tree[k][0] is not None]),'files,',sum(k.endswith('.prefab') for k in tree),'prefab(s),',(OUT/filename).stat().st_size,'bytes')
    (OUT/'SHA256SUMS.txt').write_bytes(('\n'.join(hashes)+'\n').encode('utf-8'))
    docs=(HOME/'LICENSE',HOME/'Apache-2.0.txt',HOME/'安装与拆分.md',HOME/'Localization/操作说明.md',HOME/'Design/ABT-icons.png')
    for file in docs:
        shutil.copyfile(file,OUT/file.name)
    names=['README.md','SHA256SUMS.txt',*(f.name for f in docs),
           *(f'ABT-v3.0-{mode}.unitypackage' for mode in TITLES)]
    archive=HOME/'ABT-v3.0.zip'
    pending=archive.with_suffix('.zip.tmp')
    with zipfile.ZipFile(pending,'w',compression=zipfile.ZIP_DEFLATED) as z:
        for name in names:
            if (OUT/name).is_file():
                z.write(OUT/name,'ABT-v3.0/'+name)
    pending.replace(archive)
if __name__=='__main__':
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--project',type=Path,help='Path to the compatible Unity source project')
    project=parser.parse_args().project
    config=HOME/'.abt-project'
    if project is None and config.is_file():
        project=HOME/config.read_text(encoding='utf-8-sig').strip()
    if project is None or not (project/'Assets/CHILD WITCH/AvatarBasicTool/ABT.prefab').is_file():
        parser.error('请通过 --project 指定包含 ABT.prefab 的 Unity 源工程。')
    main(project)
