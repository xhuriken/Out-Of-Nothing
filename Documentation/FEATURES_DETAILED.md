# FEATURES_DETAILED.md - Single Source of Truth

This document provides a comprehensive technical audit of the "Out-Of-Nothing" project. It serves as the authoritative reference for understanding systems architecture and component logic.

---

## 1. Global Architecture

### Core Patterns
- **Singleton Pattern**: Used for centralized management systems requiring global access.
    - `BallPoolManager`: Handles object pooling for all ball entities.
    - `EnergyManager`: Orchestrates the energy grid topology and recalculations.
    - `GameInputManager`: Routes unified input to world entities.
    - `IncrementManager`: Holds the points and shows them once per frame at most, in the short form written by `ShortNumber` (1.25K, 3.40M, 1.20Qa, 7.00UDc, up to 1.8e308). In the editor, `Preview Numbers` runs a slider through every suffix.
- **Strategy & Prototype Pattern**: Used for Ball logic. `BallDataSO` holds a `BallBehavior` template which is cloned by each instance of `BallEntity`. This ensures logic is separate from physical representation and avoids shared state issues.
- **Graph-Based Distribution**: The energy system uses a Flood Fill (BFS) algorithm to detect isolated clusters of connected machines/balls, forming independent `EnergyNetwork` instances.
- **Proxy Pattern**: Machines (e.g., `PressMachine`, `BumperMachine`) use `MachineColliderProxy` to forward physics events from child objects to the main machine logic.

### Data Flow & Interactions
1. **Input Flow**: `GameInputManager` (Input System) -> `IDraggable` or `BallEntity`.
2. **Physics Flow**: Unity Physics2D -> `BallEntity` / `MachineEntity` -> `EnergyManager` (Dirty Flag).
3. **Energy Flow**: on each tick, sparks land (`SparkFlights`) -> machines strike -> `EnergyNetwork` sends new sparks from the `IEnergyProducer` and the `IEnergyStorage` to the `IEnergyConsumer` -> machines start their next move.
4. **Lifecycle**: `BallPoolManager` -> `BallEntity` -> `BallBehavior` (Clone).

---

## 2. Detailed Feature Index

### 2.1 Ball System

#### **BallEntity.cs** (Core Controller)
| Feature | Details |
| :--- | :--- |
| **Purpose** | Manages physical representation, handles interactions, and delegates logic to `BallBehavior`. |
| **Logic & Algorithms** | Uses `DOTween` for scaling, click punch animations, and advanced mitosis-style cell duplication animations. Aligns transforms along a randomized split direction, triggers vibratory shakes, disables collision between duplicating halves using `IgnoreCollisionFor`, which ends by itself, moves kinematic rigidbodies via `DOMove` (pushing dynamic entities aside), and recovers shape with dynamic elastic overshoots. |
| **Exposed Members** | `_data` (BallDataSO), `_renderer` (Disc), `_dragForceMultiplier` (float), `_prepDuration` (float), `_splitDuration` (float), `_splitDistance` (float), `_vibrationIntensity` (float), `_maxStretch` (float), `_minSquash` (float), `_partingImpulse` (float), `_splitEase` (Ease), `_scaleEase` (Ease). |
| **Dependencies** | `Rigidbody2D`, `CircleCollider2D`, `BallPhysicsPassport`, `BallDataSO`, `BallPoolManager`, `DOTween`. |
| **Debug Logs** | N/A |

#### **BallPoolManager.cs** (Utility)
| Feature | Details |
| :--- | :--- |
| **Purpose** | Centralized multi-pool for ball entities to avoid garbage collection. |
| **Logic & Algorithms** | Uses `UnityEngine.Pool.ObjectPool` per ball ID (Dictionary-backed). |
| **Exposed Members** | `_defaultCapacity` (int), `_maxSize` (int). |
| **Dependencies** | `BallEntity`, `BallDataSO`. |
| **Debug Logs** | `[BallPoolManager] Cannot spawn ball: Data or Prefab is null.` |

#### **BlueBallBehavior.cs** (Logic)
| Feature | Details |
| :--- | :--- |
| **Purpose** | Oscillation logic with a pause mechanic on collision. |
| **Logic & Algorithms** | Updates `linearVelocity.y` using a `Mathf.Cos` oscillation. Pauses for `_pauseDuration` on collision. |
| **Exposed Members** | `_pauseDuration`, `_amplitude`, `_speed`. |
| **Dependencies** | `BallEntity`. |
| **Debug Logs** | N/A |

#### **GreenBallBehavior.cs** (Logic)
| Feature | Details |
| :--- | :--- |
| **Purpose** | Turns around an invisible center: the place where the player drops the ball. |
| **Logic & Algorithms** | At each physics step, asks for a velocity along the circle plus a correction towards its radius. The radius opens in a spiral over `_spiralDuration`. An impact, or an obstacle that holds the ball, turns it back on the same circle. A machine that captures and ejects the ball does not change its circle. A bumper (`BallBehavior.OnBumped`), a shop purchase, a duplication (child) or a black hole leaves it free: it opens a new circle where it slows down. The center and the way it turns are saved (`circleCenter`, `circleTurn`). |
| **Exposed Members** | `_circleRadius`, `_speed`, `_spiralDuration`, `_maxTurnSpeed`, `_returnStrength`, `_uTurnCooldown`, `_restSpeed`. |
| **Dependencies** | `BallEntity`, `BallPhysicsPassport`. |
| **Debug Logs** | N/A |

