---
tipo: diseño
tarea: Chat sala
estado: propuesta
fecha: 2026-11-30
---

# Diseño: Chat de texto de la sala online

Base `0554f07`. Leer con [[Diseño Lobby Rúbrica]] (§6.5 hueco del chat). Capas sin cambios: Menu/UI solo hablan con canales SO (`Scripts/Data/`); Networking escribe en ellos; sin `GameEvents` nuevos. Transporte NGO (decisión del usuario, no Vivox). APIs comprobadas por reflexión en NGO 2.x instalado: `SendTo {Server, ClientsAndHost, Everyone, SpecifiedInParams, …}`, `RpcTarget.Single/Not(…, RpcTargetUse)`, `FixedString128Bytes` (`UTF8MaxLengthInBytes` = 125), `TMP_InputField.shouldActivateOnSelect / restoreOriginalTextOnEscape / richText / isFocused / DeactivateInputField`. **[verificar]** lo marcado.

## 1. Estado actual y huecos
| Pieza | Estado | Evidencia |
|---|---|---|
| Hueco UI | `ChatRoot` existe, forzado inactivo | `OnlinePanelView.cs:45` (`_chatRoot`), `:189` (`SetActive(_chatRoot,false)`), `:730` (OnValidate); prefab `UI_OnlinePanel.prefab:8422` `ChatRoot`, `:5850` `TXT_ChatPlaceholder`, `:9284` `INP_Chat`, `:10541` `ChatLog` |
| Clave placeholder | «Chat de sala (próximamente)» | `LocalizationKeys.cs:94`, `LocalizationSeedData.cs:94` (el seed solo crea entradas **faltantes**: no se puede reutilizar cambiando el valor) |
| Navegación sala | Cadena vertical sin chat | `OnlinePanelView.cs:488-523` (`RewireRoomNavigation`: cartas → mapa/modo → kick → Start/Ready → Leave) |
| Cancel en sala | Suelta Ready/pick o enfoca Leave | `OnlineMenuController.cs:294-313`: un Esc/B al escribir soltaría el personaje |
| Refresco de foco | Mueve el foco en cambios de rol/CanStart | `OnlineMenuController.cs:778-789`: robaría el foco del campo mientras se escribe |
| Patrón de cancelación de texto | Existe | `ProfilePanelView.cs:212-224` (`ConsumeTextCancel` + ventana `_endEditFrame`) |
| Estado de red de sala | `NetworkLobbyState` (NV config, `NetworkList<LobbySlotEntry>`, NV fase) | `NetworkLobbyState.cs:47-49`; RPC moderno `:166`, `:191`; rechazo dirigido `:220` |
| Kick | `NetworkLobbyKick` (ban → aviso → 0,5 s → disconnect) | `NetworkLobbyKick.cs:66-95` |
| Saneo | Nombres: `DisplayNameSanitizer.IsAllowedChar` (quita `<` `>`, control, formato/zero-width) | `DisplayNameSanitizer.cs:204-210`; texto libre `PlayerProfileRules.SanitizeText` (saltos → espacio, recorta) `PlayerProfileRules.cs:43-74`; re-saneo de nombres remotos `NetworkLobbyState.cs:516` |
| Protocolo | Efectivo 7 (`Mathf.Max(asset 5, Minimum 7)`) | `NetworkSettings.cs:15,18-23,116`; asset `NetworkSettings.asset:15` |
| Input UI | WASD navega, Espacio = Submit, Esc = Cancel; `ToggleMic` = M (mapa Player) | `AlienFarmsControls.inputactions:368-414, 502, 535, 264` |
| Chat | **No existe** | — |

