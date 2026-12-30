using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

public static partial class MidnightWingBuilder
{
    const string FurnitureFolder = "Assets/_3DStealthGame/Prefabs/Environment/Decorations/";
    const float HouseWallHeight = 3.05f;
    const float DoorWidth = 1.78f;

    static void BuildNurseryHouse(Transform house, Transform structure, Transform ornament, Transform lighting,
        Material floor, Material masonry, Material timber, Material brass, Material dark, List<Vector3> navigationSamples)
    {
        var flooring = Group(structure, "Continuous oak flooring");
        var walls = Group(structure, "Exterior and interior walls");
        var millwork = Group(ornament, "Door frames and millwork");
        var furnishings = Group(structure, "Furnished rooms");

        for (int column = -11; column <= 11; column += 2)
        for (int row = -11; row <= 11; row += 2)
            Box(flooring, "Oak floorboards", new Vector3(column, -.1f, row), new Vector3(2, .2f, 2), floor);

        for (int column = -11; column <= 11; column++)
        for (int row = -11; row <= 11; row++)
            navigationSamples.Add(new Vector3(column, 0, row));

        void Horizontal(float depth, float left, float right, params float[] doors) =>
            HouseWall(walls, millwork, new Vector3(left, 0, depth), Vector3.right, right - left, masonry, timber, dark,
                doors.Select(door => door - left).ToArray());
        void Vertical(float across, float bottom, float top, params float[] doors) =>
            HouseWall(walls, millwork, new Vector3(across, 0, bottom), Vector3.forward, top - bottom, masonry, timber, dark,
                doors.Select(door => door - bottom).ToArray());
        Horizontal(-12, -12, 12);
        Horizontal(12, -12, 12);
        Vertical(-12, -12, 12);
        Vertical(12, -12, 12);
        Vertical(-3, -12, 12, -8.3f, -.9f, 4.9f, 8.6f);
        Vertical(3, -12, 12, -8.3f, .65f, 4.9f, 8.6f);
        Horizontal(-5.4f, -12, -3, -8.9f);
        Horizontal(-5.4f, 3, 12, 8.9f);
        Horizontal(4.0f, -12, -3, -8.9f);
        Horizontal(4.0f, 3, 12, 8.9f);
        Horizontal(6.4f, -3, 3, 0);

        var foyer = Group(furnishings, "01 Front foyer");
        Model(foyer, "Front door", "Corridors/Door", new Vector3(1.85f, .02f, -11.80f), 2.55f, 0, false);
        Model(foyer, "Center runner", "Corridors/Rug_Corridor", new Vector3(0, .018f, -6.2f), 4.6f, 90, false);
        Model(foyer, "Hall console", "General/SmallTable_A", new Vector3(-2.48f, 0, -10.7f), 1.22f, 90);
        Model(foyer, "Grandfather clock", "General/Clock", new Vector3(2.46f, 0, -5.6f), 2.15f, -90);

        var parlor = Group(furnishings, "02 Parlor");
        Model(parlor, "Parlor rug", "Diningroom/Rug_Diningroom", new Vector3(-7.45f, .018f, -8.7f), 4.25f, 0, false);
        Model(parlor, "Hearth", "General/Fireplace", new Vector3(-11.44f, 0, -8.65f), 2.45f, 90);
        Model(parlor, "Armchair by the hearth", "General/ArmChair", new Vector3(-7.1f, 0, -7.0f), 1.37f, -120);
        Model(parlor, "Second armchair", "General/ArmChair", new Vector3(-7.15f, 0, -10.3f), 1.37f, -50);
        Model(parlor, "Tea table", "General/SmallTable_B", new Vector3(-8.35f, 0, -8.75f), 1.05f, 0);

        var cloakroom = Group(furnishings, "03 Cloakroom");
        Model(cloakroom, "Coat cupboard", "Bedroom/Wardrobe", new Vector3(10.9f, 0, -10.2f), 2.15f, -90);
        Model(cloakroom, "Dressing bench", "General/SmallTable_A", new Vector3(5.50f, 0, -11.15f), 1.3f, 0);
        Model(cloakroom, "Boot runner", "Corridors/Rug_Corridor", new Vector3(7.8f, .018f, -8.3f), 3.1f, 0, false);

        var primary = Group(furnishings, "04 Primary bedroom");
        Model(primary, "Primary bed", "Bedroom/Bed", new Vector3(-9.7f, 0, -.4f), 3.15f, 90);
        Model(primary, "Nightstand", "Bedroom/Bedside_Table", new Vector3(-11.0f, 0, -2.3f), 1.12f, 90);
        Model(primary, "Bedside rug", "Bedroom/Rug_Bedroom", new Vector3(-7.2f, .018f, -.4f), 3.25f, 90, false);
        Model(primary, "Dressing chair", "General/ArmChair", new Vector3(-4.25f, 0, 2.45f), 1.28f, -120);

        var guest = Group(furnishings, "05 Guest bedroom");
        Model(guest, "Guest bed", "Bedroom/Bed", new Vector3(9.65f, 0, -.2f), 2.85f, -90);
        Model(guest, "Guest nightstand", "Bedroom/Bedside_Table", new Vector3(11.05f, 0, -2.16f), 1.06f, -90);
        Model(guest, "Guest rug", "Bedroom/Rug_Bedroom", new Vector3(7.35f, .018f, -.2f), 3.15f, -90, false);
        Model(guest, "Writing table", "General/SmallTable_A", new Vector3(4.35f, 0, -3.95f), 1.32f, 0);

        var washroom = Group(furnishings, "06 Washroom");
        Model(washroom, "Claw-foot bath", "Bathroom/Bathtub", new Vector3(-10.3f, 0, 10.0f), 2.38f, 90);
        Model(washroom, "Washbasin", "Bathroom/Sink", new Vector3(-11.05f, 0, 6.40f), 1.1f, 90);
        Model(washroom, "Bath mat", "Bathroom/Rug_Bathroom", new Vector3(-7.9f, .018f, 9.70f), 2.3f, 90, false);

        var playroom = Group(furnishings, "07 Playroom");
        Model(playroom, "Play table", "Diningroom/Table_Middle", new Vector3(8.6f, 0, 9.5f), 2.22f, 0);
        Model(playroom, "Child's chair", "Diningroom/Chair_A", new Vector3(8.7f, 0, 10.95f), 1.14f, 180);
        Model(playroom, "Toy shelves", "Kitchen/Shelf", new Vector3(10.95f, 0, 6.45f), 2.05f, -90);
        Model(playroom, "Playroom rug", "Bedroom/Rug_Bedroom", new Vector3(8.6f, .018f, 8.8f), 4.1f, 0, false);

        var nursery = Group(furnishings, "08 Ashen nursery");
        Model(nursery, "Small nursery bed", "Bedroom/Bed", new Vector3(-1.60f, 0, 10.05f), 2.10f, 0);
        Model(nursery, "Nursery reading chair", "General/ArmChair", new Vector3(1.63f, 0, 10.35f), 1.23f, -30);
        Model(nursery, "Nursery rug", "Bedroom/Rug_Bedroom", new Vector3(0, .021f, 8.75f), 3.25f, 0, false);

        var windows = Group(ornament, "Moonlit windows");
        HouseWindow(windows, new Vector3(-8.0f, 0, -11.85f), 0, timber, dark);
        HouseWindow(windows, new Vector3(8.0f, 0, -11.85f), 0, timber, dark);
        HouseWindow(windows, new Vector3(-11.85f, 0, -.55f), 90, timber, dark);
        HouseWindow(windows, new Vector3(11.85f, 0, -.55f), -90, timber, dark);
        HouseWindow(windows, new Vector3(0, 0, 11.85f), 180, timber, dark);
        Box(millwork, "Brass door threshold", new Vector3(1.85f, .013f, -11.48f), new Vector3(1.4f, .023f, .16f), brass, false);

        var rooms = new[]
        {
            new Vector3(0,2.7f,-9), new Vector3(-8,2.7f,-8.6f), new Vector3(7.5f,2.7f,-8.2f),
            new Vector3(-7,2.7f,-.25f), new Vector3(7.3f,2.7f,-.25f), new Vector3(-7,2.7f,8.5f),
            new Vector3(8,2.7f,8.5f), new Vector3(0,2.7f,9f), new Vector3(0,2.7f,1)
        };
        for (int index = 0; index < rooms.Length; index++)
        {
            var tint = index == 7 ? new Color(.55f, .72f, 1f) : new Color(1f, .67f, .40f);
            MakeLight(lighting, "Room lamp " + (index + 1), rooms[index], tint, index == 7 ? 3.2f : 2.5f, 5.4f);
        }
    }

