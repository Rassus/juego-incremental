# ScriptableObjects (datos Amazorra)

Crear desde Unity: **Create → Amazorra → Backend → …**

Mínimo recomendado (o dejá el `BuiltinCatalog` del host):

| Asset | Contenido Fase 1 |
| --- | --- |
| Tools | Manos limpias, Pala, Pala semillera, Máquina forestadora |
| Trees | 3 árboles del bioma 0 (`ceiba_joven`, `ipe_amarillo`, `castana`) |
| Scrap | Chatarra básica (+ oxidada desde bioma 2) |
| Biomes | Orilla / Matorral / Cañón |
| Shop Items | Herramientas, semillas, generador bioeléctrico |
| Catalog | Referencias a todo lo anterior → asignar en `GameBackendHost` |

Cada 2 biomas desbloquea un nuevo tipo de chatarra (regla de diseño).