#### **OrangeBallBehavior.cs** (Logic)
| Feature | Details |
| :--- | :--- |
| **Purpose** | Each click turns the ball into a rocket that flies in a random direction. |
| **Logic & Algorithms** | Three phases: rest, ignition (it trembles), flight. In flight it asks for the same speed at each physics step and passes the common speed limit (`BallBehavior.GetMaxSpeed`). It turns back at the walls of the zone from its position, and reflects on the other obstacles. Heavier in flight, it pushes the balls away. A bumper (`BallBehavior.OnBumped`) launches it again in its own direction, at full speed. A drag, a black hole or another machine that throws it ends the flight. A click in a Clicker, or the one that duplicates it, ignites it once the ball is free. |
| **Exposed Members** | `_ignitionDuration`, `_speed`, `_flightDuration`, `_brakeSpeed`, `_massMultiplier`, `_tremble`, `_shockStrength`, `_burstCount`, `_puffCount`, `_flames`, `_smoke`. |
| **Dependencies** | `BallEntity`, `BallPhysicsPassport`. |
| **Debug Logs** | N/A |

---

### 2.2 Machine System

#### **MachineEntity.cs** (Base)
| Feature | Details |
| :--- | :--- |
| **Purpose** | Base contract for all machines. Handles dragging and energy node registration. |
| **Logic & Algorithms** | Implements rotation modes (Fixed 90° or Free). Stops logic (`_isRunning = false`) while dragging. |
| **Exposed Members** | `_rotationMode`, `_connectionRadius`, `_freeRotationSpeed`. |
| **Dependencies** | `IEnergyNode`, `IDraggable`. |
| **Debug Logs** | N/A |

#### **PinballCore.cs** (Pinball)
| Feature | Details |
| :--- | :--- |
| **Purpose** | Turns a flow of balls into a growing score, paid by a jackpot ball. |
| **Logic & Algorithms** | At each physics step, every ball of `_rules` that touches the circle starts to play if there is energy. A yellow ball must be thrown at the core. A ball that comes from outside goes through the targets (`IgnoreCollisionFor`) until it is past them. The core then moves the ball instead of its behavior (`BallEntity.Pinball`), with the motion of its rule: straight, back and forth, orbit or heavy. A lit target gives its points x balls in play x factor of the ball. A yellow ball lights up the normal targets it touches, and all of them when it explodes, but its hits give no points. A ball explodes after `_ballLifetime`, or later with the time targets, up to `_maxBallLifetime`. A ball gives one copy at most, and a copy gives none. Every `_jackpotInterval`, the score leaves by the exit in a ball whose `BonusPoints` hold it. Without any ball in play, the score is lost. Each rule has its own trail (`trailWidth`, `trailDuration`), and the trails are used again once faded. The energy comes in by a socket on the circle, opposite the exit. |
| **Exposed Members** | `_fieldRadius`, `_rules`, `_ballLifetime`, `_maxBallLifetime`, `_bonusLifetime`, `_jackpotInterval`, `_maxMultiplier`, `_consumptionPerAction`, `_fieldConsumption`, `_colors`. |
| **Dependencies** | `BallEntity`, `BallBehavior`, `OrangeBallBehavior` (jackpot), `PinballTarget`. |
| **Debug Logs** | N/A |

#### **PinballTarget.cs** (Pinball)
| Feature | Details |
| :--- | :--- |
| **Purpose** | Gives points to the balls in play. The special ones (copy, time, gold) exist as prefabs but are out of the game for now: no recipe, no save, not in the creative mode. |
| **Logic & Algorithms** | Sticks to the circle of a core and follows it. The core finds the nearest free place (`PinballCore.TryFindPlace`), away from the other targets, the exit and the socket. Goes off for `_relightDuration` after a hit, and its light grows until it is back. A hit that counts sends a spark of the color of the ball to the core. A special target keeps its own color, and the yellow balls cannot light it up. |
| **Exposed Members** | `_points`, `_relightDuration`, `_effect`, `_isSpecial`, `_specialColor`. |
| **Dependencies** | `PinballCore`. |
| **Debug Logs** | N/A |

#### **GeneratorMachine.cs** (Energy Source)
| Feature | Details |
| :--- | :--- |
| **Purpose** | Sends sparks of 4 energy into the grid. |
| **Logic & Algorithms** | On each beat, `_sparksPerBeat` sparks leave: 1, 2 or 4, so 4, 8 or 16 per measure. It has as many bars as sparks per measure. When nobody wants its spark, it keeps it: nothing adds up. It takes neither the green ball nor the fire ball. |
| **Variants** | `GeneratorMachine` (4), and two prefab variants for 8 and 16. |
| **Dependencies** | `IEnergyProducer`, `EnergyNetwork`. |
| **Debug Logs** | N/A |

