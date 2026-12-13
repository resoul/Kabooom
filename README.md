# Kabooom with Boomers

Brawl Stars-like game in Unity 6. This README describes the map system and how it is wired together.

## Project layout

```
Assets/
  _Project/
    Scripts/
      Game/
        GameModeConfig.cs
        PlayerSpawner.cs
        PlayerIdentity.cs
        SpawnPoint.cs
        BotBrain.cs
        Health.cs
        PlayerController.cs
        PlayerInput.cs
      Map/
        MapGrid.cs
        MapGenerator.cs
        MapBuilder.cs
        MapDefinition.cs
        MapManager.cs
        MapNavMesh.cs
        TileZone.cs
        Editor/
          MapEditorTools.cs
    Configs/
      Mode_3v3.asset
      Mode_FFA10.asset
  Maps/
    Boomer3v3_Layout.asset
    Gen3v3.asset
    FFA_Maze.asset
    FFA_Canyon.asset
    FFA_Symmetric.asset
```

`MapEditorTools.cs` must stay inside a folder named `Editor`, otherwise player builds fail.

## How it works

```
MapDefinition  --(layout text or generator params + seed)-->  MapGrid  --MapBuilder-->  scene objects
```

1. **MapDefinition** (ScriptableObject) describes one map. Source is either `Layout` (hand-drawn text) or `Generated` (generator parameters).
2. **MapGrid** is pure data: a grid of `Tile` values plus a list of spawn cells. It has no Unity types, so the same code can run on a server.
3. **MapGenerator** turns generator parameters and a seed into a `MapGrid`. Same seed always gives the same map on every platform.
4. **MapBuilder** turns a `MapGrid` into scene objects under a root called `BoomMap`: merged meshes per tile type, merged box colliders, floor collider, invisible boundary walls, `SpawnPoint` objects and the overview camera.
5. **MapManager** glues it together. It reads the map from `GameModeConfig.map`, builds it in `Awake` (before `PlayerSpawner.Start`) and can rebuild it with `NewMatch()`.
6. **PlayerSpawner** finds the `SpawnPoint` objects and spawns players.

## Scene setup

1. Create an empty object named `Game`.
2. Add `Map Manager` and `Player Spawner` to it.
3. Assign the same `GameModeConfig` asset to both.
4. Press Play. To preview without Play: component menu on `Map Manager` -> `Build Map`.

First time in a new project: `Tools -> Boomer -> Create Default Maps` creates the five default maps in `Assets/Maps`.

## Game modes

`GameModeConfig` holds the mode, the map and the player counts.

- `TeamMatch`: `Team Count`, `Players Per Team`. Teams get their spawns from the map.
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

## Fighters, humans and bots

`PlayerSpawner` builds every fighter the same way, then decides the role:

1. Create the fighter (`GameModeConfig.playerPrefab`, or a default capsule on an empty root with its pivot at the feet).
2. Make sure it has `CharacterController`, `PlayerIdentity` and `Health`.
3. If the spawn index equals `GameModeConfig.humanIndex`: tag `Player`, add `PlayerController`, remove any bot components. `PlayerSpawner.Human` points to it.
4. Otherwise: add `BotBrain` (it brings a `NavMeshAgent`), remove `PlayerController`, tag stays `Untagged`.

Spawn index order: team 0 players first, then team 1. In free for all it is the spawn slot order. `humanIndex = -1` makes everyone a bot.

`PlayerIdentity.All` is a registry of every living fighter. `IsEnemyOf` compares team ids. In free for all every fighter has its own team id.

`BotBrain` currently does: find the nearest living enemy in `detectRange`, chase it until `stopDistance`, otherwise roam to random NavMesh points. It uses the NavMeshAgent only for pathing and moves with the `CharacterController`.

## Known limitations

- Water blocks players, but bullets are not yet ignoring it. Needs a layer or a `TileZone` check in projectile code.
- Bots do not shoot yet and have no line of sight check.
- Grass hiding (`BushStealth`) still expects a `Bush` component and does nothing on generated maps.
- Objective, jump pads and power cubes are only placed on the map, gameplay is not implemented.
- The camera set up by `MapBuilder` is an overview camera, not the gameplay camera.
- Materials are created at runtime. If they look pink, assign a URP Lit material to `Map Manager -> Base Material`.
- Layout text supports up to 2 teams and 9 slots per team.

## Git

Commit `Assets`, `Packages` and `ProjectSettings`, including every `.meta` file. Do not commit `Library`, `Temp`, `Logs`, `UserSettings` or build output. The `.gitignore` in this repo already covers that.