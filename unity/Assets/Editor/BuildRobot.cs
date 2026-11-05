using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static class BuildRobot
{
    [MenuItem("NUWA/Build All Samples APK")]
    public static void BuildAll()
    {
        Configure();
        LocalizationChecks.Run();
        FaceTrackingChecks.Run();
        SampleHubChecks.Run();
        PlayerSettings.productName="NUWA Unity Samples";
        PlayerSettings.bundleVersion="8.0-four-languages";
        PlayerSettings.Android.bundleVersionCode=8;
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var root=new GameObject("NuwaSamples");
        root.AddComponent<NuwaBootstrap>(); root.AddComponent<UnitySampleHub>();
        var cameraObject=new GameObject("Main Camera",typeof(Camera));
        cameraObject.GetComponent<Camera>().clearFlags=CameraClearFlags.SolidColor;
        cameraObject.GetComponent<Camera>().backgroundColor=new Color32(242,246,251,255);
        Directory.CreateDirectory("Assets/Scenes");
        const string path="Assets/Scenes/Samples.unity";
        EditorSceneManager.SaveScene(scene,path);
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(path,true)};
        AssetDatabase.SaveAssets(); Directory.CreateDirectory("Builds");
        var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions {
            scenes=new[]{path},locationPathName="Builds/nuwa-unity-all-samples.apk",
            target=BuildTarget.Android,options=BuildOptions.Development
        });
        Debug.Log("NUWA_ALL_BUILD result="+report.summary.result+" bytes="+report.summary.totalSize);
        if(report.summary.result!=BuildResult.Succeeded) throw new Exception("All-samples APK build failed");
    }
    [MenuItem("NUWA/Build Face Tracking Sample APK")]
    public static void BuildCamera()
    {
        Configure();
        FaceTrackingChecks.Run();
        PlayerSettings.productName="NUWA Unity Face Tracking";
        PlayerSettings.bundleVersion="4.0-camera-unity";
        PlayerSettings.Android.bundleVersionCode=4;
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var root=new GameObject("NuwaCameraSample");
        root.AddComponent<NuwaBootstrap>(); root.AddComponent<CameraTrackingSample>();
        var cameraObject=new GameObject("Main Camera",typeof(Camera));
        cameraObject.GetComponent<Camera>().clearFlags=CameraClearFlags.SolidColor;
        cameraObject.GetComponent<Camera>().backgroundColor=new Color32(242,246,251,255);
        Directory.CreateDirectory("Assets/Scenes");
        const string path="Assets/Scenes/FaceTracking.unity";
        EditorSceneManager.SaveScene(scene,path);
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(path,true)};
        AssetDatabase.SaveAssets(); Directory.CreateDirectory("Builds");
        var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions {
            scenes=new[]{path},locationPathName="Builds/nuwa-unity-camera.apk",
            target=BuildTarget.Android,options=BuildOptions.Development
        });
        Debug.Log("NUWA_CAMERA_BUILD result="+report.summary.result+" bytes="+report.summary.totalSize);
        if(report.summary.result!=BuildResult.Succeeded) throw new Exception("Camera sample APK build failed");
    }

    [MenuItem("NUWA/Configure and Build APK")]
    public static void Build()
    {
        Configure();
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var root=new GameObject("NuwaEvaluation");
        root.AddComponent<NuwaBootstrap>(); root.AddComponent<RobotEvaluation>();
        Directory.CreateDirectory("Assets/Scenes");
        EditorSceneManager.SaveScene(scene,"Assets/Scenes/Evaluation.unity");
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene("Assets/Scenes/Evaluation.unity",true)};
        AssetDatabase.SaveAssets();
        Directory.CreateDirectory("Builds");
        var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions {
            scenes=new[]{"Assets/Scenes/Evaluation.unity"},
            locationPathName="Builds/nuwa-unity-debug.apk",target=BuildTarget.Android,
            options=BuildOptions.Development
        });
        Debug.Log("NUWA_BUILD result="+report.summary.result+" bytes="+report.summary.totalSize+" seconds="+report.summary.totalTime.TotalSeconds);
        if(report.summary.result!=BuildResult.Succeeded) throw new Exception("APK build failed");
    }

    static void Configure()
    {
        EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android,BuildTarget.Android);
        PlayerSettings.companyName="Example";
        PlayerSettings.productName="NUWA Unity 固定測試";
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android,"com.example.nuwasample.unity");
        PlayerSettings.bundleVersion="1.0";
        PlayerSettings.Android.bundleVersionCode=1;
        PlayerSettings.Android.minSdkVersion=AndroidSdkVersions.AndroidApiLevel28;
        PlayerSettings.Android.targetSdkVersion=AndroidSdkVersions.AndroidApiLevel33;
        PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARMv7;
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android,ScriptingImplementation.Mono2x);
        PlayerSettings.defaultInterfaceOrientation=UIOrientation.LandscapeLeft;
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android,false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android,new[]{GraphicsDeviceType.OpenGLES3});
        PlayerSettings.Android.useCustomKeystore=false;
        PlayerSettings.runInBackground=false;
    }
}
