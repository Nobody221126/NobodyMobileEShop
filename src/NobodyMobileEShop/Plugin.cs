using System;
using System.Collections.Generic;
using System.IO;
using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using FrameWork;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace NobodyMobileEShop;

[BepInPlugin("com.nobodymobileeshop.plugin", "Nobody Mobile eShop", "1.0.0")]
public sealed class Plugin : BasePlugin
{
    internal static ManualLogSource Logger { get; private set; } = null!;

    public override void Load()
    {
        Logger = Log;
        AddComponent<PhoneShopShortcut>();
        Log.LogInfo("Mobile eShop prototype loaded.");
    }
}

public sealed class PhoneShopShortcut : MonoBehaviour
{
    // The PC's dBay callback checks this item before opening My Shop.
    private const int PcShopRequiredItemId = 19;
    private const float ScanInterval = 0.25f;
    private const string ShortcutName = "NobodyMobileEShop.Shortcut";

    private readonly ShopOpenGuard _guard = new();
    private PhonePanel? _phone;
    private RectTransform? _desktop;
    private Button? _shortcut;
    private Sprite? _icon;
    private float _nextScan;
    private string? _lastWarning;
    private Vector2 _desktopSize;

    public PhoneShopShortcut(IntPtr pointer) : base(pointer) { }

    public void Update()
    {
        float now = Time.unscaledTime;
        if (now < _nextScan)
            return;
        _nextScan = now + ScanInterval;

        try
        {
            GameManager? game = GameManager.Instance;
            UIManager? ui = game == null ? null : game.GetUIManager();
            if (ui == null)
            {
                RemoveShortcut();
                _guard.Finish();
                return;
            }

            BasePanel? shop = FindPanel(ui, PanelName.OnlineShopPanel);
            bool shopShowing = IsVisible(shop);
            bool shopLoading = ui.LoadingPanelName == PanelName.OnlineShopPanel;
            if (_guard.IsPending && shopShowing)
            {
                _guard.Finish();
                OnLineShopSystem? shown = shop!.TryCast<OnlineShopPanel>()?._OnLineShopSystem;
                OnLineShopSystem? live = game!.GetPlayerManager()?.GetOnLineShopSystem;
                Plugin.Logger.LogInfo($"eShop opened My Shop; sameShop={shown != null && live != null && shown.Pointer == live.Pointer}.");
            }
            else if (_guard.HasTimedOut(now, shopLoading))
            {
                _guard.Finish();
                Plugin.Logger.LogWarning("eShop did not observe My Shop after the open request.");
            }

            BasePanel? panel = FindPanel(ui, PanelName.PhonePanel);
            if (!IsVisible(panel))
                return;
            PhonePanel? phone = panel!.TryCast<PhonePanel>();
            GameObject? desktopObject = phone?.desktop;
            if (phone == null || desktopObject == null || !desktopObject.activeInHierarchy)
                return;
            RectTransform? desktop = FindRect(desktopObject);
            if (desktop == null)
                return;

            if (_phone != phone || _desktop != desktop || _desktopSize != desktop.rect.size)
                RemoveShortcut();
            if (_shortcut == null)
                TryCreateShortcut(phone, desktop);
            if (_shortcut != null)
                _shortcut.interactable = !_guard.IsPending && !shopShowing && !shopLoading && CanOpenShop(game!);
        }
        catch (Exception ex)
        {
            WarnOnce($"refresh failed: {ex}");
        }
    }

    public void OnDestroy()
    {
        RemoveShortcut();
        if (_icon != null)
        {
            Object.Destroy(_icon.texture);
            Object.Destroy(_icon);
        }
    }

    private void OpenShop()
    {
        bool began = false;
        try
        {
            GameManager? game = GameManager.Instance;
            if (game == null || _desktop == null || !_desktop.gameObject.activeInHierarchy ||
                !IsVisible(_phone) || !CanOpenShop(game))
                return;

            UIManager? ui = game.GetUIManager();
            if (ui == null || !_guard.TryBegin(Time.unscaledTime,
                    IsVisible(FindPanel(ui, PanelName.OnlineShopPanel)),
                    ui.LoadingPanelName == PanelName.OnlineShopPanel))
                return;

            began = true;
            if (_shortcut != null)
                _shortcut.interactable = false;
            Plugin.Logger.LogInfo("eShop requested My Shop through UIManager.");
            // Match the home PC: false plus a non-null, empty object array.
            // UIManager owns the transition from the phone and the native close path.
            ui.ShowPanel(PanelName.OnlineShopPanel, false, new Il2CppReferenceArray<Il2CppSystem.Object>(0));
        }
        catch (Exception ex)
        {
            if (began)
                _guard.Finish();
            WarnOnce($"open failed ({ex.GetType().Name}): {ex.Message}");
        }
    }

    private static bool CanOpenShop(GameManager game)
    {
        PlayerManager? player = game.GetPlayerManager();
        OnLineShopSystem? shop = player?.GetOnLineShopSystem;
        return shop != null && shop.isOpen && shop._model != null &&
            player?.GetPlayerDataSystem?.isHoldId(PcShopRequiredItemId) == true;
    }

