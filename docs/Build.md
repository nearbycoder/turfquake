# Building Turfquake

## Play from source

1. Install Unity **6000.3.29f1** with the modules for your targets. The version is pinned in [ProjectVersion.txt](../ProjectSettings/ProjectVersion.txt). This project uses Unity's built-in render pipeline and the Input System package.
2. Open the repository root in Unity. Allow the editor to finish importing [the packages](../Packages/manifest.json) and assets.
3. Open [Assets/Scenes/Arcade.unity](../Assets/Scenes/Arcade.unity) and press Play. The game constructs the stadium and athletes at runtime.
4. Choose an active build profile and use **Turfquake → Build active target** or close the editor and use the scripts below. The original meshes, textures and sound are checked in. They are enough to build the game.

Run shell commands at the repository root. The release scripts use Bash. On macOS and Linux they look for a Unity Hub installation. To use another location, set `UNITY_EDITOR` to the full path of the Unity executable. Set `TQ_BUILD_DIR` to an absolute path to override `Builds`. Use one Unity editor per working copy at a time.

## Browser

Install the Web Build Support module. Use a recent Node.js LTS release or newer, npm and a WebGL 2 browser. The release was prepared with Node.js 26.

```sh
npm ci
Tools/unity.sh Web
npm run stage
npx playwright install chromium webkit
npm run test:web
npm run test:site
BROWSER=webkit npm run test:web
BROWSER=webkit npm run test:site
```

The staging script copies the four player files to `Site/play/Build` and generates `Site/play/offline.js`. The service worker caches the game and its fonts and art after a successful online load. A new version installs when the complete set of files matches its integrity list. Run staging again after changing the player or shell. The Unity build enables a gzip fallback so it also runs on static hosts without custom compression headers. Serve the contents of `Site` over HTTP or HTTPS with directory indexes enabled. Opening the HTML from disk will prevent the browser from fetching the player. The local tests intercept requests and read the staged files directly.

The web test exercises the Unity game, including a reload to check the career save, audio buffers, simulated controllers, touch, and a full four-player handoff to bots. The site test steps through the gallery, team and input tabs, checks responsive layouts, and plays the trailer. Set `TQ_SHOTS` to change the screenshot folder. On macOS, tests use installed Chrome when available. Override with `CHROME_CHANNEL` if needed.

## Desktop

Use the corresponding Windows, macOS or Linux build modules. The scripts package the complete player directory, including the Unity runtime, game data, licenses and field manual.

```sh
Tools/unity.sh Windows
Tools/package.sh Windows
Tools/unity.sh macOS
Tools/package.sh macOS
Tools/unity.sh Linux
Tools/package.sh Linux
```

The macOS package step uses `codesign` on a Mac. The published 1.0.0 app is ad hoc signed and has no Apple notarization. Gatekeeper may block it. The browser version is available without installing the app. The Windows build uses Direct3D 11 by default and also supports Vulkan and Direct3D 12.

Each desktop player includes an opt-in self-test. Extract the archive first. From the folder containing the player, run the command for your OS.

```sh
./Turfquake.app/Contents/MacOS/Turfquake -batchmode -tq-verify -logFile check.log
./Turfquake.x86_64 -batchmode -tq-verify -logFile check.log
./Turfquake.exe -batchmode -tq-verify -logFile check.log
```

The test requires a graphics device. Look for `TURFQUAKE CHECK PASSED` and exit code 0. It loads the art, starts a game, passes, checks the whistle and drop-in seats, rewinds a replay, then visits career upgrades. It leaves saved careers and options untouched.

## Android

Install Android Build Support with the SDK, NDK and OpenJDK. The target is ARM64 with minimum API level 26. `Tools/unity.sh Android` creates a locally testable APK in `Builds/Android`. For a release, sign a separate copy using your own keystore outside the project. Provide `apksigner` on PATH or set `APKSIGNER` to the executable in Android SDK Build Tools.

```sh
Tools/unity.sh Android
export TQ_KEYSTORE="$HOME/private/my-release.p12"
export TQ_STORE_PASS_FILE="$HOME/private/store-password"
export TQ_KEY_ALIAS=turfquake
Tools/package.sh Android
adb install -r Builds/Release/Turfquake-Android-arm64.apk
```

Use `TQ_KEY_PASS_FILE` if the key has a separate password. Keep the key and password files private, with secure backups for updates. Forks should use their own application ID and key. The original release certificate's public SHA-256 fingerprint is in the [release notes](Release-1.0.0.md).

