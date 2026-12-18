using System;
using System.Collections.Generic;
using NUnit.Framework;
using WackyTown.Game;
using WackyTown.Tracks;

namespace WackyTown.Tests
{
    public class SceneryTests
    {
        [Test]
        public void AllCoursesBuildSceneryWithoutAlteringRoadGeometry()
        {
            var file=TrackLibrary.LoadTracks();
            int count=0,groves=0,signs=0,ponds=0,maxTotal=0,maxChunk=0,totalChunks=0;
            foreach(var data in file.tracks)
            {
                var path=TrackBuilder.Build(data,TrackBuilder.DefaultGravity);
                var original=(double[])path.P.Clone();
                var flags=(byte[])path.Flags.Clone();
                var landmarks=StuntLandmarks.Build(path,data,StuntPalette.For(data.id));
                var garden=new CourseGarden(path,data,file.park,landmarks.Footprints);
                Assert.Greater(garden.Clusters,0,data.id);
                Assert.Greater(garden.Markers,0,data.id);
                Assert.Greater(garden.ChunkCount,1,data.id);
                if(data.theme=="beach") Assert.Greater(garden.Pools,0);
                Assert.AreEqual(original,path.P,data.id);
                Assert.AreEqual(flags,path.Flags,data.id);
                int circuitVerts=0;
                foreach(var chunk in garden.Chunks)
                {
                    Assert.IsFalse(chunk.Pos.Exists(p=>double.IsInfinity(p)||double.IsNaN(p)),data.id);
                    int v=chunk.VCount;
                    Assert.LessOrEqual(v,65535,$"{data.id} chunk exceeded 16-bit vertex budget: {v}");
                    Assert.IsFalse(chunk.Idx.Exists(i=>i<0 || i>=v),data.id);
                    maxChunk=Math.Max(maxChunk,v);
                    circuitVerts+=v;
                }
                maxTotal=Math.Max(maxTotal,circuitVerts);
                totalChunks+=garden.ChunkCount;
                groves+=garden.Clusters; signs+=garden.Markers; ponds+=garden.Pools;
                count++;
            }
            UnityEngine.Debug.Log($"[Scenery] {count} circuits, {totalChunks} chunks, {groves} clusters, {signs} markers, {ponds} pools, peak total {maxTotal} / peak chunk {maxChunk} vertices");
            Assert.AreEqual(30,count);
        }
    }
}
