using System;
using NUnit.Framework;
using UnityEngine;
using WackyTown.Tracks;

namespace WackyTown.Tests
{
    // Checks the Unity port of trackgeo.js against the numbers the three.js code gives for every stunt track.
    public class TrackBuilderTests
    {
        const double PosTolerance = 0.01; // metres
        const double VecTolerance = 0.001; // unit vectors, half widths and curvature

        [TestCase(ChallengeTracks.Needle)]
        [TestCase(ChallengeTracks.Orbit)]
        [TestCase(OutrageousTracks.PlanetHop)]
        [TestCase(OutrageousTracks.TidalTwist)]
        [TestCase(TechnicalTracks.NeedleThread)]
        [TestCase(TechnicalTracks.Clockwork)]
        [TestCase(TrackmaniaTracks.DesertSpaghetti)]
        [TestCase(TrackmaniaTracks.CanyonSwitchback)]
        [TestCase(TrackmaniaTracks.TwinTowers)]
        public void AllFourDriversCanBeatTheChallengeClock(string id)
        {
            var path=TrackBuilder.Build(Array.Find(TrackLibrary.LoadTracks().tracks,t=>t.id==id));
            var clock=WackyTown.Driving.StuntCourses.Find(id).Clock;
            foreach(string model in new[]{"jumper","zippy","hotdog","sundae"})
            {
                var car=new WackyTown.Driving.Car(model,null,2,()=>.5);
                var rider=new WackyTown.Driving.TrackRider(car,path,TrackBuilder.DefaultGravity){DriftControls=true};
                rider.Place(30,0,0);
                var driver=new WackyTown.Driving.TrackDriver(car,rider,1,0,()=>.5);
                driver.PlanForSuspension();
                int ticks=0;
                while(ticks<60*100 && rider.S<path.Finish && !rider.Respawned)
                {
                    ++ticks;
                    driver.Update(1.0/60);
                    car.Step(1.0/60);
                }
                string msg=$"[Challenge] {id} {model} {ticks/60.0:F2}s finish={rider.S>=path.Finish} reset={rider.Respawned}";
                Debug.Log(msg);
                Assert.True(!rider.Respawned && rider.S>=path.Finish && ticks/60.0<clock,msg);
            }
        }

        [TestCase(ChallengeTracks.Needle)]
        [TestCase(ChallengeTracks.Orbit)]
        [TestCase(OutrageousTracks.PlanetHop)]
        [TestCase(OutrageousTracks.TidalTwist)]
        [TestCase(TechnicalTracks.NeedleThread)]
        [TestCase(TechnicalTracks.Clockwork)]
        [TestCase(TrackmaniaTracks.DesertSpaghetti)]
        [TestCase(TrackmaniaTracks.CanyonSwitchback)]
        [TestCase(TrackmaniaTracks.TwinTowers)]
        public void ChallengeRestartsCanReachTheNextGate(string id)
        {
            var path=TrackBuilder.Build(Array.Find(TrackLibrary.LoadTracks().tracks,t=>t.id==id));
            for(int i=0;i<path.Checkpoints.Count;i++)
            {
                double next=i+1<path.Checkpoints.Count?path.Checkpoints[i+1]:path.Finish;
                foreach(string model in new[]{"jumper","zippy","hotdog","sundae"})
                {
                    var car=new WackyTown.Driving.Car(model,null,2,()=>.5);
                    var rider=new WackyTown.Driving.TrackRider(car,path,TrackBuilder.DefaultGravity)
                        {DriftControls=true,SafeS=path.Checkpoints[i]};
                    rider.Respawn();
                    rider.Respawned=false;
                    var driver=new WackyTown.Driving.TrackDriver(car,rider,1,0,()=>.5);
                    driver.PlanForSuspension();
                    for(int t=0;t<3600 && rider.S<next && !rider.Respawned;t++)
                    {
                        driver.Update(1.0/60);
                        car.Step(1.0/60);
                    }
                    Assert.True(!rider.Respawned && !rider.Off && !rider.Fell && rider.S>=next,
                        $"{id} {model} from gate {i+1} reached {rider.S:F1} of {next:F1}");
                }
            }
        }

