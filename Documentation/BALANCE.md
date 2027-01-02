# BALANCE.md - What everything costs

The real cost of each ball and each machine, in one unit, to compare them.
Values read on 2026-12-30 at commit `47c8f32`, with the new energy rules of the spark batch on top.

How to read the marks:
- **[code]**: read in an asset, a prefab or a script.
- **[batch]**: decided for the spark batch (`Audit_electricite.md`), not in `47c8f32`.
- **[guess]**: a hypothesis or an estimate. Not measured in the game.

**Sections 1 to 6 describe the game before the decisions, with their first proposals. Section 7 (Decisions) wins over them**: it has the chosen values, and says which ones are applied.

---

## 1. The unit: one red ball (R)

**1 R = one red ball.** It is the only thing that has the same price everywhere:

| Way to get or use a red ball | Price | Mark |
| :--- | :--- | :--- |
| By hand | 3 clicks | [code] |
| Red Materialisator | 2 sparks, 1 measure (2.67 s) | [code], [batch] |
| Shop | 1 point | [code] |
| Black hole | gives 1 point | [code] |

So 1 R = 3 clicks = 2 sparks = 1 point.

**A spark is worth 0.5 R.** This is a choice [guess]: it is what a Red Materialisator makes with it. "Factory cost" is then the energy hidden in a ball, from nothing: a ball of 8 R took 16 sparks.

**Two prices for each thing:**
- **By hand**: clicks only. A ball splits after its clicks, so the player needs one ball of the color first. This is the price of the first machines.
- **Factory**: the balls that go in, plus the sparks. This is the price once the machines run.

**Payback**: measures before a machine has made its own cost. The cost includes its share of generators, at the current 1 R per spark. The gain is what the balls that come out are worth, minus the balls that go in.

Other hypotheses [guess]:
- The player clicks 5 times per second.
- Machines always have their balls and strike once per measure. A real factory does less.
- A brown ball hits a piston every 1.26 s, which is enough to keep it full: it strikes once per measure, like every machine, so a piston makes 1 yellow ball per measure. The flight alone is 1.05 s (speed 22, force 210, weight 5), and `PistonTests` asks for more than 6 hits in 10 s.

---

## 2. Balls

| Ball (`id`) | How to get it | Clicks to split | By hand (R) | Factory (R) | Points | Points per R | Shop |
| :--- | :--- | ---: | ---: | ---: | ---: | ---: | ---: |
| `RedBall` | Hand, Red Materialisator (2 sparks) | 3 | 1.0 | 1.0 | 1 | 1.00 | 1 |
| `YellowBall` | Piston only: 1 red, no spark. Clicks make it explode | - | 1.0 | 1.0 | 1 | 1.00 | - |
| `BlueBall` | Blue Oscillator: 1 red, 4 sparks | 5 | 1.7 | 3.0 | 2 | 0.67 | 50 |
| `BrownBall` | Press: 3 red, 4 sparks | 5 | 1.7 | 5.0 | 3 | 0.60 | 80 |
| `GreenBall` | Centrifuge: 1 blue, 1 yellow, 8 sparks | 6 | 2.0 | 8.0 | 4 | 0.50 | 150 |
| `OrangeBall` | Accelerator: 1 red, 1 yellow, 8 sparks, 1/10 green | 6 | 2.0 | 6.8 | 5 | 0.74 | 300 |
| `PurpleBall` | Accelerator: 1 red, 1 blue, 8 sparks, 1/10 green | 5 | 1.7 | 8.8 | 6 | 0.68 | 400 |
| `BallShit` | A wrong ball in a machine. Cheapest: a blue ball in a Piston | - | 1.7 | 3.0 | 0 | 0 | - |
| `BlackBall` | Defibrillator: BallShit, red, blue, green, 6 sparks | - | - | 18.0 | 0 + what it ate | - | 600 |
| `WhiteBall` | Shop only. 10 clicks make the zone 25% bigger | - | 100 | 100 | 1 | 0.01 | 150, then x3 each time |
| `FireBall` | Any ball, 15 s next to a lit Sun, 12 at once | - | - | 6.7 to 69 | 40 | 0.6 to 6 | - |

