# Touch and presence sensing

Let the app know which part of the robot someone touched (press, release, tap, long press) and whether someone is nearby (presence sensing, PIR).

## Supported methods

The table below lists every method this feature supports. Methods not in the table are out of scope and should not be used, including `SENSOR_DROP`, `SENSOR_RAW_TOUCH`, `onTouchEyes`, and `onRawTouch`, which are visible in the SDK.

| What you want to do | Android (`NuwaRobotAPI`) | Unity (`Nuwa`) |
|---|---|---|
| Turn on a sensor | `requestSensor(int op)` | `Nuwa.requestSensor(int i)` |
| Turn off a sensor | `stopSensor(int op)` | `Nuwa.releaseSensor(int i)` |
| Sensor codes | `NuwaRobotAPI.SENSOR_TOUCH` (1), `NuwaRobotAPI.SENSOR_PIR` (2) | (not available in Unity); pass the numbers 1 and 2 directly |
| Register an event receiver | `registerRobotEventListener(RobotEventListener)`; extending `RobotEventCallback` is recommended | (not available in Unity); no registration needed, subscribe to the `Nuwa` events below directly |
| Press, release | `onTouchEvent(int type, int touch)` | Events `Nuwa.onTouchBegan`, `Nuwa.onTouchEnd` (`Action<Nuwa.TouchEventType>`) |
| Tap | `onTap(int type)` | Event `Nuwa.onTap` (`Action<Nuwa.TouchEventType>`) |
| Long press | `onLongPress(int type)` | Event `Nuwa.onLongPress` (`Action<Nuwa.TouchEventType>`) |
| Someone nearby | `onPIREvent(int val)` | Event `Nuwa.onPIREvent` (`Action<int>`) |
| Part codes | Six constants such as `NuwaRobotAPI.POSITION_HEAD` | Enum `Nuwa.TouchEventType` |

### Part codes

The table below shows which part of the robot each `type` in an event refers to. Left and right are the robot's own left and right (the opposite of yours when facing the robot).

| Code | Android constant | Unity enum value | Part |
|---|---|---|---|
| 1 | `POSITION_HEAD` | `Head` | Head |
| 2 | `POSITION_CHEST` | `Chest` | Chest |
| 3 | `POSITION_RIGHT_HAND` | `RightHand` | The robot's right hand |
| 4 | `POSITION_LEFT_HAND` | `LeftHand` | The robot's left hand |
| 5 | `POSITION_LEFT_FACE` | `LeftCheck` | The robot's left cheek |
| 6 | `POSITION_RIGHT_FACE` | `RightCheck` | The robot's right cheek |

- For 3 and 4, go by the constant names: Android's `POSITION_RIGHT_HAND` (3) and `POSITION_LEFT_HAND` (4) match Unity's `RightHand` and `LeftHand`. 3 is the robot's right hand and 4 is the robot's left hand.
- The Unity enum names are spelled `LeftCheck` and `RightCheck` (not Cheek); you must use this spelling for the code to compile.

## Android

Prerequisite: `mRobot` has been created as in SKILL.md "Quick start: Android", and `onWikiServiceStart()` has been received.

### Start, receive events, stop

1. Put `onWikiServiceStart` and the touch event methods in the **same** `RobotEventCallback`. Do not register another one, because `registerRobotEventListener` keeps only the last one registered.
2. Call `requestSensor` in `onWikiServiceStart()`. To turn on touch and presence sensing together, combine them into one number with `|` and pass it in one call. The call returns immediately.
3. When an event arrives, use `type` to tell which part it is.
4. Call `stopSensor` when leaving the screen; we recommend doing so in `onPause()`; turn the sensors on again when returning to the screen (`onResume()`).

```java
private boolean serviceReady;

mRobot.registerRobotEventListener(new RobotEventCallback() {
    @Override
    public void onWikiServiceStart() {
        serviceReady = true;
        mRobot.requestSensor(NuwaRobotAPI.SENSOR_TOUCH | NuwaRobotAPI.SENSOR_PIR);
    }

    @Override
    public void onTap(int type) {
        if (type == NuwaRobotAPI.POSITION_HEAD) {
            Log.d("Touch", "Someone tapped the head");
        }
    }

    @Override
    public void onLongPress(int type) {
        Log.d("Touch", "Long press, part=" + type);
    }

    @Override
    public void onTouchEvent(int type, int touch) {
        // touch: 1 is press, 0 is release
        Log.d("Touch", "part=" + type + ", touch=" + touch);
    }

    @Override
    public void onPIREvent(int val) {
        // Treat receiving the event as "someone is nearby"; do not branch on whether val is 0 or 1
        Log.d("Touch", "Someone is nearby, val=" + val);
    }
});

@Override
protected void onPause() {
    super.onPause();
    mRobot.stopSensor(NuwaRobotAPI.SENSOR_TOUCH | NuwaRobotAPI.SENSOR_PIR);
}

@Override
protected void onResume() {
    super.onResume();
    if (serviceReady) {
        mRobot.requestSensor(NuwaRobotAPI.SENSOR_TOUCH | NuwaRobotAPI.SENSOR_PIR);
    }
}
```

### When each event arrives

- `onTouchEvent`: you receive `touch=1` the moment a hand touches, and `touch=0` when the hand leaves.
- `onTap`: received on release, if the touch is released within about 1 second of the press. Tapping the head gives `onTap(1)`.
- `onLongPress`: received as soon as the touch has been held for 1 second, without waiting for release. On release you receive only `onTouchEvent(part, 0)`, and no `onTap`.
- One tap gives, in order, `onTouchEvent(part, 1)`, `onTouchEvent(part, 0)`, `onTap(part)`.
- `onPIREvent`: treat "an event was received" as "someone is there"; do not tell cases apart by the value of `val`. The SDK comment says "0 and 1 are sent together on detection"; when someone is in front of the robot, a pair arrives about every 3.2 seconds, first `1`, then `0` 10-100 ms later; as long as the person stays in front, it keeps sending.

