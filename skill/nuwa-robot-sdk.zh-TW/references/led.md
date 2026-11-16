# LED 燈

控制機器人身上的 LED：開關、設顏色、呼吸燈。用之前要先向系統取得 LED 的控制權，用完要交還。

## 支援的方法

下表是這個功能能用的全部方法。表外的方法不在支援範圍內，不應使用。

| 要做的事 | Android（`NuwaRobotAPI`） | Unity（`Nuwa`） |
|---|---|---|
| 取得 LED 控制權 | `disableSystemLED()` | `Nuwa.disableSystemLED()` |
| 交還 LED 控制權 | `enableSystemLED()` | `Nuwa.enableSystemLED()` |
| 開／關某一個燈 | `enableLed(int id, int onOff)`，`onOff` 為 1 開、0 關 | `Nuwa.enableLed(Nuwa.LEDPosition id, bool enable)` |
| 設顏色與亮度 | `setLedColor(int id, int brightness, int r, int g, int b)` | `Nuwa.setLedColor(Nuwa.LEDPosition id, Color color)` |
| 呼吸燈 | `enableLedBreath(int id, int interval, int ratio)` | `Nuwa.enableLedBreath(Nuwa.LEDPosition id, int interval, int ratio)` |

### 燈的代號

下表列出 `id` 對應哪個燈。Android 的 `id` 是數字（SDK 沒有提供常數），Unity 用列舉。

| `id` | Unity 列舉 | 位置 |
|---|---|---|
| 1 | `Nuwa.LEDPosition.Head` | 臉兩側 |
| 2 | `Nuwa.LEDPosition.Chest` | 胸前 |
| 3 | `Nuwa.LEDPosition.RightHand` | 機器人的右手 |
| 4 | `Nuwa.LEDPosition.LeftHand` | 機器人的左手 |

Unity 的 `LEDPosition` 列舉值就是這四個數字。

### 參數範圍

- `brightness`、`r`、`g`、`b`：各 0 到 255。`brightness` 設 20 時燈明顯變暗。
- `interval`、`ratio`：SDK 註解只說 `interval` 是呼吸間隔，沒有說明 `ratio`，也沒寫範圍。舊版公開文件寫兩者各 0 到 15。下面是 NB3 胸前燈的結果：
  - `(3, 3)`：慢慢呼吸。
  - `ratio` 是 1 時燈很暗（`(1, 1)`、`(12, 1)`），12、15 時很亮（`(1, 12)`、`(15, 15)`），看起來 `ratio` 影響亮度。
  - `interval` 越大呼吸越慢：`(15, 15)` 比 `(1, 15)` 慢。
- Unity：`Color` 轉成 0 到 255 的整數後送出，其中 alpha 會轉成 `brightness`。要亮的話，alpha 給 1（`Color.green` 這類內建顏色的 alpha 本來就是 1）。NB3 胸前燈 alpha 設 0 時不亮，設 0.1 時會亮。

## 完整流程：取得控制權、使用、交還

控制 LED 的完整流程有三步。離開畫面時請完成第三步（交還），否則燈會停在 app 設的狀態，見下方「不交還會怎樣」。

1. **取得控制權**：呼叫 `disableSystemLED()`。沒呼叫就設胸前燈紅色，燈不會變紅。
2. **使用**：對要用的燈呼叫 `enableLed(id, 1)` 打開，再用 `setLedColor` 設顏色，或用 `enableLedBreath` 讓它呼吸。沒呼叫 `enableLed(id, 1)`、只呼叫 `setLedColor` 也會亮。
3. **交還控制權**：對 LED 1 到 4 各呼叫 `enableLed(id, 0)`，再呼叫 `enableSystemLED()`。建議放在 `onPause()`。

### 不交還會怎樣

呼叫 `disableSystemLED()` 取得控制權後，如果沒有交還，LED 會一直停在你設的狀態，要等回到首頁才會恢復：切到別的 app 時如此，你的 app 結束了也一樣。

## Android

前提：已照 SKILL.md「快速上手：Android」建立 `mRobot`，而且已經收到 `onWikiServiceStart()`。

下面的例子在畫面回到前景且服務就緒時，把臉兩側設成綠色、胸前設成藍色呼吸；離開畫面時交還。

