[← All games](../../README.md) · [Русский](README.ru.md)

# Honk & Haggle

<a href="https://mokydek.github.io/mokydek/honk-and-haggle/"><img src="../../assets/play-browser.en.svg" alt="Play in browser" height="44"></a>

![Honk & Haggle](cover.jpg)

A small car dealership in a town of animals. Find a car in the adverts, talk the seller down, have it towed, bring it back to life, name your price and see how much the customer will take.

<table>
<tr><td><b>Engine</b></td><td>Unity 6</td></tr>
<tr><td><b>Platform</b></td><td>Web browser, computer and phone</td></tr>
<tr><td><b>Players</b></td><td>1</td></tr>
<tr><td><b>Controls</b></td><td>Keyboard, touch or gamepad</td></tr>
<tr><td><b>Languages</b></td><td>English, Russian</td></tr>
<tr><td><b>Tools</b></td><td>C#, Blender, Claude</td></tr>
<tr><td><b>Version</b></td><td>1.0.4, December 2026</td></tr>
</table>

## Gameplay

- 8 cars, from the tiny Beanie to the Longfellow limousine
- Wash the car, hammer out dents, change tyres, the engine and the lights, repaint it in one of 12 colours
- Drive the cars around the lot yourself
- Haggle twice: with the seller when you buy and with the customer when you sell
- 9 upgrades, among them a car washer, a salesman and a mechanic who work for you

## Under the hood

- Every customer has a hidden limit around the fair price and starts below it; each time you ask for more costs a heart and moves the offer closer to the limit
- If you have no cars and no money, grandpa helps out, so the game never gets stuck
- An editor bot plays the whole loop through a virtual gamepad and measures how fast the player earns
- One bridge connects the game to web portals (cloud saves, language, ads) and does nothing on an ordinary page

## Code samples

All the code is in a private repository. These files are taken from it unchanged.

- [`Customer.cs`](code/Customer.cs): a visitor: looks, haggles, buys or leaves
- [`CarDB.cs`](code/CarDB.cs): the cars and what is wrong with them

## Screenshots

<table>
<tr>
<td width="50%" valign="top"><img src="screens/ads.jpg" alt="Cars for sale"><br><sub>Cars for sale</sub></td>
<td width="50%" valign="top"><img src="screens/haggle.jpg" alt="Haggling with the seller"><br><sub>Haggling with the seller</sub></td>
</tr>
<tr>
<td width="50%" valign="top"><img src="screens/wash.jpg" alt="The car wash"><br><sub>The car wash</sub></td>
<td width="50%" valign="top"><img src="screens/workshop.jpg" alt="A new engine"><br><sub>A new engine</sub></td>
</tr>
<tr>
<td width="50%" valign="top"><img src="screens/offer.jpg" alt="A customer makes an offer"><br><sub>A customer makes an offer</sub></td>
<td width="50%" valign="top"><img src="screens/sold.jpg" alt="Sold"><br><sub>Sold</sub></td>
</tr>
</table>