#### **BatteryMachine.cs** (Energy Storage)
| Feature | Details |
| :--- | :--- |
| **Purpose** | Keeps the sparks no machine wants, and gives them back when the generators are not enough. |
| **Logic & Algorithms** | A cable of the grid like a yellow ball: it links to everything around it, also in the hand of the player. It gives one spark per beat on its own. One bar is one spark in store. |
| **Variants** | Three sizes: 8, 16 and 32 sparks. |
| **Dependencies** | `IEnergyStorage`, `EnergyNetwork`. |
| **Debug Logs** | N/A |

#### **PressMachine.cs** (Consumer)
| Feature | Details |
| :--- | :--- |
| **Purpose** | Crushes three red balls into a brown ball. |
| **Logic & Algorithms** | Each red ball that enters by one of the four sides goes back to the pool and adds one to `StoredBalls`, which is saved. The jaws close by one notch. With three balls and 4 sparks, the jaws slam: a brown ball leaves by the side that faces its nearest wall (`_exitArrow` shows it), and a shockwave pushes the free balls around, except the yellow ones. The machine cannot be dragged while it slams. |
| **Mix** | `MachineEntity.CanSpoil()` tells which wrong balls enter, in every machine that makes balls. Here one sets `IsSpoiled` (saved): the press gives `_ballShitData` instead of a brown ball. |
| **Exposed Members** | `_ballsPerCrush`, `_ejectionForce`, `_consumptionPerAction`, `_shockwaveRadius`, `_shockwaveForce`, `_jawNotch`, `_jawCrush`. |
| **Dependencies** | `IEnergyConsumer`, `BallCaptureHandler`, `BallPoolManager`, `Shapes`, `DOTween`. |
| **Debug Logs** | N/A |

#### **EnergyGauge.cs** (Visual)
| Feature | Details |
| :--- | :--- |
| **Purpose** | Shows the energy of a machine that has no gauge of its own (Clicker, BlueOscillator). |
| **Logic & Algorithms** | The gaps of a dashed shape close as the energy goes up. The dashes move while energy comes in, and get gray when it is missing. |
| **Exposed Members** | `_machine`, `_shape`. |
| **Dependencies** | `MachineEntity`, `PowerTickManager`, `Shapes.IDashable`. |
| **Debug Logs** | N/A |

#### **BlackBallBehavior.cs**
| Feature | Details |
| :--- | :--- |
| **Purpose** | A ball that moves by itself and eats the balls left alone. |
| **Logic & Algorithms** | Each half second, `Search()` picks the nearest ball of `BallSystem.Balls` that is edible, useless (far from every machine, or stuck next to one for `_stuckDuration`), free for `_patience` seconds (`BallEntity.FreeTime`) and closer to it than to the other black balls. `FindBait()` comes first: a useless `BallShit` attracts it from anywhere, if it is the nearest one that can eat it (`IsBaitForMe()`). It keeps its prey until it eats it or stops getting closer. It turns around the balls that it cannot eat (`_ballsInTheWay`). A bigger black ball eats a smaller one that it meets. `AvoidObstacles()` turns it around the machines, the shop and the black hole. `EatenPoints` sets its size, its stage and what the black hole pays. From `_ragePoints`, `IsRaging`: `SearchMachine()` and `Attack()` make it eat the nearest machine, and `BallCaptureHandler` and `BumperMachine` do nothing to it. `GrabBalls()` holds up to `MaxMeals` balls at once, and one `BlackBallMeal` moves each prey to its mouth. `Starve()` counts the time without food while it is trapped, and `Die()` leaves a BallShit of its size. `BlackBallLook` sends the stage to `BlackBall.shader`, which draws the whole ball on one quad: waves, tentacles, veins and eyes. |
| **Exposed Members** | `_speed`, `_calmSpeed`, `_acceleration`, `_stunDuration`, `_baitSpeed`, `_factoryDistance`, `_stuckDuration`, `_patience`, `_growth`, `_maxSize`, `_ragePoints`, `_warningPoints`, `_rageSpeed`, `_mealDuration`, `_maxMeals`, `_machineMealDuration`, `_digestionDuration`, `_maxHoldDuration`, `_starvationDuration`. |
| **Dependencies** | `BlackBallLook`, `BallSystem`, `EnergyNetwork`, `GroundWeight`, `BlackHole`, `Shop`. |
| **Debug Logs** | N/A |

#### **DefibrillatorMachine.cs** (Consumer)
| Feature | Details |
| :--- | :--- |
| **Purpose** | Turns a BallShit and six balls of different colors into a black ball. |
| **Logic & Algorithms** | Holds a BallShit and a red, a blue and a green ball. `Shock()` runs three times and melts one ball each time, `Fuse()` lets the heart beat, `GiveBirth()` makes the black ball. A power cut stops the heart and gives the balls back. |
| **Exposed Members** | `_shockCount`, `_shockInterval`, `_flatlineDelay`, `_fusionDuration`, `_birthDuration`, `_ejectionForce`, `_sleepDuration`, `_consumptionPerAction`. |
| **Dependencies** | `BallCaptureHandler`, `BlackBallBehavior`, `Defibrillator.shader`, `ElectricBursts`, `Shockwaves`. |
| **Debug Logs** | N/A |

