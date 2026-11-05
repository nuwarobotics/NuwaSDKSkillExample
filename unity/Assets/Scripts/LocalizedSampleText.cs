using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Text))]
public class LocalizedSampleText : MonoBehaviour
{
    string key;
    public void Configure(string value) { key=value; Refresh(); }
    void OnEnable() { SampleLocalization.Changed+=Refresh; Refresh(); }
    void OnDisable() { SampleLocalization.Changed-=Refresh; }
    void Refresh()
    {
        if(!string.IsNullOrEmpty(key)) GetComponent<Text>().text=SampleLocalization.Text(key);
    }
}
