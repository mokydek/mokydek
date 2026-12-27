[← All games](../../README.md) · [Русский](README.ru.md)

# Crush It

![Crush It](cover.jpg)

There is one pit of scrap for everyone and a hydraulic press in every yard. The more you carry, the further away the guards notice you, so every extra can is a decision.

<table>
<tr><td><b>Platform</b></td><td>Roblox</td></tr>
<tr><td><b>Players</b></td><td>Up to 6</td></tr>
<tr><td><b>Tools</b></td><td>Luau, Claude</td></tr>
<tr><td><b>Code</b></td><td>17 scripts, 7,100 lines</td></tr>
<tr><td><b>Status</b></td><td>Prototype, September 2026</td></tr>
</table>

## Gameplay

- The pit is made of rings: soda cans at the edge, car bodies in the middle
- If a rat or a dog catches you, you stay alive, but your tower falls apart and anyone can pick it up
- Five presses, from Rusty to Titan. Heavy scrap needs a strong one
- Any piece can turn out rusted, golden, cursed or prismatic. The rarest pays 200 times more
- Ingots go into a machine that walks beside you: chassis, engine, arm and magnet
- The Scrap Golem and The Foreman are easier to break together

## Under the hood

- Every number of the game lives in one settings file
- All scrap, guards and bosses are assembled by code from simple parts
- The guards move in one shared loop without Humanoid objects, which saves the server a lot of work
- Instead of a usual restart, everything crushed in a cycle is pressed into a core. Its type depends on what you were crushing

## Code samples

The full project is in a private repository. These files are taken from it unchanged.

- [`MonsterService.luau`](code/MonsterService.luau): rats, dogs and the crane that guard the pit
- [`CarryService.luau`](code/CarryService.luau): the tower of scrap a player carries

## Screenshots

<table>
<tr>
<td width="50%" valign="top"><img src="screens/pit.jpg" alt="The pit and the yards around it"><br><sub>The pit and the yards around it</sub></td>
<td width="50%" valign="top"><img src="screens/press.jpg" alt="The press comes down"><br><sub>The press comes down</sub></td>
</tr>
<tr>
<td width="50%" valign="top"><img src="screens/rat.jpg" alt="A Rust Rat nearby"><br><sub>A Rust Rat nearby</sub></td>
<td width="50%" valign="top"><img src="screens/forge.jpg" alt="The forge, where the machine is built"><br><sub>The forge, where the machine is built</sub></td>
</tr>
</table>
