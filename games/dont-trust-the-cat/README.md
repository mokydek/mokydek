[← All games](../../README.md) · [Русский](README.ru.md)

# Don't Trust the Cat

<a href="https://mokydek.github.io/mokydek/dont-trust-the-cat/"><img src="../../assets/play-browser.en.svg" alt="Play in browser" height="44"></a>

![Don't Trust the Cat](cover.jpg)

You are a small paper hero inside a pop-up book. The cat explains every page, and every word he says is a lie, so the opposite is your hint. Reach the door before the page turns against you.

<table>
<tr><td><b>Engine</b></td><td>Unity 6</td></tr>
<tr><td><b>Platform</b></td><td>Web browser, computer and phone</td></tr>
<tr><td><b>Players</b></td><td>1</td></tr>
<tr><td><b>Controls</b></td><td>Keyboard, touch or gamepad</td></tr>
<tr><td><b>Languages</b></td><td>English, Russian</td></tr>
<tr><td><b>Tools</b></td><td>C#, Blender, Claude</td></tr>
<tr><td><b>Version</b></td><td>1.0.0, December 2026</td></tr>
</table>

## Gameplay

- 60 pages in five chapters: Once upon a time, Homework, Good night, Deep blue and The cat’s page
- Every page has its own trick: a door with teeth, an eraser that wipes out the floor, sheep to ride on, a cave that turns out to be a whale
- Stars on the pages open new hats for the hero
- The book keeps the score between you and the cat
- “Show me” plays the way through the page if you are stuck

## Under the hood

- The page is a pure simulation: sixty steps a second, no engine calls and no randomness, so the same keys always give the same run
- Because of that a solver can search for a way through every page; the runs it finds are stored as short text and power “Show me”
- An editor tool replays the stored runs with the current game code to catch pages that a change has broken
- The ground, hills and sky are cut out of paper while the game runs
- The cat’s fur is drawn as 4 to 11 shells, depending on the quality setting

## Code samples

All the code is in a private repository. These files are taken from it unchanged.

- [`Sim.cs`](code/Sim.cs): the simulation of a page
- [`Cutter.cs`](code/Cutter.cs): cuts the paper scenery while the game runs

## Screenshots

<table>
<tr>
<td width="50%" valign="top"><img src="screens/door.jpg" alt="The first door is not the real one"><br><sub>The first door is not the real one</sub></td>
<td width="50%" valign="top"><img src="screens/eraser.jpg" alt="Homework: the eraser is not gentle at all"><br><sub>Homework: the eraser is not gentle at all</sub></td>
</tr>
<tr>
<td width="50%" valign="top"><img src="screens/sheep.jpg" alt="Good night: sheep do carry you"><br><sub>Good night: sheep do carry you</sub></td>
<td width="50%" valign="top"><img src="screens/whale.jpg" alt="Deep blue: the cave is a whale"><br><sub>Deep blue: the cave is a whale</sub></td>
</tr>
<tr>
<td width="50%" valign="top"><img src="screens/yarn.jpg" alt="The yarn ball is neither soft nor slow"><br><sub>The yarn ball is neither soft nor slow</sub></td>
<td width="50%" valign="top"><img src="screens/cucumber.jpg" alt="Cats are afraid of cucumbers after all"><br><sub>Cats are afraid of cucumbers after all</sub></td>
</tr>
</table>
