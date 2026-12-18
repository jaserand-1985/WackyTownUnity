using System;
using WackyTown.Plush;
using static WackyTown.Plush.PlushMath;

namespace WackyTown.Tracks
{
    // Two high-spectacle Tier 4 Stunt Park courses:
    //  - Planet Hopper (planethop): race across five giant stitched planets via warp-gate jumps and orbital loops.
    //  - Tidal Twister (tidaltwist): plunge down a 420-degree lighthouse corkscrew into 18 m twin mega-loops and a 62-degree sky wall ride.
    public static class OutrageousTracks
    {
        public const string PlanetHop = "planethop";
        public const string TidalTwist = "tidaltwist";

        static PieceData Run(float len, float pitch = 0, bool pad = false, float width = 8.2f) =>
            new PieceData { len = len, hasPitch = true, pitch = pitch, pad = pad, hasHw = true, hw = width };
        static PieceData Bank(float degrees, float radius, float tilt, float pitch = 0) =>
            new PieceData { t = "T", ang = degrees, r = radius, bank = tilt, hasPitch = true, pitch = pitch };
        static PieceData Gap(float len, float v) =>
            new PieceData { t = "G", len = len, v = v, hasHw = true, hw = 10.5f };
        static PieceData Loop(float radius, float shift) =>
            new PieceData { t = "L", r = radius, shift = shift };
        static PieceData Gate() => new PieceData { t = "CP" };
        static PieceData Finish() => new PieceData { t = "FIN" };

        // 24 · Planet Hopper: five stitched worlds linked by four interplanetary warp jumps and three orbital slingshot loops.
        public static TrackData PlanetHopper() => new TrackData
        {
            id = PlanetHop,
            name = "Planet Hopper",
            theme = "space",
            at = new float[] { -420, 112, 11120 },
            yaw = 18,
            hw = 8.2f,
            rails = true,
            pieces = new[]
            {
                // World 1: Button Terra -> Interplanetary Jump 1
                Run(140, 0, true), Run(34, 8), Gap(34, 43),
                // World 2: Coral Crater -> Banked orbit, slingshot loop, Interplanetary Jump 2
                Run(132, 0, false, 10.5f), Gate(),
                Bank(108, 92, 42, -4), Run(122, 0, true), Loop(16, 22),
                Run(92, 0, true), Run(36, 8), Gap(36, 44),
                // World 3: Saturn Stitch -> Ring sweeper, twin counter-offset loops, Interplanetary Jump 3
                Run(138, 0, false, 10.5f), Gate(),
                Bank(-126, 88, 46, -3), Run(122, 0, true), Loop(16, -21),
                Run(86, 0, true), Loop(15, 22), Run(94), Gate(),
                Run(118, 0, true), Run(36, 8), Gap(36, 44),
                // World 4: Mint Ice Giant -> Polar slingshot, Final Solar Jump 4
                Run(134, 0, false, 10.5f), Bank(112, 86, 44, -3), Run(90), Gate(),
                Run(118, 0, true), Run(36, 8), Gap(34, 43),
                // World 5: Sunburst Core -> Solar Finish
                Run(138, 0, false, 10.5f), Finish(), Run(180)
            }
        };

        // 25 · Tidal Twister: 420-degree plunging lighthouse corkscrew, 18 m twin mega-loops, 62-degree sky wall ride, and twin ring leaps.
        public static TrackData TidalTwister() => new TrackData
        {
            id = TidalTwist,
            name = "Tidal Twister",
            theme = "beach",
            at = new float[] { -140, 148, 11520 },
            yaw = 0,
            hw = 8.2f,
            rails = true,
            pieces = new[]
            {
                // Sky launch into 420-degree descending spiral around the striped lighthouse tower
                Run(112), Run(42, -8), Bank(420, 76, 48, -8), Run(96, 0, true), Gate(),
                // Back-to-back mega-loops (18 m + 17 m counter-offset)
                Run(124, 0, true), Loop(18, 24), Run(92, 0, true), Loop(17, -24), Run(92), Gate(),
                // 62-degree tropical sky wall ride into Giant Life-Preserver Leap 1
                Bank(-152, 90, 62, 2), Run(122, 0, true), Run(36, 8), Gap(36, 44),
                Run(138, 0, false, 10.5f), Gate(),
                // Tropical whip, Loop 3, and Final Splashdown Leap 2
                Bank(112, 86, 44, -2), Run(122, 0, true), Loop(16, 20), Run(94), Gate(),
                Run(118, 0, true), Run(34, 7), Gap(32, 42),
                Run(136, 0, false, 10.5f), Finish(), Run(180)
            }
        };

