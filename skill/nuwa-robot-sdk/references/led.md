# LED lights

Control the robot's LEDs: on/off, color, breathing light. Before use, take control of the LEDs from the system; when done, give it back.

## Supported methods

The table below lists every method this feature supports. Methods not in the table are out of scope and should not be used.

| Task | Android (`NuwaRobotAPI`) | Unity (`Nuwa`) |
|---|---|---|
| Take LED control | `disableSystemLED()` | `Nuwa.disableSystemLED()` |
| Give LED control back | `enableSystemLED()` | `Nuwa.enableSystemLED()` |
| Turn one light on/off | `enableLed(int id, int onOff)`, `onOff` is 1 for on, 0 for off | `Nuwa.enableLed(Nuwa.LEDPosition id, bool enable)` |
| Set color and brightness | `setLedColor(int id, int brightness, int r, int g, int b)` | `Nuwa.setLedColor(Nuwa.LEDPosition id, Color color)` |
| Breathing light | `enableLedBreath(int id, int interval, int ratio)` | `Nuwa.enableLedBreath(Nuwa.LEDPosition id, int interval, int ratio)` |

### Light IDs

The table below shows which light each `id` maps to. On Android, `id` is a number (the SDK provides no constants); Unity uses an enum.

| `id` | Unity enum | Position |
|---|---|---|
| 1 | `Nuwa.LEDPosition.Head` | Sides of the face |
| 2 | `Nuwa.LEDPosition.Chest` | Chest |
| 3 | `Nuwa.LEDPosition.RightHand` | The robot's right hand |
| 4 | `Nuwa.LEDPosition.LeftHand` | The robot's left hand |

The values of the Unity `LEDPosition` enum are these four numbers.

### Parameter ranges

- `brightness`, `r`, `g`, `b`: each 0 to 255. With `brightness` at 20 the light is clearly dimmer.
- `interval`, `ratio`: the SDK comments only say `interval` is the breathing interval; they do not describe `ratio` or give ranges. The older public documentation says both range from 0 to 15. Results on the NB3 chest light:
  - `(3, 3)`: slow breathing.
  - With `ratio` at 1 the light is very dim (`(1, 1)`, `(12, 1)`); at 12 and 15 it is very bright (`(1, 12)`, `(15, 15)`), so `ratio` appears to affect brightness.
  - A larger `interval` makes the breathing slower: `(15, 15)` is slower than `(1, 15)`.
- Unity: `Color` is converted to integers from 0 to 255 and sent, with alpha converted to `brightness`. To make the light bright, set alpha to 1 (built-in colors such as `Color.green` already have alpha 1). On the NB3 chest light, alpha 0 gives no light and alpha 0.1 lights up.

## Full flow: take control, use, give back

Controlling the LEDs takes three steps. When leaving the screen, complete step 3 (give back); otherwise the lights stay in the state the app set, see "What happens if you do not give control back" below.

1. **Take control**: call `disableSystemLED()`. If you set the chest light to red without calling it, the light does not turn red.
2. **Use**: for each light you want, call `enableLed(id, 1)` to turn it on, then set the color with `setLedColor` or make it breathe with `enableLedBreath`. Calling only `setLedColor` without `enableLed(id, 1)` also lights it.
3. **Give control back**: call `enableLed(id, 0)` for each of LED 1 to 4, then call `enableSystemLED()`. It is recommended to put this in `onPause()`.

### What happens if you do not give control back

If you do not give control back after taking it with `disableSystemLED()`, the LEDs stay in the state you set until the robot returns to the home screen. This holds when you switch to another app, and also after your app exits.

## Android

Prerequisite: `mRobot` was created as in "Quick start: Android" in SKILL.md, and `onWikiServiceStart()` has been received.

The example below, when the screen is back in the foreground and the service is ready, sets the sides of the face to green and the chest to blue breathing; it gives control back when leaving the screen.

