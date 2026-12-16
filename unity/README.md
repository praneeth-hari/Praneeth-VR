# Cozy VR Room – native Android VR app (Unity + Google Cardboard)

A real installable VR app (APK) for your phone and a Cardboard-style headset:

- Stereo VR with head tracking, through the Google Cardboard XR Plugin
- A cozy room built in code: real-time lighting and soft shadows through the window
- A **fireplace with a flickering light and crackling 3D sound** that gets louder as you walk closer
- **Look at the glowing floor circles** to walk there. **Look at the lamp or the fire** to switch them on or off
- Headset button (or a screen tap) clicks straight away. **Hold the button** to re-centre the view
- In the Unity Editor you can test without a phone: **hold the right mouse button** to look around, left-click to click

You only copy one folder, `Assets/VRRoom`. A menu inside Unity does the rest of the setup.

---

## What you need (one time, on your Windows PC)

1. **Unity Hub**: download it from unity.com/download, install it and sign in (a free Personal licence is fine).
2. **Unity 6 (LTS)**: Unity Hub → **Installs → Install Editor** → choose the newest **Unity 6** LTS version.
   On the "Add modules" screen tick **Android Build Support**, and under it **OpenJDK** and **Android SDK & NDK Tools**.
   This is about 10 GB of downloads.
3. **Git for Windows**: from git-scm.com. Keep the default options. Unity needs it to download the Cardboard plugin.
   **Restart Unity Hub after installing Git.**

## Make the project

1. Unity Hub → **Projects → New project** → choose the template **"3D (Built-In Render Pipeline)"**
   (not "Universal 3D"). Name it `CozyVRRoom` → **Create project**.
2. Get this repository on your PC: on GitHub open **Code → Download ZIP** and unzip it.
3. Copy the folder `unity/Assets/VRRoom` from the ZIP into your Unity project's `Assets` folder
   (in Unity: right-click **Assets → Show in Explorer**, then paste it there).
4. Back in Unity, wait for it to finish loading. In the top menu bar choose **VR Room → 1. Set up project for Android VR**.
   - The first time, it downloads the Google Cardboard plugin. If Unity asks to **enable the new Input System and restart**, click **Yes**.
   - Then run **VR Room → 1. Set up project for Android VR** **again**. It switches to Android, sets all build settings,
     adds the Cardboard libraries and creates the scene `Assets/Scenes/CozyRoom.unity`.
5. One checkbox you tick yourself: **Edit → Project Settings → XR Plug-in Management** → open the **Android tab** (robot icon) →
   tick **Cardboard XR Plugin**.

**Try it in Unity:** press ▶ **Play**. Hold the right mouse button and move the mouse to look around, and left-click to click.

## Put it on your phone

**Option A, build the APK and copy it**
1. **VR Room → 2. Build APK**. The first build takes 5–15 minutes. When it's done, a window opens with `Builds/CozyVRRoom.apk`.
2. Send the APK to your phone (Google Drive, a USB cable or Telegram) and open it there.
   Allow **"Install unknown apps"** for the app you opened it from, then install.

**Option B, straight to the phone with a USB cable**
1. On the phone: **Settings → About phone → tap "Software version" 7 times** to turn on Developer options.
   Then **Settings → System → Developer options → USB debugging: on**.
2. Plug the phone into the PC and allow the "USB debugging" prompt on the phone.
3. **VR Room → 3. Build and run on phone (USB)**.

## First start on the phone

- The app asks you to **scan the QR code on your VR headset**. That code tells the app the headset's lens shape.
  - If your headset has a QR code (often on the box or inside the lid), scan it.
  - If it has none, tap **Skip**. You can search the web for "<your headset name> cardboard QR code" later. The gear icon re-opens the scanner.
- Put the phone in the headset. Look at the orange circles to move, and at the lamp or the fireplace to switch them.
- **Hold the headset button** to re-centre the view. The **X** at the top quits.

## If something goes wrong

