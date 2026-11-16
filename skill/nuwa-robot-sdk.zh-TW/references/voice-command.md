# 聽指令（指令辨識）

先告訴機器人一組詞句（例如「開燈」「關燈」「跳舞」），機器人聽到其中一句，就回報聽到的是哪一句。這組詞句本文稱為「詞句組」，SDK 裡叫「文法」。聽到的不是詞句組裡的句子時，機器人改回報雲端轉出的文字。

## 支援的方法

下表是這個功能能用的全部方法。表外的方法（包括 SDK 和 Unity 套件裡看得到的其他文法相關方法）不在支援範圍內，不應使用。

| 要做的事 | Android（`NuwaRobotAPI`） | Unity（`Nuwa`） |
|---|---|---|
| 建立詞句組（名稱＋一組詞句） | `new SimpleGrammarData(String grammar)`、`addSlot(String... cmds)`、`updateBody()`，再 `createGrammar(String grammar_id, String grammar_string)` | `Nuwa.prepareGrammarToRobot(string name, string[] values)` |
| 詞句組建好的通知 | `VoiceEventListener.onGrammarState(boolean isError, String info)` | 事件 `Nuwa.onGrammarState`（`Action<bool, string>`） |
| 開始聽 | `startMixUnderstand()` | `Nuwa.startMixUnderstand()` |
| 聽到結果的通知 | `VoiceEventListener.onMixUnderstandComplete(boolean isError, ResultType type, String json)` | 三個事件：`Nuwa.onLocalCommandComplete`（`Action<string>`）、`Nuwa.onMixUnderstandComplete`（`Action<bool, ResultType, string>`）、`Nuwa.onLocalCommandException`（`Action<ResultType, string>`），分工見下方 Unity 一節 |
| 從結果取出聽到的那句 | `VoiceResultJsonParser.parseVoiceResult(String json)` | `new Nuwa.NuwaVoiceRecognition(json).result` |
| 停止收音 | `stopListen()` | `Nuwa.stopListen()` |

## Android

前提：已照 SKILL.md「快速上手：Android」建立 `mRobot`，而且已經收到 `onWikiServiceStart()`。

### 聽到指令，再做下一件事

1. 註冊語音事件。整個 app 只能有一個語音事件監聽者，再註冊一次會蓋掉前一個。所以如果同一個 app 也要念話（見 `tts.md`），`onTTSComplete` 和下面的方法要寫在同一個 `VoiceEventCallback` 裡。
   ```java
   mRobot.registerVoiceEventListener(new VoiceEventCallback() {
       @Override
       public void onGrammarState(boolean isError, String info) {
           if (isError) {
               Log.e(TAG, "詞句組建立失敗：" + info);
               return;
           }
           // 詞句組建好了，才能開始聽。這裡丟到主執行緒再呼叫
           mMainHandler.post(() -> mRobot.startMixUnderstand());
       }

       @Override
       public void onMixUnderstandComplete(boolean isError, VoiceEventListener.ResultType type, String json) {
           if (isError) {
               Log.w(TAG, "沒有辨識到：" + json);
               return;
           }
           String heard = VoiceResultJsonParser.parseVoiceResult(json);
           if (type == VoiceEventListener.ResultType.LOCAL_COMMAND) {
               // heard 就是詞句組裡的某一句，例如 "開燈"
           } else if (type == VoiceEventListener.ResultType.UNDERSTAND) {
               // 聽到的不在詞句組裡，heard 是雲端轉出的文字
           }
       }
   });
   ```
   其中 `mMainHandler` 是 `new Handler(Looper.getMainLooper())`。
2. 建立詞句組：在 `onWikiServiceStart()` 裡（服務就緒後）呼叫。這個方法會馬上返回，結果在步驟 1 的 `onGrammarState` 通知。
   ```java
   SimpleGrammarData data = new SimpleGrammarData("demo");   // 名稱只能用小寫英文字母
   data.addSlot("開燈", "關燈", "跳舞");                       // 可以呼叫多次，每次加幾句都行
   data.updateBody();
   mRobot.createGrammar(data.grammar, data.body);
   ```
3. 收到 `onGrammarState(false, "ok")` 後，步驟 1 的程式會呼叫 `startMixUnderstand()`。結果從 `onMixUnderstandComplete(false, type, json)` 來，用 `type` 分辨：`ResultType.LOCAL_COMMAND` 是詞句組裡的一句，`ResultType.UNDERSTAND` 是雲端轉出的文字。

`json` 裡有很多欄位，只需要 `result`（聽到的那一句或轉出的文字），用 `VoiceResultJsonParser.parseVoiceResult(json)` 取。取不到時這個方法回傳空字串。

### 停止

```java
mRobot.stopListen();
```

依 SDK 註解，`stopListen()` 會停掉目前的收音，涵蓋 `startMixUnderstand` 和 `startSpeech2Text`。

