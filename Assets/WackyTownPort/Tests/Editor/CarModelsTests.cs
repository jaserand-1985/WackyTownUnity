using NUnit.Framework;
using WackyTown.Plush;

namespace WackyTown.Tests
{
    // Checks the plush car models against the numbers the three.js code gives for each one (the same counts as
    // unity/tools/plush/compare_car.mjs reports): the vertex and triangle counts, no triangle facing inwards once the mesh
    // is turned into Unity's frame, and the degenerate triangles (the ball poles and the cone tip).
    public class CarModelsTests
    {
        [Test]
        public void EveryPortedModelHasTheCountsThreeJsGives()
        {
            AssertModel("jumper", 2395, 2063, 96);
            AssertModel("zippy", 2565, 2240, 80);
            AssertModel("police", 2675, 2454, 112);
            AssertModel("sedan", 2313, 1952, 80);
            AssertModel("van", 2328, 1980, 80);
            AssertModel("bus", 2172, 1772, 80);
            AssertModel("sundae", 2942, 2876, 156);
            AssertModel("hotdog", 3201, 3074, 104);
        }

        [Test]
        public void TheWheelHasTheCountsThreeJsGives()
        {
            PlushMesh wheel = PlushMesh.From(CarModels.Wheel());
            Assert.AreEqual(122, wheel.VertexCount, "wheel vertices");
            Assert.AreEqual(168, wheel.TriangleCount, "wheel triangles");
        }

        [Test]
        public void RuntimeCarsHaveDownwardFacingFloors()
        {
            foreach(var model in new[]{"jumper","zippy","sundae","hotdog","sedan","police","van","bus"})
            {
                bool traffic=model=="sedan" || model=="van" || model=="bus";
                var built=CarModels.Build(model,CarModels.DefaultColour(model),true,traffic,closed:true);
                var body=built.Body;
                int down=0;
                for(int i=0;i<body.VCount;i++)
                    if(body.Pos[i*3+1]<.65 && body.Nrm[i*3+1]<-.85 &&
                        System.Math.Abs(body.Pos[i*3])<built.W*.4 &&
                        System.Math.Abs(body.Pos[i*3+2])<built.L*.4) down++;
                Assert.Greater(down,4,model);
                Assert.AreEqual(0,PlushMesh.From(body).InUnityFrame(true).Inward(false),model);
            }
        }

        [Test]
        public void ClosedCarModelsHaveBoundedOverheadAndClearance()
        {
            foreach (var model in new[] { "jumper", "zippy", "police", "sedan", "van", "bus", "sundae", "hotdog" })
            {
                bool wheels = model == "sedan" || model == "van" || model == "bus";
                string color = CarModels.DefaultColour(model);
                var openBuilt = CarModels.Build(model, color, true, wheels, closed: false);
                var closedBuilt = CarModels.Build(model, color, true, wheels, closed: true);
                var openMesh = PlushMesh.From(openBuilt.Body).InUnityFrame(true);
                var closedMesh = PlushMesh.From(closedBuilt.Body).InUnityFrame(true);
                double openMaxX = 0;
                for (int i = 0; i < openBuilt.Body.VCount; i++)
                    openMaxX = System.Math.Max(openMaxX, System.Math.Abs(openBuilt.Body.Pos[i * 3]));
                double minY = double.PositiveInfinity, maxX = 0, maxZ = 0;
                var pos = closedBuilt.Body.Pos;
                for (int i = 0; i < closedBuilt.Body.VCount; i++)
                {
                    maxX = System.Math.Max(maxX, System.Math.Abs(pos[i * 3]));
                    minY = System.Math.Min(minY, pos[i * 3 + 1]);
                    maxZ = System.Math.Max(maxZ, System.Math.Abs(pos[i * 3 + 2]));
                }
                int dv = closedMesh.VertexCount - openMesh.VertexCount;
                int dt = closedMesh.TriangleCount - openMesh.TriangleCount;
                UnityEngine.Debug.Log($"[CarAudit] {model} open=({openMesh.VertexCount}v/{openMesh.TriangleCount}t) closed=({closedMesh.VertexCount}v/{closedMesh.TriangleCount}t) delta=(+{dv}v/+{dt}t) minY={minY:F3} maxX={maxX:F3} (open={openMaxX:F3}) maxZ={maxZ:F3}");
                Assert.AreEqual(0, closedMesh.Inward(false), model + ": inward triangles");
                Assert.GreaterOrEqual(minY, wheels ? -0.01 : 0.14, model + ": ground clearance");
                Assert.LessOrEqual(maxX, openMaxX + 0.001, model + ": width bound");
            }
        }

        static void AssertModel(string model, int vertices, int triangles, int degenerate)
        {
            Assert.IsTrue(CarModels.IsPorted(model), model + " is ported");
            string colour = CarModels.DefaultColour(model);
            CarModels.Built car = CarModels.Build(model, colour, true, false);
            PlushMesh mesh = PlushMesh.From(car.Body, PlushMath.LinearFromHex(colour)).InUnityFrame(true);
            Assert.AreEqual(vertices, mesh.VertexCount, model + ": vertices");
            Assert.AreEqual(triangles, mesh.TriangleCount, model + ": triangles");
            Assert.AreEqual(0, mesh.Inward(false), model + ": triangles facing inwards after the turn");
            Assert.AreEqual(degenerate, mesh.Degenerate(), model + ": degenerate triangles");
        }
    }
}
