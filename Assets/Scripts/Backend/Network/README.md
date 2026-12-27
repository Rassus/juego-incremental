# Red — host autoritativo

```
Clientes  --GameCommand-->  Host(GameSimulation)  --snapshot/eventos-->  Clientes
```

## Estado de la integración

`Steamworks.NET` se instala desde `Packages/manifest.json`, fijado a la versión `2025.165.0`.
`SteamworksRuntime` inicializa Steam y procesa callbacks; debe agregarse al mismo objeto
`GameBackendHost`, que persiste al cambiar de escena. El archivo raíz `steam_appid.txt`
contiene el App ID de desarrollo `480`; no debe incluirse en un build publicado.

`SteamLobbyService` crea una sala Steam de tipo FriendsOnly con capacidad para ocho
miembros, guarda metadata del juego y publica estado/ID para la UI. `SteamLobbyPanelController`
muestra ese resultado, copia el ID de diagnóstico y puede abrir el diálogo de invitación.
Steam crea el lobby de forma asíncrona; `CreateLobby()` confirma que la petición se inició,
no que Steam la haya aceptado. El resultado final se comunica mediante `StateChanged`.
Cuando el usuario acepta una invitación, la aplicación solicita entrar al lobby y actualiza
la lista de miembros. Los miembros incluyen el nombre de Steam, rol Host/Invitado y avatar.
La salida puede procesar `+connect_lobby <Lobby ID>` si Steam inicia el ejecutable desde una
invitación.

### Estado de la conexión de juego

- La conexión entre dos ejecutables de Steam fue probada correctamente.
- `SteamLobbyNetworkLauncher` usa el dueño del lobby Steam como host de Mirror; los demás
  miembros se conectan usando el Steam ID del host.
- `PlayerMovement` solo lee controles para el jugador local. Mirror replica la transformación
  mediante `NetworkTransform`.
- `NetworkStartPosition` y `RoundRobin` permiten que los dos primeros jugadores aparezcan en
  puntos de inicio distintos.
- El flujo de preparación está implementado: cada miembro puede marcarse listo, y el botón de
  inicio corresponde al host y requiere que todos estén listos. Al iniciar, los invitados
  reciben el aviso del lobby y se conectan automáticamente; falta validar este flujo en Unity.
- `NetworkSession` todavía usa `LocalLoopbackBridge` para los comandos de la simulación. Esta
  etapa sincroniza avatares y movimiento, no la economía, las plantas ni el estado del mundo.
- La unión al lobby Steam y la conexión al juego son pasos separados. El host inicia la partida
  desde el lobby cuando todos están listos.
- Se observó que el avatar de Steam aparecía volteado en la tarjeta del lobby. Se corrigió la
  orientación vertical de los píxeles al crear la textura; falta volver a verificarlo en Unity.
- La UI muestra el Steam Lobby ID, no un código corto de acceso.
- No hay búsqueda pública de salas, códigos de acceso ni expulsión de jugadores.
- No usar `GameSimulation.CreateLobby()` para este botón: ese método reinicia el mundo.
  La creación de una sala Steam y el inicio de una partida deben permanecer separados.

## Responsabilidades

| Clase | Rol |
| --- | --- |
| `GameCommand` | Acciones serializables (plantar, limpiar, comprar…) |
| `LocalLoopbackBridge` | SP / host local sin Mirror |
| `SteamworksRuntime` | Inicializar/cerrar Steamworks.NET y bombear callbacks |
| `SteamLobbyService` | Crear/unirse/salir de sala Steam; publicar miembros y avatares |
| `SteamLobbyPanelController` | Mostrar estado de sala y abrir invitaciones |
| `SteamLobbyRosterController` | Mostrar miembros Steam en una lista visual |
| `SteamLobbyNetworkLauncher` | Elegir host/cliente al iniciar una partida desde el lobby |
| `NetworkSession` | Orquestar servicio de lobby y bridge de juego |
| `MirrorNetworkBridge` | Futuro puente de comandos de la simulación; esta etapa sincroniza avatares aparte |

## Preparar la primera partida con jugadores visibles

Mirror y FizzySteamworks transportan los jugadores; Steam Lobby por sí solo no lo hace.
FizzySteamworks se fija en `Packages/manifest.json`; instala Mirror desde su paquete gratuito
oficial de Unity antes de compilar estos scripts.

1. En el objeto persistente que tiene `GameBackendHost` y `SteamworksRuntime`, agrega los
   componentes `NetworkManager` y `FizzySteamworks`.
2. En `NetworkManager`, asigna el componente `FizzySteamworks` como **Transport**, activa
   **Auto Create Player**, establece **Max Connections** en `8`, selecciona `MainMenu` como
   escena offline y `Gameplay` como escena online. El script de inicio selecciona el método
   de aparición `RoundRobin`.
3. En `Gameplay`, convierte la cápsula `Player` en un prefab. Añade `NetworkIdentity` y
   `NetworkTransform` al prefab y asígnalo a **Player Prefab** del `NetworkManager`.
   En `NetworkTransform`, usa **Client To Server** como dirección de sincronización.
   `PlayerMovement` debe permanecer en ese prefab; el script solo procesa controles del jugador
   local. Deja `Camera Transform` vacío para que use `MainCamera`.
4. Quita el `Player` fijo de la escena `Gameplay`: Mirror creará una copia por conexión.
   Conserva `Main Camera`; `PlayerMovement` asigna la cámara al jugador local cuando aparece.
5. Crea dos objetos vacíos en `Gameplay`, por ejemplo `SpawnPoint_1` en `X=-2, Y=1, Z=0` y
   `SpawnPoint_2` en `X=2, Y=1, Z=0` si el suelo está en `Y=0`. Añade `NetworkStartPosition`
   a cada uno y déjalos como hermanos en la jerarquía para que el orden sea predecible.
6. Agrega `SteamLobbyNetworkLauncher` a `FrontendUI` de `MainMenu` y asígnale el
   `NetworkManager`. En `PlayGameButton`, reemplaza la acción `LocalGameLauncher.StartLocalGame`
   por `SteamLobbyNetworkLauncher.StartGameFromLobby`.
7. Con dos cuentas y equipos distintos, ambos entran al lobby y marcan Estoy listo. El host
   inicia cuando el botón lo permita; el invitado debe conectarse automáticamente y ambos
   deben poder verse mover.

`NetworkTransform` replica el movimiento del avatar. Las acciones de la simulación incremental
siguen siendo locales hasta que se implemente la sincronización de comandos/estado.

## Próximos pasos

1. Revalidar que el avatar de Steam se vea derecho en la tarjeta del lobby.
2. Confirmar con dos ejecutables los estados de listo y el inicio automático del invitado.
3. Sincronizar los comandos/estado de la simulación incremental sobre Mirror.
4. Definir expulsión de juego y rechazo de reconexión durante una sesión.
5. Diseñar el código de sala. El ID que se muestra ahora es solo diagnóstico.
6. Replicar el resto del límite de ocho jugadores.

Ver la bitácora general en `BITACORA.md`.
