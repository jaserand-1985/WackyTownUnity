using System;
using System.Collections.Generic;
using UnityEngine;
using WackyTown.Plush;
using static WackyTown.Town.HighRoute;
using static WackyTown.Plush.PlushMath;

namespace WackyTown.Game
{
    // Geometry is authored with positive north, like the rest of the pass.
    internal sealed partial class HighArt
    {
        const string Ink="#251832", Plum="#633362", Dusk="#403052", Squash="#f47725",
            Teal="#59ebc8", Honey="#ffdf79", Violet="#ae67dd", Coral="#f48d9e";
        readonly List<Mesh> grove=new List<Mesh>();
        Mesh sleeper,chin,bat,wing,imp,ghost,rotor;
        float startled=-100;
        const int FlockSize=24;                           // the Hollow's floating creatures: the witches and the mint puffs
        GhostChase chase;                                 // the ghosts the car runs into, which hunt it (Hunt)
        bool hornHeard;                                   // a horn sounded near the Hollow since the last Hunt: the hunters flee
        readonly Vector3[] flock=new Vector3[FlockSize];  // where each floating creature is now, for Hunt
        void SaveGrove(string label)
        {
            grove.Add(Piece(label));
        }
        Mesh Piece(string name)
        {
            var mesh=TownFrame.ToMesh(b,"Hollow | "+name);
            b=new PlushBuilder {Far=true};
            return mesh;
        }
        void Puff(double x,double y,double s,double w,double h,double d,string c,bool pile=false)
        {
            var style=Felt(c);
            if(pile && !colors.TryGetValue("wool"+c,out style))
            {
                style=PlushStyle.Make(c,FabKind.Fleece,PatKind.None,null,SeamKind.Stitched);
                colors["wool"+c]=style;
            }
            b.Sphere(new SphereOpts{R=1,Sx=w,Sy=h,Sz=d,W=pile?20:b.Far?8:18,H=pile?14:b.Far?5:12,
                Gores=pile?6:0,Style=style,M=TRS(x,y,-s)});
        }
        void Lantern(double x,double y,double s,double r,int face=-1)
        {
            for(int i=0;i<8;i++)
            {
                double a=i*Math.PI/4;
                Puff(x+.53*r*Math.Sin(a),y+.75*r,s+.53*r*Math.Cos(a),r*.52,r*.82,r*.52,
                    i%2==0?Squash:"#d84c24");
            }
            Beam(x,y+1.64*r,s,.29*r,.62*r,.3*r,-.3,"#426338");
            for(int i=-1;i<=1;i+=2)
            {
                Ball(x+.36*r*i,y+.93*r,s+face*.97*r,.155*r,Honey,true);
                for(int j=0;j<3;j++)
                    Ball(x+i*(.08+j*.16)*r,y+(.43+j*j*.039)*r,s+face*(.98-j*.043)*r,.112*r,Honey,true);
            }
        }
        void Eye(double x,double y,double z,double r)
        {
            Puff(x,y,z,r*1.14,r*1.23,r*.77,Ink);
            var iris=PlushStyle.Make("#fff8d1",FabKind.Fleece,PatKind.Lamp,new[]{.44,1.42,0,0},SeamKind.None);
            b.Sphere(new SphereOpts{R=r,W=24,H=16,M=TRS(x,y,-z+.17*r),Style=iris});
            Puff(x,y-.04*r,z-.92*r,r*.68,r*.78,r*.26,"#268d91");
            Puff(x,y-.07*r,z-1.09*r,r*.51,r*.64,r*.21,"#171329");
            Ball(x-r*.19,y+.21*r,z-1.31*r,r*.19,Snow,true);
            Ball(x+r*.26,y-.31*r,z-1.28*r,r*.08,Snow,true);
        }
        void Creatures()
        {
            b.Far=false;
            // The lowest moving tuft clears the asphalt by more than a truck height.
            Puff(0,0,0,16,11.3,9,"#79469e",true);
            for(int i=0;i<22;i++)
            {
                double a=i*Math.PI/11;
                double dx=14.4*Math.Sin(a),dy=9.6*Math.Cos(a);
                Puff(dx,dy,-2,3.8,3.68,4.7,i%3==0?"#ae68ce":"#9555c2",true);
            }
            for(int i=-1;i<=1;i+=2)
            {
                for(int j=0;j<5;j++)
                    Puff(i*(11+j*1.17),7.1+j*1.85,-1.8,3.3-j*.61,2.45-j*.27,3.2-j*.55,j%2==0?Honey:Squash);
                Puff(i*10,-3.1,-7.5,2.6,1.2,1.1,Coral);
                Eye(i*5.3,1.9,-8.4,4.1);
                for(int k=0;k<3;k++) Ball(i*(1.4+k*.54),10.4+k*1.02,-4,1.6-k*.29,Violet);
            }
            Puff(0,-4.8,-7.6,6.8,3.35,1.94,Ink);
            Puff(0,-6.3,-9.22,3.7,1.46,.62,Coral);
            Puff(0,-1.7,-10.3,2,1.33,1.02,"#4d2555",true);
            for(int i=-1;i<=1;i+=2)
                Puff(3.9*i,-3.55,-9.45,.79,1.21,.52,Snow);
            sleeper=Piece("Bramble the gatekeeper");
            b.Far=false;
            for(int j=-5;j<=5;j++)
                Puff(1.56*j,.114*j*j,-6,2,2.3+.6*Math.Cos(j*3),2.2,j%2==0?"#bc7ed3":Violet,true);
            chin=Piece("yawning beard");

            Puff(0,0,0,1,.88,.84,Ink,true);
            for(int i=-1;i<=1;i+=2)
            {
                Skirt(.59*i,.34,0,.39,1.13,Plum);
                Ball(.4*i,.12,-.77,.24,Honey,true);
                Puff(.4*i,.1,-.98,.086,.15,.07,Ink);
                Puff(.2*i,-.42,-.72,.08,.2,.09,Snow);
            }
            bat=Piece("lint bat");
            for(int j=0;j<3;j++)
            {
                double x=.83*j;
                double[] P(double u,double v)=>new[]{u,v,0.0};
                Face(P(x,.18+j*.26),P(x+.87,.48+j*.26),P(x+.91,-.94+j*.36),P(x+.43,-.49+j*.36),Plum,true);
                Face(P(x,.18+j*.26),P(x+.43,-.49+j*.36),P(x+.27,-.68+j*.33),P(x,-.91+j*.35),Plum,true);
                Beam(x+.4,.33+j*.26,0,.96,.106,.11,.32,Violet);
            }
            wing=Piece("scalloped wing");
            for(int kind=0;kind<2;kind++)
            {
                b.Far=false;
                string coat=kind==0?"#50c6bb":"#fff0c9";
                Puff(0,0,0,1.45,1.65,1.21,coat,true);
                for(int j=0;j<11;j++)
                {
                    double a=j*Math.PI/5.5;
                    Puff(1.24*Math.Sin(a),1.37*Math.Cos(a),-.11,.53,.59,.65,coat,true);
                }
                for(int i=-1;i<=1;i+=2)
                {
                    Puff(i*1.68,-.42,-.27,.43,.69,.54,coat,true);
                    Puff(i*.62,-1.67,-.3,.61,.43,.73,kind==0?Plum:coat,true);
                    if(kind==0)
                    {
                        Skirt(i*.94,1.13,0,.49,1.46,Honey);
                        Puff(i*.48,.44,-1.05,.55,.64,.43,Snow);
                        Eye(i*.48,.41,-1.27,.395);
                    }
                    else Puff(i*.52,.36,-1.16,.26,.45,.21,Ink);
                    Puff(i*.95,-.17,-1.01,.29,.17,.15,Coral);
                }
                Puff(0,-.45,-1.16,.46,.35,.24,Ink);
                Puff(0,-.59,-1.35,.26,.14,.09,Coral);
                if(kind==0) imp=Piece("mint puff");
                else
                {
                    Puff(0,1.58,0,1.65,.21,1.52,Ink);
                    Skirt(0,1.64,0,1.06,2.45,Plum);
                    Skirt(0,1.72,0,1.12,.81,Squash);
                    Ball(0,4,0,.29,Honey,true);
                    ghost=Piece("mallow witch");
                }
            }
        }
        void Copse(System.Random rng,int start)
        {
            for(int i=0;i<94;i++)
            {
                int s=start+rng.Next(152),side=(i%2)*2-1;
                double x=X(s)+side*(i<32?rng.Next(16,41):rng.Next(40,204));
                if(Math.Abs(x)>327 || (Guard(s) && (Math.Abs(x-X(s))<39 || Bridge(s))) || Math.Abs(s-Yawn)<28 || s>9300 && Math.Abs(x)<129) continue;
                double h=rng.Next(10,31),y=pass.Height(x,s);
                string bark=i%2==0?"#433149":"#36273c";
                Box(x,y+.26*h,s,.069*h,.78*h,.07*h,bark);
                if(s<6310 || i%4==0)
                {
                    for(int j=0;j<3;j++)
                        Skirt(x,y+h*(.21+.19*j),s,h*(.285-.053*j),h*.46,
                            s<6160 && j==2?Snow:j==1?"#225659":"#18424b");
                }
                else
                {
                    for(int j=-1;j<=1;j+=2)
                    {
                        Beam(x+j*.11*h,y+h*.56,s,h*.054,h*.39,h*.05,-j*.77,bark);
                        Beam(x+j*.23*h,y+h*.75,s,h*.039,h*.22,h*.044,j*.21,bark);
                        if(i%6!=1)
                            Puff(x+j*.2*h,y+h*.82,s,.25*h,.21*h,.234*h,
                                i%5==0?"#9c415b":i%3==0?"#355669":"#593563");
                    }
                    if(i%6!=1) Puff(x,y+h*.97,s,.29*h,.28*h,.28*h,i%5==0?"#bf6246":"#30465c");
                    if(i%7==0)
                        for(int j=-1;j<=1;j+=2)
                            Ball(x+j*h*.023,y+h*.31,s-h*.038,.19,Honey,true);
                }
                if(i<32) town.AddCircle(x,-s,.035*h,y+h*.58,"tree");
            }
            // Clusters of bioluminescent toadstools along both verges.
            for(int i=0;i<9;i++)
            {
                int s=start+rng.Next(151);
                if(s>=9300 || Guard(s)) continue;
                double x=X(s)+(i%2==0?1:-1)*rng.Next(12,20);
                for(int j=0;j<3;j++)
                {
                    double u=x+j*1.66,n=s+j*1.2,y=pass.Height(u,n),r=(.8+rng.NextDouble())*(j==0?1.4:.68);
                    Puff(u,y+.47*r,n,r*.31,r*.98,r*.31,Cream);
                    Puff(u,y+1.4*r,n,r,.64*r,r,i%2==0?Violet:Squash);
                    for(int k=-1;k<=1;k++) Ball(u+.57*k*r,y+1.59*r,n-(k==0?.91:.73)*r,r*.136,k==0?Teal:Honey,true);
                }
            }
            SaveGrove("lantern woods "+start);
        }
        void Crossing(int c)
        {
            double x=X(c),y=Y(c);
            int half=Half(c);
            bool covered=c==Covered;
            for(int i=-1;i<=1;i+=2)
            {
                double u=x+9.38*i;
                for(int k=-half;k<=half;k+=8)
                {
                    int s=c+k;
                    double height=covered?7:3+24*Math.Pow(Math.Cos(k*Math.PI/(half*1.23)),2);
                    if(!covered && (k+half)%32==0) Box(u,y-96,s,2,192,3,Plum);
                    Box(u,y+height*.5,s,covered?1.2:.46,height,covered?1:.48,covered?Timber:Dusk);
                    if(covered)
                    {
                        Box(x,y+7.1,s,20,.68,.8,Timber);
                        Lit(u-i*.81,y+4.74,s,.64,1.08,.73);
                        if(k<half)
                        {
                            for(int j=-1;j<=1;j+=2)
                            {
                                double[] P(double z,double h)=>new[]{u,y+h,-s-z};
                                Face(P(0,3.94+j*2.65),P(0,4.48+j*2.65),
                                    P(8,4.48-j*2.65),P(8,3.94-j*2.65),Timber,true);
                            }
                        }
                    }
                    else
                    {
                        Ball(u,y+height,s,.78,(k+half)%16==0?Teal:Honey,true);
                        if(k<half)
                        {
                            double next=3+24*Math.Pow(Math.Cos((k+8)*Math.PI/(half*1.23)),2);
                            Face(new[]{u,y+height,-(double)s},new[]{u,y+height+1,-(double)s},
                                new[]{u,y+next+1,-s-8.0},new[]{u,y+next,-s-8.0},Plum,true);
                        }
                        if(Math.Abs(k)<40 && (k+half)%16==0) Box(x,y+height,s,19,1.16,1.24,Dusk);
                    }
                }
                if(covered)
                {
                    Beam(x+i*5.48,y+10,c,12.68,.84,102,-i*.437,Plum);
                    Beam(x+i*5.48,y+9.56,c,12.64,.23,102,-i*.437,Squash);
                    for(int k=0;k<6;k++) Box(x,y+7.28+k*.8,c+49*i,20-3.3*k,.86,1.3,Timber);
                    Board(x,y+8.51,c+51.8*i,13,1.93,"SLEEPY MILL",Plum);
                    Lantern(x+i*11,y,c-52,2.1);
                }
            }
            Flat(x,y*.32,c,240,half*.24,"#30848f");
            SaveGrove(covered?"Sleepy Mill crossing":"Firefly gorge");
        }
        void House(double x,double s,double w,double height,string wall,bool tower)
        {
            double y=Y(Hollow),r=w*.5;
            Box(x,y+height*.5,s,w,height,w,wall);
            town.AddBox(x-r,-s-r,x+r,-s+r,y+height,"building");
            Box(x,y+.62,s,w+.53,1.26,w+.56,Dusk);
            Box(x,y+height,s,w+1.7,.86,w+1.7,Ink);
            Box(x,y+height-.57,s,w+1.1,.32,w+1.1,Squash);
            for(int i=-1;i<=1;i+=2)
            {
                Box(x+i*r,y+height*.5,s,r*.064,height,w+.52,Dusk);
                for(int f=0;f<height/5-1;f++)
                    for(int j=-1;j<=1;j++)
                    {
                        double h=y+3.3+f*5,a=j*w*.31;
                        if(f==0 && j==0)
                        {
                            Box(x,y+2.45,s+i*r,3.35,4.9,.64,Ink);
                            Lit(x,y+4.2,s+i*(r+.36),2.1,.59,.31);
                            Box(x,y+5.12,s+i*(r+.57),5,.56,2.36,Plum);
                            continue;
                        }
                        Lit(x+a,h,s+i*r,2.3,2.99,.52);
                        Lit(x+i*(r+.28),h,s+a,.34,2.99,2.32);
                        Box(x+a,h,s+i*(r+.31),.21,3.2,.15,Dusk);
                        Box(x+a,h+.45,s+i*(r+.34),2.6,.2,.2,Dusk);
                        Box(x+i*(r+.49),h,s+a,.23,3.25,.21,Dusk);
                        Box(x+i*(r+.49),h+.45,s+a,.23,.22,2.64,Dusk);
                    }
            }
            if(tower)
            {
                Skirt(x,y+height,s,w*.87,w*1.21,Ink);
                Skirt(x,y+height+w*.33,s,w*.65,w*1.12,Plum);
                Skirt(x,y+height+w*.81,s,w*.42,w*.95,Ink);
                Ball(x,y+height+w*1.76,s,.81,Honey,true);
            }
            else
            {
                for(int i=-1;i<=1;i+=2)
                {
                    Beam(x+i*r*.59,y+height+r*.51,s,r*1.66,1.28,w+2.1,-i*.76,Ink);
                    for(int j=0;j<7;j++)
                        Box(x,y+height+j*r/7,s+i*(r-.3),w*(1-j/7.0),r*.164,.73,wall);
                }
                Puff(x,y+height+r*.37,s-r-.24,1.83,1.83,.51,Ink);
                Ball(x,y+height+r*.37,s-r-.55,1.3,Honey,true);
                Box(x+r*.67,y+height+r*.65,s+2,1.53,r,1.71,Dusk);
            }
        }
        void BuildHollow()
        {
            chase=new GhostChase(FlockSize);
            var random=new System.Random(8351);
            foreach(int n in new[]{6124,6942,7782,8618}) ElevationMarker(n);
            Gate(5902,"FRIGHTLIGHT HOLLOW  2.5 MI","CHRISTMAS TOWN");
            Gate(7238,"FIREFLY GORGE","MOTHWING TUNNEL");
            Gate(8122,"HONK FOR BATS","FIREFLY GORGE");
            SaveGrove("mountain signs");
            for(int s=5910;s<9630;s+=152) Copse(random,s);
            Crossing(Ravine);
            Crossing(Covered);
            for(int i=-1;i<=1;i+=2)
            {
                double u=X(Yawn)+15.83*i,y=Y(Yawn);
                Puff(u,y+6,Yawn,6.1,12,8,Plum,true);
                Puff(u,y+2.6,Yawn-6,6,4,5.5,"#874ab4",true);
                for(int j=-1;j<=1;j++) Puff(u+j*2.6,y+1.9,Yawn-10,1.43,1.86,2,Coral,true);
                town.AddCircle(u,-Yawn,5.93,y+15,"building");
                for(int j=-3;j<=3;j++)
                {
                    double x=X(Yawn)+i*(12+3.9*Math.Abs(j));
                    int s=Yawn-25+j*4;
                    Lantern(x,pass.Height(x,s),s,1.24+.24*(j+3));
                }
            }
            SaveGrove("the great paws");
            double ground=Y(Hollow);
            for(int i=-2;i<=2;i++)
            {
                if(i!=0) Flat(54*i,ground+.06,Hollow,14,230,RoadInk);
                Flat(0,ground+.09,Hollow+54*i,230,14,RoadInk);
                for(int j=-2;j<=2;j++)
                    for(int q=-4;q<=4;q+=2) Flat(54*j+q,ground+.115,Hollow+54*i-9,1,2.31,Cream);
            }
            for(int side=-1;side<=1;side+=2)
            {
                Box(side*10,ground+6.6,9312,1.21,13.2,1.21,Ink);
                Box(side*9.2,ground+10.6,9312,2.3,2.56,.26,Squash);
                town.AddCircle(side*10,-9312,.64,ground+13.2,"post");
                Skirt(side*10,ground+13,9312,2.24,5.2,Plum);
                Ball(side*10,ground+18.2,9312,.8,Honey,true);
                Lantern(side*11,ground,9309,2.35);
                for(int k=0;k<6;k++) Ball((.8+k*1.62)*side,ground+7.41+.027*k*k,9311,.38,k%2==0?Teal:Honey,true);
            }
            Board(0,ground+10.6,9312,17.6,3.35,"FRIGHTLIGHT HOLLOW",Plum,"CHRISTMAS TOWN");
            // Dipped fairy lights hang well above street level, anchored at curbside posts.
            for(int row=0;row<4;row++)
            {
                int s=Hollow-90+54*row;
                for(int i=-1;i<=1;i+=2)
                {
                    Box(i*10,ground+5.3,s,.31,10.6,.31,Ink);
                    Ball(i*10,ground+10.8,s,.47,Honey,true);
                    town.AddCircle(i*10,-s,.18,ground+10.8,"post");
                }
                for(int x=-10;x<10;x++)
                {
                    double h=ground+7.63+.029*x*x;
                    Beam(x+.5,h+.029*(x+.5),s,1.19,.085,.12,Math.Atan(.058*(x+.5)),Ink);
                    if(x%2==0)
                    {
                        Box(x,h-.23,s,.071,.46,.07,Ink);
                        Ball(x,h-.56,s,.314,(x+row)%3==0?Teal:x%4==0?Coral:Honey,true);
                    }
                }
            }
            SaveGrove("town gateway");
            string[] paint={"#7f4586","#376778","#b2554c","#704771","#477265"};
            for(int i=-2;i<2;i++)
                for(int j=-2;j<2;j++)
                {
                    int x=i*54+27,s=Hollow+j*54+27;
                    Box(x,ground+.09,s,39.78,.18,39.78,"#927288");
                    House(x,s,random.Next(15,22),random.Next(2,5)*5+1,paint[random.Next(5)],(i+j)%2==0);
                    for(int side=-1;side<=1;side+=2)
                    {
                        int u=x+16*side;
                        Box(u,ground+3,s+17,.32,6,.32,Ink);
                        Ball(u,ground+6,s+17,.78,side==1?Teal:Honey,true);
                        Lantern(u,ground+.18,s-16,1.06+.65*random.NextDouble());
                        if(j<1) Lantern(u-2*side,ground+.18,s-16,.73);
                        if(j==-2)
                        {
                            Box(u,ground+.4,s-10,.29,.8,.32,Ink);
                            Skirt(u,ground+.3,s-10,1.68,5.65,Plum);
                        }
                    }
                    SaveGrove("patchwork court "+i+" "+j);
                }
            // Off the north end of Main Street, leave the cross street clear for turning.
            House(0,9575,29,26,"#703d6f",false);
            for(int i=-1;i<=1;i+=2) House(22*i,9574,14,35+4*i,"#534064",true);
            Board(0,ground+9,9559,18,3.2,"MIDNIGHT MANOR",Ink);
            SaveGrove("Midnight Manor");
            for(int j=0;j<8;j++)
            {
                double a=j*Math.PI/4;
                Beam(Math.Sin(a)*6,Math.Cos(a)*6,0,.55,12,.5,-a,Timber);
                Beam(Math.Sin(a)*10,Math.Cos(a)*10,0,1.7,5.1,.68,-a,j%2==0?Coral:Squash);
                Ball(Math.Sin(a)*12.5,Math.Cos(a)*12.5,0,.51,Honey,true);
            }
            Puff(0,0,0,1.55,1.55,1.1,Honey);
            rotor=Piece("windmill");
            Creatures();
        }