```java
private boolean serviceReady;
private boolean ledHeld;

// In onWikiServiceStart(): set serviceReady = true and call takeOverLed()
// In onResume(): if (serviceReady) takeOverLed();

private void takeOverLed() {
    if (ledHeld) return;
    ledHeld = true;

    mRobot.disableSystemLED();              // 1. Take control

    mRobot.enableLed(1, 1);                 // 2. Sides of the face: on, green
    mRobot.setLedColor(1, 255, 0, 255, 0);  //    brightness 255, R=0 G=255 B=0

    mRobot.enableLed(2, 1);                 //    Chest: on, blue, breathing
    mRobot.setLedColor(2, 255, 0, 0, 255);
    mRobot.enableLedBreath(2, 3, 3);        //    (3, 3) slow breathing; larger ratio is brighter
}

private void giveBackLed() {
    if (!ledHeld) return;
    ledHeld = false;

    for (int id = 1; id <= 4; id++) {
        mRobot.enableLed(id, 0);            // 3. Turn off all four lights
    }
    mRobot.enableSystemLED();               //    then give control back
}

@Override
protected void onPause() {
    giveBackLed();
    super.onPause();
}
```

- These methods are all asynchronous: they return immediately after the call, and commands are sent in call order.
- There is no callback telling you whether the light actually came on.

## Unity

Prerequisite: the scene already contains the `NuwaBootstrap` from "Quick start: Unity" in SKILL.md.

The example below takes control and lights the LEDs when the service is ready and the app is in the foreground; it gives control back when the component is disabled; when the app is sent to the background, it gives control back itself in `OnApplicationPause(true)`.

```csharp
using UnityEngine;

public class LedDemo : MonoBehaviour
{
    static readonly Nuwa.LEDPosition[] AllLeds =
    {
        Nuwa.LEDPosition.Head,
        Nuwa.LEDPosition.Chest,
        Nuwa.LEDPosition.LeftHand,
        Nuwa.LEDPosition.RightHand,
    };

    bool holding; // whether we currently hold LED control

    void Update()
    {
        // Take control only when the service is ready and we do not yet hold it
        if (NuwaBootstrap.Ready && !holding)
        {
            TakeOver();
        }
    }

    void TakeOver()
    {
        holding = true;

        Nuwa.disableSystemLED();                                 // 1. Take control
        Nuwa.enableLed(Nuwa.LEDPosition.Head, true);             // 2. Turn on the lights to use
        Nuwa.setLedColor(Nuwa.LEDPosition.Head, Color.green);    // 3. Set the color (alpha is brightness)

        Nuwa.enableLed(Nuwa.LEDPosition.Chest, true);
        Nuwa.setLedColor(Nuwa.LEDPosition.Chest, Color.blue);
        Nuwa.enableLedBreath(Nuwa.LEDPosition.Chest, 3, 3);      // Breathing light: (3, 3) slow breathing
    }

    // Before leaving, turn off all four lights, then give control back
    void GiveBack()
    {
        if (!holding) return;
        holding = false;

        foreach (Nuwa.LEDPosition led in AllLeds)
        {
            Nuwa.enableLed(led, false);
        }
        Nuwa.enableSystemLED();
    }

    // When switching to another app, the package does not give control back automatically; do it yourself
    void OnApplicationPause(bool pauseStatus)
    {
        if (pauseStatus && NuwaBootstrap.Ready) GiveBack();
    }

    void OnDisable()
    {
        GiveBack();
    }
}
```

- This example does not subscribe to robot events, so it does not need `NuwaBootstrap.RunOnMainThread`. If you change the LEDs inside a robot event (for example touch), the event is not on the Unity main thread, so it is recommended to post back to the main thread with `NuwaBootstrap.RunOnMainThread(...)` before calling.
- When running in the Unity Editor, these methods only print logs and no light comes on.
- When the **HOME key** is pressed, the package's Activity automatically turns off all four lights and gives control back. But only the HOME key triggers this; switching via recent tasks does not, and the problem described in "What happens if you do not give control back" is exactly the case of switching apps without giving control back. So give the LEDs back yourself in `OnApplicationPause(true)`, as the example does. Unity calls `OnApplicationPause(true)` when switching to another app; after you give back there, the lights return to the system default.

## Limitations and known behavior

- **Wait for the service to be ready**: it is recommended to call these methods only after receiving `onWikiServiceStart()`.
- **Another app also uses the LEDs**: when two apps both call `disableSystemLED()` and set the chest light, the color from the app that set last takes effect, and a background app can overwrite the foreground app's color. After both apps call `enableSystemLED()` to give back, the light stays at the last color set and did not return to the system's light within about 6 seconds.
- **Model differences**: the older public documentation said that "on some models the face and chest lights do not support breathing mode".
