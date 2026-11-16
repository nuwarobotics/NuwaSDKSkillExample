# Expression face (show, hide, facial animation, mouth shapes)

Make the face on the robot's screen appear or disappear, play face animations, and move the mouth. The mouth does not move by itself while the robot speaks; you open and close it yourself (see "Mouth movement").

## Supported methods

The table below lists every method this feature supports. Methods not in the table are out of scope and should not be used.

| What you want to do | Android | Unity (`Nuwa`) |
|---|---|---|
| Check that the face service is connected | `mRobot.UnityFaceManager().isServiceConnected()` | (not available in Unity) |
| Show the face | `mRobot.UnityFaceManager().showFace()` | `Nuwa.ShowFace()` |
| Hide the face | `mRobot.UnityFaceManager().hideFace()` | `Nuwa.HideFace()` |
| Play a face animation and get notified when it finishes | `mRobot.UnityFaceManager().playMotion(String json, IonCompleteListener listener)` | `Nuwa.PlayMotion(string motionName)` |
| Notification that a face animation finished | `IonCompleteListener.onComplete(String)` | Event `Nuwa.onFacePlayMotionComplete` (`Action<bool>`) |
| Start moving the mouth | `mRobot.mouthOn(long speed)` | `Nuwa.MouthOn()` |
| Stop the mouth | `mRobot.mouthOff()` | `Nuwa.MouthOff()` |
| Move the mouth with an emotion | `mRobot.mouthEmotionOn(long moveSpeed, int mouthOnType)` | (not available in Unity) |

The SDK has a method that changes the face's size and position (`changeWindowSizeAndPosition`), but it is out of scope and should not be used.

## Face animation names

You must specify the animation name for `playMotion` yourself; the SDK ships no list of names. These two names appear in examples:

- `001_A1_TFaceL`: plays, and `onComplete` is received when it finishes, with this name as the argument. The examples in this document use it.
- `J2_Hug`: the example name for `playMotion` in the Android SDK comments. No `onComplete` arrives even after waiting 8 seconds, the same as a name that does not exist, so it is not recommended to use it.

`playFaceAnimation` is not supported. Every name tried on NB3 had no effect: with `playFaceAnimation("001_A1_TFaceL")` and `playFaceAnimation("666_RE_Bye")` the face did not change, while the same `001_A1_TFaceL` plays with `playMotion`.

## Android

Prerequisite: `mRobot` has been created as in SKILL.md "Quick start: Android", and `onWikiServiceStart()` has been received.

### Showing the face: wait for the face service to connect

Before calling `showFace()`, check `isServiceConnected()` and call only when it returns true. The face service is a separate connection that comes up a little later than `onWikiServiceStart()`. If you call `showFace()` before it is connected, the command is not executed, no error is reported, and the face does not appear.

The approach below checks every 50 ms for at most 2 seconds without blocking the main thread:

Required imports: `android.os.Handler`, `android.os.Looper`, `android.util.Log`.

```java
private final Handler handler = new Handler(Looper.getMainLooper());

void showFaceWhenReady(final int triesLeft) {
    if (mRobot.UnityFaceManager().isServiceConnected()) {
        mRobot.UnityFaceManager().showFace();   // the face appeared with this call
    } else if (triesLeft > 0) {
        handler.postDelayed(new Runnable() {
            @Override
            public void run() {
                showFaceWhenReady(triesLeft - 1);
            }
        }, 50);
    } else {
        // After leaving with the back key and reopening the app right away, the SDK is created a second time in the same process and the face service never connects. See SKILL.md "Quick start: Android" step 4
        Log.w("MyApp", "The face service never connected");
    }
}

// Call this from onWikiServiceStart()
showFaceWhenReady(40);
```

- Set a retry limit, because on a robot that does not support this face control, `isServiceConnected()` always returns false.
- The 50 ms polling interval and the 2-second limit for `isServiceConnected()` are recommended values, not measured thresholds.

