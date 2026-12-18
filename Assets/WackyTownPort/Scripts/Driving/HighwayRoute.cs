using System;
using System.Collections.Generic;
using WackyTown.Town;

namespace WackyTown.Driving
{
    // Monotone highway distance coordinate and race definitions spanning Wacky Town,
    // Juniper Ridge, Summit City, Christmas Landing, and Frightlight Hollow.
    public static class HighwayRoute
    {
        const int StartS = 300;
        const int EndS = HighRoute.Hollow + 40;
        static readonly GroundPoint[] points;
        static readonly double[] distance;

        static HighwayRoute()
        {
            int count = EndS - StartS + 1;
            points = new GroundPoint[count];
            distance = new double[count];
            for (int i = 0; i < count; i++)
            {
                int s = StartS + i;
                points[i] = new GroundPoint(HighRoute.X(s), -s);
                if (i > 0)
                    distance[i] = distance[i - 1] + Mathx.Hypot2(points[i].X - points[i - 1].X, points[i].Z - points[i - 1].Z);
            }
        }

        public static double AtNorth(int s)
        {
            return distance[Math.Max(0, Math.Min(distance.Length - 1, s - StartS))];
        }

        public static GroundPoint At(double u)
        {
            if (u <= 0) return points[0];
            if (u >= distance[distance.Length - 1]) return points[points.Length - 1];
            int i = Array.BinarySearch(distance, u);
            if (i >= 0) return points[i];
            i = Math.Max(0, Math.Min(points.Length - 2, ~i - 1));
            double span = distance[i + 1] - distance[i];
            double t = span > 1e-6 ? (u - distance[i]) / span : 0;
            var a = points[i];
            var b = points[i + 1];
            return new GroundPoint(a.X + t * (b.X - a.X), a.Z + t * (b.Z - a.Z));
        }

        public static double Heading(double u)
        {
            var a = At(u - 1);
            var b = At(u + 1);
            return Math.Atan2(b.X - a.X, b.Z - a.Z);
        }

        public static GroundPoint Offset(double u, double lane)
        {
            double h = Heading(u);
            var p = At(u);
            return new GroundPoint(p.X - Math.Cos(h) * lane, p.Z + Math.Sin(h) * lane);
        }

        static TownCourse Make(string id, string name, string blurb, int tier, double clock, int[] northGates, bool outbound)
        {
            int dir = outbound ? 1 : -1;
            var steps = new double[northGates.Length];
            for (int i = 0; i < northGates.Length; i++) steps[i] = AtNorth(northGates[i]);
            if (!outbound) Array.Reverse(steps);
            var start = At(steps[0]);
            double Grid(double v) => (TownLayout.HALF + v) / TownLayout.P;
            var cp = new double[steps.Length - 1][];
            for (int i = 0; i < cp.Length; i++)
            {
                var p = At(steps[i + 1]);
                cp[i] = new[] { Grid(p.X), Grid(p.Z) };
            }
            return new TownCourse
            {
                Id = id,
                Name = name,
                Blurb = blurb,
                Tier = tier,
                Clock = clock,
                PassDirection = dir,
                HighwayGates = steps,
                StartI = Grid(start.X),
                StartJ = Grid(start.Z),
                StartH = Heading(steps[0]) + (outbound ? 0 : Math.PI),
                Checkpoints = cp
            };
        }

        public static TownCourse Climb(bool outbound)
        {
            int[] gates = { 320, 500, 740, 980, 1120, 1340, 1720, 2000, 2320, 2540, 2820, 3140, 3480, 3680, 3930, 4100 };
            return outbound
                ? Make("skyline-climb", "Skyline Climb",
                    "Climb Skyline Pass from Wacky Town through Juniper Ridge to Summit City.",
                    2, 165, gates, true)
                : Make("skyline-descent", "Skyline Descent",
                    "Plunge down from Summit City past Valley Lookout and Juniper Ridge into Wacky Town.",
                    2, 160, gates, false);
        }

