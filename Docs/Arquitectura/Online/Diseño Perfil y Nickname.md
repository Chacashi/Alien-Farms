---
tipo: diseño
tarea: perfil-nickname
estado: en implementación
fecha: 2026-11-28
---

# Diseño: perfil de jugador en Cloud Save y nickname en el primer inicio

Rúbrica: (1) al iniciar por primera vez, el jugador edita su nickname en una interfaz gráfica; (2) perfil personal en Cloud Save con descripción, cumpleaños, estado e imagen de perfil elegida de un banco predefinido; (3) la Sala muestra a los jugadores conectados con nombre **e imagen**.
Base: [[Diseño 2.8 Estadísticas Cloud Save]] (store → sync puro → servicio en NetworkRoot → canal SO), [[Diseño Login Google]] (cambio de PlayerId sin error) y [[Diseño S14 Voz y Amigos]] (Friends usa `member.Profile.Name` = nombre UGS).

## 0. APIs a verificar por reflexión
| API | Uso | Estado |
|---|---|---|
| `CloudSaveService.Instance.Data.Player.LoadAsync(ISet<string>, LoadOptions)` / `SaveAsync(IDictionary<string, SaveItem>, SaveOptions)` | Como `CloudSavePlayerStatsStore` | Confirmado en 2.8 |
| `DefaultReadAccessClassOptions` / `DefaultWriteAccessClassOptions` | Clave `profile` | **Verificar.** Plan B: sobrecarga sin opciones (Default) |
| `IAuthenticationService.UpdatePlayerNameAsync(string) : Task<string>` | Copiar el nickname al nombre UGS | **Verificar** firma y reglas del nombre (sin espacios, ≤50, el SDK añade `#1234`) |
| `IReadOnlyPlayer.Properties` / `PlayerProperty(value, VisibilityPropertyOptions.Member)` | Propiedad `avatarId` | Confirmado (ya se usa para `displayName`) |

## 1. Decisiones
1. **Fuente de verdad del nickname: el perfil en Cloud Save** (`profile.nickname`, 3–14 caracteres, admite espacios y tildes). Tras cada guardado se copia al **nombre UGS** con `UpdatePlayerNameAsync` (espacios → `_`, sin `#`), para que Friends lo vea. Si la copia falla, solo warning.
2. **Primera vez = no existe la clave `profile`** en Cloud Save para ese PlayerId (no flag local).
3. **Privacidad:** `profile` con clase Default (privada). Cumpleaños, descripción y estado nunca salen de Cloud Save. **Nickname y avatarId llegan a los demás por las propiedades de jugador de la sesión UGS** (visibilidad Member). Public Data descartado (expondría el cumpleaños y obligaría a leer Cloud Save ajeno).
4. **Guardado con botón Guardar**, sin debounce.
5. **El perfil se edita solo fuera de sesión** (Hub o título).
6. **Migración:** el nombre local (`PlayerPrefs "AlienFarms.Online.DisplayName"`) solo precarga el modal y se borra tras el primer guardado. `OnlineSessionChannel.DisplayName` pasa a ser copia en memoria que escribe el servicio de perfil.
7. **Primer inicio** = `OnlineScreen.Profile` en modo `FirstRun` dentro del panel online; lo abre `FirstRunProfilePrompt` en el título o `Resolve` al entrar al Hub / tras cambio de cuenta.

### Flujo
    NetworkRoot: OnlineSessionService ─ Ready + LocalPlayerId ─▶ OnlineSessionChannel.Changed
                 PlayerProfileService/PlayerProfileSync: owner nuevo → epoch++ → limpia sesión.DisplayName/AvatarId
                   → LoadOwnAsync → Ok(Loaded|Missing|Corrupt) | NewerSchema(ReadOnly) | Failed(retry backoff)
                   → PlayerProfileChannel.SetLoaded(...) ; sesión.SetDisplayName(nick) + SetAvatarId(id)
    MainMenu:    FirstRunProfilePrompt (título) ─ NeedsFirstRun ─▶ MenuFlowController.OpenOnlineProfile()
                 OnlineMenuController: Resolve(...) → Profile(FirstRun|Edit) → ProfileMenuController + ProfilePanelView
                 Guardar → PlayerProfileChannel.RequestSave(data) → Sync.SaveOwnAsync(lock)
                   → Ok: SetLoaded + Saved; copia nombre UGS → OnlineSessionService.RepublishLocalPlayerName()
    Sesión:      BeginStart → RelaySessionConnection.SetDisplayName + SetAvatarId → PlayerProperties {displayName, avatarId}
                 RefreshParticipants → OnlineParticipant(…, AvatarId) → OnlineMenuController → OnlineSeatView(avatar)

