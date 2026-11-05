<sub>**English** · [繁體中文](i18n/README.zh-TW.md) · [简体中文](i18n/README.zh-CN.md) · [日本語](i18n/README.ja.md)</sub>

# NUWA Robot Android Sample

This Android app uses the NUWA robot SDK to demonstrate speaking, listening, playing motions, lighting LEDs, responding to touch, moving, voice commands and camera face tracking. After you open the app, choose a scenario first, then press "Start / Rerun".

To run the sample you need Android Studio 2025.3.3 (bundles JDK 21), an NB3, and a USB cable or the same Wi‑Fi network. For how to connect to the robot, see "連上機器人（adb）" (Connect to the robot) in the skill.

Voice commands must be spoken in the language of the region the robot is sold in. See "Voice commands" below.

## Main files

| Path | Contents |
|---|---|
| `app/src/main/java/com/example/nuwahello/ScenarioActivity.java` | The main screen and the five scenarios |
| `CameraTrackingActivity.java`, `FaceTrackingGeometry.java`, `FaceTrackingView.java` in the same folder | Face tracking |
| `VoiceGreetings.java` in the same folder | The four-language greetings for voice commands, and the matching |
| `app/src/main/res/values*/strings.xml` | UI text (English, Traditional Chinese, Simplified Chinese, Japanese) |
| `app/libs/` | The NUWA Android SDK file |

## Build and install

1. Open this `android/` folder in Android Studio. The first time, it generates `local.properties` pointing to your Android SDK.
2. In a terminal, go to this `android/` folder, then build and run the unit tests:
   ```bash
   ./gradlew testDebugUnitTest assembleDebug
   ```
   On the command line, `JAVA_HOME` should point to JDK 21 (macOS: `<Android Studio install location>/Contents/jbr/Contents/Home`).
3. Install and launch:
   ```bash
   adb -s <serial> install -r app/build/outputs/apk/debug/app-debug.apk
   adb -s <serial> shell am start -n com.example.nuwasample.android/com.example.nuwahello.ScenarioActivity
   ```
   `<serial>` is the first column listed by `adb devices`; over Wi‑Fi it is `<robot IP>:8888`.

Project settings: package name `com.example.nuwasample.android`, minSdk 28, targetSdk 33, compileSdk 36.

## How to use

1. Open the app and wait for "Service ready" at the top right (the system service on the robot that handles speech, motion and similar features is connected).
2. Tap a tab at the top to choose a scenario, then press "Start / Rerun". The red "■ Stop" button can abort at any time. Switching tabs or pressing HOME also stops the current scenario.
3. Below, you can choose "Once", "Repeat this item" or "Rotate 3 scenarios", and how many seconds to wait between rounds. Face tracking does not take part in repeating or rotating.

| Scenario | What it does | What a person must do |
|---|---|---|
| Dialogue | Listens to one sentence, converts it to text, and reads it back | Say a sentence after the prompt appears |
| Interactive toy | Tests touches on the head, chest and both hands, followed by a long press on the head; then tests LEDs and motion pause | Touch as prompted, then press "Looks normal" or "Looks wrong" at the end |
| Movement | Unlocks the wheels, moves forward for 1 second, turns for 1 second, then locks again | Unplug USB and the charging cable, put the robot on open floor, and tick the check box; it moves only after that |
| Original fixed flow | Tests, in order: service ready, speech, wave, red LED, robot face, head tap, voice command | Tap the head and say the command when prompted |
| Face tracking | Opens the camera, tracks a face, and draws a box and coordinates | Stand in front of the robot |

For "Interactive toy" and "Movement", a person on site must press "Looks normal" for the result to pass. The program sending a command does not mean the LED really lit or the wheels really moved.

## Language

The top of the screen always has a `Language / 語言 / 语言 / 言語` menu with the options English, 繁體中文, 简体中文 and 日本語.

The first launch follows the robot's system language; once you choose, the app remembers it.

When you change the language, the app restarts: if the SDK is released and created again in the same process, the robot face (the animated face on the robot's screen) service cannot connect.

The sentences the robot speaks follow the **robot's system language**, not the app UI language.

## Voice commands

The last item of "Original fixed flow" is the voice command: the app registers two phrases first and waits until the robot hears one of them.

The two phrases are chosen by the **robot's system language**:

| Robot system language | What to say |
|---|---|
| Traditional Chinese (zh-TW, zh-HK, zh-MO, zh-Hant) | 早安, 你好嗎 |
| Simplified Chinese (other zh) | 早上好, 你好吗 |
| Japanese | おはよう, お元気ですか |
| English and other languages | good morning, how are you |

The screen shows "Robot system language = <tag>. Please say: ...".

The recognized text must equal one of the two phrases (case-insensitive, ignoring punctuation and extra spaces).

Voice commands are recognized when the system language is a language of the region the robot is sold in: "早安" in Traditional Chinese and "good morning" in English on a robot sold in Taiwan, "おはよう" on a robot sold in Japan, and "早上好" on a robot sold in a Simplified Chinese region. If the system language is switched to another region's language (for example Japanese or Simplified Chinese on a robot sold in Taiwan), the robot does not start listening, and the app receives no notification at all, so the item waits for the 20-second timeout.

The log tag `NUWA_SESSION` records the system language, the registered phrases and the notifications received.

## Camera face tracking

After you press "Start tracking", a green box is drawn when a face is present, with the first face's x, y, width, height and the number of data samples per second; with no face, the box is cleared.

The box is an indicative position converted from camera coordinates (640×480) to the screen; there is no camera image preview. The conversion: proportional scaling, centered, mirrored left/right.

Pressing "Stop tracking", going back, or pressing HOME turns the camera off. Returning to the app does not reopen it automatically.

## Log files

Each run writes one JSONL file to `/sdcard/Android/data/com.example.nuwasample.android/files/sessions/` on the robot. It may contain text recognized from speech, so check it before sharing.