| Problem | Fix |
|---|---|
| The **VR Room** menu doesn't appear | Check that the folder is at `Assets/VRRoom`. Open **Window → General → Console** and look for red errors |
| "Could not install the Cardboard plugin" | Install Git, **restart Unity Hub and Unity**, and run setup again |
| Pink objects | You made a "Universal 3D" project. Make a new **"3D (Built-In Render Pipeline)"** project |
| "Could not switch to Android" | Unity Hub → Installs → ⚙ → **Add modules** → Android Build Support (+ OpenJDK, SDK & NDK) |
| The app shows one flat picture, not two | Tick **Cardboard XR Plugin** in XR Plug-in Management (Android tab) and build again |
| The build fails | Copy the **first red error** from the Console and send it to Claude |

## Version 2: real walking, 3D hands and a living room

Version 2 uses the phone's **back camera** (Google ARCore) instead of the Cardboard plugin:

- **Real walking**: walk around your real 2 × 2 m space and you move in the room. It uses your real floor height, so crouching and sitting work too
- **Safety grid**: blue grid walls appear when you get near the edge of your free space. If you step outside it, you see your **real room through the camera**
- **Realistic 3D hands**: hold your hands in front of the headset and they appear in VR, with fingers, knuckles and nails
- **Hand actions**: touch the lamp, the fire or the **light switch by the door**. **Push the door** open to the hallway. **Pinch the window handle and pull up** to open the window (the curtains move and you hear outside). **Pinch to pick things up** (pillows, mug, book, ball, toy blocks) and let go while moving to **throw** them
- **Hand menu**: turn your **left palm towards your face** and press the buttons with your right index finger. It has radio, next song, rain, day/evening/night, sit on sofa, re-centre, grid, real room view, lens shape and reset objects. Without hands: **double-tap** the headset button
- **Radio** on the side table, with 3 songs made in code. Add your own MP3s: connect the phone to the PC and copy them to `Android/data/com.praneeth.cozyvrroom/files/Music`
- **Rain** with thunder, and **day, evening and night** with a sunset, moon and stars, birds by day and crickets at night
- **A pet cat**: she wanders around, comes to say hello, naps on the sofa, swishes her tail to the music and **purrs when you stroke her** with your real hand
- **Footsteps** on the wooden floor (softer on the rug)
- **Real sitting**: sit on a real chair or sofa, open the menu and choose **Sit on sofa**, and the virtual sofa lines up under you

### Update your project (one time)

1. Download the newest ZIP from GitHub (**Code → Download ZIP**) and unzip it.
2. Close Unity. Copy these into your project's `Assets` folder, and say **Replace** when Windows asks:
   - everything inside `unity/Assets/VRRoom/Scripts`, into the folder where your scripts are now (for example `Assets/Scripts`)
   - everything inside `unity/Assets/VRRoom/Editor`, into the folder where `VRRoomSetup.cs` is now (for example `Assets/Editor`)
   - the folder `unity/Assets/VRRoom/Shaders`, into `Assets` (so you get `Assets/Shaders`)
   - the file `unity/Assets/Plugins/Android/HandBridge.java`, into `Assets/Plugins/Android` (next to `mainTemplate.gradle`)
3. Open the project in Unity and run **VR Room → 4. Add real walking + hands (ARCore)**.
   The first time, it installs ARCore support and Unity reloads. **Run it again.** The second time it:
   - switches XR Plug-in Management (Android) from Cardboard to **ARCore**
   - adds the MediaPipe hand-tracking library to Gradle
   - downloads the hand model (8 MB) into `Assets/StreamingAssets`
   - makes the lens and see-through materials
4. **VR Room → 2. Build APK** and install it on the phone like before.

**Try it in Unity first:** press ▶ Play. Hold the right mouse button to look around, **W A S D** to walk and **M** for the menu.
**R** switches rain, **N** changes the time of day and **P** switches the radio.

### Using it

