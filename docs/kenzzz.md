# KenZzz

Your people need sleep. Each keeps a stamina value from 0 (collapse) to 100 (fully rested), shown as the **Stamina** bar on the medical panel
after Hunger (`AddMedicalMeter`). Awake, it drains; in a bed, it refills. Low stamina makes them Tired, a good night makes them Well rested,
and at 0 they collapse. A clean-room mod: no engine change, no records (`KenZzz.mod` ships empty).

## Stamina

Every 15 ticks (half a second), after every other system (`SystemAnchor.End`), each character that tires first takes any rest from a bath or
massage, then changes by its activity's rate times the game time since the last update (15 ticks, 1/218 of a game hour), then collapses at 0,
then gets its effects and bar.

| Activity | When | Per game hour (defaults) |
| --- | --- | --- |
| Idle | standing or sitting, knocked out by a blow, carried | -100 / Hours awake x 0.6 (-1.7) |
| Walking | flat speed over 2, up to 1.3 x the race's walk speed | -100 / Hours awake (-2.9) |
| Labour | working a machine (`Operating`) | x 1.3 (-3.7) |
| Running | flat speed over 1.3 x the race's walk speed | x 1.5 (-4.3) |
| Fighting | in combat | x 2 (-5.7) |
| Bed | lying in a bed lain in with `sleepinbed` | +100 / Hours in a bed (+16.7) |
| Camp bed | lying in any other bed (`sleeponfloor`: bedrolls) | +100 / Hours in a camp bed (+12.5) |
| Captive | locked in a cage or on a pole | +100 / Hours as a captive (+7.1) |

Carrying more than the character can (`Fighter.EncumbranceFactor` below 1) adds 0.3 to an awake activity's share; Exhausted multiplies an
awake drain by 1.25. Stamina stays between 0 and 100. With the default pace, a character up at 6 am and in bed at 10 pm ends the day above
40, so without Tired, after 16 hours of walking (54) or labour (41); only a day of running (31) or fighting makes it Drowsy.

## Sleeping in shifts

A squad sharing bedrolls sleeps in turns, so those who slept first keep watch without losing their rest. With **Sleep in shifts** (on by
default), after midnight and before sunrise (hour of day below 12 and not `World.Daytime`), a character at 80 stamina or more that lay in a bed
or bedroll (not a cage) within the last 6 game hours goes on watch. Until sunrise it loses stamina at half its awake rate and never drops below
80, however long ago it got up. The watch ends at sunrise or when the setting is turned off.

## Effects

Status effects follow the shared convention (MeitouClient `docs/modding-status-effects.md`): amounts in `Terms`, penalties as `Scale` so they
add up with other mods'. Tags and priority are set only on a game that has `StatusEffect.Tags` and `Priority` (found by reflection).

| Effect | Id | When | Does | Tags |
| --- | --- | --- | --- | --- |
| Tired (Bad, 3 stacks) | `kenzzz.tired` | stamina 40 or less: 1 stack (Drowsy), 20: 2 (Weary), 5: 3 (Spent) | -10% per stack on every skill and attribute but Strength and Toughness, and on walk, run and swim speed | `derived`, `fatigue`; priority 1 |
| Exhausted (Bad) | `kenzzz.exhausted` | a second collapse within 72 game hours | 24 game hours: stamina drains 25% faster | `fatigue` |
| Well rested (Good) | `kenzzz.rested` | a real bed brought stamina to 90, until it drops below 80; never with Exhausted | +5% on the same skills and attributes | `derived`, `rest` |

Tired and Well rested are derived: put on again every 825 ticks (a quarter game hour) for 0.3 game hours, and at once when the tier changes.
So they lapse when the mod is switched off, and a cure that removes them (a Bathhouse soak clears every Bad effect) gives relief until the next
putting on. Exhausted runs on its own timer; a cure that removes it ends the faster drain too.

## Collapse

A character awake and not resting at 0 stamina is knocked out where it stands for 30 seconds (`MedicalState.KnockOut`) and gets enough stamina
for 1 to 4 game hours of walking (2.9 to 11.4 by default), rolled with `Rng.Hash` from the world seed, its lasting id and the tick. Players
cannot lie down on the ground by choice.

## Baths and massages

