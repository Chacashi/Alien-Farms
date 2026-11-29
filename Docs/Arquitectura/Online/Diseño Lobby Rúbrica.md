---
tipo: diseño
tarea: Lobby rúbrica
estado: propuesta
fecha: 2026-11-28
---

# Diseño: Sala/Lobby para la rúbrica del curso

Base `8f499be`. Leer con [[Diseño 2.2 Sala online]], [[Diseño 2.7 Gracia, reconexión, espectador]], [[Diseño Perfil y Nickname]], [[Diseño S14 Voz y Amigos]]. Capas sin cambios: Menu/UI solo hablan con canales SO (`Scripts/Data/`); Networking escribe en ellos. Sin `GameEvents` nuevos. APIs de Sessions 2.4.1 comprobadas por reflexión salvo lo marcado **[verificar]**.

## 1. Estado actual frente a la rúbrica
| Requisito | Estado | Evidencia |
|---|---|---|
| Ver lobbies y unirse | **No existe** | Sesiones privadas: `RelaySessionConnection.cs:930` (`IsPrivate = true`). Solo código: `RelaySessionConnection.cs:663`, `OnlineSessionChannel.cs:146`. Sin `QuerySessionsAsync`/`JoinSessionByIdAsync`. `OnlineScreen` sin Browse |
| Crear y abandonar | **Existe** | Crear `OnlineSessionService.cs:272` → `RelaySessionConnection.cs:667`; salir `OnlineSessionService.cs:316`, host borra (`RelaySessionConnection.cs:490-497`). Faltan nombre, visibilidad y cupo (`BuildCreateOptions` :924-937) |
| Jugadores con nombre y avatar | **Existe** | `displayName`/`avatarId` Member (`RelaySessionConnection.cs:950-957`), lectura `OnlineSessionService.cs:938-981`, `OnlineMenuController.cs:817-835`, `OnlineSeatView.cs:68-91` |
| Kick del host | **No existe** | Solo quitas por gracia/rechazo (`RelaySessionConnection.cs:305-322`, `ReconnectGraceCoordinator.cs:283`, `ConnectionApprovalHandler.cs:368-374`). `SessionSdkWorkarounds` "Kick" es el evento del SDK |
| Ready | **Implícito** | Elegir personaje = listo y bloquea (`LobbyRules.cs:51-55`); `CanStart` exige personaje a los 2 (`LobbyRules.cs:102-132`) |
| Config host (cupo, mapa, modo) | **No existe** | `SessionCapacity = 2` (`NetworkSettings.cs:13,116`); `MatchManager._settings` serializado (`MatchManager.cs:27,103,300`); `MatchSettings_Quick` sin uso; `ObstacleField._settings` serializado (:25, tirada en `Awake` :62-90); `GameMode` solo Local/Online |
| Chat | No existe | Aparte (§6.5) |
| Relay + NGO | **Existe** | `RelaySessionConnection.cs:935`, `ConnectionApprovalHandler.cs:228-270` |

Restricciones: la duración del cliente sale de su `MatchManager.Settings` (`NetworkMatchState.cs:96,365`); el layout de obstáculos lo tira el host y el cliente aplica por índices de la tabla de variantes; Prototype tiene 14 `ObstacleSlot`, `ObstacleLayoutState.Capacity` 31.

