# Forestation Amazorra

Co-op hasta **8 jugadores** (Steam invite): reforestá el Amazonas en el 2126. Objetivo global: **138.000 millones** de árboles.

| Rol | Carpeta |
| --- | --- |
| **Backend** | `Assets/Scripts/Backend/` |
| **Frontend** | `Assets/Scripts/Frontend/` + escenas |

## Backend (resumen)

```
Backend/
  Api/           IGameApi + vistas
  Definitions/   Tools, árboles, semillas, chatarra, robot, partes, tienda, catálogo
  World/         Árboles plantados, oxígeno, biomas
  Player/        Scrap, créditos, seeds, tools, loadout del robot
  Planting/      Jobs de plantado / limpieza
  Session/       Lobby, PlayerId, max 8
  Network/       Comandos + bridge (loopback → Mirror/Steam)
  Core/          GameSimulation + save
  Host/          GameBackendHost
```

Mundo **compartido**; chatarra/herramientas **por jugador**. Autoridad en el **host**.

El jugador va dentro de un robot con 8 partes: brazo derecho, brazo izquierdo, pecho (batería), cabeza (oxígeno), piernas, inventario, refinador portátil y cinturón de semillas. Todas las mejoras están pensadas para terminar antes la reforestación.

Los datos editables están en `Assets/ScriptableObjects/Amazorra/`. El catálogo se asigna en `GameBackendHost`.

## Front ↔ back

`GameBackendHost.Instance.Api` (`IGameApi`). Detalle: [`Assets/Scripts/Frontend/README.md`](Assets/Scripts/Frontend/README.md).

## Abrir en Unity

1. Hub → Open → esta carpeta.
2. Escena con `GameBackendHost` (catálogo opcional; si falta usa `BuiltinCatalog`).
3. Multiplayer Steam: ver `Assets/Scripts/Backend/Network/README.md`.

## Repo

`https://github.com/Rassus/juego-incremental`
