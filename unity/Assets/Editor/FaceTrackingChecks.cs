using System;
using System.Reflection;
using UnityEngine;
using UnityEngine.EventSystems;

public static class FaceTrackingChecks
{
    public static void Run()
    {
        int errors=0;
        Application.LogCallback capture=(message,stack,type)=> {
            if(type==LogType.Error || type==LogType.Exception || type==LogType.Assert) errors++;
        };
        Application.logMessageReceived+=capture;
        try { RunChecks(); }
        finally { Application.logMessageReceived-=capture; }
        Require(errors==0,"no unexpected errors or assertions during checks");
        Debug.Log("NUWA_CAMERA_CHECKS PASS: geometry, invalid data, focus restoration and session lifecycle (16 checks)");
    }

    static void RunChecks()
    {
        var data=new Nuwa.TrackData { x="283",y="206",width="122",height="122" };
        Require(FaceTrackingGeometry.TryParse(data,out Rect face),"recorded frame parses");
        Rect mapped=FaceTrackingGeometry.Map(face,new Vector2(1024,600));
        Require(Near(mapped.x,405.75f) && Near(mapped.y,190f) && Near(mapped.width,152.5f) && Near(mapped.height,152.5f),"mirror, y flip and letterboxing");
        mapped=FaceTrackingGeometry.Map(new Rect(0,0,640,480),new Vector2(800,1280));
        Require(Near(mapped.x,0) && Near(mapped.y,340) && Near(mapped.width,800) && Near(mapped.height,600),"portrait aspect ratio");
        data.x="NaN"; Require(!FaceTrackingGeometry.TryParse(data,out face),"NaN rejected");
        data.x="630"; Require(!FaceTrackingGeometry.TryParse(data,out face),"out of frame rejected");
        Require(!FaceTrackingGeometry.TryParse(default,out face),"empty frame rejected");

        var holder=new GameObject("TemporaryFocusCheck",typeof(EventSystem),typeof(CameraUIFocus));
        try {
            var events=holder.GetComponent<EventSystem>(); events.runInEditMode=true;
            if(EventSystem.current!=events) events.SendMessage("OnEnable");
            EventSystem.current=events;
            var guard=holder.GetComponent<CameraUIFocus>();
            guard.runInEditMode=true;
            events.SendMessage("OnApplicationFocus",false);
            guard.SendMessage("LateUpdate"); Require(!events.isFocused,"inactive guard leaves focus alone");
            guard.TrackingActive=true; guard.SendMessage("LateUpdate");
            Require(events.isFocused,"camera UI focus restored");
            guard.SendMessage("OnApplicationPause",true); events.SendMessage("OnApplicationFocus",false);
            guard.SendMessage("LateUpdate"); Require(!events.isFocused,"paused guard leaves focus alone");
        } finally { UnityEngine.Object.DestroyImmediate(holder); }
        CheckSessionLifecycle();
    }
    static void CheckSessionLifecycle()
    {
        // Editor-only test: Nuwa methods only print logs and never call Android.
        var ready=typeof(NuwaBootstrap).GetProperty("Ready").GetSetMethod(true);
        bool originalReady=NuwaBootstrap.Ready;
        var holder=new GameObject("TemporaryCameraSampleCheck");
        var queue=new GameObject("TemporaryBootstrapQueue");
        try {
            var bootstrap=queue.AddComponent<NuwaBootstrap>();
            var sample=holder.AddComponent<CameraTrackingSample>();
            Call(sample,"Awake");
            ready.Invoke(null,new object[]{true});
            sample.StartTracking(); Require(sample.IsTracking,"starts when ready");
            var field=typeof(Nuwa).GetField("onTrack",BindingFlags.Static|BindingFlags.NonPublic);
            var oldCallback=(Action<Nuwa.TrackData[]>)field.GetValue(null);
            var frame=new[]{new Nuwa.TrackData { x="283",y="206",width="122",height="122" }};
            oldCallback(frame); Call(bootstrap,"Update");
            Require(sample.VisibleFaceCount==1,"valid frame creates a box");
            oldCallback(null); Call(bootstrap,"Update");
            Require(sample.VisibleFaceCount==0,"no-face frame clears old box");
            oldCallback(frame); sample.StopTracking("test stop without a face"); Call(bootstrap,"Update");
            Require(!sample.IsTracking && sample.VisibleFaceCount==0,"stop with no face rejects queued frame");
            sample.StartTracking(); oldCallback(frame); Call(bootstrap,"Update");
            Require(sample.IsTracking && sample.VisibleFaceCount==0,"old-session callback rejected after restart");
            Call(sample,"OnApplicationPause",true);
            Require(!sample.IsTracking && sample.VisibleFaceCount==0,"pause stops and clears tracking");
        } finally {
            UnityEngine.Object.DestroyImmediate(holder); UnityEngine.Object.DestroyImmediate(queue);
            ready.Invoke(null,new object[]{originalReady});
        }
    }
    static void Call(object target,string method,params object[] arguments)
    {
        target.GetType().GetMethod(method,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(target,arguments);
    }
    static bool Near(float a,float b) { return Mathf.Abs(a-b)<0.001f; }
    static void Require(bool condition,string message) { if(!condition) throw new Exception("Camera check failed: "+message); }
}