## 2. Decisiones de producto
1. **Cupo.** **Decisión del usuario (2026-11-28): opción A.** **Opción A:** «Jugadores máximos» se elige al crear (no hay setter de `MaxPlayers` en `IHostSession`), va a `SessionOptions.MaxPlayers`, rango `[2 .. NetworkSettings.SessionCapacity]` = hoy solo 2 (1v1). Se respeta con `session_full` (Lobby) y `room_full` (aprobación NGO). **Opción B (plan B):** 2 jugadores + 0..2 espectadores recuperando el espectador retirado el 2026-11-24 (commits `02a0e4a…7e17e8d`); coste alto, toca protocolo.
2. **Mapa** (una escena, 2 layouts de obstáculos, sin arte): **Granja** `farm` = `ObstacleLayoutSettings_Default` (4–8); **Chatarrería** `junkyard` = `ObstacleLayoutSettings_Junkyard` nuevo (10–14, `_minSpacing` 4.5), **misma tabla de variantes en el mismo orden** (R7). Animales sin cambios.
3. **Modo:** **Clásico** `classic` = `MatchSettings_Default` (5:00, bombas); **Relámpago** `blitz` = `MatchSettings_Blitz` nuevo (2:00, bombas); opcional **Pacífico** `calm` (5:00, `BombsEnabled = false`). Equipo: fuera de alcance (1v1).
4. **Ready explícito:** elegir personaje ya no bloquea; **Listo** exige personaje y lo bloquea; el host no marca Listo (su Listo es Empezar) pero necesita personaje; cambiar mapa/modo resetea el Listo de los no-host.
5. **Listado:** sala **Pública** (por defecto) o **Privada** (código/invitación). No usar `IsLocked` (rompería el rejoin 2.7 [verificar]); se usa propiedad `state` + filtro.

## 3. Explorador de lobbies
### 3.1 Propiedades públicas del host
| Clave (`SessionListingKeys`) | Índice | Valor |
|---|---|---|
| (nativo) `Name` | — | Nombre de sala saneado (≤32 [verificar máx.]) |
| `proto` | `PropertyIndex.String1` | `NetworkSettings.ProtocolVersion` invariante ("6") |
| `map` | `String2` | `farm`/`junkyard` |
| `mode` | `String3` | `classic`/`blitz` |
| `state` | `String4` | `open` en sala; `playing` desde `Starting` |
| `host` | — | Nickname del host |
| (nativos) `MaxPlayers`, `AvailableSlots` | — | «1/2» |
Se publican al crear (`SessionOptions.Name`, `IsPrivate = !IsPublic`, `MaxPlayers`, `SessionProperties`) y se actualizan con `AsHost().SetProperty` + `SavePropertiesAsync()`, **debounce 1 s**, una petición en vuelo.

### 3.2 Consulta
```csharp
Task<QuerySessionsResults> IMultiplayerService.QuerySessionsAsync(QuerySessionsOptions options, CancellationToken ct);
// QuerySessionsOptions { Count; Skip; ContinuationToken; List<FilterOption> FilterOptions; List<SortOption> SortOptions; }
// QuerySessionsResults { IList<ISessionInfo> Sessions; string ContinuationToken; }
// ISessionInfo { Id, Name, MaxPlayers, AvailableSlots, IsLocked, HasPassword, HostId, Created, LastUpdated, Properties, Upid }
// FilterField: AvailableSlots, MaxPlayers, Name, IsLocked, HasPassword, Created, LastUpdated, StringIndex1..5, NumberIndex1..5
// FilterOperation: Equal, NotEqual, Greater, GreaterOrEqual, Less, LessOrEqual, Contains
Task<ISession> IMultiplayerService.JoinSessionByIdAsync(string sessionId, JoinSessionOptions options, CancellationToken ct);
```
**[verificar]** ctors de `FilterOption`, `SortOption`, `SessionProperty(value, visibility, PropertyIndex)` y que las privadas no salen.
- Filtros (`LobbyListingRules.BuildFilters`): `AvailableSlots > 0`, `StringIndex1 == proto`, `StringIndex4 == "open"`, opcionales `StringIndex2/3 == id`.
- Orden `Created` desc. Paginación `Count = 6`, `Skip = page * 6`; «Siguiente» si llegaron 6 o hay token.
- `TryCreateListing` (puro): descarta proto distinto y `state != open`; id desconocido → «?» pero unible; marca `IsKickedHere`.

### 3.3 Refresco (`LobbyQueryThrottle`, puro)
Una consulta en vuelo; manual con enfriamiento 2 s («Actualizar (n s)»); automático cada 6 s solo en Browse; rate limited → backoff ×2 hasta 30 s; aplazar si `IsChangingAccount` o no Ready.

