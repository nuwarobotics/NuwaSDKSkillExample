# 動作播放

讓機器人做預設的動作（例如揮手），動作結束會通知你的 app。

## 支援的方法

下表是這個功能能用的全部方法。表外的方法（包括 SDK 裡看得到的 `motionPrepare`、`motionSeek`、`motionPlayLocal`、`motionPlayOnSchedule`）不在支援範圍內，不應使用。

| 要做的事 | Android（`NuwaRobotAPI`） | Unity（`Nuwa`） |
|---|---|---|
| 播放一個動作 | `motionPlay(String motion, boolean show)` | `Nuwa.motionPlay(string actionName, bool autoFadein = false)` |
| 停止動作 | `motionStop(boolean hide)` | `Nuwa.motionStop()` |
| 暫停 | `motionPause()` | `Nuwa.motionPause()` |
| 繼續 | `motionResume()` | `Nuwa.motionResume()` |
| 收起動作播放時蓋在畫面上的視窗 | `hideWindow(boolean anim)` | （Unity 沒有） |
| 動作開始的通知 | `RobotEventListener.onStartOfMotionPlay(String motion)` | 事件 `Nuwa.onStartOfMotionPlay`（`Action<string>`） |
| 動作結束的通知 | `RobotEventListener.onCompleteOfMotionPlay(String motion)` | 事件 `Nuwa.onCompleteOfMotionPlay`（`Action<string>`） |
| 動作停止的通知（正常播完時會先收到，見下方步驟 3） | `RobotEventListener.onStopOfMotionPlay(String motion)` | 事件 `Nuwa.onStopOfMotionPlay`（`Action<string>`） |
| 動作出錯的通知 | `RobotEventListener.onErrorOfMotionPlay(int errorcode)` | 事件 `Nuwa.onErrorOfMotionPlay`（`Action<int>`） |

## 動作名稱

