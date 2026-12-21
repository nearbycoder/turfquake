[![Turfquake](Site/art/share.jpg)](https://nearbycoder.github.io/turfquake/)

# Turfquake

**[Play in your browser](https://nearbycoder.github.io/turfquake/play/) · [Download the game](https://github.com/nearbycoder/turfquake/releases/latest) · [Watch gameplay](https://nearbycoder.github.io/turfquake/art/turfquake.mp4) · [Field manual](docs/Play.md)**

Turfquake is an original, open-source, seven-on-seven arcade football game for one to four local players. Pick a club, call a play and get 20 yards in four downs. The whistle locks in your progress and starts **Aftershock**. You have three more seconds to land big hits and charge your team's Overdrive.

![Crossfire drawn on the field](Site/art/ready.webp)

## First snap

1. Choose **Quick Play** or **Practice**. Pick the home and away clubs and start the match.
2. Try **Crossfire**. Press Space to snap. As the outside receivers cross, use Q, Space or E to throw left, middle or right. You can also click a receiver.
3. Hold Shift to sprint. Press F to spin past a defender or Space to lower your shoulder. Press P for the pause menu and **Instant Replay**.

On an Xbox controller, use the left stick, A to snap, X / A / B to pass, RT to sprint and Y to spin. On a phone, play in landscape. Drag on the left and use the action buttons on the right.

To play offline, open the game once online in a browser that supports offline storage. On iPhone or iPad, add the game to your Home Screen, open it from that shortcut and wait for **Ready for offline play**. Clearing browser data removes the saved game and offline files.

## Bring friends

Two players can share a keyboard. **1** toggles the WASD player and **2** toggles the arrow-key player. On each controller, press **Menu** to join or **View** to leave. Mix controllers, keyboard and touch for up to four people on one device. Change sides in **Players & Sides**. Bots fill open positions, even when everyone drops out.

## Make a run for the Quake Bowl

In Career, pick one of eight clubs and play seven rivals in the **Faultline Tour**. Each stop has its own rules and bonus objective. Win medals, spend bolts on speed, power, hands and turbo, then go back to beat your best results. Friends can join your club mid-season. Progress saves locally on the current device or browser.

| Call your play | Build a career |
| --- | --- |
| ![Offensive plays](Site/art/plays.webp) | ![Career map](Site/art/tour.webp) |

## Build and contribute

Open the project in **Unity 6000.3.29f1**, load [Arcade.unity](Assets/Scenes/Arcade.unity) and press Play. The generated artwork and audio are checked in. The [build guide](docs/Build.md) covers standalone, web, Android, iOS, visual captures and release tests.

- [Football simulation](Assets/Scripts/Core) runs at 60 ticks per second without Unity dependencies.
- [Game flow and controls](Assets/Scripts/Game) handle the four input seats, play calls, touch controls, menus, HUD and instant replay.
- [Renderer](Assets/Scripts/View) poses the articulated athletes. [Shaders](Assets/Resources/Shaders) draw uniforms, stadium lighting, turf and screen art.
- [Angelo source](Art/Angelo) includes the editable scene and the mesh export script. [Art and UI notes](docs/Design.md) cover the original artwork and interface references.
- [Site](Site) contains the static GitHub Pages site and a WebGL host. The compiled player ships on the gh-pages branch.

Run `npm test -- 120` with Mono available to simulate 120 matches and test possession, late hits, controller handoffs and career rewards. Run `npm ci` for the optional asset-generation and browser test tools.

## License

[MIT](LICENSE) covers the original game code, game assets, source artwork and website. See [third-party notices](THIRD_PARTY.md) for the font licenses, Unity runtime and development tools. Turfquake is an independent game with fictional teams.
