using System;
using System.Collections.Generic;
using System.IO;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Profiling;

namespace WackyTown.Game
{
    public sealed partial class FrontEnd
    {
        internal static bool ResidentBenchmark => GraphicsTourFolder()!=null &&
            Array.IndexOf(Environment.GetCommandLineArgs(),"-terrainBench")>=0 &&
            Array.IndexOf(Environment.GetCommandLineArgs(),"-residentTerrain")>=0;

        struct Sample
        {
            public float ms;
            public double north,read,upload,sync,connect;
            public int start,index,bands,loads,drops,pages;
            public double mph;
            public bool waiting,wreck;
            public double roadError;
            public double gfxDriverMiB,gfxUsedMiB,gfxResMiB,texMiB,meshMiB,totalUsedMiB;
            public long draws,tris;
            public int spare,created,released;
        }
        List<Sample> samples;
        int marker,frameAtMarker;
        ProfilerRecorder gfxUsed,gfxRes,texMem,meshMem,totalUsed,drawCalls,tris;
        bool profilersActive;

        void StartProfilers()
        {
            if(profilersActive) return;
            profilersActive=true;
            gfxUsed=ProfilerRecorder.StartNew(ProfilerCategory.Memory,"Gfx Used Memory");
            gfxRes=ProfilerRecorder.StartNew(ProfilerCategory.Memory,"Gfx Reserved Memory");
            texMem=ProfilerRecorder.StartNew(ProfilerCategory.Memory,"Texture Memory");
            meshMem=ProfilerRecorder.StartNew(ProfilerCategory.Memory,"Mesh Memory");
            totalUsed=ProfilerRecorder.StartNew(ProfilerCategory.Memory,"Total Used Memory");
            drawCalls=ProfilerRecorder.StartNew(ProfilerCategory.Render,"Draw Calls Count");
            tris=ProfilerRecorder.StartNew(ProfilerCategory.Render,"Triangles Count");
        }

        void StopProfilers()
        {
            if(!profilersActive) return;
            profilersActive=false;
            gfxUsed.Dispose();gfxRes.Dispose();texMem.Dispose();meshMem.Dispose();
            totalUsed.Dispose();drawCalls.Dispose();tris.Dispose();
        }

        static double MiB(in ProfilerRecorder r)=>r.Valid ? r.LastValue/(1024.0*1024.0) : -1;
        static long CountOf(in ProfilerRecorder r)=>r.Valid ? r.LastValue : -1;

        void LogStopSummary(int stop)
        {
            if(samples==null) return;
            double maxDrv=0,maxUsed=0,maxRes=0,maxTex=0,maxMesh=0,lastNorth=0;
            long maxDraws=0,maxTris=0;
            int maxBands=0,lastSpare=0,lastCreated=0,lastReleased=0,n=0;
            foreach(var s in samples)
            {
                if(s.start!=stop) continue;
                n++;
                lastNorth=s.north;
                maxDrv=Math.Max(maxDrv,s.gfxDriverMiB);
                maxUsed=Math.Max(maxUsed,s.gfxUsedMiB);
                maxRes=Math.Max(maxRes,s.gfxResMiB);
                maxTex=Math.Max(maxTex,s.texMiB);
                maxMesh=Math.Max(maxMesh,s.meshMiB);
                maxDraws=Math.Max(maxDraws,s.draws);
                maxTris=Math.Max(maxTris,s.tris);
                maxBands=Math.Max(maxBands,s.bands);
                lastSpare=s.spare;
                lastCreated=s.created;
                lastReleased=s.released;
            }
            if(n>0) Debug.Log(FormattableString.Invariant(
                $"[SkylineMem] start={stop} north={lastNorth:F1} frames={n} bands={maxBands} spare={lastSpare} created={lastCreated} released={lastReleased} gfxDrv={maxDrv:F2} gfxUsed={maxUsed:F2} gfxRes={maxRes:F2} tex={maxTex:F2} mesh={maxMesh:F2} draws={maxDraws} tris={maxTris}"));
        }

