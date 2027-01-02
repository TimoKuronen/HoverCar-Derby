# Authority model

Authority assigns each piece of state to either the **server** (referee) or the **owning client** (player). HoverCar Derby uses a **hybrid** split: responsive driving on the client, trusted combat and scoring on the server.

## Authority table

| Concern | Authority | Notes |
|---------|-----------|-------|
| Movement / transform | Owning client, bounded by the server | `HoverCarMover` + `ClientNetworkTransform`; `ServerMovementGuard` checks speed and position |
| Bot movement | None | Bots are stationary targets; their input service returns no steering, gas or brake |
| Collisions / damage | Server, from its own contact or an owner report | `ServerPhysicsCollisionHandler` resolves the hit, `CollisionDamageApplier` and `CollisionForceApplier` carry it out; health via NetworkVariable |
| Score | Server | `ScoreManager` awards points from `DamageDealtEvent` / collectibles into the car's replicated `PlayerController.Score` until the round is completed |
| Join approval | Server | `NetworkServer.ApprovalCheck` applies `JoinApproval`: a client needs a well-formed payload and an auth id no connected player holds. The auth id is the one the client declares |
| Match phases / timer | Server | `GameManager` NetworkVariables, written by `MatchFlow`: it runs the phases up to play and ends the round at the replicated deadline |
| Collectible consumption | Server | Server marks processed; clients observe |
| VFX / audio | Presentation | EventBus / ClientRpc — not gameplay-authoritative |
| HUD scoreboard, results, victory camera | Local, from the replicated score | `ScoreDisplayPresenter` follows each car's score; results and victory camera use the `ScoreManager` ranking |

## Why this split

| If movement were fully server-authoritative | If damage were client-authoritative |
|---------------------------------------------|-------------------------------------|
| Steering waits for RTT; mushy mobile feel | Players can fake damage or invulnerability |
| Higher server CPU for physics | Scores and win condition become meaningless |

Derby scoring needs trust. Driving needs responsiveness.

## Participant identity

Gameplay identifies a car by its `NetworkObjectId`: damage attackers and victims, collision pairs, score, readiness, HUD rows and results. Client ids identify connections only, in join approval, ownership checks and disconnects. The local player's car is the object Netcode registers as the local player object.

A bot is a separate network prefab, a variant of the same base car as the player car, with `BotPlayerController` on it, so every peer recognizes it. The server owns bots, and they are not player objects.

## Server path (damage)

1. A car contact reaches the server either from its own physics callback or from the owning client through `ReportCollisionServerRpc`.
2. An owner report passes `CollisionReportRules` first. Its numbers must be finite, both speeds within the cars' cap (`HoverCarMover.SpeedCap`, scaled by a tolerance), and the impact no larger than the speeds explain. The contact point must lie near both cars as the server sees them, and the contact normal must be unit length and face the other car. The push direction is not reported; the server derives it from the two car positions. A rejected report is logged and dropped.
3. A pair cooldown (`CollisionDeduplicator`) processes one physical hit once.
4. `CollisionDamageCalculator` computes damage on the server.
5. Server applies damage (NetworkVariable health), reduced by the car's endurance (`CarData`).
6. Server raises `DamageDealtEvent`.
7. `ScoreManager` adds the points to the attacker's replicated score; HUD updates via presenters.

Health and score are written only by the server.

## Client path (movement)

1. Owner reads input and applies hover forces in `FixedUpdate`.
2. `ClientNetworkTransform` replicates transform to peers.
3. Bots use the same mover on the server with an inert input service (`BotPlayerController`), so they stay in place.

## Server movement check

`ServerMovementGuard` runs on the server for every client-owned car. The host's own car is exempt, and bots do not carry the component.

1. The server samples the replicated transform every quarter second and compares it with the last accepted position.
2. Horizontal speed above the car's cap (`HoverCarMover.SpeedCap`, scaled by a tolerance for collision impulses and network smoothing) is rejected. Vertical speed is not limited.
3. A position outside the play volume is rejected. The volume is the `MapData` rectangle plus a horizontal margin, with a vertical band around the map's ground heights.
4. A rejected sample sends the owner back to the last accepted position through the same owner-side teleport used for spawning (`CarTeleportReceiver.TeleportClientRpc`), and the check pauses briefly while the snap-back arrives.
5. Repeated rejections inside a time window disconnect the client, which covers a client that ignores the snap-back.
6. Spawn and respawn teleports are announced to the guard (`ExpectTeleport`), so the owner's jump to the spawn point is accepted when it arrives near the announced target.

The speed, bounds and window rules are plain C# in the `Limekicker.MovementAuthority` assembly (`MovementRules`, `MovementViolationLog`).

## Respawn

`CarRespawnSequence` runs on the server when a car is destroyed. The server picks the spawn point farthest from the other cars, repairs the car and tells the owner to finish the respawn: the owner snaps its camera and performs the hop, because it holds authority over the transform.

## Key files

- `Scripts/Networking/Client/ClientNetworkTransform.cs`
- `Scripts/Player/HoverCarMover.cs`
- `Scripts/Player/BotPlayerController.cs`
- `Scripts/Player/ServerMovementGuard.cs`
- `Scripts/Player/CarTeleportReceiver.cs`
- `Scripts/Car/CarRespawnSequence.cs`
- `Scripts/Player/Authority/MovementRules.cs`
- `Scripts/DamageSystem/ServerPhysicsCollisionHandler.cs`
- `Scripts/DamageSystem/CollisionReportValidator.cs`
- `Scripts/DamageSystem/CollisionDamageApplier.cs`
- `Scripts/DamageSystem/CollisionForceApplier.cs`
- `Scripts/DamageSystem/Decision/CollisionDamageCalculator.cs`
- `Scripts/DamageSystem/Decision/CollisionReportRules.cs`
- `Scripts/DamageSystem/CarDamageManager.cs`
- `Scripts/GameFlow/ScoreManager.cs`
- `Scripts/GameFlow/GameManager.cs`