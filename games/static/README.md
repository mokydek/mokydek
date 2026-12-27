[← All games](../../README.md) · [Русский](README.ru.md)

# Static

![Static](cover.jpg)

The game’s Russian title is «Помехи». You are Roks, the radio operator of the station “Sever-4”, and the polar night has lasted for 120 days. Every few hours you go on air and read the weather. There are no jump scares: what frightens you is that you can no longer trust your own memory.

<table>
<tr><td><b>Platform</b></td><td>Roblox: computer</td></tr>
<tr><td><b>Players</b></td><td>1</td></tr>
<tr><td><b>Language</b></td><td>Russian</td></tr>
<tr><td><b>Tools</b></td><td>Luau, Rojo, Claude</td></tr>
<tr><td><b>Code</b></td><td>34 scripts, 6,300 lines</td></tr>
<tr><td><b>Status</b></td><td>Prototype, August 2026</td></tr>
</table>

## Gameplay

- On air you put the report together line by line: wind, visibility, sea. Then you wait for the next call
- The power goes out, and you have to find the fuse box in the dark closet
- The lamps die one by one, so every next night is darker than the last
- Things are not where you left them, and the journal opens on the wrong page
- You see everything through Roks’s eyes and never see yourself. This matters later
- Two endings

## Under the hood

- A night is a table: at this second a phrase, at that second the lights flicker. A new scare is one line of text, not new code
- What only seems to happen is shown on the player’s device, and what really changes is changed by the server
- One lamp per room, and it never reaches the far wall. The radio room is lit by a desk lamp alone
- The station is built by code and rebuilt when the plan of the building changes

## Code samples

The full project is in a private repository. These files are taken from it unchanged.

- [`EventDirector.luau`](code/EventDirector.luau): plays the events of a night
- [`Flashlight.luau`](code/Flashlight.luau): the flashlight, the last light you have

## The station, rendered from the game’s code

<table>
<tr>
<td width="50%" valign="top"><img src="screens/living.jpg" alt="The living block"><br><sub>The living block</sub></td>
<td width="50%" valign="top"><img src="screens/corridor.jpg" alt="The corridor"><br><sub>The corridor</sub></td>
</tr>
<tr>
<td width="50%" valign="top"><img src="screens/breaker.jpg" alt="The fuse box in the closet"><br><sub>The fuse box in the closet</sub></td>
<td width="50%"></td>
</tr>
</table>