## 2. Modelo de datos
### 2.1 Clave `profile` (Player Data, Default), esquema v1
    { "v": 1, "nickname": "Zorg", "description": "Abduzco vacas los martes", "status": "¡A jugar!",
      "birthday": "2001-04-17", "avatar": "alien", "updatedAt": 1764300000000 }
- `v` = `PlayerProfileCodec.CurrentVersion = 1`; sin `v` → v1; **versión mayor → ReadOnly** (no se sobrescribe).
- `birthday`: `"yyyy-MM-dd"` o `""` (opcional). `avatar`: id estable del `AvatarCatalog`. `updatedAt`: Unix ms.
- **WriteLock:** primera escritura con `null`; en conflicto se recarga y se reaplica el borrador **una vez**; si vuelve a chocar → `Failed`.

### 2.2 Validación (pura, `Core/PlayerProfileRules`)
| Campo | Al guardar | Al leer |
|---|---|---|
| nickname | `DisplayNameSanitizer.Sanitize` → 3–14, `FitToPayload` | Largo → recorte; vacío → Missing (sugerencia) |
| description | Filtro de caracteres (sin `<`,`>`, control; saltos → espacio), trim, ≤120 | Recorte |
| status | Igual, ≤40 | Recorte |
| birthday | Sin fecha, o fecha real (29-feb solo bisiesto), año ≥1900 y **≤ hoy** | Inválida/futura → sin fecha |
| avatar | `AvatarIdRules.Normalize` (`[a-z0-9_]`, ≤16) y en el catálogo | Desconocido → default |
| tipos | — | Tipo incorrecto → `Corrupt`: defaults, **editable**, se sobrescribe con su lock |

## 3. Clases
### 3.1 `AlienFarms.Core` (`Assets/Scripts/Core/`)
| Archivo | Contenido |
|---|---|
| `PlayerProfileData.cs` | `readonly struct : IEquatable`: `Nickname, Description, Status, AvatarId, ProfileBirthday Birthday`; `With*` |
| `ProfileBirthday.cs` | `readonly struct`: `Year, Month, Day, IsSet`; `None`; `TryCreate(y,m,d,today,minYear,out)`; `ToIso()`/`TryParseIso`; `StepDay/StepMonth/StepYear(delta,today,minYear)` con clamp |
| `PlayerProfileRules.cs` | `Validate(in data, in ProfileLimits, today, Func<string,bool> isKnownAvatar) → errorKey`; `SanitizeText`; `SanitizeNickname` |
| `ProfileLimits.cs` | `{MinNickname, DescriptionMax, StatusMax, MinBirthYear}` |
| `ProfileNameSuggestion.cs` | `Suggest(legacyName, ugsName, playerId, prefix)`: legacy válido → base UGS antes de `#` si ≤14 → `prefix + dígitos` → últimos 4 del PlayerId |
| `AvatarIdRules.cs` | `Normalize`, `MaxLength = 16` |
| `OnlineSeatRules.cs` | `SeatOf(in OnlineParticipant) => IsHost ? Player1 : Player2`; `TryFind(span, PlayerId, out)` |
| `ProfileLoadState.cs` / `ProfileSaveState.cs` | `Unavailable=0, Loading, Loaded, Failed, ReadOnly` / `Idle, Saving, Saved, Failed` |
| `ProfileScreenMode.cs` | `None=0, Edit, FirstRun` |
| `ProfileErrorKeys.cs` | Claves `profile.error.*` + `For(CloudSaveFailure)` |
| `OnlineScreen.cs` (mod.) | + `Profile = 4` |
| `OnlineParticipant.cs` (mod.) | + `AvatarId` (ctor de 5 args; se mantiene el de 4) |
| `DisplayNameSanitizer.cs` (mod.) | `public static bool IsAllowedChar(char)` reutilizable |

