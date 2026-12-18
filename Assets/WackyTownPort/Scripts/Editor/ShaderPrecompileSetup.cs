using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using WackyTown.Game;

namespace WackyTown.Tools
{
    // Builds and wires the ShaderVariantCollection and GraphicsStateCollection assets used to
    // eliminate runtime shader/PSO compilation stutters in standalone builds.
    public static class ShaderPrecompileSetup
    {
        public const string VariantCollectionPath = "Assets/Resources/Shaders/WackyTownShaders.shadervariants";
        public const string GraphicsStatePath = "Assets/Resources/Shaders/WackyTownPSO.graphicsstate";

        public static string[] AllCustomShaderNames()
        {
            return new[]
            {
                PlushCar.FabricShaderName,
                PlushCar.VertexColourShaderName,
                SkyView.ShaderName,
                "WackyTown/Valley Landscape",
                "WackyTown/HarborBeam",
                "WackyTown/RearGlass",
                "WackyTown/WeatherFlakes"
            };
        }

        public static Shader FindCustomShader(string shaderName)
        {
            if (string.IsNullOrEmpty(shaderName)) return null;
            Shader shader = Shader.Find(shaderName);
            if (shader != null) return shader;
            switch (shaderName)
            {
                case "WackyTown/Valley Landscape": return Resources.Load<Shader>("ValleyLandscape");
                case "WackyTown/HarborBeam": return Resources.Load<Shader>("HarborBeam");
                case "WackyTown/RearGlass": return Resources.Load<Shader>("RearGlass");
                case "WackyTown/WeatherFlakes": return Resources.Load<Shader>("WeatherFlakes");
                default: return null;
            }
        }

        [MenuItem("Wacky Town/Rebuild shader warmup assets")]
        public static void RebuildAndWire()
        {
            EnsureFolder("Assets", "Resources");
            EnsureFolder("Assets/Resources", "Shaders");

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            ShaderVariantCollection svc = BuildVariantCollection();
            GraphicsStateCollection gsc = AssetDatabase.LoadAssetAtPath<GraphicsStateCollection>(GraphicsStatePath);
            if (gsc != null)
                Debug.Log($"[ShaderPrecompile] loaded GSC path={GraphicsStatePath} variants={gsc.variantCount} states={gsc.totalGraphicsStateCount}");

            WireGraphicsSettings(svc, gsc);
        }

        static ShaderVariantCollection BuildVariantCollection()
        {
            ShaderVariantCollection svc = AssetDatabase.LoadAssetAtPath<ShaderVariantCollection>(VariantCollectionPath);
            bool isNew = svc == null;
            if (isNew) svc = new ShaderVariantCollection();
            else svc.Clear();

            string[][] shadowVariants =
            {
                Array.Empty<string>(),
                new[] { "_MAIN_LIGHT_SHADOWS" },
                new[] { "_MAIN_LIGHT_SHADOWS_CASCADE" },
                new[] { "_MAIN_LIGHT_SHADOWS_CASCADE", "_SHADOWS_SOFT" },
                new[] { "_MAIN_LIGHT_SHADOWS_CASCADE", "_SHADOWS_SOFT_HIGH" },
                new[] { "_MAIN_LIGHT_SHADOWS_CASCADE", "_SHADOWS_SOFT_HIGH", "_CLUSTER_LIGHT_LOOP" }
            };

            Shader plushFabric = FindCustomShader(PlushCar.FabricShaderName);
            if (plushFabric != null)
            {
                PassType[] forwardPasses = { PassType.ScriptableRenderPipeline, PassType.Normal };
                string[][] plushBases =
                {
                    Array.Empty<string>(),
                    new[] { "FOG_LINEAR" },
                    new[] { "PLUSH_TINT" },
                    new[] { "INSTANCING_ON" },
                    new[] { "PLUSH_TINT", "INSTANCING_ON" },
                    new[] { "FOG_LINEAR", "PLUSH_TINT", "INSTANCING_ON" }
                };
                foreach (PassType pass in forwardPasses)
                {
                    foreach (string[] baseKw in plushBases)
                    {
                        foreach (string[] shadowKw in shadowVariants)
                            TryAdd(svc, plushFabric, pass, CombineKeywords(baseKw, shadowKw));
                    }
                }
                TryAdd(svc, plushFabric, PassType.ShadowCaster);
                TryAdd(svc, plushFabric, PassType.ShadowCaster, "INSTANCING_ON");
            }
            else Debug.LogError("ShaderPrecompileSetup: missing " + PlushCar.FabricShaderName);

            Shader landscape = FindCustomShader("WackyTown/Valley Landscape");
            if (landscape != null)
            {
                PassType[] forwardPasses = { PassType.ScriptableRenderPipeline, PassType.Normal };
                string[][] fogBases = { Array.Empty<string>(), new[] { "FOG_LINEAR" } };
                foreach (PassType pass in forwardPasses)
                {
                    foreach (string[] fogKw in fogBases)
                    {
                        foreach (string[] shadowKw in shadowVariants)
                            TryAdd(svc, landscape, pass, CombineKeywords(fogKw, shadowKw));
                    }
                }
                TryAdd(svc, landscape, PassType.ShadowCaster);
            }
            else Debug.LogError("ShaderPrecompileSetup: missing WackyTown/Valley Landscape");

            foreach (string fogShaderName in new[] { PlushCar.VertexColourShaderName, "WackyTown/HarborBeam" })
            {
                Shader shader = FindCustomShader(fogShaderName);
                if (shader == null)
                {
                    Debug.LogError("ShaderPrecompileSetup: missing " + fogShaderName);
                    continue;
                }
                TryAdd(svc, shader, PassType.ScriptableRenderPipeline);
                TryAdd(svc, shader, PassType.ScriptableRenderPipeline, "FOG_LINEAR");
                TryAdd(svc, shader, PassType.ScriptableRenderPipelineDefaultUnlit);
                TryAdd(svc, shader, PassType.ScriptableRenderPipelineDefaultUnlit, "FOG_LINEAR");
                TryAdd(svc, shader, PassType.Normal);
                TryAdd(svc, shader, PassType.Normal, "FOG_LINEAR");
            }

            foreach (string simpleName in new[] { SkyView.ShaderName, "WackyTown/RearGlass", "WackyTown/WeatherFlakes" })
            {
                Shader shader = FindCustomShader(simpleName);
                if (shader == null)
                {
                    Debug.LogError("ShaderPrecompileSetup: missing " + simpleName);
                    continue;
                }
                TryAdd(svc, shader, PassType.ScriptableRenderPipeline);
                TryAdd(svc, shader, PassType.ScriptableRenderPipelineDefaultUnlit);
                TryAdd(svc, shader, PassType.Normal);
            }

            if (isNew) AssetDatabase.CreateAsset(svc, VariantCollectionPath);
            else EditorUtility.SetDirty(svc);

            AssetDatabase.SaveAssets();
            Debug.Log($"[ShaderPrecompile] SVC built path={VariantCollectionPath} shaders={svc.shaderCount} variants={svc.variantCount}");
            return svc;
        }

