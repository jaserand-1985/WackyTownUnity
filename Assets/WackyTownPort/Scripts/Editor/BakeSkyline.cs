using System;
using System.IO;
using UnityEditor.Build;
using WackyTown.Game;

namespace WackyTown.Editor
{
    // Baked files stay outside Assets. Include them in the standalone output without checking in binaries.
    public sealed class BakeSkyline : BuildPlayerProcessor
    {
        public override void PrepareForBuild(BuildPlayerContext context)
        {
            if(context.BuildPlayerOptions.target!=UnityEditor.BuildTarget.StandaloneWindows64) return;
            var grid=new float[HighlandHeights.Width,HighlandHeights.Width];
            var bytes=new byte[HighlandHeights.Bytes];
            for(int band=0;band<HighlandHeights.Bands;band++)
                for(int half=0;half<2;half++)
                {
                    HighlandHeights.Fill(band,half,grid);
                    Buffer.BlockCopy(grid,0,bytes,0,bytes.Length);
                    string relative=HighlandHeights.FileName(band,half);
                    string path=Path.GetFullPath(Path.Combine("Library","WackyBake",relative));
                    Directory.CreateDirectory(Path.GetDirectoryName(path));
                    File.WriteAllBytes(path,bytes);
                    context.AddAdditionalPathToStreamingAssets(path,relative);
                }
            UnityEngine.Debug.Log($"[Skyline] Baked {2*HighlandHeights.Bands} height pages.");
        }
    }
}
