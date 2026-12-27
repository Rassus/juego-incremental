# ScriptableObjects (datos Amazorra)

Crear desde Unity: **Create → Amazorra → Backend → …**

Los assets jugables viven en `Assets/ScriptableObjects/Amazorra/`. Todas las variables de balance se editan en el Inspector.

| Carpeta / asset | Contenido |
| --- | --- |
| Tools | Manos limpias, Pala, Pala semillera, Máquina forestadora |
| Trees | Árboles (`ceiba_joven`, `ipe_amarillo`, `castana`): tamaño, oxígeno, crecimiento, costo |
| Seeds | Semillas ligadas a cada árbol: precio, stack, tiempo de plantado |
| Scraps | Chatarra básica y oxidada: venta, peso de spawn, chance de entierro, escala, excavación |
| Biomes | Orilla / Matorral / Cañón |
| RobotParts | 8 ranuras × 3 tiers. Cada asset tiene costos y stats de su ranura |
| Robots | Chasis del jugador, `helper_cleaner`, `helper_planter` |
| Shop | Herramientas, semillas, partes, desbloqueos y robots |
| TrashSpawnSettings | Cantidad de lotes, pilas por lote, entierro, radio, respawn |
| StationSettings | Costos y tiempos de taller, tienda, recarga y mejoras |
| AmazorraCatalog | Referencias a todo lo anterior → asignar en `GameBackendHost` |

Ranuras del robot:

1. Brazo derecho
2. Brazo izquierdo
3. Pecho (batería)
4. Cabeza (oxígeno)
5. Piernas
6. Inventario
7. Refinador portátil
8. Cinturón de semillas

Si falta el catálogo, `GameBackendHost` usa `BuiltinCatalog`.
