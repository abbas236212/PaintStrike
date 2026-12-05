#if UNITY_EDITOR
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

/// <summary>
/// Small helper functions to create uGUI elements from code
/// (canvas, panels, texts, buttons, sliders) with the Paint Strike style.
/// </summary>
public static partial class PaintStrikeBuilder
{
    // ---- style colours (bright theme) ----
    public static readonly Color Orange = new Color(1f, 0.48f, 0.1f);
    public static readonly Color Blue = new Color(0.12f, 0.6f, 1f);
    public static readonly Color Green = new Color(0.18f, 0.8f, 0.42f);
    public static readonly Color Pink = new Color(1f, 0.25f, 0.5f);
    public static readonly Color Ink = new Color(0.1f, 0.14f, 0.2f);
    public static readonly Color PanelWhite = new Color(1f, 1f, 1f, 0.93f);
    public static readonly Color DarkGlass = new Color(0.08f, 0.11f, 0.16f, 0.72f);

    static Font fTitle, fBold, fBody;
    static void LoadFonts()
    {
        fTitle = FontAsset("Bungee-Regular");
        fBold = FontAsset("Oswald");
        fBody = FontAsset("Oswald");   // Montserrat variable font renders too thin in uGUI
        Font fallback = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (fTitle == null) fTitle = fallback;
        if (fBold == null) fBold = fallback;
        if (fBody == null) fBody = fallback;
    }

    public static Canvas MakeCanvas(string name, int order = 0)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var c = go.AddComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = order;
        var scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        go.AddComponent<GraphicRaycaster>();
        return c;
    }

    public static void MakeEventSystem()
    {
        var es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        es.AddComponent<InputSystemUIInputModule>();   // new Input System UI module
    }

    public static RectTransform Rect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size, Vector2? pivot = null)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = anchorMin; rt.anchorMax = anchorMax;
        rt.pivot = pivot ?? new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos; rt.sizeDelta = size;
        return rt;
    }

    public static RectTransform Stretch(string name, Transform parent)
    {
        var rt = Rect(name, parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        return rt;
    }

    public static Image Img(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, Color color, string sprite = "panel_round", bool raycast = false)
    {
        var rt = Rect(name, parent, anchor, anchor, pos, size);
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite != null ? Spr(sprite) : null;
        img.type = sprite != null && (sprite.Contains("round")) ? Image.Type.Sliced : Image.Type.Simple;
        img.color = color;
        img.raycastTarget = raycast;
        return img;
    }

    public enum FontKind { Title, Bold, Body }

    public static Text Txt(string name, Transform parent, string text, FontKind font, int size, Color color, TextAnchor align,
                           Vector2 anchor, Vector2 pos, Vector2 boxSize, bool shadow = false)
    {
        var rt = Rect(name, parent, anchor, anchor, pos, boxSize);
        var t = rt.gameObject.AddComponent<Text>();
        t.text = text;
        t.font = font == FontKind.Title ? fTitle : (font == FontKind.Bold ? fBold : fBody);
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        if (shadow)
        {
            var s = rt.gameObject.AddComponent<Shadow>();
            s.effectColor = new Color(0, 0, 0, 0.45f);
            s.effectDistance = new Vector2(3, -3);
        }
        return t;
    }

    /// Rounded button with label. 'action' is a method on a MonoBehaviour in the scene (saved as persistent listener).
    public static Button Btn(string name, Transform parent, string label, Vector2 anchor, Vector2 pos, Vector2 size, Color color,
                             UnityAction action, int fontSize = 40, Color? textColor = null)
    {
        var img = Img(name, parent, anchor, pos, size, color, "button_round", true);
        var b = img.gameObject.AddComponent<Button>();
        var cb = b.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(1f, 1f, 1f, 0.85f);
        cb.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
        cb.disabledColor = new Color(0.6f, 0.6f, 0.6f, 0.5f);
        cb.fadeDuration = 0.08f;
        b.colors = cb;
        var sh = img.gameObject.AddComponent<Shadow>(); sh.effectColor = new Color(0, 0, 0, 0.25f); sh.effectDistance = new Vector2(0, -6);
        Txt("Label", img.transform, label, FontKind.Bold, fontSize, textColor ?? Color.white, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), Vector2.zero, size);
        if (action != null) UnityEventTools.AddPersistentListener(b.onClick, action);
        return b;
    }

    public static Button BtnInt(string name, Transform parent, string label, Vector2 anchor, Vector2 pos, Vector2 size, Color color,
                                UnityAction<int> action, int arg, int fontSize = 40)
    {
        var b = Btn(name, parent, label, anchor, pos, size, color, null, fontSize);
        UnityEventTools.AddIntPersistentListener(b.onClick, action, arg);
        return b;
    }

    /// Text input box (used for the player name).
    public static InputField MakeInput(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        var bg = Img(name, parent, anchor, pos, size, new Color(0, 0, 0, 0.08f), "button_round", true);
        var input = bg.gameObject.AddComponent<InputField>();
        var text = Txt("Text", bg.transform, "", FontKind.Bold, 30, Ink, TextAnchor.MiddleLeft, new Vector2(0.5f, 0.5f), Vector2.zero, size - new Vector2(30, 6));
        text.supportRichText = false;
        var ph = Txt("Placeholder", bg.transform, "TYPE YOUR NAME", FontKind.Bold, 30, new Color(Ink.r, Ink.g, Ink.b, 0.35f), TextAnchor.MiddleLeft, new Vector2(0.5f, 0.5f), Vector2.zero, size - new Vector2(30, 6));
        input.textComponent = text;
        input.placeholder = ph;
        input.characterLimit = 12;
        input.targetGraphic = bg;
        return input;
    }

    public static Slider MakeSlider(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, float min, float max, Color fill)
    {
        var rt = Rect(name, parent, anchor, anchor, pos, size);
        var slider = rt.gameObject.AddComponent<Slider>();
        var bg = Img("Background", rt, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size.x, 18), new Color(0, 0, 0, 0.18f), "button_round");
        var fillArea = Rect("Fill Area", rt, new Vector2(0, 0.5f), new Vector2(1, 0.5f), Vector2.zero, new Vector2(-20, 18));
        var fillImg = Img("Fill", fillArea, new Vector2(0, 0.5f), Vector2.zero, new Vector2(20, 18), fill, "button_round");
        fillImg.rectTransform.anchorMin = new Vector2(0, 0); fillImg.rectTransform.anchorMax = new Vector2(1, 1); fillImg.rectTransform.sizeDelta = Vector2.zero;
        var handleArea = Rect("Handle Slide Area", rt, new Vector2(0, 0.5f), new Vector2(1, 0.5f), Vector2.zero, new Vector2(-30, 40));
        var handle = Img("Handle", handleArea, new Vector2(0, 0.5f), Vector2.zero, new Vector2(40, 40), Color.white, "circle", true);
        handle.rectTransform.anchorMin = new Vector2(0, 0); handle.rectTransform.anchorMax = new Vector2(0, 1); handle.rectTransform.sizeDelta = new Vector2(40, 0);
        var hs = handle.gameObject.AddComponent<Shadow>(); hs.effectDistance = new Vector2(0, -3);
        slider.fillRect = fillImg.rectTransform;
        slider.handleRect = handle.rectTransform;
        slider.targetGraphic = handle;
        slider.minValue = min; slider.maxValue = max;
        return slider;
    }
}
#endif
