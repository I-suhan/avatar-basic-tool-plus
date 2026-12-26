# SPDX-License-Identifier: LicenseRef-MITNC-1.0
"""Read the final Unity archives, independently of the source project."""
import sys, re, tarfile, hashlib, struct, zipfile
from pathlib import Path
GUID = re.compile(rb'(?<=guid: )[a-f0-9]{32}')
VRC_MA = set(b'''67cc4cb7839cd3741b63733d5adf0442 7ef83cb0c23d4d7c9d41021e544a1978
71a96d4ea0c344f39e277d82035bf9bd 80f1b8067b0760e4bb45023bc2e9de66
1bb122659f724ebf85fe095ac02dc339 58e2f01a24261a14cb82e6d3399e8b16
42581d8044b64899834d3d515ab3a144'''.split())
home=Path(__file__).resolve().parents[2]
license_text=(home/'LICENSE').read_bytes()
spdx=b'SPDX-License-Identifier: LicenseRef-MITNC-1.0'
assert license_text.splitlines()[:2]==[b'MIT + NO CLAUDE License (MITNC-1.0)',spdx]
assert b'2. NO CLAUDE EXCLUSION AND RESERVATION OF RIGHTS.' in license_text
assert b'3. DISCLAIMER.' in license_text and b'Anthropic, PBC' in license_text
cross={}
paths={}
def check(pkg,mode=None):
    with tarfile.open(pkg,"r:gz") as f:
        data={m.name.strip('/'):f.extractfile(m).read() for m in f if m.isfile()}
        if mode:
            with pkg.open('rb') as stream:
                timestamp=struct.unpack_from('<I',stream.read(10),4)[0]
            assert timestamp>=946684800,(pkg,'invalid gzip time',timestamp)
            for entry in f.getmembers():
                assert entry.mtime==timestamp,(pkg,entry.name,'bad tar time',entry.mtime,timestamp)
            print(pkg.name,len(f.getmembers()),'archive timestamps verified',timestamp)
    byid={k.split('/')[0].encode():v.decode().strip('\x00\r\n') for k,v in data.items() if k.endswith('/pathname')}
    assert len(set(byid.values()))==len(byid)
    documents={'Assets/ABT v3.0/文档/MITNC-1.0.txt':license_text,
               'Assets/ABT v3.0/文档/Apache-2.0.txt':(home/'Apache-2.0.txt').read_bytes(),
               'Assets/ABT v3.0/文档/安装与拆分.txt':(home/'安装与拆分.md').read_bytes()}
    assert documents.keys() <= set(byid.values()), (pkg,'missing license or scope notice')
    prefabs=[]; labels=[];external=set();files=0
    for guid,p in byid.items():
        assert p.startswith(('Assets/ABT v3.0/','Assets/ABT 组合/')) or p in ('Assets/ABT v3.0','Assets/ABT 组合'),p
        prefix=guid.decode()+'/'
        meta=data[prefix+'asset.meta']
        val=data.get(prefix+'asset',b'')
        if p in documents:
            assert val==documents[p],(pkg,p)
        if p.endswith('/ABTModuleBuilder.cs'):
            assert val==(home/'Build/ABTModuleBuilder.cs').read_bytes(),(pkg,'stale editor script')
        if p.endswith('/ABTModuleBuilder.cs') or (p.endswith('.shader') and b'Shader "LocalABT/' in val):
            assert val.splitlines()[0]==b'// '+spdx,(pkg,p)
        assert GUID.search(meta)[0]==guid
        assert not re.search(rb'avtr_[a-f0-9-]{36}|[CD]:[\\/]prjs|[CD]:[\\/]Users[\\/]',val+meta,re.I),p
        if mode:
            h=hashlib.sha256(val+meta).hexdigest()
            assert cross.setdefault(guid,(p,h))==(p,h), p
            assert paths.setdefault(p.casefold(),guid)==guid,p
        if val:files+=1
        if '/00 快速安装/' in p and p.endswith('.prefab'):prefabs.append(p)
        external.update(g for g in GUID.findall(val+meta) if g not in byid and not g.startswith(b'0000000000000000'))
        if '/图标/' in p and p.endswith('.png'):
            assert val[:8]==b'\x89PNG\r\n\x1a\n' and struct.unpack('>IIBB',val[16:26])==(128,128,8,6)
        if '/菜单/' in p and p.endswith('.asset'):
            labels+=re.findall('^  - name: (.+)$',val.decode(),re.M)
            for g in re.findall(rb'^    icon: \{fileID: 2800000, guid: ([a-f0-9]{32}),',val,re.M):
                assert byid[g].endswith('.png') and '/图标/' in byid[g]
        if mode=='Poses':assert not p.endswith(('.cs','.shader','.mat','.renderTexture')) and '/03 透视/' not in p
        if mode=='Tools':assert '/02 姿势/' not in p,p
        if val.startswith(b'%YAML') and p.endswith(('.controller','.prefab')):
            own=re.findall(rb'^--- !u!\d+ &(-?\d+)',val,re.M)
            assert len(set(own))==len(own)
            assert not (set(re.findall(rb'\{fileID: (-?\d+)\}',val))-{b'0'}-set(own)),p
    assert not (external-VRC_MA),(pkg,external-VRC_MA)
    if mode:
        assert (len(prefabs),len(labels))=={'Full':(2,102),'Tools':(2,77),'Poses':(1,25)}[mode]
        if mode!='Poses':
            assert {p.split('/')[-2] for p in prefabs}=={'左手','右手'},(pkg,'hand variants')
    print(pkg.name,files,'assets,',len(external),'external SDK/MA identifiers, PASS')
if __name__=='__main__':
    if len(sys.argv)>1:
        for path in sys.argv[1:]:check(Path(path))
    else:
        with zipfile.ZipFile(home/'ABT-v3.0.zip') as release:
            assert release.testzip() is None
            assert release.read('ABT-v3.0/LICENSE')==license_text
            for name in ('LICENSE','Apache-2.0.txt','README.md','操作说明.md','安装与拆分.md','SHA256SUMS.txt','ABT-v3.0-Full.unitypackage',
                         'ABT-v3.0-Tools.unitypackage','ABT-v3.0-Poses.unitypackage'):
                assert release.read('ABT-v3.0/'+name)==(home/'Release'/name).read_bytes(),name
            print('ZIP and MITNC-1.0 license, PASS')
        digests={s.split()[1]:s.split()[0] for s in (home/'Release/SHA256SUMS.txt').read_text().splitlines()}
        for mode in ['Full','Tools','Poses']:
            p=home/'Release'/f'ABT-v3.0-{mode}.unitypackage'
            assert hashlib.sha256(p.read_bytes()).hexdigest()==digests[p.name]
            check(p,mode)