- 離開使用語音的畫面或 app 時，建議先呼叫一次，避免機器人繼續收音。
- 要換另一種收音方式（例如從聽指令換成語音轉文字）之前，建議先呼叫一次。同一時間只做一種收音。

## 詞句的寫法

下面是詞句組的名稱和每一句的寫法規則，方法名稱是 Android 的；Unity 的 `Nuwa.prepareGrammarToRobot` 在內部做同樣的事。

- **名稱**：只能用小寫英文字母，不要數字、底線或空格。
- **每一句**：不能含這些字元：`!` `<` `>` `|` `[` `]` `:` `(` `)` `/` `*` `;`，也不能含換行和 Tab。含有的句子會被略過，只在 Android log 印一行錯誤（tag 是 `GrammarData`），不會丟例外。所有句子都被略過時，`addSlot` 回傳 `false`。空字串和 `null` 也一樣被略過。
- **至少放一句有效的詞句**，否則 `updateBody()` 回傳 `false`、`data.body` 是空的。
- **用哪種語言寫**：詞句應用機器人販售地區的語言，系統語言也設成這個語言。
  - 台灣販售的機器：系統語言是繁中（`zh-TW`）時，「早安」辨識得到；英文（`en-US`）時，「good morning」辨識得到。
  - 日本販售的機器：系統語言是日文（`ja-JP`）時，「おはよう」辨識得到。
  - 在簡體中文地區販售的機器：系統語言是簡中（`zh-CN`）時，「早上好」辨識得到。
  - 系統語言改成其他地區的語言時（例如台灣販售的機器改成日文或簡中），機器人不會開始聽，app 收不到任何通知，只能等逾時。所以 app 應自己設逾時，不要一直等通知。
  - 機器人的「設定」裡，顯示語言旁邊另有一頁「語音語言」。這一頁的選項依販售地區而不同，例如台灣販售的機器有 `en-US`、`zh-TW`、`nan-TW` 和 `hak-TW`。排查時，顯示語言和語音語言都要檢查。
  - 建議 app 啟動時讀一次系統語言（這是 Android 的標準功能，不是 NUWA SDK 的方法）。讀的時候不要受 app 自己的語言設定影響：Java 用 `Resources.getSystem().getConfiguration().getLocales().get(0)`，因為 app 設了自己的語言之後，`java.util.Locale.getDefault()` 可能回傳 app 的語言。排查時可以請使用者把系統語言改回先前在這台機器人上可用的語言；本指南不涵蓋從 app 更改系統語言。使用者可能不理會提示，所以仍要自己設逾時。
- **同一個名稱再建一次會覆蓋**：舊詞句會被拿掉。要改詞句時，用同一個名稱重建一次即可。

## Unity

前提：場景裡已經有 SKILL.md「快速上手：Unity」的 `NuwaBootstrap`。Unity 的 `Nuwa.prepareGrammarToRobot(name, values)` 在內部做的事，等於上面 Android 的「`SimpleGrammarData` 加句子、`updateBody()`、`createGrammar`」。

在 Unity Editor 裡執行時，這個功能**完全不會觸發任何事件**，只印 log（例如 `Nuwa.startMixUnderstand();`）。所以下面的例子在 Editor 裡建完詞句組就停住：Editor 不會送出 `onGrammarState`，要在機器人上驗證後續流程。

下面的例子在服務就緒後建立詞句組，建好後開始聽，聽到就印 log。