### Hiding the face

```java
mRobot.UnityFaceManager().hideFace();
```

After hiding, your app's screen is shown directly.

### Playing a face animation, then doing the next thing

Required import: `com.nuwarobotics.service.facecontrol.IonCompleteListener` (when you use `MouthOnType` for mouth movement, also add `com.nuwarobotics.service.facecontrol.UnityFaceManager`).

```java
mRobot.UnityFaceManager().playMotion("001_A1_TFaceL", new IonCompleteListener.Stub() {
    @Override
    public void onComplete(String s) {
        // The face animation finished. This callback is not on the main thread; switch back to the main thread before changing the UI
    }
});
```

- If you call it before the face service is connected, the command is dropped and `onComplete` is never called.
- If the animation name does not exist: no animation plays and `onComplete` is never received (checked for 8 seconds), with no error notification. So it is recommended to set your own timeout instead of waiting on `onComplete` indefinitely.
- `onComplete` is delivered off the main thread (on an SDK background thread).
- If you still want the face shown after the animation finishes, it is recommended to call `showFace()` again, because about 1 second after it finishes the face retracts by itself and reveals the app screen; with a name that does not exist (`J2_Hug`) it is the same, and the face retracts shortly after the call.
- In Unity, the face stays after `Nuwa.PlayMotion` finishes.

### Mouth movement

```java
mRobot.mouthOn(100);    // the mouth starts moving; the smaller the number, the faster it moves
// ...
mRobot.mouthOff();      // the mouth stops
```

- `speed` is the interval (in milliseconds) between mouth images. The SDK comment recommends 50 (fastest) to 100 (slowest).
- After a sentence is spoken, close the mouth yourself: call `mouthOff()` in `onTTSComplete` (see tts.md for how). The mouth keeps moving until you call `mouthOff()`; it does not stop by itself when a sentence ends.
- When you call `startTTS`, the system does not move the mouth by itself, even when the face is shown. To move the mouth, call `mouthOn` yourself.

Mouth movement with an emotion:

```java
mRobot.mouthEmotionOn(100, UnityFaceManager.MouthOnType.joy.getId());
```

The `MouthOnType` values are: `off`(0), `peace_a`(1), `peace_b`(2), `joy`(3), `sadness`(4), `anger`(5), `fear`(6), `disgust`(7), `surprise`(8). With `joy`(3) the eyes squint and the mouth shape differs from ordinary speech; `off`(0) does not close the mouth, which keeps moving, so call `mouthOff()` to close it.

## Unity

Prerequisite: the scene already has the `NuwaBootstrap` from SKILL.md "Quick start: Unity". The example below shows the face and plays a face animation once the service is ready; after the animation finishes, it moves the mouth while speaking a sentence, then closes the mouth when done.

In this section, usages other than `Nuwa.ShowFace()`, `Nuwa.HideFace()`, and `Nuwa.PlayMotion` follow the SDK source code.

```csharp
using System.Collections;
using UnityEngine;

public class ShowFaceExample : MonoBehaviour
{
    [SerializeField] string faceMotionName = "001_A1_TFaceL";
    [SerializeField] string sentence = "你好，很高興認識你";   // spoken text, kept in Chinese: "Hello, nice to meet you"

    void OnEnable()
    {
        Nuwa.onFacePlayMotionComplete += OnFaceMotionComplete;
        Nuwa.onTTSComplete += OnTTSComplete;
    }

    void OnDisable()
    {
        Nuwa.onFacePlayMotionComplete -= OnFaceMotionComplete;
        Nuwa.onTTSComplete -= OnTTSComplete;
    }

    IEnumerator Start()
    {
        while (!NuwaBootstrap.Ready) yield return null;

        // The face service connects a little later than service-ready. A command sent too early is not executed and reports no error.
        // On NB3 the face also appeared when called right after ready; waiting 0.5 seconds is a safeguard.
        yield return new WaitForSeconds(0.5f);

        Nuwa.ShowFace();
        Nuwa.PlayMotion(faceMotionName);
    }

    // Despite the parameter name isError, it is always true when playback finishes and does not mean an error
    void OnFaceMotionComplete(bool isError)
    {
        NuwaBootstrap.RunOnMainThread(() =>
        {
            Nuwa.MouthOn();
            Nuwa.startTTS(sentence);
        });
    }

    void OnTTSComplete(bool isError)
    {
        NuwaBootstrap.RunOnMainThread(() => Nuwa.MouthOff());
    }
}
```