```java
private boolean serviceReady;
private boolean ledHeld;

// 在 onWikiServiceStart() 裡設 serviceReady = true 並呼叫 takeOverLed()
// 在 onResume() 裡：if (serviceReady) takeOverLed();

private void takeOverLed() {
    if (ledHeld) return;
    ledHeld = true;

    mRobot.disableSystemLED();              // 1. 取得控制權

    mRobot.enableLed(1, 1);                 // 2. 臉兩側：打開、綠色
    mRobot.setLedColor(1, 255, 0, 255, 0);  //    亮度 255，R=0 G=255 B=0

    mRobot.enableLed(2, 1);                 //    胸前：打開、藍色、呼吸
    mRobot.setLedColor(2, 255, 0, 0, 255);
    mRobot.enableLedBreath(2, 3, 3);        //    (3, 3) 慢慢呼吸；ratio 越大越亮
}

private void giveBackLed() {
    if (!ledHeld) return;
    ledHeld = false;

    for (int id = 1; id <= 4; id++) {
        mRobot.enableLed(id, 0);            // 3. 四個燈都關掉
    }
    mRobot.enableSystemLED();               //    再交還控制權
}

@Override
protected void onPause() {
    giveBackLed();
    super.onPause();
}
```

- 這些方法都是非同步的，呼叫後馬上返回，指令照呼叫順序送出。
- 沒有回呼告訴你燈有沒有真的亮。

## Unity

前提：場景裡已經有 SKILL.md「快速上手：Unity」的 `NuwaBootstrap`。

下面的例子在服務就緒、app 在前景時拿到控制權並點燈；元件停用時交還；app 被切到背景時，在 `OnApplicationPause(true)` 裡自己交還。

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

    bool holding; // 目前是否持有 LED 控制權

    void Update()
    {
        // 服務就緒、還沒拿控制權時才拿
        if (NuwaBootstrap.Ready && !holding)
        {
            TakeOver();
        }
    }

    void TakeOver()
    {
        holding = true;

        Nuwa.disableSystemLED();                                 // 1. 取得控制權
        Nuwa.enableLed(Nuwa.LEDPosition.Head, true);             // 2. 打開要用的燈
        Nuwa.setLedColor(Nuwa.LEDPosition.Head, Color.green);    // 3. 設顏色（alpha 當亮度）

        Nuwa.enableLed(Nuwa.LEDPosition.Chest, true);
        Nuwa.setLedColor(Nuwa.LEDPosition.Chest, Color.blue);
        Nuwa.enableLedBreath(Nuwa.LEDPosition.Chest, 3, 3);      // 呼吸燈：(3, 3) 慢慢呼吸
    }

    // 離開前把四個燈都關掉，再把控制權交還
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

    // 切到別的 app 時，套件不會自動交還，要自己交還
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

- 這個例子沒有訂閱機器人的事件，所以用不到 `NuwaBootstrap.RunOnMainThread`。若你在機器人事件（例如觸碰）裡改 LED，事件不在 Unity 主執行緒上，建議先用 `NuwaBootstrap.RunOnMainThread(...)` 丟回主執行緒再呼叫。
- 在 Unity Editor 裡執行時，這些方法只印 log，不會有任何燈亮。
- 套件的 Activity 在按下 **HOME 鍵**時，會自動關掉四個燈並交還控制權。但只有 HOME 鍵會觸發，切到最近任務不會觸發，而「不交還會怎樣」一節的問題，正是切 app 時沒交還。所以要像例子一樣在 `OnApplicationPause(true)` 裡自己交還 LED。切到別的 app 時 Unity 會呼叫 `OnApplicationPause(true)`，在裡面交還後，燈會恢復成系統預設。

## 限制與已知狀況

- **要等服務就緒**：建議在收到 `onWikiServiceStart()` 之後才呼叫。
- **別的 app 同時要用 LED**：兩個 app 都呼叫 `disableSystemLED()` 設胸前燈時，最後設定的那個 app 的顏色有效，在背景的 app 也蓋得掉前景 app 的顏色。兩個 app 都呼叫 `enableSystemLED()` 交還之後，燈還停在最後設定的顏色，約 6 秒內沒有變回系統的燈。
- **機型差異**：舊版公開文件寫過「部分機型的臉部與胸前燈不支援呼吸模式」。
