# Flesh and Fear: animations to make

The mod's rules work without any of these. When a file is in its folder, the game loads it at the next start and the mod can play it: no code or
`.mod` change.

- Folder: `FleshAndFear/items/animations/<name>/`, each with a `brief.txt`.
- Files: `<name>_male.skeleton` and `<name>_female.skeleton` (Ogre skeletons on Kenshi's 30-bone human rig). One alone serves both sexes.
- The clip inside the file has exactly the folder's name.
- Clips are made for someone standing still. Shaking while walking would be done in code, not by a clip.

| Name | Plays | Length | What it shows |
| --- | --- | --- | --- |
| `ff_shiver` | loop | 2 s | Standing, arms wrapped round the body, shaking from cold. |
| `ff_warm_hands` | loop | 4 s | Standing at a fire, holding out and rubbing both hands. |
| `ff_overheated` | loop | 4 s | Standing bent a little, wiping the brow, breathing hard. |
| `ff_drink` | once | 3 s | Standing, lifts a flask in the right hand to the mouth, drinks, lowers it. |
| `ff_drink_ground` | once | 5 s | Kneels at water, scoops with both hands, drinks, stands up. |
| `ff_vomit` | once | 4 s | Doubles over, hands on knees, retches twice, wipes the mouth. |
| `ff_cough` | once | 2 s | Standing, coughs into a fist. |
| `ff_stumble` | once | 2 s | Running, trips, catches the fall on both hands, gets up again. |
| `ff_freeze` | loop | 3 s | Standing locked in fear, shoulders up, small shaking. |
| `ff_cower` | loop | 3 s | Crouched, arms over the head, rocking a little. |
| `ff_comfort` | once | 4 s | Standing, lays a hand on the shoulder of someone in front. |
| `ff_comforted` | once | 4 s | Standing, head low, being comforted; same length as ff_comfort. |
| `ff_bury` | loop | 4 s | Digging and filling a grave with a shovel, working downward. |
| `ff_mourn` | loop | 5 s | Standing at a grave, head bowed, hands folded. |
