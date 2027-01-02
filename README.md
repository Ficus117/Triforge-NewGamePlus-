# New Game +

A mod for [Triforge](https://github.com/Lejiww/Triforge). It restarts a finished game file from the beginning with Link's items kept,
stronger enemies and bosses, and upgrade levels for items and equipment.

- Version: 0.3.10 (test version)
- Requires: Triforge 1.14.0 or newer (modding API 14.45)
- Mod id: `NewGamePlus`

## Installation

1. Download [`NewGamePlus-0.3.10.tfmod`](download/NewGamePlus-0.3.10.tfmod).
2. Open it with the Triforge launcher.
3. Enable the mod in the profile.

## Starting New Game +

Opening a game file in which Ganon is beaten displays a menu with two choices: go on with the finished adventure, or begin New Game +.
Files finished before the mod was installed are recognized too.

The game file is saved as Link reaches the Triforce, so the ending can be left at any time. The original game saves about three and a half
minutes into the ending, when the names begin to roll.

| Kept | Reset |
| --- | --- |
| Items, equipment, bottles and their contents | Story, companions |
| Hearts, magic, pieces of heart in progress | Chests, heart pieces on the map |
| Rupees, bombs, arrows and their capacity | Pendants, crystals, dungeon keys, maps and compasses |

- The same game file is used. Nothing is written until the game is saved.
- The finished adventure is stored with the file. "Go back to the finished adventure" on the mod's options page restores it the next time
  the file is opened.
- Beating Ganon again allows New Game +2, and so on. Difficulty increases up to New Game +5.
- The first New Game + begins in Link's bed, in the rain. New Game +2 and all later ones begin after Zelda's rescue: she is in the sanctuary, the
  rain is over, and the game asks where to start, in Link's house, the sanctuary or, with the Magic Mirror, the mountain cave. The chests of the
  castle and the secret passage are closed again and can be reached.
- The file select shows "New Game +" and its number under the file's hearts.
- Files created by the Randomizer are not offered New Game +.

- Rooms added by other mods, such as the joined rooms of Open Dungeons, are reset too.
- A New Game + begun with version 0.1.0 or 0.1.1 has its rooms reset once, the first time it is opened with 0.2.0 or later: chests, keys, doors and
  dungeon bosses return. The story, pendants, crystals and upgrade levels stay as they are.

## Options

| Option | Default | Effect |
| --- | --- | --- |
| Early Dark World | On | On: the portals to the Dark World work once Zelda is rescued. Off: they work once Agahnim is beaten |
| Go back to the finished adventure | Off | Restores the finished adventure the next time the file is opened |

Test versions have a second page, "New Game + testing". It is not part of the released mod.

| Option | Effect |
| --- | --- |
| Begin New Game + number | 1 to 20: this New Game + begins the next time the file is opened, whether Ganon is beaten or not. Link gets all items, equipment and hearts of a complete first adventure, 999 rupees and four full bottles. Numbers above 5 are no harder than 5 |
| Level of all upgrades | None to +5: replaces the levels found, each item up to its highest level. At once in a New Game +, or together with the number chosen above |
| Enemy modifiers | Every enemy, or one chosen modifier: all enemies that appear from then on have one, in any New Game +, until the game is closed |

## Enemies

| | New Game + | Each further adventure |
| --- | --- | --- |
| Health | 16 + 3 times the original | Half of that added |
| Speed | 125 % | Unchanged |
| Damage to Link | 200 % | 50 % points added |

- Elite enemies are drawn in darker, redder colors.
- The cannon soldier, a sprite that the original game contains but never places, stands at five places outdoors (Hyrule Castle and the
  road to Kakariko, once Zelda is rescued) and in four rooms of Agahnim's tower.

### Modifiers

From New Game +2 on, enemies can have an element, another size, or both.

| | New Game +2 | +3 | +4 | +5 and later |
| --- | --- | --- | --- | --- |
| Enemies with an element | 30 % | 40 % | 50 % | 60 % |
| Enemies of another size | 20 % | 30 % | 40 % | 50 % |

| Modifier | Color | Effect on Link | The enemy itself |
| --- | --- | --- | --- |
| Burning | Red | Burns for 2.3 seconds, three quarters of a heart | Shoots a fireball every 3 seconds. Fire does nothing to it, ice twice the damage |
| Frozen | Light blue | Half as fast for 2.5 seconds | The sword does half the damage, hammer and fire twice. Ice does nothing |
| Electric | Yellow | Cannot move for 0.4 seconds, and once more a second later | 25 % faster |
| Venomous | Green | Poisoned for 8 seconds, three quarters of a heart | Poison does nothing to it |
| Magic | Violet | Loses an eighth of the original magic meter | When it is hurt, it is suddenly at another place near Link, at most once a second |
| Giant | | 50 % more damage | 150 % size, 2 times the health, 80 % speed. The Grappling Hook pulls Link to it |
| Tiny | | 50 % less damage | 50 % size, half the health, 140 % speed |

- Which enemy has which modifier depends on its place and on the number of the New Game +. It is the same each time Link comes by, and in every game file.
  Enemies that are not part of a room's or an area's own list, such as those that fall from the ceiling, have a new one each time.
- Bosses have no modifiers. Freezors, Firesnakes, Chain Chomps and living statues have no element. Enemies that carry a key are not magic.
- Enemies on walls, in water or made of several parts keep their size. So do all enemies in dark rooms, in the Lost Woods, the Skull Woods and the Misery
  Mire's area: Triforge draws sprites of another size over darkness, fog and rain.
- With the upgraded Moon Pearl, the effects on Link last half as long, and magic enemies take no magic.

### Soldiers

Sword, spear and knife soldiers act as a squad.

| Phase | Behavior |
| --- | --- |
| Patrol | Up to three sword soldiers or red spear soldiers without a fixed route follow another one in a column |
| Alarm | The green sword soldier sees 176 pixels far and his call carries 224 pixels. The others see 112 pixels far and their call carries 96. The one who sees Link first stops, with a sound and an exclamation mark |
| Approach | In a wedge, a blue sword soldier at its point |
| Fight | They hold a ring about 48 pixels from Link, spear soldiers stand 64 to 96 pixels away |
| Attack | One at a time, two from the second New Game + on. The soldier stops for half a second and his weapon flashes, then he lunges to his weapon's length from Link and returns to the ring. He does not attack again for at least a second |

- Spear soldiers charge in a straight line. Knife soldiers go to Link's back before they attack.
- A soldier struck by Link is pushed back and loses his turn.
- Soldiers do not see Link under the Magic Cape, unless they touch him.

## Bosses

- Bosses take 1.5 to 15 times as many strikes, depending on the boss. Each further adventure adds a fifth.
- A silver arrow does three times the damage of a Golden Sword strike to a boss. In the original game it does 6 to 12 times as much. Each Bow
  upgrade adds 50 %. Ganon and all other enemies take the original damage.
- Blind: each head comes off after 12 strikes, in the original game after 3.
- Moldorm: the touch of the head ends the Magic Cape and the Cane of Byrna, and throws Link back.
- Agahnim, first fight: attacks twice as fast and shoots twice most times he appears. The second shot can always be returned.
- A bar shows the boss's remaining health and the time until it enrages.
- The time limit is 90 to 180 seconds, depending on the boss, and 10 seconds shorter in each further adventure.
- An enraged boss moves at 150 % speed and deals 200 % damage. This increases twice more, 30 seconds apart. Blind keeps the original
  speed and shoots more often instead.

## Trial of Courage

An optional dungeon. Ganon can be fought without it.

- Entrance: the Wind Stone on the west side of Death Mountain's summit, near the Tower of Hera. With the Pendant of Courage, pressing A at the stone
  lifts Link into the sky.
- 14 rooms on islands and clouds. Required items: a bow or another weapon that reaches far, the Lamp or another source of fire, bombs.
- Wind blows through each room in one direction. It pushes Link, arrows, bombs and light enemies. Boulders and crates stop it.
- A weathervane turns the wind: a strike on its right arm a quarter turn to the right, on its left arm a quarter turn to the left. Arrows,
  the Boomerang, the Hookshot and the rods turn it too.
- Updrafts lift Link. In the air he glides with the wind and can steer.
- Crate yards: each turn of the wind slides all crates until something stops them. A crate that falls off the island sets the yard back to its
  start. Three yards open the way to a bridge, a small key and a bell.
- A fall costs no health outside the boss's room. It leads to the clouds below, where an updraft returns Link to the court once the
  enemies are beaten. A fall from the first island leads back to Death Mountain.
- Two bells, one in the east and one in the west, lower the wall of wind in the court. Two small keys, the Big Key, the map and the compass.
- Big chest: the Gale Feather, an item for Y. Link leaps about 60 pixels, about 95 with a strong wind behind him and about 25 against it. It works everywhere.
- Boss: Galemaw, a storm serpent. The fight has three parts, one for each third of its health.
  1. It breathes out and blows Link away with balls of lightning, then breathes in. A bomb that it swallows leaves it open to strikes for 4 seconds.
  2. Its body lies across the island. The crest on its head is on the far side, and only a leap with the Gale Feather leads over the body.
     The near half of the island is struck by lightning 2.5 seconds after the body comes to rest.
  3. It circles the island. Link leaps onto its back, which is three tiles wide, and walks to the crest. Before each bolt, the half of the back that it runs along
     glows for 1 second. After 5 seconds Galemaw throws Link back to the island.
- A fall in the boss's room costs two hearts, whatever mail Link wears, and sets him back on the island. The fight goes on.
- The boss takes 64 points of damage, at most 8 at a time, and a fifth more in each further New Game +. Time limit 3 minutes, 10 seconds less for
  each further New Game +. After it the boss is 20 % faster, and deals 50 % more damage. This increases twice more, 30 seconds apart.
- Prize: a yellow heart container. A boss fight broken off by a game over starts again.

## Trial of Power

An optional dungeon. Ganon can be fought without it. Its difficulty is set for New Game +2 with 20 hearts, the Red Mail and all upgrades.

- Entrance: the rock pile in the northeast pen of the Dark World's cemetery. A dash breaks it and shows the king's gravestone. With the Pendant
  of Power, pushing the stone opens the stair.
- 33 rooms on five floors, B1 to B5. The rooms of a floor are joined without screen changes, so that Link can carry bones from one end to the
  other. Bones do not come along to another floor.
- Floors are linked by stairs and by pits. A pit drops Link to the same place one floor below, without damage:

  | From | To |
  | --- | --- |
  | B1, fallen floor | B2, cell |
  | B2, chasm | B3, room of the big chest |
  | B3, pits of the bone mill and the archers' gallery | B4, maze |
  | B4, cracked floor | B5, bone pit |

- B1: entrance, hall of pillars, guardroom, fallen floor, dark room with four braziers.
- B2: Captain of the Sword, his coffin room, chasm, cell. A cracked wall of the cell opens with a bomb and hides a room with fairies.
- B3: Captain of the Bow, his coffin room, bone mill, archers' gallery, barracks, room of the big chest.
- B4: Captain of the Hammer, his coffin room, dark maze with four braziers, catacomb, cracked floor.
- B5: bone pit, ossuary, the king's grave.
- Room shapes: 30 of the 33 rooms have slanted corners. Four rooms have a side niche with a small chest: dark room (B1), chasm (B2), bone pit and
  ossuary (B5).
- Traps of the original game: fire bars (guruguru bars), bubbles (Anti-Fairies, which also drain magic), winders (Firesnakes), dashing spike
  traps, Beamos statues and sliding spike blocks. They stay when a room is cleared, and a
  shutter does not wait for them.
- Small chests: map, compass, and 12 with supplies: 4 with ten arrows, 4 with ten bombs, and 4 with 50, 100, 100 and 300 rupees. The one in the
  archers' gallery stands across the trench.
- Dark rooms: Link sees a circle around him, larger with the Lamp and with its upgrade. Each brazier he lights makes the room brighter. The
  way to the stairs on B1 opens when all four braziers of its dark room burn at the same time.
- Rooms to clear: guardroom (B1), cell (B2), barracks (B3), bone pit and ossuary (B5). The shutter opens when every enemy is beaten and
  every skeleton lies at the same time. Heaps of bones lie twice as long in these rooms. From New Game +2 on, more enemies come in the
  guardroom, the cell, the barracks and the bone pit once the first ones are beaten.
- Damage to Link in New Game +2, with all levels of the mail: skeletons, bones, arrows, waves and fire 2 hearts, Gibdos and Stalfos 2.4, spike
  blocks 3, captains 4, the boss 5, bone eruption 3. Each further New Game + adds a fifth, the first one has a fifth less. The Red Mail itself
  does not lower these values, its upgrade levels do.
- Skeletons in New Game +2: 5 strikes of a Golden Sword with all levels. They walk faster and leap at Link, one at a time. Red skeletons throw
  three bones, archers shoot faster. A medallion takes at most a third of a skeleton's strength.
- The map (X) shows all five floors with the rooms Link has been in. The dungeon's map adds the other rooms, but not the hidden one. The
  compass adds the boss and the closed chests.
- Skeletons: a beaten skeleton lies as a heap of bones for 5 seconds, then rises. Link can lift the heap, carry it and throw it. A heap weighs
  switches down, rides the belt, bowls other skeletons over, and is laid to rest in an open coffin. A bomb ends it too. In New Game +2 a heap lies for 4.5 seconds.
- Captains of the Sword, the Bow and the Hammer: a captain lies for 9 seconds in New Game +2. He takes 18 strikes the first time, 9 the second time and 5
  from then on. The Captain of the Sword leaps twice in a row, three times once he has been down, and his last leap sends out waves. The
  Captain of the Bow shoots four fans of five arrows. The Captain of the Hammer sends out two rings of waves. Each one belongs in his own coffin, in a room of its own on his floor. The first two captains laid to rest give a small key
  each, the third one the Big Key.
- Hookshot blocks at the chasm of the sword captain: each rises from the floor while the switch on its side is down, and both stay up once he
  is at rest. A block does not rise under Link or under a heap of bones.
- Shutters, small key doors, the Big Key door, floor switches, crystal switches, conveyor belt, Hookshot blocks, cracked floor, spike blocks,
  keys, pots, chests and the gravestone are the original game's, drawn from the player's own game data. The coffins are the mod's own.
- Pots hold hearts, small magic jars, arrows, bombs and blue rupees.
- Big chest: King's Grip, a level of the gloves. Link lifts stunned enemies and throws them.
- Boss: Stalgrath, the Buried King. Values of New Game +2; those of the first New Game + are in brackets.
  1. His hands: 9 strikes (6) while one is stuck in the floor, then it is carried into one of two coffins within 8 seconds.
  2. Blue fire, and skeletons that come to his aid. Three heaps (2) thrown at the skull bring it down for 5 seconds, for 6 strikes (4).
     Three times. From New Game +2 on, a time counts only when all 6 strikes are made.
  3. The skull alone: 12 strikes (8), then it is thrown into the open grave within 8 seconds.
- Bone eruption: bones break out of the floor one after another where Link stands, every third one where he is heading. The floor cracks 0.7
  seconds before, 0.6 in New Game +2, where every second one comes up ahead of him. The hands hold still meanwhile. 9 eruptions (6) after every third attack of the hands, 6 (3)
  between two breaths of fire, none in the skull's stage. Once the time limit is over: 0.6 seconds of warning, 3 more eruptions, closer together.
- The boss counts strikes, not damage. Medallions have no effect on him. Time limit 3:50 in New Game +2 (3:00 in the first), 10 seconds less for each further one.
  After it he attacks faster, and bones lie for 6 seconds.
- From New Game +2 on, skeletons rise half a second sooner for each adventure (at least 3 seconds), captains one second (at least 6 seconds).
- Prize: a yellow heart container. A boss fight broken off by a game over or a loaded saved state starts again; a fairy lets it go on.

## Trial of Wisdom

An optional dungeon. Ganon can be fought without it.

- Entrance: the door between the two levers in the dam of the Light World's swamp. It opens to the Pendant of Wisdom.
- 11 rooms. Required items: Flippers, Ice Rod, Fire Rod.
- Three basins hold 5, 3 and 4 units and share 6 units of water. A lever pours one basin into another until the first is empty or the second
  is full. Ledges, doors and levers in a basin are reached only when its water stands at their height.
- The Ice Rod on a basin's brazier freezes the surface. The ice stays at its height, and no more water fits in than it covers. The Fire Rod
  melts it. Gauges show the three levels and the ice in the hall and in each basin.
- The bell in the hall returns the water to where it was at first. No position of the water is a dead end.
- Water, ice, opened doors and chests are kept with the game file, and are set back in each new adventure.
- One small key, the Big Key, the map, the compass and the Tide Pearl, which makes the seal in the hall answer to the water.
- Enemies: water enemies in full basins, Stalfos on dry ones, none on ice. The drowned guard holds the Big Key and comes in three waves.
- Boss: Nautyrax, a nautilus in a room of three pools and two levers.
  1. It shoots ink, which darkens the view for 3 seconds, and spins out of its pool at Link. A lever empties a pool into the one that is dry.
     In a dry pool Nautyrax lies open to strikes for 5 seconds.
  2. Below two thirds of its health it leaps into the next pool when Link empties its own, if that one holds water.
  3. Below one third it pulls the levers itself. The lever glows for 1 second before. The Ice Rod freezes a pool for 10 seconds: its water
     stays, and Nautyrax cannot enter it.
- A strike takes at most 8 of its 300 health, and each further New Game + adds 60, up to New Game +5. Time limit 2 minutes 30 seconds. After it the
  boss is 50 % faster, deals twice the damage and lies open for 3 seconds.
- Prize: a yellow heart container. A boss fight broken off by a game over starts again.

## Hearts

- Heart containers and pieces of heart are yellow in New Game +, and raise Link's hearts to at most 40.
- The 21st heart is drawn in yellow at the position of the first, the 22nd at the position of the second, and so on. When a yellow heart is
  lost, the red one below it shows.
- One adventure holds 17 more hearts: 11 containers and 24 pieces.

## Upgrade levels

Receiving an item that Link already owns raises its level by one. The first New Game + contains all levels. An upgrade that was missed can be
found in every later one, at any place that gives the item. Every chest that holds an item or equipment in the original game holds its upgrade,
and so does every person and place that gives one: the uncle, the witch, the flute boy's grove, the medallion tablets, King Zora, the ponds, the
smiths and the others. Chests with rupees, keys, maps, compasses and supplies hold what they hold in the original game.
A page in the item menu lists the levels and their effects.

- Items that the original game holds once have one level.
- The Lamp has one level and lies in three chests, as in the original game: Link's house, the secret passage below the castle, and beside
  Zelda's cell. The first one opened gives the Green Lantern, the other two give 5 rupees each.
- Items with several versions in the original game have one level for each place that gives a version: four for the sword (the uncle, the
  Master Sword's pedestal, the smiths, the fairy of the pyramid), two for the shield, the mail, the bow, the gloves and the boomerang.
- The Magic Powder, the Shovel, the Flute, the Bug-Catching Net and the Book of Mudora raise the magic meter, one level each.
- The bat that halves the magic cost halves it once more, to a quarter. After that it gives a level of the magic meter, if one is missing.
- A place whose item has all its levels gives 300 rupees. The chests of the Lamp and of the castle's boomerang then give 5 rupees and 10 arrows,
  as in the original game, and an additional bottle becomes a piece of heart.

| Item | Levels | Level 1 | Further levels |
| --- | --- | --- | --- |
| Lamp | 1 | Green Lantern: lights all around Link instead of in front of him, in dark rooms, outdoors at night and wherever Open Dungeons shows the lamp in hand. The braziers it lights burn green and stay lit | |
| Bombs | 1 | Bombchus: move forward and explode on contact with an enemy, or half a second after reaching a wall or a cracked floor. Pressing the button again detonates a moving one. One that stops beside Link burns as long as a bomb (2.7 seconds) and can be lifted and thrown. 2 times the damage | |
| Hookshot | 1 | Grappling Hook: pulls enemies up to 24 pixels in size to Link, and pulls Link to larger or heavier ones. A sword strike follows | |
| Boomerang | 2 | Green. From the first enemy it hits, it flies on to another one within 144 pixels before it returns. Stuns enemies that the original one does not, and all enemies for longer (5.9 seconds instead of 4.3) | One more enemy, longer stun (7.5 seconds) |
| Fire Rod, Ice Rod | 1 each | Three shots for the magic of one | |
| Hammer | 1 | Blacksmith's Hammer: 2 times the damage, on three spaces in front of Link. Bosses are hurt by the hammer itself only | |
| Bombos, Ether, Quake | 1 each | 50 % magic cost, 50 % more damage | |
| Cane of Byrna, Magic Cape | 1 each | 50 % magic cost | |
| Cane of Somaria | 1 | The block bursts into eight projectiles instead of four, 50 % magic cost | |
| Magic Mirror | 1 | Also takes Link from the Light World to the Dark World | |
| Bottles | 1 | One filling is enough for two uses, also in the bottles that are full when the upgrade comes. A small 2 on the item box marks a bottle with both left | |
| Sword | 4 | 20 % more damage | 20 % more damage each. At level 4, the beam works at any health |
| Bow | 2 | 50 % more damage | 50 % more damage |
| Shield | 2 | Stopped projectiles fly back at the shooter, 12 damage. Bosses are not hurt by them | 12 more damage |
| Mail | 2 | 10 % less damage taken | 10 % less |
| Gloves | 2 | Thrown objects deal 2 times the damage | 1 more time the damage |
| Boots | 1 | A blow pushes Link half as far. On ice he stops and turns sooner: from full speed he slides about 5 pixels instead of 22 | |
| Flippers | 1 | 20 % faster swimming, sword usable while swimming | |
| Moon Pearl | 1 | Wards off curses and magic: the beam that turns Link into a bunny has no effect, anti-fairies take no magic, and magic shots (wizzrobes, fireballs, beams and lasers) deal half damage. Fire, cold, shocks and poison from enemies last half as long, and magic enemies take no magic | |
| Magic Powder, Shovel, Flute, Bug-Catching Net, Book of Mudora | 5 together | Magic capacity raised by a sixteenth | The same |

## Changes

### Next version (not packaged yet)

- Trial of Power: 14 bubbles in six rooms: stair rooms of B1 and B5, guardroom, room of the big chest, cracked floor, coffin room of the Captain of the
  Hammer.
- Trial of Power: 12 winders in six rooms: maze (4), catacomb (2), barracks (2), coffin room of the Captain of the Bow (2), room of the big chest and
  stair room of B4.
- Trial of Power: a fire bar in the coffin room of the Captain of the Sword. The room of the big chest has all three kinds.

### 0.3.10

- Trial of Power: 73 slanted corners in 30 rooms, built from the original game's diagonal walls, and four side niches. Before, every room was a rectangle.
- Trial of Power: 9 fire bars, 8 dashing spike traps, 4 Beamos statues and 3 more sliding spike blocks.
- Trial of Power: 12 more small chests: ten arrows (4), ten bombs (4), and rupees (50, 100, 100, 300). In adventures begun with an earlier version,
  the map, the compass and the Titan's Mitt chest stay as they are.
- Trial of Power: the map screen shows the slanted corners, the niches and the new chests. Pots, pillars, statues and wall ornaments were moved to fit.

### 0.3.9

- Trial of Power: difficulty raised for New Game +2 with all upgrades. Before, a skeleton's touch cost half a heart, a captain's one heart and the
  king's hand two and a half. They now cost 2, 4 and 5.
- Trial of Power: from New Game +2 on, new attacks of the skeletons and of all three captains, both hands of the king attack at the same time, and
  each blow of a hand on the floor sends out waves.
- Trial of Power: skeletons, captains and the king take about half as many strikes again, or more. The king's time limit is a minute longer.
- Trial of Power: second group of enemies in four of the rooms to clear.
- Fixed: a bone or an arrow sent back by the upgraded shield beat a captain at once, and ended the fight with the king when it hit his skull above the grave.

### 0.3.8

- Trial of Power: new layout. 33 rooms on five floors in place of 13 rooms on one floor, linked by stairs and by pits that drop Link into the
  room below. The boss is on the lowest floor.
- Trial of Power: each captain's coffin is in its own room on the captain's floor. Before, all three were in the hall.
- Trial of Power: the big chest has its own room.
- Trial of Power: new kinds of rooms: rooms to clear of enemies, a dark room with braziers to light, a dark maze, and a hidden room with fairies.
- Trial of Power: pillars, braziers and statues in the rooms. Gibdos, Red Baris and Stalfos among the enemies. 72 pots.
- Trial of Power: own map screen (X) with the floor plan of all five floors. Source: `Trials/Power/CryptMap.cs`.
- Trial of Power: in adventures begun with an earlier version, captains at rest stay at rest. Their coffins give their keys again,
  and the three chests are closed again.

### 0.3.7

- Trial of Power: these objects now use the original game's pictures in place of the mod's own: shutters, small key doors, Big Key door, floor
  switches, crystal switches, conveyor belt, Hookshot blocks, cracked floor, spike blocks (before: bone wheels), small key, Big Key and the
  gravestone at the entrance. They are made from the player's own game data: `Trials/Power/GamePictures.cs`.
- Trial of Power: the Hookshot blocks at the chasm are sunk into the floor until their switch is down. Before, they stood behind a grate.
- Trial of Power: the 26 pots hold hearts, small magic jars, arrows, bombs and blue rupees. Before, they were empty.

### 0.3.6

- Trial of Power: all pictures redrawn: skeletons, captains, coffins, gates, switches, and the boss, who is larger and has a cloak, a crown,
  armor and jointed arms. Sources: `Art/power`.
- Trial of Power: the rooms are made from the original game's dungeon pieces, with walls, pits and statues. Layout data:
  `Content/power/rooms.json`.
- Stalgrath: new attack, bone eruption. See "Trial of Power".
- Stalgrath: the camera stands still during the fight and shows the whole room.
- Fixed: a skeleton hit in mid-leap could stand still for the rest of the fight.

### 0.3.5

- New optional dungeon: Trial of Courage, in the sky over Death Mountain. See "Trial of Courage".
- New item: Gale Feather, from the trial's big chest.
- Test version only: the page "New Game + testing: trials" leads to all three trials.

### 0.3.4

- New optional dungeon: Trial of Wisdom, in the dam of the Light World's swamp. See "Trial of Wisdom".
- Test version only: the page "New Game + testing: trials" leads to it too.

### 0.3.3

- New optional dungeon: Trial of Power, in the Dark World's cemetery. See "Trial of Power".
- New upgrade: King's Grip, from the trial's big chest.
- Requires Triforge 1.14.0 or newer, for the modding API's tiles in joined rooms, graves and camera. Older versions of Triforge do not load
  the mod.
- Test version only: the page "New Game + testing: trials" gives the pendant and goes to the trial's first room.

### 0.3.2

- Silver arrows: three times the damage of a Golden Sword strike to bosses. One arrow beat an Armos Knight or a Lanmola. An Armos Knight now
  takes 3, a Lanmola 4, Moldorm 6, the Helmasaur King 8 after his mask, Arrghus 10, an eye of Vitreous 2 and its body 14.
- Blind: takes 4 times the strikes of the original game. The game counts strikes on him and ignores his health, so the higher toughness had no
  effect, and his health bar stayed full until the end. The bar now shows the heads and strikes that are left. Sword upgrades lower the number.
- Moldorm: his touch ends the Magic Cape and the Cane of Byrna. Under either of them he could not throw Link off the platform.
- Agahnim, first fight: faster attacks, two shots in most of them, and no wait after a shot is gone. The number of strikes is the same.
- Arrghus: 14 times the strikes instead of 10, the puffs 4 times instead of 2. Time limit 120 seconds instead of 90.
- Kholdstare: 5 times the strikes instead of 3, the shell 4 times instead of 2.
- Trinexx: the fire and ice heads take 7 times the strikes instead of 4, the last form 12 times instead of 8.
- Health bar: measures the strikes a boss still takes. It rose when Kholdstare split and when a strike did more damage than a part of a boss
  had left, and it forgot beaten parts in saved states.

### 0.3.1

- Enemy modifiers from New Game +2 on: burning, frozen, electric, venomous, magic, giant and tiny. See "Modifiers".
- Moon Pearl: the upgrade also halves the time of the modifiers' effects on Link, and keeps magic enemies from taking magic.
- Soldiers' strikes are fitted to their size.
- Requires Triforge 1.0.9 or newer, for the modding API's elements, status effects and sizes. Older versions of Triforge do not load the mod.
- Test version only: the test page can give every enemy a modifier, or all of them the same one.

### 0.3.0

- Zelda is in her cell in every New Game +. With a Master Sword or better she was missing when Link came down the castle's stairs, in the first
  New Game + too. The priest in the sanctuary lay dying when Link brought her through the door, and the old man was missing from his cave when
  Link came in from the next one. The game sets up the people of the next room in the moment Link walks into it, before the mod had hidden his sword.
- New Game +2 and later ones begin after Zelda's rescue.
- Lamp: one upgrade in an adventure. Each of its three chests gave one.
- Upgrades: the highest level of each item is what one adventure holds, and all levels can be found in the first New Game +. In each later
  adventure all items gained further levels, up to 5. Files with more levels than that have the new highest level.
- Moon Pearl: a ward against curses and magic. It restored magic.
- Pegasus Boots: less knockback and a firmer step on ice. They shortened the wind-up and raised the dash speed.

### 0.2.9

- Bombchus: one that stops within 40 pixels of Link, at a wall, rail or ledge, burns as long as a bomb and can be lifted and thrown over it. It
  went off after half a second, too soon to be thrown. The cracked floor behind the low wall in Thieves' Town could not be opened with a New
  Game +'s bombs.
- Bombchus: lifting one sets its time to that of a new bomb.
- Bombchus: they stop on cracked floor and go off there. They ran on, and had to be detonated at the right moment.
- Bombchus: sent left or right, they run wherever Link can walk in his row. They stopped at blocks and walls that stood a step below him.
- Bombchus: sent down, they stop closer to the wall below. Some cracked walls stayed shut, depending on the distance.

### 0.2.8

- Fairies: a Link with more than 20 hearts whom a fairy revives stands on his feet again. He stayed in the air and could not be controlled until
  something hit him. Triforge ends the revival when it counts seven hearts, and its count for Link with more than 20 hearts is a different number.
- Bosses: health bar and time limit go on after a fairy has revived Link. The bar was full again and the time began anew, although the boss had
  kept the damage it had taken. Rage goes on too.
- Bottles: bottles that are full when the upgrade comes hold two uses. They held one until they were filled again. Files that have the upgrade
  and have never filled a bottle since get the second use when they are opened.

### 0.2.7

- Smiths: the game no longer freezes after they temper the sword in a New Game +. The mod's text about the sword's new level opened in the same
  moment as the smith's own, and the game could not close the second one. All versions since 0.1.0 have this fault.
- The mod's texts at closed portals and in the storm are shown in the same safe way: once no other text is open.

### 0.2.6

- Test version only: a New Game + begun with the test page gives Link all items, equipment and hearts of a complete first adventure. In a new file he
  began with three hearts and without items.

### 0.2.5

- Soldiers no longer stay on Link's place. Up to three at a time ran at him until they touched him, and stood there for up to three seconds.
- Soldiers struck by Link are pushed back as in the original game. They stayed where they were.
- Soldiers attack in turns from a ring around Link, with a visible warning before each attack. Patrols in columns, scouts, approach in a wedge, spear
  charges and attacks from behind are new. See "Soldiers".
- Soldiers do not see Link under the Magic Cape.
- Soldiers who stand still no longer march on the spot.

### 0.2.4

- Cannon soldier: the soldier and the cannonball were drawn with wrong graphics outdoors and in one room of Agahnim's tower. Both now have their own
  graphics everywhere, read from the player's game.
- Treasures page: the effects of the hammer, the Cane of Somaria and the sword at its highest levels are worded shorter. In wide pictures their
  ends were cut off.

### 0.2.3

- Boomerang: from the enemy it hits, it flies on to the nearest other enemy in sight before it returns, one more with each level. In one adventure
  the castle's boomerang gives the first level and the wishing pond at the waterfall the second.
- Boomerang: enemies that the original one stuns are stunned for longer too. Only the others were.
- Boomerang: it no longer turns back at the unseen point that a soldier's gaze sends ahead, and no longer stuns enemies that are hidden in the
  ground or in water.
- Test version only: a page in the options begins any New Game + in any file, and sets the level of the upgrades.

### 0.2.2

- Braziers lit by the Green Lantern: the original flame is drawn in green. In 0.2.1 a small green flame lay over the yellow one.
- The Green Lantern and the Green Boomerang are green when Link receives them, in the item box, in the item menu and on the Treasures page.
- The Green Lantern lights all around Link in the joined rooms of Open Dungeons, in lit rooms and by day when that mod shows the lamp in
  hand, and outdoors at night with Living World. In these places the original cone in front of Link was still shown.
- With Open Dungeons: a joined room in which a brazier was lit is no longer broken after the file is opened again, or a saved state is
  loaded, without restarting the game.

### 0.2.1

- Items are no longer lost when the game is saved, or Link falls, beside a person who must not know of them yet, such as Sahasrahla, the
  witch or the flute boy. A file that lost items this way with 0.2.0 gets them back the first time it is opened.
- The Magic Mirror no longer freezes the game when it is used as the flute's bird sets Link down.
- Fire Rod and Ice Rod no longer freeze the game when they are used beside a block of Somaria.
- Walking off the top edge of the world no longer freezes the game. The Magic Mirror can take Link to heights that lead there.
- Bombchus, the Magic Mirror, the flute in the rain and the medallions' magic cost work the same on X, L and R as on Y.
- Stunned and frozen soldiers stand still.
- Loading a saved state continues a boss's time limit, rage and health bar. They began anew.
- No stray projectile over the letters of "Game over".
- Mothula's weakness is the original one again in a first adventure opened after a New Game +.
- File select: "New Game +" stands under the hearts. In the third row it covered "Copy player".

### 0.2.0

- Every chest and item place is reset, also in the joined rooms of Open Dungeons, where opened chests of the finished adventure stayed open.
- The chest in Link's house gives the Lamp's upgrade. It gave 5 rupees.
- Persons and places that recognized an item from the first adventure give its upgrade again.
- Yellow heart containers, pieces of heart and hearts from the 21st on.
- Link's uncle is drawn with a sword and a shield of his own. He was drawn with parts of Link's current equipment.
- Ganon's fire bats and other small enemies are no longer hidden behind the sprites they fly over.
- Elite colors are applied to enemies that replace one of the same kind on entering a room.
- The cannon soldiers in the castle's courtyard no longer stand on hedges.
- Hookshot: pulls Arrghus's puffs off, as in the original game.
- Hammer: the shaking ground no longer hurts bosses. Vitreous's fight could end without the heart container and the crystal.
- Enraged bosses stay inside their rooms (Blind, Trinexx).
- With Open Dungeons: no dark patches in Link's house at the beginning.
- With Keep the Shovel: the flute can be dug up again in each adventure.

### 0.1.1

- The game file is saved as Link reaches the Triforce.

## Known limits

- Tested in the real game on Linux with Triforge 1.0.7, since 0.3.1 with 1.0.9 and in part with 1.10.0. Without other mods: all rooms and outdoor areas, every
  boss, every item place, and the story from Link's bed to the credits.
- Together with Living World 2.1.2, Enhanced Inventory 1.2.2, Open Dungeons 2.0.21, Item Map and Checklist 1.1.6, Keep the Shovel 1.1.1,
  Keybind Manager 0.4.3 and Music Packs 1.2.1: all joined rooms, the outdoor areas of the Dark World's time, the persons' gifts, four bosses,
  and the story from Link's bed to Ganon.
- Not tested: Windows, Android, and the combination with the Randomizer.
- Item Map and Checklist keeps the marks of the finished adventure.
- The modding API has no call that saves the game file. The mod calls the game's own save routine by name. If a later version of Triforge
  renames it, the mod writes a line to the log and the original moment of saving applies.

## Building

Requires the .NET 9 SDK and Triforge, on Windows.

1. `dotnet build` (asks for Triforge's folder the first time)
2. `dotnet publish -p:PublishProfile=Triforge` creates the `.tfmod`

`tools/make_art.py` generates the pictures in `Content`.

## License

MIT, see [LICENSE](LICENSE). The build files come from Triforge's mod template by Lejiww
([THIRD-PARTY-NOTICES.txt](THIRD-PARTY-NOTICES.txt)).

Fan-made, not affiliated with Nintendo. The repository and the package contain no ROM and no files from the game. The cannon soldier's
graphics are read from the player's own game data.