## 2. Flujo y autoridad
```
Cliente/host (menú)                       Servidor (host)                              Todos los peers
ChatPanelView ─RequestSend(raw)─▶ LobbyChatChannel
   (ChatTextRules.Clean local; vacío → no envía)
   SendRequested(clean) ─▶ NetworkLobbyChat (peer)
        SendTextRpc(FixedString128Bytes) ──▶ [Rpc(SendTo.Server, InvokePermission=Everyone)]
                                              sender = RpcParams.Receive.SenderClientId
                                              LobbyChatRules.Evaluate:
                                                fase Open · asiento conectado · no baneado
                                                ChatTextRules.Clean (re-saneo) · no vacío
                                                ChatRateRules.TryConsume(seat)
                                              ok  → _history.Add(entry) (si lleno RemoveAt(0))
                                              no  → ChatRejectedRpc(reason) ─▶ solo remitente
                                                                                     _history.OnListChanged(Add)
                                                                                       → LobbyChatChannel.Append(ChatLine)
                                                                                       → ChatPanelView re-render
Frase rápida: RequestPhrase(id) → SendPhraseRpc(byte) → mismo pipeline (id < PhraseCount; sin texto en red)
Sistema: el servidor observa OnlineLobbyChannel (asientos/config) + NetworkLobbyKick.KickAccepted
         → ChatPresenceTracker → _history.Add(entry Kind=Joined/Left/Ready/MapChanged/ModeChanged/Kicked)
Entrar tarde / reconectar: la NetworkList llega completa en el spawn de LobbyState → OnNetworkSpawn: channel.Clear + Append de cada entrada.
```
| Dato | Escribe | Lee | Mecanismo |
|---|---|---|---|
| Texto/frase pedido | Cliente (intención) | Servidor | RPC `SendTo.Server` |
| Validación, saneo, rate limit, sello de hora, secuencia | **Servidor** | — | `LobbyChatRules`, `ChatTextRules`, `ChatRateRules` |
| Historial (20) | **Servidor** | Todos | `NetworkList<LobbyChatEntry>` (permiso de escritura Server por defecto) |
| Mensajes del sistema | **Servidor** | Todos | misma lista (clave + args, nunca texto traducido) |
| Rechazo | Servidor | Remitente | RPC `SpecifiedInParams` + `RpcTarget.Single(sender, Temp)` |
| Localización, hora local, color | Cliente | — | `ChatTextCatalog`, `ChatTimeRules`, `ChatSettings` |

**Por qué NetworkList y no un RPC de snapshot:** NGO sincroniza la lista entera en el spawn (entrar tarde y reconectar salen gratis), un único camino para el reparto (Add delta) y demuestra `NetworkList<T>` con struct `INetworkSerializable + IEquatable` (tema del curso). Coste: tamaño de la sincronización inicial (R1).

## 3. Clases
### 3.1 Reglas puras (`AlienFarms.Core`, `Scripts/Core/`, testeables)
| Clase | Responsabilidad / API |
|---|---|
| `ChatLineKind` (enum byte, solo añadir al final) | `Text=0, Phrase=1, Joined=2, Left=3, Ready=4, MapChanged=5, ModeChanged=6, Kicked=7` |
| `ChatRejectReason` (enum byte) | `None, Empty, TooFast, NotSeated, Closed, Banned, InvalidPhrase` |
| `ChatRejectKeys` | `ToKey(ChatRejectReason)` → `chat.error.too_fast` / `chat.error.unavailable` / null (Empty no muestra nada) |
| `ChatLine` (readonly struct) | `Sequence (uint), Kind, Seat (PlayerId), Arg (int), SenderName, SenderUgsId, Text (string), UnixSeconds (long), IsLocal`; `IsSystem` |
| `ChatTextRules` | Consts `MaxChars = 120`, `MaxBytes = 125` (= `FixedString128Bytes`). `Clean(string raw)` = `PlayerProfileRules.SanitizeText(raw, MaxChars)` + colapsar espacios repetidos + `DisplayNameSanitizer.CutToUtf8(…, MaxBytes)`; nunca null; vacío si solo espacios. `IsSendable(string)` |
| `DisplayNameSanitizer.CutToUtf8(string, int maxBytes)` (**nuevo método público** en clase existente) | Corte plano por bytes sobre code point (reusa `TakeLength`), **sin** la regla del discriminador `#1234` de `Fit` |
| `ChatRateLimits` (readonly struct) | `Burst, RefillSeconds, MinIntervalSeconds` |
| `ChatRateState` (struct) / `ChatRateRules` | Token bucket: `TryConsume(ref ChatRateState, double now, in ChatRateLimits)` → bool; `Reset(ref state)` |
| `ChatHistoryBuffer<T>` | Ring fijo: `ctor(capacity)`, `Count`, `this[int]` (viejo→nuevo), `Add(in T)`, `Clear()`; sin allocs tras ctor |
| `ChatPresenceTracker` | Diff de asientos (máx 2): `Prime(seats, count)` silencioso; `Update(seats, count, Span<ChatPresenceChange> output)` → `Joined/Left/BecameReady` (solo false→true y solo si no hubo reset por config); `MarkKicked(PlayerId)` suprime el próximo `Left` de ese asiento |
| `LobbyChatRules` | `Evaluate(bool isOpen, bool seated, bool banned, ChatLineKind kind, int phraseId, int phraseCount, bool cleanEmpty, bool rateOk)` → `ChatRejectReason` (orden fijo: Closed → NotSeated → Banned → InvalidPhrase/Empty → TooFast) |
| `ChatTimeRules` | `ToLocalHourMinute(long unixSeconds, TimeSpan offset, out int h, out int m)` (el host sella `DateTimeOffset.UtcNow.ToUnixTimeSeconds()`; cada cliente muestra su hora local) |

