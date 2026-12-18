using System;
using UnityEngine;
using WackyTown.Town;
using static WackyTown.Town.HighRoute;

namespace WackyTown.Game
{
    // Same 2 m north spacing and 688 / 1024 m east spacing as the original five tiles.
    // Each band covers two square height arrays, sharing one column at x=0.
    public static class HighlandHeights
    {
        public const int Cells=512, Width=Cells+1, Length=Cells*2, Bands=(End-Start)/Length;
        public const int Bytes=Width*Width*sizeof(float);
        public static string FileName(int band,int half)=>"Skyline/height-"+band+"-"+half+".f32";
        static float Ease(float a,float b,float x)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,x));
        public readonly struct Row
        {
            readonly int s;
            readonly float center,grade,bore,cut,widen;
            public Row(int north)
            {
                s=north;
                center=(float)X(s); grade=(float)Y(s); bore=0; cut=0;
                foreach(int c in Tunnels) bore=Mathf.Max(bore,1-Ease(22,100,Math.Abs(s-c)));
                foreach(int c in Bridges) cut=Mathf.Max(cut,1-Ease(16,Half(c)-2,Math.Abs(s-c)));
                float townFlat=1-Ease(120,200,Math.Min(Math.Abs(s-Juniper),Math.Abs(s-Summit)));
                widen=townFlat;
            }
            public float Sample(float x)
            {
                float d=Math.Abs(x-center);
                float n=Mathf.PerlinNoise(12+x*.007f,s*.006f)+.28f*Mathf.PerlinNoise(52+x*.027f,s*.021f);
                float t=Ease(11,86,d),ridge=Ease(150,348,Math.Abs(x));
                float wall=Ease(11,65,d)*ridge*(68+169*n)+bore*Ease(9,32,d)*(70+58*n);
                float valley=(x<center?.53f:.28f)*Mathf.Min(grade,240)*Ease(18,144,d);
                float h=grade+(t*(42*n-14)-valley+wall)*Ease(0,52,s-Start);
                h=Mathf.Lerp(h,grade,widen*(1-Ease(120,180,d)));
                h=Mathf.Lerp(h,Mathf.Max(2,grade*.29f+5*n),cut*(1-Ease(60,190,d)));
                // A glacial valley opens down the left of the ascent. Keep grade at the wheel paths.
                float floor=Ease(1230,1690,s)*(1-Ease(3390,3490,s))*
                    (1-Ease(-160,-68,x))*Ease(-304,-188,x)*Ease(11,64,d);
                h=Mathf.Lerp(h,46+46*n+18*Mathf.Sin(s*.008f),floor);
                float spur=Ease(3474,3488,s)*(1-Ease(3556,3592,s))*Ease(-222,-174,x)*(1-Ease(104,150,x));
                h=Mathf.Lerp(h,422,spur);
                // Beyond Summit, keep the road bed clear and open the east side of the bridge onto the village.
                if(s>=NoelStart)
                {
                    float basin=Ease(4830,4930,s)*(1-Ease(5230,5420,s))*
                        Ease(-285,-185,x)*(1-Ease(215,333,x));
                    float shore=Mathf.Sqrt(Mathf.Pow((x-64)/147,2)+Mathf.Pow((s-4980)/67,2));
                    float shelf=402-15*(1-Ease(5030,5100,s))+
                        Ease(1,1.28f,shore)*(1-Ease(5040,5095,s))*(1+3*n);
                    float clear=Ease(12,82,d);
                    h=Mathf.Lerp(h,shelf,basin*Mathf.Max(clear,cut));
                    h=Mathf.Lerp(h,grade,(1-clear)*(1-cut));
                    if(s>=5700)
                    {
                        float square=Ease(5700,5770,s)*(1-Ease(Landing,Landing+55,s));
                        h=Mathf.Lerp(h,grade,square*(1-Ease(52,104,d)));
                        h+=Ease(Finish+12,End,s)*(57+145*n);
                    }
                    // The village has its own level shelf. Blend the outer slopes, never the wheel paths.
                    if(s>=5070 && s<=5870 && x>=-45)
                    {
                        float village=Ease(5070,5100,s)*(1-Ease(5265,5335,s))*Ease(-45,0,x)*(1-Ease(250,330,x));
                        float bend=Ease(5130,5180,s)*(1-Ease(5832,5870,s))*
                            (1-Ease(16,69,Math.Abs(x-(float)MarketRoad.Lane(s))));
                        float junction=Ease(5735,5794,s)*(1-Ease(5832,5870,s))*
                            Ease(84,104,x)*(1-Ease(249,303,x));
                        h=Mathf.Lerp(h,(float)MarketRoad.Level,Math.Max(village,Math.Max(bend,junction)));
                    }
                }
                if(s>=Landing)
                {
                    float street=1-Ease(119,181,Math.Max(Math.Abs(x),Math.Abs(s-Hollow)));
                    h=Mathf.Lerp(h,grade,street);
                }
                return Mathf.Clamp(h,0,760);
            }
        }

        public static void Fill(int band,int half,float[,] grid)
        {
            for(int j=0;j<Width;j++)
            {
                var row=new Row(Start+band*Length+2*j);
                for(int i=0;i<Width;i++)
                    grid[j,i]=row.Sample(-344+344*half+i*(344f/Cells))/768;
            }
        }

        // Off-screen props, minimap and traffic can sample the original surface without loading a page.
        public static float Height(double x,double north)
        {
            float u=Mathf.Clamp01(((float)x+344)/688)*1024;
            float v=Mathf.Clamp(((float)north-Start)*.5f,0,(End-Start)*.5f);
            int i=Math.Min((int)u,1023),j=Math.Min((int)v,(End-Start)/2-1);
            float left=-344+i*(344f/Cells),right=left+344f/Cells;
            var a=new Row(Start+2*j);
            var b=new Row(Start+2*j+2);
            return Mathf.Lerp(Mathf.Lerp(a.Sample(left),a.Sample(right),u-i),
                Mathf.Lerp(b.Sample(left),b.Sample(right),u-i),v-j);
        }
    }
}
