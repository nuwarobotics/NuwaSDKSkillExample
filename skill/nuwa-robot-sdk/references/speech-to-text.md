# Speech-to-text

The robot listens, converts what a person says into text, and hands it to your app. This is cloud recognition, so the robot must be online.

## Supported methods

The table below lists all the methods this feature can use. Methods outside the table (including `startSpeech2Text(true)`, `startSpeech2Text(String)`, `startRecognize` and `setListenParameter`, which are visible in the SDK) are out of scope and should not be used.

| Task | Android (`NuwaRobotAPI`) | Unity (`Nuwa`) |
|---|---|---|
| Start listening and convert to text (no wake word needed first) | `startSpeech2Text(false)` | `Nuwa.startSpeech2Text(false)` |
| Notification when done (or failed) | `VoiceEventListener.onSpeech2TextComplete(boolean isError, String result)` | Event `Nuwa.onSpeech2TextComplete` (`Action<bool, string>`) |
| Extract the text from the result | `VoiceResultJsonParser.parseVoiceResult(String json)` | `new Nuwa.NuwaVoiceRecognition(json).result` |
| Stop listening | `stopListen()` | `Nuwa.stopListen()` |

## Android

Prerequisite: `mRobot` has been created as in SKILL.md "Quick start: Android", and `onWikiServiceStart()` has been received.

### Say a sentence and convert it to text

1. Register the voice event listener. An app can have only one voice event listener; registering again replaces the previous one. So if the same app also speaks (see `tts.md`), put `onTTSComplete` and the methods below in the same `VoiceEventCallback`.
   ```java
   mRobot.registerVoiceEventListener(new VoiceEventCallback() {
       @Override
       public void onSpeech2TextComplete(boolean isError, String json) {
           if (isError) {
               // On failure, json is not JSON but an error string, for example "_VOICETIMEOUT_"
               Log.w(TAG, "No text was produced: " + json);
               return;
           }
           String text = VoiceResultJsonParser.parseVoiceResult(json);
           // text is the converted text
       }
   });
   ```
2. Call `startSpeech2Text(false)`. The method returns immediately and does not wait for the person to finish speaking. The parameter `false` means no wake word is needed first.
   ```java
   mRobot.startSpeech2Text(false);
   ```
3. When conversion finishes you receive `onSpeech2TextComplete(false, json)`; on failure you receive `onSpeech2TextComplete(true, error string)`.

### What happens when nobody speaks

If no one starts speaking within about 12 seconds after listening starts, you receive `onSpeech2TextComplete(true, "_VOICETIMEOUT_")`. Playing a recording through a computer speaker is not detected as a human voice. The success flow with a real person speaking is in the next section.

### Result on success

On success you receive `onSpeech2TextComplete(false, json)`, and the text is in the `result` field of `json`. An example actually received by an Android app: `{"result":"你好","x-trace-id":"…","engine":"Google Cloud","type":2,"class":"…GoogleASREngine$2","version":1}` (`你好` = "hello").

- When `VoiceResultJsonParser.parseVoiceResult(json)` cannot extract the text, it returns an empty string and prints an error stack trace in the log.
- When the converted text is an empty string, the older documentation mentioned one possible cause: the robot system's time zone differs from the region it is in.

### Stop

To end listening early (for example when the user taps cancel or leaves the screen):

```java
mRobot.stopListen();
```

- Before leaving a screen that uses voice, we recommend calling it once so the robot does not keep listening.

## Unity

Prerequisite: the scene already has the `NuwaBootstrap` from SKILL.md "Quick start: Unity". The example below starts listening once the service is ready, and logs when conversion finishes (or fails).

```csharp
using UnityEngine;

public class SpeechToTextSample : MonoBehaviour
{
    bool started;

    void OnEnable()  { Nuwa.onSpeech2TextComplete += OnSpeech2TextComplete; }
    void OnDisable() { Nuwa.onSpeech2TextComplete -= OnSpeech2TextComplete; }

    void Update()
    {
        if (NuwaBootstrap.Ready && !started)
        {
            started = true;
            Nuwa.startSpeech2Text(false); // false: no wake word needed first, start listening directly
        }
    }

    // Robot events do not arrive on the Unity main thread; post them back to the main thread first
    void OnSpeech2TextComplete(bool isError, string json)
    {
        NuwaBootstrap.RunOnMainThread(() =>
        {
            if (isError)
            {
                // On failure, json is not JSON but an error string, for example _VOICETIMEOUT_
                Debug.LogWarning("No text was produced: " + json);
                return;
            }
            string text = new Nuwa.NuwaVoiceRecognition(json).result;
            Debug.Log("Heard: " + text);
        });
    }

    // Attach to a button; call it to end listening early
    public void StopListening()
    {
        if (NuwaBootstrap.Ready) Nuwa.stopListen();
    }
}
```

- Unity's `onSpeech2TextComplete` passes the `isError` and the string reported by the robot through unchanged, so the behavior in "What happens when nobody speaks" above is the same in Unity.
- `NuwaVoiceRecognition` reads only the `result` field in the JSON. If JSON parsing fails, it prints an error with `Debug.LogError` and returns an empty result.
- When running in the Unity Editor, this feature **triggers no events at all** and only prints a log (`Nuwa.startSpeech2Text(False);`). To verify it you must install the app on the robot.

## Limitations and known behavior

- **Needs a network connection**: this is cloud recognition.
- **Wait for the service to be ready**: it is recommended to call `startSpeech2Text` only after `onWikiServiceStart()` is received.
- **The recognition language cannot be specified**: `setListenParameter`, which sets the language, is out of scope.
- **Restarting listening**: it is recommended to call `stopListen()` first.
- **Using it together with voice commands**: it is recommended to start the other listening mode only after a result is received or `stopListen()` has been called.
