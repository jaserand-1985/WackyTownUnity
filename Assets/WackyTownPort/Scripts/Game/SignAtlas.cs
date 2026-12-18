using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using WackyTown.Town;

namespace WackyTown.Game
{
    /// <summary>
    /// Generates the 4x16 shop sign atlas (fabric.js makeSignAtlas) and binds it globally as _WackySignAtlas.
    /// </summary>
    public static class SignAtlas
    {
        public const string GlobalName = "_WackySignAtlas";
        public const int Columns = 4;
        public const int Rows = 16;
        public const int Size = 1024;

        /// <summary>
        /// Returns the globally bound sign atlas texture, generating it once on first use.
        /// </summary>
        public static Texture2D EnsureBound()
        {
            var bound = Shader.GetGlobalTexture(GlobalName) as Texture2D;
            if (bound != null) return bound;

            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, true, false)
            {
                name = "Wacky shop sign atlas",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 4,
                hideFlags = HideFlags.HideAndDontSave,
            };

            string[] names = TownBuilder.ShopNames();
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
            {
                tex.SetPixels32(BuildBorderPixels(names.Length));
                tex.Apply(true, Application.isPlaying);
                Shader.SetGlobalTexture(GlobalName, tex);
                return tex;
            }

            RenderAtlas(tex, names);
            Shader.SetGlobalTexture(GlobalName, tex);
            return tex;
        }

        static Color32[] BuildBorderPixels(int signCount)
        {
            const int cellW = Size / Columns;
            const int cellH = Size / Rows;
            const int inset = 7;
            const int thickness = 2;
            const int dash = 5;
            const int period = 9;
            var pixels = new Color32[Size * Size];
            var stitch = new Color32(255, 246, 224, 217);

            for (int i = 0; i < signCount && i < Columns * Rows; i++)
            {
                int col = i % Columns;
                int row = i / Columns;
                int x0 = col * cellW + inset;
                int x1 = (col + 1) * cellW - inset;
                int yTop = Size - 1 - (row * cellH + inset);
                int yBot = Size - 1 - ((row + 1) * cellH - inset);

                for (int x = x0; x < x1; x++)
                {
                    if ((x - x0) % period >= dash) continue;
                    for (int t = 0; t < thickness; t++)
                    {
                        pixels[(yTop - t) * Size + x] = stitch;
                        pixels[(yBot + t) * Size + x] = stitch;
                    }
                }
                for (int y = yBot; y <= yTop; y++)
                {
                    if ((y - yBot) % period >= dash) continue;
                    for (int t = 0; t < thickness; t++)
                    {
                        pixels[y * Size + (x0 + t)] = stitch;
                        pixels[y * Size + (x1 - 1 - t)] = stitch;
                    }
                }
            }
            return pixels;
        }

