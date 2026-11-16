# 相機辨識

相機辨識只支援臉部追蹤（找出臉在畫面上的位置）。臉部辨識（判斷是哪個人）等其他相機功能不在支援範圍內。


## 支援的方法

Android 相機辨識只使用下表四個項目；表外方法依 [SKILL.md「支援範圍」](../SKILL.md#支援範圍) 處理。

| 要做的事 | Android |
|---|---|
| 建立相機 SDK | `new CameraSDK(Context)`；類別是 `com.nuwarobotics.service.camera.sdk.CameraSDK`，位於 Android SDK 的 `cameraservice-sdk` |
| 開始辨識 | `register(CameraSDKCallback cb, int type, String packageName)`；`packageName` 傳自己 app 的套件名稱 |
| 停止辨識 | `unregister(String packageName)` |
| 接收結果 | `CameraSDKCallback`：`onConnected(boolean)`、`onOutput(Map<Integer, OutputData>)` |

- `CameraSDKCallback` 還要求實作 `onPictureTaken(String)`，留空即可。
- Android 的 `type` 傳 `com.nuwarobotics.service.camera.common.Constants.FACE_TRACK`，值是 4。
- `com.nuwarobotics.service.camera.sdk.OutputData` 的欄位是 `id`（上面的 type 值）、`processTime`、`data`（JSON 字串）、`frameId`。

## Android

下面是依上述介面整理的 Activity 片段，需合併到自己 app 的同名生命週期方法。

用 `register(callback, Constants.FACE_TRACK, 套件名稱)` 開始臉部追蹤後，鏡頭前有臉時會持續收到 `onOutput`；`unregister` 之後就不再收到。

```java
import android.util.Log;
import com.nuwarobotics.service.camera.common.Constants;
import com.nuwarobotics.service.camera.sdk.CameraSDK;
import com.nuwarobotics.service.camera.sdk.OutputData;
import java.util.Map;

// 放在自己的 Activity 類別裡。
private CameraSDK camera;

private final CameraSDK.CameraSDKCallback cameraCallback =
        new CameraSDK.CameraSDKCallback() {
    @Override
    public void onConnected(boolean connected) {
        Log.d("CameraDemo", "相機服務已連線=" + connected);
    }

    @Override
    public void onOutput(Map<Integer, OutputData> outputs) {
        if (outputs == null) return;
        // 沒有臉時 Map 是空的（沒有 FACE_TRACK 這一筆），仍要通知畫面清掉上一個方框。
        OutputData track = outputs.get(Constants.FACE_TRACK);
        final String json = (track == null) ? null : track.data;
        runOnUiThread(() -> Log.d("CameraDemo",
                json == null ? "沒有臉" : "臉部追蹤=" + json));
    }

    @Override
    public void onPictureTaken(String path) {
        // 介面要求實作；這裡不用拍照功能。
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
    // 是否停止只看有沒有建立 SDK，不看當下有沒有臉。
    if (camera != null) {
        camera.unregister(getPackageName());
        camera = null;
    }
    super.onPause();
}
```

## Unity

Unity 套件已包好臉部追蹤的開始與停止：`Nuwa.startRecognition(Nuwa.NuwaRecognition.FACE_TRACK)`、`Nuwa.stopRecognition()`。

### 事件與代號

Unity 用下面的事件接收結果。

| 事件 | 收到什麼 |
|---|---|
| `Nuwa.onTrack` | 臉部追蹤，`Nuwa.TrackData[]`；沒有臉時是 `null` |

- 不要把 Unity 的數字直接傳給 Android `register`：Unity 的列舉 `Nuwa.NuwaRecognition.FACE_TRACK` 是 2，與 Android 的 `Constants.FACE_TRACK`（4）不同；Java 端會轉換。
- 做座標運算時，先把 `x`、`y`、`width`、`height` 解析成數字：`Nuwa.TrackData` 的這四個欄位在套件裡是 `string`。

### 開始、收事件、停止

下面是最小範例。前提：場景已有 [SKILL.md「快速上手：Unity」](../SKILL.md#快速上手unity) 的 `NuwaBootstrap`；範例用它的 `Ready` 等服務就緒，並用 `RunOnMainThread` 把事件交回 Unity 主執行緒。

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
            // null 也要處理：隱藏方框或更新「沒有臉」狀態。
            Debug.Log(faces == null ? "沒有臉" : "臉數=" + faces.Length);
        });
    }

    void OnDisable()
    {
        Nuwa.onTrack -= OnTrack;
        // 無論當下有沒有臉，都要停止。
        // 按 HOME 後若 Ready 已是 false，套件已收尾，不再呼叫它。
        if (NuwaBootstrap.Ready) Nuwa.stopRecognition();
        started = false;
    }
}
```

## 臉部追蹤的資料與畫面座標

臉部追蹤資料的座標以相機畫面的 640×480 像素為準，原點在左上。

- 一筆資料例如 `{"height":122,"width":122,"x":283,"y":206}`。
- 沒臉時每一幀仍會呼叫 app：Android `onOutput` 收到空的 `Map`（沒有 `FACE_TRACK` 這一筆），Unity `onTrack` 收到 `null`，app 可據此判斷臉不見了。
- 事件從 Android 主執行緒送進來，它與 Unity 主執行緒不同；要碰 Unity 的 UI、Transform 或其他物件，先交給 `NuwaBootstrap.RunOnMainThread`。

換算成畫面座標：方框應等比例縮放、置中，x 左右鏡像，y 翻成往上的 UI 座標。設 `s=min(畫面寬/640, 畫面高/480)`、`偏移=(畫面大小-(640,480)*s)/2`，則 `畫面x=偏移x+(640-中心x)*s`、`畫面y=偏移y+(480-中心y)*s`，寬高也乘 `s`；不應把 x、y 各縮放不同倍數，也不應寫死 1024×600。

下面的方法把上述換算整理成可照抄的寫法。它放進一個 MonoBehaviour 類別裡。使用時：

- `box` 的父物件需是 `RectTransform`。
- 方框的錨點設左下、中心點設在方框中央。
- 使用父物件的 UI 尺寸，可配合 Canvas 的縮放。
- 呼叫位置應在 Unity 主執行緒。

```csharp
using System.Globalization;
using UnityEngine;

