# PDA material repair

The shader object ID changed between EFT builds 40743 and 48982 even though the
shader bundle name stayed the same. An outdated ID causes a solid magenta PDA
preview. The repair recognizes both the original Unity 2019 and 40743 references.

`Repair-Shader.py` reconnects the material and its preload entry to the current
game's `p0/Reflective/Bumped Specular SMap` shader. Unity supplies the default
disabled value for the new alpha cutoff toggle. The tool discovers the shader's current
CAB and object ID from the supplied game bundle rather than assuming IDs are stable.

Install UnityPy 1.25.4 for Unity 6 support and run these commands from the repository root.

```powershell
python Tools/PdaAssets/Repair-Shader.py --shaders '../../EscapeFromTarkov_Data/StreamingAssets/Windows/shaders' --write
python Tools/PdaAssets/Repair-Shader.py --shaders '../../EscapeFromTarkov_Data/StreamingAssets/Windows/shaders'
dotnet build 'Skills Extended.sln' -c Release -p:DeploySkillsExtended=false
```

The repair validates its serialized output before replacing the source bundle.
Mesh, texture, prefab identity, collider, components, and material properties are
preserved. The game shader bundle is read only and is not included in the mod.
Repeated runs validate the repaired bundle without rewriting it.

Offline validation proves reference resolution and asset preservation. After
installing the updated package and restarting normally, inspect the PDA in-game
to confirm its appearance. No application is started or restarted by this tool.
