using System.IO;
using IronlineClash.CameraSystem;
using IronlineClash.Kart;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace IronlineClash.EditorTools
{
    /// <summary>
    /// One-click Editor builder for Phase 1.
    /// Creates a graybox arena, placeholder kart, camera, and saves Arena_Phase1.unity.
    /// </summary>
    public static class Phase1SetupEditor
    {
        private const string MaterialsFolder = "Assets/Materials/Placeholder";
        private const string ScenesFolder = "Assets/Scenes";
        private const string ScenePath = "Assets/Scenes/Arena_Phase1.unity";

        [MenuItem("Ironline Clash/Build Phase 1 Arena")]
        public static void BuildPhase1Arena()
        {
            EnsureFolder("Assets/Materials");
            EnsureFolder(MaterialsFolder);
            EnsureFolder(ScenesFolder);

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            Material matFloor = GetOrCreateMaterial("Mat_Floor", new Color(0.28f, 0.30f, 0.32f));
            Material matLane = GetOrCreateMaterial("Mat_Lane", new Color(0.75f, 0.72f, 0.58f));
            Material matWall = GetOrCreateMaterial("Mat_Wall", new Color(0.36f, 0.38f, 0.40f));
            Material matHazard = GetOrCreateMaterial("Mat_Hazard", new Color(0.85f, 0.42f, 0.12f));
            Material matCover = GetOrCreateMaterial("Mat_Cover", new Color(0.45f, 0.48f, 0.50f));
            Material matKartBody = GetOrCreateMaterial("Mat_KartBody", new Color(0.82f, 0.24f, 0.16f));
            Material matKartDark = GetOrCreateMaterial("Mat_KartDark", new Color(0.14f, 0.15f, 0.17f));
            Material matWheel = GetOrCreateMaterial("Mat_Wheel", new Color(0.08f, 0.08f, 0.09f));
            Material matDriftStrip = GetOrCreateMaterial("Mat_DriftStrip", new Color(0.22f, 0.24f, 0.28f));

            CreateLighting();
            BuildArena(matFloor, matLane, matWall, matHazard, matCover);
            GameObject kart = BuildKart(matKartBody, matKartDark, matWheel, matDriftStrip);
            CreateCamera(kart);

            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuildSettings(ScenePath);

            Selection.activeGameObject = kart;
            Debug.Log("[Ironline Clash] Phase 1 Arena built and saved to " + ScenePath);
            EditorUtility.DisplayDialog(
                "Phase 1 Ready",
                "Arena_Phase1.unity has been created and added to Build Settings.\n\n" +
                "Press Play to test:\n" +
                "- W/A/S/D or Arrow Keys: Drive\n" +
                "- Hold Space or Left Shift while turning: Drift (release for mini-turbo)\n" +
                "- R: Reset kart to spawn",
                "Awesome");
        }

        private static void CreateLighting()
        {
            GameObject lightGo = new GameObject("Directional Light");
            Light light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.25f;
            light.color = new Color(1.0f, 0.96f, 0.90f);
            light.shadows = LightShadows.Soft;
            lightGo.transform.rotation = Quaternion.Euler(48f, -35f, 0f);
        }

        private static void BuildArena(
            Material matFloor,
            Material matLane,
            Material matWall,
            Material matHazard,
            Material matCover)
        {
            GameObject root = new GameObject("Arena_Graybox");

            // Main 80x80 arena floor.
            CreateBox("ArenaFloor", root.transform, new Vector3(0f, -0.5f, 0f), new Vector3(80f, 1f, 80f), matFloor);

            // Subtle floor markings so speed and drifting feel easy to judge.
            for (int i = -30; i <= 30; i += 15)
            {
                CreateBox($"FloorStripe_X_{i}", root.transform, new Vector3(0f, 0.01f, i), new Vector3(72f, 0.02f, 0.35f), matLane, false);
                CreateBox($"FloorStripe_Z_{i}", root.transform, new Vector3(i, 0.01f, 0f), new Vector3(0.35f, 0.02f, 72f), matLane, false);
            }

            // Perimeter walls + orange bumper trims.
            float half = 40f;
            CreateWall("Wall_North", root.transform, new Vector3(0f, 2f, half), new Vector3(82f, 4f, 2f), matWall, matHazard);
            CreateWall("Wall_South", root.transform, new Vector3(0f, 2f, -half), new Vector3(82f, 4f, 2f), matWall, matHazard);
            CreateWall("Wall_East", root.transform, new Vector3(half, 2f, 0f), new Vector3(2f, 4f, 82f), matWall, matHazard);
            CreateWall("Wall_West", root.transform, new Vector3(-half, 2f, 0f), new Vector3(2f, 4f, 82f), matWall, matHazard);

            // Four symmetric industrial cover blocks to drift around.
            Vector3[] coverPositions =
            {
                new Vector3(18f, 1.5f, 18f),
                new Vector3(-18f, 1.5f, 18f),
                new Vector3(18f, 1.5f, -18f),
                new Vector3(-18f, 1.5f, -18f)
            };
            for (int i = 0; i < coverPositions.Length; i++)
            {
                CreateBox($"CoverBlock_{i + 1}", root.transform, coverPositions[i], new Vector3(8f, 3f, 8f), matCover);
            }

            // Small central raised platform with gentle ramps to test jumps/gravity.
            CreateBox("CenterPlatform", root.transform, new Vector3(0f, 0.6f, 0f), new Vector3(10f, 1.2f, 10f), matCover);

            GameObject rampNorth = CreateBox("Ramp_North", root.transform, new Vector3(0f, 0.35f, 7.6f), new Vector3(6f, 0.5f, 6.2f), matHazard);
            rampNorth.transform.rotation = Quaternion.Euler(12f, 0f, 0f);

            GameObject rampSouth = CreateBox("Ramp_South", root.transform, new Vector3(0f, 0.35f, -7.6f), new Vector3(6f, 0.5f, 6.2f), matHazard);
            rampSouth.transform.rotation = Quaternion.Euler(-12f, 0f, 0f);
        }

        private static GameObject BuildKart(
            Material matBody,
            Material matDark,
            Material matWheel,
            Material matDriftStrip)
        {
            GameObject kart = new GameObject("PlayerKart");
            kart.transform.position = new Vector3(0f, 0.1f, -24f);
            kart.transform.rotation = Quaternion.identity;

            Rigidbody rb = kart.AddComponent<Rigidbody>();
            rb.mass = 80f;

            BoxCollider col = kart.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.45f, 0f);
            col.size = new Vector3(1.7f, 0.9f, 2.8f);
            col.sharedMaterial = GetOrCreateSlipperyPhysicsMaterial();

            KartInputReader inputReader = kart.AddComponent<KartInputReader>();
            KartController controller = kart.AddComponent<KartController>();
            KartVisuals visuals = kart.AddComponent<KartVisuals>();

            // Wire KartController -> KartInputReader.
            SerializedObject controllerSo = new SerializedObject(controller);
            controllerSo.FindProperty("inputReader").objectReferenceValue = inputReader;
            controllerSo.ApplyModifiedPropertiesWithoutUndo();

            // Body pivot for chassis tilt, pitch, and drift yaw feel.
            GameObject bodyPivot = new GameObject("BodyPivot");
            bodyPivot.transform.SetParent(kart.transform, false);

            CreateBox("Chassis", bodyPivot.transform, new Vector3(0f, 0.45f, 0f), new Vector3(1.45f, 0.42f, 2.45f), matBody, false);
            CreateBox("Nose", bodyPivot.transform, new Vector3(0f, 0.38f, 1.32f), new Vector3(1.1f, 0.24f, 0.5f), matDark, false);
            CreateBox("SeatBack", bodyPivot.transform, new Vector3(0f, 0.8f, -0.35f), new Vector3(0.75f, 0.55f, 0.35f), matDark, false);
            CreateBox("SpoilerWing", bodyPivot.transform, new Vector3(0f, 1.05f, -1.18f), new Vector3(1.4f, 0.12f, 0.35f), matDark, false);
            CreateBox("SpoilerPost_L", bodyPivot.transform, new Vector3(-0.45f, 0.82f, -1.15f), new Vector3(0.1f, 0.4f, 0.12f), matDark, false);
            CreateBox("SpoilerPost_R", bodyPivot.transform, new Vector3(0.45f, 0.82f, -1.15f), new Vector3(0.1f, 0.4f, 0.12f), matDark, false);

            // Rear strips that change color during drift charge / mini-turbo boost.
            GameObject stripL = CreateBox("DriftStrip_L", bodyPivot.transform, new Vector3(-0.5f, 0.52f, -1.26f), new Vector3(0.32f, 0.14f, 0.08f), matDriftStrip, false);
            GameObject stripR = CreateBox("DriftStrip_R", bodyPivot.transform, new Vector3(0.5f, 0.52f, -1.26f), new Vector3(0.32f, 0.14f, 0.08f), matDriftStrip, false);

            // Placeholder wheels (front wheels under steer pivots).
            GameObject flPivot = new GameObject("WheelPivot_FL");
            flPivot.transform.SetParent(kart.transform, false);
            flPivot.transform.localPosition = new Vector3(-0.82f, 0.35f, 0.85f);
            GameObject wheelFL = CreateWheel("Wheel_FL", flPivot.transform, Vector3.zero, matWheel);

            GameObject frPivot = new GameObject("WheelPivot_FR");
            frPivot.transform.SetParent(kart.transform, false);
            frPivot.transform.localPosition = new Vector3(0.82f, 0.35f, 0.85f);
            GameObject wheelFR = CreateWheel("Wheel_FR", frPivot.transform, Vector3.zero, matWheel);

            GameObject wheelRL = CreateWheel("Wheel_RL", kart.transform, new Vector3(-0.86f, 0.38f, -0.85f), matWheel, 0.38f, 0.38f);
            GameObject wheelRR = CreateWheel("Wheel_RR", kart.transform, new Vector3(0.86f, 0.38f, -0.85f), matWheel, 0.38f, 0.38f);

            // Wire KartVisuals references automatically.
            SerializedObject visualsSo = new SerializedObject(visuals);
            visualsSo.FindProperty("kart").objectReferenceValue = controller;
            visualsSo.FindProperty("bodyPivot").objectReferenceValue = bodyPivot.transform;
            SetObjectArray(visualsSo.FindProperty("frontWheelSteerPivots"), new Object[] { flPivot.transform, frPivot.transform });
            SetObjectArray(visualsSo.FindProperty("wheelMeshes"), new Object[] { wheelFL.transform, wheelFR.transform, wheelRL.transform, wheelRR.transform });
            SetObjectArray(visualsSo.FindProperty("driftIndicatorRenderers"), new Object[] { stripL.GetComponent<Renderer>(), stripR.GetComponent<Renderer>() });
            visualsSo.ApplyModifiedPropertiesWithoutUndo();

            return kart;
        }

        private static void CreateCamera(GameObject kart)
        {
            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.AddComponent<Camera>();
            camGo.AddComponent<AudioListener>();
            KartFollowCamera followCam = camGo.AddComponent<KartFollowCamera>();

            SerializedObject camSo = new SerializedObject(followCam);
            camSo.FindProperty("target").objectReferenceValue = kart.transform;
            camSo.FindProperty("targetKart").objectReferenceValue = kart.GetComponent<KartController>();
            camSo.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void CreateWall(
            string name,
            Transform parent,
            Vector3 pos,
            Vector3 scale,
            Material matWall,
            Material matTrim)
        {
            GameObject wall = CreateBox(name, parent, pos, scale, matWall);
            Vector3 trimScale = new Vector3(scale.x + 0.05f, 0.35f, scale.z + 0.05f);
            CreateBox(name + "_Trim", wall.transform, new Vector3(0f, -0.2f, 0f), new Vector3(trimScale.x / scale.x, 0.1f, trimScale.z / scale.z), matTrim, false);
        }

        private static GameObject CreateBox(
            string name,
            Transform parent,
            Vector3 localPos,
            Vector3 localScale,
            Material mat,
            bool keepCollider = true)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            go.GetComponent<Renderer>().sharedMaterial = mat;

            if (!keepCollider)
            {
                Object.DestroyImmediate(go.GetComponent<Collider>());
            }

            return go;
        }

        private static GameObject CreateWheel(
            string name,
            Transform parent,
            Vector3 localPos,
            Material mat,
            float radius = 0.35f,
            float width = 0.3f)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            // Default Unity cylinder height is 2 units, radius is 0.5 units.
            go.transform.localScale = new Vector3(radius * 2f, width * 0.5f, radius * 2f);
            go.GetComponent<Renderer>().sharedMaterial = mat;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        private static Material GetOrCreateMaterial(string matName, Color color)
        {
            string path = $"{MaterialsFolder}/{matName}.mat";
            Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;

            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");

            Material mat = new Material(shader);
            mat.color = color;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.25f);

            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

#if UNITY_6000_0_OR_NEWER
        private static PhysicsMaterial GetOrCreateSlipperyPhysicsMaterial()
        {
            string path = $"{MaterialsFolder}/KartSlippery.physicsMaterial";
            PhysicsMaterial existing = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(path);
            if (existing != null) return existing;

            PhysicsMaterial pm = new PhysicsMaterial("KartSlippery")
            {
                dynamicFriction = 0f,
                staticFriction = 0f,
                bounciness = 0f,
                frictionCombine = PhysicsMaterialCombine.Minimum,
                bounceCombine = PhysicsMaterialCombine.Minimum
            };
            AssetDatabase.CreateAsset(pm, path);
            return pm;
        }
#else
        private static PhysicMaterial GetOrCreateSlipperyPhysicsMaterial()
        {
            string path = $"{MaterialsFolder}/KartSlippery.physicMaterial";
            PhysicMaterial existing = AssetDatabase.LoadAssetAtPath<PhysicMaterial>(path);
            if (existing != null) return existing;

            PhysicMaterial pm = new PhysicMaterial("KartSlippery")
            {
                dynamicFriction = 0f,
                staticFriction = 0f,
                bounciness = 0f,
                frictionCombine = PhysicMaterialCombine.Minimum,
                bounceCombine = PhysicMaterialCombine.Minimum
            };
            AssetDatabase.CreateAsset(pm, path);
            return pm;
        }
#endif

        private static void SetObjectArray(SerializedProperty prop, Object[] values)
        {
            prop.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
            {
                prop.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            }
        }

        private static void EnsureFolder(string folderPath)
        {
            if (AssetDatabase.IsValidFolder(folderPath)) return;
            string parent = Path.GetDirectoryName(folderPath).Replace("\\", "/");
            string leaf = Path.GetFileName(folderPath);
            AssetDatabase.CreateFolder(parent, leaf);
        }

        private static void AddSceneToBuildSettings(string scenePath)
        {
            EditorBuildSettingsScene[] existing = EditorBuildSettings.scenes;
            foreach (EditorBuildSettingsScene s in existing)
            {
                if (s.path == scenePath) return;
            }

            var updated = new EditorBuildSettingsScene[existing.Length + 1];
            existing.CopyTo(updated, 0);
            updated[existing.Length] = new EditorBuildSettingsScene(scenePath, true);
            EditorBuildSettings.scenes = updated;
        }
    }
}
