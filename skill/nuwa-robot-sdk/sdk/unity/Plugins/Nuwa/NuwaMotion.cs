using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

//motion
public static partial class Nuwa
{
    public static event Action<string> onStartOfMotionPlay = null;
    public static event Action<string> onPauseOfMotionPlay = null;
    public static event Action<string> onStopOfMotionPlay = null;
    public static event Action<string> onCompleteOfMotionPlay = null;
    public static event Action<string> onPlayBackOfMotionPlay = null;
    public static event Action<int> onErrorOfMotionPlay = null;
    public static event Action<bool, string, float> onPrepareMotion = null;
    public static event Action<string> onCameraOfMotionPlay = null;

    #region motion
    /// <summary>
    /// assets/motion_bin/
    /// </summary>
    /// <param name="actionName"></param>
    /// <param name="autoFadein"> set this value = false</param>
    /// <param name="specified_motion_path"> 
    ///     put motions into "specified_motion_path/assets/motion_bin/"
    ///     ex. if you put motions into path : "/storage/emulated/0/Download/assets/motion_bin/"
    ///     so you need set this param as : "/storage/emulated/0/Download"
    /// </param>
    public static void motionPlay(string actionName, bool autoFadein = false, string specified_motion_path = "")
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        if(specified_motion_path.Length == 0)
        {
            androidJavaClass.CallStatic("motionPlay", actionName, autoFadein);
        }
        else
        {
            androidJavaClass.CallStatic("MotionPlayWithPath", actionName, autoFadein, specified_motion_path);
        }
#elif UNITY_WEBGL 
		NuwaWeb.motionPlay(actionName, autoFadein, specified_motion_path);
#else
        Debug.Log("Nuwa.motionPlay(" + actionName + ");");
        if (onCompleteOfMotionPlay != null)
        {
            CompleteMotion(actionName);
        }
#endif
    }

    private static async void CompleteMotion(string actionName)
    {
        await Task.Delay(TimeSpan.FromSeconds(3));
        if (onCompleteOfMotionPlay != null)
            onCompleteOfMotionPlay(actionName);
    }

    public static void motionStop()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
		androidJavaClass.CallStatic("motionStop");
#elif UNITY_WEBGL 
		NuwaWeb.motionStop();
#else
        Debug.Log("Nuwa.motionStop();");
#endif
    }

    public static void motionReset()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
		androidJavaClass.CallStatic("motionReset");
#elif UNITY_WEBGL 
		NuwaWeb.motionReset();
#else
        Debug.Log("Nuwa.motionReset();");
#endif
    }

    public static void motionResume()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
		androidJavaClass.CallStatic("motionResume");
#elif UNITY_WEBGL 
		NuwaWeb.motionResume();
#else
        Debug.Log("Nuwa.motionResume();");
#endif
    }

    public static void motionPause()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
		androidJavaClass.CallStatic("motionPause");
#elif UNITY_WEBGL 
		NuwaWeb.motionPause();
#else
        Debug.Log("Nuwa.motionPause();");
#endif
    }
    #endregion


    partial class KiwiCallback
    {
        void onStartOfMotionPlay(string motion)
        {
            if (Nuwa.onStartOfMotionPlay != null)
            {
                Nuwa.onStartOfMotionPlay(motion);
            }
        }

        void onPauseOfMotionPlay(string motion)
        {
            if (Nuwa.onPauseOfMotionPlay != null)
            {
                Nuwa.onPauseOfMotionPlay(motion);
            }
        }

        void onStopOfMotionPlay(string motion)
        {
            if (Nuwa.onStopOfMotionPlay != null)
            {
                Nuwa.onStopOfMotionPlay(motion);
            }
        }

        void onCompleteOfMotionPlay(string motion)
        {
            if (Nuwa.onCompleteOfMotionPlay != null)
            {
                Nuwa.onCompleteOfMotionPlay(motion);
            }
        }

        void onPlayBackOfMotionPlay(string motion)
        {
            if (Nuwa.onPlayBackOfMotionPlay != null)
            {
                Nuwa.onPlayBackOfMotionPlay(motion);
            }
        }

        void onErrorOfMotionPlay(int errorcode)
        {
            if (Nuwa.onErrorOfMotionPlay != null)
            {
                Nuwa.onErrorOfMotionPlay(errorcode);
            }
        }

        void onPrepareMotion(bool b, string s, float v)
        {
            if (Nuwa.onPrepareMotion != null)
            {
                Nuwa.onPrepareMotion(b, s, v);
            }
        }

        void onCameraOfMotionPlay(String motion)
        {
            if (Nuwa.onCameraOfMotionPlay != null)
            {
                Nuwa.onCameraOfMotionPlay(motion);
            }
        }

    }
}
