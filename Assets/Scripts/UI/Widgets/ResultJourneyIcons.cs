using System.Collections.Generic;
using UnityEngine;

/// <summary>轨迹类型的像素标记；敌人、遗物及药水使用原有图片。</summary>
public static class ResultJourneyIcons
{
    private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();
    public static Sprite Get(string kind)
    {
        if (Cache.TryGetValue(kind, out var sprite)) return sprite;
        if (kind == "Spade" || kind == "Heart" || kind == "Club" || kind == "Diamond" || kind == "Shop")
        {
            var sprites = Res.LoadAll<Sprite>(kind == "Shop" ? "Battle/JourneyShopIcon" : "Battle/Suit" + kind);
            if (sprites != null && sprites.Length > 0)
            {
                Cache[kind] = sprites[0];
                return sprites[0];
            }
            return null;
        }
        var texture = new Texture2D(24, 24, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Point; texture.wrapMode = TextureWrapMode.Clamp;
        var pixels = new Color[576];
        for (int y = 0; y < 24; y++)
        for (int x = 0; x < 24; x++)
        {
            bool on;
            switch (kind)
            {
                case "Event": on = x >= 5 && x <= 18 && y >= 3 && y <= 20
                    && (x == 5 || x == 18 || y == 3 || y == 20 || Mathf.Abs(x - 12) + Mathf.Abs(y - 12) <= 3); break;
                case "Boss": on = y >= 6 && y <= 10 && x >= 4 && x <= 19
                    || y >= 11 && y <= 18 && (Mathf.Abs(x - 5) <= 1 || Mathf.Abs(x - 12) <= 1 || Mathf.Abs(x - 18) <= 1)
                    || y >= 10 && y <= 13 && x >= 4 && x <= 19; break;
                case "Potion": on = x >= 9 && x <= 14 && y >= 15 && y <= 20 || x >= 6 && x <= 17 && y >= 4 && y <= 14; break;
                case "Relic": on = Mathf.Abs(x - 12) + Mathf.Abs(y - 12) <= 8; break;
                default: on = Mathf.Abs(x - y) <= 1 && x >= 5 && x <= 19
                    || Mathf.Abs(x + y - 23) <= 1 && x >= 4 && x <= 18
                    || y == 6 && (x >= 3 && x <= 9 || x >= 14 && x <= 20); break;
            }
            pixels[y * 24 + x] = on ? Color.white : Color.clear;
        }
        texture.SetPixels(pixels); texture.Apply(false, true);
        sprite = Sprite.Create(texture, new Rect(0, 0, 24, 24), Vector2.one * 0.5f, 100, 0, SpriteMeshType.FullRect);
        Cache[kind] = sprite;
        return sprite;
    }

}
