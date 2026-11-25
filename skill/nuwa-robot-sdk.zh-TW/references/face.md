# 表情臉（臉、臉部動畫、嘴型）

讓機器人螢幕上的臉出現或消失、播臉部動畫、讓嘴巴動（說話時嘴巴不會自己動，要自己開關，見「嘴型」）。

## 支援的方法

下表是這個功能能用的全部方法。表外的方法不在支援範圍內，不應使用。

| 要做的事 | Android | Unity（`Nuwa`） |
|---|---|---|
| 確認臉的服務已連上 | `mRobot.UnityFaceManager().isServiceConnected()` | （Unity 沒有） |
| 顯示臉 | `mRobot.UnityFaceManager().showFace()` | `Nuwa.ShowFace()` |
| 隱藏臉 | `mRobot.UnityFaceManager().hideFace()` | `Nuwa.HideFace()` |
| 播臉部動畫，並在播完時通知 | `mRobot.UnityFaceManager().playMotion(String json, IonCompleteListener listener)` | `Nuwa.PlayMotion(string motionName)` |
| 臉部動畫播完的通知 | `IonCompleteListener.onComplete(String)` | 事件 `Nuwa.onFacePlayMotionComplete`（`Action<bool>`） |
| 依表情名稱播表情（沒有播完通知） | `mRobot.playFaceAnimation(String animation)` | （Unity 沒有） |
| 嘴巴開始動 | `mRobot.mouthOn(long speed)` | `Nuwa.MouthOn()` |
| 嘴巴停止 | `mRobot.mouthOff()` | `Nuwa.MouthOff()` |
| 嘴巴帶情緒地動 | `mRobot.mouthEmotionOn(long moveSpeed, int mouthOnType)` | （Unity 沒有） |

SDK 裡有改臉的大小和位置的方法（`changeWindowSizeAndPosition`），但不在支援範圍內，不應使用。

## 臉部動畫名稱

`playMotion` 和 `playFaceAnimation` 用的是兩套不同的名稱，不能互換。

`playMotion` 的動畫名稱要自己指定，SDK 沒有附名稱清單。下面兩個名稱是範例裡出現過的：

- `001_A1_TFaceL`：播得出來，播完收到 `onComplete`，參數就是這個名稱。本文件的例子用這個。
- `J2_Hug`：Android SDK 註解裡 `playMotion` 的範例名稱。等 8 秒都沒有收到 `onComplete`，跟不存在的名稱一樣，不建議使用。

