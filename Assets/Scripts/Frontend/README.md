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

1. Un jugador **host** crea el lobby.
2. Invita amigos con **Steam Overlay** (`InviteFriends`).
3. En Gameplay, el host es el servidor Mirror y valida las acciones de los clientes.
4. Cap: `SessionConfig.MaxPlayers = 8`.

### Dependencias de red configuradas

1. **Mirror**:
   `https://github.com/MirrorNetworking/Mirror.git?path=/Assets/Mirror`
2. **FizzySteamworks** transporta Mirror sobre Steam.
3. Steamworks.NET `2025.165.0` está agregado en `Packages/manifest.json`.
4. App ID configurado para desarrollo: `480`; usar el App ID real de Amazorra para publicar.

La conexión Steam/Mirror y el movimiento de los jugadores ya funcionan. El backend
`GameSimulation` todavía usa `LocalLoopbackBridge`; no es la fuente de estado de los
componentes Mirror de la escena Gameplay.

### Prototipo de robot, basura, estaciones y tienda

- El jugador aparece con `PlayerRobotNetworkBehaviour`: 8 partes, batería, chatarra y créditos.
  Piernas cambian la velocidad, inventario la capacidad, brazos la excavación/recolección,
  pecho la batería, cabeza el oxígeno, refinador el reciclaje portátil (`F`) y el cinturón
  las semillas (`Q` planta).
- `PlayerTrashInventoryNetworkBehaviour` mantiene basura, semillas y materiales por jugador.
  Las stats salen de las partes equipadas.
- `SoilAreaTrashSpawner` genera lotes aleatorios de chatarra. Unas pilas nacen enterradas y
  otras quedan a la vista. `TrashSpawnSettings` y `ScrapDefinition` se editan en Unity.
- `RefineryNetworkBehaviour` sigue refinando en estación. El refinador portátil convierte
  basura del inventario en chatarra.
- Estaciones en Gameplay, cerca de la tienda:
  - `Workshop`: construir/cambiar partes del jugador o del último robot ayudante, y crear ayudantes.
  - `Shop` y `Farmer`: comprar partes, desbloquear objetos, vender chatarra y comprar semillas.
  - `RechargeStation`: recargar batería.
  - `UpgradeStation`: subir de tier la parte seleccionada.
- `E` abre el menú de estación. `1-8` elige ranura. En el taller: `C` construye, `F` equipa,
  `H` alterna tu robot / ayudante, `R` crea limpiador, `Y` crea plantador.
- Prefabs: `Assets/Prefabs/Stations`, `Assets/Prefabs/Robots/HelperRobot`,
  `Assets/Prefabs/Trees/PlantedTree`, `Assets/Prefabs/Environment`. `HelperRobot` y
  `PlantedTree` están en Spawnable Prefabs del NetworkManager. `GameplayPrefabRegistry`
  los asigna en Gameplay.
- El menú **Amazorra → Generar contenido y conexiones** reaplica estas referencias sin borrar
  assets ya creados.
- El host valida las interacciones y modifica el inventario/saldo. Estos valores Mirror
  todavía no se guardan en disco: el autosave de `GameBackendHost` pertenece a la
  simulación local separada.

### Responsabilidades

| Front | Back |
| --- | --- |
| Mapa, biomas visuales, árboles | Oxígeno, unlock bioma, plantado |
| UI tienda / inventario | Costos, scrap, seeds, tools |
| Botones lobby / invites | Cap 8, autoridad host, comandos |
| Formato de números | Doubles crudos |

No dependas de clases internas salvo definiciones SO del catálogo.

## Navegación de pantallas

La escena `MainMenu` usa una única vista de sala compartida por host y clientes. No se crea una pantalla distinta para quienes se unen.

### Jerarquía de paneles

En `Canvas`, organiza las pantallas así:

```text
Canvas
  MainMenuPanel
  LobbyPanel
    Header (navegador de salas)
    HostPanel (sala compartida)
```

En la escena actual, `Header` cumple el papel de navegador de salas. Se puede renombrar a `RoomBrowserPanel` para que su función sea más clara.

