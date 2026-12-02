<sub>[English](../README.md) · **繁體中文** · [简体中文](README.zh-CN.md) · [日本語](README.ja.md)</sub>

# NUWA 機器人 Android／Unity 範例與 AI 開發說明

這個 repo 提供給要在 NUWA 機器人上開發 app 的開發者。NUWA 是機器人品牌，本 repo 涵蓋 NB3 和 NB2 兩種機型；機器人本身就是一台 Android 裝置。

repo 裡有一個 Android 範例 app 和一個 Unity 範例 app，示範如何讓機器人說話、做動作、亮燈、回應觸碰、聽語音指令和追蹤人臉。另外有一份 SDK 說明，稱為 skill。skill 是寫給 AI 程式助手（Claude Code、Codex）讀的，人也可以直接閱讀，說明為英文，另有[繁體中文對照版](../skill/nuwa-robot-sdk.zh-TW/SKILL.md)；不使用 AI 助手也能編譯和執行範例。

https://github.com/user-attachments/assets/bf404777-8f34-4bba-a117-7731545f4f90

## 目錄結構

| 路徑 | 內容 |
|---|---|
| [`android/`](../android/i18n/README.zh-TW.md) | Android 範例專案 |
| [`unity/`](../unity/i18n/README.zh-TW.md) | Unity 範例專案 |
| [`skill/nuwa-robot-sdk/`](../skill/nuwa-robot-sdk/SKILL.md) | skill。`sdk/` 裡有 Android 用的 SDK 檔（`.aar`）和 Unity 用的套件 |
| [`skill/nuwa-robot-sdk.zh-TW/`](../skill/nuwa-robot-sdk.zh-TW/SKILL.md) | skill 的繁體中文對照版，內容以英文版為準 |
| `i18n/` | 本說明的其他語言版本 |

## 機型名稱

| 機型 | 型號 | Android 版本 |
|---|---|---|
| NB3 | AIR-H300 | Android 15 |
| NB2 | AIR-H201 | Android 9 |

## 開始之前

範例要安裝到機器人上才看得到效果，在電腦上只能編譯，所以你需要一台 NUWA 機器人。

接著決定用 Android 還是 Unity 開發。建議先跑 Android 範例，因為 SDK 說明大部分是用 Android app 驗證的。選 Android 需要 Java 和 Android Studio；選 Unity 需要 Unity（Unity 範例以 Unity 2022.3.62f3 建置）。

## 開始使用

1. 用 USB 線或 Wi‑Fi 把機器人連上電腦。連線使用 adb，做法見 skill 的〈Connect to the robot (adb)〉一節：[SKILL.md](../skill/nuwa-robot-sdk/SKILL.md#connect-to-the-robot-adb)。
2. 照所選平台的範例 README 編譯和安裝：[Android](../android/i18n/README.zh-TW.md)、[Unity](../unity/i18n/README.zh-TW.md)。

## 已知限制與專案設定

語音指令要用機器人販售地區的語言說，系統語言也要設成這個語言。系統語言改成其他地區的語言時（例如台灣販售的機器改成日文或簡中），機器人不會開始聽。要說的句子列在各範例 README 的「語音指令」一節。

範例使用 minSdk 28、targetSdk 33。Unity 的 Target API Level 設定見 Unity 範例 README。

## 安裝 skill（給 AI 程式助手用，選配）

要使用 skill，請把 `skill/nuwa-robot-sdk/` 資料夾複製到 AI 助手的 skills 目錄（Claude Code 是 `~/.claude/skills/`）。安裝後，你請 AI 助手寫機器人 app 時，它會自動讀這份說明。

skill 是一個資料夾：`SKILL.md` 和 `references/` 是說明，`sdk/` 是 SDK 檔。

請在 repo 根目錄執行下列其中一個指令：

- Claude Code：
  ```bash
  mkdir -p ~/.claude/skills && cp -R skill/nuwa-robot-sdk ~/.claude/skills/
  ```
  完成後應出現 `~/.claude/skills/nuwa-robot-sdk/SKILL.md`，用 `/nuwa-robot-sdk` 呼叫。
- Codex：
  ```bash
  mkdir -p ~/.agents/skills && cp -R skill/nuwa-robot-sdk ~/.agents/skills/
  ```
  完成後應出現 `~/.agents/skills/nuwa-robot-sdk/SKILL.md`，用 `$nuwa-robot-sdk` 呼叫。

## 授權

本專案採用 Apache License 2.0，全文見 [LICENSE](../LICENSE)。Copyright 2026 Nuwa Robotics。
