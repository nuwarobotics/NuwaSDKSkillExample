using System;
using System.Collections.Concurrent;
using UnityEngine;

[DefaultExecutionOrder(-1000)]
public class NuwaBootstrap : MonoBehaviour
{
    public static bool Ready { get; private set; }
    public static bool ReceivedReadyEvent { get; private set; }
    static readonly ConcurrentQueue<Action> Pending = new ConcurrentQueue<Action>();
    public static void RunOnMainThread(Action action) { Pending.Enqueue(action); }
    void Awake()
    {
        DontDestroyOnLoad(gameObject);
        Nuwa.init();
        Nuwa.onWikiServiceStart += ServiceStarted;
        Nuwa.onWikiServiceStop += ServiceStopped;
        Nuwa.onWikiServiceCrash += ServiceStopped;
        Nuwa.onWikiServiceRecovery += ServiceRecovered;
    }
    void ServiceStarted() { RunOnMainThread(() => {
        Ready = true; ReceivedReadyEvent = true;
        Debug.Log("[NuwaBootstrap] Robot service ready");
    }); }
    void ServiceStopped() { RunOnMainThread(() => Ready = false); }
    void ServiceRecovered() { RunOnMainThread(() => Ready = true); }
    void Update() { while(Pending.TryDequeue(out Action action)) action(); }
    void OnDestroy()
    {
        Nuwa.onWikiServiceStart -= ServiceStarted;
        Nuwa.onWikiServiceStop -= ServiceStopped;
        Nuwa.onWikiServiceCrash -= ServiceStopped;
        Nuwa.onWikiServiceRecovery -= ServiceRecovered;
    }
}
