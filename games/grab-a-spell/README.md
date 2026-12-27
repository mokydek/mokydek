[← All games](../../README.md) · [Русский](README.ru.md)

# Grab a Spell

![Grab a Spell](cover.jpg)

Fast duels on islands in the sky. A mage keeps the distance, a warrior gets stronger from taking hits. Between rounds you can change both the class and the spells.

<table>
<tr><td><b>Platform</b></td><td>Roblox: computer, phone and gamepad</td></tr>
<tr><td><b>Players</b></td><td>1v1 to 4v4, free-for-all for 12</td></tr>
<tr><td><b>Tools</b></td><td>Luau, Blender, Claude</td></tr>
<tr><td><b>Code</b></td><td>73 scripts, 49,000 lines</td></tr>
<tr><td><b>Status</b></td><td>Nearly ready, not open to players yet</td></tr>
</table>

## Gameplay

- 80 spells, 40 for the mage and 40 for the warrior: attacks, area spells, movement and defence
- Five arenas: Ember Crater, Frost Shelf, Storm Spire, Overgrowth and Astral Sanctum
- After half a minute the arena starts to shrink, so nobody can win by running away
- Everyone has a dash with two charges, and a dash towards an enemy makes the next hit stronger
- A training yard with dummies, parties, guilds and daily tasks

## Under the hood

- The server decides every hit, cooldown and purchase. Projectiles live on the server as plain numbers, and players’ devices only draw them
- A training dummy goes through the same code as a player, so the damage in the yard is the damage in a fight
- Character animations are stored in the code as joint rotations, without uploaded animation files
- Guild names are claimed so that two servers cannot give the same name to different guilds

## Code samples

The full project is in a private repository. These files are taken from it unchanged.

- [`CastCore.luau`](code/CastCore.luau): projectiles, zones and walls that all spells are built on
- [`Guild.luau`](code/Guild.luau): guilds shared by all servers

## Screenshots

<table>
<tr>
<td width="50%" valign="top"><img src="screens/class.jpg" alt="Mage or warrior"><br><sub>Mage or warrior</sub></td>
<td width="50%" valign="top"><img src="screens/spells.jpg" alt="Choosing four spells"><br><sub>Choosing four spells</sub></td>
</tr>
<tr>
<td width="50%" valign="top"><img src="screens/arena.jpg" alt="Ember Crater"><br><sub>Ember Crater</sub></td>
<td width="50%" valign="top"><img src="screens/barrier.jpg" alt="Barrier and Earthquake at the same time"><br><sub>Barrier and Earthquake at the same time</sub></td>
</tr>
<tr>
<td width="50%" valign="top"><img src="screens/frost.jpg" alt="Frost Shelf"><br><sub>Frost Shelf</sub></td>
<td width="50%" valign="top"><img src="screens/overgrowth.jpg" alt="Overgrowth"><br><sub>Overgrowth</sub></td>
</tr>
</table>
