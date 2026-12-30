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

public static class MidnightWingBuilder
{
    const string AssetFolder = "Assets/Midnight/WingAssets";
    const float Cell = 2f;

    static readonly string[] OldRoots = { "East Bedrooms", "West Library", "Boiler Works", "Portrait Walk", "Chapel of Hours" };
    static readonly string[] WingNames = { "Ashen Nursery", "Black Archive", "Flooded Circuit", "Hall of Echoes", "Final Toll" };
    static readonly string[] PropNames = { "Nursery toy chest", "Archive reading stand", "Pump housing", "Portrait pedestal", "Bell supports" };
    static readonly string[][] Maps =
    {
        new[]
        {
            "#################",
            "#...#.......#...#",
            "#.N.#..N.N..#.N.#",
            "#...............#",
            "###..###.###..###",
            "#...##.....##...#",
            "#.N.#..N.N..#.N.#",
            "#...#...K...#...#",
            "#...##.....##...#",
            "#...............#",
            "#..##..###..##..#",
            "#.N.#.......#.N.#",
            "#...#..S....#..E#",
            "#...............#",
            "#################",
        },
        new[]
        {
            "#################",
            "#K.............E#",
            "#..#.#.#.#.#.#..#",
            "#..#N#.#N#.#N#..#",
            "#..#.#.#.#.#.#..#",
            "#...............#",
            "#..#.#.#.#.#.#..#",
            "#..#.#N#.#N#.#..#",
            "#..#.#.#.#.#.#..#",
            "#...............#",
            "#..#.#.#.#.#.#..#",
            "#..#N#.#N#.#N#..#",
            "#..#.#.#.#.#.#..#",
            "#.......S.......#",
            "#################",
        },
        new[]
        {
            "#################",
            "#E.....N........#",
            "#..~~~...~~~~~..#",
            "#..~~~...~~~~~..#",
            "#..~~~...~~~~~..#",
            "#..~~~.N.~~~~~..#",
            "#...............#",
            "#..~~~~....~~~..#",
            "#..~~~~.N..~~~..#",
            "#..~~~~....~~~..#",
            "#..~~~~....~~~..#",
            "#..N............#",
            "#.....S.~~~~~.K.#",
            "#.......~~~~~...#",
            "#################",
        },
        new[]
        {
            "#################",
            "#...K.#...#.....#",
            "#.N...#...#...N.#",
            "#...............#",
            "#..###.....###..#",
            "#..#...N.N...#..#",
            "#...............#",
            "##....##.##....##",
            "#...............#",
            "#..#...N.N...#..#",
            "#..###.....###..#",
            "#...............#",
            "#.N...#...#...N.#",
            "#E....#.S.#.....#",
            "#################",
        },
        new[]
        {
            "     #######     ",
            "   ###.....###   ",
            "  ##...NE....##  ",
            " ##..###.###..## ",
            "##....#...#....##",
            "#....##...##....#",
            "#..N.....N...N..#",
            "#......#.#......#",
            "#..N...#K#...N..#",
            "#......#.#......#",
            "##....##.##....##",
            " ##..###.###..## ",
            "  ##.........##  ",
            "   ###..S..###   ",
            "     #######     ",
        },
    };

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
        for (int wing = 0; wing < Maps.Length; wing++)
            BuildWing(wing);
        AssetDatabase.SaveAssets();
        EditorSceneManager.OpenScene("Assets/Scenes/Chapter6.unity");
        Debug.Log("MIDNIGHT WINGS BUILT: five authored layouts and NavMeshes.");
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
        Vector3 start = default;
        Vector3 seal = default;
        Vector3 exit = default;
        var map = Maps[wing];
        for (int row = 0; row < map.Length; row++)
        for (int column = 0; column < map[row].Length; column++)
        {
            char tile = map[row][column];
            if (tile == ' ') continue;
            var position = new Vector3((column - 8) * Cell, 0, (7 - row) * Cell);
            if (tile == '#')
            {
                MakeWall(wing, map, row, column, position, structure, ornament, wall, panel, accent, dark);
                continue;
            }
            if (tile == '~')
            {
                Box(ornament, "Floodwater", position + Vector3.down * .27f, new Vector3(Cell, .04f, Cell), water, false);
                MakeRails(map, row, column, position, structure, accent);
                continue;
            }

            tileCenters.Add(position);
            Box(structure, wing == 2 ? "Oak catwalk deck" : "Continuous oak floor", position + Vector3.down * .10f,
                new Vector3(Cell, .20f, Cell), floor);
            if (wing == 2)
                Box(ornament, "Grip plate", position + Vector3.up * .005f, new Vector3(.1f, .018f, 1.76f), dark, false);
            if (tile == 'S') start = position;
            if (tile == 'K') seal = position;
            if (tile == 'E') exit = position;
            if (tile == 'N' || tile == 'S' || tile == 'K' || tile == 'E')
            {
                MakeLight(lighting, "Landmark pool", position + Vector3.up * 2.6f, Accents[wing], tile == 'E' ? 2.8f : 1.65f, 5);
                Box(ornament, tile == 'S' ? "Arrival inlay" : tile == 'K' ? "Seal inlay" : tile == 'E' ? "Exit inlay" : "Landmark inlay",
                    position + Vector3.up * .01f, new Vector3(1.12f, .02f, 1.12f), accent, false);
            }
            if (tile == 'N') MakeLandmark(wing, ornament, position, wall, accent, dark);
            if (tile == '.' && (row + column) % 3 != 1)
                MakeDoorway(map, row, column, position, ornament, panel, dark);
            if (tile == 'N' && wing != 2 && Directions.All(direction => Walkable(map, row + direction.y, column + direction.x)))
                Box(structure, "Solid wardrobe cover", position + new Vector3(-.56f, .82f, -.50f),
                    new Vector3(.72f, 1.64f, .47f), panel);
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
        EditorUtility.SetDirty(game);
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save " + scene.name);
        Debug.Log($"WING PASS {scene.name}: {game.points.Length} reachable points, distinct seal and exit.");
    }

