"""Zone Zero BR - run every generator in one Blender session.

Usage:
    blender --background --python blender/run_all.py
"""
import bpy

# execute lib + all generators sequentially in a fresh factory scene each time
import runpy
import os

HERE = os.path.dirname(os.path.abspath(__file__))
SCRIPTS = ["zz_weapons.py", "zz_environment.py", "zz_character.py", "zz_vehicle.py"]

for script in SCRIPTS:
    print(f"\n===== {script} =====")
    runpy.run_path(os.path.join(HERE, script), run_name="__main__")

print("\n[run_all] all Blender generators finished")
