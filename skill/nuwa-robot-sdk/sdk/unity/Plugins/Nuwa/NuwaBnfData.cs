using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public static partial class Nuwa
{
    public class BnfData
    {
        public BnfData(string name)
        {
            _name = name;
#if UNITY_ANDROID && !UNITY_EDITOR
			bnfData = androidJavaClass.CallStatic<AndroidJavaObject>("getNewBnfData", name);
#endif
        }

        public void addSlot(string tag, bool isRequired, int cmdKey, params string[] values)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
			bnfData = androidJavaClass.CallStatic<AndroidJavaObject>("addSlot", bnfData, tag, isRequired, cmdKey, values);
#endif
        }

        public bool updateBody()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
			return bnfData.Call<bool>("updateBody");
#else
            return false;
#endif
        }

        public string name
        {
            get
            {
                return _name;
            }
        }

        public string body
        {
            get
            {
                return
#if UNITY_ANDROID && !UNITY_EDITOR
					bnfData.Get<string>("body");
#else
                    null;
#endif
            }
        }

        string _name;
#if UNITY_ANDROID && !UNITY_EDITOR
		AndroidJavaObject bnfData = null;
#endif
    }

    public static void addSlot(ref BnfData data, string tag, bool isRequired, int cmdKey, params string[] values)
    {
        data.addSlot(tag, isRequired, cmdKey, values);
    }
}
