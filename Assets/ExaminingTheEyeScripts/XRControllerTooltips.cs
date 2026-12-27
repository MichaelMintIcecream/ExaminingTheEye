using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

/// <summary>
/// Displays floating text labels that follow buttons on an XR controller model.
/// Attach to your Left/Right Controller GameObject under XR Origin.
/// Works with XR Interaction Toolkit 3.x and Unity 6.
///
/// Usage:
///   1. Add this component to your controller GameObject
///   2. In the Inspector, add entries to the Buttons list
///   3. For each entry, either drag in the Target transform from the controller model,
///      or set Search Name to a substring of the button transform name (e.g. "trigger", "grip")
///   4. Set the Label text for each button
///   5. At runtime, use SetText() / Show() / Hide() to update tooltips
/// </summary>
public class XRControllerTooltips : MonoBehaviour
{
    [Serializable]
    public class ButtonEntry
    {
        [Tooltip("Identifier for this tooltip (used in SetText/Show/Hide API)")]
        public string id = "trigger";

        [Tooltip("Direct reference to the button transform on the controller model. If null, uses Search Name.")]
        public Transform target;

        [Tooltip("If Target is null, searches the controller hierarchy for a child containing this string (case-insensitive).")]
        public string searchName = "trigger";

        [Tooltip("Label text to display. Empty = hidden.")]
        public string label = "Grab";

        [Tooltip("Offset from the button in the button's local space.")]
        public Vector3 offset = new Vector3(0.03f, 0.02f, 0f);
    }

    [Header("Buttons")]
    public List<ButtonEntry> buttons = new()
    {
        new ButtonEntry { id = "trigger",   searchName = "trigger",    label = "Trigger",   offset = new Vector3(0.04f, -0.02f, 0f) },
        new ButtonEntry { id = "grip",      searchName = "grip",       label = "Grip",      offset = new Vector3(0.04f, 0f, 0f) },
        new ButtonEntry { id = "primary",   searchName = "primary",    label = "Primary",   offset = new Vector3(0f, 0.03f, 0f) },
        new ButtonEntry { id = "secondary", searchName = "secondary",  label = "Secondary", offset = new Vector3(0f, 0.03f, 0f) },
        new ButtonEntry { id = "thumbstick",searchName = "thumbstick", label = "Move",      offset = new Vector3(-0.03f, 0.02f, 0f) },
    };

    [Header("Appearance")]
    [Tooltip("Font size for TextMeshPro (world-space units). 2-4 works well.")]
    public float fontSize = 3f;

    public Color textColor = Color.white;
    public Color backgroundColor = new Color(0f, 0f, 0f, 0.8f);
    public Color lineColor = new Color(1f, 1f, 1f, 0.5f);

    [Tooltip("Width of the line connecting label to button.")]
    public float lineWidth = 0.0008f;

    [Tooltip("Seconds to wait for the controller model to load before searching for transforms.")]
    public float modelLoadDelay = 1f;

    [Header("Behavior")]
    [Tooltip("Labels always face the main camera.")]
    public bool billboard = true;

    [Tooltip("Visible on start.")]
    public bool showOnStart = true;

    // Runtime state
    private class TooltipInstance
    {
        public ButtonEntry entry;
        public Transform target;
        public GameObject root;
        public TextMeshPro label;
        public SpriteRenderer background;
        public LineRenderer line;
        public bool visible;
    }

    private readonly Dictionary<string, TooltipInstance> _tooltips = new();
    private Camera _cam;

    void Start()
    {
        _cam = Camera.main;
        StartCoroutine(InitAfterDelay());
    }

    IEnumerator InitAfterDelay()
    {
        yield return new WaitForSeconds(modelLoadDelay);
        Initialize();
    }

    void Initialize()
    {
        foreach (var entry in buttons)
        {
            var target = entry.target;
            if (target == null && !string.IsNullOrEmpty(entry.searchName))
                target = FindChildContaining(transform, entry.searchName);

            if (target == null)
            {
                Debug.LogWarning($"[XRControllerTooltips] Could not find button transform for '{entry.id}' (search: '{entry.searchName}'). Skipping.");
                continue;
            }

            var instance = CreateTooltip(entry, target);
            _tooltips[entry.id] = instance;

            if (!showOnStart || string.IsNullOrEmpty(entry.label))
                instance.root.SetActive(false);
        }
    }

    void LateUpdate()
    {
        if (_cam == null)
            _cam = Camera.main;

        foreach (var kvp in _tooltips)
        {
            var t = kvp.Value;
            if (!t.visible || t.target == null) continue;

            // Position label at offset from button
            t.root.transform.position = t.target.TransformPoint(t.entry.offset);

            // Billboard: face camera
            if (billboard && _cam != null)
            {
                var dir = t.root.transform.position - _cam.transform.position;
                if (dir.sqrMagnitude > 0.0001f)
                    t.root.transform.rotation = Quaternion.LookRotation(dir.normalized, _cam.transform.up);
            }

            // Update line endpoints
            t.line.SetPosition(0, t.target.position);
            t.line.SetPosition(1, t.root.transform.position);
        }
    }

