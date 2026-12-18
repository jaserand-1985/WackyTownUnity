using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using WackyTown.Game;
using WackyTown.Tools;

namespace WackyTown.Tests
{
    public sealed class ShaderPrewarmTests
    {
        [Test]
        public void AllCustomShadersResolveWithoutErrors()
        {
            string[] names = ShaderPrecompileSetup.AllCustomShaderNames();
            Assert.AreEqual(7, names.Length);
            foreach (string name in names)
            {
                Shader shader = ShaderPrecompileSetup.FindCustomShader(name);
                Assert.IsNotNull(shader, "Missing shader: " + name);
                Assert.IsFalse(ShaderUtil.ShaderHasError(shader), "Shader has compile errors: " + name);
            }
        }

        [Test]
        public void ShaderVariantCollectionExistsAndIsPreloaded()
        {
            ShaderVariantCollection svc = AssetDatabase.LoadAssetAtPath<ShaderVariantCollection>(
                ShaderPrecompileSetup.VariantCollectionPath);
            Assert.IsNotNull(svc, "Missing ShaderVariantCollection at " + ShaderPrecompileSetup.VariantCollectionPath);
            Assert.GreaterOrEqual(svc.shaderCount, 7);
            Assert.Greater(svc.variantCount, 0);

            var settings = new SerializedObject(GraphicsSettings.GetGraphicsSettings());
            SerializedProperty preloaded = settings.FindProperty("m_PreloadedShaders");
            Assert.IsNotNull(preloaded);

            bool found = false;
            for (int i = 0; i < preloaded.arraySize; i++)
            {
                if (preloaded.GetArrayElementAtIndex(i).objectReferenceValue == svc)
                {
                    found = true;
                    break;
                }
            }
            Assert.IsTrue(found, "m_PreloadedShaders must reference " + ShaderPrecompileSetup.VariantCollectionPath);
        }

        [Test]
        public void GraphicsStateCollectionExistsAndIsWired()
        {
            GraphicsStateCollection gsc = AssetDatabase.LoadAssetAtPath<GraphicsStateCollection>(
                ShaderPrecompileSetup.GraphicsStatePath);
            Assert.IsNotNull(gsc, "Missing GraphicsStateCollection at " + ShaderPrecompileSetup.GraphicsStatePath);
            Assert.Greater(gsc.variantCount, 0);
            Assert.Greater(gsc.totalGraphicsStateCount, 0);

            var settings = new SerializedObject(GraphicsSettings.GetGraphicsSettings());
            SerializedProperty gscProp = settings.FindProperty("m_GraphicsStateCollection");
            Assert.IsNotNull(gscProp);
            Assert.AreEqual(gsc, gscProp.objectReferenceValue, "m_GraphicsStateCollection must reference " + ShaderPrecompileSetup.GraphicsStatePath);
        }

        [Test]
        public void TracePathFromArgsParsesFlag()
        {
            Assert.IsNull(ShaderPrewarmer.TracePathFromArgs(null));
            Assert.IsNull(ShaderPrewarmer.TracePathFromArgs(new[] { "-graphicsShots", "C:\\tmp" }));
            Assert.IsNull(ShaderPrewarmer.TracePathFromArgs(new[] { "-traceShaders" }));
            Assert.IsNull(ShaderPrewarmer.TracePathFromArgs(new[] { "-traceShaders", "   " }));
            Assert.AreEqual("C:\\tmp\\pso.graphicsstate",
                ShaderPrewarmer.TracePathFromArgs(new[] { "-graphicsShots", "C:\\tmp", "-traceShaders", " C:\\tmp\\pso.graphicsstate " }));
        }
    }
}
