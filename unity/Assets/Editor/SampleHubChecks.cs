using System;
using System.Reflection;
using UnityEngine;
using UnityEngine.EventSystems;

public static class SampleHubChecks
{
    public static void Run()
    {
        int errors=0;
        Application.LogCallback capture=(message,stack,type)=> {
            if(type==LogType.Error || type==LogType.Exception || type==LogType.Assert) errors++;
        };
        Application.logMessageReceived+=capture;
        try { CheckSwitching(); }
        finally { Application.logMessageReceived-=capture; }
        Require(errors==0,"no unexpected integration errors");
        Debug.Log("NUWA_HUB_CHECKS PASS: navigation, camera cleanup, fixed-test cleanup, stale callbacks and shared UI (9 checks)");
    }
    static void CheckSwitching()
    {
        var ready=typeof(NuwaBootstrap).GetProperty("Ready").GetSetMethod(true);
        bool original=NuwaBootstrap.Ready;
        var holder=new GameObject("TemporarySampleHubCheck");
        var queue=new GameObject("TemporaryHubQueue");
        RobotEvaluation evaluation=null;
        try {
            var bootstrap=queue.AddComponent<NuwaBootstrap>();
            var hub=holder.AddComponent<UnitySampleHub>(); Call(hub,"Awake");
            Require(hub.SelectedMode==0 && !hub.CameraSample.gameObject.activeSelf && !hub.FixedEvaluation.gameObject.activeSelf,"menu starts without running features");
            var events=holder.GetComponentInChildren<EventSystem>(true);
            events.runInEditMode=true;
            if(EventSystem.current!=events) events.SendMessage("OnEnable");
            EventSystem.current=events;
            ready.Invoke(null,new object[]{true});
            hub.SelectCamera(); var camera=hub.CameraSample; Call(camera,"Awake");
            Require(camera.Embedded,"camera uses integrated navigation");
            camera.StartTracking(); Require(camera.IsTracking,"camera starts");
            hub.SelectFixed();
            Require(!camera.IsTracking && !camera.gameObject.activeSelf && hub.FixedEvaluation.gameObject.activeSelf,"switching stops camera before fixed tests");
            evaluation=hub.FixedEvaluation; Call(evaluation,"Awake"); Call(evaluation,"OnEnable");
            Require(evaluation.ManagedByHub,"fixed tests use shared UI instead of native full-screen overlay");
            Set(evaluation,"running",true); Set(evaluation,"task",1);
            Call(evaluation,"TtsEnded",false); // A real handler queues work before the feature switches.
            hub.SelectCamera(); hub.SelectFixed();
            Set(evaluation,"running",true); Set(evaluation,"task",1);
            Call(bootstrap,"Update");
            Require(!(bool)Get(evaluation,"ttsComplete"),"callback queued by the previous run is ignored");
            hub.SelectMenu();
            Require(!evaluation.IsRunning && !evaluation.gameObject.activeSelf && !camera.gameObject.activeSelf,"menu leaves both features stopped");
            Require(holder.GetComponentsInChildren<EventSystem>(true).Length==1,"one EventSystem shared by both samples");
        } finally {
            if(evaluation!=null) Call(evaluation,"OnDisable");
            UnityEngine.Object.DestroyImmediate(holder); UnityEngine.Object.DestroyImmediate(queue);
            ready.Invoke(null,new object[]{original});
        }
    }
    static void Call(object target,string method,params object[] args)
    {
        target.GetType().GetMethod(method,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(target,args);
    }
    static void Set(object target,string name,object value)
    {
        target.GetType().GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).SetValue(target,value);
    }
    static object Get(object target,string name)
    {
        return target.GetType().GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(target);
    }
    static void Require(bool value,string message) { if(!value) throw new Exception("Sample hub check failed: "+message); }
}
