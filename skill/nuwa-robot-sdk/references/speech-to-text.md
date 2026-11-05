# 語音轉文字

機器人收音，把人說的一段話轉成文字，交給你的 app。這是雲端辨識，機器人要連網。

## 支援的方法

下表是這個功能能用的全部方法。表外的方法（包括 SDK 裡看得到的 `startSpeech2Text(true)`、`startSpeech2Text(String)`、`startRecognize`、`setListenParameter`）不在支援範圍內，不應使用。

| 要做的事 | Android（`NuwaRobotAPI`） | Unity（`Nuwa`） |
|---|---|---|
| 開始收音並轉成文字（不用先喊喚醒詞） | `startSpeech2Text(false)` | `Nuwa.startSpeech2Text(false)` |
| 轉完（或失敗）的通知 | `VoiceEventListener.onSpeech2TextComplete(boolean isError, String result)` | 事件 `Nuwa.onSpeech2TextComplete`（`Action<bool, string>`） |
| 從結果取出文字 | `VoiceResultJsonParser.parseVoiceResult(String json)` | `new Nuwa.NuwaVoiceRecognition(json).result` |
| 停止收音 | `stopListen()` | `Nuwa.stopListen()` |

## Android

前提：已照 SKILL.md「快速上手：Android」建立 `mRobot`，而且已經收到 `onWikiServiceStart()`。

### 說一段話，轉成文字

1. 註冊語音事件。整個 app 只能有一個語音事件監聽者，再註冊一次會蓋掉前一個。所以如果同一個 app 也要念話（見 `tts.md`），`onTTSComplete` 和下面的方法要寫在同一個 `VoiceEventCallback` 裡。
   ```java
   mRobot.registerVoiceEventListener(new VoiceEventCallback() {
       @Override
       public void onSpeech2TextComplete(boolean isError, String json) {
           if (isError) {
               // 失敗時 json 不是 JSON，是一段錯誤字串，例如 "_VOICETIMEOUT_"
               Log.w(TAG, "沒有轉出文字：" + json);
               return;
           }
           String text = VoiceResultJsonParser.parseVoiceResult(json);
           // text 就是轉出來的文字
       }
   });
   ```
2. 呼叫 `startSpeech2Text(false)`。這個方法會馬上返回，不會等說完。參數 `false` 的意思是不用先喊喚醒詞。
   ```java
   mRobot.startSpeech2Text(false);
   ```
3. 轉完時收到 `onSpeech2TextComplete(false, json)`，失敗時收到 `onSpeech2TextComplete(true, 錯誤字串)`。

### 沒人說話會怎樣

開始收音後約 12 秒內沒偵測到有人開始說話，會收到 `onSpeech2TextComplete(true, "_VOICETIMEOUT_")`。用電腦喇叭播放錄音時，偵測不到人聲。真人說話的成功流程見下一節。

### 成功時的結果

成功時收到 `onSpeech2TextComplete(false, json)`，文字在 `json` 的 `result` 欄位。Android app 實際收到的例子：`{"result":"你好","x-trace-id":"…","engine":"Google Cloud","type":2,"class":"…GoogleASREngine$2","version":1}`。

- `VoiceResultJsonParser.parseVoiceResult(json)` 取不到時回傳空字串，並在 log 印出錯誤堆疊。
- 轉出來是空字串時，舊版說明提到一種可能：機器人系統的時區跟所在地區不同。

### 停止

想提早結束收音（例如按了取消、離開畫面）：

```java
mRobot.stopListen();
```

- 離開使用語音的畫面前，建議呼叫一次，避免機器人繼續收音。

## Unity

前提：場景裡已經有 SKILL.md「快速上手：Unity」的 `NuwaBootstrap`。下面的例子在服務就緒後開始收音，轉完（或失敗）印 log。

```csharp
using UnityEngine;

public class SpeechToTextSample : MonoBehaviour
{
    bool started;

    void OnEnable()  { Nuwa.onSpeech2TextComplete += OnSpeech2TextComplete; }
    void OnDisable() { Nuwa.onSpeech2TextComplete -= OnSpeech2TextComplete; }

    void Update()
    {
        if (NuwaBootstrap.Ready && !started)
        {
            started = true;
            Nuwa.startSpeech2Text(false); // false：不用先喊喚醒詞，直接開始收音
        }
    }

    // 機器人的事件不在 Unity 主執行緒上送進來，先丟回主執行緒再處理
    void OnSpeech2TextComplete(bool isError, string json)
    {
        NuwaBootstrap.RunOnMainThread(() =>
        {
            if (isError)
            {
                // 失敗時 json 不是 JSON，是一段錯誤字串，例如 _VOICETIMEOUT_
                Debug.LogWarning("沒有轉出文字：" + json);
                return;
            }
            string text = new Nuwa.NuwaVoiceRecognition(json).result;
            Debug.Log("聽到：" + text);
        });
    }

    // 掛在按鈕上，想提早結束收音時呼叫
    public void StopListening()
    {
        if (NuwaBootstrap.Ready) Nuwa.stopListen();
    }
}
```

- Unity 的 `onSpeech2TextComplete` 把機器人回報的 `isError` 和字串原封不動轉出來，所以上面「沒人說話」一節的行為在 Unity 也一樣。
- `NuwaVoiceRecognition` 只讀 JSON 裡的 `result` 欄位。如果 JSON 解析失敗，它會用 `Debug.LogError` 印錯誤並回傳空的結果。
- 在 Unity Editor 裡執行時，這個功能**完全不會觸發任何事件**，只印 log（`Nuwa.startSpeech2Text(False);`）。要驗證必須裝到機器人上。

## 限制與已知狀況

- **要連網**：這是雲端辨識。
- **要等服務就緒**：建議在收到 `onWikiServiceStart()` 之後才呼叫 `startSpeech2Text`。
- **不能指定辨識語言**：設語言的 `setListenParameter` 不在支援範圍內。
- **重新開始收音**：建議先呼叫 `stopListen()`。
- **和「聽指令」同時用**：建議在收到結果或呼叫 `stopListen()` 之後，再開始另一種收音。