        [TestCase(ChallengeTracks.Needle,1)]
        [TestCase(ChallengeTracks.Orbit,3)]
        public void ChallengeGatesStayAboveTheFloor(string id,int loops)
        {
            var def=Array.Find(TrackLibrary.LoadTracks().tracks,t=>t.id==id);
            var path=TrackBuilder.Build(def);
            Assert.GreaterOrEqual(path.Checkpoints.Count,3);
            Assert.AreEqual(2,path.Gaps.Count);
            Assert.AreEqual(loops,Array.FindAll(def.pieces,p=>p.t=="L").Length);
            for(int k=0;k<path.Count;k++) Assert.Greater(path.P[3*k+1],6);
            Assert.Greater(StuntLandmarks.Build(path,def,StuntPalette.For(id)).Builder.VCount,1500);
        }

        [TestCase(ChallengeTracks.Needle)]
        [TestCase(ChallengeTracks.Orbit)]
        public void ChallengeTracksStayInParkClearAndDecorated(string id)
        {
            var file = TrackLibrary.LoadTracks();
            var def = Array.Find(file.tracks, t => t.id == id);
            Assert.IsNotNull(def, id);
            var path = TrackBuilder.Build(def);

            double minX = 1e9, maxX = -1e9, minY = 1e9, maxY = -1e9, minZ = 1e9, maxZ = -1e9;
            for (int k = 0; k < path.Count; k++)
            {
                double x = path.P[3 * k], y = path.P[3 * k + 1], z = path.P[3 * k + 2];
                minX = Math.Min(minX, x); maxX = Math.Max(maxX, x);
                minY = Math.Min(minY, y); maxY = Math.Max(maxY, y);
                minZ = Math.Min(minZ, z); maxZ = Math.Max(maxZ, z);
                Assert.Greater(y, 6, $"{id} dipped too low at s={k}: y={y:F1}");
                Assert.Less(Math.Abs(x - file.park.x), 1420, $"{id} left park X bounds at s={k}: x={x:F1}");
                Assert.Less(Math.Abs(z - file.park.z), 1420, $"{id} left park Z bounds at s={k}: z={z:F1}");
            }
            for (int a = 0; a < path.Count; a += 4)
            {
                if ((path.Flags[a] & TrackFlags.Surf) == 0) continue;
                for (int b = a + 90; b < path.Count; b += 4)
                {
                    if ((path.Flags[b] & TrackFlags.Surf) == 0) continue;
                    double dx = path.P[3 * a] - path.P[3 * b];
                    double dz = path.P[3 * a + 2] - path.P[3 * b + 2];
                    double horiz = path.Hw[a] + path.Hw[b] + 2.0;
                    if (dx * dx + dz * dz < horiz * horiz)
                    {
                        double dy = Math.Abs(path.P[3 * a + 1] - path.P[3 * b + 1]);
                        Assert.Greater(dy, 12.0, $"{id} decks too close at s={a} and s={b}: dy={dy:F1}m");
                    }
                }
            }

            var landmarks = StuntLandmarks.Build(path, def, StuntPalette.For(id));
            Assert.Greater(landmarks.Builder.VCount, 1500, id);

            double minOverDeckY = double.PositiveInfinity;
            int deckHits = 0;
            var pos = landmarks.Builder.Pos;
            for (int v = 0; v < landmarks.Builder.VCount; v++)
            {
                double vx = pos[v * 3], vy = pos[v * 3 + 1], vz = pos[v * 3 + 2];
                for (int k = 0; k < path.Count; k += 2)
                {
                    if ((path.Flags[k] & TrackFlags.Surf) == 0) continue;
                    double dx = vx - path.P[3 * k];
                    double dz = vz - path.P[3 * k + 2];
                    double r = path.Hw[k] - 0.5;
                    if (dx * dx + dz * dz < r * r)
                    {
                        double h = vy - path.P[3 * k + 1];
                        if (h >= 0.2)
                        {
                            minOverDeckY = Math.Min(minOverDeckY, h);
                            if (h < 4.5) deckHits++;
                        }
                    }
                }
            }
            Debug.Log($"[ChallengeAudit] {id} len={path.Finish:F0}m X=[{minX:F0},{maxX:F0}] Y=[{minY:F1},{maxY:F1}] Z=[{minZ:F0},{maxZ:F0}] verts={landmarks.Builder.VCount} footprints={landmarks.Footprints.Count} minOverDeckY={minOverDeckY:F2}m deckHits={deckHits}");
            Assert.AreEqual(0, deckHits, $"{id} has landmark geometry inside road corridor");
        }