### 3.2 `AlienFarms.Data`
| Clase | API |
|---|---|
| `AvatarCatalog` (SO `"Alien Farms/Profile/Avatar Catalog"`) | `AvatarEntry { _id; _sprite }[]`, `_defaultId`; `Count`, `GetId`, `GetSprite`, `IndexOf`, `Contains`, `GetSpriteOrDefault`, `DefaultId`; `OnValidate` (vacíos, duplicados, no normalizados, sprite nulo, default inexistente) |
| `PlayerProfileSettings` (SO `"Alien Farms/Profile/Player Profile Settings"`) | min nick 3, desc 120, status 40, minYear 1900, prefijo "Alien", 3 intentos de carga, retry 4 s (×3), `_mirrorNameToUgs`, `_logProfile`, `_simulateProfileFailure` (Editor/Dev). `Limits` |
| `PlayerProfileChannel` (SO runtime, generación + `DontUnloadUnusedAsset`) | Estado: `OwnerId, LoadState, SaveState, HasCloudProfile, Profile, SuggestedNickname, NeedsFirstRun, IsEditable, LastErrorKey, LastInfoKey, Changed`. Peticiones: `RequestSave(in data)`, `RequestSkipFirstRun()`, `RequestReload()` (sin listener → `not_configured`; ReadOnly → `newer_schema`; Saving → `busy`). Escritura (servicio): `SetUnavailable, SetLoading, SetLoaded, SetFailed, SetReadOnly, SetSaveState, DismissFirstRun, SetInfo` |
| `OnlineSessionChannel` (mod.) | `DisplayName` en memoria (sin PlayerPrefs; `DisplayNamePrefsKey` `[Obsolete]` para migración). + `AvatarId`/`SetAvatarId` |

### 3.3 `AlienFarms.Networking.Profile` (`Assets/Scripts/Networking/Profile/`)
Puro: `PlayerProfileRecord`, `ProfileReadResult {Ok, Missing, NewerSchema, Corrupt}`, `PlayerProfileCodec` (`Key="profile"`, `Write`, `Read` acepta `long/int/double` en `v`), `UgsPlayerNameRules` (`FromNickname`, `BaseOf`), `ProfileStoreOutcome/Result`, `Persistence/CloudSaveFailure` + refactor de `CloudSaveErrorRules.Classify` (sin cambiar `ToKey`).
Adaptadores: `IPlayerProfileStore` / `CloudSavePlayerProfileStore` (única que toca Cloud Save; nunca loguea contenido), `SimulatedFailureProfileStore` (decorador), `IPlayerNameGateway` / `UgsPlayerNameGateway`, `ILegacyNameSource` / `PlayerPrefsLegacyNameSource`.
`PlayerProfileSync` (clase plana como `PlayerStatsSync`): sigue `LocalPlayerId`; owner nuevo → epoch++, limpia DisplayName/AvatarId, carga; Missing → sugerencia; Ok/Corrupt → publica; NewerSchema → ReadOnly; fallo → backoff → Failed. Guardar: valida → store → Ok: Saved, DismissFirstRun, publica, borra legacy, renombra UGS y `RepublishLocalPlayerName`; conflicto → recarga + 1 reintento. Skip → guarda la sugerencia. Epoch/`_disposed` tras cada `await`; `delay` y `today` inyectables.
`PlayerProfileService` en NetworkRoot (composition root, `OnEnable`/`OnDisable`, sin `Update`).
Cambios: `UgsBootstrapper.UpdatePlayerNameAsync`; `OnlineSessionService.RepublishLocalPlayerName`, `SetAvatarId` en `BeginStart`, `ReadAvatarId` en `RefreshParticipants`; `RelaySessionConnection.AvatarIdProperty = "avatarId"`, `SetAvatarId`, `BuildPlayerProperties`.

### 3.4 `AlienFarms.UI`
`StepperSelector` (IMoveHandler Izq./Der.), `AvatarOptionView`, `AvatarGridView` (celdas prearmadas), `ProfilePanelView` (vista pura con campos, grilla, steppers día/mes/año, toggle sin fecha, Guardar/Saltar/Volver/Reintentar), `ProfileSummaryView` (fila del Hub, reemplaza `INP_Name`), `OnlineSeatView` + `_avatar`, `OnlinePanelView` (quita el input de nombre, + `Profile`).

### 3.5 `AlienFarms.Menu`
`ProfileDraft` (borrador mutable, tests), `ProfileMenuController` (mediador, `HandleCancel`), `OnlineMenuRules.Resolve(..., requested, needsFirstRun)`, `OnlineMenuController` (+ perfil, avatares en asientos), `MenuFlowController.OpenOnlineProfile` / `CanOpenFromTitle`, `FirstRunProfilePrompt`.