Read from the Bathhouse mod by effect id, with no reference to it: when `bathhouse.soothed` (a soak) or `bathhouse.massaged` (a full massage)
has more time left than at the last update by over 30 ticks, it was given again. A soak gives back **Stamina from a bath** (15), a massage
**Stamina from a massage** (80), and either holds off Tired for **Relief after a bath or massage** (6 game hours), however low stamina gets.
Without Bathhouse nothing happens.

## Auto-Sleep

A tick button on the squad overview's AI tab (`AddSquadAiOptions`), on by default, for the player's whole faction as the game's own options
are (in a shared game each player's faction has its own); saved with the game. With it on, people go to bed and get up on their own; with it
off, they do neither.

Going to bed: every update, a player character at or below the line (below) that is awake, on its feet, not fighting, carrying or carried, not
in a bed or cage and has no order of the player's queued is sent to the best free bed the game's own bed search finds
(`FixtureRegistry.FindBed`), through the player's own Sleep order (`World.GiveOrder` with `TaskType.UseBed`). So walking, rent, power and lying
in are the game's. A member working a job is sent too; its job list is not touched, so it picks up again once up. A member with a leg cut off or
crushed and no prosthetic is never sent: the game, as the original, lets it leave a bed only when someone lifts it out. Two members are never sent to
the same bed in one update, and one that did not get there is sent again after a game hour.

The line: in daytime (`World.Daytime`) **Sleep by Day** (0 to 100, default 20, Weary); at 0 nobody is sent to bed in daytime, so people stay up
until dark (collapse still applies). After dark, the higher of 20 (Weary) and Sleep by Day; **Sleep at Night** (0 to 100, default 0) raises it
further: a member below it is sent to bed the same way, and at 0 it adds nothing. With Auto-Sleep off neither does anything.

Getting up: a member Auto-Sleep sent to bed gets up at 100 stamina, by the player's move order to the spot it lies on; one still healing stays
until the game's own rule counts it healed (rested level above 0.9, a part within 0.5 of its maximum counting as full, a crushed limb, which never heals, left out). Auto-Sleep remembers the
bed while the member walks there (its front order is that Sleep order) or lies in a bed, and forgets it once neither holds, so a member the
player orders to bed, or whose trip to bed the player replaced with another order, sleeps until the player gets it up.

**Pay for beds** (off by default) lets Auto-Sleep's search, and only that search, take a bed the player rents (an inn bed) when the rent is paid
or the sleeper's faction has the money (a clan's own, never the host's): the mod's bed filter (`IBedFilter`) admits it. The Sleep order pays
the rent as it does for the player.

## Heal cheats

The game's debug heals restore stamina too: while **Auto heal** is on for its faction (`PlayerFaction.AutoHeal`: the F10 menu's tick, or the
console's gigachad mode), every player character that tires stays at 100; a one-off heal (`DebugHeal`) fills the stamina of each character it heals.

## Barks

A player character says a line over its head (`World.Bark`) when stamina first drops to Drowsy (40), when it first drops to Spent (5) and when
it wakes from the recovery coma, at most once every 6 game hours. The line is picked with `Rng.Hash`. The lines are in
`KenZzz/Talk/SleepLines.cs`: written for this mod, no dashes or semicolons (a test checks), about one in five about the speaker.

## Character panel

- An **Awake** line under the stats for each tracked character not in a bed: whole game hours since it last rested (in a bed or cage), its
  stamina in the tooltip (`AddCharacterPanelLines`).
- An **Asleep** status with its stamina for one lying in a bed, shown only when the game shows it no status of its own (`AddCharacterStatus`).
- The system gathers the readings at each update and publishes them in the snapshot; the panel only reads them (Multiplayer below).

## Multiplayer

In a shared game only the server runs the stamina system; a joined player's game has no world, and every clan is a faction of its own.
- The system is an `ISnapshotSource`: with each snapshot it publishes `KenZzzView` (the panel readings and each faction's Auto-Sleep option),
  registered with `RegisterSnapshotExtra` as `kenzzz:view` so it reaches joined players. The AI tab and the character panel read it from the
  shown snapshot, the tab for the viewer's faction (`WorldSnapshot.Viewer`).
- The Auto-Sleep press (`SleepWhenTiredCommand`) is registered with `RegisterCommand` as `kenzzz:auto-sleep`; the server takes it from any seat
  that plays a faction and sets that faction's option.
- Rent and Auto heal are the sleeper's own faction's. Both APIs and `Viewer` need Meitou 0.28.0 (apiVersion 9); the rent each faction paid
  (`BedSystem.RentPaidByFaction`) needs 0.29.0, the floor.

## Who tires

- The player's people. A robot (Skeleton) never does.
- Animals only with **Animals tire**.
- Characters outside the player's faction only with the `Npcs` setting, which is not on the Settings screen yet, so it stays off.
- Characters out of the world (dormant) are skipped until they return. A character tracked for the first time starts at 100.

## The bar

Filled by stamina; its number is stamina rounded up. The tooltip names how the character feels: Rested (80 and up), Awake (41 to 79), Drowsy
(21 to 40), Weary (6 to 20), Spent (5 or less).

## For other mods

`KenZzz.KenZzzApi` (static, `Version` 1) is read by reflection, never through an assembly reference, so a mod works with or without KenZzz in
either load order. Each method takes `(World, CharacterId)`, answers for the running world, and gives null or false when it runs no KenZzz:

- `Stamina`: 0 to 100, null for one KenZzz doesn't track.
- `WantsInBed`: its faction's Auto-Sleep is on and its stamina calls for bed now (the line in Auto-Sleep). A mod that orders the character
  should give no orders while it holds, since Auto-Sleep sends only a member with no order queued.
- `SentToBed`: Auto-Sleep sent it to bed and it is on its way or lying there. An order would replace the trip or get it up.

## Settings

| Setting | Default | Range |
| --- | --- | --- |
| Hours awake | 35 | 8 to 48 |
| Hours in a bed | 6 | 2 to 16 |
| Hours in a camp bed | 8 | 2 to 24 |
| Hours as a captive | 14 | 2 to 48 |
| Stamina from a bath | 15 | 0 to 100 |
| Stamina from a massage | 80 | 0 to 100 |
| Relief after a bath or massage | 6 | 0 to 24 |
| Sleep in shifts | on | |
| Sleep by Day | 20 | 0 to 100 |
| Sleep at Night | 0 | 0 to 100 |
| Pay for beds | off | |
| Animals tire | off | |

## Saves

Stamina is saved with the game (`IModSaveData`, system `kenzzz-stamina`) by lasting id, in lasting id order, and goes into the state hash. Layout
8: the version, the count, then for each the lasting id, stamina, its collapses within the window (count, then game hours), the relief's end, the
Bathhouse effects' time left at the last update, whether it slept well, its last rest, its last time in a bed or bedroll whether it is on watch
and the bed Auto-Sleep sent it to (a flag, then the id); then the Auto-Sleep option of a faction that set none (on in a game that saved none);
then the count and each faction's own option (faction index, value). Older layouts (1: id and stamina; 2: no last rest or option; 3: no last
rest; 4: no last bed; 5: no watch; 6: no Auto-Sleep bed; 7: one option for every faction) still load. A layout newer than the build
knows loads as empty, so everyone starts rested. A dead character is dropped.

## Workshop page

The Steam Workshop description is `docs/workshop/description.bbcode` (Steam's BBCode), set on the item when it is created
([publishing](steam-workshop.md)). steamcmd keeps its line breaks and ends a value at a double quote, so it has none. Its pictures are files in
`docs/workshop/` linked from `beta` on raw.githubusercontent.com: replacing a file there changes the page with no upload. The item's preview
is `docs/workshop/preview.png` (512 x 512, under Steam's 1 MB).

## What's new

Once a world runs, when the mod is newer than the version the player last saw, the shared What's new window (GutenStructure
docs/whats-new.md) lists each release since from `KenZzz/changes.json` (newest first). Its X, Esc or a click outside it closes it and keeps
the version in the hidden setting `SeenVersion`. Each player-facing version bump adds an entry at the top.

## Languages

The mod's text is in every language Kenshi ships (GutenStructure docs/translations.md): `KenZzz/Locale/<code>.json` holds one catalogue per
language, embedded in the assembly. `ModText.Register` gives it to the engine for the settings and other engine-drawn texts; other texts go
through `ModText.Get`/`Format` where the mod makes them. A new or changed text needs its line in all nine catalogues (the shared tests check).

