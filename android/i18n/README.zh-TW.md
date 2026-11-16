<sub>[English](../README.md) · **繁體中文** · [简体中文](README.zh-CN.md) · [日本語](README.ja.md)</sub>

# NUWA 機器人 Android 範例

這個 Android app 使用 NUWA 機器人 SDK，示範說話、聽人說話、播放動作、亮燈、回應觸碰、移動、語音指令和相機臉部追蹤。開啟 app 後先選情境，再按「開始／重跑」。

執行範例需要 Android Studio 2025.3.3（內附 JDK 21）、一台 NB3，以及一條 USB 線或同一個 Wi‑Fi 網路。連接機器人的方法見 skill 的[Connect to the robot (adb)](../../skill/nuwa-robot-sdk/SKILL.md#connect-to-the-robot-adb)。

語音指令用機器人販售地區的語言說時，可以辨識，詳見下方「語音指令」。

## 主要檔案

| 路徑 | 內容 |
|---|---|
| `app/src/main/java/com/example/nuwahello/ScenarioActivity.java` | 主畫面和五個情境 |
| 同一資料夾的 `CameraTrackingActivity.java`、`FaceTrackingGeometry.java`、`FaceTrackingView.java` | 臉部追蹤 |
| 同一資料夾的 `VoiceGreetings.java` | 語音指令的四語問候語和比對 |
| `app/src/main/res/values*/strings.xml` | 介面文字（英文、繁中、簡中、日文） |
| `app/libs/` | NUWA Android SDK 檔 |

## 編譯和安裝

1. 用 Android Studio 開啟這個 `android/` 資料夾。第一次開啟時會自動產生 `local.properties`，指向你的 Android SDK。
2. 在終端機進入這個 `android/` 資料夾，編譯並執行單元測試：
   ```bash
   ./gradlew testDebugUnitTest assembleDebug
   ```
   使用命令列時，`JAVA_HOME` 應指向 JDK 21（macOS 上是 `<Android Studio 安裝位置>/Contents/jbr/Contents/Home`）。
3. 安裝並啟動：
   ```bash
   adb -s <序號> install -r app/build/outputs/apk/debug/app-debug.apk
   adb -s <序號> shell am start -n com.example.nuwasample.android/com.example.nuwahello.ScenarioActivity
   ```
   `<序號>` 是 `adb devices` 列出的第一欄；使用 Wi‑Fi 連線時是 `<機器人 IP>:8888`。

專案設定為：套件名稱 `com.example.nuwasample.android`、minSdk 28、targetSdk 33、compileSdk 36。

## 操作

1. 開啟 app，等右上角顯示「服務就緒」，表示機器人上負責說話、動作等功能的系統服務已連上。
2. 點上方頁籤選情境，按「開始／重跑」。紅色的「■ 停止」可以隨時中止；切換頁籤或按 HOME 也會停止目前的情境。
3. 下方可以選「單次」「循環本項」「輪播三情境」，並設定每輪之間隔幾秒。臉部追蹤不參與循環和輪播。

| 情境 | 做什麼 | 需要人做什麼 |
|---|---|---|
| 對話 | 聽一句話轉成文字，再念回來 | 看到提示後說一句話 |
| 互動玩具 | 依序測拍頭、胸、兩手、長按頭，再測燈和動作暫停 | 照提示觸碰，最後按「觀察正常／異常」 |
| 移動 | 解鎖輪子，前進 1 秒、轉向 1 秒，再鎖回 | 拔掉 USB 線和充電線，把機器人放在空曠地面，勾選確認後才會動 |
| 原固定流程 | 依序測服務就緒、說話、揮手、紅燈、表情臉、拍頭、語音指令 | 看到提示時拍頭、說指令 |
| 臉部追蹤 | 開相機追蹤臉，畫出方框和座標 | 站到機器人前面 |

「互動玩具」和「移動」的結果要由現場的人按「觀察正常」才算通過，因為程式送出指令不等於燈真的亮了、輪子真的動了。

## 語言
app 沒有語言選單，介面跟隨**機器人系統語言**。支援的介面語言是繁體中文、簡體中文、日文和英文，其他系統語言顯示英文。

機器人念出來的句子也跟隨機器人系統語言。

## 語音指令

「原固定流程」的最後一項是語音指令：app 先登記兩句話，再等機器人聽到其中一句。兩句話依**機器人系統語言**選擇：

| 機器人系統語言 | 要說的話 |
|---|---|
| 繁體中文（zh-TW、zh-HK、zh-MO、zh-Hant） | 早安、你好嗎 |
| 簡體中文（其他 zh） | 早上好、你好吗 |
| 日文 | おはよう、お元気ですか |
| 英文和其他語言 | good morning、how are you |

畫面會顯示「機器人系統語言＝<代碼>，請說：…」。辨識出的文字要和其中一句相同，比對時不分大小寫，並忽略標點和多餘空白。

兩句話依機器人系統語言選擇。

系統語言為繁體中文時辨識得到「早安」，為英文時辨識得到「good morning」。系統語言改成別的販售地區的語言（例如台灣販售的機器改成日文或簡體中文）時，機器人不會開始聽，app 也收不到任何通知。

這一項總共有 20 秒期限，包含準備兩句話的時間。逾時時畫面會顯示排查提示：請檢查系統語言和另外的「語音語言」設定。app 不會自動重試，要再測請手動重跑這一項。

log 標籤 `NUWA_SESSION` 會記下系統語言、登記的兩句話和收到的通知。

## 相機臉部追蹤

按「開始追蹤」後，偵測到臉時會畫出綠框，並顯示第一張臉的 x、y、寬、高和每秒資料筆數；沒有臉時清掉方框。

方框是把相機座標（640×480）換算到螢幕上的位置示意，畫面上沒有相機預覽。換算方式是等比例縮放置中，再左右鏡像。

按「停止追蹤」、返回或按 HOME 都會關閉相機。回到 app 時不會自動重新開啟。

## 記錄檔

每次執行會寫一個 JSONL 檔到機器人的 `/sdcard/Android/data/com.example.nuwasample.android/files/sessions/`。檔案裡可能有語音辨識出的文字，分享前請先檢查。
