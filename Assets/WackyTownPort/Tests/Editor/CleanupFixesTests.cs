using System;
using NUnit.Framework;
using UnityEngine;
using WackyTown.Game;
using WackyTown.Town;

namespace WackyTown.Tests
{
    public class CleanupFixesTests
    {
        [Test]
        public void BuildingsColliderHasNoTrianglesOver150Units()
        {
            var layout = new TownLayout();
            var town = new TownBuilder(layout, TownView.Seed);
            town.Build();

            var surface = new RideSurface();
            surface.Buildings(town);
            Mesh mesh = surface.Bake("Buildings");
            Assert.IsNotNull(mesh);

            try
            {
                Vector3[] verts = mesh.vertices;
                int[] tris = mesh.triangles;
                Assert.Greater(tris.Length, 0);

                float maxEdge = 0f;
                for (int i = 0; i < tris.Length; i += 3)
                {
                    Vector3 a = verts[tris[i]];
                    Vector3 b = verts[tris[i + 1]];
                    Vector3 c = verts[tris[i + 2]];
                    maxEdge = Mathf.Max(maxEdge, Vector3.Distance(a, b));
                    maxEdge = Mathf.Max(maxEdge, Vector3.Distance(b, c));
                    maxEdge = Mathf.Max(maxEdge, Vector3.Distance(c, a));
                }

                UnityEngine.Debug.Log($"[CleanupFixes] Buildings collider max triangle edge: {maxEdge:F2} m across {tris.Length / 3} triangles");
                Assert.Less(maxEdge, 150f, "Buildings collider still has triangles near PhysX 500-unit limit.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(mesh);
            }
        }

        [Test]
        public void DriverCabinLayoutPreservesRoundPartsAcrossAspects()
        {
            float[] aspects = { 4f / 3f, 16f / 10f, 16f / 9f, 21f / 9f };
            string[] cars = { "jumper", "zippy", "sundae", "hotdog" };

            foreach (float aspect in aspects)
            {
                float expectedScale = Mathf.Min(1f, aspect * 9f / 16f);
                Assert.AreEqual(expectedScale, DriverCabin.HorizontalScale(aspect), 1e-4f);

                foreach (string type in cars)
                {
                    var layout = DriverCabin.ComputeLayout(aspect, type);
                    Assert.AreEqual(aspect * 9f / 16f, layout.OuterWidth, 1e-4f);
                    Assert.AreEqual(expectedScale, layout.DashScaleX, 1e-4f);
                    Assert.AreEqual(layout.RoundScale.x, layout.RoundScale.y, 1e-5f, $"Round parts must stay 1:1 circular at aspect {aspect:F3}");
                    Assert.AreEqual(expectedScale, layout.RoundScale.x, 1e-4f);
                    Assert.AreEqual(1f, layout.RoundScale.z, 1e-4f);

                    Assert.AreEqual(layout.GaugeLeftOffset.x, layout.NeedleLeftOffset.x, 1e-4f);
                    Assert.AreEqual(layout.GaugeLeftOffset.y, layout.NeedleLeftOffset.y, 1e-4f);
                    Assert.AreEqual(layout.GaugeRightOffset.x, layout.NeedleRightOffset.x, 1e-4f);
                    Assert.AreEqual(layout.GaugeRightOffset.y, layout.NeedleRightOffset.y, 1e-4f);

                    float wheelClearance = Mathf.Abs(layout.GaugeLeftOffset.x) - (2.07f + 1.245f) * layout.RoundScale.x;
                    Assert.Greater(wheelClearance, 0.5f * layout.RoundScale.x, $"Gauge overlaps wheel at aspect {aspect:F3}");

                    float expectedWheelY = type == "hotdog" ? -3.59f : -3.075f;
                    Assert.AreEqual(expectedWheelY, layout.WheelOffset.y, 1e-4f);
                }
            }

            foreach (string type in cars)
            {
                using (var cabin = new DriverCabin(type, null))
                {
                    Assert.AreEqual(type, cabin.Type);
                }
            }
        }

        [Test]
        public void SignAtlasPopulatesAll64CellsCorrectly()
        {
            Texture2D atlas = SignAtlas.EnsureBound();
            Assert.IsNotNull(atlas);
            Assert.AreEqual(SignAtlas.Size, atlas.width);
            Assert.AreEqual(SignAtlas.Size, atlas.height);
            Assert.AreSame(atlas, Shader.GetGlobalTexture(SignAtlas.GlobalName));

            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
                return;

            string[] names = TownBuilder.ShopNames();
            int totalCells = SignAtlas.Columns * SignAtlas.Rows;
            Assert.AreEqual(64, totalCells);
            int cellW = SignAtlas.Size / SignAtlas.Columns;
            int cellH = SignAtlas.Size / SignAtlas.Rows;
            Color32[] pixels = atlas.GetPixels32();

            int CountOpaqueInteriorPixels(int cellIndex)
            {
                int col = cellIndex % SignAtlas.Columns;
                int row = cellIndex / SignAtlas.Columns;
                int x0 = col * cellW;
                int y0 = SignAtlas.Size - (row + 1) * cellH;
                int count = 0;
                for (int y = y0 + 12; y < y0 + cellH - 12; y++)
                {
                    for (int x = x0 + 14; x < x0 + cellW - 14; x++)
                    {
                        if (pixels[y * SignAtlas.Size + x].a > 128) count++;
                    }
                }
                return count;
            }

            for (int i = 0; i < names.Length; i++)
            {
                int count = CountOpaqueInteriorPixels(i);
                Assert.Greater(count, 20, $"Cell {i} ({names[i]}) should render opaque text pixels.");
            }
            for (int i = names.Length; i < totalCells; i++)
            {
                int count = CountOpaqueInteriorPixels(i);
                Assert.AreEqual(0, count, $"Unused cell {i} should remain transparent.");
            }
        }

        [Test]
        public void PlushMaterialBindsFabricAndSignAtlas()
        {
            Material mat = PlushCar.CreateMaterial();
            Assert.IsNotNull(mat);
            try
            {
                Assert.AreEqual(PlushCar.FabricShaderName, mat.shader.name);
                Assert.IsNotNull(Shader.GetGlobalTexture(FabricTextures.GlobalName));
                Assert.IsNotNull(Shader.GetGlobalTexture(SignAtlas.GlobalName));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(mat);
            }
        }

        [Test]
        public void ValleyLandscapeShaderSupportsInlinePasses()
        {
            Shader shader = Resources.Load<Shader>("ValleyLandscape");
            Assert.IsNotNull(shader, "ValleyLandscape shader should load from Resources.");
            Assert.AreEqual("WackyTown/Valley Landscape", shader.name);
            Assert.IsTrue(shader.isSupported, "ValleyLandscape shader should be supported on the active graphics backend.");
            Assert.GreaterOrEqual(shader.passCount, 4, "ValleyLandscape should include ForwardLit, ShadowCaster, DepthOnly, and DepthNormals passes.");
        }
    }
}