### 3.4 Unirse por id
`OnlineSessionChannel.RequestJoinById(id)` (valida `[A-Za-z0-9-]` ≤64; rechaza si expulsado) → `JoinByIdRequested` → `OnlineSessionService.HandleJoinByIdRequested` → `RelaySessionConnection.JoinByIdAsync`. `StartCoreAsync` recibe `in SessionTarget` (`Create/Code/Id`). Reclamo por id ante `already_in_session`: si `GetJoinedSessionIdsAsync()[0] == targetId` reconecta; si no, sale y reintenta una vez. `session_full`/`session_not_found` → banner + refresco (respetando throttle).

## 4. Kick
API `IHostSession.RemovePlayerAsync(playerId)` (ya envuelto en `OnlineSessionService.TryRemovePlayerAsync` :478-488).
**Host** (`NetworkLobbyKick`, NetworkBehaviour del prefab `LobbyState`, solo servidor): `OnlineLobbyChannel.RequestKick(PlayerId)` (solo host, `Phase == Open`, no el local) → `KickRules.Evaluate` → `approval.BanForSession(ugsId)` (HashSet limpiado en `HandleServerStarted`) → `approval.NotifyLeaving(clientId)` (asiento Left, sin gracia) → `LeaveNoticeMessenger.SendKickNotice` (`AF.Kicked`) → tras 0,5 s `DisconnectClient(clientId, DisconnectReasons.Kicked)` → en su disconnect `TryRemovePlayerAsync(ugsId)`.
**Expulsado:** `KickedNoticeReceived = true`; `DisconnectReasons.Resolve(reason, hostLeaving, kickNotice)` → `kicked` → `online.error.kicked`; sin rejoin; `HandleSessionRemoved` separa `Deleted` → `host_left` y `RemovedFromSession` → `kicked` si hubo aviso o el host sigue (`KickRules.RemovalKey`) [verificar en MPPM]. Vuelve al Hub con banner, `MarkKickedFrom(sessionId)`.
**No reentrar:** `ApprovalRules.Evaluate(..., isBanned)` rechaza con `Kicked` antes de mirar asientos; `SeatGraceRules.ShouldRemoveRejectedMember` incluye `kicked`; en el explorador la fila sale «Expulsado» no pulsable. Dura la sala.

## 5. Ready
Vive en NGO (`LobbySlotEntry._isReady`), autoritativo. `ProtocolVersion` 5 → 6.
`LobbyRules.EvaluateReady(entries, count, sender, ready, isOpen, hostClientId)` → `Accepted/Unchanged/RejectedNotSeated/RejectedClosed` + nuevos al final `RejectedNoCharacter`, `RejectedHost` (y `RejectedNotReady`). Personaje sin Ready → `Accepted`; con Ready → `RejectedLocked`; soltar (−1) quita el Ready. `CanStart(entries, count, requiredSeats, hostClientId)`: lleno, personajes distintos, no-host Ready. `Reconcile` conserva Ready solo con el mismo ClientId. `ResetReady` devuelve cuántos cambió.
Red: `[Rpc(SendTo.Server, InvokePermission = Everyone)] SetReadyRpc(bool, RpcParams)`; rechazos por `RequestRejectedRpc` (renombrar `CharacterRejectedRpc`); `ServerTryStart` usa el nuevo `CanStart` → `online.error.not_ready`. Al aceptar `ConfigRequested`: `ResetReady` + `PushMirror` y luego NV config con `Revision++`; el cliente pone `OnlineLobbyChannel.ReadyResetNotice`.