#### **Pulsar.cs**
| Feature | Details |
| :--- | :--- |
| **Purpose** | What happens when two lit Suns are too close. |
| **Logic & Algorithms** | `Dance()` melts them, `Burst()` throws the balls, `Play()` runs the rhythm game, `CoolDown()` leaves one cold Sun. `Tap()` judges a click on the next beat. Each good one sends a ring that splits some of the balls it passes over, within a limit. |
| **Exposed Members** | `_count`, `_speed`, `_beatCount`, `_beatTime`, `_acceleration`, `_tolerance`, `_reach`, `_splitChance`, `_maxSplits`. |
| **Dependencies** | `SunMachine`, `PulsarScreen`, `RhythmText`, `BeatSounds`, `SparkShower`, `CameraController`. |
| **Debug Logs** | N/A |

#### **Quasar.cs**
| Feature | Details |
| :--- | :--- |
| **Purpose** | What happens when the black hole eats a lit Sun. |
| **Logic & Algorithms** | `Eat()` tears the fire of a close Sun. `Swallow()` plays its end. `Live()` runs the mini game: one ray turns around the hole, the balls fall from everywhere without physics, and the shield stops both. The camera is locked meanwhile. The first time, `Teach()` holds a weak ray until the shield stops it, and shows how with a ghost. |
| **Exposed Members** | `_reach`, `_pullSpeed`, `_heatLoss`, `_duration`, `_turnSpeed`, `_turnTime`, `_machineLife`, `_rate`, `_ballSpeed`, `_bonus`, `_growth`. |
| **Dependencies** | `BlackHole`, `SunMachine`, `ShieldMachine`, `QuasarScreen`, `SparkShower`, `CameraController`. |
| **Debug Logs** | N/A |

#### **ShieldMachine.cs**
| Feature | Details |
| :--- | :--- |
| **Purpose** | Stops the ray of the quasar. |
| **Logic & Algorithms** | A crescent. `FindHit()` cuts the ray on its arc, unless it is seen from the side. `Bounce()` sends back the balls that physics does not move. |
| **Exposed Members** | `_shape`. |
| **Dependencies** | `Quasar`. |
| **Debug Logs** | N/A |

#### **Timer (BeatMachine.cs, BeatPearl.cs)**
| Feature | Details |
| :--- | :--- |
| **Purpose** | A blue ball on the gauge of a machine makes it strike in one measure out of 2, 4 or 8. |
| **Logic & Algorithms** | `BeatModule` names the three modules: pearl, fire, timer. `TimerBeat` chooses the beat, like `PearlBeat`, and only one of the two can be set. `IsInTime` compares the measure of a beat with `_timerStart`, for the beat of the timer and for the one of the fire ball. `ChangeTimer` (a click) doubles the measures and starts to count again. For a blue ball only the places of the gauge count: anywhere else on the machine, it is food. |
| **Exposed Members** | `_timerBeat` on the machine, `_face` and `_timerVersion` on the pearl. |
| **Dependencies** | `TimerPearl.prefab`, `TimerFace.shader`, `GameInputManager`. |
| **Debug Logs** | N/A |

#### **WishManager.cs**
| Feature | Details |
| :--- | :--- |
| **Purpose** | What Nothing wants, and what the player knows because of it. |
| **Logic & Algorithms** | The wishes (`WishSO`) come one after the other once the shop is there, and stop after the last one. As long as a wish is not done, Nothing says it again every `_patience` seconds, in turn with its two sentences (`ask`, `again`). `BlackHole.BallEaten` moves them forward. A pace counts the measures that got one of each of its balls, with one of each in advance at most, and goes back by one for a missed measure. A feast starts again at each measure. The number of done wishes says which slots of the shop are open (`IsSold`, asked by `BallShop`) and which machines the journal can show (`IsKnown`, asked by `JournalSlot`): a machine also needs all its balls to be known, or to be crafted once. `BallPoolManager.BallSpawned` and `CraftingManager.OnCraftExecuted` say what the player met. Crafting is never locked. A quasar or a pulsar makes Nothing silent. Without a `MonologueManager`, nothing is hidden. `Tools > Out Of Nothing > Apply The Wish Journey` (`WishJourneyTool`) puts the wishes in the canvas and orders the slots of the shop. |
| **Exposed Members** | `_wishes`, `_firstBalls`, `_firstRecipes`, `_discoveries` (a ball that is never asked for: the first one opens its slot and its machine), `_delay`, `_patience`. |
| **Dependencies** | `WishSO`, `WishSign`, `WishWords`, `MonologueManager`, `BlackHole`, `BallPoolManager`, `CraftingManager`, `PowerTickManager`, `Shop`. |
| **Debug Logs** | N/A |

