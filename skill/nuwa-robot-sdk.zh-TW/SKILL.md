---
name: nuwa-robot-sdk
description: 用 NUWA 機器人 SDK 開發會跟機器人（NB3，型號 AIR-H300；NB2，型號 AIR-H201）互動的 Android app 或 Unity app（讓機器人說話、做動作、換表情、聽指令、回應觸碰、亮燈、移動）。當開發者要在 NUWA 機器人上寫互動內容、串接機器人 SDK、把 app 裝到機器人上，或排查 app 在機器人上跑不起來時使用。
---

# NUWA 機器人 SDK 開發指南

> 這是中文對照版，內容以[英文版](../nuwa-robot-sdk/SKILL.md)為準。安裝給 AI 助手使用的是英文版所在的 `skill/nuwa-robot-sdk/` 資料夾，SDK 檔案也在那個資料夾的 `sdk/` 裡。

這份指南說明怎麼用 NUWA 機器人 SDK 寫 Android app 或 Unity app，讓機器人說話、做動作、顯示表情臉、聽指令、回應觸碰、亮燈和移動。支援的機型是 NB3（Android 15）和 NB2（Android 9）。

開工前先決定做 Android app 還是 Unity app。建議先做 Android app：`references/` 裡的細節大多先以 Android 的寫法說明。接著依序做「準備開發環境」→「連上機器人（adb）」→ 所選平台的「快速上手」，第一個目標是讓機器人說出一句話。

SDK 檔案在 `sdk/`，各功能的詳細用法在 `references/`（清單見「功能索引」）：

- `sdk/android/NuwaSDK-2021-07-08_1058_2.1.0.08_e21fe7.aar`：Android app 用的 SDK 程式庫。檔名裡的 2021-07-08_1058 是建置時間，2.1.0.08 是版號，最後一段是建置編號。
- `sdk/unity/Plugins/`：Unity app 用的套件，裡面已經帶了一份 SDK。這份 SDK 跟 Android 用的是同一個檔（2021-07-08 建置）。

---

## 支援範圍

本指南的支援範圍，是本文件和 `references/` 列出的功能和方法。

SDK 程式庫和 Unity 套件裡還看得到其他公開方法。那些方法不在支援範圍內，行為可能隨版本變動，建議只使用本文件列出的方法。

如果你是協助開發的 AI 助手：只使用本文件和 `references/` 列出的方法。不要從程式庫或原始碼裡找其他方法推薦給開發者，即使它們看起來能解決問題。開發者要的功能這裡沒有時，告訴開發者目前文件沒有涵蓋，可以到 NuwaSDKExample 的 Issues 頁提出需求。

## 開工前

- **機型名稱**：NB3 的型號是 AIR-H300，NB2 的型號是 AIR-H201。要確認手上是哪一台，執行 `adb -s <序號> shell getprop ro.product.model`。
- **機器人服務**：SDK 方法名稱裡的 `Wiki`、`KiWi`（例如 `onWikiServiceStart`、`isKiWiServiceReady`）指的都是機器人上的系統服務，本文件稱為「機器人服務」。
- **公司公開的 GitHub**：https://github.com/nuwarobotics
  - `NuwaDocumentMD`：官方文件的總目錄，有開發教學、JavaDoc 和內建動作／表情／嘴型的預覽頁連結。找動作名稱、表情名稱時可以去預覽頁看。
  - `NuwaSDKExample`、`NuwaSDKExampleUnity`：官方的 Android 和 Unity 範例。其中的早期寫法與本文件不同時，以本文件為準。回報 SDK 問題的地方是 `NuwaSDKExample` 的 Issues 頁。
  - `NuwaSDKExample` 說明裡的 2.1.1.00 屬於另一個版本系列，不是本包 2.1.0.08 的更新版。本文件用到的方法在兩邊寫法相同，不用為了版號換 SDK。

## 準備開發環境

Android app 和 Unity app 要準備的工具不同，看你要做哪一種。

### Android app

新專案用 Android Studio 2025.3.3 和它內附的 JDK 21，照新專案範本的設定即可，只把 targetSdk 改成 33。

下表兩組版本都編得過（macOS，命令列編譯）。新專案用「新版組合」；「舊版組合」給已經用 Android Gradle Plugin 7.x 的舊專案，或新版組合在機器人上出問題時對照用。新版組合編出的 app 是在 NB3 上確認的，NB2 上確認用的是舊版組合。

| 項目 | 新版組合 | 舊版組合 |
|---|---|---|
| JDK | 21（Android Studio 2025.3.3 內附） | 11 |
| Gradle | 9.3.1 | 7.5.1 |
| Android Gradle Plugin | 9.1.1 | 7.4.2 |
| 建置腳本 | Kotlin（`build.gradle.kts`） | Groovy（`build.gradle`） |
| compileSdk | 36 | 33 |
| targetSdk | 33 | 33 |
| minSdk | 24 | 21 |

新版組合的 compileSdk、minSdk 和建置腳本語言，與 Android Studio 新專案範本產生的值不同時，照範本的值。自己的 app 建議設 minSdk 28：目前最低的機型 NB2 是 Android 9（API 28）。

