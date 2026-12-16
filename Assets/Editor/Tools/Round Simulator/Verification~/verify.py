from pathlib import Path
import subprocess

assets = Path(__file__).resolve().parents[3]
project = assets.parent
work = Path(__file__).resolve().parent
editor = work.parent / 'Editor'
unity = Path('C:/Program Files/Unity/Hub/Editor/6000.2.13f1/Editor/Data')
csc = unity / 'MonoBleedingEdge/lib/mono/msbuild/Current/bin/Roslyn/csc.exe'
mono = unity / 'MonoBleedingEdge/bin/mono.exe'
bee = project / 'Library/Bee/artifacts/1900b0aE.dag/Assembly-CSharp-Editor.rsp'
lines = bee.read_text(encoding='utf-8-sig').splitlines()
references = [line for line in lines if line.startswith(('-r:', '/reference:'))]
definitions = [line for line in lines if line.startswith('-define:')]
response = work / 'compile.rsp'
response.write_text('\n'.join([
    '-target:library', '-langversion:9.0', '-nologo', '-utf8output',
    f'-out:"{work / "RoundSimulator.dll"}"', *definitions, *references,
    *(f'"{source}"' for source in sorted(editor.glob('*.cs')))
]), encoding='utf-8')
subprocess.run([str(mono), str(csc), '@' + str(response)], cwd=project, check=True)

response = work / 'checks.rsp'
response.write_text('\n'.join([
    '-target:exe', '-langversion:9.0', '-nologo', '-utf8output',
    f'-out:"{work / "RoundSimulationChecks.exe"}"',
    *(f'"{editor / name}"' for name in ['RoundSimulationModel.cs', 'RoundSimulationEngine.cs', 'RoundCombatEstimator.cs', 'RoundOverallAssessment.cs']),
    f'"{work / "RoundSimulationChecks.cs"}"'
]), encoding='utf-8')
subprocess.run([str(mono), str(csc), '@' + str(response)], cwd=project, check=True)
subprocess.run([str(mono), str(work / 'RoundSimulationChecks.exe')], cwd=work, check=True)
print('PASS: all editor sources compiled against actual Unity/project references.')