1. Open the headset's **sliding camera cover**. The camera needs to see your room.
2. Stand in the **middle of your free space**, put the headset on and **look around slowly** until it says *Ready!*
3. Walk around. To go further than your real space, look at a glowing floor circle (it jumps you there, and your free space moves with you).
4. If the picture looks bent or doubled, open the menu and press **Lens** until the room looks straight.
5. If your hands are on the wrong side, press **Hands** in the menu to swap them.

| Problem | Fix |
|---|---|
| It keeps saying "Look around slowly" | Open the camera cover, turn on a light and look at a part of the room with things in it (not a blank wall) |
| The view drifts or jumps | Same as above: ARCore needs light and detail. Fast head turns are fine; it fixes itself in a moment |
| No hands | Hands need light too. Hold them about 30–60 cm in front of the headset. Check that `HandBridge.java` and the hand model were found by setup step 4 |
| Build error about "Duplicate class" | Send Claude the first red error from the Console |
| The room is too high or too low | Stand up straight and look at the floor for a few seconds: it measures your real floor |

## Realistic room (optional)

The room is made of simple shapes until you run **VR Room → 5. Make the room realistic**:

1. The first time it installs Unity's **glTFast** package (it opens the furniture files). Unity reloads; run 5 again.
2. It downloads free CC0 furniture and textures from [polyhaven.com](https://polyhaven.com) (about 30 MB) into
   `Assets/VRRoom/Resources/Realistic`: a leather sofa, armchair, coffee and side tables, a cube shelf with books,
   three plants, a painting, a mantel clock, a vase and a wall clock, plus a parquet floor, plaster walls, a brick
   chimney and a soft checked rug.
3. Press Play to look around, then **VR Room → 2. Build APK**.

If a file is missing, the room uses the simple shape in its place, so nothing breaks.

## How the code is organised

| File | What it does |
|---|---|
| `Scripts/VRRoomBuilder.cs` | Builds the whole room, the lights, the player and the pads when the app starts |
| `Scripts/HeadTracker.cs` | Turns the camera with your head (mouse look in the Editor) |
| `Scripts/GazePointer.cs` | The dot in the middle of your view: look to select, wait or press to click |
| `Scripts/TeleportPad.cs`, `CameraRig.cs` | Floor circles and smooth movement |
| `Scripts/Switchable.cs`, `Flicker.cs`, `FireSound.cs` | Lamp and fire switches, flickering firelight, generated fire sound |
| `Scripts/CardboardSession.cs` | Cardboard buttons: QR scan, quit, re-centre (version 1) |
| `Scripts/ArSystem.cs` | Starts ARCore, finds your real floor, gives camera pictures to the hands and the real-room view |
| `Scripts/TrackedHead.cs` | Head tracking: ARCore position plus fast gyroscope turning |
| `Scripts/StereoRenderer.cs` | The two eye pictures with lens correction (Lens button in the menu) |
| `Scripts/PlaySpace.cs` | Real walking, safety grid, teleporting, sitting on the sofa, real-room view |
| `Scripts/HandTracking.cs`, `Plugins/Android/HandBridge.java` | Finds your hands in the camera picture (Google MediaPipe) and places them in 3D |
| `Scripts/HandVisual.cs`, `HandInteractor.cs` | The 3D hands, and touching, pinching, throwing and petting |
| `Scripts/HandMenu.cs`, `MenuButton.cs` | The menu on your left hand |
| `Scripts/Grabbable.cs`, `DoorSwing.cs`, `WindowOpener.cs`, `LightSwitch.cs` | Things your hands use |
| `Scripts/Radio.cs`, `RadioButton.cs`, `Weather.cs`, `Cat.cs`, `Footsteps.cs` | Radio, rain and day/night, the cat, footsteps |
| `Scripts/ProceduralAudio.cs` | Every sound and song, made in code |
| `Shaders/` | Lens correction and see-through materials |
| `Editor/VRRoomSetup.cs` | The **VR Room** menu: setup, build APK, build and run |
