using System;
using WackyTown.Plush;
using static WackyTown.Plush.PlushMath;

namespace WackyTown.Tracks
{
    public static class TrackmaniaTracks
    {
        public const string DesertSpaghetti = "desertcoil";
        public const string CanyonSwitchback = "canyonswitch";

        static PieceData Run(float len, float pitch = 0, bool pad = false, float width = 8f, bool? rails = null)
        {
            var p = new PieceData { len = len, hasPitch = true, pitch = pitch, pad = pad, hasHw = true, hw = width };
            if (rails.HasValue) { p.hasRails = true; p.rails = rails.Value; }
            return p;
        }

        static PieceData Bank(float degrees, float radius, float tilt, float pitch = 0, bool? rails = null, float? width = null)
        {
            var p = new PieceData { t = "T", ang = degrees, r = radius, bank = tilt, hasPitch = true, pitch = pitch };
            if (rails.HasValue) { p.hasRails = true; p.rails = rails.Value; }
            if (width.HasValue) { p.hasHw = true; p.hw = width.Value; }
            return p;
        }

        static PieceData Gap(float len, float v) => new PieceData { t = "G", len = len, v = v, hasHw = true, hw = 10 };
        static PieceData Loop(float radius, float shift) => new PieceData { t = "L", r = radius, shift = shift };
        static PieceData Gate() => new PieceData { t = "CP" };
        static PieceData Finish() => new PieceData { t = "FIN" };

        // Track 28: Classic TM Desert stacked spaghetti - 540-degree climbing tower around a mesa,
        // unrailed high hairpin, steep plunge into a 19 m loop, calibrated slow jumps, unrailed switchbacks and final boost loop.
        public static TrackData BuildDesertSpaghetti() => new TrackData
        {
            id = DesertSpaghetti,
            name = "Desert Spaghetti",
            theme = "canyon",
            at = new[] { -140f, 38f, 11340f },
            yaw = 0.0f,
            hw = 7.8f,
            rails = true,
            pieces = new[]
            {
                Run(90, 0, false, 7.8f),
                Bank(-42, 92, 12, 0),
                Run(64, 4, false, 8.0f),
                Bank(540, 58, 22, 6.5f),
                Run(60, 0, true, 7.4f),
                Bank(-180, 50, 4, 0, false, 6.5f),
                Run(50, 0, false, 7.6f),
                Gate(),
                Run(106, -18, false, 8.0f),
                Run(38, -8, false, 8.0f),
                Run(84, 0, true, 8.2f),
                Loop(19, 22),
                Run(66, 0, false, 8.0f),
                Gate(),
                Run(56, 0, false, 8.2f),
                Run(26, 6, false, 8.4f),
                Gap(18, 25),
                Run(46, 0, false, 8.8f),
                Run(24, 6, false, 8.4f),
                Gap(20, 26),
                Run(52, 0, false, 8.6f),
                Gate(),
                Run(48, -10, false, 7.6f),
                Bank(145, 52, 8, -4, false, 6.5f),
                Run(54, -6, false, 7.4f),
                Bank(-145, 54, 8, -4, false, 6.5f),
                Run(54, 0, false, 7.6f),
                Gate(),
                Run(102, 0, true, 8.2f),
                Run(32, 8, false, 8.4f),
                Gap(30, 41),
                Run(94, 0, false, 9.4f),
                Loop(16, -21),
                Run(64, 0, false, 6.2f, false),
                Finish(),
                Run(120, 0, false, 7.8f)
            }
        };

