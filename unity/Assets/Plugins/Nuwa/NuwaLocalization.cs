using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class NuwaLocalization
{
    /// <summary>
    /// if zh_TW_#Hant => return zh_TW_#Hant
    /// </summary>
    /// <returns></returns>
    public static string GetLocaleToString()
    {
        using (AndroidJavaClass cls = new AndroidJavaClass("java.util.Locale"))
        {
            using (AndroidJavaObject locale = cls.CallStatic<AndroidJavaObject>("getDefault"))
            {
                string s = locale.Call<string>("toString");
                return s;
            }
        }
    }

    /// <summary>
    /// if zh_TW_#Hant => return TW
    /// </summary>
    /// <returns></returns>
    public static string GetCountry()
    {
        using (AndroidJavaClass cls = new AndroidJavaClass("java.util.Locale"))
        {
            using (AndroidJavaObject locale = cls.CallStatic<AndroidJavaObject>("getDefault"))
            {
                string s = locale.Call<string>("getCountry");
                return s;
            }
        }
    }

    /// <summary>
    /// if zh_TW_#Hant => return zh
    /// </summary>
    /// <returns></returns>
    public static string GetLanguage()
    {
        using (AndroidJavaClass cls = new AndroidJavaClass("java.util.Locale"))
        {
            using (AndroidJavaObject locale = cls.CallStatic<AndroidJavaObject>("getDefault"))
            {
                string s = locale.Call<string>("getLanguage");
                return s;
            }
        }
    }

    /// <summary>
    /// if zh_TW_#Hant => return zh_tw
    /// </summary>
    /// <returns></returns>
    public static string GetLanguageAndCountry()
    {
        using (AndroidJavaClass cls = new AndroidJavaClass("java.util.Locale"))
        {
            using (AndroidJavaObject locale = cls.CallStatic<AndroidJavaObject>("getDefault"))
            {
                //String mLanguage = Locale.getDefault().getLanguage();//zh
                //String mCountry = Locale.getDefault().getCountry();//TW
                string s = locale.Call<string>("getLanguage") + "_"+ locale.Call<string>("getCountry");
                return s;
            }
        }
    }



}

//ja_JP , systemLang: Japanese
//ko_KR, systemLang : Korean
//zh_TW_#Hant , systemLang : ChineseTraditional 
//zh_HK_#Hant , systemLang : ChineseTraditional 
//zh_HK_#Hant , systemLang : ChineseTraditional 
//en_US , systemLang : English
//en_GB, systemLang : English
// systemLang : Unknown , localeString: uz_UZ <- 烏茲別克
// systemLang : Russian , localeString: ru_UZ <- 俄羅斯
// systemLang : Arabic , localeString: ar_AE <- 阿拉伯