        [TestCase(ChallengeTracks.Needle)]
        [TestCase(ChallengeTracks.Orbit)]
        [TestCase(OutrageousTracks.PlanetHop)]
        [TestCase(OutrageousTracks.TidalTwist)]
        [TestCase(TechnicalTracks.NeedleThread)]
        [TestCase(TechnicalTracks.Clockwork)]
        [TestCase(TrackmaniaTracks.DesertSpaghetti)]
        [TestCase(TrackmaniaTracks.CanyonSwitchback)]
        [TestCase(TrackmaniaTracks.TwinTowers)]
        public void KeyboardDriverCanBeatTheChallengeClock(string id)
        {
            var path = TrackBuilder.Build(Array.Find(TrackLibrary.LoadTracks().tracks, t => t.id == id));
            var clock = WackyTown.Driving.StuntCourses.Find(id).Clock;
            foreach (string model in new[] { "jumper", "zippy", "hotdog", "sundae" })
            {
                var car = new WackyTown.Driving.Car(model, null, 2, () => .5);
                var rider = new WackyTown.Driving.TrackRider(car, path, TrackBuilder.DefaultGravity) { DriftControls = true };
                rider.Place(30, 0, 0);
                var helper = new WackyTown.Driving.TrackDriver(car, rider, 1, 0, () => .5);
                helper.PlanForSuspension();
                double steer = 0, maxD = 0;
                bool left = false, right = false, gas = false, brake = false;
                int ticks = 0, railHits = 0;
                while (ticks < 60 * 100 && rider.S < path.Finish && !rider.Respawned)
                {
                    if (ticks % 4 == 0)
                    {
                        if (!rider.Grounded)
                        {
                            double airSteer = WackyTown.Driving.Mathx.Clamp(-rider.Alpha * 2, -1, 1);
                            left = airSteer > 0.18;
                            right = airSteer < -0.18;
                            gas = true;
                            brake = false;
                        }
                        else
                        {
                            helper.Update(1.0 / 60);
                            double wantSteer = car.Steer;
                            left = wantSteer > 0.18;
                            right = wantSteer < -0.18;
                            gas = car.Throttle > 0.35;
                            brake = car.Brake > 0.15;
                        }
                    }
                    steer = WackyTown.Driving.TrackRider.Steering(steer, left, right, 0, 1.0 / 60);
                    car.Steer = -steer;
                    car.Throttle = gas ? 1 : 0;
                    car.Brake = brake ? 1 : 0;
                    car.Handbrake = false;
                    ++ticks;
                    car.Step(1.0 / 60);
                    maxD = Math.Max(maxD, Math.Abs(rider.D));
                    foreach (var e in car.Events)
                        if (e.T == "hit" && e.Kind == "rail") railHits++;
                    car.Events.Clear();
                }
                double time = ticks / 60.0;
                string msg = $"[Keyboard] {id} {model} {time:F2}s (clock={clock:F1}s margin={clock - time:F2}s) rails={railHits} maxD={maxD:F2}m finish={rider.S >= path.Finish} reset={rider.Respawned}";
                Debug.Log(msg);
                Assert.True(!rider.Respawned && rider.S >= path.Finish && time < clock, msg);
            }
        }

