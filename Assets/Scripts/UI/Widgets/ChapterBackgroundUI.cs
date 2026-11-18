using UnityEngine;
using UnityEngine.UI;

/// <summary>章节面板共用背景，保持比例并覆盖整个面板。</summary>
public static class ChapterBackgroundUI
{
    public static Sprite Load(int actId)
    {
        string key = actId == 2 ? "BackGrounds/DarkCavern" : "BackGrounds/Wilderness";
        return Res.Load<Sprite>(key);
    }

    public static void Apply(Transform panel, int actId)
    {
        var existing = panel.Find("ChapterBackground");
        Image image;
        if (existing == null)
        {
            var background = new GameObject("ChapterBackground", typeof(RectTransform),
                typeof(Image), typeof(AspectRatioFitter));
            background.transform.SetParent(panel, false);
            image = background.GetComponent<Image>();
        }
        else
        {
            image = existing.GetComponent<Image>();
        }

        image.transform.SetAsFirstSibling();
        image.sprite = Load(actId);
        image.color = image.sprite != null ? Color.white : Color.black;
        image.type = Image.Type.Simple;
        image.raycastTarget = false;
        var fitter = image.GetComponent<AspectRatioFitter>();
        fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        fitter.aspectRatio = image.sprite != null
            ? image.sprite.rect.width / image.sprite.rect.height : 1f;
    }
}
