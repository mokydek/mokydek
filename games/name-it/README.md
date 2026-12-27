[← All games](../../README.md) · [Русский](README.ru.md)

# Name It

<a href="https://www.roblox.com/games/124539284189302"><img src="../../assets/play-roblox.en.svg" alt="Play on Roblox" height="44"></a>

![Name It](cover.jpg)

Walk up to a drawing table and write “dragon”. A pencil sketches it, and the dragon climbs out of the paper to fight for you. One team protects the crystal, the other has eight minutes to break it.

<table>
<tr><td><b>Platform</b></td><td>Roblox: computer and phone</td></tr>
<tr><td><b>Players</b></td><td>Up to 8, two teams</td></tr>
<tr><td><b>Tools</b></td><td>Luau, Blender, Claude</td></tr>
<tr><td><b>Code</b></td><td>80 scripts, 42,000 lines</td></tr>
</table>

## Gameplay

- 671 things to write: weapons, walls and turrets, allies, gadgets, vehicles and disasters
- Two names with a plus make one thing: “knight + dinosaur” gives you a knight riding a dinosaur
- A minute and a half to prepare, then the wall between the teams goes down
- Disasters such as a tornado or a meteor hit the other side of the map
- Coins open power words: draw a thing twice as big, run faster, survive a deadly hit

## Under the hood

- Before a thing appears, it is drawn as a real technical drawing with four views. The server traces the lines on the model itself
- Words are recognised in English and Russian, even with typos
- Mixed things are not made by hand: the code decides which one is the body and what it takes from the other
- Lobbies on different servers share one match through MemoryStore, and everyone is moved there together

## Code samples

The full project is in a private repository. These files are taken from it unchanged.

- [`Drafting.luau`](code/Drafting.luau): layout of the technical drawing
- [`Mix.luau`](code/Mix.luau): two things mixed into one

## Screenshots

<table>
<tr>
<td width="50%" valign="top"><img src="screens/blueprint.jpg" alt="Writing a name on the blueprint"><br><sub>Writing a name on the blueprint</sub></td>
<td width="50%" valign="top"><img src="screens/dragon.jpg" alt="The dragon is out"><br><sub>The dragon is out</sub></td>
</tr>
<tr>
<td width="50%" valign="top"><img src="screens/crystal.jpg" alt="The dragon attacks the enemy crystal"><br><sub>The dragon attacks the enemy crystal</sub></td>
<td width="50%" valign="top"><img src="screens/start.jpg" alt="Time to prepare"><br><sub>Time to prepare</sub></td>
</tr>
<tr>
<td width="50%" valign="top"><img src="screens/arena.jpg" alt="The arena: defenders on the green side"><br><sub>The arena: defenders on the green side</sub></td>
<td width="50%" valign="top"><img src="screens/lobby.jpg" alt="Lobby island"><br><sub>Lobby island</sub></td>
</tr>
</table>