- Points, clicks, prices and recipes are [code]. The costs in R are computed from them.
- The clicks to split and the shop make the first ball a **ticket**: the player pays the shop once, then 5 or 6 clicks for each other ball.
- **Ticket to electricity**: 130 points (one blue, one brown). With the clicks for the Piston, about 350 clicks, so 70 s of clicking at best [guess].
- **Ticket to green**: 150 points. The Centrifuge needs 2 green balls and nothing else makes the first one. Orange and purple need no ticket: the Accelerator makes them.
- The Clicker also splits balls, 2 sparks per click: 6 sparks for a red, 10 for a blue, brown or purple, 12 for a green or orange.
- Fire ball: the Sun needs a power of about 16, so 3 lasers with orange balls at full power: 12 R per measure. The cost is 6.7 R with 12 balls at once, 69 R for only one.

---

## 3. Machines

Stages: **1** red only. **2** shop. **3** electricity (first yellow). **4** first green. **5** orange and purple. **6** Sun.

| Machine | Recipe | Factory (R) | By hand (clicks) | Sparks per measure | Part of a generator | Makes in one measure | Payback (measures) | Stage |
| :--- | :--- | ---: | ---: | ---: | ---: | :--- | ---: | :---: |
| Bumper | 3 red | 3 | 9 | 0 | 0 | Moves balls | - | 1 |
| Piston | 2 red, 2 blue, 2 brown | 18 | 26 | 0 | 0 | 1 yellow, from red. Needs one more brown to hit it | - | 2 |
| Generator | 4 yellow | 4 | 12 | makes 4 | - | 4 sparks | **2** (5 s) | 3 |
| Red Materialisator | 5 red, 1 yellow | 6 | 18 | 2 | 1/2 | 1 red | 8 (21 s) | 3 |
| Clicker | 3 red, 1 brown, 2 yellow | 10 | 20 | 2 | 1/2 | 1 click | 7 with purple, 36 with red | 3 |
| Blue Oscillator | 2 red, 4 blue, 1 yellow | 15 | 29 | 4 | 1 | 1 blue | 9.5 (25 s) | 3 |
| Press | 4 brown | 20 | 20 | 4 | 1 | 1 brown | **12** (32 s) | 3 |
| Defibrillator | 2 red, 2 yellow, 1 BallShit | 7 | 17 | 6 per black ball, 1.8 at most | 1/2 | 0.3 black (8.8 s each) | - | 3, works from 4 |
| Pen | 3 yellow, 2 blue, 1 brown | 14 | 24 | 0.4, + 0.08 per ball | 1/10 | Keeps balls | - | 3 |
| Multi Selector | 2 yellow, 2 blue, 2 brown, 2 white | **218** | 26 + 200 points | 0 | 0 | Comfort | - | 3 |
| Centrifuge | 2 blue, 2 yellow, 2 green | 24 | 28 | 8 | 2 | 1 green | 8 (21 s) | 4 |
| Accelerator | 3 red, 2 yellow, 2 orange (2 green before 2027-01-02) | 21, + 8 for the motor | 27 + 6 | 8 | 2 | 1 orange or purple | 9 (25 s) | 4 |
| Laser | 3 yellow, 2 blue, 1 orange | 15.8 | 25 | 0.8, + 0.53 ball | 1/5 | Heats the Sun | - | 5 |
| Mirror | 2 blue, 2 yellow, 1 purple | 16.8 | 21 | 0 | 0 | Bends beams | - | 5 |
| Beacon | 2 purple, 2 yellow, 1 blue | 22.6 | 21 | 2 per call | 1/2 for one call | Calls purple balls | - | 5 |
| Pinball Core | 2 orange, 2 green, 1 brown | 34.6 | 29 | 2, + 1 per ball | 1/2 and more | Points, see 5.6 | - | 5 |
| Pinball Target | 1 orange, 2 red, 1 blue | 11.8 | 17 | 0 | 0 | Up to 22 on one core | - | 5 |
| Fusion | 6 yellow, 2 orange, 2 purple, 2 green | 53.2 | 52 | 4 | 1 | 1 cold Sun in 30 s | - | 5 |
| Sun (cold body) | 6 of each of the six colors, 1 yellow, 45 sparks | 219 | - | - | - | Fire balls, Quasar, Pulsar | - | 6 |

