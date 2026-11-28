# Diseño: login con Google (PC), anónimo + Google

> Alcance: Windows standalone y Editor. Queda preparada una interfaz para añadir Android después. **Apple queda fuera** (decisión del 2026-11-28).
> APIs comprobadas por reflexión en el proyecto (Authentication 3.8.0, Unity 6000.3). Detalle en §0.

## 0. APIs comprobadas (Authentication 3.8.0)
| API | Firma real | Nota |
|---|---|---|
| Sign-in | `Task SignInWithGoogleAsync(string idToken, SignInOptions options = null)` | `SignInOptions.CreateAccount` (bool). Usamos `null` |
| Link | `Task LinkWithGoogleAsync(string idToken, LinkOptions options = null)` | `LinkOptions.ForceLink` existe: **no se usa nunca**, porque le quitaría la identidad de Google al otro jugador |
| Unlink | `Task UnlinkGoogleAsync()` | Fuera de la UI de esta versión (§11) |
| Info | `Task<PlayerInfo> GetPlayerInfoAsync()` y la propiedad `PlayerInfo` (caché) | `PlayerInfo.GetGoogleId()` es un `string` (null o vacío si no está vinculado). También `Identities : List<Identity>` y el evento `PlayerInfoChanged` |
| Sign-out | `void SignOut(bool clearCredentials = false)` | Con `true` también borra el session token |
| Token | `void ClearSessionToken()`, `SessionTokenExists` | `ClearSessionToken` solo funciona sin sesión iniciada. Basta con `SignOut(true)` |
| Errores | `AuthenticationException.ErrorCode : int` (de `RequestFailedException`) | `AuthenticationErrorCodes.AccountAlreadyLinked`, `AccountLinkLimitExceeded`, `InvalidParameters`, `InvalidProvider`, `InvalidSessionToken`, `ClientInvalidUserState`… **Son `static readonly int`, no `const`**: no sirven como `case` de un `switch`. Hay que compararlos con `if` |
| Eventos de Auth | `SignedIn`, `SignedOut`, `Expired`, `PlayerIdChanged`, `PlayerInfoChanged`, `SignInFailed` | — |
| HTTP | `UnityWebRequest.Post(string uri, string postData, string contentType)` | `await` directo sobre la operación (`AsyncOperationAwaitableExtensions`) |
| Sockets | `TcpListener.AcceptTcpClientAsync()` sin `CancellationToken` | Se cancela con `listener.Stop()` registrado en el token |
| Player settings | `runInBackground: 1`, `fullscreenMode: 1` (FullScreenWindow), Mono en standalone, .NET Standard 2.1 | — |

## 1. Resumen y encaje
- **Arranque (sin cambios):** `NetworkRoot` tiene `_signInOnStart = 1`. `OnlineSessionService` → `UgsBootstrapper.EnsureSignedInAsync()` → `SignInAnonymouslyAsync()` con el session token guardado por perfil (MPPM o `-ugs-profile`). Si ese token pertenece a un jugador con Google vinculado, se vuelve a entrar en ese mismo jugador **sin OAuth**. El token de UGS es la única persistencia: el `id_token` no se guarda nunca.
- **Nuevo:** al llegar a `Ready`, el `OnlineAccountService` (en `NetworkRoot`) consulta una vez por PlayerId si hay Google vinculado (`GetPlayerInfoAsync().GetGoogleId()`) y lo publica en un **canal SO nuevo, `OnlineAccountChannel`** (mismo patrón que `OnlineSessionChannel` y `FriendsChannel`: el menú nunca referencia Networking).
- **Botón «Iniciar con Google»** (Hub del panel online):
  1. `IGoogleIdTokenProvider` (Strategy). En PC, `DesktopGoogleOAuthProvider`: OAuth 2.0 Authorization Code + PKCE (S256), navegador del sistema y loopback `http://127.0.0.1:<puerto efímero>/`. Devuelve un `id_token`.
  2. Sin Google vinculado → `LinkWithGoogleAsync` (se conservan PlayerId, Cloud Save y amigos).
  3. `AccountAlreadyLinked` → `SignOut(false)` + `SignInWithGoogleAsync` (cambia al jugador existente). Si falla, rollback con `SignInAnonymouslyAsync()` (el token anónimo sigue guardado).