#### **WishWords.cs**
| Feature | Details |
| :--- | :--- |
| **Purpose** | What Nothing wants now, written under its lines each time it says it. |
| **Logic & Algorithms** | The words come when Nothing says its wish (`WishManager.SaidTime`) and leave after 9 seconds, until the next reminder. While they are there, they read `WishManager` at each frame, so nothing can make them late. A quantity, an order and a pace show the names of the next balls, five at most. When `Progress` goes up the first word leaves and the others move up, when it goes down a word comes back: nothing is written again. A refusal shakes the first word. A dream and a feast show their sentence, and the letters of a feast light up with `Fill`. It waits until Nothing has ended its lines, and hides during a quasar, a pulsar and in the menu. |
| **Exposed Members** | `_manager`, `_model`. |
| **Dependencies** | `WishManager`, `VoiceText`, `MonologueManager`. |
| **Debug Logs** | N/A |

#### **MonologueUI.cs**
| Feature | Details |
| :--- | :--- |
| **Purpose** | Writes the lines of Nothing, one after the other, in a stack. |
| **Logic & Algorithms** | The new line is at the bottom. The others go up, smaller and darker, three at most. A line is written once and is never cut. The more lines wait, the faster it writes. `Say` shows a short word at once, above the lines that wait. `Forget(topic)` drops the lines about something that is over. `VoiceText` is one text of the pool: it glides to its `Place`, `Size` and `Light`. |
| **Exposed Members** | `monologuePanel`, `typewriter`, `applyMysteriousTags`. |
| **Dependencies** | `VoiceText`, Text Animator. |
| **Debug Logs** | N/A |

#### **FireBallBehavior.cs**
| Feature | Details |
| :--- | :--- |
| **Purpose** | The ball that a lit Sun makes out of any close ball. |
| **Logic & Algorithms** | It never splits. `SunMachine.Cook()` makes it, `BeatMachine.FireBeat` holds it on a machine for one more strike in each measure, and `FireLook` draws it. |
| **Exposed Members** | N/A |
| **Dependencies** | `SunMachine`, `BeatMachine`, `BeatPearl`, `FireLook`. |
| **Debug Logs** | N/A |

#### **SunMachine.cs**
| Feature | Details |
| :--- | :--- |
| **Purpose** | The first mega structure. |
| **Logic & Algorithms** | `GetPower()` adds the power of the `LaserMachine` that aim at it. `Ignite()` and `Explode()` play the sequences. `Heat` is saved as `CurrentEnergy`. `SunScreen` draws the big moments over the whole view, destroys what is in the blast and throws the balls. |
| **Exposed Members** | `_minPower`, `_powerRange`, `_powerVariation`, `_ignitionHeat`, `_stableHeat`, `_heatingSpeed`, `_overheatSpeed`, `_coolingSpeed`, `_radius`, `_blastRadius`. |
| **Dependencies** | `LaserMachine`, `SunScreen`, `GroundWeight`, `MegaStructureTitle`. |
| **Debug Logs** | N/A |

#### **LaserMachine.cs** (Consumer)
| Feature | Details |
| :--- | :--- |
| **Purpose** | Burns balls to heat the Sun. |
| **Logic & Algorithms** | `FindPath()` follows the beam from mirror to mirror. `Power` depends on the color and on the length of the beam. The tank keeps one color until it is empty. |
| **Exposed Members** | `_powers`, `_maxBalls`, `_burnDuration`, `_range`, `_nearPower`, `_distanceLoss`, `_powerLimits`, `_turnStep`. |
| **Dependencies** | `SunMachine`, `MirrorMachine`, `AimSteps`. |
| **Debug Logs** | N/A |

#### **FusionMachine.cs** (Consumer)
| Feature | Details |
| :--- | :--- |
| **Purpose** | Makes the cold body of the Sun. |
| **Logic & Algorithms** | Each entry has a gauge that empties by itself. The fusion goes on while the six gauges hold something, with a yellow ball in the heart and energy, and goes back slowly without. |
| **Exposed Members** | `_fusionDuration`, `_ballDuration`, `_gaugeSize`, `_lossSpeed`. |
| **Dependencies** | `SunMachine`, `BallCaptureHandler`. |
| **Debug Logs** | N/A |

#### **MirrorMachine.cs**
| Feature | Details |
| :--- | :--- |
| **Purpose** | Bends the beams of the beacons. |
| **Logic & Algorithms** | `FindFirst()` gives the first mirror on a line. `BeaconMachine.FindPath()` follows the beam from mirror to mirror, 5 at most, and keeps its whole length. `AimSteps` makes a mirror stop when a beam goes to a Clicker or to another mirror. |
| **Exposed Members** | `_halfLength`, `_turnStep`. |
| **Dependencies** | `BeaconMachine`, `AimSteps`. |
| **Debug Logs** | N/A |

