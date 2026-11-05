# 移動與轉向

讓機器人用輪子前進、後退、原地轉向，以及鎖定、解鎖輪子。

## 支援的方法

下表是這個功能能用的全部方法。表外的方法不在支援範圍內，不應使用；特別是 Unity 套件裡名稱結尾是 `Ex` 的移動、轉向方法（例如 `StopTurnEx()`），不應使用。

| 要做的事 | Android（`NuwaRobotAPI`） | Unity（`Nuwa`） |
|---|---|---|
| 前進、後退（持續移動，直到你停止） | `move(float direction_speed)` | `Nuwa.SetMove(float move_value)` |
| 轉向（持續轉，直到你停止） | `turn(float angle_speed)` | `Nuwa.SetTurn(float turn_value)` |
| 停止移動 | `move(0f)` | `Nuwa.SetMove(0f)` |
| 停止轉向 | `turn(0f)` | `Nuwa.SetTurn(0f)` |
| 鎖定輪子 | `lockWheel()` | `Nuwa.LockWheel()` |
| 解鎖輪子 | `unlockWheel()` | `Nuwa.UnlockWheel()` |

`move` 和 `turn` 設定的是速度，不是距離。送出後機器人會一直照這個速度動，直到你送 0 或別的值。SDK 沒有「走完了」的回呼，要走多久由你的程式自己計時。

### 參數的單位與範圍

建議從小的值開始：`turn` 例如 10，`move` 例如 0.05，並先確認周圍沒有東西。轉得越快越容易撞到東西。`turn` 建議不超過 100。

**`turn`**

- 單位是度／秒。
- 方向：正值從上往下看是逆時針，也就是往機器人自己的左邊轉（`turn(20)`）。SDK 說明對正值是左轉還是右轉寫得不一致。第一次用時先用小的值試轉，看機器人往哪邊，再決定程式的正負號。
- `turn(10)` 約每秒轉 9.5 度。

下表是 NB3 上量到的轉速。輸入超過 100 仍會轉、不會報錯，速度會再變快，但約每秒 150 度就到頂。

| 輸入 | 每秒轉的角度 |
|---|---|
| `turn(30)` | 最快約 37～41 度，正負兩個方向一樣 |
| `turn(50)` | 約 71～74 度，正負兩個方向一樣 |
| `turn(100)` | 約 84～99 度 |
| `turn(200)` | 約 113～151 度 |
| `turn(-300)` | 約 128～152 度，和 200 差不多，接近上限 |

送 `turn(0)` 後 1 秒內停下，停之前會再滑 17～38 度（`turn(100)` 到 `turn(-300)`）。

**`move`**

- 單位：SDK 註解寫 cm/sec，但這段註解列的範圍是 ±0.2 到 ±0.3，數量級對不上公分；舊版公開文件寫公尺／秒，較合理。
- 方向：正值是前進、負值是後退。
- `move(0.05)`、`move(0.1)` 都走得動，0.1 比 0.05 快。`move(0.1)` 走 3 秒約前進 30～40 公分，跟公尺／秒相符。

## 輪子鎖定

移動或轉向前要先解鎖輪子，用完再鎖回去。

- 要讓機器人動，先呼叫 `unlockWheel()`，之後 `turn` 才轉得動。
- 建議解鎖後等 200 ms 以上，再送移動或轉向：`unlockWheel()` 之後馬上送 `turn` 不會動，等 200 ms 再送就轉得動。
- 建議先確認機器人沒有在充電，再解鎖。解鎖後，機器人若還在充電座上或接著電源線，動起來有撞到或拉扯線材的風險。
- 用完移動應主動再鎖回去。解鎖後沒鎖回就結束 app，系統不會自動鎖回，之後別的 app 不解鎖也轉得動；呼叫 `lockWheel()` 才鎖回。
- 輪子鎖著的時候呼叫 `turn()`，機器人不會動，app 也收不到任何錯誤。鎖著時呼叫 `move()` 也一樣不動、不報錯。
- 機器人**接 USB 供電時會自動鎖住輪子**。

## Android

前提：已照 SKILL.md「快速上手：Android」建立 `mRobot`，而且已經收到 `onWikiServiceStart()`。

### 解鎖、轉三秒、停止

1. 呼叫 `unlockWheel()`。
2. 等 0.3 秒後呼叫 `turn(10f)`。機器人開始轉，方法馬上返回。解鎖後要等一段時間才轉得動，見「輪子鎖定」一節。
3. 再過三秒呼叫 `turn(0f)`。機器人停下來。
4. 離開畫面時（`onPause()`）也送 0，再呼叫 `lockWheel()` 鎖回輪子，避免 app 被切走後機器人繼續動，或別的 app 不解鎖就能讓它動。

