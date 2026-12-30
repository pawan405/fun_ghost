using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

public static partial class MidnightWingBuilder
{
    const string DressingRoot = "Haunted house set dressing";

    [MenuItem("Tools/The Last Midnight/Dress Chapter 10 chapel")]
    static void DressChapterTenChapel()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode ||
            !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/Chapter10.unity");
        var art = scene.GetRootGameObjects().Single(root => root.name == WingNames[4]);
        int count = DressEstateWing(4, art.transform);
        if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save Chapter 10.");
        AssetDatabase.SaveAssets();
        Debug.Log($"FINAL CHAPEL DRESS PASS: {count} visible pieces, no new colliders.");
    }

    [MenuItem("Tools/The Last Midnight/Dress Chapters 7–10")]
    static void DressHouseWings()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode ||
            !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        for (int wing = 1; wing < WingCount; wing++)
        {
            var scene = EditorSceneManager.OpenScene($"Assets/Scenes/Chapter{wing + 6}.unity");
            var art = scene.GetRootGameObjects().Single(root => root.name == WingNames[wing]);
            int count = DressEstateWing(wing, art.transform);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("Could not save set dressing in " + scene.name);
            Debug.Log($"DRESS PASS {scene.name}: {count} visible pieces, no new colliders.");
        }
        AssetDatabase.SaveAssets();
        EditorSceneManager.OpenScene("Assets/Scenes/Chapter7.unity");
        Debug.Log("ESTATE SET DRESSING SAVED");
    }

    static int DressEstateWing(int wing, Transform art)
    {
        var previous = art.Find(DressingRoot);
        if (previous) Object.DestroyImmediate(previous.gameObject);
        var set = Group(art, DressingRoot);
        var chapter = wing + 6;
        var oak = AssetDatabase.LoadAssetAtPath<Material>($"{AssetFolder}/Chapter{chapter}-Paneling.mat");
        var brass = AssetDatabase.LoadAssetAtPath<Material>($"{AssetFolder}/Chapter{chapter}-Trim.mat");
        var iron = AssetDatabase.LoadAssetAtPath<Material>($"{AssetFolder}/Chapter{chapter}-Shadow.mat");
        var fabric = Surface(chapter, "Drapery", new[] {
            new Color(.24f, .29f, .21f), new Color(.23f, .29f, .32f),
            new Color(.43f, .095f, .15f), new Color(.25f, .14f, .33f)
        }[wing - 1]);
        var paper = Surface(chapter, "Aged-Paper", new Color(.69f, .52f, .31f));
        var flame = Surface(chapter, "Candle-Flame", new Color(1, .55f, .18f), 1.4f);

        void Prop(string name, string asset, float across, float along, float span, float yaw = 0, float height = .018f) =>
            PlaceModel(set, name, asset, across, along, span, yaw, false, height);
        Transform Find(string name) => art.GetComponentsInChildren<Transform>().First(item => item.name == name);
        Vector3 OnTop(string name)
        {
            var item = Find(name);
            var renderers = item.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) throw new InvalidOperationException("No surface to dress: " + name);
            var bounds = renderers[0].bounds;
            foreach (var renderer in renderers.Skip(1)) bounds.Encapsulate(renderer.bounds);
            return new Vector3(item.position.x, bounds.max.y + .013f, item.position.z);
        }
        void Candle(Vector3 point)
        {
            Box(set, "Wax candle", point + Vector3.up * .12f, new Vector3(.075f, .24f, .075f), paper, false);
            Box(set, "Emissive candle flame", point + Vector3.up * .282f, new Vector3(.062f, .096f, .062f), flame,
                false, Quaternion.Euler(0, 0, -16));
        }
        void Sconce(float across, float along, float yaw)
        {
            Vector3 point = new Vector3(across, 1.51f, along);
            var turn = Quaternion.Euler(0, yaw, 0);
            Box(set, "Brass sconce backplate", point, new Vector3(.22f, .46f, .045f), brass, false, turn);
            Box(set, "Sconce arm", point + turn * new Vector3(0, -.09f, .14f), new Vector3(.11f, .07f, .29f), iron, false, turn);
            Candle(point + turn * new Vector3(0, -.04f, .20f));
        }
        void Drape(float across, float along, float yaw, bool parted)
        {
            var turn = Quaternion.Euler(0, yaw, 0);
            Vector3 center = new Vector3(across, 1.72f, along);
            Box(set, "Curtain rod", center + Vector3.up * 1.14f, new Vector3(2.24f, .065f, .07f), brass, false, turn);
            for (int fold = 0; fold < 11; fold++)
            {
                if (parted && fold > 2 && fold < 8) continue;
                float depth = fold % 2 == 0 ? .12f : .065f;
                Box(set, "Heavy curtain fold", center + turn * new Vector3(-.92f + fold * .184f, 0, depth * .42f),
                    new Vector3(.188f, 2.20f - .037f * (fold % 3), depth), fabric, false, turn);
            }
        }
        void Crates(float across, float along, int tiers)
        {
            for (int tier = 0; tier < tiers; tier++)
            {
                var turn = Quaternion.Euler(0, tier * 11, 0);
                var spot = new Vector3(across + tier * .08f, .23f + .42f * tier, along);
                Box(set, "Stacked oak crate", spot, new Vector3(.60f, .43f, .52f), oak, false, turn);
                foreach (float side in new[] { -.19f, .19f })
                    Box(set, "Crate iron strap", spot + turn * new Vector3(side, 0, -.265f),
                        new Vector3(.052f, .43f, .026f), iron, false, turn);
            }
        }
        void Books(Vector3 point, int count)
        {
            for (int book = 0; book < count; book++)
            {
                var center = point + new Vector3(book * .035f, .04f + book * .072f, book * -.03f);
                var turn = Quaternion.Euler(0, 19 * book, 0);
                Box(set, "Book binding", center, new Vector3(.35f, .073f, .26f), book % 2 == 0 ? fabric : oak, false, turn);
                Box(set, "Exposed page edges", center + turn * new Vector3(0, 0, -.114f), new Vector3(.306f, .041f, .038f), paper, false, turn);
            }
        }

        switch (wing)
        {
            case 1:
                Drape(-8.1f, 9.64f, 180, true);
                Drape(-.2f, 9.78f, 180, false);
                Sconce(-13.81f, -6.2f, 90);
                Sconce(-3.19f, -.65f, -90);
                Sconce(2.32f, 5.6f, -90);
                Sconce(13.8f, 7.8f, -90);
                Books(OnTop("Returns desk") + Vector3.right * .55f, 3);
                Books(OnTop("Shared reading table") + new Vector3(.28f, 0, 1.1f), 4);
                Books(OnTop("Shared reading table") + new Vector3(-.24f, 0, -.85f), 2);
                Books(OnTop("Writing desk") + Vector3.right * .47f, 3);
                Books(OnTop("Sorting bench"), 4);
                Candle(OnTop("Writing desk") + Vector3.left * .45f);
                Candle(OnTop("Shared reading table") + Vector3.forward * .40f);
                Prop("Rolled vault records", "Kitchen/Jar", 11.9f, 8.86f, .56f);
                Prop("Librarian portrait", "General/PictureFrame_GhostMan", 8.3f, -9.79f, 1.5f, 0, 1.08f);
                Prop("Manuscript room rug", "Bedroom/Rug_Bedroom", 8.5f, .92f, 3.1f);
                Crates(12.8f, 8.95f, 2);
                break;
            case 2:
                Sconce(-12.81f, -7.35f, 90);
                Sconce(12.81f, -8.0f, -90);
                Sconce(12.81f, -.5f, -90);
                Sconce(-12.81f, 1.7f, 90);
                Sconce(.95f, 9.79f, 180);
                Crates(11.85f, -5.5f, 3);
                Crates(10.99f, -5.5f, 1);
                Crates(-12.25f, 4.62f, 2);
                Crates(9.9f, 4.64f, 2);
                Crates(4.0f, 9.42f, 2);
                var supply = OnTop("Supply table");
                Prop("Pantry jars", "Kitchen/Jar", supply.x + .42f, supply.z, .46f, 0, supply.y);
                Prop("Corked pantry bottle", "Kitchen/Bottle", supply.x - .34f, supply.z + .18f, .48f, 0, supply.y);
                var butcher = OnTop("Butcher's table");
                Prop("Kitchen pot", "Kitchen/Pot", butcher.x - .26f, butcher.z + .54f, .64f, 27, butcher.y);
                Prop("Kitchen plate", "Kitchen/Plate", butcher.x + .13f, butcher.z - .40f, .57f, 0, butcher.y);
                var bench = OnTop("Maintenance bench");
                Prop("Pump spare parts", "Kitchen/Pan", bench.x, bench.z, .46f, 82, bench.y);
                Prop("Steam pipes", "Bathroom/Pipe", -12.59f, 8.63f, 2.5f, 90, .75f);
                Prop("Scorched cooling bank", "Bathroom/Radiator", 12.6f, 3.2f, 1.9f, -90);
                break;
            case 3:
                Drape(12.65f, 5.2f, -90, true);
                Drape(12.65f, 8.5f, -90, true);
                Drape(7.7f, 11.68f, 180, true);
                Drape(8.75f, -11.8f, 0, false);
                Sconce(-12.8f, -4.5f, 90);
                Sconce(-12.8f, 3.5f, 90);
                Sconce(-5.8f, -.9f, 90);
                Sconce(5.78f, 1.3f, -90);
                Sconce(12.8f, -8.05f, -90);
                var dinner = OnTop("Family dining table");
                foreach (float depth in new[] { -1.1f, 0, 1.1f })
                {
                    Prop("Abandoned place setting", "Kitchen/Plate", dinner.x - .26f, dinner.z + depth, .46f, 0, dinner.y);
                    Prop("Abandoned place setting", "Kitchen/Plate", dinner.x + .26f, dinner.z + depth, .46f, 0, dinner.y);
                }
                Candle(dinner + Vector3.forward * 1.63f);
                Candle(dinner + Vector3.back * 1.63f);
                var tea = OnTop("Tea table");
                Prop("Tea carafe", "Kitchen/Bottle", tea.x + .18f, tea.z, .40f, 0, tea.y);
                Prop("Tea saucer", "Kitchen/Plate", tea.x - .24f, tea.z, .35f, 0, tea.y);
                Prop("Portrait over the mantel", "General/PictureFrame_Curvy", -.3f, 11.77f, 1.25f, 180, 1.29f);
                Prop("Salon carpet", "Bedroom/Rug_Bedroom", 9.4f, -7.85f, 3.3f);
                Prop("Conservatory runner", "Corridors/Rug_Corridor", 9.5f, 6.9f, 3.9f, 90);
                break;
            case 4:
                DressFinalChapel(set, oak, brass, iron, fabric, Candle);
                Sconce(-4.79f, -11.0f, 90);
                Sconce(4.8f, -11.0f, -90);
                Sconce(-4.79f, -4.0f, 90);
                Sconce(4.8f, -4.0f, -90);
                Sconce(-4.78f, 8.4f, 90);
                Sconce(10.79f, 9.2f, -90);
                var altar = OnTop("Altar");
                foreach (float across in new[] { -.94f, -.61f, .61f, .94f }) Candle(altar + Vector3.right * across);
                Books(altar, 2);
                var reliquary = OnTop("East reliquary");
                Prop("Reliquary bowl", "Kitchen/Pot", reliquary.x, reliquary.z, .43f, 0, reliquary.y);
                Candle(reliquary + Vector3.left * .28f);
                Prop("Vestry carpet", "Corridors/Rug_Corridor", -8.4f, -7.0f, 3.5f, 90);
                Crates(-10.55f, -3.15f, 2);
                Crates(10.35f, 6.05f, 2);
                for (int winding = 0; winding < 6; winding++)
                    Box(set, "Hanging bell cord", new Vector3(8.55f + winding * .02f, .65f + winding * .31f, 6.82f),
                        new Vector3(.062f, .33f, .061f), paper, false, Quaternion.Euler(0, 0, winding % 2 == 0 ? -4 : 6));
                break;
            default: throw new ArgumentOutOfRangeException(nameof(wing));
        }

        if (set.GetComponentsInChildren<Collider>(true).Length != 0)
            throw new InvalidOperationException("Set dressing must not block movement.");
        return set.GetComponentsInChildren<MeshRenderer>(true).Length;
    }
}
