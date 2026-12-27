[← All games](../../README.md) · [Русский](README.ru.md)

# Spin & Glaze

<a href="https://mokydek.github.io/mokydek/spin-and-glaze/"><img src="../../assets/play-browser.en.svg" alt="Play in browser" height="44"></a>

![Spin & Glaze](cover.jpg)

A raccoon potter works in a studio by the sea. Every pot goes from a lump of clay to its first use: a mouse sits in the teapot, a genie comes out of the bottle.

<table>
<tr><td><b>Engine</b></td><td>Unity 6</td></tr>
<tr><td><b>Platform</b></td><td>Web browser, computer and phone</td></tr>
<tr><td><b>Players</b></td><td>1</td></tr>
<tr><td><b>Controls</b></td><td>Mouse and keyboard, or touch</td></tr>
<tr><td><b>Languages</b></td><td>English, Russian</td></tr>
<tr><td><b>Tools</b></td><td>C#, Blender, Claude</td></tr>
<tr><td><b>Version</b></td><td>1.0.0, December 2026</td></tr>
</table>

## Gameplay

- 12 pots, from a cactus pot and a cat bowl to an amphora and a genie bottle
- Slap the clay, shape it along the dotted outline, carve, fire, paint, glaze and add parts
- The kiln has a face and comments on the work
- Rare glazes: golden, icy, lava and starry
- Clayton the helper works along, and the shelf sells copies

## Under the hood

- The clay is a radius for every height; the mesh follows it, and close to the outline the wall snaps to the right shape
- Wet clay is smoothed where nobody has shaped it yet, so it never shows sharp steps
- Outlines, patterns and parts of the pots are written by a Blender script
- An editor bot plays the game by itself and logs how long every step took

## Code samples

All the code is in a private repository. These files are taken from it unchanged.

- [`Wall.cs`](code/Wall.cs): the clay wall on the wheel

## Screenshots

<table>
<tr>
<td width="50%" valign="top"><img src="screens/shape.jpg" alt="Shaping a vase along the outline"><br><sub>Shaping a vase along the outline</sub></td>
<td width="50%" valign="top"><img src="screens/carve.jpg" alt="Carving a pattern"><br><sub>Carving a pattern</sub></td>
</tr>
<tr>
<td width="50%" valign="top"><img src="screens/kiln.jpg" alt="The kiln"><br><sub>The kiln</sub></td>
<td width="50%" valign="top"><img src="screens/paint.jpg" alt="Painting the teapot"><br><sub>Painting the teapot</sub></td>
</tr>
<tr>
<td width="50%" valign="top"><img src="screens/parts.jpg" alt="Parts of the piggy bank"><br><sub>Parts of the piggy bank</sub></td>
<td width="50%" valign="top"><img src="screens/genie.jpg" alt="The genie is out"><br><sub>The genie is out</sub></td>
</tr>
</table>