- Recipes are [code]. Prices in sparks are [batch]. Payback, stages and "2.1 yellow" are [guess].
- The payback of the Accelerator includes its first green motor, used up after 10 fusions [code].
- Apart from the Generator, the machines of the beat follow their power well: 2.6 to 5 R for each spark they use.
- Copy, time and gold targets are not in the list of `CraftingManager`: the player cannot craft them.

---

## 4. New models

**Limits of a recipe [code]:** the balls must fit in a circle of radius 7. There is no maximum number of balls. The biggest recipe today is Fusion, with 12. A recipe matches only with the exact balls, so one recipe can be a part of another one: the preview changes while the player selects, but only the last selection counts.

| Model | Recipe (`id` x count) | Balls | Factory (R) | R per spark | By hand (clicks) | Clicks per spark | Stage |
| :--- | :--- | ---: | ---: | ---: | ---: | ---: | :---: |
| Generator | `YellowBall` x4, `BlueBall` x1 | 5 | 7.0 | 1.75 | 17 | 4.3 | 3 |
| **Double generator**, 8 sparks per measure | `YellowBall` x4, `GreenBall` x1 | 5 | 12.0 | 1.50 | 19 | 2.4 | 4 |
| **Quadruple generator**, 16 sparks per measure | `YellowBall` x6, `GreenBall` x1, `OrangeBall` x1 | 8 | 20.8 | 1.30 | 31 | 1.9 | 5 |
| Yellow ball, holds 1 spark | - | - | 1.0 | 1.00 | 3 | 3.0 | 3 |
| **Small battery**, holds 8 | `YellowBall` x2, `BrownBall` x1 | 3 | 7.0 | 0.88 | 11 | 1.4 | 3 |
| **Medium battery**, holds 16 | `YellowBall` x3, `BrownBall` x2 | 5 | 13.0 | 0.81 | 19 | 1.2 | 3, with a Press |
| **Large battery**, holds 32 | `YellowBall` x4, `BrownBall` x2, `PurpleBall` x1 | 7 | 22.8 | 0.71 | 29 | 0.9 | 5 |

How to read a recipe: yellow is the energy, brown is the case of a battery. Blue, green, orange and purple set the moment it arrives: see section 8.

**Checks:**
- The five recipes are different from each other and from all the others, also from the recipes changed in section 5.
- Batteries: each size costs less than two of the size below, by hand and in a factory. The small one costs less than 8 yellow balls.
- Double: less than two generators, by hand (-44%) and in a factory (-14%).
- Quadruple: less than two doubles, by hand (-18%) and in a factory (-13%).

**Batteries.** One spark per beat is the flow of one generator. A full battery lasts 2, 4 or 8 measures, and takes the same time to fill with one free generator. It adds no energy: it only saves the sparks that nobody takes. A new one should be empty, or it gives a part of its price back at once.

---

## 5. Problems and fixes

From the most serious to the least. These are the first proposals. The choices are in section 7.

### 5.1 The Generator is almost free
It pays itself back in 2 measures (5 s). The other machines need 7 to 12 at their best. Energy is never a problem for the player, and the big models look expensive next to it.
**Fix:** `YellowBall` x4, `BlueBall` x1. 7 R, payback 3.5 measures. The player already has blue balls: the Piston needs two.

### 5.2 Transformed balls lose value
A red ball gives 1 point for 1 R. Blue gives 0.67, brown 0.60, green 0.50, orange 0.74, purple 0.68. The best use of a spark is to sell red balls, so a big factory is not worth it.
**Fix:** `pointValue` blue 4, brown 6, green 10, orange 9, purple 11. Each one then gives 1.2 to 1.35 points per R.
**Careful:** the average ball goes from 3.5 to 6.8 points. The Quasar, the Pulsar and the rage of the black ball (1000 points eaten) use these points: change them at the same time. By hand, splitting a purple ball would give 2.2 points per click instead of 1.2 (red: 0.33).

