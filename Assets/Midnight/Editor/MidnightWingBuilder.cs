using System;
using System.Collections.Generic;
using System.Linq;
using Unity.AI.Navigation;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static partial class MidnightWingBuilder
{
    const string AssetFolder = "Assets/Midnight/WingAssets";
    const int WingCount = 5;

    static readonly string[] OldRoots = { "East Bedrooms", "West Library", "Boiler Works", "Portrait Walk", "Chapel of Hours" };
    static readonly string[] WingNames = { "Ashen Nursery", "Black Archive", "Flooded Circuit", "Hall of Echoes", "Final Toll" };

    static readonly Color32[] Floors =
    {
        new Color32(254, 218, 175, 255), new Color32(209, 174, 124, 255), new Color32(155, 177, 165, 255),
        new Color32(242, 199, 172, 255), new Color32(193, 181, 165, 255)
    };

    static readonly Color32[] Walls =
    {
        new Color32(226, 185, 160, 255), new Color32(205, 190, 156, 255), new Color32(174, 202, 204, 255),
        new Color32(208, 173, 168, 255), new Color32(181, 181, 220, 255)
    };

    static readonly Color32[] Accents =
    {
        new Color32(247, 134, 78, 255), new Color32(159, 216, 108, 255), new Color32(82, 210, 244, 255),
        new Color32(248, 187, 94, 255), new Color32(180, 164, 255, 255)
    };

    [MenuItem("Tools/The Last Midnight/Build five new wings")]
    static void BuildWings()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode ||
            !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (!AssetDatabase.IsValidFolder(AssetFolder)) AssetDatabase.CreateFolder("Assets/Midnight", "WingAssets");
        MidnightWingMaterials.Bake(AssetFolder);
        for (int wing = 0; wing < WingCount; wing++)
            BuildWing(wing);
        AssetDatabase.SaveAssets();
        EditorSceneManager.OpenScene("Assets/Scenes/Chapter6.unity");
        Debug.Log("MIDNIGHT WINGS BUILT: five authored layouts and NavMeshes.");
    }

    [MenuItem("Tools/The Last Midnight/Rebuild Chapter 6 house")]
    static void BuildChapterSixHouse()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode ||
            !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        MidnightWingMaterials.Bake(AssetFolder);
        BuildWing(0);
        AssetDatabase.SaveAssets();
        Debug.Log("CHAPTER 6 HOUSE BUILT");
    }

    [MenuItem("Tools/The Last Midnight/Rebuild Chapters 7–10")]
    static void BuildRemainingHouseWings()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode ||
            !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        MidnightWingMaterials.Bake(AssetFolder);
        for (int wing = 1; wing < WingCount; wing++) BuildWing(wing);
        AssetDatabase.SaveAssets();
        EditorSceneManager.OpenScene("Assets/Scenes/Chapter7.unity");
        Debug.Log("CHAPTERS 7–10 HOUSE WINGS BUILT");
    }

    static void BuildWing(int wing)
    {
        int chapterNumber = wing + 6;
        var scene = EditorSceneManager.OpenScene($"Assets/Scenes/Chapter{chapterNumber}.unity");
        var roots = scene.GetRootGameObjects();
        var game = roots.SelectMany(root => root.GetComponentsInChildren<MidnightGame>(true)).Single();
        var oldRoot = roots.Single(root => root.name == OldRoots[wing] || root.name == WingNames[wing]);
        Object.DestroyImmediate(oldRoot);
        var oldLighting = roots.FirstOrDefault(root => root && root.name == "Lighting");
        if (oldLighting) Object.DestroyImmediate(oldLighting);
        foreach (var oldSurface in game.GetComponents<NavMeshSurface>()) Object.DestroyImmediate(oldSurface);

        var art = new GameObject(WingNames[wing]).transform;
        var structure = Group(art, "Navigable architecture");
        var ornament = Group(art, "Landmarks and details");
        var lighting = Group(art, "Wing lighting");
        var floor = Surface(chapterNumber, "Floor", Floors[wing]);
        var wall = Surface(chapterNumber, "Walls", Walls[wing]);
        var panel = Surface(chapterNumber, "Paneling", Color.Lerp(Floors[wing], new Color(.5f, .27f, .14f), .36f));
        MidnightWingMaterials.Apply(floor, true);
        MidnightWingMaterials.Apply(panel, true);
        MidnightWingMaterials.Apply(wall, false);
        var accent = Surface(chapterNumber, "Trim", Accents[wing], .19f);
        var dark = Surface(chapterNumber, "Shadow", new Color32(18, 24, 29, 255));
        var water = wing == 2 ? Surface(chapterNumber, "Water", new Color32(14, 66, 89, 255), .5f) : null;

        RenderSettings.sun = null;
        RenderSettings.skybox = null;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = Color.Lerp(new Color(.29f, .28f, .34f), Accents[wing], .12f);
        RenderSettings.ambientIntensity = 1;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(.043f, .038f, .061f);
        RenderSettings.fogStartDistance = 5.5f;
        RenderSettings.fogEndDistance = 12f;
        var camera = roots.Select(root => root ? root.GetComponent<Camera>() : null).First(candidate => candidate);
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(.026f, .022f, .044f);
        var framing = roots.Select(root => root ? root.GetComponentInChildren<CinemachineFollow>() : null).First(candidate => candidate);
        framing.FollowOffset = new Vector3(0, 4.65f, -1.45f);
        var virtualCamera = framing.GetComponent<CinemachineCamera>();
        var lens = virtualCamera.Lens;
        lens.FieldOfView = 49f;
        lens.FarClipPlane = 24f;
        virtualCamera.Lens = lens;
        MakeLight(lighting, "Directional moonlight", new Vector3(0, 8, 0), Color.Lerp(Color.white, Accents[wing], .18f), .91f, 0);

        var tileCenters = new List<Vector3>();
        Vector3 start;
        Vector3 seal;
        Vector3 exit;
        Vector3[] hiding;
        if (wing == 0)
        {
            BuildNurseryHouse(art, structure, ornament, lighting, floor, wall, panel, accent, dark, tileCenters);
            start = new Vector3(0, 0, -9.4f);
            seal = new Vector3(0, 0, 9.9f);
            exit = new Vector3(1.85f, 0, -10.8f);
            hiding = new[] { new Vector3(-10.35f, 0, 2.6f), new Vector3(10.35f, 0, 2.6f) };
        }
        else
        {
            var house = new EstateHouse(structure, ornament, lighting, floor, wall, panel, accent, dark, water, tileCenters);
            BuildEstateWing(wing, house);
            DressEstateWing(wing, art);
            start = house.Start;
            seal = house.Seal;
            exit = house.Exit;
            hiding = house.Hiding.ToArray();
        }

        Physics.SyncTransforms();
        var surface = structure.gameObject.AddComponent<NavMeshSurface>();
        surface.collectObjects = CollectObjects.Children;
        surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        surface.BuildNavMesh();
        if (!surface.navMeshData) throw new InvalidOperationException("No NavMesh for " + scene.name);
        StoreNavMesh(surface, chapterNumber);

        var startOnMesh = Sample(start);
        var sealOnMesh = Sample(seal);
        var exitOnMesh = Sample(exit);
        var path = new NavMeshPath();
        bool Reachable(Vector3 destination) => NavMesh.CalculatePath(startOnMesh, destination, NavMesh.AllAreas, path) &&
            path.status == NavMeshPathStatus.PathComplete;
        if (!Reachable(sealOnMesh) || !Reachable(exitOnMesh))
            throw new InvalidOperationException("Seal or exit has no route in " + scene.name);

        game.points = tileCenters.SelectMany(point => new[] { point, point + Vector3.right * .55f, point + Vector3.forward * .55f })
            .Select(point => NavMesh.SamplePosition(point, out var hit, .25f, NavMesh.AllAreas) ? hit.position : new Vector3(0, -100, 0))
            .Where(point => point.y > -1 && Reachable(point)).Distinct().ToArray();
        if (game.points.Length < 90) throw new InvalidOperationException("Too few patrol and puzzle points in " + scene.name);
        game.player.transform.position = startOnMesh + Vector3.up * .015f;
        PrefabUtility.RecordPrefabInstancePropertyModifications(game.player.transform);
        game.authoredSeal = Marker(ornament, "Seal position", sealOnMesh);
        game.authoredExit = Marker(ornament, "Exit position", exitOnMesh);
        game.authoredHideSpots = hiding.Select((position, index) =>
        {
            var spot = Sample(position);
            if (!Reachable(spot)) throw new InvalidOperationException("Hiding space has no route in " + scene.name);
            return Marker(ornament, "Hiding place " + (index + 1), spot);
        }).ToArray();
        EditorUtility.SetDirty(game);
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save " + scene.name);
        Debug.Log($"WING PASS {scene.name}: {game.points.Length} reachable points, distinct seal and exit.");
    }

    static Transform Marker(Transform parent, string name, Vector3 position)
    {
        var marker = Group(parent, name);
        marker.position = position;
        return marker;
    }

    static Transform Group(Transform parent, string name)
    {
        var group = new GameObject(name).transform;
        group.SetParent(parent, false);
        return group;
    }

    static void Box(Transform parent, string name, Vector3 position, Vector3 size, Material material,
        bool solid = true, Quaternion? orientation = null)
    {
        var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = name;
        box.transform.SetParent(parent, false);
        box.transform.SetPositionAndRotation(position, orientation ?? Quaternion.identity);
        box.transform.localScale = size;
        box.GetComponent<Renderer>().sharedMaterial = material;
        if (!solid) Object.DestroyImmediate(box.GetComponent<Collider>());
    }

    static void MakeLight(Transform parent, string name, Vector3 position, Color tint, float intensity, float range)
    {
        var light = Group(parent, name).gameObject.AddComponent<Light>();
        light.transform.position = position;
        light.type = range > 0 ? LightType.Point : LightType.Directional;
        light.transform.rotation = Quaternion.Euler(53, -37, 0);
        light.color = tint;
        light.intensity = intensity;
        light.range = range > 0 ? range : 10;
        light.shadows = range > 0 ? LightShadows.None : LightShadows.Soft;
        if (range <= 0) light.shadowStrength = .78f;
    }

    static Material Surface(int chapter, string role, Color color, float emission = 0)
    {
        string path = $"{AssetFolder}/Chapter{chapter}-{role}.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!material)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material, path);
        }
        material.SetColor("_BaseColor", color);
        material.SetFloat("_Smoothness", role == "Water" ? .65f : .18f);
        if (emission > 0)
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", color * emission);
        }
        EditorUtility.SetDirty(material);
        return material;
    }

    static Vector3 Sample(Vector3 position)
    {
        if (NavMesh.SamplePosition(position, out var hit, .55f, NavMesh.AllAreas)) return hit.position;
        throw new InvalidOperationException("Marker is not on the NavMesh: " + position);
    }

    static void StoreNavMesh(NavMeshSurface surface, int chapter)
    {
        string path = $"{AssetFolder}/Chapter{chapter}-NavMesh.asset";
        var existing = AssetDatabase.LoadAssetAtPath<NavMeshData>(path);
        var fresh = surface.navMeshData;
        if (!existing)
        {
            AssetDatabase.CreateAsset(fresh, path);
            return;
        }
        surface.RemoveData();
        EditorUtility.CopySerialized(fresh, existing);
        surface.navMeshData = existing;
        EditorUtility.SetDirty(existing);
        surface.AddData();
        Object.DestroyImmediate(fresh);
    }
}
