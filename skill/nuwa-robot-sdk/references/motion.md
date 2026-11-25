# Motion playback

Make the robot perform a preset motion (for example, waving). Your app is notified when the motion ends.

## Supported methods

The table below lists every method this feature supports. Methods not in the table (including `motionPrepare`, `motionSeek`, `motionPlayLocal`, and `motionPlayOnSchedule`, which are visible in the SDK) are out of scope and should not be used.

| Task | Android (`NuwaRobotAPI`) | Unity (`Nuwa`) |
|---|---|---|
| Play a motion | `motionPlay(String motion, boolean show)` | `Nuwa.motionPlay(string actionName, bool autoFadein = false)` |
| Stop the motion | `motionStop(boolean hide)` | `Nuwa.motionStop()` |
| Pause | `motionPause()` | `Nuwa.motionPause()` |
| Resume | `motionResume()` | `Nuwa.motionResume()` |
| Hide the window that covers the screen during motion playback | `hideWindow(boolean anim)` | (not available in Unity) |
| Motion start notification | `RobotEventListener.onStartOfMotionPlay(String motion)` | Event `Nuwa.onStartOfMotionPlay` (`Action<string>`) |
| Motion end notification | `RobotEventListener.onCompleteOfMotionPlay(String motion)` | Event `Nuwa.onCompleteOfMotionPlay` (`Action<string>`) |
| Motion stop notification (arrives before the completion notification on normal playback, see step 3 below) | `RobotEventListener.onStopOfMotionPlay(String motion)` | Event `Nuwa.onStopOfMotionPlay` (`Action<string>`) |
| Motion error notification | `RobotEventListener.onErrorOfMotionPlay(int errorcode)` | Event `Nuwa.onErrorOfMotionPlay` (`Action<int>`) |

## Motion names