1. 安裝 Android Studio 2025.3.3。第一次開啟時，照設定精靈下載 Android SDK。
2. 用 Android Studio 開新專案。範本和語言（Java 或 Kotlin）都可以自選，本文件的範例是 Java。
3. 把 app 模組建置腳本（新專案是 `app/build.gradle.kts`）裡的 targetSdk 改成 33，例如 `targetSdk = 33`，不建議再調高：Unity 的 Target API 設成 Automatic 時曾變成 36，SDK 註冊廣播時丟出 `SecurityException`，app 啟動就失敗。targetSdk 比機器人的 Android 版本低，一樣裝得上、跑得動。
4. 照「快速上手：Android」第 1 步加入 SDK 程式庫和依賴。
5. 編譯。在專案根目錄執行：
   ```bash
   ./gradlew assembleDebug
   ```
   - 用命令列編譯時，`JAVA_HOME` 應指到 JDK 21。macOS 可直接用 Android Studio 內附的那一份：`<Android Studio 安裝位置>/Contents/jbr/Contents/Home`。
   - Windows 改執行 `gradlew.bat assembleDebug`。
   - 產出的 APK 在 `app/build/outputs/apk/debug/`。

若是 Android Gradle Plugin 7.4.2 的舊專案，則應改用 JDK 11 編譯。用 JDK 8、21、26 都會失敗，錯誤訊息見「常見問題」。
- 用命令列編譯時，把 `JAVA_HOME` 指到 JDK 11 再執行 `./gradlew assembleDebug`。macOS 可用 Homebrew 安裝：`brew install openjdk@11`，Apple 晶片的 Mac 裝好的路徑是 `/opt/homebrew/opt/openjdk@11`。
- 用 Android Studio 時，到 Settings → Build, Execution, Deployment → Build Tools → Gradle，把 Gradle JDK 改成 JDK 11。

### Unity app

用 Unity Hub 安裝 Unity 2022.3.62f3，安裝時勾選 Android Build Support 模組，連同底下的 OpenJDK 和 Android SDK & NDK Tools。Unity 打包時用自己內附的 JDK 和 Android SDK，不用另外安裝。接著照「快速上手：Unity」設定專案。

## 連上機器人（adb）

接上機器人有兩種方式：USB 線，或 Wi‑Fi。兩種都要先在機器人上打開開發者選項；接好之後，就能用 adb 把 app 裝到機器人上、看 log、截圖。adb 在 Android SDK 的 `platform-tools/` 資料夾裡。

**找到 adb**：在終端機打 `adb version`，若出現 `command not found`（Windows 是「不是內部或外部命令」），則 adb 還不在系統的搜尋路徑裡，改用完整路徑執行，或把那個資料夾加進 PATH。
- 有裝 Android Studio：Android SDK 的位置在 Android Studio 的 Settings → Languages & Frameworks → Android SDK 畫面最上方「Android SDK Location」。預設是 macOS `~/Library/Android/sdk`、Windows `%LOCALAPPDATA%\Android\Sdk`，adb 在它底下的 `platform-tools/`。
- 只有 Unity：用 Unity 自帶的 adb，在 `<Unity 安裝資料夾>/PlaybackEngines/AndroidPlayer/SDK/platform-tools/`。macOS 用 Unity Hub 裝的 2022.3.62f3，完整路徑是 `/Applications/Unity/Hub/Editor/2022.3.62f3/PlaybackEngines/AndroidPlayer/SDK/platform-tools/adb`。
- macOS 加進 PATH（只對目前這個終端機視窗有效）：`export PATH="$PATH:$HOME/Library/Android/sdk/platform-tools"`。

本文件後面的指令都寫成 `adb ...`；adb 不在 PATH 時，把 `adb` 換成完整路徑。

如果你是協助開發的 AI 助手：
- 只有開發者明確說可以連機器人時，才執行 adb 連線、安裝、啟動這類指令。他說用 USB 就照「USB 連線」做，說用 Wi‑Fi 就照「Wi‑Fi 連線」做，並問清楚是哪一台（序號或 IP）。
- 要在機器人螢幕上點選的步驟（開發者選項、允許偵錯、打開 Wi‑Fi 偵錯），請開發者在機器人上做，把要點的位置照下面的步驟告訴他。
- 連線時若要求輸入 ADB 密碼（機器人的開發者設定裡可以設定），應請開發者向機器人的管理者取得。不應自己猜測密碼。

### 先打開開發者選項（USB、Wi‑Fi 都要）

兩種機型的設定畫面不一樣，照手上那台做。不確定是哪一種時，先照其中一種找；已經連上時，可以用 `adb shell getprop ro.product.model` 查。

**NB3（Android 15）**
1. 打開凱比的「設定」：在 app 選單點「設定」，或從螢幕上方往下拉，點「設定」。
2. 點左邊選單最下面的「開發人員選項」。
3. 打開「使用開發人員選項」。
4. 打開「偵錯」。打開後，開關下方會顯示機器人的 IP（例如 `192.168.1.23`），Wi‑Fi 連線就用這個 IP。
- 左邊選單沒有「開發人員選項」時：連續點「關於設備」10 次，選單就會出現「開發人員選項」。再連點 10 次會把它藏起來，點完先確認選單有出現。
- 「偵錯」打開後，USB 連線跟一般 Android 手機一樣：接上 USB 線就能用 `adb devices` 看到。

**NB2 和其他舊機型**（官方公開教學的步驟，教學裡的機型是 Kebbi Air）
1. 打開機器人的設定畫面，選最下面的「About Kebbi」（關於凱比）。
2. 連續點「About Kebbi」10 次，選單裡會多出開發者用的設定。再連點 10 次會把它們藏起來，所以點完後先確認選單有出現。
3. 點「HOME SETTING」，進入「Default App」。
4. 點左上角的返回箭頭（←），進入 Android 原本的設定畫面。
5. 在裝置資訊裡找到「版本號碼」（build number），連續點到出現開發人員選項。
6. 在「系統」→「進階」→「開發人員選項」裡打開「USB 偵錯」。