Notes for Unity:

- **After `NuwaBootstrap.Ready`, wait a short time before calling `Nuwa.ShowFace()`**; the example waits 0.5 seconds. Unity has no equivalent of `isServiceConnected` and no "face ready" event. Calling `Nuwa.ShowFace()` right after `NuwaBootstrap.Ready` has also shown the face; the 0.5 seconds is a safeguard. If the face does not appear, it is recommended to call `Nuwa.ShowFace()` again.
- **`Nuwa.ShowFace()` does more than show: it also shrinks the face to 716x420 and places it at coordinates (250, 150).** On NB3 the face appears as a small black box with the app's own screen visible around it, not full screen. The Unity package has no supported method for a full-screen face. `Nuwa.HideFace()` sets the face back to 1024x600 first and then hides it. The NB3 screen is 1024x600.
- **Call `Nuwa.HideFace()` before leaving**: when exiting with `Nuwa.ExitGame()` or your own exit button, call it first so the shrunken face is set back to 1024x600 and then hidden. Calling it on the HOME key no longer has any effect; see SKILL.md "Cleanup rules before leaving the app".
- **Leaving the app with the face shrunk**: when the robot returns to the home screen, the system restores full screen by itself.
- **`Nuwa.PlayMotion` plays only the face animation and does not move the body.** The package's code comment says "Play Face Animation and Robot Motion", but according to the source it is sent only to the face. To move the body, use `Nuwa.motionPlay` from motion.md.
- **The argument of `onFacePlayMotionComplete` is always `true`**; it does not mean an error and cannot be used to tell success from failure. If the name does not exist, the face does not change and this event is not received (`J2_Hug`, waited more than 8 seconds). If you call `Nuwa.PlayMotion` before the face service is connected, this event does not fire, and any flow that depends on it gets stuck.
- **The speed of `Nuwa.MouthOn()` is fixed at 100** and cannot be changed.
- **Unity has no emotional mouth movement and no way to play a face animation by name.** In older Unity packages, `Nuwa.mouthEmotionOn`, `Nuwa.playFaceAnimation`, and `Nuwa.playTTSmotion` only worked in remote-control mode; the Unity package bundled with this repo has removed them.
- In the Unity Editor, `ShowFace`, `HideFace`, `PlayMotion`, `MouthOn`, and `MouthOff` only print a log and no face appears; `onFacePlayMotionComplete` does not fire in the Editor, so the example above does not reach the speaking step in the Editor.

## Limitations and known behavior

- **Wait for the face service to connect**: a `showFace()` call before it connects is not executed and reports no error (see "Showing the face: wait for the face service to connect"). Other commands in this feature (playing animations, mouth movement) are dropped in the same way.
- **Face size and position**: the supported scope has no method to adjust them. Unity's `ShowFace` shrinks the face by itself; see the Unity section.
- **Leaving the app with the face shrunk**: when the robot returns to the home screen, the system restores full screen by itself; see the Unity section.
- **Robot model**: on a robot that does not support this face control, `isServiceConnected()` is always false and all commands have no effect.
- **Mouth movement and speech are not synchronized automatically**: call `mouthOn` and `startTTS` separately and pair their on and off yourself (the mouth does not stop by itself after speaking; see "Mouth movement").
