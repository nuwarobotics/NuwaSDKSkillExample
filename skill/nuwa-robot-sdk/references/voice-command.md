# Command recognition (voice commands)

First give the robot a set of phrases (for example "turn on the light", "turn off the light", "dance"). When the robot hears one of them, it reports which one it heard. This document calls the set a "phrase set"; the SDK calls it a "grammar". When what the robot hears is not in the phrase set, it reports the text transcribed by the cloud instead. These example phrases are in English, so set the robot's system language to English (`en-US`) and check its Conversation Language setting. For other languages, see "Phrase rules".

## Supported methods

The table below lists all the methods this feature can use. Methods outside the table (including other grammar-related methods visible in the SDK and the Unity package) are out of scope and should not be used.

| Task | Android (`NuwaRobotAPI`) | Unity (`Nuwa`) |
|---|---|---|
| Create a phrase set (name plus a set of phrases) | `new SimpleGrammarData(String grammar)`, `addSlot(String... cmds)`, `updateBody()`, then `createGrammar(String grammar_id, String grammar_string)` | `Nuwa.prepareGrammarToRobot(string name, string[] values)` |
| Notification that the phrase set is ready | `VoiceEventListener.onGrammarState(boolean isError, String info)` | Event `Nuwa.onGrammarState` (`Action<bool, string>`) |
| Start listening | `startMixUnderstand()` | `Nuwa.startMixUnderstand()` |
| Notification of the result | `VoiceEventListener.onMixUnderstandComplete(boolean isError, ResultType type, String json)` | Three events: `Nuwa.onLocalCommandComplete` (`Action<string>`), `Nuwa.onMixUnderstandComplete` (`Action<bool, ResultType, string>`), `Nuwa.onLocalCommandException` (`Action<ResultType, string>`); see the Unity section below for what each does |
| Extract the heard phrase from the result | `VoiceResultJsonParser.parseVoiceResult(String json)` | `new Nuwa.NuwaVoiceRecognition(json).result` |
| Stop listening | `stopListen()` | `Nuwa.stopListen()` |

## Android

Prerequisite: `mRobot` has been created as in SKILL.md "Quick start: Android", and `onWikiServiceStart()` has been received.

### Hear a command, then do the next thing

1. Register the voice event listener. An app can have only one voice event listener; registering again replaces the previous one. So if the same app also speaks (see `tts.md`), put `onTTSComplete` and the methods below in the same `VoiceEventCallback`.
   ```java
   mRobot.registerVoiceEventListener(new VoiceEventCallback() {
       @Override
       public void onGrammarState(boolean isError, String info) {
           if (isError) {
               Log.e(TAG, "Phrase set creation failed: " + info);
               return;
           }
           // The phrase set is ready, so listening can start. Post to the main thread before calling
           mMainHandler.post(() -> mRobot.startMixUnderstand());
       }

       @Override
       public void onMixUnderstandComplete(boolean isError, VoiceEventListener.ResultType type, String json) {
           if (isError) {
               Log.w(TAG, "Nothing recognized: " + json);
               return;
           }
           String heard = VoiceResultJsonParser.parseVoiceResult(json);
           if (type == VoiceEventListener.ResultType.LOCAL_COMMAND) {
               // heard is one phrase from the phrase set, for example "turn on the light"
           } else if (type == VoiceEventListener.ResultType.UNDERSTAND) {
               // What was heard is not in the phrase set; heard is the text transcribed by the cloud
           }
       }
   });
   ```
   Here `mMainHandler` is `new Handler(Looper.getMainLooper())`.
2. Create the phrase set: call it inside `onWikiServiceStart()` (once the service is ready). The method returns immediately; the result arrives in `onGrammarState` from step 1.
   ```java
   SimpleGrammarData data = new SimpleGrammarData("demo");   // The name may only use lowercase English letters
   data.addSlot("turn on the light", "turn off the light", "dance"); // can be called multiple times, any number of phrases each time
   data.updateBody();
   mRobot.createGrammar(data.grammar, data.body);
   ```
3. After `onGrammarState(false, "ok")` arrives, the code from step 1 calls `startMixUnderstand()`. The result comes from `onMixUnderstandComplete(false, type, json)`; use `type` to tell them apart: `ResultType.LOCAL_COMMAND` is a phrase from the phrase set, and `ResultType.UNDERSTAND` is text transcribed by the cloud.

`json` has many fields; you only need `result` (the phrase heard or the transcribed text). Get it with `VoiceResultJsonParser.parseVoiceResult(json)`. When it cannot be extracted, this method returns an empty string.

### Stop

```java
mRobot.stopListen();
```