## 6. Configuración del host
### 6.1 SOs (`AlienFarms.Data`)
| Clase | Campos | Instancias |
|---|---|---|
| `MatchMapDefinition` | `_id` (`[a-z0-9_]` ≤16), `_nameKey`, `_obstacles` (`ObstacleLayoutSettings`) | `ScriptableObjects/Match/Maps/Map_Farm.asset`, `Map_Junkyard.asset` |
| `MatchModeDefinition` | `_id`, `_nameKey`, `_settings` (`MatchSettings`), `_bombsEnabled` | `ScriptableObjects/Match/Modes/Mode_Classic.asset`, `Mode_Blitz.asset` (`Mode_Calm.asset` opc.) |
| `LobbyConfigCatalog` | `_maps[]`, `_modes[]`, `_defaultMap`, `_defaultMode`, `[Min(2)] _minPlayers`. API `MapCount/ModeCount/GetMap/GetMode/IndexOfMap/IndexOfMode/ClampMap/ClampMode/MaxPlayersRange(capacity)`. `OnValidate`: ids únicos y **misma tabla de variantes** | `ScriptableObjects/Match/LobbyConfigCatalog.asset` |
Nuevos: `ScriptableObjects/Obstacles/ObstacleLayoutSettings_Junkyard.asset`, `ScriptableObjects/Match/MatchSettings_Blitz.asset` (120 s).

### 6.2 Flujo
```
Create ──RequestCreate(OnlineRoomOptions{name,isPublic,maxPlayers,map,mode})──▶ OnlineSessionChannel
   OnlineSessionService → RelaySessionConnection.CreateAsync(options) + OnlineLobbyChannel.SetPreferredConfig(map,mode)
Room (host) ──RequestConfig(map,mode)──▶ OnlineLobbyChannel ──▶ NetworkLobbyState (server)
   valida → ResetReady → NV LobbyConfigState{byte Map, byte Mode, ushort Revision}
   todos: Publish → OnlineLobbyChannel.SetConfig + MatchSession.SetMatchRules(map,mode)
   host: SessionListingPublisher (debounce 1 s) → TryUpdateListingAsync(map,mode,state)
ServerTryStart → MatchSession.SetMatchRules → state="playing" → LoadGameplay
Prototype: MatchRulesBootstrap [DefaultExecutionOrder(-1100)] Awake:
   MatchManager.UseSettings · ObstacleField.UseSettings · BombSpawner.SetSpawningEnabled
   (sin reglas en MatchSession = local/DevPanel → valores serializados)
NetworkMatchState: NV<float> _roundDuration → MatchClock.DisplaySeconds (rejoin desde el hub usa la replicada)
```
Clientes: config solo lectura (`RequestConfig` sin listener → false).
### 6.3 Cupo
`OnlineRoomOptions.MaxPlayers` recortado a `MaxPlayersRange(SessionCapacity)` → `SessionOptions.MaxPlayers`; aprobación usa `min(session.MaxPlayers, seats)`. Sala muestra `online.room.capacity`.
### 6.4 Modo local sin cambios (`MatchSession.Clear()` borra reglas).
### 6.5 Chat (hueco)
`ChatRoot` inactivo en la columna derecha de la sala (`_chatRoot` en `OnlinePanelView`, `online.room.chat_placeholder`, `INP_Chat` y `ChatLog` reservados), fuera de la navegación. Futuro: `ChatChannel` SO + `ChatPanelController` con su propio foco; transporte Vivox texto [verificar `SendChannelTextMessageAsync` 16.13] o RPC de `NetworkLobbyState`/`NetworkMatchState`.