#### **PenMachine.cs** (Consumer)
| Feature | Details |
| :--- | :--- |
| **Purpose** | An electric fence that keeps the balls inside. |
| **Logic & Algorithms** | `TakeBalls()` finds the free balls that are inside and sets `BallEntity.Pen`. At each physics step, `Hold()` sends them back from the nearest of the eight sides and calls `BallBehavior.OnFenceImpact()`. A ball that is dragged, attracted by a black hole or teleported leaves. `CarryBalls()` moves them with the machine. `OnTickExecuted()` pays for the balls, and more for a big black ball. |
| **Exposed Members** | `_size`, `_centerOffset`, `_bounce`, `_upkeep`, `_upkeepPerBall`, `_upkeepPerPoint`, `_rageFactor`, `_restartEnergy`. |
| **Dependencies** | `BallEntity`, `BlackBallBehavior`, `EnergyGauge`, `IEnergyConsumer`. |
| **Debug Logs** | N/A |

#### **BeaconMachine.cs** (Consumer)
| Feature | Details |
| :--- | :--- |
| **Purpose** | Calls the purple balls that vanish in front of it, with the balls they take. |
| **Logic & Algorithms** | `Watches(position)`: in a beam `_range` long and `_width` wide in front of the antenna. The beam is on with enough energy for one trip, off without. The machine turns by `_turnStep` and stops on the Clickers, but its core stays still. `FindCaller(position)` gives the nearest beacon with enough energy that watches a place. When its ball vanishes, `PurpleBallBehavior` asks for it, pays with `Call()`, then `Eject(ball)` throws each ball out at the back. It holds no ball, so it is never full. |
| **Exposed Members** | `_range`, `_width`, `_turnStep`, `_purpleForce`, `_passengerForce`, `_consumptionPerAction`. |
| **Dependencies** | `PurpleBallBehavior`, `EnergyGauge`, `IEnergyConsumer`. |
| **Debug Logs** | N/A |

#### **AcceleratorMachine.cs** (Consumer)
| Feature | Details |
| :--- | :--- |
| **Purpose** | Turns a red ball and a yellow one into an orange ball, or a red ball and a blue one into a purple ball. |
| **Logic & Algorithms** | Three `BallCaptureHandler` hold a green ball in the center, a red one and its partner (yellow or blue), in any order. `OnTickExecuted` pays `_consumptionPerAction`. The two balls turn in opposite ways on the ring until they meet in front of the arrow. The green ball is used up after `_motorLifetime` fusions (`MotorUses`, saved). |
| **Exposed Members** | `_motorLifetime`, `_accelerationDuration`, `_consumptionPerAction`, `_ejectionForce`. |
| **Dependencies** | `BallCaptureHandler`, `IEnergyConsumer`, `EnergyManager`, `ElectricBursts`, `Shockwaves`. |
| **Debug Logs** | N/A |

#### **CentrifugeMachine.cs** (Consumer)
| Feature | Details |
| :--- | :--- |
| **Purpose** | Merges a blue ball and a yellow ball into a green ball. |
| **Logic & Algorithms** | Two `BallCaptureHandler` hold one ball of each color on a rotor (`CarryTo`). A second ball of the same color bounces. A yellow ball enters only if it moves towards the machine (`_minYellowSpeed`): one at rest is a cable. Inside, it leaves the energy grid, and comes back to it if the machine lets it go. With both balls and 40 energy, the fusion runs for `_fusionDuration`, slower when the network lacks energy. The green ball always leaves along `transform.right`, fast enough to open its circle clear of the machine. The machine cannot be dragged during the fusion. |
| **Exposed Members** | `_minYellowSpeed`, `_fusionDuration`, `_ejectionForce`, `_consumptionPerAction`, `_orbitRadius`, `_waitingSpin`, `_fusionSpin`, `_spinAcceleration`. |
| **Dependencies** | `BallCaptureHandler`, `BallPoolManager`, `Shapes.Disc`, `DOTween`. |
| **Debug Logs** | N/A |

#### **Shop.cs** (Independent Machine)
| Feature | Details |
| :--- | :--- |
| **Purpose** | A machine that acts as a purchasable spawner for balls. It spawns selectable ball slots in a circle and ejects the purchased ball. |
| **Logic & Algorithms** | Inherits directly from `MonoBehaviour` and implements `IDraggable` (decoupled from the energy grid). Uses the `[ExecuteAlways]` attribute to update visuals and parameters dynamically both in the editor scene view and at runtime. Uses `DOTween` for spawning slots and hiding slots in **local space** (ensuring they follow the parent Shop transform perfectly when dragged). Performs currency verification with `IncrementManager.Instance.Points`. Ejection spawns the purchased ball at the center, plays its birth (`BallEntity.Appear`), ignores collisions with the Shop for `0.5s` or until the ball goes back to the pool, applies a temporary heavy mass via `SetTemporaryHeavyMass(2f, 50f)` on the `BallEntity`, applies a physical dynamic impulse force via `Rb.AddForce` in the direction of the purchased slot. Synchronizes `_gRadius` to the visual discs, collider, shader and ground (`GroundWeight`) when the radius or the black hole attraction changes. Closes the shop interface when dragged or attracted by the black hole, and reopens it when the drag ends (if it was previously open and is not being expelled/attracted). |
| **Exposed Members** | `_ballShopContainer` (GameObject), `_discComponent` (Disc), `_backgroundDisc` (Disc), `_shaderRenderer` (SpriteRenderer), `_ground` (GroundWeight), `_gRadius` (float), `_mainDiscOffset` (float), `_backgroundOffset` (float), `_shaderOffset` (float), `_groundOffset` (float), `_radius` (float) (spawner layout multiplier), `_moveDuration` (float), `_spawnDelay` (float), `_hideDelay` (float), `_postHideDelay` (float), `_expelForce` (float), `_dragForceMultiplier` (float), `_maxDragSpeed` (float), `_wasOpenBeforeDrag` (bool). |
| **Dependencies** | `MonoBehaviour`, `IDraggable`, `BallShop`, `IncrementManager`, `BallPoolManager`, `DOTween`, `BallEntity`, `Shapes.Disc`, `SpriteRenderer`. |
| **Debug Logs** | `[Shop] BallShopContainer is not assigned!` |

