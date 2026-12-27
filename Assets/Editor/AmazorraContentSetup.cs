using System.IO;
using Incremental.Backend.Definitions;
using Incremental.Backend.Host;
using Incremental.Frontend.Gameplay;
using Mirror;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

[InitializeOnLoad]
public static class AmazorraContentSetup
{
    private const string SetupDoneKey = "AmazorraContentSetup.Done.v3";
    private static int autoSetupAttempts;

    static AmazorraContentSetup()
    {
        EditorApplication.delayCall += TryAutoSetup;
    }

    private static void TryAutoSetup()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            EditorApplication.delayCall += TryAutoSetup;
            return;
        }

        if (!AreGameplayScriptsReady())
        {
            if (autoSetupAttempts++ < 30)
            {
                EditorApplication.delayCall += TryAutoSetup;
                return;
            }

            Debug.LogWarning(
                "[Amazorra] Se omite el setup automático porque los scripts de gameplay todavía no están listos.");
            return;
        }

        autoSetupAttempts = 0;
        var catalog = AssetDatabase.LoadAssetAtPath<AmazorraCatalog>(
            "Assets/ScriptableObjects/Amazorra/AmazorraCatalog.asset");
        if (EditorPrefs.GetBool(SetupDoneKey, false) && catalog != null)
            return;

        var restoredPlayablePrefabs = RestorePlayablePrefabs();
        if (!restoredPlayablePrefabs)
            return;

        if (catalog != null)
        {
            EditorPrefs.SetBool(SetupDoneKey, true);
            return;
        }

        if (Run())
            EditorPrefs.SetBool(SetupDoneKey, true);
    }

    private static bool RestorePlayablePrefabs()
    {
        var playerReady = WirePlayerPrefab();
        var trashReady = WireTrashPilePrefab();
        AssetDatabase.SaveAssets();
        if (!playerReady || !trashReady)
        {
            Debug.LogError("[Amazorra] No se pudieron restaurar los prefabs jugables.");
            return false;
        }

        Debug.Log("[Amazorra] Prefabs de Player y TrashPile verificados, incluido el movimiento.");
        return true;
    }

    private static bool AreGameplayScriptsReady()
    {
        return ScriptTypeReady<PlayerMovement>() &&
               ScriptTypeReady<PlayerTrashInventoryNetworkBehaviour>() &&
               ScriptTypeReady<PlayerRobotNetworkBehaviour>() &&
               ScriptTypeReady<TrashPileNetworkBehaviour>() &&
               ScriptTypeReady<WorldInteractable>();
    }

    private static bool ScriptTypeReady<T>() where T : Component
    {
        var script = AssetDatabase.FindAssets(typeof(T).Name + " t:MonoScript");
        foreach (var guid in script)
        {
            var monoScript = AssetDatabase.LoadAssetAtPath<MonoScript>(AssetDatabase.GUIDToAssetPath(guid));
            if (monoScript != null && monoScript.GetClass() == typeof(T))
                return true;
        }

        return false;
    }

    private const string CatalogFolder = "Assets/ScriptableObjects/Amazorra";
    private const string PrefabFolder = "Assets/Prefabs/Stations";
    private const string RobotPrefabFolder = "Assets/Prefabs/Robots";
    private const string TreePrefabFolder = "Assets/Prefabs/Trees";

    [MenuItem("Amazorra/Generar contenido y conexiones")]
    public static void RunFromMenu()
    {
        Run();
    }

    public static bool Run()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            Debug.LogWarning("[Amazorra] Espera a que Unity termine de compilar antes de generar contenido.");
            return false;
        }

        if (!AreGameplayScriptsReady())
        {
            Debug.LogError(
                "[Amazorra] No se pueden guardar prefabs: faltan scripts de gameplay compilados. " +
                "Revisa PlayerMovement, inventario, robot, TrashPile y WorldInteractable.");
            return false;
        }

        EnsureFolders();
        var catalog = CreateCatalogAssets();
        var helperPrefab = CreateHelperRobotPrefab();
        var treePrefab = CreateTreePrefab();
        CreateStationPrefabs();
        var playerReady = WirePlayerPrefab();
        var trashReady = WireTrashPilePrefab();
        WireMainMenu(catalog);
        WireGameplay(helperPrefab, treePrefab);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        if (!playerReady || !trashReady)
        {
            Debug.LogError("[Amazorra] El setup terminó, pero un prefab jugable no se pudo guardar.");
            return false;
        }

        Debug.Log("[Amazorra] Contenido generado y conexiones de Unity aplicadas.");
        return true;
    }

    private static void EnsureFolders()
    {
        CreateFolder("Assets/ScriptableObjects", "Amazorra");
        CreateFolder("Assets/Prefabs", "Stations");
        CreateFolder("Assets/Prefabs", "Robots");
        CreateFolder("Assets/Prefabs", "Trees");
        CreateFolder("Assets", "Editor");
    }

    private static void CreateFolder(string parent, string name)
    {
        var path = parent + "/" + name;
        if (!AssetDatabase.IsValidFolder(path))
            AssetDatabase.CreateFolder(parent, name);
    }

    private static AmazorraCatalog CreateCatalogAssets()
    {
        var catalogPath = CatalogFolder + "/AmazorraCatalog.asset";
        var existingCatalog = AssetDatabase.LoadAssetAtPath<AmazorraCatalog>(catalogPath);
        if (existingCatalog != null)
            return existingCatalog;

        var runtime = BuiltinCatalog.Create();
        SaveArray(runtime.Tools, CatalogFolder + "/Tools");
        SaveArray(runtime.Trees, CatalogFolder + "/Trees");
        SaveArray(runtime.Seeds, CatalogFolder + "/Seeds");
        SaveArray(runtime.Scraps, CatalogFolder + "/Scraps");
        SaveArray(runtime.Biomes, CatalogFolder + "/Biomes");
        SaveArray(runtime.ShopItems, CatalogFolder + "/Shop");
        SaveArray(runtime.RobotParts, CatalogFolder + "/RobotParts");
        SaveArray(runtime.Robots, CatalogFolder + "/Robots");
        SaveSingleton(runtime.TrashSpawn, CatalogFolder + "/TrashSpawnSettings.asset");
        SaveSingleton(runtime.Stations, CatalogFolder + "/StationSettings.asset");

        var catalog = ScriptableObject.CreateInstance<AmazorraCatalog>();
        catalog.ApplyRuntime(
            LoadAll<ToolDefinition>(CatalogFolder + "/Tools"),
            LoadAll<TreeDefinition>(CatalogFolder + "/Trees"),
            LoadAll<SeedDefinition>(CatalogFolder + "/Seeds"),
            LoadAll<ScrapDefinition>(CatalogFolder + "/Scraps"),
            LoadAll<BiomeDefinition>(CatalogFolder + "/Biomes"),
            LoadAll<ShopItemDefinition>(CatalogFolder + "/Shop"),
            LoadAll<RobotPartDefinition>(CatalogFolder + "/RobotParts"),
            LoadAll<RobotDefinition>(CatalogFolder + "/Robots"),
            AssetDatabase.LoadAssetAtPath<TrashSpawnSettings>(CatalogFolder + "/TrashSpawnSettings.asset"),
            AssetDatabase.LoadAssetAtPath<StationSettings>(CatalogFolder + "/StationSettings.asset"));
        AssetDatabase.CreateAsset(catalog, catalogPath);
        return catalog;
    }

    private static void SaveSingleton<T>(T item, string path) where T : ScriptableObject
    {
        if (item == null) return;
        if (AssetDatabase.LoadAssetAtPath<T>(path) != null) return;
        AssetDatabase.CreateAsset(item, path);
    }

    private static void SaveArray<T>(T[] items, string folder) where T : ScriptableObject
    {
        CreateFolder("Assets/ScriptableObjects/Amazorra", Path.GetFileName(folder));
        if (items == null) return;
        foreach (var item in items)
        {
            if (item == null) continue;
            var path = folder + "/" + item.name + ".asset";
            if (AssetDatabase.LoadAssetAtPath<T>(path) != null) continue;
            AssetDatabase.CreateAsset(item, path);
        }
    }

    private static T[] LoadAll<T>(string folder) where T : ScriptableObject
    {
        var guids = AssetDatabase.FindAssets("t:" + typeof(T).Name, new[] { folder });
        var list = new System.Collections.Generic.List<T>();
        foreach (var guid in guids)
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid));
            if (asset != null) list.Add(asset);
        }

        return list.ToArray();
    }

    private static GameObject CreateStationPrefab(string name, System.Type stationType, Color color, Vector3 scale)
    {
        var path = PrefabFolder + "/" + name + ".prefab";
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (existing != null)
        {
            AssignMirrorAssetId(existing);
            return existing;
        }

        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.localScale = scale;
        var renderer = go.GetComponent<MeshRenderer>();
        if (renderer != null)
        {
            var material = new Material(Shader.Find("Standard"));
            material.color = color;
            renderer.sharedMaterial = material;
        }

        go.AddComponent<NetworkIdentity>();
        var interactable = go.AddComponent<WorldInteractable>();
        var prompt = interactable.GetType().GetField("prompt",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        prompt?.SetValue(interactable, "[E] " + name);
        go.AddComponent(stationType);

        var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
        AssignMirrorAssetId(prefab);
        return prefab;
    }

    private static void CreateStationPrefabs()
    {
        CreateStationPrefab("Workshop", typeof(WorkshopStationNetworkBehaviour), new Color(0.55f, 0.4f, 0.2f), new Vector3(1.6f, 1.4f, 1.6f));
        CreateStationPrefab("Shop", typeof(ShopStationNetworkBehaviour), new Color(0.2f, 0.55f, 0.3f), new Vector3(1.6f, 1.4f, 1.6f));
        CreateStationPrefab("RechargeStation", typeof(RechargeStationNetworkBehaviour), new Color(0.2f, 0.45f, 0.75f), new Vector3(1.3f, 1.6f, 1.3f));
        CreateStationPrefab("UpgradeStation", typeof(UpgradeStationNetworkBehaviour), new Color(0.7f, 0.55f, 0.15f), new Vector3(1.4f, 1.5f, 1.4f));
    }

    private static GameObject CreateHelperRobotPrefab()
    {
        var path = RobotPrefabFolder + "/HelperRobot.prefab";
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (existing != null)
        {
            AssignMirrorAssetId(existing);
            return existing;
        }

        var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        go.name = "HelperRobot";
        go.transform.localScale = new Vector3(0.7f, 0.7f, 0.7f);
        go.AddComponent<NetworkIdentity>();
        go.AddComponent<NetworkTransformReliable>();
        go.AddComponent<HelperRobotNetworkBehaviour>();
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
        AssignMirrorAssetId(prefab);
        return prefab;
    }

    private static GameObject CreateTreePrefab()
    {
        var path = TreePrefabFolder + "/PlantedTree.prefab";
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (existing != null)
        {
            AssignMirrorAssetId(existing);
            return existing;
        }

        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = "PlantedTree";
        go.transform.localScale = new Vector3(0.35f, 0.8f, 0.35f);
        var renderer = go.GetComponent<MeshRenderer>();
        if (renderer != null)
        {
            var material = new Material(Shader.Find("Standard"));
            material.color = new Color(0.18f, 0.45f, 0.2f);
            renderer.sharedMaterial = material;
        }

        go.AddComponent<NetworkIdentity>();
        go.AddComponent<PlantedTreeNetworkBehaviour>();
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
        AssignMirrorAssetId(prefab);
        return prefab;
    }

    private static bool WirePlayerPrefab()
    {
        var path = "Assets/Prefabs/Player/Player.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            RemoveMissingScripts(root);
            EnsureComponent<CharacterController>(root);
            EnsureComponent<NetworkIdentity>(root);
            EnsureComponent<NetworkTransformReliable>(root);
            EnsureComponent<PlayerMovement>(root);
            EnsureComponent<PlayerTrashInventoryNetworkBehaviour>(root);
            EnsureComponent<PlayerRobotNetworkBehaviour>(root);

            if (!CanSavePrefab(root, path))
                return false;

            PrefabUtility.SaveAsPrefabAsset(root, path);
            return root.GetComponent<PlayerMovement>() != null;
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static bool WireTrashPilePrefab()
    {
        var path = "Assets/Prefabs/Environment/TrashPileTest.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            RemoveMissingScripts(root);
            EnsureComponent<NetworkIdentity>(root);
            EnsureComponent<WorldInteractable>(root);
            EnsureComponent<TrashPileNetworkBehaviour>(root);
            AssignMirrorAssetId(root);

            if (!CanSavePrefab(root, path))
                return false;

            PrefabUtility.SaveAsPrefabAsset(root, path);
            return true;
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static T EnsureComponent<T>(GameObject root) where T : Component
    {
        var component = root.GetComponent<T>();
        return component != null ? component : root.AddComponent<T>();
    }

    private static void RemoveMissingScripts(GameObject root)
    {
        var missingCount = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(root);
        if (missingCount <= 0)
            return;

        Debug.LogWarning(
            $"[Amazorra] '{root.name}' tenía {missingCount} script(s) faltante(s). Se restauran los componentes necesarios.");
        GameObjectUtility.RemoveMonoBehavioursWithMissingScript(root);
    }

    private static bool CanSavePrefab(GameObject root, string path)
    {
        var missingCount = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(root);
        if (missingCount <= 0)
            return true;

        Debug.LogError(
            $"[Amazorra] No se guarda '{path}' porque todavía tiene {missingCount} script(s) faltante(s).");
        return false;
    }

    private static void WireMainMenu(AmazorraCatalog catalog)
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity");
        var host = Object.FindFirstObjectByType<GameBackendHost>();
        if (host != null)
        {
            var so = new SerializedObject(host);
            so.FindProperty("catalog").objectReferenceValue = catalog;
            so.FindProperty("useBuiltinIfMissing").boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        var networkManager = Object.FindFirstObjectByType<NetworkManager>();
        if (networkManager != null)
        {
            AddSpawnPrefab(networkManager, "Assets/Prefabs/Robots/HelperRobot.prefab");
            AddSpawnPrefab(networkManager, "Assets/Prefabs/Trees/PlantedTree.prefab");
            AddSpawnPrefab(networkManager, "Assets/Prefabs/Environment/TrashPileTest.prefab");
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private static void WireGameplay(GameObject helperPrefab, GameObject treePrefab)
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/Gameplay.unity");
        var registry = Object.FindFirstObjectByType<GameplayPrefabRegistry>();
        if (registry == null)
        {
            var go = new GameObject("GameplayPrefabRegistry");
            registry = go.AddComponent<GameplayPrefabRegistry>();
        }

        var registrySo = new SerializedObject(registry);
        registrySo.FindProperty("helperRobotPrefab").objectReferenceValue = helperPrefab;
        registrySo.FindProperty("plantedTreePrefab").objectReferenceValue = treePrefab;
        registrySo.ApplyModifiedPropertiesWithoutUndo();

        PlaceStation("Workshop", new Vector3(-16f, 0.7f, 18f));
        PlaceStation("Shop", new Vector3(-20f, 0.7f, 26f));
        PlaceStation("RechargeStation", new Vector3(-12f, 0.8f, 22f));
        PlaceStation("UpgradeStation", new Vector3(-24f, 0.75f, 22f));

        var farmer = GameObject.Find("Farmer");
        if (farmer != null && farmer.GetComponent<ShopStationNetworkBehaviour>() == null)
            farmer.AddComponent<ShopStationNetworkBehaviour>();

        var soil = Object.FindFirstObjectByType<SoilAreaTrashSpawner>();
        if (soil != null)
        {
            var soilSo = new SerializedObject(soil);
            soilSo.FindProperty("useRandomBatches").boolValue = true;
            soilSo.FindProperty("spawnSettings").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<TrashSpawnSettings>(CatalogFolder + "/TrashSpawnSettings.asset");
            soilSo.ApplyModifiedPropertiesWithoutUndo();
        }

        WireStationMenu();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private static void PlaceStation(string prefabName, Vector3 position)
    {
        if (GameObject.Find(prefabName) != null)
            return;

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabFolder + "/" + prefabName + ".prefab");
        if (prefab == null) return;
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        instance.name = prefabName;
        instance.transform.position = position;
    }

    private static void WireStationMenu()
    {
        var ui = GameObject.Find("GameplayUI");
        if (ui == null) return;

        var menu = ui.GetComponent<StationMenuController>();
        if (menu == null)
            menu = ui.AddComponent<StationMenuController>();

        var panel = ui.transform.Find("StationMenuPanel");
        GameObject panelObject;
        if (panel == null)
        {
            panelObject = new GameObject("StationMenuPanel", typeof(RectTransform), typeof(Image));
            panelObject.transform.SetParent(ui.transform, false);
            var rect = panelObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(520f, 280f);
            panelObject.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.78f);
            CreateText(panelObject.transform, "StationTitle", new Vector2(0f, 100f), 28);
            CreateText(panelObject.transform, "StationBody", new Vector2(0f, 10f), 20);
            CreateText(panelObject.transform, "StationHint", new Vector2(0f, -100f), 16);
        }
        else
        {
            panelObject = panel.gameObject;
        }

        var menuSo = new SerializedObject(menu);
        menuSo.FindProperty("menuPanel").objectReferenceValue = panelObject;
        menuSo.FindProperty("titleText").objectReferenceValue = panelObject.transform.Find("StationTitle")?.GetComponent<TMP_Text>();
        menuSo.FindProperty("bodyText").objectReferenceValue = panelObject.transform.Find("StationBody")?.GetComponent<TMP_Text>();
        menuSo.FindProperty("hintText").objectReferenceValue = panelObject.transform.Find("StationHint")?.GetComponent<TMP_Text>();
        menuSo.ApplyModifiedPropertiesWithoutUndo();
        panelObject.SetActive(false);

        var prompt = ui.GetComponent<PlayerInteractionPromptController>();
        if (prompt != null)
        {
            var promptSo = new SerializedObject(prompt);
            promptSo.FindProperty("stationMenu").objectReferenceValue = menu;
            promptSo.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    private static void CreateText(Transform parent, string name, Vector2 position, int size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rect = go.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(480f, 80f);
        rect.anchoredPosition = position;
        var text = go.AddComponent<TextMeshProUGUI>();
        text.fontSize = size;
        text.alignment = TextAlignmentOptions.Center;
        text.color = Color.white;
        text.text = name;
    }

    private static void AddSpawnPrefab(NetworkManager networkManager, string path)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null) return;
        if (!networkManager.spawnPrefabs.Contains(prefab))
            networkManager.spawnPrefabs.Add(prefab);
        EditorUtility.SetDirty(networkManager);
    }

    private static void AssignMirrorAssetId(GameObject prefab)
    {
        if (prefab == null) return;
        var identity = prefab.GetComponent<NetworkIdentity>();
        if (identity == null) return;

        var method = typeof(NetworkIdentity).GetMethod(
            "AssignAssetID",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic,
            null,
            new[] { typeof(GameObject) },
            null);
        method?.Invoke(identity, new object[] { prefab });

        if (identity.assetId == 0)
        {
            var so = new SerializedObject(identity);
            var assetId = so.FindProperty("_assetId");
            if (assetId != null)
            {
                var guid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(prefab));
                var generated = (uint)System.Math.Abs(guid.GetHashCode());
                assetId.longValue = generated == 0 ? 123456789u : generated;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        EditorUtility.SetDirty(prefab);
    }
}
