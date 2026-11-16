# Camera recognition

Camera recognition supports only face tracking (finding where a face is on the screen). Face recognition (identifying who the person is) and other camera features are out of scope.


## Supported methods

Android camera recognition uses only the four items in the table below; for methods outside the table, follow [SKILL.md "Scope of support"](../SKILL.md#scope-of-support).

| Task | Android |
|---|---|
| Create the camera SDK | `new CameraSDK(Context)`; the class is `com.nuwarobotics.service.camera.sdk.CameraSDK`, in `cameraservice-sdk` of the Android SDK |
| Start recognition | `register(CameraSDKCallback cb, int type, String packageName)`; pass your own app's package name as `packageName` |
| Stop recognition | `unregister(String packageName)` |
| Receive results | `CameraSDKCallback`: `onConnected(boolean)`, `onOutput(Map<Integer, OutputData>)` |

- `CameraSDKCallback` also requires implementing `onPictureTaken(String)`; leave it empty.
- On Android, pass `com.nuwarobotics.service.camera.common.Constants.FACE_TRACK` as `type`; its value is 4.
- The fields of `com.nuwarobotics.service.camera.sdk.OutputData` are `id` (the type value above), `processTime`, `data` (a JSON string), and `frameId`.

## Android

Below is an Activity snippet based on the interface above; merge it into the same-named lifecycle methods of your own app.

After starting face tracking with `register(callback, Constants.FACE_TRACK, package name)`, you receive `onOutput` every frame, whether or not a face is in front of the camera; after `unregister` you no longer receive it.

```java
import android.util.Log;
import com.nuwarobotics.service.camera.common.Constants;
import com.nuwarobotics.service.camera.sdk.CameraSDK;
import com.nuwarobotics.service.camera.sdk.OutputData;
import java.util.Map;

// Put this in your own Activity class.
private CameraSDK camera;

private final CameraSDK.CameraSDKCallback cameraCallback =
        new CameraSDK.CameraSDKCallback() {
    @Override
    public void onConnected(boolean connected) {
        Log.d("CameraDemo", "Camera service connected=" + connected);
    }

    @Override
    public void onOutput(Map<Integer, OutputData> outputs) {
        if (outputs == null) return;
        // No face: the Map is empty (no FACE_TRACK entry). Still notify the screen so it clears the previous box.
        OutputData track = outputs.get(Constants.FACE_TRACK);
        final String json = (track == null) ? null : track.data;
        runOnUiThread(() -> Log.d("CameraDemo",
                json == null ? "No face" : "Face tracking=" + json));
    }

    @Override
    public void onPictureTaken(String path) {
        // Required by the interface; the photo feature is not used here.
    }
};

@Override
protected void onResume() {
    super.onResume();
    camera = new CameraSDK(this);
    camera.register(cameraCallback, Constants.FACE_TRACK, getPackageName());
}

@Override
protected void onPause() {
    // Whether to stop depends only on whether the SDK was created, not on whether a face is present right now.
    if (camera != null) {
        camera.unregister(getPackageName());
        camera = null;
    }
    super.onPause();
}
```

## Unity

The Unity package already wraps starting and stopping face tracking: `Nuwa.startRecognition(Nuwa.NuwaRecognition.FACE_TRACK)` and `Nuwa.stopRecognition()`.

### Events and codes

Unity receives results through the event below.

| Event | What it receives |
|---|---|
| `Nuwa.onTrack` | Face tracking, `Nuwa.TrackData[]`; `null` when there is no face |

- Do not pass Unity's number directly to Android `register`: Unity's enum `Nuwa.NuwaRecognition.FACE_TRACK` is 2, which differs from Android's `Constants.FACE_TRACK` (4); the Java side converts it.
- Before doing coordinate math, parse `x`, `y`, `width` and `height` into numbers: in the package, these four fields of `Nuwa.TrackData` are `string`.

### Start, receive events, stop

Below is a minimal example. Prerequisite: the scene already has the `NuwaBootstrap` from [SKILL.md "Quick start: Unity"](../SKILL.md#quick-start-unity); the example uses its `Ready` to wait for the service to be ready, and uses `RunOnMainThread` to hand events back to the Unity main thread.

```csharp
using UnityEngine;

public class FaceTrackDemo : MonoBehaviour
{
    bool started;

    void OnEnable()
    {
        Nuwa.onTrack += OnTrack;
    }

    void Update()
    {
        if (!NuwaBootstrap.Ready)
        {
            started = false;
            return;
        }
        if (!started)
        {
            Nuwa.startRecognition(Nuwa.NuwaRecognition.FACE_TRACK);
            started = true;
        }
    }

    void OnTrack(Nuwa.TrackData[] faces)
    {
        NuwaBootstrap.RunOnMainThread(() =>
        {
            if (this == null || !isActiveAndEnabled) return;
            // Handle null too: hide the box or update the "no face" state.
            Debug.Log(faces == null ? "No face" : "Face count=" + faces.Length);
        });
    }

    void OnDisable()
    {
        Nuwa.onTrack -= OnTrack;
        // Stop whether or not a face is present right now.
        // If Ready is already false after HOME is pressed, the package has already shut down; do not call it again.
        if (NuwaBootstrap.Ready) Nuwa.stopRecognition();
        started = false;
    }
}
```

## Face tracking data and screen coordinates

Face tracking coordinates are based on the camera frame of 640×480 pixels, with the origin at the top left.

- An example record: `{"height":122,"width":122,"x":283,"y":206}`.
- When there is no face, the app is still called every frame: Android `onOutput` receives an empty `Map` (no `FACE_TRACK` entry), and Unity `onTrack` receives `null`. The app can use this to tell that the face is gone.
- Events arrive on the Android main thread, which is different from the Unity main thread; before touching Unity UI, Transforms or other objects, hand the work to `NuwaBootstrap.RunOnMainThread`.

To convert to screen coordinates: scale the box proportionally and center it, mirror x left-right, and flip y into upward-pointing UI coordinates. Let `s=min(screen width/640, screen height/480)` and `offset=(screen size-(640,480)*s)/2`; then `screen x=offset x+(640-center x)*s` and `screen y=offset y+(480-center y)*s`, and width and height are also multiplied by `s`. Do not scale x and y by different factors, and do not hardcode 1024×600.

The method below writes the conversion above in a copy-ready form. Put it inside a MonoBehaviour class. When using it:

- The parent of `box` must be a `RectTransform`.
- Set the box's anchor to bottom-left and its pivot to the center of the box.
- It uses the parent's UI size, so it works with Canvas scaling.
- Call it on the Unity main thread.

```csharp
using System.Globalization;
using UnityEngine;

static bool TryNumber(string text, out float value)
{
    return float.TryParse(text, NumberStyles.Float,
        CultureInfo.InvariantCulture, out value);
}

// Put this in your own MonoBehaviour class; face is the tracking record currently received.
static void PlaceFaceBox(RectTransform box, Nuwa.TrackData face)
{
    if (!TryNumber(face.x, out float x) ||
        !TryNumber(face.y, out float y) ||
        !TryNumber(face.width, out float width) ||
        !TryNumber(face.height, out float height)) return;

    Vector2 area = ((RectTransform)box.parent).rect.size;
    float s = Mathf.Min(area.x / 640f, area.y / 480f);
    Vector2 offset = (area - new Vector2(640f, 480f) * s) / 2f;
    Vector2 center = new Vector2(x + width / 2f, y + height / 2f);
    box.anchorMin = box.anchorMax = Vector2.zero;
    box.pivot = new Vector2(0.5f, 0.5f);
    box.anchoredPosition = offset +
        new Vector2(640f - center.x, 480f - center.y) * s;
    box.sizeDelta = new Vector2(width, height) * s;
}
```

## Limitations and known behavior

### Input focus handling after the camera starts

The camera service adds a 1×1 overlay window and takes focus; Unity UI ignores touches after it loses focus, so buttons on the screen temporarily cannot be pressed.

- Unity's workaround is to set the EventSystem's focus back when focus is lost. Attach the code below to an object in the scene that stays active.

```csharp
using UnityEngine;
using UnityEngine.EventSystems;

public class CameraUIFocus : MonoBehaviour
{
    void LateUpdate()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        var es = EventSystem.current;
        if (es != null && !es.isFocused)
            es.SendMessage("OnApplicationFocus", true,
                SendMessageOptions.DontRequireReceiver);
#endif
    }
}
```

- A native Android app's focus is also taken by the camera service: after face tracking starts, `onWindowFocusChanged(false)` is received, with focus on `com.nuwarobotics.service.camera`; clicks on ordinary `View`s are still received; focus returns after `unregister`.
- Android apps that rely on `onWindowFocusChanged` to determine state are affected: they receive false while the camera is on.

### Stopping and leaving

Call stop when leaving, whether or not a face is in front of the camera.

- The old sample `FaceTrackSystem` stopped only when a face was visible at that moment, so End and Return could not turn off the camera when nobody was there, and it kept running in the background after leaving the scene. Your own end, return and disable handlers must call `Nuwa.stopRecognition()`, and must not use whether the tracking array or face box exists as a condition.
- Pressing HOME stops it automatically: the Unity package's `NuwaUnityPlayerActivity` calls `stopRecognition` in `onPause`, and the overlay disappears too.

### Target API

We recommend setting targetSdk to 33. When Unity's Target API was set to Automatic, it actually became 36, which made the SDK's broadcast registration throw `SecurityException` and the app failed to start. For how to set it, see [SKILL.md "Quick start: Unity"](../SKILL.md#quick-start-unity) step 2.
