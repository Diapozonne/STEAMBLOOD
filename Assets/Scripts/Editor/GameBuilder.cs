using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Steamblood.EditorTools
{
    public static class GameBuilder
    {
        public const string OutExe = @"E:\RazrabIGR\STEAMBLOOD\STEAMBLOOD.exe";

        [MenuItem("STEAMBLOOD/Build Windows")]
        public static void Build()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogError("Останови Play Mode перед сборкой.");
                return;
            }

            string dir = Path.GetDirectoryName(OutExe);
            if (Directory.Exists(dir))
                Directory.Delete(dir, true);
            Directory.CreateDirectory(dir);

            string[] scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray();
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = OutExe,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.CleanBuildCache
            });

            if (report.summary.result == BuildResult.Succeeded)
                Debug.Log("STEAMBLOOD built " + OutExe);
            else
                Debug.LogError("STEAMBLOOD build failed: " + report.summary.result + " " + report.summary.totalErrors);
        }
    }
}
