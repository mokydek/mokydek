[← All games](../../README.md) · [Русский](README.ru.md)

# Rinse & Shine

<a href="https://mokydek.github.io/mokydek/rinse-and-shine/"><img src="../../assets/play-browser.en.svg" alt="Play in browser" height="44"></a>

![Rinse & Shine](cover.jpg)

Customers bring things that fell into a swamp, stood in soot or came back from the moon. Take the washer, walk around and rinse off every spot until the thing shines.

<table>
<tr><td><b>Engine</b></td><td>Unity 6</td></tr>
<tr><td><b>Platform</b></td><td>Web browser, computer and phone</td></tr>
<tr><td><b>Players</b></td><td>1</td></tr>
<tr><td><b>Controls</b></td><td>Mouse and keyboard, or touch</td></tr>
<tr><td><b>Languages</b></td><td>English, Russian</td></tr>
<tr><td><b>Tools</b></td><td>C#, Blender, Claude</td></tr>
<tr><td><b>Version</b></td><td>1.0.1, December 2026</td></tr>
</table>

## Gameplay

- 16 things to wash: a scooter, a fountain, a steam engine, a submarine, a rocket, a pirate ship and a golden raccoon
- 10 kinds of dirt, from swamp mud and soot to rust, slime and moon dust
- Q shows what is left
- A washing drone, soap, more pressure and new nozzles
- Rush orders: any thing with any dirt

## Under the hood

- The dirt lives in a picture on the graphics card: every touch of water draws the unwrapped model once more
- How clean a part is comes from counting points baked in the editor, so the picture is never read back from the card
- The same formula runs in the shader and in the code, which keeps the picture and the percentages in step
- An editor bot plays the game by itself and logs how long every order took

## Code samples

All the code is in a private repository. These files are taken from it unchanged.

- [`Washable.cs`](code/Washable.cs): a thing that can be washed
- [`ThingData.cs`](code/ThingData.cs): the counting points baked in the editor

## Screenshots

<table>
<tr>
<td width="50%" valign="top"><img src="screens/train.jpg" alt="Steam engine"><br><sub>Steam engine</sub></td>
<td width="50%" valign="top"><img src="screens/castle.jpg" alt="Castle"><br><sub>Castle</sub></td>
</tr>
<tr>
<td width="50%" valign="top"><img src="screens/cottage.jpg" alt="Cottage"><br><sub>Cottage</sub></td>
<td width="50%" valign="top"><img src="screens/submarine.jpg" alt="Submarine"><br><sub>Submarine</sub></td>
</tr>
<tr>
<td width="50%" valign="top"><img src="screens/icevan.jpg" alt="Ice cream van"><br><sub>Ice cream van</sub></td>
<td width="50%" valign="top"><img src="screens/result.jpg" alt="The order is done"><br><sub>The order is done</sub></td>
</tr>
</table>