        [TestCase(OutrageousTracks.PlanetHop, 3, 4, 5)]
        [TestCase(OutrageousTracks.TidalTwist, 3, 2, 1)]
        public void OutrageousTracksStayInParkClearAndDecorated(string id, int loops, int gaps, int minFootprints)
        {
            var file = TrackLibrary.LoadTracks();
            var def = Array.Find(file.tracks, t => t.id == id);
            Assert.IsNotNull(def, id);
            var path = TrackBuilder.Build(def);
            Assert.GreaterOrEqual(path.Checkpoints.Count, 4, id);
            Assert.AreEqual(gaps, path.Gaps.Count, id);
            Assert.AreEqual(loops, Array.FindAll(def.pieces, p => p.t == "L").Length, id);

            double minX = 1e9, maxX = -1e9, minY = 1e9, maxY = -1e9, minZ = 1e9, maxZ = -1e9;
            for (int k = 0; k < path.Count; k++)
            {
                double x = path.P[3 * k], y = path.P[3 * k + 1], z = path.P[3 * k + 2];
                minX = Math.Min(minX, x); maxX = Math.Max(maxX, x);
                minY = Math.Min(minY, y); maxY = Math.Max(maxY, y);
                minZ = Math.Min(minZ, z); maxZ = Math.Max(maxZ, z);
                Assert.Greater(y, 8, $"{id} dipped too low at s={k}: y={y:F1}");
                Assert.Less(Math.Abs(x - file.park.x), 1420, $"{id} left park X bounds at s={k}: x={x:F1}");
                Assert.Less(Math.Abs(z - file.park.z), 1420, $"{id} left park Z bounds at s={k}: z={z:F1}");
            }
            for (int a = 0; a < path.Count; a += 4)
            {
                if ((path.Flags[a] & TrackFlags.Surf) == 0) continue;
                for (int b = a + 90; b < path.Count; b += 4)
                {
                    if ((path.Flags[b] & TrackFlags.Surf) == 0) continue;
                    double dx = path.P[3 * a] - path.P[3 * b];
                    double dz = path.P[3 * a + 2] - path.P[3 * b + 2];
                    double horiz = path.Hw[a] + path.Hw[b] + 2.0;
                    if (dx * dx + dz * dz < horiz * horiz)
                    {
                        double dy = Math.Abs(path.P[3 * a + 1] - path.P[3 * b + 1]);
                        Assert.Greater(dy, 12.0, $"{id} decks too close at s={a} and s={b}: dy={dy:F1}m");
                    }
                }
            }
            var landmarks = StuntLandmarks.Build(path, def, StuntPalette.For(id));
            Debug.Log($"[Outrageous] {id} len={path.Finish:F0}m X=[{minX:F0},{maxX:F0}] Y=[{minY:F1},{maxY:F1}] Z=[{minZ:F0},{maxZ:F0}] verts={landmarks.Builder.VCount} footprints={landmarks.Footprints.Count}");
            Assert.Greater(landmarks.Builder.VCount, 10000, id);
            Assert.GreaterOrEqual(landmarks.Footprints.Count, minFootprints, id);
        }

