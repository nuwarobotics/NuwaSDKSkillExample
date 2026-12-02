<sub>[English](../README.md) · [繁體中文](README.zh-TW.md) · [简体中文](README.zh-CN.md) · **日本語**</sub>

# NUWA ロボット Android／Unity サンプルと AI 開発ガイド

この repo は、NUWA ロボット向けのアプリを作る開発者のためのものです。NUWA はロボットのブランドで、この repo が対象とする機種は NB3 と NB2 です。ロボット本体が Android 端末です。

repo には Android のサンプルアプリと Unity のサンプルアプリが入っており、ロボットに話させる、動かす、LED を光らせる、タッチに反応させる、音声コマンドを聞き取らせる、顔を追跡させる方法を示します。また、SDK の説明書（skill と呼びます）も入っています。skill は AI コーディングアシスタント（Claude Code、Codex）が読むために書かれていますが、人が直接読むこともできます。説明は英語で書かれています。AI アシスタントがなくてもサンプルのビルドと実行はできます。

https://github.com/user-attachments/assets/df0afbc8-3aff-468b-bfb8-ffed9f68447e

## ディレクトリ構成

| パス | 内容 |
|---|---|
| [`android/`](../android/i18n/README.ja.md) | Android サンプルプロジェクト |
| [`unity/`](../unity/i18n/README.ja.md) | Unity サンプルプロジェクト |
| [`skill/nuwa-robot-sdk/`](../skill/nuwa-robot-sdk/SKILL.md) | skill。`sdk/` に Android 用の SDK ファイル（`.aar`）と Unity 用のパッケージがあります |
| `i18n/` | この説明書のほかの言語版 |

## 機種名

| 機種 | 型番 | Android バージョン |
|---|---|---|
| NB3 | AIR-H300 | Android 15 |
| NB2 | AIR-H201 | Android 9 |

## 始める前に

サンプルはロボットにインストールしないと動作を確認できず、PC ではビルドまでしかできません。そのため NUWA ロボットが 1 台必要です。

次に、Android と Unity のどちらで作るかを決めます。SDK の説明の大部分は Android アプリで検証したため、まず Android のサンプルを動かすことをお勧めします。Android を選ぶ場合は Java と Android Studio が必要です。Unity を選ぶ場合は Unity が必要です（Unity サンプルは Unity 2022.3.62f3 でビルドしています）。

## 始め方

1. USB ケーブルまたは Wi‑Fi でロボットをパソコンに接続します。接続には adb を使います。手順は skill の「Connect to the robot (adb)」（ロボットへの接続）の節にあります：[SKILL.md](../skill/nuwa-robot-sdk/SKILL.md#connect-to-the-robot-adb)。
2. 選んだプラットフォームのサンプル README に従ってビルドとインストールを行います：[Android](../android/i18n/README.ja.md)、[Unity](../unity/i18n/README.ja.md)。

## 既知の制限とプロジェクト設定

音声コマンドは、ロボットの販売地域の言語で話してください。システム言語もその言語に設定します。システム言語をほかの地域の言語に切り替えた場合（たとえば台湾で販売されたロボットを日本語や簡体字中国語にした場合）、ロボットは聞き取りを始めません。話すフレーズは各サンプルの README の「音声コマンド」に載っています。

サンプルは minSdk 28、targetSdk 33 を使います。Unity の Target API Level の設定は Unity サンプルの README にあります。

## skill のインストール（AI コーディングアシスタント向け・任意）

skill を使うには、`skill/nuwa-robot-sdk/` フォルダーを AI アシスタントの skills ディレクトリ（Claude Code なら `~/.claude/skills/`）にコピーしてください。インストールすると、AI アシスタントにロボットアプリの作成を頼んだときに、この説明書を自動で読みます。

skill は 1 つのフォルダーです。`SKILL.md` と `references/` が説明書、`sdk/` が SDK ファイルです。

repo のルートで、次のどちらかを実行します。

- Claude Code：
  ```bash
  mkdir -p ~/.claude/skills && cp -R skill/nuwa-robot-sdk ~/.claude/skills/
  ```
  `~/.claude/skills/nuwa-robot-sdk/SKILL.md` ができるはずです。呼び出しは `/nuwa-robot-sdk` です。
- Codex：
  ```bash
  mkdir -p ~/.agents/skills && cp -R skill/nuwa-robot-sdk ~/.agents/skills/
  ```
  `~/.agents/skills/nuwa-robot-sdk/SKILL.md` ができるはずです。呼び出しは `$nuwa-robot-sdk` です。

## ライセンス

本プロジェクトは Apache License 2.0 で提供します。全文：[LICENSE](../LICENSE)。Copyright 2026 Nuwa Robotics。
