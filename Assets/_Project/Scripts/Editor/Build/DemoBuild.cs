namespace SLG.Editor.Build
{
    using System;
    using System.IO;
    using UnityEditor;
    using UnityEditor.Build.Reporting;
    using UnityEngine;

    public static class DemoBuild
    {
        private const string Scene = "Assets/_Project/Scenes/Main/Demo_Main.unity";
        [MenuItem("Tools/SLG/Build Windows Demo")]
        public static void Windows() => Build(BuildTarget.StandaloneWindows64, "Builds/Windows/SLG-UI-Demo.exe");
        [MenuItem("Tools/SLG/Build Android Development APK")]
        public static void Android()
        {
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android,"com.slg.uiframework.demo");
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.runInBackground = false;
            Build(BuildTarget.Android,"Builds/Android/SLG-UI-Demo.apk");
        }
        private static void Build(BuildTarget target, string path)
        {
            SLG.Editor.UI.UICatalogValidator.ValidateAll();
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { Scene }, target = target, locationPathName = path,
                options = BuildOptions.Development
            });
            Directory.CreateDirectory("Logs/UIReview");
            File.WriteAllText("Logs/UIReview/build-" + target + ".txt",
                $"Result={report.summary.result}\nErrors={report.summary.totalErrors}\nBytes={report.summary.totalSize}\nDuration={report.summary.totalTime}\n");
            if(report.summary.result != BuildResult.Succeeded) throw new Exception("Build failed: " + report.summary.result);
        }
    }
}