#### **ShopRepulsion.cs** (Repulsion Field Component)
| Feature | Details |
| :--- | :--- |
| **Purpose** | A separate component dedicated to repelling balls and other machines away from the shop, whether its slots are open or not. |
| **Logic & Algorithms** | Runs in `FixedUpdate`. Searches for every collider, without a limit, in a radius defined by the Shop's `GRadius` and `_repelRadiusOffset`. Repels dynamic rigidbodies (balls) via `AddForce` and kinematic rigidbodies (machines) via `MovePosition`. To prevent machines from overlapping or crossing out of bounds when repelled, kinematic bodies perform a `Rigidbody2D.Cast` sweep along their repulsion vector, shortening their movement to stop at the first obstacle contact point. Additionally, their target positions are mathematically clamped within the boundaries of `GameZone` using their physical radius. |
| **Exposed Members** | `_repelForce` (float), `_repelRadiusOffset` (float), `_repelLayerMask` (LayerMask). |
| **Dependencies** | `Shop`, `BallEntity`, `Rigidbody2D`, `Physics2D`. |
| **Debug Logs** | N/A |

#### **BallShop.cs** (Purchase Slot Component)
| Feature | Details |
| :--- | :--- |
| **Purpose** | An individual purchasable ball slot child of the Shop. |
| **Logic & Algorithms** | Exposes pricing (written by `ShortNumber`) and `BallDataSO` templates. Animates scale/movement during spawn/hide. Features an `IsInteractive` state flag that prevents clicks and hovers until deployment animations are fully complete. Exposes hover control via `SetHovered(bool)` (disabling Unity's native mouse messages). Features a visual shake and flash color feedback if funds are insufficient (`FlashPriceTextRed`). |
| **Exposed Members** | `_identity` (BallIdentityData), `_priceText` (TMP_Text). The ball itself is an `EntityLook` of its real prefab. |
| **Dependencies** | `BallDataSO`, `TextMeshPro`, `DOTween`, `Shapes.Disc`. |
| **Debug Logs** | N/A |

---

### 2.3 Energy System

See `DOC_ENERGY_ARCHITECTURE.md` for the whole system.

#### **EnergyManager.cs** (Orchestrator)
| Feature | Details |
| :--- | :--- |
| **Purpose** | Runs the electricity on each tick and draws the arcs. |
| **Logic & Algorithms** | The sparks that arrive fill their targets before the machines strike. New ones leave after the strikes. `EnergyTopology` gives the links, the networks, the distances and the way of each spark. |
| **Exposed Members** | `RegisterNode()`, `UnregisterNode()`, `LogsEnabled`. |
| **Dependencies** | `EnergyTopology`, `EnergyNetwork`, `SparkFlights`, `ElectricLinks`. |
| **Debug Logs** | `[EnergyManager] Sparks sent: {count}, on their way: {count}` |

#### **EnergyNetwork.cs** (Rules)
| Feature | Details |
| :--- | :--- |
| **Purpose** | Decides where each spark goes in a group of linked nodes. |
| **Logic & Algorithms** | The nearest machine to a generator that still has room, each one in turn at the same distance. Then the nearest cable with room. The cables only give to a machine that the generators cannot feed in time (`FindLateMachine`, from `IEnergyConsumer.GetNeed`): the batteries one spark per beat each, the yellow balls one for the whole network. |
| **Exposed Members** | `SparkEnergy` (4), `FlightTicks` (2), `Launch()`, `HasProducers`. |
| **Dependencies** | `SparkFlights`, `SparkPort`. |
| **Debug Logs** | N/A |

---

### 2.4 Black Hole System

#### **BlackHole.cs** (Core Controller)
| Feature | Details |
| :--- | :--- |
| **Purpose** | Central anomaly coordinator managing growth, consume flash, and the multi-phase "ImploseNothing" animation sequence. |
| **Logic & Algorithms** | Exposes target GRadius and easing curves. The **ImploseNothing** animation follows a 4-phase sequence: Phase 1 shrinks `GRadius` to `_implodeGRadiusTarget`; Phase 2 shrinks the main disc and increases thickness to keep its outer boundary stationary; Phase 3 expands the visual/physics attraction range to cover the GameZone (+3.0f margin) while growing the central black hole to a target percentage (`_implodeGRadiusGrowthPercent`) of the screen; Phase 4 restores all parameters back to their pre-implosion values (`preImplodeGRadius`). Shaking is applied dynamically via a decaying sinusoidal offset on `GRadius`. Bypasses shared materials using a `_flashIntensityMultiplier` to overlay flash pulses without overriding colors. |
| **Exposed Members** | `_implodeGRadiusTarget` (float), `_xDuration` (float), `_yDuration` (float), `_zDuration` (float), `_returnDuration` (float), `_implodeGRadiusGrowthPercent` (float), `_shakeAmplitude` (float), `_shakeFrequency` (float). |
| **Dependencies** | `Disc` (Shapes), `BlackHoleVisuals`, `BlackHolePhysics`, `BlackHoleVisualGlitch`, `GameZone`, `IncrementManager`, `DOTween`. |
| **Debug Logs** | N/A |

#### **BlackHolePhysics.cs** (Physics Attraction)
| Feature | Details |
| :--- | :--- |
| **Purpose** | Handles gravity attraction forces and event horizon consumption. The Nightmare Ball is immune; `BlackHole.ConsumeEntity` expels the Shop instead of consuming it. |
| **Logic & Algorithms** | Searches for every collider in range, without a limit, and processes each body once. **Hybrid Pull**: Applies a constant force to dynamic Rigidbody2D balls, and translates kinematic Rigidbody2D machines directly using `MovePosition`. Consumption is checked center-to-center (`distanceToCenter <= GRadius`) while attraction range is checked edge-to-edge. Reads `CurrentAttractPhysicsRadius` during overrides. |
| **Exposed Members** | `_attractForce` (float), `_attractRadiusOffset` (float), `_targetLayerMask` (LayerMask). |
| **Dependencies** | `BlackHole`, `Rigidbody2D`, `Collider2D`. |
| **Debug Logs** | N/A |

#### **BlackHoleVisuals.cs** (Visual Sync)
| Feature | Details |
| :--- | :--- |
| **Purpose** | Controls visual scaling and parameters of the background Shapes Discs and SpriteRenderer distortion shaders. |
| **Logic & Algorithms** | Automatically synchronizes the main disc, background disc, and shaders using predefined offsets relative to `GRadius` when `OverrideMainDisc` and `OverrideAttractShader` are false. Features `SetAttractShaderRadius` to set the shader parameter directly using `MaterialPropertyBlock` instances to prevent cross-material leakage. Includes a self-healing child reference detection `AutoFindReferences()`. |
| **Exposed Members** | `_mainDiscOffset` (float), `_backgroundOffset` (float), `_shaderOffset` (float), `_attractShaderOffset` (float). |
| **Dependencies** | `Disc` (Shapes), `SpriteRenderer`, `MaterialPropertyBlock`, `BlackHole`. |
| **Debug Logs** | N/A |

#### **BlackHoleVisualGlitch.cs** (Spaghettification & Jitter)
| Feature | Details |
| :--- | :--- |
| **Purpose** | Applies spaghettification and jitter/glitch rendering to attracted entities. |
| **Logic & Algorithms** | Processes attracted entities inside the capture zone. Computes non-linear scale squashing/stretching based on target depth raised to `_shrinkPower`. Jitters the scale at independent frequencies (`_glitchFrequencyBalls` / `_glitchFrequencyMachines`) to create organic glitches. The Shop is scaled through its radius. An object that leaves the zone gets its normal look back, except a ball already recycled by the pool. |
| **Exposed Members** | `_maxGlitchIntensityBalls` (float), `_maxGlitchIntensityMachines` (float), `_glitchFrequencyBalls` (float), `_glitchFrequencyMachines` (float), `_shrinkPower` (float). |
| **Dependencies** | `BlackHole`, `BlackHolePhysics`. |
| **Debug Logs** | N/A |

---

## 3. Current State & Traceability

### Current State (Operational)
- **Object Pooling**: Fully functional and ready for stress testing.
- **Drag & Drop**: Smooth interaction with rotation and physics preservation.
- **Energy Topology**: Dynamic merging and splitting of networks works via proximity.
- **Ball Behaviors**: Base system finished, `BlueBallBehavior` serves as a stable reference.

### Technical Debt (KISS Audit)
1. **Camera Access**: `GameInputManager` uses `Camera.main` in a hot path. Requires caching.
2. **Machine Colliders**: Raycasting for dragging triggers `GetComponentInParent`, which may be slow if complex hierarchies are used.
3. **Energy Visuals**: Connection Gizmos are strictly for Editor. A runtime visual system (cables/glow) is missing.
4. **Unity References**: `DefaultExecutionOrder` on `EnergyManager` is a magic constant.

### Fix History (Detected Modifications)
- **2026-04-10**: Initialized `UNITY_DEVELOPMENT_RULES.md` and `DEVELOPMENT_LOG.md`.
- **Logic Sync**: Added `IsProcessing` state to `BallEntity` to prevent interaction during machine animations.
- **Energy Node Identification**: Fixed `EnergyManager` neighbor detection to support both `MachineEntity` and `BallEntity` (via behavior).