- **«Cerrar sesión»:** `SignOut(clearCredentials: true)` + `SignInAnonymouslyAsync()` → jugador anónimo **nuevo** (sin limpiar el token se volvería a entrar en el jugador de Google). Para recuperar el progreso basta con volver a iniciar con Google.
- Los cambios de cuenta solo se permiten en el Hub (`Ready`, sin sesión y sin oferta de reconexión). El cambio de jugador pasa por `SignedOut → SigningIn → Ready` en `OnlineSessionChannel`, **sin error**, para que Friends (`ResetSession`), Voz (`CanLogin`) y Estadísticas (`PlayerStatsSync` resetea el ledger al cambiar el owner) se reinicien solos.

## 2. Clases

### Runtime: `AlienFarms.Core` (`Assets/Scripts/Core/`)
| Archivo | Contenido |
|---|---|
| `AccountStatus.cs` | enum `Unavailable = 0, Idle, Checking, AwaitingBrowser, Linking, Switching, SigningOut` |
| `AccountProvider.cs` | enum `Unknown = 0, Anonymous, Google` (Google = el jugador actual tiene identidad Google) |
| `AccountErrorKeys.cs` | Claves de error e info (§5), estilo `FriendsErrorKeys` |

### Runtime: `AlienFarms.Data` (`Assets/Scripts/Data/`)
| Clase | Campos / API |
|---|---|
| `GoogleAuthSettings` (SO, `CreateAssetMenu "Alien Farms/Networking/Google Auth Settings"`) | `_clientId` (cliente «Desktop app»), `_clientSecret` (`GoogleOAuthClientSecret`, ref opcional **no commiteada**, §4), `_scopes = "openid email profile"`, `_authorizationEndpoint = "https://accounts.google.com/o/oauth2/v2/auth"`, `_tokenEndpoint = "https://oauth2.googleapis.com/token"`, `_prompt = "select_account"`, `[Min(30)] _timeoutSeconds = 180`, `[Min(5)] _tokenRequestTimeoutSeconds = 15`, `[TextArea] _browserSuccessHtml`, `[TextArea] _browserFailureHtml` (bilingües). Propiedades de solo lectura. `IsConfigured => !empty(clientId) && secret != null && !empty(secret.Value)`. `OnValidate`: avisa si el clientId no termina en `.apps.googleusercontent.com` o los endpoints no son https |
| `GoogleOAuthClientSecret` (SO) | `[SerializeField] string _value`, `Value`. Clase aparte para sacar la instancia del control de versiones |
| `OnlineAccountChannel` (SO de runtime, contador de generación + `HideFlags.DontUnloadUnusedAsset`, como `OnlineSessionChannel`) | **Estado:** `Status`, `Provider`, `IsGoogleLinked`, `IsSignedIn`, `IsAvailable`, `LastErrorKey`, `LastInfoKey`, evento `Changed`. **Peticiones (menú):** `bool RequestGoogleSignIn()`, `bool RequestCancel()` (solo en `AwaitingBrowser`), `bool RequestSignOut()`. Sin listener → `account.error.not_configured` (patrón `Dispatch`/`Reject`). **Escritura (servicio):** `SetStatus`, `SetProvider`, `SetSignedIn`, `SetAvailable`, `SetError`, `SetInfo`, `ClearMessages`. Reset con `[RuntimeInitializeOnLoadMethod(SubsystemRegistration)]` (`s_generation++`) |

### Runtime: `AlienFarms.Menu` y `AlienFarms.UI`
| Archivo | Responsabilidad |
|---|---|
| `Menu/AccountButtonMode.cs` | enum `Hidden, Checking, SignInGoogle, Cancel, Working, SignOut` |
| `Menu/AccountMenuRules.cs` | Pura: `Resolve(OnlineSessionStatus, AccountStatus, AccountProvider, bool available) → (mode, interactable)`. Sin `available` → Hidden; `Checking` → Checking (no interactuable); `AwaitingBrowser` → Cancel; `Linking/Switching/SigningOut` → Working; Google → SignOut; si no, SignInGoogle. Interactuable solo con `Ready` (salvo Cancel) |
| `Menu/AccountMenuController.cs` | Mediador (como `FriendsMenuController`). Refs: `OnlineAccountChannel _account`, `OnlineSessionChannel _session`, `AccountPanelView _view`. Suscripción en `OnEnable`/`OnDisable` con method groups. `OnAccountButton()` (OnClick) → `RequestGoogleSignIn` / `RequestCancel` / `RequestSignOut` según el modo |
| `UI/AccountPanelView.cs` | Vista pura: `TMP_Text _status`, `Button _button`, `TMP_Text _buttonLabel`, `TMP_Text _message`. `LocalizedString` + `LocalizedStringBinding` como `OnlinePanelView`. `[SerializeField] Selectable _below`: al ocultar el botón corrige su navegación Up (patrón BTN_Rejoin). API: `SetMode`, `SetProvider`, `SetMessage(string key, bool isError)` |