    private static BasePanel? FindPanel(UIManager ui, PanelName name)
    {
        var panels = ui.panelInstanceDic;
        return panels != null && panels.TryGetValue(name, out BasePanel panel) ? panel : null;
    }

    private static bool IsVisible(BasePanel? panel) =>
        panel != null && panel.isShowing && panel.gameObject.activeInHierarchy;

    private void TryCreateShortcut(PhonePanel phone, RectTransform desktop)
    {
        Button? dBay = phone.taohuoBtn;
        RectTransform? source = dBay == null ? null : FindRect(dBay.gameObject);
        if (source == null || !source.IsChildOf(desktop))
        {
            WarnOnce("waiting for the phone desktop's dBay icon.");
            return;
        }

        List<Box> occupied = new();
        foreach (Component button in desktop.GetComponentsInChildren(Il2CppType.Of<Button>(), true))
        {
            if (button.gameObject.name == ShortcutName)
                continue;
            RectTransform? rect = FindRect(button.gameObject);
            if (rect != null && rect != desktop)
            {
                Box box = RelativeBox(desktop, rect);
                if (box.Width > 0 && box.Height > 0)
                    occupied.Add(box);
            }
        }

        Rect desktopRect = desktop.rect;
        Box desktopBounds = new(desktopRect.xMin, desktopRect.yMin, desktopRect.xMax, desktopRect.yMax);
        if (ShortcutLayout.FindSlot(desktopBounds, RelativeBox(desktop, source), occupied) is not Box slot)
        {
            WarnOnce("could not find a free eShop shortcut slot on the phone desktop.");
            return;
        }

        GameObject? tile = null;
        try
        {
            tile = new GameObject(ShortcutName, new[] { Il2CppType.Of<RectTransform>() });
            tile.layer = desktop.gameObject.layer;
            tile.transform.SetParent(desktop, false);
            RectTransform rect = FindRect(tile)
                ?? throw new InvalidOperationException("eShop tile has no RectTransform.");
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(slot.Width, slot.Height);
            rect.anchoredPosition = new Vector2(slot.CenterX, slot.CenterY) - desktopRect.center;
            LayoutElement layout = new(tile.AddComponent(Il2CppType.Of<LayoutElement>()).Pointer);
            layout.ignoreLayout = true;

            Box sourceBounds = RelativeBox(desktop, source);
            Image? sourceImage = dBay!.targetGraphic?.TryCast<Image>();
            RectTransform? sourceArtwork = sourceImage == null ? null : FindRect(sourceImage.gameObject);
            Box? artworkBounds = UsableChildBounds(desktop, source, sourceArtwork, sourceBounds);
            Text? sourceLabel = FindUsableLabel(dBay, desktop, source, sourceBounds, out Box? labelBounds);

            Image artwork = CreateIcon(tile, artworkBounds);
            Button shortcut = new(tile.AddComponent(Il2CppType.Of<Button>()).Pointer);
            shortcut.targetGraphic = artwork;
            shortcut.interactable = false;
            shortcut.onClick.AddListener((UnityAction)OpenShop);
            CreateLabel(tile, sourceLabel, labelBounds, slot.Height);

            _shortcut = shortcut;
            _phone = phone;
            _desktop = desktop;
            _desktopSize = desktopRect.size;
            _lastWarning = null;
            Plugin.Logger.LogInfo("eShop shortcut added to the phone desktop.");
        }
        catch
        {
            if (tile != null)
                Object.Destroy(tile);
            throw;
        }
    }

