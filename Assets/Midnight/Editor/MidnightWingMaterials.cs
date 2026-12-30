using System.IO;
using UnityEditor;
using UnityEngine;

static class MidnightWingMaterials
{
    const int Size = 256;
    const int PlankRows = 6;

    static Texture2D woodColor, woodNormal, woodMask;
    static Texture2D stoneColor, stoneNormal, stoneMask;

    internal static void Bake(string folder)
    {
        BakeSurface(folder, "Oak", true, out woodColor, out woodNormal, out woodMask);
        BakeSurface(folder, "FracturedStone", false, out stoneColor, out stoneNormal, out stoneMask);
    }

    internal static void Apply(Material material, bool wood)
    {
        material.SetTexture("_BaseMap", wood ? woodColor : stoneColor);
        material.SetTexture("_BumpMap", wood ? woodNormal : stoneNormal);
        material.SetTexture("_MetallicGlossMap", wood ? woodMask : stoneMask);
        material.SetTexture("_OcclusionMap", wood ? woodMask : stoneMask);
        material.SetFloat("_OcclusionStrength", wood ? .72f : .9f);
        material.SetFloat("_BumpScale", wood ? .74f : 1.15f);
        material.SetFloat("_Smoothness", 1);
        material.SetFloat("_Metallic", 0);
        material.SetFloat("_SmoothnessTextureChannel", 0);
        material.EnableKeyword("_NORMALMAP");
        material.EnableKeyword("_METALLICSPECGLOSSMAP");
        material.EnableKeyword("_OCCLUSIONMAP");
        material.DisableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A");
    }

    static void BakeSurface(string folder, string name, bool wood, out Texture2D albedo, out Texture2D normal, out Texture2D mask)
    {
        var height = new float[Size * Size];
        var color = new Color32[height.Length];
        var shading = new Color32[height.Length];
        var normals = new Color32[height.Length];
        for (int row = 0; row < Size; row++)
        for (int column = 0; column < Size; column++)
        {
            int index = row * Size + column;
            float across = (column + .5f) / Size;
            float along = (row + .5f) / Size;
            if (wood) Timber(across, along, out height[index], out color[index], out shading[index]);
            else Stone(across, along, out height[index], out color[index], out shading[index]);
        }
        for (int row = 0; row < Size; row++)
        for (int column = 0; column < Size; column++)
        {
            float dx = height[row * Size + Wrap(column + 1, Size)] - height[row * Size + Wrap(column - 1, Size)];
            float dy = height[Wrap(row + 1, Size) * Size + column] - height[Wrap(row - 1, Size) * Size + column];
            var direction = new Vector3(-dx * 6, -dy * 6, 1).normalized;
            normals[row * Size + column] = new Color(direction.x * .5f + .5f, direction.y * .5f + .5f, direction.z * .5f + .5f, 1);
        }
        albedo = Write(folder + "/" + name + "-Albedo.png", color, TextureImporterType.Default, true);
        normal = Write(folder + "/" + name + "-Normal.png", normals, TextureImporterType.NormalMap, false);
        mask = Write(folder + "/" + name + "-AO-Smoothness.png", shading, TextureImporterType.Default, false);
    }

    static void Timber(float across, float along, out float height, out Color32 color, out Color32 shading)
    {
        float board = across * PlankRows;
        int strip = Mathf.FloorToInt(board);
        float stagger = Hash(strip, 11);
        float seam = Edge(board);
        float join = Edge(along + stagger);
        float bevel = Mathf.Min(Mathf.SmoothStep(0, 1, seam * 24), Mathf.SmoothStep(0, 1, join * 75));
        float warp = Noise(across, along, 9, 4);
        float rings = .5f + .5f * Mathf.Sin(6.283185f * (across * 78 + along + warp * 2.7f));
        float fibers = Noise(across, along, 120, 5);
        float wear = Noise(across, along, 13, 10);
        height = bevel * (.45f + .055f * rings + .062f * fibers);
        float warmth = .14f + .15f * Hash(strip, 3) + .1f * wear + .09f * rings + .08f * fibers;
        color = Color.Lerp(new Color(.13f, .068f, .04f), new Color(.83f, .54f, .29f), warmth * bevel + .10f);
        shading = Packed(Mathf.Lerp(.36f, .93f, bevel), .83f - wear * .20f + .09f * (1 - bevel));
    }

