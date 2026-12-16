exec((__import__('pathlib').Path(__file__).parent/'setup.py').read_text().split('prefabs =')[0])
import uuid
report=json.loads((WORK/'probe.json').read_text())
assets=PROJECT/'Assets'
dest=assets/'_temp/Tree Bases'
dest.mkdir(parents=True,exist_ok=True)
groups={}
for tree in report['trees']: groups.setdefault(tree['model'],[]).append(tree)
materials={}
for p in assets.glob('Art/Biomes/*/Materials/Vegetation/*.mat'):
    old=re.search(r'guid: (\w+)',pathlib.Path(str(p)+'.meta').read_text())[1]
    new=uuid.uuid4().hex
    name=p.stem.replace(' Kokhur','').replace(' Marda','')
    q=dest/'Materials'/(name+'.mat'); q.parent.mkdir(exist_ok=True)
    data=p.read_text(encoding='utf-8-sig').replace('m_Name: '+p.stem,'m_Name: '+name)
    q.write_text(data,encoding='utf-8')
    pathlib.Path(str(q)+'.meta').write_text(pathlib.Path(str(p)+'.meta').read_text().replace(old,new))
    materials[old]=new

for model,trees in groups.items():
    tree=trees[0]
    original=(assets/tree['path'][7:]).read_text()
    modelguid=re.search(r'guid: (\w+)',pathlib.Path(str(assets/model[7:])+'.meta').read_text())[1]
    instance=int(re.search(r'--- !u!1001 &(\d+)',original)[1])
    filename=pathlib.Path(tree['path']).name.replace('Kokhur','').replace('Marda','')
    baseguid=uuid.uuid4().hex
    generated=(assets/tree['generated'][7:]).read_text()
    before={e['key']:e for e in tree['before']}
    mapping={}
    for e in tree['after']:
        src=before[e['key']]
        target=src['sourceId'] if src['sourceGuid']==modelguid else (src['id']^instance)&0x7fffffffffffffff
        assert target != 0
        mapping[e['id']]=target
    def remap(m): return m[0].replace(m[1],str(mapping[int(m[1])])) if int(m[1]) in mapping else m[0]
    base=re.sub(r'(?<=&)\-?\d+',lambda m:str(mapping.get(int(m[0]),int(m[0]))),generated)
    base=re.sub(r'fileID: (-?\d+)(?=\})',remap,base)
    for old,new in materials.items(): base=base.replace(old,new)
    root=before['|GameObject']['sourceId']
    blocks=re.split(r'(?=--- !u!)',base)
    for i,b in enumerate(blocks):
        if b.startswith('--- !u!1 &'+str(root)+'\n'): blocks[i]=re.sub(r'  m_Name: .*', '  m_Name: '+filename[:-7],b)
    base=''.join(blocks)
    (dest/filename).write_text(base)
    pathlib.Path(str(dest/filename)+'.meta').write_text('fileFormatVersion: 2\nguid: '+baseguid+'\nPrefabImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n')
    # All inherited FBX object IDs remain identical in the regular base.
    renderer_materials={}
    for b in re.split(r'(?=--- !u!)',generated):
        if b.startswith('--- !u!23 '):
            oldid=int(re.search(r'&(-?\d+)',b)[1]); rid=mapping[oldid]
            section=re.search(r'  m_Materials:\n((?:  - .*\n)+)',b)
            if section: renderer_materials[rid]=re.findall(r'\{fileID: .*?\}',section[1])
    for variant in trees:
        path=assets/variant['path'][7:]; text=path.read_text()
        # Common transforms, layers and collider move to the base; identifying names remain local.
        mods=re.search(r'    m_Modifications:\n(.*?)    m_RemovedComponents:',text,re.S)[1]
        keep=[]
        for m in re.findall(r'    - target: .*?\n      objectReference: .*?\n',mods,re.S):
            if 'propertyPath: m_Name' in m: keep.append(m.replace(modelguid,baseguid))
        for rid,refs in renderer_materials.items():
            for index,ref in enumerate(refs):
                keep.append(f'    - target: {{fileID: {rid}, guid: {baseguid}, type: 3}}\n      propertyPath: m_Materials.Array.data[{index}]\n      value: \n      objectReference: {ref}\n')
        text=re.sub(r'    m_Modifications:\n.*?    m_RemovedComponents:',lambda m:'    m_Modifications:\n'+''.join(keep)+'    m_RemovedComponents:',text,flags=re.S)
        text=re.sub(r'    m_AddedComponents:\n.*?  m_SourcePrefab:', '    m_AddedComponents: []\n  m_SourcePrefab:',text,flags=re.S)
        text=text.replace(modelguid,baseguid)
        collider=next(e for e in variant['before'] if e['type']==65)
        basecollider=mapping[next(e['id'] for e in tree['after'] if e['type']==65)]
        colliderblock=re.search(r'--- !u!65 &.*',text,re.S)[0]
        # Retain the previously serialized component ID as an explicit alias.
        stripped=f'--- !u!65 &{collider["id"]} stripped\nBoxCollider:\n  m_CorrespondingSourceObject: {{fileID: {basecollider}, guid: {baseguid}, type: 3}}\n  m_PrefabInstance: {{fileID: {instance}}}\n  m_PrefabAsset: {{fileID: 0}}\n'
        text=text.replace(colliderblock,stripped)
        path.write_text(text)
    # Shared importers must no longer remap materials to a biome.
    mp=pathlib.Path(str(assets/model[7:])+'.meta')
    data=mp.read_text()
    for old,new in materials.items(): data=data.replace(old,new)
    mp.write_text(data)
print('Staged five bases and eight variants in the isolated project.')
