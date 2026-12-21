[Play now](https://nearbycoder.github.io/turfquake/play/) · [Watch the trailer](https://nearbycoder.github.io/turfquake/art/turfquake.mp4) · [Controls and field manual](https://github.com/nearbycoder/turfquake/blob/v1.0.0/docs/Play.md)

# Turfquake 1.0.0

The whistle blows. You have three seconds left to hit the other team. Land a hit to charge Overdrive for your next play.

- Play seven-on-seven football with eight original clubs. Choose among four pass plays, two running plays, field goals, punts and six defenses.
- Play solo or share one screen with up to three friends. Use two keyboard layouts, a mouse, Xbox-style controllers or touch. Join and leave during play. Bots take every open spot.
- Take a club through the seven-stop Faultline Tour. Earn medals, upgrade the team, unlock chrome helmets and fight for the Quake Bowl. Progress saves on the current device or browser.
- Rewind a play with three camera angles and full, half or quarter speed. Practice gives you unlimited time between snaps.

## Pick a download

| Platform | File | How to start |
| --- | --- | --- |
| Windows x64 | `Turfquake-Windows-x64.zip` | Extract the entire folder and run `Turfquake.exe`. The executable is unsigned. |
| macOS, Apple silicon or Intel | `Turfquake-macOS-Universal.zip` | Extract the ZIP and open Turfquake. The app is ad hoc signed and has no Apple notarization. Gatekeeper may block it. |
| Linux x64 | `Turfquake-Linux-x64.tar.gz` | Extract with `tar -xzf Turfquake-Linux-x64.tar.gz`, then run `./Turfquake/Turfquake.x86_64`. |
| Android ARM64, API 26+ | `Turfquake-Android-arm64.apk` | Open the signed APK on a compatible device. Play in landscape. |
| iOS Simulator on Apple silicon | `Turfquake-iOS-Simulator-arm64.zip` | Extract and run `xcrun simctl install booted Turfquake.app` in the extracted folder. |
| iPhone and iPad, ARM64 | `Turfquake-iOS-unsigned.ipa` | **For developers.** This device build requires Apple signing and provisioning before installation. [Play in Safari](https://nearbycoder.github.io/turfquake/play/) for immediate access. |

The web game needs WebGL 2 and an internet connection for the first load. For a Home Screen shortcut on iPhone or iPad, use Safari's Share menu and select Add to Home Screen. Open the shortcut online and wait for “Ready for offline play.” The game stays available offline while your browser retains its cache.

## Verification

Download `SHA256SUMS` with the packages. The Android release certificate has the SHA-256 fingerprint `faf9daa10c40fb12652b1be1b0e93d89e28c3087da1cea314093a99a04fd261f`.

- The simulation completed 500 games, including 17 overtime games, and checked the 180-tick window after every play.
- The extracted desktop builds passed the bundled gameplay check on macOS with Metal, Windows through Wine with Vulkan, and emulated x86-64 Debian with OpenGL.
- The signed APK ran on an Android 16 emulator. The iOS app ran in iPhone Simulator. The physical-device iOS build was compiled and packaged only.
- Chrome and WebKit ran the game with keyboard, simulated Xbox controllers and touch. Four virtual controllers dropped out and a player joined again while the match continued. Physical controllers and phones have yet to be tested.

[Turfquake source and art](https://github.com/nearbycoder/turfquake/tree/v1.0.0) are released under the MIT license. See the [build guide](https://github.com/nearbycoder/turfquake/blob/v1.0.0/docs/Build.md) and [third-party notices](https://github.com/nearbycoder/turfquake/blob/v1.0.0/THIRD_PARTY.md) for Unity, fonts and other tools.
