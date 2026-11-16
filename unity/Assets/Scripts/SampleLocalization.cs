using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;

// Values index the translation arrays in Strings: never renumber; append new languages at the end.
public enum SampleLanguage { TraditionalChinese=0, English=1, Japanese=2, SimplifiedChinese=3 }

public static class SampleLocalization
{
    static SampleLanguage language=DefaultLanguageFor(SystemLocaleTag);   // UI language always follows the robot system language
    static Font font;
    public static event Action Changed;
    public static SampleLanguage Language => language;
    public static Font Font => font!=null?font:(font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));   // Unity built-in font (Arial)
    public static IEnumerable<string> Keys => Strings.Keys;
    // Command phrases follow the ROBOT system locale (not the app UI language). Inference: ASR is bound to it.
    public static string SystemLocaleTag => systemTag!=null?systemTag:(systemTag=ReadSystemLocaleTag());
    public static string[] RecognitionPhrases => PhrasesFor(SystemLocaleTag);
    static string systemTag;
    static readonly string[][] GreetingTable={
        new[]{"早安","你好嗎"},          // 0 zh-TW / HK / Hant
        new[]{"早上好","你好吗"},        // 1 zh-CN / SG / Hans / zh
        new[]{"おはよう","お元気ですか"}, // 2 ja
        new[]{"good morning","how are you"} // 3 en and every other locale
    };
    public static string[][] AllGreetingSets => GreetingTable;

    static string ReadSystemLocaleTag()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        try {
            // Robot system locale (ignores any per-app locale), same source as the Android sample.
            using(var resources=new AndroidJavaClass("android.content.res.Resources"))
            using(var system=resources.CallStatic<AndroidJavaObject>("getSystem"))
            using(var configuration=system.Call<AndroidJavaObject>("getConfiguration"))
            using(var locales=configuration.Call<AndroidJavaObject>("getLocales"))
            using(var first=locales.Call<AndroidJavaObject>("get",0))
                return first.Call<string>("toLanguageTag");
        } catch(Exception e) { Debug.LogWarning("NUWA_LOCALE locale read failed: "+e.Message); }
