import pathlib, re, json, shutil, hashlib

ROOT = pathlib.Path(r'G:\Projects\kavkaz_epos\Assets')
WORK = ROOT / '_temp/Tree Base Repair~'
PROJECT = WORK / 'Project'
OUT = pathlib.Path(r'G:\CodexData\visualizations\2026\12\12\01a26a58-1d45-7d73-be0d-f58678f62ddc')
prefabs = sorted(ROOT.glob('Art/Biomes/*/Prefabs/Vegetation/Trees/*.prefab'))
meta = {}
for p in ROOT.rglob('*.meta'):
    if '_temp' in p.parts: continue
    m = re.search(r'^guid: (\w+)', p.read_text(encoding='utf-8-sig', errors='replace'), re.M)
    if m: meta[m[1]] = pathlib.Path(str(p)[:-5])
selected = set(prefabs)
queue = list(prefabs)
while queue:
    p = queue.pop()
    for q in [p, pathlib.Path(str(p)+'.meta')]:
        if not q.exists() or q.suffix.lower() in ('.fbx', '.png', '.jpg'): continue
        for guid in re.findall(r'guid: ([0-9a-f]{32})', q.read_text(encoding='utf-8-sig', errors='replace')):
            dep = meta.get(guid)
            if dep and dep.suffix.lower() in ('.fbx','.mat','.jpg','.png','.tga') and dep not in selected:
                selected.add(dep); queue.append(dep)
manifest=[]
for p in sorted(selected):
    for q in [p,pathlib.Path(str(p)+'.meta')]:
        dst=PROJECT/'Assets'/q.relative_to(ROOT)
        dst.parent.mkdir(parents=True, exist_ok=True)
        shutil.copy2(q,dst)
        manifest.append(dict(path=str(q.relative_to(ROOT)),sha256=hashlib.sha256(q.read_bytes()).hexdigest()))
(OUT/'tree-repair-manifest.json').write_text(json.dumps({'files':manifest,'intendedEdits':'Create five regular tree bases; rebase eight variants preserving identifiers and resolved state; replace biome model remaps with equivalent Shared materials.'},indent=2))
(PROJECT/'Packages').mkdir(parents=True,exist_ok=True)
(PROJECT/'Packages/manifest.json').write_text('{"dependencies":{}}')
(PROJECT/'ProjectSettings').mkdir(exist_ok=True)
shutil.copy2(ROOT.parent/'ProjectSettings/ProjectVersion.txt',PROJECT/'ProjectSettings/ProjectVersion.txt')
(WORK/'config.json').write_text(json.dumps([str(p.relative_to(ROOT)).replace('\\','/') for p in prefabs]))
print(f'Prepared {len(prefabs)} variants and {len(selected)} dependency assets in {PROJECT}')