        [TestCase(TechnicalTracks.NeedleThread, 1, 4, 3)]
        [TestCase(TechnicalTracks.Clockwork, 2, 4, 3)]
        public void TechnicalTracksStayInParkClearAndDecorated(string id, int loops, int gaps, int minFootprints)
        {
            var file = TrackLibrary.LoadTracks();
            var def = Array.Find(file.tracks, t => t.id == id);
            Assert.IsNotNull(def, id);
            var path = TrackBuilder.Build(def);
            Assert.GreaterOrEqual(path.Checkpoints.Count, 3, id);
            Assert.AreEqual(gaps, path.Gaps.Count, id);
            Assert.AreEqual(loops, Array.FindAll(def.pieces, p => p.t == "L").Length, id);

            double minX = 1e9, maxX = -1e9, minY = 1e9, maxY = -1e9, minZ = 1e9, maxZ = -1e9;
            for (int k = 0; k < path.Count; k++)
            {
                double x = path.P[3 * k], y = path.P[3 * k + 1], z = path.P[3 * k + 2];
                minX = Math.Min(minX, x); maxX = Math.Max(maxX, x);
                minY = Math.Min(minY, y); maxY = Math.Max(maxY, y);
                minZ = Math.Min(minZ, z); maxZ = Math.Max(maxZ, z);
                Assert.Greater(y, 8, $"{id} dipped too low at s={k}: y={y:F1}");
                Assert.Less(Math.Abs(x - file.park.x), 1420, $"{id} left park X bounds at s={k}: x={x:F1}");
                Assert.Less(Math.Abs(z - file.park.z), 1420, $"{id} left park Z bounds at s={k}: z={z:F1}");
            }
            for (int a = 0; a < path.Count; a += 4)
            {
                if ((path.Flags[a] & TrackFlags.Surf) == 0) continue;
                for (int b = a + 90; b < path.Count; b += 4)
                {
                    if ((path.Flags[b] & TrackFlags.Surf) == 0) continue;
                    double dx = path.P[3 * a] - path.P[3 * b];
                    double dz = path.P[3 * a + 2] - path.P[3 * b + 2];
                    double horiz = path.Hw[a] + path.Hw[b] + 2.0;
                    if (dx * dx + dz * dz < horiz * horiz)
                    {
                        double dy = Math.Abs(path.P[3 * a + 1] - path.P[3 * b + 1]);
                        Assert.Greater(dy, 12.0, $"{id} decks too close at s={a} and s={b}: dy={dy:F1}m");
                    }
                }
            }
            var landmarks = StuntLandmarks.Build(path, def, StuntPalette.For(id));
            Assert.Greater(landmarks.Builder.VCount, 8000, id);
            Assert.GreaterOrEqual(landmarks.Footprints.Count, minFootprints, id);

            double minOverDeckY = double.PositiveInfinity;
            int deckHits = 0;
            var pos = landmarks.Builder.Pos;
            for (int v = 0; v < landmarks.Builder.VCount; v++)
            {
                double vx = pos[v * 3], vy = pos[v * 3 + 1], vz = pos[v * 3 + 2];
                for (int k = 0; k < path.Count; k += 2)
                {
                    if ((path.Flags[k] & TrackFlags.Surf) == 0) continue;
                    double dx = vx - path.P[3 * k];
                    double dz = vz - path.P[3 * k + 2];
                    double r = path.Hw[k] - 0.5;
                    if (dx * dx + dz * dz < r * r)
                    {
                        double h = vy - path.P[3 * k + 1];
                        if (h >= 0.2)
                        {
                            minOverDeckY = Math.Min(minOverDeckY, h);
                            if (h < 4.5) deckHits++;
                        }
                    }
                }
            }
            Debug.Log($"[TechnicalAudit] {id} len={path.Finish:F0}m X=[{minX:F0},{maxX:F0}] Y=[{minY:F1},{maxY:F1}] Z=[{minZ:F0},{maxZ:F0}] verts={landmarks.Builder.VCount} footprints={landmarks.Footprints.Count} minOverDeckY={minOverDeckY:F2}m deckHits={deckHits}");
            Assert.AreEqual(0, deckHits, $"{id} has landmark geometry inside road corridor");
        }

        [TestCase(TechnicalTracks.NeedleThread)]
        [TestCase(TechnicalTracks.Clockwork)]
        [TestCase(TrackmaniaTracks.DesertSpaghetti)]
        [TestCase(TrackmaniaTracks.CanyonSwitchback)]
        [TestCase(TrackmaniaTracks.TwinTowers)]
        public void HoldThrottleFailsOnTechnicalTracks(string id)
        {
            var path = TrackBuilder.Build(Array.Find(TrackLibrary.LoadTracks().tracks, t => t.id == id));
            foreach (string model in new[] { "jumper", "zippy" })
            {
                var car = new WackyTown.Driving.Car(model, null, 2, () => .5);
                var rider = new WackyTown.Driving.TrackRider(car, path, TrackBuilder.DefaultGravity) { DriftControls = true };
                rider.Place(30, 0, 0);
                var driver = new WackyTown.Driving.TrackDriver(car, rider, 1, 0, () => .5);
                driver.PlanForSuspension();
                int ticks = 0;
                while (ticks < 60 * 60 && rider.S < path.Finish && !rider.Respawned && !rider.Off)
                {
                    ++ticks;
                    driver.Update(1.0 / 60);
                    car.Throttle = 1;
                    car.Brake = 0;
                    car.Handbrake = false;
                    car.Step(1.0 / 60);
                }
                string msg = $"[HoldW] {id} {model} finish={rider.S >= path.Finish} off={rider.Off} fell={rider.Fell} reset={rider.Respawned} atS={rider.S:F1}/{path.Finish:F1}";
                Debug.Log(msg);
                Assert.True(rider.Respawned || rider.Off || rider.S < path.Finish, msg);
            }
        }

