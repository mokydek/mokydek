[← All games](../../README.md) · [Русский](README.ru.md)

# Seventh Floor

![Seventh Floor](cover.jpg)

Mark wakes up in a lift that goes to one floor only. Behind the door is his own flat. He walks through it, reads the notes, does small chores and comes back to the lift, and the flat is no longer the same. The game never explains whether this is a dream.

<table>
<tr><td><b>Platform</b></td><td>Roblox: computer and gamepad</td></tr>
<tr><td><b>Players</b></td><td>1</td></tr>
<tr><td><b>Language</b></td><td>Russian</td></tr>
<tr><td><b>Tools</b></td><td>Luau, Rojo, Claude</td></tr>
<tr><td><b>Code</b></td><td>20 scripts, 4,300 lines</td></tr>
<tr><td><b>Status</b></td><td>Prototype, August 2026</td></tr>
</table>

## Gameplay

- Three loops: “Warm”, “Burnt” and “Frozen Fire”. Light, walls, notes and sounds change in each
- The flat rearranges itself behind your back: a picture hangs elsewhere, a chair stands in the corridor, a lamp is dead
- From the second loop you are not alone. It freezes while you look at it and never kills
- The longer you stare, the faster you lose your reason: the picture turns grey and whispers begin
- Finished chores undo themselves: the dishes are in the sink again, the burner is on again
- Two endings

## Under the hood

- The whole flat, about 900 parts, is assembled by code when the game starts
- Before anything moves, the game checks that the player cannot see it, even through a doorway
- The creature walks over a map of fifteen points and has seven poses

## Code samples

The full project is in a private repository. These files are taken from it unchanged.

- [`Rebuild.luau`](code/Rebuild.luau): the flat that changes behind your back
- [`BuildShell.luau`](code/BuildShell.luau): walls, floors and windows built by code

## The flat, rendered from the game’s code

<table>
<tr>
<td width="50%" valign="top"><img src="screens/lift.jpg" alt="Only one button is lit"><br><sub>Only one button is lit</sub></td>
<td width="50%" valign="top"><img src="screens/hall.jpg" alt="First loop: the hall"><br><sub>First loop: the hall</sub></td>
</tr>
<tr>
<td width="50%" valign="top"><img src="screens/living.jpg" alt="First loop: the living room"><br><sub>First loop: the living room</sub></td>
<td width="50%" valign="top"><img src="screens/fire.jpg" alt="Third loop: frozen fire"><br><sub>Third loop: frozen fire</sub></td>
</tr>
</table>