### Networking: `AlienFarms.Networking.Account` (`Assets/Scripts/Networking/Account/`)
| Archivo | Responsabilidad |
|---|---|
| `IGoogleIdTokenProvider.cs` | Strategy (firma abajo) |
| `GoogleIdTokenOutcome.cs` / `GoogleIdTokenResult.cs` | enum `Success, Cancelled, TimedOut, Failed`; readonly struct `{Outcome, IdToken, ErrorKey}` |
| `GoogleIdTokenProviderFactory.cs` | Factory estática, único `#if` |
| `UnsupportedGoogleIdTokenProvider.cs` | Null Object: `IsSupported = false`, devuelve `Failed(not_configured)` |
| `IAccountAuthGateway.cs` | Puerto sobre Auth: `IsSignedIn; PlayerId; LinkGoogleAsync; SignInGoogleAsync; SignInAnonymouslyAsync; SignOut(bool); QueryGoogleLinkAsync; RefreshPlayerNameAsync` |
| `AuthCallResult.cs` / `GoogleLinkQuery.cs` | `{bool Ok, int ErrorCode, string ErrorKey}` y `{bool Ok, bool IsLinked}` |
| `UgsAccountGateway.cs` | Adapter sobre `IAuthenticationService`. Captura excepciones → `AuthCallResult`. Nunca loguea tokens |
| `GoogleAccountRules.cs` | Pura: `Classify(int errorCode)` → `AlreadyLinkedElsewhere | OtherGoogleLinked | TokenRejected | ProviderNotConfigured | Other` (con `if`). `ToErrorKey(int)` delega lo genérico en `OnlineSessionErrorMapper.FromRequestErrorCode`. `CanChangeAccount(OnlineSessionStatus, AccountStatus, bool hasRejoinOffer)` |
| `AccountChangeOutcome.cs` / `AccountChangeResult.cs` | enum `Linked, Switched, SignedOutToGuest, RestoredAfterFailure, Failed`; struct `{Outcome, ErrorKey, InfoKey}` |
| `GoogleAccountFlow.cs` | Clase plana, depende solo de `IAccountAuthGateway`: `LinkOrSwitchAsync(idToken, Action<AccountStatus> onPhase)` y `SignOutToGuestAsync()` (§3). Tests EditMode completos |
| `OnlineAccountService.cs` | `[DisallowMultipleComponent]` en `NetworkRoot`. Refs: `GoogleAuthSettings`, `OnlineAccountChannel`, `OnlineSessionChannel`, `OnlineSessionService`. `Awake` crea provider, gateway y flow. Escucha peticiones del canal y `_sessionChannel.Changed` (Ready con `LocalPlayerId` nuevo → `Checking` → `QueryGoogleLinkAsync`). Contador `_lifetime` + `this == null` tras cada `await`. `OnDisable`: cancela, `Dispose` del provider, `SetAvailable(false)` |

### Networking: `AlienFarms.Networking.Account.Desktop` (`Assets/Scripts/Networking/Account/Desktop/`)
| Archivo | Responsabilidad |
|---|---|
| `DesktopGoogleOAuthProvider.cs` | PKCE + state → listener → URL → `ISystemBrowser.Open` → callback → valida `state` → canjea code → `id_token`. Timeout con CTS enlazado (distingue `TimedOut` de `Cancelled`) |
| `ISystemBrowser.cs` / `UnitySystemBrowser.cs` | `void Open(string url)` → `Application.OpenURL` |
| `OAuthPkce.cs` | `CreateVerifier()` (32 bytes RNG → base64url), `ChallengeS256`, `CreateState()` (16 bytes), `Base64Url` |
| `GoogleAuthorizationUrlBuilder.cs` | `response_type=code`, `code_challenge_method=S256`, `Uri.EscapeDataString` |
| `GoogleTokenRequestBuilder.cs` | Cuerpo form-urlencoded `grant_type=authorization_code&code&client_id&client_secret&redirect_uri&code_verifier` |
| `GoogleTokenClient.cs` | `UnityWebRequest.Post`, timeout, `using`, `ct.Register(request.Abort)`, `JsonUtility` → `GoogleTokenResponse`. Hilo principal |
| `GoogleTokenResponse.cs` | DTO `[Serializable]`: `id_token`, `error`, `error_description` |
| `LoopbackRedirectListener.cs` | `IDisposable`. `Start()` → `TcpListener(IPAddress.Loopback, 0)` y devuelve el puerto. `WaitForCallbackAsync(successHtml, failureHtml, ct)`: accept en bucle, cabecera ≤ 8 KB con 5 s por conexión, lo que no sea `GET /?…` → 404 y sigue; callback → `200 text/html; charset=utf-8` + `Connection: close`. `ConfigureAwait(false)`, sin API de Unity. Cancelación con `ct.Register(Stop)` |
| `LoopbackCallback.cs` | `{Code, State, Error}` |
| `LoopbackRequestParser.cs` | `TryParse(requestLine, out LoopbackCallback)`; `Uri.UnescapeDataString` (también `+`); false si el path no es `/` |

