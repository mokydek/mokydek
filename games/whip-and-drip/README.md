[← All games](../../README.md) · [Русский](README.ru.md)

# Whip & Drip

<a href="https://mokydek.github.io/mokydek/whip-and-drip/"><img src="../../assets/play-browser.en.svg" alt="Play in browser" height="44"></a>

![Whip & Drip](cover.jpg)

A raccoon baker makes cakes to order. The cream lies where you pipe it, the scraper really evens it out, the glaze drips down the side, and the first slice shows the layers inside.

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

- 12 cakes, from a birthday cake to a panda, a volcano, a galaxy and a castle
- Six steps: stack, whip, smooth, drip, decorate, slice
- Three choices for every group of decorations
- Rare flavours: golden, icy, ruby and midnight
- Ginger the gingerbread helper works along, and the glass case sells copies

## Under the hood

- Everything that lies on the cake is one texture over angle and height: the thickness of the cream and the edge of the glaze
- The scraper evens the cream in a narrow strip along its edge and can leave rings or waves
- Glaze drips have their own length, width and speed, so no two edges look the same
- Round, square, heart-shaped and two-tier cakes share the same code
- An editor bot plays the game by itself and logs how long every step took

## Code samples

All the code is in a private repository. These files are taken from it unchanged.

- [`Frost.cs`](code/Frost.cs): cream, scraper and dripping glaze

## Screenshots

<table>
<tr>
<td width="50%" valign="top"><img src="screens/stack.jpg" alt="Stacking the layers"><br><sub>Stacking the layers</sub></td>
<td width="50%" valign="top"><img src="screens/whip.jpg" alt="Piping the cream"><br><sub>Piping the cream</sub></td>
</tr>
<tr>
<td width="50%" valign="top"><img src="screens/drip.jpg" alt="Pouring the glaze"><br><sub>Pouring the glaze</sub></td>
<td width="50%" valign="top"><img src="screens/decorate.jpg" alt="Decorating"><br><sub>Decorating</sub></td>
</tr>
<tr>
<td width="50%" valign="top"><img src="screens/panda.jpg" alt="The panda cake"><br><sub>The panda cake</sub></td>
<td width="50%" valign="top"><img src="screens/galaxy.jpg" alt="The galaxy cake"><br><sub>The galaxy cake</sub></td>
</tr>
</table>
