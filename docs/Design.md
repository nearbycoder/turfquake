# How Turfquake came together

The game is built around a pair of decisions. Before the snap, choose where to attack. At the whistle, choose who to hit. The second decision can earn a boost on the next down, even for a defense that just gave up a touchdown.

## On the field

![Two teams line up in The Furnace](../Site/art/ready.webp)

A [play](../Assets/Scripts/Core/Playbook.cs) owns a list of waypoints in yards. The play card, the field diagram and the bot running that route all read the same list. The receiver who started on the left keeps the cyan marker when he crosses the field. The labels inside the markers change to match the quarterback's device.

[Match](../Assets/Scripts/Core/Match.cs) records the outcome once, as live play ends. It then runs 180 more simulation ticks. The [contact code](../Assets/Scripts/Core/Contact.cs) still moves the athletes and awards charge, while the football, game clock and next down stay locked. Holding Turbo at full charge triggers Overdrive during live play. Bots can spend charge on a team that's entirely under computer control.

A [replay](../Assets/Scripts/View/ReplayTape.cs) is a short recording of the ball, the camera and 15 joints on each of the 14 athletes. Changing angles or dragging the playhead moves the rendered characters. The match waits until the viewer returns.

## Art and sound

- The original kit and football were built in [Angelo](https://angelo.studio/). Open the [editable scene](../Art/Angelo/Turfquake.blend) to inspect the pads, helmet shell, cage, visor, gloves, laces and other pieces. [athlete.py](../Art/Angelo/athlete.py) builds the scene and writes the joint hierarchy, vertices, material IDs and triangle indices that [Unity reads](../Assets/Scripts/View/Kit.cs).
- [AthleteView](../Assets/Scripts/View/AthleteView.cs) poses each player during a run, release, catch, dive or fall. The clubs share one mesh. Each has its own colors, helmet mark and uniform details. Each club has 24 rating points to divide between speed, power and hands.
- [The marks](../Tools/marks.mjs) are original vector artwork. [The art generator](../Tools/art.mjs) makes the texture atlases and field graphics. The [illustrated cover](../Art/Cover.md) was made with the built-in image generator and stays on the title screen and website. The player portraits, stills and trailer were rendered in Unity.
- [The sound generator](../Tools/sound.mjs) synthesizes the music, crowd, whistle and impacts. The [trailer](../Site/art/turfquake.mp4) uses [scripted inputs](../Assets/Editor/Reel.cs) and the same game sounds, synced to the recorded play events.

## OpenGame reference board

We searched the [OpenGame Game UI Database](https://opengame.io/gui) for football, arcade sports, play calling, team selection, career, controls and instant replay. We opened the individual concept screens below to study how they organize information. The interface, icons and art in this repository were made for Turfquake.

| Design question | OpenGame screens | Turfquake decision |
| --- | --- | --- |
| Where can the score sit without hiding a route? | Sunday Vision Field [gameplay](https://opengame.io/gui?set=sunday-vision-field&screen=gameplay) and [HUD](https://opengame.io/gui?set=sunday-vision-field&screen=hud), The Red Zone Ledger [HUD](https://opengame.io/gui?set=the-red-zone-ledger&screen=hud) | Keep the clock and down together above the action. Give each local player a separate meter along the bottom. |
| How do you read a play in a few seconds? | Sunday Vision Field [playbook](https://opengame.io/gui?set=sunday-vision-field&screen=playbook) | Pair each name with a route diagram, then redraw it directly on the field. |
| How does a group get into a match? | Downtown Takedown Sprint [title](https://opengame.io/gui?set=downtown-takedown-sprint&screen=title-screen), The Blacktop Run [mode hub](https://opengame.io/gui?set=the-blacktop-run&screen=chain-link-blacktop-mode-hub) and [crew select](https://opengame.io/gui?set=the-blacktop-run&screen=crew-select) | Put Quick Play first. Show both uniforms and all four seats before kickoff. |
| What makes the next game worth playing? | Asphalt Court Royal [season](https://opengame.io/gui?set=asphalt-court-royal&screen=season), Copper Gloves Club [training](https://opengame.io/gui?set=copper-gloves-club&screen=training), The Blacktop Run [results](https://opengame.io/gui?set=the-blacktop-run&screen=results) | Put the next rival, rule and objective on the tour screen. Show medals and spendable bolts together after the game. |
| How do you learn a control mid-match? | Railflip Rush [pause](https://opengame.io/gui?set=railflip-rush&screen=kinetic-pause-overlay), Play Action at the Floodlights [controls](https://opengame.io/gui?set=play-action-at-the-floodlights&screen=ai-sliders-and-control-schemes-menu) | Pause above a dimmed field. Open How to Play on the tab for the active device. |
| What will help before the first snap? | Halfcourt Filmroom [loading screen](https://opengame.io/gui?set=halfcourt-filmroom&screen=map-loading) | Show the pass buttons while the game loads and confirm when offline files are ready. |
| Where do you find the hit again? | Blue Line Surge [replay](https://opengame.io/gui?set=blue-line-surge&screen=replay), Pro Pitch 27 [replay studio](https://opengame.io/gui?set=pro-pitch-27&screen=broadcast-instant-replay-studio) | Put a red whistle mark on the timeline. Let the viewer rewind into the same hit at quarter speed. |

See [Build](Build.md) for regenerating the art and captures, and [Play](Play.md) for the full controls.
