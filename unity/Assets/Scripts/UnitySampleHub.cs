using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>One SDK/bootstrap, two mutually exclusive samples, persistent navigation.</summary>
public class UnitySampleHub : MonoBehaviour
{
    Font font;
    GameObject languagePopup;
    readonly string[] taskResults=new string[7];
    string fixedCaptionKey="caption_ready";
    RectTransform root;
    GameObject menuView, fixedView, fixedObject, cameraObject;
    Text serviceStatus, fixedCaption;
    readonly Text[] results=new Text[7];
    readonly Button[] tabs=new Button[3];
    Button beginFixed, stopFixed, asrOnly;
    RobotEvaluation evaluation;
    CameraTrackingSample cameraSample;
    int selected=-1;

    public int SelectedMode => selected;
    public RobotEvaluation FixedEvaluation => evaluation;
    public CameraTrackingSample CameraSample => cameraSample;

    void Awake()
    {
        font=SampleLocalization.Font;
        BuildUI();
        fixedObject=new GameObject("Fixed test feature"); fixedObject.transform.SetParent(transform,false);
        fixedObject.SetActive(false);
        evaluation=fixedObject.AddComponent<RobotEvaluation>(); evaluation.ManagedByHub=true;
        evaluation.CaptionChanged=ShowFixedCaption;
        evaluation.ResultChanged=(task,result,detail)=>SetResult(task,result);
        cameraObject=new GameObject("Face tracking feature"); cameraObject.transform.SetParent(transform,false);
        cameraObject.SetActive(false);
        cameraSample=cameraObject.AddComponent<CameraTrackingSample>(); cameraSample.Embedded=true;
        cameraSample.MenuRequested=SelectMenu;
        SelectMenu();
    }

