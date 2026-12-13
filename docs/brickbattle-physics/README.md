# Brickbattle Studio measurements

Captured on the server in a temporary Play session of brickbattle.rbxlx. Each JSON file pairs with the Luau command of the same name. Run each command separately in Studio's server play context. Use a fresh session for tower, which breaks map joints. These are direct Explosion probes, bypassing tool placement, team protection and scripted callbacks.

## Tower

Three simultaneous explosions on different towers and a red control. Each parts entry contains initial XYZ position in studs and joint count. Each hits entry contains part name, reported distance and 1-based parts index (0 for untracked parts). Hits are filtered to Doomspires and the Baseplate. Each frames entry starts with cumulative PostSimulation delta time in seconds and then one record per tracked brick in parts order, containing joint count, XYZ position, linear velocity in studs/s, angular velocity in rad/s and assembly root name.

| Tower | Radius | Pressure | Long bricks released | Short bricks hit |
| --- | ---: | ---: | ---: | ---: |
| Blue | 4 | 500000 | 2/4 | 0 |
| Green | 12 | 1000000 | 4/4 | 2 |
| Yellow, off-center | 12 | 1000000 | 4/4 | 3 |
| Red control | 0 | 0 | 0/4 | 0 |

No Baseplate hit was reported. The four tracked red bricks kept two joints each.

## Isolated probes

- free varies pressure and records hit distance or false, velocity and spin after five simulation frames. Gravity is active. Compare horizontal components to avoid including vertical free fall.
- sizes and r4 vary box dimensions at radii 12 and 4. density varies mass at fixed size. For isolated boxes, the measured radial velocity change in studs/s fits approximately 0.0000548246 × BlastPressure × Size.Magnitude² / Mass. For example, the sizes X probe for a 2 × 9.6 × 12 box gives 40.8193 × 161.28 / (500000 × 240.16). This is an empirical fit, not a documented engine guarantee. Contacts and connected assemblies can change actual velocity.
- bounds, threshold, diag and edge record reported distances for anchored boxes. Centered boxes with a diagonal at or above four times BlastRadius were excluded in the samples. A zero in hits means a center hit. An empty array means no hit.
- snap and weld connect a target to a distant part. Use joints to assess whether the connection survived. The weld field broken only checks whether the WeldConstraint lost its parent, which can remain even when the joint disappears from GetJoints().