## iPhone and iPad

Use macOS, Xcode, Unity iOS Build Support and an installed iOS SDK. Make separate Unity exports for the simulator and physical devices. The script sets the simulator architecture to Apple silicon.

```sh
Tools/unity.sh Simulator
Tools/xcode.sh Simulator
Tools/package.sh Simulator
Tools/unity.sh iOS
Tools/xcode.sh iOS
Tools/package.sh iOS
```

The two Xcode builds above disable code signing. The simulator ZIP contains a simulator app. To run it, extract the ZIP and pick a booted iPhone Simulator.

```sh
xcrun simctl install booted Turfquake.app
xcrun simctl launch booted io.github.nearbycoder.turfquake
```

To run the touch smoke test on a dedicated iPhone simulator, install XcodeGen and pass the simulator's UDID to `Tools/test-ios.sh`. An optional second argument selects a previously extracted simulator app. The test expects a landscape iPhone with a home indicator and takes nine screenshots. Review the captures for a pass attempt, Aftershock, pause, and the end-zone replay at half speed. The pass result depends on defensive coverage.

The device IPA is an **unsigned build artifact**. It cannot be installed directly on a phone. For a native install, open `Builds/iOS/Unity-iPhone.xcodeproj` in Xcode. Select your signing team, configure a bundle ID and provisioning for your device, then use Xcode to build and run. The export targets iOS 15 or later. You can also [play in Safari](https://nearbycoder.github.io/turfquake/play/) in landscape.

## Game tests

With Mono's `mcs` and `mono` on PATH, or with the pinned Unity version in the default macOS Hub directory, run the simulation without launching Unity.

```sh
npm test -- 500
```

[The tests](../Tests) exercise ownership changes, sideline and end-zone rulings, scoring, kick accuracy, contact timing, Overdrive, all eight tour routes, medals, and randomized full games. They check the ball spot, score, boundaries, down count and the exact 180-tick window. A seed determines the plays. Use the same match count for comparisons.

To exercise native controller handling, close the Unity project and run `Tools/unity.sh TestControllers`. Unity creates four virtual XInput devices. The test joins four seats, chooses plays, switches defenders, runs, passes, disconnects and replaces a controller, hands the match to the bots and rejoins. This complements the browser bridge test. Check physical devices separately.

## Rebuild media

Only run these commands when regenerating outputs. The Angelo script replaces the editable scene as well as both Unity mesh files. Save manual scene changes separately first. Set `ANGELO` to the application executable. The release used Angelo 3.2.0.

```sh
npm ci
"$ANGELO" --background --factory-startup --python-exit-code 1 --python Art/Angelo/athlete.py
npm run art
npm run fonts
npm run sound
Tools/capture.sh stills
Tools/capture.sh trailer
```

The last two steps require a graphics device and a closed Unity project. The trailer also requires ffmpeg with H.264 and AAC support. Stills, portraits and the team list are generated from the game. The trailer renders 563 frames, mixes the events and music, and writes `Site/art/turfquake.mp4`. Review [the captions](../Site/art/trailer.vtt) if you change the timing.

## Publish a release

1. Update version and build numbers in [Ship.cs](../Assets/Editor/Ship.cs), the [web player](../Site/play/player.js), the [download links](../Site/index.html) and the npm files. Build and test the targets.
2. Run `Tools/package.sh checksums` once all six archives are in `Builds/Release`. Verify the published files with `shasum -a 256 --check SHA256SUMS` in the download directory.
3. Commit the source, create a release at the corresponding tag and upload the six artifacts and `SHA256SUMS`. Keep the signing files and generated Unity projects out of Git.
4. Stage and test the web build. Run `Tools/pages.sh origin` to publish the committed site, license and staged web player to `gh-pages`. The script uses a temporary index and a normal push. Select the root of that branch as the GitHub Pages source.
5. Run the tests against the deployed URL. Live site tests also check all six download links.

```sh
npm run test:site -- https://nearbycoder.github.io/turfquake/
npm run test:web -- https://nearbycoder.github.io/turfquake/
npm run test:offline -- https://nearbycoder.github.io/turfquake/
npm run test:career -- https://nearbycoder.github.io/turfquake/
```

The offline test loads a new tab with networking disabled and plays the first snap. The career test runs a full match in real time and can take several minutes. It uses a fresh browser profile, controls the first snap and throw with the mouse, then drops the last player. After the bots finish, it enters replay, spends the team's earnings and checks that the first speed upgrade is still gold after a reload.