        // Track 29: TM2 Canyon switchback gauntlet - viaduct plunge into an unrailed 180 hairpin,
        // triple exact-speed platform jumps, 68-degree canyon wall-ride, twin loops, boost chasm leap and narrow chicane.
        public static TrackData BuildCanyonSwitchback() => new TrackData
        {
            id = CanyonSwitchback,
            name = "Canyon Switchback",
            theme = "canyon",
            at = new[] { 180f, 98f, 11460f },
            yaw = -0.35f,
            hw = 8.0f,
            rails = true,
            pieces = new[]
            {
                Run(114, 0, true, 8.2f),
                Run(28, -14, false, 7.8f),
                Run(84, -14, false, 7.8f),
                Run(36, -4, false, 7.6f),
                Bank(180, 50, 4, 0, false, 6.5f),
                Run(56, 0, false, 7.8f),
                Gate(),
                Run(54, 0, false, 8.2f),
                Run(26, 6, false, 8.4f),
                Gap(18, 25),
                Run(46, 0, false, 8.8f),
                Run(24, 6, false, 8.4f),
                Gap(20, 27),
                Run(48, 0, false, 8.8f),
                Run(24, 7, false, 8.6f),
                Gap(22, 29),
                Run(64, 0, false, 9.2f),
                Gate(),
                Run(92, 0, true, 8.2f),
                Bank(-128, 72, 68, -4),
                Run(88, 0, true, 8.4f),
                Loop(16, 21),
                Run(68, 0, true, 8.4f),
                Loop(15, -21),
                Run(58, -10, false, 8.0f),
                Gate(),
                Run(104, 0, true, 8.2f),
                Run(34, 8, false, 8.6f),
                Gap(32, 42),
                Run(112, 0, false, 9.4f),
                Gate(),
                Bank(56, 64, 6, 0, false, 5.8f),
                Run(36, 0, false, 5.6f, false),
                Bank(-56, 64, 6, 0, false, 5.8f),
                Run(60, 0, false, 5.6f, false),
                Finish(),
                Run(120, 0, false, 8.0f)
            }
        };