### USB 連線

1. 用 USB 線把機器人接到電腦。
2. 執行 `adb devices`，看機器人那一列的狀態：
   - `device`：已連上，可以用了。
   - `unauthorized`：機器人還沒允許這台電腦連線。應在機器人螢幕上按允許。
   - 沒有列出來：先確認上面的開發者選項和 USB 偵錯打開了，再換一條 USB 線或換一個插孔。
3. 若電腦同時接著好幾台 Android 裝置，則每個 adb 指令都應加 `-s <序號>` 指定機器人。序號是 `adb devices` 列出的第一欄。沒加的話，adb 會回 `more than one device/emulator`，不會執行。

注意：接著 USB 時，機器人會自動鎖住輪子（見「離開 app 前的收尾規則」）。要測移動、轉向，建議改用 Wi‑Fi 連線。

### Wi‑Fi 連線

機器人的 Wi‑Fi 偵錯固定用連接埠 8888，5555 會被拒絕。這跟 Android 11 以後內建的「無線偵錯」不是同一個功能：內建的無線偵錯關著，8888 一樣連得上。
1. 讓機器人和電腦連上同一個 Wi‑Fi 網路。機器人的 Wi‑Fi 在設定畫面裡設定。
2. 確認機器人的 Wi‑Fi 偵錯有打開：
   - NB2：系統預設就開著 8888。請只在受信任的開發網路使用 Wi‑Fi 偵錯。
   - NB3：由凱比「設定」→「開發人員選項」→「偵錯」開關控制，打開後在 8888 等連線。
3. 查機器人的 IP：NB3 在「開發人員選項」的「偵錯」開關下方直接看得到；也可以在設定的「網際網路」→「Wi‑Fi」看連線資訊；或者先用 USB 接上，執行 `adb -s <序號> shell ip -4 addr show wlan0`，`inet` 後面就是 IP。
4. 執行 `adb connect <機器人 IP>:8888`。看到 `connected to …` 就是連上了。連接埠不確定時，執行 `adb mdns services` 查機器人公告的連接埠。
5. 連上後，`-s` 後面的序號改用 `<機器人 IP>:8888`。
6. 機器人的 IP 可能會變（換網路、重開機）。連不上時，先照第 3 步重新確認 IP。

### 常用指令

下表是常用指令。`<序號>` 換成機器人的序號，`<套件名稱>` 換成你的 app 的套件名稱（`applicationId`，例如 `com.example.hellorobot`）。

| 要做的事 | 指令 |
|---|---|
| 安裝或更新 app | `adb -s <序號> install -r <APK 檔路徑>` |
| 啟動 app | `adb -s <序號> shell am start -S -n <套件名稱>/.MainActivity`（`MainActivity` 換成你的啟動畫面類別；`-S` 會先關掉正在跑的同一個 app） |
| 看自己 app 的 log | `adb -s <序號> logcat -s <你的 log 標籤>` |
| 看閃退的錯誤 | `adb -s <序號> logcat -d -s AndroidRuntime` |
| 叫醒螢幕 | `adb -s <序號> shell input keyevent KEYCODE_WAKEUP` |
| 截圖 | `adb -s <序號> exec-out screencap -p > screen.png` |
| 移除 app | `adb -s <序號> uninstall <套件名稱>` |

Unity app 的啟動畫面類別是 `com.u2a.sdk.NuwaUnityPlayerActivity`，啟動指令寫成 `adb -s <序號> shell am start -S -n <套件名稱>/com.u2a.sdk.NuwaUnityPlayerActivity`。

**用 Unity 之後機器人從 adb 消失**：Unity 開專案、編譯或打包之後，電腦上的 adb 背景服務可能被關掉，原本連著的機器人從 `adb devices` 消失，指令回 `device not found`。遇到時重新連一次同一台就好：Wi‑Fi 用 `adb connect <機器人IP>:8888`，USB 重新執行 `adb devices`。不需要改機器人的任何設定。

**讓 app 出現在機器人的選單裡**：機器人的 app 選單用的是 Android 標準的啟動入口。app 的啟動畫面在 `AndroidManifest.xml` 的 `intent-filter` 裡宣告了 `MAIN` 和 `LAUNCHER`，就會出現在選單裡，可以從選單點開。Android Studio 新專案和 Unity 套件的設定檔都已經宣告了。

在機器人上用 adb 時常遇到的狀況：
- **截圖全黑**：機器人的螢幕睡著了。應先叫醒螢幕（上表的指令），再截圖。
- **指令突然失敗**：先執行 `adb devices` 確認機器人還在。
- **log 量很大**：機器人的系統服務會一直印 log，直接看 `adb logcat`，自己 app 的 log 會被淹沒。建議只看自己 app 的標籤（上表的寫法）。
- **換了簽章就裝不上**：簽章不同時（例如先裝過 debug 版、再裝 release 版），安裝會失敗，錯誤是 `INSTALL_FAILED_UPDATE_INCOMPATIBLE`。應先移除舊的 app 再裝。

## 快速上手：Android

