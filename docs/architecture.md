# Architecture

HoverCar Derby is a Unity 6.3 LTS demolition-derby prototype focused on **Netcode for GameObjects (NGO)** and **Unity Gaming Services** (Auth, Multiplayer Services sessions). Networking and session design are the primary concern.

## Folder map

```
Assets/Limekicker/
├── Scenes/                 NetBootstrap, MainMenu, PlayScene
├── Prefabs/                Cars, HUD, collectibles (no scripts)
├── Settings/               NGO default prefabs, Input System assets
├── Scripts/
│   ├── GameFlow/           Match orchestration, score, timer, pause
│   │   └── Roster/         Who takes part and who is ready (own assembly)
│   ├── Networking/         Connection, host/client/server, UGS services
│   │   ├── Client/SignIn/  Sign-in retry policy (own assembly)
│   │   ├── Session/        Guard that allows one host or join at a time (own assembly)
│   │   └── Shared/         UserData and join approval rules (own assembly)
│   ├── Player/             Movement, controller, bots, spawn, input, server movement guard
│   │   ├── Authority/      Movement rules (own assembly)
│   │   └── Spawning/       Respawn point selection (own assembly)
│   ├── Car/                Car lifecycle, colors, hover physics, per-car driving values (`CarData`)
│   │   └── Stats/          Car stat multipliers (own assembly)
│   ├── DamageSystem/       Collisions, health, VFX, damage numbers
│   │   ├── Decision/       Damage, deduplication and score rules (own assembly)
│   │   └── Pooling/        Instance reuse for impact effects and damage numbers (own assembly)
│   ├── Collectibles/       Pickups and spawner (spawns on ground inside the map bounds)
│   ├── Map/                MapData: play area size and ground height band
│   ├── GameStates/         Cinematic, countdown, play, completion, IGameState
│   ├── EventBus/           Decoupled local events
│   ├── Core/               Shared helpers, small utilities
│   ├── DI/                 VContainer lifetime scopes
│   ├── UI/
│   │   ├── Bootstrap/      Presenter composition roots (menu + play HUD)
│   │   ├── Input/          Touch driving controls
│   │   ├── Presenters/
│   │   ├── Views/
│   │   ├── Leaderboard/
│   │   └── Lobby/          Session browser view and rows
│   ├── Audio/              Cues, AudioService
│   ├── Cameras/            Cinemachine, dolly intros
│   ├── Debug/              Dev toggles, round timing and car shortcuts, multi-instance join code hand-off
│   └── Editor/             Custom inspectors and drawers
├── Scriptables/            Map data, car data, audio cues
└── Tests/                  Edit-mode tests
```

Art and VFX under `Assets/JMO Assets` and `Assets/JC_LP_MegaCity` are third-party packs.

## Scenes

| Scene | Role |
|-------|------|
| `NetBootstrap` | App entry; holds the `NetworkManager` (NGO + Unity Transport); signs the player in, with a retry button when that fails; loads the menu |
| `MainMenu` | Host, join by code, session browser |
| `PlayScene` | Arena, GameManager, match loop |

## Runtime flow

```mermaid
flowchart TD
    A[NetBootstrap] --> D[Root container: session services]
    D --> E[UGS Auth]
    E --> F[MainMenu]
    E -- failed --> R[Retry button]
    R --> E
    F --> G[Host / Join by code / Join from browser]
    G --> H[PlayScene]
    H --> I[GameManager phases]
    I --> J[Cinematic to Countdown to Play to Completion]
```

## Naming: session managers vs match GameManager

| Name | Role |
|------|------|
| `GameManager` (PlayScene) | Match/race state machine; holds the replicated phase that `MatchFlow` writes on the server |
| `ClientGameManager` | Client session: sign-in, session join |
| `HostGameManager` | Host session: session create (starts the host), scene load, lock |
| `SessionExit` | End of a session and return to the menu, for host and client |
| `SessionFlow` | Session actions for the UI, on top of the three above |

## Session actions

