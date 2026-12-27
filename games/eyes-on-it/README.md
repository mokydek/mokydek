[← All games](../../README.md) · [Русский](README.ru.md)

# Eyes On It

<a href="https://www.roblox.com/games/138363577850078"><img src="../../assets/play-roblox.en.svg" alt="Play on Roblox" height="44"></a>

![Eyes On It](cover.jpg)

Go down an endless corridor, room after room. The monster behind you moves only when nobody is looking at it. But staring tires your eyes, and sooner or later you have to blink.

<table>
<tr><td><b>Platform</b></td><td>Roblox: computer and phone</td></tr>
<tr><td><b>Players</b></td><td>1–4, online co-op</td></tr>
<tr><td><b>Tools</b></td><td>Luau, Blender, Claude</td></tr>
<tr><td><b>Code</b></td><td>126 scripts, 47,000 lines</td></tr>
<tr><td><b>Visits</b></td><td>4,900 by the end of December 2026</td></tr>
</table>

## Gameplay

- Teammates take turns watching the monster while the others open the way forward
- Shutters are locked in different ways: restore the power, find the key, enter the code, crank the winch
- Batteries, eye drops, energy drinks and flares help you last longer, and a camera flash freezes the monster for four seconds
- Ten classes, from Runner and Medic to Photographer
- Extra modes: Nightmare, Blackout, the Frostbite event, and Hunt, where one of the players is the monster
- A daily run with the same rooms for everyone

## Under the hood

- The corridor is assembled from more than 60 room templates by a seed, so the daily run is the same on every server. Rooms can be mirrored and lit differently to repeat less
- The server decides whether anyone sees the monster: it checks the angle, the light and the walls between them
- The server also keeps its own count of each player’s speed, stamina and battery, and undoes impossible moves
- A save belongs to one server at a time, so progress is not overwritten when a player changes servers
- Separate touch controls and layout for phones

## Code samples

The full project is in a private repository. These files are taken from it unchanged.

- [`CorridorGen.luau`](code/CorridorGen.luau): builds the endless corridor from room templates
- [`SaveStore.luau`](code/SaveStore.luau): saves that only one server can hold at a time

## Screenshots

<table>
<tr>
<td width="50%" valign="top"><img src="screens/corridor.jpg" alt="Start of the corridor"><br><sub>Start of the corridor</sub></td>
<td width="50%" valign="top"><img src="screens/dark.jpg" alt="A room without power"><br><sub>A room without power</sub></td>
</tr>
<tr>
<td width="50%" valign="top"><img src="screens/breaker.jpg" alt="The breaker that brings the light back"><br><sub>The breaker that brings the light back</sub></td>
<td width="50%" valign="top"><img src="screens/cell.jpg" alt="The monster breaks out of its cell"><br><sub>The monster breaks out of its cell</sub></td>
</tr>
<tr>
<td width="50%" valign="top"><img src="screens/hud.jpg" alt="The rules on screen when the chase begins"><br><sub>The rules on screen when the chase begins</sub></td>
<td width="50%" valign="top"><img src="screens/lobby.jpg" alt="Lobby: rewards and tasks"><br><sub>Lobby: rewards and tasks</sub></td>
</tr>
</table>
