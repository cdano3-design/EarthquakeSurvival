using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using EarthquakeSurvival;

namespace EarthquakeSurvival.EditorTools
{
    /// <summary>
    /// Enhanced automated Unity Editor builder for EARTHQUAKE SURVIVAL (URP Edition).
    /// Constructs URP Lit materials, Post-Processing Volume (ACES + Bloom + Vignette),
    /// detailed 3D architecture, Emergency Ambulance & Fire Truck, dust & spark particle systems,
    /// indoor falling physics props, live top-down Minimap, usable [F] Flashlight, 3D Sky Beacon,
    /// glowing evacuation arrows, Settings sliders, Inventory Hotbar, and DRRM Safety Check Quiz.
    /// </summary>
    public static partial class EarthquakeSurvivalProjectBuilder
    {
        internal const string MaterialsRoot = "Assets/Materials";
        internal const string TexturesRoot = "Assets/Materials/Textures";
        internal const string ModelsRoot = "Assets/Models";
        internal const string PrefabsRoot = "Assets/Prefabs";
        internal const string ScenesRoot = "Assets/Scenes";
        internal const string AudioRoot = "Assets/Audio";
        internal const string UIRoot = "Assets/UI";
        internal const int MinimapLayer = 30;

        internal static Dictionary<string, Material> mats;
        internal static Mesh gableRoofMesh;
        internal static Mesh treeConeMesh;
        internal static Mesh ringMesh;
        internal static Mesh doubleSidedFlagMesh;
        internal static Font uiFont;
        internal static Font uiFontBold;
        internal static Material worldTextMat;
        internal static Sprite whiteBarSprite;
        internal static RenderTexture minimapRT;
        internal static VolumeProfile postProcessProfile;

        [MenuItem("Earthquake Survival/Build Complete Game")]
        public static void BuildCompleteGame()
        {
            Debug.Log("[EarthquakeSurvival] Starting ENHANCED URP 6-Location game build...");

            EnsureDirectories();
            AssetDatabase.Refresh();
            PrepareUISpritesAndAssets();

            LoadCrispUIFonts();

            CreateProceduralMeshes();
            CreateMaterials();
            CreatePostProcessProfile();
            BuildMainMenuScene();
            BuildGameplayScene();
            BuildAllAdditionalLocations();
            ConfigureBuildSettings();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[EarthquakeSurvival] ENHANCED 6-LOCATION BUILD COMPLETE! MainMenu + House, School, Mall, Office, Road/Bridge, and Seaside (Tsunami) are ready!");
        }

        private static void EnsureDirectories()
        {
            string[] dirs = { MaterialsRoot, ModelsRoot, PrefabsRoot, ScenesRoot, UIRoot, AudioRoot };
            foreach (string d in dirs)
            {
                if (!Directory.Exists(d)) Directory.CreateDirectory(d);
            }
        }

        private static void LoadCrispUIFonts()
        {
            const string boldPath = "Assets/Resources/Fonts/UI_SegoeBold.ttf";
            const string regPath = "Assets/Resources/Fonts/UI_SegoeRegular.ttf";
            string[] fontPaths = { boldPath, regPath };
            foreach (string fp in fontPaths)
            {
                TrueTypeFontImporter imp = AssetImporter.GetAtPath(fp) as TrueTypeFontImporter;
                if (imp != null && (imp.fontRenderingMode != FontRenderingMode.HintedSmooth || imp.fontTextureCase != FontTextureCase.Dynamic))
                {
                    imp.fontRenderingMode = FontRenderingMode.HintedSmooth;
                    imp.fontTextureCase = FontTextureCase.Dynamic;
                    imp.SaveAndReimport();
                }
            }

            uiFontBold = AssetDatabase.LoadAssetAtPath<Font>(boldPath);
            uiFont = AssetDatabase.LoadAssetAtPath<Font>(regPath);

            Font fallback = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (fallback == null) fallback = Font.CreateDynamicFontFromOSFont("Arial", 16);
            if (uiFontBold == null) uiFontBold = fallback;
            if (uiFont == null) uiFont = uiFontBold;

            // Create depth-tested, back-face-culled 3D world text material so signs NEVER bleed through beams/walls or mirror backwards!
            Shader wtShader = Shader.Find("EarthquakeSurvival/CrispWorldText");
            if (wtShader != null && uiFontBold != null && uiFontBold.material != null)
            {
                string matPath = "Assets/Resources/Fonts/Mat_CrispWorldText.mat";
                Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (mat == null)
                {
                    mat = new Material(wtShader);
                    AssetDatabase.CreateAsset(mat, matPath);
                }
                else
                {
                    mat.shader = wtShader;
                }
                mat.mainTexture = uiFontBold.material.mainTexture;
                mat.color = Color.white;
                EditorUtility.SetDirty(mat);
                worldTextMat = mat;
            }
            else
            {
                worldTextMat = uiFontBold != null ? uiFontBold.material : null;
            }
        }

        private static void PrepareUISpritesAndAssets()
        {
            string barPath = $"{UIRoot}/Tex_WhiteBar.png";
            TextureImporter importer = AssetImporter.GetAtPath(barPath) as TextureImporter;
            if (importer != null && importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.SaveAndReimport();
            }
            whiteBarSprite = AssetDatabase.LoadAssetAtPath<Sprite>(barPath);

            // Persistent Minimap RenderTexture
            string rtPath = $"{UIRoot}/MinimapRT.renderTexture";
            minimapRT = AssetDatabase.LoadAssetAtPath<RenderTexture>(rtPath);
            if (minimapRT == null)
            {
                minimapRT = new RenderTexture(256, 256, 16, RenderTextureFormat.ARGB32);
                minimapRT.name = "MinimapRT";
                AssetDatabase.CreateAsset(minimapRT, rtPath);
            }
        }

        private static void CreatePostProcessProfile()
        {
            string path = $"{MaterialsRoot}/DRRM_PostProcessProfile.asset";
            postProcessProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (postProcessProfile != null)
            {
                AssetDatabase.DeleteAsset(path);
            }

            postProcessProfile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(postProcessProfile, path);

            Tonemapping tm = postProcessProfile.Add<Tonemapping>(true);
            tm.mode.Override(TonemappingMode.ACES);

            Bloom bloom = postProcessProfile.Add<Bloom>(true);
            bloom.threshold.Override(0.95f);
            bloom.intensity.Override(0.45f);
            bloom.scatter.Override(0.62f);

            ColorAdjustments ca = postProcessProfile.Add<ColorAdjustments>(true);
            ca.postExposure.Override(0.10f);
            ca.contrast.Override(10f);
            ca.saturation.Override(12f);

            Vignette vig = postProcessProfile.Add<Vignette>(true);
            vig.intensity.Override(0.16f);
            vig.smoothness.Override(0.35f);

            // Low-health Blurred Vision & Dizzy Edge overrides (activated dynamically at runtime when HP <= 38%)
            DepthOfField dof = postProcessProfile.Add<DepthOfField>(false);
            dof.mode.Override(DepthOfFieldMode.Gaussian);
            dof.gaussianStart.Override(25f);
            dof.gaussianEnd.Override(50f);
            dof.gaussianMaxRadius.Override(0.5f);

            ChromaticAberration ca2 = postProcessProfile.Add<ChromaticAberration>(false);
            ca2.intensity.Override(0f);

            EditorUtility.SetDirty(postProcessProfile);
        }

        private static void AddGlobalPostProcessVolume()
        {
            GameObject volObj = new GameObject("Global_URP_Volume");
            Volume vol = volObj.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 1f;
            vol.sharedProfile = postProcessProfile;
        }

        // =========================================================================
        // 1. PROCEDURAL 3D MESHES (Assets/Models/)
        // =========================================================================

        private static void CreateProceduralMeshes()
        {
            gableRoofMesh = SaveOrLoadMesh(CreateGableRoofMesh(), $"{ModelsRoot}/GableRoof.asset");
            treeConeMesh = SaveOrLoadMesh(CreateConeMesh(12, 1f, 2f), $"{ModelsRoot}/TreeCanopyCone.asset");
            ringMesh = SaveOrLoadMesh(CreateFlatRingMesh(32, 0.86f, 1.0f), $"{ModelsRoot}/BeaconRing.asset");
            doubleSidedFlagMesh = SaveOrLoadMesh(CreateDoubleSidedFlagMesh(), $"{ModelsRoot}/DoubleSidedFlag.asset");
        }

        /// <summary>
        /// Custom 2-sided flag cloth mesh (hoist at x=0, flying edge at x=+1, height y=-0.5..+0.5)
        /// where BOTH front (-Z) and back (+Z) faces keep v=1 at TOP (Royal Blue ALWAYS on top,
        /// Scarlet Red ALWAYS on bottom) and u=0 at the FLAGPOLE (White Triangle ALWAYS at the hoist!).
        /// </summary>
        private static Mesh CreateDoubleSidedFlagMesh()
        {
            Mesh m = new Mesh { name = "DoubleSidedFlag" };
            Vector3[] verts =
            {
                // Front face (-Z normal)
                new Vector3(0f, -0.5f, -0.02f),
                new Vector3(0f,  0.5f, -0.02f),
                new Vector3(1f,  0.5f, -0.02f),
                new Vector3(1f, -0.5f, -0.02f),
                // Back face (+Z normal)
                new Vector3(0f, -0.5f,  0.02f),
                new Vector3(1f, -0.5f,  0.02f),
                new Vector3(1f,  0.5f,  0.02f),
                new Vector3(0f,  0.5f,  0.02f)
            };
            Vector2[] uvs =
            {
                // Front: u=0 at pole (x=0), v=1 at top (Royal Blue on top!)
                new Vector2(0f, 0f),
                new Vector2(0f, 1f),
                new Vector2(1f, 1f),
                new Vector2(1f, 0f),
                // Back: u=0 at pole (x=0), v=1 at top (Royal Blue on top!)
                new Vector2(0f, 0f),
                new Vector2(1f, 0f),
                new Vector2(1f, 1f),
                new Vector2(0f, 1f)
            };
            int[] tris =
            {
                0, 1, 2,  0, 2, 3,
                4, 5, 6,  4, 6, 7
            };
            m.vertices = verts;
            m.uv = uvs;
            m.triangles = tris;
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        private static Mesh SaveOrLoadMesh(Mesh mesh, string assetPath)
        {
            if (AssetDatabase.LoadAssetAtPath<Mesh>(assetPath) != null)
            {
                AssetDatabase.DeleteAsset(assetPath);
            }
            AssetDatabase.CreateAsset(mesh, assetPath);
            return AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
        }

        private static Mesh CreateGableRoofMesh()
        {
            Mesh m = new Mesh { name = "GableRoof" };
            Vector3[] verts =
            {
                new Vector3(-0.5f, 0f, -0.5f), new Vector3(0.5f, 0f, -0.5f), new Vector3(0f, 1f, -0.5f),
                new Vector3(0.5f, 0f, 0.5f), new Vector3(-0.5f, 0f, 0.5f), new Vector3(0f, 1f, 0.5f),
                new Vector3(-0.5f, 0f, 0.5f), new Vector3(-0.5f, 0f, -0.5f), new Vector3(0f, 1f, -0.5f), new Vector3(0f, 1f, 0.5f),
                new Vector3(0.5f, 0f, -0.5f), new Vector3(0.5f, 0f, 0.5f), new Vector3(0f, 1f, 0.5f), new Vector3(0f, 1f, -0.5f),
                new Vector3(-0.5f, 0f, -0.5f), new Vector3(-0.5f, 0f, 0.5f), new Vector3(0.5f, 0f, 0.5f), new Vector3(0.5f, 0f, -0.5f),
            };
            Vector2[] uvs =
            {
                new Vector2(0,0), new Vector2(1,0), new Vector2(0.5f,1),
                new Vector2(0,0), new Vector2(1,0), new Vector2(0.5f,1),
                new Vector2(0,0), new Vector2(2,0), new Vector2(2,1), new Vector2(0,1),
                new Vector2(0,0), new Vector2(2,0), new Vector2(2,1), new Vector2(0,1),
                new Vector2(0,0), new Vector2(0,1), new Vector2(1,1), new Vector2(1,0),
            };
            int[] tris =
            {
                0, 2, 1, 3, 5, 4,
                6, 9, 8, 6, 8, 7,
                10, 13, 12, 10, 12, 11,
                14, 15, 16, 14, 16, 17
            };
            m.vertices = verts;
            m.uv = uvs;
            m.triangles = tris;
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        private static Mesh CreateConeMesh(int segments, float radius, float height)
        {
            Mesh m = new Mesh { name = "TreeCanopyCone" };
            List<Vector3> verts = new List<Vector3>();
            List<int> tris = new List<int>();
            Vector3 apex = new Vector3(0f, height, 0f);
            Vector3 bottomCenter = Vector3.zero;

            for (int i = 0; i < segments; i++)
            {
                float a0 = (i / (float)segments) * Mathf.PI * 2f;
                float a1 = ((i + 1) / (float)segments) * Mathf.PI * 2f;
                Vector3 p0 = new Vector3(Mathf.Cos(a0) * radius, 0f, Mathf.Sin(a0) * radius);
                Vector3 p1 = new Vector3(Mathf.Cos(a1) * radius, 0f, Mathf.Sin(a1) * radius);

                int idx = verts.Count;
                verts.Add(p0); verts.Add(apex); verts.Add(p1);
                tris.Add(idx); tris.Add(idx + 1); tris.Add(idx + 2);

                int bIdx = verts.Count;
                verts.Add(bottomCenter); verts.Add(p0); verts.Add(p1);
                tris.Add(bIdx); tris.Add(bIdx + 1); tris.Add(bIdx + 2);
            }
            m.vertices = verts.ToArray();
            m.triangles = tris.ToArray();
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        private static Mesh CreateFlatRingMesh(int segments, float innerR, float outerR)
        {
            Mesh m = new Mesh { name = "BeaconRing" };
            Vector3[] verts = new Vector3[segments * 2];
            int[] tris = new int[segments * 6];

            for (int i = 0; i < segments; i++)
            {
                float a = (i / (float)segments) * Mathf.PI * 2f;
                float c = Mathf.Cos(a);
                float s = Mathf.Sin(a);
                verts[i * 2] = new Vector3(c * innerR, 0.03f, s * innerR);
                verts[i * 2 + 1] = new Vector3(c * outerR, 0.03f, s * outerR);

                int next = (i + 1) % segments;
                int t = i * 6;
                tris[t] = i * 2; tris[t + 1] = next * 2 + 1; tris[t + 2] = i * 2 + 1;
                tris[t + 3] = i * 2; tris[t + 4] = next * 2; tris[t + 5] = next * 2 + 1;
            }
            m.vertices = verts;
            m.triangles = tris;
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        // =========================================================================
        // 2. URP PBR MATERIALS (Assets/Materials/)
        // =========================================================================

        private static void CreateMaterials()
        {
            mats = new Dictionary<string, Material>();

            mats["Grass"] = MakeMat("Mat_Grass", new Color(0.95f, 1f, 0.95f), 0.12f, 0f, $"{TexturesRoot}/Tex_Grass.png", new Vector2(36f, 36f));
            mats["Road"] = MakeMat("Mat_Road", Color.white, 0.25f, 0f, $"{TexturesRoot}/Tex_AsphaltRoad.png", new Vector2(1f, 14f));
            mats["RoadShort"] = MakeMat("Mat_RoadShort", Color.white, 0.25f, 0f, $"{TexturesRoot}/Tex_AsphaltRoad.png", new Vector2(1f, 9f));
            mats["Sidewalk"] = MakeMat("Mat_Sidewalk", Color.white, 0.2f, 0f, $"{TexturesRoot}/Tex_Sidewalk.png", new Vector2(22f, 1.5f));
            mats["Brick"] = MakeMat("Mat_Brick", Color.white, 0.15f, 0f, $"{TexturesRoot}/Tex_BrickWall.png", new Vector2(3f, 1.5f));
            mats["WoodFloor"] = MakeMat("Mat_WoodFloor", Color.white, 0.35f, 0f, $"{TexturesRoot}/Tex_WoodFloor.png", new Vector2(4f, 4f));
            mats["Roof"] = MakeMat("Mat_Roof", Color.white, 0.2f, 0f, $"{TexturesRoot}/Tex_RoofTiles.png", new Vector2(3f, 2f));
            mats["HazardStripes"] = MakeMat("Mat_HazardStripes", Color.white, 0.25f, 0f, $"{TexturesRoot}/Tex_HazardStripes.png", new Vector2(4f, 1f));
            mats["EvacSign"] = MakeMat("Mat_EvacSign", Color.white, 0.4f, 0f, $"{UIRoot}/Tex_EvacSign.png", Vector2.one, new Color(0.15f, 0.65f, 0.30f));
            mats["FloorArrow"] = MakeMat("Mat_FloorArrow", Color.white, 0.3f, 0f, $"{UIRoot}/Tex_FloorArrow.png", Vector2.one, new Color(0.18f, 0.95f, 0.48f) * 1.15f, true);
            mats["Rug"] = MakeMat("Mat_Rug", Color.white, 0.1f, 0f, $"{TexturesRoot}/Tex_Rug.png", Vector2.one);
            mats["Painting"] = MakeMat("Mat_Painting", Color.white, 0.3f, 0f, $"{TexturesRoot}/Tex_Painting.png", Vector2.one);

            // Architectural & Prop Colors
            mats["WallCream"] = MakeMat("Mat_WallCream", new Color(0.95f, 0.92f, 0.85f), 0.15f, 0f);
            mats["WallBlue"] = MakeMat("Mat_WallBlue", new Color(0.70f, 0.82f, 0.92f), 0.15f, 0f);
            mats["WallSage"] = MakeMat("Mat_WallSage", new Color(0.75f, 0.86f, 0.76f), 0.15f, 0f);
            mats["WallTerracotta"] = MakeMat("Mat_WallTerracotta", new Color(0.90f, 0.76f, 0.64f), 0.15f, 0f);
            mats["InteriorWall"] = MakeMat("Mat_InteriorWall", new Color(0.94f, 0.93f, 0.89f), 0.12f, 0f);
            mats["SchoolWall"] = MakeMat("Mat_SchoolWall", new Color(0.96f, 0.91f, 0.78f), 0.18f, 0f);
            mats["SchoolTrim"] = MakeMat("Mat_SchoolTrim", new Color(0.20f, 0.34f, 0.56f), 0.25f, 0f);
            mats["DamagedWall"] = MakeMat("Mat_DamagedWall", new Color(0.56f, 0.53f, 0.50f), 0.08f, 0f);
            mats["OakWood"] = MakeMat("Mat_OakWood", new Color(0.46f, 0.28f, 0.14f), 0.38f, 0f);
            mats["DarkWood"] = MakeMat("Mat_DarkWood", new Color(0.30f, 0.19f, 0.11f), 0.32f, 0f);
            mats["Glass"] = MakeMat("Mat_Glass", new Color(0.54f, 0.78f, 0.94f), 0.90f, 0.15f);
            mats["Metal"] = MakeMat("Mat_Metal", new Color(0.32f, 0.36f, 0.40f), 0.65f, 0.75f);
            mats["SilverMetal"] = MakeMat("Mat_SilverMetal", new Color(0.76f, 0.79f, 0.82f), 0.76f, 0.78f);
            mats["LampGlow"] = MakeMat("Mat_LampGlow", new Color(1f, 0.96f, 0.82f), 0.5f, 0f, null, Vector2.one, new Color(1f, 0.92f, 0.65f) * 2.2f);
            mats["SafeGreen"] = MakeMat("Mat_SafeGreen", new Color(0.14f, 0.85f, 0.40f), 0.4f, 0f, null, Vector2.one, new Color(0.12f, 0.80f, 0.36f) * 1.4f);
            mats["HazardRed"] = MakeMat("Mat_HazardRed", new Color(0.92f, 0.18f, 0.16f), 0.35f, 0f, null, Vector2.one, new Color(0.90f, 0.16f, 0.14f) * 1.4f);
            mats["SupplyGold"] = MakeMat("Mat_SupplyGold", new Color(1f, 0.80f, 0.16f), 0.55f, 0.2f, null, Vector2.one, new Color(0.85f, 0.62f, 0.08f) * 1.3f);
            mats["FirstAidRed"] = MakeMat("Mat_FirstAidRed", new Color(0.88f, 0.16f, 0.16f), 0.45f, 0.05f);
            mats["White"] = MakeMat("Mat_White", new Color(0.96f, 0.97f, 0.98f), 0.25f, 0f);
            mats["WaterBlue"] = MakeMat("Mat_WaterBlue", new Color(0.16f, 0.64f, 0.96f), 0.75f, 0.05f);
            mats["GoBagOrange"] = MakeMat("Mat_GoBagOrange", new Color(0.95f, 0.44f, 0.10f), 0.25f, 0f);
            mats["TentCanvas"] = MakeMat("Mat_TentCanvas", new Color(0.94f, 0.96f, 0.98f), 0.15f, 0f);
            mats["TentAccent"] = MakeMat("Mat_TentAccent", new Color(0.10f, 0.54f, 0.36f), 0.25f, 0f);
            mats["SkyBeacon"] = MakeMat("Mat_SkyBeacon", new Color(0.16f, 0.95f, 0.52f, 0.28f), 0.1f, 0f, null, Vector2.one, new Color(0.16f, 0.95f, 0.52f) * 1.5f, true);
            mats["PlayerArrow"] = MakeMat("Mat_PlayerArrow", new Color(0.12f, 0.88f, 1f), 0.2f, 0f, null, Vector2.one, new Color(0.12f, 0.88f, 1f) * 1.6f);
            mats["Cloud"] = MakeMat("Mat_Cloud", new Color(0.98f, 0.99f, 1f), 0.05f, 0f);
            mats["TVScreen"] = MakeMat("Mat_TVScreen", new Color(0.08f, 0.10f, 0.14f), 0.85f, 0.2f);
            mats["BookRed"] = MakeMat("Mat_BookRed", new Color(0.76f, 0.20f, 0.20f), 0.2f, 0f);
            mats["BookBlue"] = MakeMat("Mat_BookBlue", new Color(0.18f, 0.42f, 0.74f), 0.2f, 0f);
            mats["BookGreen"] = MakeMat("Mat_BookGreen", new Color(0.20f, 0.58f, 0.32f), 0.2f, 0f);
            mats["BookYellow"] = MakeMat("Mat_BookYellow", new Color(0.88f, 0.70f, 0.16f), 0.2f, 0f);
            mats["EmergencyRed"] = MakeMat("Mat_EmergencyRed", new Color(1f, 0.14f, 0.12f), 0.6f, 0.1f, null, Vector2.one, new Color(1f, 0.14f, 0.12f) * 2.2f);
            mats["EmergencyBlue"] = MakeMat("Mat_EmergencyBlue", new Color(0.14f, 0.46f, 1f), 0.6f, 0.1f, null, Vector2.one, new Color(0.14f, 0.46f, 1f) * 2.2f);
            mats["FlowerPink"] = MakeMat("Mat_FlowerPink", new Color(0.94f, 0.42f, 0.56f), 0.1f, 0f);

            // Cars
            mats["CarRed"] = MakeMat("Mat_CarRed", new Color(0.80f, 0.16f, 0.16f), 0.78f, 0.35f);
            mats["CarNavy"] = MakeMat("Mat_CarNavy", new Color(0.14f, 0.28f, 0.54f), 0.78f, 0.35f);
            mats["CarTaxi"] = MakeMat("Mat_CarTaxi", new Color(0.94f, 0.74f, 0.12f), 0.68f, 0.25f);
            mats["CarSilver"] = MakeMat("Mat_CarSilver", new Color(0.75f, 0.78f, 0.82f), 0.82f, 0.55f);
            mats["Tire"] = MakeMat("Mat_Tire", new Color(0.12f, 0.12f, 0.14f), 0.15f, 0f);

            // Trees & People
            mats["Trunk"] = MakeMat("Mat_Trunk", new Color(0.38f, 0.25f, 0.15f), 0.1f, 0f);
            mats["Foliage1"] = MakeMat("Mat_Foliage1", new Color(0.18f, 0.54f, 0.22f), 0.12f, 0f);
            mats["Foliage2"] = MakeMat("Mat_Foliage2", new Color(0.24f, 0.64f, 0.26f), 0.12f, 0f);
            mats["Skin"] = MakeMat("Mat_Skin", new Color(0.88f, 0.70f, 0.56f), 0.2f, 0f);
            mats["ShirtCoral"] = MakeMat("Mat_ShirtCoral", new Color(0.90f, 0.36f, 0.34f), 0.14f, 0f, $"{TexturesRoot}/Tex_ShirtFabric.png", new Vector2(1.5f, 1.5f));
            mats["ShirtBlue"] = MakeMat("Mat_ShirtBlue", new Color(0.20f, 0.48f, 0.88f), 0.14f, 0f, $"{TexturesRoot}/Tex_ShirtFabric.png", new Vector2(1.5f, 1.5f));
            mats["ShirtTeal"] = MakeMat("Mat_ShirtTeal", new Color(0.14f, 0.62f, 0.60f), 0.14f, 0f, $"{TexturesRoot}/Tex_ShirtFabric.png", new Vector2(1.5f, 1.5f));
            mats["ShirtPurple"] = MakeMat("Mat_ShirtPurple", new Color(0.58f, 0.34f, 0.80f), 0.14f, 0f, $"{TexturesRoot}/Tex_ShirtFabric.png", new Vector2(1.5f, 1.5f));
            mats["ShirtGreen"] = MakeMat("Mat_ShirtGreen", new Color(0.20f, 0.68f, 0.40f), 0.14f, 0f, $"{TexturesRoot}/Tex_ShirtFabric.png", new Vector2(1.5f, 1.5f));
            mats["ShirtYellow"] = MakeMat("Mat_ShirtYellow", new Color(0.94f, 0.76f, 0.18f), 0.14f, 0f, $"{TexturesRoot}/Tex_ShirtFabric.png", new Vector2(1.5f, 1.5f));
            mats["PlayerHeroShirt"] = MakeMat("Mat_PlayerHeroShirt", new Color(0.18f, 0.46f, 0.86f), 0.18f, 0f, $"{TexturesRoot}/Tex_JacketResponder.png", new Vector2(1f, 1f));
            mats["OfficerVest"] = MakeMat("Mat_OfficerVest", new Color(0.96f, 0.54f, 0.08f), 0.22f, 0f, $"{TexturesRoot}/Tex_JacketResponder.png", new Vector2(1f, 1f));
            mats["HairDark"] = MakeMat("Mat_HairDark", new Color(0.16f, 0.13f, 0.11f), 0.15f, 0f);
            mats["HairBrown"] = MakeMat("Mat_HairBrown", new Color(0.36f, 0.22f, 0.12f), 0.18f, 0f);
            mats["HairGrey"] = MakeMat("Mat_HairGrey", new Color(0.76f, 0.78f, 0.80f), 0.18f, 0f);
            mats["SkinLight"] = MakeMat("Mat_SkinLight", new Color(0.93f, 0.77f, 0.64f), 0.2f, 0f);
            mats["SkinWarm"] = MakeMat("Mat_SkinWarm", new Color(0.78f, 0.57f, 0.42f), 0.2f, 0f);
            mats["ShoeDark"] = MakeMat("Mat_ShoeDark", new Color(0.14f, 0.12f, 0.12f), 0.25f, 0f);
            mats["ReflectiveStrip"] = MakeMat("Mat_ReflectiveStrip", new Color(0.92f, 1f, 0.28f), 0.6f, 0.1f, null, Vector2.one, new Color(0.65f, 0.75f, 0.12f));
            mats["OceanWater"] = MakeMat("Mat_OceanWater", new Color(0.08f, 0.44f, 0.68f, 0.84f), 0.92f, 0.15f, null, Vector2.one, new Color(0.02f, 0.14f, 0.24f), true);
            mats["BeachSand"] = MakeMat("Mat_BeachSand", new Color(0.92f, 0.84f, 0.64f), 0.08f, 0f);
            mats["MountainRock"] = MakeMat("Mat_MountainRock", new Color(0.42f, 0.40f, 0.38f), 0.10f, 0f);
            mats["GlassShard"] = MakeMat("Mat_GlassShard", new Color(0.76f, 0.92f, 1f, 0.80f), 0.96f, 0.25f, null, Vector2.one, new Color(0.25f, 0.42f, 0.55f), true);
            mats["CeilingTile"] = MakeMat("Mat_CeilingTile", new Color(0.90f, 0.89f, 0.85f), 0.08f, 0f);
            mats["WireBlack"] = MakeMat("Mat_WireBlack", new Color(0.10f, 0.10f, 0.12f), 0.35f, 0.3f);
            mats["SideOpMagenta"] = MakeMat("Mat_SideOpMagenta", new Color(0.95f, 0.25f, 0.85f), 0.4f, 0f, null, Vector2.one, new Color(0.90f, 0.20f, 0.80f) * 1.4f);
            mats["PantsDark"] = MakeMat("Mat_PantsDark", new Color(0.20f, 0.25f, 0.34f), 0.14f, 0f, $"{TexturesRoot}/Tex_DenimPants.png", new Vector2(1.5f, 1.5f));
            // Authentic Philippine School Uniform & DepEd Teacher Uniform Materials
            mats["StudentUniformWhite"] = MakeMat("Mat_StudentUniformWhite", new Color(0.97f, 0.98f, 1.00f), 0.16f, 0f, $"{TexturesRoot}/Tex_ShirtFabric.png", new Vector2(1.5f, 1.5f));
            mats["StudentUniformNavy"] = MakeMat("Mat_StudentUniformNavy", new Color(0.10f, 0.19f, 0.42f), 0.16f, 0f, $"{TexturesRoot}/Tex_DenimPants.png", new Vector2(1.5f, 1.5f));
            mats["TeacherUniformBlouse"] = MakeMat("Mat_TeacherUniformBlouse", new Color(0.24f, 0.49f, 0.76f), 0.16f, 0f, $"{TexturesRoot}/Tex_ShirtFabric.png", new Vector2(1.5f, 1.5f));
            mats["TeacherUniformSlacks"] = MakeMat("Mat_TeacherUniformSlacks", new Color(0.13f, 0.16f, 0.23f), 0.18f, 0f, $"{TexturesRoot}/Tex_DenimPants.png", new Vector2(1.5f, 1.5f));
            mats["TeacherUniformTrim"] = MakeMat("Mat_TeacherUniformTrim", new Color(0.08f, 0.15f, 0.32f), 0.22f, 0.05f);
            mats["SchoolIDBlue"] = MakeMat("Mat_SchoolIDBlue", new Color(0.12f, 0.36f, 0.84f), 0.25f, 0f);
            mats["TeacherIDCrimson"] = MakeMat("Mat_TeacherIDCrimson", new Color(0.76f, 0.16f, 0.22f), 0.25f, 0f);
            mats["Rubble"] = MakeMat("Mat_Rubble", new Color(0.52f, 0.50f, 0.48f), 0.08f, 0f);
            mats["Sofa"] = MakeMat("Mat_Sofa", new Color(0.28f, 0.42f, 0.56f), 0.12f, 0f);
            mats["Crosswalk"] = MakeMat("Mat_Crosswalk", new Color(0.94f, 0.94f, 0.92f), 0.15f, 0f);
            string phFlagTexPath = GeneratePhilippineFlagTexture();
            mats["PhilippineFlag"] = MakeMat("Mat_PhilippineFlag", Color.white, 0.18f, 0f, phFlagTexPath, Vector2.one);
            mats["ParticleSoft"] = MakeParticleMat("Mat_ParticleSoft");
        }

        /// <summary>
        /// Procedurally generates an authentic, proportional 512x256 Philippine National Flag texture
        /// (Royal Blue top, Scarlet Red bottom, White equilateral hoist triangle, Golden 8-rayed Sun
        /// with primary & flanking rays, and 3 Golden 5-pointed Stars for Luzon, Visayas, and Mindanao).
        /// </summary>
        private static string GeneratePhilippineFlagTexture()
        {
            string texPath = $"{TexturesRoot}/Tex_PhilippineFlag.png";
            const int w = 512;
            const int h = 256;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);

            Color royalBlue = new Color(0.00f, 0.22f, 0.66f, 1f);
            Color scarletRed = new Color(0.81f, 0.07f, 0.15f, 1f);
            Color pureWhite = new Color(0.98f, 0.98f, 0.99f, 1f);
            Color goldenSun = new Color(0.99f, 0.82f, 0.09f, 1f);

            float triTipX = h * 0.866025f; // Equilateral triangle width = ~221.7px
            Vector2 sunCenter = new Vector2(triTipX * 0.34f, h * 0.5f);
            Vector2[] starCenters =
            {
                new Vector2(28f, h - 32f),      // Luzon (top-left)
                new Vector2(28f, 32f),          // Visayas (bottom-left)
                new Vector2(triTipX - 38f, h * 0.5f) // Mindanao (right apex)
            };

            for (int y = 0; y < h; y++)
            {
                float v = y / (float)(h - 1);
                for (int x = 0; x < w; x++)
                {
                    float u = x / (float)(w - 1);
                    Color c = (v >= 0.5f) ? royalBlue : scarletRed;

                    // White equilateral triangle on hoist (left) side
                    float maxHalfY = (h * 0.5f) * (1f - (x / triTipX));
                    if (x <= triTipX && Mathf.Abs(y - h * 0.5f) <= maxHalfY)
                    {
                        c = pureWhite;

                        // Golden 8-rayed Philippine Sun (center disc + 8 triple-ray clusters)
                        float dx = x - sunCenter.x;
                        float dy = y - sunCenter.y;
                        float dist = Mathf.Sqrt(dx * dx + dy * dy);
                        if (dist <= 23.5f)
                        {
                            c = goldenSun;
                        }
                        else if (dist <= 51f)
                        {
                            float ang = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;
                            if (ang < 0f) ang += 360f;
                            float sector = ang % 45f;
                            float dAng = Mathf.Min(sector, 45f - sector);
                            // Main central ray (tapers cleanly to a point at 51px)
                            float mainWidth = Mathf.Lerp(4.2f, 0.4f, Mathf.Clamp01((dist - 23f) / 28f));
                            // Flanking minor rays at +/- 8.5 degrees (extend to 43px)
                            float sideAng = Mathf.Abs(dAng - 8.5f);
                            float sideWidth = Mathf.Lerp(2.3f, 0.3f, Mathf.Clamp01((dist - 23f) / 20f));
                            if (dAng <= mainWidth || (dist <= 43f && sideAng <= sideWidth))
                            {
                                c = goldenSun;
                            }
                        }

                        // 3 Golden 5-pointed Stars
                        for (int s = 0; s < starCenters.Length; s++)
                        {
                            if (IsInsideFivePointStar(x - starCenters[s].x, y - starCenters[s].y, 15.5f, 6.2f))
                            {
                                c = goldenSun;
                                break;
                            }
                        }
                    }

                    // Subtle woven fabric drape shading
                    float shade = 0.94f + 0.06f * Mathf.Sin(u * 15f + v * 2.5f);
                    c = new Color(c.r * shade, c.g * shade, c.b * shade, 1f);
                    tex.SetPixel(x, y, c);
                }
            }

            tex.Apply();
            File.WriteAllBytes(texPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(texPath, ImportAssetOptions.ForceUpdate);
            TextureImporter ti = AssetImporter.GetAtPath(texPath) as TextureImporter;
            if (ti != null)
            {
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.filterMode = FilterMode.Bilinear;
                ti.SaveAndReimport();
            }
            return texPath;
        }

        private static bool IsInsideFivePointStar(float dx, float dy, float outerR, float innerR)
        {
            float r = Mathf.Sqrt(dx * dx + dy * dy);
            if (r > outerR) return false;
            if (r < innerR * 0.85f) return true;
            float ang = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg - 90f;
            ang = ((ang % 360f) + 360f) % 360f;
            float sector = ang % 72f;
            float t = Mathf.Abs(sector - 36f) / 36f; // 1 at outer tip, 0 at inner valley
            float edgeR = Mathf.Lerp(innerR, outerR, t);
            return r <= edgeR;
        }

        private static Material MakeParticleMat(string name)
        {
            string path = $"{MaterialsRoot}/{name}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (sh == null) sh = Shader.Find("Particles/Standard Unlit");
            if (mat == null)
            {
                mat = new Material(sh);
                AssetDatabase.CreateAsset(mat, path);
            }
            else mat.shader = sh;

            mat.color = Color.white;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            mat.renderQueue = 3000;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material MakeMat(string name, Color color, float smoothness, float metallic,
            string texturePath = null, Vector2? tiling = null, Color? emission = null, bool transparent = false)
        {
            string path = $"{MaterialsRoot}/{name}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            Shader shader = urpLit != null ? urpLit : Shader.Find("Standard");
            bool isUrp = urpLit != null;

            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else mat.shader = shader;

            mat.color = color;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);

            if (transparent && isUrp)
            {
                mat.SetFloat("_Surface", 1f); // Transparent
                mat.SetFloat("_Blend", 0f);
                mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                mat.SetInt("_ZWrite", 0);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.renderQueue = 3000;
            }
            else if (isUrp)
            {
                mat.SetFloat("_Surface", 0f);
                mat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.renderQueue = -1;
            }

            if (!string.IsNullOrEmpty(texturePath))
            {
                Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
                if (tex != null)
                {
                    Vector2 tile = tiling ?? Vector2.one;
                    mat.mainTexture = tex;
                    mat.mainTextureScale = tile;
                    if (isUrp && mat.HasProperty("_BaseMap"))
                    {
                        mat.SetTexture("_BaseMap", tex);
                        mat.SetTextureScale("_BaseMap", tile);
                    }
                }
            }

            if (emission.HasValue)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission.Value);
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            else mat.DisableKeyword("_EMISSION");

            EditorUtility.SetDirty(mat);
            return mat;
        }

        // =========================================================================
        // 3. SHARED 3D ENVIRONMENT BUILDER (ENHANCED VISUALS + VEHICLES + PARTICLES)
        // =========================================================================

        private static void ConfigureEnvironmentLighting()
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.64f, 0.80f, 0.98f);
            RenderSettings.ambientEquatorColor = new Color(0.60f, 0.64f, 0.66f);
            RenderSettings.ambientGroundColor = new Color(0.30f, 0.32f, 0.28f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.78f, 0.88f, 0.96f);
            RenderSettings.fogStartDistance = 75f;
            RenderSettings.fogEndDistance = 185f;

            GameObject sunObj = new GameObject("Directional_SunLight");
            Light sun = sunObj.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1.0f, 0.95f, 0.85f);
            sun.intensity = 1.45f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.80f;
            sunObj.transform.rotation = Quaternion.Euler(42f, -36f, 0f);

            AddGlobalPostProcessVolume();
        }

        private static GameObject BuildWorldBase(bool includeGameplayObjects)
        {
            GameObject env = new GameObject("Environment");

            // 1. Wide 280m x 280m Barangay Terrain + Stylized Drifting Sky Clouds
            CreateBox("Ground_Grass", env.transform, new Vector3(-6f, -0.25f, -12f), new Vector3(290f, 0.5f, 290f), mats["Grass"]);
            BuildSkyClouds(env.transform);

            // 2. Expanded Barangay Road Grid (Main Ave, Cross St, North Civic Ave, South Relief Ave, West Market St)
            GameObject roads = new GameObject("Roads_And_Sidewalks");
            roads.transform.SetParent(env.transform);

            GameObject mainRoad = CreateBox("Road_MainAvenue", roads.transform, new Vector3(-4f, 0.02f, -14f), new Vector3(10f, 0.04f, 230f), mats["Road"]);
            mainRoad.transform.rotation = Quaternion.Euler(0f, 90f, 0f);

            CreateBox("Road_CrossStreet", roads.transform, new Vector3(24f, 0.025f, -6f), new Vector3(10f, 0.04f, 185f), mats["RoadShort"]);

            GameObject northAve = CreateBox("Road_NorthCivicAve", roads.transform, new Vector3(4f, 0.022f, 34f), new Vector3(9.5f, 0.04f, 185f), mats["Road"]);
            northAve.transform.rotation = Quaternion.Euler(0f, 90f, 0f);

            GameObject southAve = CreateBox("Road_SouthReliefAve", roads.transform, new Vector3(0f, 0.022f, -56f), new Vector3(9.5f, 0.04f, 180f), mats["Road"]);
            southAve.transform.rotation = Quaternion.Euler(0f, 90f, 0f);

            CreateBox("Road_WestMarketSt", roads.transform, new Vector3(-54f, 0.024f, -14f), new Vector3(9.5f, 0.04f, 145f), mats["RoadShort"]);

            // Core & Expanded Sidewalks
            CreateBox("Sidewalk_NorthWest", roads.transform, new Vector3(-42f, 0.07f, -8.2f), new Vector3(120f, 0.14f, 2.6f), mats["Sidewalk"]);
            CreateBox("Sidewalk_NorthEast", roads.transform, new Vector3(60f, 0.07f, -8.2f), new Vector3(62f, 0.14f, 2.6f), mats["Sidewalk"]);
            CreateBox("Sidewalk_SouthWest", roads.transform, new Vector3(-42f, 0.07f, -19.8f), new Vector3(120f, 0.14f, 2.6f), mats["Sidewalk"]);
            CreateBox("Sidewalk_SouthEast", roads.transform, new Vector3(60f, 0.07f, -19.8f), new Vector3(62f, 0.14f, 2.6f), mats["Sidewalk"]);
            CreateBox("Sidewalk_NorthCivicN", roads.transform, new Vector3(4f, 0.07f, 39.8f), new Vector3(175f, 0.14f, 2.6f), mats["Sidewalk"]);
            CreateBox("Sidewalk_SouthReliefS", roads.transform, new Vector3(0f, 0.07f, -61.8f), new Vector3(170f, 0.14f, 2.6f), mats["Sidewalk"]);

            for (int i = -2; i <= 2; i++)
            {
                CreateBox($"Crosswalk_School_{i}", roads.transform, new Vector3(-11f, 0.05f, -14f + i * 1.6f), new Vector3(3.2f, 0.02f, 0.8f), mats["Crosswalk"], false);
                CreateBox($"Crosswalk_East_{i}", roads.transform, new Vector3(24f + i * 1.6f, 0.05f, -20.5f), new Vector3(0.8f, 0.02f, 3.0f), mats["Crosswalk"], false);
                CreateBox($"Crosswalk_West_{i}", roads.transform, new Vector3(17.5f, 0.05f, -14f + i * 1.6f), new Vector3(3.0f, 0.02f, 0.8f), mats["Crosswalk"], false);
            }

            // Cracked Road Fissures near Damaged Building zone
            BuildRoadCrackFissures(roads.transform, new Vector3(11.5f, 0.055f, -17.5f));
            BuildRoadCrackFissures(roads.transform, new Vector3(24.5f, 0.055f, -9.8f));

            // Glowing Floor Evacuation Chevrons along the safe route!
            BuildFloorEvacuationArrows(roads.transform);

            // 3. Detailed Neighbor Residential Houses (chimneys, window trims, fences, flowerbeds!)
            GameObject houses = new GameObject("Residential_Houses");
            houses.transform.SetParent(env.transform);

            GameObject housePrefab = BuildExteriorHouse("House_West1", houses.transform, new Vector3(-22f, 0f, 2f), 0f, mats["WallBlue"]);
            SavePrefab(housePrefab, $"{PrefabsRoot}/ResidentialHouse.prefab");
            BuildExteriorHouse("House_West2", houses.transform, new Vector3(-42f, 0f, 2f), 0f, mats["WallTerracotta"]);
            BuildExteriorHouse("House_East1", houses.transform, new Vector3(42f, 0f, 4f), 0f, mats["WallSage"]);
            BuildExteriorHouse("House_SouthWest", houses.transform, new Vector3(-42f, 0f, -34f), 180f, mats["WallCream"]);
            // Expanded North & South Subdivision Houses!
            BuildExteriorHouse("House_NorthSub1", houses.transform, new Vector3(-24f, 0f, 48f), 0f, mats["WallTerracotta"]);
            BuildExteriorHouse("House_NorthSub2", houses.transform, new Vector3(-42f, 0f, 48f), 0f, mats["WallBlue"]);
            BuildExteriorHouse("House_NorthSub3", houses.transform, new Vector3(68f, 0f, 48f), 0f, mats["WallSage"]);
            BuildExteriorHouse("House_SouthSub1", houses.transform, new Vector3(-68f, 0f, -72f), 180f, mats["WallBlue"]);
            BuildExteriorHouse("House_SouthSub2", houses.transform, new Vector3(66f, 0f, -72f), 180f, mats["WallTerracotta"]);

            // 4. Expanded Barangay Landmarks (School, Playground, Store, Clinic, Fountain, Barangay Hall, Fire Station, Market, Basketball Court, Chapel, Damaged Apt)
            BuildSchoolBuilding(env.transform, new Vector3(-18f, 0f, -34f));
            BuildSchoolPlayground(env.transform, new Vector3(-34f, 0f, -23.5f));
            BuildCornerStore(env.transform, new Vector3(-1.5f, 0f, -30.5f));
            BuildBarangayClinic(env.transform, new Vector3(58f, 0f, 3.5f));
            BuildTownFountainPlaza(env.transform, new Vector3(13f, 0f, 15f));
            BuildBarangayHall(env.transform, new Vector3(4f, 0f, 52f));
            BuildFireStation(env.transform, new Vector3(46f, 0f, 52f));
            BuildPublicMarket(env.transform, new Vector3(-76f, 0f, -32f), includeGameplayObjects);
            BuildBasketballCourt(env.transform, new Vector3(-76f, 0f, 8f));
            BuildCommunityChapel(env.transform, new Vector3(-32f, 0f, -74f));
            BuildDamagedApartmentBlock(env.transform, new Vector3(4f, 0f, -74f), includeGameplayObjects);

            // 4B. Iconic Philippine Barangay Community Signature Details:
            // Welcome Archway, Fiesta Banderitas, TODA Tricycle Terminal, Jeepneys, Tanod Outpost & DRRM Bulletin Board!
            BuildBarangayWelcomeArch(env.transform, new Vector3(24f, 0f, -14f));
            BuildFiestaBanderitas(env.transform, new Vector3(13f, 5.4f, 15f), 14f, 4);
            BuildFiestaBanderitas(env.transform, new Vector3(4f, 5.8f, 39f), 20f, 3);
            BuildTODATricycleTerminal(env.transform, new Vector3(26f, 0f, 15f));
            BuildBarangayTanodOutpost(env.transform, new Vector3(16.5f, 0f, 42.5f));
            BuildPhilippineJeepney("Jeepney_Terminal_1", env.transform, new Vector3(-56f, 0f, -24f), 90f, mats["FirstAidRed"], mats["SupplyGold"], false);
            if (includeGameplayObjects)
            {
                BuildPhilippineJeepney("Jeepney_MainAve_Live", env.transform, new Vector3(18f, 0f, -11.6f), 90f, mats["ShirtBlue"], mats["SupplyGold"], true);
            }

            // 5. Damaged Structure + Falling Debris + Dust Particle Plume
            BuildDamagedStructure(env.transform, new Vector3(11f, 0f, -30f), includeGameplayObjects);

            // 6. Trees, Streetlights, Bus Stop Shelter, Benches & Fire Hydrants
            GameObject foliage = new GameObject("Trees_Streetlights_And_Props");
            foliage.transform.SetParent(env.transform);

            Vector3[] treePositions =
            {
                new Vector3(-11f, 0f, -4f), new Vector3(-32f, 0f, -4f), new Vector3(12f, 0f, -4f),
                new Vector3(34f, 0f, -4f), new Vector3(53f, 0f, -4f), new Vector3(-34f, 0f, -24f),
                new Vector3(-4f, 0f, -24f), new Vector3(32f, 0f, -44f), new Vector3(56f, 0f, -24f),
                new Vector3(58f, 0f, -42f), new Vector3(-28f, 0f, -45f), new Vector3(10f, 0f, 12f),
                new Vector3(-14f, 0f, 14f), new Vector3(38f, 0f, 16f)
            };
            for (int i = 0; i < treePositions.Length; i++)
            {
                GameObject t = BuildTree($"Tree_{i + 1}", foliage.transform, treePositions[i], 0.9f + (i % 3) * 0.18f);
                if (i == 0) SavePrefab(t, $"{PrefabsRoot}/Tree.prefab");
            }

            Vector3[] lampPositions =
            {
                new Vector3(-26f, 0f, -8.5f), new Vector3(-8f, 0f, -8.5f), new Vector3(10f, 0f, -8.5f),
                new Vector3(35f, 0f, -8.5f), new Vector3(-18f, 0f, -19.5f), new Vector3(4f, 0f, -19.5f),
                new Vector3(34f, 0f, -19.5f), new Vector3(18.5f, 0f, -32f)
            };
            for (int i = 0; i < lampPositions.Length; i++)
            {
                float rotY = lampPositions[i].z > -14f ? 180f : 0f;
                GameObject lamp = BuildStreetlight($"Streetlight_{i + 1}", foliage.transform, lampPositions[i], rotY);
                if (i == 0) SavePrefab(lamp, $"{PrefabsRoot}/Streetlight.prefab");
            }

            // Bus Stop Shelter + Park Benches + Fire Hydrants
            BuildBusStopShelter(foliage.transform, new Vector3(-5.5f, 0.14f, -8.2f));
            BuildParkBench(foliage.transform, new Vector3(34.5f, 0.14f, -23.5f), 45f);
            BuildParkBench(foliage.transform, new Vector3(54.5f, 0.14f, -32.5f), -90f);
            BuildFireHydrant(foliage.transform, new Vector3(14.5f, 0.14f, -7.8f));
            BuildFireHydrant(foliage.transform, new Vector3(-15.0f, 0.14f, -19.5f));

            // 7. Parked Civilian Cars (in driveways/curbs) + Moving Traffic Cars + DRRM Ambulance, Fire Truck & Helicopter!
            GameObject cars = new GameObject("Vehicles");
            cars.transform.SetParent(env.transform);
            GameObject car1 = BuildCar("Car_Driveway_Red", cars.transform, new Vector3(-29.5f, 0f, -3.5f), 180f, mats["CarRed"]);
            SavePrefab(car1, $"{PrefabsRoot}/Car.prefab");
            BuildCar("Car_Driveway_Navy", cars.transform, new Vector3(-13.5f, 0f, 4.5f), 180f, mats["CarNavy"]);
            BuildCar("Car_Taxi_Yellow", cars.transform, new Vector3(21.5f, 0f, 3.5f), 0f, mats["CarTaxi"]);
            BuildCar("Car_Clinic_Silver", cars.transform, new Vector3(49.5f, 0f, -3.0f), 180f, mats["CarSilver"]);

            // 3 Live Moving Traffic Cars across Main & North Avenues (safely brake during earthquakes!)
            if (includeGameplayObjects)
            {
                BuildTrafficCar("Traffic_Car_Eastbound", cars.transform, new Vector3(-42f, 0f, -11.6f), 1, mats["CarRed"]);
                BuildTrafficCar("Traffic_Car_Westbound", cars.transform, new Vector3(46f, 0f, -16.4f), -1, mats["CarSilver"]);
                BuildTrafficCar("Traffic_Car_NorthAve", cars.transform, new Vector3(-35f, 0f, 32.0f), 1, mats["CarTaxi"]);
            }

            // Emergency Response Vehicles + Circling DRRM Rescue Helicopter!
            BuildAmbulance("DRRM_Rescue_Ambulance", cars.transform, new Vector3(31.5f, 0f, -34.5f), 12f);
            BuildFireTruck("DRRM_Fire_Truck", cars.transform, new Vector3(57.5f, 0f, -34.0f), -18f);
            BuildRescueHelicopter("DRRM_Rescue_Helicopter", env.transform);

            // 8. Emergency Evacuation Center & Safe Open Space
            BuildEvacuationCenter(env.transform, new Vector3(44f, 0f, -34f), includeGameplayObjects);

            // 9. Evacuation Directional Signs
            GameObject signs = new GameObject("Evacuation_Signs");
            signs.transform.SetParent(env.transform);
            GameObject s1 = BuildEvacSign("EvacSign_1", signs.transform, new Vector3(3.5f, 0f, -8.8f), 0f);
            SavePrefab(s1, $"{PrefabsRoot}/EvacuationSign.prefab");
            BuildEvacSign("EvacSign_2", signs.transform, new Vector3(16.5f, 0f, -8.8f), 40f);
            BuildEvacSign("EvacSign_3", signs.transform, new Vector3(29.8f, 0f, -19.2f), 35f);
            BuildEvacSign("EvacSign_4", signs.transform, new Vector3(36.5f, 0f, -24.5f), 45f);
            BuildEvacSign("EvacSign_5", signs.transform, new Vector3(-4.5f, 0f, -19.2f), 0f);

            // 10. Emergency Siren Tower, Broken Roads, Fallen Poles with Hanging Live Wires, Coastal Tsunami Seafront & Mountain Landslide Ridge!
            BuildEmergencySirenTower(env.transform, new Vector3(17.8f, 0f, -5.2f));
            BuildCoastalSeafrontDistrict(env.transform, includeGameplayObjects);
            BuildMountainLandslideDistrict(env.transform, includeGameplayObjects);
            BuildBrokenRoadsAndFallenPoles(env.transform, includeGameplayObjects);
            if (includeGameplayObjects)
            {
                BuildLeaningPoleHazard(env.transform, new Vector3(29.5f, 0f, -7.2f));
            }

            return env;
        }

        private static void BuildSkyClouds(Transform parent)
        {
            GameObject clouds = new GameObject("Sky_Clouds");
            clouds.transform.SetParent(parent);
            Vector3[] positions =
            {
                new Vector3(-55f, 34f, -35f), new Vector3(-10f, 38f, 18f), new Vector3(38f, 35f, -52f),
                new Vector3(65f, 40f, 8f), new Vector3(-35f, 36f, 32f), new Vector3(12f, 42f, -20f)
            };
            for (int i = 0; i < positions.Length; i++)
            {
                GameObject c = new GameObject($"Cloud_{i + 1}");
                c.transform.SetParent(clouds.transform);
                c.transform.position = positions[i];
                CreateSphere("Puff1", c.transform, Vector3.zero, new Vector3(10f, 3.6f, 6.5f), mats["Cloud"], false);
                CreateSphere("Puff2", c.transform, new Vector3(-4.2f, -0.4f, 0.8f), new Vector3(6.8f, 2.8f, 5.2f), mats["Cloud"], false);
                CreateSphere("Puff3", c.transform, new Vector3(4.5f, -0.3f, -0.6f), new Vector3(7.4f, 3.0f, 5.5f), mats["Cloud"], false);
                CloudDrift drift = c.AddComponent<CloudDrift>();
                drift.speed = 0.65f + (i % 3) * 0.25f;
            }
        }

        private static void BuildRoadCrackFissures(Transform parent, Vector3 pos)
        {
            GameObject fissure = new GameObject("Road_Crack_Fissure");
            fissure.transform.SetParent(parent);
            fissure.transform.position = pos;
            fissure.AddComponent<EarthquakeDamageReveal>();
            CreateBox("Crack_Seg1", fissure.transform, new Vector3(-1.4f, 0f, 0.2f), new Vector3(2.8f, 0.03f, 0.22f), mats["Tire"], false).transform.localRotation = Quaternion.Euler(0f, 18f, 0f);
            CreateBox("Crack_Seg2", fissure.transform, new Vector3(0.8f, 0f, -0.4f), new Vector3(2.6f, 0.03f, 0.26f), mats["Tire"], false).transform.localRotation = Quaternion.Euler(0f, -26f, 0f);
            CreateBox("Crack_Seg3", fissure.transform, new Vector3(2.5f, 0f, 0.4f), new Vector3(2.2f, 0.03f, 0.18f), mats["Tire"], false).transform.localRotation = Quaternion.Euler(0f, 22f, 0f);
            CreateBox("Crack_Branch", fissure.transform, new Vector3(0.2f, 0f, 1.1f), new Vector3(1.8f, 0.03f, 0.15f), mats["Tire"], false).transform.localRotation = Quaternion.Euler(0f, 64f, 0f);
        }

        private static void BuildFloorEvacuationArrows(Transform parent)
        {
            GameObject arrows = new GameObject("Floor_Evac_Arrows");
            arrows.transform.SetParent(parent);

            (Vector3 pos, float rotY)[] path =
            {
                (new Vector3(0.0f, 0.16f, -8.2f), 90f),
                (new Vector3(7.0f, 0.16f, -8.2f), 90f),
                (new Vector3(14.5f, 0.16f, -8.2f), 115f),
                (new Vector3(17.5f, 0.10f, -14.0f), 180f),
                (new Vector3(24.0f, 0.10f, -20.5f), 90f),
                (new Vector3(31.5f, 0.16f, -20.5f), 135f),
                (new Vector3(37.5f, 0.16f, -26.5f), 135f)
            };

            for (int i = 0; i < path.Length; i++)
            {
                GameObject q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                q.name = $"EvacArrow_{i + 1}";
                q.transform.SetParent(arrows.transform, false);
                q.transform.position = path[i].pos;
                q.transform.rotation = Quaternion.Euler(90f, path[i].rotY, 0f);
                q.transform.localScale = new Vector3(1.85f, 1.85f, 1f);
                q.GetComponent<Renderer>().sharedMaterial = mats["FloorArrow"];
                Object.DestroyImmediate(q.GetComponent<Collider>());
            }
        }

        private static void BuildBusStopShelter(Transform parent, Vector3 pos)
        {
            GameObject bs = new GameObject("BusStop_Shelter");
            bs.transform.SetParent(parent);
            bs.transform.position = pos;
            CreateBox("Roof", bs.transform, new Vector3(0f, 2.55f, 0f), new Vector3(4.2f, 0.16f, 1.6f), mats["SchoolTrim"]);
            CreateBox("BackGlass", bs.transform, new Vector3(0f, 1.3f, 0.72f), new Vector3(4.0f, 2.3f, 0.08f), mats["Glass"]);
            CreateBox("PostL", bs.transform, new Vector3(-1.95f, 1.28f, -0.65f), new Vector3(0.14f, 2.55f, 0.14f), mats["Metal"]);
            CreateBox("PostR", bs.transform, new Vector3(1.95f, 1.28f, -0.65f), new Vector3(0.14f, 2.55f, 0.14f), mats["Metal"]);
            CreateBox("Bench", bs.transform, new Vector3(0f, 0.48f, 0.35f), new Vector3(3.2f, 0.12f, 0.52f), mats["OakWood"]);
            CreateWorldLabel(bs.transform, "COMMUNITY BUS STOP", new Vector3(0f, 2.85f, -0.75f), Vector3.zero, Color.white, 20);
        }

        private static void BuildParkBench(Transform parent, Vector3 pos, float rotY)
        {
            GameObject b = new GameObject("Park_Bench");
            b.transform.SetParent(parent, false);
            b.transform.localPosition = pos;
            b.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);
            CreateBox("Seat", b.transform, new Vector3(0f, 0.45f, 0f), new Vector3(1.9f, 0.10f, 0.55f), mats["OakWood"]);
            CreateBox("Back", b.transform, new Vector3(0f, 0.85f, -0.24f), new Vector3(1.9f, 0.45f, 0.08f), mats["OakWood"]);
            CreateBox("LegL", b.transform, new Vector3(-0.78f, 0.24f, 0f), new Vector3(0.10f, 0.48f, 0.48f), mats["Metal"]);
            CreateBox("LegR", b.transform, new Vector3(0.78f, 0.24f, 0f), new Vector3(0.10f, 0.48f, 0.48f), mats["Metal"]);
        }

        private static void BuildFireHydrant(Transform parent, Vector3 pos)
        {
            GameObject fh = new GameObject("Fire_Hydrant");
            fh.transform.SetParent(parent);
            fh.transform.position = pos;
            CreateCylinder("Body", fh.transform, new Vector3(0f, 0.40f, 0f), new Vector3(0.28f, 0.40f, 0.28f), mats["FirstAidRed"]);
            CreateSphere("Cap", fh.transform, new Vector3(0f, 0.82f, 0f), new Vector3(0.32f, 0.20f, 0.32f), mats["FirstAidRed"], false);
            CreateBox("Nozzles", fh.transform, new Vector3(0f, 0.56f, 0f), new Vector3(0.46f, 0.12f, 0.14f), mats["SilverMetal"], false);
        }

        private static void BuildAmbulance(string name, Transform parent, Vector3 pos, float rotY)
        {
            GameObject amb = new GameObject(name);
            amb.transform.SetParent(parent);
            amb.transform.position = pos;
            amb.transform.rotation = Quaternion.Euler(0f, rotY, 0f);

            // Sculpted Medical Box, Sloped Cab, Hood, Bumpers & Chrome Grille
            CreateBox("BoxBody", amb.transform, new Vector3(0f, 1.48f, -0.75f), new Vector3(2.28f, 1.98f, 3.65f), mats["White"]);
            CreateBox("RoofACUnit", amb.transform, new Vector3(0f, 2.55f, -0.95f), new Vector3(1.15f, 0.22f, 1.45f), mats["SilverMetal"], false);
            CreateBox("RedStripe", amb.transform, new Vector3(0f, 1.12f, -0.75f), new Vector3(2.32f, 0.30f, 3.69f), mats["FirstAidRed"], false);
            CreateBox("YellowReflectBand", amb.transform, new Vector3(0f, 0.92f, -0.75f), new Vector3(2.33f, 0.12f, 3.70f), mats["ReflectiveStrip"], false);
            CreateBox("Cab", amb.transform, new Vector3(0f, 1.28f, 1.72f), new Vector3(2.14f, 1.56f, 1.55f), mats["White"]);
            CreateBox("CabHood", amb.transform, new Vector3(0f, 0.96f, 2.52f), new Vector3(2.04f, 0.72f, 0.72f), mats["White"], false);
            CreateBox("FrontBumper", amb.transform, new Vector3(0f, 0.48f, 2.92f), new Vector3(2.18f, 0.26f, 0.20f), mats["SilverMetal"], false);
            CreateBox("RearBumper", amb.transform, new Vector3(0f, 0.48f, -2.62f), new Vector3(2.30f, 0.24f, 0.18f), mats["SilverMetal"], false);
            CreateBox("FrontGrille", amb.transform, new Vector3(0f, 0.86f, 2.89f), new Vector3(1.18f, 0.34f, 0.08f), mats["ShoeDark"], false);
            CreateBox("Headlight_L", amb.transform, new Vector3(-0.76f, 0.88f, 2.89f), new Vector3(0.38f, 0.24f, 0.08f), mats["LampGlow"], false);
            CreateBox("Headlight_R", amb.transform, new Vector3(0.76f, 0.88f, 2.89f), new Vector3(0.38f, 0.24f, 0.08f), mats["LampGlow"], false);
            CreateBox("Taillight_L", amb.transform, new Vector3(-0.88f, 0.88f, -2.60f), new Vector3(0.28f, 0.34f, 0.06f), mats["EmergencyRed"], false);
            CreateBox("Taillight_R", amb.transform, new Vector3(0.88f, 0.88f, -2.60f), new Vector3(0.28f, 0.34f, 0.06f), mats["EmergencyRed"], false);

            // Panoramic Windshield, Side Cab Windows, Rear Windows & Side Mirrors
            GameObject ws = CreateBox("Windshield", amb.transform, new Vector3(0f, 1.62f, 2.48f), new Vector3(1.90f, 0.70f, 0.08f), mats["Glass"], false);
            ws.transform.localRotation = Quaternion.Euler(-16f, 0f, 0f);
            CreateBox("CabWin_L", amb.transform, new Vector3(-1.08f, 1.56f, 1.75f), new Vector3(0.06f, 0.56f, 0.96f), mats["Glass"], false);
            CreateBox("CabWin_R", amb.transform, new Vector3(1.08f, 1.56f, 1.75f), new Vector3(0.06f, 0.56f, 0.96f), mats["Glass"], false);
            CreateBox("RearWin_L", amb.transform, new Vector3(-0.52f, 1.82f, -2.59f), new Vector3(0.74f, 0.58f, 0.06f), mats["Glass"], false);
            CreateBox("RearWin_R", amb.transform, new Vector3(0.52f, 1.82f, -2.59f), new Vector3(0.74f, 0.58f, 0.06f), mats["Glass"], false);
            CreateBox("Mirror_L", amb.transform, new Vector3(-1.24f, 1.48f, 2.25f), new Vector3(0.18f, 0.28f, 0.10f), mats["ShoeDark"], false);
            CreateBox("Mirror_R", amb.transform, new Vector3(1.24f, 1.48f, 2.25f), new Vector3(0.18f, 0.28f, 0.10f), mats["ShoeDark"], false);

            // Red Cross Medical Emblems (Sides + Roof)
            CreateBox("CrossV_L", amb.transform, new Vector3(-1.17f, 1.82f, -0.75f), new Vector3(0.04f, 0.70f, 0.22f), mats["FirstAidRed"], false);
            CreateBox("CrossH_L", amb.transform, new Vector3(-1.17f, 1.82f, -0.75f), new Vector3(0.04f, 0.22f, 0.70f), mats["FirstAidRed"], false);
            CreateBox("CrossV_R", amb.transform, new Vector3(1.17f, 1.82f, -0.75f), new Vector3(0.04f, 0.70f, 0.22f), mats["FirstAidRed"], false);
            CreateBox("CrossH_R", amb.transform, new Vector3(1.17f, 1.82f, -0.75f), new Vector3(0.04f, 0.22f, 0.70f), mats["FirstAidRed"], false);

            // Flashing Emergency Lightbar!
            CreateBox("LightbarMount", amb.transform, new Vector3(0f, 2.48f, 1.32f), new Vector3(1.55f, 0.08f, 0.36f), mats["ShoeDark"], false);
            GameObject redB = CreateBox("Beacon_Red", amb.transform, new Vector3(-0.48f, 2.60f, 1.32f), new Vector3(0.56f, 0.22f, 0.34f), mats["EmergencyRed"], false);
            GameObject blueB = CreateBox("Beacon_Blue", amb.transform, new Vector3(0.48f, 2.60f, 1.32f), new Vector3(0.56f, 0.22f, 0.34f), mats["EmergencyBlue"], false);
            GameObject lightObj = new GameObject("EmergencyLight");
            lightObj.transform.SetParent(amb.transform);
            lightObj.transform.localPosition = new Vector3(0f, 3.0f, 1.32f);
            Light eLight = lightObj.AddComponent<Light>();
            eLight.type = LightType.Point;
            eLight.intensity = 5.5f;
            eLight.range = 14f;

            EmergencyLightbar lb = amb.AddComponent<EmergencyLightbar>();
            lb.redBeaconRenderer = redB.GetComponent<Renderer>();
            lb.blueBeaconRenderer = blueB.GetComponent<Renderer>();
            lb.emergencyPointLight = eLight;

            Vector3[] wPos = { new Vector3(-1.14f, 0.42f, 1.78f), new Vector3(1.14f, 0.42f, 1.78f), new Vector3(-1.14f, 0.42f, -1.55f), new Vector3(1.14f, 0.42f, -1.55f) };
            for (int i = 0; i < 4; i++)
            {
                GameObject w = CreateCylinder($"Wheel_{i}", amb.transform, wPos[i], new Vector3(0.84f, 0.20f, 0.84f), mats["Tire"], false);
                w.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                CreateCylinder($"Rim_{i}", w.transform, Vector3.zero, new Vector3(0.56f, 1.08f, 0.56f), mats["SilverMetal"], false);
            }
        }

        private static void BuildFireTruck(string name, Transform parent, Vector3 pos, float rotY)
        {
            GameObject ft = new GameObject(name);
            ft.transform.SetParent(parent);
            ft.transform.position = pos;
            ft.transform.rotation = Quaternion.Euler(0f, rotY, 0f);

            // Heavy-Duty BFP Fire Truck Body, Side Equipment Shutters, Cab & Chrome Bumpers
            CreateBox("TruckBody", ft.transform, new Vector3(0f, 1.56f, -0.60f), new Vector3(2.48f, 2.16f, 5.25f), mats["FirstAidRed"]);
            CreateBox("Stripe", ft.transform, new Vector3(0f, 1.24f, -0.60f), new Vector3(2.52f, 0.26f, 5.29f), mats["White"], false);
            CreateBox("YellowHazardStripe", ft.transform, new Vector3(0f, 1.04f, -0.60f), new Vector3(2.53f, 0.12f, 5.30f), mats["ReflectiveStrip"], false);
            // Silver Roll-Up Equipment Shutters on both sides
            for (int s = 0; s < 3; s++)
            {
                float sz = -2.2f + s * 1.55f;
                CreateBox($"ShutterL_{s}", ft.transform, new Vector3(-1.26f, 1.48f, sz), new Vector3(0.06f, 1.15f, 1.22f), mats["SilverMetal"], false);
                CreateBox($"ShutterR_{s}", ft.transform, new Vector3(1.26f, 1.48f, sz), new Vector3(0.06f, 1.15f, 1.22f), mats["SilverMetal"], false);
            }

            CreateBox("Cab", ft.transform, new Vector3(0f, 1.62f, 2.52f), new Vector3(2.44f, 2.24f, 1.92f), mats["FirstAidRed"]);
            CreateBox("FrontBumper", ft.transform, new Vector3(0f, 0.52f, 3.56f), new Vector3(2.54f, 0.34f, 0.28f), mats["SilverMetal"], false);
            CreateBox("FrontGrille", ft.transform, new Vector3(0f, 1.06f, 3.50f), new Vector3(1.52f, 0.62f, 0.08f), mats["SilverMetal"], false);
            CreateBox("Headlight_L", ft.transform, new Vector3(-0.92f, 0.96f, 3.50f), new Vector3(0.38f, 0.24f, 0.08f), mats["LampGlow"], false);
            CreateBox("Headlight_R", ft.transform, new Vector3(0.92f, 0.96f, 3.50f), new Vector3(0.38f, 0.24f, 0.08f), mats["LampGlow"], false);
            CreateBox("Windshield", ft.transform, new Vector3(0f, 2.02f, 3.49f), new Vector3(2.18f, 0.84f, 0.08f), mats["Glass"], false);
            CreateBox("CabWin_L", ft.transform, new Vector3(-1.24f, 1.96f, 2.58f), new Vector3(0.06f, 0.72f, 1.18f), mats["Glass"], false);
            CreateBox("CabWin_R", ft.transform, new Vector3(1.24f, 1.96f, 2.58f), new Vector3(0.06f, 0.72f, 1.18f), mats["Glass"], false);
            CreateBox("Mirror_L", ft.transform, new Vector3(-1.40f, 1.92f, 3.30f), new Vector3(0.20f, 0.42f, 0.12f), mats["ShoeDark"], false);
            CreateBox("Mirror_R", ft.transform, new Vector3(1.40f, 1.92f, 3.30f), new Vector3(0.20f, 0.42f, 0.12f), mats["ShoeDark"], false);

            // Detailed Extendable Roof Rescue Ladder with 9 Rungs!
            CreateBox("LadderRailL", ft.transform, new Vector3(-0.38f, 2.86f, -0.55f), new Vector3(0.12f, 0.18f, 5.1f), mats["SilverMetal"], false);
            CreateBox("LadderRailR", ft.transform, new Vector3(0.38f, 2.86f, -0.55f), new Vector3(0.12f, 0.18f, 5.1f), mats["SilverMetal"], false);
            for (int r = 0; r < 9; r++)
            {
                CreateBox($"LadderRung_{r}", ft.transform, new Vector3(0f, 2.86f, -2.75f + r * 0.56f), new Vector3(0.72f, 0.08f, 0.08f), mats["SilverMetal"], false);
            }

            CreateBox("LightbarMount", ft.transform, new Vector3(0f, 2.78f, 2.80f), new Vector3(1.85f, 0.09f, 0.38f), mats["ShoeDark"], false);
            GameObject redB = CreateBox("Beacon_Red", ft.transform, new Vector3(-0.58f, 2.90f, 2.80f), new Vector3(0.66f, 0.24f, 0.36f), mats["EmergencyRed"], false);
            GameObject blueB = CreateBox("Beacon_Blue", ft.transform, new Vector3(0.58f, 2.90f, 2.80f), new Vector3(0.66f, 0.24f, 0.36f), mats["EmergencyBlue"], false);
            GameObject lightObj = new GameObject("FireTruckLight");
            lightObj.transform.SetParent(ft.transform);
            lightObj.transform.localPosition = new Vector3(0f, 3.3f, 2.80f);
            Light eLight = lightObj.AddComponent<Light>();
            eLight.type = LightType.Point;
            eLight.intensity = 5.0f;
            eLight.range = 14f;

            EmergencyLightbar lb = ft.AddComponent<EmergencyLightbar>();
            lb.redBeaconRenderer = redB.GetComponent<Renderer>();
            lb.blueBeaconRenderer = blueB.GetComponent<Renderer>();
            lb.emergencyPointLight = eLight;
            lb.flashFrequency = 4.6f;

            Vector3[] wPos = { new Vector3(-1.24f, 0.48f, 2.38f), new Vector3(1.24f, 0.48f, 2.38f), new Vector3(-1.24f, 0.48f, -1.75f), new Vector3(1.24f, 0.48f, -1.75f) };
            for (int i = 0; i < 4; i++)
            {
                GameObject w = CreateCylinder($"Wheel_{i}", ft.transform, wPos[i], new Vector3(0.96f, 0.24f, 0.96f), mats["Tire"], false);
                w.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                CreateCylinder($"Rim_{i}", w.transform, Vector3.zero, new Vector3(0.58f, 1.08f, 0.58f), mats["SilverMetal"], false);
            }
        }

        private static GameObject BuildExteriorHouse(string name, Transform parent, Vector3 pos, float rotY, Material wallMat)
        {
            GameObject house = new GameObject(name);
            house.transform.SetParent(parent);
            house.transform.position = pos;
            house.transform.rotation = Quaternion.Euler(0f, rotY, 0f);

            CreateBox("Foundation", house.transform, new Vector3(0f, 0.15f, 0f), new Vector3(11.6f, 0.3f, 9.6f), mats["Sidewalk"]);
            CreateBox("MainBody", house.transform, new Vector3(0f, 2.2f, 0f), new Vector3(11f, 3.8f, 9f), wallMat);
            CreateBox("BrickBase", house.transform, new Vector3(0f, 0.65f, 0f), new Vector3(11.1f, 0.8f, 9.1f), mats["Brick"]);

            GameObject roof = CreateMeshObject("Roof", house.transform, gableRoofMesh, mats["Roof"],
                new Vector3(0f, 4.1f, 0f), new Vector3(12.2f, 2.4f, 10.2f), Vector3.zero);
            roof.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);

            // Chimney
            CreateBox("Chimney", house.transform, new Vector3(3.4f, 5.5f, 2.0f), new Vector3(1.0f, 2.4f, 1.0f), mats["Brick"]);

            // Front Door, Porch, Columns & Garden Flowerbeds
            CreateBox("DoorFrame", house.transform, new Vector3(0f, 1.40f, -4.52f), new Vector3(1.65f, 2.48f, 0.14f), mats["White"], false);
            CreateBox("Door", house.transform, new Vector3(0f, 1.35f, -4.58f), new Vector3(1.4f, 2.3f, 0.12f), mats["OakWood"]);
            CreateBox("PorchRoof", house.transform, new Vector3(0f, 2.85f, -5.2f), new Vector3(3.4f, 0.18f, 1.6f), mats["Roof"]);
            CreateBox("PorchPillarL", house.transform, new Vector3(-1.45f, 1.50f, -5.75f), new Vector3(0.18f, 2.7f, 0.18f), mats["White"]);
            CreateBox("PorchPillarR", house.transform, new Vector3(1.45f, 1.50f, -5.75f), new Vector3(0.18f, 2.7f, 0.18f), mats["White"]);
            CreateBox("PorchStep", house.transform, new Vector3(0f, 0.15f, -5.2f), new Vector3(3.0f, 0.3f, 1.3f), mats["Sidewalk"]);

            // Windows with White Trims & Sills
            Vector3[] frontWin = { new Vector3(-3.3f, 2.3f, -4.55f), new Vector3(3.3f, 2.3f, -4.55f) };
            for (int i = 0; i < frontWin.Length; i++)
            {
                CreateBox($"WinFrame_{i}", house.transform, frontWin[i] + new Vector3(0f, 0f, 0.02f), new Vector3(2.22f, 1.58f, 0.10f), mats["White"], false);
                CreateBox($"WinGlass_{i}", house.transform, frontWin[i] + new Vector3(0f, 0f, -0.02f), new Vector3(1.98f, 1.34f, 0.10f), mats["Glass"], false);
                CreateBox($"WinSill_{i}", house.transform, frontWin[i] + new Vector3(0f, -0.78f, -0.08f), new Vector3(2.35f, 0.12f, 0.24f), mats["White"], false);
                CreateBox($"Flowerbed_{i}", house.transform, new Vector3(frontWin[i].x, 0.25f, -5.0f), new Vector3(2.2f, 0.45f, 0.65f), mats["Foliage2"], false);
                CreateSphere($"Flowers_{i}", house.transform, new Vector3(frontWin[i].x, 0.55f, -5.0f), new Vector3(0.6f, 0.35f, 0.4f), mats["FlowerPink"], false);
            }

            CreateBox("Win_SideL", house.transform, new Vector3(-5.55f, 2.3f, 0f), new Vector3(0.12f, 1.4f, 2.2f), mats["Glass"], false);
            CreateBox("Win_SideR", house.transform, new Vector3(5.55f, 2.3f, 0f), new Vector3(0.12f, 1.4f, 2.2f), mats["Glass"], false);

            // Low Front Yard Fence with Gate Posts, Porch Lantern, Mailbox & Rooftop TV Antenna!
            CreateBox("Fence_L", house.transform, new Vector3(-3.8f, 0.45f, -6.4f), new Vector3(3.8f, 0.72f, 0.14f), mats["White"]);
            CreateBox("Fence_R", house.transform, new Vector3(3.8f, 0.45f, -6.4f), new Vector3(3.8f, 0.72f, 0.14f), mats["White"]);
            CreateBox("GatePost_L", house.transform, new Vector3(-1.85f, 0.62f, -6.4f), new Vector3(0.32f, 1.08f, 0.32f), mats["Brick"], false);
            CreateBox("GatePost_R", house.transform, new Vector3(1.85f, 0.62f, -6.4f), new Vector3(0.32f, 1.08f, 0.32f), mats["Brick"], false);
            CreateSphere("GateLamp_L", house.transform, new Vector3(-1.85f, 1.24f, -6.4f), new Vector3(0.24f, 0.24f, 0.24f), mats["LampGlow"], false);
            CreateSphere("GateLamp_R", house.transform, new Vector3(1.85f, 1.24f, -6.4f), new Vector3(0.24f, 0.24f, 0.24f), mats["LampGlow"], false);
            CreateSphere("PorchLantern", house.transform, new Vector3(0f, 2.66f, -5.05f), new Vector3(0.24f, 0.24f, 0.24f), mats["LampGlow"], false);
            CreateBox("MailboxPost", house.transform, new Vector3(2.45f, 0.55f, -6.55f), new Vector3(0.10f, 1.05f, 0.10f), mats["DarkWood"], false);
            CreateBox("MailboxBox", house.transform, new Vector3(2.45f, 1.08f, -6.55f), new Vector3(0.26f, 0.24f, 0.40f), mats["CarRed"], false);
            CreateCylinder("RoofAntennaPole", house.transform, new Vector3(-2.6f, 6.4f, 1.2f), new Vector3(0.06f, 1.2f, 0.06f), mats["SilverMetal"], false);
            CreateBox("RoofAntennaBar", house.transform, new Vector3(-2.6f, 7.35f, 1.2f), new Vector3(1.4f, 0.05f, 0.05f), mats["SilverMetal"], false);

            return house;
        }

        private static void BuildSchoolBuilding(Transform parent, Vector3 pos)
        {
            GameObject school = new GameObject("School_Building");
            school.transform.SetParent(parent);
            school.transform.position = pos;

            CreateBox("School_Base", school.transform, new Vector3(0f, 0.2f, 0f), new Vector3(24f, 0.4f, 12f), mats["Sidewalk"]);
            CreateBox("School_Body", school.transform, new Vector3(0f, 3.9f, 0f), new Vector3(23f, 7.0f, 11f), mats["SchoolWall"]);
            CreateBox("School_TrimBand", school.transform, new Vector3(0f, 3.8f, 0f), new Vector3(23.2f, 0.38f, 11.2f), mats["SchoolTrim"]);
            CreateBox("School_Roof", school.transform, new Vector3(0f, 7.55f, 0f), new Vector3(24.2f, 0.45f, 12.2f), mats["Roof"]);
            GameObject schPitchedRoof = CreateMeshObject("School_GableRoof", school.transform, gableRoofMesh, mats["Roof"],
                new Vector3(0f, 7.75f, 0f), new Vector3(24.6f, 2.4f, 12.6f), Vector3.zero, false);
            schPitchedRoof.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            // Clock Crest Pediment above School Entrance!
            CreateBox("School_ClockPediment", school.transform, new Vector3(0f, 8.2f, 5.75f), new Vector3(4.2f, 2.2f, 0.35f), mats["White"], false);
            CreateCylinder("School_ClockFace", school.transform, new Vector3(0f, 8.3f, 5.95f), new Vector3(1.15f, 0.08f, 1.15f), mats["SupplyGold"], false).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

            CreateBox("Entrance_Awning", school.transform, new Vector3(0f, 3.4f, 6.4f), new Vector3(5.6f, 0.3f, 2.4f), mats["SchoolTrim"]);
            CreateBox("Entrance_PillarL", school.transform, new Vector3(-2.4f, 1.7f, 7.2f), new Vector3(0.35f, 3.4f, 0.35f), mats["White"]);
            CreateBox("Entrance_PillarR", school.transform, new Vector3(2.4f, 1.7f, 7.2f), new Vector3(0.35f, 3.4f, 0.35f), mats["White"]);
            CreateBox("School_Doors", school.transform, new Vector3(0f, 1.5f, 5.56f), new Vector3(3.0f, 2.6f, 0.14f), mats["OakWood"]);
            // Potted Courtyard Planters flanking School Doors
            CreateBox("SchPlanterL", school.transform, new Vector3(-3.6f, 0.42f, 6.2f), new Vector3(1.1f, 0.65f, 1.1f), mats["Brick"], false);
            CreateSphere("SchBushL", school.transform, new Vector3(-3.6f, 0.98f, 6.2f), new Vector3(1.0f, 0.72f, 1.0f), mats["Foliage2"], false);
            CreateBox("SchPlanterR", school.transform, new Vector3(3.6f, 0.42f, 6.2f), new Vector3(1.1f, 0.65f, 1.1f), mats["Brick"], false);
            CreateSphere("SchBushR", school.transform, new Vector3(3.6f, 0.98f, 6.2f), new Vector3(1.0f, 0.72f, 1.0f), mats["Foliage2"], false);

            for (int floor = 0; floor < 2; floor++)
            {
                float y = floor == 0 ? 2.1f : 5.4f;
                float[] xs = { -8.5f, -5.0f, 5.0f, 8.5f };
                foreach (float x in xs)
                {
                    CreateBox($"WinF_{floor}_{x}", school.transform, new Vector3(x, y, 5.52f), new Vector3(2.42f, 1.68f, 0.10f), mats["White"], false);
                    CreateBox($"Win_{floor}_{x}", school.transform, new Vector3(x, y, 5.58f), new Vector3(2.16f, 1.44f, 0.10f), mats["Glass"], false);
                }
            }

            CreateBox("Sign_Board", school.transform, new Vector3(0f, 4.7f, 5.65f), new Vector3(8.5f, 1.0f, 0.16f), mats["SchoolTrim"]);
            CreateWorldLabel(school.transform, "COMMUNITY ELEMENTARY SCHOOL", new Vector3(0f, 4.7f, 5.76f), new Vector3(0f, 180f, 0f), Color.white, 36);

            CreateCylinder("Flagpole", school.transform, new Vector3(7.5f, 4.0f, 9.0f), new Vector3(0.12f, 4.0f, 0.12f), mats["SilverMetal"]);
            GameObject schFlag = CreateMeshObject("Flag", school.transform, doubleSidedFlagMesh, mats["PhilippineFlag"],
                new Vector3(7.55f, 7.3f, 9.0f), new Vector3(1.8f, 0.90f, 1f), Vector3.zero, false);
            schFlag.AddComponent<FlagWaveAnimator>();
        }

        private static void BuildDamagedStructure(Transform parent, Vector3 pos, bool includeGameplayComponents)
        {
            GameObject dmg = new GameObject("Damaged_Structure_Hazard");
            dmg.transform.SetParent(parent);
            dmg.transform.position = pos;

            // Enhanced 2-Story Architectural Damaged Structure (floor ledge, framed broken windows, doorway canopy, rooftop HVAC + cracks!)
            CreateBox("Damaged_Plinth", dmg.transform, new Vector3(0f, 0.18f, 0f), new Vector3(10.6f, 0.36f, 8.6f), mats["Sidewalk"]);
            CreateBox("Damaged_Main", dmg.transform, new Vector3(0f, 3.1f, 0f), new Vector3(10f, 6.0f, 8f), mats["DamagedWall"]);
            CreateBox("Damaged_FloorBand", dmg.transform, new Vector3(0f, 3.15f, 0f), new Vector3(10.35f, 0.28f, 8.35f), mats["Rubble"], false);
            // Framed Upper & Lower Broken Windows + Cracked Concrete Entry Canopy
            CreateBox("DmgWin_1", dmg.transform, new Vector3(-2.8f, 4.5f, 4.04f), new Vector3(2.1f, 1.35f, 0.10f), mats["ShoeDark"], false);
            CreateBox("DmgWin_2", dmg.transform, new Vector3(2.8f, 4.5f, 4.04f), new Vector3(2.1f, 1.35f, 0.10f), mats["Glass"], false);
            CreateBox("DmgDoor", dmg.transform, new Vector3(0f, 1.25f, 4.04f), new Vector3(2.2f, 2.3f, 0.10f), mats["ShoeDark"], false);
            CreateBox("DmgCanopy", dmg.transform, new Vector3(0f, 2.55f, 4.75f), new Vector3(3.4f, 0.22f, 1.4f), mats["Rubble"], false).transform.localRotation = Quaternion.Euler(8f, 0f, -6f);
            CreateBox("DmgRoofHVAC", dmg.transform, new Vector3(2.6f, 6.75f, -1.2f), new Vector3(2.0f, 1.0f, 1.8f), mats["SilverMetal"], false);
            CreateBox("Tilted_Parapet", dmg.transform, new Vector3(0f, 6.25f, 0f), new Vector3(10.5f, 0.45f, 8.5f), mats["Rubble"]).transform.localRotation = Quaternion.Euler(4f, 0f, -5.5f);

            // Earthquake-damage overlay (cracks, rubble, barricade, hazard ring, dust & smoke) stays hidden until the earthquake starts!
            GameObject dmgOverlay = new GameObject("Earthquake_Damage_Overlay");
            dmgOverlay.transform.SetParent(dmg.transform, false);
            dmgOverlay.AddComponent<EarthquakeDamageReveal>();

            CreateBox("Crack_1", dmgOverlay.transform, new Vector3(-1.2f, 2.9f, 4.04f), new Vector3(0.22f, 3.8f, 0.06f), mats["Tire"], false).transform.localRotation = Quaternion.Euler(0f, 0f, 18f);
            CreateBox("Crack_2", dmgOverlay.transform, new Vector3(1.8f, 3.4f, 4.04f), new Vector3(0.18f, 2.8f, 0.06f), mats["Tire"], false).transform.localRotation = Quaternion.Euler(0f, 0f, -24f);

            CreateBox("Rubble_1", dmgOverlay.transform, new Vector3(-2.5f, 0.35f, 5.4f), new Vector3(1.3f, 0.7f, 1.0f), mats["Rubble"]).transform.localRotation = Quaternion.Euler(12f, 25f, -8f);
            CreateBox("Rubble_2", dmgOverlay.transform, new Vector3(1.4f, 0.28f, 5.8f), new Vector3(1.1f, 0.55f, 0.9f), mats["Rubble"]).transform.localRotation = Quaternion.Euler(-10f, -35f, 15f);
            CreateBox("Rubble_3", dmgOverlay.transform, new Vector3(3.2f, 0.4f, 4.9f), new Vector3(0.9f, 0.8f, 0.9f), mats["Rubble"]).transform.localRotation = Quaternion.Euler(8f, 40f, 20f);

            CreateBox("Barricade_Front", dmgOverlay.transform, new Vector3(0f, 0.6f, 7.6f), new Vector3(9.5f, 0.45f, 0.18f), mats["HazardStripes"]);
            CreateBox("Barricade_PostL", dmgOverlay.transform, new Vector3(-4.5f, 0.5f, 7.6f), new Vector3(0.2f, 1.0f, 0.2f), mats["Metal"]);
            CreateBox("Barricade_PostR", dmgOverlay.transform, new Vector3(4.5f, 0.5f, 7.6f), new Vector3(0.2f, 1.0f, 0.2f), mats["Metal"]);

            CreateMeshObject("Hazard_Ring", dmgOverlay.transform, ringMesh, mats["HazardRed"],
                new Vector3(0f, 0.08f, 6.2f), new Vector3(5.2f, 1f, 3.2f), Vector3.zero, false);
            CreateWorldLabel(dmgOverlay.transform, "DANGER: DAMAGED STRUCTURE\nFALLING DEBRIS — KEEP CLEAR!",
                new Vector3(0f, 2.3f, 7.7f), new Vector3(0f, 180f, 0f), new Color(1f, 0.88f, 0.2f), 32);

            // Continuous Dust Plume + Rising Post-Quake Smoke Plume ParticleSystems (appear once earthquake starts!)
            CreateDustParticles("Damaged_Dust_Particles", dmgOverlay.transform, new Vector3(0f, 3.8f, 4.6f), new Vector3(7f, 1f, 2f),
                new Color(0.76f, 0.72f, 0.66f, 0.45f), 14f, true);
            CreateSmokeParticles("Damaged_Smoke_Plume", dmgOverlay.transform, new Vector3(0.5f, 4.8f, 1.5f), 1.0f);

            if (includeGameplayComponents)
            {
                GameObject triggerObj = new GameObject("HazardZone_DamagedBuilding");
                triggerObj.transform.SetParent(dmgOverlay.transform);
                triggerObj.transform.localPosition = new Vector3(0f, 1.5f, 6.2f);
                BoxCollider bc = triggerObj.AddComponent<BoxCollider>();
                bc.isTrigger = true;
                bc.size = new Vector3(10.0f, 3.5f, 5.4f);

                HazardZone hz = triggerObj.AddComponent<HazardZone>();
                hz.hazardTitle = "DAMAGED BUILDING / FALLING DEBRIS ZONE";
                hz.safetyMessage = "Stay well away from cracked buildings and falling rubble! Follow the green EVACUATION ROUTE arrows instead.";
                hz.damageAmount = 20f;
                hz.pointPenalty = 40;
                hz.spawnFallingDebris = true;
                hz.spawnInterval = 2.4f;
                hz.spawnHeight = 6.2f;
                hz.spawnAreaSize = new Vector2(7.5f, 3.0f);
                hz.debrisMaterial = mats["Rubble"];
            }
        }

        private static void BuildLeaningPoleHazard(Transform parent, Vector3 pos)
        {
            GameObject haz = new GameObject("Leaning_Pole_Hazard");
            haz.transform.SetParent(parent);
            haz.transform.position = pos;
            haz.AddComponent<EarthquakeDamageReveal>();

            CreateCylinder("Leaning_PowerPole", haz.transform, new Vector3(0f, 2.6f, 0f), new Vector3(0.24f, 2.8f, 0.24f), mats["DarkWood"]).transform.localRotation = Quaternion.Euler(0f, 0f, 24f);
            CreateBox("Hazard_Barrier", haz.transform, new Vector3(0f, 0.55f, -1.6f), new Vector3(3.2f, 0.4f, 0.16f), mats["HazardStripes"]);
            CreateMeshObject("Hazard_Ring", haz.transform, ringMesh, mats["HazardRed"],
                new Vector3(0f, 0.08f, 0f), new Vector3(2.8f, 1f, 2.8f), Vector3.zero, false);
            CreateWorldLabel(haz.transform, "CAUTION: SPARKING POLE", new Vector3(0f, 1.9f, -1.6f), Vector3.zero, new Color(1f, 0.85f, 0.2f), 26);

            // Electrical Sparks ParticleSystem
            CreateSparkParticles("Pole_Spark_Particles", haz.transform, new Vector3(-1.05f, 4.6f, 0f));

            GameObject trig = new GameObject("HazardZone_Pole");
            trig.transform.SetParent(haz.transform);
            trig.transform.localPosition = new Vector3(0f, 1.2f, 0f);
            BoxCollider bc = trig.AddComponent<BoxCollider>();
            bc.isTrigger = true;
            bc.size = new Vector3(4.8f, 3f, 4.8f);

            HazardZone hz = trig.AddComponent<HazardZone>();
            hz.hazardTitle = "UNSTABLE SPARKING UTILITY POLE";
            hz.safetyMessage = "Avoid leaning utility poles and sparking power lines after an earthquake — they carry live electrical danger!";
            hz.damageAmount = 15f;
            hz.pointPenalty = 30;
            hz.spawnFallingDebris = false;
        }

        private static ParticleSystem CreateDustParticles(string name, Transform parent, Vector3 localPos, Vector3 boxScale, Color color, float rate, bool playOnAwake)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = localPos;
            ParticleSystem ps = obj.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = playOnAwake;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.4f, 2.6f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.25f, 0.9f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.35f, 0.85f);
            main.startColor = color;
            main.gravityModifier = 0.18f;
            main.maxParticles = 140;

            var emission = ps.emission;
            emission.rateOverTime = rate;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = boxScale;

            var renderer = obj.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = mats["ParticleSoft"];
            if (!playOnAwake) ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            return ps;
        }

        private static void CreateSparkParticles(string name, Transform parent, Vector3 localPos)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = localPos;
            ParticleSystem ps = obj.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = true;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.65f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2.2f, 5.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.18f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.92f, 0.25f), new Color(0.45f, 0.90f, 1f));
            main.gravityModifier = 1.2f;

            var emission = ps.emission;
            emission.rateOverTime = 6f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0.2f, 14, 22, 0, 1.8f) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.25f;

            var renderer = obj.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = mats["ParticleSoft"];
        }

        private static void CreateSmokeParticles(string name, Transform parent, Vector3 localPos, float scaleMult = 1.0f)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = localPos;
            ParticleSystem ps = obj.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = true;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(3.4f, 5.8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 1.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(1.1f * scaleMult, 2.4f * scaleMult);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.24f, 0.24f, 0.26f, 0.46f), new Color(0.42f, 0.40f, 0.38f, 0.32f));
            main.gravityModifier = -0.14f; // Rises smoothly into the sky!
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = ps.emission;
            emission.rateOverTime = 8f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 18f;
            shape.radius = 0.8f * scaleMult;
            shape.rotation = new Vector3(-90f, 0f, 0f);

            var sizeOverLife = ps.sizeOverLifetime;
            sizeOverLife.enabled = true;
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.55f), new Keyframe(1f, 1.85f)));

            var renderer = obj.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = mats["ParticleSoft"];
        }

        private static SafeZoneTrigger BuildEvacuationCenter(Transform parent, Vector3 pos, bool includeGameplayComponents, bool includeFlagpole = true)
        {
            GameObject evac = new GameObject("Emergency_Evacuation_Center");
            evac.transform.SetParent(parent);
            evac.transform.position = pos;

            // ULTRA-ENHANCED TRI-TENT OFFICIAL NDRRMC / RED CROSS EVACUATION & RELIEF COMMAND HUB (ALL 6 LEVELS!)
            CreateBox("Assembly_Plaza", evac.transform, new Vector3(0f, 0.06f, 0f), new Vector3(26f, 0.12f, 22f), mats["Sidewalk"]);
            // Crisp Green Safe-Zone Border Trim & 4 Corner Glowing Safe-Zone Perimeter Beacons!
            CreateBox("PlazaBorder_N", evac.transform, new Vector3(0f, 0.13f, 10.8f), new Vector3(26f, 0.04f, 0.35f), mats["SafeGreen"], false);
            CreateBox("PlazaBorder_S", evac.transform, new Vector3(0f, 0.13f, -10.8f), new Vector3(26f, 0.04f, 0.35f), mats["SafeGreen"], false);
            CreateBox("PlazaBorder_W", evac.transform, new Vector3(-12.8f, 0.13f, 0f), new Vector3(0.35f, 0.04f, 22f), mats["SafeGreen"], false);
            CreateBox("PlazaBorder_E", evac.transform, new Vector3(12.8f, 0.13f, 0f), new Vector3(0.35f, 0.04f, 22f), mats["SafeGreen"], false);
            Vector3[] pylonCorners = { new Vector3(-12.2f, 0.12f, 10.2f), new Vector3(12.2f, 0.12f, 10.2f), new Vector3(-12.2f, 0.12f, -10.2f), new Vector3(12.2f, 0.12f, -10.2f) };
            for (int pc = 0; pc < pylonCorners.Length; pc++)
            {
                CreateCylinder($"SafePylon_{pc}", evac.transform, pylonCorners[pc] + new Vector3(0f, 1.0f, 0f), new Vector3(0.24f, 1.0f, 0.24f), mats["White"], false);
                CreateSphere($"SafePylonGlow_{pc}", evac.transform, pylonCorners[pc] + new Vector3(0f, 2.15f, 0f), new Vector3(0.46f, 0.46f, 0.46f), mats["SafeGreen"], false);
            }

            CreateMeshObject("SafeZone_OuterRing", evac.transform, ringMesh, mats["SafeGreen"],
                new Vector3(0f, 0.14f, 3.2f), new Vector3(7.2f, 1f, 7.2f), Vector3.zero, false);
            CreateMeshObject("SafeZone_InnerRing", evac.transform, ringMesh, mats["White"],
                new Vector3(0f, 0.15f, 3.2f), new Vector3(6.0f, 1f, 6.0f), Vector3.zero, false);

            // 1. MAIN CENTRAL COMMAND & RELIEF TENT
            GameObject tent = new GameObject("DRRM_Relief_Tent");
            tent.transform.SetParent(evac.transform);
            tent.transform.localPosition = new Vector3(0f, 0f, -5.6f);

            CreateBox("Tent_Pillar_FL", tent.transform, new Vector3(-5.4f, 1.9f, 3.1f), new Vector3(0.24f, 3.8f, 0.24f), mats["SilverMetal"]);
            CreateBox("Tent_Pillar_FR", tent.transform, new Vector3(5.4f, 1.9f, 3.1f), new Vector3(0.24f, 3.8f, 0.24f), mats["SilverMetal"]);
            CreateBox("Tent_Pillar_BL", tent.transform, new Vector3(-5.4f, 1.9f, -3.1f), new Vector3(0.24f, 3.8f, 0.24f), mats["SilverMetal"]);
            CreateBox("Tent_Pillar_BR", tent.transform, new Vector3(5.4f, 1.9f, -3.1f), new Vector3(0.24f, 3.8f, 0.24f), mats["SilverMetal"]);
            CreateBox("Tent_BackWall", tent.transform, new Vector3(0f, 1.8f, -3.12f), new Vector3(10.8f, 3.4f, 0.12f), mats["TentCanvas"], false);
            CreateBox("Tent_UnderGlow", tent.transform, new Vector3(0f, 3.55f, 0f), new Vector3(8.6f, 0.08f, 0.45f), mats["LampGlow"], false);

            GameObject canopy = CreateMeshObject("Tent_Canopy", tent.transform, gableRoofMesh, mats["TentCanvas"],
                new Vector3(0f, 3.8f, 0f), new Vector3(12.0f, 2.0f, 7.4f), Vector3.zero);
            canopy.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);

            CreateBox("Banner_Bar", tent.transform, new Vector3(0f, 3.85f, 3.25f), new Vector3(11.2f, 1.05f, 0.16f), mats["TentAccent"]);
            CreateWorldLabel(tent.transform, "NDRRMC EVACUATION CENTER — SAFE ZONE",
                new Vector3(0f, 3.87f, 3.38f), new Vector3(0f, 180f, 0f), Color.white, 32);

            CreateBox("Cross_V", tent.transform, new Vector3(-4.6f, 3.85f, 3.36f), new Vector3(0.24f, 0.72f, 0.04f), mats["FirstAidRed"], false);
            CreateBox("Cross_H", tent.transform, new Vector3(-4.6f, 3.85f, 3.36f), new Vector3(0.72f, 0.24f, 0.04f), mats["FirstAidRed"], false);

            // Stocked Relief & Registration Tables with Stacked Water Cases, Go-Bags & Trauma Kits!
            CreateBox("Relief_Table_1", tent.transform, new Vector3(-2.7f, 0.45f, -0.8f), new Vector3(3.0f, 0.9f, 1.15f), mats["OakWood"]);
            CreateBox("Relief_Table_2", tent.transform, new Vector3(2.7f, 0.45f, -0.8f), new Vector3(3.0f, 0.9f, 1.15f), mats["OakWood"]);
            CreateBox("Water_Crate_A", tent.transform, new Vector3(-3.3f, 1.15f, -0.8f), new Vector3(0.9f, 0.5f, 0.72f), mats["WaterBlue"]);
            CreateBox("Water_Crate_B", tent.transform, new Vector3(-2.1f, 1.15f, -0.8f), new Vector3(0.9f, 0.5f, 0.72f), mats["WaterBlue"]);
            CreateBox("GoBag_Crate", tent.transform, new Vector3(1.9f, 1.15f, -0.8f), new Vector3(0.85f, 0.5f, 0.68f), mats["GoBagOrange"]);
            CreateBox("Med_Crate", tent.transform, new Vector3(3.2f, 1.15f, -0.8f), new Vector3(0.95f, 0.52f, 0.72f), mats["FirstAidRed"]);

            // 2. WEST MEDICAL TRIAGE & FIRST-AID TENT (3 Folding Medical Cots + Red Cross Banner!)
            GameObject medTent = new GameObject("RedCross_Medical_Triage_Tent");
            medTent.transform.SetParent(evac.transform, false);
            medTent.transform.localPosition = new Vector3(-9.4f, 0f, -1.6f);
            CreateBox("MedCol_FL", medTent.transform, new Vector3(-2.6f, 1.55f, 2.8f), new Vector3(0.18f, 3.1f, 0.18f), mats["SilverMetal"]);
            CreateBox("MedCol_FR", medTent.transform, new Vector3(2.6f, 1.55f, 2.8f), new Vector3(0.18f, 3.1f, 0.18f), mats["SilverMetal"]);
            CreateBox("MedCol_BL", medTent.transform, new Vector3(-2.6f, 1.55f, -2.8f), new Vector3(0.18f, 3.1f, 0.18f), mats["SilverMetal"]);
            CreateBox("MedCol_BR", medTent.transform, new Vector3(2.6f, 1.55f, -2.8f), new Vector3(0.18f, 3.1f, 0.18f), mats["SilverMetal"]);
            GameObject medRoof = CreateMeshObject("MedRoof", medTent.transform, gableRoofMesh, mats["White"], new Vector3(0f, 3.15f, 0f), new Vector3(5.8f, 1.3f, 6.2f), Vector3.zero, false);
            medRoof.transform.localRotation = Quaternion.identity;
            CreateBox("MedBanner", medTent.transform, new Vector3(0f, 3.18f, 2.95f), new Vector3(5.2f, 0.65f, 0.12f), mats["FirstAidRed"], false);
            CreateWorldLabel(medTent.transform, "RED CROSS TRIAGE", new Vector3(0f, 3.19f, 3.05f), new Vector3(0f, 180f, 0f), Color.white, 17);
            for (int cot = 0; cot < 3; cot++)
            {
                float cz = -1.7f + cot * 1.65f;
                CreateBox($"MedCot_{cot}", medTent.transform, new Vector3(-0.3f, 0.42f, cz), new Vector3(2.1f, 0.24f, 0.88f), mats["ShirtBlue"]);
                CreateBox($"MedPillow_{cot}", medTent.transform, new Vector3(-1.05f, 0.58f, cz), new Vector3(0.45f, 0.14f, 0.65f), mats["White"], false);
            }

            // 3. EAST FAMILY SHELTER & RELIEF KITCHEN TENT (Water Drums, Food Tables & Blankets!)
            GameObject famTent = new GameObject("Family_Shelter_Kitchen_Tent");
            famTent.transform.SetParent(evac.transform, false);
            famTent.transform.localPosition = new Vector3(9.4f, 0f, -1.6f);
            CreateBox("FamCol_FL", famTent.transform, new Vector3(-2.6f, 1.55f, 2.8f), new Vector3(0.18f, 3.1f, 0.18f), mats["SilverMetal"]);
            CreateBox("FamCol_FR", famTent.transform, new Vector3(2.6f, 1.55f, 2.8f), new Vector3(0.18f, 3.1f, 0.18f), mats["SilverMetal"]);
            CreateBox("FamCol_BL", famTent.transform, new Vector3(-2.6f, 1.55f, -2.8f), new Vector3(0.18f, 3.1f, 0.18f), mats["SilverMetal"]);
            CreateBox("FamCol_BR", famTent.transform, new Vector3(2.6f, 1.55f, -2.8f), new Vector3(0.18f, 3.1f, 0.18f), mats["SilverMetal"]);
            GameObject famRoof = CreateMeshObject("FamRoof", famTent.transform, gableRoofMesh, mats["TentCanvas"], new Vector3(0f, 3.15f, 0f), new Vector3(5.8f, 1.3f, 6.2f), Vector3.zero, false);
            famRoof.transform.localRotation = Quaternion.identity;
            CreateBox("FamBanner", famTent.transform, new Vector3(0f, 3.18f, 2.95f), new Vector3(5.2f, 0.65f, 0.12f), mats["SchoolTrim"], false);
            CreateWorldLabel(famTent.transform, "FAMILY RELIEF & FOOD", new Vector3(0f, 3.19f, 3.05f), new Vector3(0f, 180f, 0f), new Color(1f, 0.92f, 0.36f), 16);
            CreateBox("KitchenTable", famTent.transform, new Vector3(0.3f, 0.45f, 0f), new Vector3(1.8f, 0.85f, 3.4f), mats["OakWood"]);
            CreateCylinder("WaterDrum_1", famTent.transform, new Vector3(-1.4f, 0.65f, -1.2f), new Vector3(0.75f, 0.58f, 0.75f), mats["WaterBlue"]);
            CreateCylinder("WaterDrum_2", famTent.transform, new Vector3(-1.4f, 0.65f, 0.6f), new Vector3(0.75f, 0.58f, 0.75f), mats["WaterBlue"]);

            // 4. NDRRMC MOBILE COMMUNICATIONS MAST, BACKUP SOLAR GENERATOR & PHILIPPINE NATIONAL FLAG!
            CreateBox("Evac_Generator", evac.transform, new Vector3(7.6f, 0.62f, -7.8f), new Vector3(2.0f, 1.1f, 1.3f), mats["SupplyGold"]);
            CreateCylinder("Evac_CommsMast", evac.transform, new Vector3(7.6f, 4.6f, -7.8f), new Vector3(0.18f, 4.5f, 0.18f), mats["SilverMetal"], false);
            CreateSphere("Evac_SafeBeacon", evac.transform, new Vector3(7.6f, 9.2f, -7.8f), new Vector3(0.68f, 0.68f, 0.68f), mats["SafeGreen"], false);
            if (includeFlagpole)
            {
                CreateCylinder("Evac_PHFlagpole", evac.transform, new Vector3(-7.6f, 4.2f, -7.8f), new Vector3(0.14f, 4.2f, 0.14f), mats["SilverMetal"], false);
                GameObject evacFlag = CreateMeshObject("Evac_PHFlag", evac.transform, doubleSidedFlagMesh, mats["PhilippineFlag"],
                    new Vector3(-7.52f, 7.65f, -7.8f), new Vector3(1.8f, 0.90f, 1f), Vector3.zero, false);
                evacFlag.AddComponent<FlagWaveAnimator>();
            }

            // Interactive Evacuation Center Relief Restock Station (Water, Food Rations & Bandages!)
            if (includeGameplayComponents)
            {
                GameObject refillObj = new GameObject("EvacCenter_Relief_Restock");
                refillObj.transform.SetParent(tent.transform, false);
                refillObj.transform.localPosition = new Vector3(0f, 0.9f, 0.4f);
                BoxCollider rCol = refillObj.AddComponent<BoxCollider>();
                rCol.isTrigger = true;
                rCol.size = new Vector3(6.8f, 2.2f, 2.6f);
                ReliefRefillStation rs = refillObj.AddComponent<ReliefRefillStation>();
                rs.stationName = "Evacuation Relief Table";
                rs.refillsWater = true; rs.refillsFood = true; rs.refillsBandages = true; rs.healsWounds = true;
                CreateWorldLabel(tent.transform, "[E] RESTOCK WATER, FOOD & BANDAGES", new Vector3(0f, 1.85f, -0.2f), new Vector3(0f, 180f, 0f), new Color(0.42f, 0.96f, 1f), 20, true);
            }

            BuildAmbientOfficer("DRRM_Officer_1", evac.transform, new Vector3(-5.2f, 0.12f, 2.6f), 25f, "DRRM OFFICER", mats["OfficerVest"], mats["SchoolTrim"]);
            BuildAmbientOfficer("DRRM_Officer_2", evac.transform, new Vector3(5.2f, 0.12f, 2.6f), -25f, "DRRM RESPONDER", mats["OfficerVest"], mats["SchoolTrim"]);
            BuildAmbientOfficer("Paramedic_NurseJoy", evac.transform, new Vector3(-7.0f, 0.12f, 2.0f), 45f, "PARAMEDIC NURSE", mats["White"], mats["FirstAidRed"]);
            BuildAmbientOfficer("Firefighter_CaptCruz", evac.transform, new Vector3(7.0f, 0.12f, 2.0f), -45f, "FIREFIGHTER", mats["FirstAidRed"], mats["SupplyGold"]);

            BuildStreetlight("Evac_Floodlight_L", evac.transform, new Vector3(-10.5f, 0f, 9.2f), 135f);
            BuildStreetlight("Evac_Floodlight_R", evac.transform, new Vector3(10.5f, 0f, 9.2f), -135f);

            if (!includeGameplayComponents) return null;

            GameObject zoneObj = new GameObject("SafeZone_Trigger");
            zoneObj.transform.SetParent(evac.transform);
            zoneObj.transform.localPosition = new Vector3(0f, 1.5f, 1.4f);
            BoxCollider bc = zoneObj.AddComponent<BoxCollider>();
            bc.isTrigger = true;
            bc.size = new Vector3(23.5f, 4.0f, 18.5f);
            Rigidbody zoneRb = zoneObj.AddComponent<Rigidbody>();
            zoneRb.isKinematic = true;
            zoneRb.useGravity = false;

            SafeZoneTrigger safeTrigger = zoneObj.AddComponent<SafeZoneTrigger>();
            Transform[] slots = new Transform[12];
            Vector3[] slotOffsets =
            {
                new Vector3(-5.0f, 0.12f, 3.2f), new Vector3(-2.6f, 0.12f, 4.6f),
                new Vector3(0.0f, 0.12f, 4.8f),  new Vector3(2.6f, 0.12f, 4.6f),
                new Vector3(5.0f, 0.12f, 3.2f),  new Vector3(-4.2f, 0.12f, 0.8f),
                new Vector3(-1.4f, 0.12f, 1.4f), new Vector3(1.4f, 0.12f, 1.4f),
                new Vector3(4.2f, 0.12f, 0.8f),  new Vector3(-2.8f, 0.12f, 6.4f),
                new Vector3(0.0f, 0.12f, 6.6f),  new Vector3(2.8f, 0.12f, 6.4f)
            };
            for (int i = 0; i < slots.Length; i++)
            {
                GameObject s = new GameObject($"AssemblySlot_{i + 1}");
                s.transform.SetParent(evac.transform);
                s.transform.localPosition = slotOffsets[i];
                slots[i] = s.transform;
            }
            safeTrigger.npcAssemblyPoints = slots;

            return safeTrigger;
        }

        private static GameObject BuildTree(string name, Transform parent, Vector3 pos, float scale)
        {
            GameObject tree = new GameObject(name);
            tree.transform.SetParent(parent);
            tree.transform.position = pos;
            tree.transform.localScale = Vector3.one * scale;

            CreateCylinder("Trunk", tree.transform, new Vector3(0f, 1.2f, 0f), new Vector3(0.45f, 1.2f, 0.45f), mats["Trunk"]);
            CreateMeshObject("Canopy_Low", tree.transform, treeConeMesh, mats["Foliage1"], new Vector3(0f, 1.8f, 0f), new Vector3(2.0f, 1.4f, 2.0f), Vector3.zero, false);
            CreateMeshObject("Canopy_Mid", tree.transform, treeConeMesh, mats["Foliage2"], new Vector3(0f, 3.0f, 0f), new Vector3(1.55f, 1.3f, 1.55f), Vector3.zero, false);
            CreateMeshObject("Canopy_Top", tree.transform, treeConeMesh, mats["Foliage1"], new Vector3(0f, 4.1f, 0f), new Vector3(1.05f, 1.0f, 1.05f), Vector3.zero, false);

            ShakeableObject sh = tree.AddComponent<ShakeableObject>();
            sh.motionType = ShakeMotionType.Sway;
            sh.rotationAmplitude = 7.5f;
            sh.frequency = 9f;
            tree.AddComponent<WindSwayTree>();
            return tree;
        }

        private static void BuildPostQuakeFire(string name, Transform parent, Vector3 pos, string locationLabel)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent);
            root.transform.position = pos;

            // Charred debris & burning fire base
            CreateBox("BurnDebris_1", root.transform, new Vector3(-0.35f, 0.16f, 0.1f), new Vector3(0.95f, 0.30f, 0.72f), mats["ShoeDark"]);
            CreateBox("BurnDebris_2", root.transform, new Vector3(0.40f, 0.14f, -0.15f), new Vector3(0.85f, 0.25f, 0.65f), mats["DarkWood"]);

            GameObject vis = new GameObject("FireVisuals");
            vis.transform.SetParent(root.transform, false);
            CreateMeshObject("FlameCore", vis.transform, treeConeMesh, mats["EmergencyRed"], new Vector3(0f, 0.15f, 0f), new Vector3(0.75f, 0.95f, 0.75f), Vector3.zero, false);
            CreateMeshObject("FlameInner", vis.transform, treeConeMesh, mats["SupplyGold"], new Vector3(0f, 0.15f, 0f), new Vector3(0.45f, 0.72f, 0.45f), Vector3.zero, false);

            GameObject lightObj = new GameObject("FireLight");
            lightObj.transform.SetParent(root.transform, false);
            lightObj.transform.localPosition = new Vector3(0f, 1.3f, 0f);
            Light fl = lightObj.AddComponent<Light>();
            fl.type = LightType.Point;
            fl.color = new Color(1f, 0.50f, 0.12f);
            fl.intensity = 5.5f;
            fl.range = 14f;

            // Flame Particle System
            GameObject fpObj = new GameObject("FlameParticles");
            fpObj.transform.SetParent(root.transform, false);
            fpObj.transform.localPosition = new Vector3(0f, 0.35f, 0f);
            ParticleSystem flamePs = fpObj.AddComponent<ParticleSystem>();
            var fMain = flamePs.main;
            fMain.playOnAwake = false;
            fMain.loop = true;
            fMain.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.85f);
            fMain.startSpeed = new ParticleSystem.MinMaxCurve(1.4f, 2.8f);
            fMain.startSize = new ParticleSystem.MinMaxCurve(0.45f, 0.95f);
            fMain.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.82f, 0.16f, 0.92f), new Color(1f, 0.24f, 0.06f, 0.85f));
            fMain.gravityModifier = -0.35f;
            var fEm = flamePs.emission; fEm.rateOverTime = 24f;
            var fSh = flamePs.shape; fSh.shapeType = ParticleSystemShapeType.Cone; fSh.angle = 16f; fSh.radius = 0.5f; fSh.rotation = new Vector3(-90f, 0f, 0f);
            fpObj.GetComponent<ParticleSystemRenderer>().sharedMaterial = mats["ParticleSoft"];

            // Smoke Particle System
            GameObject spObj = new GameObject("FireSmokeParticles");
            spObj.transform.SetParent(root.transform, false);
            spObj.transform.localPosition = new Vector3(0f, 1.25f, 0f);
            ParticleSystem smokePs = spObj.AddComponent<ParticleSystem>();
            var sMain = smokePs.main;
            sMain.playOnAwake = false; sMain.loop = true;
            sMain.startLifetime = new ParticleSystem.MinMaxCurve(2.4f, 4.2f);
            sMain.startSpeed = new ParticleSystem.MinMaxCurve(0.9f, 1.8f);
            sMain.startSize = new ParticleSystem.MinMaxCurve(0.8f, 1.8f);
            sMain.startColor = new Color(0.18f, 0.18f, 0.20f, 0.50f);
            sMain.gravityModifier = -0.18f;
            var sEm = smokePs.emission; sEm.rateOverTime = 10f;
            var sSh = smokePs.shape; sSh.shapeType = ParticleSystemShapeType.Cone; sSh.angle = 20f; sSh.radius = 0.45f; sSh.rotation = new Vector3(-90f, 0f, 0f);
            spObj.GetComponent<ParticleSystemRenderer>().sharedMaterial = mats["ParticleSoft"];

            TextMesh lbl = CreateWorldLabel(root.transform, $"POST-QUAKE FIRE!\n{locationLabel}\n[3] or [E] EXTINGUISH",
                new Vector3(0f, 2.35f, 0f), Vector3.zero, new Color(1f, 0.64f, 0.18f), 20, true);

            SphereCollider col = root.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = 2.3f;

            PostQuakeFireHazard fire = root.AddComponent<PostQuakeFireHazard>();
            fire.fireLocationName = locationLabel;
            fire.fireVisualRoot = vis;
            fire.fireFlickerLight = fl;
            fire.flameParticles = flamePs;
            fire.smokeParticles = smokePs;
            fire.statusLabel = lbl;
        }

        private static void BuildJammedSupplyGate(string name, Transform parent, Vector3 pos, float rotY, string title)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent);
            root.transform.position = pos;
            root.transform.rotation = Quaternion.Euler(0f, rotY, 0f);

            // Sturdy metal Emergency Supply Booth with warped Jammed Gate!
            CreateBox("Booth_Back", root.transform, new Vector3(0f, 1.45f, -1.2f), new Vector3(2.8f, 2.9f, 0.2f), mats["Metal"]);
            CreateBox("Booth_SideL", root.transform, new Vector3(-1.35f, 1.45f, -0.55f), new Vector3(0.2f, 2.9f, 1.4f), mats["Metal"]);
            CreateBox("Booth_SideR", root.transform, new Vector3(1.35f, 1.45f, -0.55f), new Vector3(0.2f, 2.9f, 1.4f), mats["Metal"]);
            CreateBox("Booth_Roof", root.transform, new Vector3(0f, 2.95f, -0.55f), new Vector3(3.0f, 0.2f, 1.6f), mats["GoBagOrange"]);
            // Visible Emergency Supplies inside the booth!
            CreateBox("Inside_MedCrate", root.transform, new Vector3(-0.55f, 0.40f, -0.65f), new Vector3(0.75f, 0.55f, 0.55f), mats["FirstAidRed"], false);
            CreateBox("Inside_WaterCrate", root.transform, new Vector3(0.55f, 0.40f, -0.65f), new Vector3(0.75f, 0.55f, 0.55f), mats["WaterBlue"], false);

            GameObject pivot = new GameObject("GatePivot");
            pivot.transform.SetParent(root.transform, false);
            pivot.transform.localPosition = new Vector3(-1.20f, 0f, 0.15f);
            GameObject gateLeaf = CreateBox("JammedGateLeaf", pivot.transform, new Vector3(1.20f, 1.38f, 0f), new Vector3(2.38f, 2.65f, 0.14f), mats["HazardStripes"]);

            GameObject wedge = CreateBox("DebrisWedge", root.transform, new Vector3(0.85f, 0.35f, 0.42f), new Vector3(0.85f, 0.65f, 0.55f), mats["Rubble"], false);
            wedge.transform.localRotation = Quaternion.Euler(14f, -22f, 18f);

            TextMesh lbl = CreateWorldLabel(root.transform, $"{title}\n[4] CROWBAR or [E] PRY OPEN",
                new Vector3(0f, 3.45f, 0.2f), Vector3.zero, new Color(1f, 0.88f, 0.28f), 20, true);

            SphereCollider trig = root.AddComponent<SphereCollider>();
            trig.isTrigger = true;
            trig.center = new Vector3(0f, 1.2f, 0.6f);
            trig.radius = 2.4f;

            JammedDebrisDoor jd = root.AddComponent<JammedDebrisDoor>();
            jd.doorTitle = title;
            jd.doorPivot = pivot.transform;
            jd.blockingCollider = gateLeaf.GetComponent<Collider>();
            jd.debrisWedgeVisual = wedge;
            jd.statusLabel = lbl;
        }

        private static void BuildAmbientBirdFlock(Transform parent, Vector3 orbitCenter, float radius)
        {
            GameObject flock = new GameObject("Ambient_Sky_BirdFlock");
            flock.transform.SetParent(parent);
            flock.transform.position = orbitCenter + new Vector3(radius, 0f, 0f);

            Transform[] lWings = new Transform[5];
            Transform[] rWings = new Transform[5];
            Vector3[] offsets = {
                Vector3.zero,
                new Vector3(-1.8f, 0.4f, -1.6f), new Vector3(1.8f, 0.3f, -1.6f),
                new Vector3(-3.6f, 0.7f, -3.2f), new Vector3(3.6f, 0.6f, -3.2f)
            };

            for (int i = 0; i < 5; i++)
            {
                GameObject bird = new GameObject($"Bird_{i + 1}");
                bird.transform.SetParent(flock.transform, false);
                bird.transform.localPosition = offsets[i];
                CreateBox("Body", bird.transform, Vector3.zero, new Vector3(0.22f, 0.14f, 0.58f), mats["White"], false);

                GameObject lw = new GameObject("LWing"); lw.transform.SetParent(bird.transform, false);
                CreateBox("WingMesh", lw.transform, new Vector3(-0.38f, 0f, 0f), new Vector3(0.75f, 0.04f, 0.24f), mats["White"], false);
                lWings[i] = lw.transform;

                GameObject rw = new GameObject("RWing"); rw.transform.SetParent(bird.transform, false);
                CreateBox("WingMesh", rw.transform, new Vector3(0.38f, 0f, 0f), new Vector3(0.75f, 0.04f, 0.24f), mats["White"], false);
                rWings[i] = rw.transform;
            }

            AmbientBirdFlock ab = flock.AddComponent<AmbientBirdFlock>();
            ab.orbitCenter = orbitCenter;
            ab.orbitRadius = radius;
            ab.leftWings = lWings;
            ab.rightWings = rWings;
        }

        private static GameObject BuildStreetlight(string name, Transform parent, Vector3 pos, float rotY)
        {
            GameObject lamp = new GameObject(name);
            lamp.transform.SetParent(parent);
            lamp.transform.position = pos;
            lamp.transform.rotation = Quaternion.Euler(0f, rotY, 0f);

            CreateCylinder("Pole", lamp.transform, new Vector3(0f, 3.0f, 0f), new Vector3(0.18f, 3.0f, 0.18f), mats["Metal"]);
            CreateBox("Arm", lamp.transform, new Vector3(0f, 5.9f, 0.75f), new Vector3(0.14f, 0.14f, 1.6f), mats["Metal"], false);
            CreateBox("LampHead", lamp.transform, new Vector3(0f, 5.75f, 1.45f), new Vector3(0.45f, 0.18f, 0.65f), mats["LampGlow"], false);

            ShakeableObject sh = lamp.AddComponent<ShakeableObject>();
            sh.motionType = ShakeMotionType.Sway;
            sh.rotationAmplitude = 6.0f;
            sh.frequency = 12f;
            return lamp;
        }

        private static GameObject BuildCar(string name, Transform parent, Vector3 pos, float rotY, Material bodyMat)
        {
            GameObject car = new GameObject(name);
            car.transform.SetParent(parent);
            car.transform.position = pos;
            car.transform.rotation = Quaternion.Euler(0f, rotY, 0f);

            // Sleek Sculpted Sedan Body: Lower Skirt, Main Chassis, Contoured Hood & Trunk, Cabin Roof
            CreateBox("LowerSkirt", car.transform, new Vector3(0f, 0.34f, 0f), new Vector3(1.94f, 0.22f, 4.38f), mats["ShoeDark"], false);
            CreateBox("Chassis", car.transform, new Vector3(0f, 0.66f, 0f), new Vector3(1.96f, 0.56f, 4.32f), bodyMat);
            CreateBox("HoodContour", car.transform, new Vector3(0f, 0.92f, 1.38f), new Vector3(1.74f, 0.14f, 1.36f), bodyMat, false);
            CreateBox("TrunkDeck", car.transform, new Vector3(0f, 0.90f, -1.56f), new Vector3(1.76f, 0.12f, 0.96f), bodyMat, false);
            CreateBox("Cabin", car.transform, new Vector3(0f, 1.24f, -0.14f), new Vector3(1.68f, 0.60f, 2.18f), bodyMat);
            CreateBox("RoofTrim", car.transform, new Vector3(0f, 1.56f, -0.16f), new Vector3(1.52f, 0.06f, 1.82f), bodyMat, false);

            // Angled Front & Rear Windshields + Side Windows + Black B-Pillars + Side Mirrors
            GameObject wsF = CreateBox("Windshield_F", car.transform, new Vector3(0f, 1.24f, 0.98f), new Vector3(1.54f, 0.54f, 0.08f), mats["Glass"], false);
            wsF.transform.localRotation = Quaternion.Euler(-24f, 0f, 0f);
            GameObject wsB = CreateBox("Windshield_B", car.transform, new Vector3(0f, 1.24f, -1.26f), new Vector3(1.54f, 0.52f, 0.08f), mats["Glass"], false);
            wsB.transform.localRotation = Quaternion.Euler(26f, 0f, 0f);
            CreateBox("SideWin_L", car.transform, new Vector3(-0.85f, 1.24f, -0.14f), new Vector3(0.05f, 0.44f, 1.76f), mats["Glass"], false);
            CreateBox("SideWin_R", car.transform, new Vector3(0.85f, 1.24f, -0.14f), new Vector3(0.05f, 0.44f, 1.76f), mats["Glass"], false);
            CreateBox("BPillar_L", car.transform, new Vector3(-0.86f, 1.24f, -0.14f), new Vector3(0.06f, 0.48f, 0.14f), mats["ShoeDark"], false);
            CreateBox("BPillar_R", car.transform, new Vector3(0.86f, 1.24f, -0.14f), new Vector3(0.06f, 0.48f, 0.14f), mats["ShoeDark"], false);
            CreateBox("Mirror_L", car.transform, new Vector3(-1.05f, 1.04f, 0.62f), new Vector3(0.22f, 0.14f, 0.12f), bodyMat, false);
            CreateBox("Mirror_R", car.transform, new Vector3(1.05f, 1.04f, 0.62f), new Vector3(0.22f, 0.14f, 0.12f), bodyMat, false);

            // Front Chrome Grille, Bumpers, License Plates, LED Headlights, Brake Lights & Hazard Blinkers
            CreateBox("FrontBumper", car.transform, new Vector3(0f, 0.42f, 2.20f), new Vector3(1.94f, 0.22f, 0.18f), mats["ShoeDark"], false);
            CreateBox("RearBumper", car.transform, new Vector3(0f, 0.42f, -2.20f), new Vector3(1.94f, 0.22f, 0.18f), mats["ShoeDark"], false);
            CreateBox("FrontGrille", car.transform, new Vector3(0f, 0.68f, 2.18f), new Vector3(0.82f, 0.24f, 0.06f), mats["SilverMetal"], false);
            CreateBox("Plate_F", car.transform, new Vector3(0f, 0.44f, 2.30f), new Vector3(0.46f, 0.14f, 0.03f), mats["White"], false);
            CreateBox("Plate_B", car.transform, new Vector3(0f, 0.56f, -2.22f), new Vector3(0.46f, 0.14f, 0.03f), mats["White"], false);
            CreateBox("Headlight_L", car.transform, new Vector3(-0.68f, 0.72f, 2.18f), new Vector3(0.38f, 0.18f, 0.07f), mats["LampGlow"], false);
            CreateBox("Headlight_R", car.transform, new Vector3(0.68f, 0.72f, 2.18f), new Vector3(0.38f, 0.18f, 0.07f), mats["LampGlow"], false);
            CreateBox("Hazard_FL", car.transform, new Vector3(-0.92f, 0.70f, 2.12f), new Vector3(0.14f, 0.14f, 0.14f), mats["SupplyGold"], false);
            CreateBox("Hazard_FR", car.transform, new Vector3(0.92f, 0.70f, 2.12f), new Vector3(0.14f, 0.14f, 0.14f), mats["SupplyGold"], false);
            CreateBox("Taillight_L", car.transform, new Vector3(-0.68f, 0.72f, -2.18f), new Vector3(0.42f, 0.18f, 0.07f), mats["FirstAidRed"], false);
            CreateBox("Taillight_R", car.transform, new Vector3(0.68f, 0.72f, -2.18f), new Vector3(0.42f, 0.18f, 0.07f), mats["FirstAidRed"], false);
            CreateBox("Hazard_BL", car.transform, new Vector3(-0.92f, 0.70f, -2.12f), new Vector3(0.14f, 0.14f, 0.14f), mats["SupplyGold"], false);
            CreateBox("Hazard_BR", car.transform, new Vector3(0.92f, 0.70f, -2.12f), new Vector3(0.14f, 0.14f, 0.14f), mats["SupplyGold"], false);

            // Taxi Sign Topper for Taxi Vehicles!
            if (name.Contains("Taxi"))
            {
                CreateBox("TaxiSign", car.transform, new Vector3(0f, 1.68f, -0.10f), new Vector3(0.62f, 0.22f, 0.24f), mats["LampGlow"], false);
            }

            // Detailed 4-Wheel Assemblies with Silver Alloy Rims & Hubcaps!
            Vector3[] wheelOffsets =
            {
                new Vector3(-0.98f, 0.35f, 1.32f), new Vector3(0.98f, 0.35f, 1.32f),
                new Vector3(-0.98f, 0.35f, -1.32f), new Vector3(0.98f, 0.35f, -1.32f)
            };
            for (int i = 0; i < wheelOffsets.Length; i++)
            {
                GameObject w = CreateCylinder($"Wheel_{i}", car.transform, wheelOffsets[i], new Vector3(0.70f, 0.17f, 0.70f), mats["Tire"], false);
                w.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                CreateCylinder($"AlloyRim_{i}", w.transform, Vector3.zero, new Vector3(0.62f, 1.08f, 0.62f), mats["SilverMetal"], false);
                CreateBox($"SpokeA_{i}", w.transform, Vector3.zero, new Vector3(0.56f, 1.12f, 0.14f), mats["ShoeDark"], false);
                CreateBox($"SpokeB_{i}", w.transform, Vector3.zero, new Vector3(0.14f, 1.12f, 0.56f), mats["ShoeDark"], false);
            }

            ShakeableObject sh = car.AddComponent<ShakeableObject>();
            sh.motionType = ShakeMotionType.Vibration;
            sh.positionAmplitude = 0.05f;
            sh.frequency = 18f;
            return car;
        }

        private static GameObject BuildEvacSign(string name, Transform parent, Vector3 pos, float rotY)
        {
            GameObject sign = new GameObject(name);
            sign.transform.SetParent(parent);
            sign.transform.position = pos;
            sign.transform.rotation = Quaternion.Euler(0f, rotY, 0f);

            CreateCylinder("Post", sign.transform, new Vector3(0f, 1.4f, 0f), new Vector3(0.12f, 1.4f, 0.12f), mats["SilverMetal"]);
            GameObject board = CreateBox("SignBoard", sign.transform, new Vector3(0f, 2.55f, 0f), new Vector3(1.9f, 0.95f, 0.12f), mats["EvacSign"], false);
            CreateWorldLabel(sign.transform, "EVACUATION ROUTE ->", new Vector3(0f, 3.2f, 0f), Vector3.zero, new Color(0.25f, 1f, 0.55f), 26, true);

            EvacuationSign es = sign.AddComponent<EvacuationSign>();
            es.signFaceRenderer = board.GetComponent<Renderer>();
            return sign;
        }

        private static void BuildTrafficCar(string name, Transform parent, Vector3 startPos, int dir, Material bodyMat)
        {
            GameObject car = BuildCar(name, parent, startPos, dir > 0 ? 90f : -90f, bodyMat);
            Object.DestroyImmediate(car.GetComponent<ShakeableObject>());

            TrafficVehicle tv = car.AddComponent<TrafficVehicle>();
            tv.direction = dir;
            tv.cruiseSpeed = dir > 0 ? 7.2f : 6.4f;

            Transform tl = car.transform.Find("Taillight_L");
            Transform tr = car.transform.Find("Taillight_R");
            if (tl != null && tr != null)
            {
                tv.brakeLightRenderers = new[] { tl.GetComponent<Renderer>(), tr.GetComponent<Renderer>() };
            }

            Transform hfl = car.transform.Find("Hazard_FL");
            Transform hfr = car.transform.Find("Hazard_FR");
            Transform hbl = car.transform.Find("Hazard_BL");
            Transform hbr = car.transform.Find("Hazard_BR");
            if (hfl != null && hfr != null && hbl != null && hbr != null)
            {
                tv.hazardLightRenderers = new[] { hfl.GetComponent<Renderer>(), hfr.GetComponent<Renderer>(), hbl.GetComponent<Renderer>(), hbr.GetComponent<Renderer>() };
            }

            Transform[] wheels = new Transform[4];
            for (int i = 0; i < 4; i++) wheels[i] = car.transform.Find($"Wheel_{i}");
            tv.wheelTransforms = wheels;

            // Real 3D Night/Storm Headlight Beam
            GameObject headSpotObj = new GameObject("Headlight_Beam");
            headSpotObj.transform.SetParent(car.transform, false);
            headSpotObj.transform.localPosition = new Vector3(0f, 0.80f, 2.25f);
            headSpotObj.transform.localRotation = Quaternion.Euler(8f, 0f, 0f);
            Light spot = headSpotObj.AddComponent<Light>();
            spot.type = LightType.Spot;
            spot.color = new Color(1f, 0.96f, 0.84f);
            spot.intensity = 18f;
            spot.range = 24f;
            spot.spotAngle = 58f;
            spot.enabled = false;
            tv.headlightSpot = spot;
        }

        private static void BuildRescueHelicopter(string name, Transform parent)
        {
            GameObject heli = new GameObject(name);
            heli.transform.SetParent(parent);
            heli.transform.position = new Vector3(16f, 22f, -22f);

            // Sculpted Aero DRRM Air Rescue Fuselage (White + High-Vis Orange + Yellow Reflective Stripe!)
            CreateBox("Fuselage", heli.transform, new Vector3(0f, 0f, 0f), new Vector3(2.35f, 1.85f, 4.9f), mats["White"], false);
            CreateSphere("NoseCone", heli.transform, new Vector3(0f, -0.18f, 2.45f), new Vector3(2.25f, 1.48f, 2.25f), mats["White"], false);
            CreateBox("DRRM_Stripe", heli.transform, new Vector3(0f, -0.22f, 0.1f), new Vector3(2.41f, 0.44f, 5.15f), mats["GoBagOrange"], false);
            CreateBox("YellowReflectLine", heli.transform, new Vector3(0f, 0.04f, 0.1f), new Vector3(2.42f, 0.12f, 5.10f), mats["ReflectiveStrip"], false);

            // Panoramic Wrap-Around Cockpit Glass + Side Rescue Door Windows + Medical Red Cross Emblems
            GameObject frontGlass = CreateBox("CockpitGlass", heli.transform, new Vector3(0f, 0.28f, 2.55f), new Vector3(1.96f, 1.05f, 1.12f), mats["Glass"], false);
            frontGlass.transform.localRotation = Quaternion.Euler(-24f, 0f, 0f);
            CreateBox("SideWindow_L", heli.transform, new Vector3(-1.20f, 0.30f, 0.65f), new Vector3(0.06f, 0.68f, 2.15f), mats["Glass"], false);
            CreateBox("SideWindow_R", heli.transform, new Vector3(1.20f, 0.30f, 0.65f), new Vector3(0.06f, 0.68f, 2.15f), mats["Glass"], false);
            CreateBox("MedCrossV_L", heli.transform, new Vector3(-1.22f, 0.26f, -1.15f), new Vector3(0.05f, 0.66f, 0.20f), mats["FirstAidRed"], false);
            CreateBox("MedCrossH_L", heli.transform, new Vector3(-1.22f, 0.26f, -1.15f), new Vector3(0.05f, 0.20f, 0.66f), mats["FirstAidRed"], false);
            CreateBox("MedCrossV_R", heli.transform, new Vector3(1.22f, 0.26f, -1.15f), new Vector3(0.05f, 0.66f, 0.20f), mats["FirstAidRed"], false);
            CreateBox("MedCrossH_R", heli.transform, new Vector3(1.22f, 0.26f, -1.15f), new Vector3(0.05f, 0.20f, 0.66f), mats["FirstAidRed"], false);

            // Twin Overhead Turbine Engine Cowlings + Dual Exhausts + Rescue Hoist Winch Arm
            CreateBox("EngineCowling", heli.transform, new Vector3(0f, 1.12f, -0.35f), new Vector3(1.52f, 0.62f, 2.95f), mats["GoBagOrange"], false);
            CreateCylinder("ExhaustL", heli.transform, new Vector3(-0.46f, 1.18f, -1.92f), new Vector3(0.26f, 0.26f, 0.26f), mats["ShoeDark"], false).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            CreateCylinder("ExhaustR", heli.transform, new Vector3(0.46f, 1.18f, -1.92f), new Vector3(0.26f, 0.26f, 0.26f), mats["ShoeDark"], false).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            CreateBox("RescueWinchBoom", heli.transform, new Vector3(1.42f, 0.85f, 0.35f), new Vector3(0.68f, 0.14f, 0.18f), mats["SilverMetal"], false);
            CreateCylinder("RescueWinchDrum", heli.transform, new Vector3(1.68f, 0.72f, 0.35f), new Vector3(0.24f, 0.16f, 0.24f), mats["SupplyGold"], false);

            // Tapered Tail Boom, Horizontal Stabilizer Wings & Vertical Tail Fin
            CreateBox("TailBoom", heli.transform, new Vector3(0f, 0.28f, -4.55f), new Vector3(0.58f, 0.62f, 4.65f), mats["GoBagOrange"], false);
            CreateBox("TailStabilizer", heli.transform, new Vector3(0f, 0.30f, -5.45f), new Vector3(2.45f, 0.12f, 0.65f), mats["White"], false);
            CreateBox("TailFin", heli.transform, new Vector3(0f, 0.98f, -6.55f), new Vector3(0.18f, 1.85f, 0.96f), mats["White"], false);
            CreateBox("TailFinTip", heli.transform, new Vector3(0f, 1.82f, -6.55f), new Vector3(0.20f, 0.26f, 0.98f), mats["SupplyGold"], false);

            // Sturdy Landing Skids + 4 Angled Cross-Struts
            CreateCylinder("SkidL", heli.transform, new Vector3(-1.28f, -1.28f, 0.25f), new Vector3(0.14f, 2.55f, 0.14f), mats["SilverMetal"], false).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            CreateCylinder("SkidR", heli.transform, new Vector3(1.28f, -1.28f, 0.25f), new Vector3(0.14f, 2.55f, 0.14f), mats["SilverMetal"], false).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            float[] strutZ = { -0.85f, 1.25f };
            for (int i = 0; i < 2; i++)
            {
                GameObject sL = CreateCylinder($"StrutL_{i}", heli.transform, new Vector3(-1.02f, -0.92f, strutZ[i]), new Vector3(0.10f, 0.56f, 0.10f), mats["SilverMetal"], false);
                sL.transform.localRotation = Quaternion.Euler(0f, 0f, -28f);
                GameObject sR = CreateCylinder($"StrutR_{i}", heli.transform, new Vector3(1.02f, -0.92f, strutZ[i]), new Vector3(0.10f, 0.56f, 0.10f), mats["SilverMetal"], false);
                sR.transform.localRotation = Quaternion.Euler(0f, 0f, 28f);
            }

            // High-Detail 4-Blade Main Rotor Hub with Yellow Warning Tips!
            GameObject mainHub = new GameObject("MainRotorHub");
            mainHub.transform.SetParent(heli.transform, false);
            mainHub.transform.localPosition = new Vector3(0f, 1.56f, 0.05f);
            CreateCylinder("RotorShaft", mainHub.transform, Vector3.zero, new Vector3(0.28f, 0.40f, 0.28f), mats["SilverMetal"], false);
            CreateSphere("RotorCap", mainHub.transform, new Vector3(0f, 0.28f, 0f), new Vector3(0.46f, 0.24f, 0.46f), mats["GoBagOrange"], false);
            CreateBox("Blade1", mainHub.transform, new Vector3(0f, 0.22f, 0f), new Vector3(10.8f, 0.06f, 0.40f), mats["Tire"], false);
            CreateBox("Blade2", mainHub.transform, new Vector3(0f, 0.22f, 0f), new Vector3(0.40f, 0.06f, 10.8f), mats["Tire"], false);
            CreateBox("Tip1A", mainHub.transform, new Vector3(-5.15f, 0.225f, 0f), new Vector3(0.65f, 0.07f, 0.41f), mats["SupplyGold"], false);
            CreateBox("Tip1B", mainHub.transform, new Vector3(5.15f, 0.225f, 0f), new Vector3(0.65f, 0.07f, 0.41f), mats["SupplyGold"], false);
            CreateBox("Tip2A", mainHub.transform, new Vector3(0f, 0.225f, -5.15f), new Vector3(0.41f, 0.07f, 0.65f), mats["SupplyGold"], false);
            CreateBox("Tip2B", mainHub.transform, new Vector3(0f, 0.225f, 5.15f), new Vector3(0.41f, 0.07f, 0.65f), mats["SupplyGold"], false);

            // 4-Blade Tail Rotor
            GameObject tailHub = new GameObject("TailRotorHub");
            tailHub.transform.SetParent(heli.transform, false);
            tailHub.transform.localPosition = new Vector3(0.26f, 0.98f, -6.55f);
            CreateBox("TailBladeA", tailHub.transform, Vector3.zero, new Vector3(0.06f, 2.05f, 0.18f), mats["Tire"], false);
            CreateBox("TailBladeB", tailHub.transform, Vector3.zero, new Vector3(0.06f, 0.18f, 2.05f), mats["Tire"], false);

            // Belly Anti-Collision Strobe Beacon + Real Sweeping 3D Rescue Searchlight!
            GameObject navBeacon = CreateSphere("NavBeacon", heli.transform, new Vector3(0f, -0.98f, 0f), new Vector3(0.36f, 0.36f, 0.36f), mats["EmergencyRed"], false);
            CreateSphere("WingLight_L", heli.transform, new Vector3(-1.24f, 0.28f, -5.45f), new Vector3(0.22f, 0.22f, 0.22f), mats["EmergencyRed"], false);
            CreateSphere("WingLight_R", heli.transform, new Vector3(1.24f, 0.28f, -5.45f), new Vector3(0.22f, 0.22f, 0.22f), mats["SafeGreen"], false);

            GameObject searchObj = new GameObject("Rescue_Searchlight");
            searchObj.transform.SetParent(heli.transform, false);
            searchObj.transform.localPosition = new Vector3(0f, -0.95f, 2.15f);
            searchObj.transform.localRotation = Quaternion.Euler(72f, 0f, 0f);
            Light searchSpot = searchObj.AddComponent<Light>();
            searchSpot.type = LightType.Spot;
            searchSpot.color = new Color(1f, 0.98f, 0.88f);
            searchSpot.intensity = 42f;
            searchSpot.range = 65f;
            searchSpot.spotAngle = 42f;
            searchSpot.enabled = false;

            // Soft 3D Spatialized Rotor Loop Audio (starts silent on Helipad, ramps up on Quake Takeoff!)
            AudioClip heliClip = LoadAudio("SFX_HelicopterLoop.wav");
            if (heliClip != null)
            {
                AudioSource src = heli.AddComponent<AudioSource>();
                src.clip = heliClip;
                src.loop = true;
                src.playOnAwake = false;
                src.spatialBlend = 0.85f;
                src.minDistance = 12f;
                src.maxDistance = 85f;
                src.volume = 0.34f;
            }

            RescueHelicopter rh = heli.AddComponent<RescueHelicopter>();
            rh.mainRotor = mainHub.transform;
            rh.tailRotor = tailHub.transform;
            rh.searchLight = searchSpot;
            rh.bellyBeaconRenderer = navBeacon.GetComponent<Renderer>();
        }

        private static void BuildBarangayClinic(Transform parent, Vector3 pos)
        {
            GameObject clinic = new GameObject("Barangay_Health_Clinic");
            clinic.transform.SetParent(parent);
            clinic.transform.position = pos;

            CreateBox("Clinic_Base", clinic.transform, new Vector3(0f, 0.2f, 0f), new Vector3(15f, 0.4f, 11f), mats["Sidewalk"]);
            CreateBox("Clinic_Body", clinic.transform, new Vector3(0f, 3.2f, 0f), new Vector3(14f, 6.0f, 10f), mats["White"]);
            CreateBox("Clinic_TealBand", clinic.transform, new Vector3(0f, 3.2f, 0f), new Vector3(14.2f, 0.45f, 10.2f), mats["ShirtTeal"]);
            CreateBox("Clinic_Roof", clinic.transform, new Vector3(0f, 6.35f, 0f), new Vector3(14.8f, 0.35f, 10.8f), mats["SchoolTrim"]);
            CreateBox("Clinic_Awning", clinic.transform, new Vector3(0f, 2.85f, -5.8f), new Vector3(5.2f, 0.25f, 2.0f), mats["ShirtTeal"]);
            CreateBox("Clinic_Door", clinic.transform, new Vector3(0f, 1.35f, -5.06f), new Vector3(2.4f, 2.4f, 0.12f), mats["Glass"]);

            // Big Red Cross Emblem on Facade + Upper Clinic Windows, Wheelchair Ramp & 24/7 Sign!
            CreateBox("Cross_V", clinic.transform, new Vector3(0f, 4.75f, -5.08f), new Vector3(0.45f, 1.55f, 0.08f), mats["FirstAidRed"], false);
            CreateBox("Cross_H", clinic.transform, new Vector3(0f, 4.75f, -5.08f), new Vector3(1.55f, 0.45f, 0.08f), mats["FirstAidRed"], false);
            CreateBox("WinL", clinic.transform, new Vector3(-4.2f, 2.0f, -5.06f), new Vector3(2.6f, 1.4f, 0.1f), mats["Glass"], false);
            CreateBox("WinR", clinic.transform, new Vector3(4.2f, 2.0f, -5.06f), new Vector3(2.6f, 1.4f, 0.1f), mats["Glass"], false);
            CreateBox("WinUpL", clinic.transform, new Vector3(-4.2f, 4.75f, -5.06f), new Vector3(2.6f, 1.3f, 0.1f), mats["Glass"], false);
            CreateBox("WinUpR", clinic.transform, new Vector3(4.2f, 4.75f, -5.06f), new Vector3(2.6f, 1.3f, 0.1f), mats["Glass"], false);
            CreateBox("ClinicRamp", clinic.transform, new Vector3(2.2f, 0.14f, -6.1f), new Vector3(2.8f, 0.20f, 1.4f), mats["Sidewalk"]);
            CreateBox("ClinicRampRail", clinic.transform, new Vector3(3.55f, 0.72f, -6.1f), new Vector3(0.08f, 0.85f, 1.4f), mats["SilverMetal"], false);
            CreateBox("Clinic247Sign", clinic.transform, new Vector3(5.2f, 3.35f, -5.12f), new Vector3(2.4f, 0.56f, 0.12f), mats["FirstAidRed"], false);
            CreateWorldLabel(clinic.transform, "24/7 ER", new Vector3(5.2f, 3.36f, -5.22f), Vector3.zero, Color.white, 16);
            CreateWorldLabel(clinic.transform, "COMMUNITY HEALTH CLINIC", new Vector3(0f, 3.35f, -5.2f), Vector3.zero, Color.white, 28);

            // Interactive Clinic First-Aid Bandage Refill Station
            GameObject clinicAid = new GameObject("Clinic_FirstAid_Station");
            clinicAid.transform.SetParent(clinic.transform, false);
            clinicAid.transform.localPosition = new Vector3(-3.0f, 0.9f, -6.2f);
            CreateBox("AidCrate", clinicAid.transform, new Vector3(0f, -0.45f, 0f), new Vector3(0.9f, 0.6f, 0.7f), mats["FirstAidRed"]);
            BoxCollider caCol = clinicAid.AddComponent<BoxCollider>();
            caCol.isTrigger = true;
            caCol.size = new Vector3(2.2f, 2.0f, 2.2f);
            ReliefRefillStation caRefill = clinicAid.AddComponent<ReliefRefillStation>();
            caRefill.stationName = "Health Clinic First-Aid Station";
            caRefill.refillsWater = false; caRefill.refillsFood = false; caRefill.refillsBandages = true; caRefill.healsWounds = true;
            CreateWorldLabel(clinicAid.transform, "[E] BANDAGES & WOUND CARE", new Vector3(0f, 0.85f, 0f), Vector3.zero, new Color(1f, 0.52f, 0.52f), 19, true);
        }

        private static void BuildCornerStore(Transform parent, Vector3 pos)
        {
            GameObject store = new GameObject("Corner_Store_SafeMart");
            store.transform.SetParent(parent);
            store.transform.position = pos;

            CreateBox("Store_Base", store.transform, new Vector3(0f, 0.15f, 0f), new Vector3(10.5f, 0.3f, 8.2f), mats["Sidewalk"]);
            CreateBox("Store_Body", store.transform, new Vector3(0f, 2.1f, 0f), new Vector3(9.8f, 3.8f, 7.6f), mats["WallTerracotta"]);
            CreateBox("Store_Roof", store.transform, new Vector3(0f, 4.15f, 0f), new Vector3(10.3f, 0.35f, 8.1f), mats["SchoolTrim"]);
            CreateBox("Store_Awning", store.transform, new Vector3(0f, 2.9f, 4.4f), new Vector3(9.4f, 0.25f, 1.6f), mats["FirstAidRed"]);
            CreateBox("Store_Glass", store.transform, new Vector3(0f, 1.5f, 3.84f), new Vector3(7.6f, 2.2f, 0.10f), mats["Glass"], false);
            CreateBox("SignBar", store.transform, new Vector3(0f, 3.55f, 3.88f), new Vector3(8.8f, 0.82f, 0.14f), mats["SafeGreen"], false);
            CreateWorldLabel(store.transform, "ALING ROSA SARI-SARI & SAFE-MART", new Vector3(0f, 3.55f, 3.98f), new Vector3(0f, 180f, 0f), Color.white, 22);

            // Authentic Filipino Sari-Sari Store Counter, Hanging Snack Sachets, Monoblock Stools & Ice Chest!
            CreateBox("SariCounterLedge", store.transform, new Vector3(-1.8f, 1.02f, 4.18f), new Vector3(3.8f, 0.16f, 0.56f), mats["OakWood"]);
            Material[] sachetMats = { mats["SupplyGold"], mats["FirstAidRed"], mats["ShirtBlue"], mats["SafeGreen"], mats["GoBagOrange"] };
            for (int sn = 0; sn < 5; sn++)
                CreateBox($"SnackSachet_{sn}", store.transform, new Vector3(-3.0f + sn * 0.62f, 2.25f, 3.92f), new Vector3(0.32f, 0.46f, 0.06f), sachetMats[sn], false);
            CreateBox("IceCoolerChest", store.transform, new Vector3(-4.2f, 0.55f, 4.45f), new Vector3(1.1f, 0.68f, 0.72f), mats["ShirtBlue"]);
            CreateBox("IceCoolerLid", store.transform, new Vector3(-4.2f, 0.92f, 4.45f), new Vector3(1.16f, 0.10f, 0.78f), mats["White"], false);
            // Red & Blue Monoblock Stools + Shaded Patio Table outside the Sari-Sari Store!
            CreateCylinder("SariTable", store.transform, new Vector3(-1.4f, 0.72f, 5.45f), new Vector3(1.15f, 0.08f, 1.15f), mats["White"], false);
            CreateCylinder("SariTableLeg", store.transform, new Vector3(-1.4f, 0.36f, 5.45f), new Vector3(0.14f, 0.36f, 0.14f), mats["White"], false);
            CreateBox("MonoblockStool_1", store.transform, new Vector3(-2.3f, 0.42f, 5.45f), new Vector3(0.45f, 0.46f, 0.45f), mats["CarRed"], false);
            CreateBox("MonoblockStool_2", store.transform, new Vector3(-0.5f, 0.42f, 5.45f), new Vector3(0.45f, 0.46f, 0.45f), mats["ShirtBlue"], false);

            // Vending Machine on front porch (Interactive Water & Snacks Refill!)
            GameObject vend = CreateBox("VendingMachine", store.transform, new Vector3(4.1f, 1.0f, 4.1f), new Vector3(0.95f, 1.85f, 0.72f), mats["CarRed"]);
            CreateBox("VendingGlow", store.transform, new Vector3(4.1f, 1.15f, 4.48f), new Vector3(0.70f, 1.1f, 0.04f), mats["LampGlow"], false);
            BoxCollider vCol = vend.AddComponent<BoxCollider>();
            vCol.isTrigger = true;
            vCol.size = new Vector3(2.6f, 1.5f, 3.2f);
            ReliefRefillStation vRefill = vend.AddComponent<ReliefRefillStation>();
            vRefill.stationName = "Safe-Mart Water & Food";
            vRefill.refillsWater = true; vRefill.refillsFood = true; vRefill.refillsBandages = false;
            CreateWorldLabel(store.transform, "[E] WATER & SNACKS", new Vector3(4.1f, 2.35f, 4.4f), Vector3.zero, new Color(0.55f, 0.96f, 1f), 18, true);
        }

        private static void BuildSchoolPlayground(Transform parent, Vector3 pos)
        {
            GameObject pg = new GameObject("School_Playground");
            pg.transform.SetParent(parent);
            pg.transform.position = pos;

            CreateBox("Playground_Pad", pg.transform, new Vector3(0f, 0.06f, 0f), new Vector3(10.5f, 0.12f, 8.5f), mats["WallCream"]);

            // Swing Set Frame + 2 Swaying Swings
            CreateCylinder("SwingPostL", pg.transform, new Vector3(-2.6f, 1.45f, 0f), new Vector3(0.14f, 1.45f, 0.14f), mats["CarRed"]);
            CreateCylinder("SwingPostR", pg.transform, new Vector3(0.6f, 1.45f, 0f), new Vector3(0.14f, 1.45f, 0.14f), mats["CarRed"]);
            CreateCylinder("SwingTopBar", pg.transform, new Vector3(-1.0f, 2.9f, 0f), new Vector3(0.14f, 1.75f, 0.14f), mats["SupplyGold"]).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);

            for (int i = 0; i < 2; i++)
            {
                GameObject sw = new GameObject($"Swing_{i + 1}");
                sw.transform.SetParent(pg.transform, false);
                sw.transform.localPosition = new Vector3(-1.8f + i * 1.6f, 2.85f, 0f);
                CreateBox("ChainL", sw.transform, new Vector3(-0.3f, -1.0f, 0f), new Vector3(0.04f, 2.0f, 0.04f), mats["SilverMetal"], false);
                CreateBox("ChainR", sw.transform, new Vector3(0.3f, -1.0f, 0f), new Vector3(0.04f, 2.0f, 0.04f), mats["SilverMetal"], false);
                CreateBox("Seat", sw.transform, new Vector3(0f, -2.0f, 0f), new Vector3(0.75f, 0.08f, 0.32f), mats["SchoolTrim"], false);
                ShakeableObject sh = sw.AddComponent<ShakeableObject>();
                sh.motionType = ShakeMotionType.Sway;
                sh.rotationAmplitude = 26f;
                sh.frequency = 7f;
            }

            // Colorful Playground Slide
            CreateBox("SlidePlatform", pg.transform, new Vector3(3.0f, 1.0f, -1.5f), new Vector3(1.2f, 2.0f, 1.2f), mats["ShirtBlue"]);
            GameObject chute = CreateBox("SlideChute", pg.transform, new Vector3(3.0f, 1.0f, 0.6f), new Vector3(0.95f, 0.12f, 3.6f), mats["SupplyGold"]);
            chute.transform.localRotation = Quaternion.Euler(32f, 0f, 0f);
        }

        private static void BuildTownFountainPlaza(Transform parent, Vector3 pos)
        {
            GameObject plaza = new GameObject("Town_Fountain_Plaza");
            plaza.transform.SetParent(parent);
            plaza.transform.position = pos;

            CreateBox("Plaza_Floor", plaza.transform, new Vector3(0f, 0.06f, 0f), new Vector3(14f, 0.12f, 14f), mats["Sidewalk"]);
            CreateCylinder("Fountain_Basin", plaza.transform, new Vector3(0f, 0.45f, 0f), new Vector3(4.6f, 0.45f, 4.6f), mats["White"]);
            CreateCylinder("Fountain_Water", plaza.transform, new Vector3(0f, 0.72f, 0f), new Vector3(4.1f, 0.20f, 4.1f), mats["WaterBlue"], false);
            CreateCylinder("Fountain_Pillar", plaza.transform, new Vector3(0f, 1.45f, 0f), new Vector3(0.65f, 1.1f, 0.65f), mats["White"]);
            CreateCylinder("Fountain_TopBowl", plaza.transform, new Vector3(0f, 2.25f, 0f), new Vector3(1.9f, 0.18f, 1.9f), mats["White"]);

            // Water Spray Particles
            GameObject spray = new GameObject("Fountain_Spray");
            spray.transform.SetParent(plaza.transform, false);
            spray.transform.localPosition = new Vector3(0f, 2.45f, 0f);
            ParticleSystem ps = spray.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = true; main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2.4f, 3.6f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.26f);
            main.startColor = new Color(0.65f, 0.90f, 1f, 0.75f);
            main.gravityModifier = 0.85f;
            var em = ps.emission; em.rateOverTime = 24f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 26f; sh.radius = 0.15f;
            spray.GetComponent<ParticleSystemRenderer>().sharedMaterial = mats["ParticleSoft"];

            BuildParkBench(plaza.transform, new Vector3(-4.8f, 0.12f, 0f), 90f);
            BuildParkBench(plaza.transform, new Vector3(4.8f, 0.12f, 0f), -90f);
            BuildParkBench(plaza.transform, new Vector3(0f, 0.12f, -5.2f), 0f);
            BuildParkBench(plaza.transform, new Vector3(0f, 0.12f, 5.2f), 180f);

            // Checkered Plaza Accent Stones + 4 Corner Flower Planters & Vintage Globe Park Lamps!
            Vector3[] plazaCorners = { new Vector3(-5.8f, 0.12f, -5.8f), new Vector3(5.8f, 0.12f, -5.8f), new Vector3(-5.8f, 0.12f, 5.8f), new Vector3(5.8f, 0.12f, 5.8f) };
            for (int pc = 0; pc < plazaCorners.Length; pc++)
            {
                Vector3 c = plazaCorners[pc];
                CreateBox($"PlazaPlanter_{pc}", plaza.transform, c + new Vector3(0f, 0.32f, 0f), new Vector3(1.55f, 0.52f, 1.55f), mats["Brick"], false);
                CreateSphere($"PlazaBush_{pc}", plaza.transform, c + new Vector3(0f, 0.78f, 0f), new Vector3(1.35f, 0.65f, 1.35f), mats["Foliage2"], false);
                CreateSphere($"PlazaFlower_{pc}", plaza.transform, c + new Vector3(0f, 1.05f, 0f), new Vector3(0.55f, 0.30f, 0.55f), (pc % 2 == 0) ? mats["FlowerPink"] : mats["SupplyGold"], false);
                CreateCylinder($"PlazaLampPost_{pc}", plaza.transform, c + new Vector3(0f, 1.85f, 0f), new Vector3(0.12f, 1.75f, 0.12f), mats["ShoeDark"], false);
                CreateSphere($"PlazaLampGlobe_{pc}", plaza.transform, c + new Vector3(0f, 3.68f, 0f), new Vector3(0.46f, 0.46f, 0.46f), mats["LampGlow"], false);
            }

            // Community Barangay DRRM Bulletin & Hazard Map Board on South-West Edge of Plaza!
            CreateCylinder("BoardPostL", plaza.transform, new Vector3(-3.4f, 1.25f, -6.5f), new Vector3(0.10f, 1.25f, 0.10f), mats["DarkWood"], false);
            CreateCylinder("BoardPostR", plaza.transform, new Vector3(-1.0f, 1.25f, -6.5f), new Vector3(0.10f, 1.25f, 0.10f), mats["DarkWood"], false);
            CreateBox("BulletinFrame", plaza.transform, new Vector3(-2.2f, 1.85f, -6.5f), new Vector3(2.65f, 1.45f, 0.14f), mats["SchoolTrim"], false);
            CreateBox("BulletinFace", plaza.transform, new Vector3(-2.2f, 1.85f, -6.58f), new Vector3(2.38f, 1.18f, 0.04f), mats["White"], false);
            CreateBox("BulletinRoof", plaza.transform, new Vector3(-2.2f, 2.70f, -6.5f), new Vector3(2.95f, 0.16f, 0.75f), mats["Roof"], false);
            CreateWorldLabel(plaza.transform, "BARANGAY SAN ISIDRO\nDRRM EVACUATION MAP\nSAFE ZONE -> SOUTH-EAST", new Vector3(-2.2f, 1.88f, -6.64f), Vector3.zero, new Color(0.06f, 0.22f, 0.42f), 13);
        }

        private static void BuildBarangayHall(Transform parent, Vector3 pos)
        {
            GameObject hall = new GameObject("Barangay_Hall_DRRM_Command");
            hall.transform.SetParent(parent);
            hall.transform.position = pos;

            CreateBox("Hall_Base", hall.transform, new Vector3(0f, 0.25f, 0f), new Vector3(22f, 0.5f, 14f), mats["Sidewalk"]);
            CreateBox("Hall_Body", hall.transform, new Vector3(0f, 3.8f, 0f), new Vector3(20f, 6.8f, 12f), mats["WallCream"]);
            CreateBox("Hall_Trim", hall.transform, new Vector3(0f, 3.8f, 0f), new Vector3(20.3f, 0.45f, 12.3f), mats["SchoolTrim"]);
            GameObject roof = CreateMeshObject("Hall_Roof", hall.transform, gableRoofMesh, mats["Roof"],
                new Vector3(0f, 7.2f, 0f), new Vector3(21.5f, 2.5f, 13.5f), Vector3.zero);
            roof.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);

            // Grand Civic Entrance Columns facing South (-Z toward North Civic Ave)
            CreateBox("Portico_Roof", hall.transform, new Vector3(0f, 3.9f, -7.2f), new Vector3(8.5f, 0.35f, 2.8f), mats["SchoolTrim"]);
            for (int i = -1; i <= 1; i++)
                CreateCylinder($"Column_{i}", hall.transform, new Vector3(i * 3.4f, 2.0f, -8.2f), new Vector3(0.42f, 1.9f, 0.42f), mats["White"]);

            CreateBox("Hall_Doors", hall.transform, new Vector3(0f, 1.6f, -6.06f), new Vector3(3.2f, 2.8f, 0.14f), mats["OakWood"]);
            // Framed Upper & Lower Civic Windows + Gold Seal Plaque!
            for (int hw = -1; hw <= 1; hw += 2)
            {
                CreateBox($"HallWinLow_{hw}", hall.transform, new Vector3(hw * 6.4f, 1.9f, -6.06f), new Vector3(2.8f, 1.6f, 0.12f), mats["Glass"], false);
                CreateBox($"HallWinUp_{hw}", hall.transform, new Vector3(hw * 6.4f, 5.2f, -6.06f), new Vector3(2.8f, 1.6f, 0.12f), mats["Glass"], false);
                CreateBox($"HallTrimUp_{hw}", hall.transform, new Vector3(hw * 6.4f, 4.35f, -6.12f), new Vector3(3.1f, 0.14f, 0.24f), mats["White"], false);
            }
            CreateBox("Hall_Sign", hall.transform, new Vector3(0f, 5.2f, -6.12f), new Vector3(11.5f, 1.1f, 0.16f), mats["SchoolTrim"], false);
            CreateWorldLabel(hall.transform, "BARANGAY HALL — DRRM COMMAND", new Vector3(0f, 5.2f, -6.24f), Vector3.zero, Color.white, 32);

            CreateCylinder("Hall_Flagpole", hall.transform, new Vector3(-8.5f, 4.5f, -9.2f), new Vector3(0.14f, 4.5f, 0.14f), mats["SilverMetal"]);
            GameObject hallFlag = CreateMeshObject("Hall_Flag", hall.transform, doubleSidedFlagMesh, mats["PhilippineFlag"],
                new Vector3(-8.44f, 8.2f, -9.2f), new Vector3(1.9f, 0.95f, 1f), Vector3.zero, false);
            hallFlag.AddComponent<FlagWaveAnimator>();
        }

        private static void BuildFireStation(Transform parent, Vector3 pos)
        {
            GameObject fs = new GameObject("Community_Fire_Station");
            fs.transform.SetParent(parent);
            fs.transform.position = pos;

            CreateBox("FS_Pad", fs.transform, new Vector3(0f, 0.15f, 0f), new Vector3(20f, 0.3f, 14f), mats["Sidewalk"]);
            CreateBox("FS_Body", fs.transform, new Vector3(0f, 3.4f, 0f), new Vector3(18.5f, 6.4f, 12f), mats["FirstAidRed"]);
            CreateBox("FS_WhiteBand", fs.transform, new Vector3(0f, 3.6f, 0f), new Vector3(18.7f, 0.5f, 12.2f), mats["White"], false);
            CreateBox("FS_Roof", fs.transform, new Vector3(0f, 6.75f, 0f), new Vector3(19.2f, 0.35f, 12.8f), mats["Metal"]);

            // Dual Ribbed Garage Bay Doors, Upper Firehouse Windows, Emergency Bay Lights & Golden BFP Crest!
            CreateBox("BayDoorL", fs.transform, new Vector3(-4.2f, 2.0f, -6.06f), new Vector3(4.6f, 3.6f, 0.14f), mats["SilverMetal"]);
            CreateBox("BayDoorR", fs.transform, new Vector3(4.2f, 2.0f, -6.06f), new Vector3(4.6f, 3.6f, 0.14f), mats["SilverMetal"]);
            for (int rb = 0; rb < 4; rb++)
            {
                float rby = 0.75f + rb * 0.80f;
                CreateBox($"BayRibL_{rb}", fs.transform, new Vector3(-4.2f, rby, -6.14f), new Vector3(4.4f, 0.06f, 0.04f), mats["ShoeDark"], false);
                CreateBox($"BayRibR_{rb}", fs.transform, new Vector3(4.2f, rby, -6.14f), new Vector3(4.4f, 0.06f, 0.04f), mats["ShoeDark"], false);
            }
            CreateSphere("BayLightL", fs.transform, new Vector3(-4.2f, 4.15f, -6.16f), new Vector3(0.36f, 0.36f, 0.22f), mats["EmergencyRed"], false);
            CreateSphere("BayLightR", fs.transform, new Vector3(4.2f, 4.15f, -6.16f), new Vector3(0.36f, 0.36f, 0.22f), mats["EmergencyRed"], false);
            CreateBox("FS_WinUpL", fs.transform, new Vector3(-7.4f, 5.1f, -6.06f), new Vector3(2.2f, 1.3f, 0.12f), mats["Glass"], false);
            CreateBox("FS_WinUpR", fs.transform, new Vector3(7.4f, 5.1f, -6.06f), new Vector3(2.2f, 1.3f, 0.12f), mats["Glass"], false);
            CreateBox("FS_Tower", fs.transform, new Vector3(7.5f, 8.5f, 3.5f), new Vector3(3.2f, 4.2f, 3.2f), mats["Brick"]);
            CreateBox("FS_TowerWin", fs.transform, new Vector3(7.5f, 9.1f, 1.88f), new Vector3(1.4f, 1.4f, 0.10f), mats["Glass"], false);
            CreateSphere("FS_Beacon", fs.transform, new Vector3(7.5f, 10.9f, 3.5f), new Vector3(0.75f, 0.75f, 0.75f), mats["EmergencyRed"], false);

            CreateBox("FS_Sign", fs.transform, new Vector3(0f, 5.2f, -6.12f), new Vector3(11.0f, 1.0f, 0.16f), mats["White"], false);
            CreateWorldLabel(fs.transform, "BARANGAY FIRE STATION 1", new Vector3(0f, 5.2f, -6.24f), Vector3.zero, new Color(0.85f, 0.12f, 0.12f), 32);
        }

        private static void BuildPublicMarket(Transform parent, Vector3 pos, bool includeHazard)
        {
            GameObject mkt = new GameObject("Barangay_Public_Market");
            mkt.transform.SetParent(parent);
            mkt.transform.position = pos;

            CreateBox("Market_Floor", mkt.transform, new Vector3(0f, 0.12f, 0f), new Vector3(24f, 0.24f, 18f), mats["Sidewalk"]);
            // Open Pavilion Pillars & Gable Roof
            Vector3[] pillars =
            {
                new Vector3(-10.5f, 2.4f, -7.5f), new Vector3(0f, 2.4f, -7.5f), new Vector3(10.5f, 2.4f, -7.5f),
                new Vector3(-10.5f, 2.4f, 7.5f),  new Vector3(0f, 2.4f, 7.5f),  new Vector3(10.5f, 2.4f, 7.5f)
            };
            for (int i = 0; i < pillars.Length; i++)
                CreateBox($"MktPillar_{i}", mkt.transform, pillars[i], new Vector3(0.45f, 4.8f, 0.45f), mats["SchoolTrim"]);

            GameObject roof = CreateMeshObject("Market_Roof", mkt.transform, gableRoofMesh, mats["Roof"],
                new Vector3(0f, 4.8f, 0f), new Vector3(25.2f, 2.8f, 19.2f), Vector3.zero);
            roof.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);

            // 6 Colorful Labeled Filipino Public Market Vendor Stalls + Overhead Market String Lamps!
            Material[] stallColors = { mats["ShirtCoral"], mats["ShirtGreen"], mats["ShirtYellow"], mats["ShirtBlue"], mats["GoBagOrange"], mats["ShirtTeal"] };
            string[] mktLabels = { "PRUTAS / FRUITS", "ISDA / SEAFOOD", "GULAY / VEGGIES", "KARNE / MEAT", "BIGAS / RICE", "KAKANIN & BREAD" };
            for (int i = 0; i < 6; i++)
            {
                float x = -7.2f + (i % 3) * 7.2f;
                float z = i < 3 ? -3.2f : 3.2f;
                CreateBox($"StallCounter_{i}", mkt.transform, new Vector3(x, 0.55f, z), new Vector3(4.2f, 0.9f, 1.6f), mats["OakWood"]);
                CreateBox($"StallAwning_{i}", mkt.transform, new Vector3(x, 2.35f, z), new Vector3(4.5f, 0.16f, 2.2f), stallColors[i], false);
                CreateBox($"ProduceCrateA_{i}", mkt.transform, new Vector3(x - 1.1f, 1.18f, z), new Vector3(0.88f, 0.42f, 0.72f), stallColors[(i + 2) % 6], false);
                CreateBox($"ProduceCrateB_{i}", mkt.transform, new Vector3(x + 0.2f, 1.18f, z), new Vector3(0.88f, 0.42f, 0.72f), stallColors[(i + 4) % 6], false);
                CreateCylinder($"MarketLamp_{i}", mkt.transform, new Vector3(x, 4.35f, z), new Vector3(0.45f, 0.18f, 0.45f), mats["LampGlow"], false);
                CreateWorldLabel(mkt.transform, mktLabels[i], new Vector3(x, 2.55f, z + (i < 3 ? 1.15f : -1.15f)), new Vector3(0f, i < 3 ? 180f : 0f, 0f), Color.white, 13);
            }

            // Cracked Market Entrance Archway on East side facing West Market St (+X)
            CreateBox("Market_ArchSign", mkt.transform, new Vector3(11.8f, 4.4f, 0f), new Vector3(0.22f, 1.1f, 10.5f), mats["SafeGreen"]);
            CreateWorldLabel(mkt.transform, "BARANGAY PUBLIC MARKET", new Vector3(12.05f, 4.4f, 0f), new Vector3(0f, -90f, 0f), Color.white, 30);

            if (includeHazard)
            {
                CreateBox("ArchCrackRubble", mkt.transform, new Vector3(12.5f, 0.35f, 4.5f), new Vector3(1.1f, 0.7f, 0.9f), mats["Rubble"]).transform.localRotation = Quaternion.Euler(14f, 22f, -9f);
                CreateDustParticles("MarketArch_Dust", mkt.transform, new Vector3(11.5f, 3.5f, 5.2f), new Vector3(2.2f, 0.8f, 3.2f), new Color(0.75f, 0.72f, 0.65f, 0.45f), 10f, true);
            }
        }

        private static void BuildBasketballCourt(Transform parent, Vector3 pos)
        {
            GameObject ct = new GameObject("Community_Basketball_Court");
            ct.transform.SetParent(parent);
            ct.transform.position = pos;

            CreateBox("Court_Concrete", ct.transform, new Vector3(0f, 0.08f, 0f), new Vector3(24f, 0.16f, 16f), mats["Sidewalk"]);
            CreateBox("Court_PaintBlue", ct.transform, new Vector3(0f, 0.17f, 0f), new Vector3(21f, 0.03f, 13f), mats["ShirtBlue"], false);
            CreateBox("Court_KeyL", ct.transform, new Vector3(-7.6f, 0.19f, 0f), new Vector3(4.6f, 0.02f, 4.2f), mats["CarRed"], false);
            CreateBox("Court_KeyR", ct.transform, new Vector3(7.6f, 0.19f, 0f), new Vector3(4.6f, 0.02f, 4.2f), mats["CarRed"], false);
            CreateCylinder("CenterCircle", ct.transform, new Vector3(0f, 0.19f, 0f), new Vector3(3.2f, 0.01f, 3.2f), mats["White"], false);

            // 2 Basketball Hoops (Left & Right — wired with playable BasketballHoopTarget!)
            BasketballHoopTarget[] ctHoops = new BasketballHoopTarget[2];
            int cIdx = 0;
            for (int side = -1; side <= 1; side += 2)
            {
                CreateCylinder($"HoopPost_{side}", ct.transform, new Vector3(side * 10.6f, 1.8f, 0f), new Vector3(0.20f, 1.8f, 0.20f), mats["Metal"]);
                CreateBox($"Backboard_{side}", ct.transform, new Vector3(side * 9.9f, 3.4f, 0f), new Vector3(0.10f, 1.35f, 2.0f), mats["White"], false);
                GameObject rim = CreateBox($"Rim_{side}", ct.transform, new Vector3(side * 9.45f, 3.05f, 0f), new Vector3(0.65f, 0.07f, 0.65f), mats["GoBagOrange"], false);
                GameObject net = CreateCylinder($"Net_{side}", ct.transform, new Vector3(side * 9.45f, 2.78f, 0f), new Vector3(0.44f, 0.24f, 0.44f), mats["White"], false);
                BasketballHoopTarget hoop = rim.AddComponent<BasketballHoopTarget>();
                hoop.rimCenter = rim.transform;
                hoop.netTransform = net.transform;
                hoop.courtForward = new Vector3(-side, 0f, 0f);
                hoop.scoreboardTitle = "BRGY. SAN ISIDRO COURT";
                hoop.homeScore = 84;
                hoop.guestScore = 82;
                ctHoops[cIdx++] = hoop;
            }

            // Bleachers along North edge + Real Steel Covered Court Canopy Roof, Floodlights, Digital Scoreboard & Playable Basketball!
            CreateBox("Bleacher_1", ct.transform, new Vector3(0f, 0.45f, 7.2f), new Vector3(14f, 0.4f, 0.8f), mats["OakWood"]);
            CreateBox("Bleacher_2", ct.transform, new Vector3(0f, 0.90f, 8.0f), new Vector3(14f, 0.4f, 0.8f), mats["OakWood"]);
            CreateBox("PlayerBench_S", ct.transform, new Vector3(0f, 0.44f, -7.2f), new Vector3(8.5f, 0.36f, 0.65f), mats["SafeGreen"]);
            BuildPlayableBasketball("Basketball", ct.transform, new Vector3(0f, 0.36f, 0f), pos.y + 0.36f);

            // 6 Steel Roof Columns + Steel-Trussed Barangay Covered Court Canopy!
            float[] colX = { -11.4f, 0f, 11.4f };
            float[] colZ = { -7.6f, 7.6f };
            for (int ix = 0; ix < colX.Length; ix++)
            {
                for (int iz = 0; iz < colZ.Length; iz++)
                    CreateCylinder($"CourtRoofCol_{ix}_{iz}", ct.transform, new Vector3(colX[ix], 3.4f, colZ[iz]), new Vector3(0.32f, 3.4f, 0.32f), mats["SchoolTrim"]);
            }
            GameObject ctRoof = CreateMeshObject("Court_CoveredRoof", ct.transform, gableRoofMesh, mats["SafeGreen"],
                new Vector3(0f, 6.8f, 0f), new Vector3(25.2f, 2.8f, 17.6f), Vector3.zero, false);
            ctRoof.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            for (int fl = -1; fl <= 1; fl++)
                CreateBox($"CourtFloodlight_{fl}", ct.transform, new Vector3(fl * 7.2f, 6.6f, 0f), new Vector3(1.6f, 0.16f, 0.75f), mats["LampGlow"], false);

            // Electronic Barangay League Scoreboard!
            CreateBox("CourtScoreboard", ct.transform, new Vector3(0f, 5.2f, 7.8f), new Vector3(5.6f, 1.4f, 0.22f), mats["ShoeDark"], false);
            TextMesh ctScore = CreateWorldLabel(ct.transform, "BRGY. SAN ISIDRO COURT\nHOME 84  •  GUEST 82", new Vector3(0f, 5.22f, 7.64f), Vector3.zero, new Color(1f, 0.88f, 0.28f), 19);
            for (int hi = 0; hi < ctHoops.Length; hi++)
            {
                if (ctHoops[hi] != null) ctHoops[hi].scoreboardText = ctScore;
            }
        }

        private static GameObject BuildPlayableBasketball(string objName, Transform parent, Vector3 localPos, float courtFloorWorldY)
        {
            GameObject root = new GameObject(objName);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localPos;

            // Detailed Orange Basketball with Black Cross Seams
            CreateSphere("BallSphere", root.transform, Vector3.zero, new Vector3(0.32f, 0.32f, 0.32f), mats["GoBagOrange"], false);
            CreateCylinder("BallSeamH", root.transform, Vector3.zero, new Vector3(0.33f, 0.012f, 0.33f), mats["ShoeDark"], false);
            CreateCylinder("BallSeamV", root.transform, Vector3.zero, new Vector3(0.33f, 0.012f, 0.33f), mats["ShoeDark"], false).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);

            GameObject beacon = CreateMeshObject("Ball_Beacon", root.transform, ringMesh, mats["SupplyGold"],
                new Vector3(0f, -0.14f, 0f), new Vector3(0.65f, 1f, 0.65f), Vector3.zero, false);
            TextMesh lbl = CreateWorldLabel(root.transform, "BASKETBALL\n[E] PICK UP & SHOOT", new Vector3(0f, 0.62f, 0f), Vector3.zero, new Color(1f, 0.90f, 0.34f), 20, true);

            SphereCollider col = root.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = 0.85f;

            InteractiveBasketball bb = root.AddComponent<InteractiveBasketball>();
            bb.courtFloorY = courtFloorWorldY;
            bb.ballRadius = 0.16f;
            bb.pickupBeacon = beacon;
            bb.worldLabel = lbl != null ? lbl.gameObject : null;
            return root;
        }

        private static void BuildCommunityChapel(Transform parent, Vector3 pos)
        {
            GameObject ch = new GameObject("Community_Chapel");
            ch.transform.SetParent(parent);
            ch.transform.position = pos;

            CreateBox("Chapel_Base", ch.transform, new Vector3(0f, 0.25f, 0f), new Vector3(15f, 0.5f, 18f), mats["Sidewalk"]);
            CreateBox("Chapel_Body", ch.transform, new Vector3(0f, 3.5f, 0f), new Vector3(13.5f, 6.2f, 16f), mats["White"]);
            GameObject roof = CreateMeshObject("Chapel_Roof", ch.transform, gableRoofMesh, mats["Roof"],
                new Vector3(0f, 6.6f, 0f), new Vector3(14.5f, 3.0f, 17.2f), Vector3.zero);
            roof.transform.localRotation = Quaternion.identity;

            // Bell Tower Spire, Golden Belfry Bell & Cross facing North (+Z toward South Relief Ave)
            CreateBox("BellTower", ch.transform, new Vector3(0f, 9.2f, 6.5f), new Vector3(3.2f, 4.4f, 3.2f), mats["White"]);
            CreateCylinder("ChapelBell", ch.transform, new Vector3(0f, 9.4f, 7.6f), new Vector3(0.68f, 0.55f, 0.68f), mats["SupplyGold"], false);
            CreateBox("CrossV", ch.transform, new Vector3(0f, 12.6f, 6.5f), new Vector3(0.28f, 2.2f, 0.28f), mats["SupplyGold"], false);
            CreateBox("CrossH", ch.transform, new Vector3(0f, 13.0f, 6.5f), new Vector3(1.35f, 0.28f, 0.28f), mats["SupplyGold"], false);
            CreateBox("Chapel_Door", ch.transform, new Vector3(0f, 1.7f, 8.06f), new Vector3(2.8f, 3.0f, 0.14f), mats["OakWood"]);
            CreateBox("Chapel_Steps", ch.transform, new Vector3(0f, 0.18f, 9.2f), new Vector3(5.2f, 0.36f, 1.6f), mats["Sidewalk"]);
            CreateSphere("ChapelLanternL", ch.transform, new Vector3(-2.1f, 2.6f, 8.22f), new Vector3(0.32f, 0.32f, 0.32f), mats["LampGlow"], false);
            CreateSphere("ChapelLanternR", ch.transform, new Vector3(2.1f, 2.6f, 8.22f), new Vector3(0.32f, 0.32f, 0.32f), mats["LampGlow"], false);
            CreateSphere("RoseWindow", ch.transform, new Vector3(0f, 4.8f, 8.08f), new Vector3(1.9f, 1.9f, 0.1f), mats["Glass"], false);
            // Colorful Stained-Glass Side Windows along East & West Chapel Walls!
            Material[] stainedMats = { mats["WaterBlue"], mats["SupplyGold"], mats["ShirtPurple"], mats["ShirtCoral"] };
            for (int sw = 0; sw < 4; sw++)
            {
                float swz = -5.2f + sw * 3.4f;
                CreateBox($"StainedWinL_{sw}", ch.transform, new Vector3(-6.80f, 3.4f, swz), new Vector3(0.10f, 2.4f, 1.15f), stainedMats[sw], false);
                CreateBox($"StainedWinR_{sw}", ch.transform, new Vector3(6.80f, 3.4f, swz), new Vector3(0.10f, 2.4f, 1.15f), stainedMats[(sw + 2) % 4], false);
            }
            CreateWorldLabel(ch.transform, "SAN ISIDRO COMMUNITY CHAPEL", new Vector3(0f, 6.2f, 8.2f), new Vector3(0f, 180f, 0f), new Color(1f, 0.92f, 0.55f), 26);
        }

        // =========================================================================
        // ICONIC PHILIPPINE BARANGAY COMMUNITY SIGNATURE LANDMARKS & VEHICLES
        // =========================================================================

        private static void BuildBarangayWelcomeArch(Transform parent, Vector3 pos)
        {
            GameObject arch = new GameObject("Barangay_Welcome_Archway");
            arch.transform.SetParent(parent);
            arch.transform.position = pos;

            // Twin White & Royal Blue Concrete Pillars straddling Main Road (11.6m wide vehicle clearance!)
            for (int side = -1; side <= 1; side += 2)
            {
                float pz = side * 6.0f;
                CreateBox($"ArchBase_{side}", arch.transform, new Vector3(0f, 0.55f, pz), new Vector3(1.45f, 1.1f, 1.45f), mats["SchoolTrim"]);
                CreateBox($"ArchCol_{side}", arch.transform, new Vector3(0f, 3.4f, pz), new Vector3(1.05f, 5.4f, 1.05f), mats["White"]);
                CreateBox($"ArchColBand_{side}", arch.transform, new Vector3(0f, 5.8f, pz), new Vector3(1.25f, 0.35f, 1.25f), mats["SupplyGold"], false);
                CreateSphere($"ArchFinial_{side}", arch.transform, new Vector3(0f, 6.75f, pz), new Vector3(0.65f, 0.65f, 0.65f), mats["LampGlow"], false);
            }
            CreateBox("ArchMainBeam", arch.transform, new Vector3(0f, 6.15f, 0f), new Vector3(0.85f, 1.45f, 13.4f), mats["SchoolTrim"], false);
            CreateBox("ArchGoldTrimTop", arch.transform, new Vector3(0f, 6.95f, 0f), new Vector3(0.96f, 0.24f, 13.8f), mats["SupplyGold"], false);
            CreateBox("ArchGoldTrimBot", arch.transform, new Vector3(0f, 5.38f, 0f), new Vector3(0.96f, 0.18f, 13.6f), mats["SupplyGold"], false);
            CreateWorldLabel(arch.transform, "WELCOME TO BARANGAY SAN ISIDRO\nDRRM PREPARED & RESILIENT COMMUNITY", new Vector3(-0.52f, 6.18f, 0f), new Vector3(0f, 90f, 0f), new Color(1f, 0.92f, 0.36f), 22);
            CreateWorldLabel(arch.transform, "BARANGAY SAN ISIDRO\nSTAY CALM • FOLLOW EVAC SIGNS", new Vector3(0.52f, 6.18f, 0f), new Vector3(0f, -90f, 0f), new Color(1f, 0.92f, 0.36f), 22);
        }

        private static void BuildFiestaBanderitas(Transform parent, Vector3 centerPos, float spanWidth, int rows)
        {
            GameObject root = new GameObject($"Fiesta_Banderitas_{Mathf.RoundToInt(centerPos.x)}_{Mathf.RoundToInt(centerPos.z)}");
            root.transform.SetParent(parent);
            root.transform.position = centerPos;

            Material[] fiestaCols = { mats["FirstAidRed"], mats["SupplyGold"], mats["ShirtBlue"], mats["SafeGreen"], mats["GoBagOrange"], mats["FlowerPink"] };
            for (int r = 0; r < rows; r++)
            {
                float rz = (r - (rows - 1) * 0.5f) * 3.8f;
                CreateBox($"BanderitaLine_{r}", root.transform, new Vector3(0f, 0.18f, rz), new Vector3(spanWidth, 0.03f, 0.03f), mats["ShoeDark"], false);
                int flagCount = Mathf.Max(6, Mathf.FloorToInt(spanWidth / 1.35f));
                for (int f = 0; f < flagCount; f++)
                {
                    float t = (f + 0.5f) / flagCount;
                    float fx = Mathf.Lerp(-spanWidth * 0.46f, spanWidth * 0.46f, t);
                    float sag = Mathf.Sin(t * Mathf.PI) * 0.45f;
                    GameObject pennant = CreateBox($"Pennant_{r}_{f}", root.transform, new Vector3(fx, -sag, rz), new Vector3(0.42f, 0.48f, 0.03f), fiestaCols[(f + r) % fiestaCols.Length], false);
                    pennant.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
                }
            }
        }

        private static void BuildTODATricycleTerminal(Transform parent, Vector3 pos)
        {
            GameObject term = new GameObject("Barangay_TODA_Tricycle_Terminal");
            term.transform.SetParent(parent);
            term.transform.position = pos;

            // Shaded Waiting Shed with Bench & TODA Signboard!
            CreateBox("TODA_Pad", term.transform, new Vector3(0f, 0.08f, 0f), new Vector3(9.5f, 0.16f, 6.2f), mats["Sidewalk"]);
            CreateBox("TODA_Roof", term.transform, new Vector3(0f, 2.85f, 1.4f), new Vector3(8.6f, 0.18f, 2.8f), mats["SafeGreen"], false);
            CreateCylinder("TODA_PoleL", term.transform, new Vector3(-3.8f, 1.45f, 1.4f), new Vector3(0.14f, 1.45f, 0.14f), mats["SilverMetal"]);
            CreateCylinder("TODA_PoleR", term.transform, new Vector3(3.8f, 1.45f, 1.4f), new Vector3(0.14f, 1.45f, 0.14f), mats["SilverMetal"]);
            CreateBox("TODA_Bench", term.transform, new Vector3(0f, 0.48f, 2.2f), new Vector3(5.6f, 0.42f, 0.65f), mats["OakWood"]);
            CreateWorldLabel(term.transform, "SAN ISIDRO TODA\nTRICYCLE TERMINAL", new Vector3(0f, 3.10f, 0.0f), Vector3.zero, new Color(1f, 0.92f, 0.36f), 19);

            // 3 Authentic Filipino Motorized Tricycles parked neatly in the TODA bay!
            Material[] trikeCols = { mats["ShirtBlue"], mats["CarRed"], mats["GoBagOrange"] };
            for (int t = 0; t < 3; t++)
            {
                BuildBarangayTricycle($"TODA_Trike_{t + 1}", term.transform, new Vector3(-2.8f + t * 2.8f, 0.16f, -1.2f), 180f, trikeCols[t]);
            }
        }

        private static void BuildBarangayTricycle(string name, Transform parent, Vector3 localPos, float rotY, Material cabMat)
        {
            GameObject trike = new GameObject(name);
            trike.transform.SetParent(parent, false);
            trike.transform.localPosition = localPos;
            trike.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);

            // Motorcycle frame + handlebars + headlight
            CreateBox("MotoBody", trike.transform, new Vector3(-0.48f, 0.68f, 0f), new Vector3(0.32f, 0.42f, 1.65f), mats["ShoeDark"]);
            CreateBox("MotoTank", trike.transform, new Vector3(-0.48f, 0.94f, 0.25f), new Vector3(0.36f, 0.26f, 0.56f), cabMat, false);
            CreateSphere("MotoHeadlight", trike.transform, new Vector3(-0.48f, 0.96f, 0.88f), new Vector3(0.22f, 0.22f, 0.14f), mats["LampGlow"], false);
            // Covered Passenger Sidecar Cab with Windshield & Canopy!
            CreateBox("SidecarFloor", trike.transform, new Vector3(0.36f, 0.42f, -0.05f), new Vector3(1.05f, 0.22f, 1.48f), mats["SilverMetal"]);
            CreateBox("SidecarBody", trike.transform, new Vector3(0.36f, 0.78f, -0.05f), new Vector3(1.02f, 0.56f, 1.42f), cabMat);
            CreateBox("SidecarWindshield", trike.transform, new Vector3(0.36f, 1.30f, 0.62f), new Vector3(0.92f, 0.48f, 0.06f), mats["Glass"], false);
            CreateBox("SidecarCanopy", trike.transform, new Vector3(0.36f, 1.66f, -0.05f), new Vector3(1.12f, 0.12f, 1.56f), mats["White"], false);
            // 3 Wheels (2 motorcycle + 1 sidecar)
            Vector3[] wp = { new Vector3(-0.48f, 0.30f, 0.68f), new Vector3(-0.48f, 0.30f, -0.68f), new Vector3(0.92f, 0.30f, -0.15f) };
            for (int w = 0; w < 3; w++)
            {
                GameObject wh = CreateCylinder($"TrikeWheel_{w}", trike.transform, wp[w], new Vector3(0.58f, 0.12f, 0.58f), mats["Tire"], false);
                wh.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            }
        }

        private static void BuildPhilippineJeepney(string name, Transform parent, Vector3 pos, float rotY, Material bodyMat, Material stripeMat, bool isLiveTraffic)
        {
            GameObject jeep = new GameObject(name);
            jeep.transform.SetParent(parent);
            jeep.transform.position = pos;
            jeep.transform.rotation = Quaternion.Euler(0f, rotY, 0f);

            // Iconic Elongated Filipino Jeepney Hood, Chrome Grille, Passenger Cabin & Roof Rack!
            CreateBox("JeepHood", jeep.transform, new Vector3(0f, 1.02f, 2.25f), new Vector3(1.75f, 0.88f, 1.65f), mats["SilverMetal"]);
            CreateBox("JeepGrille", jeep.transform, new Vector3(0f, 0.96f, 3.10f), new Vector3(1.45f, 0.66f, 0.08f), mats["White"], false);
            CreateBox("JeepBumper", jeep.transform, new Vector3(0f, 0.50f, 3.18f), new Vector3(1.98f, 0.26f, 0.24f), mats["SilverMetal"], false);
            CreateSphere("JeepHeadlightL", jeep.transform, new Vector3(-0.68f, 1.02f, 3.10f), new Vector3(0.28f, 0.28f, 0.12f), mats["LampGlow"], false);
            CreateSphere("JeepHeadlightR", jeep.transform, new Vector3(0.68f, 1.02f, 3.10f), new Vector3(0.28f, 0.28f, 0.12f), mats["LampGlow"], false);
            CreateBox("JeepOrnament", jeep.transform, new Vector3(0f, 1.56f, 2.75f), new Vector3(0.14f, 0.26f, 0.34f), mats["SupplyGold"], false);

            CreateBox("JeepCabinLower", jeep.transform, new Vector3(0f, 1.05f, -0.65f), new Vector3(2.05f, 1.02f, 4.35f), bodyMat);
            CreateBox("JeepStripe", jeep.transform, new Vector3(0f, 1.12f, -0.65f), new Vector3(2.10f, 0.24f, 4.38f), stripeMat, false);
            CreateBox("JeepCabinRoof", jeep.transform, new Vector3(0f, 2.34f, -0.65f), new Vector3(2.12f, 0.18f, 4.48f), mats["White"]);
            CreateBox("JeepRoofRack", jeep.transform, new Vector3(0f, 2.52f, -0.85f), new Vector3(1.75f, 0.16f, 3.4f), mats["SilverMetal"], false);
            CreateBox("JeepWindshield", jeep.transform, new Vector3(0f, 1.85f, 1.48f), new Vector3(1.88f, 0.72f, 0.08f), mats["Glass"], false);
            // Open side window pillars along both sides of passenger cabin
            for (int p = 0; p < 4; p++)
            {
                float pz = -2.65f + p * 1.35f;
                CreateBox($"JeepPillarL_{p}", jeep.transform, new Vector3(-0.98f, 1.90f, pz), new Vector3(0.10f, 0.80f, 0.12f), mats["SilverMetal"], false);
                CreateBox($"JeepPillarR_{p}", jeep.transform, new Vector3(0.98f, 1.90f, pz), new Vector3(0.10f, 0.80f, 0.12f), mats["SilverMetal"], false);
            }
            CreateWorldLabel(jeep.transform, "SAN ISIDRO — PLAZA", new Vector3(0f, 2.26f, 1.56f), new Vector3(0f, 180f, 0f), new Color(1f, 0.92f, 0.32f), 14);

            Vector3[] wp = { new Vector3(-1.02f, 0.44f, 2.15f), new Vector3(1.02f, 0.44f, 2.15f), new Vector3(-1.02f, 0.44f, -1.75f), new Vector3(1.02f, 0.44f, -1.75f) };
            Transform[] jeepWheels = new Transform[4];
            for (int i = 0; i < 4; i++)
            {
                GameObject w = CreateCylinder($"Wheel_{i}", jeep.transform, wp[i], new Vector3(0.86f, 0.20f, 0.86f), mats["Tire"], false);
                w.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                CreateCylinder($"Rim_{i}", w.transform, Vector3.zero, new Vector3(0.54f, 1.08f, 0.54f), mats["SilverMetal"], false);
                jeepWheels[i] = w.transform;
            }

            if (isLiveTraffic)
            {
                TrafficVehicle tv = jeep.AddComponent<TrafficVehicle>();
                tv.cruiseSpeed = 7.4f;
                tv.minX = -68f;
                tv.maxX = 68f;
                tv.direction = 1;
                tv.wheelTransforms = jeepWheels;
            }
        }

        private static void BuildBarangayTanodOutpost(Transform parent, Vector3 pos)
        {
            GameObject post = new GameObject("Barangay_Tanod_Outpost");
            post.transform.SetParent(parent);
            post.transform.position = pos;

            CreateBox("TanodBase", post.transform, new Vector3(0f, 0.14f, 0f), new Vector3(4.2f, 0.28f, 3.8f), mats["Sidewalk"]);
            CreateBox("TanodBody", post.transform, new Vector3(0f, 1.25f, 0f), new Vector3(3.4f, 2.1f, 3.0f), mats["SchoolTrim"]);
            CreateBox("TanodGlass", post.transform, new Vector3(0f, 1.65f, -1.52f), new Vector3(2.4f, 0.95f, 0.08f), mats["Glass"], false);
            CreateBox("TanodRoof", post.transform, new Vector3(0f, 2.52f, 0f), new Vector3(4.2f, 0.28f, 3.8f), mats["White"]);
            CreateSphere("TanodBeacon", post.transform, new Vector3(0f, 2.86f, 0f), new Vector3(0.42f, 0.42f, 0.42f), mats["EmergencyBlue"], false);
            CreateWorldLabel(post.transform, "BARANGAY TANOD\n24/7 PEACE & DRRM POST", new Vector3(0f, 2.75f, -1.96f), Vector3.zero, Color.white, 15);
        }

        private static void BuildDamagedApartmentBlock(Transform parent, Vector3 pos, bool includeGameplay)
        {
            GameObject apt = new GameObject("Damaged_3Story_Apartment");
            apt.transform.SetParent(parent);
            apt.transform.position = pos;

            // Enhanced 3-Story Residential Apartment Building with Floor Ledges, Framed Windows, Balconies & Rooftop Tank!
            CreateBox("Apt_BasePlinth", apt.transform, new Vector3(0f, 0.25f, 0f), new Vector3(14.8f, 0.5f, 10.8f), mats["Sidewalk"]);
            CreateBox("Apt_Body", apt.transform, new Vector3(0f, 5.1f, 0f), new Vector3(14f, 10.2f, 10f), mats["DamagedWall"]);
            // Architectural Horizontal Floor Slabs & Vertical Side Pilasters
            for (int fl = 1; fl <= 2; fl++)
                CreateBox($"Apt_FloorBand_{fl}", apt.transform, new Vector3(0f, fl * 3.3f, 0f), new Vector3(14.5f, 0.30f, 10.5f), mats["White"], false);
            CreateBox("Apt_PilasterL", apt.transform, new Vector3(-6.9f, 5.1f, 5.05f), new Vector3(0.55f, 10.2f, 0.30f), mats["White"], false);
            CreateBox("Apt_PilasterR", apt.transform, new Vector3(6.9f, 5.1f, 5.05f), new Vector3(0.55f, 10.2f, 0.30f), mats["White"], false);

            // 3 Floors of Apartment Windows + Balconies facing North (+Z toward Street!)
            for (int fl = 0; fl < 3; fl++)
            {
                float wy = 1.85f + fl * 3.3f;
                for (int w = -1; w <= 1; w++)
                {
                    float wx = w * 4.1f;
                    if (fl == 0 && w == 0)
                    {
                        // Ground-floor Recessed Lobby Entrance + Concrete Canopy
                        CreateBox("Apt_LobbyDoor", apt.transform, new Vector3(0f, 1.35f, 5.05f), new Vector3(2.4f, 2.5f, 0.14f), mats["DarkWood"], false);
                        CreateBox("Apt_LobbyCanopy", apt.transform, new Vector3(0f, 2.85f, 5.85f), new Vector3(3.8f, 0.22f, 1.6f), mats["SchoolTrim"], false);
                    }
                    else
                    {
                        CreateBox($"Apt_WinFrame_{fl}_{w}", apt.transform, new Vector3(wx, wy, 5.04f), new Vector3(2.35f, 1.55f, 0.12f), mats["White"], false);
                        CreateBox($"Apt_WinGlass_{fl}_{w}", apt.transform, new Vector3(wx, wy, 5.09f), new Vector3(2.05f, 1.28f, 0.08f), mats["Glass"], false);
                        if (fl >= 1)
                        {
                            CreateBox($"Apt_BalconyFloor_{fl}_{w}", apt.transform, new Vector3(wx, wy - 0.85f, 5.55f), new Vector3(2.7f, 0.14f, 0.95f), mats["Sidewalk"], false);
                            CreateBox($"Apt_BalconyRail_{fl}_{w}", apt.transform, new Vector3(wx, wy - 0.42f, 5.98f), new Vector3(2.7f, 0.65f, 0.08f), mats["SilverMetal"], false);
                        }
                    }
                }
            }

            CreateBox("Apt_TiltedRoof", apt.transform, new Vector3(0f, 10.4f, 0f), new Vector3(14.8f, 0.55f, 10.8f), mats["Rubble"]).transform.localRotation = Quaternion.Euler(3.5f, 0f, -6.5f);
            CreateCylinder("Apt_WaterTank", apt.transform, new Vector3(4.2f, 11.4f, -1.8f), new Vector3(1.6f, 1.4f, 1.6f), mats["SilverMetal"], false);
            CreateBox("Apt_Crack1", apt.transform, new Vector3(-2.1f, 5.4f, 5.14f), new Vector3(0.30f, 6.8f, 0.08f), mats["Tire"], false).transform.localRotation = Quaternion.Euler(0f, 0f, 16f);
            CreateBox("Apt_Crack2", apt.transform, new Vector3(2.4f, 4.5f, 5.14f), new Vector3(0.26f, 5.8f, 0.08f), mats["Tire"], false).transform.localRotation = Quaternion.Euler(0f, 0f, -20f);
            CreateBox("Apt_Rubble1", apt.transform, new Vector3(-3.0f, 0.45f, 6.5f), new Vector3(1.6f, 0.9f, 1.2f), mats["Rubble"]).transform.localRotation = Quaternion.Euler(12f, 30f, -10f);
            CreateBox("Apt_Rubble2", apt.transform, new Vector3(2.5f, 0.35f, 6.8f), new Vector3(1.4f, 0.7f, 1.1f), mats["Rubble"]).transform.localRotation = Quaternion.Euler(-8f, -20f, 15f);
            CreateBox("Apt_Barricade", apt.transform, new Vector3(0f, 0.6f, 8.6f), new Vector3(12f, 0.48f, 0.2f), mats["HazardStripes"]);
            CreateWorldLabel(apt.transform, "DANGER: UNSTABLE 3-STORY APARTMENT\nDO NOT ENTER — FALLING DEBRIS!", new Vector3(0f, 2.8f, 8.8f), new Vector3(0f, 180f, 0f), new Color(1f, 0.85f, 0.22f), 30);

            CreateDustParticles("Apt_Dust", apt.transform, new Vector3(0f, 7.2f, 5.5f), new Vector3(10f, 1.5f, 2f), new Color(0.75f, 0.70f, 0.64f, 0.48f), 16f, true);

            if (includeGameplay)
            {
                GameObject trig = new GameObject("HazardZone_Apartment");
                trig.transform.SetParent(apt.transform);
                trig.transform.localPosition = new Vector3(0f, 1.6f, 6.8f);
                BoxCollider bc = trig.AddComponent<BoxCollider>();
                bc.isTrigger = true;
                bc.size = new Vector3(13f, 3.6f, 5.0f);
                HazardZone hz = trig.AddComponent<HazardZone>();
                hz.hazardTitle = "UNSTABLE 3-STORY APARTMENT";
                hz.safetyMessage = "Never enter or walk beneath cracked multi-story apartments after an earthquake — aftershocks can trigger collapse!";
                hz.damageAmount = 20f;
                hz.pointPenalty = 40;
                hz.spawnFallingDebris = true;
                hz.spawnInterval = 2.6f;
                hz.spawnHeight = 9.0f;
                hz.spawnAreaSize = new Vector2(10f, 2.8f);
                hz.debrisMaterial = mats["Rubble"];
            }
        }

        private static void BuildCoastalSeafrontDistrict(Transform parent, bool includeGameplay)
        {
            GameObject coast = new GameObject("Coastal_Seafront_TsunamiZone");
            coast.transform.SetParent(parent);

            // Sandy Beach & Seawall Boardwalk along East Edge (X = +82 to +118)
            CreateBox("Beach_Sand", coast.transform, new Vector3(98f, -0.05f, -12f), new Vector3(36f, 0.25f, 270f), mats["BeachSand"]);
            CreateBox("Seawall_Walkway", coast.transform, new Vector3(81.5f, 0.35f, -12f), new Vector3(3.5f, 0.7f, 240f), mats["Sidewalk"]);
            CreateBox("Seawall_Curb", coast.transform, new Vector3(83.3f, 0.85f, -12f), new Vector3(0.5f, 0.45f, 240f), mats["HazardStripes"]);

            // Wooden Coastal Pier extending East into the Sea
            CreateBox("Pier_Deck", coast.transform, new Vector3(100f, 1.35f, -14f), new Vector3(24f, 0.25f, 4.5f), mats["OakWood"]);
            for (int i = 0; i < 5; i++)
            {
                float px = 90f + i * 5f;
                CreateCylinder($"PierPilingL_{i}", coast.transform, new Vector3(px, 0.3f, -16f), new Vector3(0.32f, 1.2f, 0.32f), mats["DarkWood"]);
                CreateCylinder($"PierPilingR_{i}", coast.transform, new Vector3(px, 0.3f, -12f), new Vector3(0.32f, 1.2f, 0.32f), mats["DarkWood"]);
            }

            // Tsunami Warning Signs along Coastal Boardwalk
            Vector3[] signPos = { new Vector3(80.5f, 0.7f, -19.5f), new Vector3(80.5f, 0.7f, -8.5f), new Vector3(80.5f, 0.7f, 28f) };
            for (int i = 0; i < signPos.Length; i++)
            {
                CreateCylinder($"TsunamiSignPost_{i}", coast.transform, signPos[i] + new Vector3(0f, 1.4f, 0f), new Vector3(0.14f, 1.4f, 0.14f), mats["Metal"]);
                CreateBox($"TsunamiSignBoard_{i}", coast.transform, signPos[i] + new Vector3(0f, 2.6f, 0f), new Vector3(0.14f, 1.15f, 2.8f), mats["SchoolTrim"], false);
                CreateWorldLabel(coast.transform, "TSUNAMI HAZARD ZONE\nMOVE INLAND TO HIGH GROUND!", signPos[i] + new Vector3(-0.2f, 2.6f, 0f), new Vector3(0f, 90f, 0f), new Color(1f, 0.88f, 0.25f), 22, true);
            }

            // Animated Shimmering Ocean Sea Water Plane
            GameObject water = CreateBox("Ocean_Sea_Water", coast.transform, new Vector3(122f, -0.35f, -12f), new Vector3(72f, 0.45f, 280f), mats["OceanWater"], false);

            // Soft Ocean Surf / Wave Surge Spatial Audio
            AudioClip waveClip = LoadAudio("SFX_WaveSurge.wav");
            if (waveClip != null)
            {
                GameObject waveAudio = new GameObject("Coastal_Wave_Audio");
                waveAudio.transform.SetParent(coast.transform);
                waveAudio.transform.position = new Vector3(92f, 1.5f, -14f);
                AudioSource ws = waveAudio.AddComponent<AudioSource>();
                ws.clip = waveClip;
                ws.loop = true;
                ws.playOnAwake = true;
                ws.spatialBlend = 0.85f;
                ws.minDistance = 12f;
                ws.maxDistance = 58f;
                ws.volume = 0.45f;
            }

            if (includeGameplay)
            {
                TsunamiCoastalHazard tch = coast.AddComponent<TsunamiCoastalHazard>();
                tch.waterPlane = water.transform;
                tch.calmWaterY = -0.35f;
                tch.surgeWaterY = 0.95f;
                tch.warningTriggerX = 76f;
                tch.floodDangerX = 86f;
            }
        }

        private static void BuildMountainLandslideDistrict(Transform parent, bool includeGameplay)
        {
            GameObject mtns = new GameObject("Mountain_Ridge_LandslideZone");
            mtns.transform.SetParent(parent);
            mtns.transform.position = new Vector3(-48f, 0f, 76f);

            // Towering Sculpted 3D Mountain Peaks along North-West Horizon
            Vector3[] peaks =
            {
                new Vector3(-34f, -1f, 34f), new Vector3(-10f, -1f, 38f),
                new Vector3(16f, -1f, 32f),  new Vector3(-48f, -1f, 18f),
                new Vector3(34f, -1f, 28f)
            };
            Vector3[] scales =
            {
                new Vector3(32f, 22f, 30f), new Vector3(38f, 28f, 34f),
                new Vector3(30f, 20f, 28f), new Vector3(26f, 16f, 24f),
                new Vector3(28f, 18f, 26f)
            };
            for (int i = 0; i < peaks.Length; i++)
            {
                Material mMat = i % 2 == 0 ? mats["MountainRock"] : mats["Foliage1"];
                CreateMeshObject($"MountainPeak_{i + 1}", mtns.transform, treeConeMesh, mMat, peaks[i], scales[i], Vector3.zero, true);
            }

            // Inclined Rocky Landslide Chute Slope facing South (-Z toward North Subdivision)
            GameObject slope = CreateBox("Landslide_Chute_Slope", mtns.transform, new Vector3(0f, 7.5f, 14f), new Vector3(44f, 1.2f, 28f), mats["MountainRock"]);
            slope.transform.localRotation = Quaternion.Euler(34f, 0f, 0f);

            // Resting Fallen Boulders & Caution Barricades along Hillside Base
            for (int i = -3; i <= 3; i++)
            {
                CreateSphere($"RoadsideBoulder_{i + 4}", mtns.transform, new Vector3(i * 5.2f, 0.65f, -3.5f + (i % 2) * 1.4f),
                    new Vector3(1.5f, 1.15f, 1.4f), mats["MountainRock"]);
            }
            CreateBox("Landslide_Barricade", mtns.transform, new Vector3(0f, 0.65f, -7.2f), new Vector3(28f, 0.55f, 0.25f), mats["HazardStripes"]);
            CreateWorldLabel(mtns.transform, "WARNING: MOUNTAIN LANDSLIDE ZONE\nFALLING BOULDERS — STAY CLEAR!", new Vector3(0f, 3.2f, -7.5f), Vector3.zero, new Color(1f, 0.85f, 0.22f), 32, true);

            // Hillside Dust Plume
            CreateDustParticles("Landslide_Dust", mtns.transform, new Vector3(0f, 4.5f, 2f), new Vector3(32f, 2f, 8f), new Color(0.68f, 0.62f, 0.54f, 0.45f), 16f, true);

            if (includeGameplay)
            {
                LandslideZone lz = mtns.AddComponent<LandslideZone>();
                lz.boulderMaterial = mats["MountainRock"];
                lz.spawnInterval = 3.0f;
                lz.spawnOriginOffset = new Vector3(0f, 16f, 18f);
                lz.spawnSpreadX = 30f;
                lz.warningTriggerZ = 54f;
                lz.warningTriggerMaxX = -4f;
            }
        }

        private static void BuildBrokenRoadsAndFallenPoles(Transform parent, bool includeGameplay)
        {
            GameObject dmgInfra = new GameObject("Broken_Roads_And_Fallen_Poles");
            dmgInfra.transform.SetParent(parent);

            // 1. 3 Buckled / Broken Asphalt Road Sections
            BuildBrokenRoadPatch("BrokenRoad_MainAve", dmgInfra.transform, new Vector3(11.5f, 0.05f, -16.8f), 0f);
            BuildBrokenRoadPatch("BrokenRoad_WestMarket", dmgInfra.transform, new Vector3(-54.0f, 0.05f, -26.5f), 90f);
            BuildBrokenRoadPatch("BrokenRoad_SouthApt", dmgInfra.transform, new Vector3(4.0f, 0.05f, -56.0f), 0f);

            // 2. 3 Fallen Utility Poles with Swaying Hanging Live Wires & Electrical Sparks!
            BuildFallenPoleWithLiveWires("FallenPole_EastCorner", dmgInfra.transform, new Vector3(29.8f, 0f, -16.5f), -35f, includeGameplay);
            BuildFallenPoleWithLiveWires("FallenPole_WestMarket", dmgInfra.transform, new Vector3(-48.5f, 0f, -19.2f), 25f, includeGameplay);
            BuildFallenPoleWithLiveWires("FallenPole_SouthAve", dmgInfra.transform, new Vector3(16.5f, 0f, -51.5f), 110f, includeGameplay);
        }

        private static void BuildBrokenRoadPatch(string name, Transform parent, Vector3 pos, float rotY)
        {
            GameObject patch = new GameObject(name);
            patch.transform.SetParent(parent);
            patch.transform.position = pos;
            patch.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
            // Keep bridge & road completely intact before the earthquake — cracks & buckled slabs appear once shaking begins!
            patch.AddComponent<EarthquakeDamageReveal>();

            // Dark sunken asphalt fracture trench
            CreateBox("Trench", patch.transform, new Vector3(0f, 0.02f, 0f), new Vector3(6.8f, 0.04f, 3.2f), mats["Tire"], false);
            // Uplifted buckled concrete road slabs (walkable/avoidable, low height so players never get stuck)
            GameObject slab1 = CreateBox("BuckledSlab_1", patch.transform, new Vector3(-1.4f, 0.24f, 0.45f), new Vector3(2.8f, 0.26f, 1.8f), mats["DamagedWall"]);
            slab1.transform.localRotation = Quaternion.Euler(14f, 8f, -12f);
            GameObject slab2 = CreateBox("BuckledSlab_2", patch.transform, new Vector3(1.5f, 0.22f, -0.45f), new Vector3(2.6f, 0.24f, 1.7f), mats["DamagedWall"]);
            slab2.transform.localRotation = Quaternion.Euler(-12f, -10f, 14f);
            CreateBox("AsphaltChunk_1", patch.transform, new Vector3(0.2f, 0.18f, 1.3f), new Vector3(0.85f, 0.32f, 0.72f), mats["Rubble"]).transform.localRotation = Quaternion.Euler(18f, 32f, 12f);
            CreateBox("AsphaltChunk_2", patch.transform, new Vector3(-2.6f, 0.16f, -0.8f), new Vector3(0.75f, 0.28f, 0.65f), mats["Rubble"]).transform.localRotation = Quaternion.Euler(-14f, 20f, -16f);
        }

        private static void BuildFallenPoleWithLiveWires(string name, Transform parent, Vector3 pos, float rotY, bool includeGameplay)
        {
            GameObject group = new GameObject(name);
            group.transform.SetParent(parent);
            group.transform.position = pos;
            group.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
            // Fallen power poles & live sparking wires appear only once the earthquake starts!
            group.AddComponent<EarthquakeDamageReveal>();

            // Upright Neighboring Utility Pole (anchor for hanging live wires)
            CreateCylinder("Upright_Pole", group.transform, new Vector3(-4.2f, 3.4f, 0f), new Vector3(0.26f, 3.4f, 0.26f), mats["DarkWood"]);
            CreateBox("Upright_Crossbar", group.transform, new Vector3(-4.2f, 6.3f, 0f), new Vector3(0.22f, 0.22f, 2.2f), mats["DarkWood"]);

            // Snapped Stump + Toppled Fallen Pole lying horizontally on the ground!
            CreateCylinder("Snapped_Stump", group.transform, new Vector3(2.4f, 0.55f, 0f), new Vector3(0.26f, 0.55f, 0.26f), mats["DarkWood"]);
            GameObject fallenPole = CreateCylinder("Fallen_Pole", group.transform, new Vector3(0.2f, 0.35f, 1.4f), new Vector3(0.24f, 3.0f, 0.24f), mats["DarkWood"]);
            fallenPole.transform.localRotation = Quaternion.Euler(78f, 32f, 12f);
            CreateBox("Fallen_Crossbar", group.transform, new Vector3(-0.8f, 0.55f, 3.4f), new Vector3(1.9f, 0.20f, 0.20f), mats["DarkWood"]).transform.localRotation = Quaternion.Euler(12f, 30f, -8f);

            // 3 Hanging Swaying Live Electrical Wires strung from Upright Pole down to Fallen Pole / Street!
            float[] zOffsets = { -0.85f, 0f, 0.85f };
            for (int i = 0; i < 3; i++)
            {
                GameObject startAnchor = new GameObject($"WireStart_{i}");
                startAnchor.transform.SetParent(group.transform, false);
                startAnchor.transform.localPosition = new Vector3(-4.2f, 6.25f, zOffsets[i]);

                GameObject endAnchor = new GameObject($"WireEnd_{i}");
                endAnchor.transform.SetParent(group.transform, false);
                endAnchor.transform.localPosition = new Vector3(-0.4f + i * 0.45f, 0.45f + (i == 1 ? 0.55f : 0f), 2.4f + i * 0.45f);

                GameObject wireObj = new GameObject($"HangingLiveWire_{i}");
                wireObj.transform.SetParent(group.transform, false);
                LineRenderer lr = wireObj.AddComponent<LineRenderer>();
                lr.startWidth = 0.045f;
                lr.endWidth = 0.045f;
                lr.sharedMaterial = mats["WireBlack"];
                lr.shadowCastingMode = ShadowCastingMode.Off;

                HangingLiveWire hlw = wireObj.AddComponent<HangingLiveWire>();
                hlw.anchorStart = startAnchor.transform;
                hlw.anchorEnd = endAnchor.transform;
                hlw.sagAmount = 1.45f + i * 0.3f;

                if (i == 1)
                {
                    GameObject sparkTip = new GameObject("LiveWireSparkTip");
                    sparkTip.transform.SetParent(group.transform, false);
                    sparkTip.transform.localPosition = endAnchor.transform.localPosition;
                    CreateSparkParticles("WireArcSparks", sparkTip.transform, Vector3.zero);
                    CreateSmokeParticles("WireArcSmoke", sparkTip.transform, new Vector3(0f, 0.25f, 0f), 0.55f);
                    hlw.sparkTipTransform = sparkTip.transform;

                    // Spatialized live electrical buzz sound
                    AudioClip buzz = LoadAudio("SFX_ElectricBuzz.wav");
                    if (buzz != null)
                    {
                        AudioSource bs = sparkTip.AddComponent<AudioSource>();
                        bs.clip = buzz;
                        bs.loop = true;
                        bs.playOnAwake = true;
                        bs.spatialBlend = 0.9f;
                        bs.minDistance = 3f;
                        bs.maxDistance = 20f;
                        bs.volume = 0.48f;
                    }
                }
            }

            CreateWorldLabel(group.transform, "DANGER: FALLEN POLE & LIVE WIRES!\nKEEP CLEAR!", new Vector3(0f, 2.2f, 2.5f), Vector3.zero, new Color(1f, 0.88f, 0.2f), 24, true);

            if (includeGameplay)
            {
                GameObject haz = new GameObject("HazardZone_LiveWires");
                haz.transform.SetParent(group.transform, false);
                haz.transform.localPosition = new Vector3(0f, 1.1f, 2.4f);
                BoxCollider bc = haz.AddComponent<BoxCollider>();
                bc.isTrigger = true;
                bc.size = new Vector3(4.5f, 2.4f, 4.2f);
                HazardZone hz = haz.AddComponent<HazardZone>();
                hz.hazardTitle = "FALLEN POLE & HANGING LIVE WIRES";
                hz.safetyMessage = "Never touch or step near fallen utility poles and hanging electrical wires — treat EVERY downed wire as LIVE and deadly!";
                hz.damageAmount = 18f;
                hz.pointPenalty = 35;
                hz.spawnFallingDebris = false;
            }
        }

        private static void BuildEmergencySirenTower(Transform parent, Vector3 pos)
        {
            GameObject tower = new GameObject("DRRM_Emergency_Siren_Tower");
            tower.transform.SetParent(parent);
            tower.transform.position = pos;

            CreateBox("Tower_Base", tower.transform, new Vector3(0f, 0.35f, 0f), new Vector3(1.6f, 0.7f, 1.6f), mats["Sidewalk"]);
            CreateBox("Hazard_Collar", tower.transform, new Vector3(0f, 0.75f, 0f), new Vector3(1.25f, 0.25f, 1.25f), mats["HazardStripes"]);
            CreateCylinder("Main_Mast", tower.transform, new Vector3(0f, 4.7f, 0f), new Vector3(0.32f, 4.2f, 0.32f), mats["SilverMetal"]);
            CreateBox("Speaker_Platform", tower.transform, new Vector3(0f, 8.6f, 0f), new Vector3(1.1f, 0.22f, 1.1f), mats["Metal"]);

            // 4 Directional PA Warning Siren Horns
            float[] hornAngles = { 0f, 90f, 180f, 270f };
            for (int i = 0; i < 4; i++)
            {
                GameObject hPivot = new GameObject($"SirenHorn_{i}");
                hPivot.transform.SetParent(tower.transform, false);
                hPivot.transform.localPosition = new Vector3(0f, 8.95f, 0f);
                hPivot.transform.localRotation = Quaternion.Euler(0f, hornAngles[i], 0f);
                CreateMeshObject("HornCone", hPivot.transform, treeConeMesh, mats["White"],
                    new Vector3(0f, 0f, 0.65f), new Vector3(0.34f, 0.42f, 0.34f), new Vector3(-90f, 0f, 0f), false);
            }

            // Rotating Top Alert Beacon Light
            GameObject beaconPivot = new GameObject("Rotating_Beacon_Head");
            beaconPivot.transform.SetParent(tower.transform, false);
            beaconPivot.transform.localPosition = new Vector3(0f, 9.55f, 0f);
            GameObject lens = CreateCylinder("BeaconLens", beaconPivot.transform, Vector3.zero, new Vector3(0.50f, 0.36f, 0.50f), mats["EmergencyRed"], false);

            GameObject lightObj = new GameObject("SirenAlertLight");
            lightObj.transform.SetParent(beaconPivot.transform, false);
            lightObj.transform.localPosition = new Vector3(0f, 0.4f, 0.45f);
            Light sLight = lightObj.AddComponent<Light>();
            sLight.type = LightType.Point;
            sLight.color = new Color(1f, 0.16f, 0.12f);
            sLight.intensity = 16f;
            sLight.range = 22f;
            sLight.enabled = false;

            CreateWorldLabel(tower.transform, "DRRM EARTHQUAKE\nWARNING SIREN", new Vector3(0f, 3.2f, -0.7f), Vector3.zero, new Color(1f, 0.86f, 0.28f), 22, true);

            SirenTowerBeacon stb = tower.AddComponent<SirenTowerBeacon>();
            stb.rotatingBeaconHead = beaconPivot.transform;
            stb.beaconLensRenderer = lens.GetComponent<Renderer>();
            stb.alertLight = sLight;
        }

        private static void BuildAmbientOfficer(string name, Transform parent, Vector3 localPos, float rotY,
            string title = "DRRM RESPONDER", Material vestMat = null, Material hatMat = null)
        {
            GameObject npc = new GameObject(name);
            npc.transform.SetParent(parent);
            npc.transform.localPosition = localPos;
            npc.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);

            bool isNurse = name.Contains("Nurse");
            bool isFire = name.Contains("Firefighter");
            BuildHumanoidMesh(npc.transform, vestMat ?? mats["OfficerVest"], mats["PantsDark"],
                hatMat ?? mats["SchoolTrim"], mats["Skin"], !isNurse, isNurse, false, true,
                out Transform bodyRoot, out Transform head, out Transform lLeg, out Transform rLeg, out Transform lArm, out Transform rArm);

            string displayTitle = isNurse ? $"{title}\n[E] First-Aid" : (isFire ? $"{title}\n[E] Safety Tip" : $"{title}\n[E] Talk / Quiz");
            TextMesh lbl = CreateWorldLabel(npc.transform, displayTitle, new Vector3(0f, 2.35f, 0f), new Vector3(0f, 180f, 0f), new Color(0.4f, 1f, 0.7f), 21, true);

            // Trigger collider + DRRMStaffInteractable so the player can interact directly with [E]!
            CapsuleCollider col = npc.AddComponent<CapsuleCollider>();
            col.isTrigger = true;
            col.center = new Vector3(0f, 1.0f, 0f);
            col.radius = 1.25f;
            col.height = 2.2f;

            DRRMStaffInteractable interact = npc.AddComponent<DRRMStaffInteractable>();
            interact.staffName = title;
            interact.role = isNurse
                ? StaffInteractionRole.ParamedicHealer
                : isFire
                    ? StaffInteractionRole.FirefighterBriefing
                    : StaffInteractionRole.DRRMQuizOfficer;

            CommunityCitizenNPC staff = npc.AddComponent<CommunityCitizenNPC>();
            staff.citizenName = title;
            staff.behaviorMode = CrowdBehaviorMode.EvacCenterStaff;
            staff.bodyRoot = bodyRoot;
            staff.head = head;
            staff.leftLeg = lLeg;
            staff.rightLeg = rLeg;
            staff.leftArm = lArm;
            staff.rightArm = rArm;
            staff.overheadLabel = lbl;
        }

        // =========================================================================
        // 4. ENHANCED PLAYER'S STARTING HOUSE (FALLING BOOKS/ART, RUG, TV, DUST)
        // =========================================================================

        private static void BuildPlayerStartingHouse(
            Transform parent,
            out CoverTable coverTable,
            out ExitDoor exitDoor,
            out Light interiorLight,
            out Light secondaryLight,
            out ParticleSystem ceilingDust,
            out List<EmergencySupplyItem> supplies)
        {
            supplies = new List<EmergencySupplyItem>();

            GameObject home = new GameObject("Player_Residential_House");
            home.transform.SetParent(parent);
            home.transform.position = Vector3.zero;

            CreateBox("House_Floor", home.transform, new Vector3(0f, 0.05f, 0f), new Vector3(14f, 0.1f, 12f), mats["WoodFloor"]);
            CreateBox("House_Ceiling", home.transform, new Vector3(0f, 3.65f, 0f), new Vector3(14.2f, 0.16f, 12.2f), mats["White"]);
            GameObject roof = CreateMeshObject("House_GableRoof", home.transform, gableRoofMesh, mats["Roof"],
                new Vector3(0f, 3.73f, 0f), new Vector3(15.2f, 2.6f, 13.0f), Vector3.zero);
            roof.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            CreateBox("House_Chimney", home.transform, new Vector3(-4.5f, 5.4f, 3.0f), new Vector3(1.1f, 2.4f, 1.1f), mats["Brick"]);

            CreateBox("Wall_North", home.transform, new Vector3(0f, 1.85f, 6.0f), new Vector3(14f, 3.6f, 0.25f), mats["WallCream"]);
            CreateBox("Wall_West", home.transform, new Vector3(-7.0f, 1.85f, 0f), new Vector3(0.25f, 3.6f, 12f), mats["WallCream"]);
            CreateBox("Wall_East", home.transform, new Vector3(7.0f, 1.85f, 0f), new Vector3(0.25f, 3.6f, 12f), mats["WallCream"]);
            CreateBox("Wall_South_Left", home.transform, new Vector3(-4.0f, 1.85f, -6.0f), new Vector3(6.0f, 3.6f, 0.25f), mats["WallCream"]);
            CreateBox("Wall_South_Right", home.transform, new Vector3(4.0f, 1.85f, -6.0f), new Vector3(6.0f, 3.6f, 0.25f), mats["WallCream"]);
            CreateBox("Wall_South_Header", home.transform, new Vector3(0f, 3.15f, -6.0f), new Vector3(2.0f, 1.0f, 0.25f), mats["WallCream"]);

            // Shattering Glass Windows (North & South-Left burst into 3D glass shards during the earthquake!)
            GameObject winSouthRoot = new GameObject("Window_Shattering_South");
            winSouthRoot.transform.SetParent(home.transform, false);
            winSouthRoot.transform.localPosition = new Vector3(-4.2f, 2.0f, -6.02f);
            GameObject winSouthGlass = CreateBox("GlassPane", winSouthRoot.transform, Vector3.zero, new Vector3(2.2f, 1.3f, 0.08f), mats["Glass"], false);
            ShatteringWindow swSouth = winSouthRoot.AddComponent<ShatteringWindow>();
            swSouth.intactGlassPane = winSouthGlass;
            swSouth.glassShardMaterial = mats["GlassShard"];
            swSouth.burstDirection = Vector3.forward; // bursts inward (+Z)
            swSouth.shatterDelaySeconds = 3.4f;
            swSouth.showEducationalTip = true;

            GameObject winNorthRoot = new GameObject("Window_Shattering_North");
            winNorthRoot.transform.SetParent(home.transform, false);
            winNorthRoot.transform.localPosition = new Vector3(-3.0f, 2.0f, 6.02f);
            GameObject winNorthGlass = CreateBox("GlassPane", winNorthRoot.transform, Vector3.zero, new Vector3(2.6f, 1.3f, 0.08f), mats["Glass"], false);
            ShatteringWindow swNorth = winNorthRoot.AddComponent<ShatteringWindow>();
            swNorth.intactGlassPane = winNorthGlass;
            swNorth.glassShardMaterial = mats["GlassShard"];
            swNorth.burstDirection = Vector3.back; // bursts inward (-Z)
            swNorth.shatterDelaySeconds = 5.2f;
            swNorth.showEducationalTip = false;

            // 4 Falling Ceiling Plaster Panels (drop safely around room during Mission 2 — clear of doorway!)
            Vector3[] ceilPos =
            {
                new Vector3(-4.4f, 3.52f, -1.2f), new Vector3(-4.2f, 3.52f, 2.4f),
                new Vector3(4.2f, 3.52f, 0.4f),   new Vector3(3.8f, 3.52f, 3.6f)
            };
            for (int i = 0; i < ceilPos.Length; i++)
            {
                GameObject tile = CreateBox($"Falling_Ceiling_Panel_{i + 1}", home.transform, ceilPos[i], new Vector3(1.25f, 0.09f, 1.15f), mats["CeilingTile"]);
                Rigidbody crb = tile.AddComponent<Rigidbody>();
                crb.mass = 2.2f;
                IndoorFallingProp cfp = tile.AddComponent<IndoorFallingProp>();
                cfp.fallDelaySeconds = 1.8f + i * 1.35f;
                cfp.tumbleImpulse = new Vector3(0.4f * (i % 2 == 0 ? 1 : -1), -0.6f, 0.3f);
                cfp.torqueStrength = 3.5f;
            }

            CreateBox("Partition_North", home.transform, new Vector3(1.8f, 1.85f, 4.0f), new Vector3(0.18f, 3.6f, 4.0f), mats["InteriorWall"]);
            CreateBox("Partition_South", home.transform, new Vector3(1.8f, 1.85f, -4.2f), new Vector3(0.18f, 3.6f, 3.6f), mats["InteriorWall"]);

            // Warm Interior Lights (flicker then cut out in Mission 2 power blackout!)
            GameObject lightObj = new GameObject("Interior_CeilingLight");
            lightObj.transform.SetParent(home.transform);
            lightObj.transform.localPosition = new Vector3(-1.5f, 3.25f, 0.5f);
            interiorLight = lightObj.AddComponent<Light>();
            interiorLight.type = LightType.Point;
            interiorLight.color = new Color(1f, 0.95f, 0.84f);
            interiorLight.intensity = 5.2f;
            interiorLight.range = 16f;

            GameObject lightObj2 = new GameObject("Interior_StudyLight");
            lightObj2.transform.SetParent(home.transform);
            lightObj2.transform.localPosition = new Vector3(4.5f, 3.25f, 0.5f);
            secondaryLight = lightObj2.AddComponent<Light>();
            secondaryLight.type = LightType.Point;
            secondaryLight.color = new Color(0.95f, 0.97f, 1f);
            secondaryLight.intensity = 4.4f;
            secondaryLight.range = 14f;

            // Ceiling Dust ParticleSystem (bursts during earthquake!)
            ceilingDust = CreateDustParticles("Ceiling_Quake_Dust", home.transform, new Vector3(-1.2f, 3.45f, 0.5f),
                new Vector3(9.5f, 0.2f, 8.5f), new Color(0.86f, 0.84f, 0.78f, 0.55f), 28f, false);

            // Hanging Chandelier Lamp (sways wildly, then detaches & crashes to floor during Mission 2!)
            GameObject hangingLamp = new GameObject("Hanging_Lamp_Falling");
            hangingLamp.transform.SetParent(home.transform);
            hangingLamp.transform.localPosition = new Vector3(-1.5f, 3.55f, 0.5f);
            CreateCylinder("LampRod", hangingLamp.transform, new Vector3(0f, -0.35f, 0f), new Vector3(0.06f, 0.35f, 0.06f), mats["Metal"], false);
            CreateSphere("LampBulb", hangingLamp.transform, new Vector3(0f, -0.72f, 0f), new Vector3(0.45f, 0.3f, 0.45f), mats["LampGlow"], true);
            ShakeableObject lampShake = hangingLamp.AddComponent<ShakeableObject>();
            lampShake.motionType = ShakeMotionType.Sway;
            lampShake.rotationAmplitude = 24f;
            lampShake.frequency = 12f;
            Rigidbody lampRb = hangingLamp.AddComponent<Rigidbody>();
            lampRb.mass = 1.8f;
            IndoorFallingProp lampFall = hangingLamp.AddComponent<IndoorFallingProp>();
            lampFall.fallDelaySeconds = 4.4f;
            lampFall.tumbleImpulse = new Vector3(1.2f, -0.5f, -0.8f);

            // --- ENHANCED INTERIOR DECOR & FURNITURE ---
            // Patterned Living Room Rug
            CreateBox("LivingRoom_Rug", home.transform, new Vector3(-3.8f, 0.115f, -2.5f), new Vector3(4.2f, 0.02f, 3.4f), mats["Rug"], false);

            // Sofa & Coffee Table
            GameObject sofa = new GameObject("LivingRoom_Sofa");
            sofa.transform.SetParent(home.transform);
            sofa.transform.localPosition = new Vector3(-5.6f, 0.1f, -2.5f);
            CreateBox("Sofa_Seat", sofa.transform, new Vector3(0f, 0.35f, 0f), new Vector3(1.1f, 0.5f, 2.8f), mats["Sofa"]);
            CreateBox("Sofa_Back", sofa.transform, new Vector3(-0.42f, 0.85f, 0f), new Vector3(0.26f, 0.9f, 2.8f), mats["Sofa"]);
            CreateBox("Sofa_ArmL", sofa.transform, new Vector3(0f, 0.58f, -1.32f), new Vector3(1.1f, 0.55f, 0.22f), mats["Sofa"]);
            CreateBox("Sofa_ArmR", sofa.transform, new Vector3(0f, 0.58f, 1.32f), new Vector3(1.1f, 0.55f, 0.22f), mats["Sofa"]);
            sofa.AddComponent<ShakeableObject>();

            CreateBox("Coffee_Table", home.transform, new Vector3(-3.3f, 0.35f, -2.5f), new Vector3(1.3f, 0.5f, 1.9f), mats["OakWood"]);

            // Flatscreen TV Console (TV shakes then topples off its stand onto the rug!)
            CreateBox("TV_Stand", home.transform, new Vector3(1.2f, 0.38f, -3.6f), new Vector3(0.65f, 0.56f, 2.0f), mats["DarkWood"]);
            GameObject tv = CreateBox("Flatscreen_TV_Falling", home.transform, new Vector3(1.22f, 1.18f, -3.6f), new Vector3(0.10f, 0.92f, 1.65f), mats["TVScreen"]);
            tv.AddComponent<ShakeableObject>();
            Rigidbody tvRb = tv.AddComponent<Rigidbody>();
            tvRb.mass = 4.5f;
            IndoorFallingProp tvFall = tv.AddComponent<IndoorFallingProp>();
            tvFall.fallDelaySeconds = 2.6f;
            tvFall.tumbleImpulse = new Vector3(-2.6f, 0.4f, 0.3f);
            tvFall.torqueStrength = 6.0f;

            // Framed Wall Painting (Falls off the North wall during the earthquake!)
            GameObject painting = CreateBox("Framed_Painting_Falling", home.transform, new Vector3(-0.3f, 2.25f, 5.82f), new Vector3(1.55f, 1.05f, 0.08f), mats["Painting"]);
            Rigidbody prb = painting.AddComponent<Rigidbody>();
            prb.mass = 1.6f;
            IndoorFallingProp pFall = painting.AddComponent<IndoorFallingProp>();
            pFall.fallDelaySeconds = 2.8f;
            pFall.tumbleImpulse = new Vector3(0.3f, 0.2f, -2.4f);

            // Potted Indoor Plant
            CreateCylinder("PlantPot", home.transform, new Vector3(-6.2f, 0.35f, -5.0f), new Vector3(0.45f, 0.30f, 0.45f), mats["Brick"]);
            CreateSphere("PlantLeaves", home.transform, new Vector3(-6.2f, 0.90f, -5.0f), new Vector3(0.75f, 0.72f, 0.75f), mats["Foliage2"], false);

            // Study Desk, Kitchen Counter & Refrigerator
            CreateBox("Study_Desk", home.transform, new Vector3(5.2f, 0.45f, 3.2f), new Vector3(2.2f, 0.78f, 1.1f), mats["DarkWood"]);
            CreateBox("Kitchen_Counter", home.transform, new Vector3(5.6f, 0.5f, -1.2f), new Vector3(1.4f, 0.9f, 3.6f), mats["White"]);
            CreateBox("Refrigerator", home.transform, new Vector3(6.1f, 1.15f, -4.0f), new Vector3(0.95f, 2.1f, 0.95f), mats["SilverMetal"]);
            CreateBox("Hall_Console", home.transform, new Vector3(-0.2f, 0.4f, 5.1f), new Vector3(1.8f, 0.65f, 0.8f), mats["DarkWood"]);

            // Tall Bookshelf Packed with 10 Physics Books — shakes, spills books, then ENTIRE SHELF TOPPLES!
            GameObject shelf = new GameObject("Tall_Bookshelf_Unsafe");
            shelf.transform.SetParent(home.transform);
            shelf.transform.localPosition = new Vector3(-6.3f, 0.1f, 3.6f);
            CreateBox("Shelf_Body", shelf.transform, new Vector3(0f, 1.3f, 0f), new Vector3(0.65f, 2.6f, 2.2f), mats["DarkWood"]);
            ShakeableObject shelfShake = shelf.AddComponent<ShakeableObject>();
            shelfShake.motionType = ShakeMotionType.Combined;
            shelfShake.rotationAmplitude = 9.5f;
            shelfShake.positionAmplitude = 0.08f;
            Rigidbody shelfRb = shelf.AddComponent<Rigidbody>();
            shelfRb.mass = 18f;
            IndoorFallingProp shelfTopple = shelf.AddComponent<IndoorFallingProp>();
            shelfTopple.fallDelaySeconds = 5.4f;
            shelfTopple.tumbleImpulse = new Vector3(16f, 2f, 0f);
            shelfTopple.torqueStrength = 12f;

            Material[] bookMats = { mats["BookRed"], mats["BookBlue"], mats["BookGreen"], mats["BookYellow"] };
            for (int i = 0; i < 10; i++)
            {
                int row = i / 5;
                int col = i % 5;
                Vector3 bPos = new Vector3(-5.82f, 1.35f + row * 0.72f, 2.85f + col * 0.36f);
                GameObject book = CreateBox($"FallingBook_{i + 1}", home.transform, bPos, new Vector3(0.24f, 0.34f, 0.09f), bookMats[i % bookMats.Length]);
                Rigidbody brb = book.AddComponent<Rigidbody>();
                brb.mass = 0.6f;
                IndoorFallingProp fp = book.AddComponent<IndoorFallingProp>();
                fp.fallDelaySeconds = 0.7f + i * 0.38f;
                fp.tumbleImpulse = new Vector3(2.2f + (i % 3) * 0.5f, 0.6f, (col - 2) * 0.4f);
            }

            // Indoor Unsafe Trigger next to Bookshelf (only active during earthquake!)
            GameObject indoorHazard = new GameObject("Indoor_UnsafeZone_Bookshelf");
            indoorHazard.transform.SetParent(home.transform);
            indoorHazard.transform.localPosition = new Vector3(-5.2f, 1.2f, 3.6f);
            BoxCollider ihCol = indoorHazard.AddComponent<BoxCollider>();
            ihCol.isTrigger = true;
            ihCol.size = new Vector3(2.2f, 2.4f, 2.8f);
            HazardZone ihz = indoorHazard.AddComponent<HazardZone>();
            ihz.hazardTitle = "UNSECURED TALL BOOKSHELF";
            ihz.safetyMessage = "Stay away from tall shelves and falling books during an earthquake! Take cover under the sturdy dining table instead.";
            ihz.damageAmount = 14f;
            ihz.pointPenalty = 25;
            ihz.activeOnlyDuringEarthquake = true;
            ihz.spawnFallingDebris = false;

            // --- STURDY COVER TABLE + DINING CHAIRS ---
            GameObject tableObj = new GameObject("Sturdy_Dining_Table_Cover");
            tableObj.transform.SetParent(home.transform);
            tableObj.transform.localPosition = new Vector3(-2.6f, 0.1f, 1.8f);

            CreateBox("TableTop", tableObj.transform, new Vector3(0f, 1.15f, 0f), new Vector3(2.6f, 0.16f, 1.9f), mats["OakWood"]);
            CreateBox("Leg_FL", tableObj.transform, new Vector3(-1.12f, 0.55f, -0.78f), new Vector3(0.16f, 1.1f, 0.16f), mats["DarkWood"]);
            CreateBox("Leg_FR", tableObj.transform, new Vector3(1.12f, 0.55f, -0.78f), new Vector3(0.16f, 1.1f, 0.16f), mats["DarkWood"]);
            CreateBox("Leg_BL", tableObj.transform, new Vector3(-1.12f, 0.55f, 0.78f), new Vector3(0.16f, 1.1f, 0.16f), mats["DarkWood"]);
            CreateBox("Leg_BR", tableObj.transform, new Vector3(1.12f, 0.55f, 0.78f), new Vector3(0.16f, 1.1f, 0.16f), mats["DarkWood"]);

            // Decorative Chairs at ends of table
            CreateBox("ChairL_Seat", tableObj.transform, new Vector3(-1.65f, 0.45f, 0f), new Vector3(0.5f, 0.08f, 0.5f), mats["OakWood"], false);
            CreateBox("ChairL_Back", tableObj.transform, new Vector3(-1.86f, 0.85f, 0f), new Vector3(0.08f, 0.82f, 0.5f), mats["OakWood"], false);
            CreateBox("ChairR_Seat", tableObj.transform, new Vector3(1.65f, 0.45f, 0f), new Vector3(0.5f, 0.08f, 0.5f), mats["OakWood"], false);
            CreateBox("ChairR_Back", tableObj.transform, new Vector3(1.86f, 0.85f, 0f), new Vector3(0.08f, 0.82f, 0.5f), mats["OakWood"], false);

            GameObject underAnchor = new GameObject("UnderTableAnchor");
            underAnchor.transform.SetParent(tableObj.transform);
            underAnchor.transform.localPosition = new Vector3(0f, 0.05f, 0f);

            GameObject exitAnchor = new GameObject("ExitStandAnchor");
            exitAnchor.transform.SetParent(tableObj.transform);
            exitAnchor.transform.localPosition = new Vector3(0f, 0.05f, -1.75f);

            GameObject coverRing = CreateMeshObject("Cover_SafeRing", tableObj.transform, ringMesh, mats["SafeGreen"],
                new Vector3(0f, 0.04f, 0f), new Vector3(2.0f, 1f, 2.0f), Vector3.zero, false);
            coverRing.SetActive(false);

            CreateWorldLabel(tableObj.transform, "STURDY TABLE (SAFE COVER)", new Vector3(0f, 1.65f, 0f), Vector3.zero, new Color(0.35f, 1f, 0.6f), 26, true);

            BoxCollider tableTrigger = tableObj.AddComponent<BoxCollider>();
            tableTrigger.isTrigger = true;
            tableTrigger.center = new Vector3(0f, 0.9f, 0f);
            tableTrigger.size = new Vector3(3.4f, 1.8f, 2.8f);

            coverTable = tableObj.AddComponent<CoverTable>();
            coverTable.underTableAnchor = underAnchor.transform;
            coverTable.exitStandAnchor = exitAnchor.transform;
            coverTable.safeIndicatorRing = coverRing;
            SavePrefab(tableObj, $"{PrefabsRoot}/SturdyCoverTable.prefab");

            // --- EMERGENCY EXIT DOOR ---
            GameObject doorRoot = new GameObject("Emergency_Exit_Door");
            doorRoot.transform.SetParent(home.transform);
            doorRoot.transform.localPosition = new Vector3(-0.95f, 0.1f, -6.0f);

            GameObject doorLeaf = CreateBox("DoorLeaf", doorRoot.transform, new Vector3(0.95f, 1.25f, 0f), new Vector3(1.9f, 2.5f, 0.14f), mats["OakWood"]);
            CreateBox("DoorHandle", doorLeaf.transform, new Vector3(0.75f, -0.05f, 0.1f), new Vector3(0.18f, 0.08f, 0.14f), mats["SupplyGold"], false);
            CreateBox("ExitSign_Inside", home.transform, new Vector3(0f, 2.95f, -5.82f), new Vector3(1.5f, 0.42f, 0.08f), mats["SafeGreen"], false);
            CreateWorldLabel(home.transform, "EMERGENCY EXIT", new Vector3(0f, 2.95f, -5.75f), new Vector3(0f, 180f, 0f), Color.white, 26);

            exitDoor = doorRoot.AddComponent<ExitDoor>();
            exitDoor.doorPivot = doorRoot.transform;

            // --- ELEVATOR TRAP ---
            GameObject elev = new GameObject("Elevator_Trap");
            elev.transform.SetParent(home.transform);
            elev.transform.localPosition = new Vector3(4.2f, 0.1f, -5.75f);

            CreateBox("Elev_Frame", elev.transform, new Vector3(0f, 1.4f, 0f), new Vector3(2.2f, 2.8f, 0.25f), mats["Metal"]);
            CreateBox("Elev_DoorL", elev.transform, new Vector3(-0.46f, 1.25f, 0.14f), new Vector3(0.88f, 2.4f, 0.06f), mats["SilverMetal"]);
            CreateBox("Elev_DoorR", elev.transform, new Vector3(0.46f, 1.25f, 0.14f), new Vector3(0.88f, 2.4f, 0.06f), mats["SilverMetal"]);
            CreateBox("Elev_WarningStrip", elev.transform, new Vector3(0f, 2.65f, 0.16f), new Vector3(2.1f, 0.28f, 0.06f), mats["HazardStripes"], false);
            CreateWorldLabel(elev.transform, "ELEVATOR\n(DO NOT USE IN QUAKE)", new Vector3(0f, 3.1f, 0.22f), new Vector3(0f, 180f, 0f), new Color(1f, 0.85f, 0.2f), 22);

            BoxCollider elevCol = elev.AddComponent<BoxCollider>();
            elevCol.isTrigger = true;
            elevCol.center = new Vector3(0f, 1.2f, 0.6f);
            elevCol.size = new Vector3(2.4f, 2.4f, 1.4f);
            elev.AddComponent<ElevatorTrap>();

            // --- MAIN GAS VALVE & ELECTRICAL BREAKER BOX (Kitchen Wall Fire Prevention Bonus!) ---
            GameObject breaker = new GameObject("Utility_Gas_Electrical_Breaker");
            breaker.transform.SetParent(home.transform);
            breaker.transform.localPosition = new Vector3(6.80f, 1.50f, -2.6f);
            breaker.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);
            CreateBox("BreakerBox", breaker.transform, Vector3.zero, new Vector3(0.68f, 0.85f, 0.22f), mats["Metal"]);
            CreateBox("HazardTrim", breaker.transform, new Vector3(0f, 0.36f, 0.12f), new Vector3(0.62f, 0.12f, 0.04f), mats["HazardStripes"], false);
            GameObject indLight = CreateSphere("StatusLED", breaker.transform, new Vector3(0.20f, 0.18f, 0.13f), new Vector3(0.11f, 0.11f, 0.06f), mats["EmergencyRed"], false);
            GameObject leverPivot = new GameObject("LeverPivot");
            leverPivot.transform.SetParent(breaker.transform, false);
            leverPivot.transform.localPosition = new Vector3(-0.08f, -0.05f, 0.12f);
            CreateBox("LeverArm", leverPivot.transform, new Vector3(0f, 0.16f, 0.06f), new Vector3(0.08f, 0.32f, 0.08f), mats["FirstAidRed"], false);
            CreateWorldLabel(breaker.transform, "MAIN GAS & BREAKER\n[E] SHUT OFF AFTER QUAKE", new Vector3(0f, 0.72f, 0.14f), new Vector3(0f, 180f, 0f), new Color(1f, 0.88f, 0.32f), 19, true);

            BoxCollider brCol = breaker.AddComponent<BoxCollider>();
            brCol.isTrigger = true;
            brCol.size = new Vector3(1.5f, 1.6f, 1.8f);
            UtilityShutoff shutoff = breaker.AddComponent<UtilityShutoff>();
            shutoff.switchLever = leverPivot.transform;
            shutoff.indicatorRenderer = indLight.GetComponent<Renderer>();

            // --- LEVEL 1 SECOND SAFE SPOT: INTERIOR LOAD-BEARING HALLWAY WALL (Away from glass windows & tall shelves!) ---
            BuildCustomSafeSpot(home.transform, new Vector3(-5.2f, 0.14f, 4.4f), "INTERIOR LOAD-BEARING WALL",
                "DROP, COVER & HOLD ON (Against Interior Hallway Wall)",
                "Home Backup Safe Spot! If you can't reach the dining table, crouch low against an interior load-bearing wall away from glass windows and tall cabinets!",
                1.35f, new Vector3(1.8f, 0.05f, -0.5f));

            // --- 4 EMERGENCY SUPPLIES (MISSION 1) ---
            EmergencySupplyItem s1 = BuildSupplyItem("Supply_FirstAidKit", home.transform, new Vector3(-3.3f, 0.82f, -2.5f),
                0, "First-Aid Kit",
                "A First-Aid Kit provides sterile bandages, antiseptics, and essential medicines to stop bleeding and treat wounds after an earthquake.",
                mats["FirstAidRed"], true, false, true, false, false);
            SavePrefab(s1.gameObject, $"{PrefabsRoot}/EmergencySupply.prefab");
            supplies.Add(s1);

            supplies.Add(BuildSupplyItem("Supply_Flashlight", home.transform, new Vector3(5.2f, 1.05f, 3.2f),
                1, "Flashlight",
                "Power outages are common during earthquakes. A reliable flashlight helps you see safely in the dark without open flames.",
                mats["SupplyGold"], false, true, false, false, false));

            supplies.Add(BuildSupplyItem("Supply_BottledWater", home.transform, new Vector3(5.4f, 1.20f, -1.2f),
                2, "Bottled Water",
                "Store at least 1 gallon (4 liters) of clean drinking water per person per day for at least 3 days in your family emergency kit.",
                mats["WaterBlue"], false, false, false, true, false));

            supplies.Add(BuildSupplyItem("Supply_EmergencyBag", home.transform, new Vector3(-0.2f, 0.96f, 5.05f),
                3, "Emergency Go-Bag",
                "Keep a packed Emergency Go-Bag with food rations, rescue whistle, radio, IDs, and emergency contacts ready to grab!",
                mats["GoBagOrange"], false, false, false, false, true));

            // --- ENHANCED FILIPINO HOME ARCHITECTURE, COZY INTERIOR & FRONT PORCH ---
            EnhanceBarangayHouseDetails(home.transform);
        }

        private static void EnhanceBarangayHouseDetails(Transform home)
        {
            // 1. Interior Wooden Baseboards, Crown Molding & Exposed Ceiling Beams (finished home look!)
            CreateBox("Baseboard_N", home, new Vector3(0f, 0.18f, 5.86f), new Vector3(13.8f, 0.16f, 0.05f), mats["DarkWood"], false);
            CreateBox("Baseboard_W", home, new Vector3(-6.86f, 0.18f, 0f), new Vector3(0.05f, 0.16f, 11.8f), mats["DarkWood"], false);
            CreateBox("Baseboard_E", home, new Vector3(6.86f, 0.18f, 0f), new Vector3(0.05f, 0.16f, 11.8f), mats["DarkWood"], false);
            for (int bm = -1; bm <= 1; bm++)
                CreateBox($"HouseCeilingBeam_{bm + 1}", home, new Vector3(bm * 3.8f, 3.50f, 0f), new Vector3(0.24f, 0.18f, 11.8f), mats["OakWood"], false);

            // Framed Window Trim & Decorative Curtains around South & North Shattering Windows
            CreateBox("WinS_FrameT", home, new Vector3(-4.2f, 2.70f, -5.86f), new Vector3(2.48f, 0.10f, 0.10f), mats["OakWood"], false);
            CreateBox("WinS_FrameB", home, new Vector3(-4.2f, 1.30f, -5.85f), new Vector3(2.52f, 0.12f, 0.16f), mats["OakWood"], false);
            CreateBox("WinS_CurtainL", home, new Vector3(-5.32f, 1.98f, -5.82f), new Vector3(0.32f, 1.50f, 0.08f), mats["ShirtTeal"], false);
            CreateBox("WinS_CurtainR", home, new Vector3(-3.08f, 1.98f, -5.82f), new Vector3(0.32f, 1.50f, 0.08f), mats["ShirtTeal"], false);

            CreateBox("WinN_FrameT", home, new Vector3(-3.0f, 2.70f, 5.86f), new Vector3(2.88f, 0.10f, 0.10f), mats["OakWood"], false);
            CreateBox("WinN_FrameB", home, new Vector3(-3.0f, 1.30f, 5.85f), new Vector3(2.92f, 0.12f, 0.16f), mats["OakWood"], false);
            CreateBox("WinN_CurtainL", home, new Vector3(-4.32f, 1.98f, 5.82f), new Vector3(0.34f, 1.50f, 0.08f), mats["ShirtTeal"], false);
            CreateBox("WinN_CurtainR", home, new Vector3(-1.68f, 1.98f, 5.82f), new Vector3(0.34f, 1.50f, 0.08f), mats["ShirtTeal"], false);

            // 2. Living Room Throw Pillows, Spinning Ceiling Fan, Wall Clock & Family Photo Wall!
            GameObject p1 = CreateBox("SofaPillow_1", home, new Vector3(-5.45f, 0.78f, -3.25f), new Vector3(0.28f, 0.34f, 0.36f), mats["ShirtCoral"], false);
            p1.transform.localRotation = Quaternion.Euler(0f, 0f, -18f);
            GameObject p2 = CreateBox("SofaPillow_2", home, new Vector3(-5.45f, 0.78f, -2.50f), new Vector3(0.28f, 0.34f, 0.36f), mats["SupplyGold"], false);
            p2.transform.localRotation = Quaternion.Euler(0f, 0f, -15f);
            GameObject p3 = CreateBox("SofaPillow_3", home, new Vector3(-5.45f, 0.78f, -1.75f), new Vector3(0.28f, 0.34f, 0.36f), mats["ShirtTeal"], false);
            p3.transform.localRotation = Quaternion.Euler(0f, 0f, -18f);

            // Living Room Spinning Ceiling Fan (stops automatically on earthquake blackout!)
            GameObject homeFan = new GameObject("House_LivingRoom_CeilingFan");
            homeFan.transform.SetParent(home, false);
            homeFan.transform.localPosition = new Vector3(-3.6f, 3.42f, -2.4f);
            CreateCylinder("FanRod", homeFan.transform, new Vector3(0f, 0.12f, 0f), new Vector3(0.07f, 0.18f, 0.07f), mats["OakWood"], false);
            GameObject fanHub = new GameObject("FanHub");
            fanHub.transform.SetParent(homeFan.transform, false);
            CreateCylinder("HubCore", fanHub.transform, Vector3.zero, new Vector3(0.30f, 0.10f, 0.30f), mats["DarkWood"], false);
            CreateBox("BladeA", fanHub.transform, Vector3.zero, new Vector3(1.85f, 0.035f, 0.20f), mats["OakWood"], false);
            CreateBox("BladeB", fanHub.transform, Vector3.zero, new Vector3(0.20f, 0.035f, 1.85f), mats["OakWood"], false);
            CeilingFanSpinner hSpin = homeFan.AddComponent<CeilingFanSpinner>();
            hSpin.bladesHub = fanHub.transform;
            hSpin.normalSpinSpeed = 210f;

            // TV Console Soundbar & Cable Box + Dining Table Centerpiece (Runner, Fruit Bowl & Water Pitcher)
            CreateBox("TV_Soundbar", home, new Vector3(1.05f, 0.70f, -3.6f), new Vector3(0.14f, 0.09f, 1.25f), mats["ShoeDark"], false);
            CreateBox("TV_CableBox", home, new Vector3(1.15f, 0.70f, -2.85f), new Vector3(0.28f, 0.08f, 0.36f), mats["Tire"], false);
            CreateSphere("TV_CableLED", home, new Vector3(1.00f, 0.70f, -2.85f), new Vector3(0.04f, 0.04f, 0.04f), mats["SafeGreen"], false);

            CreateBox("DiningRunner", home, new Vector3(-2.6f, 1.34f, 1.8f), new Vector3(2.35f, 0.02f, 0.62f), mats["ShirtCoral"], false);
            CreateCylinder("FruitBowl", home, new Vector3(-2.6f, 1.42f, 1.8f), new Vector3(0.42f, 0.09f, 0.42f), mats["White"], false);
            CreateSphere("FruitMango1", home, new Vector3(-2.68f, 1.50f, 1.76f), new Vector3(0.14f, 0.12f, 0.14f), mats["SupplyGold"], false);
            CreateSphere("FruitMango2", home, new Vector3(-2.52f, 1.50f, 1.85f), new Vector3(0.14f, 0.12f, 0.14f), mats["GoBagOrange"], false);
            CreateSphere("FruitApple", home, new Vector3(-2.58f, 1.51f, 1.72f), new Vector3(0.13f, 0.13f, 0.13f), mats["FirstAidRed"], false);
            CreateCylinder("WaterPitcher", home, new Vector3(-2.05f, 1.52f, 1.82f), new Vector3(0.16f, 0.18f, 0.16f), mats["WaterBlue"], false);

            // Family Photo Frame Trio on West Wall & Wall Clock on Partition Wall
            for (int fp = 0; fp < 3; fp++)
            {
                float fz = -3.4f + fp * 0.95f;
                CreateBox($"FamilyFrame_{fp}", home, new Vector3(-6.84f, 2.25f, fz), new Vector3(0.06f, 0.56f, 0.68f), mats["DarkWood"], false);
                CreateBox($"FamilyPhoto_{fp}", home, new Vector3(-6.80f, 2.25f, fz), new Vector3(0.04f, 0.44f, 0.56f), mats["Painting"], false);
            }
            CreateCylinder("HomeClockRim", home, new Vector3(1.66f, 2.65f, 3.8f), new Vector3(0.56f, 0.06f, 0.56f), mats["DarkWood"], false).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            CreateCylinder("HomeClockFace", home, new Vector3(1.63f, 2.65f, 3.8f), new Vector3(0.48f, 0.05f, 0.48f), mats["White"], false).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);

            // 3. Detailed Filipino Kitchen (Upper Cabinets, Tile Backsplash, Gas Stove, Rice Cooker, Sink & Fridge Handles!)
            CreateBox("Kitchen_Backsplash", home, new Vector3(6.83f, 1.48f, -1.2f), new Vector3(0.06f, 1.05f, 3.65f), mats["WaterBlue"], false);
            CreateBox("Kitchen_UpperCab", home, new Vector3(6.48f, 2.45f, -1.2f), new Vector3(0.72f, 0.92f, 3.60f), mats["OakWood"], false);
            CreateBox("Kitchen_StoveBase", home, new Vector3(5.65f, 0.98f, -2.35f), new Vector3(0.82f, 0.08f, 1.05f), mats["SilverMetal"], false);
            CreateCylinder("StoveBurner1", home, new Vector3(5.65f, 1.04f, -2.62f), new Vector3(0.32f, 0.03f, 0.32f), mats["ShoeDark"], false);
            CreateCylinder("StoveBurner2", home, new Vector3(5.65f, 1.04f, -2.08f), new Vector3(0.32f, 0.03f, 0.32f), mats["ShoeDark"], false);
            // Classic Filipino Rice Cooker on Kitchen Counter!
            CreateCylinder("RiceCookerBody", home, new Vector3(5.72f, 1.12f, -0.15f), new Vector3(0.42f, 0.17f, 0.42f), mats["White"], false);
            CreateCylinder("RiceCookerLid", home, new Vector3(5.72f, 1.30f, -0.15f), new Vector3(0.40f, 0.04f, 0.40f), mats["SilverMetal"], false);
            CreateSphere("RiceCookerLED", home, new Vector3(5.50f, 1.12f, -0.15f), new Vector3(0.05f, 0.05f, 0.05f), mats["GoBagOrange"], false);
            // Kitchen Sink & Chrome Faucet
            CreateBox("KitchenSinkBasin", home, new Vector3(5.75f, 0.96f, 0.38f), new Vector3(0.68f, 0.04f, 0.62f), mats["SilverMetal"], false);
            CreateCylinder("SinkFaucet", home, new Vector3(6.10f, 1.16f, 0.38f), new Vector3(0.06f, 0.22f, 0.06f), mats["SilverMetal"], false);
            // Refrigerator Handles & Colorful Magnets
            CreateBox("FridgeHandleTop", home, new Vector3(5.59f, 1.68f, -3.72f), new Vector3(0.06f, 0.42f, 0.06f), mats["ShoeDark"], false);
            CreateBox("FridgeHandleBot", home, new Vector3(5.59f, 1.08f, -3.72f), new Vector3(0.06f, 0.56f, 0.06f), mats["ShoeDark"], false);
            CreateBox("FridgeMagnet1", home, new Vector3(5.61f, 1.82f, -4.15f), new Vector3(0.03f, 0.12f, 0.16f), mats["SupplyGold"], false);
            CreateBox("FridgeMagnet2", home, new Vector3(5.61f, 1.64f, -4.22f), new Vector3(0.03f, 0.14f, 0.14f), mats["FirstAidRed"], false);

            // 4. Study Desk Computer, Desk Lamp, Chair & Wardrobe in Study/Hall Corner!
            CreateBox("StudyMonitorBase", home, new Vector3(5.85f, 0.87f, 3.25f), new Vector3(0.24f, 0.05f, 0.32f), mats["ShoeDark"], false);
            CreateBox("StudyMonitorScreen", home, new Vector3(5.90f, 1.18f, 3.25f), new Vector3(0.08f, 0.48f, 0.72f), mats["TVScreen"], false);
            CreateBox("StudyKeyboard", home, new Vector3(5.48f, 0.86f, 3.25f), new Vector3(0.22f, 0.03f, 0.52f), mats["ShoeDark"], false);
            CreateCylinder("StudyLampBase", home, new Vector3(4.55f, 0.88f, 3.55f), new Vector3(0.20f, 0.05f, 0.20f), mats["SilverMetal"], false);
            CreateSphere("StudyLampShade", home, new Vector3(4.55f, 1.24f, 3.55f), new Vector3(0.28f, 0.22f, 0.28f), mats["LampGlow"], false);
            CreateBox("StudyChairSeat", home, new Vector3(5.2f, 0.46f, 2.25f), new Vector3(0.56f, 0.08f, 0.54f), mats["Sofa"], false);
            CreateBox("StudyChairBack", home, new Vector3(5.2f, 0.84f, 1.98f), new Vector3(0.56f, 0.68f, 0.08f), mats["Sofa"], false);
            CreateBox("BedroomWardrobe", home, new Vector3(4.8f, 1.35f, 5.45f), new Vector3(2.2f, 2.5f, 0.78f), mats["OakWood"]);
            CreateBox("WardrobeHandleL", home, new Vector3(4.65f, 1.35f, 5.04f), new Vector3(0.05f, 0.32f, 0.05f), mats["SupplyGold"], false);
            CreateBox("WardrobeHandleR", home, new Vector3(4.95f, 1.35f, 5.04f), new Vector3(0.05f, 0.32f, 0.05f), mats["SupplyGold"], false);

            // 4B. RICH FILIPINO FAMILY HOME UPGRADES (Living Room, Dining, Kitchen & Bedroom Nook — all walkways & supplies clear!)
            // Split-Type Living Room Air Conditioner (high on West wall) + Standing Electric Fan (stops on quake power outage!)
            GameObject acUnit = new GameObject("HomeAC_Unit");
            acUnit.transform.SetParent(home, false);
            acUnit.transform.localPosition = new Vector3(-6.76f, 3.06f, -2.50f);
            CreateBox("AC_Body", acUnit.transform, Vector3.zero, new Vector3(0.24f, 0.32f, 1.28f), mats["White"], false);
            CreateBox("AC_Vent", acUnit.transform, new Vector3(0.12f, -0.09f, 0f), new Vector3(0.04f, 0.07f, 1.12f), mats["ShoeDark"], false);
            CreateSphere("AC_PowerLED", acUnit.transform, new Vector3(0.13f, 0.06f, 0.48f), new Vector3(0.04f, 0.04f, 0.04f), mats["SafeGreen"], false);

            GameObject standFan = new GameObject("HomeStandFan");
            standFan.transform.SetParent(home, false);
            standFan.transform.localPosition = new Vector3(-6.18f, 0.12f, -0.35f);
            CreateCylinder("FanBase", standFan.transform, new Vector3(0f, 0.04f, 0f), new Vector3(0.46f, 0.05f, 0.46f), mats["White"], false);
            CreateCylinder("FanPole", standFan.transform, new Vector3(0f, 0.62f, 0f), new Vector3(0.06f, 0.56f, 0.06f), mats["SilverMetal"], false);
            CreateBox("FanMotor", standFan.transform, new Vector3(-0.08f, 1.24f, 0f), new Vector3(0.22f, 0.18f, 0.18f), mats["ShirtBlue"], false);
            CreateCylinder("FanCageRim", standFan.transform, new Vector3(0.08f, 1.24f, 0f), new Vector3(0.54f, 0.06f, 0.54f), mats["SilverMetal"], false).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            GameObject sfPivot = new GameObject("StandFanBlades");
            sfPivot.transform.SetParent(standFan.transform, false);
            sfPivot.transform.localPosition = new Vector3(0.09f, 1.24f, 0f);
            sfPivot.transform.localRotation = Quaternion.Euler(0f, 0f, -90f);
            CreateCylinder("SF_Center", sfPivot.transform, Vector3.zero, new Vector3(0.12f, 0.05f, 0.12f), mats["White"], false);
            CreateBox("SF_BladeA", sfPivot.transform, Vector3.zero, new Vector3(0.44f, 0.02f, 0.09f), mats["WaterBlue"], false);
            CreateBox("SF_BladeB", sfPivot.transform, Vector3.zero, new Vector3(0.09f, 0.02f, 0.44f), mats["WaterBlue"], false);
            CeilingFanSpinner sfSpin = standFan.AddComponent<CeilingFanSpinner>();
            sfSpin.bladesHub = sfPivot.transform;
            sfSpin.normalSpinSpeed = 420f;

            // Cozy Standing Floor Lamp in Living Room Corner + Coffee Table Remote & Magazine (clear of First-Aid Kit!)
            GameObject floorLamp = new GameObject("LivingRoom_FloorLamp");
            floorLamp.transform.SetParent(home, false);
            floorLamp.transform.localPosition = new Vector3(-6.15f, 0.12f, -4.22f);
            CreateCylinder("FL_Base", floorLamp.transform, new Vector3(0f, 0.04f, 0f), new Vector3(0.36f, 0.04f, 0.36f), mats["DarkWood"], false);
            CreateCylinder("FL_Stem", floorLamp.transform, new Vector3(0f, 0.85f, 0f), new Vector3(0.05f, 0.82f, 0.05f), mats["DarkWood"], false);
            CreateCylinder("FL_Shade", floorLamp.transform, new Vector3(0f, 1.66f, 0f), new Vector3(0.42f, 0.24f, 0.42f), mats["LampGlow"], false);
            CreateBox("CoffeeTable_Remote", home, new Vector3(-3.22f, 0.62f, -1.85f), new Vector3(0.08f, 0.03f, 0.22f), mats["ShoeDark"], false);
            CreateBox("CoffeeTable_Magazine", home, new Vector3(-3.35f, 0.615f, -3.12f), new Vector3(0.32f, 0.025f, 0.26f), mats["ShirtBlue"], false);

            // Entryway Wooden Shoe Rack with Colorful Filipino Tsinelas & Umbrella Stand (West of Front Door, walkway clear!)
            GameObject shoeRack = new GameObject("Entry_ShoeRack");
            shoeRack.transform.SetParent(home, false);
            shoeRack.transform.localPosition = new Vector3(-2.35f, 0.12f, -5.60f);
            CreateBox("RackTop", shoeRack.transform, new Vector3(0f, 0.48f, 0f), new Vector3(1.10f, 0.06f, 0.40f), mats["OakWood"], false);
            CreateBox("RackMid", shoeRack.transform, new Vector3(0f, 0.24f, 0f), new Vector3(1.04f, 0.05f, 0.36f), mats["OakWood"], false);
            CreateBox("RackSideL", shoeRack.transform, new Vector3(-0.52f, 0.25f, 0f), new Vector3(0.06f, 0.50f, 0.38f), mats["DarkWood"], false);
            CreateBox("RackSideR", shoeRack.transform, new Vector3(0.52f, 0.25f, 0f), new Vector3(0.06f, 0.50f, 0.38f), mats["DarkWood"], false);
            Material[] slipperMats = { mats["ShirtCoral"], mats["WaterBlue"], mats["SafeGreen"] };
            for (int sl = 0; sl < 3; sl++)
            {
                float sx = -0.32f + sl * 0.32f;
                CreateBox($"SlipperL_{sl}", shoeRack.transform, new Vector3(sx - 0.06f, 0.29f, 0.02f), new Vector3(0.09f, 0.04f, 0.22f), slipperMats[sl], false);
                CreateBox($"SlipperR_{sl}", shoeRack.transform, new Vector3(sx + 0.06f, 0.29f, 0.02f), new Vector3(0.09f, 0.04f, 0.22f), slipperMats[sl], false);
            }
            CreateCylinder("UmbrellaStand", shoeRack.transform, new Vector3(-0.74f, 0.26f, 0f), new Vector3(0.24f, 0.26f, 0.24f), mats["Brick"], false);
            CreateCylinder("UmbrellaShaft", shoeRack.transform, new Vector3(-0.74f, 0.52f, 0f), new Vector3(0.06f, 0.36f, 0.06f), mats["ShirtBlue"], false);

            // Family DRRM Emergency Plan Poster above TV (Partition_South, facing West into Living Room)
            CreateBox("DRRM_PlanFrame", home, new Vector3(1.68f, 2.30f, -3.60f), new Vector3(0.06f, 0.88f, 1.38f), mats["TeacherUniformTrim"], false);
            CreateBox("DRRM_PlanAccent", home, new Vector3(1.64f, 2.66f, -3.60f), new Vector3(0.03f, 0.14f, 1.32f), mats["SafeGreen"], false);
            CreateWorldLabel(home, "FAMILY DRRM PLAN\nDROP - COVER - HOLD\nEVACUATE TO PLAZA", new Vector3(1.62f, 2.24f, -3.60f), new Vector3(0f, 90f, 0f), new Color(1f, 0.94f, 0.52f), 14);

            // Dining Room Upgrades: 2 Extra North-Side Dining Chairs (South crawl-in path 100% open!), Wall Art, Key Rack & 5-Gallon Water Dispenser
            for (int dc = 0; dc < 2; dc++)
            {
                float dcx = -3.15f + dc * 1.10f;
                CreateBox($"DiningChairN_Seat_{dc}", home, new Vector3(dcx, 0.55f, 3.02f), new Vector3(0.50f, 0.08f, 0.48f), mats["OakWood"], false);
                CreateBox($"DiningChairN_Back_{dc}", home, new Vector3(dcx, 0.95f, 3.24f), new Vector3(0.50f, 0.80f, 0.08f), mats["OakWood"], false);
                CreateBox($"DiningChairN_LegL_{dc}", home, new Vector3(dcx - 0.20f, 0.32f, 2.84f), new Vector3(0.07f, 0.44f, 0.07f), mats["DarkWood"], false);
                CreateBox($"DiningChairN_LegR_{dc}", home, new Vector3(dcx + 0.20f, 0.32f, 2.84f), new Vector3(0.07f, 0.44f, 0.07f), mats["DarkWood"], false);
            }
            CreateBox("DiningWallArtFrame", home, new Vector3(1.68f, 2.22f, 2.75f), new Vector3(0.06f, 0.78f, 1.18f), mats["DarkWood"], false);
            CreateBox("DiningWallArtCanvas", home, new Vector3(1.64f, 2.22f, 2.75f), new Vector3(0.04f, 0.66f, 1.06f), mats["Painting"], false);
            CreateBox("HallKeyRack", home, new Vector3(1.12f, 1.78f, 5.84f), new Vector3(0.68f, 0.16f, 0.05f), mats["OakWood"], false);
            for (int hk = -1; hk <= 1; hk++)
                CreateSphere($"KeyHook_{hk + 1}", home, new Vector3(1.12f + hk * 0.20f, 1.76f, 5.79f), new Vector3(0.05f, 0.05f, 0.05f), mats["SupplyGold"], false);

            GameObject waterDisp = new GameObject("WaterDispenser_Home");
            waterDisp.transform.SetParent(home, false);
            waterDisp.transform.localPosition = new Vector3(1.28f, 0.12f, 4.78f);
            CreateBox("WD_Body", waterDisp.transform, new Vector3(0f, 0.50f, 0f), new Vector3(0.42f, 1.00f, 0.42f), mats["White"], false);
            CreateBox("WD_Recess", waterDisp.transform, new Vector3(-0.18f, 0.72f, 0f), new Vector3(0.10f, 0.26f, 0.28f), mats["ShoeDark"], false);
            CreateCylinder("WD_Jug", waterDisp.transform, new Vector3(0f, 1.24f, 0f), new Vector3(0.34f, 0.26f, 0.34f), mats["WaterBlue"], false);

            // Filipino Kitchen Upgrades: Microwave atop Fridge, Red LPG Gasul Tank, Kaldero Pot, Kawali Pan, Dish Rack, Spice Shelf, Trash Bin & Pendant Lamp
            GameObject micro = new GameObject("Kitchen_Microwave");
            micro.transform.SetParent(home, false);
            micro.transform.localPosition = new Vector3(6.05f, 2.40f, -4.00f);
            CreateBox("MW_Body", micro.transform, Vector3.zero, new Vector3(0.46f, 0.36f, 0.62f), mats["White"], false);
            CreateBox("MW_Window", micro.transform, new Vector3(-0.24f, 0.01f, -0.06f), new Vector3(0.03f, 0.24f, 0.38f), mats["TVScreen"], false);
            CreateBox("MW_Keypad", micro.transform, new Vector3(-0.24f, 0.01f, 0.21f), new Vector3(0.03f, 0.24f, 0.12f), mats["ShoeDark"], false);

            GameObject lpg = new GameObject("LPG_GasTank");
            lpg.transform.SetParent(home, false);
            lpg.transform.localPosition = new Vector3(5.95f, 0.12f, -3.26f);
            CreateCylinder("LPG_Cyl", lpg.transform, new Vector3(0f, 0.34f, 0f), new Vector3(0.36f, 0.34f, 0.36f), mats["FirstAidRed"], false);
            CreateCylinder("LPG_Collar", lpg.transform, new Vector3(0f, 0.72f, 0f), new Vector3(0.22f, 0.07f, 0.22f), mats["FirstAidRed"], false);
            CreateCylinder("LPG_Valve", lpg.transform, new Vector3(0f, 0.78f, 0f), new Vector3(0.08f, 0.06f, 0.08f), mats["SupplyGold"], false);

            // Kaldero Pot & Kawali Frying Pan on Gas Stove Burners
            CreateCylinder("Kaldero_Pot", home, new Vector3(5.65f, 1.18f, -2.08f), new Vector3(0.32f, 0.14f, 0.32f), mats["SilverMetal"], false);
            CreateCylinder("Kaldero_Knob", home, new Vector3(5.65f, 1.34f, -2.08f), new Vector3(0.07f, 0.03f, 0.07f), mats["ShoeDark"], false);
            CreateCylinder("Kawali_Pan", home, new Vector3(5.65f, 1.09f, -2.62f), new Vector3(0.34f, 0.05f, 0.34f), mats["ShoeDark"], false);
            CreateBox("Kawali_Handle", home, new Vector3(5.32f, 1.11f, -2.62f), new Vector3(0.34f, 0.04f, 0.05f), mats["DarkWood"], false);

            // Wall-Mounted Dish Rack above Sink, Spice Rack above Stove, Trash Bin, Kitchen Rug & Hanging Pendant Light
            CreateBox("Kitchen_DishRack", home, new Vector3(6.62f, 1.56f, 0.38f), new Vector3(0.28f, 0.05f, 0.68f), mats["SilverMetal"], false);
            for (int pl = 0; pl < 4; pl++)
                CreateCylinder($"DishPlate_{pl}", home, new Vector3(6.60f, 1.70f, 0.16f + pl * 0.14f), new Vector3(0.24f, 0.02f, 0.24f), mats["White"], false).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            CreateBox("Kitchen_SpiceShelf", home, new Vector3(6.70f, 1.66f, -2.35f), new Vector3(0.18f, 0.04f, 0.85f), mats["OakWood"], false);
            Material[] spiceMats = { mats["FirstAidRed"], mats["SupplyGold"], mats["SafeGreen"], mats["GoBagOrange"] };
            for (int sp = 0; sp < 4; sp++)
                CreateCylinder($"SpiceJar_{sp}", home, new Vector3(6.68f, 1.76f, -2.62f + sp * 0.18f), new Vector3(0.09f, 0.09f, 0.09f), spiceMats[sp], false);
            CreateCylinder("Kitchen_TrashBin", home, new Vector3(5.96f, 0.36f, 0.96f), new Vector3(0.36f, 0.28f, 0.36f), mats["SilverMetal"], false);
            CreateCylinder("Kitchen_TrashLid", home, new Vector3(5.96f, 0.65f, 0.96f), new Vector3(0.38f, 0.03f, 0.38f), mats["ShoeDark"], false);
            CreateBox("Kitchen_FloorMat", home, new Vector3(4.55f, 0.115f, 0.25f), new Vector3(0.75f, 0.015f, 1.25f), mats["ShirtTeal"], false);
            CreateCylinder("Kitchen_PendantCord", home, new Vector3(5.20f, 3.40f, -1.20f), new Vector3(0.04f, 0.24f, 0.04f), mats["ShoeDark"], false);
            CreateCylinder("Kitchen_PendantShade", home, new Vector3(5.20f, 3.12f, -1.20f), new Vector3(0.42f, 0.14f, 0.42f), mats["LampGlow"], false);

            // Cozy Bedroom Nook (East side of Partition_North: Wooden Single Bed, Pillows, Quilt, Nightstand & Study Wi-Fi Router/Map!)
            GameObject bed = new GameObject("Home_Bedroom_Bed");
            bed.transform.SetParent(home, false);
            bed.transform.localPosition = new Vector3(2.65f, 0.12f, 4.55f);
            CreateBox("Bed_Frame", bed.transform, new Vector3(0f, 0.24f, 0f), new Vector3(1.36f, 0.34f, 2.18f), mats["DarkWood"]);
            CreateBox("Bed_Headboard", bed.transform, new Vector3(0f, 0.68f, 1.06f), new Vector3(1.40f, 1.10f, 0.10f), mats["OakWood"], false);
            CreateBox("Bed_Mattress", bed.transform, new Vector3(0f, 0.49f, -0.02f), new Vector3(1.28f, 0.22f, 2.04f), mats["White"], false);
            CreateBox("Bed_Blanket", bed.transform, new Vector3(0f, 0.56f, -0.34f), new Vector3(1.32f, 0.14f, 1.42f), mats["ShirtBlue"], false);
            CreateBox("Bed_BlanketTrim", bed.transform, new Vector3(0f, 0.635f, 0.30f), new Vector3(1.33f, 0.04f, 0.16f), mats["SupplyGold"], false);
            CreateBox("Bed_PillowL", bed.transform, new Vector3(-0.30f, 0.66f, 0.74f), new Vector3(0.50f, 0.14f, 0.34f), mats["ShirtCoral"], false);
            CreateBox("Bed_PillowR", bed.transform, new Vector3(0.30f, 0.66f, 0.74f), new Vector3(0.50f, 0.14f, 0.34f), mats["White"], false);

            GameObject nightstand = new GameObject("Bedside_Nightstand");
            nightstand.transform.SetParent(home, false);
            nightstand.transform.localPosition = new Vector3(2.26f, 0.12f, 2.86f);
            CreateBox("NS_Body", nightstand.transform, new Vector3(0f, 0.30f, 0f), new Vector3(0.52f, 0.56f, 0.50f), mats["OakWood"], false);
            CreateBox("NS_Clock", nightstand.transform, new Vector3(0f, 0.65f, 0f), new Vector3(0.18f, 0.12f, 0.10f), mats["ShoeDark"], false);
            CreateBox("NS_ClockGlow", nightstand.transform, new Vector3(0.10f, 0.65f, 0f), new Vector3(0.02f, 0.07f, 0.08f), mats["SafeGreen"], false);

            // Study Corner Upgrades: Philippine Map Poster above Study Desk & Home Wi-Fi Router (clear of Flashlight!)
            CreateBox("Study_PHMapFrame", home, new Vector3(6.84f, 2.24f, 3.25f), new Vector3(0.05f, 0.88f, 1.32f), mats["TeacherUniformTrim"], false);
            CreateBox("Study_PHMapInner", home, new Vector3(6.80f, 2.24f, 3.25f), new Vector3(0.03f, 0.76f, 1.20f), mats["WaterBlue"], false);
            CreateWorldLabel(home, "PHILIPPINES\nFAULT & DRRM MAP", new Vector3(6.77f, 2.24f, 3.25f), new Vector3(0f, 90f, 0f), Color.white, 15);
            CreateBox("Home_WiFiRouter", home, new Vector3(6.05f, 0.88f, 2.78f), new Vector3(0.24f, 0.06f, 0.30f), mats["ShoeDark"], false);
            CreateCylinder("RouterAntL", home, new Vector3(6.14f, 1.02f, 2.68f), new Vector3(0.025f, 0.14f, 0.025f), mats["ShoeDark"], false);
            CreateCylinder("RouterAntR", home, new Vector3(6.14f, 1.02f, 2.88f), new Vector3(0.025f, 0.14f, 0.025f), mats["ShoeDark"], false);
            CreateSphere("RouterLED", home, new Vector3(5.92f, 0.89f, 2.78f), new Vector3(0.035f, 0.035f, 0.035f), mats["SafeGreen"], false);

            // 5. Welcoming Filipino Covered Front Porch, Porch Lights, Flower Boxes & Front Yard Picket Fence!
            // Keep x in [-2.2, +2.2] completely open & obstacle-free for smooth evacuation!
            CreateBox("Porch_Slab", home, new Vector3(0f, 0.04f, -7.25f), new Vector3(8.2f, 0.08f, 2.5f), mats["Sidewalk"], false);
            CreateBox("Porch_Canopy", home, new Vector3(0f, 3.45f, -7.35f), new Vector3(8.6f, 0.20f, 2.8f), mats["Roof"], false);
            CreateBox("Porch_CanopyTrim", home, new Vector3(0f, 3.35f, -8.72f), new Vector3(8.65f, 0.14f, 0.10f), mats["White"], false);
            CreateBox("Porch_PillarL", home, new Vector3(-3.8f, 1.72f, -8.35f), new Vector3(0.28f, 3.38f, 0.28f), mats["White"]);
            CreateBox("Porch_PillarR", home, new Vector3(3.8f, 1.72f, -8.35f), new Vector3(0.28f, 3.38f, 0.28f), mats["White"]);
            CreateBox("Porch_PillarBaseL", home, new Vector3(-3.8f, 0.28f, -8.35f), new Vector3(0.42f, 0.52f, 0.42f), mats["Brick"], false);
            CreateBox("Porch_PillarBaseR", home, new Vector3(3.8f, 0.28f, -8.35f), new Vector3(0.42f, 0.52f, 0.42f), mats["Brick"], false);
            CreateBox("Porch_WelcomeMat", home, new Vector3(0f, 0.09f, -6.95f), new Vector3(1.85f, 0.03f, 0.95f), mats["Rug"], false);
            CreateBox("Porch_LanternL", home, new Vector3(-1.45f, 2.38f, -6.18f), new Vector3(0.20f, 0.32f, 0.18f), mats["LampGlow"], false);
            CreateBox("Porch_LanternR", home, new Vector3(1.45f, 2.38f, -6.18f), new Vector3(0.20f, 0.32f, 0.18f), mats["LampGlow"], false);
            CreateBox("HouseNumberPlaque", home, new Vector3(0f, 3.05f, -6.16f), new Vector3(3.25f, 0.50f, 0.08f), mats["TeacherUniformTrim"], false);
            CreateBox("HouseNumberBorder", home, new Vector3(0f, 2.81f, -6.18f), new Vector3(3.28f, 0.06f, 0.08f), mats["SupplyGold"], false);
            CreateWorldLabel(home, "#14 RIZAL ST. — BARANGAY HOME", new Vector3(0f, 3.06f, -6.23f), Vector3.zero, new Color(1f, 0.94f, 0.48f), 20);

            // Cozy Wooden Porch Bench (Right Side of Porch, well clear of center walkway x in [-2.2, +2.2]!) + Hanging Flower Baskets
            GameObject porchBench = new GameObject("PorchBench_R");
            porchBench.transform.SetParent(home, false);
            porchBench.transform.localPosition = new Vector3(2.90f, 0.08f, -6.68f);
            CreateBox("PB_Seat", porchBench.transform, new Vector3(0f, 0.42f, 0f), new Vector3(1.45f, 0.09f, 0.52f), mats["OakWood"], false);
            CreateBox("PB_Back", porchBench.transform, new Vector3(0f, 0.78f, 0.22f), new Vector3(1.45f, 0.44f, 0.08f), mats["OakWood"], false);
            CreateBox("PB_LegL", porchBench.transform, new Vector3(-0.62f, 0.22f, 0f), new Vector3(0.10f, 0.44f, 0.46f), mats["DarkWood"], false);
            CreateBox("PB_LegR", porchBench.transform, new Vector3(0.62f, 0.22f, 0f), new Vector3(0.10f, 0.44f, 0.46f), mats["DarkWood"], false);

            for (int hb = 0; hb < 2; hb++)
            {
                float hbx = hb == 0 ? -2.85f : 2.85f;
                CreateCylinder($"HangBasketChain_{hb}", home, new Vector3(hbx, 3.16f, -8.32f), new Vector3(0.03f, 0.22f, 0.03f), mats["Metal"], false);
                CreateCylinder($"HangBasketPot_{hb}", home, new Vector3(hbx, 2.86f, -8.32f), new Vector3(0.38f, 0.14f, 0.38f), mats["Brick"], false);
                CreateSphere($"HangBasketBush_{hb}", home, new Vector3(hbx, 2.98f, -8.32f), new Vector3(0.52f, 0.30f, 0.52f), mats["Foliage2"], false);
                CreateSphere($"HangBasketBloom_{hb}", home, new Vector3(hbx, 3.06f, -8.32f), new Vector3(0.28f, 0.18f, 0.28f), mats["FlowerPink"], false);
            }

            // Stepping-Stone Front Path & Twin Solar Garden Path Lamps flanking Front Gate
            for (int st = 0; st < 3; st++)
                CreateBox($"FrontSteppingStone_{st}", home, new Vector3(0f, 0.025f, -8.85f - st * 0.78f), new Vector3(1.85f, 0.05f, 0.52f), mats["Sidewalk"], false);
            for (int slm = 0; slm < 2; slm++)
            {
                float sx = slm == 0 ? -2.20f : 2.20f;
                CreateCylinder($"SolarPathPost_{slm}", home, new Vector3(sx, 0.34f, -9.20f), new Vector3(0.09f, 0.34f, 0.09f), mats["ShoeDark"], false);
                CreateSphere($"SolarPathGlow_{slm}", home, new Vector3(sx, 0.72f, -9.20f), new Vector3(0.20f, 0.20f, 0.20f), mats["LampGlow"], false);
            }

            // Exterior Architectural Stone Wainscot Foundation Trim, Window Shutters & Rooftop Solar Water Heater Panel
            CreateBox("ExtWainscot_W", home, new Vector3(-7.15f, 0.42f, 0f), new Vector3(0.06f, 0.82f, 12.1f), mats["Brick"], false);
            CreateBox("ExtWainscot_E", home, new Vector3(7.15f, 0.42f, 0f), new Vector3(0.06f, 0.82f, 12.1f), mats["Brick"], false);
            CreateBox("ExtWainscot_N", home, new Vector3(0f, 0.42f, 6.15f), new Vector3(14.3f, 0.82f, 0.06f), mats["Brick"], false);
            // Decorative Exterior Wooden Shutters flanking Front & Rear Windows
            CreateBox("ShutterS_L", home, new Vector3(-5.52f, 2.00f, -6.16f), new Vector3(0.42f, 1.40f, 0.06f), mats["ShirtTeal"], false);
            CreateBox("ShutterS_R", home, new Vector3(-2.88f, 2.00f, -6.16f), new Vector3(0.42f, 1.40f, 0.06f), mats["ShirtTeal"], false);
            CreateBox("ShutterN_L", home, new Vector3(-4.52f, 2.00f, 6.16f), new Vector3(0.42f, 1.40f, 0.06f), mats["ShirtTeal"], false);
            CreateBox("ShutterN_R", home, new Vector3(-1.48f, 2.00f, 6.16f), new Vector3(0.42f, 1.40f, 0.06f), mats["ShirtTeal"], false);
            // Rooftop Solar Panel Array & Heater Tank on South Roof Slope
            GameObject solarPanel = CreateBox("Roof_SolarPanel", home, new Vector3(3.1f, 5.10f, -3.1f), new Vector3(3.4f, 0.08f, 1.9f), mats["TeacherUniformTrim"], false);
            solarPanel.transform.localRotation = Quaternion.Euler(22f, 0f, 0f);
            GameObject solarGrid = CreateBox("Roof_SolarCells", home, new Vector3(3.1f, 5.15f, -3.1f), new Vector3(3.15f, 0.04f, 1.68f), mats["ShirtBlue"], false);
            solarGrid.transform.localRotation = Quaternion.Euler(22f, 0f, 0f);
            GameObject solarTank = CreateCylinder("Roof_SolarWaterTank", home, new Vector3(3.1f, 5.65f, -2.1f), new Vector3(0.48f, 1.35f, 0.48f), mats["SilverMetal"], false);
            solarTank.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);

            // Outdoor Split-AC Condenser Unit right outside West Living Room Wall + Parked Family Bicycle!
            GameObject outAC = new GameObject("OutdoorAC_Condenser");
            outAC.transform.SetParent(home, false);
            outAC.transform.localPosition = new Vector3(-7.44f, 0.46f, -2.50f);
            CreateBox("OutAC_Pad", outAC.transform, new Vector3(0f, -0.40f, 0f), new Vector3(0.55f, 0.12f, 1.05f), mats["Sidewalk"], false);
            CreateBox("OutAC_Box", outAC.transform, Vector3.zero, new Vector3(0.40f, 0.68f, 0.88f), mats["White"], false);
            CreateCylinder("OutAC_Grille", outAC.transform, new Vector3(-0.21f, 0.02f, -0.10f), new Vector3(0.48f, 0.03f, 0.48f), mats["ShoeDark"], false).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);

            GameObject bike = new GameObject("Family_Bicycle");
            bike.transform.SetParent(home, false);
            bike.transform.localPosition = new Vector3(-7.58f, 0.04f, 2.20f);
            bike.transform.localRotation = Quaternion.Euler(0f, 0f, -10f);
            CreateCylinder("BikeWheelF", bike.transform, new Vector3(0f, 0.36f, -0.56f), new Vector3(0.66f, 0.07f, 0.66f), mats["Tire"], false).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            CreateCylinder("BikeWheelR", bike.transform, new Vector3(0f, 0.36f, 0.56f), new Vector3(0.66f, 0.07f, 0.66f), mats["Tire"], false).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            CreateBox("BikeFrameTop", bike.transform, new Vector3(0f, 0.72f, 0f), new Vector3(0.06f, 0.06f, 0.86f), mats["FirstAidRed"], false);
            CreateBox("BikeFrameDown", bike.transform, new Vector3(0f, 0.48f, -0.18f), new Vector3(0.06f, 0.06f, 0.78f), mats["FirstAidRed"], false).transform.localRotation = Quaternion.Euler(-32f, 0f, 0f);
            CreateBox("BikeHandlebar", bike.transform, new Vector3(0f, 0.92f, -0.46f), new Vector3(0.54f, 0.05f, 0.05f), mats["SilverMetal"], false);
            CreateBox("BikeSeat", bike.transform, new Vector3(0f, 0.86f, 0.36f), new Vector3(0.16f, 0.06f, 0.28f), mats["ShoeDark"], false);

            // 6. Covered Residential Carport Pavilion on West Side (cleanly shelters Car_Driveway_Navy at (-13.5, 0, 4.5)!)
            GameObject carport = new GameObject("House_SideCarport");
            carport.transform.SetParent(home, false);
            carport.transform.localPosition = new Vector3(-13.5f, 0f, 4.5f);
            CreateBox("Carport_Apron", carport.transform, new Vector3(0f, 0.03f, 0f), new Vector3(4.8f, 0.06f, 6.8f), mats["Sidewalk"], false);
            CreateBox("Carport_Roof", carport.transform, new Vector3(0f, 3.25f, 0f), new Vector3(5.0f, 0.16f, 7.0f), mats["Roof"], false);
            CreateBox("Carport_TrimF", carport.transform, new Vector3(0f, 3.16f, -3.52f), new Vector3(5.05f, 0.14f, 0.08f), mats["White"], false);
            CreateBox("Carport_Light", carport.transform, new Vector3(0f, 3.12f, 0f), new Vector3(0.28f, 0.08f, 1.15f), mats["LampGlow"], false);
            Vector3[] cpPosts =
            {
                new Vector3(-2.22f, 1.62f, -3.15f), new Vector3(2.22f, 1.62f, -3.15f),
                new Vector3(-2.22f, 1.62f, 3.15f),  new Vector3(2.22f, 1.62f, 3.15f)
            };
            for (int cp = 0; cp < 4; cp++)
            {
                CreateBox($"Carport_Post_{cp}", carport.transform, cpPosts[cp], new Vector3(0.20f, 3.24f, 0.20f), mats["White"]);
                CreateBox($"Carport_PostBase_{cp}", carport.transform, new Vector3(cpPosts[cp].x, 0.24f, cpPosts[cp].z), new Vector3(0.32f, 0.44f, 0.32f), mats["Brick"], false);
            }

            // 7. Filipino Backyard & East-Side Utility Nook (Elevated Reserve Water Tank, Bamboo Clothesline, Dirty Kitchen Grill & Gulayan Garden!)
            // Elevated Home Reserve Water Tank (Tangke ng Tubig) on East-North yard (clear of Tree_3 at (12,-4) & Tree_12 at (10,12)!)
            GameObject waterTank = new GameObject("HomeWaterTank");
            waterTank.transform.SetParent(home, false);
            waterTank.transform.localPosition = new Vector3(8.55f, 0f, 4.45f);
            CreateBox("WT_Pad", waterTank.transform, new Vector3(0f, 0.06f, 0f), new Vector3(1.85f, 0.12f, 1.85f), mats["Sidewalk"], false);
            for (int wl = 0; wl < 4; wl++)
            {
                float lx = (wl % 2 == 0) ? -0.68f : 0.68f;
                float lz = (wl < 2) ? -0.68f : 0.68f;
                CreateBox($"WT_Leg_{wl}", waterTank.transform, new Vector3(lx, 1.15f, lz), new Vector3(0.12f, 2.20f, 0.12f), mats["SilverMetal"]);
            }
            CreateBox("WT_Platform", waterTank.transform, new Vector3(0f, 2.26f, 0f), new Vector3(1.60f, 0.10f, 1.60f), mats["Metal"], false);
            CreateCylinder("WT_Drum", waterTank.transform, new Vector3(0f, 3.06f, 0f), new Vector3(1.24f, 0.78f, 1.24f), mats["WaterBlue"]);
            CreateCylinder("WT_Cap", waterTank.transform, new Vector3(0f, 3.88f, 0f), new Vector3(0.42f, 0.08f, 0.42f), mats["ShirtBlue"], false);
            CreateCylinder("WT_Pipe", waterTank.transform, new Vector3(-0.78f, 1.35f, 0f), new Vector3(0.08f, 1.30f, 0.08f), mats["White"], false);

            // Filipino Bamboo Clothesline (Sampayan) with Colorful Drying Shirts on East Side Yard
            GameObject clothesline = new GameObject("BackyardClothesline");
            clothesline.transform.SetParent(home, false);
            clothesline.transform.localPosition = new Vector3(8.95f, 0f, 0.45f);
            CreateCylinder("CL_PostS", clothesline.transform, new Vector3(0f, 1.08f, -1.65f), new Vector3(0.10f, 1.08f, 0.10f), mats["OakWood"], false);
            CreateCylinder("CL_PostN", clothesline.transform, new Vector3(0f, 1.08f, 1.65f), new Vector3(0.10f, 1.08f, 0.10f), mats["OakWood"], false);
            CreateBox("CL_Wire", clothesline.transform, new Vector3(0f, 2.02f, 0f), new Vector3(0.03f, 0.03f, 3.30f), mats["SilverMetal"], false);
            Material[] laundryMats = { mats["ShirtCoral"], mats["White"], mats["ShirtBlue"], mats["SupplyGold"] };
            for (int ln = 0; ln < 4; ln++)
                CreateBox($"CL_Shirt_{ln}", clothesline.transform, new Vector3(0f, 1.66f, -1.12f + ln * 0.74f), new Vector3(0.06f, 0.66f, 0.50f), laundryMats[ln], false);

            // Backyard Covered Dirty Kitchen & Charcoal Grill (Ihawan) + Gulayan sa Bakuran Vegetable Garden Boxes (North Rear Yard!)
            GameObject dirtyKitchen = new GameObject("Backyard_DirtyKitchen");
            dirtyKitchen.transform.SetParent(home, false);
            dirtyKitchen.transform.localPosition = new Vector3(4.15f, 0f, 7.55f);
            CreateBox("DK_Slab", dirtyKitchen.transform, new Vector3(0f, 0.05f, 0f), new Vector3(3.4f, 0.10f, 2.2f), mats["Sidewalk"], false);
            CreateBox("DK_Canopy", dirtyKitchen.transform, new Vector3(0f, 2.85f, 0f), new Vector3(3.6f, 0.14f, 2.4f), mats["Roof"], false);
            CreateBox("DK_PostL", dirtyKitchen.transform, new Vector3(-1.58f, 1.42f, 0.95f), new Vector3(0.14f, 2.80f, 0.14f), mats["OakWood"]);
            CreateBox("DK_PostR", dirtyKitchen.transform, new Vector3(1.58f, 1.42f, 0.95f), new Vector3(0.14f, 2.80f, 0.14f), mats["OakWood"]);
            CreateBox("DK_Counter", dirtyKitchen.transform, new Vector3(-0.45f, 0.50f, -0.58f), new Vector3(1.85f, 0.90f, 0.72f), mats["Brick"]);
            CreateBox("DK_GrillBody", dirtyKitchen.transform, new Vector3(0.95f, 0.78f, -0.55f), new Vector3(0.85f, 0.24f, 0.50f), mats["ShoeDark"], false);
            CreateBox("DK_GrillLegsL", dirtyKitchen.transform, new Vector3(0.58f, 0.40f, -0.55f), new Vector3(0.08f, 0.76f, 0.44f), mats["Metal"], false);
            CreateBox("DK_GrillLegsR", dirtyKitchen.transform, new Vector3(1.32f, 0.40f, -0.55f), new Vector3(0.08f, 0.76f, 0.44f), mats["Metal"], false);
            CreateBox("DK_Coals", dirtyKitchen.transform, new Vector3(0.95f, 0.91f, -0.55f), new Vector3(0.72f, 0.04f, 0.36f), mats["GoBagOrange"], false);

            // Backyard Vegetable Garden Boxes (Gulayan sa Bakuran) along North Wall
            float[] vegBoxX = { -3.1f, -0.3f };
            for (int vb = 0; vb < 2; vb++)
            {
                CreateBox($"BackyardVegBox_{vb}", home, new Vector3(vegBoxX[vb], 0.24f, 7.65f), new Vector3(2.2f, 0.46f, 1.1f), mats["OakWood"]);
                CreateBox($"BackyardVegSoil_{vb}", home, new Vector3(vegBoxX[vb], 0.45f, 7.65f), new Vector3(2.04f, 0.08f, 0.94f), mats["DarkWood"], false);
                for (int vp = -1; vp <= 1; vp++)
                {
                    CreateSphere($"VegPlant_{vb}_{vp}", home, new Vector3(vegBoxX[vb] + vp * 0.64f, 0.68f, 7.65f), new Vector3(0.52f, 0.42f, 0.50f), mats["Foliage2"], false);
                    CreateSphere($"VegTomato_{vb}_{vp}", home, new Vector3(vegBoxX[vb] + vp * 0.64f + 0.10f, 0.80f, 7.50f), new Vector3(0.14f, 0.14f, 0.14f), mats["FirstAidRed"], false);
                }
            }

            // Vibrant Terracotta Flower Planters flanking the Front Porch
            float[] planterX = { -5.2f, 5.2f };
            for (int pl = 0; pl < 2; pl++)
            {
                CreateBox($"FrontPlanterBox_{pl}", home, new Vector3(planterX[pl], 0.35f, -6.55f), new Vector3(2.1f, 0.65f, 0.72f), mats["Brick"]);
                for (int b = -1; b <= 1; b++)
                {
                    CreateSphere($"PlanterBush_{pl}_{b}", home, new Vector3(planterX[pl] + b * 0.62f, 0.85f, -6.55f), new Vector3(0.68f, 0.56f, 0.64f), mats["Foliage2"], false);
                    CreateSphere($"PlanterFlower_{pl}_{b}", home, new Vector3(planterX[pl] + b * 0.62f, 1.06f, -6.55f), new Vector3(0.28f, 0.22f, 0.28f), (b == 0) ? mats["SupplyGold"] : mats["FlowerPink"], false);
                }
            }

            // Crisp White Front Yard Picket Fence (leaves wide 4.8m front walkway completely clear!)
            float[] fenceSides = { -4.8f, 4.8f };
            for (int fs = 0; fs < 2; fs++)
            {
                float fx = fenceSides[fs];
                CreateBox($"YardFenceRailT_{fs}", home, new Vector3(fx, 0.82f, -9.2f), new Vector3(4.6f, 0.08f, 0.08f), mats["White"], false);
                CreateBox($"YardFenceRailB_{fs}", home, new Vector3(fx, 0.34f, -9.2f), new Vector3(4.6f, 0.08f, 0.08f), mats["White"], false);
                for (int pk = 0; pk < 9; pk++)
                {
                    float px = (fx - 2.1f) + pk * 0.525f;
                    CreateBox($"YardPicket_{fs}_{pk}", home, new Vector3(px, 0.58f, -9.2f), new Vector3(0.14f, 1.08f, 0.06f), mats["White"], false);
                }
            }
            // Mailbox Post beside Front Gate Walkway
            CreateBox("MailboxPost", home, new Vector3(2.55f, 0.62f, -9.2f), new Vector3(0.14f, 1.24f, 0.14f), mats["DarkWood"]);
            CreateBox("MailboxBody", home, new Vector3(2.55f, 1.28f, -9.2f), new Vector3(0.32f, 0.28f, 0.46f), mats["FirstAidRed"], false);
        }

        private static EmergencySupplyItem BuildSupplyItem(string objName, Transform parent, Vector3 localPos,
            int slotIndex, string itemName, string tip, Material itemMat, bool isFirstAidCross,
            bool unlocksFlashlight, bool unlocksFirstAid, bool unlocksWater, bool unlocksWhistleAndBag)
        {
            GameObject root = new GameObject(objName);
            root.transform.SetParent(parent);
            root.transform.localPosition = localPos;

            GameObject visual = new GameObject("Visual");
            visual.transform.SetParent(root.transform);
            visual.transform.localPosition = Vector3.zero;

            if (isFirstAidCross)
            {
                CreateBox("KitBox", visual.transform, Vector3.zero, new Vector3(0.55f, 0.32f, 0.42f), itemMat, false);
                CreateBox("CrossV", visual.transform, new Vector3(0f, 0.17f, 0f), new Vector3(0.10f, 0.03f, 0.26f), mats["White"], false);
                CreateBox("CrossH", visual.transform, new Vector3(0f, 0.17f, 0f), new Vector3(0.26f, 0.03f, 0.10f), mats["White"], false);
            }
            else if (itemName.Contains("Water"))
            {
                CreateCylinder("Bottle1", visual.transform, new Vector3(-0.12f, 0.16f, 0f), new Vector3(0.20f, 0.26f, 0.20f), itemMat, false);
                CreateCylinder("Bottle2", visual.transform, new Vector3(0.14f, 0.16f, 0.06f), new Vector3(0.20f, 0.26f, 0.20f), itemMat, false);
                CreateCylinder("Cap1", visual.transform, new Vector3(-0.12f, 0.44f, 0f), new Vector3(0.09f, 0.05f, 0.09f), mats["White"], false);
                CreateCylinder("Cap2", visual.transform, new Vector3(0.14f, 0.44f, 0.06f), new Vector3(0.09f, 0.05f, 0.09f), mats["White"], false);
            }
            else if (itemName.Contains("Flashlight"))
            {
                CreateCylinder("TorchBody", visual.transform, Vector3.zero, new Vector3(0.14f, 0.26f, 0.14f), itemMat, false).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                CreateCylinder("TorchHead", visual.transform, new Vector3(0.24f, 0f, 0f), new Vector3(0.22f, 0.08f, 0.22f), mats["LampGlow"], false).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            }
            else
            {
                CreateBox("PackBody", visual.transform, new Vector3(0f, 0.12f, 0f), new Vector3(0.52f, 0.62f, 0.30f), itemMat, false);
                CreateBox("PackPocket", visual.transform, new Vector3(0f, 0.04f, 0.18f), new Vector3(0.36f, 0.30f, 0.10f), mats["HazardStripes"], false);
            }

            CreateMeshObject("Supply_Beacon", root.transform, ringMesh, mats["SupplyGold"],
                new Vector3(0f, -0.15f, 0f), new Vector3(0.65f, 1f, 0.65f), Vector3.zero, false);
            CreateWorldLabel(root.transform, itemName.ToUpper(), new Vector3(0f, 0.65f, 0f), Vector3.zero, new Color(1f, 0.92f, 0.38f), 22, true);

            SphereCollider col = root.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = 0.95f;

            EmergencySupplyItem supply = root.AddComponent<EmergencySupplyItem>();
            supply.slotIndex = slotIndex;
            supply.itemName = itemName;
            supply.educationalTip = tip;
            supply.scoreValue = 100;
            supply.unlocksFlashlight = unlocksFlashlight;
            supply.unlocksFirstAid = unlocksFirstAid;
            supply.unlocksWater = unlocksWater;
            supply.unlocksWhistleAndBag = unlocksWhistleAndBag;
            supply.visualRoot = visual.transform;
            return supply;
        }

        // =========================================================================
        // 5. COMMUNITY RESCUE NPCS & SKY OBJECTIVE BEACON
        // =========================================================================

        private static List<RescueNPC> BuildRescueNPCs(Transform parent)
        {
            List<RescueNPC> list = new List<RescueNPC>();
            GameObject npcRoot = new GameObject("Community_Rescue_NPCs");
            npcRoot.transform.SetParent(parent);

            RescueNPC n1 = BuildSingleNPC("NPC_LolaMaria", npcRoot.transform, new Vector3(8.5f, 0.14f, -8.4f),
                "Lola Maria",
                "Oh thank goodness! Please walk slowly and guide me to the Evacuation Center.",
                "Always check on elderly neighbors and vulnerable residents after an earthquake.",
                mats["ShirtCoral"], mats["PantsDark"], 0.94f);
            SavePrefab(n1.gameObject, $"{PrefabsRoot}/RescueNPC.prefab");
            list.Add(n1);

            list.Add(BuildSingleNPC("NPC_StudentAlex", npcRoot.transform, new Vector3(-11.0f, 0.14f, -20.2f),
                "Student Alex",
                "I did Drop, Cover, and Hold On during the quake! Please lead me to the Safe Zone!",
                "Stay clear of school walls and follow DRRM evacuation routes.",
                mats["ShirtBlue"], mats["PantsDark"], 0.88f));

            list.Add(BuildSingleNPC("NPC_MrSantos", npcRoot.transform, new Vector3(29.5f, 0.14f, -19.8f),
                "Mr. Santos",
                "The intersection was shaking earlier — let's head straight to the Evacuation Center!",
                "Watch for aftershocks and sparking utility lines while moving to open ground.",
                mats["ShirtTeal"], mats["PantsDark"], 1.02f));

            list.Add(BuildSingleNPC("NPC_TeacherClara", npcRoot.transform, new Vector3(-18.5f, 0.14f, -22.5f),
                "Teacher Clara",
                "Thank you for coming to the school! Let's head safely toward the Evacuation Plaza!",
                "Teachers and students assemble calmly in open spaces away from tall buildings.",
                mats["ShirtPurple"], mats["PantsDark"], 0.98f));

            list.Add(BuildSingleNPC("NPC_CommuterBen", npcRoot.transform, new Vector3(-4.2f, 0.14f, -8.5f),
                "Commuter Ben",
                "I dropped low at the bus stop when the shaking started! Lead the way to the Safe Zone!",
                "Keep away from glass shelters and signage during earthquakes and aftershocks.",
                mats["ShirtGreen"], mats["PantsDark"], 1.0f));

            list.Add(BuildSingleNPC("NPC_NeighborSofia", npcRoot.transform, new Vector3(-22.0f, 0.14f, -8.4f),
                "Neighbor Sofia",
                "I grabbed my family Go-Bag and came outside! Please guide me to the Evacuation Center!",
                "Helping neighbors along the street ensures nobody is left behind.",
                mats["ShirtYellow"], mats["PantsDark"], 0.96f));

            // 4 Additional Rescuable Residents across the Expanded Barangay Districts (Total = 10!)
            list.Add(BuildSingleNPC("NPC_VendorTony", npcRoot.transform, new Vector3(-62.0f, 0.14f, -24.5f),
                "Vendor Mang Tony",
                "The Public Market archway cracked during the quake! Please lead me safely to the Evacuation Center!",
                "Evacuate immediately from covered markets and stay clear of cracked archways.",
                mats["ShirtTeal"], mats["PantsDark"], 0.98f));

            list.Add(BuildSingleNPC("NPC_CoachReyes", npcRoot.transform, new Vector3(-65.0f, 0.14f, 4.0f),
                "Coach Reyes",
                "I had everyone Drop, Cover, and Hold On at the Basketball Court! Let's join the Safe Zone!",
                "Open sports courts are good temporary cover, then proceed to the official Evacuation Center.",
                mats["CarRed"], mats["PantsDark"], 1.04f));

            list.Add(BuildSingleNPC("NPC_KagawadElena", npcRoot.transform, new Vector3(4.0f, 0.14f, 40.5f),
                "Kagawad Elena",
                "I checked the Barangay Hall logbook — please escort me to coordinate at the Evacuation Center!",
                "Barangay leaders help account for every family during disaster response.",
                mats["ShirtPurple"], mats["PantsDark"], 0.95f));

            list.Add(BuildSingleNPC("NPC_PatientRosa", npcRoot.transform, new Vector3(55.0f, 0.14f, -5.5f),
                "Patient Rosa",
                "Thank you for coming to the Health Clinic! Please guide me carefully to the Safe Zone!",
                "Patients and elderly citizens need calm, steady guidance during evacuation.",
                mats["ShirtCoral"], mats["PantsDark"], 0.93f));

            // 2 CARRY-TO-SAFETY VULNERABLE RESIDENTS (Elderly with sprained ankle + Frightened Young Child!)
            list.Add(BuildSingleNPC("NPC_LoloPedro_Carry", npcRoot.transform, new Vector3(10.5f, 0.14f, 9.5f),
                "Lolo Pedro (Elderly)",
                "My ankle got sprained during the tremor — thank you for carrying me to the Evacuation Center!",
                "Elderly or injured residents who cannot walk must be carried carefully to the Safe Zone.",
                mats["ShirtBlue"], mats["PantsDark"], 0.94f, true, 250));

            list.Add(BuildSingleNPC("NPC_ChildMia_Carry", npcRoot.transform, new Vector3(-31.5f, 0.14f, -20.0f),
                "Little Mia (Child)",
                "I'm scared of the shaking! Thank you for carrying me safely to my family at the Evacuation Center!",
                "Young children can freeze in fear during earthquakes — carry and reassure them to safety!",
                mats["FlowerPink"], mats["PantsDark"], 0.72f, true, 250));

            return list;
        }

        private static void BuildRubbleRescueSideObjectives(Transform parent, SafeZoneTrigger safeZone)
        {
            GameObject root = new GameObject("SideObjective_Rubble_Trapped_People");
            root.transform.SetParent(parent);
            Vector3 evacBase = safeZone != null ? safeZone.transform.position : new Vector3(44f, 0.14f, -34f);

            BuildSingleRubbleRescue("RubbleRescue_ClassmateKevin", root.transform, new Vector3(-10.0f, 0.14f, -28.0f),
                "Classmate Kevin", "VO_RubbleHelp1.wav", mats["ShirtBlue"], mats["HairDark"], 0.88f, true,
                CreatePoint(root.transform, "KevinEvac", evacBase + new Vector3(-5.6f, 0f, 7.2f)));

            BuildSingleRubbleRescue("RubbleRescue_ChildSam", root.transform, new Vector3(-65.5f, 0.14f, -29.5f),
                "Child Sam", "VO_RubbleHelp2.wav", mats["ShirtYellow"], mats["HairBrown"], 0.74f, true,
                CreatePoint(root.transform, "SamEvac", evacBase + new Vector3(0f, 0f, 7.6f)));

            BuildSingleRubbleRescue("RubbleRescue_ElderlyCora", root.transform, new Vector3(13.0f, 0.14f, -64.5f),
                "Lola Cora (Elderly)", "VO_RubbleHelp1.wav", mats["ShirtPurple"], mats["HairGrey"], 0.92f, false,
                CreatePoint(root.transform, "CoraEvac", evacBase + new Vector3(5.6f, 0f, 7.2f)));
        }

        private static void BuildSingleRubbleRescue(string objName, Transform parent, Vector3 pos, string personName,
            string voiceClipFile, Material shirtMat, Material hairMat, float heightScale, bool hasBackpack, Transform evacDest,
            SchoolUniformRole uniformRole = SchoolUniformRole.None)
        {
            GameObject obj = new GameObject(objName);
            obj.transform.SetParent(parent);
            obj.transform.position = pos;

            // Trapped person crouched safely behind fallen rubble, waving one arm for help!
            GameObject avatar = new GameObject("TrappedAvatar");
            avatar.transform.SetParent(obj.transform, false);
            avatar.transform.localPosition = new Vector3(0f, -0.42f, -0.2f);
            avatar.transform.localScale = Vector3.one * heightScale;
            bool isFemale = IsFemaleCharacterName(personName);
            Material pantsMat = uniformRole == SchoolUniformRole.Student
                ? mats["StudentUniformNavy"]
                : (uniformRole == SchoolUniformRole.Teacher ? mats["TeacherUniformSlacks"] : mats["PantsDark"]);
            BuildHumanoidMesh(avatar.transform, shirtMat, pantsMat, hairMat, mats["Skin"],
                false, isFemale, hasBackpack, false,
                out Transform rBody, out Transform rHead, out Transform rLLeg, out Transform rRLeg, out Transform rLArm, out Transform rArm);
            if (uniformRole != SchoolUniformRole.None)
            {
                AttachSchoolUniformDetails(rBody, rHead, rLLeg, rRLeg, uniformRole, isFemale);
            }

            // 3 Heavy Rubble Blocks that the player physically lifts & tosses aside with [E]
            GameObject[] blocks = new GameObject[3];
            blocks[0] = CreateBox("RubbleBeam_1", obj.transform, new Vector3(0f, 0.45f, 0.65f), new Vector3(1.85f, 0.42f, 0.65f), mats["Rubble"]);
            blocks[0].transform.localRotation = Quaternion.Euler(8f, 14f, -6f);
            blocks[1] = CreateBox("RubbleSlab_2", obj.transform, new Vector3(-0.45f, 0.82f, 0.55f), new Vector3(1.25f, 0.36f, 0.85f), mats["DamagedWall"]);
            blocks[1].transform.localRotation = Quaternion.Euler(-12f, -18f, 10f);
            blocks[2] = CreateBox("RubbleBrick_3", obj.transform, new Vector3(0.45f, 0.72f, 0.72f), new Vector3(1.15f, 0.45f, 0.72f), mats["Brick"]);
            blocks[2].transform.localRotation = Quaternion.Euler(15f, 24f, -12f);

            GameObject ring = CreateMeshObject("SideOpBeaconRing", obj.transform, ringMesh, mats["SideOpMagenta"],
                new Vector3(0f, 0.05f, 0.2f), new Vector3(2.2f, 1f, 2.2f), Vector3.zero, false);
            GameObject mapDot = CreateSphere("RubbleMinimapDot", obj.transform, new Vector3(0f, 14f, 0f), new Vector3(3.4f, 0.2f, 3.4f), mats["SideOpMagenta"], false);
            SetMinimapOnly(mapDot);

            TextMesh lbl = CreateWorldLabel(obj.transform, $"[SIDE OBJECTIVE] HELP!\n{personName} Under Rubble", new Vector3(0f, 2.4f, 0f), Vector3.zero, new Color(1f, 0.42f, 0.92f), 22, true);

            AudioSource vs = obj.AddComponent<AudioSource>();
            vs.clip = LoadAudio(voiceClipFile);
            vs.playOnAwake = false;
            vs.loop = false;
            vs.spatialBlend = 0.85f;
            vs.minDistance = 4f;
            vs.maxDistance = 36f;
            vs.volume = 0.95f;

            SphereCollider col = obj.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = 2.6f;

            RubbleTrappedNPC rt = obj.AddComponent<RubbleTrappedNPC>();
            rt.personName = personName;
            rt.rubbleBlocks = blocks;
            rt.trappedAvatarRoot = avatar.transform;
            rt.bodyRoot = rBody;
            rt.head = rHead;
            rt.leftLeg = rLLeg;
            rt.rightLeg = rRLeg;
            rt.leftArm = rLArm;
            rt.wavingArm = rArm;
            rt.evacuationDestination = evacDest;
            rt.sideObjectiveBeacon = ring;
            rt.minimapDot = mapDot;
            rt.overheadLabel = lbl;
            rt.voiceCallSource = vs;
        }

        private static void BuildPanickingNPCs(Transform parent, SafeZoneTrigger safeZone)
        {
            GameObject root = new GameObject("Panicking_NPCs_RunningIntoDanger");
            root.transform.SetParent(parent);
            Vector3 evacBase = safeZone != null ? safeZone.transform.position : new Vector3(44f, 0.14f, -34f);

            BuildSinglePanicker("Panic_ResidentCarlo", root.transform, new Vector3(4.5f, 0.14f, -19.8f),
                "Panicking Commuter", "Damaged Building Debris", new Vector3(11.0f, 0.14f, -24.0f),
                mats["CarRed"], CreatePoint(root.transform, "PanicEvac1", evacBase + new Vector3(-7.4f, 0f, 2.2f)));

            BuildSinglePanicker("Panic_ClassmateDino", root.transform, new Vector3(21.5f, 0.14f, -10.0f),
                "Panicking Classmate Dino", "Fallen Pole & Live Wires", new Vector3(29.0f, 0.14f, -14.2f),
                mats["ShirtYellow"], CreatePoint(root.transform, "PanicEvac2", evacBase + new Vector3(7.4f, 0f, 2.2f)));

            BuildSinglePanicker("Panic_TouristMark", root.transform, new Vector3(66.0f, 0.14f, -14.0f),
                "Panicking Resident Mark", "Tsunami Coastal Seafront", new Vector3(83.5f, 0.14f, -14.0f),
                mats["ShirtTeal"], CreatePoint(root.transform, "PanicEvac3", evacBase + new Vector3(0f, 0f, 8.2f)));
        }

        private static void BuildSinglePanicker(string objName, Transform parent, Vector3 startPos, string displayName,
            string dangerName, Vector3 dangerTarget, Material shirtMat, Transform evacDest,
            SchoolUniformRole uniformRole = SchoolUniformRole.None)
        {
            GameObject obj = new GameObject(objName);
            obj.transform.SetParent(parent);
            obj.transform.position = startPos;

            bool isFemale = IsFemaleCharacterName(displayName);
            Material pantsMat = uniformRole == SchoolUniformRole.Student
                ? mats["StudentUniformNavy"]
                : (uniformRole == SchoolUniformRole.Teacher ? mats["TeacherUniformSlacks"] : mats["PantsDark"]);
            Material hairMat = isFemale ? mats["HairBrown"] : mats["HairDark"];
            Material skinMat = isFemale ? mats["SkinLight"] : mats["SkinWarm"];
            bool hasPack = displayName.Contains("Classmate") || displayName.Contains("Student") || uniformRole == SchoolUniformRole.Student;

            BuildHumanoidMesh(obj.transform, shirtMat, pantsMat, hairMat, skinMat,
                false, isFemale, hasPack, false,
                out Transform bodyRoot, out Transform pHead, out Transform lLeg, out Transform rLeg, out Transform lArm, out Transform rArm);
            if (uniformRole != SchoolUniformRole.None)
            {
                AttachSchoolUniformDetails(bodyRoot, pHead, lLeg, rLeg, uniformRole, isFemale);
            }

            GameObject alertMarker = CreateBox("PanicExclamation", obj.transform, new Vector3(0f, 2.55f, 0f), new Vector3(0.28f, 0.58f, 0.28f), mats["HazardRed"], false);
            GameObject mapDot = CreateSphere("PanicMinimapDot", obj.transform, new Vector3(0f, 14f, 0f), new Vector3(3.4f, 0.2f, 3.4f), mats["HazardRed"], false);
            SetMinimapOnly(mapDot);

            TextMesh lbl = CreateWorldLabel(obj.transform, $"!! PANIC !!\n{displayName}", new Vector3(0f, 3.25f, 0f), Vector3.zero, new Color(1f, 0.28f, 0.24f), 22, true);

            AudioSource ps = obj.AddComponent<AudioSource>();
            ps.clip = LoadAudio("VO_PanicScream.wav");
            ps.playOnAwake = false;
            ps.loop = false;
            ps.spatialBlend = 0.85f;
            ps.minDistance = 4f;
            ps.maxDistance = 30f;
            ps.volume = 0.85f;

            CapsuleCollider col = obj.AddComponent<CapsuleCollider>();
            col.isTrigger = true;
            col.center = new Vector3(0f, 1.0f, 0f);
            col.radius = 1.6f;
            col.height = 2.2f;

            PanickingNPC pn = obj.AddComponent<PanickingNPC>();
            pn.citizenName = displayName;
            pn.dangerName = dangerName;
            pn.dangerTargetPos = dangerTarget;
            pn.evacuationDestination = evacDest;
            pn.bodyRoot = bodyRoot;
            pn.head = pHead;
            pn.leftLeg = lLeg;
            pn.rightLeg = rLeg;
            pn.leftArm = lArm;
            pn.rightArm = rArm;
            pn.panicAlertMarker = alertMarker;
            pn.minimapDot = mapDot;
            pn.overheadLabel = lbl;
            pn.panicAudioSource = ps;
        }

        private static List<ReliefSupplyCrate> BuildReliefSupplyCrates(Transform parent)
        {
            List<ReliefSupplyCrate> crates = new List<ReliefSupplyCrate>();
            GameObject root = new GameObject("Mission5_Relief_Crates");
            root.transform.SetParent(parent);

            crates.Add(BuildSingleReliefCrate("Crate_Medical", root.transform, new Vector3(51.5f, 0.45f, -3.5f),
                "Medical Relief Crate (Health Clinic)",
                "Emergency medical crates supply bandages, sterile dressings, and life-saving medicines for evacuees!",
                mats["FirstAidRed"]));

            crates.Add(BuildSingleReliefCrate("Crate_FoodWater", root.transform, new Vector3(11.0f, 0.45f, 41.5f),
                "Food & Water Crate (Barangay Hall)",
                "Clean drinking water and ready-to-eat rations keep displaced families hydrated and nourished at the Evacuation Center!",
                mats["WaterBlue"]));

            crates.Add(BuildSingleReliefCrate("Crate_Shelter", root.transform, new Vector3(41.5f, 0.45f, 41.5f),
                "Blankets & Shelter Crate (Fire Station)",
                "Emergency blankets, tarps, and solar lamps keep families warm and safe overnight after an earthquake!",
                mats["GoBagOrange"]));

            return crates;
        }

        private static ReliefSupplyCrate BuildSingleReliefCrate(string objName, Transform parent, Vector3 pos,
            string displayName, string tip, Material crateMat)
        {
            GameObject obj = new GameObject(objName);
            obj.transform.SetParent(parent);
            obj.transform.position = pos;

            GameObject vis = new GameObject("Visual");
            vis.transform.SetParent(obj.transform, false);
            CreateBox("CrateMain", vis.transform, Vector3.zero, new Vector3(1.1f, 0.8f, 0.9f), crateMat, false);
            CreateBox("CrateStrap", vis.transform, Vector3.zero, new Vector3(1.14f, 0.16f, 0.94f), mats["White"], false);

            GameObject ring = CreateMeshObject("CrateBeacon", obj.transform, ringMesh, mats["PlayerArrow"],
                new Vector3(0f, -0.35f, 0f), new Vector3(1.5f, 1f, 1.5f), Vector3.zero, false);
            ring.SetActive(false);

            GameObject mapDot = CreateSphere("CrateMinimapDot", obj.transform, new Vector3(0f, 14f, 0f), new Vector3(3.4f, 0.2f, 3.4f), mats["PlayerArrow"], false);
            SetMinimapOnly(mapDot);
            mapDot.SetActive(false);

            CreateWorldLabel(obj.transform, displayName.ToUpper(), new Vector3(0f, 1.15f, 0f), Vector3.zero, new Color(0.45f, 0.95f, 1f), 22, true);

            SphereCollider col = obj.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = 1.6f;

            ReliefSupplyCrate rc = obj.AddComponent<ReliefSupplyCrate>();
            rc.crateName = displayName;
            rc.educationalTip = tip;
            rc.visualRoot = vis.transform;
            rc.beaconRing = ring;
            rc.minimapMarker = mapDot;
            return rc;
        }

        private static List<HazardWarningPoint> BuildHazardInspectionPoints(Transform parent)
        {
            List<HazardWarningPoint> points = new List<HazardWarningPoint>();
            GameObject root = new GameObject("Mission6_Hazard_Inspection_Points");
            root.transform.SetParent(parent);

            points.Add(BuildSingleHazardPoint("Inspect_Apartment", root.transform, new Vector3(4.0f, 0.14f, -61.8f),
                "Damaged 3-Story Apartment",
                "Well done! Marking cracked apartment blocks prevents families from entering unstable structures before structural engineers clear them."));

            points.Add(BuildSingleHazardPoint("Inspect_MarketArch", root.transform, new Vector3(-62.5f, 0.14f, -21.0f),
                "Cracked Public Market Archway",
                "Great inspection! Unstable overhead arches can collapse during strong aftershocks — warning cones divert foot traffic safely."));

            points.Add(BuildSingleHazardPoint("Inspect_PowerPole", root.transform, new Vector3(29.5f, 0.14f, -10.5f),
                "Sparking Utility Pole",
                "Critical safety catch! Cordoning off leaning electric poles protects residents from live downed wires until utility crews shut power off."));

            return points;
        }

        private static HazardWarningPoint BuildSingleHazardPoint(string objName, Transform parent, Vector3 pos, string siteName, string tip)
        {
            GameObject obj = new GameObject(objName);
            obj.transform.SetParent(parent);
            obj.transform.position = pos;

            GameObject ring = CreateMeshObject("InspectRing", obj.transform, ringMesh, mats["HazardRed"],
                new Vector3(0f, 0.06f, 0f), new Vector3(1.8f, 1f, 1.8f), Vector3.zero, false);
            ring.SetActive(false);

            // Placed 3D Orange Reflective DRRM Warning Cones + Caution Signboard (hidden until player places with [E]!)
            GameObject placed = new GameObject("Placed_DRRM_Cones");
            placed.transform.SetParent(obj.transform, false);
            for (int i = -1; i <= 1; i++)
            {
                Vector3 cPos = new Vector3(i * 1.1f, 0f, 0f);
                CreateBox($"ConeBase_{i}", placed.transform, cPos + new Vector3(0f, 0.06f, 0f), new Vector3(0.55f, 0.12f, 0.55f), mats["Tire"], false);
                CreateMeshObject($"ConeBody_{i}", placed.transform, treeConeMesh, mats["GoBagOrange"], cPos + new Vector3(0f, 0.12f, 0f), new Vector3(0.24f, 0.42f, 0.24f), Vector3.zero, false);
                CreateCylinder($"ConeStripe_{i}", placed.transform, cPos + new Vector3(0f, 0.48f, 0f), new Vector3(0.32f, 0.08f, 0.32f), mats["ReflectiveStrip"], false);
            }
            placed.SetActive(false);

            GameObject mapDot = CreateSphere("HazardMinimapDot", obj.transform, new Vector3(0f, 14f, 0f), new Vector3(3.6f, 0.2f, 3.6f), mats["HazardRed"], false);
            SetMinimapOnly(mapDot);
            mapDot.SetActive(false);

            TextMesh lbl = CreateWorldLabel(obj.transform, $"HAZARD SITE:\n{siteName}", new Vector3(0f, 1.65f, 0f), Vector3.zero, new Color(1f, 0.56f, 0.22f), 21, true);

            SphereCollider col = obj.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = 2.2f;

            HazardWarningPoint hp = obj.AddComponent<HazardWarningPoint>();
            hp.siteName = siteName;
            hp.inspectionTip = tip;
            hp.unplacedBeaconRing = ring;
            hp.placedConeVisual = placed;
            hp.minimapMarker = mapDot;
            hp.statusLabel = lbl;
            return hp;
        }

        private static void BuildCommunityCrowdNPCs(Transform parent, CoverTable coverTable, SafeZoneTrigger safeZone)
        {
            GameObject crowd = new GameObject("Community_Crowd_NPCs");
            crowd.transform.SetParent(parent);

            Vector3 evacBase = safeZone != null ? safeZone.transform.position : new Vector3(44f, 0.14f, -34f);

            // 1. Inside House — Mom (Elena) drops right next to the sturdy dining table during Mission 2!
            GameObject momCover = new GameObject("Mom_CoverTarget");
            momCover.transform.SetParent(crowd.transform);
            momCover.transform.position = coverTable != null
                ? coverTable.transform.position + new Vector3(1.1f, 0f, 0.2f)
                : new Vector3(-1.5f, 0.1f, 2.0f);

            GameObject momEvac = new GameObject("Mom_EvacTarget");
            momEvac.transform.SetParent(crowd.transform);
            momEvac.transform.position = evacBase + new Vector3(-5.2f, 0f, 4.5f);

            BuildCitizenNPC("Family_MomElena", crowd.transform, new Vector3(-0.8f, 0.10f, 0.6f),
                "Mom (Elena)", CrowdBehaviorMode.FamilyIndoor, mats["ShirtPurple"], mats["PantsDark"], mats["HairBrown"], mats["SkinLight"], 0.96f,
                true, false, momCover.transform, momEvac.transform, Vector3.zero, Vector3.zero);

            // 2. Inside House — Younger Sibling (Leo) drops beside Study Desk during Mission 2!
            GameObject leoCover = new GameObject("Leo_CoverTarget");
            leoCover.transform.SetParent(crowd.transform);
            leoCover.transform.position = new Vector3(4.1f, 0.10f, 3.0f);

            GameObject leoEvac = new GameObject("Leo_EvacTarget");
            leoEvac.transform.SetParent(crowd.transform);
            leoEvac.transform.position = evacBase + new Vector3(-4.0f, 0f, 5.2f);

            BuildCitizenNPC("Family_Leo", crowd.transform, new Vector3(3.4f, 0.10f, 1.4f),
                "Leo (Sibling)", CrowdBehaviorMode.FamilyIndoor, mats["ShirtGreen"], mats["PantsDark"], mats["HairDark"], mats["SkinLight"], 0.82f,
                false, true, leoCover.transform, leoEvac.transform, Vector3.zero, Vector3.zero);

            // 2B. Inside House — Dad (Ramon) drops beside Kitchen Counter during Mission 2!
            GameObject dadCover = new GameObject("Dad_CoverTarget");
            dadCover.transform.SetParent(crowd.transform);
            dadCover.transform.position = new Vector3(4.3f, 0.10f, -1.6f);
            BuildCitizenNPC("Family_DadRamon", crowd.transform, new Vector3(3.6f, 0.10f, -2.8f),
                "Dad (Ramon)", CrowdBehaviorMode.FamilyIndoor, mats["ShirtTeal"], mats["PantsDark"], mats["HairDark"], mats["SkinWarm"], 1.04f,
                false, false, dadCover.transform, CreatePoint(crowd.transform, "DadEvac", evacBase + new Vector3(-3.0f, 0f, 6.0f)), Vector3.zero, Vector3.zero);

            // 3-5. School Courtyard Classmates who DROP, COVER & HOLD ON during quake/aftershock!
            BuildCitizenNPC("Student_Maya", crowd.transform, new Vector3(-22.5f, 0.14f, -24.5f),
                "Student Maya", CrowdBehaviorMode.SchoolGroup, mats["ShirtBlue"], mats["PantsDark"], mats["HairDark"], mats["Skin"], 0.85f,
                true, true, null, CreatePoint(crowd.transform, "MayaEvac", evacBase + new Vector3(5.2f, 0f, 4.8f)), Vector3.zero, Vector3.zero);

            BuildCitizenNPC("Student_Jake", crowd.transform, new Vector3(-14.5f, 0.14f, -24.8f),
                "Student Jake", CrowdBehaviorMode.SchoolGroup, mats["ShirtYellow"], mats["PantsDark"], mats["HairBrown"], mats["SkinWarm"], 0.86f,
                false, true, null, CreatePoint(crowd.transform, "JakeEvac", evacBase + new Vector3(6.4f, 0f, 4.2f)), Vector3.zero, Vector3.zero);

            BuildCitizenNPC("Student_Chloe", crowd.transform, new Vector3(-7.0f, 0.14f, -8.5f),
                "Student Chloe", CrowdBehaviorMode.SchoolGroup, mats["ShirtCoral"], mats["PantsDark"], mats["HairBrown"], mats["SkinLight"], 0.87f,
                true, true, null, CreatePoint(crowd.transform, "ChloeEvac", evacBase + new Vector3(4.5f, 0f, 5.8f)), Vector3.zero, Vector3.zero);

            // 6-8. Walking Neighborhood Pedestrians who patrol sidewalks, DROP-COVER-HOLD ON during shaking, then evacuate!
            BuildCitizenNPC("Pedestrian_Marco", crowd.transform, new Vector3(4.0f, 0.14f, -8.2f),
                "Resident Marco", CrowdBehaviorMode.PedestrianPatrol, mats["ShirtTeal"], mats["PantsDark"], mats["HairDark"], mats["SkinWarm"], 1.0f,
                false, false, null, CreatePoint(crowd.transform, "MarcoEvac", evacBase + new Vector3(-6.2f, 0f, 3.2f)),
                new Vector3(-12f, 0.14f, -8.2f), new Vector3(14f, 0.14f, -8.2f));

            BuildCitizenNPC("Pedestrian_Ana", crowd.transform, new Vector3(-2.0f, 0.14f, -19.8f),
                "Resident Ana", CrowdBehaviorMode.PedestrianPatrol, mats["ShirtCoral"], mats["PantsDark"], mats["HairBrown"], mats["Skin"], 0.95f,
                true, false, null, CreatePoint(crowd.transform, "AnaEvac", evacBase + new Vector3(6.2f, 0f, 2.8f)),
                new Vector3(-24f, 0.14f, -19.8f), new Vector3(6f, 0.14f, -19.8f));

            BuildCitizenNPC("Pedestrian_Rico", crowd.transform, new Vector3(36.0f, 0.14f, -19.8f),
                "Resident Rico", CrowdBehaviorMode.PedestrianPatrol, mats["ShirtBlue"], mats["PantsDark"], mats["HairDark"], mats["SkinWarm"], 1.02f,
                false, false, null, CreatePoint(crowd.transform, "RicoEvac", evacBase + new Vector3(2.8f, 0f, 5.6f)),
                new Vector3(31f, 0.14f, -19.8f), new Vector3(52f, 0.14f, -19.8f));

            // 9-16. Extra Expanded Barangay Community Citizens (Basketball Players, Market Vendors, Barangay Staff, Clinic Nurse, North/West Pedestrians!)
            BuildCitizenNPC("Player_Carlo", crowd.transform, new Vector3(-73f, 0.18f, 6f),
                "Player Carlo", CrowdBehaviorMode.SchoolGroup, mats["ShirtYellow"], mats["PantsDark"], mats["HairDark"], mats["SkinWarm"], 0.98f,
                false, false, null, CreatePoint(crowd.transform, "CarloEvac", evacBase + new Vector3(-6.4f, 0f, 1.4f)), Vector3.zero, Vector3.zero);

            BuildCitizenNPC("Player_Vince", crowd.transform, new Vector3(-79f, 0.18f, 10f),
                "Player Vince", CrowdBehaviorMode.SchoolGroup, mats["ShirtGreen"], mats["PantsDark"], mats["HairBrown"], mats["Skin"], 1.0f,
                false, false, null, CreatePoint(crowd.transform, "VinceEvac", evacBase + new Vector3(-5.8f, 0f, 6.2f)), Vector3.zero, Vector3.zero);

            BuildCitizenNPC("Vendor_AlingNena", crowd.transform, new Vector3(-75f, 0.24f, -29f),
                "Aling Nena", CrowdBehaviorMode.SchoolGroup, mats["ShirtCoral"], mats["PantsDark"], mats["HairGrey"], mats["SkinLight"], 0.92f,
                true, false, null, CreatePoint(crowd.transform, "NenaEvac", evacBase + new Vector3(5.8f, 0f, 6.4f)), Vector3.zero, Vector3.zero);

            BuildCitizenNPC("Vendor_MangJun", crowd.transform, new Vector3(-82f, 0.24f, -35f),
                "Mang Jun", CrowdBehaviorMode.SchoolGroup, mats["ShirtTeal"], mats["PantsDark"], mats["HairDark"], mats["SkinWarm"], 0.97f,
                false, false, null, CreatePoint(crowd.transform, "JunEvac", evacBase + new Vector3(6.8f, 0f, 1.2f)), Vector3.zero, Vector3.zero);

            BuildCitizenNPC("Barangay_Paolo", crowd.transform, new Vector3(-3f, 0.14f, 40.5f),
                "Sec. Paolo", CrowdBehaviorMode.SchoolGroup, mats["ShirtBlue"], mats["PantsDark"], mats["HairDark"], mats["Skin"], 1.0f,
                false, false, null, CreatePoint(crowd.transform, "PaoloEvac", evacBase + new Vector3(-2.5f, 0f, 7.2f)), Vector3.zero, Vector3.zero);

            BuildCitizenNPC("Clinic_NurseBea", crowd.transform, new Vector3(61f, 0.14f, -4.5f),
                "Nurse Bea", CrowdBehaviorMode.SchoolGroup, mats["White"], mats["PantsDark"], mats["HairBrown"], mats["SkinLight"], 0.95f,
                true, false, null, CreatePoint(crowd.transform, "BeaEvac", evacBase + new Vector3(2.4f, 0f, 7.2f)), Vector3.zero, Vector3.zero);

            BuildCitizenNPC("Pedestrian_Mateo", crowd.transform, new Vector3(-12f, 0.14f, 39.8f),
                "Resident Mateo", CrowdBehaviorMode.PedestrianPatrol, mats["ShirtPurple"], mats["PantsDark"], mats["HairDark"], mats["SkinWarm"], 1.0f,
                false, false, null, CreatePoint(crowd.transform, "MateoEvac", evacBase + new Vector3(-7.0f, 0f, 4.8f)),
                new Vector3(-38f, 0.14f, 39.8f), new Vector3(28f, 0.14f, 39.8f));

            BuildCitizenNPC("Pedestrian_Liza", crowd.transform, new Vector3(-42f, 0.14f, -8.2f),
                "Resident Liza", CrowdBehaviorMode.PedestrianPatrol, mats["ShirtYellow"], mats["PantsDark"], mats["HairBrown"], mats["SkinLight"], 0.94f,
                true, true, null, CreatePoint(crowd.transform, "LizaEvac", evacBase + new Vector3(7.0f, 0f, 4.8f)),
                new Vector3(-78f, 0.14f, -8.2f), new Vector3(-20f, 0.14f, -8.2f));

            // 17-22. Extra Lively Barangay Community Characters (Tanod, TODA Driver, Jeepney Driver, Sari-Sari Owner, Plaza Elder, Choir Member!)
            BuildCitizenNPC("Tanod_KuyaBoy", crowd.transform, new Vector3(16.5f, 0.14f, 39.2f),
                "Brgy. Tanod Boy", CrowdBehaviorMode.SchoolGroup, mats["SchoolTrim"], mats["PantsDark"], mats["HairDark"], mats["SkinWarm"], 1.02f,
                false, false, null, CreatePoint(crowd.transform, "BoyEvac", evacBase + new Vector3(-1.2f, 0f, 7.6f)), Vector3.zero, Vector3.zero);

            BuildCitizenNPC("TODA_KuyaJun", crowd.transform, new Vector3(26.0f, 0.14f, 11.2f),
                "TODA Driver Jun", CrowdBehaviorMode.SchoolGroup, mats["GoBagOrange"], mats["PantsDark"], mats["HairDark"], mats["SkinWarm"], 0.99f,
                false, false, null, CreatePoint(crowd.transform, "JunTODAEvac", evacBase + new Vector3(1.2f, 0f, 7.6f)), Vector3.zero, Vector3.zero);

            BuildCitizenNPC("Jeep_MangBen", crowd.transform, new Vector3(-52.5f, 0.14f, -24.5f),
                "Jeepney Driver Ben", CrowdBehaviorMode.SchoolGroup, mats["ShirtBlue"], mats["PantsDark"], mats["HairGrey"], mats["SkinWarm"], 0.98f,
                false, false, null, CreatePoint(crowd.transform, "BenJeepEvac", evacBase + new Vector3(-7.6f, 0f, 2.2f)), Vector3.zero, Vector3.zero);

            BuildCitizenNPC("SariSari_AlingRosa", crowd.transform, new Vector3(-1.8f, 0.14f, -25.4f),
                "Aling Rosa (Sari-Sari)", CrowdBehaviorMode.SchoolGroup, mats["ShirtCoral"], mats["PantsDark"], mats["HairBrown"], mats["SkinLight"], 0.93f,
                true, false, null, CreatePoint(crowd.transform, "RosaEvac", evacBase + new Vector3(7.6f, 0f, 2.2f)), Vector3.zero, Vector3.zero);

            BuildCitizenNPC("Plaza_LoloTomas", crowd.transform, new Vector3(13.0f, 0.14f, 9.2f),
                "Lolo Tomas", CrowdBehaviorMode.SchoolGroup, mats["WallCream"], mats["PantsDark"], mats["HairGrey"], mats["SkinWarm"], 0.94f,
                false, false, null, CreatePoint(crowd.transform, "TomasEvac", evacBase + new Vector3(-4.4f, 0f, 7.4f)), Vector3.zero, Vector3.zero);

            BuildCitizenNPC("Chapel_AteGrace", crowd.transform, new Vector3(-32.0f, 0.14f, -63.5f),
                "Ate Grace (Chapel)", CrowdBehaviorMode.SchoolGroup, mats["ShirtPurple"], mats["PantsDark"], mats["HairBrown"], mats["SkinLight"], 0.95f,
                true, false, null, CreatePoint(crowd.transform, "GraceChapelEvac", evacBase + new Vector3(4.4f, 0f, 7.4f)), Vector3.zero, Vector3.zero);
        }

        private static Transform CreatePoint(Transform parent, string name, Vector3 pos)
        {
            GameObject p = new GameObject(name);
            p.transform.SetParent(parent);
            p.transform.position = pos;
            return p.transform;
        }

        private enum SchoolUniformRole
        {
            None,
            Student,
            Teacher,
            PECoach,
            OfficeWorker,
            SecurityGuard
        }

        private static bool IsFemaleCharacterName(string n)
        {
            if (string.IsNullOrEmpty(n)) return false;
            return n.Contains("Lola") || n.Contains("Clara") || n.Contains("Sofia") || n.Contains("Elena") ||
                   n.Contains("Rosa") || n.Contains("Mia") || n.Contains("Ana") || n.Contains("Tess") ||
                   n.Contains("Rose") || n.Contains("Maya") || n.Contains("Grace") || n.Contains("Mae") ||
                   n.Contains("Tita") || n.Contains("Lisa") || n.Contains("Chloe") || n.Contains("Kate") ||
                   n.Contains("Belen") || n.Contains("Nika") || n.Contains("Ella") || n.Contains("Ms.") ||
                   n.Contains("Trixie") || n.Contains("Bianca") || n.Contains("Hannah") || n.Contains("Kyla") ||
                   n.Contains("Lian") || n.Contains("Aira") || n.Contains("Mika") || n.Contains("Rina") ||
                   n.Contains("Kim") || n.Contains("Bea") || n.Contains("Joy");
        }

        private static void BuildCitizenNPC(string objName, Transform parent, Vector3 pos, string displayName,
            CrowdBehaviorMode mode, Material shirtMat, Material pantsMat, Material hairMat, Material skinMat, float heightScale,
            bool hasHairBun, bool hasBackpack, Transform coverSpot, Transform evacSpot, Vector3 patrolA, Vector3 patrolB,
            SchoolUniformRole uniformRole = SchoolUniformRole.None)
        {
            GameObject root = new GameObject(objName);
            root.transform.SetParent(parent);
            root.transform.position = pos;
            root.transform.localScale = Vector3.one * heightScale;

            bool isFemale = IsFemaleCharacterName(displayName);
            bool useHairBun = uniformRole != SchoolUniformRole.None ? isFemale : hasHairBun;
            BuildHumanoidMesh(root.transform, shirtMat, pantsMat, hairMat, skinMat, false, useHairBun, hasBackpack, false,
                out Transform bodyRoot, out Transform head, out Transform lLeg, out Transform rLeg, out Transform lArm, out Transform rArm);

            if (uniformRole != SchoolUniformRole.None)
            {
                AttachSchoolUniformDetails(bodyRoot, head, lLeg, rLeg, uniformRole, isFemale);
            }

            TextMesh lbl = CreateWorldLabel(root.transform, displayName, new Vector3(0f, 2.40f, 0f), Vector3.zero, Color.white, 21, true);

            CommunityCitizenNPC npc = root.AddComponent<CommunityCitizenNPC>();
            npc.citizenName = displayName;
            npc.behaviorMode = mode;
            npc.coverSpot = coverSpot;
            npc.evacuationSpot = evacSpot;
            npc.patrolPointA = patrolA;
            npc.patrolPointB = patrolB;
            npc.bodyRoot = bodyRoot;
            npc.head = head;
            npc.leftLeg = lLeg;
            npc.rightLeg = rLeg;
            npc.leftArm = lArm;
            npc.rightArm = rArm;
            npc.overheadLabel = lbl;
        }

        private static RescueNPC BuildSingleNPC(string objName, Transform parent, Vector3 pos,
            string npcName, string dialogue, string reminder, Material shirtMat, Material pantsMat,
            float heightScale = 1f, bool requiresCarry = false, int scoreOverride = 150,
            SchoolUniformRole uniformRole = SchoolUniformRole.None)
        {
            GameObject root = new GameObject(objName);
            root.transform.SetParent(parent);
            root.transform.position = pos;
            root.transform.localScale = Vector3.one * heightScale;

            bool isElder = npcName.Contains("Lola") || npcName.Contains("Lolo") || npcName.Contains("Elderly") || npcName.Contains("Tatay");
            bool isFemale = IsFemaleCharacterName(npcName);
            bool isStudent = uniformRole == SchoolUniformRole.Student || npcName.Contains("Student") || npcName.Contains("Classmate") || npcName.Contains("Teen") || npcName.Contains("Kindergartner");
            bool wearsGlasses = isElder || npcName.Contains("Teacher") || npcName.Contains("Librarian") || npcName.Contains("Engineer") || npcName.Contains("Banker") || npcName.Contains("Santos");
            Material hairMat = isElder ? mats["HairGrey"] : (isFemale ? mats["HairBrown"] : mats["HairDark"]);
            Material skinMat = npcName.Contains("Santos") ? mats["SkinWarm"] : (isFemale ? mats["SkinLight"] : mats["Skin"]);

            BuildHumanoidMesh(root.transform, shirtMat, pantsMat, hairMat, skinMat, false, isFemale, isStudent, false,
                out Transform bodyRoot, out Transform head, out Transform lLeg, out Transform rLeg, out Transform lArm, out Transform rArm);

            if (uniformRole != SchoolUniformRole.None)
            {
                AttachSchoolUniformDetails(bodyRoot, head, lLeg, rLeg, uniformRole, isFemale);
            }

            if (wearsGlasses && head != null && uniformRole != SchoolUniformRole.Teacher)
            {
                // Crisp sculpted eyeglasses for elders, librarians & engineers!
                CreateBox("GlassesBridge", head, new Vector3(0f, 0.036f, 0.184f), new Vector3(0.050f, 0.014f, 0.014f), mats["ShoeDark"], false);
                CreateBox("GlassesFrameL", head, new Vector3(-0.072f, 0.036f, 0.184f), new Vector3(0.082f, 0.056f, 0.012f), mats["Glass"], false);
                CreateBox("GlassesRimTopL", head, new Vector3(-0.072f, 0.062f, 0.186f), new Vector3(0.086f, 0.012f, 0.014f), mats["ShoeDark"], false);
                CreateBox("GlassesFrameR", head, new Vector3(0.072f, 0.036f, 0.184f), new Vector3(0.082f, 0.056f, 0.012f), mats["Glass"], false);
                CreateBox("GlassesRimTopR", head, new Vector3(0.072f, 0.062f, 0.186f), new Vector3(0.086f, 0.012f, 0.014f), mats["ShoeDark"], false);
            }

            GameObject marker = CreateBox("StatusMarker", root.transform, new Vector3(0f, 2.45f, 0f), new Vector3(0.36f, 0.36f, 0.36f), mats["SupplyGold"], false);
            marker.transform.localRotation = Quaternion.Euler(45f, 45f, 0f);
            GameObject minimapDot = CreateSphere("MinimapDot", root.transform, new Vector3(0f, 14f, 0f), new Vector3(2.8f, 0.2f, 2.8f), mats["SupplyGold"], false);
            SetMinimapOnly(minimapDot);
            TextMesh lbl = CreateWorldLabel(root.transform, npcName, new Vector3(0f, 2.95f, 0f), Vector3.zero, Color.white, 23, true);

            CapsuleCollider col = root.AddComponent<CapsuleCollider>();
            col.isTrigger = true;
            col.center = new Vector3(0f, 1.0f, 0f);
            col.radius = 1.15f;
            col.height = 2.2f;

            RescueNPC npc = root.AddComponent<RescueNPC>();
            npc.npcName = npcName;
            npc.requiresCarry = requiresCarry;
            npc.rescueScore = scoreOverride;
            npc.rescueDialogue = dialogue;
            npc.safetyReminder = reminder;
            npc.bodyRoot = bodyRoot;
            npc.head = head;
            npc.leftLeg = lLeg;
            npc.rightLeg = rLeg;
            npc.leftArm = lArm;
            npc.rightArm = rArm;
            npc.statusMarkerRenderer = marker.GetComponent<Renderer>();
            npc.statusMarkerTransform = marker.transform;
            npc.minimapDotRenderer = minimapDot.GetComponent<Renderer>();
            npc.overheadLabel = lbl;
            return npc;
        }

        private static void BuildHumanoidMesh(Transform parent, Material shirtMat, Material pantsMat, Material headGearMat,
            Material skinMat, bool isSafetyHelmet, bool hasHairBun, bool hasBackpack, bool hasReflectiveVest,
            out Transform bodyRoot, out Transform headPivot, out Transform leftLeg, out Transform rightLeg, out Transform leftArm, out Transform rightArm)
        {
            GameObject rig = new GameObject("BodyRoot");
            rig.transform.SetParent(parent, false);
            bodyRoot = rig.transform;

            // Neck & Tailored Folded Polo / Jacket Collar with V-Neck Undershirt!
            CreateCylinder("Neck", bodyRoot, new Vector3(0f, 1.49f, 0f), new Vector3(0.135f, 0.085f, 0.135f), skinMat, false);
            CreateCylinder("ShirtCollar", bodyRoot, new Vector3(0f, 1.43f, -0.01f), new Vector3(0.25f, 0.055f, 0.22f), shirtMat, false);
            GameObject colL = CreateBox("CollarLapelL", bodyRoot, new Vector3(-0.085f, 1.40f, 0.115f), new Vector3(0.11f, 0.065f, 0.045f), shirtMat, false);
            colL.transform.localRotation = Quaternion.Euler(14f, 18f, -24f);
            GameObject colR = CreateBox("CollarLapelR", bodyRoot, new Vector3(0.085f, 1.40f, 0.115f), new Vector3(0.11f, 0.065f, 0.045f), shirtMat, false);
            colR.transform.localRotation = Quaternion.Euler(14f, -18f, 24f);
            CreateBox("InnerTeeV", bodyRoot, new Vector3(0f, 1.38f, 0.135f), new Vector3(0.10f, 0.11f, 0.03f), mats["White"], false);

            // Articulated Expressive Head (Ears, Glossy Eye Catchlights, Brows, Nose, Mouth, Hair/Visor Helmet!)
            GameObject headObj = new GameObject("HeadPivot");
            headObj.transform.SetParent(bodyRoot, false);
            headObj.transform.localPosition = new Vector3(0f, 1.67f, 0f);
            headPivot = headObj.transform;

            CreateSphere("HeadMesh", headPivot, Vector3.zero, new Vector3(0.365f, 0.415f, 0.365f), skinMat, false);
            CreateSphere("ChinContour", headPivot, new Vector3(0f, -0.145f, 0.055f), new Vector3(0.21f, 0.13f, 0.21f), skinMat, false);
            // Sculpted Ears
            CreateSphere("EarL", headPivot, new Vector3(-0.184f, -0.01f, 0.0f), new Vector3(0.058f, 0.10f, 0.068f), skinMat, false);
            CreateSphere("EarR", headPivot, new Vector3(0.184f, -0.01f, 0.0f), new Vector3(0.058f, 0.10f, 0.068f), skinMat, false);

            // Warm subtle cheek blush & layered expressive eyes (sclera + brown iris + pupil + glossy catchlight + lash rim)
            CreateSphere("CheekL", headPivot, new Vector3(-0.105f, -0.032f, 0.138f), new Vector3(0.068f, 0.044f, 0.032f), mats["ShirtCoral"], false);
            CreateSphere("CheekR", headPivot, new Vector3(0.105f, -0.032f, 0.138f), new Vector3(0.068f, 0.044f, 0.032f), mats["ShirtCoral"], false);
            CreateSphere("EyeWhiteL", headPivot, new Vector3(-0.072f, 0.034f, 0.156f), new Vector3(0.062f, 0.060f, 0.030f), mats["White"], false);
            CreateSphere("EyeWhiteR", headPivot, new Vector3(0.072f, 0.034f, 0.156f), new Vector3(0.062f, 0.060f, 0.030f), mats["White"], false);
            CreateSphere("IrisL", headPivot, new Vector3(-0.072f, 0.034f, 0.168f), new Vector3(0.042f, 0.044f, 0.022f), mats["HairBrown"], false);
            CreateSphere("IrisR", headPivot, new Vector3(0.072f, 0.034f, 0.168f), new Vector3(0.042f, 0.044f, 0.022f), mats["HairBrown"], false);
            CreateSphere("PupilL", headPivot, new Vector3(-0.072f, 0.034f, 0.175f), new Vector3(0.024f, 0.026f, 0.018f), mats["HairDark"], false);
            CreateSphere("PupilR", headPivot, new Vector3(0.072f, 0.034f, 0.175f), new Vector3(0.024f, 0.026f, 0.018f), mats["HairDark"], false);
            CreateSphere("EyeGlintL", headPivot, new Vector3(-0.061f, 0.046f, 0.184f), new Vector3(0.013f, 0.013f, 0.010f), mats["White"], false);
            CreateSphere("EyeGlintR", headPivot, new Vector3(0.083f, 0.046f, 0.184f), new Vector3(0.013f, 0.013f, 0.010f), mats["White"], false);
            CreateBox("EyelashL", headPivot, new Vector3(-0.072f, 0.062f, 0.166f), new Vector3(0.064f, 0.011f, 0.020f), mats["HairDark"], false);
            CreateBox("EyelashR", headPivot, new Vector3(0.072f, 0.062f, 0.166f), new Vector3(0.064f, 0.011f, 0.020f), mats["HairDark"], false);

            // Curved Eyebrows, Sculpted Nose Bridge & Warm Friendly Smile
            GameObject browL = CreateBox("BrowL", headPivot, new Vector3(-0.072f, 0.088f, 0.162f), new Vector3(0.072f, 0.016f, 0.020f), mats["HairDark"], false);
            browL.transform.localRotation = Quaternion.Euler(0f, 0f, 6f);
            GameObject browR = CreateBox("BrowR", headPivot, new Vector3(0.072f, 0.088f, 0.162f), new Vector3(0.072f, 0.016f, 0.020f), mats["HairDark"], false);
            browR.transform.localRotation = Quaternion.Euler(0f, 0f, -6f);
            CreateSphere("Nose", headPivot, new Vector3(0f, -0.010f, 0.178f), new Vector3(0.042f, 0.056f, 0.048f), skinMat, false);
            CreateSphere("SmileLip", headPivot, new Vector3(0f, -0.086f, 0.158f), new Vector3(0.095f, 0.024f, 0.024f), mats["ShirtCoral"], false);
            CreateBox("SmileHighlight", headPivot, new Vector3(0f, -0.082f, 0.168f), new Vector3(0.056f, 0.010f, 0.010f), mats["White"], false);

            // Detailed Safety Helmet (with Ridge Crest, Reflective Band, Clear Visor Shield & LED Headlamp) OR Layered Styled Hair!
            if (isSafetyHelmet)
            {
                CreateSphere("SafetyHelmet", headPivot, new Vector3(0f, 0.145f, 0f), new Vector3(0.425f, 0.265f, 0.435f), headGearMat, false);
                CreateBox("HelmetCrest", headPivot, new Vector3(0f, 0.258f, 0f), new Vector3(0.075f, 0.052f, 0.35f), headGearMat, false);
                CreateCylinder("HelmetReflectBand", headPivot, new Vector3(0f, 0.145f, 0f), new Vector3(0.432f, 0.022f, 0.442f), mats["ReflectiveStrip"], false);
                CreateCylinder("HelmetBrim", headPivot, new Vector3(0f, 0.125f, 0.048f), new Vector3(0.465f, 0.024f, 0.485f), headGearMat, false);
                CreateBox("HelmetHeadlamp", headPivot, new Vector3(0f, 0.185f, 0.214f), new Vector3(0.088f, 0.056f, 0.042f), mats["LampGlow"], false);
                CreateBox("HelmetVisor", headPivot, new Vector3(0f, 0.085f, 0.198f), new Vector3(0.29f, 0.078f, 0.032f), mats["Glass"], false);
            }
            else
            {
                CreateSphere("HairCap", headPivot, new Vector3(0f, 0.10f, -0.022f), new Vector3(0.405f, 0.295f, 0.415f), headGearMat, false);
                CreateSphere("HairCrownVolume", headPivot, new Vector3(0f, 0.165f, -0.015f), new Vector3(0.35f, 0.18f, 0.36f), headGearMat, false);
                CreateSphere("HairFringe", headPivot, new Vector3(0.025f, 0.135f, 0.128f), new Vector3(0.32f, 0.115f, 0.15f), headGearMat, false);
                CreateSphere("HairBackNape", headPivot, new Vector3(0f, -0.02f, -0.155f), new Vector3(0.32f, 0.24f, 0.14f), headGearMat, false);
                CreateBox("HairSideL", headPivot, new Vector3(-0.178f, 0.03f, -0.035f), new Vector3(0.050f, 0.17f, 0.19f), headGearMat, false);
                CreateBox("HairSideR", headPivot, new Vector3(0.178f, 0.03f, -0.035f), new Vector3(0.050f, 0.17f, 0.19f), headGearMat, false);
                if (hasHairBun)
                {
                    CreateCylinder("HairTieRibbon", headPivot, new Vector3(0f, 0.06f, -0.185f), new Vector3(0.14f, 0.028f, 0.14f), mats["ShirtCoral"], false);
                    CreateSphere("HairBun", headPivot, new Vector3(0f, 0.065f, -0.228f), new Vector3(0.205f, 0.205f, 0.205f), headGearMat, false);
                }
            }

            // Sculpted Rounded Athletic Torso with Tailored Shirt Details (Pockets, Buttons, Epaulettes, Hem Trim!)
            CreateCylinder("Torso", bodyRoot, new Vector3(0f, 1.15f, 0f), new Vector3(0.49f, 0.30f, 0.30f), shirtMat, false);
            CreateSphere("ChestContour", bodyRoot, new Vector3(0f, 1.28f, 0.03f), new Vector3(0.50f, 0.28f, 0.31f), shirtMat, false);
            CreateCylinder("ShirtHemTrim", bodyRoot, new Vector3(0f, 0.91f, 0f), new Vector3(0.505f, 0.025f, 0.312f), shirtMat, false);
            CreateSphere("PelvisContour", bodyRoot, new Vector3(0f, 0.85f, 0f), new Vector3(0.45f, 0.20f, 0.29f), pantsMat, false);
            CreateSphere("ShoulderL", bodyRoot, new Vector3(-0.29f, 1.37f, 0f), new Vector3(0.21f, 0.21f, 0.22f), shirtMat, false);
            CreateSphere("ShoulderR", bodyRoot, new Vector3(0.29f, 1.37f, 0f), new Vector3(0.21f, 0.21f, 0.22f), shirtMat, false);
            // Tailored Shoulder Epaulettes, Center Placket + 3 Buttons & Stitched Chest Pockets!
            CreateBox("EpauletteL", bodyRoot, new Vector3(-0.21f, 1.44f, 0.01f), new Vector3(0.14f, 0.025f, 0.075f), mats["White"], false);
            CreateBox("EpauletteR", bodyRoot, new Vector3(0.21f, 1.44f, 0.01f), new Vector3(0.14f, 0.025f, 0.075f), mats["White"], false);
            CreateBox("ShirtPlacket", bodyRoot, new Vector3(0f, 1.16f, 0.155f), new Vector3(0.048f, 0.44f, 0.020f), mats["White"], false);
            for (int b = 0; b < 3; b++)
                CreateSphere($"ShirtBtn_{b}", bodyRoot, new Vector3(0f, 1.30f - b * 0.12f, 0.168f), new Vector3(0.022f, 0.022f, 0.015f), mats["ShoeDark"], false);
            CreateBox("ChestPocketL", bodyRoot, new Vector3(-0.13f, 1.21f, 0.156f), new Vector3(0.11f, 0.12f, 0.022f), shirtMat, false);
            CreateBox("PocketFlapL", bodyRoot, new Vector3(-0.13f, 1.26f, 0.164f), new Vector3(0.115f, 0.028f, 0.020f), mats["White"], false);
            CreateBox("ChestPocketR", bodyRoot, new Vector3(0.13f, 1.21f, 0.156f), new Vector3(0.11f, 0.12f, 0.022f), shirtMat, false);
            CreateBox("PocketFlapR", bodyRoot, new Vector3(0.13f, 1.26f, 0.164f), new Vector3(0.115f, 0.028f, 0.020f), mats["White"], false);
            CreateBox("ChestBadge", bodyRoot, new Vector3(-0.13f, 1.31f, 0.162f), new Vector3(0.085f, 0.042f, 0.018f), mats["SupplyGold"], false);

            // Waist Utility Belt & Metallic Buckle
            CreateCylinder("WaistBelt", bodyRoot, new Vector3(0f, 0.87f, 0f), new Vector3(0.495f, 0.045f, 0.305f), mats["ShoeDark"], false);
            CreateBox("BeltBuckle", bodyRoot, new Vector3(0f, 0.87f, 0.158f), new Vector3(0.095f, 0.072f, 0.025f), mats["SupplyGold"], false);

            if (hasReflectiveVest)
            {
                CreateCylinder("ReflectStrip1", bodyRoot, new Vector3(0f, 1.03f, 0f), new Vector3(0.515f, 0.030f, 0.318f), mats["ReflectiveStrip"], false);
                CreateCylinder("ReflectStrip2", bodyRoot, new Vector3(0f, 1.24f, 0f), new Vector3(0.518f, 0.030f, 0.322f), mats["ReflectiveStrip"], false);
            }

            if (hasBackpack)
            {
                CreateBox("Backpack", bodyRoot, new Vector3(0f, 1.16f, -0.22f), new Vector3(0.38f, 0.46f, 0.18f), mats["GoBagOrange"], false);
                CreateBox("BackpackPocket", bodyRoot, new Vector3(0f, 1.04f, -0.32f), new Vector3(0.28f, 0.20f, 0.05f), mats["SchoolTrim"], false);
            }

            // Sculpted Articulated Arms (with ElbowPivot + Sleeve Cuff Trim!) and Legs (with KneePivot + Sneakers!)
            leftArm = CreateArmLimb("LeftArm", bodyRoot, new Vector3(-0.33f, 1.37f, 0f), shirtMat, skinMat);
            rightArm = CreateArmLimb("RightArm", bodyRoot, new Vector3(0.33f, 1.37f, 0f), shirtMat, skinMat);
            leftLeg = CreateLegLimb("LeftLeg", bodyRoot, new Vector3(-0.135f, 0.80f, 0f), pantsMat);
            rightLeg = CreateLegLimb("RightLeg", bodyRoot, new Vector3(0.135f, 0.80f, 0f), pantsMat);
        }

        /// <summary>
        /// Enhances School characters with tailored Philippine School Uniforms (matching white polo/blouse,
        /// navy slacks or pleated skirt, navy necktie or ribbon bow, school crest patch, student ID lanyard,
        /// white school socks & black leather school shoes) or official DepEd-style Teacher Uniforms
        /// (sky-blue tailored blouse/polo with navy blazer trim, DepEd scarf/tie, gold nameplate, crimson faculty ID,
        /// formal shoes & sculpted eyeglasses).
        /// </summary>
        private static void AttachSchoolUniformDetails(Transform bodyRoot, Transform head, Transform leftLeg, Transform rightLeg,
            SchoolUniformRole role, bool isFemale)
        {
            if (bodyRoot == null || role == SchoolUniformRole.None) return;

            // Helper to recolor a named child cleanly without disturbing rig pivots
            System.Action<Transform, string, Material> recolor = (rootT, childName, mat) =>
            {
                if (rootT == null || mat == null) return;
                Transform t = rootT.Find(childName);
                if (t == null) return;
                Renderer r = t.GetComponent<Renderer>();
                if (r != null) r.sharedMaterial = mat;
            };

            Transform lArm = bodyRoot.Find("LeftArm");
            Transform rArm = bodyRoot.Find("RightArm");

            if (role == SchoolUniformRole.Student)
            {
                Material navy = mats["StudentUniformNavy"];
                Material white = mats["StudentUniformWhite"];
                Material gold = mats["SupplyGold"];
                Material idBlue = mats["SchoolIDBlue"];
                Material black = mats["ShoeDark"];

                // Matching navy piping on shirt collar, sleeve cuffs, pockets & shoulder tabs
                recolor(bodyRoot, "EpauletteL", navy);
                recolor(bodyRoot, "EpauletteR", navy);
                recolor(bodyRoot, "PocketFlapL", navy);
                recolor(bodyRoot, "PocketFlapR", navy);
                recolor(bodyRoot, "ShirtHemTrim", navy);
                recolor(lArm, "SleeveCuff", navy);
                recolor(rArm, "SleeveCuff", navy);

                // Crisp Navy School Uniform Collar Piping
                CreateCylinder("UniformCollarPiping", bodyRoot, new Vector3(0f, 1.442f, -0.008f), new Vector3(0.258f, 0.022f, 0.228f), navy, false);

                // School Crest Emblem on Left Chest Pocket (Gold-rimmed Navy Shield)
                CreateBox("SchoolCrestShield", bodyRoot, new Vector3(-0.13f, 1.22f, 0.170f), new Vector3(0.064f, 0.072f, 0.012f), navy, false);
                CreateSphere("SchoolCrestGoldCore", bodyRoot, new Vector3(-0.13f, 1.225f, 0.176f), new Vector3(0.036f, 0.038f, 0.012f), gold, false);

                if (isFemale)
                {
                    // Classic Philippine Female Student Uniform Navy Ribbon Bow + Gold Clasp
                    CreateSphere("UniformBowKnot", bodyRoot, new Vector3(0f, 1.355f, 0.170f), new Vector3(0.048f, 0.042f, 0.032f), gold, false);
                    GameObject bowL = CreateBox("UniformBowL", bodyRoot, new Vector3(-0.056f, 1.355f, 0.166f), new Vector3(0.078f, 0.048f, 0.022f), navy, false);
                    bowL.transform.localRotation = Quaternion.Euler(0f, 0f, 12f);
                    GameObject bowR = CreateBox("UniformBowR", bodyRoot, new Vector3(0.056f, 1.355f, 0.166f), new Vector3(0.078f, 0.048f, 0.022f), navy, false);
                    bowR.transform.localRotation = Quaternion.Euler(0f, 0f, -12f);
                    GameObject tailL = CreateBox("UniformBowTailL", bodyRoot, new Vector3(-0.028f, 1.295f, 0.168f), new Vector3(0.032f, 0.095f, 0.016f), navy, false);
                    tailL.transform.localRotation = Quaternion.Euler(0f, 0f, -14f);
                    GameObject tailR = CreateBox("UniformBowTailR", bodyRoot, new Vector3(0.028f, 1.295f, 0.168f), new Vector3(0.032f, 0.095f, 0.016f), navy, false);
                    tailR.transform.localRotation = Quaternion.Euler(0f, 0f, 14f);

                    // Tailored Flared Navy Blue Pleated School Skirt!
                    CreateCylinder("PleatedSkirtWaist", bodyRoot, new Vector3(0f, 0.80f, 0f), new Vector3(0.495f, 0.085f, 0.325f), navy, false);
                    CreateCylinder("PleatedSkirtFlare", bodyRoot, new Vector3(0f, 0.68f, 0f), new Vector3(0.555f, 0.115f, 0.375f), navy, false);
                    CreateCylinder("PleatedSkirtHem", bodyRoot, new Vector3(0f, 0.565f, 0f), new Vector3(0.568f, 0.016f, 0.386f), white, false);
                    for (int p = -2; p <= 2; p++)
                    {
                        float px = p * 0.088f;
                        CreateBox($"SkirtPleatF_{p}", bodyRoot, new Vector3(px, 0.68f, 0.182f), new Vector3(0.018f, 0.22f, 0.022f), mats["TeacherUniformTrim"], false);
                        CreateBox($"SkirtPleatB_{p}", bodyRoot, new Vector3(px, 0.68f, -0.182f), new Vector3(0.018f, 0.22f, 0.022f), mats["TeacherUniformTrim"], false);
                    }

                    // Hair ribbon matches school uniform navy!
                    recolor(head, "HairTieRibbon", navy);
                }
                else
                {
                    // Classic Philippine Male Student Uniform Navy Necktie + Gold Diagonal Stripe
                    CreateBox("UniformTieKnot", bodyRoot, new Vector3(0f, 1.355f, 0.172f), new Vector3(0.056f, 0.052f, 0.026f), navy, false);
                    CreateBox("UniformTieBlade", bodyRoot, new Vector3(0f, 1.195f, 0.172f), new Vector3(0.050f, 0.275f, 0.020f), navy, false);
                    GameObject tieStripe = CreateBox("UniformTieStripe", bodyRoot, new Vector3(0f, 1.215f, 0.181f), new Vector3(0.052f, 0.018f, 0.010f), gold, false);
                    tieStripe.transform.localRotation = Quaternion.Euler(0f, 0f, -24f);
                }

                // Official Student School ID Lanyard + Hanging ID Card (slightly right of chest center so hand-on-heart stays crystal clear!)
                GameObject lanL = CreateBox("StudentLanyardL", bodyRoot, new Vector3(-0.025f, 1.25f, 0.168f), new Vector3(0.016f, 0.30f, 0.010f), idBlue, false);
                lanL.transform.localRotation = Quaternion.Euler(0f, 0f, 22f);
                GameObject lanR = CreateBox("StudentLanyardR", bodyRoot, new Vector3(0.115f, 1.25f, 0.168f), new Vector3(0.016f, 0.30f, 0.010f), idBlue, false);
                lanR.transform.localRotation = Quaternion.Euler(0f, 0f, -8f);
                CreateBox("StudentIDCard", bodyRoot, new Vector3(0.095f, 1.06f, 0.175f), new Vector3(0.072f, 0.102f, 0.012f), white, false);
                CreateBox("StudentIDHeader", bodyRoot, new Vector3(0.095f, 1.098f, 0.180f), new Vector3(0.070f, 0.024f, 0.010f), idBlue, false);

                // Recolor Backpack to Tidy Matching Navy-and-Gold School Bag
                recolor(bodyRoot, "Backpack", navy);
                recolor(bodyRoot, "BackpackPocket", idBlue);
                Transform bp = bodyRoot.Find("Backpack");
                if (bp != null)
                {
                    CreateBox("SchoolBagStripe", bodyRoot, new Vector3(0f, 1.26f, -0.315f), new Vector3(0.32f, 0.036f, 0.02f), gold, false);
                }

                // Proper Black Leather School Shoes + Crisp White Uniform Socks!
                Transform[] legs = { leftLeg, rightLeg };
                for (int i = 0; i < legs.Length; i++)
                {
                    if (legs[i] == null) continue;
                    Transform knee = legs[i].Find("KneePivot");
                    if (knee == null) continue;
                    if (isFemale)
                    {
                        // Visible lower legs with crisp white knee socks under the pleated skirt
                        recolor(knee, "ShinTube", mats["Skin"]);
                        recolor(knee, "KneeJoint", mats["Skin"]);
                        CreateCylinder("SchoolWhiteSock", knee, new Vector3(0f, -0.24f, 0f), new Vector3(0.164f, 0.105f, 0.164f), white, false);
                    }
                    else
                    {
                        CreateCylinder("SchoolWhiteSock", knee, new Vector3(0f, -0.305f, 0f), new Vector3(0.162f, 0.045f, 0.162f), white, false);
                    }
                    recolor(knee, "TrouserCuff", isFemale ? white : navy);
                    recolor(knee, "ShoeToe", black);
                    recolor(knee, "ShoeSole", black);
                    recolor(knee, "ShoeLaces", black);
                    recolor(knee, "ShoeHeelTab", black);
                }
            }
            else if (role == SchoolUniformRole.Teacher)
            {
                Material navyTrim = mats["TeacherUniformTrim"];
                Material slacks = mats["TeacherUniformSlacks"];
                Material gold = mats["SupplyGold"];
                Material white = mats["White"];
                Material facultyRed = mats["TeacherIDCrimson"];
                Material black = mats["ShoeDark"];

                // Official DepEd-Style Tailored Teacher Blazer Collar, Piping & Sleeve Cuffs!
                recolor(bodyRoot, "EpauletteL", navyTrim);
                recolor(bodyRoot, "EpauletteR", navyTrim);
                recolor(bodyRoot, "PocketFlapL", navyTrim);
                recolor(bodyRoot, "PocketFlapR", navyTrim);
                recolor(bodyRoot, "ShirtPlacket", navyTrim);
                recolor(bodyRoot, "ShirtHemTrim", navyTrim);
                recolor(lArm, "SleeveCuff", navyTrim);
                recolor(rArm, "SleeveCuff", navyTrim);

                // Tailored Navy Teacher Collar & Open-Blazer Accent Stripes
                CreateCylinder("TeacherCollarTrim", bodyRoot, new Vector3(0f, 1.442f, -0.008f), new Vector3(0.260f, 0.024f, 0.230f), navyTrim, false);
                CreateBox("TeacherBlazerPanelL", bodyRoot, new Vector3(-0.175f, 1.15f, 0.132f), new Vector3(0.125f, 0.44f, 0.055f), navyTrim, false);
                CreateBox("TeacherBlazerPanelR", bodyRoot, new Vector3(0.175f, 1.15f, 0.132f), new Vector3(0.125f, 0.44f, 0.055f), navyTrim, false);
                CreateBox("TeacherDepEdPin", bodyRoot, new Vector3(-0.145f, 1.31f, 0.170f), new Vector3(0.088f, 0.036f, 0.016f), gold, false);

                if (isFemale)
                {
                    // Elegant Folded DepEd Teacher Scarf + Gold Brooch + Formal Pencil Skirt
                    CreateBox("TeacherScarfL", bodyRoot, new Vector3(-0.048f, 1.35f, 0.168f), new Vector3(0.075f, 0.055f, 0.024f), navyTrim, false);
                    CreateBox("TeacherScarfR", bodyRoot, new Vector3(0.048f, 1.35f, 0.168f), new Vector3(0.075f, 0.055f, 0.024f), navyTrim, false);
                    CreateBox("TeacherScarfDrape", bodyRoot, new Vector3(0f, 1.26f, 0.170f), new Vector3(0.072f, 0.14f, 0.020f), navyTrim, false);
                    CreateSphere("TeacherGoldBrooch", bodyRoot, new Vector3(0f, 1.345f, 0.180f), new Vector3(0.040f, 0.040f, 0.022f), gold, false);

                    // Formal Tailored Dark Pencil Midi Skirt
                    CreateCylinder("TeacherSkirtUpper", bodyRoot, new Vector3(0f, 0.78f, 0f), new Vector3(0.495f, 0.105f, 0.320f), slacks, false);
                    CreateCylinder("TeacherSkirtLower", bodyRoot, new Vector3(0f, 0.60f, 0f), new Vector3(0.485f, 0.125f, 0.315f), slacks, false);
                    recolor(head, "HairTieRibbon", navyTrim);
                }
                else
                {
                    // Male Teacher Formal Navy Necktie + Gold Tie Clip
                    CreateBox("TeacherTieKnot", bodyRoot, new Vector3(0f, 1.355f, 0.172f), new Vector3(0.056f, 0.052f, 0.026f), navyTrim, false);
                    CreateBox("TeacherTieBlade", bodyRoot, new Vector3(0f, 1.185f, 0.172f), new Vector3(0.052f, 0.29f, 0.020f), navyTrim, false);
                    CreateBox("TeacherTieClip", bodyRoot, new Vector3(0f, 1.21f, 0.182f), new Vector3(0.056f, 0.015f, 0.010f), gold, false);
                }

                // Official Crimson Faculty ID Lanyard + Hanging Faculty ID Card
                GameObject lanL = CreateBox("FacultyLanyardL", bodyRoot, new Vector3(-0.025f, 1.25f, 0.170f), new Vector3(0.018f, 0.30f, 0.010f), facultyRed, false);
                lanL.transform.localRotation = Quaternion.Euler(0f, 0f, 22f);
                GameObject lanR = CreateBox("FacultyLanyardR", bodyRoot, new Vector3(0.115f, 1.25f, 0.170f), new Vector3(0.018f, 0.30f, 0.010f), facultyRed, false);
                lanR.transform.localRotation = Quaternion.Euler(0f, 0f, -8f);
                CreateBox("FacultyIDCard", bodyRoot, new Vector3(0.095f, 1.055f, 0.178f), new Vector3(0.078f, 0.108f, 0.014f), white, false);
                CreateBox("FacultyIDHeader", bodyRoot, new Vector3(0.095f, 1.096f, 0.184f), new Vector3(0.076f, 0.026f, 0.010f), facultyRed, false);

                // Sculpted Teacher Eyeglasses
                if (head != null)
                {
                    CreateBox("GlassesBridge", head, new Vector3(0f, 0.036f, 0.184f), new Vector3(0.050f, 0.014f, 0.014f), black, false);
                    CreateBox("GlassesFrameL", head, new Vector3(-0.072f, 0.036f, 0.184f), new Vector3(0.082f, 0.056f, 0.012f), mats["Glass"], false);
                    CreateBox("GlassesRimTopL", head, new Vector3(-0.072f, 0.062f, 0.186f), new Vector3(0.086f, 0.012f, 0.014f), black, false);
                    CreateBox("GlassesFrameR", head, new Vector3(0.072f, 0.036f, 0.184f), new Vector3(0.082f, 0.056f, 0.012f), mats["Glass"], false);
                    CreateBox("GlassesRimTopR", head, new Vector3(0.072f, 0.062f, 0.186f), new Vector3(0.086f, 0.012f, 0.014f), black, false);
                }

                // Formal Black Teacher Shoes
                Transform[] legs = { leftLeg, rightLeg };
                for (int i = 0; i < legs.Length; i++)
                {
                    if (legs[i] == null) continue;
                    Transform knee = legs[i].Find("KneePivot");
                    if (knee == null) continue;
                    if (isFemale)
                    {
                        recolor(knee, "ShinTube", mats["SkinLight"]);
                        recolor(knee, "KneeJoint", mats["SkinLight"]);
                    }
                    recolor(knee, "ShoeToe", black);
                    recolor(knee, "ShoeSole", black);
                    recolor(knee, "ShoeLaces", black);
                    recolor(knee, "ShoeHeelTab", black);
                }
            }
            else if (role == SchoolUniformRole.PECoach)
            {
                // Official School PE Faculty Tracksuit Trim + Coach Whistle Lanyard!
                Material gold = mats["SupplyGold"];
                Material white = mats["White"];
                recolor(bodyRoot, "EpauletteL", gold);
                recolor(bodyRoot, "EpauletteR", gold);
                CreateBox("PETrackStripeL", bodyRoot, new Vector3(-0.24f, 1.15f, 0.05f), new Vector3(0.035f, 0.44f, 0.22f), white, false);
                CreateBox("PETrackStripeR", bodyRoot, new Vector3(0.24f, 1.15f, 0.05f), new Vector3(0.035f, 0.44f, 0.22f), white, false);
                GameObject wLan = CreateBox("CoachWhistleCord", bodyRoot, new Vector3(0f, 1.24f, 0.170f), new Vector3(0.018f, 0.28f, 0.010f), gold, false);
                CreateSphere("CoachWhistle", bodyRoot, new Vector3(0f, 1.08f, 0.182f), new Vector3(0.052f, 0.036f, 0.062f), mats["SilverMetal"], false);
            }
            else if (role == SchoolUniformRole.OfficeWorker)
            {
                // Corporate Business Suit Attire (Blazer Lapels, Formal Tie/Scarf, Corporate ID Badge & Dress Shoes!)
                Material suitDark = mats["TeacherUniformTrim"];
                Material slacks = mats["TeacherUniformSlacks"];
                Material idBlue = mats["SchoolIDBlue"];
                Material gold = mats["SupplyGold"];
                Material white = mats["White"];
                Material black = mats["ShoeDark"];

                recolor(bodyRoot, "EpauletteL", suitDark);
                recolor(bodyRoot, "EpauletteR", suitDark);
                recolor(bodyRoot, "PocketFlapL", suitDark);
                recolor(bodyRoot, "PocketFlapR", suitDark);
                recolor(lArm, "SleeveCuff", white);
                recolor(rArm, "SleeveCuff", white);

                // Tailored Business Blazer Front Panels
                CreateBox("CorpBlazerL", bodyRoot, new Vector3(-0.17f, 1.14f, 0.132f), new Vector3(0.13f, 0.45f, 0.055f), suitDark, false);
                CreateBox("CorpBlazerR", bodyRoot, new Vector3(0.17f, 1.14f, 0.132f), new Vector3(0.13f, 0.45f, 0.055f), suitDark, false);

                if (isFemale)
                {
                    CreateBox("CorpScarf", bodyRoot, new Vector3(0f, 1.33f, 0.168f), new Vector3(0.12f, 0.06f, 0.024f), mats["TeacherIDCrimson"], false);
                    CreateSphere("CorpPin", bodyRoot, new Vector3(0f, 1.33f, 0.180f), new Vector3(0.034f, 0.034f, 0.020f), gold, false);
                    CreateCylinder("CorpPencilSkirt1", bodyRoot, new Vector3(0f, 0.78f, 0f), new Vector3(0.49f, 0.10f, 0.318f), slacks, false);
                    CreateCylinder("CorpPencilSkirt2", bodyRoot, new Vector3(0f, 0.61f, 0f), new Vector3(0.475f, 0.12f, 0.310f), slacks, false);
                }
                else
                {
                    CreateBox("CorpTieKnot", bodyRoot, new Vector3(0f, 1.355f, 0.172f), new Vector3(0.056f, 0.052f, 0.026f), mats["TeacherIDCrimson"], false);
                    CreateBox("CorpTieBlade", bodyRoot, new Vector3(0f, 1.185f, 0.172f), new Vector3(0.052f, 0.29f, 0.020f), mats["TeacherIDCrimson"], false);
                    CreateBox("CorpTieClip", bodyRoot, new Vector3(0f, 1.21f, 0.182f), new Vector3(0.056f, 0.014f, 0.010f), gold, false);
                }

                // Corporate Access Card ID Lanyard
                GameObject cLanL = CreateBox("CorpLanL", bodyRoot, new Vector3(-0.025f, 1.25f, 0.170f), new Vector3(0.016f, 0.30f, 0.010f), idBlue, false);
                cLanL.transform.localRotation = Quaternion.Euler(0f, 0f, 22f);
                GameObject cLanR = CreateBox("CorpLanR", bodyRoot, new Vector3(0.115f, 1.25f, 0.170f), new Vector3(0.016f, 0.30f, 0.010f), idBlue, false);
                cLanR.transform.localRotation = Quaternion.Euler(0f, 0f, -8f);
                CreateBox("CorpIDCard", bodyRoot, new Vector3(0.095f, 1.055f, 0.178f), new Vector3(0.076f, 0.106f, 0.014f), white, false);
                CreateBox("CorpIDStrip", bodyRoot, new Vector3(0.095f, 1.095f, 0.184f), new Vector3(0.074f, 0.024f, 0.010f), idBlue, false);

                Transform[] legs = { leftLeg, rightLeg };
                for (int i = 0; i < legs.Length; i++)
                {
                    if (legs[i] == null) continue;
                    Transform knee = legs[i].Find("KneePivot");
                    if (knee == null) continue;
                    if (isFemale)
                    {
                        recolor(knee, "ShinTube", mats["SkinLight"]);
                        recolor(knee, "KneeJoint", mats["SkinLight"]);
                    }
                    recolor(knee, "ShoeToe", black);
                    recolor(knee, "ShoeSole", black);
                    recolor(knee, "ShoeLaces", black);
                    recolor(knee, "ShoeHeelTab", black);
                }
            }
            else if (role == SchoolUniformRole.SecurityGuard)
            {
                // Official Philippine Building Security Guard Uniform (Navy Epaulettes, Gold Shield, Radio & Peaked Guard Cap!)
                Material navy = mats["TeacherUniformTrim"];
                Material gold = mats["SupplyGold"];
                Material black = mats["ShoeDark"];

                recolor(bodyRoot, "EpauletteL", navy);
                recolor(bodyRoot, "EpauletteR", navy);
                recolor(bodyRoot, "PocketFlapL", navy);
                recolor(bodyRoot, "PocketFlapR", navy);
                recolor(lArm, "SleeveCuff", navy);
                recolor(rArm, "SleeveCuff", navy);

                // Gleaming Gold Security Badge & Shoulder Patch + Belt Radio
                CreateBox("GuardShieldBadge", bodyRoot, new Vector3(-0.135f, 1.29f, 0.172f), new Vector3(0.078f, 0.088f, 0.016f), gold, false);
                CreateBox("GuardNamePlate", bodyRoot, new Vector3(0.135f, 1.29f, 0.170f), new Vector3(0.092f, 0.032f, 0.014f), black, false);
                CreateBox("GuardBeltRadio", bodyRoot, new Vector3(0.24f, 0.88f, 0.06f), new Vector3(0.08f, 0.16f, 0.07f), black, false);
                CreateCylinder("GuardRadioAnt", bodyRoot, new Vector3(0.24f, 1.04f, 0.06f), new Vector3(0.016f, 0.11f, 0.016f), black, false);

                // Peaked Navy Security Guard Cap with Gold Emblem!
                if (head != null)
                {
                    CreateCylinder("GuardCapCrown", head, new Vector3(0f, 0.18f, 0f), new Vector3(0.42f, 0.095f, 0.43f), navy, false);
                    CreateCylinder("GuardCapBand", head, new Vector3(0f, 0.13f, 0f), new Vector3(0.43f, 0.032f, 0.44f), black, false);
                    CreateBox("GuardCapVisor", head, new Vector3(0f, 0.11f, 0.21f), new Vector3(0.32f, 0.025f, 0.18f), black, false);
                    CreateSphere("GuardCapEmblem", head, new Vector3(0f, 0.175f, 0.215f), new Vector3(0.065f, 0.065f, 0.025f), gold, false);
                }

                Transform[] legs = { leftLeg, rightLeg };
                for (int i = 0; i < legs.Length; i++)
                {
                    if (legs[i] == null) continue;
                    Transform knee = legs[i].Find("KneePivot");
                    if (knee == null) continue;
                    recolor(knee, "ShoeToe", black);
                    recolor(knee, "ShoeSole", black);
                    recolor(knee, "ShoeLaces", black);
                    recolor(knee, "ShoeHeelTab", black);
                }
            }
        }

        private static Transform CreateArmLimb(string name, Transform parent, Vector3 pivotLocal, Material sleeveMat, Material skinMat)
        {
            GameObject pivot = new GameObject(name);
            pivot.transform.SetParent(parent, false);
            pivot.transform.localPosition = pivotLocal;
            CreateCylinder("UpperArm", pivot.transform, new Vector3(0f, -0.14f, 0f), new Vector3(0.150f, 0.16f, 0.150f), sleeveMat, false);
            CreateCylinder("SleeveCuff", pivot.transform, new Vector3(0f, -0.27f, 0f), new Vector3(0.160f, 0.025f, 0.160f), mats["White"], false);

            // Real Articulated ElbowPivot so forearms bend naturally while walking AND wrap behind head in Drop-Cover-Hold!
            GameObject elbowPivot = new GameObject("ElbowPivot");
            elbowPivot.transform.SetParent(pivot.transform, false);
            elbowPivot.transform.localPosition = new Vector3(0f, -0.30f, 0f);
            CreateSphere("ElbowJoint", elbowPivot.transform, Vector3.zero, new Vector3(0.130f, 0.130f, 0.130f), skinMat, false);
            CreateCylinder("Forearm", elbowPivot.transform, new Vector3(0f, -0.14f, 0f), new Vector3(0.118f, 0.145f, 0.118f), skinMat, false);
            CreateSphere("Hand", elbowPivot.transform, new Vector3(0f, -0.29f, 0.01f), new Vector3(0.125f, 0.135f, 0.105f), skinMat, false);
            CreateSphere("Thumb", elbowPivot.transform, new Vector3(name.Contains("Left") ? 0.055f : -0.055f, -0.27f, 0.045f), new Vector3(0.045f, 0.065f, 0.045f), skinMat, false);
            return pivot.transform;
        }

        private static Transform CreateLegLimb(string name, Transform parent, Vector3 pivotLocal, Material pantsMat)
        {
            GameObject pivot = new GameObject(name);
            pivot.transform.SetParent(parent, false);
            pivot.transform.localPosition = pivotLocal;
            CreateCylinder("LegTube", pivot.transform, new Vector3(0f, -0.18f, 0f), new Vector3(0.185f, 0.19f, 0.185f), pantsMat, false);

            // Real Articulated KneePivot so knees bend naturally while walking AND kneel realistically on the floor in Drop-Cover-Hold!
            GameObject kneePivot = new GameObject("KneePivot");
            kneePivot.transform.SetParent(pivot.transform, false);
            kneePivot.transform.localPosition = new Vector3(0f, -0.36f, 0f);
            CreateSphere("KneeJoint", kneePivot.transform, Vector3.zero, new Vector3(0.168f, 0.155f, 0.168f), pantsMat, false);
            CreateCylinder("ShinTube", kneePivot.transform, new Vector3(0f, -0.18f, 0f), new Vector3(0.155f, 0.19f, 0.155f), pantsMat, false);
            // Detailed Athletic Sneakers with Contrast Midsole, Laces Stripe, Heel Tab & Trouser Cuff!
            CreateCylinder("TrouserCuff", kneePivot.transform, new Vector3(0f, -0.32f, 0f), new Vector3(0.168f, 0.025f, 0.168f), pantsMat, false);
            CreateBox("Shoe", kneePivot.transform, new Vector3(0f, -0.36f, 0.05f), new Vector3(0.185f, 0.105f, 0.29f), mats["ShoeDark"], false);
            CreateSphere("ShoeToe", kneePivot.transform, new Vector3(0f, -0.37f, 0.175f), new Vector3(0.175f, 0.095f, 0.125f), mats["White"], false);
            CreateBox("ShoeLaces", kneePivot.transform, new Vector3(0f, -0.308f, 0.105f), new Vector3(0.075f, 0.014f, 0.12f), mats["White"], false);
            CreateBox("ShoeHeelTab", kneePivot.transform, new Vector3(0f, -0.31f, -0.092f), new Vector3(0.085f, 0.045f, 0.025f), mats["SupplyGold"], false);
            CreateBox("ShoeSole", kneePivot.transform, new Vector3(0f, -0.415f, 0.055f), new Vector3(0.195f, 0.030f, 0.31f), mats["White"], false);
            return pivot.transform;
        }

        private static Transform CreateLimb(string name, Transform parent, Vector3 pivotLocal, Vector3 meshOffset, Vector3 size, Material mat)
        {
            GameObject pivot = new GameObject(name);
            pivot.transform.SetParent(parent);
            pivot.transform.localPosition = pivotLocal;
            CreateBox("Mesh", pivot.transform, meshOffset, size, mat, false);
            return pivot.transform;
        }

        private static ObjectiveBeacon BuildObjectiveSkyBeacon()
        {
            GameObject obj = new GameObject("Objective_Sky_Beacon");
            GameObject beam = CreateCylinder("BeaconBeam", obj.transform, new Vector3(0f, 16f, 0f), new Vector3(1.4f, 16f, 1.4f), mats["SkyBeacon"], false);
            ObjectiveBeacon beacon = obj.AddComponent<ObjectiveBeacon>();
            beacon.beamRenderer = beam.GetComponent<Renderer>();
            obj.SetActive(false);
            return beacon;
        }

        // =========================================================================
        // 6. PLAYER (WITH FLASHLIGHT), MINIMAP CAMERA & AUDIO MANAGER
        // =========================================================================

        private static PlayerController BuildPlayer(Vector3 spawnPos)
        {
            GameObject player = new GameObject("Player");
            player.tag = "Player";
            player.transform.position = spawnPos;
            player.transform.rotation = Quaternion.identity;

            CharacterController cc = player.AddComponent<CharacterController>();
            cc.height = 1.80f;
            cc.radius = 0.36f;
            cc.center = new Vector3(0f, 0.90f, 0f);
            cc.stepOffset = 0.38f;
            cc.slopeLimit = 45f;

            GameObject pivotObj = new GameObject("CameraPivot");
            pivotObj.transform.SetParent(player.transform, false);
            pivotObj.transform.localPosition = new Vector3(0f, 1.62f, 0f);

            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            camObj.transform.SetParent(pivotObj.transform, false);
            camObj.transform.localPosition = Vector3.zero;

            Camera cam = camObj.AddComponent<Camera>();
            cam.fieldOfView = 65f;
            cam.nearClipPlane = 0.12f;
            cam.farClipPlane = 240f;
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.cullingMask = ~(1 << MinimapLayer);
            UniversalAdditionalCameraData camData = camObj.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
            camObj.AddComponent<AudioListener>();

            // Emergency Flashlight SpotLight attached to Player Camera ([F] key)
            GameObject flashObj = new GameObject("Emergency_Flashlight_Spot");
            flashObj.transform.SetParent(camObj.transform, false);
            flashObj.transform.localPosition = new Vector3(0.22f, -0.14f, 0.25f);
            Light spot = flashObj.AddComponent<Light>();
            spot.type = LightType.Spot;
            spot.color = new Color(1f, 0.96f, 0.86f);
            spot.intensity = 24f;
            spot.range = 28f;
            spot.spotAngle = 54f;
            spot.innerSpotAngle = 32f;
            spot.shadows = LightShadows.Soft;
            spot.enabled = false;

            // Sculpted First-Person Protective Shield Arms (Detailed Sleeves, Cuffs, Wristwatch & Hands!)
            GameObject shieldRig = new GameObject("FirstPerson_CoverArms");
            shieldRig.transform.SetParent(camObj.transform, false);
            shieldRig.transform.localPosition = new Vector3(0f, -0.04f, 0.42f);

            GameObject leftForearm = CreateCylinder("LeftShieldArm", shieldRig.transform, new Vector3(-0.30f, 0.17f, 0.08f), new Vector3(0.115f, 0.24f, 0.115f), mats["ShirtBlue"], false);
            leftForearm.transform.localRotation = Quaternion.Euler(68f, 38f, -16f);
            CreateCylinder("LeftCuff", leftForearm.transform, new Vector3(0f, 0.85f, 0f), new Vector3(1.06f, 0.12f, 1.06f), mats["White"], false);
            CreateCylinder("LeftWristwatch", leftForearm.transform, new Vector3(0f, 1.02f, 0f), new Vector3(1.02f, 0.09f, 1.02f), mats["ShoeDark"], false);
            CreateSphere("LeftHand", leftForearm.transform, new Vector3(0f, 1.24f, 0f), new Vector3(1.08f, 0.44f, 0.82f), mats["Skin"], false);

            GameObject rightForearm = CreateCylinder("RightShieldArm", shieldRig.transform, new Vector3(0.30f, 0.17f, 0.08f), new Vector3(0.115f, 0.24f, 0.115f), mats["ShirtBlue"], false);
            rightForearm.transform.localRotation = Quaternion.Euler(68f, -38f, 16f);
            CreateCylinder("RightCuff", rightForearm.transform, new Vector3(0f, 0.85f, 0f), new Vector3(1.06f, 0.12f, 1.06f), mats["White"], false);
            CreateSphere("RightHand", rightForearm.transform, new Vector3(0f, 1.24f, 0f), new Vector3(1.08f, 0.44f, 0.82f), mats["Skin"], false);
            shieldRig.SetActive(false);

            // Enhanced Hero 3D Player Avatar for Third-Person Mode ([V] toggle!)
            GameObject avatarRoot = new GameObject("Player_3D_Avatar");
            avatarRoot.transform.SetParent(player.transform, false);
            BuildHumanoidMesh(avatarRoot.transform, mats["PlayerHeroShirt"], mats["PantsDark"], mats["HairDark"], mats["Skin"],
                false, false, false, false,
                out Transform avBody, out Transform avHead, out Transform avLLeg, out Transform avRLeg, out Transform avLArm, out Transform avRArm);

            // Hero Player Special Tactical DRRM Responder Gear: Shoulder Radio w/ Antenna, Belt Med Pouch, Water Canteen & Wristwatch!
            GameObject radio = new GameObject("Hero_ShoulderRadio");
            radio.transform.SetParent(avBody, false);
            radio.transform.localPosition = new Vector3(0.19f, 1.33f, 0.14f);
            CreateBox("RadioBody", radio.transform, Vector3.zero, new Vector3(0.08f, 0.13f, 0.05f), mats["ShoeDark"], false);
            CreateCylinder("RadioAntenna", radio.transform, new Vector3(0.02f, 0.12f, 0f), new Vector3(0.015f, 0.10f, 0.015f), mats["SilverMetal"], false);
            CreateSphere("RadioLED", radio.transform, new Vector3(-0.02f, 0.04f, 0.028f), new Vector3(0.022f, 0.022f, 0.015f), mats["SafeGreen"], false);

            CreateBox("Hero_BeltMedPouch", avBody, new Vector3(-0.24f, 0.85f, 0.06f), new Vector3(0.10f, 0.13f, 0.12f), mats["FirstAidRed"], false);
            CreateBox("Hero_MedCrossH", avBody, new Vector3(-0.295f, 0.85f, 0.06f), new Vector3(0.01f, 0.022f, 0.065f), mats["White"], false);
            CreateBox("Hero_MedCrossV", avBody, new Vector3(-0.295f, 0.85f, 0.06f), new Vector3(0.01f, 0.065f, 0.022f), mats["White"], false);
            CreateCylinder("Hero_WaterCanteen", avBody, new Vector3(0.24f, 0.84f, 0.04f), new Vector3(0.085f, 0.09f, 0.085f), mats["WaterBlue"], false);
            Transform leftElbow = avLArm.Find("ElbowPivot");
            CreateCylinder("Hero_Wristwatch", leftElbow != null ? leftElbow : avLArm, new Vector3(0f, -0.22f, 0f), new Vector3(0.128f, 0.025f, 0.128f), mats["ShoeDark"], false);

            // Detachable Orange Emergency Go-Bag Backpack on Avatar's back (appears once collected!)
            GameObject playerBag = new GameObject("Wearable_GoBag");
            playerBag.transform.SetParent(avBody, false);
            CreateBox("BagMain", playerBag.transform, new Vector3(0f, 1.15f, -0.22f), new Vector3(0.40f, 0.48f, 0.20f), mats["GoBagOrange"], false);
            CreateBox("BagStripe", playerBag.transform, new Vector3(0f, 1.05f, -0.33f), new Vector3(0.30f, 0.16f, 0.04f), mats["HazardStripes"], false);
            CreateCylinder("BagBedroll", playerBag.transform, new Vector3(0f, 1.43f, -0.22f), new Vector3(0.11f, 0.21f, 0.11f), mats["SchoolTrim"], false).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            playerBag.SetActive(false);

            // Handheld Flashlight Prop on Avatar's Right Hand (attached to ElbowPivot so it bends with arm!)
            Transform rightElbow = avRArm.Find("ElbowPivot");
            GameObject handFlash = new GameObject("Handheld_Flashlight");
            handFlash.transform.SetParent(rightElbow != null ? rightElbow : avRArm, false);
            handFlash.transform.localPosition = new Vector3(0f, -0.28f, 0.12f);
            CreateCylinder("Torch", handFlash.transform, Vector3.zero, new Vector3(0.08f, 0.18f, 0.08f), mats["SupplyGold"], false).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            handFlash.SetActive(false);

            avatarRoot.SetActive(false);

            PlayerAvatarAnimator paa = player.AddComponent<PlayerAvatarAnimator>();
            paa.avatarRoot = avatarRoot;
            paa.bodyRoot = avBody;
            paa.head = avHead;
            paa.leftLeg = avLLeg;
            paa.rightLeg = avRLeg;
            paa.leftArm = avLArm;
            paa.rightArm = avRArm;
            paa.goBagBackpack = playerBag;
            paa.handheldFlashlight = handFlash;

            PlayerFlashlight pf = player.AddComponent<PlayerFlashlight>();
            pf.spotLight = spot;

            player.AddComponent<PlayerTools>();

            // Carry Anchor on Player's right shoulder/side for Carry-to-Safety rescues!
            GameObject carryAnchor = new GameObject("CarryAnchor");
            carryAnchor.transform.SetParent(player.transform, false);
            carryAnchor.transform.localPosition = new Vector3(0.58f, 0.42f, 0.42f);
            PlayerCarrySystem carrySys = player.AddComponent<PlayerCarrySystem>();
            carrySys.carryAnchor = carryAnchor.transform;

            PlayerController pc = player.AddComponent<PlayerController>();
            pc.cameraPivot = pivotObj.transform;
            pc.cameraTransform = camObj.transform;
            pc.firstPersonCoverArms = shieldRig.transform;

            player.AddComponent<PlayerHealth>();
            player.AddComponent<PlayerOutfitApplier>();
            player.AddComponent<VRImmersionController>();
            player.AddComponent<EmergencyRadioSystem>();

            PlayerInteraction pi = player.AddComponent<PlayerInteraction>();
            pi.playerCamera = cam;

            SavePrefab(player, $"{PrefabsRoot}/Player.prefab");
            return pc;
        }

        private static void BuildMinimapRig(Transform playerTransform)
        {
            // Overhead Cyan Player Marker (visible ONLY on Minimap camera, invisible in 3D view!)
            GameObject arrow = new GameObject("Minimap_PlayerArrow");
            CreateMeshObject("ArrowHead", arrow.transform, treeConeMesh, mats["PlayerArrow"],
                Vector3.zero, new Vector3(1.8f, 2.5f, 1.8f), new Vector3(90f, 0f, 0f), false);
            SetMinimapOnly(arrow);

            GameObject camObj = new GameObject("Minimap_Camera");
            camObj.transform.position = new Vector3(playerTransform.position.x, 56f, playerTransform.position.z);
            camObj.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            Camera mCam = camObj.AddComponent<Camera>();
            mCam.orthographic = true;
            mCam.orthographicSize = 36f;
            mCam.cullingMask = ~0;
            mCam.clearFlags = CameraClearFlags.SolidColor;
            mCam.backgroundColor = new Color(0.10f, 0.16f, 0.22f, 1f);
            mCam.targetTexture = minimapRT;
            mCam.depth = -5;
            UniversalAdditionalCameraData mCamData = camObj.AddComponent<UniversalAdditionalCameraData>();
            mCamData.renderPostProcessing = false;

            MinimapController mc = camObj.AddComponent<MinimapController>();
            mc.playerTarget = playerTransform;
            mc.playerArrowMarker = arrow.transform;
        }

        private static void SetMinimapOnly(GameObject root)
        {
            if (root == null) return;
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                t.gameObject.layer = MinimapLayer;
            }
            foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
            {
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
        }

        private static AudioManager BuildAudioManager()
        {
            GameObject obj = new GameObject("AudioManager");
            AudioManager am = obj.AddComponent<AudioManager>();
            am.bgmClip = LoadAudio("BGM_Ambient.wav");
            am.earthquakeRumbleClip = LoadAudio("SFX_EarthquakeRumble.wav");
            am.warningAlarmClip = LoadAudio("SFX_WarningAlarm.wav");
            am.footstepClip = LoadAudio("SFX_Footstep.wav");
            am.uiClickClip = LoadAudio("SFX_UIClick.wav");
            am.pickupClip = LoadAudio("SFX_Pickup.wav");
            am.missionCompleteClip = LoadAudio("SFX_MissionComplete.wav");
            am.hazardWarningClip = LoadAudio("SFX_HazardWarning.wav");
            am.npcSavedClip = LoadAudio("SFX_NPCSaved.wav");
            am.victoryFanfareClip = LoadAudio("SFX_VictoryFanfare.wav");
            am.flashlightClickClip = LoadAudio("SFX_FlashlightClick.wav");
            am.debrisCrashClip = LoadAudio("SFX_DebrisCrash.wav");
            am.powerOutageClip = LoadAudio("SFX_PowerOutage.wav");
            am.quizCorrectClip = LoadAudio("SFX_QuizCorrect.wav");
            am.voEarthquakeAlert = LoadAudio("VO_EarthquakeAlert.wav");
            am.voPowerOutage = LoadAudio("VO_PowerOutage.wav");
            am.voEvacuateNow = LoadAudio("VO_EvacuateNow.wav");
            am.voAftershockAlert = LoadAudio("VO_AftershockAlert.wav");
            am.voAllClearVictory = LoadAudio("VO_AllClearVictory.wav");
            am.voMission5Relief = LoadAudio("VO_Mission5Relief.wav");
            am.voMission6Hazards = LoadAudio("VO_Mission6Hazards.wav");
            am.voStrongAftershock = LoadAudio("VO_StrongAftershock.wav");
            am.voTsunamiWarning = LoadAudio("VO_TsunamiWarning.wav");
            am.voLandslideWarning = LoadAudio("VO_LandslideWarning.wav");
            am.voCarryThanks = LoadAudio("VO_CarryThanks.wav");
            am.whistleClip = LoadAudio("SFX_Whistle.wav");
            am.healChimeClip = LoadAudio("SFX_HealChime.wav");
            am.breakerSwitchClip = LoadAudio("SFX_BreakerSwitch.wav");
            am.helicopterLoopClip = LoadAudio("SFX_HelicopterLoop.wav");
            am.glassShatterClip = LoadAudio("SFX_GlassShatter.wav");
            am.electricBuzzClip = LoadAudio("SFX_ElectricBuzz.wav");
            am.landslideRumbleClip = LoadAudio("SFX_LandslideRumble.wav");
            am.waveSurgeClip = LoadAudio("SFX_WaveSurge.wav");
            am.drinkWaterClip = LoadAudio("SFX_DrinkWater.wav");
            am.eatFoodClip = LoadAudio("SFX_EatFood.wav");
            am.bandageWrapClip = LoadAudio("SFX_BandageWrap.wav");
            am.heartbeatClip = LoadAudio("SFX_Heartbeat.wav");
            am.cryingDistressClip = LoadAudio("SFX_CryingDistress.wav");
            am.rainLoopClip = LoadAudio("SFX_RainLoop.wav");
            am.thunderClapClip = LoadAudio("SFX_Thunder.wav");
            am.extinguisherSprayClip = LoadAudio("SFX_Extinguisher.wav");
            am.crowbarPryClip = LoadAudio("SFX_CrowbarPry.wav");
            am.radioBeepClip = LoadAudio("SFX_RadioBeep.wav");
            return am;
        }

        private static AudioClip LoadAudio(string fileName)
        {
            return AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioRoot}/{fileName}");
        }

        // =========================================================================
        // 7. BUILD GAMEPLAY SCENE & MAIN MENU SCENE
        // =========================================================================

        private static void BuildGameplayScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            ConfigureEnvironmentLighting();

            GameObject env = BuildWorldBase(true);
            SafeZoneTrigger safeZone = env.GetComponentInChildren<SafeZoneTrigger>();

            BuildPlayerStartingHouse(env.transform, out CoverTable coverTable, out ExitDoor exitDoor,
                out Light interiorLight, out Light secondaryLight, out ParticleSystem ceilingDust,
                out List<EmergencySupplyItem> supplies);

            List<RescueNPC> npcs = BuildRescueNPCs(env.transform);
            List<ReliefSupplyCrate> crates = BuildReliefSupplyCrates(env.transform);
            List<HazardWarningPoint> hazards = BuildHazardInspectionPoints(env.transform);
            BuildCommunityCrowdNPCs(env.transform, coverTable, safeZone);
            BuildRubbleRescueSideObjectives(env.transform, safeZone);
            BuildPanickingNPCs(env.transform, safeZone);
            BuildPostQuakeFire("House_PorchGasFire", env.transform, new Vector3(11.5f, 0.14f, -12.5f), "Porch Gas Line Fire");
            BuildPostQuakeFire("House_StreetCarFire", env.transform, new Vector3(-24.0f, 0.14f, -14.5f), "Damaged Car Engine Fire");
            BuildJammedSupplyGate("House_JammedGate", env.transform, new Vector3(26.5f, 0.14f, -22.5f), 0f, "Barangay Emergency Supply Locker");
            BuildAmbientBirdFlock(env.transform, new Vector3(10f, 24f, -18f), 36f);
            ObjectiveBeacon skyBeacon = BuildObjectiveSkyBeacon();

            PlayerController player = BuildPlayer(new Vector3(0.4f, 0.15f, -3.0f));
            PlayerHealth playerHealth = player.GetComponent<PlayerHealth>();
            BuildMinimapRig(player.transform);

            GameObject managers = new GameObject("Game_Managers");
            managers.AddComponent<GameManager>();
            managers.AddComponent<ScoreManager>();
            managers.AddComponent<GameFeelPostProcessController>();
            managers.AddComponent<DynamicWeatherController>();

            EarthquakeSimulator quakeSim = managers.AddComponent<EarthquakeSimulator>();
            quakeSim.playerController = player;
            quakeSim.playerHealth = playerHealth;
            quakeSim.coverTable = coverTable;
            quakeSim.interiorLight = interiorLight;
            quakeSim.secondaryInteriorLight = secondaryLight;
            quakeSim.ceilingDustParticles = ceilingDust;

            MissionManager missionMgr = managers.AddComponent<MissionManager>();
            missionMgr.playerTransform = player.transform;
            missionMgr.coverTable = coverTable;
            missionMgr.exitDoor = exitDoor;
            missionMgr.safeZone = safeZone;
            missionMgr.skyBeacon = skyBeacon;
            missionMgr.supplyItems = supplies;
            missionMgr.rescueNPCs = npcs;
            missionMgr.reliefCrates = crates;
            missionMgr.hazardPoints = hazards;

            BuildAudioManager();
            GameObject introOverlay = BuildGameplayUICanvas();

            // Skippable Cinematic Town Flyover Intro Camera
            GameObject introCamObj = new GameObject("Intro_Flyover_Camera");
            Camera introCam = introCamObj.AddComponent<Camera>();
            introCam.fieldOfView = 58f;
            introCam.clearFlags = CameraClearFlags.Skybox;
            introCam.cullingMask = ~(1 << MinimapLayer);
            introCamObj.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;

            IntroFlyoverController introCtrl = managers.AddComponent<IntroFlyoverController>();
            introCtrl.flyoverCamera = introCam;
            introCtrl.playerCamera = player.GetComponentInChildren<Camera>();
            introCtrl.introBannerOverlay = introOverlay;

            CreateEventSystem();

            string scenePath = $"{ScenesRoot}/EarthquakeSurvival.unity";
            EditorSceneManager.SaveScene(scene, scenePath);
            Debug.Log($"[EarthquakeSurvival] Saved enhanced gameplay scene: {scenePath}");
        }

        private static void BuildMainMenuScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            ConfigureEnvironmentLighting();

            GameObject env = BuildWorldBase(false);
            BuildExteriorHouse("Hero_House_Preview", env.transform, Vector3.zero, 0f, mats["WallCream"]);

            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            Camera cam = camObj.AddComponent<Camera>();
            cam.fieldOfView = 55f;
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.cullingMask = ~(1 << MinimapLayer);
            UniversalAdditionalCameraData camData = camObj.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
            camObj.AddComponent<AudioListener>();
            camObj.AddComponent<MainMenuCameraOrbit>();

            BuildAudioManager();
            BuildMainMenuUICanvas();
            CreateEventSystem();

            string scenePath = $"{ScenesRoot}/MainMenu.unity";
            EditorSceneManager.SaveScene(scene, scenePath);
            Debug.Log($"[EarthquakeSurvival] Saved enhanced main menu scene: {scenePath}");
        }

        // =========================================================================
        // 8. MODERN UI CANVASES (MAIN MENU, HUD + MINIMAP + HOTBAR, QUIZ, SETTINGS)
        // =========================================================================

        private static Canvas CreateResponsiveCanvas(string name)
        {
            GameObject canvasObj = new GameObject(name);
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.pixelPerfect = true;
            canvas.sortingOrder = 10;

            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            canvasObj.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        private static SettingsMenuUI BuildSettingsSubPanel(Transform parent, GameObject returnPanel)
        {
            RectTransform setPanel = CreatePanel("SettingsPanel", parent,
                new Vector2(0.24f, 0.18f), new Vector2(0.76f, 0.82f), Vector2.zero, Vector2.zero,
                new Color(0.05f, 0.10f, 0.18f, 0.97f));
            CreatePanel("SettingsAccent", setPanel, new Vector2(0f, 0.98f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero,
                new Color(0.20f, 0.72f, 0.96f, 1f));
            CreateUIText("SettingsTitle", setPanel, "AUDIO & CONTROLS SETTINGS",
                new Vector2(0.05f, 0.82f), new Vector2(0.95f, 0.95f), 34, FontStyle.Bold, TextAnchor.MiddleCenter, Color.white);

            SettingsMenuUI sm = parent.gameObject.AddComponent<SettingsMenuUI>();
            sm.settingsPanel = setPanel.gameObject;
            sm.returnToPanel = returnPanel;

            sm.masterVolumeSlider = CreateLabeledSlider(setPanel, "MasterVolume", "MASTER VOLUME",
                0.66f, out sm.masterVolumeValueText);
            sm.bgmVolumeSlider = CreateLabeledSlider(setPanel, "BGMVolume", "BACKGROUND MUSIC",
                0.48f, out sm.bgmVolumeValueText);
            sm.sensitivitySlider = CreateLabeledSlider(setPanel, "MouseSens", "MOUSE SENSITIVITY",
                0.30f, out sm.sensitivityValueText);

            sm.backButton = CreateUIButton("Btn_SettingsBack", setPanel, "SAVE & BACK",
                new Vector2(0.28f, 0.06f), new Vector2(0.72f, 0.17f), new Color(0.14f, 0.62f, 0.36f), 24);

            setPanel.gameObject.SetActive(false);
            return sm;
        }

        private static Slider CreateLabeledSlider(Transform parent, string name, string label, float anchorY, out Text valueText)
        {
            CreateUIText($"{name}_Label", parent, label,
                new Vector2(0.08f, anchorY + 0.05f), new Vector2(0.72f, anchorY + 0.12f), 22, FontStyle.Bold, TextAnchor.MiddleLeft, new Color(0.86f, 0.92f, 0.98f));
            valueText = CreateUIText($"{name}_Val", parent, "100%",
                new Vector2(0.74f, anchorY + 0.05f), new Vector2(0.92f, anchorY + 0.12f), 22, FontStyle.Bold, TextAnchor.MiddleRight, new Color(1f, 0.84f, 0.28f));

            GameObject sObj = new GameObject($"Slider_{name}");
            sObj.transform.SetParent(parent, false);
            RectTransform rt = sObj.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.08f, anchorY - 0.01f);
            rt.anchorMax = new Vector2(0.92f, anchorY + 0.045f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            RectTransform bg = CreatePanel("Background", sObj.transform, new Vector2(0f, 0.28f), new Vector2(1f, 0.72f), Vector2.zero, Vector2.zero,
                new Color(0.16f, 0.24f, 0.34f, 1f));

            GameObject fillArea = new GameObject("Fill Area");
            fillArea.transform.SetParent(sObj.transform, false);
            RectTransform faRt = fillArea.AddComponent<RectTransform>();
            faRt.anchorMin = new Vector2(0f, 0.28f);
            faRt.anchorMax = new Vector2(1f, 0.72f);
            faRt.offsetMin = Vector2.zero;
            faRt.offsetMax = Vector2.zero;

            RectTransform fill = CreatePanel("Fill", fillArea.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero,
                new Color(0.18f, 0.76f, 0.46f, 1f));

            GameObject handleArea = new GameObject("Handle Slide Area");
            handleArea.transform.SetParent(sObj.transform, false);
            RectTransform haRt = handleArea.AddComponent<RectTransform>();
            haRt.anchorMin = Vector2.zero;
            haRt.anchorMax = Vector2.one;
            haRt.offsetMin = new Vector2(10f, 0f);
            haRt.offsetMax = new Vector2(-10f, 0f);

            RectTransform handle = CreatePanel("Handle", handleArea.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-14f, -18f), new Vector2(14f, 18f), Color.white);

            Slider slider = sObj.AddComponent<Slider>();
            slider.fillRect = fill;
            slider.handleRect = handle;
            slider.targetGraphic = handle.GetComponent<Image>();
            slider.direction = Slider.Direction.LeftToRight;
            return slider;
        }

        private static void BuildMainMenuUICanvas()
        {
            Canvas canvas = CreateResponsiveCanvas("MainMenu_Canvas");
            MainMenuUI menu = canvas.gameObject.AddComponent<MainMenuUI>();

            CreatePanel("Backdrop_Gradient", canvas.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero,
                new Color(0.04f, 0.08f, 0.14f, 0.52f));

            RectTransform mainCard = CreatePanel("MainButtonsPanel", canvas.transform,
                new Vector2(0.06f, 0.10f), new Vector2(0.46f, 0.90f), Vector2.zero, Vector2.zero,
                new Color(0.06f, 0.11f, 0.19f, 0.91f));
            menu.mainButtonsPanel = mainCard.gameObject;

            CreatePanel("AccentBar", mainCard, new Vector2(0f, 0.985f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero,
                new Color(0.96f, 0.62f, 0.12f, 1f));

            Texture2D badgeTex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{UIRoot}/Tex_DRRM_Badge.png");
            if (badgeTex != null)
            {
                GameObject badgeObj = new GameObject("DRRM_Badge");
                badgeObj.transform.SetParent(mainCard, false);
                RectTransform brt = badgeObj.AddComponent<RectTransform>();
                brt.anchorMin = new Vector2(0.41f, 0.80f);
                brt.anchorMax = new Vector2(0.59f, 0.95f);
                brt.offsetMin = Vector2.zero;
                brt.offsetMax = Vector2.zero;
                badgeObj.AddComponent<RawImage>().texture = badgeTex;
            }

            CreateUIText("TitleText", mainCard, "EARTHQUAKE\nSURVIVAL",
                new Vector2(0.06f, 0.56f), new Vector2(0.94f, 0.79f), 54, FontStyle.Bold, TextAnchor.MiddleCenter, Color.white);

            menu.startGameButton = CreateUIButton("Btn_StartGame", mainCard, "PLAY: HOUSE",
                new Vector2(0.10f, 0.468f), new Vector2(0.90f, 0.532f), new Color(0.12f, 0.66f, 0.36f), 24);
            menu.startGameButtonLabel = menu.startGameButton.GetComponentInChildren<Text>();
            menu.difficultyButton = CreateUIButton("Btn_Difficulty", mainCard, "DIFFICULTY: NORMAL (M 7.2 • 1.0x PTS)",
                new Vector2(0.10f, 0.402f), new Vector2(0.90f, 0.458f), new Color(0.80f, 0.52f, 0.12f), 17);
            menu.difficultyButtonLabel = menu.difficultyButton.GetComponentInChildren<Text>();
            menu.vrModeButton = CreateUIButton("Btn_VRMode", mainCard, "VR MODE: OFF",
                new Vector2(0.10f, 0.336f), new Vector2(0.49f, 0.392f), new Color(0.24f, 0.34f, 0.44f), 16);
            menu.vrModeButtonLabel = menu.vrModeButton.GetComponentInChildren<Text>();
            menu.weatherButton = CreateUIButton("Btn_Weather", mainCard, "WEATHER: SUNNY DAY",
                new Vector2(0.51f, 0.336f), new Vector2(0.90f, 0.392f), new Color(0.20f, 0.56f, 0.78f), 16);
            menu.weatherButtonLabel = menu.weatherButton.GetComponentInChildren<Text>();
            menu.wardrobeButton = CreateUIButton("Btn_Wardrobe", mainCard, "OUTFITS (1/6): CIVILIAN SURVIVOR",
                new Vector2(0.10f, 0.270f), new Vector2(0.90f, 0.326f), new Color(0.46f, 0.28f, 0.76f), 18);
            menu.wardrobeButtonLabel = menu.wardrobeButton.GetComponentInChildren<Text>();
            menu.instructionsButton = CreateUIButton("Btn_Instructions", mainCard, "INSTRUCTIONS",
                new Vector2(0.10f, 0.206f), new Vector2(0.90f, 0.260f), new Color(0.16f, 0.42f, 0.68f), 18);
            menu.settingsButton = CreateUIButton("Btn_Settings", mainCard, "SETTINGS",
                new Vector2(0.10f, 0.142f), new Vector2(0.90f, 0.196f), new Color(0.18f, 0.50f, 0.54f), 18);
            menu.aboutButton = CreateUIButton("Btn_About", mainCard, "ABOUT DRRM PROJECT",
                new Vector2(0.10f, 0.078f), new Vector2(0.90f, 0.132f), new Color(0.22f, 0.30f, 0.42f), 17);
            menu.exitGameButton = CreateUIButton("Btn_ExitGame", mainCard, "EXIT GAME",
                new Vector2(0.10f, 0.016f), new Vector2(0.90f, 0.068f), new Color(0.68f, 0.20f, 0.20f), 17);

            // Right Side Top: 6-LOCATION / LEVEL SELECTOR CARD!
            RectTransform locCard = CreatePanel("LocationSelectCard", canvas.transform,
                new Vector2(0.49f, 0.38f), new Vector2(0.96f, 0.90f), Vector2.zero, Vector2.zero,
                new Color(0.06f, 0.11f, 0.19f, 0.92f));
            menu.locationSelectPanel = locCard.gameObject;
            CreatePanel("LocAccent", locCard, new Vector2(0f, 0.98f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero,
                new Color(0.22f, 0.78f, 0.98f, 1f));
            CreateUIText("LocHeader", locCard, "SELECT DISASTER LOCATION / LEVEL (6 MAPS)",
                new Vector2(0.04f, 0.87f), new Vector2(0.96f, 0.965f), 22, FontStyle.Bold, TextAnchor.MiddleLeft, new Color(0.98f, 0.82f, 0.28f));

            string[] locLabels =
            {
                "1. HOUSE\nBarangay Home",
                "2. SCHOOL\nClassroom & Campus",
                "3. MALL\nGlass Atrium",
                "4. OFFICE\nTall Building",
                "5. ROAD / BRIDGE\nHighway Overpass",
                "6. SEASIDE\nTsunami Surge"
            };
            Color[] locColors =
            {
                new Color(0.18f, 0.72f, 0.42f),
                new Color(0.22f, 0.56f, 0.88f),
                new Color(0.84f, 0.48f, 0.16f),
                new Color(0.46f, 0.38f, 0.82f),
                new Color(0.76f, 0.60f, 0.16f),
                new Color(0.10f, 0.64f, 0.78f)
            };

            menu.locationButtons = new Button[6];
            menu.locationButtonBackgrounds = new Image[6];
            for (int i = 0; i < 6; i++)
            {
                int col = i % 3;
                int row = i / 3;
                float xMin = 0.04f + col * 0.312f;
                float xMax = xMin + 0.295f;
                float yMax = row == 0 ? 0.845f : 0.565f;
                float yMin = yMax - 0.255f;

                Button b = CreateUIButton($"Btn_Loc_{i + 1}", locCard, locLabels[i],
                    new Vector2(xMin, yMin), new Vector2(xMax, yMax), locColors[i], 18);
                menu.locationButtons[i] = b;
                menu.locationButtonBackgrounds[i] = b.GetComponent<Image>();
            }

            RectTransform descBox = CreatePanel("SelectedLocDescBox", locCard,
                new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.285f), Vector2.zero, Vector2.zero,
                new Color(0.04f, 0.08f, 0.14f, 0.94f));
            menu.selectedLocationTitleText = CreateUIText("SelectedLocTitle", descBox, "LEVEL 1: HOUSE & BARANGAY",
                new Vector2(0.03f, 0.62f), new Vector2(0.97f, 0.94f), 18, FontStyle.Bold, TextAnchor.MiddleLeft, new Color(0.45f, 0.96f, 0.65f));
            menu.selectedLocationDescText = CreateUIText("SelectedLocDesc", descBox, "Select a location above, then press PLAY!",
                new Vector2(0.03f, 0.06f), new Vector2(0.97f, 0.62f), 15, FontStyle.Normal, TextAnchor.UpperLeft, new Color(0.92f, 0.96f, 1f));

            // Right Side Bottom: Persistent High Score Leaderboard Card
            RectTransform lbCard = CreatePanel("LeaderboardCard", canvas.transform,
                new Vector2(0.49f, 0.10f), new Vector2(0.96f, 0.355f), Vector2.zero, Vector2.zero,
                new Color(0.06f, 0.11f, 0.19f, 0.88f));
            CreatePanel("LBAccent", lbCard, new Vector2(0f, 0.97f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero, new Color(0.20f, 0.86f, 0.52f, 1f));
            CreateUIText("LBTitle", lbCard, "TOP DRRM SURVIVOR LEADERBOARD",
                new Vector2(0.04f, 0.76f), new Vector2(0.96f, 0.95f), 19, FontStyle.Bold, TextAnchor.MiddleLeft, new Color(0.35f, 0.96f, 0.62f));
            menu.leaderboardBodyText = CreateUIText("LBBody", lbCard, "No runs recorded yet.",
                new Vector2(0.04f, 0.06f), new Vector2(0.96f, 0.75f), 15, FontStyle.Normal, TextAnchor.UpperLeft, new Color(0.92f, 0.96f, 1f));

            // Instructions Modal
            RectTransform instPanel = CreatePanel("InstructionsPanel", canvas.transform,
                new Vector2(0.14f, 0.08f), new Vector2(0.86f, 0.92f), Vector2.zero, Vector2.zero,
                new Color(0.05f, 0.10f, 0.17f, 0.97f));
            menu.instructionsPanel = instPanel.gameObject;
            CreateUIText("InstTitle", instPanel, "HOW TO PLAY — EARTHQUAKE SURVIVAL",
                new Vector2(0.05f, 0.86f), new Vector2(0.95f, 0.95f), 36, FontStyle.Bold, TextAnchor.MiddleCenter, new Color(0.98f, 0.78f, 0.28f));
            CreateUIText("InstBody", instPanel,
                "CONTROLS:\n" +
                "  [W A S D] — Move  |  [Left Shift] — Sprint  |  [Mouse] — Look  |  [Spacebar] — Jump\n" +
                "  [E] — Interact / Pick Up / Take Cover Under Table / Guide Neighbors\n" +
                "  [C] — Perform DROP, COVER, AND HOLD ON anywhere (Indoors or Outdoor Aftershock!)\n" +
                "  [F] — Toggle Emergency Flashlight  |  [ESC] — Pause & Settings\n\n" +
                "4 EDUCATIONAL MISSIONS + FINAL DRRM SAFETY CHECK:\n" +
                "  1. PREPAREDNESS: Collect all 4 emergency items (First-Aid Kit, Flashlight [F], Bottled Water, Emergency Go-Bag).\n" +
                "  2. EARTHQUAKE ALERT: Watch your family drop into cover as books fall and power goes out! Run under the sturdy table and press [E] (or [C]) to DROP, COVER, AND HOLD ON. Press [F] to light the dark!\n" +
                "  3. SAFE EVACUATION: Exit via the Emergency Exit Door (NEVER use the elevator!), press [C] to Drop, Cover & Hold On during the outdoor Aftershock, and follow green arrows & Sky Beacon to the Evacuation Center.\n" +
                "  4. COMMUNITY RESCUE & SAFETY CHECK: Help all 6 community residents reach the Safe Zone and answer the DRRM Officer's Safety Check!",
                new Vector2(0.06f, 0.15f), new Vector2(0.94f, 0.85f), 21, FontStyle.Normal, TextAnchor.UpperLeft, Color.white);
            menu.closeInstructionsButton = CreateUIButton("Btn_CloseInstructions", instPanel, "BACK TO MAIN MENU",
                new Vector2(0.32f, 0.04f), new Vector2(0.68f, 0.13f), new Color(0.16f, 0.56f, 0.36f), 24);
            instPanel.gameObject.SetActive(false);

            // About Modal
            RectTransform aboutPanel = CreatePanel("AboutPanel", canvas.transform,
                new Vector2(0.18f, 0.16f), new Vector2(0.82f, 0.84f), Vector2.zero, Vector2.zero,
                new Color(0.05f, 0.10f, 0.17f, 0.97f));
            menu.aboutPanel = aboutPanel.gameObject;
            CreateUIText("AboutTitle", aboutPanel, "ABOUT EARTHQUAKE SURVIVAL (DRRM)",
                new Vector2(0.05f, 0.82f), new Vector2(0.95f, 0.94f), 34, FontStyle.Bold, TextAnchor.MiddleCenter, new Color(0.98f, 0.78f, 0.28f));
            CreateUIText("AboutBody", aboutPanel,
                "EARTHQUAKE SURVIVAL is an interactive 3D educational simulation developed with Unity Engine (URP) and C# for the IT316 3D Game Development Final Project.\n\n" +
                "FEATURES:\n" +
                "  • Realistic physics earthquake simulation with falling indoor props, power outage blackout, dust & spark particles, and aftershock response\n" +
                "  • Usable Emergency Flashlight [F], live Top-Down Minimap, 3D Sky Beacon & Inventory Hotbar\n" +
                "  • Community evacuation & NPC rescue with DRRM emergency vehicles\n" +
                "  • Interactive DRRM Safety Knowledge Check and personalized performance grading.",
                new Vector2(0.07f, 0.20f), new Vector2(0.93f, 0.80f), 22, FontStyle.Normal, TextAnchor.UpperLeft, Color.white);
            menu.closeAboutButton = CreateUIButton("Btn_CloseAbout", aboutPanel, "BACK TO MAIN MENU",
                new Vector2(0.30f, 0.05f), new Vector2(0.70f, 0.15f), new Color(0.16f, 0.56f, 0.36f), 24);
            aboutPanel.gameObject.SetActive(false);

            // Settings Modal
            menu.settingsMenu = BuildSettingsSubPanel(canvas.transform, mainCard.gameObject);

            // Unlockable Characters & Outfits Wardrobe Modal
            OutfitWardrobeUI wardrobe = canvas.gameObject.AddComponent<OutfitWardrobeUI>();
            menu.wardrobeUI = wardrobe;

            RectTransform wPanel = CreatePanel("WardrobePanel", canvas.transform,
                new Vector2(0.08f, 0.06f), new Vector2(0.92f, 0.94f), Vector2.zero, Vector2.zero,
                new Color(0.05f, 0.09f, 0.16f, 0.98f));
            wardrobe.wardrobePanel = wPanel.gameObject;
            CreatePanel("WardrobeAccent", wPanel, new Vector2(0f, 0.985f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero,
                new Color(0.68f, 0.42f, 0.98f, 1f));

            CreateUIText("WardrobeTitle", wPanel, "DRRM PROGRESSION — UNLOCKABLE CHARACTERS & OUTFITS",
                new Vector2(0.04f, 0.89f), new Vector2(0.96f, 0.97f), 30, FontStyle.Bold, TextAnchor.MiddleCenter, new Color(0.98f, 0.82f, 0.30f));
            wardrobe.careerStatsText = CreateUIText("CareerStats", wPanel, "CAREER PTS: 0 | LOCATIONS CLEARED: 0/6 | OUTFITS: 1/6",
                new Vector2(0.04f, 0.82f), new Vector2(0.96f, 0.89f), 19, FontStyle.Bold, TextAnchor.MiddleCenter, new Color(0.45f, 0.96f, 0.72f));

            wardrobe.outfitCardButtons = new Button[6];
            wardrobe.outfitCardBackgrounds = new Image[6];
            wardrobe.outfitCardLabels = new Text[6];
            for (int i = 0; i < 6; i++)
            {
                int col = i % 3;
                int row = i / 3;
                float xMin = 0.04f + col * 0.312f;
                float xMax = xMin + 0.295f;
                float yMax = row == 0 ? 0.80f : 0.56f;
                float yMin = yMax - 0.215f;

                Button cardBtn = CreateUIButton($"OutfitCard_{i}", wPanel, $"Character {i + 1}",
                    new Vector2(xMin, yMin), new Vector2(xMax, yMax), new Color(0.16f, 0.22f, 0.32f, 0.96f), 17);
                wardrobe.outfitCardButtons[i] = cardBtn;
                wardrobe.outfitCardBackgrounds[i] = cardBtn.GetComponent<Image>();
                wardrobe.outfitCardLabels[i] = cardBtn.GetComponentInChildren<Text>();
            }

            RectTransform wInfoBox = CreatePanel("SelectedOutfitBox", wPanel,
                new Vector2(0.04f, 0.145f), new Vector2(0.96f, 0.325f), Vector2.zero, Vector2.zero,
                new Color(0.04f, 0.07f, 0.12f, 0.96f));
            wardrobe.selectedOutfitTitleText = CreateUIText("SelOutfitTitle", wInfoBox, "CIVILIAN SURVIVOR",
                new Vector2(0.03f, 0.64f), new Vector2(0.97f, 0.94f), 20, FontStyle.Bold, TextAnchor.MiddleLeft, Color.white);
            wardrobe.selectedOutfitPerkText = CreateUIText("SelOutfitPerk", wInfoBox, "PERK: Balanced DRRM stats",
                new Vector2(0.03f, 0.34f), new Vector2(0.97f, 0.64f), 18, FontStyle.Bold, TextAnchor.MiddleLeft, new Color(0.45f, 0.92f, 1f));
            wardrobe.selectedOutfitStatusText = CreateUIText("SelOutfitStatus", wInfoBox, "STATUS: EQUIPPED",
                new Vector2(0.03f, 0.06f), new Vector2(0.97f, 0.34f), 17, FontStyle.Bold, TextAnchor.MiddleLeft, new Color(0.42f, 0.98f, 0.62f));

            wardrobe.equipButton = CreateUIButton("Btn_EquipOutfit", wPanel, "EQUIP CHARACTER",
                new Vector2(0.18f, 0.035f), new Vector2(0.48f, 0.12f), new Color(0.14f, 0.64f, 0.36f), 21);
            wardrobe.equipButtonLabel = wardrobe.equipButton.GetComponentInChildren<Text>();
            wardrobe.closeButton = CreateUIButton("Btn_CloseWardrobe", wPanel, "BACK TO MAIN MENU",
                new Vector2(0.52f, 0.035f), new Vector2(0.82f, 0.12f), new Color(0.22f, 0.40f, 0.62f), 21);
            wPanel.gameObject.SetActive(false);
        }

        private static GameObject BuildGameplayUICanvas()
        {
            Canvas canvas = CreateResponsiveCanvas("Gameplay_UI_Canvas");
            HUDManager hud = canvas.gameObject.AddComponent<HUDManager>();
            PauseMenuUI pauseUI = canvas.gameObject.AddComponent<PauseMenuUI>();
            DRRMQuizUI quizUI = canvas.gameObject.AddComponent<DRRMQuizUI>();
            EndScreenUI endUI = canvas.gameObject.AddComponent<EndScreenUI>();
            SeismographUI seismo = canvas.gameObject.AddComponent<SeismographUI>();

            // 1. Red Damage / Earthquake Overlay
            RectTransform overlayRt = CreatePanel("ScreenWarningOverlay", canvas.transform,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.88f, 0.12f, 0.10f, 0f));
            overlayRt.GetComponent<Image>().raycastTarget = false;
            hud.screenWarningOverlay = overlayRt.GetComponent<Image>();

            // 1B. VR Headset Visor Peripheral Frame & Stereoscopic SBS Divider (Toggled with [B]!)
            GameObject vrOverlayObj = new GameObject("VR_Visor_Overlay");
            vrOverlayObj.transform.SetParent(canvas.transform, false);
            RectTransform vrRt = vrOverlayObj.AddComponent<RectTransform>();
            vrRt.anchorMin = Vector2.zero; vrRt.anchorMax = Vector2.one;
            vrRt.offsetMin = Vector2.zero; vrRt.offsetMax = Vector2.zero;
            Color visorDark = new Color(0.02f, 0.03f, 0.05f, 0.82f);
            CreatePanel("VisorTop", vrRt, new Vector2(0f, 0.945f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero, visorDark).GetComponent<Image>().raycastTarget = false;
            CreatePanel("VisorBot", vrRt, new Vector2(0f, 0f), new Vector2(1f, 0.055f), Vector2.zero, Vector2.zero, visorDark).GetComponent<Image>().raycastTarget = false;
            CreatePanel("VisorLeft", vrRt, new Vector2(0f, 0.055f), new Vector2(0.032f, 0.945f), Vector2.zero, Vector2.zero, visorDark).GetComponent<Image>().raycastTarget = false;
            CreatePanel("VisorRight", vrRt, new Vector2(0.968f, 0.055f), new Vector2(1f, 0.945f), Vector2.zero, Vector2.zero, visorDark).GetComponent<Image>().raycastTarget = false;
            CreatePanel("VisorGlowLine", vrRt, new Vector2(0.32f, 0.942f), new Vector2(0.68f, 0.946f), Vector2.zero, Vector2.zero, new Color(0.20f, 0.86f, 1f, 0.72f)).GetComponent<Image>().raycastTarget = false;
            RectTransform sbsDiv = CreatePanel("VR_Stereo_Divider", vrRt, new Vector2(0.498f, 0f), new Vector2(0.502f, 1f), Vector2.zero, Vector2.zero, Color.black);
            sbsDiv.GetComponent<Image>().raycastTarget = false;
            hud.vrVisorOverlay = vrOverlayObj;
            hud.vrStereoDivider = sbsDiv.gameObject;
            vrOverlayObj.SetActive(false);

            // Top-Center Clean High-Contrast Pill Badges for [B] VR Mode & [T] Weather (generous height & width for crisp text!)
            RectTransform vrBadgeBg = CreatePanel("VRModeBadgeBg", canvas.transform,
                new Vector2(0.372f, 0.948f), new Vector2(0.594f, 0.990f), Vector2.zero, Vector2.zero,
                new Color(0.04f, 0.08f, 0.15f, 0.95f));
            hud.vrModeStatusText = CreateUIText("VRModeBadge", vrBadgeBg, "[B] VR MODE: OFF",
                new Vector2(0.03f, 0.06f), new Vector2(0.97f, 0.94f), 17, FontStyle.Bold, TextAnchor.MiddleCenter, new Color(0.88f, 0.96f, 1f));

            RectTransform wxBadgeBg = CreatePanel("WeatherBadgeBg", canvas.transform,
                new Vector2(0.600f, 0.948f), new Vector2(0.822f, 0.990f), Vector2.zero, Vector2.zero,
                new Color(0.04f, 0.08f, 0.15f, 0.95f));
            hud.weatherBadgeText = CreateUIText("WeatherBadge", wxBadgeBg, "[T] DAY",
                new Vector2(0.03f, 0.06f), new Vector2(0.97f, 0.94f), 17, FontStyle.Bold, TextAnchor.MiddleCenter, new Color(1f, 0.90f, 0.42f));

            // Golden Achievement Unlocked Toast (Top-Center Below Tactical HUD!)
            RectTransform achPanel = CreatePanel("AchievementToastPanel", canvas.transform,
                new Vector2(0.30f, 0.56f), new Vector2(0.70f, 0.655f), Vector2.zero, Vector2.zero,
                new Color(0.16f, 0.12f, 0.03f, 0.97f));
            CreatePanel("AchGoldAccent", achPanel, new Vector2(0f, 0.92f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero, new Color(1f, 0.82f, 0.16f, 1f));
            hud.achievementToastPanel = achPanel.gameObject;
            hud.achievementToastTitleText = CreateUIText("AchTitle", achPanel, "★ ACHIEVEMENT UNLOCKED ★",
                new Vector2(0.03f, 0.48f), new Vector2(0.97f, 0.90f), 22, FontStyle.Bold, TextAnchor.MiddleCenter, new Color(1f, 0.88f, 0.24f));
            hud.achievementToastDescText = CreateUIText("AchDesc", achPanel, "DRRM Badge Earned!",
                new Vector2(0.03f, 0.08f), new Vector2(0.97f, 0.48f), 17, FontStyle.Bold, TextAnchor.MiddleCenter, Color.white);
            achPanel.gameObject.SetActive(false);

            // 2. Center Reticle
            RectTransform dot = CreatePanel("Crosshair", canvas.transform,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-4f, -4f), new Vector2(4f, 4f),
                new Color(1f, 1f, 1f, 0.88f));
            dot.GetComponent<Image>().raycastTarget = false;

            // 3. Top-Left Mission Objective & Progress Card (Solid Dark Navy Backing + Bold High-Contrast Typography!)
            RectTransform missionCard = CreatePanel("MissionPanel", canvas.transform,
                new Vector2(0.012f, 0.724f), new Vector2(0.364f, 0.990f), Vector2.zero, Vector2.zero,
                new Color(0.04f, 0.08f, 0.15f, 0.95f));
            CreatePanel("MissionAccent", missionCard, new Vector2(0f, 0.968f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero,
                new Color(0.98f, 0.66f, 0.14f, 1f));

            hud.locationBadgeText = CreateUIText("LocationBadge", missionCard, "LEVEL 1: HOUSE & BARANGAY",
                new Vector2(0.03f, 0.835f), new Vector2(0.97f, 0.960f), 17, FontStyle.Bold, TextAnchor.MiddleLeft, new Color(0.45f, 0.95f, 1f));
            hud.missionTitleText = CreateUIText("MissionTitle", missionCard, "MISSION 1: EARTHQUAKE PREPAREDNESS",
                new Vector2(0.03f, 0.675f), new Vector2(0.97f, 0.835f), 23, FontStyle.Bold, TextAnchor.MiddleLeft, new Color(1f, 0.84f, 0.28f));
            hud.missionDescriptionText = CreateUIText("MissionDesc", missionCard, "Explore your location and gather emergency supplies.",
                new Vector2(0.03f, 0.28f), new Vector2(0.97f, 0.675f), 18, FontStyle.Bold, TextAnchor.UpperLeft, Color.white);
            hud.missionProgressText = CreateUIText("MissionProgressText", missionCard, "Supplies: 0/4 | Mission 1 of 6",
                new Vector2(0.03f, 0.135f), new Vector2(0.97f, 0.285f), 17, FontStyle.Bold, TextAnchor.MiddleLeft, new Color(0.55f, 0.96f, 0.72f));

            RectTransform progBg = CreatePanel("ProgressBarBg", missionCard,
                new Vector2(0.03f, 0.045f), new Vector2(0.97f, 0.125f), Vector2.zero, Vector2.zero,
                new Color(0.16f, 0.22f, 0.30f, 1f));
            hud.missionProgressFill = CreateFilledBar("ProgressBarFill", progBg, new Color(0.18f, 0.86f, 0.46f));

            // 3B. Live Richter Scale Seismograph Card (visible below Mission Panel during Earthquake / Aftershock!)
            RectTransform seismoPanel = CreatePanel("SeismographPanel", canvas.transform,
                new Vector2(0.012f, 0.590f), new Vector2(0.260f, 0.716f), Vector2.zero, Vector2.zero,
                new Color(0.05f, 0.07f, 0.13f, 0.96f));
            CreatePanel("SeismoAccent", seismoPanel, new Vector2(0f, 0.95f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero, new Color(0.96f, 0.26f, 0.22f, 1f));
            seismo.panelRoot = seismoPanel.gameObject;
            seismo.statusLabelText = CreateUIText("SeismoLabel", seismoPanel, "SEISMOGRAPH — LIVE",
                new Vector2(0.04f, 0.70f), new Vector2(0.70f, 0.94f), 14, FontStyle.Bold, TextAnchor.MiddleLeft, new Color(0.98f, 0.80f, 0.30f));
            seismo.magnitudeText = CreateUIText("SeismoMag", seismoPanel, "M 7.2",
                new Vector2(0.68f, 0.66f), new Vector2(0.96f, 0.96f), 26, FontStyle.Bold, TextAnchor.MiddleRight, new Color(1f, 0.32f, 0.26f));

            seismo.waveBars = new RectTransform[16];
            seismo.waveBarImages = new Image[16];
            for (int i = 0; i < 16; i++)
            {
                float bx = 0.04f + i * 0.058f;
                GameObject barObj = new GameObject($"WaveBar_{i}");
                barObj.transform.SetParent(seismoPanel, false);
                RectTransform brt = barObj.AddComponent<RectTransform>();
                brt.anchorMin = new Vector2(bx, 0.10f);
                brt.anchorMax = new Vector2(bx, 0.10f);
                brt.pivot = new Vector2(0.5f, 0f);
                brt.anchoredPosition = Vector2.zero;
                brt.sizeDelta = new Vector2(14f, 8f);
                Image bImg = barObj.AddComponent<Image>();
                bImg.color = new Color(0.25f, 0.92f, 0.52f);
                seismo.waveBars[i] = brt;
                seismo.waveBarImages[i] = bImg;
            }
            seismoPanel.gameObject.SetActive(false);

            // 4. Top-Center Waypoint Compass Pill & Side Ops (generous width 0.372..0.822 & height for crystal-clear reading!)
            RectTransform waypointBar = CreatePanel("WaypointPanel", canvas.transform,
                new Vector2(0.372f, 0.896f), new Vector2(0.822f, 0.944f), Vector2.zero, Vector2.zero,
                new Color(0.04f, 0.09f, 0.16f, 0.95f));
            hud.waypointText = CreateUIText("WaypointText", waypointBar, "[AHEAD] EMERGENCY SUPPLIES",
                new Vector2(0.02f, 0.06f), new Vector2(0.98f, 0.94f), 21, FontStyle.Bold, TextAnchor.MiddleCenter, new Color(0.45f, 0.98f, 0.75f));

            // Side Objectives Mini-Bar right below Waypoint Compass!
            RectTransform sideBar = CreatePanel("SideObjectivesPanel", canvas.transform,
                new Vector2(0.372f, 0.850f), new Vector2(0.822f, 0.892f), Vector2.zero, Vector2.zero,
                new Color(0.09f, 0.05f, 0.17f, 0.95f));
            hud.sideObjectivesText = CreateUIText("SideObjectivesText", sideBar, "SIDE OPS:  Rubble Rescues 0/3  |  Panickers Calmed 0/3",
                new Vector2(0.02f, 0.06f), new Vector2(0.98f, 0.94f), 17, FontStyle.Bold, TextAnchor.MiddleCenter, new Color(1f, 0.76f, 0.98f));

            // Carry-to-Safety Active Banner (cleanly below Tactical Compass & PEIS strip!)
            RectTransform carryBar = CreatePanel("CarryBannerPanel", canvas.transform,
                new Vector2(0.28f, 0.655f), new Vector2(0.72f, 0.712f), Vector2.zero, Vector2.zero,
                new Color(0.08f, 0.44f, 0.62f, 0.96f));
            hud.carryBannerPanel = carryBar.gameObject;
            hud.carryBannerText = CreateUIText("CarryBannerText", carryBar, "CARRYING RESIDENT TO SAFE ZONE! ([G] Set Down)",
                new Vector2(0.03f, 0.05f), new Vector2(0.97f, 0.95f), 19, FontStyle.Bold, TextAnchor.MiddleCenter, Color.white);
            carryBar.gameObject.SetActive(false);

            RectTransform quakeBanner = CreatePanel("EarthquakeWarningBanner", canvas.transform,
                new Vector2(0.24f, 0.635f), new Vector2(0.76f, 0.715f), Vector2.zero, Vector2.zero,
                new Color(0.84f, 0.10f, 0.10f, 0.97f));
            hud.earthquakeWarningBanner = quakeBanner.gameObject;
            hud.earthquakeWarningText = CreateUIText("QuakeBannerText", quakeBanner,
                "!! EARTHQUAKE ALERT — DROP, COVER, AND HOLD ON !!",
                new Vector2(0.02f, 0.05f), new Vector2(0.98f, 0.95f), 26, FontStyle.Bold, TextAnchor.MiddleCenter, Color.white);
            quakeBanner.gameObject.SetActive(false);

            RectTransform mBanner = CreatePanel("MissionTransitionBanner", canvas.transform,
                new Vector2(0.25f, 0.595f), new Vector2(0.75f, 0.715f), Vector2.zero, Vector2.zero,
                new Color(0.05f, 0.14f, 0.22f, 0.96f));
            CreatePanel("MBannerTop", mBanner, new Vector2(0f, 0.94f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero, new Color(0.20f, 0.88f, 0.50f, 1f));
            hud.missionBannerPanel = mBanner.gameObject;
            hud.missionBannerGroup = mBanner.gameObject.AddComponent<CanvasGroup>();
            hud.missionBannerTitleText = CreateUIText("MBannerTitle", mBanner, "MISSION 1",
                new Vector2(0.04f, 0.46f), new Vector2(0.96f, 0.90f), 30, FontStyle.Bold, TextAnchor.MiddleCenter, new Color(1f, 0.86f, 0.30f));
            hud.missionBannerSubText = CreateUIText("MBannerSub", mBanner, "Objective details",
                new Vector2(0.04f, 0.08f), new Vector2(0.96f, 0.46f), 20, FontStyle.Normal, TextAnchor.MiddleCenter, Color.white);
            mBanner.gameObject.SetActive(false);

            // 5. Top-Right LIVE MINIMAP + Timer & Score Card right below!
            RectTransform mapFrame = CreatePanel("MinimapFrame", canvas.transform,
                new Vector2(0.835f, 0.725f), new Vector2(0.985f, 0.975f), Vector2.zero, Vector2.zero,
                new Color(0.05f, 0.10f, 0.17f, 0.92f));
            CreatePanel("MapAccent", mapFrame, new Vector2(0f, 0.97f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero, new Color(0.18f, 0.82f, 0.48f, 1f));

            GameObject mapImgObj = new GameObject("MinimapRawImage");
            mapImgObj.transform.SetParent(mapFrame, false);
            RectTransform mRt = mapImgObj.AddComponent<RectTransform>();
            mRt.anchorMin = new Vector2(0.04f, 0.12f);
            mRt.anchorMax = new Vector2(0.96f, 0.94f);
            mRt.offsetMin = Vector2.zero;
            mRt.offsetMax = Vector2.zero;
            RawImage mapRaw = mapImgObj.AddComponent<RawImage>();
            mapRaw.texture = minimapRT;

            CreateUIText("MapNorth", mapFrame, "N",
                new Vector2(0.42f, 0.83f), new Vector2(0.58f, 0.96f), 18, FontStyle.Bold, TextAnchor.MiddleCenter, new Color(1f, 0.84f, 0.25f));
            CreateUIText("MapLegend", mapFrame, "[M] Zoom  |  GOLD: NPCs  |  CYAN: Relief",
                new Vector2(0.03f, 0.01f), new Vector2(0.97f, 0.12f), 11, FontStyle.Bold, TextAnchor.MiddleCenter, new Color(0.82f, 0.92f, 0.98f));

            RectTransform statsCard = CreatePanel("TimerScorePanel", canvas.transform,
                new Vector2(0.835f, 0.595f), new Vector2(0.985f, 0.715f), Vector2.zero, Vector2.zero,
                new Color(0.05f, 0.10f, 0.17f, 0.88f));
            hud.timerText = CreateUIText("TimerText", statsCard, "TIME  00:00",
                new Vector2(0.06f, 0.58f), new Vector2(0.94f, 0.94f), 21, FontStyle.Bold, TextAnchor.MiddleRight, Color.white);
            hud.scoreText = CreateUIText("ScoreText", statsCard, "SCORE  0",
                new Vector2(0.06f, 0.24f), new Vector2(0.94f, 0.58f), 21, FontStyle.Bold, TextAnchor.MiddleRight, new Color(1f, 0.84f, 0.26f));
            hud.scoreDeltaText = CreateUIText("ScoreDeltaText", statsCard, "",
                new Vector2(0.04f, 0.01f), new Vector2(0.96f, 0.26f), 14, FontStyle.Bold, TextAnchor.MiddleRight, new Color(0.35f, 0.96f, 0.55f));

            // 6. Bottom-Left Player Safety Health, Water, Food, Stamina, Wounds/Bleeding, Flashlight & Tools
            RectTransform statusCard = CreatePanel("PlayerStatusPanel", canvas.transform,
                new Vector2(0.015f, 0.025f), new Vector2(0.270f, 0.340f), Vector2.zero, Vector2.zero,
                new Color(0.05f, 0.10f, 0.17f, 0.90f));

            hud.healthText = CreateUIText("HealthText", statusCard, "SAFETY 100%",
                new Vector2(0.04f, 0.86f), new Vector2(0.64f, 0.98f), 16, FontStyle.Bold, TextAnchor.MiddleLeft, Color.white);
            hud.cameraModeText = CreateUIText("CamModeText", statusCard, "[V] 1ST PERSON",
                new Vector2(0.62f, 0.86f), new Vector2(0.96f, 0.98f), 12, FontStyle.Bold, TextAnchor.MiddleRight, new Color(0.52f, 0.92f, 1f));

            RectTransform hpBg = CreatePanel("HealthBarBg", statusCard,
                new Vector2(0.04f, 0.77f), new Vector2(0.96f, 0.85f), Vector2.zero, Vector2.zero,
                new Color(0.16f, 0.20f, 0.26f, 1f));
            hud.healthBarFill = CreateFilledBar("HealthBarFill", hpBg, new Color(0.18f, 0.82f, 0.45f));

            // Water / Hydration Bar + Food / Energy Bar side-by-side!
            hud.waterText = CreateUIText("WaterText", statusCard, "WATER 100%",
                new Vector2(0.04f, 0.66f), new Vector2(0.49f, 0.75f), 13, FontStyle.Bold, TextAnchor.MiddleLeft, new Color(0.45f, 0.88f, 1f));
            RectTransform waterBg = CreatePanel("WaterBarBg", statusCard,
                new Vector2(0.04f, 0.59f), new Vector2(0.49f, 0.65f), Vector2.zero, Vector2.zero,
                new Color(0.12f, 0.20f, 0.28f, 1f));
            hud.waterBarFill = CreateFilledBar("WaterBarFill", waterBg, new Color(0.18f, 0.72f, 0.98f));

            hud.foodText = CreateUIText("FoodText", statusCard, "FOOD 100%",
                new Vector2(0.51f, 0.66f), new Vector2(0.96f, 0.75f), 13, FontStyle.Bold, TextAnchor.MiddleLeft, new Color(1f, 0.84f, 0.36f));
            RectTransform foodBg = CreatePanel("FoodBarBg", statusCard,
                new Vector2(0.51f, 0.59f), new Vector2(0.96f, 0.65f), Vector2.zero, Vector2.zero,
                new Color(0.24f, 0.18f, 0.10f, 1f));
            hud.foodBarFill = CreateFilledBar("FoodBarFill", foodBg, new Color(0.96f, 0.68f, 0.18f));

            // Stamina Bar
            RectTransform stamBg = CreatePanel("StaminaBarBg", statusCard,
                new Vector2(0.04f, 0.51f), new Vector2(0.96f, 0.56f), Vector2.zero, Vector2.zero,
                new Color(0.14f, 0.18f, 0.24f, 1f));
            hud.staminaBarFill = CreateFilledBar("StaminaBarFill", stamBg, new Color(0.32f, 0.80f, 0.96f));

            // Bleeding / Wound Alert Pill (pops above status panel when bleeding!)
            RectTransform bleedBadge = CreatePanel("BleedingAlertBadge", canvas.transform,
                new Vector2(0.015f, 0.348f), new Vector2(0.270f, 0.392f), Vector2.zero, Vector2.zero,
                new Color(0.86f, 0.12f, 0.12f, 0.96f));
            CreateUIText("BleedTxt", bleedBadge, "!! WOUNDED / BLEEDING — PRESS [H] TO BANDAGE !!",
                new Vector2(0.03f, 0.04f), new Vector2(0.97f, 0.96f), 13, FontStyle.Bold, TextAnchor.MiddleCenter, Color.white);
            hud.bleedingAlertBadge = bleedBadge.gameObject;
            bleedBadge.gameObject.SetActive(false);

            RectTransform badgeBg = CreatePanel("StatusBadge", statusCard,
                new Vector2(0.04f, 0.34f), new Vector2(0.96f, 0.48f), Vector2.zero, Vector2.zero,
                new Color(0.10f, 0.56f, 0.34f, 0.92f));
            hud.statusBadgeBackground = badgeBg.GetComponent<Image>();
            hud.statusBadgeText = CreateUIText("StatusBadgeText", badgeBg, "STATUS: SAFE & ALERT",
                new Vector2(0.03f, 0.05f), new Vector2(0.97f, 0.95f), 13, FontStyle.Bold, TextAnchor.MiddleCenter, Color.white);

            RectTransform flashBg = CreatePanel("FlashlightBadge", statusCard,
                new Vector2(0.04f, 0.18f), new Vector2(0.96f, 0.31f), Vector2.zero, Vector2.zero,
                new Color(0.18f, 0.22f, 0.28f, 0.88f));
            hud.flashlightStatusBg = flashBg.GetComponent<Image>();
            hud.flashlightStatusText = CreateUIText("FlashlightText", flashBg, "[F] FLASHLIGHT: NOT FOUND",
                new Vector2(0.03f, 0.05f), new Vector2(0.97f, 0.95f), 12, FontStyle.Bold, TextAnchor.MiddleCenter, Color.white);

            RectTransform toolsBg = CreatePanel("ToolsBadge", statusCard,
                new Vector2(0.04f, 0.03f), new Vector2(0.96f, 0.16f), Vector2.zero, Vector2.zero,
                new Color(0.10f, 0.18f, 0.28f, 0.92f));
            hud.toolsStatusText = CreateUIText("ToolsText", toolsBg, "[H]Bandage:-- | [1]Water:-- | [2]Food:--",
                new Vector2(0.02f, 0.04f), new Vector2(0.98f, 0.96f), 11, FontStyle.Bold, TextAnchor.MiddleCenter, new Color(0.88f, 0.95f, 1f));

            // 7. Bottom-Center EMERGENCY INVENTORY HOTBAR (4 Supply Slots) + Vitals Strip + Safety Tip Toast cleanly stacked!
            RectTransform invBar = CreatePanel("InventoryHotbar", canvas.transform,
                new Vector2(0.285f, 0.018f), new Vector2(0.765f, 0.088f), Vector2.zero, Vector2.zero,
                new Color(0.05f, 0.10f, 0.17f, 0.88f));
            string[] slotNames = { "FIRST-AID", "FLASHLIGHT [F]", "WATER", "GO-BAG" };
            hud.inventorySlotBgs = new Image[4];
            hud.inventorySlotLabels = new Text[4];
            for (int i = 0; i < 4; i++)
            {
                float x0 = 0.015f + i * 0.245f;
                RectTransform slot = CreatePanel($"InvSlot_{i}", invBar,
                    new Vector2(x0, 0.10f), new Vector2(x0 + 0.232f, 0.90f), Vector2.zero, Vector2.zero,
                    new Color(0.14f, 0.20f, 0.28f, 0.92f));
                hud.inventorySlotBgs[i] = slot.GetComponent<Image>();
                hud.inventorySlotLabels[i] = CreateUIText($"InvLabel_{i}", slot, slotNames[i],
                    new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.96f), 14, FontStyle.Bold, TextAnchor.MiddleCenter, new Color(0.72f, 0.80f, 0.88f));
            }

            // Safety Tip / Dialogue Box cleanly ABOVE the Enhanced Vitals Strip (0.098..0.144) — ZERO overlap!
            RectTransform tipPanel = CreatePanel("SafetyTipPanel", canvas.transform,
                new Vector2(0.285f, 0.152f), new Vector2(0.765f, 0.270f), Vector2.zero, Vector2.zero,
                new Color(0.07f, 0.22f, 0.32f, 0.93f));
            hud.safetyTipPanel = tipPanel.gameObject;
            hud.safetyTipBackground = tipPanel.GetComponent<Image>();
            // Character Dialogue Portrait Badge on left of Safety Tip / Dialogue Box!
            RectTransform portraitBox = CreatePanel("SpeakerPortraitBadge", tipPanel,
                new Vector2(0.015f, 0.12f), new Vector2(0.145f, 0.88f), Vector2.zero, Vector2.zero,
                new Color(0.92f, 0.54f, 0.10f, 1f));
            hud.speakerPortraitBg = portraitBox.GetComponent<Image>();
            hud.speakerPortraitText = CreateUIText("SpeakerPortraitTag", portraitBox, "DRRM\nOFFICER",
                new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.96f), 13, FontStyle.Bold, TextAnchor.MiddleCenter, Color.white);
            hud.safetyTipTitleText = CreateUIText("SafetyTipTitle", tipPanel, "DRRM SAFETY TIP",
                new Vector2(0.165f, 0.66f), new Vector2(0.98f, 0.94f), 18, FontStyle.Bold, TextAnchor.MiddleLeft, new Color(1f, 0.84f, 0.30f));
            hud.safetyTipBodyText = CreateUIText("SafetyTipBody", tipPanel, "Stay calm and follow official earthquake safety procedures.",
                new Vector2(0.165f, 0.06f), new Vector2(0.98f, 0.66f), 16, FontStyle.Normal, TextAnchor.UpperLeft, Color.white);

            // Interaction Prompt
            RectTransform promptPanel = CreatePanel("InteractionPromptPanel", canvas.transform,
                new Vector2(0.32f, 0.280f), new Vector2(0.68f, 0.336f), Vector2.zero, Vector2.zero,
                new Color(0.06f, 0.14f, 0.22f, 0.94f));
            hud.interactionPromptPanel = promptPanel.gameObject;
            hud.interactionPromptText = CreateUIText("InteractionPromptText", promptPanel, "[E] Interact",
                new Vector2(0.03f, 0.05f), new Vector2(0.97f, 0.95f), 22, FontStyle.Bold, TextAnchor.MiddleCenter, new Color(1f, 0.92f, 0.35f));
            promptPanel.gameObject.SetActive(false);

            // DROP, COVER, AND HOLD ON 3-Step Visual Posture Panel
            RectTransform dchPanel = CreatePanel("DropCoverHoldPanel", canvas.transform,
                new Vector2(0.27f, 0.346f), new Vector2(0.73f, 0.486f), Vector2.zero, Vector2.zero,
                new Color(0.04f, 0.12f, 0.20f, 0.94f));
            hud.dropCoverPanel = dchPanel.gameObject;
            RectTransform sDrop = CreatePanel("Step1_Drop", dchPanel, new Vector2(0.03f, 0.48f), new Vector2(0.33f, 0.88f), Vector2.zero, Vector2.zero, new Color(0.14f, 0.72f, 0.38f));
            hud.stepDropBg = sDrop.GetComponent<Image>();
            CreateUIText("Step1Txt", sDrop, "1. DROP\n(LOW TO GROUND)", new Vector2(0.04f, 0.05f), new Vector2(0.96f, 0.95f), 16, FontStyle.Bold, TextAnchor.MiddleCenter, Color.white);

            RectTransform sCover = CreatePanel("Step2_Cover", dchPanel, new Vector2(0.35f, 0.48f), new Vector2(0.65f, 0.88f), Vector2.zero, Vector2.zero, new Color(0.14f, 0.72f, 0.38f));
            hud.stepCoverBg = sCover.GetComponent<Image>();
            CreateUIText("Step2Txt", sCover, "2. COVER\n(HEAD & NECK)", new Vector2(0.04f, 0.05f), new Vector2(0.96f, 0.95f), 16, FontStyle.Bold, TextAnchor.MiddleCenter, Color.white);

            RectTransform sHold = CreatePanel("Step3_Hold", dchPanel, new Vector2(0.67f, 0.48f), new Vector2(0.97f, 0.88f), Vector2.zero, Vector2.zero, new Color(0.88f, 0.64f, 0.12f));
            hud.stepHoldBg = sHold.GetComponent<Image>();
            CreateUIText("Step3Txt", sHold, "3. HOLD ON\n(STAY STEADY)", new Vector2(0.04f, 0.05f), new Vector2(0.96f, 0.95f), 16, FontStyle.Bold, TextAnchor.MiddleCenter, Color.white);

            RectTransform holdBg = CreatePanel("HoldProgressBg", dchPanel, new Vector2(0.03f, 0.28f), new Vector2(0.97f, 0.41f), Vector2.zero, Vector2.zero, new Color(0.14f, 0.20f, 0.28f));
            hud.holdOnFillBar = CreateFilledBar("HoldProgressFill", holdBg, new Color(0.20f, 0.90f, 0.48f));
            hud.dropCoverStatusText = CreateUIText("DropCoverStatusTxt", dchPanel, "PROTECTED — HOLD ON!",
                new Vector2(0.03f, 0.04f), new Vector2(0.97f, 0.26f), 15, FontStyle.Bold, TextAnchor.MiddleCenter, new Color(0.76f, 0.98f, 0.84f));
            dchPanel.gameObject.SetActive(false);

            // Controls mini-hint bottom-right (crisp readable layout with all hotkeys!)
            RectTransform ctrlHint = CreatePanel("ControlsHint", canvas.transform,
                new Vector2(0.772f, 0.015f), new Vector2(0.988f, 0.238f), Vector2.zero, Vector2.zero,
                new Color(0.05f, 0.10f, 0.17f, 0.92f));
            CreateUIText("ControlsHintText", ctrlHint,
                "WASD: Move | Shift: Sprint | Space: Jump\nE: Interact | C: Drop-Cover | V: View | B: VR\n1: Water | 2: Food | 3: Extinguisher | 4: Crowbar\nF: Light | H: Bandage | Q: Whistle | R: Radio\nG: Squad | N: Path | M: N95 Mask | TAB: Go-Bag",
                new Vector2(0.035f, 0.04f), new Vector2(0.965f, 0.96f), 13, FontStyle.Bold, TextAnchor.MiddleLeft, new Color(0.92f, 0.97f, 1f));

            // 8. PAUSE MENU OVERLAY + SETTINGS SUB-PANEL
            RectTransform pauseOverlay = CreatePanel("PauseMenuPanel", canvas.transform,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.03f, 0.06f, 0.11f, 0.78f));
            pauseUI.pausePanel = pauseOverlay.gameObject;

            RectTransform pauseCard = CreatePanel("PauseCard", pauseOverlay,
                new Vector2(0.34f, 0.16f), new Vector2(0.66f, 0.84f), Vector2.zero, Vector2.zero,
                new Color(0.07f, 0.12f, 0.20f, 0.97f));
            pauseUI.pauseButtonsCard = pauseCard.gameObject;
            CreateUIText("PauseTitle", pauseCard, "GAME PAUSED",
                new Vector2(0.08f, 0.83f), new Vector2(0.92f, 0.95f), 36, FontStyle.Bold, TextAnchor.MiddleCenter, Color.white);
            pauseUI.resumeButton = CreateUIButton("Btn_Resume", pauseCard, "RESUME",
                new Vector2(0.14f, 0.67f), new Vector2(0.86f, 0.78f), new Color(0.14f, 0.62f, 0.36f), 23);
            pauseUI.settingsButton = CreateUIButton("Btn_PauseSettings", pauseCard, "SETTINGS",
                new Vector2(0.14f, 0.52f), new Vector2(0.86f, 0.63f), new Color(0.18f, 0.50f, 0.54f), 22);
            pauseUI.restartButton = CreateUIButton("Btn_Restart", pauseCard, "RESTART SIMULATION",
                new Vector2(0.14f, 0.37f), new Vector2(0.86f, 0.48f), new Color(0.18f, 0.46f, 0.72f), 21);
            pauseUI.mainMenuButton = CreateUIButton("Btn_MainMenu", pauseCard, "MAIN MENU",
                new Vector2(0.14f, 0.22f), new Vector2(0.86f, 0.33f), new Color(0.32f, 0.38f, 0.48f), 21);
            pauseUI.exitButton = CreateUIButton("Btn_PauseExit", pauseCard, "EXIT GAME",
                new Vector2(0.14f, 0.07f), new Vector2(0.86f, 0.18f), new Color(0.68f, 0.20f, 0.20f), 21);
            pauseUI.settingsMenu = BuildSettingsSubPanel(pauseOverlay, pauseCard.gameObject);
            pauseOverlay.gameObject.SetActive(false);

            // 9. ENHANCED INTERACTIVE DRRM SAFETY QUESTION BOARD MODAL
            RectTransform quizOverlay = CreatePanel("DRRMQuizPanel", canvas.transform,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.02f, 0.05f, 0.10f, 0.92f));
            quizUI.quizPanel = quizOverlay.gameObject;

            RectTransform qCard = CreatePanel("QuizCard", quizOverlay,
                new Vector2(0.11f, 0.07f), new Vector2(0.89f, 0.93f), Vector2.zero, Vector2.zero,
                new Color(0.06f, 0.11f, 0.19f, 0.99f));
            CreatePanel("QuizAccentTop", qCard, new Vector2(0f, 0.985f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero, new Color(0.98f, 0.76f, 0.18f, 1f));
            CreatePanel("QuizAccentBot", qCard, new Vector2(0f, 0f), new Vector2(1f, 0.012f), Vector2.zero, Vector2.zero, new Color(0.18f, 0.74f, 0.92f, 1f));

            // Sleek Header Strip with Question Counter + Live Score Pill + Progress Bar
            RectTransform qHeader = CreatePanel("QuizHeaderStrip", qCard,
                new Vector2(0.03f, 0.875f), new Vector2(0.97f, 0.965f), Vector2.zero, Vector2.zero,
                new Color(0.09f, 0.18f, 0.30f, 0.96f));
            quizUI.progressText = CreateUIText("QuizProgress", qHeader, "PHIVOLCS & NDRRMC CERTIFICATION QUIZ — QUESTION 1 OF 5",
                new Vector2(0.02f, 0.12f), new Vector2(0.74f, 0.92f), 20, FontStyle.Bold, TextAnchor.MiddleLeft, new Color(1f, 0.84f, 0.30f));

            RectTransform qScorePill = CreatePanel("QuizScorePill", qHeader,
                new Vector2(0.75f, 0.16f), new Vector2(0.98f, 0.86f), Vector2.zero, Vector2.zero,
                new Color(0.10f, 0.46f, 0.28f, 0.98f));
            quizUI.scoreBadgeText = CreateUIText("QuizScoreBadge", qScorePill, "SCORE: 0 / 5 CORRECT",
                new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.96f), 15, FontStyle.Bold, TextAnchor.MiddleCenter, Color.white);

            RectTransform qProgBg = CreatePanel("QuizProgressTrack", qCard,
                new Vector2(0.03f, 0.848f), new Vector2(0.97f, 0.868f), Vector2.zero, Vector2.zero,
                new Color(0.14f, 0.20f, 0.30f, 1f));
            quizUI.progressFillBar = CreateFilledBar("QuizProgressFill", qProgBg, new Color(0.22f, 0.88f, 0.52f));

            // Dedicated Framed Question Prompt Box
            RectTransform qPromptBox = CreatePanel("QuizQuestionBox", qCard,
                new Vector2(0.03f, 0.675f), new Vector2(0.97f, 0.835f), Vector2.zero, Vector2.zero,
                new Color(0.04f, 0.08f, 0.14f, 0.96f));
            CreatePanel("PromptLeftStripe", qPromptBox, new Vector2(0f, 0f), new Vector2(0.010f, 1f), Vector2.zero, Vector2.zero, new Color(0.24f, 0.84f, 1f, 1f));
            quizUI.questionText = CreateUIText("QuizQuestion", qPromptBox, "Question text",
                new Vector2(0.03f, 0.06f), new Vector2(0.97f, 0.94f), 23, FontStyle.Bold, TextAnchor.MiddleLeft, Color.white);

            // 3 Polished Choice Cards with Left Gold Key Accent Strip
            quizUI.choiceButtons = new Button[3];
            quizUI.choiceLabels = new Text[3];
            quizUI.choiceBackgrounds = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                float yTop = 0.650f - i * 0.128f;
                Button btn = CreateUIButton($"QuizChoice_{i}", qCard, $"Choice {i}",
                    new Vector2(0.03f, yTop - 0.108f), new Vector2(0.97f, yTop), new Color(0.12f, 0.22f, 0.35f, 0.98f), 19);
                CreatePanel($"ChoiceAccent_{i}", btn.GetComponent<RectTransform>(),
                    new Vector2(0f, 0f), new Vector2(0.010f, 1f), Vector2.zero, Vector2.zero, new Color(0.98f, 0.76f, 0.18f, 1f));
                Text lbl = btn.GetComponentInChildren<Text>();
                lbl.alignment = TextAnchor.MiddleLeft;
                RectTransform lrt = lbl.GetComponent<RectTransform>();
                lrt.anchorMin = new Vector2(0.025f, 0.06f);
                lrt.anchorMax = new Vector2(0.975f, 0.94f);
                quizUI.choiceButtons[i] = btn;
                quizUI.choiceLabels[i] = lbl;
                quizUI.choiceBackgrounds[i] = btn.GetComponent<Image>();
            }

            // Dedicated PHIVOLCS / NDRRMC Explanation Feedback Card
            RectTransform fbBox = CreatePanel("QuizFeedbackBox", qCard,
                new Vector2(0.03f, 0.135f), new Vector2(0.97f, 0.270f), Vector2.zero, Vector2.zero,
                new Color(0.08f, 0.16f, 0.26f, 0.96f));
            quizUI.feedbackBackground = fbBox.GetComponent<Image>();
            quizUI.feedbackText = CreateUIText("QuizFeedback", fbBox, "",
                new Vector2(0.025f, 0.06f), new Vector2(0.975f, 0.94f), 18, FontStyle.Bold, TextAnchor.MiddleLeft, new Color(0.45f, 0.96f, 0.65f));

            quizUI.nextButton = CreateUIButton("Btn_QuizNext", qCard, "NEXT QUESTION ->  [ENTER]",
                new Vector2(0.28f, 0.028f), new Vector2(0.72f, 0.115f), new Color(0.14f, 0.66f, 0.38f), 22);
            quizUI.nextButtonLabel = quizUI.nextButton.GetComponentInChildren<Text>();
            quizOverlay.gameObject.SetActive(false);

            // 10. VICTORY SCREEN (Decision Score Audit + PHIVOLCS & NDRRMC DO's & DON'Ts!)
            RectTransform victoryOverlay = CreatePanel("VictoryPanel", canvas.transform,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.03f, 0.08f, 0.12f, 0.90f));
            endUI.victoryPanel = victoryOverlay.gameObject;

            RectTransform vCard = CreatePanel("VictoryCard", victoryOverlay,
                new Vector2(0.06f, 0.05f), new Vector2(0.94f, 0.95f), Vector2.zero, Vector2.zero,
                new Color(0.06f, 0.12f, 0.20f, 0.98f));
            CreatePanel("VictoryAccent", vCard, new Vector2(0f, 0.985f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero,
                new Color(0.18f, 0.84f, 0.46f, 1f));

            endUI.victoryTitleText = CreateUIText("VictoryTitle", vCard, "MISSION ACCOMPLISHED — EARTHQUAKE SURVIVOR!",
                new Vector2(0.04f, 0.88f), new Vector2(0.96f, 0.965f), 32, FontStyle.Bold, TextAnchor.MiddleCenter, new Color(0.35f, 0.98f, 0.58f));
            endUI.victoryScoreText = CreateUIText("VictoryScore", vCard, "TOTAL SCORE: 0 pts",
                new Vector2(0.04f, 0.805f), new Vector2(0.96f, 0.875f), 23, FontStyle.Bold, TextAnchor.MiddleCenter, Color.white);
            endUI.victoryMissionsText = CreateUIText("VictoryMissions", vCard, "MISSIONS COMPLETED: 6 / 6",
                new Vector2(0.04f, 0.745f), new Vector2(0.96f, 0.805f), 19, FontStyle.Bold, TextAnchor.MiddleCenter, new Color(0.75f, 0.90f, 1f));
            endUI.victoryGradeText = CreateUIText("VictoryGrade", vCard, "RANK S — PHIVOLCS / NDRRMC MASTER RESPONDER",
                new Vector2(0.04f, 0.675f), new Vector2(0.96f, 0.745f), 22, FontStyle.Bold, TextAnchor.MiddleCenter, new Color(1f, 0.84f, 0.26f));

            // Left Half: Decision-Based Score Audit
            RectTransform knowledgeBox = CreatePanel("SafetyKnowledgeBox", vCard,
                new Vector2(0.03f, 0.15f), new Vector2(0.49f, 0.66f), Vector2.zero, Vector2.zero,
                new Color(0.04f, 0.08f, 0.14f, 0.96f));
            CreateUIText("KnowledgeHeader", knowledgeBox, "DECISION-BASED SCORE & DRRM AUDIT",
                new Vector2(0.03f, 0.86f), new Vector2(0.97f, 0.97f), 18, FontStyle.Bold, TextAnchor.MiddleLeft, new Color(0.98f, 0.78f, 0.28f));
            endUI.safetyKnowledgeResultsText = CreateUIText("KnowledgeBody", knowledgeBox, "",
                new Vector2(0.03f, 0.04f), new Vector2(0.97f, 0.85f), 15, FontStyle.Normal, TextAnchor.UpperLeft, Color.white);

            // Right Half: Official PHIVOLCS & NDRRMC DO's & DON'Ts
            RectTransform vDosBox = CreatePanel("VictoryDosDontsBox", vCard,
                new Vector2(0.51f, 0.15f), new Vector2(0.97f, 0.66f), Vector2.zero, Vector2.zero,
                new Color(0.04f, 0.10f, 0.14f, 0.96f));
            CreateUIText("VictoryDosHeader", vDosBox, "OFFICIAL PHIVOLCS & NDRRMC DO's AND DON'Ts",
                new Vector2(0.03f, 0.86f), new Vector2(0.97f, 0.97f), 18, FontStyle.Bold, TextAnchor.MiddleLeft, new Color(0.40f, 0.96f, 0.68f));
            endUI.victoryDosDontsText = CreateUIText("VictoryDosBody", vDosBox, "",
                new Vector2(0.03f, 0.04f), new Vector2(0.97f, 0.85f), 15, FontStyle.Normal, TextAnchor.UpperLeft, new Color(0.92f, 0.97f, 1f));

            endUI.playAgainButton = CreateUIButton("Btn_PlayAgain", vCard, "PLAY AGAIN",
                new Vector2(0.06f, 0.035f), new Vector2(0.34f, 0.125f), new Color(0.14f, 0.62f, 0.36f), 21);
            endUI.nextLocationButton = CreateUIButton("Btn_NextLocation", vCard, "NEXT LOCATION ->",
                new Vector2(0.36f, 0.035f), new Vector2(0.68f, 0.125f), new Color(0.88f, 0.52f, 0.12f), 21);
            endUI.nextLocationButtonText = endUI.nextLocationButton.GetComponentInChildren<Text>();
            endUI.victoryMainMenuButton = CreateUIButton("Btn_VictoryMainMenu", vCard, "MAIN MENU",
                new Vector2(0.70f, 0.035f), new Vector2(0.94f, 0.125f), new Color(0.20f, 0.42f, 0.66f), 21);
            victoryOverlay.gameObject.SetActive(false);

            // 11. GAME OVER SCREEN (Real Cause of Death + Safety Lesson + PHIVOLCS & NDRRMC DO's & DON'Ts!)
            RectTransform gameOverOverlay = CreatePanel("GameOverPanel", canvas.transform,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.14f, 0.03f, 0.03f, 0.90f));
            endUI.gameOverPanel = gameOverOverlay.gameObject;

            RectTransform gCard = CreatePanel("GameOverCard", gameOverOverlay,
                new Vector2(0.08f, 0.06f), new Vector2(0.92f, 0.94f), Vector2.zero, Vector2.zero,
                new Color(0.09f, 0.07f, 0.10f, 0.98f));
            CreatePanel("GameOverAccent", gCard, new Vector2(0f, 0.985f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero,
                new Color(0.90f, 0.20f, 0.18f, 1f));
            CreateUIText("GameOverTitle", gCard, "SIMULATION FAILED — SAFETY COMPROMISED",
                new Vector2(0.04f, 0.88f), new Vector2(0.96f, 0.965f), 32, FontStyle.Bold, TextAnchor.MiddleCenter, new Color(1f, 0.42f, 0.38f));

            // Highlighted Real Cause-of-Death Callout Box
            RectTransform causeBox = CreatePanel("CauseOfDeathBox", gCard,
                new Vector2(0.04f, 0.72f), new Vector2(0.96f, 0.865f), Vector2.zero, Vector2.zero,
                new Color(0.32f, 0.07f, 0.07f, 0.95f));
            endUI.gameOverReasonText = CreateUIText("GameOverReason", causeBox, "CAUSE OF DEATH: You sustained injury from earthquake hazards.",
                new Vector2(0.03f, 0.08f), new Vector2(0.97f, 0.92f), 21, FontStyle.Bold, TextAnchor.MiddleCenter, Color.white);

            // Left Box: PHIVOLCS / NDRRMC Specific Lesson for What Killed You
            RectTransform lessonBox = CreatePanel("GameOverLessonBox", gCard,
                new Vector2(0.04f, 0.23f), new Vector2(0.46f, 0.70f), Vector2.zero, Vector2.zero,
                new Color(0.14f, 0.10f, 0.06f, 0.95f));
            endUI.gameOverTipText = CreateUIText("GameOverTip", lessonBox, "PHIVOLCS / NDRRMC SAFETY LESSON:\nDROP, COVER, AND HOLD ON!",
                new Vector2(0.04f, 0.06f), new Vector2(0.96f, 0.94f), 19, FontStyle.Bold, TextAnchor.UpperLeft, new Color(1f, 0.88f, 0.45f));

            // Right Box: Full Location PHIVOLCS & NDRRMC DO's & DON'Ts!
            RectTransform gDosBox = CreatePanel("GameOverDosDontsBox", gCard,
                new Vector2(0.48f, 0.23f), new Vector2(0.96f, 0.70f), Vector2.zero, Vector2.zero,
                new Color(0.05f, 0.10f, 0.14f, 0.96f));
            CreateUIText("GameOverDosHeader", gDosBox, "PHIVOLCS & NDRRMC — DO's AND DON'Ts",
                new Vector2(0.03f, 0.86f), new Vector2(0.97f, 0.97f), 18, FontStyle.Bold, TextAnchor.MiddleLeft, new Color(0.40f, 0.96f, 0.68f));
            endUI.gameOverDosDontsText = CreateUIText("GameOverDosBody", gDosBox, "",
                new Vector2(0.03f, 0.04f), new Vector2(0.97f, 0.85f), 15, FontStyle.Normal, TextAnchor.UpperLeft, new Color(0.92f, 0.97f, 1f));

            endUI.gameOverStatsText = CreateUIText("GameOverStats", gCard, "Score: 0 | Missions Completed: 0 / 6",
                new Vector2(0.04f, 0.15f), new Vector2(0.96f, 0.22f), 19, FontStyle.Bold, TextAnchor.MiddleCenter, new Color(0.80f, 0.88f, 0.95f));
            endUI.retryButton = CreateUIButton("Btn_Retry", gCard, "TRY AGAIN",
                new Vector2(0.16f, 0.035f), new Vector2(0.48f, 0.135f), new Color(0.16f, 0.62f, 0.36f), 23);
            endUI.gameOverMainMenuButton = CreateUIButton("Btn_GameOverMainMenu", gCard, "MAIN MENU",
                new Vector2(0.52f, 0.035f), new Vector2(0.84f, 0.135f), new Color(0.24f, 0.38f, 0.56f), 23);
            gameOverOverlay.gameObject.SetActive(false);

            // 12. BREAKING EMERGENCY NEWS BROADCAST INTRO OVERLAY (DRRM NEWS 24 — Skippable with Space!)
            RectTransform introOverlay = CreatePanel("IntroFlyoverOverlay", canvas.transform,
                new Vector2(0.08f, 0.04f), new Vector2(0.92f, 0.23f), Vector2.zero, Vector2.zero,
                new Color(0.04f, 0.08f, 0.15f, 0.94f));
            CreatePanel("IntroAccent", introOverlay, new Vector2(0f, 0.93f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero, new Color(0.92f, 0.16f, 0.14f, 1f));

            RectTransform liveBadge = CreatePanel("LiveBadge", introOverlay, new Vector2(0.015f, 0.50f), new Vector2(0.14f, 0.86f), Vector2.zero, Vector2.zero, new Color(0.84f, 0.10f, 0.10f, 1f));
            RectTransform liveDot = CreatePanel("LiveDot", liveBadge, new Vector2(0.08f, 0.28f), new Vector2(0.24f, 0.72f), Vector2.zero, Vector2.zero, Color.white);
            CreateUIText("LiveTxt", liveBadge, "LIVE", new Vector2(0.28f, 0.05f), new Vector2(0.95f, 0.95f), 20, FontStyle.Bold, TextAnchor.MiddleCenter, Color.white);

            Text newsHead = CreateUIText("IntroTitle", introOverlay, "BREAKING NEWS — PHIVOLCS SEISMIC ALERT!",
                new Vector2(0.16f, 0.48f), new Vector2(0.98f, 0.88f), 25, FontStyle.Bold, TextAnchor.MiddleLeft, Color.white);

            RectTransform tickerBg = CreatePanel("TickerBg", introOverlay, new Vector2(0f, 0f), new Vector2(1f, 0.42f), Vector2.zero, Vector2.zero, new Color(0.92f, 0.68f, 0.12f, 0.96f));
            Text newsTicker = CreateUIText("IntroSub", tickerBg, "PHIVOLCS ADVISORY: Stay calm • Prepare Go-Bag • Press [SPACE] to Begin!",
                new Vector2(0.015f, 0.06f), new Vector2(0.985f, 0.94f), 17, FontStyle.Bold, TextAnchor.MiddleLeft, new Color(0.06f, 0.08f, 0.12f));

            NewsBroadcastIntroUI newsUI = introOverlay.gameObject.AddComponent<NewsBroadcastIntroUI>();
            newsUI.liveDotImage = liveDot.GetComponent<Image>();
            newsUI.headlineText = newsHead;
            newsUI.tickerText = newsTicker;
            introOverlay.gameObject.SetActive(false);

            return introOverlay.gameObject;
        }

        private static void CreateEventSystem()
        {
            GameObject es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<StandaloneInputModule>();
        }

        private static void ConfigureBuildSettings()
        {
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene($"{ScenesRoot}/MainMenu.unity", true),
                new EditorBuildSettingsScene($"{ScenesRoot}/EarthquakeSurvival.unity", true),
                new EditorBuildSettingsScene($"{ScenesRoot}/Level_School.unity", true),
                new EditorBuildSettingsScene($"{ScenesRoot}/Level_Mall.unity", true),
                new EditorBuildSettingsScene($"{ScenesRoot}/Level_Office.unity", true),
                new EditorBuildSettingsScene($"{ScenesRoot}/Level_RoadBridge.unity", true),
                new EditorBuildSettingsScene($"{ScenesRoot}/Level_Seaside.unity", true)
            };
        }

        // =========================================================================
        // 9. PRIMITIVE & UI HELPERS
        // =========================================================================

        private static GameObject CreateBox(string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat, bool keepCollider = true)
        {
            GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            obj.name = name;
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = localPos;
            obj.transform.localScale = scale;
            if (mat != null) obj.GetComponent<Renderer>().sharedMaterial = mat;
            if (!keepCollider) Object.DestroyImmediate(obj.GetComponent<Collider>());
            return obj;
        }

        private static GameObject CreateCylinder(string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat, bool keepCollider = true)
        {
            GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            obj.name = name;
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = localPos;
            obj.transform.localScale = scale;
            if (mat != null) obj.GetComponent<Renderer>().sharedMaterial = mat;
            if (!keepCollider) Object.DestroyImmediate(obj.GetComponent<Collider>());
            return obj;
        }

        private static GameObject CreateSphere(string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat, bool keepCollider = true)
        {
            GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            obj.name = name;
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = localPos;
            obj.transform.localScale = scale;
            if (mat != null) obj.GetComponent<Renderer>().sharedMaterial = mat;
            if (!keepCollider) Object.DestroyImmediate(obj.GetComponent<Collider>());
            return obj;
        }

        private static GameObject CreateMeshObject(string name, Transform parent, Mesh mesh, Material mat,
            Vector3 localPos, Vector3 scale, Vector3 eulerRot, bool addCollider = true)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = localPos;
            obj.transform.localScale = scale;
            obj.transform.localEulerAngles = eulerRot;
            obj.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer mr = obj.AddComponent<MeshRenderer>();
            if (mat != null) mr.sharedMaterial = mat;
            if (addCollider) obj.AddComponent<MeshCollider>().sharedMesh = mesh;
            return obj;
        }

        private static TextMesh CreateWorldLabel(Transform parent, string text, Vector3 localPos, Vector3 eulerRot, Color color, int fontSize, bool billboard = false)
        {
            GameObject obj = new GameObject("WorldLabel");
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = localPos;
            obj.transform.localEulerAngles = eulerRot;
            TextMesh tm = obj.AddComponent<TextMesh>();
            tm.text = text;

            // 4x Supersampled crisp TrueType font rendering (16x sharper 3D lettering, exact same world size!)
            Font worldFont = uiFontBold != null ? uiFontBold : uiFont;
            if (worldFont != null)
            {
                tm.font = worldFont;
                MeshRenderer mr = obj.GetComponent<MeshRenderer>();
                if (mr != null) mr.sharedMaterial = worldTextMat != null ? worldTextMat : worldFont.material;
            }

            int superSize = Mathf.Clamp(fontSize * 4, 80, 160);
            tm.fontSize = superSize;
            tm.characterSize = 0.08f * (fontSize / (float)superSize);
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            // Native UI_SegoeBold is already bold — avoid synthetic faux-bold dilation blur!
            tm.fontStyle = (uiFontBold != null) ? FontStyle.Normal : FontStyle.Bold;
            tm.color = color;
            if (billboard) obj.AddComponent<BillboardLabel>();
            return tm;
        }

        private static void SavePrefab(GameObject source, string path)
        {
            PrefabUtility.SaveAsPrefabAsset(source, path);
        }

        private static RectTransform CreatePanel(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 offsetMin, Vector2 offsetMax, Color color)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            RectTransform rt = obj.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            obj.AddComponent<Image>().color = color;
            return rt;
        }

        private static Image CreateFilledBar(string name, Transform parent, Color color)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            RectTransform rt = obj.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            Image img = obj.AddComponent<Image>();
            img.sprite = whiteBarSprite;
            img.color = color;
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Horizontal;
            img.fillOrigin = (int)Image.OriginHorizontal.Left;
            img.fillAmount = 1f;
            return img;
        }

        private static Text CreateUIText(string name, Transform parent, string content,
            Vector2 anchorMin, Vector2 anchorMax, int fontSize, FontStyle style, TextAnchor align, Color color)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            RectTransform rt = obj.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            Text txt = obj.AddComponent<Text>();
            txt.text = content;

            // Boost small unreadable sizes while keeping native crisp Segoe UI Bold / Regular (zero synthetic faux-bold blur!)
            int sharpSize = fontSize <= 12 ? 15 : (fontSize <= 15 ? fontSize + 3 : (fontSize <= 22 ? fontSize + 2 : fontSize));
            bool useNativeBold = (style == FontStyle.Bold || fontSize <= 15) && uiFontBold != null;
            txt.font = useNativeBold ? uiFontBold : uiFont;
            txt.fontSize = sharpSize;
            txt.fontStyle = useNativeBold ? FontStyle.Normal : style;
            txt.alignment = align;
            txt.color = color;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.raycastTarget = false;

            // Enable BestFit on compact labels/buttons so boosted crisp fonts never clip or overflow their frames
            if (fontSize <= 24)
            {
                txt.resizeTextForBestFit = true;
                txt.resizeTextMinSize = Mathf.Clamp(fontSize, 11, 14);
                txt.resizeTextMaxSize = sharpSize;
            }

            // Tight 1px dark drop shadow (crisp contrast with zero smearing on small HUD text!)
            Shadow sh = obj.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.78f);
            sh.effectDistance = new Vector2(1.0f, -1.0f);

            return txt;
        }

        private static Button CreateUIButton(string name, Transform parent, string label,
            Vector2 anchorMin, Vector2 anchorMax, Color bgColor, int fontSize)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            RectTransform rt = obj.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            obj.AddComponent<Image>().color = bgColor;

            Button btn = obj.AddComponent<Button>();
            ColorBlock cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.12f, 1.12f, 1.12f, 1f);
            cb.pressedColor = new Color(0.82f, 0.82f, 0.82f, 1f);
            btn.colors = cb;

            CreateUIText("Label", obj.transform, label,
                new Vector2(0.04f, 0.05f), new Vector2(0.96f, 0.95f), fontSize, FontStyle.Bold, TextAnchor.MiddleCenter, Color.white);
            return btn;
        }
    }
}
