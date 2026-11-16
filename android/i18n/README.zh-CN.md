<sub>[English](../README.md) · [繁體中文](README.zh-TW.md) · **简体中文** · [日本語](README.ja.md)</sub>

# NUWA 机器人 Android 示例

这个 Android app 使用 NUWA 机器人 SDK，演示说话、听人说话、播放动作、亮灯、回应触碰、移动、语音指令和相机脸部追踪。打开 app 后先选情境，再按「开始／重跑」。

运行示例需要 Android Studio 2025.3.3（内附 JDK 21）、一台 NB3，以及一条 USB 线或同一个 Wi‑Fi 网络。连接机器人的方法见 skill 的[Connect to the robot (adb)](../../skill/nuwa-robot-sdk/SKILL.md#connect-to-the-robot-adb)。

语音指令用机器人销售地区的语言说时，可以识别，详见下方「语音指令」。

## 主要文件

| 路径 | 内容 |
|---|---|
| `app/src/main/java/com/example/nuwahello/ScenarioActivity.java` | 主画面和五个情境 |
| 同一文件夹的 `CameraTrackingActivity.java`、`FaceTrackingGeometry.java`、`FaceTrackingView.java` | 脸部追踪 |
| 同一文件夹的 `VoiceGreetings.java` | 语音指令的四语问候语和比对 |
| `app/src/main/res/values*/strings.xml` | 界面文字（英文、繁中、简中、日文） |
| `app/libs/` | NUWA Android SDK 文件 |

## 构建和安装

1. 用 Android Studio 打开这个 `android/` 文件夹。第一次开会自动产生 `local.properties`，指到你的 Android SDK。
2. 在终端进到这个 `android/` 文件夹，构建并跑单元测试：
   ```bash
   ./gradlew testDebugUnitTest assembleDebug
   ```
   用命令行时，`JAVA_HOME` 应指到 JDK 21（macOS：`<Android Studio 安装位置>/Contents/jbr/Contents/Home`）。
3. 安装并启动：
   ```bash
   adb -s <序号> install -r app/build/outputs/apk/debug/app-debug.apk
   adb -s <序号> shell am start -n com.example.nuwasample.android/com.example.nuwahello.ScenarioActivity
   ```
   `<序号>` 是 `adb devices` 列出的第一栏；Wi‑Fi 连接时是 `<机器人 IP>:8888`。

项目设置：包名 `com.example.nuwasample.android`、minSdk 28、targetSdk 33、compileSdk 36。

## 操作

1. 打开 app，等右上角显示「服务就绪」（机器人上负责说话、动作等功能的系统服务已连上）。
2. 点上方标签页选情境，按「开始／重跑」。红色「■ 停止」随时可以中止。切标签页、按 HOME 也会停止目前的情境。
3. 下方可以选「单次」「循环本项」「轮播三情境」，以及每轮之间隔几秒。脸部追踪不参加循环和轮播。

| 情境 | 做什么 | 要人做什么 |
|---|---|---|
| 对话 | 听一句话转成文字，再念回来 | 看到提示后说一句话 |
| 交互玩具 | 依序测试拍头、胸、两手、长按头，再测灯和动作暂停 | 照提示触碰，最后按「观察正常／异常」 |
| 移动 | 解锁轮子，前进 1 秒、转向 1 秒，再锁回 | 拔掉 USB 和充电线，把机器人放在空旷地面，勾选确认后才会动 |
| 原固定流程 | 依序测服务就绪、说话、挥手、红灯、表情脸、拍头、语音指令 | 看到提示时拍头、说指令 |
| 脸部追踪 | 开相机追踪脸，画出方框和坐标 | 站到机器人前面 |

「交互玩具」和「移动」的结果要现场的人按「观察正常」才算通过。程序送出指令不等于灯真的亮、轮子真的动。

## 语言
app 没有语言菜单，界面跟随**机器人系统语言**。支持的界面语言是繁體中文、简体中文、日文和英文，其他系统语言显示英文。

机器人念出来的句子也跟随机器人系统语言。

## 语音指令

「原固定流程」的最后一项是语音指令：app 先登记两句话，等到机器人听到其中一句。

两句话照**机器人系统语言**选：

| 机器人系统语言 | 要说的话 |
|---|---|
| 繁体中文（zh-TW、zh-HK、zh-MO、zh-Hant） | 早安、你好嗎 |
| 简体中文（其他 zh） | 早上好、你好吗 |
| 日文 | おはよう、お元気ですか |
| 英文和其他语言 | good morning、how are you |

画面会显示「机器人系统语言＝<代码>，请说：…」。

识别出的文字必须和其中一句相同（不分大小写、忽略标点和多余空白）。

两句话照机器人系统语言选。

系统语言为繁中时识别得到「早安」，为英文时识别得到「good morning」。系统语言改成别的销售地区的语言（例如台湾销售的机器改成日文或简中）时，机器人不会开始听，app 也收不到任何通知。

这一项总共有 20 秒期限，包含准备两句话的时间。超时时画面会显示排查提示：请检查系统语言和另外的「语音语言」设置。app 不会自动重试，要再测请手动重跑这一项。

log 标签 `NUWA_SESSION` 会记下系统语言、登记的两句和收到的通知。

## 相机脸部追踪

按「开始追踪」后，有脸时画绿框，并显示第一张脸的 x、y、宽、高和每秒数据条数；没有脸时清掉方框。

方框是相机坐标（640×480）换算到屏幕的位置示意，没有相机画面预览。换算方式：等比例缩放置中、左右镜像。

按「停止追踪」、返回、按 HOME 都会关掉相机。回到 app 不会自动重开。

## 记录文件

每次运行会写一个 JSONL 文件到机器人的 `/sdcard/Android/data/com.example.nuwasample.android/files/sessions/`。里面可能有语音识别出的文字，分享前请先检查。
