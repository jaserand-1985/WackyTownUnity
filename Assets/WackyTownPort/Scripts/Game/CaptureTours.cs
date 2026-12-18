using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using WackyTown.Tracks;

namespace WackyTown.Game
{
    // Diagnostic screenshot and audio tour runners for standalone builds, split from FrontEnd.cs.
    public sealed partial class FrontEnd
    {
        // A silent visual regression run with an in-memory bank. No car, course or time preferences are written.
        internal static string GraphicsTourFolder()
        {
            if (Application.isEditor) return null;
            string[] args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-graphicsShots");
            return i >= 0 && i + 1 < args.Length && !string.IsNullOrWhiteSpace(args[i + 1]) ? args[i + 1] : null;
        }

        void CheckScreen(string name)
        {
            Debug.Log($"[Display test] {name} {UnityEngine.Screen.fullScreenMode} {UnityEngine.Screen.width}x{UnityEngine.Screen.height}");
            Shot(name);
        }

        void StartGraphicsTour(string folder)
        {
            AudioListener.pause = true;
            Application.runInBackground = true;
            shotFolder = folder;
            car = "jumper";
            stuntTab = false;
            tour = new (double, Action)[]
            {
                (5.5, () => view.SetTimeOfDay("day")),
                (1.0, () => Shot("01-title")),
                (0.3, () => PickMode("joyride")),
                (1.8, () => Shot("02-garage")),
                (0.3, () => Launch()),
                (2.4, () => Shot("03-opening")),
                (3.0, () => Shot("04-day")),
                (0.3, () => view.SetTimeOfDay("sunset")),
                (1.0, () => Shot("05-sunset")),
                (0.3, () => view.SetTimeOfDay("night")),
                (1.0, () => Shot("06-night")),
                (0.3, () => { ToTitle(); view.SetTimeOfDay("day"); PickMode("race"); PickCourse(0); Launch(); }),
                (1.7, () => Shot("07-grid")),
                (2.4, () => Shot("08-go")),
                (2.0, () => Shot("09-race")),
                (0.3, () => { ToTitle(); stuntTab = true; PickMode("race"); PickCourse(0); Launch(); }),
                (4.5, () => Shot("10-park")),
                (0.3, () => ToTitle()),
                (1.5, () => Shot("11-return")),
                (1.0, () => { Debug.Log("Wacky Town: graphics tour complete."); Application.Quit(); })
            };
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-valleyShots") >= 0)
            {
                tour = new (double, Action)[]
                {
                    (5.5, () => { view.SetTimeOfDay("day"); PickMode("joyride"); }),
                    (1, () => Launch()),
                    (1.6, () => view.ValleyShot(316)),
                    (1.7, () => Shot("01-gate")),
                    (.25, () => view.ValleyShot(375)),
                    (1.2, () => Shot("02-approach")),
                    (.25, () => view.ValleyShot(419)),
                    (1.2, () => Shot("03-mill")),
                    (.25, () => view.ValleyShot(566)),
                    (1.2, () => Shot("04-turnaround")),
                    (.25, () => view.ValleyShot(422,true)),
                    (1, () => Shot("05-driver")),
                    (.25, () => view.ValleyShot(453,true,true)),
                    (.59, () => Shot("06-steering")),
                    (.25, () => { view.SetTimeOfDay("night"); view.ValleyShot(404,true); }),
                    (1, () => Shot("07-night")),
                    (.25, () => { view.SetTimeOfDay("day"); view.ValleyOverlook(false); }),
                    (1, () => Shot("08-valley")),
                    (.25, () => { view.SetTimeOfDay("sunset"); view.ValleyOverlook(true); }),
                    (1, () => Shot("09-river")),
                    (.3, () => { ToTitle(); view.SetTimeOfDay("day"); stuntTab=true; PickMode("race"); PickCourse(0); Launch(); }),
                    (1.3, () => view.chase.PressCamera()),
                    (.3, () => view.chase.PressCamera()),
                    (.3, () => view.chase.PressCamera()),
                    (2.6, () => Shot("10-track")),
                    (.25, () => view.chase.PressCamera()),
                    (1, () => Shot("11-chase")),
                    (.3, () => ToTitle()),
                    (.85, () => { Debug.Log("Wacky Town: graphics tour complete."); Application.Quit(); })
                };
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-sceneryShots") >= 0)
            {
                void Circuit(int index)
                {
                    ToTitle();
                    view.SetTimeOfDay("day");
                    stuntTab=true;
                    PickMode("race");
                    PickCourse(index);
                    Launch();
                }
                tour = new (double,Action)[]
                {
                    (5.5,()=>{ view.SetTimeOfDay("day"); PickMode("joyride"); }),
                    (.6,()=>Launch()),
                    (1.2,()=>view.ValleyShot(379)),
                    (1.2,()=>Shot("01-valley-road")),
                    (.25,()=>view.ValleyShot(439,true)),
                    (2.3,()=>Shot("02-cockpit")),
                    (.25,()=>view.SceneryShot(2)),
                    (.75,()=>Shot("03-meadow")),
                    (.25,()=>view.SceneryShot(0)),
                    (.8,()=>Shot("04-hills")),
                    (.25,()=>view.SceneryShot(1)),
                    (.75,()=>Shot("05-water")),
                    (.25,()=>view.SetTimeOfDay("sunset")),
                    (.9,()=>Shot("06-sunset")),
                    (.25,()=>{view.SetTimeOfDay("day");view.SceneryShot(-1);}),
                    (.84,()=>Shot("12-riverfront")),
                    (.25,()=>Circuit(0)),
                    (1.3,()=>view.SceneryShot(3)),
                    (.65,()=>Shot("07-loom")),
                    (.25,()=>view.SceneryShot(4)),
                    (.7,()=>Shot("08-park")),
                    (.25,()=>Circuit(6)),
                    (1.25,()=>view.SceneryShot(3)),
                    (.7,()=>Shot("09-forest")),
                    (.25,()=>Circuit(11)),
                    (1.25,()=>view.SceneryShot(4)),
                    (.7,()=>Shot("10-beach")),
                    (.25,()=>Circuit(10)),
                    (3.9,()=>Shot("11-snow")),
                    (.3,()=>ToTitle()),
                    (.8,()=>{ Debug.Log("Wacky Town: graphics tour complete."); Application.Quit(); })
                };
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-westShots") >= 0)
            {
                tour = new (double,Action)[]
                {
                    (5.5,()=>{view.SetTimeOfDay("day"); PickMode("joyride");}),
                    (.6,()=>Launch()),
                    (1.3,()=>view.WestShot(318)),
                    (1.4,()=>Shot("01-west")),
                    (.26,()=>view.WestShot(407)),
                    (1,()=>Shot("02-summit")),
                    (.26,()=>view.WestShot(474,true)),
                    (.9,()=>Shot("03-tunnel")),
                    (.26,()=>view.WestShot(591)),
                    (1,()=>Shot("04-trestle")),
                    (.26,()=>view.WestOverlook(0)),
                    (.85,()=>Shot("05-cascade")),
                    (.26,()=>view.WestOverlook(1)),
                    (.8,()=>Shot("06-falls")),
                    (.26,()=>view.WestShot(712)),
                    (.9,()=>Shot("07-descent")),
                    (.26,()=>view.WestOverlook(3)),
                    (.85,()=>Shot("08-lower")),
                    (.26,()=>view.WestShot(1008)),
                    (1,()=>Shot("09-arrival")),
                    (.26,()=>view.WestShot(1142)),
                    (1,()=>Shot("10-street")),
                    (.26,()=>view.WestOverlook(2)),
                    (.82,()=>Shot("11-town")),
                    (.26,()=>{view.SetTimeOfDay("sunset");view.WestOverlook(4);}),
                    (.86,()=>Shot("12-clock")),
                    (.26,()=>{view.SetTimeOfDay("night");view.WestShot(836,true,true);}),
                    (1,()=>Shot("13-night")),
                    (.26,()=>{view.SetTimeOfDay("day");view.WestShot(382,false,true);}),
                    (.95,()=>Shot("14-return")),
                    (.26,()=>view.ValleyShot(377)),
                    (.95,()=>Shot("15-east")),
                    (.4,()=>ToTitle()),
                    (.7,()=>{Debug.Log("Wacky Town: graphics tour complete.");Application.Quit();})
                };
            }
            if(Array.IndexOf(Environment.GetCommandLineArgs(), "-breezeShots")>=0)
            {
                tour=new (double,Action)[]
                {
                    (5.3,()=>{view.SetTimeOfDay("day");PickMode("joyride");Launch();}),
                    (1.0,()=>{view.CoastShot(1720);view.HarborShot(0);}),
                    (.55,()=>Shot("01-bay")),
                    (2.1,()=>Shot("02-bay")),
                    (.22,()=>view.HarborShot(1)),
                    (.54,()=>Shot("03-sail")),
                    (2.05,()=>Shot("04-sail")),
                    (.22,()=>view.HarborShot(4)),
                    (.6,()=>Shot("05-palms")),
                    (1.83,()=>Shot("06-palms")),
                    (.25,()=>{view.SetTimeOfDay("sunset");view.HarborShot(3);}),
                    (.66,()=>Shot("07-dusk")),
                    (.28,()=>{view.SetTimeOfDay("night");view.HarborShot(2);}),
                    (.61,()=>Shot("08-beacon")),
                    (1.49,()=>Shot("09-beacon")),
                    (1.3,()=>Shot("10-beacon")),
                    (.27,()=>view.HarborShot(3)),
                    (.7,()=>Shot("11-night")),
                    (.26,()=>{view.SetTimeOfDay("day");view.HarborShot(5);}),
                    (.61,()=>Shot("12-mill")),
                    (.34,()=>ToTitle()),
                    (.4,()=>{Debug.Log("Wacky Town: graphics tour complete.");Application.Quit();})
                };
            }
            if(Array.IndexOf(Environment.GetCommandLineArgs(), "-mixShots")>=0)
            {
                tour=new (double,Action)[] {
                    (5.3,()=>{view.SetTimeOfDay("day");car="hotdog";PickMode("joyride");Launch();}),
                    (.67,()=>view.PrepareDashboard(1620)),
                    (1.2,()=>view.MixStart()),
                    (.84,()=>view.MixHorn(false)),
                    (.14,()=>{view.CheckDashboard(1);Shot("idle");}),
                    (1.30,()=>view.MixHorn(true)),
                    (.16,()=>view.CheckDashboard(1)),
                    (2.20,()=>view.MixHorn(true)),
                    (.15,()=>{view.CheckDashboard(1);Shot("accelerating");}),
                    (1.33,()=>view.MixFinish(shotFolder)),
                    (.33,()=>ToTitle()),
                    (.45,()=>{Debug.Log("Wacky Town: graphics tour complete.");Application.Quit();})};
            }
            if(Array.IndexOf(Environment.GetCommandLineArgs(), "-clearShots")>=0)
            {
                var steps=new List<(double,Action)>();
                steps.Add((5.3,()=>{view.SetTimeOfDay("day");stuntTab=true;}));
                foreach(string type in new[]{"hotdog","sundae"})
                {
                    steps.Add((.4,()=>{car=type;PickMode("race");PickCourse(0);Launch();}));
                    steps.Add((1.16,()=>view.chase.PressCamera()));
                    steps.Add((.26,()=>view.chase.PressCamera()));
                    steps.Add((.26,()=>view.chase.PressCamera()));
                    steps.Add((3.3,()=>{view.CheckGrid(true);view.TapDashboard(2);}));
                    steps.Add((.13,()=>{view.CheckDashboard(2);view.CheckParticles(true);Shot(type+"-burst");}));
                    steps.Add((.2,()=>{view.CheckParticles(true);Shot(type+"-moving");}));
                    steps.Add((.13,()=>view.chase.PressCamera()));
                    steps.Add((.16,()=>{view.CheckParticles(false);Shot(type+"-chase");}));
                    steps.Add((.42,()=>ToTitle()));
                }
                steps.Add((.42,()=>{Debug.Log("Wacky Town: graphics tour complete.");Application.Quit();}));
                tour=steps.ToArray();
            }
            if(Array.IndexOf(Environment.GetCommandLineArgs(), "-signalShots")>=0)
            {
                tour=new (double,Action)[]{
                    (3,()=>{view.SetTimeOfDay("day");view.WeatherShot("clear",0);PickMode("joyride");Launch();}),
                    (1.5,()=>view.SignalShot(9.2,true)),
                    (2.6,()=>Shot("01-red-queue")),
                    (.3,()=>view.MountainCamera(new Vector3(-7,5,-11),new Vector3(7,5,-7))),
                    (.45,()=>Shot("02-red")),
                    (.25,()=>view.SignalShot(17.1)),(.4,()=>Shot("03-clearance")),
                    (.75,()=>Shot("04-green")),
                    (.2,()=>view.MountainCamera(new Vector3(-23,7,-12),new Vector3(5,2,-4))),
                    (2.7,()=>Shot("05-moving")),
                    (.25,()=>{view.SignalShot(6.1);view.MountainCamera(new Vector3(-7,5,-11),new Vector3(7,5,-7));}),
                    (.55,()=>Shot("06-amber")),
                    (.45,()=>{Debug.Log("Wacky Town: graphics tour complete.");Application.Quit();})
                };
            }
            if(Array.IndexOf(Environment.GetCommandLineArgs(), "-weatherShots")>=0)
            {
                tour=new (double,Action)[]{
                    (3,()=>{view.SetTimeOfDay("cycle");view.WeatherShot("changing",0);PickMode("joyride");Launch();}),
                    (1.6,()=>view.PlaceNorth(316)),(.65,()=>Shot("01-day")),
                    (.2,()=>view.WeatherShot("changing",91)),(.9,()=>Shot("02-clouds")),
                    (.2,()=>view.WeatherShot("changing",130)),(1.4,()=>Shot("03-rain")),
                    (.2,()=>view.PlaceNorth(596)),(.8,()=>Shot("04-tunnel")),
                    (.2,()=>view.PlaceNorth(2845)),(1.85,()=>Shot("05-snow")),
                    (.2,()=>view.PlaceNorth(3920)),(2,()=>Shot("06-summit")),
                    (.2,()=>{view.WeatherShot("clear",278);view.PlaceNorth(1810);}),(.8,()=>Shot("07-sunset")),
                    (.2,()=>view.WeatherShot("clear",415)),(.7,()=>Shot("08-night")),
                    (.2,()=>{view.WeatherShot("storm",415);view.PlaceNorth(965);}),(.95,()=>Shot("09-night-rain")),
                    (.2,()=>view.WeatherShot("clear",7)),(.65,()=>Shot("10-clear")),
                    (.5,()=>{Debug.Log("Wacky Town: graphics tour complete.");Application.Quit();})
                };
            }
            if(Array.IndexOf(Environment.GetCommandLineArgs(), "-boreShots")>=0)
            {
                var pass=new List<(double,Action)> { (4,()=>{view.SetTimeOfDay("day"); PickMode("joyride"); Launch();}) };
                void Approach(int s,bool reverse,int offset)
                {
                    string name=(reverse?"02-south-":"01-north-")+s+"-"+(offset+3);
                    pass.Add((.16,()=>view.PlaceNorth(s,offset,reverse)));
                    pass.Add((.44,()=>Shot(name)));
                }
                foreach(int s in new[]{316,386,435,460,480,500,520,540,566,612,660})
                    Approach(s,false,0);
                foreach(int s in new[]{660,612,580,562,540,520,500,480,460,435,360})
                    Approach(s,true,0);
                foreach(int offset in new[]{-3,3}) Approach(492,false,offset);
                foreach(int s in new[]{943,1204,1328,1705,2285,2845,3435,3924}) Approach(s,false,0);
                pass.Add((.55,()=>{Debug.Log("Wacky Town: graphics tour complete.");Application.Quit();}));
                tour=pass.ToArray();
            }
            if(Array.IndexOf(Environment.GetCommandLineArgs(), "-hollowShots")>=0)
            {
                void Cam(float x,float y,float s,float u,float h,float n)
                    =>view.MountainCamera(new Vector3(x,y,s),new Vector3(u,h,n));
                tour=new (double,Action)[]{
                    (2.5,()=>{view.SetTimeOfDay("day");view.WeatherShot("clear",0);PickMode("joyride");Launch();}),
                    (.9,()=>view.PlaceNorth(5792)),(1.65,()=>Shot("01-junction")),
                    (.28,()=>view.PlaceNorth(6534)),(.8,()=>Shot("02-mothwing")),
                    (.2,()=>view.PlaceNorth(7244)),(.76,()=>Shot("03-gorge")),
                    (.25,()=>Cam(33,302,7240,102,260,7370)),(.55,()=>Shot("04-highway")),
                    (.3,()=>view.MarketShot(-36,8150,Math.PI)),(.84,()=>Shot("05-gatekeeper")),
                    (.3,()=>Cam(-42,190,8212,-36,204,8260)),(.5,()=>Shot("06-bramble")),
                    (.2,()=>view.HollowHorn()),(.67,()=>Shot("07-lint-bats")),
                    (.3,()=>view.MarketShot(-72,8945,Math.PI)),(.83,()=>Shot("08-bridge")),
                    (.2,()=>view.MarketShot(0,9278,Math.PI)),(.78,()=>Shot("09-arrival")),
                    (.3,()=>Cam(-19,151,9294,7,126,9407)),(.55,()=>Shot("10-village")),
                    (.25,()=>Cam(3,120.5f,9339,12,120,9346)),(.6,()=>Shot("11-witch")),
                    (.3,()=>Cam(-4,120,9340,-12,119.5f,9346)),(.55,()=>Shot("11b-puff")),
                    (.25,()=>view.SetTimeOfDay("night")),(1.3,()=>Shot("12-puff-night")),
                    (.2,()=>Cam(-2,122,9286,0,125,9352)),(.5,()=>Shot("13-hollow-night")),
                    (.25,()=>Cam(2,123,9430,0,148,9571)),(.52,()=>Shot("14-manor")),
                    (.3,()=>Cam(-41,192,8215,-36,204,8260)),(.55,()=>Shot("15-guardian-night")),
                    (.55,()=>{Debug.Log("Wacky Town: graphics tour complete.");Application.Quit();})
                };
            }
            if(Array.IndexOf(Environment.GetCommandLineArgs(), "-holidayShots")>=0)
            {
                tour=new (double,Action)[]{
                    (4,()=>{view.SetTimeOfDay("day");view.WeatherShot("clear",0);PickMode("joyride");Launch();}),
                    (1.4,()=>view.PlaceNorth(3810)),(.5,()=>view.PlaceNorth(4070)),
                    (1.6,()=>Shot("01-summit")),
                    (.2,()=>view.FestivalCamera(12,4100,true)),(.48,()=>Shot("02-summit-traffic")),
                    (.2,()=>view.MountainCamera(new Vector3(17,2.5f+454,4109),new Vector3(22,455,4131))),(.5,()=>Shot("03-summit-walk")),
                    (.25,()=>view.MarketShot(-94,4944,Math.PI)),(.45,()=>view.FestivalCamera(-94,5012,false)),(.5,()=>Shot("04-pass")),
                    (.3,()=>view.MarketShot(135,5190,-Math.PI/2)),(1.7,()=>Shot("05-market")),
                    (.25,()=>view.FestivalCamera(86,5190,true)),(.45,()=>Shot("06-main-street")),
                    (.3,()=>view.MountainCamera(new Vector3(61,405,5187),new Vector3(85,403.5f,5184))),(.6,()=>Shot("07-shoppers")),
                    (.25,()=>view.MountainCamera(new Vector3(112,409,5191),new Vector3(84,406,5190))),(.5,()=>Shot("08-market-day")),
                    (.3,()=>view.SetTimeOfDay("night")),(1.25,()=>Shot("09-market-night")),
                    (.2,()=>view.FestivalCamera(70,5126,true)),(.45,()=>Shot("10-night-traffic")),
                    (.2,()=>view.MountainCamera(new Vector3(102,406,5127),new Vector3(65,405,5128))),(.55,()=>Shot("11-night-walk")),
                    (.6,()=>{Debug.Log("Wacky Town: graphics tour complete.");Application.Quit();})
                };
            }
            if(Array.IndexOf(Environment.GetCommandLineArgs(), "-summitRaceShots")>=0)
            {
                void StartTrip(string id)
                {
                    int index=listedIds.IndexOf(id);
                    if(index<0) throw new InvalidOperationException("Missing route "+id);
                    PickCourse(index);
                    Launch();
                }
                tour=new (double,Action)[]{
                    (4,()=>{view.SetTimeOfDay("day");view.WeatherShot("clear",0);stuntTab=false;PickMode("race");}),
                    (.6,()=>menu.ScrollToLastCourse()),(.6,()=>Shot("01-courses")),
                    (.25,()=>StartTrip("north-star-express")),
                    (1.8,()=>{view.FestivalRaceCheck();Shot("02-express-grid");}),
                    (2.2,()=>{view.tourHolidayGas=true;}),(2.1,()=>Shot("03-express-start")),
                    (.3,()=>{view.tourHolidayGas=false;ToTitle();}),(.5,()=>{view.SetTimeOfDay("sunset");stuntTab=false;PickMode("race");StartTrip("summit-sleigh-run");}),
                    (1.7,()=>{view.FestivalRaceCheck();Shot("04-sleigh-grid");}),
                    (2.25,()=>{view.tourHolidayGas=true;}),(1.65,()=>Shot("05-sleigh-start")),
                    (.25,()=>{view.tourHolidayGas=false;ToTitle();}),(.6,()=>{view.SetTimeOfDay("night");stuntTab=false;PickMode("clock");StartTrip("north-star-express");}),
                    (1.65,()=>{view.FestivalRaceCheck();Shot("06-express-clock");}),
                    (.3,()=>ToTitle()),(.6,()=>{stuntTab=false;PickMode("clock");StartTrip("summit-sleigh-run");}),
                    (1.6,()=>{view.FestivalRaceCheck();Shot("07-sleigh-clock");}),
                    (.55,()=>{Debug.Log("Wacky Town: graphics tour complete.");Application.Quit();})
                };
            }
            if(Array.IndexOf(Environment.GetCommandLineArgs(), "-marketShots")>=0)
            {
                tour=new (double,Action)[]{
                    (4,()=>{view.SetTimeOfDay("day");view.WeatherShot("clear",0);PickMode("joyride");Launch();}),
                    (3,()=>view.PlaceNorth(5785)),(.8,()=>Shot("01-junction")),
                    (.3,()=>view.MarketShot(151,5818,Math.PI/2)),(.75,()=>Shot("02-connector")),
                    (.3,()=>view.MarketShot(WackyTown.Town.MarketRoad.Lane(5354),5354,-.32)),(.7,()=>Shot("03-approach")),
                    (.3,()=>view.MarketShot(175,5190,-Math.PI/2)),(.75,()=>Shot("04-street")),
                    (.3,()=>view.MarketShot(32.5,5171,0)),(.75,()=>Shot("05-lane")),
                    (.3,()=>view.MountainCamera(new Vector3(162,472,5040),new Vector3(87,419,5175))),(.9,()=>Shot("06-festival")),
                    (.2,()=>{view.SetTimeOfDay("night");view.MountainCamera(new Vector3(84,413,5190),new Vector3(80,425,5236));}),
                    (.8,()=>Shot("07-wheel")),(2.3,()=>Shot("08-wheel-turn")),
                    (.3,()=>view.MountainCamera(new Vector3(136,430,5083),new Vector3(84,421,5175))),(.8,()=>Shot("09-market")),
                    (.3,()=>view.MarketShot(63,5190,Math.PI/2)),(.65,()=>Shot("10-return")),
                    (.3,()=>{view.WeatherShot("storm",120);view.MountainCamera(new Vector3(45,419,5093),new Vector3(90,422,5160));}),
                    (1.7,()=>Shot("11-snow")),
                    (.6,()=>{Debug.Log("Wacky Town: graphics tour complete.");Application.Quit();})
                };
            }
            if(Array.IndexOf(Environment.GetCommandLineArgs(), "-ribbonShots")>=0)
            {
                tour=new (double,Action)[]{
                    (4,()=>{view.SetTimeOfDay("day");stuntTab=true;PickMode("race");}),
                    (.6,()=>menu.ScrollToLastCourse()),(.7,()=>Shot("01-course")),
                    (.2,()=>PickCourse(listedIds.IndexOf(RibbonRush.Id))),(.7,()=>Launch()),
                    (1.45,()=>Shot("02-grid")),(4.3,()=>view.CheckGrid(true)),(2.1,()=>Shot("03-run")),
                    (.3,()=>view.RibbonShot(0)),(.55,()=>Shot("04-bow")),
                    (1.5,()=>view.RibbonShot(1)),(.6,()=>Shot("05-descent")),
                    (.25,()=>view.RibbonShot(2)),(.6,()=>Shot("06-loop")),
                    (.25,()=>view.RibbonShot(3)),(.55,()=>Shot("07-gap")),
                    (.25,()=>ToTitle()),(.65,()=>{stuntTab=true;PickMode("clock");PickCourse(listedIds.IndexOf(RibbonRush.Id));Launch();}),
                    (1.6,()=>Shot("08-clock")), (.6,()=>{Debug.Log("Wacky Town: graphics tour complete.");Application.Quit();})
                };
            }
            if(Array.IndexOf(Environment.GetCommandLineArgs(), "-noelShots")>=0)
            {
                void Road(int s,bool back=false)
                {
                    view.SetChase(true);view.PlaceNorth(s,0,back);
                }
                tour=new (double,Action)[]{
                    (4,()=>{view.SetTimeOfDay("day");view.WeatherShot("clear",0);PickMode("joyride");Launch();}),
                    (2.9,()=>Road(4200)),(.85,()=>Shot("01-gate")),
                    (.2,()=>Road(4400)),(.6,()=>Shot("02-forest")),
                    (.2,()=>Road(4720)),(.65,()=>Shot("03-tunnel")),
                    (.2,()=>Road(4832)),(.65,()=>Shot("04-reveal")),
                    (.2,()=>Road(4910)),(.65,()=>Shot("05-bridge")),
                    (.2,()=>Road(5000)),(2.8,()=>Shot("05a-parked")),
                    (.2,()=>{view.NorthSeat(true);Road(4924);}),(.78,()=>Shot("05b-driver")),
                    (.2,()=>{view.NorthSeat(false);Road(5290);}),(.65,()=>Shot("06-descent")),
                    (.2,()=>Road(5740)),(.65,()=>Shot("07-arrival")),
                    (.2,()=>Road(5170,true)),(.65,()=>Shot("08-return")),
                    (.2,()=>Road(4848,true)),(.65,()=>Shot("09-south")),
                    (.2,()=>view.MountainCamera(new Vector3(-163,536,4870),new Vector3(5,452,5088))),(.65,()=>Shot("10-valley")),
                    (.2,()=>view.MountainCamera(new Vector3(200,455,4915),new Vector3(95,413,5048))),(.65,()=>Shot("11-train")),
                    (.2,()=>{view.SetTimeOfDay("night");view.MountainCamera(new Vector3(-55,479,5030),new Vector3(84,420,5150));}),(.95,()=>Shot("12-lights")),
                    (.2,()=>view.MountainCamera(new Vector3(-159,521,4870),new Vector3(-43,471,5040))),(.8,()=>Shot("13-night")),
                    (.2,()=>view.MountainCamera(new Vector3(79,412,5777),new Vector3(104,409,5821))),(.8,()=>Shot("14-square")),
                    (.2,()=>{view.WeatherShot("storm",130);view.MountainCamera(new Vector3(57,421,5075),new Vector3(96,419,5152));}),
                    (2,()=>Shot("15-snow")),
                    (.5,()=>{Debug.Log("Wacky Town: graphics tour complete.");Application.Quit();})
                };
            }
            if(Array.IndexOf(Environment.GetCommandLineArgs(), "-mountainShots")>=0)
            {
                void North(int s,double x=0,bool back=false)
                {
                    view.SetChase(true); view.PlaceNorth(s,x,back);
                }
                tour=new (double,Action)[]{
                    (4,()=>{view.SetTimeOfDay("day"); PickMode("joyride");Launch();}),
                    (1.65,()=>North(308)),(.65,()=>Shot("01-gateway")),
                    (.22,()=>North(546)),(.65,()=>Shot("02-bore")),
                    (.22,()=>North(812)),(.65,()=>Shot("03-crossing")),
                    (.22,()=>North(1042)),(.65,()=>Shot("04-juniper")),
                    (.22,()=>North(1830)),(.65,()=>Shot("05-viaduct")),
                    (.22,()=>North(2280,-26)),(.65,()=>Shot("06-offroad")),
                    (.22,()=>North(3482,-6.6)),(.63,()=>Shot("06a-lookout-north")),
                    (.22,()=>North(3501,-6.6,true)),(.63,()=>Shot("06b-lookout-south")),
                    (.22,()=>North(3497,-245,true)),(.28,()=>Shot("07-lookout")),
                    (1.8,()=>Shot("07b-parked-view")),
                    (.2,()=>North(3524,-50)),(.48,()=>Shot("07c-return")),
                    (.22,()=>North(3990)),(.65,()=>Shot("08-summit")),
                    (.22,()=>view.MountainCamera(new Vector3(-203,390,2934),new Vector3(-70,332,3040))),(.55,()=>Shot("09-bridge")),
                    (.22,()=>view.MountainCamera(new Vector3(-146,425,3491),new Vector3(-64,157,2390))),(.55,()=>Shot("10-valley")),
                    (.22,()=>view.MountainCamera(new Vector3(160,558,3920),new Vector3(5,470,4100))),(.55,()=>Shot("11-city")),
                    (.22,()=>view.CoastShot(888)),(.65,()=>Shot("12-canyon")),
                    (.3,()=>{Debug.Log("Wacky Town: graphics tour complete.");Application.Quit();})
                };
            }
            if(Array.IndexOf(Environment.GetCommandLineArgs(), "-menuShots")>=0)
            {
                void Check(string label)
                {
                    Canvas.ForceUpdateCanvases();
                    foreach(var t in UnityEngine.Object.FindObjectsByType<TMPro.TextMeshProUGUI>())
                    {
                        if(!t.isActiveAndEnabled || string.IsNullOrEmpty(t.text)) continue;
                        if(t.isTextOverflowing || t.textBounds.size.y>t.rectTransform.rect.height+3 || t.textBounds.size.x>t.rectTransform.rect.width+4)
                            Debug.Log("Layout check "+label+" "+t.transform.parent.name+"/"+t.name+" "+t.preferredHeight+" vs "+t.rectTransform.rect.height+" "+t.text);
                    }
                    Shot(label);
                }
                tour=new (double,Action)[]{
                    (3,()=>view.SetTimeOfDay("day")),(1.7,()=>Check("01-title")),
                    (.2,()=>PickMode("race")),(.68,()=>Check("02-races")),
                    (.2,()=>menu.ScrollToLastCourse()),(.4,()=>Check("03-races-end")),
                    (.2,()=>{stuntTab=true;ShowCourses();}),(.65,()=>Check("04-parks")),
                    (.2,()=>menu.ScrollToLastCourse()),(.4,()=>Check("05-parks-end")),
                    (.2,()=>PickCourse(0)),(.8,()=>Check("06-garage")),
                    (.2,()=>ShowTab(true)),(.55,()=>Check("07-upgrades")),
                    (.16,()=>{car="zippy";view.ShowcaseCar(car);ShowTab(false);}),(.35,()=>Check("06b-zippy")),
                    (.16,()=>ShowTab(true)),(.35,()=>Check("07b-zippy")),
                    (.16,()=>{car="sundae";view.ShowcaseCar(car);ShowTab(false);}),(.35,()=>Check("06c-sundae")),
                    (.16,()=>ShowTab(true)),(.35,()=>Check("07c-sundae")),
                    (.16,()=>{car="hotdog";view.ShowcaseCar(car);ShowTab(false);}),(.35,()=>Check("06d-hotdog")),
                    (.16,()=>ShowTab(true)),(.35,()=>Check("07d-hotdog")),
                    (.2,()=>{car="jumper";ToTitle();stuntTab=false;PickMode("clock");}),(.65,()=>Check("08-clock")),
                    (.2,()=>{ToTitle();ShowSettings();}),(.7,()=>Check("09-settings")),
                    (.2,()=>menu.OnGraphicsPage()),(.5,()=>Check("10-graphics")),
                    (.2,()=>{CloseSettings();PickMode("joyride");Launch();}), (1,()=>Pause()),
                    (.7,()=>Check("11-pause")),
                    (.2,()=>{Resume();view.ResultPreview();}),(.68,()=>Check("12-results")),
                    (.18,()=>view.ClockPreview()),(.4,()=>Check("13-clock-results")),
                    (.45,()=>{Debug.Log("Wacky Town: graphics tour complete.");Application.Quit();})
                };
            }
            if(Array.IndexOf(Environment.GetCommandLineArgs(), "-dashboardShots")>=0)
            {
                var steps=new List<(double,Action)>();
                steps.Add((5.3,()=>view.SetTimeOfDay("day")));
                foreach(string type in new[]{"hotdog","jumper","sundae","zippy"})
                {
                    steps.Add((.29,()=>{car=type; PickMode("joyride"); Launch();}));
                    steps.Add((.5,()=>view.PrepareDashboard(type=="zippy"?942:type=="jumper"?453:1620)));
                    steps.Add((1.38,()=>Shot(type+"-seat")));
                    steps.Add((.19,()=>view.TapDashboard(1)));
                    steps.Add((.13,()=>{view.CheckDashboard(1);if(type=="hotdog") Shot("squeeze");}));
                    steps.Add((.34,()=>view.TapDashboard(2)));
                    steps.Add((.16,()=>{view.CheckDashboard(2);view.CheckParticles(true);Shot(type+"-special");}));
                    steps.Add((.42,()=>ToTitle()));
                }
                steps.Add((.29,()=>{view.SetTimeOfDay("night");car="hotdog";PickMode("joyride");Launch();}));
                steps.Add((.42,()=>view.PrepareDashboard(1689)));
                steps.Add((.75,()=>{view.CheckDashboard(0,1);Shot("lights-auto");}));
                steps.Add((.26,()=>view.TapDashboard(0)));
                steps.Add((.4,()=>{view.CheckDashboard(0,2);Shot("lights-on");}));
                steps.Add((.26,()=>view.TapDashboard(0)));
                steps.Add((.4,()=>{view.CheckDashboard(0,0);Shot("lights-off");}));
                steps.Add((.26,()=>view.TapDashboard(0)));
                steps.Add((.33,()=>{view.CheckDashboard(0,1);ToTitle();}));
                steps.Add((.4,()=>{Debug.Log("Wacky Town: graphics tour complete.");Application.Quit();}));
                tour=steps.ToArray();
            }
            if(Array.IndexOf(Environment.GetCommandLineArgs(), "-dashRaceShots")>=0)
            {
                tour=new (double,Action)[] {
                    (5.3,()=>{view.SetTimeOfDay("day");car="zippy";stuntTab=true;PickMode("race");PickCourse(0);Launch();}),
                    (1.15,()=>view.chase.PressCamera()),(.24,()=>view.chase.PressCamera()),(.24,()=>view.chase.PressCamera()),
                    (.48,()=>{Shot("race-seat");view.TapDashboard(2);}),
                    (.17,()=>view.CheckGrid(false)),
                    (.26,()=>view.TapDashboard(1)),(.11,()=>view.CheckDashboard(1)),
                    (2.94,()=>{view.CheckGrid(true);view.TapDashboard(2);}),(.22,()=>{view.CheckDashboard(2);Shot("race-nitro");}),
                    (.52,()=>view.TapDashboard(0)),(.41,()=>{view.CheckDashboard(0,2);Shot("race-beam");}),
                    (.32,()=>view.chase.PressCamera()),(.75,()=>Shot("race-chase")),
                    (.3,()=>ToTitle()),(.42,()=>{Debug.Log("Wacky Town: graphics tour complete.");Application.Quit();})};
            }
            if(Array.IndexOf(Environment.GetCommandLineArgs(), "-vistaShots")>=0)
            {
                int frame=0;
                double start=0;
                void CheckMirror(string name,int count)
                {
                    int found=0;
                    foreach(var cam in Resources.FindObjectsOfTypeAll<Camera>())
                        if(cam.name.StartsWith("Side mirrors | "))
                        {
                            found++;
                            var rt=cam.targetTexture;
                            Debug.Log($"[Mirror] {name} {cam.name} {rt.width}x{rt.height} ready={rt.IsCreated()}");
                            if(!rt.IsCreated()) Debug.LogError("Mirror test failed, rear texture missing");
                        }
                    if(found!=count) Debug.LogError($"Mirror test failed at {name}, cameras {found} expected {count}");
                    else Debug.Log($"[Mirror] {name} count={found}");
                    Shot(name);
                }
                var steps=new List<(double,Action)>();
                steps.Add((5.3,()=>{view.SetTimeOfDay("day");car="zippy";PickMode("joyride");Launch();}));
                steps.Add((.75,()=>view.CoastShot(1620,true)));
                foreach(string tier in new[]{"high","medium","low"})
                {
                    steps.Add((.3,()=>{ScenicGraphics.Apply(tier);view.SetSkyQuality(tier);}));
                    steps.Add((.84,()=>{frame=Time.frameCount;start=Time.realtimeSinceStartupAsDouble;}));
                    steps.Add((2.53,()=>
                    {
                        double dt=Time.realtimeSinceStartupAsDouble-start;
                        Debug.Log($"[Mirror] {tier} {Time.frameCount-frame} frames over {dt:F3}s mean={(Time.frameCount-frame)/dt:F1} fps");
                        CheckMirror("mirror-"+tier,1);
                    }));
                }
                steps.Add((.24,()=>{ScenicGraphics.Apply();view.SetSkyQuality(ScenicGraphics.Tier);view.ValleyShot(453,true,true);}));
                steps.Add((.65,()=>CheckMirror("steer",1)));
                steps.Add((.33,()=>{view.ValleyShot(453,false);}));
                steps.Add((.57,()=>CheckMirror("chase",0)));
                steps.Add((.28,()=>{ToTitle();stuntTab=true;PickMode("race");PickCourse(0);Launch();}));
                steps.Add((1.26,()=>view.chase.PressCamera()));
                steps.Add((.24,()=>view.chase.PressCamera()));
                steps.Add((.24,()=>view.chase.PressCamera()));
                steps.Add((1.37,()=>CheckMirror("starting-grid",1)));
                steps.Add((1.21,()=>CheckMirror("racers",1)));
                steps.Add((.27,()=>view.chase.PressCamera()));
                steps.Add((.62,()=>CheckMirror("race-chase",0)));
                steps.Add((.38,()=>ToTitle()));
                steps.Add((.46,()=>{Debug.Log("Wacky Town: graphics tour complete.");Application.Quit();}));
                tour=steps.ToArray();
            }
            if(Array.IndexOf(Environment.GetCommandLineArgs(), "-cabinShots")>=0)
            {
                var steps=new List<(double,Action)>();
                steps.Add((5.3,()=>view.SetTimeOfDay("day")));
                foreach(string type in new[]{"jumper","zippy","sundae","hotdog"})
                {
                    steps.Add((.32,()=>{car=type;PickMode("joyride");Launch();}));
                    steps.Add((.45,()=>view.CoastShot(1620,true)));
                    steps.Add((2.42,()=>Shot(type+"-driver")));
                    steps.Add((.21,()=>view.CoastShot(942,true)));
                    steps.Add((.67,()=>Shot(type+"-bridge")));
                    steps.Add((.26,()=>ToTitle()));
                }
                steps.Add((.28,()=>{view.SetTimeOfDay("night");PickMode("joyride");Launch();}));
                steps.Add((.38,()=>view.CoastShot(1689,true)));
                steps.Add((1.65,()=>Shot("night-cockpit")));
                steps.Add((.24,()=>ToTitle()));
                steps.Add((.43,()=>{Debug.Log("Wacky Town: graphics tour complete.");Application.Quit();}));
                tour=steps.ToArray();
            }
            if(Array.IndexOf(Environment.GetCommandLineArgs(), "-coastProfile")>=0)
            {
                int frame=0;
                double time=0;
                var steps=new List<(double,Action)>();
                steps.Add((5.3,()=>{view.SetTimeOfDay("day");PickMode("joyride");Launch();}));
                steps.Add((1.3,()=>view.CoastShot(1620)));
                foreach(string tier in new[]{"high","medium","low"})
                {
                    steps.Add((.3,()=>{ScenicGraphics.Apply(tier);view.SetSkyQuality(tier);}));
                    steps.Add((1.5,()=>{frame=Time.frameCount;time=Time.realtimeSinceStartupAsDouble;}));
                    steps.Add((3.4,()=>
                    {
                        double dt=Time.realtimeSinceStartupAsDouble-time;
                        Debug.Log($"[Cove FPS] {tier} {Time.frameCount-frame} frames over {dt:F3}s mean={(Time.frameCount-frame)/dt:F1} fps");
                        Shot("profile-"+tier);
                    }));
                }
                steps.Add((.6,()=>{ScenicGraphics.Apply();ToTitle();}));
                steps.Add((.4,()=>{Debug.Log("Wacky Town: graphics tour complete.");Application.Quit();}));
                tour=steps.ToArray();
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-canyonShots") >= 0)
            {
                tour=new (double,Action)[]
                {
                    (5.3,()=>{view.SetTimeOfDay("day");ShowSettings();menu.OnGraphicsPage();}),
                    (.82,()=>Shot("01-options")),
                    (.25,()=>{CloseSettings();PickMode("joyride");Launch();}),
                    (2.6,()=>view.CoastShot(692)),
                    (.88,()=>Shot("02-canyon")),
                    (.26,()=>view.CoastShot(770,true)),
                    (.83,()=>Shot("03-tunnel")),
                    (.23,()=>view.CoastShot(876)),
                    (.92,()=>Shot("04-highway")),
                    (.24,()=>view.CoastShot(942)),
                    (.86,()=>Shot("05-bridge")),
                    (.26,()=>view.CoveLook(0)),
                    (.66,()=>Shot("06-gorge")),
                    (.26,()=>view.CoastShot(1117)),
                    (.81,()=>Shot("07-mesas")),
                    (.26,()=>view.CoveLook(1)),
                    (.7,()=>Shot("08-arch")),
                    (.25,()=>view.CoastShot(1470)),
                    (.94,()=>Shot("09-descent")),
                    (.25,()=>view.CoastShot(1530)),
                    (.91,()=>Shot("10-gate")),
                    (.24,()=>view.CoastShot(1622)),
                    (1,()=>Shot("11-cove")),
                    (.25,()=>view.CoveLook(2)),
                    (.76,()=>Shot("12-port")),
                    (.25,()=>{view.SetTimeOfDay("sunset");view.CoveLook(3);}),
                    (.8,()=>Shot("13-pier")),
                    (.3,()=>{view.SetTimeOfDay("day");ScenicGraphics.Apply("low");view.SetSkyQuality("low");view.CoastShot(876);}),
                    (.93,()=>Shot("14-low")),
                    (.25,()=>{ScenicGraphics.Apply("high");view.SetSkyQuality("high");ToTitle();PickMode("race");}),
                    (.56,()=>menu.ScrollToLastCourse()),
                    (.65,()=>Shot("15-events")),
                    (.25,()=>{PickCourse(listedIds.IndexOf("ribbon-run"));Launch();}),
                    (.94,()=>Shot("16-grid")),
                    (.28,()=>{ToTitle();ScenicGraphics.Apply();}),
                    (.51,()=>{Debug.Log("Wacky Town: graphics tour complete.");Application.Quit();})
                };
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-trafficShots") >= 0)
            {
                tour = new (double,Action)[]
                {
                    (5.5,()=>{view.SetTimeOfDay("day"); PickMode("joyride"); Launch();}),
                    (2.6,()=>view.WestShot(590)),
                    (1,()=>Shot("01-traffic")),
                    (.2,()=>view.LinkCamera(3)),
                    (.7,()=>Shot("02-bridge")),
                    (.3,()=>view.WestShot(1140)),
                    (1,()=>view.LinkCamera(0)),
                    (.5,()=>Shot("03-promenade")),
                    (.3,()=>view.LinkCamera(1)),
                    (.5,()=>Shot("04-pine")),
                    (.3,()=>view.LinkCamera(2)),
                    (.5,()=>Shot("05-main")),
                    (.25,()=>{ToTitle(); PickMode("race");}),
                    (.6,()=>menu.ScrollToLastCourse()),
                    (.8,()=>Shot("06-courses")),
                    (.3,()=>{PickCourse(listedIds.IndexOf("pine-express")); Launch();}),
                    (1.2,()=>Shot("07-express")),
                    (3.9,()=>Shot("08-start")),
                    (.3,()=>{ToTitle(); PickMode("race"); PickCourse(listedIds.IndexOf("summit-return")); Launch();}),
                    (1.4,()=>Shot("09-return")),
                    (3.8,()=>Shot("10-summit")),
                    (.4,()=>ToTitle()),
                    (.5,()=>{Debug.Log("Wacky Town: graphics tour complete.");Application.Quit();})
                };
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-abilityShots") >= 0)
            {
                var steps = new List<(double,Action)>();
                steps.Add((5.5,()=>{view.SetTimeOfDay("day");stuntTab=true;}));
                foreach (string type in new[]{"zippy","sundae","jumper","hotdog"})
                {
                    steps.Add((.35,()=>{car=type; PickMode("race"); PickCourse(0); Launch();}));
                    steps.Add((1.25,()=>view.SpecialShot()));
                    steps.Add((type=="sundae"?.23:.54,()=>Shot(type+"-burst")));
                    steps.Add((1.14,()=>Shot(type+"-meter")));
                    steps.Add((.4,()=>ToTitle()));
                }
                steps.Add((.7,()=>{Debug.Log("Wacky Town: graphics tour complete.");Application.Quit();}));
                tour=steps.ToArray();
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-cleanupShots") >= 0)
            {
                tour = new (double, Action)[]
                {
                    (5.5, () => { view.SetTimeOfDay("day"); PickMode("joyride"); Launch(); }),
                    (2.2, () => Shot("01-street-signs-day")),
                    (0.3, () => { view.SetTimeOfDay("night"); }),
                    (0.8, () => Shot("02-street-signs-night")),
                    (0.3, () => { view.SetTimeOfDay("day"); view.ValleyShot(422, true); }),
                    (0.8, () => Shot("03-driver-view")),
                    (0.3, () => { ToTitle(); stuntTab = true; PickMode("race"); PickCourse(0); Launch(); }),
                    (4.5, () => Shot("04-stunt-chunked")),
                    (0.6, () => { Debug.Log("Wacky Town: graphics tour complete."); Application.Quit(); })
                };
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-checkDisplay") >= 0)
            {
                var steps = new List<(double, Action)>(tour);
                steps.InsertRange(steps.Count - 1, new (double, Action)[]
                {
                    (.3, () => { ShowSettings(); PickSetting(DisplayKey, "fullscreen"); }),
                    (1, () => CheckScreen("12-fullscreen")),
                    (.3, () => PickSetting(DisplayKey, "windowed")),
                    (1, () => CheckScreen("13-windowed"))
                });
                tour = steps.ToArray();
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-challengeShots") >= 0)
            {
                tour=new (double,Action)[]{
                    (3.5,()=>{view.SetTimeOfDay("day");view.WeatherShot("clear",0);PickMode("joyride");Launch();}),
                    (1.6,()=>view.RequestNorth(316)),(1.2,()=>view.undersideModel="jumper"),
                    (.6,()=>Shot("01-jumper")),(.25,()=>view.undersideModel="zippy"),(.5,()=>Shot("02-zippy")),
                    (.2,()=>view.undersideModel="sundae"),(.5,()=>Shot("03-sundae")),
                    (.2,()=>view.undersideModel="hotdog"),(.5,()=>Shot("04-hotdog")),
                    (.25,()=>{view.undersideModel=null;ToTitle();}),
                    (.65,()=>{stuntTab=true;PickMode("clock");menu.ScrollToLastCourse();}),
                    (.6,()=>Shot("05-courses")),(.25,()=>{PickCourse(listedIds.IndexOf(ChallengeTracks.Needle));Launch();}),
                    (1.35,()=>Shot("06-needle-grid")),(.3,()=>view.RibbonShot(0)),(.6,()=>Shot("07-needle-eye")),
                    (.2,()=>view.RibbonShot(1)),(.5,()=>Shot("08-needle-descent")),
                    (.2,()=>view.RibbonShot(3)),(.6,()=>Shot("09-needle-leap")),
                    (.25,()=>ToTitle()),(.6,()=>{stuntTab=true;PickMode("race");PickCourse(listedIds.IndexOf(ChallengeTracks.Orbit));Launch();}),
                    (1.4,()=>Shot("10-orbit-grid")),(.25,()=>view.RibbonShot(0)),(.55,()=>Shot("11-orbit")),
                    (.25,()=>view.RibbonShot(2)),(.6,()=>Shot("12-loops")),
                    (.25,()=>view.RibbonShot(3)),(.6,()=>Shot("13-space-jump")),
                    (.55,()=>{Debug.Log("Wacky Town: graphics tour complete.");Application.Quit();})
                };
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-outrageousShots") >= 0)
            {
                tour = new (double, Action)[]
                {
                    (4.5, () => { view.SetTimeOfDay("day"); view.WeatherShot("clear", 0); stuntTab = true; PickMode("clock"); menu.ScrollToLastCourse(); }),
                    (0.8, () => Shot("01-courses")),
                    (0.3, () => { PickCourse(listedIds.IndexOf(OutrageousTracks.PlanetHop)); Launch(); }),
                    (1.5, () => Shot("02-planet-grid")),
                    (0.3, () => view.OutrageousShot(0)), (0.6, () => Shot("03-planet-terra-leap")),
                    (0.3, () => view.OutrageousShot(1)), (0.6, () => Shot("04-planet-saturn-rings")),
                    (0.3, () => view.OutrageousShot(2)), (0.6, () => Shot("05-planet-ice-giant")),
                    (0.3, () => view.OutrageousShot(3)), (0.6, () => Shot("06-planet-sunburst-finish")),
                    (0.3, () => ToTitle()),
                    (0.6, () => { stuntTab = true; PickMode("race"); PickCourse(listedIds.IndexOf(OutrageousTracks.TidalTwist)); Launch(); }),
                    (1.5, () => Shot("07-tidal-grid")),
                    (0.3, () => view.OutrageousShot(4)), (0.6, () => Shot("08-tidal-corkscrew")),
                    (0.3, () => view.OutrageousShot(5)), (0.6, () => Shot("09-tidal-megaloops")),
                    (0.3, () => view.OutrageousShot(6)), (0.6, () => Shot("10-tidal-wall-leap")),
                    (0.3, () => view.OutrageousShot(7)), (0.6, () => Shot("11-tidal-finish")),
                    (0.5, () => { Debug.Log("Wacky Town: graphics tour complete."); Application.Quit(); })
                };
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-technicalShots") >= 0)
            {
                tour = new (double, Action)[]
                {
                    (4.5, () => { view.SetTimeOfDay("day"); view.WeatherShot("clear", 0); PickMode("race"); menu.ScrollToLastCourse(); }),
                    (0.8, () => Shot("01-town-courses")),
                    (0.3, () => { stuntTab = true; PickMode("clock"); menu.ScrollToLastCourse(); }),
                    (0.8, () => Shot("02-stunt-courses")),
                    (0.3, () => { ToTitle(); PickMode("joyride"); Launch(); }),
                    (1.5, () => view.RequestNorth(1120)),
                    (1.8, () => view.FestivalCamera(WackyTown.Town.HighRoute.X(1120), 1120, false)),
                    (0.8, () => Shot("03-skyline-traffic")),
                    (0.3, () => view.RequestNorth(7360)),
                    (1.8, () => view.FestivalCamera(WackyTown.Town.HighRoute.X(7360), 7360, false)),
                    (0.8, () => Shot("04-hollow-traffic")),
                    (0.3, () => ToTitle()),
                    (0.6, () => { stuntTab = true; PickMode("clock"); PickCourse(listedIds.IndexOf(TechnicalTracks.NeedleThread)); Launch(); }),
                    (1.5, () => Shot("05-needle-grid")),
                    (0.3, () => view.TechnicalShot(0)), (0.6, () => Shot("06-needle-crest-turn")),
                    (0.3, () => view.TechnicalShot(1)), (0.6, () => Shot("07-needle-stepping-stones")),
                    (0.3, () => view.TechnicalShot(2)), (0.6, () => Shot("08-needle-boost-leap")),
                    (0.3, () => view.TechnicalShot(3)), (0.6, () => Shot("09-needle-beam-finish")),
                    (0.3, () => ToTitle()),
                    (0.6, () => { stuntTab = true; PickMode("race"); PickCourse(listedIds.IndexOf(TechnicalTracks.Clockwork)); Launch(); }),
                    (1.5, () => Shot("10-clockwork-grid")),
                    (0.3, () => view.TechnicalShot(4)), (0.6, () => Shot("11-clockwork-chain")),
                    (0.3, () => view.TechnicalShot(5)), (0.6, () => Shot("12-clockwork-hairpin")),
                    (0.3, () => view.TechnicalShot(6)), (0.6, () => Shot("13-clockwork-loops")),
                    (0.3, () => view.TechnicalShot(7)), (0.6, () => Shot("14-clockwork-beam-finish")),
                    (0.5, () => { Debug.Log("Wacky Town: graphics tour complete."); Application.Quit(); })
                };
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-trackmaniaShots") >= 0)
            {
                tour = new (double, Action)[]
                {
                    (2.5, () => { view.SetTimeOfDay("day"); view.WeatherShot("clear", 0); stuntTab = true; PickMode("clock"); PickCourse(listedIds.IndexOf(TrackmaniaTracks.DesertSpaghetti)); Launch(); }),
                    (1.4, () => Shot("01-desert-grid")),
                    (0.3, () => view.TrackmaniaShot(0)), (0.6, () => Shot("02-desert-aerial-spaghetti")),
                    (0.3, () => view.TrackmaniaShot(1)), (0.6, () => Shot("03-desert-spiral-mesa")),
                    (0.3, () => view.TrackmaniaShot(2)), (0.6, () => Shot("04-desert-hairpin-plunge")),
                    (0.3, () => view.TrackmaniaShot(3)), (0.6, () => Shot("05-desert-stepping-stones")),
                    (0.3, () => ToTitle()),
                    (0.7, () => { stuntTab = true; PickMode("race"); PickCourse(listedIds.IndexOf(TrackmaniaTracks.CanyonSwitchback)); Launch(); }),
                    (1.4, () => Shot("06-canyon-grid")),
                    (0.3, () => view.TrackmaniaShot(4)), (0.6, () => Shot("07-canyon-aerial-switchback")),
                    (0.3, () => view.TrackmaniaShot(5)), (0.6, () => Shot("08-canyon-stepping-stones")),
                    (0.3, () => view.TrackmaniaShot(6)), (0.6, () => Shot("09-canyon-wallride-loops")),
                    (0.3, () => view.TrackmaniaShot(7)), (0.6, () => Shot("10-canyon-finish-chicane")),
                    (0.5, () => { Debug.Log("Wacky Town: graphics tour complete."); Application.Quit(); })
                };
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-courseMenuShots") >= 0)
            {
                tour = new (double, Action)[]
                {
                    (2.5, () => { PickMode("race"); ShowCourseTab(true); }),
                    (0.6, () => Shot("01-menu-stunt-top")),
                    (0.3, () => { menu.ScrollCoursesTo(0f); }),
                    (0.6, () => Shot("02-menu-stunt-bottom")),
                    (0.4, () => { Debug.Log("Wacky Town: graphics tour complete."); Application.Quit(); })
                };
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-twinTowerShots") >= 0)
            {
                tour = new (double, Action)[]
                {
                    (2.5, () => { view.SetTimeOfDay("day"); view.WeatherShot("clear", 0); stuntTab = true; PickMode("clock"); PickCourse(listedIds.IndexOf(TrackmaniaTracks.TwinTowers)); Launch(); }),
                    (1.4, () => Shot("01-twintowers-grid")),
                    (0.3, () => view.TwinTowerShot(0)), (0.6, () => Shot("02-twintowers-hero-aerial")),
                    (0.3, () => view.TwinTowerShot(1)), (0.6, () => Shot("03-twintowers-climb-spiral")),
                    (0.3, () => view.TwinTowerShot(2)), (0.6, () => Shot("04-twintowers-sky-hairpin-gap")),
                    (0.3, () => view.TwinTowerShot(3)), (0.6, () => Shot("05-twintowers-back-loop-descent")),
                    (0.3, () => view.TwinTowerShot(4)), (0.6, () => Shot("06-twintowers-switchback-finish")),
                    (0.5, () => { Debug.Log("Wacky Town: graphics tour complete."); Application.Quit(); })
                };
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-updaterShot") >= 0)
            {
                tour = new (double, Action)[]
                {
                    (1.8, () => { ToTitle(); menu.SetUpdateButton("Update v0.3.0", true, true); }),
                    (0.6, () => Shot("01-title-updater")),
                    (0.4, () => { Debug.Log("Wacky Town: graphics tour complete."); Application.Quit(); })
                };
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-terrainBench") >= 0) tour = TerrainTour();
            if (ShaderPrewarmer.TracePathFromArgs(Environment.GetCommandLineArgs()) != null) tour = ShaderTraceTour();
            tourStep = 0;
            tourWait = tour[0].wait;
        }

        (double, Action)[] ShaderTraceTour()
        {
            var steps = new List<(double, Action)>
            {
                (2.5, () => { view.SetTimeOfDay("day"); view.WeatherShot("clear", 0); PickMode("race"); }),
                (0.3, () => ShowCourseTab(true)),
                (0.3, () => { ShowCourseTab(false); ToTitle(); PickMode("joyride"); }),
                (0.5, () => ShowTab(true)),
                (0.3, () => { ShowTab(false); ChangeCar(1); }),
                (0.4, () => { ToTitle(); ShowSettings(); }),
                (0.3, () => menu.OnGraphicsPage()),
                (0.3, () => { CloseSettings(); PickMode("joyride"); Launch(); }),
                (1.5, () => view.SetTimeOfDay("sunset")),
                (0.6, () => view.CoveLook(3)),
                (0.6, () => { view.SetTimeOfDay("night"); view.WeatherShot("storm", 415); }),
                (0.9, () => { view.SetTimeOfDay("day"); view.ValleyShot(439, true); }),
                (0.6, () => { view.WeatherShot("clear", 0); view.ValleyShot(379); }),
                (0.6, () => view.WestShot(318)),
                (0.6, () => view.WestShot(474, true)),
                (0.6, () => view.RequestNorth(1120)),
                (1.6, () => view.RequestNorth(4220)),
                (1.6, () => view.RequestNorth(5742)),
                (1.6, () => { view.WeatherShot("storm", 120); view.MountainCamera(new Vector3(45, 419, 5093), new Vector3(90, 422, 5160)); }),
                (0.8, () => { view.WeatherShot("clear", 0); view.RequestNorth(7360); }),
                (1.6, () => view.SetTimeOfDay("night")),
                (0.8, () => view.WeatherShot("storm", 420)),
                (0.8, () => { view.SetTimeOfDay("day"); view.WeatherShot("clear", 0); ToTitle(); stuntTab = false; PickMode("race"); PickCourse(0); Launch(); }),
                (4.2, () => Pause()),
                (0.4, () => { view.SetPaused(false); ToTitle(); stuntTab = true; PickMode("clock"); PickCourse(0); Launch(); }),
                (1.2, () => view.chase.PressCamera()),
                (0.4, () => { ToTitle(); stuntTab = true; PickMode("clock"); PickCourse(listedIds.IndexOf(OutrageousTracks.PlanetHop)); Launch(); }),
                (1.2, () => view.OutrageousShot(1)),
                (0.5, () => { ToTitle(); stuntTab = true; PickMode("race"); PickCourse(listedIds.IndexOf(OutrageousTracks.TidalTwist)); Launch(); }),
                (1.2, () => view.OutrageousShot(5)),
                (0.5, () => { ToTitle(); stuntTab = true; PickMode("clock"); PickCourse(listedIds.IndexOf(TrackmaniaTracks.DesertSpaghetti)); Launch(); }),
                (1.2, () => view.TrackmaniaShot(0)),
                (0.5, () => { ToTitle(); stuntTab = true; PickMode("clock"); PickCourse(listedIds.IndexOf(TrackmaniaTracks.TwinTowers)); Launch(); }),
                (1.2, () => view.TwinTowerShot(0)),
            };
            foreach (string tier in new[] { "medium", "low" })
            {
                steps.Add((0.4, () => { ToTitle(); ScenicGraphics.Apply(tier); PickMode("joyride"); Launch(); }));
                steps.Add((0.8, () => view.SetTimeOfDay("night")));
                steps.Add((0.5, () => { ToTitle(); view.SetTimeOfDay("day"); stuntTab = true; PickMode("clock"); PickCourse(0); Launch(); }));
                steps.Add((0.7, () => ToTitle()));
            }
            steps.Add((0.4, () => { ScenicGraphics.Apply(); ShaderPrewarmer.FinishTraceAndSave(); Debug.Log("Wacky Town: shader trace complete."); Application.Quit(); }));
            return steps.ToArray();
        }

        // The tour (-shots <folder>): each step waits, then acts. A picture is taken on a step of its own, a frame or more before the next
        // screen is put up, as a picture is taken at the end of its frame.
        void StartTourIfAsked()
        {
            string graphics = GraphicsTourFolder();
            if (graphics != null) { StartGraphicsTour(graphics); return; }
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i + 1 < args.Length; i++)
                if (args[i] == "-shots") shotFolder = args[i + 1];
            if (shotFolder == null) return;
            // The title waits eight seconds, so the town has loaded and lit up behind it. Each car in the garage is shown in turn (a car
            // step later, the camera has turned on), and back to the first. The joyride is caught with its opening tip up and again
            // later; a checkpoint race in its countdown, at GO and under way; Beat the Clock under way; and the title again at the end.
            string firstCar = car;
            var steps = new List<(double, Action)>
            {
                (8.0, () => Shot("01-title")),
                (0.3, () => PickMode("race")),
                (1.6, () => Shot("02-courses-town")),
                (0.3, () => { tourStuntTab = stuntTab; ShowCourseTab(true); }),
                (1.2, () => Shot("03-courses-stunt-park")),
                (0.3, () => { ShowCourseTab(tourStuntTab); ToTitle(); PickMode("joyride"); }),
                (2.5, () => Shot("04-garage-car-" + car)),
                (0.3, () => ShowTab(true)),
                (1.2, () => Shot("05-garage-upgrades")),
                (0.3, () => { ShowTab(false); ChangeCar(1); }),
            };
            for (int k = 1; k < PlayerCars().Length; k++)
            {
                steps.Add((2.0, () => Shot("04-garage-car-" + car)));
                steps.Add((0.3, () => ChangeCar(1)));
            }
            steps.AddRange(new (double, Action)[]
            {
                (0.3, () => { if (car != firstCar) ChangeCar(1); ToTitle(); ShowSettings(); }),
                (1.2, () => Shot("06-settings")),
                (0.3, () => { CloseSettings(); PickMode("joyride"); Launch(); }),
                (2.5, () => Shot("07-driving-tip")),
                (4.5, () => Shot("08-driving")),
                (0.3, () => Pause()),
                (1.2, () => Shot("09-pause")),
                (0.3, () => { view.SetPaused(false); ToTitle(); tourStuntTab = stuntTab; stuntTab = false; PickMode("race"); PickCourse(0); Launch(); }),
                (1.5, () => Shot("10-race-countdown")),
                (2.6, () => Shot("11-race-go")),
                (4.0, () => Shot("12-race")),
                (0.3, () => { ToTitle(); PickMode("clock"); PickCourse(0); Launch(); }),
                (8.0, () => Shot("13-beat-the-clock")),
                (0.3, () => { ToTitle(); stuntTab = tourStuntTab; }),
                (5.0, () => Shot("14-title-again")),
                (1.5, () => { Debug.Log("Wacky Town: the screenshot tour is done."); Application.Quit(); }),
            });
            tour = steps.ToArray();
            tourStep = 0;
            tourWait = tour[0].wait;
            Debug.Log("Wacky Town: the screenshot tour has begun; its pictures go to " + shotFolder);
        }

        // A tour picture, named for its step, the window's size and the build, so pictures from different runs can sit side by side.
        void Shot(string name)
        {
            string build = Application.buildGUID;
            string id = string.IsNullOrEmpty(build) ? "editor" : build.Substring(0, Math.Min(8, build.Length));
            SaveShot(shotFolder, name + "_" + UnityEngine.Screen.width.ToString(CultureInfo.InvariantCulture) + "x" +
                                 UnityEngine.Screen.height.ToString(CultureInfo.InvariantCulture) + "_" + id);
        }

        void Tour(float dt)
        {
            if (samples != null) CaptureTerrainFrame(dt);
            tourWait -= dt;
            if (tourWait > 0) return;
            Action act = tour[tourStep].act;
            tourStep++;
            if (tourStep < tour.Length) tourWait = tour[tourStep].wait;
            else tourStep = -1;
            act();
        }
    }
}
