using System.IO;
using UnityEngine;
using UnityEngine.Networking;

namespace WackyTown.Tracks
{
    public static class TrackLibrary
    {
        public const string TrackFilePath = "Data/stunt_tracks.json";
        public const string ReferenceFilePath = "Data/track_reference.json";

        // Reads a file from StreamingAssets. The editor and Windows read it from the disk. On Android the files sit inside the APK,
        // where streamingAssetsPath is a jar: URL, so it goes through UnityWebRequest, waited for here (the read is local and short).
        // WebGL fetches StreamingAssets over HTTP and cannot wait on the main thread, so the tracks would need loading before the
        // scene starts; that is not written yet (see README.md).
        public static string ReadStreamingAsset(string relativePath)
        {
            string path = Path.Combine(Application.streamingAssetsPath, relativePath);
#if UNITY_WEBGL && !UNITY_EDITOR
            throw new System.NotSupportedException("TrackLibrary: WebGL needs the track files loaded before the scene starts, which is not written yet (" + path + ").");
#else
            if (!path.Contains("://")) return File.ReadAllText(path);
            using (UnityWebRequest request = UnityWebRequest.Get(path))
            {
                UnityWebRequestAsyncOperation operation = request.SendWebRequest();
                while (!operation.isDone) { }
                if (request.result != UnityWebRequest.Result.Success)
                    throw new IOException("TrackLibrary: could not read " + path + ": " + request.error);
                return request.downloadHandler.text;
            }
#endif
        }

        public static TrackFile ImportedTracks() => JsonUtility.FromJson<TrackFile>(ReadStreamingAsset(TrackFilePath));

        public static TrackFile LoadTracks()
        {
            var file=ImportedTracks();
            System.Array.Resize(ref file.tracks,file.tracks.Length+10);
            file.tracks[file.tracks.Length-10]=RibbonRush.Create();
            file.tracks[file.tracks.Length-9]=ChallengeTracks.NeedleDrop();
            file.tracks[file.tracks.Length-8]=ChallengeTracks.OrbitShift();
            file.tracks[file.tracks.Length-7]=OutrageousTracks.PlanetHopper();
            file.tracks[file.tracks.Length-6]=OutrageousTracks.TidalTwister();
            file.tracks[file.tracks.Length-5]=TechnicalTracks.BuildNeedleThread();
            file.tracks[file.tracks.Length-4]=TechnicalTracks.BuildClockworkGauntlet();
            file.tracks[file.tracks.Length-3]=TrackmaniaTracks.BuildDesertSpaghetti();
            file.tracks[file.tracks.Length-2]=TrackmaniaTracks.BuildCanyonSwitchback();
            file.tracks[file.tracks.Length-1]=TrackmaniaTracks.BuildTwinTowerSpire();
            return file;
        }
    }
}
