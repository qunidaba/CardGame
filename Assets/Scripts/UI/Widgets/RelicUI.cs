using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Roguelike.Data;

namespace Roguelike
{
    /// <summary>
    /// 遗物UI组件：显示遗物图标、名称、描述
    /// </summary>
    public class RelicUI : MonoBehaviour
    {
        [Header("UI 引用")]
        public Image iconImage;
        public TextMeshProUGUI nameText;
        public TextMeshProUGUI descriptionText;

        private RelicData relicData;

        public void Init(RelicData data)
        {
            relicData = data;
            if (nameText != null)
                nameText.text = data.name;
            if (descriptionText != null)
                descriptionText.text = data.description;

            // 加载图标
            if (iconImage != null)
            {
                var sprite = !string.IsNullOrEmpty(data.iconPath)
                    ? Res.Load<Sprite>(data.iconPath) : null;
                iconImage.sprite = sprite;
                iconImage.enabled = sprite != null;
                iconImage.preserveAspect = true;
            }
        }

        public RelicData GetRelicData() => relicData;
    }
}