1. 把 `sdk/android/NuwaSDK-2021-07-08_1058_2.1.0.08_e21fe7.aar` 放進 app 模組的 `libs/` 資料夾（新專案沒有這個資料夾，自己建一個），在 app 模組的建置腳本加入依賴。SDK 程式庫沒有把它用到的第三方程式庫一起打包，要在建置腳本自己加：gson 必要，okhttp 建議加入。
   新專案（`app/build.gradle.kts`）：
   ```kotlin
   dependencies {
       implementation(files("libs/NuwaSDK-2021-07-08_1058_2.1.0.08_e21fe7.aar"))
       // 必要：沒加的話，建立機器人物件時會閃退
       implementation("com.google.code.gson:gson:2.8.2")
       // 建議加入
       implementation("com.squareup.okhttp3:okhttp:3.9.1")
   }
   ```
   舊專案（`app/build.gradle`）：
   ```groovy
   dependencies {
       implementation files('libs/NuwaSDK-2021-07-08_1058_2.1.0.08_e21fe7.aar')
       // 必要：沒加的話，建立機器人物件時會閃退
       implementation 'com.google.code.gson:gson:2.8.2'
       // 建議加入
       implementation 'com.squareup.okhttp3:okhttp:3.9.1'
   }
   ```
   在 `AndroidManifest.xml` 宣告網路權限。語音轉文字是雲端辨識，聽指令在 NB2 上也是雲端引擎，所以建議宣告。
   ```xml
   <uses-permission android:name="android.permission.INTERNET" />
   ```
   SDK 的 manifest 宣告了 `INSTALL_PACKAGES`、`DELETE_PACKAGES`，打包時會合併進你的 app。用不到安裝、移除 app 的功能時，可在自己的 manifest 移除（移除後說話、動作、表情臉、聽指令都照常運作）：
   ```xml
   <manifest xmlns:android="http://schemas.android.com/apk/res/android"
       xmlns:tools="http://schemas.android.com/tools">
       <uses-permission android:name="android.permission.INSTALL_PACKAGES" tools:node="remove" tools:ignore="ProtectedPermissions" />
       <uses-permission android:name="android.permission.DELETE_PACKAGES" tools:node="remove" tools:ignore="ProtectedPermissions" />
   ```
2. 建立機器人物件。整個 app 程序只建立一次。會用到的類別都在下面三個套件裡：
   ```java
   import com.nuwarobotics.service.IClientId;
   import com.nuwarobotics.service.agent.NuwaRobotAPI;
   import com.nuwarobotics.service.agent.RobotEventCallback;
   import com.nuwarobotics.service.agent.VoiceEventCallback;
   import com.nuwarobotics.service.agent.VoiceEventListener;
   import com.nuwarobotics.service.agent.SimpleGrammarData;
   import com.nuwarobotics.service.agent.VoiceResultJsonParser;
   // 只有用到表情臉的臉部動畫或嘴型時才需要：
   import com.nuwarobotics.service.facecontrol.IonCompleteListener;
   import com.nuwarobotics.service.facecontrol.UnityFaceManager;
   ```
   ```java
   mRobot = new NuwaRobotAPI(this, new IClientId(getPackageName()));
   ```
   - `IClientId` 傳入自己 app 的套件名稱就好，不用事先申請或登記。
   - 編譯時可能出現「用到已淘汰的方法」警告，可以忽略。
3. 等機器人服務就緒後，才呼叫其他功能。應在收到 `onWikiServiceStart()` 之後才呼叫，也可以用 `mRobot.isKiWiServiceReady()` 查詢。
   ```java
   mRobot.registerRobotEventListener(new RobotEventCallback() {
       @Override
       public void onWikiServiceStart() {
           // 從這裡開始才能呼叫說話、動作等功能
       }
   });
   ```
   - `RobotEventCallback` 已經把所有方法寫成空的，只要覆寫需要的。
   - 機器人服務的其他狀態也在這個監聽者裡：`onWikiServiceStop()` 服務停止、`onWikiServiceCrash()` 服務當掉、`onWikiServiceRecovery()` 服務恢復、`onWikiServiceError(int)` 服務錯誤。收到停止或當掉時，應停止呼叫其他功能，等再收到 `onWikiServiceStart()` 或 `onWikiServiceRecovery()` 才繼續。
   - 整個 app 只能有一個機器人事件監聽者：再呼叫一次 `registerRobotEventListener` 會取代前一個。語音事件的 `registerVoiceEventListener` 也一樣。各功能要收的事件，應寫在同一個監聽者裡。
   - **SDK 的事件都不在主執行緒上送進來**。在事件裡要改畫面時，應包在 `runOnUiThread(...)` 裡，不然可能閃退。
   - 若要用表情臉，則還要再等表情臉服務連上：應等 `mRobot.UnityFaceManager().isServiceConnected()` 回傳 true，才呼叫表情臉的方法。表情臉服務比 `onWikiServiceStart()` 晚一點連上，太早呼叫的指令會被丟掉，也不會報錯。
4. app 結束時釋放。
   ```java
   mRobot.release();
   ```
   - 呼叫 `release()` 之後，不應在同一個程序裡再建立新的 `NuwaRobotAPI`：按返回鍵離開、`release()` 後馬上再打開 app，Android 沿用同一個程序，新建的 SDK 收得到服務就緒，但表情臉服務一直連不上。
   - 只有一個畫面的 app，可以在 `onDestroy()` 裡、`isFinishing()` 為 true 且 `release()` 完成後，結束自己的程序（`android.os.Process.killProcess(android.os.Process.myPid())`），下次打開就是全新的程序。只切到背景時不應結束程序。

