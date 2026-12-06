#if (ENABLE_PROFILER || UNITY_INCLUDE_INSTRUMENTATION) && !UNITY_EDITOR
using System;
using System.Collections;
using System.Globalization;
using System.IO;
using System.Text;
using ImpossibleSpaces.Player;
using ImpossibleSpaces.Puzzles;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Profiling;
using UnityEngine.SceneManagement;

namespace ImpossibleSpaces.Portals
{
    internal sealed class PortalDepthBenchmark : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Launch()
        {
            string[] arguments = Environment.GetCommandLineArgs();
            int option = Array.IndexOf(arguments, "-portalBenchmark");
            if (option < 0)
                return;
            if (option + 2 >= arguments.Length || !int.TryParse(arguments[option + 1], out int depth)
                || depth < 0 || depth > 3)
            {
                Debug.LogError("Usage: -portalBenchmark <0|1|2|3> <output directory>");
                Application.Quit(1);
                return;
            }

            var runner = new GameObject(nameof(PortalDepthBenchmark)).AddComponent<PortalDepthBenchmark>();
            DontDestroyOnLoad(runner.gameObject);
            runner.StartCoroutine(runner.Measure(depth, arguments[option + 2]));
        }

        private IEnumerator Measure(int depth, string directory)
        {
            Application.runInBackground = true;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            yield return SceneManager.LoadSceneAsync("TheInfiniteChamber");

            var coordinator = FindAnyObjectByType<PortalRenderCoordinator>();
            coordinator.DepthOverride = depth;
            FindAnyObjectByType<FirstPersonController>().enabled = false;
            // The authored spawn is the viewpoint. Only the reflector needs to move into its solved pose.
            var puzzle = FindAnyObjectByType<InfiniteChamberPuzzle>();
            var body = puzzle.Reflector.attachedRigidbody;
            body.isKinematic = true;
            body.position = puzzle.Solution.position;
            body.rotation = puzzle.Solution.rotation;
            body.transform.SetPositionAndRotation(puzzle.Solution.position, puzzle.Solution.rotation);
            puzzle.enabled = false;
            var receiver = FindAnyObjectByType<BeamReceiver>();

            var frame = new WaitForEndOfFrame();
            for (int i = 0; i < 120; i++)
                yield return frame;

            if (!receiver.IsLit)
            {
                Debug.LogError("Benchmark beam missed the receiver.");
                Application.Quit(2);
                yield break;
            }

            var data = new StringBuilder("frame,cpu_ms,gpu_ms\n");
            var timings = new FrameTiming[1];
            ulong previous = 0;
            int samples = 0;
            int missingGpu = 0;
            for (int attempt = 0; attempt < 3600 && samples < 600; attempt++)
            {
                FrameTimingManager.CaptureFrameTimings();
                yield return frame;
                if (FrameTimingManager.GetLatestTimings(1, timings) == 0
                    || timings[0].frameStartTimestamp <= previous)
                    continue;

                FrameTiming timing = timings[0];
                previous = timing.frameStartTimestamp;
                if (timing.gpuFrameTime <= 0)
                {
                    missingGpu++;
                    continue;
                }

                data.AppendFormat(CultureInfo.InvariantCulture, "{0},{1:F4},{2:F4}\n",
                    ++samples, timing.cpuFrameTime, timing.gpuFrameTime);
            }

            var metadata = new StringBuilder();
            var camera = Camera.main;
            metadata.AppendLine($"{SystemInfo.processorType} | {SystemInfo.graphicsDeviceName} | {SystemInfo.graphicsDeviceType}");
            metadata.AppendLine($"{Screen.width}x{Screen.height} | {QualitySettings.names[QualitySettings.GetQualityLevel()]} | {samples} valid pairs | {missingGpu} unavailable GPU timings");
            metadata.AppendLine($"Camera {camera.transform.position:F4}, rotation {camera.transform.rotation.eulerAngles:F4}");
            metadata.AppendLine("target,width,height,samples,color,depth_stencil,profiler_bytes,pixel_payload_bytes");
            foreach (RenderTexture target in coordinator.AllocatedTargets())
            {
                long bytesPerPixel = GraphicsFormatUtility.GetBlockSize(target.graphicsFormat)
                    + GraphicsFormatUtility.GetBlockSize(target.depthStencilFormat);
                long payload = (long)target.width * target.height * target.antiAliasing * bytesPerPixel;
                metadata.AppendLine($"{target.name},{target.width},{target.height},{target.antiAliasing},{target.graphicsFormat},{target.depthStencilFormat},{Profiler.GetRuntimeMemorySizeLong(target)},{payload}");
            }

            Directory.CreateDirectory(directory);
            File.WriteAllText(Path.Combine(directory, $"depth-{depth}.csv"), data.ToString());
            File.WriteAllText(Path.Combine(directory, $"depth-{depth}-setup.txt"), metadata.ToString());
            Application.Quit(samples == 600 ? 0 : 3);
        }
    }
}
#endif