    #region Public API

    /// <summary>Set or update the text for a tooltip by id.</summary>
    public void SetText(string id, string text)
    {
        if (!_tooltips.TryGetValue(id, out var t)) return;
        t.label.text = text;
        t.entry.label = text;
    }

    /// <summary>Show a specific tooltip.</summary>
    public void Show(string id)
    {
        if (!_tooltips.TryGetValue(id, out var t)) return;
        t.root.SetActive(true);
        t.visible = true;
    }

    /// <summary>Hide a specific tooltip.</summary>
    public void Hide(string id)
    {
        if (!_tooltips.TryGetValue(id, out var t)) return;
        t.root.SetActive(false);
        t.visible = false;
    }

    /// <summary>Show all tooltips that have text.</summary>
    public void ShowAll()
    {
        foreach (var kvp in _tooltips)
        {
            if (!string.IsNullOrEmpty(kvp.Value.entry.label))
                Show(kvp.Key);
        }
    }

    /// <summary>Hide all tooltips.</summary>
    public void HideAll()
    {
        foreach (var kvp in _tooltips)
            Hide(kvp.Key);
    }

    /// <summary>Toggle visibility of all tooltips.</summary>
    public void ToggleAll()
    {
        // If any are visible, hide all; otherwise show all
        bool anyVisible = false;
        foreach (var kvp in _tooltips)
        {
            if (kvp.Value.visible) { anyVisible = true; break; }
        }

        if (anyVisible) HideAll();
        else ShowAll();
    }

    #endregion

    #region Internals

    TooltipInstance CreateTooltip(ButtonEntry entry, Transform target)
    {
        var instance = new TooltipInstance
        {
            entry = entry,
            target = target,
            visible = true,
        };

        // Root object
        var root = new GameObject($"Tooltip_{entry.id}");
        root.transform.SetParent(transform, false);
        instance.root = root;

        // TextMeshPro (world-space, no canvas needed)
        var textGo = new GameObject("Label");
        textGo.transform.SetParent(root.transform, false);
        var tmp = textGo.AddComponent<TextMeshPro>();
        tmp.text = entry.label;
        tmp.fontSize = fontSize;
        tmp.color = textColor;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.enableAutoSizing = false;
        tmp.overflowMode = TextOverflowModes.Overflow;
        tmp.enableWordWrapping = false;

        // Size the rect to fit
        var rect = tmp.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(0.1f, 0.03f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.localScale = Vector3.one * 0.01f;

        instance.label = tmp;

        // Background quad
        var bgGo = GameObject.CreatePrimitive(PrimitiveType.Quad);
        bgGo.name = "Background";
        bgGo.transform.SetParent(root.transform, false);
        bgGo.transform.localScale = new Vector3(0.04f, 0.015f, 1f);

        // Remove collider from background
        var col = bgGo.GetComponent<Collider>();
        if (col != null) Destroy(col);

        var bgRenderer = bgGo.GetComponent<MeshRenderer>();
        var bgMat = new Material(Shader.Find("UI/Default"));
        bgMat.color = backgroundColor;
        bgRenderer.material = bgMat;

        // Place text slightly in front of background
        textGo.transform.localPosition = new Vector3(0, 0, -0.001f);

        // Line renderer
        var lineGo = new GameObject("Line");
        lineGo.transform.SetParent(root.transform, false);
        var lr = lineGo.AddComponent<LineRenderer>();
        lr.positionCount = 2;
        lr.startWidth = lineWidth;
        lr.endWidth = lineWidth;
        lr.useWorldSpace = true;
        lr.material = new Material(Shader.Find("Sprites/Default"));
        lr.startColor = lineColor;
        lr.endColor = lineColor;
        lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        lr.receiveShadows = false;

        instance.line = lr;

        return instance;
    }

    static Transform FindChildContaining(Transform parent, string namePart)
    {
        var lower = namePart.ToLowerInvariant();

        // BFS through all children
        var queue = new Queue<Transform>();
        for (int i = 0; i < parent.childCount; i++)
            queue.Enqueue(parent.GetChild(i));

        while (queue.Count > 0)
        {
            var child = queue.Dequeue();
            if (child.name.ToLowerInvariant().Contains(lower))
                return child;

            for (int i = 0; i < child.childCount; i++)
                queue.Enqueue(child.GetChild(i));
        }

        return null;
    }

    #endregion
}
