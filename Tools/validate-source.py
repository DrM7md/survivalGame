#!/usr/bin/env python3
"""Compile/run rules and syntax checks without NuGet. Pass the .NET 8 SDK folder.
This does not replace a Unity Editor compile or device tests.
"""
import glob, json, os, shutil, subprocess, sys
from pathlib import Path
root=Path(__file__).resolve().parents[1]
sdk=Path(sys.argv[1]).resolve()
version=sorted((sdk/'sdk').iterdir())[-1]
references=sorted((sdk/'packs/Microsoft.NETCore.App.Ref').iterdir())[-1]/'ref/net8.0'
bin=root/'Tests/bin';bin.mkdir(parents=True,exist_ok=True)
roslyn=version/'Roslyn/bincore'
args=['-nologo','-target:exe','-langversion:9.0','-out:'+str(bin/'RulesChecks.dll')]
args+=['-r:'+str(p) for p in references.glob('*.dll')]
for name in ['Microsoft.CodeAnalysis','Microsoft.CodeAnalysis.CSharp']:
    args+=['-r:'+str(roslyn/(name+'.dll'))]
    shutil.copy2(roslyn/(name+'.dll'),bin/(name+'.dll'))
args+=[str(root/'Tests/Program.cs')]+[str(p) for p in sorted((root/'Assets/Wildhaven/Scripts/Core').glob('*.cs'))]+[str(root/'Assets/Wildhaven/Scripts/Localization/ArabicShaper.cs')]
response=bin/'compile.rsp';response.write_text('\n'.join('"'+a+'"' for a in args))
subprocess.run([str(sdk/'dotnet'),str(roslyn/'csc.dll'),'@'+str(response)],check=True)
(bin/'RulesChecks.runtimeconfig.json').write_text(json.dumps({'runtimeOptions':{'tfm':'net8.0','framework':{'name':'Microsoft.NETCore.App','version':'8.0.0'}}}))
subprocess.run([str(sdk/'dotnet'),str(bin/'RulesChecks.dll'),str(root)],check=True)
