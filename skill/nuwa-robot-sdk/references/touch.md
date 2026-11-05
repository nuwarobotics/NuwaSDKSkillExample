# 觸碰與人體感應

讓 app 知道有人摸了機器人的哪個部位（按下、放開、拍一下、長按），以及有沒有人靠近（人體感應，PIR）。

## 支援的方法

下表是這個功能能用的全部方法。表外的方法（包括 SDK 裡看得到的 `SENSOR_DROP`、`SENSOR_RAW_TOUCH`、`onTouchEyes`、`onRawTouch`）不在支援範圍內，不應使用。

| 要做的事 | Android（`NuwaRobotAPI`） | Unity（`Nuwa`） |
|---|---|---|
| 開啟感應器 | `requestSensor(int op)` | `Nuwa.requestSensor(int i)` |
| 關閉感應器 | `stopSensor(int op)` | `Nuwa.releaseSensor(int i)` |
| 感應器代號 | `NuwaRobotAPI.SENSOR_TOUCH`（1）、`NuwaRobotAPI.SENSOR_PIR`（2） | （Unity 沒有）；直接傳數字 1、2 |
| 註冊事件接收者 | `registerRobotEventListener(RobotEventListener)`，建議繼承 `RobotEventCallback` | （Unity 沒有）；不用註冊，直接訂閱下面的 `Nuwa` 事件 |
| 按下、放開 | `onTouchEvent(int type, int touch)` | 事件 `Nuwa.onTouchBegan`、`Nuwa.onTouchEnd`（`Action<Nuwa.TouchEventType>`） |
| 拍一下 | `onTap(int type)` | 事件 `Nuwa.onTap`（`Action<Nuwa.TouchEventType>`） |
| 長按 | `onLongPress(int type)` | 事件 `Nuwa.onLongPress`（`Action<Nuwa.TouchEventType>`） |
| 有人靠近 | `onPIREvent(int val)` | 事件 `Nuwa.onPIREvent`（`Action<int>`） |
| 部位代號 | `NuwaRobotAPI.POSITION_HEAD` 等六個常數 | 列舉 `Nuwa.TouchEventType` |

### 部位代號

下表列出事件裡的 `type` 對應機器人的哪個部位。左右是機器人自己的左右（面對機器人時正好相反）。

| 代號 | Android 常數 | Unity 列舉值 | 部位 |
|---|---|---|---|
| 1 | `POSITION_HEAD` | `Head` | 頭 |
| 2 | `POSITION_CHEST` | `Chest` | 胸 |
| 3 | `POSITION_RIGHT_HAND` | `RightHand` | 機器人的右手 |
| 4 | `POSITION_LEFT_HAND` | `LeftHand` | 機器人的左手 |
| 5 | `POSITION_LEFT_FACE` | `LeftCheck` | 機器人的左臉頰 |
| 6 | `POSITION_RIGHT_FACE` | `RightCheck` | 機器人的右臉頰 |

- 3、4 以常數名稱為準：Android 的 `POSITION_RIGHT_HAND`（3）、`POSITION_LEFT_HAND`（4）和 Unity 的 `RightHand`、`LeftHand` 名稱一致。3 是機器人的右手、4 是機器人的左手。
- Unity 列舉的名稱拼成 `LeftCheck`、`RightCheck`（不是 Cheek），照這個拼法才編得過。

## Android

前提：已照 SKILL.md「快速上手：Android」建立 `mRobot`，而且已經收到 `onWikiServiceStart()`。

### 開啟、收事件、關閉