### Events arrive off the main thread

`onTouchEvent`, `onPIREvent`, `onTap`, and `onLongPress` are all called on an SDK background thread. To update the UI or show a Toast, post back to the main thread with `runOnUiThread(...)`.

## Unity

Prerequisite: the scene already has the `NuwaBootstrap` from SKILL.md "Quick start: Unity". The example below turns on touch and presence sensing when the service is ready, logs each event it receives, and turns them off when disabled.

```csharp
using UnityEngine;

public class TouchDemo : MonoBehaviour
{
    // Nuwa provides no sensor constants. These two values are the same as Android's SENSOR_TOUCH and SENSOR_PIR.
    const int SensorTouch = 1;
    const int SensorPir = 2;

    bool wasReady;

    void OnEnable()
    {
        Nuwa.onTouchBegan += OnTouchBegan;
        Nuwa.onTouchEnd += OnTouchEnd;
        Nuwa.onTap += OnTap;
        Nuwa.onLongPress += OnLongPress;
        Nuwa.onPIREvent += OnPir;
    }

    void OnDisable()
    {
        Nuwa.onTouchBegan -= OnTouchBegan;
        Nuwa.onTouchEnd -= OnTouchEnd;
        Nuwa.onTap -= OnTap;
        Nuwa.onLongPress -= OnLongPress;
        Nuwa.onPIREvent -= OnPir;

        if (wasReady)
        {
            wasReady = false;
            Nuwa.releaseSensor(SensorTouch | SensorPir);
        }
    }

    void Update()
    {
        // When the service is ready (including ready again after a service restart), request the full sensor combination in one call
        bool ready = NuwaBootstrap.Ready;
        if (ready && !wasReady)
        {
            Nuwa.requestSensor(SensorTouch | SensorPir);
        }
        wasReady = ready;
    }

    // None of the events below arrive on the Unity main thread; post back to the main thread before handling them
    void OnTouchBegan(Nuwa.TouchEventType part)
    {
        NuwaBootstrap.RunOnMainThread(() => Debug.Log("Pressed: " + part));
    }

    void OnTouchEnd(Nuwa.TouchEventType part)
    {
        NuwaBootstrap.RunOnMainThread(() => Debug.Log("Released: " + part));
    }

    void OnTap(Nuwa.TouchEventType part)
    {
        NuwaBootstrap.RunOnMainThread(() => Debug.Log("Tap: " + part));
    }

    void OnLongPress(Nuwa.TouchEventType part)
    {
        NuwaBootstrap.RunOnMainThread(() => Debug.Log("Long press: " + part));
    }

    void OnPir(int value)
    {
        // Treat receiving the event as "someone is nearby"; do not branch on whether value is 0 or 1
        NuwaBootstrap.RunOnMainThread(() => Debug.Log("Someone is nearby (PIR value=" + value + ")"));
    }
}
```

- Subscribe to events in `OnEnable` and unsubscribe in `OnDisable`. The events are static; if you don't unsubscribe, they are still called after the object is destroyed.
- The example's `OnDisable` calls `releaseSensor(1 | 2)`, which turns off touch for the whole app; other scripts still waiting for touch events will not receive them either, until `Nuwa.requestSensor(1 | 2)` is called again.
- `Nuwa.requestSensor(1 | 2)` corresponds to Android's `requestSensor(SENSOR_TOUCH | SENSOR_PIR)`; `Nuwa.releaseSensor` corresponds to `stopSensor`.
- Call `Nuwa.requestSensor` yourself; do not rely on the one the package opens automatically.
  - When the service is ready, the Unity package turns on touch by itself (equivalent to having called `requestSensor(1)`) and turns it off in `Nuwa.release()`.
  - NB3: after the service was ready, the robot service received this request and the head light also lit when the head was tapped, yet the Unity app received no touch events; it received them only after the app itself called `Nuwa.requestSensor(1 | 2)`.
- In the Unity Editor, no touch or presence events are received; only logs are printed.
- On every touch, the Unity package prints a red error message in the console (`OnTOuchEvent : part, touch`, shown as `E Unity` in logcat), one line for press and one for release. The package prints it itself; it does not mean your code has a problem.

## Limitations and known behavior

- **Wait for the service to be ready**: it is recommended to call `requestSensor` only after receiving `onWikiServiceStart()`.
- **Two `requestSensor` calls do not replace each other**: after turning on `SENSOR_TOUCH | SENSOR_PIR`, then calling `requestSensor(SENSOR_TOUCH)` alone, presence events still arrive. To turn off one kind, pass that kind to `stopSensor`.
- **Value passed when turning off**: turn off with `stopSensor` and pass the combination to turn off; after `stopSensor(SENSOR_TOUCH | SENSOR_PIR)` both kinds of events stop. It is not recommended to pass `SENSOR_NONE` (0) to `stopSensor` (the older public documentation does this), because what 0 means as a mask is unclear.
- **The 1-second threshold for long press and tap**: it is a fixed value inside the SDK with no public setting method.
- **Turn the sensors off when leaving the screen**: if the sensors stay on while the app is not on screen, events still arrive when someone touches the robot (after pressing HOME to return to the home screen and tapping the head, the app still receives `onTouchEvent`). It is recommended to turn them off in `onPause()`.
