using System;
using System.Collections.Generic;
using UnityEngine;
using System.Threading;
using System.Threading.Tasks;

public static partial class Nuwa
{
#if UNITY_ANDROID && !UNITY_EDITOR
	static AndroidJavaClass androidJavaClass {
		get {
			init();
			return jc;
		}
	}
	static AndroidJavaClass jc = null;
#else
    static bool isInitialized = false;
#endif

    public static void init()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
		if (jc != null) {
			return;
		}

        CheckKiwiState();
        Debug.Log("Unity : Nuwa AndroidJavaClass Instance");
		jc = new AndroidJavaClass("com.u2a.sdk.NuwaPlugin");
		jc.CallStatic("setNuwaCallback", new KiwiCallback());
		jc.CallStatic("getInstance", AndroidJavaUtility.currentActivity, Application.identifier);
#elif UNITY_WEBGL
        NuwaWeb.Init();
#else
        if (isInitialized)
        {
            return;
        }
        isInitialized = true;
        Debug.Log("Nuwa.init();");
#endif
    }

    static async Task CheckKiwiState()
    {
        bool isKiwiServiceStart = false;
        Debug.Log(">>>> task Delay, time : " + Time.timeSinceLevelLoad + ", kiwi start : " + isKiwiServiceStart);
        Nuwa.onWikiServiceStart = delegate {
            isKiwiServiceStart = true;
            Debug.Log(">>>>>>>>>>>>>mibo get kiwi start");
        };

        Nuwa.onWikiServiceStop = delegate {
            isKiwiServiceStart = false;
            Debug.Log(">>>>>>>>>>>>>mibo get kiwi false");
        };

        Nuwa.onWikiServiceCrash = delegate {
            Debug.Log(">>>>>>>>>  Mibo.onWikiServiceCrash  ");
        };

        Nuwa.onWikiServiceRecovery = delegate {
            Debug.Log(">>>>>>>>>  Mibo.onWikiServiceRecovery  ");
        };

        while (!isKiwiServiceStart)
        {
            await Task.Delay(3000);
            if (!isKiwiServiceStart)
            {
                ReGetInstance();
            }
        }
    }

    public enum RobotType
    {
        fail,
        None,
        kebbi,
        homeRobot,
        serviceRobot
    }

    private static RobotType mRobotType = RobotType.fail;

    public static RobotType GetRobotType()
    {
        if(mRobotType == RobotType.fail)
        {
            string type = "";
#if UNITY_ANDROID && !UNITY_EDITOR
            type = androidJavaClass.CallStatic<string>("getRobotType", AndroidJavaUtility.currentActivity);
#else
            mRobotType = RobotType.None;
#endif
            mRobotType = (RobotType)Enum.Parse(typeof(RobotType), type , true);
            Debug.Log($"RobotType : {type}, mRobotType : {mRobotType}");
        }
        return mRobotType;
    }

    static void ReGetInstance()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        androidJavaClass.CallStatic("getInstance", AndroidJavaUtility.currentActivity, Application.identifier);
#else
        Debug.Log("Mibo.ReGetInstance");
#endif
    }


    /// <summary> Play Face Animation and Robot Motion </summary>
    /// <param name="motionName"> motion name </param>
    public static void PlayMotion(string motionName)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        androidJavaClass.CallStatic("playMotion", motionName);
#else
        Debug.Log("Nuwa playFaceMotion : " + motionName);