        // Purely decorative landmarks: every sphere, ring, tower, and star clears the road corridor.
        public static void Decorate(StuntLandmarks landmarks, TrackPath path, string id)
        {
            if (id == PlanetHop) DecoratePlanets(landmarks, path);
            else if (id == TidalTwist) DecorateTidal(landmarks, path);
        }

        static double MinRoadY(TrackPath path, double cx, double cz, double horizRadius)
        {
            double r2 = horizRadius * horizRadius;
            double minY = double.PositiveInfinity;
            for (int i = 0; i < path.Count; i++)
            {
                if ((path.Flags[i] & TrackFlags.Surf) == 0) continue;
                double dx = path.P[3 * i] - cx, dz = path.P[3 * i + 2] - cz;
                if (dx * dx + dz * dz <= r2) minY = Math.Min(minY, path.P[3 * i + 1]);
            }
            return double.IsInfinity(minY) ? 50.0 : minY;
        }

        static bool ClearOfRoad(TrackPath path, double x, double y, double z, double pad)
        {
            for (int i = 0; i < path.Count; i += 2)
            {
                double dx = path.P[3 * i] - x, dy = path.P[3 * i + 1] - y, dz = path.P[3 * i + 2] - z;
                double r = path.Hw[i] + pad;
                if (dx * dx + dz * dz < r * r && Math.Abs(dy) < pad + 7.0) return false;
            }
            return true;
        }

