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

## How the code is organised

| File | What it does |
|---|---|
| `Scripts/VRRoomBuilder.cs` | Builds the whole room, the lights, the player and the pads when the app starts |
| `Scripts/HeadTracker.cs` | Turns the camera with your head (mouse look in the Editor) |
| `Scripts/GazePointer.cs` | The dot in the middle of your view: look to select, wait or press to click |
| `Scripts/TeleportPad.cs`, `CameraRig.cs` | Floor circles and smooth movement |
| `Scripts/Switchable.cs`, `Flicker.cs`, `FireSound.cs` | Lamp and fire switches, flickering firelight, generated fire sound |
| `Scripts/CardboardSession.cs` | Cardboard buttons: QR scan, quit, re-centre |
| `Editor/VRRoomSetup.cs` | The **VR Room** menu: setup, build APK, build and run |
