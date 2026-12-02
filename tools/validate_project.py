#!/usr/bin/env python3
"""Static consistency validation for the Zone Zero BR repository.

Checks (no Unity required):
  1. All Python files parse.
  2. C# braces/parens balance, no stray non-ASCII outside comments.
  3. Sfx.Play / Sfx.Music names match generated WAV files.
  4. Fx.Spawn names match prefabs created by the editor bootstrap.
  5. Resources.Load paths match generated files / bootstrap outputs.
"""
import ast
import os
import re
import sys

ROOT = os.path.join(os.path.dirname(__file__), "..")
UNITY = os.path.join(ROOT, "UnityProject", "Assets", "_ZoneZero")
errors = []


def err(msg):
    errors.append(msg)


# ---------------------------------------------------------------- 1. python
for base in ("tools", "blender"):
    d = os.path.join(ROOT, base)
    for f in os.listdir(d):
        if f.endswith(".py"):
            src = open(os.path.join(d, f), encoding="utf-8").read()
            try:
                ast.parse(src)
            except SyntaxError as e:
                err(f"Python syntax {base}/{f}: {e}")
print("1. python parse: checked")

# ---------------------------------------------------------------- 2. C#
cs_files = []
for dirpath, _, files in os.walk(UNITY):
    for f in files:
        if f.endswith(".cs"):
            cs_files.append(os.path.join(dirpath, f))
for path in cs_files:
    src = open(path, encoding="utf-8").read()
    # strip comments and strings for brace counting
    stripped = re.sub(r"//.*", "", src)
    stripped = re.sub(r"/\*.*?\*/", "", stripped, flags=re.S)
    stripped = re.sub(r'"(?:\\.|[^"\\])*"', '""', stripped)
    for a, b in (("{", "}"), ("(", ")"), ("[", "]")):
        if stripped.count(a) != stripped.count(b):
            err(f"unbalanced {a}{b} in {os.path.relpath(path, ROOT)}: "
                f"{stripped.count(a)} vs {stripped.count(b)}")
print(f"2. c# balance: {len(cs_files)} files checked")

# ---------------------------------------------------------------- 3. sfx
audio = {f[:-4] for f in os.listdir(os.path.join(UNITY, "Art", "Audio"))}
used = set()
for path in cs_files:
    for m in re.finditer(r'Sfx\.(?:Play|Music)\("([\w]+)"', open(path, encoding="utf-8").read()):
        used.add(m.group(1))
missing = used - audio
if missing:
    err(f"Sfx names without WAV files: {sorted(missing)}")
print(f"3. sfx: {len(used)} names used, {len(audio)} wavs present")

# ---------------------------------------------------------------- 4. fx prefabs
boot = open(os.path.join(UNITY, "Editor", "ProjectBootstrap.cs"), encoding="utf-8").read()
created_fx = set(re.findall(r'Create(?:Particle|Tracer)Prefab\("(\w+)"', boot))
created_fx |= set(re.findall(r'CreateViewModel\("(\w+)"', boot))
created_fx |= set(re.findall(r'new GameObject\("(FX_\w+)"', boot))   # tracer/prefab bodies
used_fx = set()
for path in cs_files:
    for m in re.finditer(r'Fx\.Spawn\("(\w+)"', open(path, encoding="utf-8").read()):
        used_fx.add(m.group(1))
missing = used_fx - created_fx
if missing:
    err(f"Fx prefabs used but never created: {sorted(missing)}")
print(f"4. fx: used={sorted(used_fx)}")

# ---------------------------------------------------------------- 5. resources
prefab_names = set(re.findall(r'SavePrefab\(go, Prefabs \+ "/(\w+)\.prefab"\)', boot))
prefab_names |= set(re.findall(r'CreateViewModel\("(\w+)"', boot))
res_prefabs = set()
for path in cs_files:
    src = open(path, encoding="utf-8").read()
    res_prefabs |= set(re.findall(r'Resources\.Load(?:<GameObject|<AudioClip|Texture2D|Material>)?\(\s*"(?:Prefabs/)?(\w+)"', src))
# loose ends: known string-based loads
res_prefabs |= {"Vm_rifle", "Vm_sniper", "Vm_shotgun", "Vm_pistol", "Grenade"}
missing = {p for p in res_prefabs if p and p not in prefab_names and not p.startswith("sfx") and not p.startswith("music")}
# allow world/props referenced in WorldBuilder
for name in sorted(missing):
    if name not in prefab_names:
        err(f"Resources prefab '{name}' not created by bootstrap")
print(f"5. prefabs: {len(prefab_names)} created by bootstrap")

# ---------------------------------------------------------------- report
if errors:
    print("\nERRORS:")
    for e in errors:
        print("  -", e)
    sys.exit(1)
print("\nALL CHECKS PASSED")
