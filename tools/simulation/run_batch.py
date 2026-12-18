"""Run production combat sources with the local Roslyn/Mono toolchain. No editor."""
from pathlib import Path
import tempfile, subprocess, argparse, os

HERE = Path(__file__).resolve().parent
SCRIPTS = HERE.parents[1] / 'Unity/DUNGEON SOVEREIGN/Assets/DungeonSovereign/Scripts'
R = SCRIPTS / 'Runtime'
DATA = Path(os.environ.get('DS_EDITOR_DATA', 'C:/Program Files/Unity/Hub/Editor/6000.6.12f1/Editor/Data'))
SDK = DATA / 'DotNetSdk'
MONO = DATA / 'MonoBleedingEdge'
LIB = MONO / 'lib/mono/4.5'
MANAGED = DATA / 'Managed/UnityEngine'


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('counts', nargs='+', type=int)
    parser.add_argument('--out', type=Path, default=HERE / 'results')
    group = parser.add_mutually_exclusive_group()
    group.add_argument('--no-auto-will', action='store_true')
    group.add_argument('--reserve-final', action='store_true')
    args = parser.parse_args()
    if args.no_auto_will:
        args.out /= 'no_auto_will'
    if args.reserve_final:
        args.out /= 'reserve_final'
    if min(args.counts) < 1:
        parser.error('counts must be positive')
    sources = [*HERE.glob('*.cs'), R/'Characters/DeterministicRandom.cs',
               SCRIPTS/'Editor/U05ArchitectContent.cs',
               *(p for p in (R/'Combat').glob('*.cs') if p.stem != 'HeroWorld'),
               *(p for p in (R/'Architect').glob('*.cs'))]
    refs = [LIB/'mscorlib.dll', LIB/'System.dll', LIB/'System.Core.dll',
            LIB/'Facades/netstandard.dll', MANAGED/'UnityEngine.CoreModule.dll', LIB/'System.Runtime.Serialization.dll', LIB/'System.Xml.dll']
    with tempfile.TemporaryDirectory(dir=HERE) as tmp:
        exe = Path(tmp)/'Batch.exe'
        subprocess.run([SDK/'dotnet.exe', next(SDK.glob('sdk/*/Roslyn/bincore/csc.dll')),
                        '-nologo','-nostdlib','-optimize+', '-nowarn:0436', '-out:'+str(exe),
                        *('-r:'+str(p) for p in refs), *sources], check=True)
        args.out.mkdir(exist_ok=True, parents=True)
        for count in args.counts:
            subprocess.run([MONO/'bin/mono.exe', exe, str(count), args.out, str(not args.no_auto_will), str(args.reserve_final)],
                           env=dict(os.environ, MONO_PATH=str(MANAGED)), check=True)


if __name__ == '__main__':
    main()
