# Kabooom with Boomers

Brawl Stars-like game in Unity 6. This README describes the map system and how it is wired together.

## Project layout

```
Assets/
  _Project/
    Configs/
      Mode_3v3.asset
      Mode_FFA10.asset
      Heroes/
        Hero_Knight.asset
        Hero_Barbarian.asset
        Hero_Rogue.asset
        Hero_RogueHooded.asset
        Hero_Mage.asset
        Hero_Ranger.asset
        Hero_SkeletonMage.asset
    Animations/
      HeroAnimator.controller
    Prefabs/
      Heroes/
        Knight.prefab
        Barbarian.prefab
        Rogue.prefab
        Rogue_Hooded.prefab
        Mage.prefab
        Ranger.prefab
        Skeleton_Mage.prefab
    Scenes/
      Battle.unity
    Scripts/
      Game/
        GameModeConfig.cs
        HeroDefinition.cs
        GameSession.cs
        PlayerSpawner.cs
        PlayerIdentity.cs
        SpawnPoint.cs
        BotBrain.cs
        Shooter.cs
        PlayerShooting.cs
        Bullet.cs
        CameraFollow.cs
        Health.cs
        GrassStealth.cs
        ZoneController.cs
        MatchController.cs
        LoadingScreen.cs
        PlayerController.cs
        PlayerInput.cs
        Editor/
          HeroEditorTools.cs
          KayKitHeroBuilder.cs
      Map/
        MapGrid.cs
        MapGenerator.cs
        MapBuilder.cs
        MapDefinition.cs
        MapManager.cs
        MapNavMesh.cs
        MapQuery.cs
        TileZone.cs
        GrassFader.cs
        Editor/
          MapEditorTools.cs
      UI/
        BattleUI.cs
        UiModels.cs
        LobbyView.cs
        HeroSelectView.cs
        MapSelectView.cs
        BattleHudView.cs
        MatchResultView.cs
        LoadingView.cs
        HeroPreviewStage.cs
        Editor/
          BattleUiSetup.cs
    UI/
      PanelSettings.asset
      UnityDefaultRuntimeTheme.tss
      Portraits/
      Lobby/
      HeroSelect/
      MapSelect/
      BattleHud/
      MatchResult/
      Loading/
  Maps/
    Boomer3v3_Layout.asset
    Gen3v3.asset
    FFA_Maze.asset
    FFA_Canyon.asset
    FFA_Symmetric.asset
```

Editor scripts (`MapEditorTools.cs`, `HeroEditorTools.cs`, `KayKitHeroBuilder.cs`, `BattleUiSetup.cs`) must stay inside folders named `Editor`, otherwise player builds fail.

## How it works

```
MapDefinition  --(layout text or generator params + seed)-->  MapGrid  --MapBuilder-->  scene objects
```

1. **MapDefinition** (ScriptableObject) describes one map. Source is either `Layout` (hand-drawn text) or `Generated` (generator parameters).
2. **MapGrid** is pure data: a grid of `Tile` values plus a list of spawn cells. It has no Unity types, so the same code can run on a server.
3. **MapGenerator** turns generator parameters and a seed into a `MapGrid`. Same seed always gives the same map on every platform.
4. **MapBuilder** turns a `MapGrid` into scene objects under a root called `BoomMap`: merged meshes per tile type, merged box colliders, floor collider, invisible boundary walls, `SpawnPoint` objects and the overview camera.
5. **MapManager** glues it together. It reads the map from `GameModeConfig.map`, builds it in `Awake` (in Play mode asynchronously with `LoadingScreen` when `showLoadingScreen` is enabled), configures `ZoneController` or `MatchController`, and can rebuild everything with `NewMatch()`.
6. **PlayerSpawner** finds the `SpawnPoint` objects and spawns players.

## Scene setup

1. Create an empty object named `Game`.
2. Add `Map Manager` and `Player Spawner` to it.
3. Assign the same `GameModeConfig` asset to both.
4. Press Play. To preview without Play: component menu on `Map Manager` -> `Build Map`.

First time in a new project: `Tools -> Boomer -> Create Default Maps` creates the five default maps in `Assets/Maps`.

## Game modes

`GameModeConfig` holds the mode, the map and the player counts.

- `TeamMatch`: `Team Count`, `Players Per Team`. Teams get their spawns from the map. `MapManager` attaches `MatchController`, which runs a pre-match `countdownSeconds` countdown, tracks kills per team up to `killsToWin`, and ends the match when `matchDuration` expires.
- `FreeForAll`: `Free For All Players`. Uses spawns that belong to no team.

