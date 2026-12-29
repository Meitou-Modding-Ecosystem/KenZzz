# Flesh and Fear

A survival mod where body and mind weigh the same: the world can kill you and it marks you. In development (0.1.0, stages 1 to 4: the base,
stress and memory, temperature, water). Sleep stays with KenZzz; neither mod needs the other. Animations still to be made: [flesh-and-fear-animations.md](flesh-and-fear-animations.md).

## Needs

Every 15 ticks, after every other system, for each of the players' people (no robots, animals or NPCs yet).

| Need | Changes | Tiers |
| --- | --- | --- |
| Thirst | 100 to 0 in 60 game hours; running x1.5, fighting x2, bleeding x1.3, heat up to x2 | Thirsty at 25 and 10 |
| Temperature | goes to that of the surroundings by 40 % of the gap an hour, see [Temperature](#temperature); -95 freezing, 95 heatstroke | Cold at -40 and -75, Overheated at 40 and 75 |
| Stress | see [Stress](#stress) | Tense at 40, Afraid at 70 and 90 |

Freezing and heatstroke knock the person out for as long as they last; without water it collapses again at the start of every hour. From -95 or 95 on
the cold kills in 6 game hours, the heat in 3; time out of it wears those off twice as fast. Thirst kills in 12.

- **Difficulty:** Normal and Brutal have the same consequences, death included; Brutal is 1.5 times as fast. Light is 0.6 times as fast, and never kills or costs a limb.

## Water

| Holds | Water | |
| --- | --- | --- |
| Canteen (new, 2x2, worn in its own slot and seen on the right hip) | 100 | sold in bars, farm shops and general trade; stays when empty |
| Water Jug | 50 | drunk whole; what is too much goes into the canteens |
| Water (barrel) | 300 | keeps its rest |

- **By itself**, awake, unafraid and out of a fight, a person drinks at 40 from what it carries: canteens, then jugs, then barrels. Foul water only from 25.
- **Right click** drinks from a jug, a barrel or the worn canteen; when not thirsty, a jug or barrel tops the canteens up.
- **Wells** and other buildings that make water, within 60 units, standing: drink and fill the canteens, foul water poured out first.
- **Open water**, feet or waist deep, standing: fills canteens that are nearly empty (25), and is drunk from 25 without good water at hand. It is foul.
  Where the region's water is acid there is none.
- **Foul water** spoils the canteen it goes into. One drink in three makes Sick for 12 hours: weaker, slower, thirst x1.5. A quarter hour standing by a
  fire, with no enemy near, makes it good.
- **Rain** fills carried canteens by up to 20 an hour, not under a roof; acid rain does not.
- **Companions** within 100 units give 25 to someone at 10 or less, also to someone who collapsed, unless they are that dry themselves.

- **Give water** (hold the right button on someone below 95): the first selected character walks over and gives what is missing, also to someone knocked out.

Every shop stocked with jugs or barrels gets at least a canteen, three teas and a cooling cloth. Skeletons show a worn canteen but never drink.

The canteen's model is ours (`ItemModels/canteen.glb`); without the deployed model it shows as the game's Water Jug. The inventory window's own button on the
slot hides it on the character.

## Temperature

What the surroundings pull a body to, on the scale of the need itself. The game has no temperatures, so they are the mod's.

- **Region and hour:** a day and a night value per region (`Weather/Climate.cs`), smoothly between 14:00 and 2:00. Unnamed regions: 20 and -25.
- **Under a roof** (a building, or another mod's shelter): 40 % of it, and no rain or wind.
- **Rain** up to -15, **wind** up to -10 (twice that when soaked), **soaked** -40.
- **Effort:** running +8, fighting +12. **Metal armour** in the heat up to +25; a **hat** by day takes 15 % off the heat.
- **Clothes** covering the whole body halve the cold.
- **A bed** halves the cold once more.
- **A fire** within 40 units warms to 20 at most, less out to 100: campfires, cooking pits and the like, of towns, camps and bases. Not torches, and not
  through a wall. It also calms (15 stress an hour) and dries.
- **Tea** (right click, by a fire, 20 water of any kind): +15 when cold, -10 stress, and 25 of the surroundings' cold kept off for 4 hours.
- **Cooling cloth** (right click, when hot, 15 water, foul first, or free at a well or in water): -15 when hot, and 25 of the heat kept off for 3 hours.
  It is not used up.
- **Races:** Scorchlanders and Hivers feel 75 % of the heat and 115 % of the cold, Shek 85 % of the cold.

**Wet**, 0 to 100: deep water soaks at once (feet 25, waist 60), rain by up to 60 an hour (less in clothes that stop acid rain). Dries 20 an hour, faster in
warm air, 150 more at a fire. The Wet effect shows from 30.

**Freezing** also takes 4 flesh an hour off each arm and leg, never below 5.

### Frozen limbs

- **Frozen:** after the first hour of freezing, each arm and leg has 8 % an hour to freeze through (half that in clothes covering everything). A frozen or dead leg
  limps, an arm hangs and holds nothing.
- **Thaw:** once the body is above -40 the limb comes back, or is dead: 25 % plus 10 % for each hour it was frozen, at most 90 %.
- **Dead:** never heals. After 12 hours it poisons the blood (weaker, slower), after 72 it kills.
- **Amputation:** hold the right button on the person, "Amputate left leg". The first selected character cuts, within 40 units, awake, with a working arm;
  it may be the same person. 30 blood lost at no Medic skill, 8 at 100, x1.3 on oneself; a first aid kit (20 charges) closes the wound. 30 stress. The
  stump takes the game's prosthetics.
- **Look:** it grows from the hand or foot up. Below -60 the clothing's ends frost over; ice climbs a frozen limb in 3 hours and melts as the body warms
  up; black flesh climbs a dead one in 12. Clothing frosts over or goes black through a character surface hook (`items/shaders/frost.glsl`), whose number the engine does not give to
  bare skin, so ice or dead flesh hangs on the forearm or shin bone (`ItemModels/ice-*`, `dead-*`, three steps each).

## Stress

Gains follow the difficulty's pace; those marked D are 1.25 times as high in the dark outside.

| Cause | Stress |
| --- | --- |
| A blow | 15 % of its damage, 1 to 8; x1.5 from a feared kind, x0.5 from prey |
| Beaten down / a friend within 600 beaten down / killed | 15 / 12 / 25 |
| A kind never met (D) | 5 |
| A feared kind within 800 (D) | 1 a second, to 75 |
| More than two enemies to each of its side (D) | 1 a second, to 85 |
| Chased (D) | 0.7 a second, to 80 |
| Water at 10, cold or heat at 75 | 11 an hour, to 70 |
| Four or more dead people within 200 (D) | 0.3 a second, to 50 |
| Beating an enemy down / ending a fear | -8 / -20 |
| Eating | -0.1 for each unit of food |
| A bottle of Grog, Sake, Cactus Rum or Bloodrum (right click, not in a fight) | -20, and -5 water |
| Time | -5 an hour with enemies about, -10 without, -15 by a fire, -20 in bed |

A bottle makes Drunk for 4 hours: 8 % clumsier and a shorter sight, up to three at once.

**Panic** at 90 with an enemy near: the person drops its fight and orders, runs from the enemies and takes no orders, until 6 seconds without sensing
an enemy, 40 seconds of running, or a fall. It ends at 80 stress or less. No single cause but blows and friends falling reaches 90. Nobody carried,
locked up, enslaved, in bed or at a turret panics. The run is a move order: the game's own flee system is for NPCs.

**Comfort** (hold the right button on someone stressed from 40, anxious or gloomy): the first selected character walks over and takes off 25 stress (35 when
Confident) and 12 of anxiety and of gloom, and ends a panic. Once in 4 hours for each person; not by someone at 70 stress, and not to someone knocked out.

## Memory

Each person remembers each kind it met: an animal by race, a person by faction. Score = 3 x friends killed + 2 x own defeats - enemies beaten down.

- **Feared** from 2: 10 % less damage to that kind; the stress icon's tooltip names the worst three.
- **Prey** from -10 down: 5 % to 15 % more damage.

A fall is blamed on whoever struck last, within a game hour; fainting of a need blames nobody.

## Moods

What days leave in a person, 0 to 100 each and any at once (`Mind/Moods.cs`). Each adds less the fuller it is. Icon from 20, one stack from 40, two from 75.

| Mood | Grows | Fades | Each stack |
| --- | --- | --- | --- |
| Confident | 14 a win, 25 a fear ended | 3 a day; 25 a defeat, 15 a friend's death | +5 % melee attack and defence, 10 % less stress, -5 % sight |
| Anxious | up to 60 a day with stress from 40; 30 a defeat or panic | 4 a day calm, 8 by a fire or in bed | +5 % sight, 10 % more stress, calms 15 % slower |
| Gloomy | 55 a friend's death seen or a limb dead; 40 a day dried out, frozen, overheated or starving | 4 a day, 7 with friends near; 5 a win, 15 a fear ended, 0.02 a unit of food | -6 % at work skills, calms 15 % slower |

Two bad moods at their worst still leave 40 % of the calming, so nobody is stuck. `MoodTests` lives 300 people for a month: a quiet life leaves about
1 in 9 with a mood, a violent one 7 in 10, and 1 in 100 with a bad one at its worst.

## Icons

The selected character's needs, not on the medical panel (the game takes four bars from all mods together, and more rows than nine cut the names).
Each is a small shape (`items/ui`) that fills with colour from below; the pointer over it says the rest.

- **Drop:** water; brown from 25 down; the pointer also tells what the canteens hold.
- **Thermometer:** blue when cold, red when hot; the pointer also tells whether it is wet, where it is going, and the frozen and dead limbs.
- **Bolt:** stress, and the worst fears.
- **Star, spiral, cloud:** confident, anxious, gloomy; hidden below 20.

On the game's own interface they stand above the squad panel; on the Meitou interface they are a dock to move, scale or hide (HUD Edit Mode).

## Sounds

People are heard breathing and shivering (`Sound/`), calm ones not at all. Stress from 40, anxiety from 30 and heat from 40 make the breath faster (17 to
48 a minute) and louder; cold from 40 makes it tremble and the teeth chatter. The four nearest the camera within 300 units are heard, not while paused
or down. *Breathing volume* in the settings turns it down or off.

Each race and sex has the voice the game gives it (`VO_Races`): human man and woman, Shek man and woman (their own heavy breath out, a deeper and slower
one), and Hive people, who rattle instead of chattering. Skeletons do not breathe. The breaths are cut from the player's own `VO_Bank.bnk` as the game
starts, so the mod ships no recording; only the teeth are made up. Each player's game makes the sound from the view the icons use.

## Saves and multiplayer

Needs are saved by lasting id (system `fleshandfear-needs`, layout 7; 1 to 6 still load) and enter the state hash. A canteen's water is the item's
charges; foul water and a barrel's rest are the mod's tag on the item. The world's owner runs the system. A joined player's game gets the icons through the
snapshot extra `fleshandfear:needs`, and its orders reach the server as the commands `fleshandfear:amputate` and `fleshandfear:care`.