SDK 沒有附動作名稱清單。官方的[動作預覽頁](https://developer-docs.nuwarobotics.com/sdk/kebbi_motion_preview/showPic.html)列出 `666_` 開頭的預設動作，可以看每個動作的樣子；官方範例 [NuwaSDKExample](https://github.com/nuwarobotics/NuwaSDKExample) 的動作範例也用這些名稱。下面是已知的名稱：

- `666_RE_Bye`：播得出來，會收到完成通知。本文件的例子用這個。
- `888_ML_HandsUp_14`：播得出來。NB3 螢幕亮著時，收到開始、停止、完成通知；螢幕在休眠時曾收到 `onErrorOfMotionPlay(5)`，見下方「限制與已知狀況」。
- `001_J1_Good`：NB2 上會收到 `motion_playback_error`，播不出來。
- `666_DA_Sleep`：播得出來，收到開始、停止、完成通知。

名稱不存在時會怎樣：會收到 `onErrorOfMotionPlay`。NB3 上可以從第一個錯誤碼分辨名稱錯誤和螢幕關著，見下方「限制與已知狀況」。

## Android

前提：已照 SKILL.md「快速上手：Android」建立 `mRobot`，而且已經收到 `onWikiServiceStart()`。

### 播一個動作，結束後再做下一件事

1. 把動作事件加進快速上手裡的同一個 `RobotEventCallback`。不要另外再註冊一個監聽器，否則 `onWikiServiceStart` 會收不到：`registerRobotEventListener` 只有一個位置，之後再註冊的會蓋掉先前的。`RobotEventCallback` 已經把所有方法寫成空的，只要覆寫需要的。
   機器人的通知不在主執行緒上送進來，下面先用 `Handler` 丟回主執行緒，再交給同一個 `finishMotion` 處理。
   ```java
   // 這三個是 Activity 的欄位
   private final Handler mMain = new Handler(Looper.getMainLooper());
   private boolean mMotionDone;      // 同一個動作只處理一次
   private Runnable mStopWait;       // 收到「停止」後的等待

   mRobot.registerRobotEventListener(new RobotEventCallback() {
       @Override
       public void onWikiServiceStart() {
           // 快速上手已經有的部分
       }

       @Override
       public void onCompleteOfMotionPlay(String motion) {
           mMain.post(() -> finishMotion("播完：" + motion));
       }

       @Override
       public void onStopOfMotionPlay(String motion) {
           // 正常播完時會先收到這個，緊接著才收到 onCompleteOfMotionPlay；也有只收到這個的情形（見步驟 3），所以先等 500 毫秒
           mMain.post(() -> {
               mStopWait = () -> finishMotion("被停止：" + motion);
               mMain.postDelayed(mStopWait, 500);
           });
       }

       @Override
       public void onErrorOfMotionPlay(int errorcode) {
           mMain.post(() -> finishMotion("出錯，errorcode=" + errorcode));
       }
   });

   // 在主執行緒執行。三個通知不管哪個先到，只處理第一次
   private void finishMotion(String why) {
       if (mMotionDone) return;
       mMotionDone = true;
       if (mStopWait != null) mMain.removeCallbacks(mStopWait);
       Log.i(TAG, "動作結束（" + why + "）");
       // 在這裡做下一件事
   }
   ```
   需要的 import：`android.os.Handler`、`android.os.Looper`、`android.util.Log`。`TAG` 是你自己的 log 標籤。
2. 呼叫 `motionPlay`。這個方法會馬上返回，不會等動作做完。每次播之前把 `mMotionDone` 設回 `false`。
   ```java
   mMotionDone = false;
   mRobot.motionPlay("666_RE_Bye", false);
   ```
3. 不應把「收到 `onStopOfMotionPlay`」當成動作被中斷：一收到就判失敗，會把正常播完的動作誤判成失敗。動作自然播完時，會先收到 `onStopOfMotionPlay`，緊接著才是 `onCompleteOfMotionPlay`，兩者相隔不到 1 毫秒。有時正常播完卻只收到停止、沒收到完成。建議這樣判定：
   - 收到 `onCompleteOfMotionPlay`：動作播完。
   - 收到 `onErrorOfMotionPlay`：動作失敗。
   - 收到 `onStopOfMotionPlay`：先等一下（例如 500 毫秒；這是自己訂的值，SDK 沒有保證，兩個通知相隔不到 1 毫秒，留 500 毫秒是保險）；這段時間內收到 `onCompleteOfMotionPlay` 就算播完，沒收到才算被停止。
   - 只要「這個動作已經結束、可以做下一件事」時，三個通知收到任何一個都可以往下走，但同一個動作只處理一次。

   上面步驟 1 的範例就是這樣寫的，判定結果如下：
   - 正常播完且收到停止與完成通知的，都判成播完。
   - 動作被中途停止時（`motionStop`，或播到一半又播別的），只收到 `onStopOfMotionPlay`，5 秒內都沒有 `onCompleteOfMotionPlay`，判成被停止。
   - 正常播完卻只收到停止的那種情形，也判成被停止。

### `show` 參數怎麼選

沒有影片的動作傳 `false`。傳 `true` 時，系統會打開一個蓋住整個螢幕的動作視窗；app 收不到觸控，動作播完後視窗也不會自己關。

- **傳 `true` 時應自己關視窗**：在 `onCompleteOfMotionPlay` 裡呼叫 `hideWindow(false)`。以 `666_RE_Bye`（沒有影片的動作）為例：畫面上看不出蓋了東西，但播放中、播完後點畫面，app 都收不到點擊；呼叫 `hideWindow(false)` 後就點得到。`motionStop(true)` 也會關；`motionStop(false)` 停止後視窗還在、一樣點不到。
- **什麼時候傳 `true`**：動作檔含 MP4 影片、要顯示影片時。不確定動作檔有沒有影片時，建議先用 `false`，畫面上沒有出現預期的影像時，再改 `true`。
- **事先呼叫擋不住**：app 啟動時先呼叫 `hideWindow(true)`，只會關掉當下的視窗，之後呼叫 `motionPlay(name, true)` 視窗會再打開。`hideFace()` 隱藏的是表情臉，那是另一個視窗（見 `face.md`），和動作視窗無關。`lockWindow` 不在支援範圍內，它也不影響動作視窗的顯示和觸控。
- **確認是不是動作視窗造成的**：app 點不到時執行下面的指令。輸出裡 `isVisible` 是 `true`、`mViewVisibility` 是 `0x0`，就是動作視窗開著；隱藏時是 `false` 和 `0x4`。
  ```bash
  adb -s <序號> shell "dumpsys window windows | grep -A8 'u0 com.nuwarobotics.service}:'"
  ```

### 停止、暫停、繼續

```java
mRobot.motionPause();
mRobot.motionResume();
mRobot.motionStop(true);   // true：停止並收起動作視窗；false：停在當下畫面，視窗留著
```

- `hideWindow(false)` 可以單獨收起動作視窗。
- 不建議用 `onStartOfMotionPlay` 計算「播了幾次」。暫停：`motionPause()` 後馬上收到 `onPauseOfMotionPlay`，緊接著又收到一次 `onStartOfMotionPlay`；`motionResume()` 後再收到一次 `onStartOfMotionPlay`，最後照常收到停止、完成通知。
- 停止：`motionStop(true)` 後很快收到 `onStopOfMotionPlay`，不會收到 `onCompleteOfMotionPlay`。

## Unity

前提：場景裡已經有 SKILL.md「快速上手：Unity」的 `NuwaBootstrap`。

下面的例子在服務就緒後播一個動作，播完（或失敗）時呼叫 `Finish`，在那裡做下一件事。

```csharp
using System.Collections;
using UnityEngine;

public class PlayMotionExample : MonoBehaviour
{
    [SerializeField] string motionName = "666_RE_Bye";

    bool played;
    bool finished;          // 同一個動作只處理一次
    Coroutine stopWait;     // 收到「停止」後的等待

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
            // autoFadein 用預設的 false：Unity 套件沒有收起動作視窗的方法
            Nuwa.motionPlay(motionName);
        }
    }

    // 機器人的事件不在 Unity 主執行緒上送進來，要碰 Unity 物件時先丟回主執行緒
    void OnStart(string motion)
    {
        NuwaBootstrap.RunOnMainThread(() => Debug.Log("動作開始：" + motion));
    }

    void OnComplete(string motion)
    {
        NuwaBootstrap.RunOnMainThread(() => Finish("播完：" + motion));
    }

    // 正常播完時會先收到這個，緊接著才收到 OnComplete；也有只收到這個的情形（見 Android 段步驟 3），所以先等 0.5 秒
    void OnStop(string motion)
    {
        NuwaBootstrap.RunOnMainThread(() => stopWait = StartCoroutine(StopAfterWait(motion)));
    }

    IEnumerator StopAfterWait(string motion)
    {
        yield return new WaitForSeconds(0.5f);
        Finish("被停止：" + motion);
    }

    void OnError(int errorCode)
    {
        NuwaBootstrap.RunOnMainThread(() => Finish("出錯，errorCode=" + errorCode));
    }

    // 在主執行緒執行。三個通知不管哪個先到，只處理第一次
    void Finish(string why)
    {
        if (finished) return;
        finished = true;
        if (stopWait != null) StopCoroutine(stopWait);
        Debug.Log("動作結束（" + why + "）");
        // 在這裡做下一件事
    }
}
```

下面幾條依 SDK 原始碼。

- **不應把 `autoFadein` 設成 `true`。** 設成 `true` 會蓋上動作視窗。Unity 套件的 `Nuwa.motionStop()` 固定呼叫 `motionStop(false)`（不收視窗），也沒有 `hideWindow` 的對應方法，所以視窗收不掉。Android 上 `motionStop(false)` 停止後，視窗還擋住觸控（見上方「`show` 參數怎麼選」）。套件的程式註解也寫 `autoFadein` 要設 `false`。
- `Nuwa.motionPlay` 的第三個參數 `specified_motion_path`（指定動作檔資料夾）不在支援範圍內。
- 在 Unity Editor 裡執行時，不會有動作，只會印 log。只有在你訂閱了 `onCompleteOfMotionPlay` 時，約 3 秒後才會觸發它；`onStartOfMotionPlay`、`onStopOfMotionPlay`、`onErrorOfMotionPlay` 在 Editor 不會觸發。

## 限制與已知狀況

- **要等服務就緒**：建議在收到 `onWikiServiceStart()` 之後才呼叫 `motionPlay`。
- **動作會動馬達**：SDK 註解寫一個動作可以包含臉、馬達、時間軸、燈四種控制，播動作時機器人的手、頭會動（`888_ML_HandsUp_14`、`666_RE_Bye`）。建議播放前讓機器人周圍留出空間。
- **動作進行中又呼叫 `motionPlay`**：新動作會蓋掉舊的。舊動作馬上收到 `onStopOfMotionPlay`（沒有完成通知），之後新動作收到 `onStartOfMotionPlay`，照常播完。
- **離開 app 時動作還在播**：建議在離開前自己呼叫停止。動作不會自己停止：按 HOME 鍵離開，或從最近任務切到別的 app，動作都照樣播完，app 也照樣收到停止、完成通知。
- **`motionPlay` 沒有回傳值**：失敗只能靠 `onErrorOfMotionPlay` 得知。
- **錯誤碼分得出名稱錯和螢幕關著**：收到錯誤時，依序檢查：螢幕是不是亮著、app 是不是在前景、名稱是不是這台機型播得出來的（見上方「動作名稱」）。下表是 NB3 上用 Android app 得到的結果：失敗的兩種情形，都連續收到兩次 `onErrorOfMotionPlay`，第二次固定是 `9999`；第三種情形沒有收到錯誤。

  | 情形 | 收到的通知 |
  |---|---|
  | 名稱不存在、螢幕亮著 | `onErrorOfMotionPlay`：第一次 `0`，第二次 `9999` |
  | 名稱存在、螢幕關著 | `onErrorOfMotionPlay`：第一次 `5`，第二次 `9999` |
  | 名稱存在、螢幕亮著、app 在背景 | 沒有錯誤；動作開始後收到 `onStopOfMotionPlay`，沒有 `onCompleteOfMotionPlay` |
- **有的名稱在 NB2 上播不出來**：例如 `001_J1_Good`（見上方「動作名稱」）。要給兩種機型都用的 app，建議選 `666_RE_Bye`、`888_ML_HandsUp_14` 這類兩種機型都播得出來的名稱，並處理 `onErrorOfMotionPlay`，不要讓 app 卡在等動作結束。
