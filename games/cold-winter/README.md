[← All games](../../README.md) · [Русский](README.ru.md)

# Cold Winter

<img src="cover.jpg" alt="Cold Winter" width="720">

An abandoned house in the middle of an endless icy wasteland. Outside there is snow, wind and complete darkness. Inside there is only the dim light of a fireplace, and it has to be kept going at any cost. When it gets too cold, silence falls, and he starts to hunt.

<table>
<tr><td><b>Role</b></td><td>Idea, location, mechanics, code and particles</td></tr>
<tr><td><b>Engine</b></td><td>Unity 2022.3</td></tr>
<tr><td><b>Tools</b></td><td>C#, Zenject, NavMesh</td></tr>
<tr><td><b>Time</b></td><td>March – April 2025, continued in May 2026</td></tr>
<tr><td><b>Status</b></td><td>Prototype</td></tr>
</table>

## Gameplay

- Gather things and throw them into the fireplace: the fire starts with the fifteenth and goes out after a while
- It is warm only right next to the fire, and in the cold your body temperature drops from 36.6 °C
- The monster patrols the area and gives chase when you come too close
- Five inventory slots for everything you find

## Under the hood

- Settings of the player, the fireplace and the monster are passed through Zenject installers
- The monster walks between patrol points on the NavMesh and switches to the chase by distance
- The May 2026 version added a flashlight, things held in the hand and an outline on the item under the crosshair

## Code samples

All the code is in a private repository. These files are taken from it unchanged.

- [`LightFireplace.cs`](code/LightFireplace.cs): the fireplace: how the fire starts, warms the player and goes out
- [`MonsterBehaviour.cs`](code/MonsterBehaviour.cs): the monster: patrol and chase
