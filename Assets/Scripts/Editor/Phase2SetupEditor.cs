using System.IO;
using IronlineClash.CameraSystem;
using IronlineClash.Combat;
using IronlineClash.Kart;
using IronlineClash.UI;
using IronlineClash.Weapons;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace IronlineClash.EditorTools
{
    /// <summary>
    /// One-click Editor builder for Phase 2.
    /// Creates ScriptableObject weapon stats, prefabs, physics layers, spawn points,
    /// PlayerKart combat loadout, DummyKart target, and saves Arena_Phase2.unity.
    /// </summary>
    public static class Phase2SetupEditor
    {
        private const string MaterialsFolder = "Assets/Materials/Placeholder";
        private const string PrefabsFolder = "Assets/Prefabs";
        private const string WeaponDataFolder = "Assets/ScriptableObjects/Weapons";
        private const string ScenesFolder = "Assets/Scenes";
        private const string ScenePath = "Assets/Scenes/Arena_Phase2.unity";

        private const int LayerKart = 8;
        private const int LayerProjectile = 9;
        private const int LayerMine = 10;
        private const int LayerGround = 11;

        [MenuItem("Ironline Clash/Build Phase 2 Arena")]
        public static void BuildPhase2Arena()
        {
            EnsureFolder("Assets/Materials");
            EnsureFolder(MaterialsFolder);
            EnsureFolder(PrefabsFolder);
            EnsureFolder("Assets/ScriptableObjects");
            EnsureFolder(WeaponDataFolder);
            EnsureFolder(ScenesFolder);

            EnsureLayer(LayerKart, "Kart");
            EnsureLayer(LayerProjectile, "Projectile");
            EnsureLayer(LayerMine, "Mine");
            EnsureLayer(LayerGround, "Ground");
            Physics.IgnoreLayerCollision(LayerProjectile, LayerProjectile, true);
            Physics.IgnoreLayerCollision(LayerProjectile, LayerMine, true);

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Materials
            Material matFloor = GetOrCreateMaterial("Mat_Floor", new Color(0.28f, 0.30f, 0.32f));
            Material matLane = GetOrCreateMaterial("Mat_Lane", new Color(0.75f, 0.72f, 0.58f));
            Material matWall = GetOrCreateMaterial("Mat_Wall", new Color(0.36f, 0.38f, 0.40f));
            Material matHazard = GetOrCreateMaterial("Mat_Hazard", new Color(0.85f, 0.42f, 0.12f));
            Material matCover = GetOrCreateMaterial("Mat_Cover", new Color(0.45f, 0.48f, 0.50f));
            Material matKartBody = GetOrCreateMaterial("Mat_KartBody", new Color(0.82f, 0.24f, 0.16f));
            Material matDummyBody = GetOrCreateMaterial("Mat_DummyBody", new Color(0.92f, 0.74f, 0.12f));
            Material matKartDark = GetOrCreateMaterial("Mat_KartDark", new Color(0.14f, 0.15f, 0.17f));
            Material matWheel = GetOrCreateMaterial("Mat_Wheel", new Color(0.08f, 0.08f, 0.09f));
            Material matDriftStrip = GetOrCreateMaterial("Mat_DriftStrip", new Color(0.22f, 0.24f, 0.28f));
            Material matBullet = GetOrCreateMaterial("Mat_Bullet", new Color(1.0f, 0.90f, 0.30f));
            Material matRocket = GetOrCreateMaterial("Mat_Rocket", new Color(0.95f, 0.35f, 0.12f));
            Material matMine = GetOrCreateMaterial("Mat_Mine", new Color(0.95f, 0.72f, 0.10f));
            Material matExplosion = GetOrCreateMaterial("Mat_Explosion", new Color(1.0f, 0.65f, 0.18f));
            Material matBarBg = GetOrCreateMaterial("Mat_BarBg", new Color(0.12f, 0.13f, 0.16f));
            Material matBarFill = GetOrCreateMaterial("Mat_BarFill", new Color(0.22f, 0.85f, 0.35f));

            // ScriptableObject WeaponData assets (editable in Inspector)
            WeaponData mgData = GetOrCreateWeaponData("Weapon_MachineGun", "MG", 30, 10f, true, 8f, 65f, 0f, 0f, 2f);
            WeaponData rocketData = GetOrCreateWeaponData("Weapon_Rocket", "Rocket", 3, 1.2f, false, 50f, 38f, 4.5f, 0f, 4f);
            WeaponData mineData = GetOrCreateWeaponData("Weapon_Mine", "Mine", 3, 1.5f, false, 40f, 0f, 3.2f, 1.0f, 30f);

            // Reusable Prefabs
            GameObject explosionPrefab = CreateExplosionPrefab(matExplosion);
            Projectile bulletPrefab = CreateProjectilePrefab("BulletPrefab", new Vector3(0.18f, 0.18f, 0.7f), matBullet);
            Projectile rocketPrefab = CreateProjectilePrefab("RocketPrefab", new Vector3(0.32f, 0.32f, 1.0f), matRocket);
            LandMine minePrefab = CreateMinePrefab(matKartDark, matMine);

            CreateLighting();
            BuildArena(matFloor, matLane, matWall, matHazard, matCover);
            SpawnManager spawnManager = BuildSpawnManager();

            GameObject player = BuildPlayerKart(
                matKartBody, matKartDark, matWheel, matDriftStrip,
                mgData, rocketData, mineData,
                bulletPrefab, rocketPrefab, minePrefab, explosionPrefab,
                spawnManager);

            BuildDummyKart(matDummyBody, matKartDark, matWheel, matBarBg, matBarFill, explosionPrefab, spawnManager);
            CreateCamera(player);

            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuildSettings(ScenePath);

            Selection.activeGameObject = player;
            Debug.Log("[Ironline Clash] Phase 2 Arena built and saved to " + ScenePath);
            EditorUtility.DisplayDialog(
                "Phase 2 Ready",
                "Arena_Phase2.unity, weapon ScriptableObjects, prefabs, and layers are ready.\n\n" +
                "Press Play to test:\n" +
                "- WASD / Arrows: Drive\n" +
                "- Left Shift + Turn: Drift (release for mini-turbo)\n" +
                "- 1 / 2 / 3: Machine Gun / Rocket / Mine\n" +
                "- Space: Fire\n" +
                "- R: Reset kart",
                "Got It");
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

            GameObject floor = CreateBox("ArenaFloor", root.transform, new Vector3(0f, -0.5f, 0f), new Vector3(80f, 1f, 80f), matFloor);
            floor.layer = LayerGround;

            for (int i = -30; i <= 30; i += 15)
            {
                CreateBox($"FloorStripe_X_{i}", root.transform, new Vector3(0f, 0.01f, i), new Vector3(72f, 0.02f, 0.35f), matLane, false);
                CreateBox($"FloorStripe_Z_{i}", root.transform, new Vector3(i, 0.01f, 0f), new Vector3(0.35f, 0.02f, 72f), matLane, false);
            }

            float half = 40f;
            CreateWall("Wall_North", root.transform, new Vector3(0f, 2f, half), new Vector3(82f, 4f, 2f), matWall, matHazard);
            CreateWall("Wall_South", root.transform, new Vector3(0f, 2f, -half), new Vector3(82f, 4f, 2f), matWall, matHazard);
            CreateWall("Wall_East", root.transform, new Vector3(half, 2f, 0f), new Vector3(2f, 4f, 82f), matWall, matHazard);
            CreateWall("Wall_West", root.transform, new Vector3(-half, 2f, 0f), new Vector3(2f, 4f, 82f), matWall, matHazard);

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

            GameObject platform = CreateBox("CenterPlatform", root.transform, new Vector3(0f, 0.6f, 0f), new Vector3(10f, 1.2f, 10f), matCover);
            platform.layer = LayerGround;

            GameObject rampNorth = CreateBox("Ramp_North", root.transform, new Vector3(0f, 0.35f, 7.6f), new Vector3(6f, 0.5f, 6.2f), matHazard);
            rampNorth.transform.rotation = Quaternion.Euler(12f, 0f, 0f);
            rampNorth.layer = LayerGround;

            GameObject rampSouth = CreateBox("Ramp_South", root.transform, new Vector3(0f, 0.35f, -7.6f), new Vector3(6f, 0.5f, 6.2f), matHazard);
            rampSouth.transform.rotation = Quaternion.Euler(-12f, 0f, 0f);
            rampSouth.layer = LayerGround;
        }

        private static SpawnManager BuildSpawnManager()
        {
            GameObject root = new GameObject("SpawnManager");
            SpawnManager manager = root.AddComponent<SpawnManager>();

            Vector3[] positions =
            {
                new Vector3(0f, 0.2f, -26f),
                new Vector3(0f, 0.2f, 26f),
                new Vector3(26f, 0.2f, 0f),
                new Vector3(-26f, 0.2f, 0f),
                new Vector3(28f, 0.2f, -28f),
                new Vector3(-28f, 0.2f, 28f)
            };
            float[] yaws = { 0f, 180f, -90f, 90f, -45f, 135f };

            Object[] points = new Object[positions.Length];
            for (int i = 0; i < positions.Length; i++)
            {
                GameObject pt = new GameObject($"SpawnPoint_{i + 1}");
                pt.transform.SetParent(root.transform, false);
                pt.transform.position = positions[i];
                pt.transform.rotation = Quaternion.Euler(0f, yaws[i], 0f);
                points[i] = pt.transform;
            }

            SerializedObject so = new SerializedObject(manager);
            SetObjectArray(so.FindProperty("spawnPoints"), points);
            so.ApplyModifiedPropertiesWithoutUndo();
            return manager;
        }

        private static GameObject BuildPlayerKart(
            Material matBody,
            Material matDark,
            Material matWheel,
            Material matDriftStrip,
            WeaponData mgData,
            WeaponData rocketData,
            WeaponData mineData,
            Projectile bulletPrefab,
            Projectile rocketPrefab,
            LandMine minePrefab,
            GameObject explosionPrefab,
            SpawnManager spawnManager)
        {
            GameObject kart = new GameObject("PlayerKart");
            kart.layer = LayerKart;
            kart.transform.position = new Vector3(0f, 0.1f, -26f);

            Rigidbody rb = kart.AddComponent<Rigidbody>();
            rb.mass = 80f;

            BoxCollider col = kart.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.45f, 0f);
            col.size = new Vector3(1.7f, 0.9f, 2.8f);
            col.sharedMaterial = GetOrCreateSlipperyPhysicsMaterial();

            KartInputReader inputReader = kart.AddComponent<KartInputReader>();
            KartController controller = kart.AddComponent<KartController>();
            KartVisuals visuals = kart.AddComponent<KartVisuals>();

            SerializedObject controllerSo = new SerializedObject(controller);
            controllerSo.FindProperty("inputReader").objectReferenceValue = inputReader;
            controllerSo.ApplyModifiedPropertiesWithoutUndo();

            GameObject visualRoot = new GameObject("VisualRoot");
            visualRoot.transform.SetParent(kart.transform, false);

            GameObject bodyPivot = new GameObject("BodyPivot");
            bodyPivot.transform.SetParent(visualRoot.transform, false);

            CreateKartMeshes(bodyPivot.transform, visualRoot.transform, matBody, matDark, matWheel, matDriftStrip, visuals, controller);

            // Weapon mount points clear of the kart collider.
            GameObject firePoint = new GameObject("FirePoint");
            firePoint.transform.SetParent(kart.transform, false);
            firePoint.transform.localPosition = new Vector3(0f, 0.65f, 1.9f);

            GameObject dropPoint = new GameObject("DropPoint");
            dropPoint.transform.SetParent(kart.transform, false);
            dropPoint.transform.localPosition = new Vector3(0f, 0.55f, -2.2f);

            // Combat components.
            Health health = kart.AddComponent<Health>();
            MachineGunWeapon mg = kart.AddComponent<MachineGunWeapon>();
            RocketWeapon rocket = kart.AddComponent<RocketWeapon>();
            MineWeapon mine = kart.AddComponent<MineWeapon>();
            WeaponLoadout loadout = kart.AddComponent<WeaponLoadout>();
            RespawnController respawn = kart.AddComponent<RespawnController>();
            CombatHud hud = kart.AddComponent<CombatHud>();

            WireWeapon(mg, mgData, "bulletPrefab", bulletPrefab, null);
            WireWeapon(rocket, rocketData, "rocketPrefab", rocketPrefab, explosionPrefab);
            WireWeapon(mine, mineData, "minePrefab", minePrefab, explosionPrefab);

            SerializedObject loadoutSo = new SerializedObject(loadout);
            loadoutSo.FindProperty("inputReader").objectReferenceValue = inputReader;
            loadoutSo.FindProperty("firePoint").objectReferenceValue = firePoint.transform;
            loadoutSo.FindProperty("dropPoint").objectReferenceValue = dropPoint.transform;
            SetObjectArray(loadoutSo.FindProperty("weapons"), new Object[] { mg, rocket, mine });
            loadoutSo.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject respawnSo = new SerializedObject(respawn);
            respawnSo.FindProperty("spawnManager").objectReferenceValue = spawnManager;
            respawnSo.FindProperty("explosionPrefab").objectReferenceValue = explosionPrefab;
            respawnSo.FindProperty("visualRoot").objectReferenceValue = visualRoot;
            respawnSo.FindProperty("kartController").objectReferenceValue = controller;
            respawnSo.FindProperty("weaponLoadout").objectReferenceValue = loadout;
            respawnSo.FindProperty("body").objectReferenceValue = rb;
            respawnSo.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject hudSo = new SerializedObject(hud);
            hudSo.FindProperty("health").objectReferenceValue = health;
            hudSo.FindProperty("respawnController").objectReferenceValue = respawn;
            hudSo.FindProperty("weaponLoadout").objectReferenceValue = loadout;
            hudSo.ApplyModifiedPropertiesWithoutUndo();

            return kart;
        }

        private static GameObject BuildDummyKart(
            Material matBody,
            Material matDark,
            Material matWheel,
            Material matBarBg,
            Material matBarFill,
            GameObject explosionPrefab,
            SpawnManager spawnManager)
        {
            GameObject dummy = new GameObject("DummyKart");
            dummy.layer = LayerKart;
            dummy.transform.position = new Vector3(0f, 0.05f, -15f);
            dummy.transform.rotation = Quaternion.Euler(0f, 180f, 0f);

            Rigidbody rb = dummy.AddComponent<Rigidbody>();
            rb.isKinematic = true;

            BoxCollider col = dummy.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.45f, 0f);
            col.size = new Vector3(1.7f, 0.9f, 2.8f);

            GameObject visualRoot = new GameObject("VisualRoot");
            visualRoot.transform.SetParent(dummy.transform, false);

            CreateKartMeshes(visualRoot.transform, visualRoot.transform, matBody, matDark, matWheel, matDark, null, null);

            Health health = dummy.AddComponent<Health>();
            RespawnController respawn = dummy.AddComponent<RespawnController>();

            // Floating world-space health bar above the dummy kart.
            GameObject barRoot = new GameObject("HealthBarWorld");
            barRoot.transform.SetParent(visualRoot.transform, false);
            barRoot.transform.localPosition = new Vector3(0f, 1.9f, 0f);

            CreateBox("Bg", barRoot.transform, Vector3.zero, new Vector3(1.92f, 0.28f, 0.06f), matBarBg, false);
            GameObject fill = CreateBox("Fill", barRoot.transform, new Vector3(0f, 0f, 0.02f), new Vector3(1.8f, 0.18f, 0.06f), matBarFill, false);

            HealthBarWorld bar = barRoot.AddComponent<HealthBarWorld>();
            SerializedObject barSo = new SerializedObject(bar);
            barSo.FindProperty("health").objectReferenceValue = health;
            barSo.FindProperty("fillBar").objectReferenceValue = fill.transform;
            barSo.FindProperty("fillRenderer").objectReferenceValue = fill.GetComponent<Renderer>();
            barSo.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject respawnSo = new SerializedObject(respawn);
            respawnSo.FindProperty("spawnManager").objectReferenceValue = spawnManager;
            respawnSo.FindProperty("explosionPrefab").objectReferenceValue = explosionPrefab;
            respawnSo.FindProperty("visualRoot").objectReferenceValue = visualRoot;
            respawnSo.FindProperty("body").objectReferenceValue = rb;
            respawnSo.ApplyModifiedPropertiesWithoutUndo();

            return dummy;
        }

        private static void CreateKartMeshes(
            Transform bodyParent,
            Transform wheelParent,
            Material matBody,
            Material matDark,
            Material matWheel,
            Material matDriftStrip,
            KartVisuals visuals,
            KartController controller)
        {
            CreateBox("Chassis", bodyParent, new Vector3(0f, 0.45f, 0f), new Vector3(1.45f, 0.42f, 2.45f), matBody, false);
            CreateBox("Nose", bodyParent, new Vector3(0f, 0.38f, 1.32f), new Vector3(1.1f, 0.24f, 0.5f), matDark, false);
            CreateBox("SeatBack", bodyParent, new Vector3(0f, 0.8f, -0.35f), new Vector3(0.75f, 0.55f, 0.35f), matDark, false);
            CreateBox("SpoilerWing", bodyParent, new Vector3(0f, 1.05f, -1.18f), new Vector3(1.4f, 0.12f, 0.35f), matDark, false);
            CreateBox("SpoilerPost_L", bodyParent, new Vector3(-0.45f, 0.82f, -1.15f), new Vector3(0.1f, 0.4f, 0.12f), matDark, false);
            CreateBox("SpoilerPost_R", bodyParent, new Vector3(0.45f, 0.82f, -1.15f), new Vector3(0.1f, 0.4f, 0.12f), matDark, false);

            GameObject stripL = CreateBox("DriftStrip_L", bodyParent, new Vector3(-0.5f, 0.52f, -1.26f), new Vector3(0.32f, 0.14f, 0.08f), matDriftStrip, false);
            GameObject stripR = CreateBox("DriftStrip_R", bodyParent, new Vector3(0.5f, 0.52f, -1.26f), new Vector3(0.32f, 0.14f, 0.08f), matDriftStrip, false);

            GameObject flPivot = new GameObject("WheelPivot_FL");
            flPivot.transform.SetParent(wheelParent, false);
            flPivot.transform.localPosition = new Vector3(-0.82f, 0.35f, 0.85f);
            GameObject wheelFL = CreateWheel("Wheel_FL", flPivot.transform, Vector3.zero, matWheel);

            GameObject frPivot = new GameObject("WheelPivot_FR");
            frPivot.transform.SetParent(wheelParent, false);
            frPivot.transform.localPosition = new Vector3(0.82f, 0.35f, 0.85f);
            GameObject wheelFR = CreateWheel("Wheel_FR", frPivot.transform, Vector3.zero, matWheel);

            GameObject wheelRL = CreateWheel("Wheel_RL", wheelParent, new Vector3(-0.86f, 0.38f, -0.85f), matWheel, 0.38f, 0.38f);
            GameObject wheelRR = CreateWheel("Wheel_RR", wheelParent, new Vector3(0.86f, 0.38f, -0.85f), matWheel, 0.38f, 0.38f);

            if (visuals != null)
            {
                SerializedObject visualsSo = new SerializedObject(visuals);
                visualsSo.FindProperty("kart").objectReferenceValue = controller;
                visualsSo.FindProperty("bodyPivot").objectReferenceValue = bodyParent;
                SetObjectArray(visualsSo.FindProperty("frontWheelSteerPivots"), new Object[] { flPivot.transform, frPivot.transform });
                SetObjectArray(visualsSo.FindProperty("wheelMeshes"), new Object[] { wheelFL.transform, wheelFR.transform, wheelRL.transform, wheelRR.transform });
                SetObjectArray(visualsSo.FindProperty("driftIndicatorRenderers"), new Object[] { stripL.GetComponent<Renderer>(), stripR.GetComponent<Renderer>() });
                visualsSo.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void WireWeapon(Weapon weapon, WeaponData data, string prefabPropName, Object prefab, GameObject explosionPrefab)
        {
            SerializedObject so = new SerializedObject(weapon);
            so.FindProperty("data").objectReferenceValue = data;
            so.FindProperty(prefabPropName).objectReferenceValue = prefab;
            SerializedProperty expProp = so.FindProperty("explosionPrefab");
            if (expProp != null) expProp.objectReferenceValue = explosionPrefab;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static GameObject CreateExplosionPrefab(Material mat)
        {
            string path = $"{PrefabsFolder}/ExplosionPrefab.prefab";
            GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null) return existing;

            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "ExplosionPrefab";
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.GetComponent<Renderer>().sharedMaterial = mat;
            go.AddComponent<ExplosionVisual>();

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return saved;
        }

        private static Projectile CreateProjectilePrefab(string prefabName, Vector3 scale, Material mat)
        {
            string path = $"{PrefabsFolder}/{prefabName}.prefab";
            GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null) return existing.GetComponent<Projectile>();

            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = prefabName;
            go.layer = LayerProjectile;
            go.transform.localScale = scale;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.GetComponent<Renderer>().sharedMaterial = mat;
            go.AddComponent<Projectile>();

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return saved.GetComponent<Projectile>();
        }

        private static LandMine CreateMinePrefab(Material matBase, Material matBeacon)
        {
            string path = $"{PrefabsFolder}/MinePrefab.prefab";
            GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null) return existing.GetComponent<LandMine>();

            GameObject go = new GameObject("MinePrefab");
            go.layer = LayerMine;

            GameObject baseCyl = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            baseCyl.name = "Base";
            baseCyl.layer = LayerMine;
            baseCyl.transform.SetParent(go.transform, false);
            baseCyl.transform.localScale = new Vector3(0.95f, 0.14f, 0.95f);
            baseCyl.GetComponent<Renderer>().sharedMaterial = matBase;
            Object.DestroyImmediate(baseCyl.GetComponent<Collider>());

            GameObject beacon = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            beacon.name = "Beacon";
            beacon.layer = LayerMine;
            beacon.transform.SetParent(go.transform, false);
            beacon.transform.localPosition = new Vector3(0f, 0.18f, 0f);
            beacon.transform.localScale = new Vector3(0.32f, 0.2f, 0.32f);
            beacon.GetComponent<Renderer>().sharedMaterial = matBeacon;
            Object.DestroyImmediate(beacon.GetComponent<Collider>());

            LandMine mine = go.AddComponent<LandMine>();
            SerializedObject so = new SerializedObject(mine);
            so.FindProperty("lightRenderer").objectReferenceValue = beacon.GetComponent<Renderer>();
            so.ApplyModifiedPropertiesWithoutUndo();

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return saved.GetComponent<LandMine>();
        }

        private static WeaponData GetOrCreateWeaponData(
            string assetName,
            string displayName,
            int maxAmmo,
            float fireRate,
            bool holdToFire,
            float damage,
            float speed,
            float blastRadius,
            float armDelay,
            float lifetime)
        {
            string path = $"{WeaponDataFolder}/{assetName}.asset";
            WeaponData existing = AssetDatabase.LoadAssetAtPath<WeaponData>(path);
            if (existing != null) return existing;

            WeaponData data = ScriptableObject.CreateInstance<WeaponData>();
            data.weaponName = displayName;
            data.maxAmmo = maxAmmo;
            data.fireRate = fireRate;
            data.holdToFire = holdToFire;
            data.damage = damage;
            data.projectileSpeed = speed;
            data.blastRadius = blastRadius;
            data.armDelay = armDelay;
            data.lifetime = lifetime;

            AssetDatabase.CreateAsset(data, path);
            return data;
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

        private static void CreateWall(string name, Transform parent, Vector3 pos, Vector3 scale, Material matWall, Material matTrim)
        {
            GameObject wall = CreateBox(name, parent, pos, scale, matWall);
            Vector3 trimScale = new Vector3(scale.x + 0.05f, 0.35f, scale.z + 0.05f);
            CreateBox(name + "_Trim", wall.transform, new Vector3(0f, -0.2f, 0f), new Vector3(trimScale.x / scale.x, 0.1f, trimScale.z / scale.z), matTrim, false);
        }

        private static GameObject CreateBox(string name, Transform parent, Vector3 localPos, Vector3 localScale, Material mat, bool keepCollider = true)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            if (!keepCollider) Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        private static GameObject CreateWheel(string name, Transform parent, Vector3 localPos, Material mat, float radius = 0.35f, float width = 0.3f)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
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

        private static void EnsureLayer(int layerIndex, string layerName)
        {
            SerializedObject tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            SerializedProperty layers = tagManager.FindProperty("layers");
            if (layerIndex < 0 || layerIndex >= layers.arraySize) return;

            SerializedProperty slot = layers.GetArrayElementAtIndex(layerIndex);
            if (string.IsNullOrEmpty(slot.stringValue))
            {
                slot.stringValue = layerName;
                tagManager.ApplyModifiedProperties();
            }
        }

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
