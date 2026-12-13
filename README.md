# Juego Incremental

Proyecto Unity idle / incremental con trabajo partido:

| Rol | Quién | Carpeta |
| --- | --- | --- |
| **Backend** | Lógica, economía, guardado | `Assets/Scripts/Backend/` |
| **Frontend** | Escenas, UI, presentación en Unity | `Assets/Scripts/Frontend/` + `Assets/Scenes/` |

## Contrato front ↔ back

El front solo usa **`IGameApi`** vía `GameBackendHost.Instance.Api`:

- Lectura: `ResourceAmount`, `ProductionPerSecond`, `TotalEarned`, `Generators`
- Acciones: `ManualClick()`, `TryBuyGenerator(index)`, `ResetProgress()`
- Evento: `StateChanged`

Detalle para el front: `Assets/Scripts/Frontend/README.md`.

## Estructura backend

```
Assets/Scripts/Backend/
  Api/           # IGameApi — contrato público
  Core/          # IdleGame, wallet, save
  Generators/    # Definiciones y estado
  Host/          # GameBackendHost (MonoBehaviour)
```

## Abrir en Unity

1. Unity Hub → Open → esta carpeta.
2. Versión objetivo: la de `ProjectSettings/ProjectVersion.txt` (6000.0 LTS).
3. Escena: GameObject con `GameBackendHost` + catálogo de generadores (`Create → Incremental → Backend → Generator`).
4. El front cablea botones/labels a `IGameApi`.

## Loop de juego (backend)

1. Clic manual → recurso.
2. Comprar generadores → producción / s.
3. Guardado automático + progreso offline (tope 8 h).

## Repo

`https://github.com/Rassus/juego-incremental`
