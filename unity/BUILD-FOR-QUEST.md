# Build Banana Tagers for Meta Quest

A native Unity VR game (OpenXR). The scripts pass a compile check; the game has not yet been run.

## You need
- A Windows or Mac computer, a Quest headset and a USB cable.
- Unity 6 (6000.0.66f2 or newer) with **Android Build Support** (include SDK, NDK and OpenJDK).
- The Meta Horizon phone app, to turn on **Developer Mode** for the headset.

## Build
1. Unity Hub > Add > this `unity` folder. Say Yes if asked to enable the new Input System.
2. Menu **Branchbound > 1. Set Up Project** (the menu keeps the old working name).
3. **Edit > Project Settings > XR Plug-in Management**, open the Android tab once, then close it.
4. Menu **Branchbound > 2. Build Quest APK**. It turns on OpenXR, Quest support and Touch controllers.
   Result: `Builds/BananaTagers-Quest.apk`.

## Install
Connect the headset, allow USB debugging inside it, then either drag the APK onto your device in
Meta Quest Developer Hub, or run `adb install -r Builds/BananaTagers-Quest.apk`.
In the headset: App Library > filter **Unknown Sources** > Banana Tagers.

## Multiplayer
On a computer everyone can reach, with Node 18+: `cd Server` then `node server.js`.
In game: menu board > Multiplayer > Server IP. The first run prints your owner code.

## Controls
Push off the ground and walls with your hands. Grip to climb. Right stick turns. Left menu or Y opens the board.