### 3.2 Datos (`AlienFarms.Data`, `Scripts/Data/`)
**`ChatSettings`** (instancia `Assets/ScriptableObjects/Networking/ChatSettings.asset`):
`[Range(5,20)] _historySize = 20` (tope duro 20, R1) · `[Min(1)] _burst = 3` · `[Range(0.2f,5f)] _refillSeconds = 1.5f` · `[Range(0f,2f)] _minIntervalSeconds = 0.4f` · `[Range(0f,10f)] _readyLineCooldown = 3f` (anti-spam de «X está listo») · `string[] _phraseKeys = {chat.phrase.ready, chat.phrase.wait, chat.phrase.gg, chat.phrase.hello}` (id = índice; ≤ 8) · `Color _systemColor`, `Color[] _seatColors` (P1, P2; igualar a los badges de asiento). API: `HistorySize, Limits, ReadyLineCooldown, PhraseCount, GetPhraseKey(i), GetSeatColor(PlayerId), SystemColor`. `OnValidate`: claves no vacías, 2 colores.

**`LobbyChatChannel`** (instancia `Assets/ScriptableObjects/Networking/LobbyChatChannel.asset`, runtime, mismo patrón de generación que `OnlineLobbyChannel.cs:22,325-343`, `DontUnloadUnusedAsset`):
- Estado: `const MaxLines = 20`, `Count`, `GetLine(int)` (viejo→nuevo, sobre `ChatHistoryBuffer<ChatLine>`), `Revision`, `IsAvailable`, `LastRejectKey`.
- Eventos: `Changed`; lado red: `SendRequested(string clean)`, `PhraseRequested(int id)`.
- Menú: `bool RequestSend(string raw)` (limpia con `ChatTextRules`; vacío o sin listener → false), `bool RequestPhrase(int id)`.
- Red: `Append(in ChatLine)`, `Clear()`, `SetAvailable(bool)`, `SetReject(string)`, `ClearReject()`.
- Limpieza: `Clear()` + `SetAvailable(false)` en spawn/despawn de `NetworkLobbyChat`; reset estático por `SubsystemRegistration`.

### 3.3 Red (`AlienFarms.Networking.Session`, `Scripts/Networking/Session/`)
**`LobbyChatEntry`** (`struct : INetworkSerializable, IEquatable<LobbyChatEntry>`): `uint _sequence; byte _kind; byte _seat; byte _arg; long _unixSeconds; FixedString64Bytes _senderUgsId; FixedString32Bytes _senderName; FixedString128Bytes _text` (vacío en frase/sistema). `NetworkSerialize` campo a campo; `Equals` compara `_sequence` primero y luego todo. Peor caso ≈ 240 B serializado (los FixedString solo escriben longitud + bytes).