## 7. Clases
### 7.1 Runtime nuevas
`Core/OnlineRoomOptions` (`RoomName, IsPublic, MaxPlayers, MapIndex, ModeIndex`, `Default(name)`), `Core/OnlineLobbyConfig` (`MapIndex, ModeIndex, Revision`), `Core/OnlineLobbyListing` (`SessionId, Name, HostName, MapIndex, ModeIndex, PlayerCount, MaxPlayers, IsKickedHere`, `IsJoinable`), `Core/LobbyBrowserStatus` (`Idle, Loading, Loaded, Failed`), `Core/OnlineLobbySeat` + `IsReady`.
`Data/MatchMapDefinition`, `MatchModeDefinition`, `LobbyConfigCatalog`, `LobbyBrowserChannel` (estado `Status, GetListing, ListingCount, PageIndex, HasNextPage, LastErrorKey, NextManualAt, IsBrowsing, MapFilter, ModeFilter`; pedidos `SetBrowsing, RequestRefresh, RequestPage, SetFilters`; eventos `Changed, RefreshRequested`; escritura `SetLoading, SetResults, SetFailed, SetThrottle`).
`Match/MatchRulesBootstrap`. UI: `LobbyListingRowView`, `LobbyBrowserView`, `RoomConfigView`, `CreateRoomView`, `KickConfirmButton` (dos pasos, 3 s), `StepperSelector.RenderText(string)`.
### 7.2 Networking nuevas (`Session/`)
`SessionTarget`, `SessionListingKeys`, `SessionListingRules`, `LobbyListingRules`, `LobbyQueryThrottle`, `LobbyBrowserService` (NetworkRoot), `SessionListingPublisher` (NetworkRoot, solo host), `NetworkLobbyKick` (prefab `LobbyState`), `KickRules`, `LobbyConfigState` (`INetworkSerializable`).
### 7.3 Cambios
- `RelaySessionConnection`: `CreateAsync(in OnlineRoomOptions, props)`, `JoinByIdAsync`, `StartCoreAsync(in SessionTarget)`, `BuildCreateOptions` con Name/IsPrivate/MaxPlayers/props, `TryUpdateListingAsync`.
- `OnlineSessionService`: `HandleCreateRequested(in options)`, `HandleJoinByIdRequested`, separación `Deleted`/`RemovedFromSession`, publica `RoomName/IsPublic/MaxPlayers`.
- `OnlineSessionChannel`: `RequestCreate(in OnlineRoomOptions)` (el sin parámetros se mantiene), `RequestJoinById`, `RoomName/IsPublic/MaxPlayers/SetRoomInfo`, `MarkKickedFrom/WasKickedFrom`.
- `OnlineLobbyChannel`: `Config, ReadyResetNotice, PreferredConfig`, `RequestReady/RequestKick/RequestConfig/SetPreferredConfig/SetConfig`, eventos.
- `LobbySlotEntry` + `_isReady`; `LobbyRequestResult` nuevos al final; `LobbyRules` §5; `NetworkLobbyState` (RPC, NV config, `_catalog`, `_matchSession`, `PreferredConfig`).
- `DisconnectReasons.Kicked` + `Resolve`; mapper `kicked`; `OnlineSessionErrorKeys.Kicked/NotReady`; `LeaveNoticeMessenger.SendKickNotice/KickedNoticeReceived`; `NetworkRootLifetime` pasa `kickNotice`; `ApprovalRules` + `isBanned`; `ConnectionApprovalHandler.BanForSession/IsBanned`; `SeatGraceRules` incluye `kicked`.
- `MatchSession.SetMatchRules/TryGetMatchRules`; `MatchManager.UseSettings`; `ObstacleField.UseSettings`; `BombSpawner.SetSpawningEnabled`; `NetworkMatchState._roundDuration`; `NetworkSettings` protocolo 6.
- Menú: `OnlineScreen` + `Browse=5, Create=6`; `OnlineMenuRules` (`OnlineHubIntent`, `HintKey`, `CanKick`, `ReadyButtonVisible`, `RoomFocusTarget`); `OnlineMenuController` (OpenBrowse/OpenCreate/ConfirmCreate/ToggleReady/Kick, Cancel en sala, delega en las vistas); `OnlinePanelView` (`_browseRoot, _createRoot, _chatRoot, _readyButton, _readyLabel, _browser, _roomConfig, _createRoom`, `SetReady`, `RewireRoomNavigation`); `OnlineSeatView` + `_readyBadge`, `_kick`.