La escena actual organiza los controles así:

- `MainMenuPanel`: `MainMenuTitle`, `Buttons`, `NewGameButton` y `ExitButton`.
- `LobbyPanel/Header`: `LobbyTitle`, `RefreshLobbyButton`, `AvaibleRoomSelection/RoomScrollView`, `JoinByCodeSection/RoomCodeInput`, `ConnectToHostButton` y `HostLobbyButton`.
- `LobbyPanel/HostPanel`: controles de la sala compartida, lista de jugadores y `PlayerChatScroll/ChatMessageInput`.

### Componentes de navegación

Crea un GameObject vacío llamado `FrontendUI` en la raíz de la escena y agrega:

- `PanelNavigator`: solo cambia qué panel está visible. Asigna en el Inspector:
  - `Main Menu Panel` → `MainMenuPanel`
  - `Lobby Panel` → `LobbyPanel`
  - `Room Browser Panel` → `Header` (o `RoomBrowserPanel` si lo renombras)
  - `Host Panel` → `HostPanel`
- `ApplicationExit`: solo cierra la aplicación. En el Editor detiene Play Mode; en una build cierra el juego.

`PanelNavigator` muestra el menú principal al iniciar. Los botones se conectan desde `Button > On Click()` en el Inspector:

| Botón | Objeto destino y método | Resultado actual |
| --- | --- | --- |
| `NewGameButton` | `FrontendUI` → `PanelNavigator.ShowLobbyBrowser` | Abre el navegador de salas |
| `HostLobbyButton` | `FrontendUI` → `PanelNavigator.ShowHostRoom` | Muestra la sala compartida, sin crear una conexión real |
| `ConnectToHostButton` | `FrontendUI` → `PanelNavigator.ShowHostRoom` | Muestra la misma sala, sin conectarse realmente |
| `QuitLobbyButton` | `FrontendUI` → `PanelNavigator.ShowLobbyBrowser` | Vuelve al navegador |
| `BackToMainMenuButton` (crear dentro de `LobbyPanel`) | `FrontendUI` → `PanelNavigator.ShowMainMenu` | Vuelve al menú principal sin abandonar el lobby Steam |
| `ContinueGameButton` (opcional, crear en `MainMenuPanel`) | `FrontendUI` → `LocalGameLauncher.StartLocalGame` | Regresa a Gameplay conservando la sesión local/Steam |
| `ExitButton` | `FrontendUI` → `ApplicationExit.QuitApplication` | Sale del juego o detiene Play Mode |
| `HostLobbyButton` | `FrontendUI` → `SteamLobbyPanelController.CreateLobby` | Solicita crear un lobby Steam; conservar también `PanelNavigator.ShowHostRoom` |
| `CopyCodeButton` | `FrontendUI` → `SteamLobbyPanelController.CopyLobbyId` | Copia el ID largo de Steam para diagnóstico; aún no es un código corto |
| `InvitePlayersButton` (si se agrega) | `FrontendUI` → `SteamLobbyPanelController.OpenInviteDialog` | Solicita abrir el Overlay de invitaciones de Steam |
| `QuitLobbyButton` | `FrontendUI` → `SteamLobbyPanelController.LeaveLobby` | Abandona el lobby Steam; conectar también la navegación que corresponda |

Para asignar un método: selecciona el botón, busca `On Click()` en el Inspector, pulsa `+`, arrastra `FrontendUI` al campo del objeto y elige el componente y método de la tabla. No conectes acciones de juego a Mirror todavía; la creación/invitación del lobby Steam se configura abajo.

`BackToLobbyButton` está dentro de `Header`, que es el navegador de salas. Déjalo sin asignar hasta decidir si debe volver al menú principal o si se moverá a `HostPanel` como botón para abandonar la sala.

Unity crea archivos `.meta` para los scripts y carpetas al importarlos. Consérvalos junto con los archivos originales cuando se preparen cambios para Git.

### Responsabilidades futuras

Cada componente debe tener un propósito acotado:

- `PanelNavigator`: mostrar u ocultar pantallas; no conoce la red ni modifica el progreso.
- `ApplicationExit`: cerrar el juego; no controla pantallas ni sesiones.
- `LobbySessionController` (futuro): crear o abandonar una sesión y reaccionar a cambios de lobby.
- Lista de salas y chat (futuro): cada uno gestionará su propia presentación y datos.

`PanelNavigator` solo controla la navegación visual. La creación del lobby Steam se maneja por el servicio separado descrito abajo. Aún no están implementados la búsqueda de salas, la unión por código ni el chat. Además, `IGameApi.CreateLobby()` reinicia el estado del mundo; no lo conectes al botón de host.

El botón `BackToMainMenuButton` debe ser hijo directo de `LobbyPanel` (no de `Header` ni
`HostPanel`) para que aparezca tanto en el navegador como en la sala host. `ShowMainMenu`
solo cambia paneles: no abandona el lobby Steam. Para salir del juego se usa `ExitButton`;
para volver a Gameplay desde el menú principal puedes agregar un botón `ContinueGameButton`
a `MainMenuPanel` y conectarlo a `LocalGameLauncher.StartLocalGame`.

### Lista de miembros de la sala Steam

El servicio Steam proporciona los miembros reales de la sala, sus nombres de Steam,
identifica al propietario como `Host` y carga sus avatares de Steam. Al aceptar una
invitación, la aplicación solicita unirse al lobby; también reconoce el argumento
`+connect_lobby <Lobby ID>` cuando Steam inicia el ejecutable desde una invitación.
El lobby Steam no sincroniza el movimiento ni el estado de la partida.

Configura la presentación manualmente en la escena `MainMenu`:

1. Dentro de `HostPanel`, crea un `Scroll View` llamado `LobbyMembersScrollView`. En su
   `Viewport/Content`, añade `Grid Layout Group`: `Constraint` = `Fixed Column Count`,
   `Constraint Count` = `2`, `Start Axis` = `Horizontal` y `Start Corner` = `Upper Left`.
   Así los espacios se llenan en dos columnas y las filas crecen hacia abajo.
2. En `Content`, ajusta `Cell Size` y `Spacing` al espacio de HostPanel. Añade
   `Content Size Fitter` con `Vertical Fit` = `Preferred Size` para permitir el scroll
   vertical si se llenan las ocho plazas. No añadas un `Vertical Layout Group` al mismo
   objeto que ya tiene `Grid Layout Group`.
3. Crea un objeto UI para una tarjeta de jugador con una imagen de avatar y dos textos TMP:
   uno para el nombre y otro para el rol. Añade `LobbyPlayerCardView` al objeto raíz y
   asigna `Avatar Image`, `Player Name Text`, `Role Text` y, opcionalmente, un avatar
   genérico como `Placeholder Avatar`.
4. Convierte la tarjeta en prefab arrastrándola desde Hierarchy a una carpeta del Project
   (por ejemplo `Assets/Prefabs/UI`). Puedes borrar la instancia de prueba de la escena
   después de crear el prefab.
5. Añade un texto TMP llamado `LobbyMembersEmptyText` como hijo de `HostPanel`, pero fuera
   de `LobbyMembersScrollView/Viewport/Content` (por ejemplo, encima del Scroll View).
   Este es un mensaje general que aparece solo cuando aún no hay un lobby; **no** es una
   tarjeta/asiento y no debe ocupar una celda de la cuadrícula.
6. Agrega `SteamLobbyRosterController` a `FrontendUI`. Asigna `Content` de ese Scroll View
   a `Member Container`, el prefab a `Member Card Prefab` y el texto de estado a
   `Empty State Text`.
7. Al crear un lobby, el controlador crea siempre ocho tarjetas dentro de `Content`:
   cada miembro ocupa una tarjeta y las restantes muestran `Espacio disponible` / `Plaza
   libre`. Con dos columnas, se ven cuatro filas. Si el panel solo alcanza para algunas
   filas, usa el scroll vertical para ver las demás.