        public static TownCourse Hollow(bool outbound)
        {
            int[] gates = { 5820, 6100, 6420, 6780, 7100, 7360, 7680, 8000, 8300, 8640, 8890, 9160, 9440 };
            return outbound
                ? Make("hollow-express", "Hollow Express",
                    "Drop from Christmas Landing through Mothwing Tunnel and Firefly Gorge into Frightlight Hollow.",
                    3, 162, gates, true)
                : Make("lantern-run", "Lantern Run",
                    "Climb out of Frightlight Hollow across Sleepy Mill and Bramble back to Christmas Landing.",
                    3, 160, gates, false);
        }

        public static TownCourse Grand()
        {
            int[] gates =
            {
                320, 740, 1120, 1720, 2240, 2820, 3480, 4100,
                4620, 5012, 5420, 5820, 6380, 6860, 7360, 7880, 8300, 8860, 9180, 9440
            };
            return Make("grand-highland", "Grand Highland Run",
                "End-to-end highway marathon from Wacky Town through Summit City and Christmas Landing to Frightlight Hollow.",
                4, 395, gates, true);
        }

        public static double Position(TownRacer racer, TownCourse course)
        {
            var v = course.HighwayGates;
            double a = v[racer.Cp], b = v[racer.Cp + 1];
            double x = racer.Car.Pos.X, z = racer.Car.Pos.Z;
            int k = Array.BinarySearch(distance, Math.Min(a, b) - 20);
            int first = Math.Max(0, k < 0 ? ~k - 1 : k);
            double best = double.MaxValue, result = a;
            for (int i = first; i + 1 < points.Length && distance[i] < Math.Max(a, b) + 23; i++)
            {
                var p = points[i];
                var q = points[i + 1];
                double u = x - p.X, w = z - p.Z, dx = q.X - p.X, dz = q.Z - p.Z;
                double t = Mathx.Clamp((u * dx + w * dz) / (dx * dx + dz * dz), 0, 1);
                double d = (u - t * dx) * (u - t * dx) + (w - t * dz) * (w - t * dz);
                if (d < best)
                {
                    best = d;
                    result = distance[i] + t * (distance[i + 1] - distance[i]);
                }
            }
            return result;
        }

        public static void Recover(TownRacer r, TownCourse course, List<TownRacer> racers)
        {
            double u = course.HighwayGates[r.Cp];
            for (int i = 0; i < 6; i++)
            {
                var p = Offset(u, r.Lane);
                if (i == 5 || !racers.Exists(o => o != r && Mathx.Hypot2(o.Car.Pos.X - p.X, o.Car.Pos.Z - p.Z) < 5))
                {
                    r.Car.Place(p.X, p.Z, Heading(u) + (course.PassDirection < 0 ? Math.PI : 0));
                    break;
                }
                u -= course.PassDirection * 7;
            }
            r.Stalled = 0;
        }

        public static void Steer(TownRacer r, TownCourse course, double dt, List<TownRacer> racers)
        {
            var car = r.Car;
            int dir = course.PassDirection;
            double u = Position(r, course);
            double speed = 32 * car.TopMul;
            for (int i = 0; i <= 84; i += 12)
            {
                double look = u + i * dir;
                double turn = Math.Abs(Mathx.WrapAngle(Heading(look + dir * 12) - Heading(look)));
                double limit = Math.Min(34, Math.Sqrt(12 * 8.3 / Math.Max(.02, turn)));
                speed = Math.Min(speed, Math.Sqrt(limit * limit + 2 * 7 * i));
            }
            double lead = Mathx.Clamp(car.Speed * .52, 7, 16);
            var aim = Offset(u + dir * lead, r.Lane);
            double error = Mathx.WrapAngle(Math.Atan2(aim.X - car.Pos.X, aim.Z - car.Pos.Z) - car.Heading);
            if (Math.Abs(error) > .6) speed = Math.Min(speed, 10);
            car.Steer = Mathx.Clamp(3 * error, -1, 1);
            car.Throttle = Mathx.Clamp((speed - car.Speed) * .38, 0, 1);
            car.Brake = Mathx.Clamp((car.Speed - speed - 1) * .18, 0, .85);
            bool stuck = car.Speed < 1.5 || Math.Abs(error) > 1.6 || (u - course.HighwayGates[r.Cp + 1]) * dir > 11;
            r.Stalled = stuck ? r.Stalled + dt : 0;
            if (r.Stalled > 2.5 && car.WreckT <= 0) Recover(r, course, racers);
        }
    }
}