1. 把 `onWikiServiceStart` 和觸碰事件要用的方法，寫在**同一個** `RobotEventCallback` 裡，不要另外再註冊一個，因為 `registerRobotEventListener` 只留最後註冊的那一個。
2. 在 `onWikiServiceStart()` 裡呼叫 `requestSensor`。要同時開觸碰和人體感應，用 `|` 合成一個數字，一次傳完。呼叫會馬上返回。
3. 事件進來後，用 `type` 判斷是哪個部位。
4. 離開畫面時呼叫 `stopSensor`，建議放在 `onPause()`；回到畫面時（`onResume()`）再開。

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
            Log.d("Touch", "有人拍了頭");
        }
    }

    @Override
    public void onLongPress(int type) {
        Log.d("Touch", "長按，部位=" + type);
    }

    @Override
    public void onTouchEvent(int type, int touch) {
        // touch：1 是按下，0 是放開
        Log.d("Touch", "部位=" + type + "，touch=" + touch);
    }

    @Override
    public void onPIREvent(int val) {
        // 收到事件就當作有人靠近，不要依 val 是 0 或 1 判斷
        Log.d("Touch", "有人靠近，val=" + val);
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

### 各事件什麼時候來

- `onTouchEvent`：手一碰上去就收到 `touch=1`，手離開收到 `touch=0`。
- `onTap`：按下後約 1 秒內放開，放開時收到。拍頭收到 `onTap(1)`。
- `onLongPress`：按住滿 1 秒時就收到，不用等放手。放手時只收到 `onTouchEvent(部位, 0)`，不會再收到 `onTap`。
- 一次拍一下，依序收到 `onTouchEvent(部位, 1)`、`onTouchEvent(部位, 0)`、`onTap(部位)`。
- `onPIREvent`：把「收到事件」當作有人在，不應靠 `val` 的值分辨。SDK 註解寫「偵測到時 0 和 1 會同時送出」；有人在機器人前面時，約每 3.2 秒收到一組，先 `1`、10～100 ms 後 `0`；人一直在前面就一直送。

### 事件不在主執行緒

`onTouchEvent`、`onPIREvent` 和 `onTap`、`onLongPress` 都是在 SDK 的背景執行緒上呼叫。要改畫面、跳 Toast 時，用 `runOnUiThread(...)` 丟回主執行緒。

## Unity

前提：場景裡已經有 SKILL.md「快速上手：Unity」的 `NuwaBootstrap`。下面的例子在服務就緒時開啟觸碰和人體感應，收到事件就印 log，停用時關閉。

```csharp
using UnityEngine;

public class TouchDemo : MonoBehaviour
{
    // Nuwa 沒有提供感應器常數。這兩個值和 Android 的 SENSOR_TOUCH、SENSOR_PIR 相同。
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
        // 服務就緒（含服務重啟後再次就緒）時，一次要完整的感應器組合
        bool ready = NuwaBootstrap.Ready;
        if (ready && !wasReady)
        {
            Nuwa.requestSensor(SensorTouch | SensorPir);
        }
        wasReady = ready;
    }

    // 以下事件都不在 Unity 主執行緒上送進來，先丟回主執行緒再處理
    void OnTouchBegan(Nuwa.TouchEventType part)
    {
        NuwaBootstrap.RunOnMainThread(() => Debug.Log("按下：" + part));
    }

    void OnTouchEnd(Nuwa.TouchEventType part)
    {
        NuwaBootstrap.RunOnMainThread(() => Debug.Log("放開：" + part));
    }

    void OnTap(Nuwa.TouchEventType part)
    {
        NuwaBootstrap.RunOnMainThread(() => Debug.Log("拍一下：" + part));
    }

    void OnLongPress(Nuwa.TouchEventType part)
    {
        NuwaBootstrap.RunOnMainThread(() => Debug.Log("長按：" + part));
    }

    void OnPir(int value)
    {
        // 收到事件就當作有人靠近，不要依 value 是 0 或 1 判斷
        NuwaBootstrap.RunOnMainThread(() => Debug.Log("有人靠近（PIR value=" + value + "）"));
    }
}
```

- 事件在 `OnEnable` 訂閱、`OnDisable` 取消。事件是靜態的，不取消的話，物件被銷毀後還會被呼叫。
- 例子的 `OnDisable` 呼叫 `releaseSensor(1 | 2)`，會關掉整個 app 的觸碰，別的腳本還在等觸碰事件也收不到；要再呼叫一次 `Nuwa.requestSensor(1 | 2)` 才會恢復。
- `Nuwa.requestSensor(1 | 2)` 對應 Android 的 `requestSensor(SENSOR_TOUCH | SENSOR_PIR)`；`Nuwa.releaseSensor` 對應 `stopSensor`。
- 應自己呼叫 `Nuwa.requestSensor`，不要依賴套件自動開的那一次。
  - Unity 套件在服務就緒時會自己開啟觸碰（等於先呼叫過 `requestSensor(1)`），並在 `Nuwa.release()` 時關閉。
  - NB3：服務就緒後，機器人服務收到這個開啟指令，拍頭時頭部燈也有亮，Unity app 卻收不到任何觸碰事件；app 自己呼叫 `Nuwa.requestSensor(1 | 2)` 之後才收到。
- 在 Unity Editor 裡執行時，不會收到任何觸碰或人體感應事件，只會印 log。
- 每次觸碰，Unity 套件會在 console 印紅色的錯誤訊息（`OnTOuchEvent : 部位, touch`，在 logcat 是 `E Unity`），按下、放開各一行。這是套件自己印的，不代表你的程式出錯。

## 限制與已知狀況

- **要等服務就緒**：建議在收到 `onWikiServiceStart()` 之後才呼叫 `requestSensor`。
- **兩次 `requestSensor` 不會互相取代**：先開 `SENSOR_TOUCH | SENSOR_PIR`，再單獨 `requestSensor(SENSOR_TOUCH)`，人體感應照樣進來。要關掉某一種，用 `stopSensor` 傳那一種。
- **關閉時傳的值**：關閉用 `stopSensor` 並傳要關的組合；`stopSensor(SENSOR_TOUCH | SENSOR_PIR)` 之後兩種事件都停了。不建議傳 `SENSOR_NONE`（0）給 `stopSensor`（舊版公開文件有這個寫法），0 當遮罩的意思不清楚。
- **長按與拍一下的 1 秒門檻**：是 SDK 內部固定值，沒有公開的設定方法。
- **離開畫面時要關**：app 不在畫面上時仍開著感應器，有人摸機器人還是會有事件進來（按 HOME 鍵回首頁後拍頭，app 照樣收到 `onTouchEvent`）。建議在 `onPause()` 關。