        static void DecoratePlanets(StuntLandmarks landmarks, TrackPath path)
        {
            var b = landmarks.Builder;
            var cyanGlow = PlushStyle.Make("#76fff2", FabKind.Satin, PatKind.Lamp, new[] { .45, 1.5, 0, 0 }, SeamKind.Stitched);
            var goldGlow = PlushStyle.Make("#ffe066", FabKind.Satin, PatKind.Lamp, new[] { .5, 1.6, 0, 0 }, SeamKind.Stitched);
            var pinkGlow = PlushStyle.Make("#ff73c6", FabKind.Satin, PatKind.Lamp, new[] { .42, 1.45, 0, 0 }, SeamKind.Stitched);
            var violet = PlushStyle.Make("#6a45c9", FabKind.Cord, seam: SeamKind.Stitched);
            var cloud = PlushStyle.Make("#f6f9ff", FabKind.Fleece, seam: SeamKind.None);

            void WarpGate(int sample, PlushStyle primary, PlushStyle accent, double rx = 17.5, double ry = 17.5)
            {
                int i = Math.Max(4, Math.Min(path.Count - 5, sample));
                double yaw = path.Yaw[i];
                double px = path.P[3 * i], py = path.P[3 * i + 1], pz = path.P[3 * i + 2];
                for (int j = 0; j < 32; j++)
                {
                    double a = 2 * Math.PI * j / 32;
                    double u = rx * Math.Sin(a), y = 3.5 + ry * Math.Cos(a);
                    double dx = rx * Math.Cos(a), dy = ry * Math.Sin(a);
                    double segW = Math.Sqrt(dx * dx + dy * dy) * 0.21;
                    var m = TRS(px + u * Math.Cos(yaw), py + y, pz - u * Math.Sin(yaw), yaw, 0, Math.Atan2(-dy, dx));
                    b.Box(new BoxOpts { W = segW, H = 1.85, D = 2.4, R = 0.4, Seg = 6, Style = j % 4 == 0 ? primary : accent, M = m, Bottom = true });
                }
            }

            void StarCross(double x, double y, double z, double size, PlushStyle style)
            {
                if (!ClearOfRoad(path, x, y, z, size + 4)) return;
                b.Box(new BoxOpts { W = size * 0.22, H = size, D = size * 0.22, R = 0.2, Seg = 2, Style = style, M = TRS(x, y, z, 0, 0, 0.25), Bottom = true });
                b.Box(new BoxOpts { W = size, H = size * 0.22, D = size * 0.22, R = 0.2, Seg = 2, Style = style, M = TRS(x, y, z, 0, 0, 0.25), Bottom = true });
            }

            // Place a giant stitched planet directly underneath a target track sample so the road rides its upper hemisphere.
            void PlacePlanet(int sample, double radius, PlushStyle bodyStyle, PlushStyle trimStyle,
                bool rings, bool continents, bool solarFlares, PlushStyle moonStyle)
            {
                int i = Math.Max(10, Math.Min(path.Count - 10, sample));
                double cx = path.P[3 * i], cz = path.P[3 * i + 2];
                double roadY = MinRoadY(path, cx, cz, radius + 16);
                double cy = roadY - radius - 3.0;

                b.Sphere(new SphereOpts { R = radius, W = 26, H = 16, Gores = 12, Style = bodyStyle, M = TRS(cx, cy, cz) });
                landmarks.Footprints.Add(new[] { cx, cz, radius + 14.0 });

                // Equator stitched belt (clear of road)
                for (int j = 0; j < 28; j++)
                {
                    double a = 2 * Math.PI * j / 28;
                    double bx = cx + (radius + 0.6) * Math.Cos(a), bz = cz + (radius + 0.6) * Math.Sin(a);
                    if (!ClearOfRoad(path, bx, cy, bz, 6)) continue;
                    b.Box(new BoxOpts
                    {
                        W = radius * 0.24, H = 2.6, D = 2.2, R = 0.45, Seg = 8,
                        Style = j % 2 == 0 ? trimStyle : bodyStyle,
                        M = TRS(bx, cy, bz, -a + Math.PI * 0.5),
                        Bottom = true
                    });
                }

                if (continents)
                {
                    // Green plush continent domes and floating white puff clouds around Button Terra
                    var land = PlushStyle.Make("#3fc47a", FabKind.Felt, seam: SeamKind.Stitched);
                    for (int k = 0; k < 6; k++)
                    {
                        double a = k * 1.05 + 0.4;
                        double elev = 0.28 + 0.22 * (k % 2);
                        double rHor = radius * Math.Cos(elev);
                        double lx = cx + rHor * Math.Cos(a), ly = cy + radius * Math.Sin(elev), lz = cz + rHor * Math.Sin(a);
                        if (ClearOfRoad(path, lx, ly, lz, 9))
                            b.Sphere(new SphereOpts { R = 8.5 + 2.5 * (k % 2), Sx = 1.3, Sy = 0.45, Sz = 1.1, W = 14, H = 10, Style = land, M = TRS(lx, ly, lz, a) });

                        double clR = radius + 14.0;
                        double clx = cx + clR * Math.Cos(a + 0.5), cly = cy + radius * 0.72 + (k % 3) * 4.5, clz = cz + clR * Math.Sin(a + 0.5);
                        if (ClearOfRoad(path, clx, cly, clz, 8))
                            b.Sphere(new SphereOpts { R = 6.2, Sx = 1.6, Sy = 0.72, Sz = 1.0, W = 12, H = 8, Style = cloud, M = TRS(clx, cly, clz, a) });
                    }
                }

                if (rings)
                {
                    // Giant tilted concentric glowing rings around Saturn Stitch (filtered to keep the road clear)
                    double tilt = 0.34;
                    foreach (double ringR in new[] { radius + 18.0, radius + 30.0 })
                    {
                        for (int j = 0; j < 44; j++)
                        {
                            double a = 2 * Math.PI * j / 44;
                            double lx = ringR * Math.Sin(a), lz = ringR * Math.Cos(a);
                            double ry = lx * Math.Sin(tilt);
                            double rx = lx * Math.Cos(tilt);
                            double wx = cx + rx, wy = cy + radius * 0.52 + ry, wz = cz + lz;
                            if (!ClearOfRoad(path, wx, wy, wz, 7.5)) continue;
                            var m = Mul(TRS(cx, cy + radius * 0.52, cz, 0, 0, tilt), TRS(lx, 0, lz, a));
                            b.Box(new BoxOpts
                            {
                                W = ringR * 0.148, H = 1.6, D = 5.4, R = 0.45, Seg = 8,
                                Style = j % 3 == 0 ? trimStyle : (ringR > radius + 24 ? pinkGlow : violet),
                                M = m,
                                Bottom = true
                            });
                        }
                    }
                }

                if (solarFlares)
                {
                    // Dramatic solar flare arches rising around Sunburst Core's horizon
                    for (int k = 0; k < 6; k++)
                    {
                        double a = k * Math.PI / 3 + 0.3;
                        for (int j = 0; j <= 10; j++)
                        {
                            double t = j / 10.0;
                            double ang = a + (t - 0.5) * 0.55;
                            double arch = Math.Sin(t * Math.PI) * 18.0;
                            double rOut = radius + 6.0 + arch;
                            double fx = cx + rOut * Math.Cos(ang), fy = cy + radius * 0.55 + arch * 0.9, fz = cz + rOut * Math.Sin(ang);
                            if (ClearOfRoad(path, fx, fy, fz, 7))
                                b.Sphere(new SphereOpts { R = 3.2, W = 10, H = 8, Style = j % 2 == 0 ? goldGlow : trimStyle, M = TRS(fx, fy, fz) });
                        }
                    }
                }

                if (moonStyle != null)
                {
                    double yaw = path.Yaw[i];
                    double mx = cx + (radius + 26.0) * Math.Cos(yaw), my = roadY + 26.0, mz = cz - (radius + 26.0) * Math.Sin(yaw);
                    if (ClearOfRoad(path, mx, my, mz, 12))
                        b.Sphere(new SphereOpts { R = 9.5, W = 18, H = 12, Gores = 6, Style = moonStyle, M = TRS(mx, my, mz) });
                }

                // Floating star-crosses framing each planet
                for (int k = 0; k < 8; k++)
                {
                    double a = k * 0.785 + sample * 0.01;
                    double rStar = radius + 28.0 + (k % 3) * 11.0;
                    StarCross(cx + rStar * Math.Cos(a), roadY + 12.0 + (k % 4) * 8.0, cz + rStar * Math.Sin(a), 4.6, k % 2 == 0 ? cyanGlow : goldGlow);
                }
            }

            // World 1: Button Terra (blue-teal knit + continents + clouds)
            PlacePlanet(72, 38,
                PlushStyle.Make("#2098d8", FabKind.Knit, seam: SeamKind.Stitched),
                cyanGlow, false, true, false, goldGlow);

            // World 2: Coral Crater (terracotta Mars + yellow moon)
            if (path.Gaps.Count >= 1)
            {
                int s2 = (int)(path.Gaps[0].S + path.Gaps[0].Len + 74);
                PlacePlanet(s2, 42,
                    PlushStyle.Make("#e6643c", FabKind.Felt, PatKind.Dots, new[] { 4.2, 0.35, 0, 0 }, SeamKind.Stitched),
                    goldGlow, false, false, false, goldGlow);
            }

            // World 3: Saturn Stitch (lavender gas giant + giant tilted glowing rings)
            if (path.Gaps.Count >= 2)
            {
                int s3 = (int)(path.Gaps[1].S + path.Gaps[1].Len + 80);
                PlacePlanet(s3, 45,
                    PlushStyle.Make("#9562e8", FabKind.Cord, PatKind.Stripes, new[] { 3.5, 0.9, 0.75, 1.0 }, SeamKind.Stitched),
                    goldGlow, true, false, false, pinkGlow);
            }

            // World 4: Mint Ice Giant (frosted aquamarine Neptune + icy rings)
            if (path.Gaps.Count >= 3)
            {
                int s4 = (int)(path.Gaps[2].S + path.Gaps[2].Len + 74);
                PlacePlanet(s4, 41,
                    PlushStyle.Make("#2bd9c2", FabKind.Fleece, PatKind.Quilt, new[] { 4.5, 0.12, 0, 0 }, SeamKind.Stitched),
                    cyanGlow, true, false, false, cyanGlow);
            }

            // World 5: Sunburst Core (blazing golden plush star at the finish)
            PlacePlanet((int)path.Finish + 20, 46,
                PlushStyle.Make("#ff9d2e", FabKind.Satin, PatKind.Lamp, new[] { .35, .95, 0, 0 }, SeamKind.Stitched),
                goldGlow, false, false, true, null);

            // Warp portals at every interplanetary jump launch & landing, plus start and finish
            WarpGate(48, cyanGlow, violet);
            for (int g = 0; g < path.Gaps.Count; g++)
            {
                var gap = path.Gaps[g];
                var col = g % 3 == 0 ? cyanGlow : g % 3 == 1 ? pinkGlow : goldGlow;
                WarpGate((int)gap.S - 6, col, violet, 17, 17);
                WarpGate((int)(gap.S + gap.Len + 18), col, violet, 18.5, 18.5);
            }
            WarpGate((int)path.Finish - 18, goldGlow, pinkGlow, 19, 19);
        }

