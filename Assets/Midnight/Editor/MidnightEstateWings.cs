using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

public static partial class MidnightWingBuilder
{
    sealed class EstateHouse
    {
        readonly Transform structure, decoration, lighting, slabs, walls, millwork;
        readonly Material flooring, masonry, oak, brass, metal, water;
        readonly List<Vector3> samples;
        public Vector3 Start, Seal, Exit;
        public readonly List<Vector3> Hiding = new List<Vector3>();

        public EstateHouse(Transform structure, Transform decoration, Transform lighting, Material floor,
            Material masonry, Material oak, Material brass, Material metal, Material water, List<Vector3> samples)
        {
            this.structure = structure;
            this.decoration = decoration;
            this.lighting = lighting;
            flooring = floor;
            this.masonry = masonry;
            this.oak = oak;
            this.brass = brass;
            this.metal = metal;
            this.water = water;
            this.samples = samples;
            slabs = Group(structure, "Oak floor and walkways");
            walls = Group(structure, "Exterior and room partitions");
            millwork = Group(decoration, "Doors and windows");
        }

        public void Floor(float left, float bottom, float right, float top)
        {
            int columns = Mathf.CeilToInt((right - left) / 2);
            int rows = Mathf.CeilToInt((top - bottom) / 2);
            float width = (right - left) / columns;
            float depth = (top - bottom) / rows;
            for (int column = 0; column < columns; column++)
            for (int row = 0; row < rows; row++)
            {
                float across = left + width * (column + .5f);
                float along = bottom + depth * (row + .5f);
                Box(slabs, "Oak floorboards", new Vector3(across, -.1f, along), new Vector3(width, .2f, depth), flooring);
                samples.Add(Plan(across, along));
            }
        }

        public void Rectangle(float left, float bottom, float right, float top)
        {
            Floor(left, bottom, right, top);
            Across(bottom, left, right);
            Across(top, left, right);
            Along(left, bottom, top);
            Along(right, bottom, top);
        }

        public void Across(float depth, float left, float right, params float[] doors) =>
            HouseWall(walls, millwork, Plan(left, depth), Vector3.right, right - left, masonry, oak, metal,
                doors.Select(door => door - left).ToArray());

        public void Along(float across, float bottom, float top, params float[] doors) =>
            HouseWall(walls, millwork, Plan(across, bottom), Vector3.forward, top - bottom, masonry, oak, metal,
                doors.Select(door => door - bottom).ToArray());

        public Transform Room(string name, float across, float along, Color? tint = null, float size = 5.6f)
        {
            MakeLight(lighting, name + " lamp", new Vector3(across, 2.65f, along),
                tint ?? new Color(1f, .69f, .43f), 2.7f, size);
            return Group(structure, name);
        }

        public void Window(float across, float along, float yaw) => HouseWindow(millwork, Plan(across, along), yaw, oak, metal);

        public void Door(string name, float across, float along, float yaw) =>
            Model(millwork, name, "Corridors/Door", Plan(across, along), 2.55f, yaw, false);

        public void Shelves(Transform room, float across, float along, float yaw)
        {
            var center = Plan(across, along);
            var rotation = Quaternion.Euler(0, yaw, 0);
            Box(room, "Full oak bookcase", center + Vector3.up * 1.17f, new Vector3(2.45f, 2.34f, .40f), oak, true, rotation);
            for (int shelf = 0; shelf < 3; shelf++)
            {
                float height = .58f + shelf * .52f;
                var face = center + rotation * Vector3.forward * .22f + Vector3.up * height;
                Box(room, "Recessed shelf", face, new Vector3(2.18f, .39f, .06f), metal, false, rotation);
                for (int book = 0; book < 7; book++)
                {
                    float tall = .20f + (book + shelf * 2) % 3 * .047f;
                    Vector3 spine = face + rotation * (Vector3.right * (-.87f + book * .26f) + Vector3.forward * .052f);
                    Box(room, "Book spine", spine + Vector3.up * (tall / 2 - .16f), new Vector3(.19f, tall, .055f),
                        (book + shelf) % 4 == 0 ? brass : masonry, false, rotation);
                }
            }
        }