完整的最小例子：打開 app 後，機器人說一句話。以 Android Studio 的 Empty Views Activity 範本（Java）為例，用新版組合編譯。說話的細節見 `references/tts.md`。

```java
public class MainActivity extends AppCompatActivity {
    private NuwaRobotAPI mRobot;

    @Override
    protected void onCreate(Bundle savedInstanceState) {
        super.onCreate(savedInstanceState);
        setContentView(R.layout.activity_main);

        mRobot = new NuwaRobotAPI(this, new IClientId(getPackageName()));
        mRobot.registerRobotEventListener(new RobotEventCallback() {
            @Override
            public void onWikiServiceStart() {
                Log.d("HelloRobot", "機器人服務就緒");
                mRobot.startTTS("你好，很高興認識你");
            }
        });
    }

    @Override
    protected void onDestroy() {
        super.onDestroy();
        if (mRobot != null) mRobot.release();
        // 真的要結束時（按返回鍵離開），連程序一起結束，下次打開才會是全新的程序，臉才連得上（見上面第 4 步）
        if (isFinishing()) android.os.Process.killProcess(android.os.Process.myPid());
    }
}
```

需要的 import：`android.os.Bundle`、`android.util.Log`、`androidx.appcompat.app.AppCompatActivity`、`com.nuwarobotics.service.IClientId`、`com.nuwarobotics.service.agent.NuwaRobotAPI`、`com.nuwarobotics.service.agent.RobotEventCallback`。

`onDestroy` 裡結束程序的那一行，是只有一個畫面的 app 的寫法：

- 有多個畫面的 app 不建議照抄，改成整個 app 只建立一次 `NuwaRobotAPI`、最後一個畫面關掉時才釋放。
- 按 HOME 鍵只會切到背景，不會走到 `onDestroy`，離開畫面時要停的東西見「離開 app 前的收尾規則」的 Android 收尾清單。

跑起來，確認機器人說出這句話：

1. 在專案根目錄執行 `./gradlew assembleDebug`，產出 `app/build/outputs/apk/debug/app-debug.apk`。
2. 照「連上機器人（adb）」接好機器人，執行 `adb -s <序號> install -r app/build/outputs/apk/debug/app-debug.apk`。
3. 執行 `adb -s <序號> shell am start -S -n <套件名稱>/.MainActivity`，或從機器人的選單點開 app。
4. 預期結果：app 打開後約 1 秒內，機器人開始說「你好，很高興認識你」。
5. 若沒聽到聲音，執行 `adb -s <序號> logcat -d -s HelloRobot`：
   - 若看不到「機器人服務就緒」，則 app 沒收到 `onWikiServiceStart()`。先執行 `adb -s <序號> logcat -d -s AndroidRuntime` 看 app 有沒有閃退，閃退的原因對照「常見問題」。
   - 若看得到，則檢查機器人的音量。

## 快速上手：Unity

照這一節做，打包得出 APK（啟動畫面是 `com.u2a.sdk.NuwaUnityPlayerActivity`、targetSdk 33、minSdk 28、只含 32 位元 ARM）。

1. 把 `sdk/unity/Plugins/` 資料夾裡的所有內容（`Android/`、`Nuwa/`、`AndroidJavaUtility.cs` 和它們的 `.meta` 檔）複製到 Unity 專案的 `Assets/Plugins/` 裡。複製後應有 `Assets/Plugins/Nuwa/Nuwa.cs`，不應出現 `Assets/Plugins/Plugins/`。
   - 若專案的 `Assets/Plugins/Android/` 裡已經有 `AndroidManifest.xml`，則不應直接覆蓋，應把兩邊的內容合併。套件裡的 `mainTemplate.gradle` 和 `launcherTemplate.gradle` 只有在步驟 2 勾選對應選項時才會用到；本套件不需要勾選。
   - 套件裡已經有 gson 等依賴，不用另外加。
   - SDK 的 manifest 宣告了 `INSTALL_PACKAGES`、`DELETE_PACKAGES`，打包時會合併進你的 app。用不到安裝、移除 app 的功能時，可在 `Assets/Plugins/Android/AndroidManifest.xml` 照「快速上手：Android」第 1 步的寫法移除。
   - 這個套件只支援 Android 平台。
2. 到 File → Build Settings 把平台切到 Android，再到 Player Settings 設定：
   - Package Name（在 Other Settings → Identification）：你的 app 的套件名稱。`Nuwa.init()` 會自動用這個名稱初始化，不用另外傳。安裝、啟動用的 adb 指令也用這個名稱。
   - Target Architectures：勾 ARMv7。
   - Scripting Backend：Mono。
   - Minimum API Level：28。
   - Target API Level：建議設成 33，不用 Automatic。設成 Automatic 時曾變成 36，SDK 註冊廣播時丟出 `SecurityException`，app 啟動就失敗。
   - Publishing Settings 裡的 Custom Main Gradle Template 和 Custom Launcher Gradle Template：複製了第 1 步的檔案後，Unity 不會自動勾上。沒勾時照樣打包得出 APK，服務就緒、表情臉、動作、觸碰、燈都正常。
