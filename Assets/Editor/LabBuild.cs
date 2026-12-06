using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;

namespace ImpossibleSpaces.EditorTools
{
    public static class LabBuild
    {
        [MenuItem("Impossible Spaces/Build Windows Release")]
        public static void Release() => Build("Builds/Windows", false);

        /// <summary>Windows x64 build of the scenes enabled in Build Settings. Development builds carry the benchmark.</summary>
        public static string Build(string folder, bool development)
        {
            var options = new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                locationPathName = folder + "/Impossible Spaces.exe",
                target = BuildTarget.StandaloneWindows64,
                options = development ? BuildOptions.Development : BuildOptions.None
            };
            BuildSummary summary = BuildPipeline.BuildPlayer(options).summary;
            return $"{summary.result} errors={summary.totalErrors} warnings={summary.totalWarnings} " +
                   $"size={summary.totalSize / 1048576}MB time={summary.totalTime.TotalSeconds:0}s -> {folder}";
        }
    }
}
