using System;
using UnityEngine;
using Object = UnityEngine.Object;

public static partial class MidnightWingBuilder
{
    static void DressFinalChapel(Transform set, Material oak, Material brass, Material iron, Material fabric,
        Action<Vector3> candle)
    {
        var lead = Surface(10, "Chapel-Window-Lead", new Color(.07f, .075f, .12f));
        var blue = Surface(10, "Chapel-Glass-Indigo", new Color(.24f, .47f, .94f), .73f);
        var violet = Surface(10, "Chapel-Glass-Violet", new Color(.56f, .25f, .76f), .65f);
        var amber = Surface(10, "Chapel-Glass-Amber", new Color(.94f, .57f, .18f), .60f);
        var carpet = Surface(10, "Chapel-Processional-Red", new Color(.31f, .074f, .104f));
        var trim = Surface(10, "Chapel-Processional-Trim", new Color(.63f, .39f, .15f));

        var glazing = Group(set, "Stained glass and moonlight");
        ChapelGlass(glazing, new Vector3(0, .63f, 12.57f), 180, lead, blue, violet, amber);
        ChapelGlass(glazing, new Vector3(-11.61f, .59f, 1.75f), 90, lead, blue, violet, amber);
        ChapelGlass(glazing, new Vector3(11.61f, .59f, 1.75f), -90, lead, violet, blue, amber);
        MakeLight(glazing, "Blue light at the altar", new Vector3(0, 2.35f, 11.26f), new Color(.32f, .52f, 1), 3.6f, 5.5f);
        MakeLight(glazing, "Violet light in the transept", new Vector3(10.75f, 2.18f, 1.6f), new Color(.68f, .34f, .90f), 2.9f, 4.9f);

        var procession = Group(set, "Processional carpet and medallion");
        foreach (var strip in new[]
        {
            new Rect(-.94f, -12.45f, 1.88f, 8.70f),
            new Rect(-.94f, -3.75f, 1.88f, 12.3f),
            new Rect(-10.6f, .72f, 9.66f, 1.44f),
            new Rect(.94f, .72f, 9.66f, 1.44f)
        })
        {
            var point = new Vector3(strip.center.x, .036f, strip.center.y);
            Box(procession, "Faded processional carpet", point, new Vector3(strip.width, .012f, strip.height), carpet, false);
            if (strip.height > strip.width)
            {
                foreach (float side in new[] { -.84f, .84f })
                    Box(procession, "Woven gold border", point + new Vector3(side, .009f, 0), new Vector3(.052f, .007f, strip.height), trim, false);
            }
            else
            {
                foreach (float side in new[] { -.62f, .62f })
                    Box(procession, "Woven gold border", point + new Vector3(0, .009f, side), new Vector3(strip.width, .007f, .052f), trim, false);
            }
        }
        var center = new Vector3(0, .052f, 1.45f);
        ChapelDisc(procession, "Brass compass inlay", center, 2.68f, .015f, trim, Quaternion.identity);
        ChapelDisc(procession, "Dark field of the compass", center + Vector3.up * .009f, 2.45f, .014f, fabric, Quaternion.identity);
        for (int spoke = 0; spoke < 8; spoke++)
        {
            var rotation = Quaternion.Euler(0, spoke * 45, 0);
            Box(procession, "Compass embroidery", center + Vector3.up * .021f + rotation * Vector3.forward * .60f,
                new Vector3(spoke % 2 == 0 ? .139f : .068f, .012f, .96f), trim, false, rotation);
        }

        var organ = Group(set, "West transept pipe organ");
        var organBase = new Vector3(-8.4f, 0, 4.51f);
        Box(organ, "Panelled pipe organ case", organBase + Vector3.up * 1.17f, new Vector3(3.40f, 2.34f, .62f), oak, false);
        Box(organ, "Organ crowning rail", organBase + Vector3.up * 2.40f, new Vector3(3.58f, .18f, .76f), brass, false);
        Box(organ, "Organ keys", organBase + new Vector3(0, .89f, -.40f), new Vector3(1.15f, .10f, .22f), trim, false);
        for (int pipe = -5; pipe <= 5; pipe++)
        {
            float height = 1.22f - Mathf.Abs(pipe) * .107f;
            ChapelDisc(organ, "Tarnished organ pipe", organBase + new Vector3(pipe * .24f, 1.06f + height / 2, -.357f),
                .174f, height, pipe % 3 == 0 ? brass : trim, Quaternion.identity);
        }
        MakeLight(organ, "Faint organ niche glow", new Vector3(-8.4f, 2.3f, 3.7f), new Color(1, .52f, .24f), 2.0f, 4.5f);

        var shrine = Group(set, "East transept vigil wall");
        Box(shrine, "Carved votive cabinet", new Vector3(8.0f, .55f, -1.54f), new Vector3(3.26f, 1.10f, .59f), oak, false);
        Box(shrine, "Votive wall panel", new Vector3(8.0f, 1.74f, -1.79f), new Vector3(3.31f, 1.40f, .17f), fabric, false);
        for (int index = 0; index < 9; index++)
            candle(new Vector3(6.62f + .34f * index, 1.11f, -1.48f + (index % 2) * .14f));
        MakeLight(shrine, "Warm candle pool", new Vector3(8.0f, 1.61f, -.92f), new Color(1, .48f, .19f), 3.1f, 4.4f);

        var clockwork = Group(set, "Bell tower clockwork");
        Box(clockwork, "Clockwork support frame", new Vector3(7.58f, 1.34f, 10.56f), new Vector3(3.33f, 2.68f, .43f), oak, false);
        ChapelGear(clockwork, new Vector3(7.09f, 1.73f, 10.27f), 1.45f, brass, iron);
        ChapelGear(clockwork, new Vector3(8.29f, 1.00f, 10.24f), 1.06f, trim, iron);
        for (int link = 0; link < 9; link++)
            Box(clockwork, "Bell counterweight chain", new Vector3(6.32f, .5f + .23f * link, 10.22f),
                new Vector3(.065f, .25f, .065f), iron, false, Quaternion.Euler(0, 0, link % 2 == 0 ? 16f : -16f));
        ChapelDisc(clockwork, "Clock counterweight", new Vector3(6.32f, .33f, 10.22f), .27f, .36f, iron, Quaternion.identity);
    }

