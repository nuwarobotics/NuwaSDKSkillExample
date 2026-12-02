<sub>[English](../README.md) · [繁體中文](README.zh-TW.md) · **简体中文** · [日本語](README.ja.md)</sub>

# NUWA 机器人 Android／Unity 示例与 AI 开发说明

这个 repo 提供给要在 NUWA 机器人上开发 app 的开发者。NUWA 是机器人品牌，本 repo 涵盖 NB3 和 NB2 两种机型；机器人本身就是一台 Android 设备。

repo 里有一个 Android 示例 app 和一个 Unity 示例 app，示范如何让机器人说话、做动作、亮灯、回应触碰、听语音指令和追踪人脸。另外有一份 SDK 说明，称为 skill。skill 是写给 AI 程序助手（Claude Code、Codex）读的，人也可以直接阅读，说明为英文；不使用 AI 助手也能编译和运行示例。

https://github.com/user-attachments/assets/bf404777-8f34-4bba-a117-7731545f4f90

## 目录结构

| 路径 | 内容 |
|---|---|
| [`android/`](../android/i18n/README.zh-CN.md) | Android 示例项目 |
| [`unity/`](../unity/i18n/README.zh-CN.md) | Unity 示例项目 |
| [`skill/nuwa-robot-sdk/`](../skill/nuwa-robot-sdk/SKILL.md) | skill。`sdk/` 里有 Android 用的 SDK 文件（`.aar`）和 Unity 用的插件包 |
| `i18n/` | 本说明的其他语言版本 |

## 机型名称

| 机型 | 型号 | Android 版本 |
|---|---|---|
| NB3 | AIR-H300 | Android 15 |
| NB2 | AIR-H201 | Android 9 |

## 开始之前

示例要安装到机器人上才看得到效果，在电脑上只能编译，所以你需要一台 NUWA 机器人。

接着决定用 Android 还是 Unity 开发。建议先跑 Android 示例，因为 SDK 说明大部分是用 Android app 验证的。选 Android 需要 Java 和 Android Studio；选 Unity 需要 Unity（Unity 示例以 Unity 2022.3.62f3 构建）。

## 开始使用

1. 用 USB 线或 Wi‑Fi 把机器人连上电脑。连接使用 adb，做法见 skill 的〈Connect to the robot (adb)〉一节：[SKILL.md](../skill/nuwa-robot-sdk/SKILL.md#connect-to-the-robot-adb)。
2. 照所选平台的示例 README 编译和安装：[Android](../android/i18n/README.zh-CN.md)、[Unity](../unity/i18n/README.zh-CN.md)。

## 已知限制与项目设置

语音指令要用机器人销售地区的语言说，系统语言也要设成这个语言。系统语言改成其他地区的语言时（例如在台湾销售的机器改成日文或简中），机器人不会开始听。要说的句子列在各示例 README 的「语音指令」一节。

示例使用 minSdk 28、targetSdk 33。Unity 的 Target API Level 设置见 Unity 示例 README。

## 安装 skill（给 AI 程序助手用，选配）

要使用 skill，请把 `skill/nuwa-robot-sdk/` 文件夹复制到 AI 助手的 skills 目录（Claude Code 是 `~/.claude/skills/`）。安装后，你请 AI 助手写机器人 app 时，它会自动读这份说明。

skill 是一个文件夹：`SKILL.md` 和 `references/` 是说明，`sdk/` 是 SDK 文件。

请在 repo 根目录执行下列其中一个命令：

- Claude Code：
  ```bash
  mkdir -p ~/.claude/skills && cp -R skill/nuwa-robot-sdk ~/.claude/skills/
  ```
  完成后应出现 `~/.claude/skills/nuwa-robot-sdk/SKILL.md`，用 `/nuwa-robot-sdk` 调用。
- Codex：
  ```bash
  mkdir -p ~/.agents/skills && cp -R skill/nuwa-robot-sdk ~/.agents/skills/
  ```
  完成后应出现 `~/.agents/skills/nuwa-robot-sdk/SKILL.md`，用 `$nuwa-robot-sdk` 调用。

## 授权

本项目采用 Apache License 2.0，全文见 [LICENSE](../LICENSE)。Copyright 2026 Nuwa Robotics。
