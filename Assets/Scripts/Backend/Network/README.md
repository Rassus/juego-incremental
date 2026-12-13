# Red — host authoritativo

```
Clientes  --GameCommand-->  Host(GameSimulation)  --snapshot/eventos-->  Clientes
```

## Piezas

| Clase | Rol |
| --- | --- |
| `GameCommand` | Acciones serializables (plantar, limpiar, comprar…) |
| `LocalLoopbackBridge` | SP / host local sin Mirror |
| `NetworkSession` | Lobby service + bridge |
| `SteamLobbyService` | Stub invites Steam |
| `MirrorNetworkBridge` | Placeholder componente Unity |

## Siguiente paso Mirror

1. Añadir Mirror + FizzySteamworks.
2. `NetworkBehaviour` con `[Command]` que llame `bridge.ApplyCommandOnServer`.
3. Sync `WorldState` + vistas de jugadores (snapshot o SyncVars).
4. Lobby Steam: create → invite → join (max 8).