```csharp
using UnityEngine;

public class VoiceCommandSample : MonoBehaviour
{
    // 要讓機器人聽懂的幾句話。每一句不要含 ! < > | [ ] : ( ) / * ; 這些符號
    static readonly string[] Phrases = { "開燈", "關燈", "跳舞" };

    bool prepared;

    void OnEnable()
    {
        Nuwa.onGrammarState += OnGrammarState;
        Nuwa.onLocalCommandComplete += OnLocalResult;       // 聽到的是詞句組裡的一句
        Nuwa.onMixUnderstandComplete += OnCloudResult;      // 聽到的不在詞句組裡，雲端轉出的文字
        Nuwa.onLocalCommandException += OnFailed;           // 失敗或沒結果
    }

    void OnDisable()
    {
        Nuwa.onGrammarState -= OnGrammarState;
        Nuwa.onLocalCommandComplete -= OnLocalResult;
        Nuwa.onMixUnderstandComplete -= OnCloudResult;
        Nuwa.onLocalCommandException -= OnFailed;
    }

    void Update()
    {
        if (NuwaBootstrap.Ready && !prepared)
        {
            prepared = true;
            // 詞句組的名稱只能用小寫英文字母
            Nuwa.prepareGrammarToRobot("demo", Phrases);
        }
    }

    // 機器人的事件不在 Unity 主執行緒上送進來，先丟回主執行緒再處理
    void OnGrammarState(bool isError, string info)
    {
        NuwaBootstrap.RunOnMainThread(() =>
        {
            if (isError) { Debug.LogError("詞句組建立失敗：" + info); return; }
            StartMixOnAndroidUiThread(); // 詞句組建好之後才開始收音
        });
    }

    // Unity 主執行緒不是 Android 的 UI 執行緒，所以轉過去再呼叫
    static void StartMixOnAndroidUiThread()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
        {
            var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
            activity.Call("runOnUiThread", new AndroidJavaRunnable(() => Nuwa.startMixUnderstand()));
        }
#else
        Nuwa.startMixUnderstand();
#endif
    }

    void OnLocalResult(string json)
    {
        NuwaBootstrap.RunOnMainThread(() =>
            Debug.Log("詞句組裡的一句：" + new Nuwa.NuwaVoiceRecognition(json).result));
    }

    void OnCloudResult(bool isError, Nuwa.ResultType type, string json)
    {
        NuwaBootstrap.RunOnMainThread(() =>
            Debug.Log("雲端轉出的文字：" + new Nuwa.NuwaVoiceRecognition(json).result));
    }

    void OnFailed(Nuwa.ResultType type, string json)
    {
        NuwaBootstrap.RunOnMainThread(() =>
            Debug.LogWarning("沒有結果。type=" + type + " 內容=" + json));
    }

    // 掛在按鈕上，或在離開畫面時呼叫
    public void StopListening()
    {
        if (NuwaBootstrap.Ready) Nuwa.stopListen();
    }
}
```

### Unity 的三個結果事件怎麼分工

Unity 套件把 Android 的單一 `onMixUnderstandComplete` 拆成三個事件：

| 機器人回報的是 | 觸發的 Unity 事件 |
|---|---|
| 詞句組裡的一句（`isError` 為 false、`LOCAL_COMMAND`） | `Nuwa.onLocalCommandComplete(json)`；如果 `json` 是空的，改觸發 `onLocalCommandException` |
| 雲端轉出的文字（`isError` 為 false、`UNDERSTAND`） | `Nuwa.onMixUnderstandComplete(isError, type, json)`，**只有這種結果會觸發這個事件** |
| 失敗（`isError` 為 true） | `Nuwa.onLocalCommandException(type, json)` |

三個都要訂，否則雲端結果或失敗會被默默忽略。

### Unity 的其他注意事項

- 開始聽要在哪個執行緒呼叫：`Nuwa.startMixUnderstand()` 在 Unity 套件的包裝層裡直接轉呼叫 SDK，沒有切換執行緒，而 Unity 的主執行緒不一定是 Android 的 UI 執行緒。所以上面的例子用 `runOnUiThread` 轉到 Android 的 UI 執行緒再呼叫。
- 真人說出詞句組裡的一句後，收到 `Nuwa.onLocalCommandComplete`，`result` 是說出的那一句。
- `NuwaVoiceRecognition` 只讀 JSON 裡的 `result` 欄位，其他欄位會被忽略。如果 JSON 解析失敗，它會用 `Debug.LogError` 印錯誤並回傳空的結果。

## 限制與已知狀況

- **要等服務就緒**：建議在收到 `onWikiServiceStart()` 之後才建立詞句組或開始聽。
- **要等詞句組建好**：`createGrammar` 是非同步的，要等 `onGrammarState` 成功再 `startMixUnderstand`。
- **要聽下一句**：建議再呼叫一次 `startMixUnderstand()`。
- **沒有結果時**：app 應自己設逾時，不要一直等通知。收到失敗通知（Android 是 `isError` 為 true，Unity 是 `onLocalCommandException`）後要讓人再說一次時，建議再呼叫一次 `startMixUnderstand()`。
- **逾時看不出原因**：本指南沒有列出「已開始收音」的通知，所以 app 分不出「沒有開始聽」和「開始聽了但沒聽到」，兩者都是沒有結果。`startMixUnderstand()` 呼叫返回，不代表已經開始收音。
- **範例 app 用 20 秒期限**：包含準備詞句組和收音的時間。這個期限是 app 自己設的。
- **範例的英文後備不代表辨識得到**：範例沒有列出的語言一律用英文詞句，包含系統語言回傳 `nan-TW` 或 `hak-TW` 的情況。這只表示範例在這種情況下有一組詞句可用，不代表機器人在該設定下辨識得到英文。
- **需不需要網路**：詞句組裡的句子，NB3 是本機辨識，NB2 是雲端辨識。詞句組以外的話由雲端轉成文字，需要連網。
- **同時只做一種收音**：換成語音轉文字前建議先 `stopListen()`，見「停止」。
- **離開畫面或 app**：建議呼叫 `stopListen()`，見「停止」。