**`NetworkLobbyChat`** (`NetworkBehaviour`, `[DisallowMultipleComponent]`, `[RequireComponent(typeof(NetworkLobbyState))]`, **último componente** del prefab `LobbyState`):
- Serializados: `_anchor` (`NetworkRuntimeAnchor`), `_lobbyChannel` (`OnlineLobbyChannel`), `_chatChannel` (`LobbyChatChannel`), `_settings` (`ChatSettings`), `_catalog` (`LobbyConfigCatalog`, para validar índices de mapa/modo), `_lobbyState`, `_kick` (`NetworkLobbyKick`).
- Red: `NetworkList<LobbyChatEntry> _history`;
  `[Rpc(SendTo.Server, Delivery=Reliable, InvokePermission=Everyone)] SendTextRpc(FixedString128Bytes text, RpcParams p = default)`;
  `[Rpc(SendTo.Server, …Everyone)] SendPhraseRpc(byte phraseId, RpcParams p = default)`;
  `[Rpc(SendTo.SpecifiedInParams, …InvokePermission=Server)] ChatRejectedRpc(byte reason, RpcParams p)`.
- Servidor: `_nextSequence`, `ChatRateState[2]` texto + `double[2]` última línea Ready, `FixedString64Bytes[2]` dueño del bucket (si cambia el UGS id del asiento → `Reset`), `ChatPresenceTracker`, `OnlineLobbyConfig _lastConfig`. Remitente: recorrer `_anchor.Slots.Seats` buscando `ClientId == sender && Connected` → `PlayerId`, `UgsPlayerId`, `DisplayName` (re-saneado); baneo: `_anchor.Approval.IsBanned(ugs)`. Rate limit con `Time.realtimeSinceStartupAsDouble`.
- Mensajes del sistema (solo servidor): suscrito a `_lobbyChannel.Changed` → `Prime` en el spawn (el host no se anuncia), luego `Update` → Joined/Left/Ready; cambio de `Config.Revision` → `MapChanged(arg=map)` y/o `ModeChanged(arg=mode)` según qué índice cambió; `_kick.KickAccepted` → `Kicked` + `MarkKicked`. Fase distinta de Open → no añade nada.
- Todos los peers: `OnNetworkSpawn` → `_chatChannel.Clear()`, `Append` por entrada (conversión FixedString→string solo aquí y en cada Add), `SetAvailable(true)`, suscribe `SendRequested/PhraseRequested` (→ RPC) y `_history.OnListChanged` (`Add` → `Append`; `RemoveAt` se ignora porque el ring descarta solo; `Clear/Full/Value` → reconstruir) **[verificar nombres de `NetworkListEvent<T>.EventType`]**. `OnNetworkDespawn`/`OnDestroy` → desuscribir, `Clear()`, `SetAvailable(false)`.
- `IsLocal` = `_senderUgsId == OnlineSessionChannel.LocalPlayerId` (o ClientId local si vacío).

**Cambios:** `NetworkLobbyKick`: `internal event Action<PlayerId, FixedString32Bytes> KickAccepted` emitido tras `BanForSession` (`NetworkLobbyKick.cs:75-84`). `NetworkSettings`: `MinimumProtocolVersion = 8` + línea de historial «8 = lobby chat (NetworkLobbyChat on LobbyState)».

