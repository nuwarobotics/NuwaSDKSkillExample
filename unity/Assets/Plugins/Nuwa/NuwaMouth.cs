using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public static partial class Nuwa
{
    /// <summary> play mouth animation </summary>
    public static void MouthOn()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        androidJavaClass.CallStatic<bool>("mouthOn");
#else
        Debug.Log("Nuwa MouthOn");
#endif
    }

    /// <summary> close mouth </summary>
    public static void MouthOff()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        androidJavaClass.CallStatic<bool>("mouthOff");
#else
        Debug.Log("Nuwa MouthOff");
#endif
    }
}