        public void Honk(float time,float north)
        {
            if(Mathf.Abs(north-Yawn)<132 || Mathf.Abs(north-Hollow)<182)
                { startled=time; hornHeard=true; }
        }
        void DrawHollow(Material mat,float t,float north)
        {
            foreach(var mesh in grove)
            {
                var bounds=mesh.bounds;
                if(bounds.min.z<north+810 && bounds.max.z>north-810)
                    Graphics.DrawMesh(mesh,Matrix4x4.identity,mat,0);
            }
            float ago=t-startled;
            float scare=Mathf.SmoothStep(0,1,ago*1.8f)*(1-Mathf.SmoothStep(0,1,(ago-1.6f)*.6f));
            void Show(Mesh part,Vector3 pos,Quaternion rotation,float scale=1)
                =>Graphics.DrawMesh(part,Matrix4x4.TRS(pos,rotation,Vector3.one*scale),mat,0);
            void Swarm(Vector3 center,int count)
            {
                for(int j=0;j<count;j++)
                {
                    float a=t*(.54f+j*.04f)+j*2.4f;
                    float radius=9+scare*19;
                    var p=center+new Vector3(Mathf.Cos(a)*radius,2*Mathf.Sin(3*a)+scare*(7+j),Mathf.Sin(a)*radius*.6f);
                    var rot=Quaternion.Euler(0,30*Mathf.Cos(a),9*Mathf.Sin(a*2));
                    Show(bat,p,rot);
                    for(int i=-1;i<=1;i+=2)
                    {
                        float flap=40*Mathf.Sin(t*12+j)+(scare*23);
                        Show(wing,p+rot*Vector3.right*(i*.64f),rot*Quaternion.Euler(0,i<0?180:0,flap));
                    }
                }
            }
            if(Math.Abs(north-Yawn)<560)
            {
                Vector3 root=new Vector3((float)X(Yawn),(float)Y(Yawn),Yawn);
                float awake=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(40,144,Math.Abs(north-Yawn)));
                float breath=.48f*Mathf.Sin(1.65f*t);
                Show(sleeper,root+Vector3.up*(21.4f+breath+2.6f*awake),Quaternion.Euler(0,0,2*Mathf.Sin(t)));
                Show(chin,root+Vector3.up*(11.83f+breath+2*awake+scare),Quaternion.identity);
                Swarm(root+new Vector3(0,9.6f,-22),9);
            }
            if(Math.Abs(north-Hollow)>600) return;
            float y=(float)Y(Hollow);
            Show(rotor,new Vector3(-27,y+19,Hollow-92.6f),Quaternion.Euler(0,0,t*17));
            Swarm(new Vector3(0,y+15,Hollow+32),6);
            int shown=ScenicGraphics.Tier=="low"?16:24;
            for(int j=0;j<FlockSize;j++)
            {
                bool hunting=chase.StateOf(j)!=GhostChase.State.Home;
                if(!hunting && j>=shown) continue;
                Vector3 home=FlockAt(j,t,y,out bool witch,out int side,out float a,out float jump);
                if(hunting)
                {
                    Show(witch?ghost:imp,chase.PositionOf(j),Quaternion.Euler(0,side*42+Mathf.Sin(a)*23,Mathf.Sin(a)*9));
                    continue;
                }
                if(Mathf.Abs(north-home.z)>260) continue;
                Show(witch?ghost:imp,home+Vector3.up*(scare*2),
                    Quaternion.Euler(0,side*42+Mathf.Sin(a)*23,Mathf.Sin(a)*9));
            }
        }
        // Creature j of the Hollow's flock at the scenery time t, over the street at height y, with no scare: a witch (every third creature)
        // floats higher and bobs, and a mint puff hops. DrawHollow and Hunt both use it, so a ghost that hunts starts from where it was drawn.
        static Vector3 FlockAt(int j,float t,float y,out bool witch,out int side,out float a,out float jump)
        {
            a=t*1.9f+j*2.54f;
            side=j%2==0?1:-1;
            float x=(j<16?12:66)*side;
            float z=Hollow+(j/2%8-3.5f)*27+Mathf.Sin(a*.46f)*1.45f;
            witch=j%3==0;
            jump=witch?1.53f+.64f*Mathf.Sin(a):.57f*Mathf.Abs(Mathf.Sin(a));
            return new Vector3(x,y+2.48f+jump,z);
        }

        // Where a creature that is not shown sits: far off, so that it is never near the car.
        static readonly Vector3 FarAway=new Vector3(1e6f,0,1e6f);

        // The ghosts the car runs into hunt it, and the horn scares the hunters off (GhostChase). Called each frame of the drive, with the
        // scenery clock, and the car's base, nose and speed in Unity's frame. Returns the moans to sound this frame.
        public int Hunt(float dt,float time,Vector3 car,Vector3 forward,float speed)
        {
            if(chase==null) return 0;
            if(hornHeard)
            {
                chase.Startle(car);
                hornHeard=false;
            }
            float y=(float)Y(Hollow);
            int shown=ScenicGraphics.Tier=="low"?16:24;
            for(int j=0;j<FlockSize;j++)
                flock[j]=j<shown?FlockAt(j,time,y,out _,out _,out _,out _):FarAway;
            return chase.Update(dt,car,forward,speed,flock);
        }

        public void ResetGhosts()
        {
            chase?.Reset();
            hornHeard=false;
        }

        void ReleaseHollow()
        {
            foreach(var mesh in grove) EastValley.Free(mesh);
            foreach(var mesh in new[]{sleeper,chin,bat,wing,imp,ghost,rotor}) EastValley.Free(mesh);
        }
    }
}
