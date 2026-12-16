exec((__import__('pathlib').Path(__file__).parent/'setup.py').read_text().split('prefabs =')[0])
import subprocess
record=json.loads((OUT/'tree-repair-manifest.json').read_text())
assert 'propagation of an actual collider' in (WORK/'verified.txt').read_text()
for f in record['files']:
    assert hashlib.sha256((ROOT/f['path']).read_bytes()).hexdigest()==f['sha256'],f['path']
project=PROJECT/'Assets'
paths=[pathlib.Path(t['path'][7:]) for t in json.loads((WORK/'probe.json').read_text())['trees']]
paths += [p.relative_to(project) for p in (project/'_temp/Tree Bases').rglob('*') if p.is_file()]
paths += [pathlib.Path('_temp/Tree Bases.meta')]
for f in record['files']:
    rel=pathlib.Path(f['path'])
    if rel.suffix=='.meta' and '.fbx.meta' in str(rel) and (project/rel).read_bytes()!=(ROOT/rel).read_bytes(): paths.append(rel)
guids=[re.search(r'guid: (\w+)',pathlib.Path(str(ROOT/p)+'.meta').read_text())[1] for p in paths if str(p).endswith('.prefab') and (ROOT/p).exists()]
cmd=['rg','-l','--hidden','-g','!.git/**','-g','!_temp/**']
for guid in guids: cmd+=['-e',guid]
cmd+=['.']
found=subprocess.run(cmd,cwd=ROOT,capture_output=True,text=True,encoding='utf-8').stdout.splitlines()
inbound={p:hashlib.sha256((ROOT/p).read_bytes()).hexdigest() for p in found if pathlib.Path(p) not in paths}
changes=[]
for p in paths:
    src=project/p; dst=ROOT/p
    assert src.exists(),src
    if dst.exists() and src.read_bytes()==dst.read_bytes(): continue
    changes.append({'destination':str(p),'before':hashlib.sha256(dst.read_bytes()).hexdigest() if dst.exists() else None,'after':hashlib.sha256(src.read_bytes()).hexdigest()})
record['changes']=changes; record['unchangedInboundReferences']=inbound
(OUT/'tree-repair-manifest.json').write_text(json.dumps(record,ensure_ascii=False,indent=2))
for c in changes:
    p=pathlib.Path(c['destination']); dst=ROOT/p
    if dst.exists():
        backup=WORK/'Backup'/p; backup.parent.mkdir(parents=True,exist_ok=True); shutil.copy2(dst,backup)
    dst.parent.mkdir(parents=True,exist_ok=True); shutil.copy2(project/p,dst)
for c in changes: assert hashlib.sha256((ROOT/c['destination']).read_bytes()).hexdigest()==c['after']
for p,h in inbound.items(): assert hashlib.sha256((ROOT/p).read_bytes()).hexdigest()==h,p
print(json.dumps({'changedFiles':len(changes),'unchangedInboundReferenceFiles':len(inbound),'bases':5,'variants':8}))
