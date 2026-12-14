using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Tactics.Editor
{
    public static class CheckersBuild
    {
        [MenuItem("Tactics/Build Windows x64")]
        public static void Windows() => Build(BuildTarget.StandaloneWindows64, "Builds/Windows/CheckersTactics.exe");

        [MenuItem("Tactics/Build macOS")]
        public static void Mac() => Build(BuildTarget.StandaloneOSX, "Builds/macOS/CheckersTactics.app");

        private static void Build(BuildTarget target, string path)
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, target))
                throw new BuildFailedException($"Build support for {target} is missing.");

            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { MakeCheckersScene.ScenePath },
                locationPathName = path,
                target = target,
                options = BuildOptions.StrictMode
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException($"Checkers build failed: {report.summary.result} ({report.summary.totalErrors} errors).");
            Debug.Log($"CHECKERS_BUILD_OK {target} {report.summary.totalSize} bytes {path}");
        }
    }
}