8. Prueba creando un lobby con Steam; tu propia tarjeta debe aparecer con la etiqueta
   `Host`. Para ver `Invitado`, otra cuenta debe aceptar la invitación y unirse a la misma
   sala. Steam Overlay y el lobby no replican todavía el gameplay.

### Prueba inicial de lobby Steam

1. Instala el paquete fijado `Steamworks.NET 2025.165.0` desde `Packages/manifest.json` y espera a que Unity termine de importarlo.
2. Agrega `SteamworksRuntime` al mismo objeto que `GameBackendHost`; ese objeto se conserva al cambiar de escena.
3. Agrega `SteamLobbyPanelController` a `FrontendUI` y asigna un texto TMP llamado `SteamLobbyStatusText`, ubicado dentro de `HostPanel`.
4. En `HostLobbyButton`, conserva `PanelNavigator.ShowHostRoom` y agrega `SteamLobbyPanelController.CreateLobby`.
5. Si creas `InvitePlayersButton` en `HostPanel`, conecta su `On Click()` a `SteamLobbyPanelController.OpenInviteDialog`.
6. Conecta `CopyCodeButton` a `SteamLobbyPanelController.CopyLobbyId`. El valor actual es un Steam Lobby ID largo, no un código corto.
7. Para la prueba local sin red, `PlayGameButton` puede usar `LocalGameLauncher.StartLocalGame`.
   Para partidas con Steam/Mirror, sigue los pasos de `../Backend/Network/README.md` y
   conecta ese botón a `SteamLobbyNetworkLauncher.StartGameFromLobby`.
8. Con Steam abierto y una cuenta con acceso al App ID de prueba, pulsa Host y revisa el estado/ID en `SteamLobbyStatusText` y los mensajes `[Amazorra][Steam]` en Console.

La sala se crea como FriendsOnly con máximo ocho miembros. Con Mirror y FizzySteamworks
configurados, la conexión entre dos ejecutables de Steam ya fue probada. El flujo para que cada
miembro se marque listo, el host inicie cuando todos lo estén y los invitados se conecten
automáticamente está implementado, pero falta validarlo en Unity. Esta primera integración
replica los avatares y su movimiento; la simulación incremental sigue usando el puente local y
no comparte recursos ni árboles.

Durante la prueba, el retrato de Steam aparecía volteado en la tarjeta del lobby. Se corrigió
la orientación vertical al convertir los píxeles del avatar; falta confirmar visualmente esta
corrección en Unity.

## Primera prueba jugable local

La primera versión jugable valida movimiento, cámara y rendimiento en una sola instancia. No representa conexiones online ni el límite de ocho jugadores; esos datos solo se mostrarán cuando exista una capa de red real.

### Scripts y responsabilidades

- `UI/LocalGameLauncher.cs`: carga la escena jugable desde el botón; no mueve al jugador ni administra sesiones.
- `Gameplay/UI/GameplayPauseMenuController.cs`: abre/cierra el menú de pausa con `Esc`, pausa el tiempo local y vuelve a `MainMenu` mostrando directamente la sala de host.
- `Gameplay/Player/PlayerMovement.cs`: lee WASD y mueve únicamente el `CharacterController` asignado al mismo objeto.
- `Gameplay/Player/ThirdPersonCameraController.cs`: coloca la cámara en primera persona y orienta la vista con el ratón.
- `Gameplay/UI/GameplayDebugOverlay.cs`: alterna el panel, calcula FPS y muestra el estado honesto de esta prueba local.

Scripts de Gameplay:

```text
Gameplay/
  Player/     movimiento, cámara, robot e inventario
  Stations/   taller, tienda, recarga, mejoras y menú
  World/      chatarra, suelo, refinadora, árboles e interactuables
  Robots/     robots ayudantes
  UI/         aviso, pausa, depuración y registro de prefabs
```

### Preparar la escena de prueba