The SDK does not ship a list of motion names. The official [motion preview page](https://developer-docs.nuwarobotics.com/sdk/kebbi_motion_preview/showPic.html) lists the preset motions that start with `666_` and shows what each one looks like; the motion samples in the official [NuwaSDKExample](https://github.com/nuwarobotics/NuwaSDKExample) use these names too. These are the known names:

- `666_RE_Bye`: plays, and you receive the completion notification. The examples in this document use it.
- `888_ML_HandsUp_14`: plays. On NB3 with the screen on, you receive the start, stop, and completion notifications. With the screen asleep, `onErrorOfMotionPlay(5)` was received; see "Limitations and known behavior" below.
- `001_J1_Good`: on NB2 it produces `motion_playback_error` and does not play.
- `666_DA_Sleep`: plays, and you receive the start, stop, and completion notifications.

If the name does not exist, you receive `onErrorOfMotionPlay`. On NB3 the first error code tells a wrong name apart from a screen that is off; see "Limitations and known behavior" below.

## Android

Prerequisite: `mRobot` was created as in "Quick start: Android" in SKILL.md, and `onWikiServiceStart()` has been received.

### Play a motion, then do the next thing when it ends

1. Add the motion events to the same `RobotEventCallback` used in the quick start. Do not register a second listener, or `onWikiServiceStart` will not be received: `registerRobotEventListener` has only one slot, and a later registration replaces the earlier one. `RobotEventCallback` already implements every method as empty, so override only the ones you need.
   Robot notifications are not delivered on the main thread. The code below posts them back to the main thread with a `Handler`, then hands them to the same `finishMotion`.
   ```java
   // These three are Activity fields
   private final Handler mMain = new Handler(Looper.getMainLooper());
   private boolean mMotionDone;      // handle each motion only once
   private Runnable mStopWait;       // the wait after a "stop" notification

   mRobot.registerRobotEventListener(new RobotEventCallback() {
       @Override
       public void onWikiServiceStart() {
           // the part that already exists in the quick start
       }

       @Override
       public void onCompleteOfMotionPlay(String motion) {
           mMain.post(() -> finishMotion("completed: " + motion));
       }

       @Override
       public void onStopOfMotionPlay(String motion) {
           // On normal playback this arrives first, immediately followed by onCompleteOfMotionPlay; sometimes only this one arrives (see step 3), so wait 500 ms first
           mMain.post(() -> {
               mStopWait = () -> finishMotion("stopped: " + motion);
               mMain.postDelayed(mStopWait, 500);
           });
       }

       @Override
       public void onErrorOfMotionPlay(int errorcode) {
           mMain.post(() -> finishMotion("error, errorcode=" + errorcode));
       }
   });

   // Run on the main thread. Whichever of the three notifications arrives first, handle it only once
   private void finishMotion(String why) {
       if (mMotionDone) return;
       mMotionDone = true;
       if (mStopWait != null) mMain.removeCallbacks(mStopWait);
       Log.i(TAG, "Motion ended (" + why + ")");
       // do the next thing here
   }
   ```
   Required imports: `android.os.Handler`, `android.os.Looper`, `android.util.Log`. `TAG` is your own log tag.
2. Call `motionPlay`. The method returns immediately and does not wait for the motion to finish. Set `mMotionDone` back to `false` before each play.
   ```java
   mMotionDone = false;
   mRobot.motionPlay("666_RE_Bye", false);
   ```
3. Do not treat receiving `onStopOfMotionPlay` as the motion being interrupted: judging it a failure on receipt misreads a motion that played to the end. When a motion finishes naturally, `onStopOfMotionPlay` arrives first, immediately followed by `onCompleteOfMotionPlay`, less than 1 ms apart. Sometimes a motion plays to the end but only the stop notification arrives, with no completion notification. The recommended rule:
   - `onCompleteOfMotionPlay` received: the motion completed.
   - `onErrorOfMotionPlay` received: the motion failed.
   - `onStopOfMotionPlay` received: wait briefly first (for example 500 ms; this value is your own choice and the SDK does not guarantee it; the two notifications are less than 1 ms apart, so 500 ms is a safety margin). If `onCompleteOfMotionPlay` arrives in that time, the motion completed; if not, it was stopped.
   - If all you need is "this motion has ended, move on", any one of the three notifications is enough to proceed, but handle each motion only once.

   The step 1 example is written this way, with these outcomes:
   - A normal playback that receives both stop and completion notifications is judged completed.
   - When a motion is stopped midway (`motionStop`, or another motion is played during playback), only `onStopOfMotionPlay` arrives, no `onCompleteOfMotionPlay` arrives within 5 seconds, and it is judged stopped.
   - A normal playback that receives only the stop notification is also judged stopped.

### Choosing the `show` parameter

For motions without video, pass `false`. With `true`, the system opens a motion window that covers the whole screen; the app receives no touch input, and the window does not close itself after the motion ends.

- **If you pass `true`, close the window yourself**: call `hideWindow(false)` in `onCompleteOfMotionPlay`. Take `666_RE_Bye` (a motion without video) as an example: nothing visibly covers the screen, but taps during playback and after it ends do not reach the app; after calling `hideWindow(false)`, taps work. `motionStop(true)` also closes it; after `motionStop(false)` the window remains and taps still do not get through.
- **When to pass `true`**: when the motion file contains MP4 video and you want to show it. If you are unsure whether the motion file has video, it is recommended to start with `false`, and switch to `true` if the expected image does not appear on screen.
- **Calling it in advance does not prevent this**: calling `hideWindow(true)` at app startup only closes the window that exists at that moment; a later `motionPlay(name, true)` opens it again. `hideFace()` hides the facial expression, which is a different window (see `face.md`) and unrelated to the motion window. `lockWindow` is out of scope, and it does not affect the motion window's display or touch handling.
- **Check whether the motion window is the cause**: when the app cannot be tapped, run the command below. If the output shows `isVisible` as `true` and `mViewVisibility` as `0x0`, the motion window is open; when hidden they are `false` and `0x4`.
  ```bash
  adb -s <serial> shell "dumpsys window windows | grep -A8 'u0 com.nuwarobotics.service}:'"
  ```

### Stop, pause, resume

```java
mRobot.motionPause();
mRobot.motionResume();
mRobot.motionStop(true);   // true: stop and hide the motion window; false: stay on the current frame, window stays
```

- `hideWindow(false)` can hide the motion window on its own.
- It is not recommended to use `onStartOfMotionPlay` to count "how many times it played". Pause: right after `motionPause()` you receive `onPauseOfMotionPlay`, then another `onStartOfMotionPlay`; after `motionResume()` you receive `onStartOfMotionPlay` once more, and finally the stop and completion notifications arrive as usual.
- Stop: after `motionStop(true)` you receive `onStopOfMotionPlay` quickly, and you do not receive `onCompleteOfMotionPlay`.

## Unity

Prerequisite: the scene already contains the `NuwaBootstrap` from "Quick start: Unity" in SKILL.md.

The example below plays a motion once the service is ready, and calls `Finish` when it ends (or fails); do the next thing there.

```csharp
using System.Collections;
using UnityEngine;

public class PlayMotionExample : MonoBehaviour
{
    [SerializeField] string motionName = "666_RE_Bye";

    bool played;
    bool finished;          // handle each motion only once
    Coroutine stopWait;     // the wait after a "stop" notification

    void OnEnable()
    {
        Nuwa.onStartOfMotionPlay += OnStart;
        Nuwa.onCompleteOfMotionPlay += OnComplete;
        Nuwa.onStopOfMotionPlay += OnStop;
        Nuwa.onErrorOfMotionPlay += OnError;
    }

    void OnDisable()
    {
        Nuwa.onStartOfMotionPlay -= OnStart;
        Nuwa.onCompleteOfMotionPlay -= OnComplete;
        Nuwa.onStopOfMotionPlay -= OnStop;
        Nuwa.onErrorOfMotionPlay -= OnError;
    }

    void Update()
    {
        if (NuwaBootstrap.Ready && !played)
        {
            played = true;
            // Leave autoFadein at its default false: the Unity package has no method to hide the motion window
            Nuwa.motionPlay(motionName);
        }
    }

    // Robot events are not delivered on the Unity main thread; post back to the main thread before touching Unity objects
    void OnStart(string motion)
    {
        NuwaBootstrap.RunOnMainThread(() => Debug.Log("Motion started: " + motion));
    }

    void OnComplete(string motion)
    {
        NuwaBootstrap.RunOnMainThread(() => Finish("completed: " + motion));
    }

    // On normal playback this arrives first, immediately followed by OnComplete; sometimes only this one arrives (see Android step 3), so wait 0.5 s first
    void OnStop(string motion)
    {
        NuwaBootstrap.RunOnMainThread(() => stopWait = StartCoroutine(StopAfterWait(motion)));
    }

    IEnumerator StopAfterWait(string motion)
    {
        yield return new WaitForSeconds(0.5f);
        Finish("stopped: " + motion);
    }

    void OnError(int errorCode)
    {
        NuwaBootstrap.RunOnMainThread(() => Finish("error, errorCode=" + errorCode));
    }

    // Run on the main thread. Whichever of the three notifications arrives first, handle it only once
    void Finish(string why)
    {
        if (finished) return;
        finished = true;
        if (stopWait != null) StopCoroutine(stopWait);
        Debug.Log("Motion ended (" + why + ")");
        // do the next thing here
    }
}
```

The following points come from the SDK source code.

- **Do not set `autoFadein` to `true`.** Setting it to `true` opens the motion window. The Unity package's `Nuwa.motionStop()` always calls `motionStop(false)` (which does not hide the window) and has no counterpart to `hideWindow`, so the window cannot be closed. On Android, after `motionStop(false)` the window still blocks touch (see "Choosing the `show` parameter" above). The package's code comments also say `autoFadein` should be `false`.
- The third parameter of `Nuwa.motionPlay`, `specified_motion_path` (a folder holding the motion files), is out of scope.
- When running in the Unity Editor, no motion plays and only a log is printed. `onCompleteOfMotionPlay` fires about 3 seconds later, only if you subscribed to it; `onStartOfMotionPlay`, `onStopOfMotionPlay`, and `onErrorOfMotionPlay` do not fire in the Editor.

## Limitations and known behavior

- **Wait for the service to be ready**: it is recommended to call `motionPlay` only after receiving `onWikiServiceStart()`.
- **Motions move the motors**: an SDK comment says a motion can contain four kinds of control: face, motors, timeline, and lights. When a motion plays, the robot's arms and head move (`888_ML_HandsUp_14`, `666_RE_Bye`). It is recommended to leave space around the robot before playing.
- **Calling `motionPlay` while a motion is in progress**: the new motion replaces the old one. The old motion immediately receives `onStopOfMotionPlay` (no completion notification), then the new motion receives `onStartOfMotionPlay` and plays through as usual.
- **A motion is still playing when the app leaves**: it is recommended to call stop yourself before leaving. A motion does not stop on its own: whether you leave with the HOME key or switch to another app from recent tasks, the motion plays to the end and the app still receives the stop and completion notifications.
- **`motionPlay` has no return value**: the only way to learn of a failure is `onErrorOfMotionPlay`.
- **The error code tells a wrong name apart from a screen that is off**: when you receive an error, check in order: is the screen on, is the app in the foreground, and is the name one this model can play (see "Motion names" above). The table below shows results from an Android app on NB3: in both failure cases, `onErrorOfMotionPlay` arrived twice in a row, and the second one was always `9999`; in the third case no error arrived.

  | Case | Notifications received |
  |---|---|
  | Name does not exist, screen on | `onErrorOfMotionPlay`: first `0`, second `9999` |
  | Name exists, screen off | `onErrorOfMotionPlay`: first `5`, second `9999` |
  | Name exists, screen on, app in the background | No error; after the motion starts you receive `onStopOfMotionPlay`, and no `onCompleteOfMotionPlay` |
- **Some names do not play on NB2**: for example `001_J1_Good` (see "Motion names" above). For an app that must work on both models, we recommend choosing names that play on both, such as `666_RE_Bye` and `888_ML_HandsUp_14`, and handling `onErrorOfMotionPlay` so the app does not get stuck waiting for the motion to end.