### 5.3 The Press works for nothing
3 red balls give 3 points. The brown ball they make gives 3 points too, and costs 4 sparks. The recipe also has the longest payback (12).
**Fix:** brown at 6 points (5.2), and a recipe of `BrownBall` x3: 15 R, payback 9.5.

### 5.4 The blast of a Sun gives more balls than the Sun took
A Sun costs 219 R. Its blast throws 15 balls of each of the six colors: 489 R [code].
- One Sun, with about 155 R to heat it until it blows up [guess]: x1.3.
- A second Sun in the blast (radius 14), even a cold one, blows up for free: x2.2.

This is the only loop that gives back more balls than it takes. The Pulsar is close: 14 of each, and one Sun out of two stays.
**Fix:** `_count` 6 in `SunScreen`. The blast gives back exactly the 36 colored balls that Fusion took.

### 5.5 A fire ball is for sale, not for use
12 red balls become 480 points in 15 s: 6 points per R. On a Red Materialisator, the same ball does the work of a machine of 6 R. The player will sell it.
**But** a fire ball burns forever [code], so a placed one ends up ahead: after 40 measures (1 min 47) on a Red Materialisator (+1 point per measure), after 15 measures (41 s) on an Accelerator (+2.6 points per measure) [guess]. The problem is the quick income of 480 points, more than the lost use.
**Fix:** `pointValue` 10. That is 1.5 points per R, and the ball is worth more on a Centrifuge or an Accelerator.

### 5.6 The Pinball has no ceiling
A hit gives points x balls in play, so the score grows with the square of the balls. My estimate [guess], with 22 targets (294 R) and red balls:

| Red balls per measure | In play | Points per measure | Cost per measure (R) |
| ---: | ---: | ---: | ---: |
| 1 | 2 | 8 | 2.5 |
| 2 | 4 | 26 | 4 |
| 4 | 8 | 77 | 7 |
| 8 | 15 | 200 | 13 |

Growing is wanted (see the log of 2026-12-28). A target stays off for 3 s after a hit [code], so 22 targets take about 20 hits per measure at most: from there, the score grows with the number of balls, not with its square any more. But nothing stops it.
**Fix:** limit the multiplier to 10 balls.

### 5.7 The Multi Selector is the most expensive recipe
218 R, four times the Fusion machine, for a comfort tool that helps most at the start. The two white balls are 92% of the price.
**Fix:** one white ball: 118 R.

### 5.8 Orange and purple in the shop come too late
The shop sells a ball for 16 to 19 times its factory cost, but orange and purple for 44 and 45 times, and black for 33 times. An Accelerator with its motor and the ticket to green costs about 180, less than one of them.
**Fix:** orange 140, purple 180, black 360.

### 5.9 To watch
- **Clicker**: for a red ball it uses 3 times the energy of a Red Materialisator. It only wins with green, orange and purple balls, and nothing says it.
- **A new yellow ball is full**: a Piston gives 1 spark per measure without a generator. It is not a loop: the red ball took 2 sparks, the yellow one gives 1 back.
- **Large battery**: if each battery gives 1 spark per beat, four small ones give 4 times more at once than a large one, for 28 R against 22.8 R.
- **Green balls in a Laser**: power 3 for 8 R, like brown for 5 R. Red and orange are the best.
- **Only the white ball gets more expensive**: 150, 450, 1350, 4050... (it was 100, then x2: too easy with the factories of 2027-01-02). It triples for each white ball in the game and each one that already made the zone larger (`PriceGrowth` of its slot in `Shop.prefab`). The tenth Generator still costs the same as the first. A Red Materialisator with half a Generator pays itself back in 8 measures, so only the room and the time to craft slow the player down.

---

## 6. Points per R, all ways

| Way | Points per R | Mark |
| :--- | ---: | :--- |
| Sell transformed balls | 0.5 to 0.75 | [code] |
| Sell red or yellow balls | 1 | [code] |
| Sell fire balls, 12 at once | 6 | [guess] |
| Pinball, 22 targets, 4 red balls per measure | 11 | [guess] |
| Quasar: about 6800 points for a Sun and its heating | 18 | [guess] |

