using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Steamblood.EditorTools
{
    public static class SteambloodPlayerBuild
    {
        const string Out = @"E:\RazrabIGR\STEAMBLOOD\STEAMBLOOD.exe";

        [MenuItem("STEAMBLOOD/Build Windows")]
        public static void Build()
        {
            PlayerSettings.productName = "STEAMBLOOD";
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.runInBackground = true;
            string[] scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray();
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = Out,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            });
            Debug.Log("STEAMBLOOD build " + report.summary.result + " errors " + report.summary.totalErrors + " -> " + Out);
        }
    }
}
