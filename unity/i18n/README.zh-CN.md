<sub>[English](../README.md) · [繁體中文](README.zh-TW.md) · **简体中文** · [日本語](README.ja.md)</sub>

# NUWA 机器人 Unity 示例

这是一个 Unity 项目，会打包出一个 Android app，使用 NUWA 机器人的 Unity 插件包演示固定测试（说话、挥手、亮灯、表情脸、拍头、语音指令）和相机脸部追踪。两个功能在同一个 app 里，用上方标签页切换。

运行示例需要 Unity 2022.3.62f3（安装时勾选 Android Build Support、OpenJDK、Android SDK & NDK Tools）和一台 NB3。连接机器人的方法见 skill 的[Connect to the robot (adb)](../../skill/nuwa-robot-sdk/SKILL.md#connect-to-the-robot-adb)。

语音指令用机器人销售地区的语言说时，可以识别，详见下方「语音指令」。

## 主要文件

| 路径 | 内容 |
|---|---|
| `Assets/Scenes/Samples.unity` | 唯一的启动场景 |
| `Assets/Scripts/UnitySampleHub.cs` | 主菜单、标签页 |
| `Assets/Scripts/RobotEvaluation.cs` | 固定测试（说话、挥手、亮灯、表情脸、拍头、语音指令） |
| `Assets/Scripts/CameraTrackingSample.cs`、`FaceTrackingGeometry.cs`、`CameraUIFocus.cs` | 脸部追踪 |
| `Assets/Scripts/SampleLocalization.cs` | 四语界面文字、语音指令的问候语和比对 |
| `Assets/Scripts/NuwaBootstrap.cs` | 整个 app 唯一的 SDK 初始化，并把机器人事件丢回 Unity 主线程 |
| `Assets/Plugins/` | NUWA Unity 插件包（含 SDK 文件） |
| `Assets/Editor/` | 打包脚本和脱机检查 |

## 打包和安装

1. 用 Unity Hub 的 Add 选这个 `unity/` 文件夹，用 Unity 2022.3.62f3 打开，等导入和编译完成。
2. 选上方菜单 **NUWA → Build All Samples APK**。打包前会先跑 `Assets/Editor/` 的脱机检查，全部通过才会产出 `Builds/nuwa-unity-all-samples.apk`。
   - 命令行：
     ```bash
     <Unity 安装位置>/Unity.app/Contents/MacOS/Unity -batchmode -nographics -quit \
       -projectPath <这个 unity 文件夹> -buildTarget Android \
       -executeMethod BuildRobot.BuildAll -logFile build.log
     ```
3. 安装并启动：
   ```bash
   adb -s <序号> install -r Builds/nuwa-unity-all-samples.apk
   adb -s <序号> shell am start -n com.example.nuwasample.unity/com.u2a.sdk.NuwaUnityPlayerActivity
   ```
   `<序号>` 是 `adb devices` 列出的第一栏；Wi‑Fi 连接时是 `<机器人 IP>:8888`。

项目设置：包名 `com.example.nuwasample.unity`、minSdk 28、targetSdk 33、Mono、只勾 ARMv7。Target API Level 应保持 33：设为 Automatic 时可能解析成 API 36，SDK 一启动就出错。

## 操作

1. 打开 app，等画面显示「机器人已就绪」。
2. 上方标签页：「菜单」「固定测试」「脸部追踪」和「离开」。切标签页会先停止目前的功能。
3. **固定测试**：按「开始／重跑」依序跑下列各项；「只测语音」只跑语音指令；「停止测试」中止并交还 app 拿走的灯和动作控制。画面上把各项标为 T0 到 T6：
   - T0：等机器人服务就绪。
   - T1：说一句话。
   - T2：挥手。
   - T3：亮红灯。
   - T4：显示再隐藏表情脸（屏幕上的动画脸）。
   - T5：拍头。看到「请拍一下头」时拍头，最多等 30 秒。
   - T6：语音指令。

   每项结果显示「完成」「失败」或「略过」。灯（T3）和表情脸（T4）的「完成」表示指令已送出、固定等待时间已结束，不代表用眼睛确认过效果。
4. **脸部追踪**：按「开始追踪」，有脸时画绿框，并显示第一张脸的 x、y、宽、高和每秒数据条数；按「停止追踪」关掉相机。
5. 按 HOME 或离开 app 会停止目前功能；回到 app 不会自动重新开始。

## 语言
app 没有语言菜单，界面跟随**机器人系统语言**。支持的界面语言是繁體中文、简体中文、日文和英文，其他系统语言显示英文。

机器人在 T1 念的句子「你好，我是凱比」（凯比是机器人的名字）不随界面语言改变。

## 语音指令

语音指令这一项先登记两句话，机器人听到其中一句才算完成。两句话照**机器人系统语言**选，不照 app 界面语言：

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

这一项总共有 20 秒期限，包含准备两句话的时间。超时时这一项会标为略过（SKIP），画面显示排查提示：请检查系统语言和另外的「语音语言」设置。app 不会自动重试，要再测请手动重跑这一项。

Unity log 会记下系统语言、登记的两句和收到的通知。

## 相机脸部追踪

相机数据的坐标以 640×480 为准。方框换算到画面：等比例缩放置中、左右镜像、y 轴翻成 Unity UI 的方向。换算在 `FaceTrackingGeometry.cs`。

没有相机画面预览，只画方框和数字。

开始追踪后，相机服务的窗口会取得画面焦点，Unity 的按钮会暂时按不动。`CameraUIFocus.cs` 在追踪中把焦点设回来，所以「停止追踪」和标签页仍然按得到。

停止时一定会送停止指令，不管当下有没有脸。

停止、切页、按 HOME 后相机都会关掉。
