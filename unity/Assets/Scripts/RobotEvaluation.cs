using System;
using System.Collections;
using UnityEngine;

public class RobotEvaluation : MonoBehaviour
{
    public bool ManagedByHub;
    public Action<string> CaptionChanged;
    public Action<int,string,string> ResultChanged;
    public bool IsRunning => running;
    public string Caption => caption;
    volatile bool running;
    volatile int generation;
    int task;
    bool ttsComplete, ttsError, motionComplete, headTapped, grammarComplete, voiceComplete, voiceTimedOut;
    bool ledOwned, sensorOwned, faceShown;
    string motionFailure, voiceResult, voiceFailure;
    float motionStoppedAt = -1;
    float origin;
    string caption = "caption_wait";
    AndroidJavaObject nativeText;

    void Awake()
    {
        origin = Time.realtimeSinceStartup;
        Screen.sleepTimeout = SleepTimeout.NeverSleep;
        Debug.Log("NUWA_RUN UNITY_AWAKE wall="+DateTimeOffset.Now.ToString("o"));
        SetCaption(ManagedByHub?"caption_ready":"caption_wait");
    }
    void OnEnable()
    {
        Nuwa.onTTSComplete += TtsEnded;
        Nuwa.onCompleteOfMotionPlay += MotionEnded;
        Nuwa.onStopOfMotionPlay += MotionStopped;
        Nuwa.onErrorOfMotionPlay += MotionError;
        Nuwa.onTap += Tap;
        Nuwa.onGrammarState += Grammar;
        Nuwa.onLocalCommandComplete += Command;
        Nuwa.onLocalCommandException += CommandError;
        Nuwa.onMixUnderstandComplete += Understood;
    }
    void OnDisable()
    {
        StopEvaluation("caption_leaving");
        Nuwa.onTTSComplete -= TtsEnded;
        Nuwa.onCompleteOfMotionPlay -= MotionEnded;
        Nuwa.onStopOfMotionPlay -= MotionStopped;
        Nuwa.onErrorOfMotionPlay -= MotionError;
        Nuwa.onTap -= Tap;
        Nuwa.onGrammarState -= Grammar;
        Nuwa.onLocalCommandComplete -= Command;
        Nuwa.onLocalCommandException -= CommandError;
        Nuwa.onMixUnderstandComplete -= Understood;
    }
    void Mark(int n,string result,string info="")
    {
        Debug.Log("NUWA_EVAL T"+n+" "+result+" "+info);
        ResultChanged?.Invoke(n,result,info);
    }
    void Start() { if(!ManagedByHub) BeginEvaluation(); }
    public void BeginEvaluation(bool voiceOnly=false)
    {
        if(running || !isActiveAndEnabled) return;
        ++generation; running=true; task=0;
        ttsComplete=ttsError=motionComplete=headTapped=grammarComplete=voiceComplete=voiceTimedOut=false;
        motionFailure=voiceResult=voiceFailure=null; motionStoppedAt=-1;
        origin=Time.realtimeSinceStartup; SetCaption("caption_wait");
        Debug.Log("NUWA_RUN START generation="+generation+" mode="+(voiceOnly?"asr":"full"));
        StartCoroutine(voiceOnly?RunVoiceOnly():RunEvaluation());
    }
    public void StopEvaluation(string reason)
    {
        bool wasRunning=running; ++generation; running=false; StopAllCoroutines();
        if(NuwaBootstrap.Ready)
        {
            if(wasRunning) { Nuwa.stopTTS(); Nuwa.motionStop(); Nuwa.stopListen(); }
            if(sensorOwned) Nuwa.releaseSensor(1);
            if(faceShown) Nuwa.HideFace();
            ReturnLeds();
        }
        sensorOwned=faceShown=ledOwned=false;
        if(!string.IsNullOrEmpty(reason)) SetCaption(reason);
        if(wasRunning) Debug.Log("NUWA_RUN STOP generation="+generation+" reason="+reason);
    }
    void Update()
    {
        if(running && task>0 && !NuwaBootstrap.Ready)
            StopEvaluation("caption_service_stopped");
    }
    void Post(Action action)
    {
        int token=generation;
        NuwaBootstrap.RunOnMainThread(()=> {
            if(this!=null && running && isActiveAndEnabled && token==generation) action();
        });
    }
    IEnumerator Until(Func<bool> condition,float seconds)
    {
        float end=Time.realtimeSinceStartup+seconds;
        while(!condition() && Time.realtimeSinceStartup<end) yield return null;
    }
    IEnumerator RunEvaluation()
    {
        yield return Until(()=>NuwaBootstrap.ReceivedReadyEvent && NuwaBootstrap.Ready,12);
        if(!NuwaBootstrap.ReceivedReadyEvent || !NuwaBootstrap.Ready)
        {
            Mark(0,"fail","12秒內沒有服務就緒事件");
            for(int n=1;n<=6;n++) Mark(n,"skip","服務未就緒");
            Finish(); yield break;
        }
        Mark(0,"done","start_to_ready_s="+(Time.realtimeSinceStartup-origin).ToString("F3")+" ready_event_received="+NuwaBootstrap.ReceivedReadyEvent);

        task=1; SetCaption("caption1"); Nuwa.startTTS("你好，我是凱比");
        yield return Until(()=>ttsComplete,10);
        Mark(1,ttsComplete && !ttsError?"done":"fail",ttsComplete?"isError="+ttsError:"10秒無完成回呼");
        if(!ttsComplete) Nuwa.stopTTS();

        task=2; SetCaption("caption2"); Nuwa.motionPlay("666_RE_Bye",false);
        yield return Until(()=>motionComplete || motionFailure!=null ||
            (motionStoppedAt>=0 && Time.realtimeSinceStartup-motionStoppedAt>=0.5f),10);
        Mark(2,motionComplete?"done":"fail",motionComplete?"666_RE_Bye 完成回呼":
            motionFailure??(motionStoppedAt>=0?"停止後500ms無完成回呼":"10秒無完成回呼"));
        if(!motionComplete) Nuwa.motionStop();

        task=3; SetCaption("caption3"); Nuwa.disableSystemLED(); ledOwned=true;
        Nuwa.enableLed(Nuwa.LEDPosition.Head,true);
        Nuwa.setLedColor(Nuwa.LEDPosition.Head,new Color(1,0,0,1));
        yield return new WaitForSecondsRealtime(2);
        ReturnLeds(); Mark(3,"done","紅色指令已送出，維持2秒並交還");

        task=4; SetCaption("caption4");
        Nuwa.ShowFace(); faceShown=true; yield return new WaitForSecondsRealtime(2);
        Nuwa.HideFace(); faceShown=false; Mark(4,"done","顯示2秒後隱藏");

        task=5; Nuwa.requestSensor(1); sensorOwned=true;
        SetCaption("caption5"); yield return Until(()=>headTapped,30);
        Mark(5,headTapped?"done":"skip",headTapped?"Head":"沒人摸頭");
        Nuwa.releaseSensor(1); sensorOwned=false;

        yield return RunVoiceCommand();
        Finish(voiceTimedOut?"caption6_timeout":"caption_finished");
    }

