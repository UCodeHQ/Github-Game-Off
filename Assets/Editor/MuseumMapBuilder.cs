using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.AI;
using System.Collections.Generic;

public static class MuseumMapBuilder
{
    private const string ScenePath = "Assets/Scenes/arcysscene.unity";
    private const string ModelPath = "Assets/Models/Museum/Museum.fbx";
    private const string GlassPath = "Assets/Models/Museum/Museum Glass.mat";
    private const string SetupName = "Heist Crew and Props";
    private static readonly string[] Officers = { "Patrol Officer", "Traffic Officer", "Tactical Officer", "Court Officer", "Collection Officer" };

    [MenuItem("MuseumShift/Build Museum Map")]
    public static void Build()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath)
            throw new InvalidOperationException("Open " + ScenePath + " first.");
        GameObject setup = scene.GetRootGameObjects().FirstOrDefault(root => root.name == SetupName)
                           ?? throw new InvalidOperationException(SetupName + " was not found.");

        ConfigureImport();
        Transform old = setup.transform.Find("Museum");
        if (old)
            Undo.DestroyObjectImmediate(old.gameObject);

        var museum = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath), setup.transform);
        PrefabUtility.UnpackPrefabInstance(museum, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        Undo.RegisterCreatedObjectUndo(museum, "Build Museum Map");
        museum.name = "Museum";
        museum.transform.localPosition = Vector3.zero;
        museum.transform.rotation = Quaternion.Euler(0f, 180f, 0f) * museum.transform.rotation;
        Transform thiefSpawn = Find(museum.transform, "Spawn_The Thief");
        museum.transform.position -= new Vector3(thiefSpawn.position.x, 0f, thiefSpawn.position.z) - setup.transform.position;
        Physics.SyncTransforms();

        foreach (string retired in new[] { "Ground", "Prop Bench" })
        {
            Transform part = setup.transform.Find(retired);
            if (part)
                Undo.DestroyObjectImmediate(part.gameObject);
        }

        ClearEastWalkways(museum.transform);
        PlaceCrew(setup.transform, museum.transform);
        PlaceProps(setup.transform, museum.transform);
        BuildKeycard(setup.transform, museum.transform);
        BuildDoors(museum.transform);
        ApplyGlass(museum.transform);
        LightInterior(setup.transform, museum.transform);
        BuildHeist(setup.transform, museum.transform);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("Museum map built.");
    }

    public static void ClearEastWalkways(Transform museum)
    {
        // Keep the door swings and the service route clear.
        string[] clutter = {
            "Washroom Sinks", "Washroom Stalls", "Washroom Plant",
            "Gem Case Emerald", "Gem Case Ruby", "Gem Case Sapphire",
            "Gallery A Bench", "Statue East", "Corridor Shelf", "Corridor Trash",
            "History Bench", "Storage Shelf"
        };
        foreach (var part in museum.GetComponentsInChildren<Transform>(true))
            if (clutter.Contains(part.name))
                UnityEngine.Object.DestroyImmediate(part.gameObject);
    }

    private static void ConfigureImport()
    {
        var importer = (ModelImporter)AssetImporter.GetAtPath(ModelPath)
                       ?? throw new InvalidOperationException("Museum model was not found at " + ModelPath);
        if (importer.addCollider && !importer.bakeAxisConversion && !importer.importAnimation && !importer.importCameras &&
            !importer.importLights)
            return;
        importer.addCollider = true;
        importer.bakeAxisConversion = false;
        importer.importAnimation = false;
        importer.importCameras = false;
        importer.importLights = false;
        importer.SaveAndReimport();
    }

    private static void PlaceCrew(Transform setup, Transform museum)
    {
        Transform thief = setup.GetComponentInChildren<PlayerCarry>().transform;
        Vector3 start = Find(museum, "Parking Start").position;
        Vector3 inside = Find(museum, "Spawn_Patrol Officer").position;
        Undo.RecordObject(thief, "Build Museum Map");
        thief.position = start + Vector3.up * 0.05f;
        Vector3 facing = Vector3.ProjectOnPlane(inside - start, Vector3.up);
        float yaw = Mathf.Round(Quaternion.LookRotation(facing).eulerAngles.y / 90f) * 90f;
        thief.rotation = Quaternion.Euler(0f, yaw, 0f);

        foreach (string name in Officers)
        {
            Transform officer = setup.Find(name);
            if (!officer)
            {
                var source = setup.Find(name == "Court Officer" ? "Patrol Officer" : "Traffic Officer");
                officer = UnityEngine.Object.Instantiate(source, setup);
                officer.name = name;
                Undo.RegisterCreatedObjectUndo(officer.gameObject, "Place officer");
            }
            Undo.RecordObject(officer, "Build Museum Map");
            Vector3 spawn = Find(museum, "Spawn_" + name).position;
            officer.position = new Vector3(spawn.x, officer.position.y, spawn.z);
            var skin = officer.GetComponentInChildren<SkinnedMeshRenderer>();
            if (skin)
                officer.position += Vector3.up * (spawn.y - skin.bounds.min.y);
            var route = officer.GetComponent<PatrolRoute>();
            if (!route)
                route = Undo.AddComponent<PatrolRoute>(officer.gameObject);
            route.points = museum.GetComponentsInChildren<Transform>(true)
                .Where(child => child.name.StartsWith("Route_" + name + "_"))
                .OrderBy(child => child.name)
                .Select(child => child.position)
                .ToArray();
            route.speed = name == "Tactical Officer" ? 1.5f : 1.35f;
            EditorUtility.SetDirty(route);
        }
    }

    private static void PlaceProps(Transform setup, Transform museum)
    {
        foreach (CarryItem item in setup.GetComponentsInChildren<CarryItem>(true))
        {
            Transform spot = museum.GetComponentsInChildren<Transform>(true).FirstOrDefault(child => child.name == "Place_" + item.name);
            if (!spot)
                continue;
            var shape = item.GetComponent<BoxCollider>();
            Undo.RecordObject(item.transform, "Build Museum Map");
            item.transform.rotation = Quaternion.identity;
            Vector3 lift = Vector3.up * (shape.center.y - shape.size.y * 0.5f) * item.transform.lossyScale.y;
            item.transform.position = spot.position - lift + Vector3.up * 0.01f;
        }
    }

    private static void BuildKeycard(Transform setup, Transform museum)
    {
        Transform existing = setup.Cast<Transform>().FirstOrDefault(child => child.name == "Keycard" && child.GetComponent<CarryItem>());
        if (existing)
            Undo.DestroyObjectImmediate(existing.gameObject);

        Transform mesh = Find(museum, "Keycard");
        var card = new GameObject("Keycard");
        Undo.RegisterCreatedObjectUndo(card, "Build Museum Map");
        card.transform.SetParent(setup, false);
        card.transform.position = mesh.position;
        foreach (var collider in mesh.GetComponentsInChildren<Collider>(true))
            UnityEngine.Object.DestroyImmediate(collider);
        mesh.SetParent(card.transform, true);
        Bounds bounds = mesh.GetComponent<Renderer>().bounds;
        var shape = card.AddComponent<BoxCollider>();
        shape.center = card.transform.InverseTransformPoint(bounds.center);
        shape.size = Vector3.Max(bounds.size, new Vector3(0.02f, 0.008f, 0.02f));
        card.AddComponent<Rigidbody>().mass = 0.05f;
        card.AddComponent<CarryItem>();
        card.AddComponent<Keycard>();
        card.SetActive(false);
    }

    private static void BuildDoors(Transform museum)
    {
        foreach (Transform leaf in museum.GetComponentsInChildren<Transform>(true).Where(child => child.name.StartsWith("DoorLeaf_")).ToArray())
        {
            string[] parts = leaf.name.Split(new[] { '_' }, 3);
            bool locked = parts[1] == "Key";
            string label = parts[2];
            var root = new GameObject("Door " + label);
            root.transform.SetParent(leaf.parent, false);
            root.transform.SetPositionAndRotation(leaf.position, Quaternion.identity);
            var hinge = new GameObject("Hinge");
            hinge.transform.SetParent(root.transform, false);
            hinge.transform.position = leaf.position;
            leaf.SetParent(hinge.transform, true);
            foreach (var mesh in leaf.GetComponentsInChildren<MeshCollider>())
                UnityEngine.Object.DestroyImmediate(mesh);
            var panel = leaf.gameObject.AddComponent<BoxCollider>();
            var bounds = leaf.GetComponent<MeshFilter>().sharedMesh.bounds;
            panel.center = bounds.center;
            panel.size = bounds.size;
            var body = hinge.AddComponent<Rigidbody>();
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.isKinematic = true;
            body.useGravity = false;

            var door = root.AddComponent<Door>();
            door.hinge = hinge.transform;
            door.openAngle = 90f;
            door.staffEntry = label == "Staff Entry";
            door.requiresKeycard = locked;
            door.closeAfter = locked ? 5f : 8f;
            Transform reader = museum.GetComponentsInChildren<Transform>(true).FirstOrDefault(child => child.name == "Reader_" + label);
            if (reader)
            {
                reader.SetParent(root.transform, true);
                var target = reader.gameObject.AddComponent<BoxCollider>();
                Bounds readerBounds = reader.GetComponent<Renderer>().bounds;
                target.center = reader.InverseTransformPoint(readerBounds.center);
                target.size = reader.InverseTransformVector(new Vector3(0.36f, 0.5f, 0.36f));
                target.size = new Vector3(Mathf.Abs(target.size.x), Mathf.Abs(target.size.y), Mathf.Abs(target.size.z));
                Transform lamp = reader.GetComponentsInChildren<Transform>(true).FirstOrDefault(child => child.name == "ReaderLight_" + label);
                if (lamp)
                    door.statusLight = lamp.GetComponent<Renderer>();
            }
        }
    }

    private static void BuildHeist(Transform setup, Transform museum)
    {
        Door left = Find(museum, "Door Entrance Left").GetComponent<Door>();
        Door right = Find(museum, "Door Entrance Right").GetComponent<Door>();
        left.otherLeaf = right;
        right.otherLeaf = left;

        var player = setup.GetComponentInChildren<PlayerCarry>();
        var heist = player.GetComponent<MuseumHeist>();
        if (!heist)
            heist = Undo.AddComponent<MuseumHeist>(player.gameObject);
        heist.portrait = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Models/Museum/Janitor.png");
        heist.janitor = Find(museum, "Janitor");
        heist.head = Find(heist.janitor, "Janitor Head");
        heist.arm = Find(heist.janitor, "Janitor Sleeve 1");
        heist.van = Find(museum, "Getaway Van");
        heist.cargo = Enumerable.Range(1, 5).Select(i => Find(heist.van, "Van cargo " + i)).ToArray();
        foreach (var shape in heist.van.GetComponentsInChildren<Collider>())
            UnityEngine.Object.DestroyImmediate(shape);
        var vanShape = heist.van.gameObject.AddComponent<BoxCollider>();
        var vanBounds = heist.van.GetComponent<MeshFilter>().sharedMesh.bounds;
        vanShape.center = vanBounds.center;
        vanShape.size = vanBounds.size;
        heist.staffDoor = Find(museum, "Door Staff Entry").GetComponent<Door>();
        heist.arrivals = new[] {Find(museum, "Police Arrival A"), Find(museum, "Police Arrival B")};
        heist.restrictedMin = Find(museum, "North Wing Restricted").position;
        heist.restrictedMax = Find(museum, "North Wing Far Corner").position;
        heist.treasures = new[] {"North print 01", "North print 05", "North print 08", "Moon Dial", "Amber Figurine"}
            .Select(name => Find(museum, name)).ToArray();
        heist.bag = Find(museum, "Courier duffel");
        var nav = new List<NavMeshBuildSource>();
        foreach (var mesh in museum.GetComponentsInChildren<MeshFilter>())
        {
            if (!mesh.sharedMesh || mesh.GetComponentInParent<Door>() || mesh.name.StartsWith("City block") ||
                mesh.name.StartsWith("North print"))
                continue;
            nav.Add(new NavMeshBuildSource {shape = NavMeshBuildSourceShape.Mesh, sourceObject = mesh.sharedMesh,
                transform = mesh.transform.localToWorldMatrix});
        }
        var settings = NavMesh.GetSettingsByID(0);
        settings.agentRadius = 0.38f;
        settings.agentClimb = 0.24f;
        settings.overrideVoxelSize = true;
        settings.voxelSize = 0.085f;
        var data = NavMeshBuilder.BuildNavMeshData(settings, nav, new Bounds(museum.position + new Vector3(22f, 0f, 1f),
            new Vector3(180f, 6f, 170f)), Vector3.zero, Quaternion.identity);
        if (!data)
            throw new InvalidOperationException("Could not bake museum routes.");
        const string path = "Assets/Models/Museum/Police Routes.asset";
        var saved = AssetDatabase.LoadAssetAtPath<NavMeshData>(path);
        if (saved)
        {
            EditorUtility.CopySerialized(data, saved);
            UnityEngine.Object.DestroyImmediate(data);
            EditorUtility.SetDirty(saved);
        }
        else
        {
            saved = data;
            AssetDatabase.CreateAsset(saved, path);
        }
        heist.routes = saved;
        EditorUtility.SetDirty(heist);
        foreach (var mesh in museum.GetComponentsInChildren<Renderer>().Where(mesh => mesh.name == "Security Desk"))
            {
                var slots = mesh.sharedMaterials;
                for (int i = 0; i < slots.Length; i++)
                    if (slots[i] && slots[i].name == "Museum-screen")
                    {
                        const string screenPath = "Assets/Models/Museum/Monitor.mat";
                        var screen = AssetDatabase.LoadAssetAtPath<Material>(screenPath);
                        if (!screen)
                        {
                            screen = new Material(slots[i]);
                            screen.EnableKeyword("_EMISSION");
                            screen.SetColor("_EmissionColor", new Color(0.08f, 0.56f, 0.82f));
                            AssetDatabase.CreateAsset(screen, screenPath);
                        }
                        slots[i] = screen;
                    }
                mesh.sharedMaterials = slots;
            }
        AssetDatabase.SaveAssets();
    }

    private static void ApplyGlass(Transform museum)
    {
        var glass = AssetDatabase.LoadAssetAtPath<Material>(GlassPath);
        if (!glass)
        {
            glass = new Material(Shader.Find("Standard")) { name = "Museum Glass" };
            glass.SetFloat("_Mode", 2f);
            glass.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            glass.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            glass.SetInt("_ZWrite", 0);
            glass.DisableKeyword("_ALPHATEST_ON");
            glass.EnableKeyword("_ALPHABLEND_ON");
            glass.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            glass.renderQueue = 3000;
            glass.color = new Color(0.72f, 0.9f, 0.97f, 0.2f);
            glass.SetFloat("_Glossiness", 0.92f);
            AssetDatabase.CreateAsset(glass, GlassPath);
        }

        foreach (Renderer renderer in museum.GetComponentsInChildren<Renderer>(true))
        {
            Material[] slots = renderer.sharedMaterials;
            bool changed = false;
            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i] && slots[i].name.StartsWith("Museum-glass"))
                {
                    slots[i] = glass;
                    changed = true;
                }
            }
            if (changed)
                renderer.sharedMaterials = slots;
        }
    }

    private static void LightInterior(Transform setup, Transform museum)
    {
        var holder = new GameObject("Interior Lights").transform;
        holder.SetParent(museum, false);
        foreach (Transform spot in museum.GetComponentsInChildren<Transform>(true).Where(child => child.name.StartsWith("Light_")).ToArray())
        {
            var lamp = new GameObject("Lamp " + spot.name.Substring(6)).AddComponent<Light>();
            lamp.transform.SetParent(holder, false);
            lamp.transform.position = spot.position;
            lamp.type = LightType.Point;
            lamp.range = 8f;
            lamp.intensity = 1.35f;
            lamp.color = new Color(1f, 0.93f, 0.82f);
            lamp.shadows = LightShadows.None;
            lamp.renderMode = LightRenderMode.ForcePixel;
        }

        Transform skull = Find(museum, "Spot_Skull");
        var beam = new GameObject("Skull Spotlight").AddComponent<Light>();
        beam.transform.SetParent(holder, false);
        beam.transform.SetPositionAndRotation(skull.position, Quaternion.LookRotation(Vector3.down, Vector3.forward));
        beam.type = LightType.Spot;
        beam.spotAngle = 42f;
        beam.range = 9f;
        beam.intensity = 3.2f;
        beam.color = new Color(1f, 0.92f, 0.78f);
        beam.shadows = LightShadows.Soft;
        beam.renderMode = LightRenderMode.ForcePixel;

        Transform skylight = Find(museum, "Museum Skylight");
        skylight.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        foreach (var collider in skylight.GetComponents<Collider>())
            UnityEngine.Object.DestroyImmediate(collider);
        Find(museum, "Ceiling Lamps").GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        foreach (Light sun in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Where(light => light.type == LightType.Directional))
        {
            Undo.RecordObject(sun, "Build Museum Map");
            sun.shadows = LightShadows.Soft;
        }

        Camera view = setup.GetComponentInChildren<PlayerCarry>().view.GetComponent<Camera>();
        Undo.RecordObject(view, "Build Museum Map");
        view.renderingPath = RenderingPath.DeferredShading;
        view.allowMSAA = false;
    }

    private static Transform Find(Transform root, string name)
    {
        return root.GetComponentsInChildren<Transform>(true).FirstOrDefault(child => child.name == name)
               ?? throw new InvalidOperationException(name + " was not found in " + root.name);
    }
}
