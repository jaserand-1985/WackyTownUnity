using System;
using WackyTown.Plush;
using static WackyTown.Plush.PlushMath;

namespace WackyTown.Tracks
{
    // Technical speed-control Tier 4 Stunt Park courses:
    //  - Needle Thread (needlethread): blind crest brake drops, unrailed tight corners, double calibrated stepping-stone jump,
    //    boost canyon leap, loop, and razor-thin unrailed finish beam.
    //  - Clockwork Gauntlet (clockwork): triple exact-speed stepping-stone chain, hard-brake unrailed downhill hairpin,
    //    twin boost loops, sky leap, and alpine gear spires.
    public static class TechnicalTracks
    {
        public const string NeedleThread = "needlethread";
        public const string Clockwork = "clockwork";

        static PieceData Run(float len, float pitch = 0, bool pad = false, float width = 7.5f, bool rails = true) =>
            new PieceData { len = len, hasPitch = true, pitch = pitch, pad = pad, hasHw = true, hw = width, hasRails = true, rails = rails };

        static PieceData Bank(float degrees, float radius, float tilt, float pitch = 0, float width = 7.5f, bool rails = true) =>
            new PieceData { t = "T", ang = degrees, r = radius, bank = tilt, hasPitch = true, pitch = pitch, hasHw = true, hw = width, hasRails = true, rails = rails };

        static PieceData Gap(float len, float v, float width = 8.5f) =>
            new PieceData { t = "G", len = len, v = v, hasHw = true, hw = width };

        static PieceData Loop(float radius, float shift) =>
            new PieceData { t = "L", r = radius, shift = shift };

        static PieceData Gate() => new PieceData { t = "CP" };
        static PieceData Finish() => new PieceData { t = "FIN" };

        // 26 · Needle Thread: blind crest drop into unrailed corner, double slow-speed islands, high-speed boost leap, and narrow finish beam.
        public static TrackData BuildNeedleThread() => new TrackData
        {
            id = NeedleThread,
            name = "Needle Thread",
            theme = "canyon",
            at = new float[] { -840, 76, 11320 },
            yaw = 14,
            hw = 7.5f,
            rails = true,
            pieces = new[]
            {
                // Sector 1: Blind climb -> sharp convex crest drop -> unrailed right curve (Hold-W launches off open turn)
                Run(86, 0, true, 7.6f, true),
                Run(46, 15, false, 6.8f, true),
                Run(22, -13, false, 6.4f, false),
                Bank(110, 56, 12, -2, 6.6f, false),
                Run(54, 0, false, 7.2f, true),
                Gate(),
                // Sector 2: Double calibrated-speed stepping stones (requires ~56 mph; Hold-W overshoots)
                Run(58, 0, false, 6.8f, false),
                Run(28, 7, false, 6.4f, false),
                Gap(18, 27, 8.2f),
                Run(44, 4, false, 6.4f, false),
                Run(26, 7, false, 6.4f, false),
                Gap(18, 27, 8.2f),
                Run(68, 0, false, 7.6f, true),
                Gate(),
                // Sector 3: High-speed boost sweep -> 95+ mph canyon chasm leap -> loop
                Bank(-126, 86, 36, -4, 8.0f, true),
                Run(118, -2, true, 8.0f, true),
                Run(36, 8, false, 8.0f, true),
                Gap(34, 44, 9.5f),
                Run(128, 0, false, 9.0f, true),
                Loop(17, 22),
                Run(82, 0, false, 7.4f, true),
                Gate(),
                // Sector 4: Braking drop -> unrailed right bend -> narrow 5.0 m unrailed beam -> final controlled hop
                Run(48, -10, false, 6.6f, false),
                Bank(108, 60, 16, 0, 6.4f, false),
                Run(68, 0, false, 5.0f, false),
                Run(30, 7, false, 6.6f, false),
                Gap(16, 30, 8.2f),
                Run(84, 0, false, 8.6f, true),
                Finish(),
                Run(165, 0, false, 8.6f, true)
            }
        };

