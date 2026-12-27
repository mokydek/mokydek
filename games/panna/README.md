[← All games](../../README.md) · [Русский](README.ru.md)

# Panna Football

**[Play on Roblox](https://www.roblox.com/games/120753786755707)** · **[All the code on GitHub](https://github.com/mokydek/Panna)**

![Panna Football](cover.jpg)

One street with six pitches. You pick a pitch or join the queue and play a match of 90 seconds up to three points. In street football a ball between the legs is called a panna, and here it is worth as much as a goal.

<table>
<tr><td><b>Platform</b></td><td>Roblox: computer, phone and gamepad</td></tr>
<tr><td><b>Players</b></td><td>1v1, six matches at the same time</td></tr>
<tr><td><b>Tools</b></td><td>Luau, Rojo</td></tr>
<tr><td><b>Code</b></td><td>24 scripts, 15,300 lines, open source</td></tr>
<tr><td><b>Status</b></td><td>Early version 0.3, July 2026</td></tr>
</table>

## Gameplay

- Shots and passes are charged: low, normal or a chip over the opponent
- Four feints: step over, cut, drag back and roulette
- You can shield the ball with your body, tackle and dash
- If the score is equal after 90 seconds, there is a 30-second overtime until the first goal
- A rematch starts at once if both players agree

## Under the hood

- The ball is a real physical object that belongs to the server, so nobody can move it from their own device
- A goal counts only when the whole ball has crossed the line, even if it flew through in one frame
- The moves of the players are calculated in code, without downloaded animations

## The district, rendered from the game’s map

<table>
<tr>
<td width="50%" valign="top"><img src="screens/pitch.jpg" alt="Street Football, the first pitch"><br><sub>Street Football, the first pitch</sub></td>
<td width="50%" valign="top"><img src="screens/district.jpg" alt="The whole street with six pitches"><br><sub>The whole street with six pitches</sub></td>
</tr>
</table>