        public void Cistern(float left, float bottom, float right, float top, float bridge)
        {
            Box(decoration, "Sunken floodwater", new Vector3((left + right) / 2, -.32f, (bottom + top) / 2),
                new Vector3(right - left, .06f, top - bottom), water, false);
            Floor(left, bridge - .92f, right, bridge + .92f);
            void Rail(float across, float along, float width, float depth) =>
                Box(structure, "Wrought iron railing", new Vector3(across, .45f, along), new Vector3(width, .9f, depth), metal);
            foreach (float edge in new[] { left, right })
            {
                Rail(edge, (bottom + bridge - .92f) / 2, .12f, bridge - .92f - bottom);
                Rail(edge, (top + bridge + .92f) / 2, .12f, top - bridge - .92f);
            }
            foreach (float edge in new[] { bottom, bridge - .92f, bridge + .92f, top })
                Rail((left + right) / 2, edge, right - left, .12f);
        }

        public void Pew(Transform room, float across, float along)
        {
            Box(room, "Chapel pew", new Vector3(across, .26f, along), new Vector3(2.2f, .52f, .65f), oak);
            Box(room, "Carved pew back", new Vector3(across, .67f, along - .23f), new Vector3(2.2f, .54f, .15f), oak);
            foreach (float side in new[] { -.99f, .99f })
                Box(room, "Pew arm", new Vector3(across + side, .54f, along), new Vector3(.13f, .48f, .78f), oak, false);
        }

        public void Bell(Transform room, float across, float along)
        {
            var center = Plan(across, along);
            Box(room, "Bell trestle", center + Vector3.up * .65f, new Vector3(2.2f, 1.3f, 1.4f), oak);
            for (int ring = 0; ring < 4; ring++)
            {
                float width = 1.82f - ring * .236f;
                var mesh = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                mesh.name = "Bronze bell casting";
                mesh.transform.SetParent(room, false);
                mesh.transform.position = center + Vector3.up * (1.29f + ring * .265f);
                mesh.transform.localScale = new Vector3(width, .147f, width);
                mesh.GetComponent<Renderer>().sharedMaterial = brass;
                Object.DestroyImmediate(mesh.GetComponent<Collider>());
            }
        }
    }

    static Vector3 Plan(float across, float along) => new Vector3(across, 0, along);
    static void PlaceModel(Transform room, string name, string file, float across, float along, float span,
        float yaw = 0, bool solid = true, float height = 0) =>
        Model(room, name, file, Plan(across, along) + Vector3.up * height, span, yaw, solid);

    static void BuildEstateWing(int wing, EstateHouse house)
    {
        switch (wing)
        {
            case 1: BuildArchive(house); break;
            case 2: BuildServiceWing(house); break;
            case 3: BuildFamilyWing(house); break;
            case 4: BuildChapel(house); break;
            default: throw new ArgumentOutOfRangeException(nameof(wing));
        }
    }