    static void HouseWall(Transform structure, Transform trim, Vector3 origin, Vector3 direction, float length,
        Material masonry, Material wood, Material dark, float[] doorCenters)
    {
        var rotation = Quaternion.LookRotation(direction);
        var across = rotation * Vector3.right;
        void Span(float from, float to)
        {
            if (to <= from) return;
            int sections = Mathf.CeilToInt((to - from) / 2.25f);
            float width = (to - from) / sections;
            for (int index = 0; index < sections; index++)
            {
                var center = origin + direction * (from + width * (index + .5f));
                Box(structure, "Plaster and cracked masonry", center + Vector3.up * HouseWallHeight / 2,
                    new Vector3(.24f, HouseWallHeight, width), masonry, true, rotation);
                foreach (float side in new[] { -.135f, .135f })
                {
                    Box(trim, "Oak wainscot", center + across * side + Vector3.up * .48f,
                        new Vector3(.045f, .96f, width), wood, false, rotation);
                    Box(trim, "Baseboard", center + across * side + Vector3.up * .09f,
                        new Vector3(.061f, .18f, width), dark, false, rotation);
                }
            }
        }

        float cursor = 0;
        foreach (float doorway in doorCenters.OrderBy(center => center))
        {
            Span(cursor, doorway - DoorWidth / 2);
            var center = origin + direction * doorway;
            foreach (float side in new[] { -DoorWidth / 2, DoorWidth / 2 })
                Box(trim, "Oak door jamb", center + direction * side + Vector3.up * 1.15f,
                    new Vector3(.35f, 2.30f, .14f), wood, false, rotation);
            Box(trim, "Door header", center + Vector3.up * 2.64f,
                new Vector3(.32f, .82f, DoorWidth + .12f), wood, false, rotation);
            Box(trim, "Worn doorway threshold", center + Vector3.up * .012f,
                new Vector3(.29f, .022f, DoorWidth), dark, false, rotation);
            cursor = doorway + DoorWidth / 2;
        }
        Span(cursor, length);
    }