```csharp
public interface IGoogleIdTokenProvider : System.IDisposable
{
    bool IsSupported { get; }
    Task<GoogleIdTokenResult> RequestIdTokenAsync(CancellationToken cancellationToken);
}

public static class GoogleIdTokenProviderFactory
{
    public static IGoogleIdTokenProvider Create(GoogleAuthSettings settings)
    {
#if UNITY_EDITOR || UNITY_STANDALONE
        return new Desktop.DesktopGoogleOAuthProvider(settings, new Desktop.UnitySystemBrowser());
#elif UNITY_ANDROID
        return new UnsupportedGoogleIdTokenProvider(); // futuro: AndroidGoogleIdTokenProvider
#else
        return new UnsupportedGoogleIdTokenProvider();
#endif
    }
}
```

### Cambios en clases existentes
| Archivo | Cambio |
|---|---|
| `Networking/Session/OnlineSessionService.cs` | `IsChangingAccount`. `TryBeginAccountChange()`: true solo si `Status == Ready && !_connection.HasSession && !HasRejoinOffer && !IsChangingAccount`. `EndAccountChange()`: baja el flag; signed-in y no Ready → `PublishSignedIn()`; ya Ready → refresca `SetLocalPlayerName`; sin sesión → `SetError(SignInFailed)` + `SignedOut`. **`HandleSignedOut`** con `IsChangingAccount` → `_operation++; CancelStart(); UnsubscribeSession(); SignedOut; SigningIn; return;` sin error ni `ShutdownThenLeaveAsync`. **`BeginStart`/`HandleSignInRequested`** con `IsChangingAccount` → `Busy` / ignorar |
| `Networking/Session/UgsBootstrapper.cs` | `RefreshPlayerNameAsync()` (force). Si `SignInAnonymouslyAsync` lanza `InvalidSessionToken` → `ClearSessionToken()` + un reintento y `SessionWasReset = true` (→ `account.info.session_expired`) |
| `UI/LocalizationKeys.cs`, `Editor/LocalizationSeedData.cs` | Claves nuevas (§5) |

## 3. Flujos
**Iniciar con Google:**
1. Precondiciones: `IsSupported && IsConfigured` (si no, `not_configured`), `CanChangeAccount` y `TryBeginAccountChange()` (si no, `busy`). El lock empieza **antes** de abrir el navegador.
2. `AwaitingBrowser` → `RequestIdTokenAsync`: `Cancelled` → Idle sin error; `TimedOut` → `timeout`; `Failed` → su clave. Siempre `EndAccountChange()`.
3. `Linking` → `LinkOrSwitchAsync`:
   - Link OK → `Linked` (`info.linked`), `Provider = Google`.
   - `AlreadyLinkedElsewhere` → `Switching` → `SignOut(false)` → `SignInGoogleAsync`: OK → `RefreshPlayerNameAsync` → `Switched` (mismo PlayerId ⇒ `Linked`); falla → `SignInAnonymouslyAsync()` → `RestoredAfterFailure` (`switch_failed`) o `Failed`.
   - `OtherGoogleLinked` / `TokenRejected` / `ProviderNotConfigured` → su clave.
4. `finally`: `EndAccountChange()`, `Status = Idle`, publicar provider/info/error.

**Cerrar sesión:** `TryBeginAccountChange` → `SigningOut` → `SignOut(true)` → `SignInAnonymouslyAsync()` → `RefreshPlayerNameAsync` → `SignedOutToGuest`, `Provider = Anonymous` → `EndAccountChange`.

**Consulta del proveedor:** Ready con `LocalPlayerId` distinto → `Checking` → `PlayerInfo` en caché si coincide el Id, si no `GetPlayerInfoAsync()`. Falla → `Unknown` (botón «Iniciar con Google»).