Services are injected; nothing looks up a session object. The UI uses `SessionFlow`. `GameManager` and `PlayerSpawnManager` use `HostGameManager`, which owns the session lock and the network server.

### SessionFlow

| Member | Purpose |
|--------|---------|
| `HostAsync()` | Create session over Relay, start host |
| `JoinByCodeAsync(code)` | Join session by code |
| `QueryAvailableAsync(count)` | List public sessions that are neither full nor locked |
| `JoinByIdAsync(id)` | Join a listed session |
| `LeaveAsync()` | Stop the network and load MainMenu, through `SessionExit`; completes when the session is closed |
| `IsReady` | The player is signed in |
| `IsBusy`, `BusyChanged` | A host or join is in progress; a second one is refused |
| `HostJoinCode` | The join code while hosting |

### Match actions

| Call | Purpose |
|------|---------|
| `MatchRestarter.Restart()` | Despawn all cars, then reload PlayScene for rematch (host NGO / client local); collectibles are destroyed with the scene |
| `HostGameManager.LockSessionAsync()` | Host only: stop new players from joining |

### Session services

`BootstrapLifetimeScope` is the root container and lives for the whole run. It owns `SessionFlow`, `SessionExit`, `HostGameManager`, `ClientGameManager`, the `GameSessionService` the managers share, and `LocalPlayerProfile`, which holds the player name and builds the identity sent to a host. The managers share one session service, so one game instance is in one session at a time. Creating or joining a session first waits until the previous one is closed.

`SessionExit` is the one place that ends a session and loads the menu. It listens to `NetworkManager.OnClientStopped`, which Netcode raises once per stop on host and client, whatever the cause. A stop the game asked for (leaving, or cleaning up after a failed join) is silent. Any other stop, such as a lost connection, a kick or the host leaving, shows one notification, closes the session, releases the host's network server and loads the menu.

`NetBootstrapLifetimeScope` injects `ClientGameManager` and `SessionExit` into `ApplicationController`, which signs the player in and loads the menu. `SignInView` shows the progress. When Unity Services or the sign-in fails, it shows a message and a retry button, and each retry runs the whole sign-in again.

## PlayScene menus

| Menu | View | Presenter |
|------|------|-----------|
| Pause (resume, leave, open/close) | `PauseMenuView` | `PauseMenuPresenter` |
| Round results | `RoundResultsView` | `RoundResultsPresenter` |
| Live scoreboard | `ScoreDisplayView` | `ScoreDisplayPresenter` |

Composition root: `GameUiPresenterBootstrap` (registered in `GameLifetimeScope`). The on-screen pause button opens pause; the resume button or pause toggle closes it. Leave calls `SessionFlow.LeaveAsync()`; rematch calls `MatchRestarter`. On the host, the composition root also announces the join code when the scene starts.

## MainMenu

| Concern | View | Presenter |
|---------|------|-----------|
| Host / join by code | `MainMenuView` | `MainMenuPresenter` |
| Session browser | `LobbiesView` | `LobbiesPresenter` |

Composition root: `MenuUiPresenterBootstrap` (registered in `MenuLifetimeScope`). Session calls go through `SessionFlow` only. Both presenters follow its busy state, so the two views lock together.

## Key systems

