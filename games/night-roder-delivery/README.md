[← All games](../../README.md) · [Русский](README.ru.md)

# Night Roder Delivery

<img src="cover.jpg" alt="Night Roder Delivery" width="720">

You deliver pizza through streets taken over by zombies. Ten minutes of survival, constant danger and only one way to earn: get the order there in time. It was designed as a role-play event: the player finishes the mini-game and gets a unique skin.

<table>
<tr><td><b>Engine</b></td><td>Unity 2022.3</td></tr>
<tr><td><b>Tools</b></td><td>C#</td></tr>
<tr><td><b>Time</b></td><td>May 2025</td></tr>
</table>

## Gameplay

- The next customer waits at a random spot, one of 24 around the city
- Zombies roam the streets, and the area each one can see is marked on the road
- Coins from deliveries go into health and healing
- A minimap in the corner, and a phone with orders and your bike

## Under the hood

- The motorbike moves through Unity physics, and the wheels turn while you hold the throttle
- After a delivery the next customer never appears at the same spot

## Code samples

The script is taken from a private repository unchanged.

- [`MotorcycleController.cs`](code/MotorcycleController.cs): riding, turning and the wheels

## Screenshots

<table>
<tr>
<td width="50%" valign="top"><img src="screens/ride.jpg" alt="A zombie ahead, with its field of view on the road"><br><sub>A zombie ahead, with its field of view on the road</sub></td>
<td width="50%" valign="top"><img src="screens/city.jpg" alt="The city at night"><br><sub>The city at night</sub></td>
</tr>
</table>
