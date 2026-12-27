[← All games](../../README.md) · [Русский](README.ru.md)

# Wrong Floor, Sir

<a href="https://mokydek.github.io/mokydek/wrong-floor-sir/"><img src="../../assets/play-browser.en.svg" alt="Play in browser" height="44"></a>

![Wrong Floor, Sir](cover.jpg)

You are the lift boy of an old hotel. The doors open, and you have a few seconds to notice whether something is wrong with the hall or the guest. If all is well, wave them in. If not, shut the gate.

<table>
<tr><td><b>Engine</b></td><td>Unity 6</td></tr>
<tr><td><b>Platform</b></td><td>Web browser, computer and phone</td></tr>
<tr><td><b>Players</b></td><td>1</td></tr>
<tr><td><b>Controls</b></td><td>Mouse and keyboard, or touch</td></tr>
<tr><td><b>Languages</b></td><td>English, Russian</td></tr>
<tr><td><b>Tools</b></td><td>C#, Blender, Claude</td></tr>
<tr><td><b>Version</b></td><td>1.0.0, December 2026</td></tr>
</table>

## Gameplay

- 7 nights with 7 to 12 calls each; the time to look shrinks from 7.8 to 5.2 seconds
- 46 wrong things to discover, collected in the Black Book
- The round mirror shows who is really standing behind you: such guests go to the basement
- The hotel has no 13th floor, yet sometimes the call comes from there
- Candles are your lives; tips buy a faster motor, brighter lamps and other upgrades in the workshop
- Endless Overtime opens after the third night, and scares can be softened in the settings

## Under the hood

- The 3D hotel is drawn into a small picture and enlarged without smoothing, which gives the pixel look
- The mirror is a second camera that sees its own layer, so the reflection can differ from the guest in front of you
- The night generator mixes normal and wrong calls: never more than three of a kind in a row, things you have not met yet come first, and subtle ones are limited

## Code samples

All the code is in a private repository. These files are taken from it unchanged.

- [`Nights.cs`](code/Nights.cs): decides who rings when
- [`World.cs`](code/World.cs): the lift, the two cameras and the light

## Screenshots

<table>
<tr>
<td width="50%" valign="top"><img src="screens/guest.jpg" alt="A guest is waiting in the hall"><br><sub>A guest is waiting in the hall</sub></td>
<td width="50%" valign="top"><img src="screens/eye.jpg" alt="This hall is looking back"><br><sub>This hall is looking back</sub></td>
</tr>
<tr>
<td width="50%" valign="top"><img src="screens/upside.jpg" alt="The hall is upside down: shut the gate"><br><sub>The hall is upside down: shut the gate</sub></td>
<td width="50%" valign="top"><img src="screens/mirror.jpg" alt="The mirror knows who is behind you"><br><sub>The mirror knows who is behind you</sub></td>
</tr>
<tr>
<td width="50%" valign="top"><img src="screens/scare.jpg" alt="The price of a mistake"><br><sub>The price of a mistake</sub></td>
<td width="50%" valign="top"><img src="screens/shop.jpg" alt="The workshop"><br><sub>The workshop</sub></td>
</tr>
</table>