        [TestCase(TrackmaniaTracks.DesertSpaghetti, 2, 3, 1)]
        [TestCase(TrackmaniaTracks.CanyonSwitchback, 2, 4, 2)]
        [TestCase(TrackmaniaTracks.TwinTowers, 1, 2, 2)]
        public void TrackmaniaTracksStayCompactClearAndDecorated(string id, int loops, int gaps, int minFootprints)
        {
            TrackData def = Array.Find(TrackLibrary.LoadTracks().tracks, t => t.id == id);
            Assert.IsNotNull(def);
            TrackPath path = TrackBuilder.Build(def);
            int actualLoops = 0;
            double maxClearanceViolation = 0;
            for (int i = 0; i < path.Count; i++)
            {
                if ((path.Flags[i] & TrackFlags.Loop) != 0 && (i == 0 || (path.Flags[i - 1] & TrackFlags.Loop) == 0)) actualLoops++;
                Assert.Less(Math.Abs(path.P[i * 3]), 1420, id + " x bound");
                Assert.Less(Math.Abs(path.P[i * 3 + 2] - 12000), 1420, id + " z bound");
                Assert.Greater(path.P[i * 3 + 1], 4.0, id + " above floor");
            }
            for (int a = 0; a < path.Count; a += 4)
            {
                if ((path.Flags[a] & TrackFlags.Surf) == 0 || (path.Flags[a] & TrackFlags.Loop) != 0) continue;
                for (int b = a + 90; b < path.Count; b += 4)
                {
                    if ((path.Flags[b] & TrackFlags.Surf) == 0 || (path.Flags[b] & TrackFlags.Loop) != 0) continue;
                    double dx = path.P[a * 3] - path.P[b * 3], dz = path.P[a * 3 + 2] - path.P[b * 3 + 2];
                    double deckClear = path.Hw[a] + path.Hw[b] + 4.0;
                    if (dx * dx + dz * dz < deckClear * deckClear)
                    {
                        double dy = Math.Abs(path.P[a * 3 + 1] - path.P[b * 3 + 1]);
                        if (dy <= 12.0) maxClearanceViolation = Math.Max(maxClearanceViolation, 12.0 - dy + 0.01);
                        Assert.Greater(dy, 12.0, $"{id} deck overlap at s={a} & s={b}: dy={dy:F2}");
                    }
                }
            }
            StuntLandmarks landmarks = StuntLandmarks.Build(path, def, StuntPalette.For(id));
            int deckHits = 0;
            for (int i = 0; i < path.Count; i += 2)
            {
                if ((path.Flags[i] & TrackFlags.Gap) != 0) continue;
                foreach (double[] fp in landmarks.Footprints)
                {
                    double dx = path.P[i * 3] - fp[0], dz = path.P[i * 3 + 2] - fp[1];
                    if (Math.Sqrt(dx * dx + dz * dz) < fp[2] + path.Hw[i] - 2.0) deckHits++;
                }
            }
            Assert.AreEqual(loops, actualLoops, id + " loop count");
            Assert.AreEqual(gaps, path.Gaps.Count, id + " gap count");
            Assert.GreaterOrEqual(landmarks.Footprints.Count, minFootprints, id + " landmark footprints");
            Assert.AreEqual(0, deckHits, id + " landmark footprint overlaps road");
            Assert.Greater(landmarks.Builder.VCount, 1000, id + " landmark mesh vertices");
        }

        [Test]
        public void RibbonRushIsPlayableAlongsideEveryImportedTrack()
        {
            var all=TrackLibrary.LoadTracks().tracks;
            Assert.AreEqual(30,all.Length);
            Assert.AreEqual(1,Array.FindAll(all,t=>t.id==RibbonRush.Id).Length);
            var road=TrackBuilder.Build(Array.Find(all,t=>t.id==RibbonRush.Id));
            Assert.AreEqual(3,road.Checkpoints.Count);
            Assert.AreEqual(1,road.Gaps.Count);
            Assert.Greater(road.Finish,1300);
            for(int k=0;k<road.Count;k++) Assert.Greater(road.P[3*k+1],6);
            Assert.Greater(StuntLandmarks.Build(road,RibbonRush.Create(),StuntPalette.For(RibbonRush.Id)).Builder.VCount,1000);
        }

