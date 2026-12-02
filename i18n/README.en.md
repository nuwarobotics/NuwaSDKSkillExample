<sub>**English** · [繁體中文](README.zh-TW.md) · [简体中文](README.zh-CN.md) · [日本語](README.ja.md)</sub>

# NUWA Robot Android / Unity Samples and AI Development Guide

This repo is for developers who want to write apps for NUWA robots. NUWA is a robot brand, and this repo covers two models, NB3 and NB2. The robot itself is an Android device.

The repo contains an Android sample app and a Unity sample app. They show how to make the robot speak, move, light its LEDs, respond to touch, listen for voice commands and track faces. It also contains an SDK guide, called the skill. The skill is written for AI coding assistants (Claude Code, Codex), and people can read it directly too; it is written in English, with a [Traditional Chinese version](../skill/nuwa-robot-sdk.zh-TW/SKILL.md) for reference. You can build and run the samples without an AI assistant.

https://github.com/user-attachments/assets/df0afbc8-3aff-468b-bfb8-ffed9f68447e

## Directory layout

| Path | Contents |
|---|---|
| [`android/`](../android/README.md) | Android sample project |
| [`unity/`](../unity/README.md) | Unity sample project |
| [`skill/nuwa-robot-sdk/`](../skill/nuwa-robot-sdk/SKILL.md) | The skill. `sdk/` holds the SDK file for Android (`.aar`), and the Unity package |
| [`skill/nuwa-robot-sdk.zh-TW/`](../skill/nuwa-robot-sdk.zh-TW/SKILL.md) | Traditional Chinese version of the skill, for reference. The English version is authoritative |
| `i18n/` | Other language versions of this README |

## Model names

| Model | Model number | Android version |
|---|---|---|
| NB3 | AIR-H300 | Android 15 |
| NB2 | AIR-H201 | Android 9 |

## Before you start

The samples must be installed on the robot to see any effect; on a PC you can only build them. You therefore need a NUWA robot.

Next, decide whether to develop with Android or Unity. We suggest starting with the Android sample, because most of the SDK guide was verified with an Android app. Choosing Android requires Java and Android Studio; choosing Unity requires Unity (the Unity sample is built with Unity 2022.3.62f3).

## Get started

1. Connect the robot to your computer with a USB cable or over Wi‑Fi. The connection uses adb. See the "Connect to the robot (adb)" section of the skill: [SKILL.md](../skill/nuwa-robot-sdk/SKILL.md#connect-to-the-robot-adb).
2. Build and install by following the README for your platform: [Android](../android/README.md), [Unity](../unity/README.md).

## Known limitation and project settings

Speak voice commands in the language of the region the robot is sold in, and set the robot's system language to that language. If the system language is switched to another region's language (for example Japanese or Simplified Chinese on a robot sold in Taiwan), the robot does not start listening. The "Voice commands" section of each sample README lists the phrases.

The samples use minSdk 28 and targetSdk 33. The Unity sample README covers the Unity Target API Level setting.

## Install the skill (for AI coding assistants, optional)

To use the skill, copy the `skill/nuwa-robot-sdk/` folder into your AI assistant's skills directory (for Claude Code, `~/.claude/skills/`). Once it is installed, your AI assistant reads this guide automatically when you ask it to write a robot app.

The skill is a folder: `SKILL.md` and `references/` are the guide, and `sdk/` holds the SDK files.

Run one of these commands from the repo root:

- Claude Code:
  ```bash
  mkdir -p ~/.claude/skills && cp -R skill/nuwa-robot-sdk ~/.claude/skills/
  ```
  You should then see `~/.claude/skills/nuwa-robot-sdk/SKILL.md`. Invoke it with `/nuwa-robot-sdk`.
- Codex:
  ```bash
  mkdir -p ~/.agents/skills && cp -R skill/nuwa-robot-sdk ~/.agents/skills/
  ```
  You should then see `~/.agents/skills/nuwa-robot-sdk/SKILL.md`. Invoke it with `$nuwa-robot-sdk`.

## License

This project is licensed under the Apache License 2.0. Full text: [LICENSE](../LICENSE). Copyright 2026 Nuwa Robotics.
