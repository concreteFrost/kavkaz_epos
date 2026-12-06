from pathlib import Path
import json
workspace=Path('G:/Projects/kavkaz_epos/Assets').resolve()
base=workspace/'_temp/Animal Architecture/Verification~'
plan=json.loads((base/'AI Refactor/ScriptMoves.json').read_text(encoding='utf-8'))
for item in plan:
    for suffix in ['', '.meta']:
        source=Path(item['from']+suffix);target=Path(item['to']+suffix)
        assert source.resolve().is_relative_to(workspace) and target.resolve().is_relative_to(workspace)
        if not source.exists():
            assert target.exists(),target
            continue
        if target.exists():
            assert source.read_text(encoding="utf-8-sig").strip()==target.read_text(encoding="utf-8-sig").strip(),target
            source.unlink()
        else:source.rename(target)
    assert ('guid: '+item['guid']) in Path(item['to']+'.meta').read_text(encoding='utf-8-sig')
for p in base.rglob('*.rsp'):
    if '/Project/' in p.as_posix():continue
    s=p.read_text(encoding='utf-8-sig')
    for item in plan:
        s=s.replace(item['from'],item['to']).replace(Path(item['from']).relative_to(workspace).as_posix(),Path(item['to']).relative_to(workspace).as_posix())
    if p.name=='Runtime.rsp':
        for item in plan:
            if item['to'] not in s:s+='\n"'+item['to']+'"\n'
    p.write_text(s,encoding='utf-8')
print('Moved',len(plan),'runtime scripts; all GUIDs preserved.')