        static void DecorateTidal(StuntLandmarks landmarks, TrackPath path)
        {
            var b = landmarks.Builder;
            var coral = PlushStyle.Make("#ff5a5f", FabKind.Knit, seam: SeamKind.Stitched);
            var cream = PlushStyle.Make("#fff6df", FabKind.Felt, seam: SeamKind.Stitched);
            var aqua = PlushStyle.Make("#1fd4c4", FabKind.Cord, seam: SeamKind.Stitched);
            var sunGold = PlushStyle.Make("#ffd447", FabKind.Satin, PatKind.Lamp, new[] { .35, 1.3, 0, 0 }, SeamKind.Stitched);
            var navy = PlushStyle.Make("#233b5c", FabKind.Twill, seam: SeamKind.Stitched);

            // 1. Towering 168 m striped plush lighthouse in the exact center of the 420-degree corkscrew (piece 2)
            double cx = 0, cz = 0;
            int count = 0;
            for (int i = 0; i < path.Count; i++)
            {
                if (path.Piece[i] != 2) continue;
                cx += path.P[3 * i];
                cz += path.P[3 * i + 2];
                count++;
            }
            if (count > 0)
            {
                cx /= count;
                cz /= count;
                double minClear = 1e9;
                for (int i = 0; i < path.Count; i++)
                {
                    if ((path.Flags[i] & TrackFlags.Surf) == 0) continue;
                    double d = Math.Sqrt(Math.Pow(path.P[3 * i] - cx, 2) + Math.Pow(path.P[3 * i + 2] - cz, 2)) - path.Hw[i] - RoadMesh.Shoulder;
                    minClear = Math.Min(minClear, d);
                }
                double towerR = Math.Max(14.0, Math.Min(26.0, minClear - 10.0));
                const double TowerH = 162.0;
                const int Bands = 9;
                double bandH = TowerH / Bands;
                for (int k = 0; k < Bands; k++)
                {
                    double r = towerR * (1.0 - 0.22 * (k / (double)Bands));
                    b.Cyl(new CylOpts
                    {
                        R = r, H = bandH + 0.5, N = 28, RR = 0.8, Seg = 6,
                        Style = k % 2 == 0 ? coral : cream,
                        M = TRS(cx, bandH * (k + 0.5), cz)
                    });
                }
                // Lighthouse lantern gallery, glowing lamp, and striped beach-umbrella roof
                b.Cyl(new CylOpts { R = towerR * 0.92, H = 4.2, N = 28, RR = 0.9, Style = navy, CapBottom = navy, M = TRS(cx, TowerH + 2.0, cz) });
                b.Cyl(new CylOpts { R = towerR * 0.65, H = 11.0, N = 24, RR = 0.6, Style = sunGold, M = TRS(cx, TowerH + 9.0, cz) });
                b.Sphere(new SphereOpts { R = towerR * 1.12, Sx = 1.0, Sy = 0.55, Sz = 1.0, W = 28, H = 14, Gores = 8, Style = coral, M = TRS(cx, TowerH + 15.5, cz) });
                b.Sphere(new SphereOpts { R = 4.2, W = 14, H = 10, Style = sunGold, M = TRS(cx, TowerH + 24.5, cz) });
                landmarks.Footprints.Add(new[] { cx, cz, towerR + 8.0 });
            }

            // 2. Giant striped life-preserver rings framing start, jumps, and finish
            void LifeRing(int sample, double rx = 18.0, double ry = 18.0)
            {
                int i = Math.Max(4, Math.Min(path.Count - 5, sample));
                double yaw = path.Yaw[i];
                double px = path.P[3 * i], py = path.P[3 * i + 1], pz = path.P[3 * i + 2];
                for (int j = 0; j < 32; j++)
                {
                    double a = 2 * Math.PI * j / 32;
                    double u = rx * Math.Sin(a), y = 3.5 + ry * Math.Cos(a);
                    double dx = rx * Math.Cos(a), dy = ry * Math.Sin(a);
                    double segW = Math.Sqrt(dx * dx + dy * dy) * 0.21;
                    var m = TRS(px + u * Math.Cos(yaw), py + y, pz - u * Math.Sin(yaw), yaw, 0, Math.Atan2(-dy, dx));
                    var st = (j / 4) % 2 == 0 ? coral : cream;
                    if (j % 8 == 0) st = sunGold;
                    b.Box(new BoxOpts { W = segW, H = 2.4, D = 2.6, R = 0.55, Seg = 3, Style = st, M = m, Bottom = true });
                }
            }

            LifeRing(52, 17, 17);
            foreach (var gap in path.Gaps)
            {
                LifeRing((int)gap.S - 5, 17.5, 17.5);
                LifeRing((int)(gap.S + gap.Len + 16), 19, 19);
            }
            LifeRing((int)path.Finish - 20, 19, 19);

            // 3. Giant stitched plush beach balls flanking the loops and wall ride
            PlushStyle[] ballStyles = { coral, aqua, sunGold, cream };
            for (int k = 0; k < 8; k++)
            {
                int i = Math.Min(path.Count - 20, 760 + k * 240);
                double yaw = path.Yaw[i];
                int side = k % 2 == 0 ? 1 : -1;
                double dist = 46.0 + (k % 3) * 14.0;
                double bx = path.P[3 * i] + side * dist * Math.Cos(yaw);
                double bz = path.P[3 * i + 2] - side * dist * Math.Sin(yaw);
                double r = 13.0 + (k % 3) * 4.0;
                double by = Math.Max(r, path.P[3 * i + 1] - 10.0 + (k % 2) * 18.0);
                if (!ClearOfRoad(path, bx, by, bz, r + 6)) continue;
                b.Sphere(new SphereOpts { R = r, W = 24, H = 16, Gores = 8, Style = ballStyles[k % ballStyles.Length], M = TRS(bx, by, bz, k * 0.8) });
                b.Sphere(new SphereOpts { R = r * 0.24, W = 12, H = 8, Style = cream, M = TRS(bx, by + r * 0.92, bz) });
                landmarks.Footprints.Add(new[] { bx, bz, r + 4.0 });
            }
        }
    }
}
