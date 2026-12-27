# Bitácora de desarrollo — Forestation Amazorra

## 2026-12-20 — Primera prueba de lobby Steam

### Objetivo acordado

Preparar una primera prueba desde el ejecutable donde un solo jugador pueda inicializar
Steam, crear un lobby, confirmar el resultado desde la UI/Console y luego entrar a la
escena 3D local. No realizar commits hasta que la conexión multijugador se valide en un
ejecutable, según lo acordado por el equipo.

### Cambios de esta etapa

- Añadir Steamworks.NET `2025.165.0` como dependencia UPM fijada.
- Separar el ciclo de vida de Steam (`SteamworksRuntime`) de las operaciones de lobby
  (`SteamLobbyService`).
- Crear lobbies FriendsOnly con límite de ocho y metadata de identificación/build.
- Exponer estado e ID a la UI y registrar inicialización, creación, invitación, salida y fallos
  en Console con el prefijo `[Amazorra][Steam]`.
- Añadir `SteamLobbyPanelController` para mostrar el resultado, copiar el ID diagnóstico y
  solicitar el diálogo de invitaciones.
- Conservar `GameBackendHost` al cargar Gameplay para que la sesión de Steam no se cierre.
- Mantener separado el modo local: si no usa Steam, abrir invitaciones muestra un estado local
  y no simula una notificación real de invitación.

### Estado y límites conocidos

- `steam_appid.txt` contiene `480` como App ID de desarrollo. Steamworks.NET requiere acceso
  de desarrollador Steamworks; App ID `480` no es el App ID de publicación del juego y el
  archivo no debe enviarse en builds publicados.
- Esta etapa verifica solo la API/lobby de Steam. No implementa conexión Mirror, sincronización
  de jugadores, búsqueda/entrada a salas, código corto, roster Steam ni expulsión.
- La notificación de invitación se registra; aceptar una invitación aún no une al jugador.
- El juego continúa usando `LocalLoopbackBridge`.
- No llamar `GameSimulation.CreateLobby()` al crear una sala: reinicia el mundo. Separar lobby
  y comienzo de partida antes de conectar ese método.
- No se ha confirmado compilación o ejecución desde Unity en esta etapa; queda pendiente la
  resolución del paquete, la configuración de los componentes en Inspector y la prueba real.

### Pendientes para la persona que revise el backend

1. Abrir Unity y resolver Steamworks.NET; comprobar errores de compilación y licencia/acceso
   de Steamworks.
2. Agregar `SteamworksRuntime` al GameObject persistente `GameBackendHost`.
3. Agregar `SteamLobbyPanelController` a `FrontendUI`, asignar `SteamLobbyStatusText` y conectar
   Host, copiar ID e invitación según `Assets/Scripts/Frontend/README.md`.
4. Probar `SteamAPI.Init()` y `CreateLobby` con Steam ejecutándose; compartir el resultado
   y los logs de Console antes de avanzar.
5. En una etapa posterior, diseñar join/código, miembros/kick y Mirror + FizzySteamworks.
   El host debe validar conexiones y mantener el máximo de ocho jugadores.

### Prueba de aceptación prevista

- Fallo de inicialización visible en texto y Console, sin declarar una sala creada.
- Creación confirmada por callback de Steam, con Lobby ID y capacidad ocho visibles.
- Overlay de invitaciones solicitado únicamente con lobby activo.
- Cambio a Gameplay sin perder el lobby Steam activo.
- Confirmar expresamente que la conexión de juego sigue local hasta integrar Mirror.

## 2026-12-20 — Estado Steam en HUD y prueba de Overlay

- El HUD de Gameplay consulta el estado de `NetworkSession` y muestra Steam como conectado
  solo si `SteamworksRuntime` se inicializó. Si hay lobby, muestra también su ID.
- El HUD mantiene explícito que la conexión del juego es local y que no hay jugadores remotos.
- `MainMenu` y `Gameplay` ya están en Build Settings. Falta generar y ejecutar un build
  Windows con Steam abierto para probar `Shift+Tab` y el Overlay.
- La guía de Build Profiles y prueba está en `Assets/Scripts/Frontend/README.md`.

## 2026-12-20 — Menú de pausa y regreso al lobby

- Se añadió `GameplayPauseMenuController`: abre el panel con `Esc`, permite reanudar y
  vuelve a la escena `MainMenu` solicitando que se muestre directamente `HostPanel`.
- La pausa detiene el tiempo local y lo restaura al reanudar, salir de Gameplay o regresar
  al lobby. No es una pausa de red; revisar este comportamiento al integrar multijugador.
- Pendiente de configuración manual en Unity: crear panel y botones en `GameplayUI`, asignar
  el panel y conectar `ResumeGame` y `ReturnToLobby` según el README del frontend.

## 2026-12-20 — Navegación del lobby y lista de miembros Steam

- `PanelNavigator.ShowMainMenu` ya existía; se documentó conectarlo a un nuevo botón dentro
  del `LobbyPanel`. La navegación no abandona la sala Steam, por lo que se puede regresar a
  ella o a Gameplay desde el menú principal.
- Se amplió `SteamLobbyService` para reflejar miembros de la sala, dueño/host, nombres Steam
  y avatares recibidos de Steam. Al aceptar una invitación, intenta unirse al lobby y maneja
  el parámetro `+connect_lobby <ID>` usado por Steam al iniciar el ejecutable.
- Se añadieron `LobbyPlayerCardView` y `SteamLobbyRosterController` para separar la tarjeta
  de jugador de la lista/estado vacío.
- Pendiente de Unity: crear el botón de regreso, el prefab visual de tarjeta y asignar el
  Scroll View con Grid Layout de dos columnas, siguiendo `Assets/Scripts/Frontend/README.md`.
- El roster crea ocho tarjetas mientras hay un lobby activo; los asientos sin miembro se
  muestran como `Espacio disponible`. El texto `LobbyMembersEmptyText` es solo un aviso
  general fuera del `Content`, visible cuando todavía no hay lobby.
- Límite: estar en el mismo lobby Steam no sincroniza movimiento ni crea una sesión Mirror.