static bool TryNumber(string text, out float value)
{
    return float.TryParse(text, NumberStyles.Float,
        CultureInfo.InvariantCulture, out value);
}

// 放在自己的 MonoBehaviour 類別裡；face 是目前收到的一筆追蹤資料。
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

## 限制與已知狀況

### 相機啟動後的輸入焦點處理

相機服務會加一個 1×1 的 overlay 視窗，並取得焦點；Unity UI 失去焦點後會忽略觸控，所以畫面上的按鈕會暫時按不動。

- Unity 的處理方式是失焦時把 EventSystem 的焦點設回來。下列寫法掛到場景內保持啟用的物件上。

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

- Android 原生 app 的焦點也會被相機服務取得：開始臉部追蹤後收到 `onWindowFocusChanged(false)`，焦點在 `com.nuwarobotics.service.camera`；一般 `View` 的點擊照樣收得到；`unregister` 之後焦點回來。
- 靠 `onWindowFocusChanged` 判斷狀態的 Android app 會受影響：相機開著時會收到 false。

### 停止與離開

離開時請呼叫停止，無論鏡頭前有沒有臉。

- 舊範例 `FaceTrackSystem` 只在當下看得到臉時才停止，所以沒人時 End、Return 都關不掉相機，離開場景後仍在背景執行。自己的結束、返回與停用處理要呼叫 `Nuwa.stopRecognition()`，不能以追蹤陣列或臉框是否存在作條件。
- 按 HOME 會自動停止：Unity 套件的 `NuwaUnityPlayerActivity` 在 `onPause` 呼叫 `stopRecognition`，overlay 也會消失。

### Target API

targetSdk 建議設 33。Unity 的 Target API 設成 Automatic 時曾實際變成 36，導致 SDK 註冊廣播丟出 `SecurityException`、app 啟動失敗。設定方式見 [SKILL.md「快速上手：Unity」第 2 步](../SKILL.md#快速上手unity)。
