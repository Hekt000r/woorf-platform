# Character and pointer measurements

Captured in a temporary Studio play session of brickbattle.rbxlx. These values describe the R15 avatar that loaded in that session. Other Roblox avatars can have different dimensions.

## Standing pose

The root measured 2 × 2 × 1 studs with HipHeight 1.974. The head was about 1.2 studs across and centered 1.5 studs above the root. This puts the eyes near 4.5 studs and the top of the head near 5.07 studs above the floor. The upper torso measured 2.00 × 1.84 × 1.11. Camera focus was 1.5 studs above the root at a distance of 12.5 studs and a vertical field of view of 70°.

Woorf uses a single 2 × 5 × 2 standing collider centered 2.5 studs above the floor. The rendered head, script-visible head and camera focus use a 2-stud offset from that center.

## Unobstructed jump

Measured client-side on a temporary flat platform. Each PostSimulation sample recorded elapsed simulation time, root height relative to standing, vertical velocity and humanoid state. Gravity was 196.2 studs/s² and UseJumpPower was enabled.

| JumpPower | Height gained (studs) | Time near apex (s) |
| ---: | ---: | ---: |
| 30 | 2.64 | 0.167 |
| 50 | 7.27 | 0.271 |
| 70 | 14.19 | 0.379 |

At JumpPower 50, the first sample at 1/240 s gave 53 studs/s. Subsequent freefall samples lost 0.8175 studs/s per 1/240 s. Woorf fits the first sample as 1.06 × JumpPower and adjusts for its 120 Hz integration step. These are empirical values at the measured gravity.

## Pointer and motion

With no target, the measured Mouse.Hit position was about 10,000 studs from the camera, aligned with Mouse.UnitRay. During an oblique shot the imported tool requested a velocity of (−38.4428, 14.6555, 43.6734) studs/s. The observed velocity converged to that vector within 0.001 studs/s. The velocity regression uses that sample. A separate imported-tool test uses a camera ten studs behind the visible head and an off-center pointer to check the direction toward a replicated wall.
