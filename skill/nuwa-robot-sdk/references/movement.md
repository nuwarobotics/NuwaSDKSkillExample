# Movement and turning

Make the robot drive forward and backward on its wheels, turn in place, and lock or unlock the wheels.

## Supported methods

The table below lists every method this feature supports. Methods not in the table are out of scope and should not be used. In particular, do not use the movement and turning methods whose names end in `Ex` in the Unity package (for example `StopTurnEx()`).

| What you want to do | Android (`NuwaRobotAPI`) | Unity (`Nuwa`) |
|---|---|---|
| Move forward or backward (keeps moving until you stop it) | `move(float direction_speed)` | `Nuwa.SetMove(float move_value)` |
| Turn (keeps turning until you stop it) | `turn(float angle_speed)` | `Nuwa.SetTurn(float turn_value)` |
| Stop moving | `move(0f)` | `Nuwa.SetMove(0f)` |
| Stop turning | `turn(0f)` | `Nuwa.SetTurn(0f)` |
| Lock the wheels | `lockWheel()` | `Nuwa.LockWheel()` |
| Unlock the wheels | `unlockWheel()` | `Nuwa.UnlockWheel()` |

`move` and `turn` set a speed, not a distance. After you send one, the robot keeps moving at that speed until you send 0 or another value. The SDK has no "finished walking" callback; your code must time the duration itself.

### Parameter units and ranges

We recommend starting with small values, for example 10 for `turn` and 0.05 for `move`, and making sure nothing is around the robot first. The faster it turns, the easier it is to hit something. We recommend keeping `turn` at or below 100.

**`turn`**

- The unit is degrees per second.
- Direction: a positive value turns counterclockwise when viewed from above, that is, toward the robot's own left (`turn(20)`). The SDK documentation is inconsistent about whether a positive value turns left or right. On first use, try a small value, see which way the robot turns, then decide the sign in your code.
- `turn(10)` turns about 9.5 degrees per second.

The table below shows turn rates on NB3. Inputs above 100 still turn without an error and the speed keeps increasing, but it tops out at about 150 degrees per second.

| Input | Degrees turned per second |
|---|---|
| `turn(30)` | At most about 37-41, same in both directions |
| `turn(50)` | About 71-74, same in both directions |
| `turn(100)` | About 84-99 |
| `turn(200)` | About 113-151 |
| `turn(-300)` | About 128-152, close to 200 and near the upper limit |

After you send `turn(0)`, the robot stops within 1 second. Before stopping it coasts another 17-38 degrees (from `turn(100)` to `turn(-300)`).

**`move`**

- Unit: the SDK comment says cm/sec, but the range that comment lists is +/-0.2 to +/-0.3, which is the wrong order of magnitude for centimeters. The older public documentation says meters per second, which is more plausible.
- Direction: a positive value moves forward, a negative value moves backward.
- Both `move(0.05)` and `move(0.1)` move the robot, and 0.1 is faster than 0.05. `move(0.1)` for 3 seconds moves it about 30-40 cm forward, which matches meters per second.

## Wheel lock

Unlock the wheels before moving or turning, and lock them again when you are done.

- To make the robot move, call `unlockWheel()` first. `turn` can only turn the robot after that.
- It is recommended to wait at least 200 ms after unlocking before sending a move or turn: a `turn` sent right after `unlockWheel()` does nothing, while one sent after a 200 ms wait turns the robot.
- It is recommended to make sure the robot is not charging before you unlock. After unlocking, a robot that is still on the charging dock or plugged into a power cable risks hitting something or pulling on the cable when it moves.
- Lock the wheels again when you finish moving. If the app exits after unlocking without locking, the system does not lock them back, and later other apps can turn the robot without unlocking. Call `lockWheel()` to lock them again.
- If you call `turn()` while the wheels are locked, the robot does not move and the app gets no error. Calling `move()` while locked is the same: no movement, no error.
- When the robot is **powered over USB, it locks the wheels automatically**.

## Android

Prerequisite: `mRobot` has been created as in SKILL.md "Quick start: Android", and `onWikiServiceStart()` has been received.

### Unlock, turn for three seconds, stop

1. Call `unlockWheel()`.
2. After 0.3 seconds, call `turn(10f)`. The robot starts turning and the method returns immediately. After unlocking you must wait a while before the robot can turn; see "Wheel lock".
3. Three seconds later, call `turn(0f)`. The robot stops.
4. When leaving the screen (`onPause()`), also send 0, then call `lockWheel()` to lock the wheels. This prevents the robot from continuing to move after the app is switched away, and prevents other apps from moving it without unlocking.

```java
Handler handler = new Handler(Looper.getMainLooper());
mRobot.unlockWheel();
// After unlocking, wait before sending turn; see "Wheel lock" for how long
handler.postDelayed(() -> mRobot.turn(10f), 300);   // about 9.5 degrees per second, toward the robot's left
handler.postDelayed(() -> mRobot.turn(0f), 3300);   // send 0 to stop turning

@Override
protected void onPause() {
    mRobot.turn(0f);
    mRobot.move(0f);
    mRobot.lockWheel();   // if you don't lock them again, the wheels stay unlocked after the app exits
    super.onPause();
}
```