The end of the game pays 6 to 18 times more than the factory that leads to it. The step is steep because the middle is too low (5.2), not because the end is too high.

---

## 7. Decisions

2026-12-30. Célestin said yes to the fixes and left the exact values to Claude: "neither too frustrating nor too easy". All the results below are computed, not measured in the game.

### 7.1 The rule for the points of a ball

**Points of a ball = points of the balls that go in + 3 points for each 4 sparks.** So each transformation gives 0.75 point per spark, against 0.5 for a red ball. A longer factory always pays more. Use the same rule for a new ball.

| Ball | Points | Clicks to split | Points per R | Points per click | Clicker, points per spark |
| :--- | :--- | :--- | ---: | ---: | ---: |
| `RedBall`, `YellowBall` | 1 (same) | 3 (same) | 1.00 | 0.33 | 0.17 |
| `BlueBall` | 2 -> **4** | 5 (same) | 1.33 | 0.80 | 0.40 |
| `BrownBall` | 3 -> **6** | 5 (same) | 1.20 | 1.20 | 0.60 |
| `GreenBall` | 4 -> **11** | 6 -> **7** | 1.38 | 1.57 | 0.79 |
| `OrangeBall` | 5 -> **9** | 6 (same) | 1.32 | 1.50 | 0.75 |
| `PurpleBall` | 6 -> **12** | 5 -> **7** | 1.36 | 1.71 | 0.86 |
| `FireBall` | 40 -> **20** | never splits | - | - | - |

- Green 11 and purple 12, not 10 and 11 as in 5.2: with 10 and 11, a Centrifuge and a purple Accelerator would pay less per spark than a Blue Oscillator.
- More clicks for green and purple: without them, a purple ball would give 2.4 points per click, and a Clicker on it 1.6 times more per spark than any machine.
- Fire ball at 20, not 10 as in 5.5: at 10 it would be worth less than a purple ball, so cooking a purple ball would lose points. At 20, a Sun with its 3 lasers and its Fusion machine pays itself back in about 11 measures, against 4 or 5 before.

### 7.2 All the values

| Value | Old | New | State |
| :--- | :--- | :--- | :--- |
| `pointValue` and clicks of 7.1 | see 7.1 | see 7.1 | **Applied** (6 `BallDataSO`) |
| `Press` recipe | 4 brown | **3 brown** | **Applied** |
| `MultiSelector` recipe | 2 white (218 R) | **4 yellow, 4 blue, 4 brown** (36 R) | **Applied** |
| `Blueprint` recipe | - | **4 green, 4 blue, 2 orange** (57.6 R) | **Applied** |
| Price of a copy | - | **twice the points of all its balls** | **Applied** (`Blueprint.cs`, `PriceFactor`) |
| `Generator` recipe | 4 yellow | **4 yellow, 1 blue** (7 R) | **Applied** |
| Shop, orange / purple / black | 300 / 400 / 600 | **200 / 250 / 400** | **Applied** (`Shop.prefab`) |
| Sun, `_count` | 15 of each color | **8** | **Applied** (`SunScreen.prefab`) |
| Quasar, `_bonus` | 5 | **3** | **Applied** (`Quasar.prefab`) |
| Pulsar, `_pointFactor` | 1 (`int`) | **0.5** (`float`) | **Applied** (`Pulsar.cs` and `Pulsar.prefab`) |
| Black ball, `_ragePoints` / `_warningPoints` | 1000 / 700 | **2000 / 1400** | **Applied** (`BlackBall.prefab`) |
| Black ball, `_growth` | 0.025 | **0.0125** | **Applied** (`BlackBall.prefab`) |
| Pen, `_upkeepPerPoint` | 0.0005 | **0.00025** | **Applied** (`PenMachine.prefab`) |
| Pinball, multiplier | balls in play | balls in play, **20 at most** | **Applied** (`PinballCore.cs` (`Hit` and `_multiplierText`)) |

