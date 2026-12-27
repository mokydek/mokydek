[← All games](../../README.md) · [Русский](README.ru.md)

# Dig & Roar

<a href="https://mokydek.github.io/mokydek/dig-and-roar/"><img src="../../assets/play-browser.en.svg" alt="Play in browser" height="44"></a>

![Dig & Roar](cover.jpg)

A raccoon explorer digs dinosaurs out of solid rock. You carve the boulder as you like, look for bones with an X-ray, clean them and put the skeleton together. Then it roars and moves to the museum.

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

- 12 exhibits, from a velociraptor to a T. rex, a diplodocus and a dragon
- Three steps: dig, clean, build; the finished skeleton comes alive
- X-ray on Q shows where the bones are
- Rare bones of gold, ice, amber, opal and ruby
- Museum tickets bring money for the motor, the drill bit, the air blower and a drill beetle

## Under the hood

- The boulder is 48 × 32 × 40 cells split into 64 blocks; after every touch of the drill only the changed blocks are rebuilt (surface nets)
- Layers of rock are harder and softer, and lumps left hanging in the air fall apart
- A finished skeleton is one mesh; the matrices of its bones go to the shader, so a full museum stays cheap to draw
- An editor bot plays the game by itself and logs how long every step took

## Code samples

All the code is in a private repository. These files are taken from it unchanged.

- [`Rock.cs`](code/Rock.cs): the boulder that can be carved anywhere
- [`Skeleton.cs`](code/Skeleton.cs): a living skeleton in one mesh

## Screenshots

<table>
<tr>
<td width="50%" valign="top"><img src="screens/dig.jpg" alt="Digging for the bones"><br><sub>Digging for the bones</sub></td>
<td width="50%" valign="top"><img src="screens/clean.jpg" alt="Cleaning the bones"><br><sub>Cleaning the bones</sub></td>
</tr>
<tr>
<td width="50%" valign="top"><img src="screens/build.jpg" alt="Building the skeleton"><br><sub>Building the skeleton</sub></td>
<td width="50%" valign="top"><img src="screens/lava.jpg" alt="Volcanic rock"><br><sub>Volcanic rock</sub></td>
</tr>
<tr>
<td width="50%" valign="top"><img src="screens/dragon.jpg" alt="The dragon comes alive"><br><sub>The dragon comes alive</sub></td>
<td width="50%" valign="top"><img src="screens/gold.jpg" alt="A rare golden T. rex"><br><sub>A rare golden T. rex</sub></td>
</tr>
</table>