Per the SDK comments, `stopListen()` stops the current listening, covering both `startMixUnderstand` and `startSpeech2Text`.

- When leaving a screen or the app that uses voice, we recommend calling it once first so the robot does not keep listening.
- Before switching to another listening mode (for example from voice commands to speech-to-text), we recommend calling it once first. Run only one listening mode at a time.

## Phrase rules

These are the rules for the phrase set name and for each phrase. The method names are the Android ones; Unity's `Nuwa.prepareGrammarToRobot` does the same thing internally.

- **Name**: lowercase English letters only; no digits, underscores or spaces.
- **Each phrase**: must not contain these characters: `!` `<` `>` `|` `[` `]` `:` `(` `)` `/` `*` `;`, nor newlines or tabs. A phrase containing any of them is skipped, with only one error line in the Android log (tag `GrammarData`) and no exception thrown. When all phrases are skipped, `addSlot` returns `false`. Empty strings and `null` are skipped the same way.
- **Include at least one valid phrase**, otherwise `updateBody()` returns `false` and `data.body` is empty.
- **Which language to use**: write the phrases in the language of the region where the robot is sold, or in English (`en-US`) where the robot offers it, and set the system language to that language.
  - Robots sold in Taiwan: with the system language set to Traditional Chinese (`zh-TW`), "早安" ("good morning") is recognized; with English (`en-US`), "good morning" is recognized.
  - Robots sold in Japan: with the system language set to Japanese (`ja-JP`), "おはよう" ("good morning") is recognized.
  - Robots sold in Simplified Chinese regions: with the system language set to Simplified Chinese (`zh-CN`), "早上好" ("good morning") is recognized.
  - When the system language is changed to the language of another region (for example, a robot sold in Taiwan set to Japanese or Simplified Chinese), the robot does not start listening and the app receives no notification, only a timeout. The app should therefore set its own timeout instead of waiting for a notification indefinitely.
  - The robot's Settings also has a separate "Conversation Language" setting under "Languages and Sound", next to the display language. The options for that setting depend on the sales region; for example, robots sold in Taiwan offer `en-US`, `zh-TW`, `nan-TW` and `hak-TW`. When troubleshooting, check both the display language and the conversation language.
  - We recommend reading the system language once when the app starts (a standard Android feature, not a NUWA SDK method). Read it independently of any app-specific language setting: in Java use `Resources.getSystem().getConfiguration().getLocales().get(0)`, because `java.util.Locale.getDefault()` may return the app's language instead once the app sets its own language. When troubleshooting, you can ask the user to restore a system language that previously worked on the robot; this guide does not cover changing the system language from an app. Still set your own timeout, because the user may ignore the message.
- **Creating a set again under the same name overwrites it**: the old phrases are removed. To change the phrases, just recreate the set under the same name.

## Unity

Prerequisite: the scene already has the `NuwaBootstrap` from SKILL.md "Quick start: Unity". What Unity's `Nuwa.prepareGrammarToRobot(name, values)` does internally equals the Android steps above: add phrases with `SimpleGrammarData`, `updateBody()`, `createGrammar`.

When running in the Unity Editor, this feature **triggers no events at all** and only prints a log (for example `Nuwa.startMixUnderstand();`). So the example below stops after creating the phrase set in the Editor: the Editor never sends `onGrammarState`, so verify the rest of the flow on the robot.

The example below creates the phrase set once the service is ready, starts listening after it is created, and logs what it hears.