For generated maps the player counts and mode are copied from the config into the generator, so changing the config is enough.

## Seeds

- `Map Manager -> Seed = 0`: new random map every time.
- `Seed = N`: always the same map.
- `Last Seed` shows the seed of the last built map. Copy it into `Seed` to repeat that map.
- `NewMatch(seed)` builds a new map and respawns players. Pass `0` for random, or a seed received from a server so every client gets the same map.

## Layout text format

One character per cell, row 0 is the top of the map. Short rows are padded with `.`. Lines starting with `//` are ignored.

| Char | Tile | Notes |
|------|------|-------|
| `.` | Empty | |
| `G` | Grass | trigger, hides the player |
| `C` | Crate | blocks |
| `O` | Power crate | blocks, will hold power cubes |
| `B` | Barrel | blocks |
| `R` | Red block | blocks |
| `S` | Steel | blocks |
| `W` | Water | blocks movement, bullets should pass |
| `V` | Wagon | blocks |
| `x` | Flower | decoration, no collider |
| `J` | Jump pad | trigger |
| `*` | Objective | trigger, center target |
| `1`-`9` | Spawn, team 0, slot 0-8 | |
| `a`-`i` | Spawn, team 1, slot 0-8 | |
| `P` | Spawn, free for all | slots numbered in reading order |

## Generator parameters (MapGenParams)

Counts are per symmetry source, so with 4-way symmetry every blob and rectangle appears 4 times.

| Field | Meaning |
|-------|---------|
| `cols`, `rows` | map size |
| `symmetry` | `None`, `MirrorX`, `MirrorY`, `Rotate180`, `MirrorXY`, `Rotate90` (square maps only) |
| `spawnClearRadius` | empty area kept around every spawn |
| `grassBlobs`, `grassSize` | number of grass patches and steps per patch |
| `waterBlobs`, `waterSize` | same for water |
| `crateRects`, `crateMin`, `crateMax` | crate clusters and their side length range |
| `wallRects`, `wallMin`, `wallMax` | red block clusters |
| `steelLines`, `steelLength` | straight steel walls |
| `barrels`, `powerCrates`, `jumpPads`, `flowers` | single tiles scattered around |
| `centerObjective`, `objectiveRadius` | objective tile in the center with a cleared area |

Generation order: spawns, objective, water, red blocks, steel, crates, grass, scattered singles, connectivity repair.

Connectivity repair: after generation, a shortest path from the first spawn to every other spawn and to the objective is checked. Blocking tiles on that path are removed, so nobody is walled in.

Team maps work best with `Rotate180` or `MirrorY`, so both teams get mirrored spawns.

## Baking a generated map

Right click a generated `MapDefinition` -> `Bake generated map into layout`. It turns the current result (from `Bake Seed`, or random if 0) into a hand-editable layout.

## Adding a new tile type

1. Add a value to `Tile` in `MapGrid.cs`.
2. Map it to a character in `FromChar` and `ToChar`.
3. Add it to `BlocksMovement` if it blocks players.
4. Add its look in `TryGetStyle` and its collider in `ColliderInfo` in `MapBuilder.cs`.
5. Optionally let the generator place it in `MapGenerator.cs`.

## Reading tiles from gameplay code

Collider objects under `BoomMap/Colliders` have a `TileZone` component with the tile type. Use it to detect grass, water, jump pads and the objective from triggers and raycasts.

## NavMesh

`MapNavMesh` builds a NavMesh at runtime right after the map is built (`MapManager.buildNavMesh`). No AI Navigation package is needed, only the built-in NavMesh API.

- The floor is one walkable box. Every blocking tile (crates, barrels, walls, water, wagon) is merged into rectangles and added as a "Not Walkable" modifier volume.
- Grass, jump pads and the objective stay walkable.
- Agent radius is `GameModeConfig.playerRadius + 0.05`, so 1-cell corridors stay passable.
- `MapNavMesh.Ready` tells bots the NavMesh exists. `MapNavMesh.TryRandomPoint` returns a random walkable point.
- The NavMesh is rebuilt on every map rebuild and removed when `MapManager` is destroyed.

## Fighters, heroes, humans and bots