    static void BuildArchive(EstateHouse house)
    {
        house.Rectangle(-14, -10, 14, 10);
        house.Along(-3, -10, 10, -6.6f, 3.4f);
        house.Across(-3, -14, -3, -8.7f);
        house.Along(2.5f, -10, 10, -6.6f, 1.1f, 7.4f);
        house.Across(-2, 2.5f, 14, 9);
        house.Across(4.5f, 2.5f, 14, 9.4f);
        house.Start = Plan(-6, -7.1f);
        house.Seal = Plan(10.8f, 7);
        house.Exit = Plan(-11.0f, -8.7f);
        house.Hiding.Add(Plan(-12.55f, 1.35f));
        house.Hiding.Add(Plan(12.8f, -4.1f));
        house.Door("Locked vestibule door", -11, -9.84f, 0);

        var vestibule = house.Room("Archive vestibule", -8.5f, -6.9f);
        PlaceModel(vestibule, "Returns desk", "Diningroom/Table_Middle", -10.4f, -5.2f, 2.45f);
        PlaceModel(vestibule, "Entrance runner", "Corridors/Rug_Corridor", -7.5f, -7.3f, 3.6f, 90, false, .018f);
        PlaceModel(vestibule, "Coat cupboard", "Bedroom/Wardrobe", -13.05f, -6.3f, 2.05f, 90);

        var reading = house.Room("Two-bay reading library", -8.1f, 3, new Color(.60f, .78f, .55f), 7);
        foreach (float depth in new[] { -.9f, 3.5f, 7.15f }) house.Shelves(reading, -13.08f, depth, 90);
        foreach (float across in new[] { -11f, -7.55f, -4.95f }) house.Shelves(reading, across, 9.35f, 180);
        PlaceModel(reading, "Shared reading table", "Diningroom/Table_Long", -8.1f, 4.4f, 4.4f, 90);
        PlaceModel(reading, "Reading chair west", "Diningroom/Chair_A", -10, 4.1f, 1.1f, 90);
        PlaceModel(reading, "Reading chair east", "Diningroom/Chair_B", -6.15f, 4.1f, 1.1f, -90);
        PlaceModel(reading, "Library carpet", "Diningroom/Rug_Diningroom", -8.05f, 4.3f, 5.6f, 90, false, .018f);

        var corridor = house.Room("Long book gallery", -.15f, .2f);
        PlaceModel(corridor, "Gallery runner", "Corridors/Rug_Corridor", -.2f, 2.15f, 6.4f, 90, false, .018f);
        var study = house.Room("Head librarian's study", 8, -6.2f);
        PlaceModel(study, "Writing desk", "Diningroom/Table_Middle", 9.0f, -7.6f, 2.65f);
        PlaceModel(study, "Desk chair", "General/ArmChair", 9, -8.9f, 1.25f);
        house.Shelves(study, 12.8f, -7.55f, -90);

        var stacks = house.Room("Manuscript stacks", 8, 1.3f, new Color(.65f, .78f, .62f));
        house.Shelves(stacks, 12.9f, .1f, -90);
        house.Shelves(stacks, 5.4f, 3.85f, 180);
        PlaceModel(stacks, "Sorting bench", "General/SmallTable_A", 8.9f, 1.3f, 1.85f, 90);
        var vault = house.Room("Ledger vault", 9.9f, 7.9f, new Color(.63f, .82f, .57f));
        house.Shelves(vault, 6, 9.4f, 180);
        house.Shelves(vault, 12.9f, 7.7f, -90);
        PlaceModel(vault, "Ledger stand", "General/SmallTable_B", 10.7f, 8.85f, 1.2f);
        house.Window(-8.1f, 9.85f, 180);
    }

    static void BuildServiceWing(EstateHouse house)
    {
        house.Floor(-13, -12, 13, -2);
        house.Floor(-13, -2, -4, 4);
        house.Floor(4, -2, 13, 4);
        house.Floor(-13, 4, 13, 10);
        house.Across(-12, -13, 13);
        house.Across(10, -13, 13);
        house.Along(-13, -12, 10);
        house.Along(13, -12, 10);
        house.Across(-4.65f, -13, 13, -7.8f, 6.9f);
        house.Along(-1.2f, -12, -4.65f, -8.0f);
        house.Across(5.5f, -13, 13, -7.45f, 6.55f);
        house.Along(1.7f, 5.5f, 10, 7.75f);
        house.Cistern(-4, -2, 4, 4, .35f);
        house.Start = Plan(5.8f, -9.1f);
        house.Seal = Plan(-7.25f, 8.25f);
        house.Exit = Plan(10.75f, 8.1f);
        house.Hiding.Add(Plan(-11.85f, -6.65f));
        house.Hiding.Add(Plan(11.65f, 2.75f));
        house.Door("Locked service-stair door", 12.82f, 8.1f, -90);

        var entry = house.Room("Staff entrance and pantry", 7, -8.45f);
        PlaceModel(entry, "Pantry hutch", "Kitchen/Cabinate_C", 11.65f, -9.8f, 2.15f, -90);
        PlaceModel(entry, "Pantry shelf", "Kitchen/Shelf", 3.2f, -11.15f, 2.2f);
        PlaceModel(entry, "Supply table", "Diningroom/Table_Middle", 6.9f, -6.6f, 2.1f);
        var kitchen = house.Room("House kitchen", -7.8f, -8.4f);
        PlaceModel(kitchen, "Iron range", "Kitchen/KitchenStove", -10.6f, -11.1f, 1.85f);
        PlaceModel(kitchen, "Kitchen sink", "Kitchen/SinkKitchen", -6.4f, -11.0f, 2.18f);
        PlaceModel(kitchen, "Kitchen cabinet", "Kitchen/Cabinate_A", -3.3f, -11.1f, 1.6f);
        PlaceModel(kitchen, "Butcher's table", "Diningroom/Table_Middle", -7.75f, -7.5f, 2.4f, 90);
        PlaceModel(kitchen, "Kitchen runner", "Kitchen/RugKitchen", -7.3f, -9.4f, 3.1f, 0, false, .02f);

        var pump = house.Room("Cistern and pump bridge", 0, .4f, new Color(.26f, .67f, 1f), 7);
        PlaceModel(pump, "Copper pipe by the cistern", "Bathroom/Pipe", -5.65f, 2.65f, 1.9f);
        PlaceModel(pump, "Maintenance bench", "General/SmallTable_A", 9.7f, -.95f, 1.8f);
        var boiler = house.Room("Boiler room", -8.4f, 7.7f, new Color(1f, .55f, .26f));
        PlaceModel(boiler, "Boiler furnace", "General/Fireplace", -11.45f, 8.4f, 2.4f, 90);
        PlaceModel(boiler, "Heating bank", "Bathroom/Radiator", -4.1f, 9.40f, 2.05f, 180);
        var stair = house.Room("Service stair landing", 7.5f, 7.75f, new Color(.50f, .75f, .92f));
        PlaceModel(stair, "Work bench", "General/SmallTable_B", 5.65f, 9.25f, 1.75f);
        house.Window(8.6f, 9.85f, 180);
    }