### 3.4 UI / Menú (`AlienFarms.UI`, `AlienFarms.Menu`)
**`ChatPanelView`** (en `ChatRoot`): `_channel` (`LobbyChatChannel`), `_settings`, `_catalog` (`LobbyConfigCatalog`, nombres de mapa/modo), `_texts` (`ChatTextCatalog`), `_scroll` (`ScrollRect`), `_rows` (`ChatLineRowView[20]` prearmadas), `_input` (`TMP_InputField`), `_send` (`Button`), `_phrases` (`Button[4]`), `_reject` (`TMP_Text`, se oculta a los 3 s), `_inputPlaceholder`. API: `IsEditing` (`_input.isFocused`), `ConsumeTextCancel()` (patrón `ProfilePanelView.cs:212`), `Selectables` para la navegación (`Input`, `Send`, `Phrase(i)`), `ClearDraft()`. Re-render solo en `Changed`: filas 0..Count-1 activas, resto inactivas; scroll abajo (`verticalNormalizedPosition = 0` tras `Canvas.ForceUpdateCanvases()`, solo al añadir). `onSubmit` → `RequestSend` → vaciar + `ActivateInputField()` (seguir escribiendo); clic `_send` igual; frase i → `RequestPhrase(i)`. `OnDisable` → `ClearDraft()`.
**`ChatLineRowView`**: `_time`, `_name`, `_body` (`TMP_Text`, **`richText = false`** en los tres; defensa en profundidad además del saneo). `Render(in ChatLine, string body, Color nameColor)`; hora con `SetText("{0:00}:{1:00}", h, m)` (sin allocs).
**`ChatTextCatalog`** (componente en `ChatRoot`): en `Awake` crea un `LocalizedStringBinding` por clave fija (6 sistema + frases de `ChatSettings` + `NameKey` de cada mapa/modo del catálogo); `Get(key)`; evento `Changed` en cambio de idioma → re-render. Formatos no-Smart, solo `{0}`; `string.Format` solo al renderizar una línea de sistema (por evento).
**`OnlinePanelView`**: nuevo `[SerializeField] ChatPanelView _chat`, propiedad `Chat`; quitar `SetActive(_chatRoot,false)` (`:189`): `ChatRoot` activo dentro de `Room`; `RewireRoomNavigation` añade tras `Leave`: `INP_Chat` (y su `selectOnRight` → `BTN_Send`); las frases son una fila horizontal con `Up` → `INP_Chat` en el prefab.
**`OnlineMenuController`**: `HandleCancel` en `Room` empieza por `if (_view.Chat != null && _view.Chat.ConsumeTextCancel()) return true;`. En `Refresh` (`:779-789`), si `_view.Chat.IsEditing` y no cambió la pantalla → no `ApplyFocus`, solo `_focusPending = true` (se aplica al salir del campo).
**Input:** sin acciones nuevas. `INP_Chat`: `shouldActivateOnSelect = false` (el mando navega sin abrir el teclado; Submit/Enter lo activa), `lineType = SingleLine`, `characterLimit = 120`, `richText = false`, `restoreOriginalTextOnEscape = false` (conserva el borrador). Enter envía (onSubmit); Esc/B sale (TMP + `ConsumeTextCancel`).

## 4. Canal, eventos y limpieza
- UI ↔ `LobbyChatChannel` únicamente; `NetworkLobbyChat` es el único escritor. Sin `GameEvents` nuevos (el chat no sale de la sala; el payload ya lleva `Seat`/`PlayerId`).
- Limpieza: (a) despawn de `LobbyState` (salir, expulsado, host_left, inicio de partida) → `Clear`; (b) spawn → `Clear` + historial de la lista; (c) `ChatPanelView.OnDisable` → borrador vacío; (d) reset estático por generación (Enter Play Mode sin domain reload).
- Modo local intacto: `ChatRoot` vive en `UI_OnlinePanel/Room`; sin `LobbyState` no hay listener (`RequestSend` → false).

## 5. Montaje (scene-builder)
**SB1 – assets y prefab:**
- Crear `ScriptableObjects/Networking/ChatSettings.asset` (valores §3.2, colores P1/P2 como los badges) y `LobbyChatChannel.asset`.
- `Prefabs/Networking/LobbyState.prefab`: añadir `NetworkLobbyChat` **al final** (`_anchor`, `_lobbyChannel`, `_chatChannel`, `_settings`, `_catalog`, `_lobbyState`, `_kick`).
- Ejecutar `Tools/Alien Farms/Localization/Setup`.

