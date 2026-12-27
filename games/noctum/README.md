[← All games](../../README.md) · [Русский](README.ru.md)

# Noctum

<a href="https://www.roblox.com/games/90223240571288"><img src="../../assets/play-roblox.en.svg" alt="Play on Roblox" height="44"></a>

![Noctum](cover.jpg)

One monster hunts in the dark, the rest hide, run and look for a way out. Play with friends and one of you becomes the monster. Play alone and the game controls it.

<table>
<tr><td><b>Platform</b></td><td>Roblox: computer and phone</td></tr>
<tr><td><b>Players</b></td><td>1–8</td></tr>
<tr><td><b>Tools</b></td><td>Luau, Blender, Claude</td></tr>
<tr><td><b>Code</b></td><td>340 files, 91,000 lines including animation data</td></tr>
<tr><td><b>Visits</b></td><td>1,100 by the end of December 2026</td></tr>
</table>

## Gameplay

- Six monsters: Faceless, Wendigo, Mimi, the Pirate, the Pumpkin Reaper and Giggles the Clown. Each has three abilities and its own map
- Each map has its own task: collect notes, light bonfires, repair fuse boxes, find tickets
- Hide in furniture, vault over barriers, squeeze through gaps the monster cannot pass, or stun it with a bat or firecrackers
- Every night can bring an event: fog, power surges, hidden supplies, adrenaline
- Stamina, fear and sanity change how your character runs and what you see

## Under the hood

- The computer-controlled monster sees what is in front of it, hears running, remembers where it lost you, opens doors and breaks bolted ones
- Servers with too few players find a fuller one through MemoryStore and move their players there, so nobody waits alone
- Each map has its own intro and ending. Camera positions are checked so that the camera never ends up inside a wall or a tree
- Lobby, maps, monsters and their animations are made in Blender
- English and Russian interface

## Code samples

The full project is in a private repository. These files are taken from it unchanged.

- [`BotBoss.luau`](code/BotBoss.luau): the monster controlled by the computer
- [`ServerFill.luau`](code/ServerFill.luau): moves players from nearly empty servers to fuller ones

## Screenshots

<table>
<tr>
<td width="50%" valign="top"><img src="screens/hud.jpg" alt="A round begins at the Wendigo camp"><br><sub>A round begins at the Wendigo camp</sub></td>
<td width="50%" valign="top"><img src="screens/wendigo.jpg" alt="Wendigo"><br><sub>Wendigo</sub></td>
</tr>
<tr>
<td width="50%" valign="top"><img src="screens/farm.jpg" alt="The Pumpkin Reaper at Harvest Farm"><br><sub>The Pumpkin Reaper at Harvest Farm</sub></td>
<td width="50%" valign="top"><img src="screens/funland.jpg" alt="Funland"><br><sub>Funland</sub></td>
</tr>
<tr>
<td width="50%" valign="top"><img src="screens/lobby.jpg" alt="Lobby: Mimi’s diner"><br><sub>Lobby: Mimi’s diner</sub></td>
<td width="50%"></td>
</tr>
</table>