        static void RenderAtlas(Texture2D target, string[] names)
        {
            const float CellW = Size / (float)Columns;
            const float CellH = Size / (float)Rows;
            const int TempLayer = 31;

            var rt = new RenderTexture(Size, Size, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB)
            {
                useMipMap = false,
                autoGenerateMips = false,
            };
            rt.Create();

            var borderTex = new Texture2D(Size, Size, TextureFormat.RGBA32, false, false)
            {
                hideFlags = HideFlags.HideAndDontSave,
            };
            borderTex.SetPixels32(BuildBorderPixels(names.Length));
            borderTex.Apply(false, true);

            var camObj = new GameObject("SignAtlasCamera") { layer = TempLayer, hideFlags = HideFlags.HideAndDontSave };
            var canvasObj = new GameObject("SignAtlasCanvas") { layer = TempLayer, hideFlags = HideFlags.HideAndDontSave };
            Camera cam = null;
            Material textMat = null;
            var prevActive = RenderTexture.active;

            try
            {
                cam = camObj.AddComponent<Camera>();
                cam.orthographic = true;
                cam.orthographicSize = Size * 0.5f;
                cam.nearClipPlane = 0.1f;
                cam.farClipPlane = 50f;
                cam.cullingMask = 1 << TempLayer;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
                cam.targetTexture = rt;
                cam.enabled = false;
                cam.allowHDR = false;
                cam.allowMSAA = false;

                var canvas = canvasObj.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.WorldSpace;
                canvas.worldCamera = cam;
                var root = (RectTransform)canvasObj.transform;
                root.position = new Vector3(0f, 0f, 10f);
                root.sizeDelta = new Vector2(Size, Size);
                root.localScale = Vector3.one;

                var borderObj = new GameObject("Borders", typeof(RectTransform), typeof(RawImage));
                borderObj.layer = TempLayer;
                borderObj.transform.SetParent(root, false);
                var borderRect = (RectTransform)borderObj.transform;
                borderRect.anchorMin = Vector2.zero;
                borderRect.anchorMax = Vector2.one;
                borderRect.sizeDelta = Vector2.zero;
                var raw = borderObj.GetComponent<RawImage>();
                raw.texture = borderTex;
                raw.raycastTarget = false;

                TMP_FontAsset font = Resources.Load<TMP_FontAsset>("Fonts/LuckiestGuy SDF")
                                  ?? Resources.Load<TMP_FontAsset>("Fonts/Fredoka SDF");
                if (font != null && font.material != null)
                {
                    textMat = new Material(font.material) { hideFlags = HideFlags.HideAndDontSave };
                    textMat.EnableKeyword("OUTLINE_ON");
                    textMat.SetFloat("_OutlineWidth", 0.24f);
                    textMat.SetColor("_OutlineColor", new Color(0.235f, 0.118f, 0.078f, 0.92f));
                }

                Color cream = new Color(1f, 0.965f, 0.878f, 1f);
                for (int i = 0; i < names.Length && i < Columns * Rows; i++)
                {
                    int col = i % Columns;
                    int row = i / Columns;
                    float cx = -Size * 0.5f + (col + 0.5f) * CellW;
                    float cy = Size * 0.5f - (row + 0.5f) * CellH;

                    var labelObj = new GameObject("Sign" + i, typeof(RectTransform));
                    labelObj.layer = TempLayer;
                    labelObj.transform.SetParent(root, false);
                    var labelRect = (RectTransform)labelObj.transform;
                    labelRect.anchoredPosition = new Vector2(cx, cy - 2f);
                    labelRect.sizeDelta = new Vector2(CellW - 24f, CellH - 16f);

                    var tmp = labelObj.AddComponent<TextMeshProUGUI>();
                    if (font != null) tmp.font = font;
                    if (textMat != null) tmp.fontSharedMaterial = textMat;
                    tmp.text = names[i];
                    tmp.color = cream;
                    tmp.alignment = TextAlignmentOptions.Center;
                    tmp.textWrappingMode = TextWrappingModes.NoWrap;
                    tmp.enableAutoSizing = true;
                    tmp.fontSizeMin = 14f;
                    tmp.fontSizeMax = 38f;
                    tmp.raycastTarget = false;
                }

                Canvas.ForceUpdateCanvases();
                cam.Render();
                RenderTexture.active = rt;
                target.ReadPixels(new Rect(0f, 0f, Size, Size), 0, 0, true);
                target.Apply(true, Application.isPlaying);
            }
            finally
            {
                RenderTexture.active = prevActive;
                if (cam != null) cam.targetTexture = null;
                canvasObj.SetActive(false);
                camObj.SetActive(false);
                DestroyTemp(canvasObj);
                DestroyTemp(camObj);
                DestroyTemp(textMat);
                DestroyTemp(borderTex);
                rt.Release();
                DestroyTemp(rt);
            }
        }

        static void DestroyTemp(Object obj)
        {
            if (obj == null) return;
            if (Application.isPlaying) Object.Destroy(obj);
            else Object.DestroyImmediate(obj);
        }
    }
}