    static bool Walkable(string[] map, int row, int column) =>
        row >= 0 && row < map.Length && column >= 0 && column < map[row].Length && "#~ ".IndexOf(map[row][column]) < 0;

    static void MakeWall(int wing, string[] map, int row, int column, Vector3 point, Transform structure,
        Transform ornament, Material wall, Material panel, Material accent, Material dark)
    {
        float height = wing == 4 ? 3.4f : 3.05f;
        Box(structure, wing == 1 ? "Archive partition" : wing == 4 ? "Tower stonework" : "Full-height cracked masonry",
            point + Vector3.up * height / 2, new Vector3(Cell, height, Cell), wall);
        if (wing == 2 || wing == 4)
            Box(ornament, "Capstone", point + Vector3.up * (height + .06f), new Vector3(1.96f, .12f, 1.96f), dark, false);

        if ((row + column) % (wing == 1 ? 2 : 3) != 0) return;
        foreach (var direction in Directions)
        {
            if (!Walkable(map, row + direction.y, column + direction.x)) continue;
            var offset = new Vector3(direction.x, 0, -direction.y);
            var facing = Quaternion.LookRotation(offset);
            var face = point + offset * (Cell / 2 + .018f);
            Box(ornament, "Oak wainscot", face + Vector3.up * .50f,
                new Vector3(1.97f, .95f, .05f), panel, false, facing);
            Box(ornament, "Dado rail", face + Vector3.up * .99f,
                new Vector3(1.97f, .075f, .09f), dark, false, facing);
            if (wing == 1)
            {
                for (int shelf = 0; shelf < 3; shelf++)
                {
                    Box(ornament, "Shelf edge", face + Vector3.up * (1.13f + shelf * .49f), new Vector3(1.76f, .07f, .10f), panel, false, facing);
                    Box(ornament, "Book spines", face + Vector3.up * (1.32f + shelf * .49f), new Vector3(1.46f, .30f, .06f),
                        shelf == 1 ? accent : dark, false, facing);
                }
            }
            else if (wing == 3)
            {
                Box(ornament, "Gilded portrait frame", face + Vector3.up * 1.81f, new Vector3(.80f, .83f, .08f), accent, false, facing);
                Box(ornament, "Portrait silhouette", face + offset * .05f + Vector3.up * 1.81f, new Vector3(.67f, .69f, .06f), dark, false, facing);
            }
            else
                Box(ornament, wing == 0 ? "Copper wainscot" : "Architectural band",
                    face + Vector3.up * 1.20f, new Vector3(1.76f, .11f, .08f), accent, false, facing);
        }
    }

