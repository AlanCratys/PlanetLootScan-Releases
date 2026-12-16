# SPDX-License-Identifier: GPL-3.0-only
from pathlib import Path
import json, subprocess, shutil, zipfile, tempfile, tomllib, struct
root=Path(__file__).resolve().parent
def run(*args):
    subprocess.run(args,cwd=root,check=True)
cfg=tomllib.loads((root/'thunderstore.toml').read_text('utf-8-sig'))
meta=json.loads((root/'thunderstore/manifest.json').read_text('utf-8-sig'))
project={'AdvancedSpectator':'Code','LethalChinese':'src/LethalChinese','PlanetLootScan':'.'}[meta['name']]
run('dotnet','build',project,'-c','Release','-p:NuGetAudit=false')
run('tcli','build')
z=root/'dist'/f"ALAN_TEAM-{meta['name']}-{meta['version_number']}.zip"
with zipfile.ZipFile(z) as f:
    assert f.testzip() is None
    m=json.loads(f.read('manifest.json').decode('utf-8-sig'))
    assert all(m[k]==v for k,v in meta.items()),m
    assert len(m['description'])<=250
    assert struct.unpack('>II',f.read('icon.png')[16:24])==(256,256)
    names=f.namelist()
    assert len(names)==len(set(names))
    for n in ['README.md','CHANGELOG.md','LICENSE','NOTICE.md']: assert f.read(n)
    dll=next(c for c in cfg['build']['copy'] if c['target'].endswith('.dll'))
    assert [p for p in names if p.lower().endswith('.dll')]==[dll['target']]
    assert f.read(dll['target'])==(root/dll['source']).read_bytes()
    assert not any(p.lower().endswith(('.ttf','.ttc','.otf','.pdb','.log','chn-core.json','chn-regex.cfg')) for p in names)
    expected={'manifest.json','README.md','CHANGELOG.md','icon.png','LICENSE','NOTICE.md',dll['target']}
    if set(names)!=expected: raise ValueError(set(names)^expected)
    print('PASS',z,len(names))