## 8. UI
```
Hub: BTN_Browse (nuevo, primero) · BTN_Create (abre Create) · BTN_Join (código) · BTN_Rejoin · BTN_Back
Browse [LobbyBrowserView]: Filters STP_Map/STP_Mode · Row_0..Row_5 (prearmadas) · TXT_Status · BTN_Prev/TXT_Page/BTN_Next · BTN_Refresh, BTN_JoinCode, BTN_Back
Create [CreateRoomView]: INP_RoomName («Sala de {nick}») · STP_Visibility · STP_MaxPlayers · STP_Map · STP_Mode · BTN_CreateConfirm · BTN_Back
Room: TXT_RoomName, TXT_Visibility, TXT_Code, TXT_Capacity · ConfigBlock [RoomConfigView] · Seat_P*: Badge_Ready, BTN_Kick · BTN_Ready (invitado) | BTN_Start (host) · BTN_Leave · ChatRoot (placeholder)
```
Navegación Explicit con mando: Browse filtros → filas (saltando no interactuables) → paginador → pie; foco inicial en la primera fila válida o Actualizar. Sala: cartas → STP_Map/STP_Mode (host) → BTN_Kick → Start/Ready → Leave; `RewireRoomNavigation` solo al cambiar visibilidad. Kick: Submit → «¿Expulsar?» → Submit confirma; Cancel o perder foco resetea.

## 9. Localización (ES / EN)
`online.hub.browse` Buscar salas / Browse rooms · `online.browse.header` Salas disponibles / Available rooms · `online.browse.refresh` Actualizar / Refresh · `online.browse.refresh_wait` Actualizar ({0} s) / Refresh ({0} s) · `online.browse.loading` Buscando salas… / Searching rooms… · `online.browse.empty` No hay salas abiertas. Crea una o actualiza. / No open rooms. Create one or refresh. · `online.browse.page` Página {0} / Page {0} · `online.browse.prev` Anterior / Previous · `online.browse.next` Siguiente / Next · `online.browse.filter_map` Mapa / Map · `online.browse.filter_mode` Modo / Mode · `online.browse.filter_any` Cualquiera / Any · `online.browse.kicked` Expulsado / Kicked · `online.browse.join_code` Unirse con código / Join with code · `online.create.header` Crear sala / Create room · `online.create.name` Nombre de la sala / Room name · `online.create.name_default` Sala de {0} / {0}'s room · `online.create.visibility` Visibilidad / Visibility · `online.create.public` Pública (en la lista) / Public (listed) · `online.create.private` Privada (solo código) / Private (code only) · `online.create.max_players` Jugadores máximos / Max players · `online.create.confirm` Crear / Create · `online.config.map` Mapa / Map · `online.config.mode` Modo / Mode · `online.room.capacity` {0}/{1} jugadores / {0}/{1} players · `online.room.ready` Listo / Ready · `online.room.unready` Cancelar listo / Not ready · `online.room.need_ready` Esperando a que el rival esté listo / Waiting for the rival to be ready · `online.room.ready_reset` El anfitrión cambió la configuración: vuelve a marcar Listo / The host changed the settings: press Ready again · `online.room.kick` Expulsar / Kick · `online.room.kick_confirm` ¿Expulsar? / Kick? · `online.room.chat_placeholder` Chat de sala (próximamente) / Room chat (coming soon) · `online.badge.ready` LISTO / READY · `map.farm.name` Granja / Farm · `map.junkyard.name` Chatarrería / Junkyard · `mode.classic.name` Clásico (5:00) / Classic (5:00) · `mode.blitz.name` Relámpago (2:00) / Blitz (2:00) · `mode.calm.name` Pacífico / Calm · `online.error.kicked` El anfitrión te expulsó de la sala. / The host kicked you from the room. · `online.error.not_ready` Todos deben estar listos para empezar. / Everyone must be ready to start.

