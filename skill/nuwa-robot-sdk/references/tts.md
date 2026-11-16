# Speaking (text-to-speech)

Make the robot read a piece of text aloud. Your app is notified when it finishes.

## Supported methods

The table below lists every method this feature supports. Methods not in the table (including `pauseTTS` and `resumeTTS`, which are visible in the SDK) are out of scope and should not be used.

| Task | Android (`NuwaRobotAPI`) | Unity (`Nuwa`) |
|---|---|---|
| Speak text in the robot's current language | `startTTS(String text)` | `Nuwa.startTTS(string tts)` |
| Speak text in a specified language | `startTTS(String text, String locale)` | `Nuwa.startTTS(string tts, string locale)` |
| Stop speaking | `stopTTS()` | `Nuwa.stopTTS()` |
| Finished-speaking notification | `VoiceEventListener.onTTSComplete(boolean isError)` | Event `Nuwa.onTTSComplete` (`Action<bool>`) |

## Android

Prerequisite: `mRobot` was created as in "Quick start: Android" in SKILL.md, and `onWikiServiceStart()` has been received.

### Speak text, then do the next thing when it finishes

1. Register the voice events. `VoiceEventCallback` already implements every method as empty, so override only the one you need.
   - The whole app can have only one voice event listener: calling `registerVoiceEventListener` again replaces the previous one. If you also use command recognition or speech-to-text, put their callbacks in the same `VoiceEventCallback`.
   ```java
   mRobot.registerVoiceEventListener(new VoiceEventCallback() {
       @Override
       public void onTTSComplete(boolean isError) {
           // Finished speaking. isError is always false (false both when speech finishes and when stopTTS stops it), so you cannot use it to detect errors
       }
   });
   ```
2. Call `startTTS`. The method returns immediately and does not wait for the speech to finish.
   ```java
   mRobot.startTTS("你好，很高興認識你"); // "Hello, nice to meet you" (spoken in Chinese)
   ```
3. When speech finishes you receive `onTTSComplete(false)`.

### Specify the language

For the second parameter, use the language constants of `NuwaRobotAPI`, for example `NuwaRobotAPI.ENGLISH` (`"en"`) or `NuwaRobotAPI.CHINESE_TAIWAN` (`"zh_TW"`).

```java
mRobot.startTTS("Nice to meet you", NuwaRobotAPI.ENGLISH);
```

- This form first changes the speaking language to the specified value, then speaks. If the next call does not specify a language, it returns to the original Chinese voice and does not keep using English.
- If the robot does not have the specified language, the app receives no error (`isError` is always false).

### Stop

```java
mRobot.stopTTS();
```

After stopping, you receive `onTTSComplete` with `isError` false, the same as when speech finishes, so you cannot tell finished from stopped.

### Adjust speech rate and pitch

Currently has no effect on NB3 and is not supported. It is not recommended to rely on these two settings.

- On NB3, with `speed` set to 10-300 and `pitch` set to 50-200, the speed and pitch of the same sentence are identical, and so is the time from the start of speech to receiving `onTTSComplete`.

## Unity

Prerequisite: the scene already contains the `NuwaBootstrap` from "Quick start: Unity" in SKILL.md. The `SayHello` below speaks one sentence once the service is ready and prints a log when done. For how long it takes for the service to become ready, see step 5 of "Quick start: Unity" in SKILL.md.

```csharp
using UnityEngine;

public class SayHello : MonoBehaviour
{
    bool spoke;

    void OnEnable()  { Nuwa.onTTSComplete += OnTTSComplete; }
    void OnDisable() { Nuwa.onTTSComplete -= OnTTSComplete; }

    void Update()
    {
        if (NuwaBootstrap.Ready && !spoke)
        {
            spoke = true;
            Nuwa.startTTS("你好，很高興認識你"); // "Hello, nice to meet you" (spoken in Chinese)
        }
    }

    // Robot events are not delivered on the Unity main thread; post back to the main thread before touching Unity objects
    void OnTTSComplete(bool isError)
    {
        NuwaBootstrap.RunOnMainThread(() => Debug.Log("Finished speaking, isError=" + isError));
    }
}
```

- The `locale` of `Nuwa.startTTS(text, locale)` uses the same strings as Android, for example `"en"` and `"zh_TW"`.
- Adjusting speech rate and pitch currently has no effect on NB3 (see "Adjust speech rate and pitch" above), and is not supported in Unity either.
- When `Nuwa.startTTS` is called, it first fires the C# event `Nuwa.onStartTTs`, then sends the text to the robot.
- On the robot, the value Unity's `onTTSComplete` receives is always `false`; as on Android, it cannot be used to detect errors.
- When running in the Unity Editor, no sound plays and only a log is printed; about 3 seconds later `onTTSComplete(true)` fires. This `true` is simulated and does not mean an error; it happens only in the Editor.

## Limitations and known behavior

- **Wait for the service to be ready**: it is recommended to call `startTTS` only after receiving `onWikiServiceStart()`.
- **Calling `startTTS` while speaking**: the new sentence is queued behind the old one and does not replace it. Both sentences are spoken in full, and `onTTSComplete` is received twice (once when the first sentence finishes, once when the second does). To switch to a new sentence immediately, call `stopTTS()` first, then speak.
- **Volume**: follows the robot's system media volume.
