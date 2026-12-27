[← All games](../../README.md) · [Русский](README.ru.md)

# Brush & Bite

<a href="https://mokydek.github.io/mokydek/brush-and-bite/"><img src="../../assets/play-browser.en.svg" alt="Play in browser" height="44"></a>

![Brush & Bite](cover.jpg)

A night clinic for monsters where the dentist is a little bird. Pull out forks and rubber ducks, brush, rinse, catch the germs and choose a new smile.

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

- 12 patients, from a slime and a yeti to a dragon and a golem
- Pull out what is stuck, brush, rinse, chase the germs, put in fillings, add ornaments
- At the end the patient bites something big in two, and the photo goes onto the wall
- Rare smiles: golden, icy, lava and starry
- Milky, a milk tooth with wings, helps to brush and rinse
- A toothpaste stand earns money while you are away

## Under the hood

- All teeth of a jaw are one mesh, and one small picture stores dirt, foam and water for every spot on every tooth
- Brushing turns dirt into foam and water takes the foam away, so progress is counted from the same picture
- The shape of each mouth is written by a Blender script
- An editor bot plays the game by itself and logs how long every step took

## Code samples

All the code is in a private repository. These files are taken from it unchanged.

- [`Teeth.cs`](code/Teeth.cs): the teeth and the picture of their dirt

## Screenshots

<table>
<tr>
<td width="50%" valign="top"><img src="screens/brush.jpg" alt="Brushing"><br><sub>Brushing</sub></td>
<td width="50%" valign="top"><img src="screens/germs.jpg" alt="Chasing the germs"><br><sub>Chasing the germs</sub></td>
</tr>
<tr>
<td width="50%" valign="top"><img src="screens/spit.jpg" alt="The patient rinses, the screen gets it"><br><sub>The patient rinses, the screen gets it</sub></td>
<td width="50%" valign="top"><img src="screens/style.jpg" alt="Choosing ornaments"><br><sub>Choosing ornaments</sub></td>
</tr>
<tr>
<td width="50%" valign="top"><img src="screens/bite.jpg" alt="The test bite"><br><sub>The test bite</sub></td>
<td width="50%" valign="top"><img src="screens/result.jpg" alt="Before and after"><br><sub>Before and after</sub></td>
</tr>
</table>
