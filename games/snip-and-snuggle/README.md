[← All games](../../README.md) · [Русский](README.ru.md)

# Snip & Snuggle

<a href="https://mokydek.github.io/mokydek/snip-and-snuggle/"><img src="../../assets/play-browser.en.svg" alt="Play in browser" height="44"></a>

![Snip & Snuggle](cover.jpg)

A raccoon runs a grooming salon. Under every shaggy coat a haircut is hiding: wash off the mud, blow-dry, cut along the shape, choose colours and an accessory, and take a photo.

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

- 16 animals, from a poodle and a hedgehog to a mammoth and the monster under the bed
- Five steps: wash, dry, cut, colour, style
- 12 accessories, from a bow and shades to a wizard hat and antennae
- A helper, better tools and a nicer interior

## Under the hood

- The fur is real little tufts, up to 3,127 on one animal, and each carries its own work for every step
- The state of all tufts is written into one picture of 64 × 128 dots that the fur shader reads
- Tufts, their length before and after the haircut and the places for hats come from Blender
- An editor bot plays the game by itself and logs how long every step took

## Code samples

All the code is in a private repository. These files are taken from it unchanged.

- [`Pet.cs`](code/Pet.cs): the animal on the table
- [`Coat.cs`](code/Coat.cs): all tufts of one animal in one mesh

## Screenshots

<table>
<tr>
<td width="50%" valign="top"><img src="screens/wash.jpg" alt="Washing"><br><sub>Washing</sub></td>
<td width="50%" valign="top"><img src="screens/mammoth.jpg" alt="A haircut for the mammoth"><br><sub>A haircut for the mammoth</sub></td>
</tr>
<tr>
<td width="50%" valign="top"><img src="screens/hedgehog.jpg" alt="A hedgehog"><br><sub>A hedgehog</sub></td>
<td width="50%" valign="top"><img src="screens/lion.jpg" alt="Styling the lion"><br><sub>Styling the lion</sub></td>
</tr>
<tr>
<td width="50%" valign="top"><img src="screens/result.jpg" alt="The photo"><br><sub>The photo</sub></td>
<td width="50%" valign="top"><img src="screens/orders.jpg" alt="The booking board"><br><sub>The booking board</sub></td>
</tr>
</table>
