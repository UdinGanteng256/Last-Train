# Carriage kit QA

Generated 2026-12-12 00:51:35 in 0.2 s.

## Dimensions

- Bounds X: -1.450 .. 1.450 m (target +/-1.450)
- Bounds Y (longitudinal): -7.000 .. 7.000 m (target +/-7.000)
- Bounds Z (height): -0.100 .. 2.620 m (floor surface 0.000, interior ceiling 2.550)
- Interior width at wall face: 2.900 m; aisle between seat fronts: 1.50 m
- Camera corridor: x -0.60..0.70, y -6.5..6.5, z 0.02..2.30
- Camera-corridor intersections: NONE
- Closest aisle geometry above 0.30 m: |x| = 0.755 m (must be >= 0.75)
- Door-opening blockers (|y|>6.87, |x|<0.52, 0.02<z<2.04): NONE

## Triangles

Total across 10 renderers: **10900**

| Renderer | Triangles | Material slots | Boundary edges | Non-manifold | Degenerate |
|---|---|---|---|---|---|
| Carriage_CeilingLamps | 1088 | 2 | 0 | 0 | 0 |
| Carriage_Clock | 664 | 4 | 0 | 0 | 0 |
| Carriage_DoorFrames | 144 | 1 | 0 | 0 | 0 |
| Carriage_EndWalls | 264 | 4 | 0 | 0 | 0 |
| Carriage_Handrails_Poles | 1336 | 2 | 0 | 0 | 0 |
| Carriage_LuggageRacks | 264 | 2 | 0 | 0 | 0 |
| Carriage_Seats | 5376 | 5 | 0 | 0 | 192 |
| Carriage_Shell | 804 | 6 | 0 | 0 | 0 |
| Carriage_WindowFrames | 768 | 1 | 0 | 0 | 0 |
| Carriage_WindowGlass | 192 | 1 | 0 | 0 | 0 |

Boundary edges are expected on the thin window panes and on parts that touch
the floor/ceiling plane; everything else should be closed.

## Materials and expected sRGB colours

| Material | Expected sRGB | Roughness | Metallic | Notes |
|---|---|---|---|---|
| M_Carriage_Floor | #141824 | 0.42 | 0.05 |  |
| M_Carriage_Runner | #2E3652 | 0.88 | 0.00 |  |
| M_Carriage_WallLower | #222A3D | 0.78 | 0.05 |  |
| M_Carriage_WallUpper | #1A2033 | 0.82 | 0.02 |  |
| M_Carriage_Ceiling | #D9D4CA | 0.90 | 0.00 |  |
| M_Carriage_Steel | #343C55 | 0.42 | 0.65 |  |
| M_Carriage_Rack | #46506B | 0.50 | 0.35 |  |
| M_Carriage_Chrome | #A7AFC0 | 0.24 | 0.90 | Shared by poles, handrails and seat grab bars. |
| M_Carriage_SeatCushion | #6E79A3 | 0.95 | 0.00 |  |
| M_Carriage_SeatShell | #2A3149 | 0.60 | 0.18 |  |
| M_Carriage_SeatWelt | #C9C3B6 | 0.85 | 0.00 |  |
| M_Carriage_Glass | #1E2B45 | 0.10 | 0.00 | Set URP Lit surface type to Transparent (alpha 0.22) for the exterior backdrop. |
| M_Carriage_LampDiffuser | #FFD9A8 | 0.95 | 0.00 | Warm emissive lamp; enable Emission in URP at strength ~2-4. |
| M_Carriage_LampHousing | #262C3D | 0.55 | 0.35 |  |
| M_Carriage_DoorFrame | #3A4358 | 0.38 | 0.55 |  |
| M_Carriage_ClockFace | #E6E0D8 | 0.65 | 0.00 |  |
| M_Carriage_PosterAccent | #7F8AB8 | 0.90 | 0.00 |  |

## Module library

- `Module_BayShell_1m8` - 324 tris, 7 slots
- `Module_SeatBench_R` - 448 tris, 5 slots
- `Module_SeatBench_L` - 448 tris, 5 slots
- `Module_GrabPole` - 172 tris, 2 slots
- `Module_CeilingLamp` - 60 tris, 2 slots
- `Module_LuggageRack_1m8` - 48 tris, 2 slots

## Export notes

- `Carriage.fbx`: assembled carriage, 1 unit = 1 m, -Z forward / Y up, triangulated, tangents on.
- `Carriage_Modules.fbx`: repeatable modules, same settings.
- Unity mapping: Blender X -> Unity X, Blender Y -> Unity -Z, Blender Z -> Unity Y.
- In Unity the root node arrives with Rotation X = -90; that is Blender's Z-up to Unity Y-up
  conversion on the root. Keep `bakeAxisConversion: 0`: the saved Unity scene overrides the
  prefab root to the same -90 degrees. The world footprint is X +/-1.45, Z +/-7, floor Y=0.
- Collisions, lighting, exterior backdrop, door leaves, camera and scene stay with the parent agent.
