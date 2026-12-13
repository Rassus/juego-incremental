# Frontend — Forestation Amazorra

Escenas, UI, mapa del Amazonas, VFX y lobby visual viven aquí.

## Conexión al backend

```csharp
using Incremental.Backend.Api;
using Incremental.Backend.Host;
using Incremental.Backend.Network;
using Incremental.Backend.Session;

var host = GameBackendHost.Instance;
var api = host.Api;

api.StateChanged += RefreshHud;
api.LobbyChanged += RefreshLobby;

// Lectura
api.World.TotalOxygen;
api.World.TotalTreesPlanted;
api.World.GoalProgress01; // hacia 138.000 millones
api.World.HighestUnlockedBiomeIndex;
api.LocalPlayer.Scrap;
api.LocalPlayer.EquippedTool;
api.Catalog.ShopItems;

// Acciones (player local = Id 0 en singleplayer)
var me = api.LocalPlayer.Id;
api.TryCleanScrap(me);
api.TryStartPlant(me, "ceiba_joven", x, z);
api.TryBuy(me, "buy_shovel");
api.TryEquipTool(me, Incremental.Backend.Definitions.ToolId.Shovel);
api.TryRefineScrap(me, "scrap_basic");

// Invites Steam (cuando el bridge esté listo)
host.InviteFriends();
```

## Multiplayer (Steam, máx. 8)

1. Un jugador **host** crea lobby (hoy: sesión local automática al abrir).
2. Invita amigos con **Steam Overlay** (`InviteFriends`).
3. El **host** simula (`GameSimulation`); clientes envían `GameCommand` por red.
4. Cap: `SessionConfig.MaxPlayers = 8`.

### Paquetes a instalar en Unity (Fase 2)

1. **Mirror** (Package Manager → Git URL):
   `https://github.com/MirrorNetworking/Mirror.git?path=/Assets/Mirror`
2. **Steamworks.NET** o Facepunch.Steamworks
3. **FizzySteamworks** (transport Mirror ↔ Steam)
4. App ID: `480` (Spacewar) de prueba → luego el App ID real de Amazorra

Hasta entonces el backend usa `LocalLoopbackBridge` (singleplayer / host local).

### Responsabilidades

| Front | Back |
| --- | --- |
| Mapa, biomas visuales, árboles | Oxígeno, unlock bioma, plantado |
| UI tienda / inventario | Costos, scrap, seeds, tools |
| Botones lobby / invites | Cap 8, autoridad host, comandos |
| Formato de números | Doubles crudos |

No dependas de clases internas salvo definiciones SO del catálogo.