        static void WireGraphicsSettings(ShaderVariantCollection svc, GraphicsStateCollection gsc)
        {
            UnityEngine.Object asset = GraphicsSettings.GetGraphicsSettings();
            var settings = new SerializedObject(asset);

            SerializedProperty preloaded = settings.FindProperty("m_PreloadedShaders");
            if (preloaded != null && svc != null)
            {
                bool present = false;
                for (int i = 0; i < preloaded.arraySize; i++)
                {
                    if (preloaded.GetArrayElementAtIndex(i).objectReferenceValue == svc)
                    {
                        present = true;
                        break;
                    }
                }
                if (!present)
                {
                    int idx = preloaded.arraySize;
                    preloaded.InsertArrayElementAtIndex(idx);
                    preloaded.GetArrayElementAtIndex(idx).objectReferenceValue = svc;
                }
            }

            if (gsc != null)
            {
                SerializedProperty gscProp = settings.FindProperty("m_GraphicsStateCollection");
                if (gscProp != null) gscProp.objectReferenceValue = gsc;

                SerializedProperty asyncProp = settings.FindProperty("m_WarmupAsync");
                if (asyncProp != null) asyncProp.boolValue = true;

                SerializedProperty startupProp = settings.FindProperty("m_CollectionStartupAction");
                if (startupProp != null)
                {
                    string[] names = startupProp.enumNames;
                    Debug.Log("[ShaderPrecompile] StartupAction enum: " + (names != null ? string.Join(", ", names) : "<none>"));
                    int warmIdx = FindWarmupEnumIndex(names);
                    startupProp.enumValueIndex = warmIdx >= 0 ? warmIdx : 0;
                    Debug.Log($"[ShaderPrecompile] StartupAction selected index={startupProp.enumValueIndex}");
                }
            }

            settings.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssetIfDirty(asset);
            Debug.Log($"[ShaderPrecompile] wired svc(shaders={(svc != null ? svc.shaderCount : 0)}, variants={(svc != null ? svc.variantCount : 0)}) gsc(exists={gsc != null}, variants={(gsc != null ? gsc.variantCount : 0)}, states={(gsc != null ? gsc.totalGraphicsStateCount : 0)})");
        }

        static int FindWarmupEnumIndex(string[] enumNames)
        {
            if (enumNames == null) return -1;
            for (int i = 0; i < enumNames.Length; i++)
            {
                string n = enumNames[i];
                if (string.IsNullOrEmpty(n)) continue;
                if (n.IndexOf("warmup", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    n.IndexOf("prewarm", StringComparison.OrdinalIgnoreCase) >= 0)
                    return i;
            }
            return -1;
        }

        static void TryAdd(ShaderVariantCollection svc, Shader shader, PassType pass, params string[] keywords)
        {
            try
            {
                var variant = keywords == null || keywords.Length == 0
                    ? new ShaderVariantCollection.ShaderVariant(shader, pass)
                    : new ShaderVariantCollection.ShaderVariant(shader, pass, keywords);
                svc.Add(variant);
            }
            catch (ArgumentException)
            {
            }
        }

        static string[] CombineKeywords(string[] a, string[] b)
        {
            if ((a == null || a.Length == 0) && (b == null || b.Length == 0)) return Array.Empty<string>();
            if (a == null || a.Length == 0) return b;
            if (b == null || b.Length == 0) return a;
            var result = new string[a.Length + b.Length];
            Array.Copy(a, 0, result, 0, a.Length);
            Array.Copy(b, 0, result, a.Length, b.Length);
            return result;
        }

        static void EnsureFolder(string parent, string child)
        {
            string full = parent + "/" + child;
            if (!AssetDatabase.IsValidFolder(full))
                AssetDatabase.CreateFolder(parent, child);
        }
    }
}