**SB2 – `UI_OnlinePanel` (`Panel/Room/ChatRoot`)** (`Navigation = Explicit`):
- `ChatRoot` (activo) + `ChatPanelView` + `ChatTextCatalog` (`_channel`, `_settings`, `_catalog`).
- `TXT_ChatHeader` (`LocalizedText` `chat.header`); borrar `TXT_ChatPlaceholder` (o reutilizarlo como `TXT_ChatReject` → `_reject`, sin `LocalizedText`).
- `ChatLog` = `ScrollRect` (vertical, sin horizontal, `Scrollbar` con Navigation None, no seleccionable) → `Viewport/Content` (`VerticalLayoutGroup` + `ContentSizeFitter` Vertical Preferred) → `Row_00..Row_19` (prefab anidado `UI_ChatLine` en `Prefabs/UI/`: `TXT_Time`, `TXT_Name`, `TXT_Body` con wrap, richText off) con `ChatLineRowView`; `_rows` en orden.
- `INP_Chat` (ajustes de §3.4; placeholder `LocalizedText` `chat.input.placeholder`) → `_input`.
- `BTN_Send` (`Label` `chat.send`) → `_send`.
- `Phrases/PHR_Ready, PHR_Wait, PHR_GG, PHR_Hello` (`LocalizedText` con `chat.phrase.*`) → `_phrases` en ese orden; Left/Right entre ellos, Up → `INP_Chat`.
- `INP_Chat`: Down → `PHR_Ready`, Right → `BTN_Send`; `BTN_Send`: Left → `INP_Chat`, Down → `PHR_Ready`.
- `OnlinePanelView._chat` → `ChatRoot`.

## 6. Localización (tabla UI; ES / EN)
`chat.header` Chat de la sala / Room chat · `chat.input.placeholder` Escribe un mensaje… / Type a message… · `chat.send` Enviar / Send · `chat.phrase.ready` ¡Listo! / Ready! · `chat.phrase.wait` Espera / Wait · `chat.phrase.gg` GG / GG · `chat.phrase.hello` Hola / Hi · `chat.system.joined` {0} se unió a la sala / {0} joined the room · `chat.system.left` {0} salió de la sala / {0} left the room · `chat.system.ready` {0} está listo / {0} is ready · `chat.system.map_changed` El anfitrión cambió el mapa a {0} / The host changed the map to {0} · `chat.system.mode_changed` El anfitrión cambió el modo a {0} / The host changed the mode to {0} · `chat.system.kicked` {0} fue expulsado / {0} was kicked · `chat.error.too_fast` Vas muy rápido: espera un momento / Slow down: wait a moment · `chat.error.unavailable` El chat no está disponible ahora / Chat is not available right now.
`online.room.chat_placeholder` queda sin uso (borrar la constante y la entrada del seed en C1).

## 7. Tests EditMode (sin `Assert.ThrowsAsync`)
- `ChatTextRulesTests`: `<b>x</b>`, `<size=200>`, `<color>` sin `<>`; control/zero-width/bidi fuera; `\n` → espacio; recorte; solo espacios → vacío; 120 ASCII ok, 121 corta; 120 con acentos ≤125 bytes; emoji (surrogate) no partido; `CutToUtf8` sin discriminador.
- `ChatRateRulesTests`: ráfaga 3 ok y la 4.ª no; recarga tras `RefillSeconds`; `MinInterval`; `Reset`.
- `ChatHistoryBufferTests`: capacidad, vuelta, orden, `Clear`.
- `ChatPresenceTrackerTests`: `Prime` silencioso; entrar; salir; Ready solo de false a true; reset por config sin línea; kick suprime el `Left`.
- `LobbyChatRulesTests`: orden de rechazos, frase fuera de rango.
- `ChatTimeRulesTests`, `ChatRejectKeysTests`.
- `LobbyChatChannelTests`: generación, `Append`/`Clear`, `RequestSend` vacío o sin listener → false.
- `LobbyChatEntryTests` (Networking.Tests): ida y vuelta con `FastBufferWriter/Reader` con texto de 125 bytes, `Equals`.
- Protocolo = 8 si hay test de `NetworkSettings`.

