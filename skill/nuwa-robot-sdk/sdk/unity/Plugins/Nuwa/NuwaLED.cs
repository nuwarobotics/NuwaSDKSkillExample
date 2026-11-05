using System.Collections;
using System.Collections.Generic;
using UnityEngine;

//LED
public static partial class Nuwa
{
    public enum LEDPosition
    {
        Head = 1,
        Chest = 2,
        LeftHand = 4,
        RightHand = 3
    }

    public static void enableLed(LEDPosition id, bool enable)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
		androidJavaClass.CallStatic("enableLed", (int)id, enable? 1 : 0);
#elif UNITY_WEBGL
        NuwaWeb.EnableLed((int)id,  enable? 1 : 0);
#else
        Debug.Log("Nuwa.enableLed(" + id + ", " + enable + ");");
#endif
    }

    public static void setLedColor(LEDPosition id, Color color)
    {
        Color32 color32 = color;
#if UNITY_ANDROID && !UNITY_EDITOR
		androidJavaClass.CallStatic("setLedColor", (int)id, (int)color32.a, (int)color32.r, (int)color32.g, (int)color32.b);
#elif UNITY_WEBGL
        NuwaWeb.SetLedColor( (int)id, (int)color32.a, (int)color32.r, (int)color32.g, (int)color32.b);
#else
        Debug.Log("Nuwa.setLedColor(" + id + ", " + color + ");");
#endif
    }

    public static void enableLedBreath(LEDPosition id, int interval, int ratio)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
		androidJavaClass.CallStatic("enableLedBreath", (int)id, interval, ratio);
#elif UNITY_WEBGL
        NuwaWeb.EnableLedBreath((int)id, interval, ratio);
#else
        Debug.Log("Nuwa.enableLedBreath(" + id + ", " + interval + ", " + ratio + ");");
#endif
    }

    public static void enableSystemLED()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
		androidJavaClass.CallStatic("enableSystemLED");
#elif UNITY_WEBGL
        NuwaWeb.EnableSystemLed();
#else
        Debug.Log("Nuwa.enableSystemLED();");
#endif
    }

    public static void disableSystemLED()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
		androidJavaClass.CallStatic("disableSystemLED");
#elif UNITY_WEBGL
        NuwaWeb.DisableSystemLed();
#else
        Debug.Log("Nuwa.disableSystemLED();");
#endif
    }

}
