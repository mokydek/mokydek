[← All games](../../README.md) · [Русский](README.ru.md)

# Howl & Towel

<a href="https://mokydek.github.io/mokydek/howl-and-towel/"><img src="../../assets/play-browser.en.svg" alt="Play in browser" height="44"></a>

![Howl & Towel](cover.jpg)

Hand out keys, clean rooms, make beds and carry towels in a hotel where the guests are werewolves, mummies, ghosts and a dragon. The bellhop does everything by coming close, so one stick or one mouse button is enough.

<table>
<tr><td><b>Engine</b></td><td>Unity 6</td></tr>
<tr><td><b>Platform</b></td><td>Web browser, computer and phone</td></tr>
<tr><td><b>Players</b></td><td>1</td></tr>
<tr><td><b>Controls</b></td><td>Keyboard, mouse, touch or gamepad</td></tr>
<tr><td><b>Languages</b></td><td>English, Russian</td></tr>
<tr><td><b>Tools</b></td><td>C#, Blender, Claude</td></tr>
<tr><td><b>Version</b></td><td>1.0.0, December 2026</td></tr>
</table>

## Gameplay

- 9 themed rooms, one for each kind of monster: fur after the werewolf, slime after the slime
- A bus with teeth brings new guests; a washing machine eats the dirty towels
- Hire staff: Madge at the desk, skeleton maids, spider porters, Penny the bat who fetches the money
- Two more wings with a juice bar and a swamp spa
- A full-moon party doubles the income, granny pays triple but frightens the other guests
- Boo the poltergeist turns clean rooms upside down until you bump into him

## Under the hood

- Characters have no skeletons: the shader turns the limbs, the code only says how far, and one class covers walking, hopping, floating and crawling
- Staff and guests find their way with a search over half-metre squares, then the path is straightened
- An editor bot plays the game by itself and logs when each thing was bought

## Code samples

All the code is in a private repository. These files are taken from it unchanged.

- [`Body.cs`](code/Body.cs): moves every character without a skeleton
- [`Layout.cs`](code/Layout.cs): the floor plan and the path search

## Screenshots

<table>
<tr>
<td width="50%" valign="top"><img src="screens/desk.jpg" alt="The reception desk"><br><sub>The reception desk</sub></td>
<td width="50%" valign="top"><img src="screens/fur.jpg" alt="A room after the werewolf"><br><sub>A room after the werewolf</sub></td>
</tr>
<tr>
<td width="50%" valign="top"><img src="screens/wake.jpg" alt="Time to wake up"><br><sub>Time to wake up</sub></td>
<td width="50%" valign="top"><img src="screens/bus.jpg" alt="The bus with teeth"><br><sub>The bus with teeth</sub></td>
</tr>
<tr>
<td width="50%" valign="top"><img src="screens/party.jpg" alt="Full-moon party"><br><sub>Full-moon party</sub></td>
<td width="50%" valign="top"><img src="screens/pool.jpg" alt="The swamp spa"><br><sub>The swamp spa</sub></td>
</tr>
</table>
