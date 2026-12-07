using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// LocalCommand
// MixUnderStand
// SpeechToText
public static partial class Nuwa
{
    public static event Action<bool, string> onGrammarState = null;
    public static event Action<string> onLocalCommandComplete = null;
    public static event Action<ResultType, string> onLocalCommandException = null;
    public static event Action<bool, ResultType, string> onMixUnderstandComplete = null;
    public static event Action<bool, string> onSpeech2TextComplete = null;

    public enum ListenType
    {
        NONE,
        WAKE_UP,
        UNDERSTAND,
        RECOGNIZE,
        LOCAL_COMMAND,
        MIX,
        ONE_SHOT
    }

    public enum ResultType
    {
        NONE,
        /// <summary> Cloud </summary>
        UNDERSTAND,
        RECOGNIZE,
        /// <summary> Local </summary>
        LOCAL_COMMAND
    }

    public static void prepareGrammarToRobot(string name, string[] values)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
		androidJavaClass.CallStatic("prepareGrammarToRobot", name, values);
#else
        Debug.Log("Nuwa.prepareGrammarToRobot(" + name + ", " + values + ");");
#endif
    }

    public static void createCrammer(string name, string body)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
		androidJavaClass.CallStatic("createCrammer", name, body);
#else
        Debug.Log("Nuwa.createCrammer(" + name + ", " + body + ");");
#endif
    }

    public static void startLocalCommand()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
		androidJavaClass.CallStatic("startLocalCommand");
#else
        Debug.Log("Nuwa.startLocalCommand();");
#endif
    }

    public static void startMixUnderstand()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
		androidJavaClass.CallStatic("startMixUnderstand");
#else
        Debug.Log("Nuwa.startMixUnderstand();");
#endif
    }

    public static void startSpeech2Text(bool wakeup)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
		androidJavaClass.CallStatic("startSpeech2Text",wakeup);
#else
        Debug.Log("Nuwa.startSpeech2Text(" + wakeup + ");");
#endif
    }

    public static void stopListen()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
		androidJavaClass.CallStatic("stopListen");
#else
        Debug.Log("Nuwa.stopListen();");
#endif
    }

    public static void setListenParameter(ListenType type, string key, string value)
    {

#if UNITY_ANDROID && !UNITY_EDITOR
		androidJavaClass.CallStatic("setListenParameter", type.ToString(),key,value);
#else
        Debug.Log("Nuwa.setListenParameter(" + type + "," + key + "," + value + ");");
#endif
    }

    //Call Back
    partial class KiwiCallback
    {
        void onGrammarState(bool isError, string info)
        {
            if (Nuwa.onGrammarState != null)
            {
                Nuwa.onGrammarState(isError, info);
            }
        }

        void onMixUnderstandComplete(bool isError, AndroidJavaObject androidJavaResultType, string json)
        {
            ResultType resultType = (ResultType)Enum.Parse(typeof(ResultType), androidJavaResultType.Call<string>("name"));
            Debug.Log(string.Format("isError : {0}, Result Type : {1}, json : {2}", isError, resultType, json));

            if (!isError && resultType == ResultType.UNDERSTAND)
            {
                if (Nuwa.onMixUnderstandComplete != null)
                {
                    Nuwa.onMixUnderstandComplete(isError, resultType, json);
                }
            }
            else if (!isError && resultType == ResultType.LOCAL_COMMAND)
            {
                if (json == null || json.Length == 0)
                {
                    Debug.Log("Result Type : " + resultType + " json : empty ");
                    if (Nuwa.onLocalCommandException != null)
                        Nuwa.onLocalCommandException(resultType, string.Empty);
                }
                else if (Nuwa.onLocalCommandComplete != null)
                {
                    Nuwa.onLocalCommandComplete(json);
                }
            }
            else if (Nuwa.onLocalCommandException != null)
            {
                if (Nuwa.onLocalCommandException != null)
                    Nuwa.onLocalCommandException(resultType, json);
            }
        }

        // Speech
        void onSpeech2TextComplete(bool isError, string json)
        {
            if (Nuwa.onSpeech2TextComplete != null)
            {
                Nuwa.onSpeech2TextComplete(isError, json);
            }
        }

        void onSpeechState(AndroidJavaObject arg0, AndroidJavaObject arg1)
        {
            Debug.Log("onSpeechState, " + arg0.ToString() + "," + arg1.ToString());
        }

        public void onSpeakState(AndroidJavaObject arg0, AndroidJavaObject arg1)
        {

        }
    }

    [Serializable]
    public struct NuwaVoiceRecognition
    {
        public NuwaVoiceRecognition(string json)
        {
            try
            {
                this = JsonUtility.FromJson<NuwaVoiceRecognition>(json);
            }
            catch (Exception e)
            {
                Debug.LogError(e.Message);
                this = new NuwaVoiceRecognition();
            }
        }
        public override string ToString()
        {
            return JsonUtility.ToJson(this);
        }

        /// <summary> ASR result(String base) </summary>
        public string result;
    }

    /// <summary>
    /// Localcommand: JSON data structure of the legacy speech recognition
    /// </summary>
	[Serializable]
    public struct VoiceRecognition
    {
        public VoiceRecognition(string json)
        {
            this = JsonUtility.FromJson<VoiceRecognition>(json);
        }
        public override string ToString()
        {
            return JsonUtility.ToJson(this);
        }

        /// <summary>
        /// sentence
        /// </summary>
		public int sn;
        /// <summary>
        /// last sentence
        /// </summary>
		public bool ls;
        /// <summary>
        /// begin
        /// </summary>
		public int bg;
        /// <summary>
        /// end
        /// </summary>
		public int ed;
        /// <summary>
        /// words
        /// </summary>
		[Serializable]
        public struct WS
        {
            public WS(string json)
            {
                this = JsonUtility.FromJson<WS>(json);
            }
            public override string ToString()
            {
                return JsonUtility.ToJson(this);
            }
            public int bg;
            public string slot;
            /// <summary>
            /// chinese word
            /// </summary>
			[Serializable]
            public struct CW
            {
                public CW(string json)
                {
                    this = JsonUtility.FromJson<CW>(json);
                }
                public override string ToString()
                {
                    return JsonUtility.ToJson(this);
                }
                /// <summary>
                /// score
                /// </summary>
				public int sc;
                public int gm;
                /// <summary>
                /// word
                /// </summary>
				public string w;
                public int id;
            }
            public CW[] cw;
        }
        public WS[] ws;
        /// <summary>
        /// score 
        /// </summary>
		public int sc;
        public string content;
    }
}
