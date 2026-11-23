using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

// 独立 Unity 验证工程使用；不修改玩家存档或当前游戏场景。
public static class ShimmerRenderCheck
{
    private static Camera camera;
    private static RenderTexture target;
    private static Image card;
    private static int stage;
    private static double start;
    private static readonly float[] CaptureTimes = { 0.1f, 0.7f, 1.3f };
    private static readonly Vector2[] Centers = new Vector2[3];
    private static readonly int[] Counts = new int[3];
    private static Color[][] Captures = new Color[3][];
    private static string output;

    public static void Run()
    {
        try
        {
            output = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Results");
            Directory.CreateDirectory(output);
            var shader = Resources.Load<Shader>("EnchantedCardShimmer");
            if (shader == null || !shader.isSupported) throw new Exception("Shimmer shader missing or unsupported");
            camera = new GameObject("ValidationCamera").AddComponent<Camera>();
            camera.transform.position = new Vector3(0, 0, -10);
            camera.orthographic = true; camera.orthographicSize = 180;
            camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = Color.black;
            target = new RenderTexture(256, 360, 24);
            camera.targetTexture = target;
            var canvas = new GameObject("ValidationCanvas", typeof(Canvas)).GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = 1;
            card = new GameObject("Card", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            card.transform.SetParent(canvas.transform, false);
            card.rectTransform.sizeDelta = new Vector2(220, 308);
            card.sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, Texture2D.whiteTexture.width, Texture2D.whiteTexture.height), Vector2.one * 0.5f);
            EnchantedCardShimmer.Apply(card, true);
            start = EditorApplication.timeSinceStartup;
            EditorApplication.update += Step;
        }
        catch (Exception error) { Finish(false, error.ToString()); }
    }

    private static void Step()
    {
        try
        {
            if (EditorApplication.timeSinceStartup - start > 12) throw new Exception("Timed out waiting for render phases");
            if (EditorApplication.timeSinceStartup - start < CaptureTimes[stage]) return;
            Capture(stage);
            stage++;
            if (stage < 3) return;
            if (Counts[0] < 3000 || Counts[1] < 3000 || Counts[2] < 3000)
                throw new Exception("No visible full-card glint texture");
            int changed = 0;
            for (int i = 0; i < Captures[0].Length; i++)
                if (Mathf.Abs(Captures[0][i].g - Captures[1][i].g) > 0.025f) changed++;
            if (changed < 3000) throw new Exception("Glint texture did not visibly move between captures");
            EnchantedCardShimmer.Apply(card, false);
            Capture(3);
            if (CountsDisabled > 8) throw new Exception("Removing enchantment did not hide the effect");
            Finish(true, "PASS: GPU-rendered full-card purple glint is visible across three frames; " + changed + " pixels changed after 0.6 seconds; disabling the effect restores the original card.");
        }
        catch (Exception error) { Finish(false, error.ToString()); }
    }

    private static int CountsDisabled;
    private static void Capture(int index)
    {
        Canvas.ForceUpdateCanvases();
        camera.Render();
        var shader = Resources.Load<Shader>("EnchantedCardShimmer");
        foreach (var message in ShaderUtil.GetShaderMessages(shader))
            if (message.severity.ToString() == "Error") throw new Exception("Shader compilation failed: " + message.message);
        RenderTexture.active = target;
        var texture = new Texture2D(256, 360, TextureFormat.RGB24, false);
        texture.ReadPixels(new Rect(0, 0, 256, 360), 0, 0); texture.Apply();
        File.WriteAllBytes(Path.Combine(output, "frame-" + index + ".png"), texture.EncodeToPNG());
        var pixels = texture.GetPixels();
        int count = 0; Vector2 center = Vector2.zero;
        for (int y = 0; y < 360; y++) for (int x = 0; x < 256; x++)
        {
            Color p = pixels[y * 256 + x];
            if (p.b - p.g > 0.045f && p.r > 0.15f) { count++; center += new Vector2(x, y); }
        }
        if (index < 3) { Counts[index] = count; Centers[index] = count > 0 ? center / count : Vector2.zero; Captures[index] = pixels; }
        else CountsDisabled = count;
        UnityEngine.Object.DestroyImmediate(texture);
        RenderTexture.active = null;
    }

    private static void Finish(bool success, string message)
    {
        EditorApplication.update -= Step;
        Debug.Log(message);
        if (!string.IsNullOrEmpty(output)) File.WriteAllText(Path.Combine(output, "result.txt"), message);
        EditorApplication.Exit(success ? 0 : 1);
    }
}
