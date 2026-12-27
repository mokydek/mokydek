[← All games](../../README.md) · [Русский](README.ru.md)

# Steal a Marine Creatures

![Steal a Marine Creatures](cover.jpg)

Runes with sea creatures lie on pedestals at the bottom, and each depth has its own giant guard. Knock a rune down with a harpoon, and the guard wakes up. Bring the rune to your pen: a creature hatches from it and starts earning money.

<table>
<tr><td><b>Platform</b></td><td>Roblox: computer and phone</td></tr>
<tr><td><b>Players</b></td><td>Up to 6, each with a base</td></tr>
<tr><td><b>Tools</b></td><td>Luau, Blender, Claude</td></tr>
<tr><td><b>Code</b></td><td>68 scripts, 14,600 lines</td></tr>
<tr><td><b>Status</b></td><td>Prototype, not published yet</td></tr>
</table>

## Gameplay

- Coral Shallows, Shell Reef, Kelp Forest, Sunken Harbor and Crystal Grotto: the deeper, the more valuable the runes
- With a rune in your hands you swim slower. If you have not trained your speed enough, the guard takes it back
- Speed is trained in your own pool, and an aqualung gives enough air for the way there and back
- The drawing on a rune is only a hint: any creature of that depth can hatch, and very rarely the guard himself
- The pen keeps earning while you are away, up to 16 creatures at once
- Finishing a zone in the index gives a reward

## Under the hood

- Prices, speeds, oxygen and income are calculated from one file. Its base is measurements inside the game, such as how much water slows a swimmer at different speeds
- Each depth has its own light, fog, fish and bubbles, and they change as the player dives
- If the save cannot be loaded, the game does not write anything over it

## Code samples

The full project is in a private repository. These files are taken from it unchanged.

- [`BiomeConfig.luau`](code/BiomeConfig.luau): light, fog and sea life of the five depths
- [`CrabBoss.server.luau`](code/CrabBoss.server.luau): the guards and the chase

## Screenshots

<table>
<tr>
<td width="50%" valign="top"><img src="screens/coral.jpg" alt="Coral Shallows, the first depth"><br><sub>Coral Shallows, the first depth</sub></td>
<td width="50%" valign="top"><img src="screens/harbor.jpg" alt="Sunken Harbor"><br><sub>Sunken Harbor</sub></td>
</tr>
<tr>
<td width="50%" valign="top"><img src="screens/pen.jpg" alt="The pen and the training pool"><br><sub>The pen and the training pool</sub></td>
<td width="50%" valign="top"><img src="screens/index.jpg" alt="The collection"><br><sub>The collection</sub></td>
</tr>
</table>
