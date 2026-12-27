[← All games](../../README.md) · [Русский](README.ru.md)

# CyberBot

<img src="cover.jpg" alt="CyberBot" width="720">

A fast shooter with a view from above: you control a battle cyborg that fights endless hordes of enemies. Every new wave is more dangerous than the last, and the pace keeps growing. Hold out as long as you can and set your own record.

<table>
<tr><td><b>Engine</b></td><td>Unity 2022.3</td></tr>
<tr><td><b>Tools</b></td><td>C#, Zenject, ScriptableObject, Blender</td></tr>
<tr><td><b>Time</b></td><td>2024, first project in 3D</td></tr>
</table>

## Gameplay

- Two kinds of enemies: some run straight at you, others shoot from a distance
- With every wave there are more enemies, and each has 10% more health and hits 10% harder
- A new wave comes when everyone is defeated or half a minute has passed
- Enemies drop experience orbs, and every new level makes your shots 20% stronger
- Five bars of health and ten shots before a reload

## Under the hood

- The parts of the game are connected through Zenject: seven installers pass settings to the player, enemies, waves and interface
- Enemies are created by factories, and the size of a wave is calculated from its number
- 48 spawn points around the map

## Code samples

All the code is in a private repository. These files are taken from it unchanged.

- [`WaveManager.cs`](code/WaveManager.cs): waves: their size, strength and the pause between them
- [`EnemyInstaller.cs`](code/EnemyInstaller.cs): how enemies and their settings are connected through Zenject