### Moving forward and backward

```java
mRobot.move(0.05f);   // forward, very slow
// ... time it yourself ...
mRobot.move(0f);      // stop
```

To move backward, send a negative value, for example `mRobot.move(-0.05f)`.

## Unity



Prerequisite: the scene already has the `NuwaBootstrap` from SKILL.md "Quick start: Unity".

The example below does three things:

- When the service is ready, unlocks the wheels, turns for three seconds, then stops.
- Also stops when the component is disabled.
- In `OnApplicationPause(true)`, while the SDK is still ready, stops and re-locks the wheels. This handles switching to another app. `OnApplicationPause(true)` is called when switching to another app, and at that point the SDK is still ready and commands can still be sent; see below.

When the HOME key is pressed, the package releases the SDK first, so the cleanup in the example's `OnApplicationPause(true)` comes too late to re-lock the wheels; see "Stopping and re-locking when the app leaves" below.

```csharp
using System.Collections;
using UnityEngine;

public class MoveDemo : MonoBehaviour
{
    bool started;
    bool moving;
    bool wheelUnlocked;
    Coroutine routine;

    void Update()
    {
        if (NuwaBootstrap.Ready && !started)
        {
            started = true;
            routine = StartCoroutine(TurnForThreeSeconds());
        }
    }

    IEnumerator TurnForThreeSeconds()
    {
        Nuwa.UnlockWheel();   // while the wheels are locked, a turn command does nothing and reports no error
        wheelUnlocked = true;
        yield return new WaitForSeconds(0.3f);   // wait after unlocking before sending; see "Wheel lock" for how long
        moving = true;
        Nuwa.SetTurn(10f);    // about 10 degrees per second (turn(10) is about 9.5 degrees per second)
        yield return new WaitForSeconds(3f);
        StopAll();
    }

    // Always send 0 to stop
    void StopAll()
    {
        // Stop the coroutine first: if the app is switched away within 0.3 seconds of unlocking, switching back will not resume sending the turn
        if (routine != null)
        {
            StopCoroutine(routine);
            routine = null;
        }
        if (moving)
        {
            moving = false;
            Nuwa.SetTurn(0f);
            Nuwa.SetMove(0f);
        }
        if (wheelUnlocked)
        {
            wheelUnlocked = false;
            Nuwa.LockWheel();   // if you don't lock them again, the wheels stay unlocked after the app exits
        }
    }

    // When switching to another app, stop and re-lock the wheels yourself
    void OnApplicationPause(bool pauseStatus)
    {
        if (!pauseStatus || !NuwaBootstrap.Ready) return;
        StopAll();
    }

    void OnDisable()
    {
        StopAll();
    }
}
```

### Notes for writing Unity code

- Mind the capitalization of method names: unlock is `Nuwa.UnlockWheel()` (lowercase L). The `UnLockWheel` in older documentation does not exist and fails to compile if copied.
- In the Unity Editor, these methods only print a log and the robot does not move.
- `Nuwa.SetMove` and `Nuwa.SetTurn` do not range-check their parameters. For turn rates and the recommended upper limit, see "Parameter units and ranges" above.
- This example does not subscribe to any robot events, so it does not need `NuwaBootstrap.RunOnMainThread`.

### Stopping and re-locking when the app leaves

When switching to another app, stop and re-lock the wheels yourself in `OnApplicationPause(true)`, as the example above does.

- When the **HOME key** is pressed, the package's Activity automatically sends stop commands of move 0 and turn 0. Only the HOME key triggers this; switching to recent tasks does not.
- `OnApplicationPause(true)` is called when switching to another app: switching away from recent tasks calls it as soon as you press the recent-tasks key, and launching another app from code calls it too. `SetTurn(0)` and `LockWheel()` sent there both take effect in time, and the robot stops and locks within 1 second.
- If the app has called `Nuwa.UnlockWheel()` and never called `Nuwa.LockWheel()` afterward, the `NuwaPlugins.aar` bundled with this package stops movement first and then re-locks the wheels when it cleans up on the HOME key or on `Nuwa.ExitGame()` (afterward, other apps would not be able to turn the robot with `turn(10)` unless they unlock the wheels first). On the HOME key the app has no time to call `LockWheel()` itself, so the package does this step.
- The example's `StopAll()` re-locks whenever the wheels were unlocked, whether or not the robot was turning, and also stops a coroutine that has not finished: if you switch away from the app within 0.2 seconds of unlocking and later return, the robot does not start turning.

## Limitations and known behavior

- **Wait for the service to be ready**: it is recommended to call these only after receiving `onWikiServiceStart()`.
- **Stop turning only with `turn(0)`**: if you call another "stop turning" method while the robot is turning, it keeps turning at the same speed; only `turn(0)` stops it. Stop forward and backward movement with `move(0)` too; the robot stops immediately after it is sent.
- **Using `move` and `turn` together**: send 0 for both when you want to stop. If both are sent at the same time, the robot turns while moving.
- **Behavior on hitting obstacles or drops**: this document does not cover it. It is recommended to move the robot on flat, open ground.