`HeroDefinition` (ScriptableObject) defines a hero's role, `CombatType` (`Melee` or `Ranged`), `maxHp`, `walkSpeed`, capsule dimensions, `damage`, `range`, `fireCooldown`, `bulletSpeed`, `staminaSlots`, `staminaRegenSeconds`, `superCooldown`, optional `visualPrefab` and `portrait`. Use `Tools -> Boomer -> Create Default Heroes` to generate the 7 default heroes (`Knight`, `Barbarian`, `Rogue`, `Rogue Hooded`, `Mage`, `Ranger`, `Skeleton Mage`) in `Assets/_Project/Configs/Heroes`, and `Tools -> Boomer -> Build KayKit Heroes` to build their prefabs, `HeroAnimator.controller` and Idle PNG portraits from `Assets/KayKit`.

`PlayerSpawner` builds every fighter from its assigned `HeroDefinition` (selected hero for the human, random from `GameModeConfig.heroes` for bots):

1. Create the fighter (`hero.visualPrefab`, `GameModeConfig.playerPrefab`, or a default capsule on an empty root with its pivot at the feet), facing across the arena toward the center.
2. In `TeamMatch`, the human player is randomly assigned to team 0 or team 1 on each match start.
2. Make sure it has `CharacterController`, `PlayerIdentity` (with `hero`), `Health` (with HP number, foot ring, and human-only stamina bars) and `Shooter`.
3. If the spawn index equals `GameModeConfig.humanIndex`: tag `Player`, add `PlayerController` and `PlayerShooting`, remove any bot components. `PlayerSpawner.Human` points to it.
4. Otherwise: add `BotBrain` (it brings a `NavMeshAgent`), remove `PlayerController`, tag stays `Untagged`.

Spawn index order: team 0 players first, then team 1. In free for all it is the spawn slot order. `humanIndex = -1` makes everyone a bot.

`PlayerIdentity.All` is a registry of every living fighter. `IsEnemyOf` compares team ids. In free for all every fighter has its own team id.

`BotBrain` currently does: find the nearest living enemy in `detectRange`, chase it until `stopDistance`, otherwise roam to random NavMesh points. It uses the NavMeshAgent only for pathing and moves with the `CharacterController`.

## Camera

`CameraFollow` lives on the Main Camera. If `MapManager.setupCamera` is on, `MapBuilder` adds it automatically, so there is nothing to attach by hand (add it manually only to tune values before Play). It finds the human fighter by itself (`PlayerSpawner.Human`, then the `Player` tag) and follows it. The Console prints `CameraFollow: following <name>` when it locks on, and a warning if no target appears for 3 seconds.

- `pitch`, `distance`, `fieldOfView`: how close and how steep the view is. Smaller `distance` = closer camera.
- `margin`: how far from the map edge the camera focus may go, so the void behind the map stays out of view.
- Map size is taken from `MapManager.CurrentGrid`, `fallbackMapHalfSize` is used only before a map exists.
- With no human (`humanIndex = -1`) the camera shows the whole map (`overviewWithoutTarget`).
- `MapBuilder` only sets the background color and makes sure `CameraFollow` exists, it never moves the camera itself.
- `CameraFollow` automatically sets camera yaw to `180°` when the human spawns on the upper half (`z > 0.5`), so your team always plays bottom-to-top (`PlayerController` moves relative to the camera).
- In Free For All mode, `CameraFollow` supports spectator mode (`SetSpectateTarget`, `ClearSpectate`) with a smooth zoom-out (`spectatorDistanceBonus`), following the player's killer (and chaining to subsequent killers) until the match finishes.

## Combat

- `Shooter` handles both `Ranged` (`Bullet`) and `Melee` (115° forward arc with obstacle checks and slash visual) attacks, attack stamina (`staminaSlots`, `staminaRegenSeconds`), and the Super ability (`superCooldown`, accelerated by `+1.5s` per enemy hit).
- `Bullet` is created from code, no prefab. Every frame it sphere-casts along its path. It ignores triggers (grass, jump pads), water, the shooter and teammates. It is stopped by walls, crates and map bounds, damages the first living enemy it meets, and notifies `Shooter.NotifyEnemyHit()`.
- There is no friendly fire: a bullet passes through teammates.
- `PlayerShooting` (human): hold LMB to show a ground aim indicator (beam clipped by walls for ranged, sector for melee; RMB cancels) and release to fire; quick-tap LMB or press `Space` for Quick-Fire (auto-aims nearest visible enemy in range, or fires forward); press `Q` (or click the HUD Super button) to use Super.
- `BotBrain` attacks when the target is in range and `Shooter.HasLineOfFire` says nothing solid is in the way, using Super when ready. `aimErrorDegrees` makes bots miss a little.
- `BotBrain` does not stand still in a fight: inside `stopDistance` it strafes sideways (flipping direction at random or when blocked) and keeps its distance, and it sidesteps incoming enemy bullets. `dodgeChance` is the share of bullets a bot reacts to, lower it for easier bots.
- `PlayerSpawner` sets `Health.respawnOnDeath` to true only in team matches. In free for all a dead fighter is destroyed.