**Cancelación:** solo en `AwaitingBrowser` (cancela CTS → `listener.Stop()`, `request.Abort()`). `OnDisable` cancela y `_lifetime` descarta resultados tardíos.

## 4. ScriptableObjects y el secreto
En `Assets/ScriptableObjects/Networking/`: `GoogleAuthSettings.asset` (**se commitea**, con el clientId), `OnlineAccountChannel.asset`, y `Secrets/GoogleOAuthClientSecret.asset` (**no se commitea**).
- El secret de un cliente «Desktop app» no es confidencial según Google, pero se saca del repo (push protection de GitHub detecta `GOCSPX-…`).
- Plantilla en `Templates/Secrets/GoogleOAuthClientSecret.asset` + `.meta` con **GUID fijo**, fuera de `Assets/`. Cada dev la copia a `Assets/ScriptableObjects/Networking/Secrets/` y pega el secret.
- Ignorar en `.gitignore` e `ignore.conf`: `/Assets/ScriptableObjects/Networking/Secrets/` y `Secrets.meta`.
- Sin el asset: `IsConfigured = false`, botón oculto, un `LogWarning`, el login anónimo sigue igual.

## 5. Claves de localización (tabla `UI`)
| Clave | ES | EN |
|---|---|---|
| `account.error.not_configured` | El inicio con Google no está disponible. | Google sign-in is not available. |
| `account.error.busy` | Sal de la sala para cambiar de cuenta. | Leave the room to change account. |
| `account.error.browser_failed` | No se pudo abrir el inicio de sesión en el navegador. | Could not open sign-in in the browser. |
| `account.error.timeout` | El inicio de sesión tardó demasiado. Inténtalo de nuevo. | Sign-in took too long. Try again. |
| `account.error.denied` | Cancelaste el permiso en Google. | You declined access in Google. |
| `account.error.google_failed` | Google no completó el inicio de sesión. | Google could not complete the sign-in. |
| `account.error.token_rejected` | No se pudo verificar tu cuenta de Google. | Your Google account could not be verified. |
| `account.error.provider_not_configured` | Google no está activado en el servidor del juego. | Google is not enabled on the game server. |
| `account.error.other_google_linked` | Este jugador ya tiene otra cuenta de Google. Cierra sesión primero. | This player already has another Google account. Sign out first. |
| `account.error.switch_failed` | No se pudo entrar con esa cuenta. Sigues como invitado. | Could not switch to that account. You are still a guest. |
| `account.error.sign_out_failed` | No se pudo cerrar la sesión. | Could not sign out. |
| `account.info.linked` | Cuenta de Google vinculada. Tu progreso se conserva. | Google account linked. Your progress is kept. |
| `account.info.switched` | Entraste con tu cuenta de Google. | Signed in with your Google account. |
| `account.info.signed_out` | Sesión cerrada. Juegas como invitado. | Signed out. Playing as a guest. |
| `account.info.session_expired` | Tu sesión caducó. Vuelve a iniciar con Google. | Your session expired. Sign in with Google again. |
| `account.label.sign_in_google` | Iniciar con Google | Sign in with Google |
| `account.label.sign_out` | Cerrar sesión | Sign out |
| `account.label.cancel` | Cancelar | Cancel |
| `account.label.working` | Conectando… | Connecting… |
| `account.label.checking` | Comprobando cuenta… | Checking account… |
| `account.status.guest` | Cuenta: invitado | Account: guest |
| `account.status.google` | Cuenta: Google | Account: Google |
| `account.status.waiting_browser` | Continúa en el navegador… | Continue in your browser… |

## 6. Eventos
Sin eventos nuevos en `GameEvents` (estado de menú, sin `PlayerId` de asiento; precedente `FriendsChannel`). Todo por `OnlineAccountChannel.Changed`.

