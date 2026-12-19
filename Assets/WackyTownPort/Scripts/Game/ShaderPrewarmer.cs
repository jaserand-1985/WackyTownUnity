using System;
using System.Diagnostics;
using System.IO;
using Unity.Jobs;
using UnityEngine;
using UnityEngine.Rendering;
using Debug = UnityEngine.Debug;

namespace WackyTown.Game
{
    // Prewarms collected Unity 6 GraphicsStateCollection (DX12/Vulkan/Metal PSOs) and ShaderVariantCollection
    // variants at startup in standalone builds, or records a live GraphicsStateCollection trace when launched
    // with -traceShaders <outputPath>.
    public static class ShaderPrewarmer
    {
        public const string PsoResourcePath = "Shaders/WackyTownPSO";
        public const string VariantResourcePath = "Shaders/WackyTownShaders";

        static GraphicsStateCollection activeCollection;
        static JobHandle warmupJob;
        static bool warmupPending;
        static bool warmupLogged;
        static bool tracing;
        static Stopwatch warmupTimer;
        static string traceOutputPath;

        public static bool IsTracing => tracing;
        public static bool IsWarmupPending => warmupPending;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void BeginTraceBeforeSceneLoad()
        {
            if (Application.isEditor || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return;
            if (TracePathFromArgs(Environment.GetCommandLineArgs()) != null) StartOrTrace();
        }

        // Returns the trimmed path argument immediately following -traceShaders, or null if absent/empty.
        public static string TracePathFromArgs(string[] args)
        {
            if (args == null) return null;
            for (int i = 0; i + 1 < args.Length; i++)
            {
                if (string.Equals(args[i], "-traceShaders", StringComparison.OrdinalIgnoreCase))
                {
                    string candidate = args[i + 1];
                    return string.IsNullOrWhiteSpace(candidate) ? null : candidate.Trim();
                }
            }
            return null;
        }

        // Starts either live PSO tracing (-traceShaders) or asynchronous PSO/shader warmup in standalone builds.
        public static void StartOrTrace()
        {
            if (Application.isEditor || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return;
#if !UNITY_STANDALONE
            // Captured on PC DX12, so warmup is standalone-only. On Android the warmup job crashes at launch
            // (SIGSEGV on Unity Job.Worker threads), so the Android build skips it.
            return;
#else
            if (tracing || warmupPending || warmupLogged) return;

            string tracePath = TracePathFromArgs(Environment.GetCommandLineArgs());
            if (tracePath != null)
            {
                activeCollection = new GraphicsStateCollection();
                traceOutputPath = tracePath;
                tracing = activeCollection.BeginTrace();
                Debug.Log($"[ShaderTrace] begin ok={tracing} gfx={SystemInfo.graphicsDeviceType} parallelPSO={SystemInfo.supportsParallelPSOCreation} target={traceOutputPath}");
                return;
            }

            warmupTimer = Stopwatch.StartNew();
            GraphicsStateCollection gsc = Resources.Load<GraphicsStateCollection>(PsoResourcePath);
            if (gsc != null && gsc.totalGraphicsStateCount > 0)
            {
                activeCollection = gsc;
                if (gsc.isWarmedUp)
                {
                    if (!SystemInfo.supportsParallelPSOCreation) WarmupFallbackVariantsIfNeeded();
                    warmupTimer.Stop();
                    warmupLogged = true;
                    Debug.Log($"[ShaderWarmup] ready source=GSC(startup) via=Start variants={gsc.variantCount} states={gsc.completedWarmupCount}/{gsc.totalGraphicsStateCount} parallel={SystemInfo.supportsParallelPSOCreation} wall={warmupTimer.Elapsed.TotalMilliseconds:F1}ms mainBlock=0.0ms");
                }
                else
                {
                    warmupJob = gsc.WarmUp(default(JobHandle));
                    warmupPending = true;
                }
                return;
            }

            ShaderVariantCollection svc = Resources.Load<ShaderVariantCollection>(VariantResourcePath);
            if (svc != null && !svc.isWarmedUp) svc.WarmUp();
            warmupTimer.Stop();
            warmupLogged = true;
            Debug.Log($"[ShaderWarmup] ready source=SVC shaders={(svc != null ? svc.shaderCount : 0)} variants={(svc != null ? svc.variantCount : 0)} parallel={SystemInfo.supportsParallelPSOCreation} elapsed={warmupTimer.Elapsed.TotalMilliseconds:F1}ms");
#endif
        }

        // Polls background PSO warmup each frame and logs readiness as soon as it finishes.
        public static void Poll()
        {
            if (!warmupPending) return;
            if (warmupJob.IsCompleted || (activeCollection != null && activeCollection.isWarmedUp))
                CompleteWarmup("Poll");
        }

        // Blocks briefly if a background PSO warmup job is still finishing when entering gameplay.
        public static void EnsureReady()
        {
            if (warmupPending) CompleteWarmup("Launch");
        }

        // Stops tracing and writes the collected .graphicsstate JSON file to disk.
        public static bool FinishTraceAndSave()
        {
            if (!tracing || activeCollection == null) return false;
            activeCollection.EndTrace();
            tracing = false;
            string dir = Path.GetDirectoryName(traceOutputPath);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            bool saved = activeCollection.SaveToFile(traceOutputPath);
            Debug.Log($"[ShaderTrace] saved={saved} path={traceOutputPath} variants={activeCollection.variantCount} states={activeCollection.totalGraphicsStateCount} gfx={SystemInfo.graphicsDeviceType}");
            return saved;
        }

        // Completes any pending async warmup job cleanly before player exit.
        public static void Shutdown()
        {
            if (!warmupPending) return;
            warmupJob.Complete();
            warmupPending = false;
        }

        static void CompleteWarmup(string caller)
        {
            Stopwatch blockTimer = Stopwatch.StartNew();
            warmupJob.Complete();
            warmupPending = false;
            if (!SystemInfo.supportsParallelPSOCreation) WarmupFallbackVariantsIfNeeded();
            blockTimer.Stop();
            if (warmupLogged) return;
            warmupLogged = true;
            if (warmupTimer != null) warmupTimer.Stop();
            double wallMs = warmupTimer != null ? warmupTimer.Elapsed.TotalMilliseconds : 0.0;
            double blockMs = blockTimer.Elapsed.TotalMilliseconds;
            int variants = activeCollection != null ? activeCollection.variantCount : 0;
            int done = activeCollection != null ? activeCollection.completedWarmupCount : 0;
            int total = activeCollection != null ? activeCollection.totalGraphicsStateCount : 0;
            Debug.Log($"[ShaderWarmup] ready source=GSC via={caller} variants={variants} states={done}/{total} parallel={SystemInfo.supportsParallelPSOCreation} wall={wallMs:F1}ms mainBlock={blockMs:F1}ms");
        }

        static void WarmupFallbackVariantsIfNeeded()
        {
            ShaderVariantCollection svc = Resources.Load<ShaderVariantCollection>(VariantResourcePath);
            if (svc != null && !svc.isWarmedUp) svc.WarmUp();
        }
    }
}
