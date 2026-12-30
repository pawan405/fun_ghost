using UnityEngine;
using UnityEngine.UI;

public sealed class MidnightClockGraphic : MaskableGraphic
{
    const int Segments = 120;

    static readonly Color Brass = new Color32(225, 179, 109, 255);
    static readonly Color Ivory = new Color32(243, 235, 218, 255);

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Ring(mesh, 0, 286, new Color(.27f, .35f, .29f, .78f), Color.clear);
        Ring(mesh, 0, 206, new Color(.08f, .13f, .12f), new Color(.12f, .19f, .17f));
        Ring(mesh, 207, 210, Brass * .75f, Brass * .22f);
        Ring(mesh, 199, 201, Brass * .50f, Brass * .50f);
        Ring(mesh, 187, 188, Brass * .30f, Brass * .30f);
        Ring(mesh, 114, 115, Brass * .18f, Brass * .18f);

        for (int tick = 0; tick < 60; tick++)
        {
            bool hour = tick % 5 == 0;
            float turn = tick / 60f;
            Line(mesh, Point(turn, hour ? 162 : 175), Point(turn, 183), hour ? 2 : 1, hour ? Brass : Brass * .55f);
        }
        Line(mesh, new Vector2(0, -25), Point(-.006f, 119), 2, Ivory);
        Line(mesh, Vector2.zero, Point(-.027f, 81), 4, Brass);
        Ring(mesh, 0, 5, Brass, Brass);
    }

    static Vector2 Point(float turn, float radius)
    {
        float angle = turn * Mathf.PI * 2;
        return new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * radius;
    }

    static void Ring(VertexHelper mesh, float inner, float outer, Color inside, Color outside)
    {
        for (int segment = 0; segment < Segments; segment++)
        {
            float from = segment / (float)Segments;
            float to = (segment + 1) / (float)Segments;
            Quad(mesh, Point(from, inner), Point(from, outer), Point(to, outer), Point(to, inner),
                inside, outside, outside, inside);
        }
    }

    static void Line(VertexHelper mesh, Vector2 start, Vector2 end, float width, Color tint)
    {
        var delta = (end - start).normalized;
        var side = new Vector2(-delta.y, delta.x) * (width / 2);
        Quad(mesh, start + side, end + side, end - side, start - side, tint, tint, tint, tint);
    }

    static void Quad(VertexHelper mesh, Vector2 first, Vector2 second, Vector2 third, Vector2 fourth,
        Color firstColor, Color secondColor, Color thirdColor, Color fourthColor)
    {
        int start = mesh.currentVertCount;
        mesh.AddVert(first, firstColor, Vector2.zero);
        mesh.AddVert(second, secondColor, Vector2.zero);
        mesh.AddVert(third, thirdColor, Vector2.zero);
        mesh.AddVert(fourth, fourthColor, Vector2.zero);
        mesh.AddTriangle(start, start + 1, start + 2);
        mesh.AddTriangle(start, start + 2, start + 3);
    }
}