```java
Handler handler = new Handler(Looper.getMainLooper());
mRobot.unlockWheel();
// 解鎖後先等再送 turn，等多久見「輪子鎖定」一節
handler.postDelayed(() -> mRobot.turn(10f), 300);   // 約每秒 9.5 度，往機器人的左邊轉
handler.postDelayed(() -> mRobot.turn(0f), 3300);   // 停止轉向要送 0

@Override
protected void onPause() {
    mRobot.turn(0f);
    mRobot.move(0f);
    mRobot.lockWheel();   // 不鎖回的話，結束 app 後輪子一直是解鎖的
    super.onPause();
}
```

### 前進與後退

```java
mRobot.move(0.05f);   // 前進，速度很小
// ... 自己計時 ...
mRobot.move(0f);      // 停止
```

後退送負值，例如 `mRobot.move(-0.05f)`。

## Unity



前提：場景裡已經有 SKILL.md「快速上手：Unity」的 `NuwaBootstrap`。

下面的例子做三件事：

- 服務就緒後解鎖輪子、轉三秒、停止。
- 元件停用時也停止。
- 在 `OnApplicationPause(true)` 裡、SDK 仍就緒的情況下，停止並鎖回輪子，用來處理切到別的 app 的情況。切到別的 app 時會呼叫 `OnApplicationPause(true)`，這時 SDK 仍就緒、指令送得出去，見下方。

按 HOME 鍵時，套件會先釋放 SDK，例子裡 `OnApplicationPause(true)` 的收尾來不及鎖回輪子，見下方「離開 app 時的停止與鎖回」。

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
        Nuwa.UnlockWheel();   // 輪子鎖著時，轉向指令不會有任何反應也不會報錯
        wheelUnlocked = true;
        yield return new WaitForSeconds(0.3f);   // 解鎖後先等再送，等多久見「輪子鎖定」一節
        moving = true;
        Nuwa.SetTurn(10f);    // 約每秒 10 度（turn(10) 約每秒 9.5 度）
        yield return new WaitForSeconds(3f);
        StopAll();
    }

    // 停止一律送 0
    void StopAll()
    {
        // 先停掉協程：解鎖後 0.3 秒內切走時，切回來也不會接著送轉向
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
            Nuwa.LockWheel();   // 不鎖回的話，結束 app 後輪子一直是解鎖的
        }
    }

    // 切到別的 app 時，自己停止並鎖回輪子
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

### 寫 Unity 程式時要注意

- 方法名稱要注意大小寫：解鎖是 `Nuwa.UnlockWheel()`（L 小寫）。舊版文件寫的 `UnLockWheel` 不存在，照抄會編譯失敗。
- 在 Unity Editor 裡執行時，這些方法只印 log，機器人不會動。
- `Nuwa.SetMove` 和 `Nuwa.SetTurn` 的參數不會被檢查範圍。轉速和建議上限見上方「參數的單位與範圍」。
- 這個例子沒有訂閱機器人的事件，所以用不到 `NuwaBootstrap.RunOnMainThread`。

### 離開 app 時的停止與鎖回

切到別的 app 時，要像上面的例子一樣，在 `OnApplicationPause(true)` 裡自己停止並鎖回輪子。

- 按下 **HOME 鍵**時，套件的 Activity 會自動送出移動 0、轉向 0 的停止指令。只有 HOME 鍵會觸發；切到最近任務不會。
- 切到別的 app 時會呼叫 `OnApplicationPause(true)`：從最近任務切走時，按下最近任務鍵就會呼叫；用程式開別的 app 也會。在裡面送的 `SetTurn(0)`、`LockWheel()` 都來得及生效，機器人 1 秒內停下並鎖回。
- 若 app 呼叫過 `Nuwa.UnlockWheel()`、之後沒有 `Nuwa.LockWheel()`，本包附帶的 `NuwaPlugins.aar` 會在按 HOME 鍵或 `Nuwa.ExitGame()` 收尾時，先停止移動、再鎖回輪子（之後別的 app 不解鎖，`turn(10)` 轉不動）。按 HOME 鍵時 app 自己來不及呼叫 `LockWheel()`，所以這一步交給套件做。
- 例子的 `StopAll()` 不管有沒有在轉，只要解鎖過就鎖回，也會停掉還沒跑完的協程：解鎖後 0.2 秒內切走再切回，機器人不會開始轉。

## 限制與已知狀況

- **要等服務就緒**：建議在收到 `onWikiServiceStart()` 之後才呼叫。
- **停止轉向只用 `turn(0)`**：轉動中改呼叫別的「停止轉向」方法，機器人照原速繼續轉，只有 `turn(0)` 停得下來。停止前進、後退也用 `move(0)`，送出後機器人馬上停下來。
- **同時 `move` 和 `turn`**：要停時兩個都送 0。兩者同時送出，機器人會邊走邊轉。
- **碰到障礙、掉落時的行為**：這份文件不涵蓋。建議移動時讓機器人在平坦、空曠的地方。
