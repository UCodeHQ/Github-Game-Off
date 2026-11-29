using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public static class ArcyssceneSetup
{
    private const string ScenePath = "Assets/Scenes/arcysscene.unity";
    private const string ModelFolder = "Assets/Models/Heist/";
    private const string SetupName = "Heist Crew and Props";
    private static readonly string[] Crew = { "The Thief", "Patrol Officer", "Traffic Officer", "Tactical Officer" };
    private static readonly string[] Props =
    {
        "AR Rifle", "Pistol", "Lockpick", "Broom", "Flashlight", "Fire Extinguisher", "Throwable Bottle"
    };

    [MenuItem("MuseumShift/Set Up Arcysscene")]
    private static void SetUp()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath)
        {
            EditorUtility.DisplayDialog("Set Up Arcysscene", "Open Assets/Scenes/arcysscene.unity first.", "OK");
            return;
        }

        GameObject[] roots = scene.GetRootGameObjects();
        GameObject existing = roots.FirstOrDefault(root => root.name == SetupName);
        if (existing)
        {
            var currentPlayer = existing.GetComponentInChildren<PlayerCarry>();
            if (currentPlayer && !currentPlayer.GetComponent<FirstPersonCrew>())
            {
                Undo.AddComponent<FirstPersonCrew>(currentPlayer.gameObject);
                EditorSceneManager.MarkSceneDirty(scene);
            }
            return;
        }

        Undo.IncrementCurrentGroup();
        int undo = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName(SetupName);

        try
        {
            var setup = new GameObject(SetupName);
            Undo.RegisterCreatedObjectUndo(setup, SetupName);
            Spawn(Load("Assets/Prefabs/Ground.prefab"), setup.transform);
            if (!roots.Any(root => root.GetComponent<GameManager>()))
            {
                var manager = (GameObject)PrefabUtility.InstantiatePrefab(Load("Assets/Prefabs/Gamemanager.prefab"), scene);
                Undo.RegisterCreatedObjectUndo(manager, SetupName);
            }

            var player = Spawn(Load("Assets/Prefabs/Player.prefab"), setup.transform);
            PrefabUtility.UnpackPrefabInstance(player, PrefabUnpackMode.OutermostRoot, InteractionMode.AutomatedAction);
            player.name = Crew[0];
            player.transform.localPosition = Vector3.up * 0.05f;
            player.transform.localScale = Vector3.one;

            foreach (Renderer renderer in player.GetComponentsInChildren<Renderer>())
                renderer.enabled = false;
            foreach (Collider collider in player.GetComponentsInChildren<Collider>())
                collider.enabled = collider is CharacterController;

            Transform thief = AddCrew(Crew[0], player.transform, Vector3.zero, out float height);
            var controller = player.GetComponent<CharacterController>();
            controller.height = height;
            controller.radius = 0.36f;
            controller.center = Vector3.up * height * 0.5f;

            Transform view = player.GetComponent<Player>().cameraTransform;
            view.localPosition = new Vector3(0.58f, height * 0.9f, -2.65f);
            view.localRotation = Quaternion.identity;
            view.gameObject.tag = "MainCamera";

            var carry = player.AddComponent<PlayerCarry>();
            carry.view = view;
            carry.hand = Find(thief, "Right Hand Socket");
            carry.inputActions = AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/InputSystem_Actions.inputactions");
            if (!carry.inputActions || carry.inputActions.FindAction("Player/Interact") == null)
                throw new InvalidOperationException("The project's Player/Interact input action was not found.");

            for (int i = 1; i < Crew.Length; i++)
                AddCrew(Crew[i], setup.transform, new Vector3((i - 1) * 2.2f, 0, 8f), out _);
            player.AddComponent<FirstPersonCrew>();

            var table = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Undo.RegisterCreatedObjectUndo(table, SetupName);
            table.name = "Prop Bench";
            table.transform.SetParent(setup.transform, false);
            table.transform.localPosition = new Vector3(0, 0.38f, 4.2f);
            table.transform.localScale = new Vector3(7.2f, 0.76f, 1.5f);

            for (int i = 0; i < Props.Length; i++)
                AddProp(Props[i], setup.transform, new Vector3((i - 3) * 0.98f, 0.78f, 4.2f));

            foreach (GameObject root in roots)
            {
                if (root.name != "Main Camera" || !root.TryGetComponent<Camera>(out _))
                    continue;

                Undo.RecordObject(root, SetupName);
                root.SetActive(false);
            }

            Undo.CollapseUndoOperations(undo);
            EditorSceneManager.MarkSceneDirty(scene);
            Selection.activeGameObject = player;
        }
        catch (Exception error)
        {
            Undo.RevertAllDownToGroup(undo);
            Debug.LogException(error);
        }
    }

    private static Transform AddCrew(string name, Transform parent, Vector3 position, out float height)
    {
        string path = ModelFolder + name + ".fbx";
        var importer = (ModelImporter)AssetImporter.GetAtPath(path);
        if (importer != null && (importer.animationType != ModelImporterAnimationType.Generic ||
            importer.avatarSetup != ModelImporterAvatarSetup.CreateFromThisModel || importer.optimizeGameObjects))
        {
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.optimizeGameObjects = false;
            importer.SaveAndReimport();
        }

        GameObject model = Spawn(Load(path), parent);
        Transform facing = Find(model.transform, "Facing");
        Align(model.transform, facing.position - model.transform.position);
        Bounds bounds = GetBounds(model);
        model.transform.localScale *= 1.9f / bounds.size.y;
        bounds = GetBounds(model);
        model.transform.localPosition = position + Vector3.up * (model.transform.position.y - bounds.min.y);
        PrefabUtility.RecordPrefabInstancePropertyModifications(model.transform);
        height = bounds.size.y;

        var socket = new GameObject("Right Hand Socket");
        socket.transform.SetPositionAndRotation(Find(model.transform, "GripPosition").position, parent.rotation);
        socket.transform.SetParent(Find(model.transform, "Hand.R"), true);
        return model.transform;
    }

    private static void AddProp(string name, Transform parent, Vector3 position)
    {
        var item = new GameObject(name);
        item.transform.SetParent(parent, false);
        GameObject model = Spawn(Load(ModelFolder + name + ".fbx"), item.transform);
        Transform facing = Find(model.transform, "Facing");
        Align(model.transform, facing.position - model.transform.position);
        model.transform.localScale *= 0.01f;
        PrefabUtility.RecordPrefabInstancePropertyModifications(model.transform);
        Bounds bounds = GetBounds(model);

        var collider = item.AddComponent<BoxCollider>();
        collider.center = bounds.center;
        collider.size = Vector3.Max(bounds.size, Vector3.one * 0.04f);
        item.transform.localPosition = position - Vector3.up * (collider.center.y - collider.size.y * 0.5f);

        var body = item.AddComponent<Rigidbody>();
        body.interpolation = RigidbodyInterpolation.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        var carry = item.AddComponent<CarryItem>();
        (carry.gripOffset, carry.gripAngles) = name switch
        {
            "AR Rifle" => (new Vector3(0.04f, 0, 0.015f), new Vector3(-65, 0, 0)),
            "Pistol" => (new Vector3(0.035f, 0, 0.02f), new Vector3(-45, 0, 0)),
            "Lockpick" => (new Vector3(0.02f, 0, 0.02f), new Vector3(-55, 0, 0)),
            "Flashlight" => (new Vector3(0.04f, 0, 0.02f), new Vector3(-70, 0, 0)),
            "Fire Extinguisher" => (new Vector3(0.035f, 0, 0), new Vector3(-30, -20, 0)),
            "Throwable Bottle" => (new Vector3(0.025f, 0, 0), new Vector3(0, -18, 0)),
            _ => (Vector3.zero, Vector3.zero)
        };
    }

    private static void Align(Transform model, Vector3 direction)
    {
        model.rotation = Quaternion.FromToRotation(Vector3.ProjectOnPlane(direction, Vector3.up), Vector3.forward) * model.rotation;
    }

    private static Bounds GetBounds(GameObject model)
    {
        Renderer[] renderers = model.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0)
            throw new InvalidOperationException("No renderable mesh found on " + model.name);

        Bounds bounds = renderers[0].bounds;
        foreach (Renderer renderer in renderers)
            bounds.Encapsulate(renderer.bounds);
        return bounds;
    }

    private static Transform Find(Transform root, string name)
    {
        return root.GetComponentsInChildren<Transform>(true).FirstOrDefault(child => child.name == name)
            ?? throw new InvalidOperationException(name + " was not found in " + root.name);
    }

    private static GameObject Load(string path)
    {
        return AssetDatabase.LoadAssetAtPath<GameObject>(path)
            ?? throw new InvalidOperationException("Asset was not found at " + path);
    }

    private static GameObject Spawn(GameObject prefab, Transform parent)
    {
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        instance.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);
        return instance;
    }
}
