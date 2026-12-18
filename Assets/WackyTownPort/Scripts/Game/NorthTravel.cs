using System;
using UnityEngine;
using WackyTown.Driving;
using WackyTown.Plush;
using WackyTown.Town;

namespace WackyTown.Game
{
    public sealed partial class TownView
    {
        Car traveler;
        int destinationNorth,placement;
        string arrival;
        double testSpeed,activeSpeed;
        internal bool BenchmarkWreck=>game.Player!=null && (game.Player.Sunk || game.Player.WreckT>0);
        internal double RoadError=>Math.Abs(game.Player.Pos.X-HighRoute.X(-game.Player.Pos.Z));

        // The speed probe follows the road using normal analog steering. It never replaces
        // the simulation or snaps to the centerline between placements.
        double ProbeSteer(double input)
        {
            if(!tourHolidayGas || activeSpeed==0) return input;
            Car c=game.Player;
            double lead=Math.Sign(activeSpeed)*17.0;
            double aim=Math.Atan2(HighRoute.X(-c.Pos.Z+lead)-c.Pos.X,-lead);
            return Math.Max(-1,Math.Min(1,-2.8*Math.Sin(aim-c.Heading)));
        }
        internal bool Traveling=>traveler!=null;
        internal double CurrentMph=>game.Player==null?0:Math.Abs(game.Player.Speed)*2.236936;

        internal void RequestNorth(int north,string label=null,double speed=0)
        {
            traveler=game.Player;
            placement=traveler.Placement;
            destinationNorth=north;
            arrival=label;
            testSpeed=speed;
            if(label!=null) Toast("Getting the road ready…");
        }

        void CancelNorth()
        {
            if(traveler==null) return;
            traveler=null;
            high?.CancelTravel();
        }

        void AdvanceNorth()
        {
            if(traveler==null) return;
            if(traveler!=game.Player || paused || resultsShown || traveler.Sunk ||
                traveler.WreckT>0 || placement!=traveler.Placement)
            {
                CancelNorth();
                return;
            }
            if(!high.PrepareTravel(destinationNorth)) return;
            PlaceNorth(destinationNorth,0,testSpeed<0);
            // Only the isolated benchmark supplies an initial velocity. Steering and
            // suspension from this point forward use normal Joyride physics.
            activeSpeed=testSpeed;
            if(testSpeed!=0)
            {
                double v=Math.Abs(testSpeed);
                traveler.Vel.Set(v*Math.Sin(traveler.Heading),0,v*Math.Cos(traveler.Heading));
            }
            if(arrival!=null) Toast(arrival);
            CancelNorth();
        }

        // The opt-in capture tour poses the real body and wheels together to inspect the floor.
        internal string undersideModel;
        void DrawUnderside(Car car)
        {
            var parts=CarPartsOf(undersideModel,null);
            double h=car.Pos.Y+(undersideModel=="sundae"?7.4:3.6);
            var pose=PlushMath.TRS(car.Pos.X,h,car.Pos.Z,0,0,Math.PI*.88);
            DrawCar(parts,pose,pose,0,0,false);
            Vector3 center=TownFrame.ToMatrix(pose).MultiplyPoint3x4(Vector3.zero);
            MountainCamera(center+new Vector3(-3.4f,3.9f,1.65f),center+Vector3.down*(undersideModel=="sundae"?1.1f:.7f));
        }
    }
}