    static void ChapelGlass(Transform parent, Vector3 origin, float yaw, Material lead, Material outer,
        Material inner, Material gold)
    {
        Quaternion rotation = Quaternion.Euler(0, yaw, 0);
        Vector3 Local(float across, float up, float depth) => origin + rotation * new Vector3(across, up, depth);
        for (int column = -3; column <= 3; column++)
        {
            float height = 2.24f - Mathf.Abs(column) * .265f;
            float x = column * .37f;
            Box(parent, "Gothic window stone frame", Local(x, height / 2, 0),
                new Vector3(.376f, height + .12f, .10f), lead, false, rotation);
            float paneHeight = (height - .16f) / 4;
            for (int pane = 0; pane < 4; pane++)
            {
                Material glass = (pane + column + 6) % 4 == 0 ? gold : Mathf.Abs(column) < 2 ? inner : outer;
                Box(parent, "Lead-set stained glass pane", Local(x, .086f + paneHeight * (pane + .5f), .064f),
                    new Vector3(.324f, paneHeight - .027f, .033f), glass, false, rotation);
            }
        }
        Box(parent, "Stone window sill", Local(0, .005f, .08f), new Vector3(2.78f, .13f, .26f), lead, false, rotation);
    }

    static void ChapelGear(Transform parent, Vector3 center, float size, Material metal, Material axle)
    {
        var face = Quaternion.Euler(90, 0, 0);
        ChapelDisc(parent, "Brass clock gear", center, size, .094f, metal, face);
        ChapelDisc(parent, "Iron hub", center + Vector3.back * .076f, size * .29f, .15f, axle, face);
        for (int tooth = 0; tooth < 13; tooth++)
        {
            var rotation = Quaternion.Euler(0, 0, tooth * 360f / 13);
            Box(parent, "Clock gear tooth", center + rotation * Vector3.up * (size * .51f),
                new Vector3(size * .094f, size * .116f, .12f), metal, false, rotation);
        }
    }

    static void ChapelDisc(Transform parent, string name, Vector3 position, float diameter, float height,
        Material material, Quaternion rotation)
    {
        var disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        disc.name = name;
        disc.transform.SetParent(parent, false);
        disc.transform.SetPositionAndRotation(position, rotation);
        disc.transform.localScale = new Vector3(diameter, height * .5f, diameter);
        disc.GetComponent<Renderer>().sharedMaterial = material;
        Object.DestroyImmediate(disc.GetComponent<Collider>());
    }
}