`playFaceAnimation` 用的是表情名稱。官方的[表情預覽頁](https://developer-docs.nuwarobotics.com/sdk/kebbi_emoji_preview/showPic.html)列了 14 個表情，可以看每個表情的樣子。預覽頁上顯示的是 `TTS_JoyA` 這類短名稱，程式裡要在前面加上角色編號 `001_`：

| 情緒 | 傳給 `playFaceAnimation` 的名稱 |
|---|---|
| 生氣 | `001_TTS_AngerA`、`001_TTS_AngerB` |
| 輕蔑 | `001_TTS_Contempt` |
| 厭惡 | `001_TTS_Disgust` |
| 害怕 | `001_TTS_Fear` |
| 開心 | `001_TTS_JoyA`、`001_TTS_JoyB`、`001_TTS_JoyC` |
| 平靜 | `001_TTS_PeaceA`、`001_TTS_PeaceB`、`001_TTS_PeaceC` |
| 難過 | `001_TTS_SadnessA`、`001_TTS_SadnessB` |
| 驚訝 | `001_TTS_Surprise` |

- 名稱後面不要再加其他字。預覽頁原始碼裡的 `001_TTS_JoyA_002` 是預覽圖的檔名，傳給 `playFaceAnimation` 會找不到動畫。
- 002、003、007、008 角色也有同樣的 14 個表情。臉的服務會把開頭的編號換成機器人目前設定的角色編號，所以傳 `001_TTS_JoyA` 播的是目前角色的 JoyA。使用者換角色時，名稱不用改。

## Android

前提：已照 SKILL.md「快速上手：Android」建立 `mRobot`，而且已經收到 `onWikiServiceStart()`。

### 顯示臉：要等臉的服務連上

呼叫 `showFace()` 前，先查 `isServiceConnected()`，回傳 true 再呼叫。臉的服務是另一個獨立的連線，比 `onWikiServiceStart()` 晚一點才連上；連上之前呼叫 `showFace()`，指令不會執行，也不會回報錯誤，臉不會出現。

下面的寫法每 50 ms 查一次、最多查 2 秒，不會卡住主執行緒：

需要的 import：`android.os.Handler`、`android.os.Looper`、`android.util.Log`。

```java
private final Handler handler = new Handler(Looper.getMainLooper());

void showFaceWhenReady(final int triesLeft) {
    if (mRobot.UnityFaceManager().isServiceConnected()) {
        mRobot.UnityFaceManager().showFace();   // 這個呼叫有出現臉
    } else if (triesLeft > 0) {
        handler.postDelayed(new Runnable() {
            @Override
            public void run() {
                showFaceWhenReady(triesLeft - 1);
            }
        }, 50);
    } else {
        // 按返回鍵離開後馬上再打開 app，同一個程序裡第二次建立 SDK，臉的服務一直連不上。見 SKILL.md「快速上手：Android」第 4 步
        Log.w("MyApp", "臉的服務一直沒有連上");
    }
}

// 在 onWikiServiceStart() 裡呼叫
showFaceWhenReady(40);
```

- 要設次數上限，因為機器人不支援這套臉控制時，`isServiceConnected()` 會一直回傳 false。
- `isServiceConnected()` 的 50 ms 輪詢間隔和 2 秒上限是建議值，不是量出來的門檻。

### 隱藏臉

```java
mRobot.UnityFaceManager().hideFace();
```

隱藏後會直接露出你的 app 畫面。

### 播臉部動畫，播完再做下一件事

需要的 import：`com.nuwarobotics.service.facecontrol.IonCompleteListener`（用到嘴型的 `MouthOnType` 時，再加 `com.nuwarobotics.service.facecontrol.UnityFaceManager`）。

```java
mRobot.UnityFaceManager().playMotion("001_A1_TFaceL", new IonCompleteListener.Stub() {
    @Override
    public void onComplete(String s) {
        // 臉部動畫播完。這個回呼不在主執行緒上，要改畫面時先切回主執行緒
    }
});
```

- 臉的服務還沒連上時呼叫，指令會被丟掉，`onComplete` 也不會被呼叫。
- 動畫名稱不存在時：不會播動畫，也不會收到 `onComplete`（等 8 秒），沒有任何錯誤通知。所以建議自己設逾時，不要一直等 `onComplete`。
- `onComplete` 不在主執行緒上送進來（在 SDK 的背景執行緒上）。
- 播完還要顯示臉時，建議再呼叫一次 `showFace()`，因為播完後約 1 秒，臉會自己收起來、露出 app 畫面；名稱不存在（`J2_Hug`）時也一樣，呼叫後不久就收起來。
- Unity 的 `Nuwa.PlayMotion` 播完後臉留著。

### 依表情名稱播表情

先照「顯示臉：要等臉的服務連上」把臉顯示出來，再傳表情名稱（見「臉部動畫名稱」）：

```java
mRobot.UnityFaceManager().showFace();
mRobot.playFaceAnimation("001_TTS_JoyB");
```

- `playFaceAnimation` 沒有播完通知。要接下一件事或收起臉時，自己設計時間，再呼叫 `hideFace()`。
- 表情播完要回到平常的臉時，播待機動畫 `idle`。這個名稱不用加角色編號：

  ```java
  mRobot.playFaceAnimation("idle");
  ```
- 名稱不存在時臉不會變，app 也收不到錯誤；logcat 的 `Unity` 標籤會出現 `cannot find animName: <名稱>`，可以用來查名稱是否寫錯。

### 嘴型

```java
mRobot.mouthOn(100);    // 嘴巴開始動，數字越小動得越快
// ...
mRobot.mouthOff();      // 嘴巴停止
```

- 建議在臉播著待機動畫 `idle` 時才讓嘴巴動。正在播 `playFaceAnimation` 的表情時，先播 `idle`（見「依表情名稱播表情」），再呼叫 `mouthOn` 或 `mouthEmotionOn`。
- `speed` 是換下一張嘴型圖的間隔（毫秒）。SDK 註解建議 50（最快）到 100（最慢）。
- 念完一句話後要自己關嘴：在 `onTTSComplete` 裡呼叫 `mouthOff()`（做法見 tts.md）。嘴巴會一直動到你呼叫 `mouthOff()`，念完一句話也不會自己停。
- 呼叫 `startTTS` 時系統不會自己讓嘴巴動，臉顯示著也一樣。要嘴巴動，得自己呼叫 `mouthOn`。

帶情緒的嘴型：

```java
mRobot.mouthEmotionOn(100, UnityFaceManager.MouthOnType.joy.getId());
```

`MouthOnType` 的值是：`off`(0)、`peace_a`(1)、`peace_b`(2)、`joy`(3)、`sadness`(4)、`anger`(5)、`fear`(6)、`disgust`(7)、`surprise`(8)。`joy`(3) 眼睛會瞇起來、嘴型跟一般說話不同；`off`(0) 不會關嘴，嘴巴照樣在動，要關嘴應呼叫 `mouthOff()`。

## Unity

前提：場景裡已經有 SKILL.md「快速上手：Unity」的 `NuwaBootstrap`。下面的例子在服務就緒後顯示臉、播一個臉部動畫，動畫播完後讓嘴巴動著念一句話，念完關嘴。

這一節的方法裡，`Nuwa.ShowFace()`、`Nuwa.HideFace()`、`Nuwa.PlayMotion` 以外的寫法依 SDK 原始碼。

```csharp
using System.Collections;
using UnityEngine;

public class ShowFaceExample : MonoBehaviour
{
    [SerializeField] string faceMotionName = "001_A1_TFaceL";
    [SerializeField] string sentence = "你好，很高興認識你";

    void OnEnable()
    {
        Nuwa.onFacePlayMotionComplete += OnFaceMotionComplete;
        Nuwa.onTTSComplete += OnTTSComplete;
    }

    void OnDisable()
    {
        Nuwa.onFacePlayMotionComplete -= OnFaceMotionComplete;
        Nuwa.onTTSComplete -= OnTTSComplete;
    }

    IEnumerator Start()
    {
        while (!NuwaBootstrap.Ready) yield return null;

        // 表情臉服務比服務就緒晚一點才連上，太早呼叫的指令不會執行，也不會回報錯誤。
        // NB3 上就緒後馬上呼叫也出現了臉；多等 0.5 秒當保險。
        yield return new WaitForSeconds(0.5f);

        Nuwa.ShowFace();
        Nuwa.PlayMotion(faceMotionName);
    }

    // 參數名稱雖然叫 isError，但播完時固定送 true，不代表出錯
    void OnFaceMotionComplete(bool isError)
    {
        NuwaBootstrap.RunOnMainThread(() =>
        {
            Nuwa.MouthOn();
            Nuwa.startTTS(sentence);
        });
    }

    void OnTTSComplete(bool isError)
    {
        NuwaBootstrap.RunOnMainThread(() => Nuwa.MouthOff());
    }
}
```

Unity 的注意事項：

- **在 `NuwaBootstrap.Ready` 之後多等一小段時間，再呼叫 `Nuwa.ShowFace()`**，例子裡等 0.5 秒。Unity 沒有 `isServiceConnected` 的對應方法，也沒有「臉已就緒」的事件。`NuwaBootstrap.Ready` 之後馬上呼叫 `Nuwa.ShowFace()` 也出現過臉，0.5 秒是保險用的。若發現臉沒出現，建議再呼叫一次 `Nuwa.ShowFace()`。
- **`Nuwa.ShowFace()` 不只是顯示，還會把臉縮成 716×420、放在座標 (250, 150)**。NB3 上看到的臉是一個縮小的黑色方框，周圍露出 app 原本的畫面，不是全螢幕。要全螢幕的臉，Unity 套件沒有支援的方法。`Nuwa.HideFace()` 則會先把臉設回 1024×600 再隱藏。NB3 的螢幕是 1024×600。
- **離開前應呼叫 `Nuwa.HideFace()`**：用 `Nuwa.ExitGame()` 或自己的離開按鈕結束時，先呼叫它，把縮小的臉設回 1024×600 再隱藏。按 HOME 鍵時呼叫已經沒有作用，見 SKILL.md「離開 app 前的收尾規則」。
- **臉被縮小後離開 app**：回到首頁時系統會自己恢復成全螢幕。
- **`Nuwa.PlayMotion` 只播臉部動畫，不會讓身體動。** 套件的程式註解寫「Play Face Animation and Robot Motion」，依原始碼實際只送到表情臉。要讓身體動請用 motion.md 的 `Nuwa.motionPlay`。
- **`onFacePlayMotionComplete` 的參數固定是 `true`**，不代表出錯，不能用來判斷成功或失敗。名稱不存在時臉不會變，也不會收到這個事件（`J2_Hug`，等 8 秒以上）。臉的服務還沒連上時呼叫 `Nuwa.PlayMotion`，這個事件不會觸發，依賴它的流程會卡住。
- **`Nuwa.MouthOn()` 的速度固定是 100**，不能調。
- **Unity 沒有帶情緒的嘴型、也沒有依名稱播臉部動畫的方法。** 舊版 Unity 套件裡的 `Nuwa.mouthEmotionOn`、`Nuwa.playFaceAnimation`、`Nuwa.playTTSmotion` 只在遠端控制模式下才會動作，本包附帶的 Unity 套件已拿掉。
- 在 Unity Editor 裡執行時，`ShowFace`、`HideFace`、`PlayMotion`、`MouthOn`、`MouthOff` 都只印 log，不會有臉；`onFacePlayMotionComplete` 在 Editor 不會觸發，所以上面的例子在 Editor 裡不會走到念話那一步。

## 限制與已知狀況

- **要等臉的服務連上**：連上前呼叫 `showFace()`，指令不會執行，也不會回報錯誤（見「顯示臉」）。同樣的丟失方式也適用於這個功能的其他指令（播動畫、嘴型）。
- **臉的大小和位置**：支援範圍內沒有調整方法。Unity 的 `ShowFace` 會自己縮小臉，見 Unity 一節。
- **臉被縮小後離開 app**：回到首頁時系統會自己恢復全螢幕，見 Unity 一節。
- **機型**：不支援這套臉控制的機器人上，`isServiceConnected()` 會一直是 false，指令全部無效。
- **嘴型和說話不會自動同步**：`mouthOn` 與 `startTTS` 要分開呼叫、自己配對開關（念完後嘴巴不會自己停，見「嘴型」）。
