# KenZzz

Your people need sleep. Each keeps a stamina value from 0 (collapse) to 100 (fully rested), shown as the **Stamina** bar on the medical panel
after Hunger (`AddMedicalMeter`). Awake, it drains; in a bed, it refills. A clean-room mod: no engine change, no records (`KenZzz.mod` ships
empty).

## Stamina

Every 15 ticks (half a second), after every other system (`SystemAnchor.End`), each character that tires changes by its activity's rate times
the game time since the last update (15 ticks, 1/218 of a game hour).

| Activity | When | Per game hour (defaults) |
| --- | --- | --- |
| Idle | standing or sitting, knocked out by a blow, carried | -100 / Hours awake x 0.6 (-3.3) |
| Walking | flat speed over 2, up to 1.3 x the race's walk speed | -100 / Hours awake (-5.6) |
| Labour | working a machine (`Operating`) | x 1.3 (-7.2) |
| Running | flat speed over 1.3 x the race's walk speed | x 1.5 (-8.3) |
| Fighting | in combat | x 2 (-11.1) |
| Bed | lying in a bed lain in with `sleepinbed` | +100 / Hours in a bed (+16.7) |
| Camp bed | lying in any other bed (`sleeponfloor`: bedrolls) | +100 / Hours in a camp bed (+12.5) |
| Captive | locked in a cage or on a pole | +100 / Hours as a captive (+7.1) |

Carrying more than the character can (`Fighter.EncumbranceFactor` below 1) adds 0.3 to an awake activity's share. Stamina stays between 0 and
100.

## Who tires

- The player's people. A robot (Skeleton) never does.
- Animals only with **Animals tire**.
- Characters outside the player's faction only with the `Npcs` setting, which is not on the Settings screen yet, so it stays off.
- Characters out of the world (dormant) are skipped until they return. A character tracked for the first time starts at 100.

## The bar

Filled by stamina; its number is stamina rounded up. The tooltip names how the character feels: Rested (80 and up), Awake (41 to 79), Drowsy
(21 to 40), Weary (6 to 20), Spent (5 or less).

## Settings

| Setting | Default | Range |
| --- | --- | --- |
| Hours awake | 18 | 8 to 48 |
| Hours in a bed | 6 | 2 to 16 |
| Hours in a camp bed | 8 | 2 to 24 |
| Hours as a captive | 14 | 2 to 48 |
| Animals tire | off | |

## Saves

Stamina is saved with the game (`IModSaveData`, system `kenzzz-stamina`) by lasting id, in lasting id order, and goes into the state hash.
Layout 1: the version, the count, then each lasting id and stamina. A layout newer than the build knows loads as empty, so everyone starts
rested. A dead character is dropped.
