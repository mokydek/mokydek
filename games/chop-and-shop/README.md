[← All games](../../README.md) · [Русский](README.ru.md)

# Chop & Shop

<a href="https://mokydek.github.io/GenAIJam/"><img src="../../assets/play-browser.en.svg" alt="Play in browser" height="44"></a>

**[Source code](https://github.com/mokydek/GenAIJam)**

![Chop & Shop](cover.jpg)

A co-op kitchen that runs in the browser. Buy ingredients at the market outside, cook them and serve live customers before the time runs out, alone or with up to three friends online.

<table>
<tr><td><b>Engine</b></td><td>Unity 6, URP</td></tr>
<tr><td><b>Platform</b></td><td>Web browser</td></tr>
<tr><td><b>Players</b></td><td>1–4, online co-op</td></tr>
<tr><td><b>Tools</b></td><td>C#, Netcode for GameObjects, Blender, Claude</td></tr>
<tr><td><b>Result</b></td><td>GenAI Jam 2026 finalist, team MonkeyPox</td></tr>
</table>

## Gameplay

- A tutorial and 10 levels in three settings: a bistro, a street kitchen and a mountain lodge
- 13 dishes, from a green salad to a deluxe burger and shawarma
- Coins are both the budget and the score: every ingredient has to be bought first
- Food left on the heat burns and starts a fire, dishes get dirty, winter floors are slippery
- Star targets grow with the number of chefs

## Under the hood

- Online co-op on Netcode for GameObjects: public lobbies or a join code, traffic goes through Relay over secure WebSockets, so it works in a browser
- The server owns orders, cooking and money; players only send their actions
- An editor tool walks every recipe through the real level layout, estimates what one skilled chef can earn and helps set the star targets
- Colour-blind modes as a URP render feature, key and gamepad rebinding, Russian and English
- Models and animations are generated in Blender by Python scripts

## Screenshots

<table>
<tr>
<td width="50%" valign="top"><img src="screens/menu.jpg" alt="Main menu"><br><sub>Main menu</sub></td>
<td width="50%" valign="top"><img src="screens/bistro.jpg" alt="Bistro: buying the first groceries"><br><sub>Bistro: buying the first groceries</sub></td>
</tr>
<tr>
<td width="50%" valign="top"><img src="screens/street.jpg" alt="Street kitchen"><br><sub>Street kitchen</sub></td>
<td width="50%" valign="top"><img src="screens/winter.jpg" alt="Mountain lodge with icy floors"><br><sub>Mountain lodge with icy floors</sub></td>
</tr>
<tr>
<td width="50%" valign="top"><img src="screens/customers.jpg" alt="Customers queue at the serving window"><br><sub>Customers queue at the serving window</sub></td>
<td width="50%" valign="top"><img src="screens/levels.jpg" alt="Level select"><br><sub>Level select</sub></td>
</tr>
</table>