3. 在第一個場景建一個空物件，掛上下面的 `NuwaBootstrap` 腳本。Unity 套件的 `Nuwa` 類別沒有命名空間，不用加 `using`。整個 app 只放一個。它負責初始化、記住服務是否就緒，並把機器人的事件丟回 Unity 主執行緒。
   ```csharp
   using System;
   using System.Collections.Concurrent;
   using UnityEngine;

   // 掛在第一個場景的一個空物件上。整個 app 只放一個。
   // DefaultExecutionOrder 讓它比場景裡其他腳本先執行。
   [DefaultExecutionOrder(-1000)]
   public class NuwaBootstrap : MonoBehaviour
   {
       // 機器人服務就緒後為 true。其他腳本看這個值決定能不能呼叫 Nuwa 的方法。
       public static bool Ready { get; private set; }

       static readonly ConcurrentQueue<Action> mainThreadQueue = new ConcurrentQueue<Action>();

       // 機器人的事件不在 Unity 主執行緒上送進來。要碰 Unity 物件時，用這個丟回主執行緒。
       public static void RunOnMainThread(Action action)
       {
           mainThreadQueue.Enqueue(action);
       }

       void Awake()
       {
           DontDestroyOnLoad(gameObject);

           // 一定要先呼叫 init()，再訂閱下面的服務事件。
           // init() 會重設 onWikiServiceStart/Stop/Crash/Recovery，先訂閱的會被清掉。
           Nuwa.init();
           Nuwa.onWikiServiceStart += () => RunOnMainThread(() =>
           {
               Ready = true;
               Debug.Log("[NuwaBootstrap] 機器人服務就緒");
           });
           Nuwa.onWikiServiceStop += () => RunOnMainThread(() => Ready = false);

   #if UNITY_EDITOR
           // Editor 裡沒有機器人服務，直接當作就緒；Nuwa 的方法在 Editor 只會印 log。
           Ready = true;
   #endif
       }

       void Update()
       {
           while (mainThreadQueue.TryDequeue(out Action action))
           {
               action();
           }
       }
   }
   ```
   - **先 `Nuwa.init()`，再訂閱 `onWikiServiceStart`、`onWikiServiceStop`、`onWikiServiceCrash`、`onWikiServiceRecovery`**。`init()` 會直接改寫這四個事件，在它之前訂閱的會被清掉，之後就再也收不到。其他事件（例如 `onTTSComplete`）不受影響。第一次呼叫任何 `Nuwa` 的方法時，`init()` 都會自動執行，所以這條規則對所有腳本都成立。
   - 其他腳本不應訂閱這四個服務事件，看 `NuwaBootstrap.Ready` 就好。
   - `[DefaultExecutionOrder(-1000)]` 讓 `NuwaBootstrap` 比其他腳本先初始化、先訂閱。
   - 換場景時 `NuwaBootstrap` 不會被銷毀，`Ready` 會保留。不應在別的場景再放一個。
4. 在其他腳本裡，用 `NuwaBootstrap.Ready` 判斷能不能呼叫，事件在 `OnEnable` 訂閱、`OnDisable` 取消。用 `+=` 訂閱事件不會觸發 `init()`，呼叫 `Nuwa` 的方法才會。
   - **機器人的事件不在 Unity 主執行緒上送進來**。在事件裡不應直接改 UI、Transform 或其他 Unity 物件，應包在 `NuwaBootstrap.RunOnMainThread(...)` 裡。
5. 讓機器人說一句話：把 `references/tts.md` Unity 段落的 `SayHello` 腳本掛到同一個場景的任一個物件上。服務就緒後，機器人會說一句話。
   - **就緒要等多久**：從 app 啟動到就緒，NB3 約 4 秒、NB2 約 6.5 秒；這段時間大部分是 Unity 本身啟動。
   - 在 `NuwaBootstrap.Ready` 變成 true 之前，建議在畫面顯示「準備中」之類的提示，表示 app 沒有當掉。不應假設固定秒數後就一定就緒，應一直等就緒事件。
6. 要結束 app 時，呼叫 `Nuwa.ExitGame()`，不建議用 `Application.Quit()`。`ExitGame()` 會先停止說話和動作、交還 LED、停止移動、釋放 SDK，再關掉畫面（`NuwaUnityPlayerActivity.FinishActivity()`）。按機器人的 HOME 鍵時，套件也會自動做同樣的事。
   - 若 app 呼叫過 `Nuwa.UnlockWheel()`、之後沒有 `Nuwa.LockWheel()`，套件會在收尾時鎖回輪子，見「離開 app 前的收尾規則」。
   - 按 HOME 鍵時，套件會先釋放 SDK，之後才輪到你的 `OnApplicationPause` 或服務停止事件。這時再呼叫 `Nuwa` 的方法（停止說話、隱藏臉等）會出現 `NullPointerException`，被套件攔下、不會閃退。收尾程式應先看 `NuwaBootstrap.Ready`，是 false 就不再呼叫 `Nuwa` 的方法，套件已經收好了。
7. 打包：File → Build Settings → Build，產出 APK 後照「連上機器人（adb）」的表格安裝、啟動。
8. 若打開 app 30 秒後還沒聽到聲音，執行 `adb -s <序號> logcat -d -s Unity`（Unity app 的 `Debug.Log` 在 logcat 裡的標籤是 `Unity`），找 `[NuwaBootstrap] 機器人服務就緒`：
   - 若找不到，則服務沒有就緒。先執行 `adb -s <序號> logcat -d -s AndroidRuntime` 看 app 有沒有閃退，再確認第 3 步的訂閱順序。
   - 若找得到，則檢查機器人的音量。