| Question | Start here |
|----------|------------|
| Host / join | `MainMenuView` / `MainMenuPresenter` → `SessionFlow` → Host/Client game managers |
| Session browser | `LobbiesView` / `LobbiesPresenter` → `SessionFlow` |
| Player spawn | `PlayerSpawnManager` follows users joining and leaving on the server; `CarSpawner` gives each car its spawn point, player index, name and roster entry; cars are built by `CarFactory` |
| Respawn | `CarRespawnSequence` on the car runs the steps; `CarRespawner` finds the spawn point with `SpawnSelection` (`Limekicker.Spawning` assembly) |
| Car teleport | `CarTeleporter` orders it on the server for spawn and respawn; `CarTeleportReceiver` carries it out on the owning client |
| Car identity | `PlayerController`: replicated name, index and score. `CarManager` holds the car's stats and connects its health to hovering, effects and pickups |
| Cars in the scene | `PlayerTracker`, one per game scene, filled when a car spawns on any peer; injected into scoring, spawning, collectibles and the scoreboard |
| Movement check | `ServerMovementGuard`; rules in `MovementRules` and `MovementViolationLog` (`Limekicker.MovementAuthority` assembly) |
| Round start/end | `MatchFlow` runs the phases on the server and ends the round in one place, when server time reaches the replicated deadline; `GameManager` holds the replicated phase and timing and enters the matching `GameStates/*` on every peer |
| Participants and readiness | `ParticipantRoster` (`Limekicker.MatchRoster` assembly), one per game scene; `CarSpawner` registers cars and owners report ready through `GameManager` |
| Countdown and round clock | `MatchTimer`, derived from server time on every peer; read by the countdown and time views and the countdown sounds |
| Pause | `MatchPauseController` via `IGameManager.TogglePause` |
| Car collisions | `ServerPhysicsCollisionHandler` detects contacts, takes owner reports and resolves each hit once; `CollisionReportValidator` checks reports, `CollisionDamageApplier` deals damage and `CollisionForceApplier` pushes the cars apart |
| Car health and damage numbers | `CarDamageManager`: replicated health, endurance and the damage number call to every peer |
| Car presentation | `CarVFX`, `CarColorPainter` and `PlayerAudioPlayer`, each on a child of the car; `PlayerAudioPlayer` hears contacts through `ServerPhysicsCollisionHandler.OnContact` |
| Damage rules | `CollisionDamageCalculator`, owner report checks in `CollisionReportRules`, repeat suppression in `CollisionDeduplicator` (`Limekicker.DamageDecision` assembly) |
| Score | `ScoreManager` + `DamageDealtEvent`; points held in the replicated `PlayerController.Score`, points and ranking rules in `ScoreRules` (`Limekicker.DamageDecision` assembly); no points are awarded once the round is completed |
| PlayScene menus | `GameUiPresenterBootstrap`, pause / round-results presenters |
| Session leave / rematch | `SessionFlow.LeaveAsync` / `MatchRestarter` |
| Player notifications | `SessionNotifications` + `NotificationConsoleView` |
| Debug log panel | `RuntimeConsoleView` |

## Car creation

`GameLifetimeScope` holds the player and bot prefabs, and `CarFactory` creates every car through that scope's container. The server calls it directly from `CarSpawner`. On clients, Netcode calls the prefab handlers the factory registers when PlayScene loads. Car components therefore receive input, audio, match state and effect pools before they awake, on every peer. The handlers are removed with the scene.

The car root holds simulation and networking. Children hold presentation (`Effects`, `Visuals`, `Audio`), the body colliders (`Colliders`) and the hover points. Car scripts on one car reach each other through references assigned in the prefab.

## Prefabs (high level)

| Prefab | Purpose |
|--------|---------|
| `Hovercar/Hover Car` | Base car with everything player cars and bots share |
| `Hover Car_Player Variant` | Networked player car: adds `ServerMovementGuard` and a follow camera |
| `Hover Car_Bot Variant` | Server-owned bot car: adds `BotPlayerController` |
| `GameManager` | Match flow (NetworkBehaviour) |
| `GameUiCanvas` | HUD, pause/settings/results, scoreboard; `GameplayHudPresenter` toggles driving HUD by match state |
| `Prefabs/UI/RuntimeConsolePanel` | Error/exception log UI |
| `Prefabs/UI/NotificationConsolePanel` | Player-facing session messages |

## Session formation

The host creates a session with Relay networking; the SDK starts the NetworkManager as host and returns a join code. Clients join by that code or from the session browser, which lists public sessions that are neither full nor locked; the SDK starts the NetworkManager as client. The browser is a view and presenter pair (`LobbiesView`, `LobbiesPresenter`) behind `ILobbiesView`. The presenter queries through `SessionFlow` and holds a refresh cooldown because the query is rate limited. `SessionFlow` refuses to host or join while another host or join is in progress. The host locks the session when the countdown starts.

Related: [authority.md](authority.md)