## 8. Gates QA (MPPM host + cliente)
G0 regresión: modo local, crear/unir por código y explorador, Ready/Kick/config, rejoin 2.7. G1 enviar y recibir en ambos sentidos, con orden, nombre, color por asiento y hora local. G2 rate limit: 4 Enter seguidos → 3 entregados + `chat.error.too_fast` solo en el remitente. G3 largo: pegar 300 caracteres → ≤120 y ≤125 bytes; acentos y emoji bien. G4 saneo: `<color=red><size=300>hola` sale literal sin tags y sin efecto. G5 entrar tarde: el host escribe 25 → el cliente entra y ve los últimos 20 + «X se unió». G6 sistema: unirse, salir, listo (sin spam al alternar), mapa, modo, expulsado; el expulsado deja de recibir y su log queda vacío. G7 salir de la sala limpia log y borrador; volver a otra sala empieza vacía. G8 mando: llegar a `INP_Chat`/frases por la cadena; A abre, B cierra sin soltar personaje ni Ready; las frases funcionan; el foco no salta al escribir cuando el rival marca Listo; WASD/Espacio/M no navegan, envían ni tocan el micro mientras se escribe. G9 dos PCs: build con protocolo 8 en ambos.

## 9. Commits (en serie)
| # | Agente | Contenido |
|---|---|---|
| C1 | codex | Core (§3.1) + `CutToUtf8` + Data (`ChatSettings`, `LobbyChatChannel`) + claves/seed (§6) + tests puros |
| C2 | codex | `LobbyChatEntry`, `NetworkLobbyChat`, `NetworkLobbyKick.KickAccepted`, protocolo 8 + test de serialización |
| C3 | codex | `ChatPanelView`, `ChatLineRowView`, `ChatTextCatalog`, `OnlinePanelView` (ref + navegación), `OnlineMenuController` (Cancel + foco) |
| SB1 | scene-builder | Assets, `LobbyState` + `NetworkLobbyChat`, Localization Setup |
| SB2 | scene-builder | `UI_OnlinePanel/Room/ChatRoot` (§5), `UI_ChatLine` prefab, MainMenu guardada |
| CR / QA | review / qa | G0–G9 |
Recortes si falta tiempo: 1) líneas de mapa/modo, 2) hora, 3) `BTN_Send`, 4) cooldown de la línea Ready.

## 10. Riesgos y decisiones abiertas
1. **Tamaño de la sincronización inicial.** 20 × ~240 B en el peor caso ≈ 4,8 KB, más el resto de `LobbyState`. Puede acercarse al `MaxPayloadSize` de `UnityTransport` (por defecto 6144) **[verificar en NetworkRoot]**. Recomendación: tope duro de 20 y una prueba G5 con textos de 120 caracteres. Plan B: bajar a 12, o un `SnapshotRpc` dirigido al cliente en `OnClientConnected`.
2. **Input mientras se escribe.** WASD y Espacio del mapa UI, Cancel del menú, refresco de foco y la tecla M de `ToggleMic` si el mapa Player está activo en el menú **[verificar]**. Que `TMP_InputField.OnMove` se trague la navegación al estar enfocado también es **[verificar]**. Recomendación: las guardas de §3.4 más G8. Si M o WASD se cuelan, `ChatPanelView` publica `IsEditing` en el canal y `PlayerVoiceHotkey`/`PlayerMenuInput` lo consultan.
3. **Protocolo 8.** Los builds anteriores (2 PCs de la tarea 2.9) quedan rechazados (`protocol_mismatch`) y sus salas fuera del explorador por el filtro `proto`. Recomendación: aceptarlo y recompilar los dos PCs antes de grabar los vídeos. Además, quitar `<` `>` rompe emoticonos como «<3». Recomendación: mantenerlo por coherencia con el saneo de nombres; `richText = false` es la segunda barrera.