## 10. Riesgos
R1 salas públicas exponen el nombre (visibilidad elegible, saneado) · R2 límites de tasa del Lobby (throttle, debounce) · R3 listados viejos (filtros + refresco) · R4 `RemovedFromSession` antes del motivo NGO (aviso `AF.Kicked` + margen + `RemovalKey`, QA MPPM) · R5 protocolo 6 (filtro `proto` + `protocol_mismatch`) · R6 orden de `Awake` de `MatchRulesBootstrap` (-1100) [verificar QA] · R7 tablas de variantes distintas (OnValidate + test) · R8 navegación dinámica · R9 cupo con un valor (§2) · R10 allocations (solo por consulta/cambio) · R11 rejoin 2.7 (sin `IsLocked`) · R12 invitaciones por código siguen · R13 Codex y Unity en serie.

## 11. Tests EditMode (sin `Assert.ThrowsAsync`)
`LobbyRulesTests` ampliado, serialización de `LobbySlotEntry`/`LobbyConfigState`, `ApprovalRulesTests` (baneado), `KickRulesTests`, `DisconnectReasonsTests`, `OnlineSessionErrorMapperTests`, `RejoinOfferRulesTests`, `SeatGraceRulesTests`, `LobbyQueryThrottleTests`, `LobbyListingRulesTests`, `SessionListingRulesTests`, `LobbyConfigCatalogTests`, `MatchSessionTests`, `MatchClockTests`, `OnlineLobbyChannelTests`, `OnlineSessionChannelTests`, `LobbyBrowserChannelTests`, `OnlineMenuRulesTests`.

## 12. Tareas (en serie)
| # | Agente | Contenido |
|---|---|---|
| C1 | codex | Core + Data (catálogo, `LobbyBrowserChannel`, extensiones de canales y `MatchSession`) + localización |
| C2 | codex | Ready + config NGO, protocolo 6 |
| C3 | codex | Kick |
| C4 | codex | Explorador (create con opciones, join por id, listado, publisher, throttle, service) |
| C5 | codex | Reglas en partida (`MatchRulesBootstrap`, `UseSettings`, bombas, duración replicada) |
| C6 | codex | Menú y UI |
| SB1 | scene-builder | Assets (Junkyard, Blitz, Map_*, Mode_*, catálogo, canal), NetworkRoot (+ service, publisher), `LobbyState` (+ kick, refs), Localization Setup |
| SB2 | scene-builder | `UI_OnlinePanel`: Browse, Create, añadidos de sala, ChatRoot, navegación; MainMenu |
| SB3 | scene-builder | Prototype: `MatchRulesBootstrap` cableado |
| CR / QA | review / qa | Gates MPPM: G0 regresión (local, código, invitación, rejoin, host_left) · G1 Ready y config · G2 Kick · G3 Explorador · G4 reglas en partida · G5 mando |
Recortes si falta tiempo: 1) filtros del explorador, 2) refresco automático, 3) nombre editable en Create, 4) modo Pacífico, 5) confirmación de dos pasos del Kick.

