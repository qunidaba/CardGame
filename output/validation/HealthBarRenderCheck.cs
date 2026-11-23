using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static class HealthBarRenderCheck
{
    private static readonly MethodInfo Advance = typeof(HealthBarFrame).GetMethod("Advance", BindingFlags.Instance | BindingFlags.NonPublic);
    public static void Run()
    {
        try
        {
            var camera = new GameObject("Camera").AddComponent<Camera>();
            camera.transform.position = new Vector3(0, 0, -10);
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.06f, 0.07f, 0.10f);
            var target = new RenderTexture(640, 180, 24);
            camera.targetTexture = target;
            var canvas = new GameObject("Canvas", typeof(Canvas)).GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 1;
            for (int index = 0; index < 2; index++)
            {
                var image = new GameObject("Bar", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                image.transform.SetParent(canvas.transform, false);
                image.rectTransform.sizeDelta = new Vector2(index == 0 ? 460 : 200, 18);
                image.rectTransform.anchoredPosition = new Vector2(0, index == 0 ? 35 : -35);
                image.sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 2, 2), Vector2.one * .5f);
                image.color = new Color(.85f, .3f, .3f);
                image.type = Image.Type.Filled;
                image.fillMethod = Image.FillMethod.Horizontal;
                HealthBarFrame.Apply(image, index == 1);
                HealthBarFrame.SetValue(image, 1);
                var frame = image.GetComponentInChildren<HealthBarFrame>();
                HealthBarFrame.SetValue(image, .6f);
                Require(image.fillAmount == 1, "Damage snapped instead of animating");
                Advance.Invoke(frame, new object[] { .1f });
                Require(image.fillAmount == 1, "Damage highlight did not hold briefly");
                Advance.Invoke(frame, new object[] { .1f });
                Require(image.fillAmount > .6f && image.fillAmount < 1, "No intermediate damage value");
                float middle = image.fillAmount;
                HealthBarFrame.SetValue(image, .6f);
                Advance.Invoke(frame, new object[] { 0f });
                Require(Mathf.Approximately(image.fillAmount, middle), "Duplicate refresh restarted animation");
                HealthBarFrame.SetValue(image, .2f);
                Require(Mathf.Approximately(image.fillAmount, middle), "Combo jumped the bar");
                Advance.Invoke(frame, new object[] { .18f });
                Require(image.fillAmount < middle && image.fillAmount > .2f, "Combo failed to continue draining");
                Advance.Invoke(frame, new object[] { 1f });
                Require(Mathf.Approximately(image.fillAmount, .2f) && !frame.IsAnimating, "Drain did not finish");
                HealthBarFrame.SetValue(image, .8f);
                Require(Mathf.Approximately(image.fillAmount, .8f), "Healing did not sync");
                HealthBarFrame.Apply(image, index == 1);
                HealthBarFrame.SetValue(image, .5f);
                Require(Mathf.Approximately(image.fillAmount, .5f), "New battle did not reset");
                var outline = image.transform.Find("HealthBarFrame/Outline").GetComponent<Image>();
                Require(outline.sprite != null && outline.type == Image.Type.Sliced, "Generated frame failed to load");
                Require(outline.sprite.texture.width == 2060, "Unexpected frame dimensions");
                HealthBarFrame.SetValue(image, .2f);
            }
            Canvas.ForceUpdateCanvases();
            camera.Render();
            RenderTexture.active = target;
            var capture = new Texture2D(640, 180, TextureFormat.RGBA32, false);
            capture.ReadPixels(new Rect(0,0,640,180),0,0);
            capture.Apply();
            int highlighted = 0;
            foreach (var pixel in capture.GetPixels())
                if (pixel.r > .95f && pixel.g > .65f && pixel.g < .95f && pixel.b < .7f) highlighted++;
            Require(highlighted > 1000, "Damage segment did not render in a distinct color");
            string output = Path.Combine(Directory.GetParent(Application.dataPath).FullName,"Results");
            Directory.CreateDirectory(output);
            File.WriteAllBytes(Path.Combine(output,"health-bars.png"),capture.EncodeToPNG());
            Debug.Log("HEALTH_BAR_PASS: damage segment renders visibly; hold, intermediate drain, repeat refresh, combo, completion, heal and new battle reset verified.");
            EditorApplication.Exit(0);
        }
        catch(Exception error) { Debug.LogError(error); EditorApplication.Exit(1); }
    }
    private static void Require(bool condition, string message) { if(!condition) throw new Exception(message); }
}
