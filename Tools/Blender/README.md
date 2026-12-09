# Modelos de Alien Farms (Blender 5.3)

Scripts que generan los modelos low-poly, su textura de paleta, el esqueleto y las animaciones, y exportan el FBX directamente a `Assets/Art/Models/`.

- `af_lib.py`: utilidades (primitivas por pieza, textura de paleta 256 px, rig, acciones, export FBX).
- `humanoid_anims.py`: animaciones compartidas de los jugadores (Idle, Run, Sprint, CarryIdle, CarryRun, Throw, Tackle, Stunned).
- `chicken.py`, `cow.py`, `sheep.py`: animales (Idle, Walk, Run, Carried, Airborne).
- `characters.py`: `build_alien()` (Zambblarp) y `build_farmer()` (Samuel).

Uso: con Blender abierto, en la consola de Python de Blender (o vía BlenderMCP) ejecutar
`exec(open(r"D:/UnityProjects/Alien Farms/Tools/Blender/cow.py").read())`;
para los personajes, ejecutar `characters.py` y luego `build_alien()` / `build_farmer()`.
Unity reimporta el FBX conservando los ajustes del importador (clips con loop, Generic, sin materiales).
