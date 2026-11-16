<sub>**English** · [繁體中文](i18n/README.zh-TW.md) · [简体中文](i18n/README.zh-CN.md) · [日本語](i18n/README.ja.md)</sub>

# NUWA Robot Unity Sample

This Unity project builds one Android app. It uses NUWA's Unity package to demonstrate the fixed tests (speaking, waving, LEDs, robot face, head tap, voice command) and camera face tracking. Both features are in the same app, and you switch between them with the tabs at the top.

To run the sample you need Unity 2022.3.62f3 (tick Android Build Support, OpenJDK, and Android SDK & NDK Tools when installing) and an NB3. For how to connect to the robot, see [Connect to the robot (adb)](../skill/nuwa-robot-sdk/SKILL.md#connect-to-the-robot-adb) in the skill.

Voice commands are recognized when spoken in the language of the region the robot is sold in. See "Voice commands" below.

## Main files

| Path | Contents |
|---|---|
| `Assets/Scenes/Samples.unity` | The only startup scene |
| `Assets/Scripts/UnitySampleHub.cs` | Main menu, tabs |
| `Assets/Scripts/RobotEvaluation.cs` | The fixed tests (speech, wave, LED, robot face, head tap, voice command) |
| `Assets/Scripts/CameraTrackingSample.cs`, `FaceTrackingGeometry.cs`, `CameraUIFocus.cs` | Face tracking |
| `Assets/Scripts/SampleLocalization.cs` | Four-language UI text, and the voice command greetings and matching |
| `Assets/Scripts/NuwaBootstrap.cs` | The only SDK initialization in the whole app; it also passes robot events back to Unity's main thread |
| `Assets/Plugins/` | The NUWA Unity package (including the SDK file) |
| `Assets/Editor/` | Build scripts and offline checks |

## Build and install

1. In Unity Hub, use Add to select this `unity/` folder, open it with Unity 2022.3.62f3, and wait for the import and compilation to finish.
2. Choose **NUWA → Build All Samples APK** from the top menu. The offline checks in `Assets/Editor/` run first, and `Builds/nuwa-unity-all-samples.apk` is produced only if all of them pass.
   - Command line:
     ```bash
     <Unity install location>/Unity.app/Contents/MacOS/Unity -batchmode -nographics -quit \
       -projectPath <this unity folder> -buildTarget Android \
       -executeMethod BuildRobot.BuildAll -logFile build.log
     ```
3. Install and launch:
   ```bash
   adb -s <serial> install -r Builds/nuwa-unity-all-samples.apk
   adb -s <serial> shell am start -n com.example.nuwasample.unity/com.u2a.sdk.NuwaUnityPlayerActivity
   ```
   `<serial>` is the first column listed by `adb devices`; over Wi‑Fi it is `<robot IP>:8888`.

Project settings: package name `com.example.nuwasample.unity`, minSdk 28, targetSdk 33, Mono, ARMv7 only. Keep Target API Level at 33: with Automatic it can resolve to API 36, and the SDK then fails when the app starts.

## How to use

1. Open the app and wait until the screen shows "Robot ready".
2. Tabs at the top: "Menu", "Fixed tests", "Face tracking", and "Exit". Switching tabs stops the current feature first.
3. **Fixed tests**: press "Start / restart" to run the items below in order; "ASR only" runs only the voice command; "Stop tests" aborts and hands back the LED and motion control the app took. The screen labels the items T0 to T6:
   - T0: waits for the robot service to be ready.
   - T1: speaks a sentence.
   - T2: waves.
   - T3: turns on red LEDs.
   - T4: shows then hides the robot face (the animated face on the screen).
   - T5: head tap. Tap the head when you see "Please tap the robot's head (30 seconds)."; it waits up to 30 seconds.
   - T6: voice command.

   Each item shows "DONE", "FAIL" or "SKIP". For the LED (T3) and the robot face (T4), "DONE" means the command was sent and a fixed wait finished; it does not mean the effect was checked by eye.
4. **Face tracking**: press "Start tracking"; when a face is present a green box is drawn, with the first face's x, y, width, height and the number of data samples per second; press "Stop" to turn the camera off.
5. Pressing HOME or leaving the app stops the current feature; returning to the app does not restart it automatically.

## Language
The app has no language menu: the UI follows the **robot's system language**. Supported UI languages are Traditional Chinese, Simplified Chinese, Japanese and English; any other system language shows English.

The sentence the robot speaks in T1, "你好，我是凱比" (凱比 is the robot's name, Kebbi), does not change with the UI language.

## Voice commands

The voice command item registers two phrases first, and it is done only if the robot hears one of them. The two phrases are chosen by the **robot's system language**, not the app UI language:

| Robot system language | What to say |
|---|---|
| Traditional Chinese (zh-TW, zh-HK, zh-MO, zh-Hant) | 早安, 你好嗎 |
| Simplified Chinese (other zh) | 早上好, 你好吗 |
| Japanese | おはよう, お元気ですか |
| English and other languages | good morning, how are you |

The screen shows "Robot system language = <tag>. Please say: ...".

The recognized text must equal one of the two phrases (case-insensitive, ignoring punctuation and extra spaces).

The phrases are chosen by the robot's system language.

With the system language set to Traditional Chinese, "早安" is recognized; with English, "good morning" is recognized. After the system language is switched to another region's language (for example Japanese or Simplified Chinese on a robot sold in Taiwan), the robot does not start listening and the app receives no notification.

The item has a total deadline of 20 seconds, which includes preparing the phrase set. On timeout the item is marked SKIP and the screen shows a troubleshooting prompt: check the system language and the separate "Voice language" setting. The app does not repeat automatically; run the item again by hand.

The Unity log records the system language, the registered phrases and the notifications received.

## Camera face tracking

Camera data coordinates are based on 640×480. The box is converted to the screen by proportional scaling, centering, left/right mirroring, and flipping the y axis to Unity UI's direction. The conversion is in `FaceTrackingGeometry.cs`.

There is no camera image preview; only the box and numbers are drawn.

After tracking starts, the camera service's window takes the screen focus, and Unity buttons temporarily stop responding. `CameraUIFocus.cs` puts the focus back while tracking, so "Stop" and the tabs can still be pressed.

A stop command is always sent when stopping, whether or not a face is present at that moment.

The camera turns off after stopping, switching tabs, or pressing HOME.