1. Crea y guarda `Assets/Scenes/Gameplay.unity`.
2. Añade un `Plane` llamado `Ground`. El Plane incluye un collider que sirve como suelo.
3. Añade una `Capsule` llamada `Player` y sitúala en `Y = 1`. Quita su `CapsuleCollider` y agrega `CharacterController` y `PlayerMovement`; evita tener ambos colliders en la cápsula.
4. Añade `Main Camera` y agrega `ThirdPersonCameraController`. Al iniciar la partida, el jugador local se asigna automáticamente como objetivo; el ratón controla la vista en primera persona.
5. En `PlayerMovement`, deja `Camera Transform` vacío para que use `Main Camera`. WASD moverá al jugador en relación con la dirección horizontal de la cámara.
6. Crea un Canvas `GameplayUI` y dentro un objeto `DebugPanel`. Añade tres textos TMP dentro del panel para FPS, red y jugadores.
7. Añade `GameplayDebugOverlay` a `GameplayUI`. Asigna `DebugPanel` y los tres textos a sus campos correspondientes. El panel se inicia oculto; `F3` lo muestra u oculta.
8. Crea un botón `DebugToggleButton` fuera de `DebugPanel` para que siga visible cuando el panel esté oculto. En su `On Click()`, arrastra `GameplayUI` y selecciona `GameplayDebugOverlay.TogglePanel`.
9. En el Build Profile actual, incluye las escenas `MainMenu` y `Gameplay`.
10. Agrega `LocalGameLauncher` al objeto `FrontendUI` de `MainMenu`. Asigna el campo `Gameplay Scene Name` a `Gameplay` y conecta `PlayGameButton` a `LocalGameLauncher.StartLocalGame`.
11. Crea un panel de pausa dentro de `GameplayUI` y déjalo inactivo al iniciar. Añade `GameplayPauseMenuController` a `GameplayUI` y asigna ese panel a `Pause Menu Panel`; deja `Main Menu Scene Name` como `MainMenu`.
12. Dentro del panel, crea un botón `ResumeButton` y conecta `On Click()` a `GameplayUI > GameplayPauseMenuController.ResumeGame`.
13. Crea un botón `ReturnToLobbyButton` y conecta `On Click()` a `GameplayUI > GameplayPauseMenuController.ReturnToLobby`. Al cargar `MainMenu`, se abrirá `HostPanel`; el objeto `GameHostManager` persiste y conserva el lobby Steam.

El panel de depuración muestra el estado Steam/Mirror, la cantidad de jugadores visibles y
aclara que la economía todavía no se sincroniza. La cámara requiere mantener botón derecho y
girar el mouse.

Al abrir el menú con `Esc`, el controlador detiene el tiempo local para que el jugador no
siga moviéndose mientras navega por el panel. Esta pausa no debe tratarse como una pausa de
red: al integrar multijugador, habrá que definir cómo solicitar una pausa sin detener el
mundo compartido de los demás jugadores.

### Límite actual del multijugador

El lobby de Steam y la conexión Mirror ya se probaron con dos ejecutables. Mirror replica los
avatares y su movimiento; la economía, las acciones de limpieza, las plantas y el progreso del
mundo todavía no se sincronizan. El retrato de Steam del roster recibió una corrección de
orientación que aún requiere comprobación visual en Unity.

### Ejecutable Windows para probar el Overlay

1. En Unity, abre **File > Build Profiles**, selecciona **Windows** y confirma que `MainMenu` y `Gameplay` estén incluidos, con `MainMenu` primero.
2. Pulsa **Build** y guarda el ejecutable en una carpeta fuera del repositorio para no añadir archivos generados a Git.
3. Para la prueba local con App ID `480`, copia `steam_appid.txt` junto al `.exe` (solo desarrollo), deja Steam abierto e inicia el ejecutable.
4. Crea el lobby, entra a Gameplay y pulsa `Shift+Tab`. En Steam Overlay abre Friends y prueba la opción de invitar al juego.

El Overlay solo puede invitar a la sala Steam; no implica que exista sincronización de movimiento. Para abrir directamente el diálogo de invitaciones, la UI debe llamar a `SteamLobbyPanelController.OpenInviteDialog`.