    static void Stone(float across, float along, out float height, out Color32 color, out Color32 shading)
    {
        float warp = Noise(across, along, 17, 17) - .5f;
        float staggered = across * 3 + (Mathf.FloorToInt(along * 4) % 2) * .5f;
        float bevel = Mathf.Clamp01(Mathf.Min(Edge(staggered + warp * .035f), Edge(along * 4 + warp * .035f)) * 18);
        float fracture = VoronoiGap(across + warp * .028f, along + warp * .028f);
        float crack = Mathf.SmoothStep(0, 1, (fracture - .008f) * 20);
        float chips = Noise(across, along, 34, 28);
        float dust = Noise(across, along, 91, 91);
        height = bevel * (.33f + .24f * crack + .11f * chips + .055f * dust);
        float tone = bevel * (.22f + .30f * crack + .24f * chips + .13f * dust);
        color = Color.Lerp(new Color(.085f, .09f, .11f), new Color(.65f, .63f, .57f), tone);
        shading = Packed(Mathf.Lerp(.27f, .92f, bevel * crack), .94f - chips * .18f);
    }

    static Color32 Packed(float occlusion, float roughness) => new Color(0, Mathf.Clamp01(occlusion), 0, 1 - Mathf.Clamp01(roughness));
    static float Edge(float value)
    {
        float fraction = value - Mathf.Floor(value);
        return Mathf.Min(fraction, 1 - fraction);
    }

    static float VoronoiGap(float across, float along)
    {
        const int count = 7;
        float sampleX = across * count;
        float sampleY = along * count;
        int cellX = Mathf.FloorToInt(sampleX);
        int cellY = Mathf.FloorToInt(sampleY);
        float closest = float.MaxValue, next = float.MaxValue;
        for (int offsetY = -1; offsetY <= 1; offsetY++)
        for (int offsetX = -1; offsetX <= 1; offsetX++)
        {
            int coordX = cellX + offsetX, coordY = cellY + offsetY;
            int wrappedX = Wrap(coordX, count), wrappedY = Wrap(coordY, count);
            float dx = coordX + .11f + Hash(wrappedX, wrappedY) * .78f - sampleX;
            float dy = coordY + .11f + Hash(wrappedY + 97, wrappedX) * .78f - sampleY;
            float distance = dx * dx + dy * dy;
            if (distance < closest) { next = closest; closest = distance; }
            else if (distance < next) next = distance;
        }
        return Mathf.Sqrt(next) - Mathf.Sqrt(closest);
    }

    static float Noise(float across, float along, int width, int depth)
    {
        float sampleX = across * width, sampleY = along * depth;
        int cellX = Mathf.FloorToInt(sampleX), cellY = Mathf.FloorToInt(sampleY);
        float blendX = Mathf.SmoothStep(0, 1, sampleX - cellX);
        float blendY = Mathf.SmoothStep(0, 1, sampleY - cellY);
        int left = Wrap(cellX, width), right = Wrap(cellX + 1, width);
        int bottom = Wrap(cellY, depth), top = Wrap(cellY + 1, depth);
        return Mathf.Lerp(Mathf.Lerp(Hash(left, bottom), Hash(right, bottom), blendX),
            Mathf.Lerp(Hash(left, top), Hash(right, top), blendX), blendY);
    }

    static int Wrap(int value, int extent) => (value % extent + extent) % extent;

    static float Hash(int across, int along)
    {
        unchecked
        {
            uint hash = (uint)across * 374761393u + (uint)along * 668265263u + 1013904223u;
            hash = (hash ^ (hash >> 13)) * 1274126177u;
            return ((hash ^ (hash >> 16)) & 0xffff) / 65535f;
        }
    }

    static Texture2D Write(string path, Color32[] pixels, TextureImporterType type, bool srgb)
    {
        var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false, !srgb);
        texture.SetPixels32(pixels);
        texture.Apply();
        File.WriteAllBytes(path, texture.EncodeToPNG());
        Object.DestroyImmediate(texture);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = type;
        importer.sRGBTexture = srgb;
        importer.mipmapEnabled = true;
        importer.wrapMode = TextureWrapMode.Repeat;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
}
