<sub>[English](../README.md) · **繁體中文** · [简体中文](README.zh-CN.md) · [日本語](README.ja.md)</sub>

# NUWA 機器人 Unity 範例

這是一個 Unity 專案，會打包出一個 Android app，使用 NUWA 機器人的 Unity 套件示範固定測試（說話、揮手、亮燈、表情臉、拍頭、語音指令）和相機臉部追蹤。兩個功能在同一個 app 裡，用上方頁籤切換。

執行範例需要 Unity 2022.3.62f3（安裝時勾選 Android Build Support、OpenJDK、Android SDK & NDK Tools）和一台 NB3。連接機器人的方法見 skill 的[Connect to the robot (adb)](../../skill/nuwa-robot-sdk/SKILL.md#connect-to-the-robot-adb)。

語音指令用機器人販售地區的語言說時，可以辨識，詳見下方「語音指令」。

## 主要檔案

| 路徑 | 內容 |
|---|---|
| `Assets/Scenes/Samples.unity` | 唯一的啟動場景 |
| `Assets/Scripts/UnitySampleHub.cs` | 主選單、頁籤 |
| `Assets/Scripts/RobotEvaluation.cs` | 固定測試（說話、揮手、亮燈、表情臉、拍頭、語音指令） |
| `Assets/Scripts/CameraTrackingSample.cs`、`FaceTrackingGeometry.cs`、`CameraUIFocus.cs` | 臉部追蹤 |
| `Assets/Scripts/SampleLocalization.cs` | 四語介面文字、語音指令的問候語和比對 |
| `Assets/Scripts/NuwaBootstrap.cs` | 整個 app 唯一的 SDK 初始化，並把機器人事件丟回 Unity 主執行緒 |
| `Assets/Plugins/` | NUWA Unity 套件（含 SDK 檔） |
| `Assets/Editor/` | 打包腳本和離線檢查 |

## 打包和安裝

1. 在 Unity Hub 用 Add 選擇這個 `unity/` 資料夾，以 Unity 2022.3.62f3 開啟，等匯入和編譯完成。
2. 用選單 **NUWA → Build All Samples APK** 打包本範例。打包前會先執行 `Assets/Editor/` 的離線檢查，全部通過才會產出 `Builds/nuwa-unity-all-samples.apk`。

   也可以用命令列打包：
   ```bash
   <Unity 安裝位置>/Unity.app/Contents/MacOS/Unity -batchmode -nographics -quit \
     -projectPath <這個 unity 資料夾> -buildTarget Android \
     -executeMethod BuildRobot.BuildAll -logFile build.log
   ```
3. 安裝並啟動：
   ```bash
   adb -s <序號> install -r Builds/nuwa-unity-all-samples.apk
   adb -s <序號> shell am start -n com.example.nuwasample.unity/com.u2a.sdk.NuwaUnityPlayerActivity
   ```
   `<序號>` 是 `adb devices` 列出的第一欄；使用 Wi‑Fi 連線時是 `<機器人 IP>:8888`。

專案設定為：套件名稱 `com.example.nuwasample.unity`、minSdk 28、targetSdk 33、Mono、只勾選 ARMv7。Target API Level 請維持 33；設成 Automatic 時可能變成 API 36，SDK 一啟動就會出錯。

## 操作

1. 開啟 app，等畫面顯示「機器人已就緒」。
2. 上方有「選單」「固定測試」「臉部追蹤」三個頁籤和「離開」。切換頁籤時會先停止目前的功能。
3. 在**固定測試**頁按「開始／重跑」，會依序執行下列項目；「只測語音」只執行語音指令；「停止測試」會中止測試，並交還 app 取得的燈和動作控制。畫面上的項目編號為 T0～T6：
   - T0：等機器人服務就緒。
   - T1：說一句話。
   - T2：揮手動作。
   - T3：亮紅燈。
   - T4：顯示再隱藏表情臉（螢幕上的動畫臉）。
   - T5：拍頭。看到「請拍一下頭」時拍頭，最多等 30 秒。
   - T6：語音指令。

   每項結果是「完成」「失敗」或「略過」。燈（T3）和表情臉（T4）的「完成」代表已送出指令並等完固定時間，不代表有人用眼睛確認過效果。
4. 在**臉部追蹤**頁按「開始追蹤」，偵測到臉時會畫出綠框，並顯示第一張臉的 x、y、寬、高和每秒資料筆數；按「停止追蹤」會關閉相機。
5. 按 HOME 或離開 app 會停止目前的功能；回到 app 時不會自動重新開始。

## 語言
app 沒有語言選單，介面跟隨**機器人系統語言**。支援的介面語言是繁體中文、簡體中文、日文和英文，其他系統語言顯示英文。

機器人在 T1 念的句子「你好，我是凱比」（凱比是機器人的名字）不隨介面語言改變。

## 語音指令

語音指令這一項會先登記兩句話，機器人聽到其中一句才算完成。兩句話依**機器人系統語言**選擇，不依 app 介面語言：

| 機器人系統語言 | 要說的話 |
|---|---|
| 繁體中文（zh-TW、zh-HK、zh-MO、zh-Hant） | 早安、你好嗎 |
| 簡體中文（其他 zh） | 早上好、你好吗 |
| 日文 | おはよう、お元気ですか |
| 英文和其他語言 | good morning、how are you |

畫面會顯示「機器人系統語言＝<代碼>，請說：…」。辨識出的文字要和其中一句相同，比對時不分大小寫，並忽略標點和多餘空白。

兩句話依機器人系統語言選擇。

系統語言為繁體中文時辨識得到「早安」，為英文時辨識得到「good morning」。系統語言改成別的販售地區的語言（例如台灣販售的機器改成日文或簡體中文）時，機器人不會開始聽，app 也收不到任何通知。

這一項總共有 20 秒期限，包含準備兩句話的時間。逾時時這一項會標為略過（SKIP），畫面顯示排查提示：請檢查系統語言和另外的「語音語言」設定。app 不會自動重試，要再測請手動重跑這一項。

Unity log 會記下系統語言、登記的兩句話和收到的通知。

## 相機臉部追蹤

相機資料的座標以 640×480 為準。方框換算到畫面的方式是等比例縮放置中、左右鏡像，再把 y 軸翻成 Unity UI 的方向，換算程式在 `FaceTrackingGeometry.cs`。畫面上沒有相機預覽，只畫方框和數字。

開始追蹤後，相機服務的視窗會取得畫面焦點，Unity 的按鈕會暫時按不動。`CameraUIFocus.cs` 會在追蹤期間把焦點設回 Unity，所以「停止追蹤」和頁籤仍然按得到。

停止追蹤時一定會送出停止指令，不論當下有沒有偵測到臉。停止、切換頁籤或按 HOME 之後，相機都會關閉。