## 離開 app 前的收尾規則

沒做收尾的話，app 結束後機器人可能停在 app 設的狀態（例如燈不熄、輪子沒鎖回）。

- **Android 收尾清單：離開畫面時（按 HOME 鍵、切到別的 app）**：按 HOME 鍵時，Android 只會呼叫 `onPause()`、`onStop()`，不會呼叫 `onDestroy()`，所以 `release()` 不會執行。應在 `onPause()` 裡停掉 app 開過的東西，沒用到的功能跳過：
  1. 停止說話：`stopTTS()`
  2. 停止動作：`motionStop(true)`
  3. 停止收音：`stopListen()`
  4. 關感應器：`stopSensor(...)`，傳開啟時用的同一個值
  5. 隱藏臉：若顯示過，`UnityFaceManager().hideFace()`
  6. 交還 LED：見下一條
  7. 停止移動：`move(0)`、`turn(0)`；若解除過輪子鎖定，再 `lockWheel()`，見後面幾條

  `release()` 放在 `onDestroy()`（見「快速上手：Android」第 4 步）。

- **交還 LED**：若 app 呼叫過 `disableSystemLED()` 取得 LED 控制權，則應在 `onPause()` 裡交還：對 LED 1 到 4 各呼叫一次 `enableLed(id, 0)`，再呼叫 `enableSystemLED()`。LED 的編號和位置見 `references/led.md`。
  - 沒交還的話，從你的 app 切到別的 app 時，LED 會一直停在你最後設的狀態。你的 app 結束了也一樣，要等回到首頁才恢復。
  - Unity：按 HOME 鍵、呼叫 `Nuwa.ExitGame()` 時，套件會自動交還。切到別的 app 時不會自動交還，燈會停在 app 設的狀態，應在 `OnApplicationPause(true)` 裡自己交還 LED（四個燈各呼叫 `Nuwa.enableLed(燈, false)`，再呼叫 `Nuwa.enableSystemLED()`）。細節見 `references/led.md`。
- **移動前解除輪子鎖定**：移動或轉向前，應先呼叫 `unlockWheel()`（Unity 是 `Nuwa.UnlockWheel()`）。
  - 輪子鎖著時呼叫 `move()` 或 `turn()`，機器人不會動，SDK 也不會回報錯誤。
  - 若 app 解除過鎖定，則離開前應呼叫 `lockWheel()` 鎖回去。解鎖後沒鎖回就結束 app，系統不會自動鎖回；之後別的 app 不解鎖、直接 `turn()` 也轉得動，直到有 app 呼叫 `lockWheel()`。
  - Unity：若 app 呼叫過 `Nuwa.UnlockWheel()`、之後沒有 `Nuwa.LockWheel()`，本包附帶的 `NuwaPlugins.aar` 會在按 HOME 鍵或 `Nuwa.ExitGame()` 收尾時，先停止移動、再鎖回輪子。切到別的 app 時，應在 `OnApplicationPause(true)` 裡自己停止並呼叫 `Nuwa.LockWheel()`。細節見 `references/movement.md`。
- **用速度 0 停止移動**：用 `move()`、`turn()`（Unity 是 `SetMove`、`SetTurn`）移動時，要停下來應呼叫 `move(0)`、`turn(0)`（Unity 是 `SetMove(0)`、`SetTurn(0)`）。
  - 不應用名稱帶 `Ex` 的停止方法代替，例如 Android 的 `stopTurnEx()`、Unity 的 `StopTurnEx()`。這些方法不在支援範圍內，`stopTurnEx()` 停不下 `turn()` 的轉動，機器人會照原速繼續轉。
  - `move(0)` 停得下前進後退，`turn(0)` 停得下轉向。
- **Unity：離開前隱藏表情臉**：Unity 的 `Nuwa.ShowFace()` 會順便把臉縮小。用 `Nuwa.ExitGame()` 或自己的離開按鈕結束時，應先呼叫 `Nuwa.HideFace()`，它會先把臉設回 1024×600 再隱藏。細節見 `references/face.md`。
  - 按 HOME 鍵時做不到：套件會先釋放 SDK，之後才輪到你的程式，這時呼叫 `HideFace` 已經沒有作用，套件自己的收尾也不隱藏臉。回到首頁時，系統會自己把縮小的臉恢復成全螢幕。
- **語音轉文字要連網**：語音轉文字用的是雲端辨識，機器人應連上網路。細節見 `references/speech-to-text.md`。

## 功能索引

下表是支援的功能和對應的說明檔。每個檔都有「支援的方法」表、Android 寫法、Unity 寫法和限制。表裡沒有的功能不在支援範圍內。

| 功能 | 說明檔 |
|---|---|
| 說話（文字轉語音） | `references/tts.md` |
| 動作播放（揮手、跳舞等預設動作） | `references/motion.md` |
| 表情臉（顯示、隱藏、臉部動畫、嘴型） | `references/face.md` |
| 指令辨識（說出預先設定的詞句） | `references/voice-command.md` |
| 語音轉文字（要連網） | `references/speech-to-text.md` |
| 觸碰與人體感應 | `references/touch.md` |
| 相機辨識（臉部追蹤） | `references/camera.md` |
| LED 燈 | `references/led.md` |
| 移動與轉向 | `references/movement.md` |

