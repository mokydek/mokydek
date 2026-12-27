[← All games](../../README.md) · [Русский](README.ru.md)

# Make a Firework

![Make a Firework](cover.jpg)

Everyone on the island lives by the same clock. During the day you make rockets, at sunset people walk to the square, and at night the whole server launches together.

<table>
<tr><td><b>Platform</b></td><td>Roblox: computer and phone</td></tr>
<tr><td><b>Players</b></td><td>Up to 8, each with a yard</td></tr>
<tr><td><b>Tools</b></td><td>Luau, Blender, Claude</td></tr>
<tr><td><b>Code</b></td><td>82 scripts, 14,700 lines</td></tr>
<tr><td><b>Status</b></td><td>Prototype, still in progress</td></tr>
</table>

## Gameplay

- Glowing cores fall into your yard. Break them with a hammer to get paper, powder, crystals and fuse cord
- The workshop shows five recipes and changes them every five minutes. There are twenty in total, each with its own figure in the sky
- Before the launch you prepare the rocket in a short mini-game: the better it goes, the higher the chance of a rare version
- A firework can come out big, double, rainbow, giant or golden
- Night gives more coins and better odds, and the sky forecast is known the day before
- Twelve pets help you, and a festival scale fills up for the whole server

## Under the hood

- The server only sends a short description of a launch, and every device draws the sparks itself. That keeps the server light when everyone fires at once
- Each figure is a set of points calculated by a formula, so a new one takes a few lines
- The town is built by code when the server starts

## Code samples

The full project is in a private repository. These files are taken from it unchanged.

- [`FireworkRenderer.luau`](code/FireworkRenderer.luau): figures in the sky
- [`Clock.luau`](code/Clock.luau): the shared clock: day, sunset, night

## Screenshots

<table>
<tr>
<td width="50%" valign="top"><img src="screens/castle.jpg" alt="Moon Rabbit, Festival Castle and Rainbow Storm"><br><sub>Moon Rabbit, Festival Castle and Rainbow Storm</sub></td>
<td width="50%" valign="top"><img src="screens/town.jpg" alt="The island in the daytime"><br><sub>The island in the daytime</sub></td>
</tr>
<tr>
<td width="50%" valign="top"><img src="screens/workshop.jpg" alt="Recipes in the workshop"><br><sub>Recipes in the workshop</sub></td>
<td width="50%" valign="top"><img src="screens/sparkworks.jpg" alt="The workshop building"><br><sub>The workshop building</sub></td>
</tr>
</table>