        [Test]
        public void EveryImportedTrackMatchesTheThreeJsReference()
        {
            TrackFile file = TrackLibrary.ImportedTracks();
            ReferenceFile reference = JsonUtility.FromJson<ReferenceFile>(
                TrackLibrary.ReadStreamingAsset(TrackLibrary.ReferenceFilePath));
            Assert.AreEqual(reference.tracks.Length, file.tracks.Length, "track count");

            foreach (ReferenceTrack expected in reference.tracks)
            {
                string id = expected.id;
                TrackData data = Array.Find(file.tracks, t => t.id == id);
                Assert.IsNotNull(data, id + " is in stunt_tracks.json");
                TrackPath path = TrackBuilder.Build(data, reference.gravity);

                Assert.AreEqual(expected.samples, path.Count, id + ": samples");
                Assert.AreEqual(expected.length, path.Length, PosTolerance, id + ": length");
                Assert.AreEqual(expected.finish, path.Finish, PosTolerance, id + ": finish");

                Assert.AreEqual(expected.checkpoints.Length, path.Checkpoints.Count, id + ": checkpoint count");
                for (int i = 0; i < expected.checkpoints.Length; i++)
                    Assert.AreEqual(expected.checkpoints[i], path.Checkpoints[i], PosTolerance, id + ": checkpoint " + i);

                Assert.AreEqual(expected.gaps.Length, path.Gaps.Count, id + ": gap count");
                for (int i = 0; i < expected.gaps.Length; i++)
                {
                    Assert.AreEqual(expected.gaps[i].s, path.Gaps[i].S, PosTolerance, id + ": gap " + i + " start");
                    Assert.AreEqual(expected.gaps[i].len, path.Gaps[i].Len, PosTolerance, id + ": gap " + i + " length");
                    Assert.AreEqual(expected.gaps[i].v, path.Gaps[i].V, PosTolerance, id + ": gap " + i + " speed");
                }

                int last = path.Count - 1;
                AssertPoint(expected.first.x, expected.first.y, expected.first.z,
                    path.P[0], path.P[1], path.P[2], PosTolerance, id + ": first sample");
                AssertPoint(expected.last.x, expected.last.y, expected.last.z,
                    path.P[last * 3], path.P[last * 3 + 1], path.P[last * 3 + 2], PosTolerance, id + ": last sample");

                double maxHw = 0;
                for (int i = 0; i < path.Count; i++) maxHw = Math.Max(maxHw, path.Hw[i]);
                Assert.AreEqual(expected.maxHw, maxHw, VecTolerance, id + ": widest half width");

                foreach (ReferenceProbe probe in expected.probes)
                {
                    FrameInfo o = TrackBuilder.FrameAt(path, probe.s);
                    string where = id + " at " + probe.s.ToString("F0") + " m";
                    AssertPoint(probe.x, probe.y, probe.z, o.X, o.Y, o.Z, PosTolerance, where + ": position");
                    AssertPoint(probe.Tx, probe.Ty, probe.Tz, o.Tx, o.Ty, o.Tz, VecTolerance, where + ": along");
                    AssertPoint(probe.Nx, probe.Ny, probe.Nz, o.Nx, o.Ny, o.Nz, VecTolerance, where + ": up");
                    AssertPoint(probe.Bx, probe.By, probe.Bz, o.Bx, o.By, o.Bz, VecTolerance, where + ": left");
                    Assert.AreEqual(probe.hw, o.Hw, VecTolerance, where + ": half width");
                    Assert.AreEqual(probe.kn, o.Kn, VecTolerance, where + ": curvature up");
                    Assert.AreEqual(probe.kg, o.Kg, VecTolerance, where + ": curvature left");
                    Assert.AreEqual(probe.fl, o.Fl, where + ": flags");
                }
            }
        }

        static void AssertPoint(double ex, double ey, double ez, double ax, double ay, double az,
            double tolerance, string what)
        {
            Assert.AreEqual(ex, ax, tolerance, what + " x");
            Assert.AreEqual(ey, ay, tolerance, what + " y");
            Assert.AreEqual(ez, az, tolerance, what + " z");
        }
    }
}
