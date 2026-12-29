# Banana Paradise
(Code and folders still use the working name Branchbound.)

## Meet the Owner
Menu > **Meet the Owner** puts everyone in a shared public room (up to 20). There is a stage, owner throne, photo corner,
golden banana and a queue board with Join/Leave buttons. The owner (Owner panel > Meeting) can welcome, start a photo
countdown, open Q&A, call the next player and end the meeting. The arrival announcement plays when the owner enters
with the Owner tag on and not invisible. For screenshots and video use the headset's or phone's own capture.
The server must be running and reachable for any of the multiplayer parts.

**Mods** (given by the owner in Give Tags) can mute, kick, freeze, respawn and ban for up to 1 day, only in their own
room, never against the owner or other mods.

Arm-powered monkey movement for Meta Quest and Android phones. All art is generated from code.

**Status:** the server is tested. The Unity C# has never been compiled or run, so expect to fix some
errors on first open and to tune movement by feel.

## Open and run
1. Install Unity 6 (6000.0.66f2 or newer, 6.1+ recommended) with **Android Build Support**.
2. Unity Hub > Add > this folder. Enable the new Input System if asked, and check Project Settings > Player >
   Active Input Handling is **Input System Package (New)**.
3. Menu **Branchbound > 1. Set Up Project**, then press **Play**.
   Mouse: hold left/right button and drag = that arm. Space = grab. A/D = turn. Arrows = look. Tab = menu.

## Quest
1. Project Settings > XR Plug-in Management > Android tab: tick **OpenXR**.
2. Under OpenXR (Android): add **Oculus Touch Controller Profile**, enable **Meta Quest Support**, and fix anything Project Validation flags.
3. Turn on developer mode on the headset, connect USB, run **Branchbound > 2. Build Quest APK**, then
   `adb install -r Builds/Branchbound-Quest.apk`.
4. For PC VR testing with Link, also tick OpenXR on the desktop tab.

## Android phone
**Branchbound > 3. Build Android Phone APK** (switches the XR loader off). Build Quest again to switch it back on.
iOS is not set up.

## Multiplayer
Needs Node 18+ on a computer everyone can reach:

    cd Server
    node server.js        # TCP 7777
    node --test           # server tests

In game: Menu > Multiplayer > Server IP, type that computer's address. On one Wi-Fi network use its LAN address;
for internet play run it on a cloud VM (or forward TCP 7777).

The server has no accounts, encryption or moderation: fine among friends, not ready for a public launch.
Coins and unlocks are stored on the device and could be edited by a determined player.

## Owner mode
The first time you run `node server.js`, it creates a 10 digit owner code, prints it and saves it in
`Server/owner-code.txt`. Anyone with that code or file has owner powers, so keep both private.
Only you can give the Creator and Tester tags (Owner > Give Tags); they are saved in `Server/tags.json`.
The Owner tag cannot be given away.
Delete the file and restart to get a new code (or set the `OWNER_KEY` environment variable).

In game: Menu > Owner, type the code. You get fly, noclip, speed, long arms, the owner room both hammers, invisible and ghost mods, Owner and Creator tags (Mods & Tags page) and,
in the owner room, Unlock All Cosmetics.
The hammers work on players in your room. Bans last 3 days, are saved in `Server/bans.json`, and match the
device or IP address, so they can also block others on the same network and a determined player can get around them.
The code is sent unencrypted.

### Commands
Menu > Owner > Commands, or type them into the server terminal (moderation and info commands only need the terminal).
The server rejects them from anyone but the owner. `/help` lists them.

- Players are named by name or `#id` (`/players` shows ids). `/tempban Monkey123 2h` takes m, h or d.
- `/ban` is permanent; the Ban Hammer is still 3 days. `/unban name` removes either.
- `/restart` drops everyone and clears rooms; it does not restart the Node process.
- `/giant` and `/tiny` change looks only. `/timescale` does not change server round timers.
- `/saveconfig` saves your room's map, mode and effects as defaults; `/resetserver` clears them.

## Layout
    Assets/MonkeyGame/Scripts/  Core Input Movement Player Network Voice Modes Maps Economy UI
    Assets/MonkeyGame/Editor/   setup, APK builds, map/prefab baking
    Assets/MonkeyGame/Resources shader
    Server/                     rooms, lobbies, relay, game rules, tests

## First test pass (check in this order)
1. Console has no red errors; you stand on the ground, not sinking or floating.
2. One hand pushes you; two hands down jumps; letting go keeps momentum.
3. Gripping a tree holds and climbs; hands never pass through walls.
4. No jitter in corners or on the Lava and Space platforms.
5. Parkour course on each map is completable (jump distances are untested).
6. Two devices: movement, voice, tag, host leaving.
7. Quest frame rate (OVR Metrics Tool). If it drops, lower shadow distance in GameManager.

Tuning values are at the top of `ArmLocomotion.cs`.

## Not included yet
Sound effects and music, textured or sculpted art, animations beyond arm IK, iOS, accounts.