## 13. Montaje (lista de C3–C6 para scene-builder)
**Assets (SB1):** `ObstacleLayoutSettings_Junkyard` (10–14, `_minSpacing` 4.5, misma tabla de variantes y orden que Default) · `MatchSettings_Blitz` (120 s) · `Map_Farm`/`Map_Junkyard` (`_id`, `_nameKey`, `_obstacles`) · `Mode_Classic` (300 s, bombas)/`Mode_Blitz` (120 s, bombas) · `LobbyConfigCatalog` (`_maps`, `_modes`, defaults, `_minPlayers` 2) · `LobbyBrowserChannel`.
**LobbyState.prefab:** `NetworkLobbyState._catalog`, `_matchSession` (`MatchSession_Runtime`); añadir `NetworkLobbyKick` (`_lobbyState`, `_anchor`, `_lobbyChannel`).
**NetworkRoot.prefab (persiste entre escenas):** añadir `LobbyBrowserService` (`_browser, _session, _sessionService, _catalog, _settings`) y `SessionListingPublisher` (`_session, _lobby, _connection, _catalog`); `OnlineSessionService._lobbyChannel/_browserChannel`; `RelaySessionConnection._catalog`.
**Prototype (SB3):** `MatchRulesBootstrap` en un GO activo fuera de `_localModeRoot/_onlineModeRoot` (`_session, _catalog, _match, _obstacles, _bombs`); `NetworkMatchState._rulesBootstrap`.
**UI_OnlinePanel (SB2)** — rutas relativas al prefab; `Navigation = Explicit`, flechas de stepper `None`:
- `OnlinePanelView` (raíz): `_hubFirst`→`Panel/Hub/BTN_Browse`; `_browseRoot`→`Panel/Browse`; `_createRoot`→`Panel/Create`; `_browser`, `_createRoom`; en `Panel/Room`: `_roomConfig`→`ConfigBlock`, `_chatRoot`→`ChatRoot` (inactivo: `TXT_ChatPlaceholder`, `INP_Chat`, `ChatLog`), `_roomName`→`TXT_RoomName`, `_visibility`→`TXT_Visibility`, `_capacity`→`TXT_Capacity`, `_readyResetNotice`→`TXT_ReadyReset`, `_readyButton`→`Actions/BTN_Ready`, `_readyLabel`→`Actions/BTN_Ready/Label`.
- `LobbyBrowserView` (`Panel/Browse`): `_channel`, `_catalog`, `_map/_mode`→`Filters/STP_Map|STP_Mode`, `_rows`→`Row_0..Row_5`, `_status`→`TXT_Status`, `_previous`→`BTN_Prev`, `_next`→`BTN_Next`, `_page`→`TXT_Page`, `_refresh`→`BTN_Refresh`, `_refreshLabel`→`BTN_Refresh/Label`, `_joinCode`→`BTN_JoinCode`, `_back`→`BTN_Back`.
- `LobbyListingRowView` (cada `Row_n`): `_button`, `_roomName`→`TXT_RoomName`, `_hostName`→`TXT_HostName`, `_map`→`TXT_Map`, `_mode`→`TXT_Mode`, `_capacity`→`TXT_Capacity`, `_status`→`TXT_Status` (localizado `online.browse.kicked`).
- `CreateRoomView` (`Panel/Create`): `_catalog`, `_roomName`→`INP_RoomName`, `_namePlaceholder`→`INP_RoomName/Text Area/Placeholder`, `_visibility/_maxPlayers/_map/_mode`→`STP_*`, `_confirm`→`BTN_CreateConfirm`, `_back`→`BTN_Back`.
- `RoomConfigView` (`Panel/Room/ConfigBlock`): `_catalog`, `_map`→`STP_Map`, `_mode`→`STP_Mode`.
- `OnlineSeatView` (`Seat_P1/P2`): `_readyBadge`→`Badges/Badge_Ready` (`online.badge.ready`), `_kick`→`BTN_Kick`; `KickConfirmButton` en `BTN_Kick` (`_button`, `_label`→`Label`).
- `StepperSelector` (cada `STP_*`): `_selectable`, `_valueLabel`→`TXT_Value`, `_previous`→`BTN_Prev`, `_next`→`BTN_Next`.
- OnClick → `OnlineMenuController` (`MainMenu/OnlineMenu`): `Hub/BTN_Browse`→`OpenBrowse`, `Hub/BTN_Create`→`OpenCreate`, `Browse/BTN_JoinCode`→`OpenJoin`, `Browse|Create/BTN_Back`→`Back`, `Create/BTN_CreateConfirm`→`ConfirmCreate`, `Room/Actions/BTN_Ready`→`ToggleReady`. `BTN_Browse` primero en el Hub.
- Textos estáticos con `LocalizedText` (tabla `UI`): `online.browse.*`, `online.create.*`, `online.config.map|mode`, `online.hub.browse`, `common.back`, `online.room.ready_reset`.