#endif
    }


    public static void startTTS(string tts)
    {

        if (onStartTTs != null) onStartTTs();

#if UNITY_ANDROID && !UNITY_EDITOR
		androidJavaClass.CallStatic("startTTS", tts);
#elif UNITY_WEBGL 
		NuwaWeb.startTTS(tts);
#else
        Debug.Log("Nuwa.startTTS(" + tts + ");");
        if (onTTSComplete != null)
        {
            CompleteTTs();
        }
#endif
    }
    public static void startTTS(string tts, string locale)
    {

        if (onStartTTs != null) onStartTTs();

        Debug.Log($"start tts and locale:{tts}, {locale}");

#if UNITY_ANDROID && !UNITY_EDITOR
		androidJavaClass.CallStatic("startTTS", tts, locale);
#elif UNITY_WEBGL 
		NuwaWeb.startTTS(tts);
#else
        Debug.Log("Nuwa.startTTS(" + tts + ");");
        if (onTTSComplete != null)
        {
            CompleteTTs();
        }
#endif
    }

    private static async void CompleteTTs()
    {
        await Task.Delay(TimeSpan.FromSeconds(3));
        if (onTTSComplete != null)
            onTTSComplete(true);
    }

    /// <summary>
    /// Gets the machine name
    /// </summary>
    /// <param name="resource_package_name"></param>
    /// <returns></returns>
    public static string[] GetMachineName(string package_name = "")
    {
        string resource_package_name = "com.nuwarobotics.skupartner";
        if (!package_name.Equals(string.Empty))
            resource_package_name = package_name;
        Debug.Log("========GetMachineName===========");
        string[] Result = null;
#if UNITY_ANDROID && !UNITY_EDITOR

            // Get UnityPlayer first:
            var playerCls = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            // From it, get the current activity:
            var activity = playerCls.GetStatic<AndroidJavaObject>("currentActivity");
            // Also get the applicationContext:
            var applicationContext = activity.Call<AndroidJavaObject>("getApplicationContext");
            // Use createPackageContext to get the context of resource_package_name
            var otherContext = applicationContext.Call<AndroidJavaObject>("createPackageContext", resource_package_name, 0);
            //androidJavaClass.CallStatic<float>("getMotorPresentPossitionInDegree", mortorid);
		Result = androidJavaClass.CallStatic<String []>("GetMachineName", otherContext);
#else
        Debug.Log("Nuwa.GetText();");
#endif

        // Return getMachineName
        if (Result != null)
        {
            Debug.Log(" name : " + Result[0] + " , " + Result[1]);
        }
        return Result;
    }

    public static void stopTTS()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
		androidJavaClass.CallStatic("stopTTS");
#elif UNITY_WEBGL 
		NuwaWeb.stopTTS();
#else
        Debug.Log("Nuwa.stopTTS();");
#endif
    }

    public static void pauseTTS()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
		androidJavaClass.CallStatic("pauseTTS");
#elif UNITY_WEBGL 
		NuwaWeb.pauseTTS();
#else
        Debug.Log("Nuwa.pauseTTS();");
#endif
    }

    public static void resumeTTS()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
		androidJavaClass.CallStatic("resumeTTS");
#elif UNITY_WEBGL 
		NuwaWeb.resumeTTS();
#else
        Debug.Log("Nuwa.resumeTTS();");
#endif
    }

    public static void startWakeUp()
    {
        startWakeUp(true);
    }

    public static void startWakeUp(bool isAsync)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
		androidJavaClass.CallStatic("startWakeUp", isAsync);
#else
        Debug.Log("Nuwa.startWakeUp" + isAsync + "();");
#endif
    }

    #region Control Robot Face 
    /// <summary> Show Face </summary>
    public static void ShowFace()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        androidJavaClass.CallStatic("showFace");
#else
        Debug.Log("Nuwa Show Face");
#endif
    }

    /// <summary> Hide Face </summary>
    public static void HideFace()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        androidJavaClass.CallStatic("hideFace");
#else
        Debug.Log("Nuwa Hide Face");
#endif
    }



    /// <summary> Change Face Size and Postion </summary>
    public static void ChangeFace(int x, int y, int w, int h)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        androidJavaClass.CallStatic("changeFaceSizeAndPosition", x, y, w, h);
#else
        Debug.LogFormat("Nuwa Change Face, size x:{0} y:{1} , pos w:{2} h:{3}", x, y, w, h);
#endif
    }
    #endregion

    public static void setRecognizeLanguage(string language)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
		androidJavaClass.CallStatic("setRecognizeLanguage",language);
#else
        Debug.Log("Nuwa.setRecognizeLanguage(" + language + ");");
#endif
    }

    /// <summary>
    /// Set Speak Parameter
    /// </summary>
    /// <param name="key"> use "speed" or "pitch" </param>
    /// <param name="value"> value between 1 to 9 </param>
    public static void SetSpeakParameter(string key, string value)
    {

#if UNITY_ANDROID && !UNITY_EDITOR
        ListenType type = ListenType.NONE;
		androidJavaClass.CallStatic("setSpeakParameter", type.ToString(),key,value);
#else
        Debug.Log("Nuwa.SetSpeakParameter(" + key + "," + value + ");");
#endif
    }

    public static void showWindow(bool anim)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
		androidJavaClass.CallStatic("showWindow", anim);