Unity 套件另外有讀語系和機型資訊的小工具：`NuwaLocalization.GetLanguage()`、`NuwaLocalization.GetCountry()`、`NuwaLocalization.GetLanguageAndCountry()`、`NuwaLocalization.GetLocaleToString()`（讀機器人的語系；類別是 `NuwaLocalization`，不是 `Nuwa`，寫成 `Nuwa.GetLanguage()` 會編譯失敗）和 `Nuwa.GetRobotType()`（讀機型類別）。NB3 的系統語言是繁中時，依序回傳 `zh`、`TW`、`zh_TW`、`zh_TW`，`GetRobotType()` 回傳 `kebbi`。`GetRobotType()` 在 Unity Editor 裡呼叫會丟出例外，只應在機器人上呼叫。

## 常見問題

下表列出編譯、初始化和常用功能出錯時看到的現象。錯誤訊息是原文照抄，先找跟你看到的訊息一樣的那一列。

| 現象或錯誤訊息 | 原因 | 怎麼處理 |
|---|---|---|
| 編譯失敗：`No matching variant of com.android.tools.build:gradle:7.4.2 was found`，下面寫 `compatible with Java 11 and the consumer needed ... Java 8` | 舊專案（Android Gradle Plugin 7.4.2）用 JDK 8 編譯 | 改用 JDK 11，見「準備開發環境」 |
| 編譯失敗：`D8: java.lang.NullPointerException: Cannot invoke "String.length()" because "<parameter1>" is null` | 舊專案（Android Gradle Plugin 7.4.2）用 JDK 21 以上編譯（21、26 都會）。新版 Android Studio 內附的就是 JDK 21 | 改用 JDK 11；或照「準備開發環境」的新版組合重建專案 |
| 建立機器人物件時閃退：`NoClassDefFoundError: Failed resolution of: Lcom/google/gson/Gson;` | 沒加 gson | 加入 `com.google.code.gson:gson:2.8.2` |
| 在 SDK 事件裡改畫面時閃退：`CalledFromWrongThreadException` | SDK 的事件不在主執行緒上 | 包在 `runOnUiThread(...)` 裡，見「快速上手：Android」第 3 步 |
| 呼叫 `move()`、`turn()` 後機器人不動，也沒有錯誤 | 輪子鎖著。接 USB 供電時會鎖 | 先呼叫 `unlockWheel()` |
| 播完動作後 app 畫面看起來正常，按鈕卻點不到 | `motionPlay` 的第二個參數傳了 `true`：動作視窗蓋住整個螢幕，播完不會自己關 | 沒有影片的動作傳 `false`；要傳 `true` 時，在 `onCompleteOfMotionPlay` 裡呼叫 `hideWindow(false)`。Unity 不應把 `autoFadein` 設成 `true`。見 `references/motion.md`「`show` 參數怎麼選」 |
| 離開 app 後，燈還停在 app 設的顏色 | 沒有交還 LED 控制權 | 見「離開 app 前的收尾規則」的交還 LED |
| 呼叫 `showFace()` 後沒有出現表情臉 | 表情臉服務還沒連上 | 等 `UnityFaceManager().isServiceConnected()` 回傳 true 再呼叫 |
| 語音轉文字或聽命令回傳 `_VOICETIMEOUT_`，`isError` 為 true | 開始收音後約 12 秒內，沒偵測到有人開始說話；有人說話，但周圍一直有聲音（播放影片、旁人交談、風扇）或離機器人太遠，雲端辨識不出字；或機器人網路斷了，雲端沒有回傳結果 | 讓說話的人靠近並面對機器人，把附近電腦和手機靜音，再試一次。用電腦喇叭播放錄音時偵測不到。仍然逾時，照下一列檢查機器人的網路 |
| 聽命令（`onMixUnderstandComplete`）回傳 `isError` 為 true，內容是 `GC_ERROR_API init ERROR` | 雲端辨識還沒準備好：機器人連不上網路，或剛開機、還沒登入雲端服務 | 確認機器人連得上網際網路（例如 `adb shell ping -c 1 speech.googleapis.com`）。連不上時，把機器人的 Wi-Fi 關掉再打開，等約 30 秒再試。機器人剛開機時，先等約 30 秒再開始收音 |
| 開始聽指令後沒有反應，也收不到任何通知 | 系統語言不是機器人販售地區的語言（例如台灣販售的機器改成日文或簡中） | 系統語言設回販售地區的語言，詞句也用這個語言；排查時也檢查另外的「語音語言」設定；app 自己設逾時。見 `references/voice-command.md`「詞句的寫法」 |
| Unity：開始臉部追蹤後，畫面上的按鈕按不動 | 相機服務的視窗取得焦點，Unity UI 失去焦點後忽略觸控 | 失焦時把 EventSystem 的焦點設回來。見 `references/camera.md`「相機啟動後的輸入焦點處理」 |
| Unity：拍機器人，app 收不到觸碰事件 | app 沒有自己呼叫 `Nuwa.requestSensor` | 服務就緒後自己呼叫一次。見 `references/touch.md` |
| Unity：訂閱了 `Nuwa.onWikiServiceStart`，卻一直沒收到 | 在 `Nuwa.init()` 之前訂閱，被 `init()` 清掉 | 先呼叫 `Nuwa.init()` 再訂閱，見「快速上手：Unity」第 3 步 |
| Unity：在事件裡改 UI 或物件時出錯，訊息含 `can only be called from the main thread` | 機器人的事件不在 Unity 主執行緒上 | 包在 `NuwaBootstrap.RunOnMainThread(...)` 裡 |