    static readonly Vector2Int[] Directions = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

    static void MakeDoorway(string[] map, int row, int column, Vector3 point, Transform ornament, Material wood, Material metal)
    {
        bool east = Walkable(map, row, column + 1), west = Walkable(map, row, column - 1);
        bool north = Walkable(map, row - 1, column), south = Walkable(map, row + 1, column);
        bool horizontal = east && west && !north && !south;
        bool vertical = north && south && !east && !west;
        if (!horizontal && !vertical) return;

        var rotation = horizontal ? Quaternion.Euler(0, 90, 0) : Quaternion.identity;
        foreach (float side in new[] { -.87f, .87f })
            Box(ornament, "Carved oak door jamb", point + Vector3.up * 1.18f + rotation * Vector3.right * side,
                new Vector3(.15f, 2.36f, .20f), wood, false, rotation);
        Box(ornament, "Oak lintel", point + Vector3.up * 2.38f, new Vector3(1.91f, .17f, .22f), wood, false, rotation);
        Box(ornament, "Worn threshold", point + Vector3.up * .013f, new Vector3(1.73f, .023f, .18f), metal, false, rotation);
    }

    static void MakeRails(string[] map, int row, int column, Vector3 point, Transform structure, Material accent)
    {
        foreach (var direction in Directions)
        {
            if (!Walkable(map, row + direction.y, column + direction.x)) continue;
            var offset = new Vector3(direction.x, 0, -direction.y);
            Box(structure, "Catwalk guardrail", point + offset * .96f + Vector3.up * .39f,
                new Vector3(2, .78f, .12f), accent, true, Quaternion.LookRotation(offset));
        }
    }

    static void MakeLandmark(int wing, Transform parent, Vector3 position, Material wall, Material accent, Material dark)
    {
        var location = position + new Vector3(.55f, 0, .55f);
        switch (wing)
        {
            case 0:
                Box(parent, PropNames[wing], location + Vector3.up * .24f, new Vector3(.75f, .48f, .62f), wall, false);
                Box(parent, "Toy-chest lid", location + Vector3.up * .51f, new Vector3(.82f, .08f, .67f), accent, false);
                break;
            case 1:
            case 3:
                Box(parent, PropNames[wing], location + Vector3.up * .37f, new Vector3(.55f, .74f, .55f), dark, false);
                Box(parent, wing == 1 ? "Open ledger" : "Portrait plaque", location + Vector3.up * .79f,
                    new Vector3(.57f, .10f, .45f), accent, false, Quaternion.Euler(17, 0, 0));
                break;
            case 2:
            case 4:
                Box(parent, PropNames[wing], location + Vector3.up * .52f, new Vector3(.63f, 1.04f, .63f), wall, false);
                var drum = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                drum.name = wing == 2 ? "Pressure valve" : "Bronze bell";
                drum.transform.SetParent(parent, false);
                drum.transform.position = location + Vector3.up * 1.09f;
                drum.transform.localScale = new Vector3(.57f, .28f, .57f);
                drum.GetComponent<Renderer>().sharedMaterial = accent;
                Object.DestroyImmediate(drum.GetComponent<Collider>());
                break;
        }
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