## 7. Escena y prefabs
1. SOs en `Assets/ScriptableObjects/Networking/`.
2. `NetworkRoot.prefab`: añadir `OnlineAccountService` y cablear `_settings`, `_channel`, `_sessionChannel`, `_sessionService`.
3. `UI_OnlinePanel.prefab` (en `MainMenu.unity`, `--- UI ---/MenuCanvas/UI_OnlinePanel`): en `Panel/Hub`, primer hijo `AccountRow` (HorizontalLayoutGroup, estilo `NameRow`) con `TXT_AccountStatus`, `BTN_Account` (+ `SelectionHighlight`, hijo `TXT_Label`), `TXT_AccountMessage` y el componente `AccountPanelView`. Debe estar dentro de `Hub`.
4. `AccountMenuController` en el GameObject de `OnlineMenuController`; OnClick de `BTN_Account` → `OnAccountButton`.
5. Navegación: `BTN_Account` Explicit, Down → `INP_Name` (o `BTN_Create`), Up de `INP_Name` → `BTN_Account`; `_below` = Selectable de abajo. No tocar BTN_Join/BTN_Rejoin/BTN_Back. `_hubFirst` sigue siendo `BTN_Create`.
6. Guardar prefab y escena. Ejecutar `Tools/Alien Farms/Localization/Setup`.

## 8. Input
Sin acciones nuevas. OAuth se completa en el navegador; con mando se ve «Continúa en el navegador…» y se puede cancelar.

## 9. Riesgos y decisiones
| Riesgo | Decisión |
|---|---|
| HttpListener vs TcpListener | **TcpListener** en `Loopback:0`: el SO elige puerto, igual en Mono e IL2CPP, sin `link.xml` ni URL ACL |
| Firewall | Solo loopback, nunca `Any`. Redirect con `127.0.0.1`, no `localhost` (podría resolver a `::1`) |
| Puerto | Efímero por proceso; clones MPPM no chocan |
| Seguridad | PKCE S256 + `state` validado, cabecera ≤ 8 KB, solo GET. **No loguear** code, id_token ni secret |
| Foco | `runInBackground = 1`; la respuesta HTML sale desde el hilo del socket |
| Pestaña cerrada | Timeout 180 s; cancelar desde el botón |
| Salir durante la espera | `OnDisable` cancela y libera el puerto |
| Sin domain reload | Canal con generación; provider/listener/flow sin estáticos |
| Cuenta ya vinculada | Switch con rollback. Pérdida aceptada del progreso anónimo local |
| `ForceLink` | Prohibido |
| MPPM | Token por perfil; `prompt=select_account`. Misma cuenta en dos instancias → `already_connected` |
| Arranques siguientes | Sin OAuth. Token inválido → jugador nuevo + `session_expired` |
| Friends/Vivox tras switch | Se reinician por SignedOut; confirmar en QA |
| Android después | `aud` será el client Web: verificar si UGS admite varios Client IDs o usar OpenID Connect |

## 10. Orden de implementación
**codex-worker:**
1. Core enums/keys + `LocalizationKeys` + `LocalizationSeedData`.
2. Data: `GoogleAuthSettings`, `GoogleOAuthClientSecret`, `OnlineAccountChannel` (+ tests).
3. Desktop puro: `OAuthPkce` (vector RFC 7636 B: `dBjftJeZ4CVP-mB92K27uhbUJU1p1r_wW1gFWFOEjXk` → `E9Melhoa2OwvFrEMTJguCHaoeK1t8URWbuGJSstw-cM`), builders, parser, DTO (+ tests).
4. `LoopbackRedirectListener` (+ test con `TcpClient` real).
5. Browser, token client, provider, null provider, factory, resultados.
6. Gateway interface, `GoogleAccountRules`, `GoogleAccountFlow` (+ tests con fake).
7. `UgsAccountGateway`; cambios en `UgsBootstrapper` y `OnlineSessionService`.
8. `OnlineAccountService`.
9. Menu/UI (+ tests de `AccountMenuRules`).
10. Plantilla del secreto + `.gitignore`/`ignore.conf`.

**scene-builder:** §7. **reviewer:** CLAUDE.md + sin logs de tokens, `if` con códigos `static readonly`, `_lifetime` tras `await`, sin `ForceLink`. **QA gates:** G1 compila + EditMode; G2 sin secreto → botón oculto; G3 link conserva PlayerId y stats; G4 cerrar sesión → invitado nuevo; G5 volver con la misma cuenta → switch; G6 access_denied y timeout; G7 salir de Play durante la espera; G8 MPPM con dos cuentas; G9 build Windows sin aviso de firewall; G10 reiniciar build entra como Google sin navegador.

**Pasos manuales:**
- Google Cloud Console: Branding, Audience External en Testing con test users, Client «Desktop app». Client ID → `GoogleAuthSettings.asset`; secret → asset local.
- UGS Dashboard: Player Authentication → Identity providers → Google con ese Client ID, en el entorno de `NetworkSettings` («dev»).

## 11. Fuera de alcance
Desvincular Google (UI), confirmación antes del switch, mostrar el email (no se guarda PII), Android.