```csharp
using UnityEngine;

public class VoiceCommandSample : MonoBehaviour
{
    // The phrases the robot should understand. Each phrase must not contain ! < > | [ ] : ( ) / * ;
    static readonly string[] Phrases = { "turn on the light", "turn off the light", "dance" };

    bool prepared;

    void OnEnable()
    {
        Nuwa.onGrammarState += OnGrammarState;
        Nuwa.onLocalCommandComplete += OnLocalResult;       // What was heard is one phrase from the phrase set
        Nuwa.onMixUnderstandComplete += OnCloudResult;      // What was heard is not in the phrase set; text transcribed by the cloud
        Nuwa.onLocalCommandException += OnFailed;           // Failure or no result
    }

    void OnDisable()
    {
        Nuwa.onGrammarState -= OnGrammarState;
        Nuwa.onLocalCommandComplete -= OnLocalResult;
        Nuwa.onMixUnderstandComplete -= OnCloudResult;
        Nuwa.onLocalCommandException -= OnFailed;
    }

    void Update()
    {
        if (NuwaBootstrap.Ready && !prepared)
        {
            prepared = true;
            // The phrase set name may only use lowercase English letters
            Nuwa.prepareGrammarToRobot("demo", Phrases);
        }
    }

    // Robot events do not arrive on the Unity main thread; post them back to the main thread first
    void OnGrammarState(bool isError, string info)
    {
        NuwaBootstrap.RunOnMainThread(() =>
        {
            if (isError) { Debug.LogError("Phrase set creation failed: " + info); return; }
            StartMixOnAndroidUiThread(); // Start listening only after the phrase set is ready
        });
    }

    // The Unity main thread is not the Android UI thread, so switch over before calling
    static void StartMixOnAndroidUiThread()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
        {
            var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
            activity.Call("runOnUiThread", new AndroidJavaRunnable(() => Nuwa.startMixUnderstand()));
        }
#else
        Nuwa.startMixUnderstand();
#endif
    }

    void OnLocalResult(string json)
    {
        NuwaBootstrap.RunOnMainThread(() =>
            Debug.Log("A phrase from the phrase set: " + new Nuwa.NuwaVoiceRecognition(json).result));
    }

    void OnCloudResult(bool isError, Nuwa.ResultType type, string json)
    {
        NuwaBootstrap.RunOnMainThread(() =>
            Debug.Log("Text transcribed by the cloud: " + new Nuwa.NuwaVoiceRecognition(json).result));
    }

    void OnFailed(Nuwa.ResultType type, string json)
    {
        NuwaBootstrap.RunOnMainThread(() =>
            Debug.LogWarning("No result. type=" + type + " content=" + json));
    }

    // Attach to a button, or call when leaving the screen
    public void StopListening()
    {
        if (NuwaBootstrap.Ready) Nuwa.stopListen();
    }
}
```

### How Unity's three result events divide the work

The Unity package splits Android's single `onMixUnderstandComplete` into three events:

| What the robot reports | Unity event triggered |
|---|---|
| A phrase from the phrase set (`isError` false, `LOCAL_COMMAND`) | `Nuwa.onLocalCommandComplete(json)`; if `json` is empty, `onLocalCommandException` is triggered instead |
| Text transcribed by the cloud (`isError` false, `UNDERSTAND`) | `Nuwa.onMixUnderstandComplete(isError, type, json)`; **only this kind of result triggers this event** |
| Failure (`isError` true) | `Nuwa.onLocalCommandException(type, json)` |

Subscribe to all three, otherwise cloud results or failures are silently ignored.

### Other Unity notes

- Which thread to call start-listening on: `Nuwa.startMixUnderstand()` forwards directly to the SDK in the Unity package's wrapper layer without switching threads, and Unity's main thread is not necessarily Android's UI thread. So the example above uses `runOnUiThread` to switch to the Android UI thread before calling.
- After a person says a phrase from the phrase set, `Nuwa.onLocalCommandComplete` fires and `result` is the phrase that was said.
- `NuwaVoiceRecognition` reads only the `result` field in the JSON; other fields are ignored. If JSON parsing fails, it prints an error with `Debug.LogError` and returns an empty result.

## Limitations and known behavior

- **Wait for the service to be ready**: it is recommended to create the phrase set or start listening only after `onWikiServiceStart()` is received.
- **Wait for the phrase set to be created**: `createGrammar` is asynchronous; wait for a successful `onGrammarState` before `startMixUnderstand`.
- **To hear the next phrase**: we recommend calling `startMixUnderstand()` again.
- **When there is no result**: the app should set its own timeout instead of waiting for a notification indefinitely. After a failure notification (Android: `isError` true; Unity: `onLocalCommandException`), to let the person speak again, we recommend calling `startMixUnderstand()` again.
- **A timeout does not identify the cause**: this guide lists no notification that listening has started, so the app cannot tell "listening never started" from "listening started and nothing was heard"; both appear as no result. After the call to `startMixUnderstand()` returns, listening is not confirmed.
- **The sample apps use a 20-second deadline**: it covers both phrase-set preparation and listening. This deadline is set by the apps.
- **The samples' English fallback is not a recognition claim**: the samples use the English phrases for every language they do not list, including `nan-TW` and `hak-TW` if either is returned as the system language. This means the sample has a phrase set for that case, not that the robot recognizes English in that setting.
- **Whether a network is needed**: for phrases in the phrase set, NB3 recognizes locally and NB2 recognizes in the cloud. Speech outside the phrase set is transcribed by the cloud and needs a network connection.
- **Only one listening mode at a time**: before switching to speech-to-text, we recommend calling `stopListen()` first; see "Stop".
- **Leaving the screen or the app**: we recommend calling `stopListen()`; see "Stop".
