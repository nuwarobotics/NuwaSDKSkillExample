# 說話（文字轉語音）

讓機器人把一段文字念出來，念完會通知你的 app。

## 支援的方法

下表是這個功能能用的全部方法。表外的方法（包括 SDK 裡看得到的 `pauseTTS`、`resumeTTS`）不在支援範圍內，不應使用。

| 要做的事 | Android（`NuwaRobotAPI`） | Unity（`Nuwa`） |
|---|---|---|
| 用機器人目前的語言念一段文字 | `startTTS(String text)` | `Nuwa.startTTS(string tts)` |
| 用指定的語言念一段文字 | `startTTS(String text, String locale)` | `Nuwa.startTTS(string tts, string locale)` |
| 停止念 | `stopTTS()` | `Nuwa.stopTTS()` |
| 念完的通知 | `VoiceEventListener.onTTSComplete(boolean isError)` | 事件 `Nuwa.onTTSComplete`（`Action<bool>`） |

## Android

前提：已照 SKILL.md「快速上手：Android」建立 `mRobot`，而且已經收到 `onWikiServiceStart()`。

### 念一段文字，念完再做下一件事

1. 註冊語音事件。`VoiceEventCallback` 已經把所有方法寫成空的，只要覆寫需要的那個。
   - 整個 app 只能有一個語音事件監聽者：再呼叫一次 `registerVoiceEventListener` 會取代前一個。若同時用到指令辨識或語音轉文字，應把它們的回呼寫在同一個 `VoiceEventCallback` 裡。
   ```java
   mRobot.registerVoiceEventListener(new VoiceEventCallback() {
       @Override
       public void onTTSComplete(boolean isError) {
           // 說完了。isError 一律是 false（念完、被 stopTTS 停掉都是 false），不能用它判斷有沒有出錯
       }
   });
   ```
2. 呼叫 `startTTS`。這個方法會馬上返回，不會等念完。
   ```java
   mRobot.startTTS("你好，很高興認識你");
   ```
3. 念完時會收到 `onTTSComplete(false)`。

### 指定語言

第二個參數用 `NuwaRobotAPI` 的語言常數，例如 `NuwaRobotAPI.ENGLISH`（`"en"`）、`NuwaRobotAPI.CHINESE_TAIWAN`（`"zh_TW"`）。

```java
mRobot.startTTS("Nice to meet you", NuwaRobotAPI.ENGLISH);
```

- 這個寫法會先把說話語言改成指定的值，再念。下一句不指定語言時，會回到原本的中文聲音，不會沿用英文。
- 指定的語言機器人沒有時，app 收不到任何錯誤（`isError` 都是 false）。

### 停止

```java
mRobot.stopTTS();
```

停止後會收到 `onTTSComplete`，`isError` 是 false，跟念完時一樣，分不出是念完還是被停掉。

### 調整語速和音調

NB3 上目前沒有作用，不列入支援。不建議依賴這兩個設定。

- NB3 上，`speed` 設 10～300、`pitch` 設 50～200，同一句話的快慢、高低都一樣，從開始念到收到 `onTTSComplete` 的時間也一樣。

## Unity

前提：場景裡已經有 SKILL.md「快速上手：Unity」的 `NuwaBootstrap`。下面的 `SayHello` 在服務就緒後念一句，念完印 log。服務就緒本身要等多久，見 SKILL.md「快速上手：Unity」第 5 步。

```csharp
using UnityEngine;

public class SayHello : MonoBehaviour
{
    bool spoke;

    void OnEnable()  { Nuwa.onTTSComplete += OnTTSComplete; }
    void OnDisable() { Nuwa.onTTSComplete -= OnTTSComplete; }

    void Update()
    {
        if (NuwaBootstrap.Ready && !spoke)
        {
            spoke = true;
            Nuwa.startTTS("你好，很高興認識你");
        }
    }

    // 機器人的事件不在 Unity 主執行緒上送進來，要碰 Unity 物件時先丟回主執行緒
    void OnTTSComplete(bool isError)
    {
        NuwaBootstrap.RunOnMainThread(() => Debug.Log("念完了，isError=" + isError));
    }
}
```

- `Nuwa.startTTS(text, locale)` 的 `locale` 用和 Android 相同的字串，例如 `"en"`、`"zh_TW"`。
- 調整語速、音調在 NB3 上目前沒有作用（見上方「調整語速和音調」），Unity 也不列入支援。
- `Nuwa.startTTS` 被呼叫時，會先觸發 C# 事件 `Nuwa.onStartTTs`，再把文字送給機器人。
- 在機器人上，Unity 的 `onTTSComplete` 收到的值一律是 `false`，跟 Android 一樣不能用來判斷有沒有出錯。
- 在 Unity Editor 裡執行時，不會出聲音，只會印 log；約 3 秒後會觸發 `onTTSComplete(true)`。這個 `true` 是模擬用的，不代表出錯，只在 Editor 會這樣。

## 限制與已知狀況

- **要等服務就緒**：建議在收到 `onWikiServiceStart()` 之後才呼叫 `startTTS`。
- **念的時候又呼叫 `startTTS`**：新的一句排在後面，不會蓋掉舊的。兩句都會念完，`onTTSComplete` 收到兩次（第一句念完一次、第二句念完一次）。要馬上換一句話時，先呼叫 `stopTTS()` 再念。
- **音量**：跟著機器人的系統媒體音量。
