using System;

namespace WackyTown.Town
{
    // Northing is -z in the town's coordinates. All spans and bores end on the 2 m height lattice.
    public static class HighRoute
    {
        public const int Start=344, End=10584, Juniper=1120, Summit=4100, Vista=3530, Landing=5840;
        public const int MossTunnel=6610, Ravine=7360, Yawn=8260, Covered=9020, Hollow=9440, Finish=Hollow+116;
        public const double Rail=8.5;
        public const int NoelStart=4220, NoelTunnel=4790, NoelBridge=5012, Station=5800;
        public static readonly int[] Cities={Juniper,Summit};
        public static readonly int[] Bridges={882,1900,3040,NoelBridge,Ravine,Covered};
        public static readonly int[] Tunnels={612,1530,2670,3800,NoelTunnel,MossTunnel};
        static readonly int[] keys={344,430,574,670,818,960,1260,1490,1580,1810,1990,2280,2400,2620,2720,2940,3140,3430,3570,3750,3850,3960,4230,4450,4720,5180,5380,5680,
            5910,6230,6520,6700,6950,7210,7500,7820,8090,8350,8570,8900,9120,9300};
        static readonly double[] offsets={0,0,-60,-60,10,10,10,-106,-106,8,8,158,158,46,46,-70,-70,100,100,12,12,12,12,85,-94,-94,-186,82,
            82,-112,15,15,-96,103,103,-134,-36,-36,94,-72,-72,0};

        public static double X(double s)
        {
            for(int k=1;k<keys.Length;k++)
                if(s<keys[k]) return offsets[k-1]+(offsets[k]-offsets[k-1])*WestRoute.Ease(keys[k-1],keys[k],s);
            return offsets[offsets.Length-1];
        }
        // Rounded crests and toes, constant grade through the long ascents.
        static double Climb(double s,double a,double b)
        {
            double u=Math.Max(0,Math.Min(b-a,s-a)),v=b-a-u;
            return (u<60?u*u/120:v<60?b-a-60-v*v/120:u-30)/(b-a-60);
        }
        public static double Y(double s) => 78*Climb(s,364,980)+344*Climb(s,1250,3460)+32*Climb(s,3580,3960)
            +36*Climb(s,4230,4710)-88*Climb(s,5174,5770)
            -88*Climb(s,5900,6540)-58*Climb(s,6690,7200)-72*Climb(s,7500,8090)
            -68*Climb(s,8350,8880);
        public static bool HollowStreet(double v)=>Math.Abs(v)<=115 && Math.Abs(v-54*Math.Round(v/54))<=7;
        // Elevation is relative to Wacky Town's zero, scaled for alpine highway display signs at the display boundary.
        public const double DisplayElevationScale = 4.6;
        public static int ElevationFeet(double s)=>(int)Math.Round(Y(s)*DisplayElevationScale/.3048);
        public static string ElevationLabel(double s)=>"ELEV. "+
            ElevationFeet(s).ToString("N0",System.Globalization.CultureInfo.InvariantCulture)+" FT";
        public static double MilesToSummit(int from)
        {
            double length=0;
            for(int s=from;s<Summit;s++)
            {
                double dx=X(s+1)-X(s),dy=Y(s+1)-Y(s);
                length+=Math.Sqrt(1+dx*dx+dy*dy);
            }
            return length/1609.344;
        }
        public static double Heading(double s) => Math.Atan2(X(s+1)-X(s-1),-2);
        public static int Half(int center) => center==NoelBridge?144:center==Covered?48:center==882?52:84;
        public static bool Bridge(double s)
        {
            foreach(int c in Bridges) if(Math.Abs(s-c)<Half(c)) return true;
            return false;
        }
        public static bool Tunnel(double s)
        {
            foreach(int c in Tunnels) if(Math.Abs(s-c)<38) return true;
            return false;
        }
        public static bool Guard(double s)
        {
            foreach(int c in Bridges) if(Math.Abs(s-c)<Half(c)+16) return true;
            foreach(int c in Tunnels) if(Math.Abs(s-c)<46) return true;
            return false;
        }
        public static bool Road(double x,double s)
        {
            double d=Math.Abs(x-X(s));
            if(d<=7 && s<=Finish) return true;
            if(s>=5100 && MarketRoad.Near(x,s)) return true;
            if(s>=Station-24 && s<=Landing && d<=32) return true;
            if(d<=115 && Math.Abs(s-Hollow)<=115 && (HollowStreet(d) || HollowStreet(s-Hollow))) return true;
            foreach(int c in Cities)
            {
                double t=Math.Abs(s-c);
                if(d<=115 && t<=115 && (Math.Abs(d-54)<=7 || Math.Abs(d-108)<=7 ||
                    Math.Abs(t-54)<=7 || Math.Abs(t-108)<=7 || t<=7)) return true;
            }
            return s>=3514 && s<=3534 && x>=-172 && x<=100 ||
                   s>=3490 && s<=3554 && x>=-172 && x<=-118;
        }
    }
}