    static void HouseWindow(Transform parent, Vector3 point, float yaw, Material wood, Material dark)
    {
        var rotation = Quaternion.Euler(0, yaw, 0);
        var center = point + Vector3.up * 1.82f;
        Box(parent, "Window frame", center, new Vector3(1.72f, 1.66f, .12f), wood, false, rotation);
        Box(parent, "Dark glass", center + rotation * Vector3.forward * .074f, new Vector3(1.48f, 1.42f, .048f), dark, false, rotation);
        Box(parent, "Window mullion", center + rotation * Vector3.forward * .106f, new Vector3(.075f, 1.42f, .055f), wood, false, rotation);
        Box(parent, "Window crossbar", center + rotation * Vector3.forward * .106f, new Vector3(1.48f, .075f, .055f), wood, false, rotation);
    }

    static void Model(Transform parent, string name, string relativePath, Vector3 position, float span, float yaw, bool solid = true)
    {
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(FurnitureFolder + relativePath + ".prefab");
        if (!asset) throw new InvalidOperationException("Missing house furniture: " + relativePath);
        var anchor = Group(parent, name);
        anchor.position = position;
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(asset);
        PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        instance.transform.SetParent(anchor, false);
        instance.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.Euler(0, yaw, 0));
        foreach (var behavior in instance.GetComponentsInChildren<MonoBehaviour>(true)) Object.DestroyImmediate(behavior);
        foreach (var collider in instance.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(collider);
        foreach (var body in instance.GetComponentsInChildren<Rigidbody>(true)) Object.DestroyImmediate(body);
        foreach (var light in instance.GetComponentsInChildren<Light>(true)) light.enabled = false;
        var renderers = instance.GetComponentsInChildren<MeshRenderer>();
        if (renderers.Length == 0) throw new InvalidOperationException("No mesh on house furniture: " + name);
        var bounds = renderers[0].bounds;
        foreach (var renderer in renderers.Skip(1)) bounds.Encapsulate(renderer.bounds);
        float scale = span / Mathf.Max(.01f, bounds.size.x, bounds.size.y, bounds.size.z);
        instance.transform.localScale *= scale;
        var offset = bounds.center - position;
        offset.y = bounds.min.y - position.y;
        instance.transform.position -= offset * scale;
        if (!solid) return;
        var obstacle = anchor.gameObject.AddComponent<BoxCollider>();
        obstacle.size = Vector3.Max(Vector3.one * .05f, bounds.size * scale - new Vector3(.09f, 0, .09f));
        obstacle.center = Vector3.up * obstacle.size.y / 2;
    }
}