    void BuildUI()
    {
        var canvasObject=new GameObject("Sample navigation",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
        canvasObject.transform.SetParent(transform,false);
        var canvas=canvasObject.GetComponent<Canvas>(); canvas.renderMode=RenderMode.ScreenSpaceOverlay; canvas.sortingOrder=20;
        var scaler=canvasObject.GetComponent<CanvasScaler>(); scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution=new Vector2(1024,600); scaler.matchWidthOrHeight=0.5f;
        root=canvasObject.GetComponent<RectTransform>();
        menuView=View("Main menu");
        Label(menuView.transform,"menu_title",32,116,50);
        var description=Label(menuView.transform,"menu_description",22,188,220);
        description.alignment=TextAnchor.UpperLeft;
        Buttons(menuView.transform,new[]{"open_fixed","open_camera"},new UnityEngine.Events.UnityAction[]{SelectFixed,SelectCamera});

        fixedView=View("Fixed test UI");
        Label(fixedView.transform,"fixed_title",28,104,42);
        fixedCaption=Label(fixedView.transform,"",22,152,42);
        for(int i=0;i<results.Length;i++) results[i]=Label(fixedView.transform,TaskName(i)+"   --",20,210+i*36,32);
        var fixedButtons=Buttons(fixedView.transform,new[]{"fixed_start","fixed_stop","asr_only","main_menu"},new UnityEngine.Events.UnityAction[]{RunFixed,()=>evaluation.StopEvaluation("caption_stopped"),RunAsr,SelectMenu},out beginFixed,out stopFixed);
        asrOnly=fixedButtons[2];

        var header=Panel(root,"Navigation background",new Color32(228,236,246,255));
        Top(header,0,0,88);
        Label(root,"app_title",20,1,31);
        serviceStatus=Label(root,"",16,4,27); serviceStatus.alignment=TextAnchor.MiddleRight;
        var languageLabel=Label(root,"language_label",13,1,29);
        languageLabel.alignment=TextAnchor.MiddleCenter;
        languageLabel.rectTransform.anchorMin=new Vector2(0.6f,1);
        languageLabel.rectTransform.anchorMax=new Vector2(0.8f,1);
        languageLabel.rectTransform.sizeDelta=new Vector2(0,29);
        var nav=Row(root,"Navigation",true);
        tabs[0]=Button(nav,"menu",SelectMenu);
        tabs[1]=Button(nav,"fixed_tab",SelectFixed);
        tabs[2]=Button(nav,"camera_tab",SelectCamera);
        Button(nav,"language",()=>languagePopup.SetActive(!languagePopup.activeSelf));
        Button(nav,"exit",()=> { StopFeatures("caption_exiting"); Nuwa.ExitGame(); });
        BuildLanguagePopup();
        if(EventSystem.current==null) {
            var go=new GameObject("EventSystem",typeof(EventSystem),typeof(StandaloneInputModule));
            go.transform.SetParent(transform,false);
        }
    }

    public void SelectMenu() { Select(0); }
    public void SelectFixed() { Select(1); }
    public void SelectCamera() { Select(2); }
    void Select(int mode)
    {
        if(languagePopup!=null) languagePopup.SetActive(false);
        if(selected==mode) return;
        StopFeatures("caption_switch");
        selected=mode; menuView.SetActive(mode==0); fixedView.SetActive(mode==1);
        fixedObject.SetActive(mode==1); cameraObject.SetActive(mode==2);
        for(int i=0;i<tabs.Length;i++) tabs[i].GetComponent<Image>().color=i==mode?new Color32(24,102,170,255):new Color32(65,82,106,255);
        Debug.Log("NUWA_HUB select mode="+new[]{"menu","fixed","camera"}[mode]);
    }
    void StopFeatures(string reason)
    {
        if(evaluation!=null && fixedObject.activeSelf) {
            evaluation.StopEvaluation(reason); fixedObject.SetActive(false);
        }
        if(cameraSample!=null && cameraObject.activeSelf) {
            cameraSample.StopTracking(reason); cameraObject.SetActive(false);
        }
    }
    public void RunFixed()
    {
        if(selected!=1 || !NuwaBootstrap.Ready) return;
        evaluation.StopEvaluation(null);
        for(int i=0;i<results.Length;i++) { taskResults[i]=null; results[i].text=TaskName(i)+"   --"; }
        evaluation.BeginEvaluation();
    }
    public void RunAsr()
    {
        if(selected!=1 || !NuwaBootstrap.Ready || evaluation.IsRunning) return;
        evaluation.StopEvaluation(null); taskResults[6]=null;
        results[6].text=TaskName(6)+"   --";
        evaluation.BeginEvaluation(true);
    }
    void Update()
    {
        serviceStatus.text=SampleLocalization.Text(NuwaBootstrap.Ready?"service_ready":"service_wait");
        beginFixed.interactable=NuwaBootstrap.Ready && !evaluation.IsRunning;
        asrOnly.interactable=NuwaBootstrap.Ready && !evaluation.IsRunning;
        stopFixed.interactable=evaluation.IsRunning;
    }
    void OnApplicationPause(bool paused) { if(paused && selected!=0) SelectMenu(); }
    void OnDestroy() { StopFeatures("caption_hub_closed"); }

    static string TaskName(int task) { return SampleLocalization.Text("task"+task); }
    void SetResult(int task,string result)
    {
        taskResults[task]=result;
        results[task].text=TaskName(task)+"   "+SampleLocalization.Text("result_"+result);
    }
    void ShowFixedCaption(string caption)
    {
        fixedCaptionKey=caption;
        fixedCaption.text=SampleLocalization.Text(caption);
    }
    void RefreshLanguage()
    {
        if(fixedCaption!=null) fixedCaption.text=SampleLocalization.Text(fixedCaptionKey);
        for(int i=0;i<results.Length;i++) if(results[i]!=null)
            results[i].text=TaskName(i)+"   "+(taskResults[i]==null?"--":SampleLocalization.Text("result_"+taskResults[i]));
    }
    void BuildLanguagePopup()
    {
        var popup=Panel(root,"Languages",Color.white);
        popup.anchorMin=new Vector2(0.5f,1); popup.anchorMax=new Vector2(0.8f,1);
        popup.pivot=new Vector2(0.5f,1); popup.sizeDelta=new Vector2(-12,224); popup.anchoredPosition=new Vector2(0,-82);
        languagePopup=popup.gameObject;
        var layout=popup.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.spacing=3; layout.padding=new RectOffset(4,4,4,4);
        layout.childControlWidth=layout.childControlHeight=layout.childForceExpandWidth=layout.childForceExpandHeight=true;
        string[] captions={"繁體中文 (Traditional Chinese)","English","简体中文 (Simplified Chinese)","日本語 (Japanese)"};
        var languages=new[]{SampleLanguage.TraditionalChinese,SampleLanguage.English,SampleLanguage.SimplifiedChinese,SampleLanguage.Japanese};
        for(int i=0;i<captions.Length;i++) {
            var language=languages[i];
            Button(popup,captions[i],()=> { SampleLocalization.SetLanguage(language); languagePopup.SetActive(false); });
        }
        languagePopup.SetActive(false);
    }
    void OnEnable() { SampleLocalization.Changed+=RefreshLanguage; RefreshLanguage(); }
    void OnDisable() { SampleLocalization.Changed-=RefreshLanguage; }
    GameObject View(string name)
    {
        var view=Panel(root,name,new Color32(242,246,251,255));
        view.anchorMin=Vector2.zero; view.anchorMax=Vector2.one; view.offsetMin=view.offsetMax=Vector2.zero;
        return view.gameObject;
    }
    Text Label(Transform parent,string text,int size,float y,float height)
    {
        var go=new GameObject("Label",typeof(RectTransform),typeof(Text)); go.transform.SetParent(parent,false);
        var label=go.GetComponent<Text>(); label.font=font; label.text=text; label.fontSize=size;
        if(SampleLocalization.HasKey(text)) go.AddComponent<LocalizedSampleText>().Configure(text);
        label.color=new Color32(25,42,70,255); label.alignment=TextAnchor.MiddleLeft; label.raycastTarget=false;
        label.horizontalOverflow=HorizontalWrapMode.Wrap; label.verticalOverflow=VerticalWrapMode.Truncate;
        Top(label.rectTransform,24,y,height); return label;
    }
    static RectTransform Panel(Transform parent,string name,Color color)
    {
        var go=new GameObject(name,typeof(RectTransform),typeof(Image)); go.transform.SetParent(parent,false);
        go.GetComponent<Image>().color=color; go.GetComponent<Image>().raycastTarget=false;
        return go.GetComponent<RectTransform>();
    }
    static void Top(RectTransform rect,float margin,float y,float height)
    {
        rect.anchorMin=new Vector2(0,1); rect.anchorMax=Vector2.one; rect.pivot=new Vector2(0.5f,1);
        rect.sizeDelta=new Vector2(-2*margin,height); rect.anchoredPosition=new Vector2(0,-y);
    }
    static RectTransform Row(Transform parent,string name,bool top=false)
    {
        var go=new GameObject(name,typeof(RectTransform),typeof(HorizontalLayoutGroup)); go.transform.SetParent(parent,false);
        var rect=go.GetComponent<RectTransform>();
        if(top) Top(rect,24,34,42);
        else {
            rect.anchorMin=Vector2.zero; rect.anchorMax=new Vector2(1,0); rect.pivot=new Vector2(0.5f,0);
            rect.sizeDelta=new Vector2(-48,52); rect.anchoredPosition=new Vector2(0,18);
        }
        var layout=go.GetComponent<HorizontalLayoutGroup>(); layout.spacing=12;
        layout.childControlWidth=layout.childControlHeight=layout.childForceExpandWidth=layout.childForceExpandHeight=true;
        return rect;
    }
    Button Button(Transform parent,string caption,UnityEngine.Events.UnityAction action)
    {
        var rect=Panel(parent,caption,new Color32(24,102,170,255)); rect.GetComponent<Image>().raycastTarget=true;
        var button=rect.gameObject.AddComponent<Button>(); button.targetGraphic=rect.GetComponent<Image>(); button.onClick.AddListener(action);
        var label=Label(rect,caption,19,0,0); label.color=Color.white; label.alignment=TextAnchor.MiddleCenter;
        label.rectTransform.anchorMin=Vector2.zero; label.rectTransform.anchorMax=Vector2.one;
        label.rectTransform.offsetMin=label.rectTransform.offsetMax=Vector2.zero;
        return button;
    }
    void Buttons(Transform parent,string[] captions,UnityEngine.Events.UnityAction[] actions)
    {
        Buttons(parent,captions,actions,out _,out _);
    }
    Button[] Buttons(Transform parent,string[] captions,UnityEngine.Events.UnityAction[] actions,out Button first,out Button second)
    {
        var row=Row(parent,"Controls"); first=second=null;
        var buttons=new Button[captions.Length];
        for(int i=0;i<captions.Length;i++) {
            var button=Button(row,captions[i],actions[i]);
            buttons[i]=button;
            if(i==0) first=button; if(i==1) second=button;
        }
        return buttons;
    }
}