        public static void Decorate(StuntLandmarks landmarks, TrackPath tr, string id)
        {
            var b = landmarks.Builder;
            bool desert = id == DesertSpaghetti;

            var sandstone = PlushStyle.Make(desert ? "#b8643a" : "#9c5338", FabKind.Cord, seam: SeamKind.Stitched);
            var terracotta = PlushStyle.Make(desert ? "#d98245" : "#c76e42", FabKind.Felt, seam: SeamKind.Stitched);
            var strata = PlushStyle.Make(desert ? "#844329" : "#643c32", FabKind.Knit, seam: SeamKind.Stitched);
            var desertMoss = PlushStyle.Make("#5d8a56", FabKind.Felt, seam: SeamKind.Stitched);
            var portalWarm = PlushStyle.Make(desert ? "#ffbe3b" : "#3cf0e0", FabKind.Satin, PatKind.Lamp, new[] { .35, 1.4, 0, 0 }, SeamKind.Stitched);
            var portalAlert = PlushStyle.Make(desert ? "#e64a2e" : "#ff9b26", FabKind.Cord, PatKind.Lamp, new[] { .3, 1.2, 0, 0 }, SeamKind.Stitched);
            var canyonSteel = PlushStyle.Make("#475162", FabKind.Vinyl, seam: SeamKind.Stitched);

            bool ClearOfRoad(double x, double y, double z, double r, int ignoreSample = -1)
            {
                for (int i = 0; i < tr.Count; i += 2)
                {
                    if ((tr.Flags[i] & TrackFlags.Gap) != 0) continue;
                    if (ignoreSample >= 0 && Math.Abs(i - ignoreSample) <= 22) continue;
                    double dy = Math.Abs(tr.P[i * 3 + 1] - y);
                    if (dy >= 6.5) continue;
                    double dx = tr.P[i * 3] - x, dz = tr.P[i * 3 + 2] - z;
                    if (Math.Sqrt(dx * dx + dz * dz) < tr.Hw[i] + 5.5 + r) return false;
                }
                return true;
            }

            bool ClearSpan(double x, double y0, double y1, double z, double r, int ignoreSample = -1)
            {
                int steps = Math.Max(2, (int)Math.Ceiling((y1 - y0) / 4.5));
                for (int s = 0; s <= steps; s++)
                {
                    double y = y0 + (y1 - y0) * s / steps;
                    if (!ClearOfRoad(x, y, z, r, ignoreSample)) return false;
                }
                return true;
            }

            void SpeedPortal(int sample, bool fast)
            {
                if (sample < 6 || sample >= tr.Count - 6) return;
                double px = tr.P[sample * 3], py = tr.P[sample * 3 + 1], pz = tr.P[sample * 3 + 2];
                double bx = tr.B[sample * 3], bz = tr.B[sample * 3 + 2], bl = Math.Sqrt(bx * bx + bz * bz);
                if (bl < 1e-4) return;
                bx /= bl; bz /= bl;
                double yaw = tr.Yaw[sample];
                double span = tr.Hw[sample] + 3.6;
                double h = 11.5;
                double lx = px + bx * span, lz = pz + bz * span;
                double rx = px - bx * span, rz = pz - bz * span;
                if (!ClearSpan(lx, py - 1, py + h, lz, 1.4, sample) || !ClearSpan(rx, py - 1, py + h, rz, 1.4, sample)) return;
                if (!ClearOfRoad(px, py + h, pz, 2.0, sample)) return;
                var frameStyle = fast ? portalWarm : portalAlert;
                b.Box(new BoxOpts { W = 1.6, H = h, D = 1.8, R = .3, Seg = 3, Style = canyonSteel, Bottom = true, M = TRS(lx, py + h * .5 - 1, lz, yaw) });
                b.Box(new BoxOpts { W = 1.6, H = h, D = 1.8, R = .3, Seg = 3, Style = canyonSteel, Bottom = true, M = TRS(rx, py + h * .5 - 1, rz, yaw) });
                b.Box(new BoxOpts { W = span * 2 + 2.4, H = 2.0, D = 2.2, R = .35, Seg = 4, Style = frameStyle, Bottom = true, M = TRS(px, py + h, pz, yaw) });
                for (int k = -1; k <= 1; k++)
                    b.Box(new BoxOpts { W = 2.2, H = 1.1, D = 2.6, R = .2, Seg = 3, Style = k == 0 ? portalAlert : portalWarm, Bottom = true, M = TRS(px + bx * k * 4.2, py + h + 1.4, pz + bz * k * 4.2, yaw) });
            }

            // Place speed portals at every gap takeoff, loop entry and finish
            for (int k = 0; k < tr.Gaps.Count; k++)
            {
                int gi = (int)Math.Floor(tr.Gaps[k].S / TrackPath.Ds) - 3;
                SpeedPortal(gi, tr.Gaps[k].V >= 35);
            }
            for (int i = 10; i < tr.Count - 10; i++)
            {
                if ((tr.Flags[i] & TrackFlags.Loop) != 0 && (tr.Flags[i - 1] & TrackFlags.Loop) == 0)
                    SpeedPortal(i - 4, true);
            }
            SpeedPortal((int)Math.Floor(tr.Finish / TrackPath.Ds), true);

            // In Desert Spaghetti, place a towering multi-tiered mesa directly inside the 540-degree spiral
            if (desert)
            {
                double cx = 0, cz = 0, topY = 0;
                int m = 0;
                for (int i = 0; i < tr.Count; i++)
                {
                    if (tr.Piece[i] != 3) continue;
                    double bl = Math.Sqrt(tr.B[i * 3] * tr.B[i * 3] + tr.B[i * 3 + 2] * tr.B[i * 3 + 2]);
                    if (bl < 1e-4) continue;
                    double rx = tr.P[i * 3] + tr.B[i * 3] * (58.0 / bl);
                    double rz = tr.P[i * 3 + 2] + tr.B[i * 3 + 2] * (58.0 / bl);
                    cx += rx; cz += rz;
                    topY = Math.Max(topY, tr.P[i * 3 + 1]);
                    m++;
                }
                if (m > 0)
                {
                    cx /= m; cz /= m;
                    double mesaH = Math.Min(topY + 12, 118);
                    double maxSafeR = 38;
                    for (int i = 0; i < tr.Count; i += 2)
                    {
                        if ((tr.Flags[i] & TrackFlags.Gap) != 0 || tr.P[i * 3 + 1] > mesaH + 6) continue;
                        double d = Math.Sqrt((tr.P[i * 3] - cx) * (tr.P[i * 3] - cx) + (tr.P[i * 3 + 2] - cz) * (tr.P[i * 3 + 2] - cz)) - tr.Hw[i] - 7.5;
                        if (d < maxSafeR) maxSafeR = d;
                    }
                    if (maxSafeR >= 12)
                    {
                        double tier1 = mesaH * .42, tier2 = mesaH * .76;
                        b.Cyl(new CylOpts { R = maxSafeR, H = tier1, N = 22, RR = 1.6, Seg = 6, Style = strata, Cap = sandstone, CapBottom = strata, M = TRS(cx, tier1 * .5, cz) });
                        b.Cyl(new CylOpts { R = maxSafeR * .78, H = tier2 - tier1, N = 20, RR = 1.4, Seg = 6, Style = sandstone, Cap = terracotta, CapBottom = sandstone, M = TRS(cx, (tier1 + tier2) * .5, cz) });
                        b.Cyl(new CylOpts { R = maxSafeR * .54, H = mesaH - tier2, N = 18, RR = 1.2, Seg = 5, Style = terracotta, Cap = desertMoss, CapBottom = terracotta, M = TRS(cx, (tier2 + mesaH) * .5, cz) });
                        landmarks.Footprints.Add(new[] { cx, cz, maxSafeR + 4 });
                    }
                }
            }

            // Canyon arches & sandstone buttresses along scenic straight/bank flanks where full height span clears all road decks
            int archCount = 0;
            for (int i = 90; i < tr.Count - 90 && archCount < 6; i += 210)
            {
                if ((tr.Flags[i] & (TrackFlags.Gap | TrackFlags.Loop)) != 0) continue;
                int side = archCount % 2 == 0 ? 1 : -1;
                double bx = tr.B[i * 3], bz = tr.B[i * 3 + 2], bl = Math.Sqrt(bx * bx + bz * bz);
                if (bl < 1e-4) continue;
                bx /= bl; bz /= bl;
                double off = side * (tr.Hw[i] + 30);
                double ax = tr.P[i * 3] + bx * off, az = tr.P[i * 3 + 2] + bz * off;
                double top = Math.Max(26, tr.P[i * 3 + 1] + 22);
                double colSpan = 9.5;
                double px1 = ax + tr.T[i * 3] * colSpan, pz1 = az + tr.T[i * 3 + 2] * colSpan;
                double px2 = ax - tr.T[i * 3] * colSpan, pz2 = az - tr.T[i * 3 + 2] * colSpan;
                if (!ClearSpan(px1, 0, top + 6, pz1, 5.2) || !ClearSpan(px2, 0, top + 6, pz2, 5.2)) continue;
                if (!ClearSpan(ax, top - 2, top + 7, az, 6.0)) continue;
                double yaw = tr.Yaw[i];
                b.Cyl(new CylOpts { R = 4.6, H = top, N = 16, RR = .8, Seg = 5, Style = strata, Cap = sandstone, CapBottom = strata, M = TRS(px1, top * .5, pz1) });
                b.Cyl(new CylOpts { R = 4.6, H = top, N = 16, RR = .8, Seg = 5, Style = strata, Cap = sandstone, CapBottom = strata, M = TRS(px2, top * .5, pz2) });
                b.Box(new BoxOpts { W = 9.2, H = 5.4, D = colSpan * 2 + 8.5, R = 1.1, Seg = 4, Style = terracotta, Bottom = true, M = TRS(ax, top + 1.5, az, yaw) });
                landmarks.Footprints.Add(new[] { px1, pz1, 6.5 });
                landmarks.Footprints.Add(new[] { px2, pz2, 6.5 });
                archCount++;
            }
        }
    }
}