        // 27 · Clockwork Gauntlet: triple controlled stepping-stone chain, hard-brake unrailed hairpin, twin boost loops, sky leap, and blind chicane.
        public static TrackData BuildClockworkGauntlet() => new TrackData
        {
            id = Clockwork,
            name = "Clockwork Gauntlet",
            theme = "snow",
            at = new float[] { 720, 74, 12780 },
            yaw = -155,
            hw = 7.5f,
            rails = true,
            pieces = new[]
            {
                // Sector 1: Triple exact-speed stepping-stone chain (~62 mph window)
                Run(88, 0, false, 7.5f, true),
                Run(28, 8, false, 6.2f, false),
                Gap(22, 30, 8.2f),
                Run(36, 7, false, 6.2f, false),
                Gap(22, 30, 8.2f),
                Run(36, 7, false, 6.2f, false),
                Gap(22, 30, 8.2f),
                Run(74, 0, false, 7.2f, true),
                Gate(),
                // Sector 2: Hard-brake downhill unrailed hairpin (Hold-W sails straight off)
                Run(54, -10, false, 6.6f, false),
                Bank(-144, 56, 14, 0, 6.6f, false),
                Run(74, 0, false, 7.2f, true),
                Gate(),
                // Sector 3: Twin boost loops -> high-speed sky leap
                Run(122, 0, true, 8.0f, true),
                Loop(16, 20),
                Run(82, 0, true, 8.0f, true),
                Loop(16, -21),
                Run(64, 0, true, 8.0f, true),
                Run(38, 8, false, 8.0f, true),
                Gap(34, 43, 9.5f),
                Run(130, 0, false, 9.0f, true),
                Gate(),
                // Sector 4: Sweeping chicane -> crest drop -> narrow 5.8 m unrailed sprint
                Bank(106, 72, 24, 0, 7.5f, true),
                Run(44, 8, false, 6.8f, false),
                Run(44, -4, false, 6.6f, false),
                Run(76, 0, false, 5.8f, false),
                Run(62, 0, false, 8.2f, true),
                Finish(),
                Run(165, 0, false, 8.2f, true)
            }
        };

