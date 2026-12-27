[← All games](../../README.md) · [Русский](README.ru.md)

# Trap Duels

![Trap Duels](cover.jpg)

Each player gets 100 points for traps and spends them on the lane where the other one will run. Then both start at the same time, and the first to reach the end wins.

<table>
<tr><td><b>Platform</b></td><td>Roblox: computer</td></tr>
<tr><td><b>Players</b></td><td>2</td></tr>
<tr><td><b>Tools</b></td><td>Luau, Rojo, Claude</td></tr>
<tr><td><b>Code</b></td><td>10 scripts, 1,400 lines</td></tr>
<tr><td><b>Status</b></td><td>Prototype, August 2026</td></tr>
</table>

## Gameplay

- Saw, 40 points: a big disc that rides across the lane and sends you back to the start
- Hatch, 25: a tile that falls away under your feet
- Trampoline, 20: throws you up and backwards
- Spikes, 15: they jump out of the floor, hurt you and slow you down
- Ice, 10: easy to see, hard to steer on
- The hatch, the trampoline and the spikes are hidden, so the opponent does not know where they are

## Under the hood

- The whole arena is built by code from simple parts, so there is nothing to lose in the place file
- The server checks every trap: the phase, the budget, the cell and whether it is free
- Your own traps are drawn only on your device, so the opponent cannot see them in any way

## Code samples

The full project is in a private repository. These files are taken from it unchanged.

- [`TrapService.lua`](code/TrapService.lua): five traps and their behaviour
- [`ArenaBuilder.lua`](code/ArenaBuilder.lua): the arena built from code

## The arena, rendered from the game’s code

<table>
<tr>
<td width="50%" valign="top"><img src="screens/lanes.jpg" alt="Two lanes, two runners"><br><sub>Two lanes, two runners</sub></td>
<td width="50%" valign="top"><img src="screens/placement.jpg" alt="Placing traps on the opponent’s lane"><br><sub>Placing traps on the opponent’s lane</sub></td>
</tr>
<tr>
<td width="50%" valign="top"><img src="screens/orange.jpg" alt="The orange lane"><br><sub>The orange lane</sub></td>
<td width="50%"></td>
</tr>
</table>