    private Image CreateIcon(GameObject tile, Box? bounds)
    {
        _icon ??= LoadIcon();
        GameObject artwork = new("Artwork", new[] { Il2CppType.Of<RectTransform>() });
        artwork.layer = tile.layer;
        artwork.transform.SetParent(tile.transform, false);
        RectTransform rect = FindRect(artwork)
            ?? throw new InvalidOperationException("eShop artwork has no RectTransform.");
        if (bounds is Box artworkBounds)
            SetChildBounds(rect, ShortcutLayout.AlignArtwork(artworkBounds));
        else
        {
            Box fallback = ShortcutLayout.AlignArtwork(new Box(0.035f, 0.035f, 0.965f, 0.965f), scale: false);
            rect.anchorMin = new Vector2(fallback.Left, fallback.Bottom);
            rect.anchorMax = new Vector2(fallback.Right, fallback.Top);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
        artwork.AddComponent(Il2CppType.Of<CanvasRenderer>());
        Image image = new(artwork.AddComponent(Il2CppType.Of<Image>()).Pointer);
        image.sprite = _icon;
        image.preserveAspect = true;
        return image;
    }

    private static Sprite LoadIcon()
    {
        using Stream stream = typeof(Plugin).Assembly.GetManifestResourceStream("NobodyMobileEShop.eshop.png")
            ?? throw new InvalidOperationException("eShop artwork is missing from the DLL.");
        using BinaryReader reader = new(stream);
        var png = new Il2CppStructArray<byte>(reader.ReadBytes((int)stream.Length));
        Texture2D texture = new(2, 2, TextureFormat.RGBA32, false);
        try
        {
            if (!ImageConversion.LoadImage(texture, png, true))
                throw new InvalidOperationException("Unity could not decode the eShop artwork.");
            return Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f));
        }
        catch
        {
            Object.Destroy(texture);
            throw;
        }
    }

    private static void CreateLabel(GameObject tile, Text? template, Box? bounds, float height)
    {
        GameObject labelObject = new("Label", new[] { Il2CppType.Of<RectTransform>() });
        labelObject.layer = tile.layer;
        labelObject.transform.SetParent(tile.transform, false);
        RectTransform rect = FindRect(labelObject)
            ?? throw new InvalidOperationException("eShop label has no RectTransform.");
        if (bounds is Box labelBounds)
            SetChildBounds(rect, labelBounds);
        else
        {
            rect.anchorMin = new Vector2(0, -ShortcutLayout.LabelHeightRatio);
            rect.anchorMax = new Vector2(1, -0.025f);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        labelObject.AddComponent(Il2CppType.Of<CanvasRenderer>());
        Text label = new(labelObject.AddComponent(Il2CppType.Of<Text>()).Pointer);
        var fallback = template == null || template.font == null
            ? Resources.GetBuiltinResource(Il2CppType.Of<Font>(), "Arial.ttf") : null;
        label.font = fallback != null ? new Font(fallback.Pointer) : template?.font;
        label.fontSize = template != null ? template.fontSize : Mathf.Clamp(Mathf.RoundToInt(height * 0.18f), 10, 28);
        label.alignment = template != null ? template.alignment : TextAnchor.MiddleCenter;
        label.raycastTarget = false;
        label.color = Color.white;
        label.text = "eShop";
    }

    // Bounds are measured in desktop coordinates and translated from dBay's center
    // to the new tile's center, so nested anchors and transforms are accounted for.
    private static Box? UsableChildBounds(RectTransform desktop, RectTransform source,
        RectTransform? child, Box sourceBounds)
    {
        if (child == null || !child.IsChildOf(source))
            return null;
        Box bounds = RelativeBox(desktop, child);
        if (bounds.Width <= 0 || bounds.Height <= 0 ||
            float.IsNaN(bounds.Width) || float.IsNaN(bounds.Height) ||
            float.IsInfinity(bounds.Width) || float.IsInfinity(bounds.Height))
            return null;
        return new Box(bounds.Left - sourceBounds.CenterX, bounds.Bottom - sourceBounds.CenterY,
            bounds.Right - sourceBounds.CenterX, bounds.Top - sourceBounds.CenterY);
    }

    private static Text? FindUsableLabel(Button button, RectTransform desktop,
        RectTransform source, Box sourceBounds, out Box? bounds)
    {
        foreach (Component component in button.GetComponentsInChildren(Il2CppType.Of<Text>(), true))
        {
            Text text = new(component.Pointer);
            if (!text.enabled || !text.gameObject.activeInHierarchy || string.IsNullOrWhiteSpace(text.text))
                continue;
            bounds = UsableChildBounds(desktop, source, FindRect(text.gameObject), sourceBounds);
            if (bounds != null)
                return text;
        }
        bounds = null;
        return null;
    }

    private static void SetChildBounds(RectTransform rect, Box bounds)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(bounds.Width, bounds.Height);
        rect.anchoredPosition = new Vector2(bounds.CenterX, bounds.CenterY);
    }

    private static RectTransform? FindRect(GameObject gameObject)
    {
        Component? rect = gameObject.GetComponent(Il2CppType.Of<RectTransform>());
        return rect == null ? null : new RectTransform(rect.Pointer);
    }

    private static Box RelativeBox(RectTransform parent, RectTransform child)
    {
        Rect rect = child.rect;
        Vector3 a = parent.InverseTransformPoint(child.TransformPoint(rect.xMin, rect.yMin, 0));
        Vector3 b = parent.InverseTransformPoint(child.TransformPoint(rect.xMin, rect.yMax, 0));
        Vector3 c = parent.InverseTransformPoint(child.TransformPoint(rect.xMax, rect.yMin, 0));
        Vector3 d = parent.InverseTransformPoint(child.TransformPoint(rect.xMax, rect.yMax, 0));
        return new Box(Mathf.Min(Mathf.Min(a.x, b.x), Mathf.Min(c.x, d.x)),
            Mathf.Min(Mathf.Min(a.y, b.y), Mathf.Min(c.y, d.y)),
            Mathf.Max(Mathf.Max(a.x, b.x), Mathf.Max(c.x, d.x)),
            Mathf.Max(Mathf.Max(a.y, b.y), Mathf.Max(c.y, d.y)));
    }

    private void RemoveShortcut()
    {
        if (_shortcut != null)
        {
            _shortcut.gameObject.SetActive(false);
            Object.Destroy(_shortcut.gameObject);
        }
        _shortcut = null;
        _phone = null;
        _desktop = null;
    }

    private void WarnOnce(string message)
    {
        if (_lastWarning == message)
            return;
        _lastWarning = message;
        Plugin.Logger.LogWarning($"eShop: {message}");
    }
}