    static void BuildFamilyWing(EstateHouse house)
    {
        house.Rectangle(-13, -12, 13, 12);
        house.Along(-6, -12, 8.2f, -8.2f, -.6f, 5.9f);
        house.Along(6, -12, 8.2f, -8.0f, 1.4f, 5.55f);
        house.Across(-6, -6, 6, -.5f);
        house.Across(3.4f, -6, 6, -3.1f, 3.25f);
        house.Across(-4.5f, 6, 13, 9.3f);
        house.Across(3.0f, 6, 13, 10.5f);
        house.Start = Plan(1.15f, -9.1f);
        house.Seal = Plan(-9.0f, 8.85f);
        house.Exit = Plan(9.85f, 10.5f);
        house.Hiding.Add(Plan(11.85f, -7.4f));
        house.Hiding.Add(Plan(-11.8f, 4.6f));
        house.Door("Locked conservatory garden door", 9.85f, 11.84f, 180);

        var reception = house.Room("Reception foyer", .7f, -8.6f);
        PlaceModel(reception, "Reception carpet", "Diningroom/Rug_Diningroom", .3f, -9, 4.7f, 0, false, .018f);
        PlaceModel(reception, "Waiting chair", "General/ArmChair", -3.85f, -10.35f, 1.32f, 35);
        var gallery = house.Room("Portrait gallery", -9.4f, -.6f, new Color(1f, .49f, .49f), 7.1f);
        PlaceModel(gallery, "Gallery carpet", "Corridors/Rug_Corridor", -9.25f, -.2f, 7.2f, 90, false, .018f);
        foreach (var portrait in new[] { "CatLady", "GhostMan", "MrMan", "Wolf" }.Select((name, index) => (name, index)))
            PlaceModel(gallery, portrait.name + " portrait", "General/PictureFrame_" + portrait.name, -12.68f,
                -6.45f + portrait.index * 3.68f, 1.55f, 90, false, 1.18f);
        PlaceModel(gallery, "Portrait alcove bench", "General/SmallTable_A", -10.6f, 7.5f, 1.65f);

        var dining = house.Room("Formal dining room", -.3f, -1.15f, new Color(1f, .67f, .41f), 7.0f);
        PlaceModel(dining, "Family dining table", "Diningroom/Table_Long", -.1f, -1.35f, 5.9f, 90);
        PlaceModel(dining, "Dining carpet", "Diningroom/Rug_Diningroom", 0, -1.1f, 7.1f, 90, false, .018f);
        foreach (float depth in new[] { -3.2f, -.9f, 1.05f })
        {
            PlaceModel(dining, "West dining chair", "Diningroom/Chair_A", -1.95f, depth, 1.12f, 90);
            PlaceModel(dining, "East dining chair", "Diningroom/Chair_B", 1.95f, depth, 1.12f, -90);
        }
        var trophy = house.Room("Family keepsakes room", .4f, 7f);
        PlaceModel(trophy, "Mantel", "General/Fireplace", 0, 11.15f, 2.25f, 180);
        PlaceModel(trophy, "Case table", "General/SmallTable_B", -3.35f, 7.25f, 1.4f);

        var salon = house.Room("Music salon", 9.8f, -8.1f);
        PlaceModel(salon, "Music cabinet", "Bedroom/Wardrobe", 9.55f, -10.95f, 2.30f);
        PlaceModel(salon, "Salon armchair", "General/ArmChair", 7.45f, -6.5f, 1.35f, 45);
        var tea = house.Room("Tea room", 9.9f, -.38f);
        PlaceModel(tea, "Tea table", "General/SmallTable_B", 9.6f, -.9f, 1.85f);
        PlaceModel(tea, "Tea chair", "General/ArmChair", 11.6f, -.95f, 1.33f, -90);
        var conservatory = house.Room("Glazed conservatory", 10, 7.1f, new Color(.66f, .85f, .71f), 6.3f);
        PlaceModel(conservatory, "Garden bench", "General/SmallTable_A", 11.25f, 5.7f, 1.8f, 90);
        house.Window(12.84f, 5.2f, -90);
        house.Window(12.84f, 8.5f, -90);
        house.Window(7.7f, 11.84f, 180);
    }