## 4. Patrones y eventos
Strategy (store, gateway, legacy), Decorator (fallo simulado), Observer (canales SO, escritor único), Mediator (`ProfileMenuController`), composition root. Sin eventos nuevos en `GameEvents`.

## 5. Primer inicio
1. Sign-in → Ready → carga `profile`. 2. Missing → `NeedsFirstRun`, sugerencia. 3. Título: el prompt abre `Profile/FirstRun`; Hub: `Resolve` igual. 4. Modal «¡Bienvenido!» con nickname precargado + grilla de avatares; Confirmar / Saltar (Cancel = Saltar). 5. Mientras `NeedsFirstRun` el Hub no se muestra. 6. Guardado → vuelta al título o Hub. 7. Sin conexión: sin modal, «Perfil sin conexión» + Reintentar. 8. Invitación aceptada con primer inicio pendiente: la unión sigue; el modal aparece al volver.

## 6. Localización (tabla `UI`)
| Clave | ES | EN |
|---|---|---|
| `profile.title.edit` | Tu perfil | Your profile |
| `profile.title.first_run` | ¡Bienvenido a Alien Farms! | Welcome to Alien Farms! |
| `profile.subtitle.first_run` | Elige cómo te verán los demás jugadores. | Choose how other players will see you. |
| `profile.label.nickname` | Nombre | Nickname |
| `profile.label.avatar` | Imagen de perfil | Profile picture |
| `profile.label.description` | Descripción | Description |
| `profile.label.status` | Estado | Status |
| `profile.label.birthday` | Cumpleaños | Birthday |
| `profile.label.no_birthday` | Sin fecha | No date |
| `profile.button.save` | Guardar | Save |
| `profile.button.confirm` | Confirmar | Confirm |
| `profile.button.skip` | Saltar | Skip |
| `profile.button.back` | Volver | Back |
| `profile.button.retry` | Reintentar | Retry |
| `profile.button.edit` | Editar perfil | Edit profile |
| `profile.button.open` | Perfil | Profile |
| `profile.state.loading` | Cargando perfil… | Loading profile… |
| `profile.state.saving` | Guardando… | Saving… |
| `profile.state.offline` | Perfil sin conexión | Profile offline |
| `profile.state.complete` | Completa tu perfil | Complete your profile |
| `profile.info.saved` | Perfil guardado. | Profile saved. |
| `profile.error.nickname_short` | El nombre debe tener al menos {0} caracteres. | Your nickname needs at least {0} characters. |
| `profile.error.nickname_invalid` | Ese nombre no es válido. | That nickname is not valid. |
| `profile.error.birthday_invalid` | Esa fecha no existe. | That date does not exist. |
| `profile.error.birthday_future` | La fecha no puede ser futura. | The date cannot be in the future. |
| `profile.error.avatar_unknown` | Elige una imagen de la lista. | Pick a picture from the list. |
| `profile.error.offline` | Sin conexión: no se pudo guardar tu perfil. | Offline: your profile could not be saved. |
| `profile.error.rate_limited` | Demasiadas solicitudes. Inténtalo en un momento. | Too many requests. Try again in a moment. |
| `profile.error.unavailable` | El perfil en la nube no está disponible. | Cloud profile is unavailable. |
| `profile.error.signed_out` | Inicia sesión para editar tu perfil. | Sign in to edit your profile. |
| `profile.error.newer_schema` | Tu perfil es de una versión más nueva del juego. | Your profile comes from a newer version of the game. |
| `profile.error.busy` | Espera a que termine el guardado. | Wait for the save to finish. |
| `profile.error.not_configured` | El perfil no está disponible. | Profile is not available. |
| `profile.error.unknown` | No se pudo guardar el perfil. | Could not save the profile. |