    IEnumerator RunVoiceOnly()
    {
        yield return RunVoiceCommand();
        Finish(voiceTimedOut?"caption6_timeout":"caption_finished");
    }

    IEnumerator RunVoiceCommand()
    {
        task=6; SetCaption("caption6_prepare");
        float voiceDeadline=Time.realtimeSinceStartup+20;
        var phrases=SampleLocalization.RecognitionPhrases;
        Debug.Log("NUWA_DETAIL asr system_locale="+SampleLocalization.SystemLocaleTag+" phrases="+phrases[0]+" | "+phrases[1]);
        Nuwa.prepareGrammarToRobot("greetings",phrases);
        yield return Until(()=>grammarComplete || voiceComplete,20);
        if(grammarComplete && !voiceComplete)
        {
            StartListening();
            SetCaption("caption6_listen");
            yield return Until(()=>voiceComplete,Mathf.Max(0,voiceDeadline-Time.realtimeSinceStartup));
        }
        voiceTimedOut=!voiceComplete;   // no result in 20 s (grammar included): cause unknown, so only a troubleshooting hint
        Mark(6,voiceComplete && SampleLocalization.MatchesGreeting(voiceResult,phrases) && voiceFailure==null?"done":"skip",
            voiceFailure??(voiceComplete?"locale="+SampleLocalization.SystemLocaleTag+" result="+voiceResult:"20秒逾時（含文法建立）"));
        task=7; Nuwa.stopListen();
    }
    void Finish(string finalCaption="caption_finished")
    {
        running=false; ++generation;
        task=7; SetCaption(finalCaption);
        Debug.Log("NUWA_RUN COMPLETE awake_elapsed_s="+(Time.realtimeSinceStartup-origin).ToString("F3"));
    }
    void TtsEnded(bool error) { Post(()=> { if(task==1) { ttsComplete=true; ttsError=error; } }); }
    void MotionEnded(string name) { Post(()=> { if(task==2 && name=="666_RE_Bye") motionComplete=true; }); }
    void MotionStopped(string name) { Post(()=> { if(task==2 && name=="666_RE_Bye") motionStoppedAt=Time.realtimeSinceStartup; }); }
    void MotionError(int code) { Post(()=> { if(task==2) motionFailure="errorcode="+code; }); }
    void Tap(Nuwa.TouchEventType part) { Post(()=> { if(task==5 && part==Nuwa.TouchEventType.Head) headTapped=true; }); }
    void Grammar(bool error,string info) { Post(()=> {
        if(task!=6) return;
        Debug.Log("NUWA_DETAIL asr callback=grammar error="+error+" info="+info);
        if(error) { voiceComplete=true; voiceFailure="文法失敗 "+info; }
        else grammarComplete=true;
    }); }
    void Command(string json) { Post(()=> {
        if(task!=6) return;
        voiceResult=new Nuwa.NuwaVoiceRecognition(json).result;
        voiceComplete=true; Debug.Log("NUWA_DETAIL asr callback=local_command result="+voiceResult+" json="+json);
    }); }
    void CommandError(Nuwa.ResultType type,string json) { Post(()=> {
        if(task!=6) return;
        voiceFailure="辨識失敗 type="+type+" json="+json; voiceComplete=true;
        Debug.Log("NUWA_DETAIL asr callback=local_command_exception type="+type+" json="+json);
    }); }
    // Mixed mode reports speech outside the grammar here; the test counts it as not recognized.
    void Understood(bool error,Nuwa.ResultType type,string json) { CommandError(type,json); }
    void StartListening()
    {
        int token=generation;
#if UNITY_ANDROID && !UNITY_EDITOR
        using(var player=new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
        using(var activity=player.GetStatic<AndroidJavaObject>("currentActivity"))
            activity.Call("runOnUiThread",new AndroidJavaRunnable(()=> {
                if(running && token==generation) Nuwa.startMixUnderstand();
            }));
#else
        Nuwa.startMixUnderstand();
#endif
    }
    void ReturnLeds()
    {
        if(!ledOwned) return;
        foreach(Nuwa.LEDPosition led in new[]{Nuwa.LEDPosition.Head,Nuwa.LEDPosition.Chest,Nuwa.LEDPosition.RightHand,Nuwa.LEDPosition.LeftHand})
            Nuwa.enableLed(led,false);
        Nuwa.enableSystemLED(); ledOwned=false;
    }
    void OnApplicationPause(bool paused)
    {
        if(!paused) return;
        Debug.Log("NUWA_RUN UNITY_PAUSE ready="+NuwaBootstrap.Ready+" wall="+DateTimeOffset.Now.ToString("o"));
        StopEvaluation("caption_paused");
    }
    void SetCaption(string text)
    {
        caption=text; Debug.Log("NUWA_DETAIL UI "+SampleLocalization.Text(text));
        CaptionChanged?.Invoke(text);
        if(ManagedByHub) return;
#if UNITY_ANDROID && !UNITY_EDITOR
        using(var player=new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
        {
            var activity=player.GetStatic<AndroidJavaObject>("currentActivity");
            activity.Call("runOnUiThread",new AndroidJavaRunnable(()=> {
                if(nativeText==null)
                {
                    nativeText=new AndroidJavaObject("android.widget.TextView",activity);
                    nativeText.Call("setTextSize",36f);
                    nativeText.Call("setGravity",17);
                    nativeText.Call("setTextColor",unchecked((int)0xff273142));
                    nativeText.Call("setBackgroundColor",unchecked((int)0xfff8fafc));
                    using(var layout=new AndroidJavaObject("android.view.ViewGroup$LayoutParams",-1,-1))
                        activity.Call("addContentView",nativeText,layout);
                }
                nativeText.Call("setText",SampleLocalization.Text(text));
                activity.Dispose();
            }));
        }
#endif
    }
#if UNITY_EDITOR
    void OnGUI() { if(!ManagedByHub) GUI.Label(new Rect(30,30,700,100),SampleLocalization.Text(caption)); }
#endif
}