#else
        Debug.Log("Nuwa.showWindow(" + anim + ");");
#endif
    }

    public static void hideWindow(bool anim)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
		androidJavaClass.CallStatic("hideWindow", anim);
#else
        Debug.Log("Nuwa.hideWindow(" + anim + ");");
#endif
    }


    public static void requestSensor(int i)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
		androidJavaClass.CallStatic("requestSensor",i);
#else
        Debug.Log("Nuwa.requestSensor(" + i + ");");
#endif
    }

    public static void releaseSensor(int i)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
		androidJavaClass.CallStatic("releaseSensor",i);
#else
        Debug.Log("Nuwa.releaseSensor(" + i + ");");
#endif
    }

    public enum NuwaRecognition
    {
        OBJ = 1,
        FACE_TRACK = 2,
        FACE_RECOGNITION = 4,
    }

    /// <summary>
    /// 
    /// </summary>
    /// <param name="type">1 : OBJ, 2: FACE, 4:FACE_RECOGNITION </param>
    public static void startRecognition(NuwaRecognition type)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
		androidJavaClass.CallStatic("startRecognition", AndroidJavaUtility.currentActivity , (int)type);
#else
        Debug.Log("Nuwa.startRecognition();");
#endif
    }

    public static void stopRecognition()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
		androidJavaClass.CallStatic("stopRecognition");
#else
        Debug.Log("Nuwa.stopRecognition();");
#endif
    }

    public static void StartCamera(NuwaRecognition type)
    {

    }


    public static void release()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
		androidJavaClass.CallStatic("release");
#else
        Debug.Log("Nuwa.release();");