Kept on purpose:
- The recipes of the double and quadruple generators and of the small and medium batteries. The large battery takes a purple ball instead of a green one: see section 8.
- Four small batteries give 4 sparks per beat, one large battery gives 1: it is a choice between flow and room.
- The Pulsar still throws 14 balls of each color: it is a game of skill, a clean run must pay.
- Shop prices of red, blue, brown and green.

### 7.3 Why these values

- **Generator:** 17 clicks instead of 12, payback 3.5 measures. The other machines take about 1.5 measures more. Cost per spark: 1.75, 1.50, then 1.30 R, so each bigger generator is worth it.
- **Multi Selector:** no white ball anymore: it was only a price to pay in the shop. 36 R or 52 clicks, with the three colors of its stage. It is still twice the price of any machine of that time (Piston 18 R, Press 15 R), because it is only comfort.
- **Fire ball outside of a machine:** it destroys the balls it touches, and a machine in 5 contacts, or in 7 to 8 s if it stays against it (`MachineBurns`, one burn cools down in 12 s). Nothing gives points back. A free fire ball is a danger for the factory: a pen, a shield or a machine to put it on is part of its price. The balls that cook around a Sun are safe, or 12 at once would be impossible.
- **Trash:** it gives back half of the points of a thing, rounded down for each one. Feeding a ball to Nothing always gives more, and a copy of a blueprint thrown away gives back a quarter of its price.
- **Blueprint:** a copy is paid with points. At the price of its balls, feeding Nothing or copying would be the same thing. At twice this price, the machine made by hand stays the good deal, and a copy pays for the time it saves. A generator, a Red Materialisator, a Blue Oscillator and two cables: 70 points. A ball taken back from a copy gives half of what it cost. Fire balls are never copied.
- **Shop:** the balls are worth about twice as much, so the prices go down less than in 5.8. Clicks between two tickets, with the best ball in hand: 150 (blue), 100 (brown), 125 (green), 127 (orange), 159 (purple), 233 (black). Before: 150, 200, 250, 450, 480, 500.
- **Sun:** 8 and not 6. One blast gives back 261 R for 374 R, so 70%. A cold Sun added in the blast brings 42 R more than it costs, for 11 measures of a Fusion machine: a small reward for a dangerous show, not a loop to live on. Before: 270 R.
- **Quasar, Pulsar:** the points of the balls are about twice as high (average 3.5 -> 7.2), so these factors keep their scores: about 8400 for a Quasar (before: 6800) and 7200 for a Pulsar at 80% (before: 7000).
- **Black ball, Pen:** same reason. It gets angry after the same number of colored balls as before. Fed only with red balls, it takes twice as long.
- **Pinball:** 20 and not 10 as in 5.6. The design wants a big factory to be useful. With 22 targets, the ceiling is about 390 points per measure for one core. For more, the player builds another one.

### 7.4 Payback in points

Machine and its share of generators (7 R for 4 sparks), divided by the points it adds in each measure.

| Machine | Before (measures) | After (measures) |
| :--- | ---: | ---: |
| Red Materialisator | 8 | 9.5 |
| Blue Oscillator | 19 | 7.3 |
| Press | never | 7.3 |
| Centrifuge | 32 | 6.3 |
| Accelerator | 14 | 7.3 |

### 7.5 Tests

`PinballTests`, `SunTests`, `BlackBallTests` and `PenTests` use the new values.

### 7.6 To check in the game

- The first 5 minutes: 250 clicks before the first yellow ball, plus the Piston. Too long or too short?
- The heating of a Sun (155 R) and the Pinball at 15 to 20 balls: both are estimates.
- No price grows: the tenth machine costs the same as the first. If the middle of the game goes too fast, this is the next lever.

---

## 8. When the generators and the batteries arrive

2026-12-30. From Célestin's document "Les envies de Nothing". Its rule: **a machine shows up in the journal when all its balls are known and Nothing has reached the right wish.** So the last color of a recipe sets the moment, and the wish only separates two machines of the same color.

