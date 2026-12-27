[← All games](../../README.md) · [Русский](README.ru.md)

# Bash & Slash

<a href="https://mokydek.github.io/mokydek/bash-and-slash/"><img src="../../assets/play-browser.en.svg" alt="Play in browser" height="44"></a>

![Bash & Slash](cover.jpg)

A raccoon smith forges to order, from a horseshoe to a dragon sword. The bar of metal really changes its shape under the hammer and cools down while you work.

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

- 12 orders, among them a kitchen knife, a pirate hook, a katana and a wavy sword
- Heat: work the bellows and let go in the golden zone
- Bash: fill the blue outline before the metal gets cold
- Grind and fit the parts as in the customer’s drawing
- The customer slashes a dummy with a pumpkin head
- Rare metals: gold, ice, copper, amethyst and dragon steel

## Under the hood

- The bar is a strip of cross-sections that know how far they are forged on the left and on the right; width, thickness and length follow from that
- The line of the strip bends section by section, so a straight bar really curls up into a horseshoe
- The finished shapes come from Blender as numbers, not as ready-made animations
- An editor bot plays the game by itself and logs how long every step took

## Code samples

All the code is in a private repository. These files are taken from it unchanged.

- [`Items.cs`](code/Items.cs): the strip of metal and how it bends
- [`Billet.cs`](code/Billet.cs): the piece on its way through the smithy

## Screenshots

<table>
<tr>
<td width="50%" valign="top"><img src="screens/heat.jpg" alt="Heating the metal"><br><sub>Heating the metal</sub></td>
<td width="50%" valign="top"><img src="screens/horseshoe.jpg" alt="A horseshoe on the anvil"><br><sub>A horseshoe on the anvil</sub></td>
</tr>
<tr>
<td width="50%" valign="top"><img src="screens/grind.jpg" alt="Grinding"><br><sub>Grinding</sub></td>
<td width="50%" valign="top"><img src="screens/fit.jpg" alt="Fitting the parts"><br><sub>Fitting the parts</sub></td>
</tr>
<tr>
<td width="50%" valign="top"><img src="screens/slash.jpg" alt="The test"><br><sub>The test</sub></td>
<td width="50%" valign="top"><img src="screens/orders.jpg" alt="The order board"><br><sub>The order board</sub></td>
</tr>
</table>
