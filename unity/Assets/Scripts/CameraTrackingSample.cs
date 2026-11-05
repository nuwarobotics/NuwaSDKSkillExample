using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>A live FACE_TRACK sample; no preview, face registration or actuator commands.</summary>
public class CameraTrackingSample : MonoBehaviour
{
    public bool Embedded;
    public Action MenuRequested;
    Text status, metrics;
    Button startButton, stopButton;
    RectTransform board;
    CameraUIFocus focusGuard;
    Font font;
    string statusKey="camera_wait";
    object[] statusArguments=Array.Empty<object>();
    bool hasRun;
    readonly List<Rect> faces=new List<Rect>();
    readonly List<RectTransform> boxes=new List<RectTransform>();
    Action<Nuwa.TrackData[]> trackHandler;
    bool active, paused;
    long generation;
    int frames, rateFrames;
    float beganAt, lastFrameAt, rateStart, fps, nextTextUpdate;

    public bool IsTracking => active;
    public int VisibleFaceCount => faces.Count;

    void Awake()
    {
        Screen.sleepTimeout=SleepTimeout.NeverSleep;
        font=SampleLocalization.Font;
        focusGuard=gameObject.AddComponent<CameraUIFocus>();
        BuildUI();
    }

    void BuildUI()
    {
        var canvasObject=new GameObject("Camera Sample UI",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
        canvasObject.transform.SetParent(transform,false);
        var canvas=canvasObject.GetComponent<Canvas>(); canvas.renderMode=RenderMode.ScreenSpaceOverlay;
        var scaler=canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution=new Vector2(1024,600); scaler.matchWidthOrHeight=0.5f;
        var root=canvasObject.GetComponent<RectTransform>();
        var background=Panel(root,"Background",new Color32(242,246,251,255)); Stretch(background);
        var heading=Label(root,"camera_title",28,TextAnchor.MiddleLeft);
        Top(heading.rectTransform,24,Embedded?104:16,44);
        status=Label(root,"",20,TextAnchor.MiddleLeft);
        Top(status.rectTransform,24,Embedded?152:64,34);

        board=Panel(root,"Camera coordinates",new Color32(16,26,44,255));
        board.anchorMin=new Vector2(0,0.23f); board.anchorMax=new Vector2(1,1);
        board.offsetMin=new Vector2(24,0); board.offsetMax=new Vector2(-24,Embedded?-200:-120);
        var description=Label(board,"camera_description",15,TextAnchor.LowerLeft);
        description.color=new Color32(189,206,225,255); Stretch(description.rectTransform);
        description.rectTransform.offsetMin=new Vector2(12,8); description.rectTransform.offsetMax=new Vector2(-12,-8);

        metrics=Label(root,"",18,TextAnchor.MiddleLeft);
        var mr=metrics.rectTransform; mr.anchorMin=new Vector2(0,0.14f); mr.anchorMax=new Vector2(1,0.22f);
        mr.offsetMin=new Vector2(24,0); mr.offsetMax=new Vector2(-24,0);
        var controls=new GameObject("Controls",typeof(RectTransform),typeof(HorizontalLayoutGroup));
        controls.transform.SetParent(root,false);
        var cr=controls.GetComponent<RectTransform>(); cr.anchorMin=new Vector2(0,0); cr.anchorMax=new Vector2(1,0);
        cr.pivot=new Vector2(0.5f,0); cr.sizeDelta=new Vector2(-48,52); cr.anchoredPosition=new Vector2(0,18);
        var layout=controls.GetComponent<HorizontalLayoutGroup>();
        layout.spacing=12; layout.childForceExpandWidth=true; layout.childForceExpandHeight=true;
        layout.childControlWidth=true; layout.childControlHeight=true;
        startButton=MakeButton(cr,"camera_start",new Color32(24,102,170,255),StartTracking);
        stopButton=MakeButton(cr,"camera_stop_btn",new Color32(188,47,60,255),()=>StopTracking("camera_stopped"));
        MakeButton(cr,Embedded?"main_menu":"exit",new Color32(65,82,106,255),()=> {
            StopTracking(Embedded?"camera_returning":"camera_exiting");
            if(Embedded) MenuRequested?.Invoke(); else Nuwa.ExitGame();
        });
        if(EventSystem.current==null) {
            var events=new GameObject("EventSystem",typeof(EventSystem),typeof(StandaloneInputModule));
            events.transform.SetParent(transform,false);
        }
        UpdateButtons();
    }

    static RectTransform Panel(Transform parent,string name,Color color)
    {
        var go=new GameObject(name,typeof(RectTransform),typeof(Image)); go.transform.SetParent(parent,false);
        go.GetComponent<Image>().color=color; go.GetComponent<Image>().raycastTarget=false;
        return go.GetComponent<RectTransform>();
    }
    Text Label(Transform parent,string text,int size,TextAnchor alignment)
    {
        var go=new GameObject("Label",typeof(RectTransform),typeof(Text)); go.transform.SetParent(parent,false);
        var label=go.GetComponent<Text>(); label.text=text; label.font=font; label.fontSize=size; label.alignment=alignment;
        if(SampleLocalization.HasKey(text)) go.AddComponent<LocalizedSampleText>().Configure(text);
        label.color=new Color32(25,42,70,255); label.raycastTarget=false;
        label.horizontalOverflow=HorizontalWrapMode.Wrap; label.verticalOverflow=VerticalWrapMode.Truncate;
        return label;
    }
    Button MakeButton(Transform parent,string caption,Color color,UnityEngine.Events.UnityAction action)
    {
        var rect=Panel(parent,caption,color); rect.GetComponent<Image>().raycastTarget=true;
        var button=rect.gameObject.AddComponent<Button>(); button.targetGraphic=rect.GetComponent<Image>();
        button.onClick.AddListener(action);
        var label=Label(rect,caption,20,TextAnchor.MiddleCenter); label.color=Color.white; Stretch(label.rectTransform);
        return button;
    }
    static void Stretch(RectTransform rect)
    {
        rect.anchorMin=Vector2.zero; rect.anchorMax=Vector2.one; rect.offsetMin=rect.offsetMax=Vector2.zero;
    }
    static void Top(RectTransform rect,float x,float y,float h)
    {
        // Stretch horizontally, leaving the same margin at both edges.
        rect.anchorMin=new Vector2(0,1); rect.anchorMax=new Vector2(1,1); rect.pivot=new Vector2(0.5f,1);
        rect.sizeDelta=new Vector2(-2*x,h); rect.anchoredPosition=new Vector2(0,-y);
    }

    public void StartTracking()
    {
        if(active || paused || !NuwaBootstrap.Ready) return;
        long token=++generation;
        active=true; hasRun=true; focusGuard.TrackingActive=true; frames=rateFrames=0; fps=0;
        beganAt=rateStart=Time.realtimeSinceStartup; lastFrameAt=-1;
        trackHandler=data=> {
            var snapshot=data==null?null:(Nuwa.TrackData[])data.Clone();
            NuwaBootstrap.RunOnMainThread(()=>ReceiveFrame(token,snapshot));
        };
        Nuwa.onTrack+=trackHandler;
        SetStatus("camera_wait_frame"); RenderMetrics();
        try {
            Nuwa.startRecognition(Nuwa.NuwaRecognition.FACE_TRACK);
            Debug.Log("NUWA_CAMERA start session="+token+" type=FACE_TRACK");
        } catch(Exception error) {
            Debug.LogException(error); StopTracking("camera_start_failed",error.GetType().Name);
        }
        UpdateButtons();
    }

    void ReceiveFrame(long token,Nuwa.TrackData[] data)
    {
        if(!active || paused || !isActiveAndEnabled || token!=generation) return;
        float now=Time.realtimeSinceStartup;
        frames++; rateFrames++; lastFrameAt=now; faces.Clear();
        if(data!=null) foreach(var item in data)
            if(FaceTrackingGeometry.TryParse(item,out Rect face)) faces.Add(face);
        if(now-rateStart>=1) { fps=rateFrames/(now-rateStart); rateFrames=0; rateStart=now; }
        SetStatus(faces.Count==0?"camera_none":"camera_faces",faces.Count);
        DrawBoxes();
        if(frames==1 || rateFrames==0) Debug.Log("NUWA_CAMERA frame session="+token+" count="+frames+" faces="+faces.Count);
    }

    public void StopTracking(string reason,params object[] arguments)
    {
        ++generation; bool wasActive=active; active=false;
        if(trackHandler!=null) { Nuwa.onTrack-=trackHandler; trackHandler=null; }
        if(focusGuard!=null) focusGuard.TrackingActive=false;
        faces.Clear(); DrawBoxes();
        // Stop even with zero faces. HOME may already have released the SDK.
        if(wasActive && NuwaBootstrap.Ready) {
            try { Nuwa.stopRecognition(); }
            catch(Exception error) { Debug.LogException(error); reason=SampleLocalization.Text(reason,arguments)+" ("+SampleLocalization.Text("camera_stop_failed")+")"; arguments=Array.Empty<object>(); }
        }
        SetStatus(reason,arguments); RenderMetrics();
        UpdateButtons(); Debug.Log("NUWA_CAMERA stop reason="+reason);
    }

    void DrawBoxes()
    {
        if(board==null) return;
        for(int i=0;i<faces.Count;i++) {
            if(i>=boxes.Count) boxes.Add(CreateBox());
            Rect mapped=FaceTrackingGeometry.Map(faces[i],board.rect.size);
            var box=boxes[i]; box.gameObject.SetActive(true);
            box.anchoredPosition=mapped.center; box.sizeDelta=mapped.size;
        }
        for(int i=faces.Count;i<boxes.Count;i++) boxes[i].gameObject.SetActive(false);
    }
    RectTransform CreateBox()
    {
        var go=new GameObject("Face box",typeof(RectTransform)); go.transform.SetParent(board,false);
        var box=go.GetComponent<RectTransform>(); box.anchorMin=box.anchorMax=Vector2.zero; box.pivot=new Vector2(0.5f,0.5f);
        Color green=new Color32(70,227,177,255);
        var top=Panel(box,"Top",green); top.anchorMin=new Vector2(0,1); top.anchorMax=Vector2.one; top.sizeDelta=new Vector2(0,3); top.anchoredPosition=Vector2.zero;
        var bottom=Panel(box,"Bottom",green); bottom.anchorMin=Vector2.zero; bottom.anchorMax=new Vector2(1,0); bottom.sizeDelta=new Vector2(0,3); bottom.anchoredPosition=Vector2.zero;
        var left=Panel(box,"Left",green); left.anchorMin=Vector2.zero; left.anchorMax=new Vector2(0,1); left.sizeDelta=new Vector2(3,0); left.anchoredPosition=Vector2.zero;
        var right=Panel(box,"Right",green); right.anchorMin=new Vector2(1,0); right.anchorMax=Vector2.one; right.sizeDelta=new Vector2(3,0); right.anchoredPosition=Vector2.zero;
        return box;
    }
    void UpdateButtons()
    {
        if(startButton!=null) startButton.interactable=NuwaBootstrap.Ready && !active && !paused;
        if(stopButton!=null) stopButton.interactable=active;
    }
    void Update()
    {
        UpdateButtons();
        if(active && !NuwaBootstrap.Ready) { StopTracking("camera_service_stopped"); return; }
        if(!active) {
            if(frames==0 && NuwaBootstrap.Ready && statusKey=="camera_wait") SetStatus("camera_ready");
            return;
        }
        float now=Time.realtimeSinceStartup;
        if(lastFrameAt>=0 && now-lastFrameAt>1) { faces.Clear(); DrawBoxes(); SetStatus("camera_data_interrupted"); }
        else if(lastFrameAt<0 && now-beganAt>10) SetStatus("camera_no_data");
        if(now<nextTextUpdate) return;
        nextTextUpdate=now+0.25f;
        RenderMetrics();
    }
    void LateUpdate() { if(active) DrawBoxes(); }
    void OnApplicationPause(bool value)
    {
        paused=value;
        if(value) StopTracking("camera_paused");
        UpdateButtons();
    }
    void OnEnable() { SampleLocalization.Changed+=RefreshLanguage; RefreshLanguage(); }
    void OnDisable() { SampleLocalization.Changed-=RefreshLanguage; StopTracking("camera_disabled"); }
    void SetStatus(string key,params object[] arguments)
    {
        statusKey=key; statusArguments=arguments;
        if(status!=null) status.text=SampleLocalization.Text(key,arguments);
    }
    void RefreshLanguage()
    {
        if(status!=null) status.text=SampleLocalization.Text(statusKey,statusArguments);
        RenderMetrics();
    }
    void RenderMetrics()
    {
        if(metrics==null) return;
        if(!active) { metrics.text=SampleLocalization.Text(hasRun?"camera_received":"camera_hint",frames); return; }
        string position=faces.Count==0?SampleLocalization.Text("camera_no_face"):
            SampleLocalization.Text("camera_position",faces[0].x,faces[0].y,faces[0].width,faces[0].height);
        metrics.text=SampleLocalization.Text("camera_metrics",frames,fps,position);
    }
}