        public static void Decorate(StuntLandmarks landmarks, TrackPath path, string id)
        {
            bool clockwork = id == Clockwork;
            var b = landmarks.Builder;
            var amberGlow = PlushStyle.Make("#ffb703", FabKind.Satin, PatKind.Lamp, new[] { .45, 1.5, 0, 0 }, SeamKind.Stitched);
            var redGlow = PlushStyle.Make("#ff4238", FabKind.Satin, PatKind.Lamp, new[] { .48, 1.6, 0, 0 }, SeamKind.Stitched);
            var cyanGlow = PlushStyle.Make("#35f2e6", FabKind.Satin, PatKind.Lamp, new[] { .45, 1.5, 0, 0 }, SeamKind.Stitched);
            var gold = PlushStyle.Make("#ffd166", FabKind.Satin, PatKind.Stripes, new[] { .25, .95, .75, .35 }, SeamKind.Stitched);
            var slate = PlushStyle.Make(clockwork ? "#334e68" : "#6c2e28", FabKind.Cord, seam: SeamKind.Stitched);
            var cream = PlushStyle.Make("#fff3da", FabKind.Felt, seam: SeamKind.Stitched);

            bool ClearOfRoad(double x, double y, double z, double pad)
            {
                for (int i = 0; i < path.Count; i += 2)
                {
                    if ((path.Flags[i] & TrackFlags.Surf) == 0) continue;
                    double dx = path.P[3 * i] - x, dy = path.P[3 * i + 1] - y, dz = path.P[3 * i + 2] - z;
                    double r = path.Hw[i] + pad;
                    if (dx * dx + dz * dz < r * r && Math.Abs(dy) < pad + 6.5) return false;
                }
                return true;
            }

            double[] AtFrame(int idx, double u, double y, double pitch = 0, double roll = 0)
            {
                int i = Math.Max(0, Math.Min(path.Count - 1, idx));
                return TRS(path.P[3 * i] + path.B[3 * i] * u + path.N[3 * i] * y,
                    path.P[3 * i + 1] + path.B[3 * i + 1] * u + path.N[3 * i + 1] * y,
                    path.P[3 * i + 2] + path.B[3 * i + 2] * u + path.N[3 * i + 2] * y,
                    path.Yaw[i], pitch, roll);
            }

            void GateArch(int idx, PlushStyle postStyle, PlushStyle barStyle)
            {
                int i = Math.Max(0, Math.Min(path.Count - 1, idx));
                double span = path.Hw[i] + 2.4;
                foreach (int side in new[] { -1, 1 })
                {
                    b.Box(new BoxOpts { W = 1.6, H = 9.5, D = 1.6, R = .32, Seg = 6, Style = postStyle, Bottom = true, M = AtFrame(i, side * span, 4.4) });
                    b.Sphere(new SphereOpts { R = 1.15, W = 10, H = 8, Style = barStyle, M = AtFrame(i, side * span, 9.6) });
                }
                b.Box(new BoxOpts { W = span * 2 + 1.8, H = 1.5, D = 1.6, R = .3, Seg = 8, Style = barStyle, Bottom = true, M = AtFrame(i, 0, 8.8) });
            }

            // Color-coded speed portals at every jump: amber/red = brake/control speed, cyan/gold = full throttle boost
            foreach (var gp in path.Gaps)
            {
                bool slow = gp.V < 34.0;
                PlushStyle post = slow ? amberGlow : cyanGlow;
                PlushStyle bar = slow ? redGlow : gold;
                int takeoff = Math.Max(4, (int)gp.S - 2);
                int landing = Math.Min(path.Count - 4, (int)(gp.S + gp.Len) + 2);
                GateArch(takeoff, post, bar);
                GateArch(landing, post, cream);
                if (slow)
                {
                    for (int k = 1; k <= 3; k++)
                    {
                        int p = Math.Max(2, takeoff - k * 10);
                        double u = path.Hw[p] + 1.8;
                        foreach (int side in new[] { -1, 1 })
                        {
                            b.Cyl(new CylOpts
                            {
                                R = .68, H = 3.2, N = 12, RR = .2, Seg = 3,
                                Style = k % 2 == 1 ? redGlow : amberGlow, CapBottom = cream,
                                M = AtFrame(p, side * u, 1.6)
                            });
                        }
                    }
                }
            }

            // Caution arches on steep convex crest drops
            for (int i = 10; i < path.Count - 10; i += 28)
            {
                if ((path.Flags[i] & TrackFlags.Surf) != 0 && path.Kn[i] < -0.015)
                {
                    GateArch(Math.Max(4, i - 16), slate, redGlow);
                    i += 45;
                }
            }

            // Signature architectural landmarks beside the roadbed
            int[] anchors = clockwork ? new[] { 120, 290, 520, 790, 1020 } : new[] { 140, 340, 590, 820, 1040 };
            for (int a = 0; a < anchors.Length; a++)
            {
                int i = Math.Min(path.Count - 10, anchors[a]);
                int side = a % 2 == 0 ? 1 : -1;
                double offset = side * (path.Hw[i] + 32);
                double px = path.P[3 * i] + path.B[3 * i] * offset;
                double pz = path.P[3 * i + 2] + path.B[3 * i + 2] * offset;
                double topY = path.P[3 * i + 1] + 22;
                if (!ClearOfRoad(px, topY * 0.5, pz, 11.5)) continue;

                landmarks.Footprints.Add(new[] { px, pz, 13.5 });
                if (clockwork)
                {
                    // Giant stitched clockwork cogwheel tower
                    b.Cyl(new CylOpts { R = 4.2, H = topY, N = 16, RR = .6, Seg = 6, Style = slate, CapBottom = slate, M = TRS(px, topY * .5, pz) });
                    b.Cyl(new CylOpts { R = 13.5, H = 2.6, N = 20, RR = .6, Seg = 4, Style = gold, CapBottom = gold, M = TRS(px, topY - 4, pz, 0, Math.PI * .5, 0) });
                    for (int tooth = 0; tooth < 10; tooth++)
                    {
                        double ang = tooth * Math.PI * .2;
                        double tx = px + 14.2 * Math.Sin(ang), ty = topY - 4 + 14.2 * Math.Cos(ang);
                        if (!ClearOfRoad(tx, ty, pz, 4)) continue;
                        b.Box(new BoxOpts { W = 3.2, H = 3.2, D = 2.8, R = .4, Seg = 4, Style = cyanGlow, Bottom = true, M = TRS(tx, ty, pz, 0, 0, -ang) });
                    }
                    b.Sphere(new SphereOpts { R = 5.4, W = 16, H = 12, Style = amberGlow, M = TRS(px, topY + 5, pz) });
                }
                else
                {
                    // Giant canyon needle-eye spire
                    b.Cyl(new CylOpts { R = 5.2, H = topY - 12, N = 18, RR = .7, Seg = 6, Style = slate, CapBottom = slate, M = TRS(px, (topY - 12) * .5, pz) });
                    for (int seg = 0; seg < 16; seg++)
                    {
                        double ang = 2 * Math.PI * seg / 16;
                        double sx = px + 10.5 * Math.Sin(ang), sy = topY + 6 + 13.5 * Math.Cos(ang);
                        if (!ClearOfRoad(sx, sy, pz, 4)) continue;
                        b.Box(new BoxOpts { W = 4.5, H = 1.9, D = 2.4, R = .35, Seg = 4, Style = seg % 2 == 0 ? gold : amberGlow, Bottom = true, M = TRS(sx, sy, pz, 0, 0, -ang) });
                    }
                }
            }
        }
    }
}