## 7. SOs, escena y prefabs
- `Assets/ScriptableObjects/Profile/AvatarCatalog.asset`: `alien` (`Art/Sprites/Characters/Alien cabeza.png`, default), `farmer` (`Characters/Cabeza de granjero.png`), `chicken`/`cow`/`sheep` (`Animals/Icon_*.png`). Arte puede añadir hasta 8. **Nunca se renombra un id.**
- `Assets/ScriptableObjects/Profile/PlayerProfileSettings.asset`; `Assets/ScriptableObjects/Networking/PlayerProfileChannel.asset`.
- **SB1** NetworkRoot: + `PlayerProfileService` cableado.
- **SB2** `Prefabs/UI/UI_ProfilePanel.prefab` (estilo `UI_Panel_Wood`): Title/Subtitle; Nickname; Grid 4×2 de `BTN_Avatar_0..7`; Details (oculto en FirstRun): Description, Status, Birthday (`SEL_Day/Month/Year` + `TGL_NoBirthday`); Footer (Message, Save, Skip, Back, Retry); Loading. Navegación Explicit en columna; steppers Izq./Der. cambian valor, ↑/↓ navega.
- **SB3** `UI_OnlinePanel.prefab`: `Panel/Profile` = instancia de `UI_ProfilePanel`; en Hub `NameRow` → `ProfileRow` (`IMG_Avatar`, `TXT_SignedInAs`, `TXT_ProfileState`, `BTN_EditProfile`) y se borra `INP_Name`; `BTN_Account ↓ BTN_EditProfile ↓ BTN_Create`; `AccountPanelView._below = BTN_EditProfile`; `IMG_Avatar` en cada `OnlineSeatView`.
- **SB4** `MainMenu.unity`: `ProfileMenuController` y `FirstRunProfilePrompt` en `--- Managers ---/OnlineMenu`; `BTN_Profile` en la columna del título → `MenuFlowController.OpenOnlineProfile`; Localization Setup; guardar.

## 8. Input
Sin acciones nuevas; mapa UI existente vía `PlayerMenuInput` del dueño online.

## 9. Integración con la Sala
`RelaySessionConnection.BuildPlayerProperties()` publica `displayName` y `avatarId` (Member). `OnlineSessionService.RefreshParticipants` lee → `OnlineParticipant.AvatarId`. Asiento: host = P1, otro = P2 (`OnlineSeatRules`). Sin cambio de protocolo NGO.

## 10. Riesgos
R1 reglas del nombre UGS (conservador + warning) · R2 PII del cumpleaños (Default, sin logs) · R3 datos ajenos (normalizar avatarId) · R4 cambio de cuenta durante I/O (epoch) · R5 sin domain reload (generación) · R6 invitación con primer inicio pendiente (aceptado) · R7 mando sin teclado (nick precargado) · R8 rate limit (1 escritura por Guardar) · R9 allocs · R10 migración a la primera cuenta (aceptado) · R11 dos dispositivos (último gana) · R12 `OnlineSessionChannelTests` de PlayerPrefs a reescribir · R13 firmas Default*Options por verificar.

## 11. Tests EditMode
`PlayerProfileRulesTests`, `ProfileBirthdayTests`, `ProfileNameSuggestionTests`, `AvatarIdRulesTests`, `AvatarCatalogTests`, `PlayerProfileCodecTests`, `UgsPlayerNameRulesTests`, `CloudSaveErrorRulesTests`, `PlayerProfileChannelTests`, `PlayerProfileSyncTests` (fakes), `OnlineMenuRulesTests` (ampliado), `OnlineSeatRulesTests`, `ProfileDraftTests`, `OnlineParticipant` igualdad, `OnlineSessionChannelTests` (actualizado). **No usar `Assert.ThrowsAsync`** (cuelga el editor).

## 12. Tareas
codex-worker: P1 Core → P2 Data → P3 Localización → P4 Networking puro → P5 adaptadores → P6 Sync + Service → P7 Sesión (avatarId) → P8 UI → P9 Menu. Scene-builder: SB1→SB4. Review. QA gates:
- G1 compila y EditMode en verde · G2 cuenta nueva → modal, Confirmar guarda `profile` v1, al reiniciar no vuelve · G3 Saltar guarda nombre generado · G4 perfil completo solo con mando; 29-02 recorta; sin fecha futura · G5 Sala MPPM: nickname y avatar correctos en ambas instancias · G6 amigos ven el nuevo nombre UGS · G7 cambio de cuenta recarga sin filtrar el nombre anterior · G8 fallo simulado: «Perfil sin conexión», borrador conservado · G9 migración desde PlayerPrefs · G10 partida local sin cambios · G11 Cancel en edición/FirstRun/Edit.

## 13. Fuera de alcance
Avatares en la lista de amigos (`profile_public`), editar perfil dentro de una sala, avatar en name tags, imágenes subidas, validación en servidor (Cloud Code).