| Order | Model | Recipe | Last ball the player learns | Wish that shows it | Worth, if fed to Nothing |
| ---: | :--- | :--- | :--- | :--- | ---: |
| 1 | Generator | 4 yellow, 1 blue | Yellow | 3. The dream of the yellow ball | 8 |
| 2 | Small battery | 2 yellow, 1 brown | Yellow | 4. One red per measure | 8 |
| 3 | Double generator | 4 yellow, 1 green | Green | 5. Red, blue, red, blue | 15 |
| 4 | Medium battery | 3 yellow, 2 brown | Yellow | 6. 12 greens, just before the first feast | 15 |
| 5 | Quadruple generator | 6 yellow, 1 green, 1 orange | Orange | 15. Six purples, after the Beacon | 26 |
| 6 | Large battery | 4 yellow, 2 brown, 1 purple | Purple | 9. One orange and one purple per measure | 28 |

**Why this order:**
- **Never two at once.** With a green ball, the large battery came with the double generator. With a purple one, each model has its own moment, and the price goes up by steps: 8, 8, 15, 15, 26, 28 points.
- **Generator, then small battery.** A Generator gives 4 sparks per measure and the first Red Materialisator takes 2. The player sees sparks with nowhere to go, and the next wish gives them a place.
- **Medium battery with a feast.** A feast asks for many points in one measure. That is the first time it is useful to save up and spend all at once.
- **Double generator with green.** The Centrifuge needs green balls too, and takes 8 sparks per measure: exactly one double.
- **Quadruple with orange.** The Accelerator, the Pinball and the Fusion machine all come around orange, and one Generator each is not enough any more.
- **Large battery last.** A Fusion takes 45 sparks. A large battery holds 32 of them.

- **Blueprint with orange.** It comes with wish 6, 12 greens. The player starts to build the same factory again at this moment.

**The journey** is the one of Matheo's page "Envies de Nothing": 11 wishes, in `Scripts/Data/Wishes`. The page has one generator and no battery, so only the places of the other models come from here.

---

## 9. The balls that roll

2027-01-01. The balls braked so hard that a red one stopped 2.7 units after its machine, which is less than the width of a machine. In the save of Matheo, 43 machines out of 58 were bumpers: 129 R, against 165 R for all the other machines.

**The rule:** a ball that something **throws** (a machine, a bumper, a fast hand, or a hit by a ball that rolls) brakes at 1.1 and bounces. Under 0.8 unit per second it is at rest: its brake is 3 again, as before.

So everything that pushes a ball without throwing it keeps its value: the pull of the Sun, the blasts of the Sun and the Pulsar, the shockwave of the Press, the two halves of a split.

| Way out | Speed, old | Speed, new | Distance, old | Distance, new |
| :--- | ---: | ---: | ---: | ---: |
| Blue Oscillator, Clicker | 6 | 6 | 2.0 | 5.0 |
| Red Materialisator | 8 | 8 | 2.7 | 6.8 |
| Piston | 10 | 10 | 3.3 | 8.6 |
| Centrifuge, Accelerator | 14 | **10** | 4.7 | 8.6 |
| Bumper | 22 | **16** | 7.3 | 14.1 |
| Beacon, purple ball | 25 | **12** | 8.3 | 10.4 |
| Beacon, the others | 12 | **7** | 4.0 | 5.9 |

Distances are computed from the values, in units, without an obstacle.

**They do not roll:** the brown ball (nothing brakes it, it falls), the black ball (it walks), the First Ball (Nothing would throw it across the zone), the fire ball (it burns what it touches). A bumper still gives them 22.
**A yellow ball** only rolls when a machine or a bumper throws it, and it links nothing on its way. A hit never makes it roll: the cables stay in place.

**What it changes in the economy:**
- **The machines make the same number of balls.** Their beat and their energy did not change. All the values of sections 2 to 8 stay.
- **Moving balls costs about half.** To cross 30 units, a red ball needs 2 bumpers and not 4. A bumper keeps its price of 3 red.
- **A bumper holds a ball until the next half beat**, 0.08 to 0.33 s more or less. A long line starts later, but gives as much: a bumper can let 6 balls go in each second.
- **Nothing cleans the floor for free.** A breath that pulled the lost balls was tried on a page and refused.

**To watch:** the time to reach the first Generator, and the number of balls on the floor after an hour.
