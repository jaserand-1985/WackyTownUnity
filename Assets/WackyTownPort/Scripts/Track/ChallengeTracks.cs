using System;
using WackyTown.Plush;
using static WackyTown.Plush.PlushMath;

namespace WackyTown.Tracks
{
    public static class ChallengeTracks
    {
        public const string Needle="needledrop",Orbit="orbitshift";
        static PieceData Run(float len,float pitch=0,bool pad=false,float width=8)=>
            new PieceData{len=len,hasPitch=true,pitch=pitch,pad=pad,hasHw=true,hw=width};
        static PieceData Bank(float degrees,float radius,float tilt,float pitch=0)=>
            new PieceData{t="T",ang=degrees,r=radius,bank=tilt,hasPitch=true,pitch=pitch};
        static PieceData Gap(float len,float v)=>new PieceData{t="G",len=len,v=v,hasHw=true,hw=10};
        static PieceData Loop(float radius,float shift)=>new PieceData{t="L",r=radius,shift=shift};
        static PieceData Gate()=>new PieceData{t="CP"};
        static PieceData Finish()=>new PieceData{t="FIN"};

        // A decreasing-radius descent followed by a second, tighter pair of opposing banks.
        public static TrackData NeedleDrop()=>new TrackData{
            id=Needle,name="Needle Drop",theme="canyon",at=new float[]{-300,85,11250},hw=7.8f,rails=true,
            pieces=new[]{
                Run(146),Bank(112,108,33,-10),Run(74),Gate(),
                Bank(-155,83,39),Run(108,0,true),Loop(16,21),Run(90),Gate(),
                Run(90),Run(36,7),Gap(26,39),Run(128,0,false,10),
                Bank(133,88,38,-6),Run(71),Gate(),Bank(-137,78,42),
                Run(95,0,true),Run(34,7),Gap(32,43),Run(134,0,false,10),
                Bank(76,100,30),Run(68),Finish(),Run(180)
            }
        };

        // Two offset inversions share a runway, then cross the gap and line up a return loop.
        public static TrackData OrbitShift()=>new TrackData{
            id=Orbit,name="Orbit Shift",theme="space",at=new float[]{250,48,11260},hw=8,rails=true,
            pieces=new[]{
                Run(155),Bank(-84,122,31),Run(84),Gate(),
                Run(112,0,true),Loop(16,20),Run(74,0,true),Loop(15,-22),Run(92),Gate(),
                Bank(136,96,37),Run(116,0,true),Run(38,8),Gap(34,43),Run(140,0,false,10),
                Bank(-102,87,38),Run(94),Gate(),Bank(96,80,40),
                Run(124,0,true),Loop(16,21),Run(65),Gate(),
                Run(92),Run(32,6),Gap(24,39),Run(142,0,false,10),Finish(),Run(180)
            }
        };

        // Pillowy beacons belong to the landmark mesh and never participate in collision.
        public static void Decorate(StuntLandmarks landmarks,TrackPath path,bool space)
        {
            var b=landmarks.Builder;
            var bright=PlushStyle.Make(space?"#9bffed":"#ffdc61",FabKind.Satin,PatKind.Lamp,
                new[]{.35,1.45,0,0},SeamKind.Stitched);
            var dark=PlushStyle.Make(space?"#8f66ff":"#de3958",FabKind.Cord,seam:SeamKind.Stitched);
            var thread=PlushStyle.Make(space?"#ff9052":"#19cfc5",FabKind.Knit,seam:SeamKind.Stitched);
            void Beacon(int i,int side)
            {
                double yaw=path.Yaw[i];
                double[] At(double u,double y,double tilt=0)=>TRS(path.P[i*3]+u*Math.Cos(yaw),
                    path.P[i*3+1]+y,path.P[i*3+2]-u*Math.Sin(yaw),yaw,0,tilt);
                void Band(double[] m,double w,double h,double d,PlushStyle style)=>
                    b.Box(new BoxOpts{W=w,H=h,D=d,R=.35,Seg=3,Style=style,M=m,Bottom=true});
                double rx=space?16:13,ry=space?16:21;
                for(int j=0;j<32;j++)
                {
                    double a=2*Math.PI*j/32;
                    double dx=rx*Math.Cos(a),dy=ry*Math.Sin(a);
                    Band(At(rx*Math.Sin(a),3+ry*Math.Cos(a),Math.Atan2(-dy,dx)),
                        Math.Sqrt(dx*dx+dy*dy)*.206,1.7,2.25,j%4==0?bright:dark);
                }
                if(space)
                {
                    var planet=PlushStyle.Make(i%2==0?"#ff8051":"#57cedf",FabKind.Knit,seam:SeamKind.Stitched);
                    b.Sphere(new SphereOpts{R=12,W=24,H=18,Gores=8,Style=planet,M=At(45*side,23)});
                    b.Sphere(new SphereOpts{R=4.4,W=16,H=10,Style=bright,M=At(25*side,37)});
                    for(int k=0;k<6;k++)
                    {
                        double u=(20+8*k)*-side,y=14+3*k+7*Math.Sin(4*k+i);
                        Band(At(u,y,.25),.64,4.1,.64,bright);
                        Band(At(u,y,.25),3.25,.64,.64,bright);
                    }
                    for(int j=0;j<36;j++)
                    {
                        double a=2*Math.PI*j/36;
                        var m=PlushMath.Mul(At(45*side,23,.36*side),TRS(18*Math.Sin(a),0,18*Math.Cos(a),a));
                        Band(m,3.34,1.1,2.7,j%3==0?bright:dark);
                    }
                }
                else
                {
                    // Giant thread spools rise alongside the road. Keep a wide clear corridor.
                    foreach(int sign in new[]{-1,1})
                    {
                        double top=sign==side?19:6, h=path.P[i*3+1]+top;
                        double x=sign*43;
                        void Drum(double y,double r,double length,PlushStyle fabric)=>
                            b.Cyl(new CylOpts{R=r,H=length,N=18,RR=.7,Seg=5,Style=fabric,CapBottom=fabric,M=At(x,y)});
                        Drum(top-h/2,10,h,sign==side?thread:dark);
                        for(int j=0;j<5;j++) Drum(top-4-j*4,10.5,1.35,j==2?bright:sign==side?thread:dark);
                        Drum(top,14,3,bright);
                        Drum(top+2,4,3,dark);
                        Drum(top-24,14,3,bright);
                        landmarks.Footprints.Add(new[]{path.P[3*i]+x*Math.Cos(yaw),path.P[3*i+2]-x*Math.Sin(yaw),15.0});
                    }
                    foreach(int sign in new[]{-1,1})
                    {
                        Band(At(14*sign,6),2,26,2,bright);
                        for(int j=0;j<7;j++) Band(At(14*sign,2+2*j,.36*sign),3,1.32,3,thread);
                    }
                }
            }
            Beacon(84,1);
            foreach(var gap in path.Gaps) Beacon((int)gap.S+(int)gap.Len+53,-1);
            Beacon((int)path.Finish-28,1);
        }
    }
}