#endif
        return "en";
    }
    // Tag such as zh-Hant-TW, zh_CN, ja-JP, en-US -> 0 TW, 1 CN, 2 ja, 3 other.
    public static int GreetingGroup(string tag)
    {
        string[] part=(tag??"").Replace('_','-').ToLowerInvariant().Split('-');
        if(part[0]=="ja") return 2;
        if(part[0]!="zh") return 3;
        // Script wins over region (zh-TW-Hans is Simplified), as in Android VoiceGreetings.Lang.of.
        for(int i=1;i<part.Length;i++) {
            if(part[i]=="hant") return 0;
            if(part[i]=="hans") return 1;
        }
        for(int i=1;i<part.Length;i++) {
            if(part[i]=="tw" || part[i]=="hk" || part[i]=="mo") return 0;
            if(part[i]=="cn" || part[i]=="sg") return 1;
        }
        return 1;
    }
    public static string[] PhrasesFor(string tag) { return GreetingTable[GreetingGroup(tag)]; }
    public static SampleLanguage DefaultLanguageFor(string tag)
    {
        switch(GreetingGroup(tag)) {
            case 0: return SampleLanguage.TraditionalChinese;
            case 1: return SampleLanguage.SimplifiedChinese;
            case 2: return SampleLanguage.Japanese;
            default: return SampleLanguage.English;
        }
    }
    // Re-read the system language (app start, return from Settings) and notify the UI.
    public static void RefreshFromSystem()
    {
        systemTag=ReadSystemLocaleTag();
        language=DefaultLanguageFor(systemTag);
        Changed?.Invoke();
        Debug.Log("NUWA_LOCALE language="+language+" system="+systemTag);
    }

    // Every entry follows the SampleLanguage values: Traditional Chinese / English / Japanese / Simplified Chinese.
    static readonly Dictionary<string,string[]> Strings=new Dictionary<string,string[]> {
        {"app_title",new[]{"NUWA Unity 範例","NUWA UNITY SAMPLES","NUWA Unity サンプル","NUWA Unity 范例"}},
        {"menu",new[]{"選單","Menu","メニュー","菜单"}},
        {"fixed_tab",new[]{"固定測試","Fixed tests","基本テスト","固定测试"}},
        {"camera_tab",new[]{"臉部追蹤","Face tracking","顔追跡","脸部追踪"}},
        {"exit",new[]{"離開","Exit","終了","离开"}},
        {"menu_title",new[]{"選擇要操作的範例","Choose a sample","サンプルを選択","选择要操作的范例"}},
        {"menu_description",new[]{"固定測試：說話、揮手、LED、表情臉、拍頭與語音指令。\n\n臉部追蹤：顯示臉的位置，可開始／停止並查看座標。\n\n可隨時用上方頁籤切換；切換時會停止目前的功能。","Fixed tests: speech, wave motion, LEDs, face, head touch and voice command.\n\nFace tracking: live face position, Start / Stop and coordinates.\n\nSwitch with the tabs above. Switching stops the current sample.","基本テスト：音声、手振り、LED、表情、頭のタッチ、音声コマンド。\n\n顔追跡：顔の位置と座標を表示し、開始・停止できます。\n\n上のタブで切り替えます。切り替えると実行中の機能は停止します。","固定测试：说话、挥手、LED、表情脸、拍头与语音指令。\n\n脸部追踪：显示脸的位置，可开始／停止并查看座标。\n\n可随时用上方页签切换；切换时会停止目前的功能。"}},
        {"open_fixed",new[]{"開啟固定測試","Open fixed tests","基本テストを開く","打开固定测试"}},
        {"open_camera",new[]{"開啟臉部追蹤","Open face tracking","顔追跡を開く","打开脸部追踪"}},
        {"fixed_title",new[]{"固定測試 / T0–T6","FIXED TESTS / T0-T6","基本テスト / T0–T6","固定测试 / T0–T6"}},
        {"fixed_start",new[]{"開始／重跑","Start / restart","開始／再実行","开始／重跑"}},
        {"fixed_stop",new[]{"停止測試","Stop tests","テストを停止","停止测试"}},
        {"asr_only",new[]{"只測語音","ASR only","音声のみ","只测语音"}},
        {"main_menu",new[]{"回主選單","Main menu","メインメニュー","回主菜单"}},
        {"service_ready",new[]{"機器人已就緒","Robot ready","ロボット接続済み","机器人已就绪"}},
        {"service_wait",new[]{"等待機器人服務…","Connecting...","ロボット接続待ち…","等待机器人服务…"}},
        {"task0",new[]{"T0  機器人服務","T0  Robot service","T0  ロボット接続","T0  机器人服务"}},
        {"task1",new[]{"T1  說話：你好，我是凱比","T1  Speech greeting","T1  あいさつを話す","T1  说话：你好，我是凯比"}},
        {"task2",new[]{"T2  揮手動作","T2  Wave motion","T2  手を振る","T2  挥手动作"}},
        {"task3",new[]{"T3  紅色 LED，再交還控制權","T3  Red LEDs, then return control","T3  赤色 LED、制御権を返す","T3  红色 LED，再交还控制权"}},
        {"task4",new[]{"T4  顯示、隱藏表情臉","T4  Show and hide robot face","T4  表情を表示・非表示","T4  显示、隐藏表情脸"}},
        {"task5",new[]{"T5  拍一下機器人的頭","T5  Tap the robot's head","T5  ロボットの頭をタッチ","T5  拍一下机器人的头"}},
        {"task6",new[]{"T6  語音：{1} / {2}","T6  ASR: {1} / {2}","T6  音声：{1} / {2}","T6  语音：{1} / {2}"}},
        {"result_done",new[]{"完成","DONE","完了","完成"}},
        {"result_fail",new[]{"失敗","FAIL","失敗","失败"}},
        {"result_skip",new[]{"略過","SKIP","スキップ","略过"}},
        {"caption_ready",new[]{"按開始執行固定測試。","Press Start to run the fixed tests.","開始ボタンで基本テストを実行します。","按开始运行固定测试。"}},
        {"caption_wait",new[]{"等待機器人服務…","Waiting for robot service...","ロボットの接続を待っています…","等待机器人服务…"}},
        {"caption1",new[]{"T1 說話中，等待完成回呼。","T1 Speaking. Waiting for completion.","T1 音声の完了を待っています。","T1 说话中，等待完成回呼。"}},
        {"caption2",new[]{"T2 播放揮手動作。","T2 Playing the wave motion.","T2 手振り動作を再生中。","T2 播放挥手动作。"}},
        {"caption3",new[]{"T3 紅色 LED 維持兩秒。","T3 Red LEDs for two seconds.","T3 赤色 LED を 2 秒間点灯。","T3 红色 LED 维持两秒。"}},
        {"caption4",new[]{"T4 顯示表情臉兩秒。","T4 Showing the robot face for two seconds.","T4 表情を 2 秒間表示。","T4 显示表情脸两秒。"}},
        {"caption5",new[]{"T5 請拍一下頭，最多等 30 秒。","T5 Please tap the robot's head (30 seconds).","T5 頭をタッチしてください（30 秒）。","T5 请拍一下头，最多等 30 秒。"}},
        {"caption6_prepare",new[]{"T6 準備語音指令。","T6 Preparing voice commands.","T6 音声コマンドを準備中。","T6 准备语音指令。"}},
        {"caption6_listen",new[]{"T6 機器人系統語言＝{0}，請說：{1} 或 {2}","T6 Robot system language = {0}. Please say: {1} or {2}","T6 ロボットのシステム言語＝{0}。「{1}」または「{2}」と話してください。","T6 机器人系统语言＝{0}，请说：{1} 或 {2}"}},
        {"caption6_timeout",new[]{"語音指令在 20 秒內未收到結果（包含指令集準備時間）。請檢查機器人設定中的「系統語言」與「語音語言」，再重新執行。此結果無法確認是否為語言不支援。","No voice-command result was received within 20 seconds, including phrase-set preparation. Check “System language” and “Voice language” in the robot’s Settings, then retry. This does not confirm that the language is unsupported.","フレーズセットの準備を含め、20秒以内に音声コマンドの結果を受信できませんでした。ロボットの設定で「システム言語」と「音声言語」を確認してから、再実行してください。これだけでは言語が非対応かどうかは判断できません。","语音指令在20秒内未收到结果（包含指令集准备时间）。请检查机器人设置中的“系统语言”和“语音语言”，再重新运行。此结果无法确认是否为语言不受支持。"}},
        {"caption_finished",new[]{"固定測試結束，請查看各項結果。","All fixed tests finished. Review the results below.","基本テストが終了しました。結果を確認してください。","固定测试结束，请查看各项结果。"}},
        {"caption_stopped",new[]{"已停止，可按開始重跑。","Stopped. Press Start to run again.","停止しました。開始ボタンで再実行できます。","已停止，可按开始重跑。"}},
        {"caption_switch",new[]{"切換範例，已停止原功能。","Stopped when switching samples.","切り替えのため実行中の機能を停止しました。","切换范例，已停止原功能。"}},
        {"caption_leaving",new[]{"離開固定測試，已停止。","Stopped when leaving fixed tests.","基本テストを終了し、停止しました。","离开固定测试，已停止。"}},
        {"caption_paused",new[]{"已暫停，返回後請按開始。","Paused. Press Start after returning.","一時停止しました。戻ったら開始してください。","已暂停，返回后请按开始。"}},
        {"caption_service_stopped",new[]{"服務已中斷，恢復後請重新開始。","Robot service stopped. Restart after reconnecting.","接続が切れました。再接続後に開始してください。","服务已中断，恢复后请重新开始。"}},
        {"caption_hub_closed",new[]{"範例選單已關閉。","Sample hub closed.","サンプルメニューを閉じました。","范例菜单已关闭。"}},
        {"caption_exiting",new[]{"正在離開…","Exiting app...","終了中…","正在离开…"}},
        {"camera_title",new[]{"臉部追蹤 / UNITY","FACE TRACKING / UNITY","顔追跡 / UNITY","脸部追踪 / UNITY"}},
        {"camera_wait",new[]{"等待機器人服務…","Waiting for robot service...","ロボットの接続を待っています…","等待机器人服务…"}},
        {"camera_ready",new[]{"已就緒，按開始追蹤。","Ready. Press Start to track.","準備完了。追跡を開始してください。","已就绪，按开始追踪。"}},
        {"camera_start",new[]{"開始追蹤","Start tracking","追跡を開始","开始追踪"}},
        {"camera_stop_btn",new[]{"停止追蹤","Stop","追跡を停止","停止追踪"}},
        {"camera_wait_frame",new[]{"正在啟動相機，等待資料…","Starting camera; waiting for frames...","カメラを起動し、データを待っています…","正在启动相机，等待数据…"}},
        {"camera_none",new[]{"追蹤中，目前沒有偵測到臉。","Tracking | no face detected","追跡中｜顔が見つかりません","追踪中，目前没有侦测到脸。"}},
        {"camera_faces",new[]{"追蹤中，偵測到 {0} 張臉。","Tracking | faces: {0}","追跡中｜顔：{0}","追踪中，侦测到 {0} 张脸。"}},
        {"camera_description",new[]{"640×480｜左右鏡像座標示意｜無影像預覽","640 x 480 | mirrored coordinates | no image preview","640×480｜左右反転座標｜映像プレビューなし","640×480｜左右镜像座标示意｜无图像预览"}},
        {"camera_hint",new[]{"按開始啟用臉部追蹤。","Press Start to begin face tracking.","開始ボタンで顔追跡を開始します。","按开始激活脸部追踪。"}},
        {"camera_no_face",new[]{"沒有臉","no face","顔なし","没有脸"}},
        {"camera_metrics",new[]{"資料 {0} 筆｜每秒 {1:0.0} 筆｜{2}","{0} frames | {1:0.0} frames/s | {2}","{0} 件｜毎秒 {1:0.0} 件｜{2}","数据 {0} 笔｜每秒 {1:0.0} 笔｜{2}"}},
        {"camera_position",new[]{"x={0:0} y={1:0} 寬={2:0} 高={3:0}","x={0:0} y={1:0} w={2:0} h={3:0}","x={0:0} y={1:0} 幅={2:0} 高さ={3:0}","x={0:0} y={1:0} 宽={2:0} 高={3:0}"}},
        {"camera_stopped",new[]{"已停止，按開始可重新追蹤。","Stopped. Press Start to restart.","停止しました。開始ボタンで再開できます。","已停止，按开始可重新追踪。"}},
        {"camera_received",new[]{"累計收到 {0} 筆資料，需手動重新開始。","Received {0} frames. Restart manually to track again.","受信データ：{0} 件。再開には開始ボタンを押してください。","累计收到 {0} 笔数据，需手动重新开始。"}},
        {"camera_start_failed",new[]{"無法開始：{0}","Start failed: {0}","開始できません：{0}","无法开始：{0}"}},
        {"camera_stop_failed",new[]{"停止指令失敗","stop command failed","停止コマンドに失敗","停止指令失败"}},
        {"camera_data_interrupted",new[]{"追蹤資料中斷，請停止後重試。","Tracking data interrupted. Stop and retry.","追跡データが途切れました。停止して再試行してください。","追踪数据中断，请停止后重试。"}},
        {"camera_no_data",new[]{"尚無追蹤資料，請確認服務或重試。","No tracking data yet. Check the service or retry.","追跡データがありません。接続を確認して再試行してください。","尚无追踪数据，请确认服务或重试。"}},
        {"camera_paused",new[]{"已暫停，返回後請按開始。","Paused. Press Start after returning.","一時停止しました。戻ったら開始してください。","已暂停，返回后请按开始。"}},
        {"camera_disabled",new[]{"追蹤已停止，可重新開始。","Tracking stopped. Press Start to restart.","追跡は停止しています。開始ボタンで再開できます。","追踪已停止，可重新开始。"}},
        {"camera_service_stopped",new[]{"服務中斷，重新連線後可再開始。","Robot service stopped. Restart after reconnecting.","接続が切れました。再接続後に開始してください。","服务中断，重新连接后可再开始。"}},
        {"camera_returning",new[]{"返回選單中…","Returning to menu...","メニューに戻ります…","返回菜单中…"}},
        {"camera_exiting",new[]{"正在離開範例…","Exiting sample...","サンプルを終了します…","正在离开范例…"}}
    };

    public static bool HasKey(string key) { return key!=null && Strings.ContainsKey(key); }
    public static string Text(string key,params object[] arguments) { return TextFor(language,key,arguments); }
    // Pure lookup in a given language (used by the Editor checks).
    public static string TextFor(SampleLanguage lang,string key,params object[] arguments)
    {
        if(key==null) return "";
        string value=Strings.TryGetValue(key,out string[] options)?options[(int)lang]:key;
        if(arguments==null || arguments.Length==0) {
            // The ASR prompt/label show the robot locale tag and the registered phrases.
            if(key=="caption6_listen" || key=="task6") { var p=RecognitionPhrases; arguments=new object[]{SystemLocaleTag,p[0],p[1]}; }
            else return value;
        }
        return string.Format(CultureInfo.InvariantCulture,value,arguments);
    }
    // phrases==null accepts the phrases of every language; the runtime passes the registered pair.
    public static bool MatchesGreeting(string value,string[] phrases=null)
    {
        string normalized=Normalize(value);
        if(normalized.Length==0) return false;
        if(phrases!=null) { foreach(string p in phrases) if(normalized==Normalize(p)) return true; return false; }
        foreach(var set in GreetingTable) foreach(string p in set) if(normalized==Normalize(p)) return true;
        return false;
    }
    public static string Normalize(string value)
    {
        string v=(value??"").Normalize(NormalizationForm.FormKC).ToLowerInvariant();
        v=Regex.Replace(v,@"\s+"," ").Trim();
        v=v.Trim(' ','.','!','?','。','！','？','、',',','，');
        // CJK text has no word spaces: drop any whitespace touching a CJK character.
        v=Regex.Replace(v,@"(?<=[\u3040-\u30ff\u3400-\u9fff])\s+|\s+(?=[\u3040-\u30ff\u3400-\u9fff])","");
        return v.Trim(' ','.','!','?','。','！','？','、',',','，');
    }
}