        // Run without screenshots or disk logging until the last frame. Keep placement hitches in the data.
        (double,Action)[] TerrainTour()
        {
            var steps=new List<(double,Action)>{
                (3,()=>{view.SetTimeOfDay("day");view.WeatherShot("clear",0);PickMode("joyride");Launch();})
            };
            bool rush=Array.IndexOf(Environment.GetCommandLineArgs(),"-rushBench")>=0;
            int[] markers=rush?new[]{316,4220,5742,1890,2354,8060,8502,4925,4480}:
                new[]{1998,2372,4100,5016,5800,8142,8960,9360,3550};
            foreach(int start in markers)
            {
                steps.Add((1.8,()=>{
                    if(samples!=null) LogStopSummary(marker);
                    else StartProfilers();
                    samples??=new List<Sample>(8192);
                    marker=start;frameAtMarker=0;
                    double speed=!rush || start==316 || start==4220 || start==5742?0:
                        start==4925 || start==4480?-58:58;
                    view.RequestNorth(start,null,speed);
                    view.tourHolidayGas=true;
                }));
            }
            steps.Add((1.8,FinishBenchmark));
            return steps.ToArray();
        }
        void CaptureTerrainFrame(float dt)
        {
            var pass=view.BenchmarkPass;
            samples.Add(new Sample{ms=dt*1000,north=view.BenchmarkNorth,start=marker,index=frameAtMarker++,
                waiting=view.Traveling,mph=view.CurrentMph,wreck=view.BenchmarkWreck,roadError=view.RoadError,
                bands=pass.ActiveBands,loads=pass.Loads,drops=pass.Evictions,pages=pass.DiskPages,
                read=pass.ReadMs,upload=pass.UploadMs,sync=pass.SyncMs,connect=pass.ConnectMs,
                gfxDriverMiB=Profiler.GetAllocatedMemoryForGraphicsDriver()/(1024.0*1024.0),
                gfxUsedMiB=MiB(gfxUsed),gfxResMiB=MiB(gfxRes),texMiB=MiB(texMem),meshMiB=MiB(meshMem),
                totalUsedMiB=MiB(totalUsed),draws=CountOf(drawCalls),tris=CountOf(tris),
                spare=pass.SpareCount,created=pass.PagesCreated,released=pass.PagesReleased});
            pass.ReadMs=pass.UploadMs=pass.SyncMs=pass.ConnectMs=0;
        }
        void FinishBenchmark()
        {
            LogStopSummary(marker);
            view.tourHolidayGas=false;
            using(var writer=new StreamWriter(Path.Combine(shotFolder,"Frames.csv")))
            {
                writer.WriteLine("start,frame,ms,north,bands,loads,evictions,pages,readMs,uploadMs,syncMs,connectMs,waiting,mph,wreck,roadError,gfxDriverMiB,gfxUsedMiB,gfxResMiB,texMiB,meshMiB,totalUsedMiB,draws,tris,spare,created,released");
                foreach(var s in samples)
                    writer.WriteLine(FormattableString.Invariant($"{s.start},{s.index},{s.ms:F3},{s.north:F2},{s.bands},{s.loads},{s.drops},{s.pages},{s.read:F3},{s.upload:F3},{s.sync:F3},{s.connect:F3},{(s.waiting?1:0)},{s.mph:F2},{(s.wreck?1:0)},{s.roadError:F3},{s.gfxDriverMiB:F2},{s.gfxUsedMiB:F2},{s.gfxResMiB:F2},{s.texMiB:F2},{s.meshMiB:F2},{s.totalUsedMiB:F2},{s.draws},{s.tris},{s.spare},{s.created},{s.released}"));
            }
            var p=view.BenchmarkPass;
            double maxDrv=0,maxUsed=0,maxRes=0,maxTex=0,maxMesh=0;
            foreach(var s in samples)
            {
                maxDrv=Math.Max(maxDrv,s.gfxDriverMiB);
                maxUsed=Math.Max(maxUsed,s.gfxUsedMiB);
                maxRes=Math.Max(maxRes,s.gfxResMiB);
                maxTex=Math.Max(maxTex,s.texMiB);
                maxMesh=Math.Max(maxMesh,s.meshMiB);
            }
            Debug.Log(FormattableString.Invariant($"[Skyline] Benchmark complete. Resident={ResidentBenchmark} frames={samples.Count} loads={p.Loads} drops={p.Evictions} pages={p.DiskPages} created={p.PagesCreated} released={p.PagesReleased} spare={p.SpareCount} horizons={p.HorizonCount} peakGfxDrv={maxDrv:F2} peakGfxUsed={maxUsed:F2} peakGfxRes={maxRes:F2} peakTex={maxTex:F2} peakMesh={maxMesh:F2}"));
            StopProfilers();
            samples=null;
            Application.Quit();
        }
    }
}