## Grass

Grass is decided from the map grid, not from physics triggers. `MapQuery` converts a world position to a cell, `MapManager` gives it the current grid.

- `GrassStealth` is on every fighter. A fighter is concealed when it stands on a grass cell.
- A concealed fighter is visible to an observer only if: they are on the same team, or the observer is within `revealRadius` (2.5), or the fighter shot or took damage in the last `actionRevealTime` seconds.
- On screen, renderers and the health bar of a concealed enemy are switched off. The viewer is the living human fighter. If the human is dead, everyone is shown.
- Bots and the human auto-aim use the same rule, so nobody targets what they cannot see. Bullets still fly through grass and hit what is inside.
- Grass is drawn at `playerHeight + MapBuilder.GrassHeightMargin` so fighters standing in it still show above it.
- `GrassFader` fades grass chunks around visible fighters (`fadeRadius`, `fadeFalloff`, `fadedAlpha`, `fadeSpeed`) using `MapManager.grassFadeMaterial` (or a generated transparent material).

## UI & Battle flow

- `BattleUI` (UI Toolkit) runs the unified flow in `Assets/_Project/Scenes/Battle.unity`: `LobbyView` → `HeroSelectView` → `MapSelectView` → `LoadingView` → `BattleHudView` → `MatchResultView`.
- Use `Tools -> UI -> Setup Battle UI` to wire `PanelSettings.asset`, all UI Toolkit views, the 7 `HeroDefinition` assets and the 5 `MapDefinition` assets onto `BattleUI`.
- `HeroPreviewStage` renders a live 3D `Idle` preview of the selected hero in `LobbyView`, while `HeroSelectView` and `BattleHudView` use the generated `portrait` textures.
- `BattleHudView` shows the scoreboard/timer, countdown/fight banner, hero HP, clickable `SUPER [Q]` button, live Kill Feed (`Health.Killed`), and FFA spectator bar (`SPECTATING` + `LEAVE`).
- `LoadingScreen` remains as an IMGUI fallback when `BattleUI` is not present in a scene.

## Gas zone

`ZoneController` runs only in free for all mode (`MapManager.useZone`). `MapManager` adds it to its own object and calls `Begin` after every map build, `Stop` in other modes. Add the component by hand if you want to tune it in the Inspector first.

- Stages: wait `firstDelay`, then shrink for `shrinkTime`, pause `pauseTime`, repeat `stages` times down to `finalHalfSize`. The final center is random.
- Every `tickInterval` seconds every living fighter outside the zone takes `baseDamage + damagePerStage * (stage - 1)`.
- The human sees a red pulse when outside the zone and a 2-second status notice (`showHud`) whenever a new zone phase begins, positioned below the top scoreboard.
- Bots outside the zone walk back to its center, roam only inside it and ignore targets outside it.
- Starting the zone only happens in Play mode.

## Known limitations

- Bots chase, strafe, dodge bullets, shoot and avoid the gas. They do not retreat at low health or hide in grass on purpose.
- Shooting input is mouse and keyboard only. Touch controls are not implemented.
- Objective, jump pads and power cubes are only placed on the map, gameplay is not implemented.
- Materials are created at runtime. If they look pink, assign a URP Lit material to `Map Manager -> Base Material` (and a transparent URP Lit material to `Grass Fade Material`).
- Layout text supports up to 2 teams and 9 slots per team.

## Code archive

Use the root `Makefile` to package the project:

- `make archive` — creates `kabooom-code-YYYYMMDD-HHMM.zip` with `Assets/_Project/Scripts`, `Assets/_Project/UI`, `Assets/_Project/Configs`, `README.md` and `Makefile`.
- `make full-archive` — creates `kabooom-full-YYYYMMDD-HHMM.zip` excluding `Library/`, `Temp/`, `Obj/`, `Logs/`, `Build/`, `UserSettings/` and `.git/`.
- `make clean` — removes generated `kabooom-*.zip` files.
