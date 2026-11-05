using UnityEngine;
using UnityEngine.EventSystems;

// The camera service's overlay steals window focus; restore only this sample's uGUI focus.
public class CameraUIFocus : MonoBehaviour
{
    public bool TrackingActive { get; set; }
    bool paused;

    void OnApplicationPause(bool value) { paused=value; }
    void LateUpdate()
    {
        if(!TrackingActive || paused) return;
        var es=EventSystem.current;
        if(es!=null && !es.isFocused)
            es.SendMessage("OnApplicationFocus",true,SendMessageOptions.DontRequireReceiver);
    }
}