    static void BuildChapel(EstateHouse house)
    {
        house.Floor(-5, -13, 5, -2);
        house.Floor(-11, -11, -5, -2);
        house.Floor(-12, -2, 12, 5);
        house.Floor(-5, 5, 5, 13);
        house.Floor(5, 5, 11, 11);
        house.Across(-13, -5, 5);
        house.Along(-5, -13, -2, -6.4f);
        house.Along(5, -13, -2);
        house.Along(-11, -11, -2);
        house.Across(-11, -11, -5);
        house.Across(-2, -12, -5, -8.15f);
        house.Across(-2, 5, 12);
        house.Along(-12, -2, 5);
        house.Along(12, -2, 5);
        house.Across(5, -12, -5);
        house.Across(5, 5, 12, 8.15f);
        house.Along(-5, 5, 13);
        house.Along(5, 5, 13, 8.75f);
        house.Along(11, 5, 11);
        house.Across(11, 5, 11);
        house.Across(13, -5, 5);
        house.Across(-8.9f, -5, 5, 0);
        house.Start = Plan(0, -11.35f);
        house.Seal = Plan(0, 10.25f);
        house.Exit = Plan(8.9f, 9.15f);
        house.Hiding.Add(Plan(-9.8f, -8.7f));
        house.Hiding.Add(Plan(10.5f, 2.5f));
        house.Door("Locked tower exit", 10.84f, 9.18f, -90);

        var porch = house.Room("Chapel entrance", 0, -11.2f);
        PlaceModel(porch, "Entrance runner", "Corridors/Rug_Corridor", 0, -11.25f, 2.5f, 90, false, .018f);
        var nave = house.Room("Nave and pews", 0, -4.75f, new Color(.76f, .61f, 1f), 6.6f);
        for (int row = 0; row < 3; row++)
        {
            float along = -6.9f + row * 2.0f;
            house.Pew(nave, -2.8f, along);
            house.Pew(nave, 2.8f, along);
        }
        PlaceModel(nave, "Center aisle carpet", "Corridors/Rug_Corridor", 0, -4.35f, 5.4f, 90, false, .019f);
        var vestry = house.Room("Vestry", -8.6f, -6.3f);
        PlaceModel(vestry, "Vestment cabinet", "Bedroom/Wardrobe", -10.2f, -5.1f, 2.18f, 90);
        PlaceModel(vestry, "Vestry table", "General/SmallTable_A", -7.1f, -9.6f, 1.4f);
        var transept = house.Room("Cross aisle and side shrines", 0, 1.6f, new Color(.63f, .60f, 1f), 8.4f);
        PlaceModel(transept, "West bench", "Diningroom/Table_Middle", -10.2f, 2.65f, 1.85f, 90);
        PlaceModel(transept, "East reliquary", "General/SmallTable_B", 9.9f, -.55f, 1.5f);
        var chancel = house.Room("Chancel and altar", 0, 9.7f, new Color(1f, .74f, .50f), 6.25f);
        PlaceModel(chancel, "Altar", "Diningroom/Table_Middle", 0, 11.96f, 2.9f);
        PlaceModel(chancel, "Altar carpet", "Diningroom/Rug_Diningroom", 0, 9.7f, 4.5f, 90, false, .018f);
        var tower = house.Room("Bell tower landing", 8.2f, 8.3f, new Color(.68f, .62f, 1f));
        house.Bell(tower, 7.9f, 6.38f);
        house.Window(0, 12.85f, 180);
        house.Window(-11.85f, 1.9f, 90);
        house.Window(11.85f, 1.9f, -90);
    }
}
