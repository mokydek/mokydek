[← All games](../../README.md) · [Русский](README.ru.md)

# Stock & Roll

<a href="https://mokydek.github.io/mokydek/stock-and-roll/"><img src="../../assets/play-browser.en.svg" alt="Play in browser" height="44"></a>

![Stock & Roll](cover.jpg)

The capybara skates through his own shop: carries crates to the shelves, serves the queue at the till and chases a raccoon thief. One shelf of apples grows into a supermarket with a treats hall and a music and toys hall.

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

- 12 kinds of goods, from apples and bread to robots, radios and records
- Hens work at the tills, turtles fill the shelves and a goose guards the door
- A raccoon sneaks in with a sack: bump into him to get a reward, and mind the banana peel
- Disco hour doubles the income; a rock star pays triple and plays a solo in the shop
- A delivery van stops by for crates

## Under the hood

- Every customer has a list and picks the next shelf by distance, stock and crowding
- The goose does not chase the thief from behind: it runs to where he will be in half a second
- Characters have no skeletons, the shader turns their limbs
- The floor plan is written by a Blender script, so the scene and the game share the same numbers
- An editor bot plays the game by itself and logs when each thing was bought

## Code samples

All the code is in a private repository. These files are taken from it unchanged.

- [`Staff.cs`](code/Staff.cs): the turtles, the goose, the raccoon and his banana peel
- [`Customer.cs`](code/Customer.cs): a customer from the door to the till

## Screenshots

<table>
<tr>
<td width="50%" valign="top"><img src="screens/stack.jpg" alt="A tower of crates"><br><sub>A tower of crates</sub></td>
<td width="50%" valign="top"><img src="screens/till.jpg" alt="The queue at the till"><br><sub>The queue at the till</sub></td>
</tr>
<tr>
<td width="50%" valign="top"><img src="screens/thief.jpg" alt="Catch the raccoon"><br><sub>Catch the raccoon</sub></td>
<td width="50%" valign="top"><img src="screens/delivery.jpg" alt="The van is waiting for crates"><br><sub>The van is waiting for crates</sub></td>
</tr>
<tr>
<td width="50%" valign="top"><img src="screens/party.jpg" alt="Disco hour"><br><sub>Disco hour</sub></td>
<td width="50%" valign="top"><img src="screens/solo.jpg" alt="The rock star thanks the shop with a solo"><br><sub>The rock star thanks the shop with a solo</sub></td>
</tr>
</table>
