using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ImpossibleSpaces.UI
{
    /// <summary>The few uGUI pieces the HUD and menus are built from, in code, so no scene needs wiring.</summary>
    internal static class UiKit
    {
        internal static readonly Color Accent = new Color(0.35f, 0.85f, 1f);
        internal static readonly Color Panel = new Color(0.03f, 0.05f, 0.08f, 0.88f);

        internal static Canvas Canvas(string name, int order)
        {
            var go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = order;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            return canvas;
        }

        internal static RectTransform Rect(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        internal static Image Box(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size, Color color)
        {
            var image = Rect(parent, name, anchor, position, size).gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        internal static TextMeshProUGUI Text(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size,
            float fontSize, Color color, TextAlignmentOptions alignment)
        {
            var text = Rect(parent, name, anchor, position, size).gameObject.AddComponent<TextMeshProUGUI>();
            text.fontSize = fontSize;
            text.color = color;
            text.alignment = alignment;
            text.raycastTarget = false;
            return text;
        }

        internal static Button Button(Transform parent, string label, Vector2 position, Action clicked)
        {
            Image image = Box(parent, label, new Vector2(0.5f, 0.5f), position, new Vector2(420f, 62f),
                new Color(0.1f, 0.16f, 0.22f, 1f));
            image.raycastTarget = true;
            var button = image.gameObject.AddComponent<Button>();
            ColorBlock colors = button.colors;
            colors.highlightedColor = colors.selectedColor = new Color(1.9f, 2.2f, 2.4f);
            button.colors = colors;
            button.onClick.AddListener(() => clicked());
            Text(image.transform, "Label", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(420f, 62f), 28f,
                Color.white, TextAlignmentOptions.Center).text = label;
            return button;
        }

        internal static Slider Slider(Transform parent, string label, Vector2 position, float min, float max, float value,
            Action<float> changed)
        {
            var anchor = new Vector2(0.5f, 0.5f);
            Text(parent, label + " Label", anchor, position + new Vector2(-190f, 0f), new Vector2(260f, 40f), 24f,
                Color.white, TextAlignmentOptions.Left).text = label;
            Image track = Box(parent, label, anchor, position + new Vector2(140f, 0f), new Vector2(360f, 10f),
                new Color(0.2f, 0.28f, 0.36f, 1f));
            track.raycastTarget = true;
            var slider = track.gameObject.AddComponent<Slider>();
            RectTransform fill = Box(track.transform, "Fill", Vector2.zero, Vector2.zero, Vector2.zero, Accent).rectTransform;
            Image handle = Box(track.transform, "Handle", anchor, Vector2.zero, new Vector2(18f, 18f), Color.white);
            handle.raycastTarget = true;
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = Vector2.one;
            fill.offsetMin = fill.offsetMax = Vector2.zero;
            slider.fillRect = fill;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.minValue = min;
            slider.maxValue = max;
            slider.SetValueWithoutNotify(value);
            slider.onValueChanged.AddListener(v => changed(v));
            return slider;
        }
    }
}