#endif
    }

    /// <summary>
    /// Calls the Android Activity to exit the app
    /// </summary>
    public static void ExitGame()
    {
        AndroidJavaObject mainActivityJavaObj = null;
#if UNITY_ANDROID && !UNITY_EDITOR
        mainActivityJavaObj = new AndroidJavaObject("com.u2a.sdk.NuwaUnityPlayerActivity");
        mainActivityJavaObj.Call("FinishActivity");
#else
        Debug.Log("Nuwa.ExitGame(); FinishActivity");
#endif
    }

    public static event Action onRelease = null;
    public static event Action onWikiServiceStart = null;
    public static event Action onWikiServiceStop = null;
    public static event Action onWikiServiceCrash = null;
    public static event Action onWikiServiceRecovery = null;

    [Serializable]
    public struct CameraPosition
    {
        public float x;
        public float y;
        public float z;
        public float Xx;
        public float Yx;
        public float Zx;
        public float Xy;
        public float Yy;
        public float Zy;
        public float Xz;
        public float Yz;
        public float Zz;
    }
    public static event Action<CameraPosition> onGetCameraPose = null;
    public enum TouchEventType
    {
        Head = 1, Chest = 2, RightHand = 3, LeftHand = 4, LeftCheck = 5, RightCheck = 6,
    }
    public static event Action<TouchEventType> onTouchBegan = null;
    public static event Action<TouchEventType> onTouchEnd = null;
    public static event Action<TouchEventType> onTap = null;
    public static event Action<TouchEventType> onLongPress = null;
    public static event Action<int> onPIREvent = null;
    public static event Action onWindowSurfaceReady = null;
    public static event Action onWindowSurfaceDestroy = null;
    public static event Action<int, int> onTouchEyes = null;
    public static event Action<float> onFaceSpeaker = null;
    [Serializable]
    public struct ScoreInfoOnWakeUp
    {
        public ScoreInfoOnWakeUp(string json)
        {
            this = JsonUtility.FromJson<ScoreInfoOnWakeUp>(json);
        }
        public override string ToString()
        {
            return JsonUtility.ToJson(this);
        }
        public string sst;
        public int id;
        public int score;
        public int bos;
        public int eos;
    }
    public static event Action<bool, ScoreInfoOnWakeUp, float> onWakeup = null;

    public static event Action<bool> onTTSComplete = null;
    public static event Action onStartTTs = null;
    public static event Action<int, int> onActionEvent = null;
    public static event Action<int> onDropSensorEvent = null;
    public static event Action<bool> onConnected = null;
    public static event Action<bool> onFacePlayMotionComplete = null;

    [Serializable]
    public struct OutputData
    {
        public OutputData(int id, float processTime, string data)
        {
            this.id = id;
            this.processTime = processTime;
            string[] dataStrings = data.Trim('[', ']').Split('{', '}');
            List<Data> dataList = new List<Data>();
            for (int i = 1; i < dataStrings.Length; i += 2)
            {
                dataList.Add(new Data("{" + dataStrings[i] + "}"));
            }
            dataSets = dataList.ToArray();
        }
        public int id;
        public float processTime;
        [Serializable]
        public struct Data
        {
            public Data(string json)
            {
                this = JsonUtility.FromJson<Data>(json);
            }
            public override string ToString()
            {
                return JsonUtility.ToJson(this);
            }
            public float confidence;
            public string id;
            public string title;
        }
        public Data[] dataSets;
        public override string ToString()
        {
            string[] dataStrings = new string[dataSets.Length];
            for (int i = 0; i < dataStrings.Length; ++i)
            {
                dataStrings[i] = dataSets[i].ToString();
            }
            return "{id: " + id + ", processTime: " + processTime + ", data: [" + string.Join(", ", dataStrings) + "]}";
        }
    }
    [Serializable]
    public struct TrackData
    {
        public string height;
        public string width;
        public string x;
        public string y;
    }
    [Serializable]
    public struct FaceRecognizeData
    {
        public float conf;
        public int idx;
        public string name;
        public rect rect;
    }
    [Serializable]
    public struct rect
    {
        public int bottom;
        public int left;
        public int right;
        public int top;
    }

    public static event Action<OutputData[]> onOutput = null;
    public static event Action<TrackData[]> onTrack = null;
    public static event Action<FaceRecognizeData[]> onFaceRecognize = null;
    //public static event Action onNullTrack = null; 

    partial class KiwiCallback : AndroidJavaProxy
    {
        public KiwiCallback() : base("com.u2a.sdk.NuwaCallback") { }

        void onWikiServiceStart()
        {
            if (Nuwa.onWikiServiceStart != null)
            {
                Nuwa.onWikiServiceStart();
            }
        }

        void onWikiServiceStop()
        {
            if (Nuwa.onWikiServiceStop != null)
            {
                Nuwa.onWikiServiceStop();
            }
        }

        void onWikiServiceCrash()
        {
            if (Nuwa.onWikiServiceCrash != null)
            {
                Nuwa.onWikiServiceCrash();
            }
        }

        void onWikiServiceRecovery()
        {
            if (Nuwa.onWikiServiceRecovery != null)
            {
                Nuwa.onWikiServiceRecovery();
            }
        }


        void onGetCameraPose(float x, float y, float z, float Xx, float Yx, float Zx, float Xy, float Yy, float Zy, float Xz, float Yz, float Zz)
        {
            if (Nuwa.onGetCameraPose != null)
            {
                CameraPosition cameraPosition = new CameraPosition();
                cameraPosition.x = x;
                cameraPosition.y = y;
                cameraPosition.z = z;
                cameraPosition.Xx = Xx;
                cameraPosition.Yx = Yx;
                cameraPosition.Zx = Zx;
                cameraPosition.Xy = Xy;
                cameraPosition.Yy = Yy;
                cameraPosition.Zy = Zy;
                cameraPosition.Xz = Xz;
                cameraPosition.Yz = Yz;
                cameraPosition.Zz = Zz;
                Nuwa.onGetCameraPose(cameraPosition);
            }
        }

        void onTouchEvent(int type, int touch)
        {
            Debug.LogError($"OnTOuchEvent : {type}, {touch}");
            switch (touch)
            {
                case 0:
                    if (Nuwa.onTouchEnd != null)
                        Nuwa.onTouchEnd((TouchEventType)type);
                    break;
                case 1:
                    if (Nuwa.onTouchBegan != null)
                        Nuwa.onTouchBegan((TouchEventType)type);
                    break;
                default:
                    Debug.LogWarningFormat("touch is error,{0}.", touch);
                    break;
            }
            
        }

        void onTap(int type)
        {
            if (Nuwa.onTap != null)
                Nuwa.onTap((TouchEventType)type);
        }

        void onLongPress(int type)
        {
            if (Nuwa.onLongPress != null)
                Nuwa.onLongPress((TouchEventType)type);
        }

        void onPIREvent(int val)
        {
            if (Nuwa.onPIREvent != null)
            {
                Nuwa.onPIREvent(val);
            }
        }

        void onWindowSurfaceReady()
        {
            if (Nuwa.onWindowSurfaceReady != null)
            {
                Nuwa.onWindowSurfaceReady();
            }
        }

        void onWindowSurfaceDestroy()
        {
            if (Nuwa.onWindowSurfaceDestroy != null)
            {
                Nuwa.onWindowSurfaceDestroy();
            }
        }

        void onTouchEyes(int eyeLR, int type)
        {
            if (Nuwa.onTouchEyes != null)
            {
                Nuwa.onTouchEyes(eyeLR, type);
            }
        }

        void onFaceSpeaker(float direction)
        {
            if (Nuwa.onFaceSpeaker != null)
            {
                Nuwa.onFaceSpeaker(direction);
            }
        }

        void onWakeup(bool error, string score, float direction)
        {
            if (Nuwa.onWakeup != null)
            {
                Nuwa.onWakeup(error, new Nuwa.ScoreInfoOnWakeUp(score), direction);
            }
        }

        void onTTSComplete(bool error)
        {
            if (Nuwa.onTTSComplete != null)
            {
                Nuwa.onTTSComplete(error);
            }
        }

        void onActionEvent(int i, int i1)
        {
            if (Nuwa.onActionEvent != null)
            {
                Nuwa.onActionEvent(i, i1);
            }
        }

        void onDropSensorEvent(int i)
        {
            if (Nuwa.onDropSensorEvent != null)
            {
                Nuwa.onDropSensorEvent(i);
            }
        }

        void onConnected(bool isConnected)
        {
            if (Nuwa.onConnected != null)
            {
                Nuwa.onConnected(isConnected);
            }
        }

        void onOutput(AndroidJavaObject resultMap)
        {
            if (Nuwa.onOutput != null)
            {
                List<OutputData> outputDataSets = new List<OutputData>();
                int count = resultMap.CallStatic<int>("getSize");
                for (int i = 0; i < count; ++i)
                {
                    AndroidJavaObject outputData = resultMap.CallStatic<AndroidJavaObject>("getOutputData", i);
                    outputDataSets.Add(new OutputData(
                        outputData.Get<int>("id"),
                        (float)outputData.Get<long>("processTime") * .001f,
                        outputData.Get<string>("data")
                    ));
                }
                Nuwa.onOutput(outputDataSets.ToArray());
            }
            if (Nuwa.onTrack != null)
            {

                List<TrackData> trackData = new List<TrackData>();
                int count = resultMap.CallStatic<int>("getSize");

                int index = 0;
                for (int i = 0; i < count; ++i)
                {
                    AndroidJavaObject outputData = resultMap.CallStatic<AndroidJavaObject>("getOutputData", i);
                    int t = outputData.Get<int>("id");

                    if (t == 4)
                    {
                        var tempTrackData = JsonUtility.FromJson<TrackData>(outputData.Get<string>("data"));

                        trackData.Add(tempTrackData);
                        index++;
                    }

                }

                if (index == 0)
                {
                    Nuwa.onTrack(null);
                }
                else
                {
                    Nuwa.onTrack(trackData.ToArray());
                }
            }

            if (Nuwa.onFaceRecognize != null)
            {
                List<FaceRecognizeData> recognizeData = new List<FaceRecognizeData>();
                int count = resultMap.CallStatic<int>("getSize");

                for (int i = 0; i < count; ++i)
                {
                    AndroidJavaObject outputData = resultMap.CallStatic<AndroidJavaObject>("getOutputData", i);
                    int t = outputData.Get<int>("id");
                    string dataStr = outputData.Get<string>("data");
                    if (dataStr.Length > 0)
                    {
                        var tempRecognizeData = JsonUtility.FromJson<FaceRecognizeData>(dataStr);
                        recognizeData.Add(tempRecognizeData);
                        Debug.Log("NuwaUnity : " + JsonUtility.ToJson(tempRecognizeData));
                        Nuwa.onFaceRecognize(recognizeData.Count > 0 ? recognizeData.ToArray() : null);
                    }
                }
            }
        }

        void onFacePlayMotionComplete(bool isError)
        {
            Nuwa.onFacePlayMotionComplete?.Invoke(isError);
        }

        void onRelease()
        {
            if (Nuwa.onRelease != null)
            {
                Nuwa.onRelease();
            }
        }
    }
}