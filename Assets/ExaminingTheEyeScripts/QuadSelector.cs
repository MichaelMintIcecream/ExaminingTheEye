using UnityEngine;

public class QuadSelector : MonoBehaviour
{
    public Transform rightHand;
    public LayerMask interactableLayer;
    public Color highlightColor = Color.yellow;
    public float highlightWidth = 0.02f;

    private Transform selectedGroup;
    private Transform selectedQuad;
    private LineRenderer outline;
    private Material outlineMat;

    public static QuadSelector Instance { get; private set; }

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    void Start() => CreateOutline();

    void Update()
    {
        if (rightHand == null) return;
        // Button.One = A button on right controller
        if (OVRInput.GetDown(OVRInput.Button.One))
        {
            RaycastHit hit;
            if (TryRaycast(out hit))
            {
                Transform group = hit.transform.root;
                // If pointing at the already-selected group, deselect it
                if (selectedGroup != null && group == selectedGroup)
                    ClearSelection();
                else
                    SelectGroup(group);
            }
        }

        // Continuously update highlight to follow quad movement/scaling
        if (selectedQuad != null && outline != null && outline.enabled)
        {
            UpdateHighlight();
        }
    }

    bool TryRaycast(out RaycastHit hit)
    {
        Ray ray = new Ray(rightHand.position, rightHand.forward);
        return Physics.Raycast(ray, out hit, Mathf.Infinity, interactableLayer) && hit.transform.root.CompareTag("ImageGroup");
    }

    void CreateOutline()
    {
        var obj = new GameObject("SelectionHighlight");
        obj.transform.SetParent(transform);
        outline = obj.AddComponent<LineRenderer>();
        outline.positionCount = 4;
        outline.loop = true; // Properly close the rectangle
        outline.startWidth = outline.endWidth = highlightWidth;
        outline.useWorldSpace = true;

        outlineMat = new Material(Shader.Find("Unlit/Color")) { color = highlightColor };
        outlineMat.SetInt("_ZTest", (int)UnityEngine.Rendering.CompareFunction.Always);
        outlineMat.SetInt("_ZWrite", 0);
        outline.material = outlineMat;
        outline.startColor = outline.endColor = highlightColor;
        outline.enabled = false;
    }

    public void SelectGroup(Transform group)
    {
        selectedGroup = group;
        Transform left = group.Find("LeftEyeQuad"), right = group.Find("RightEyeQuad");

        if (left != null && right != null)
        {
            selectedQuad = left;
            UpdateHighlight();
            outline.enabled = true;
            if (RecordHandler.Instance != null)
                RecordHandler.Instance.SetSelectedQuads(group, left, right);
        }
    }

    void UpdateHighlight()
    {
        if (outline == null || selectedQuad == null) return;
        var mesh = selectedQuad.GetComponent<MeshFilter>();
        if (mesh == null || mesh.sharedMesh == null) return;

        Bounds b = mesh.sharedMesh.bounds;
        // Positive Z offset places the outline behind the quad (away from camera)
        Vector3 off = new Vector3(0, 0, 0.1f);
        outline.SetPosition(0, selectedQuad.TransformPoint(new Vector3(b.min.x, b.min.y, 0) + off));
        outline.SetPosition(1, selectedQuad.TransformPoint(new Vector3(b.max.x, b.min.y, 0) + off));
        outline.SetPosition(2, selectedQuad.TransformPoint(new Vector3(b.max.x, b.max.y, 0) + off));
        outline.SetPosition(3, selectedQuad.TransformPoint(new Vector3(b.min.x, b.max.y, 0) + off));
    }

    public void ClearSelection()
    {
        selectedGroup = null;
        selectedQuad = null;
        if (outline != null) outline.enabled = false;
        if (RecordHandler.Instance != null)
            RecordHandler.Instance.ClearSelection();
    }

    public Transform GetSelectedGroup() => selectedGroup;
    public bool HasSelection() => selectedGroup != null;

    void OnDestroy() { if (outlineMat) Destroy(outlineMat); }
}
