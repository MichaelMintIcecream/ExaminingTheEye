using UnityEngine;

public class QuadSelector : MonoBehaviour
{
    public Transform leftHand;
    public LayerMask interactableLayer;
    public Color highlightColor = Color.yellow;
    public float highlightWidth = 0.02f;

    private Transform selectedGroup;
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
        if (leftHand == null) return;
        if (OVRInput.GetDown(OVRInput.Button.Three))
        {
            RaycastHit hit;
            if (TryRaycast(out hit)) SelectGroup(hit.transform.root);
        }
    }

    bool TryRaycast(out RaycastHit hit)
    {
        Ray ray = new Ray(leftHand.position, leftHand.forward);
        return Physics.Raycast(ray, out hit, Mathf.Infinity, interactableLayer) && hit.transform.root.CompareTag("ImageGroup");
    }

    void CreateOutline()
    {
        var obj = new GameObject("SelectionHighlight");
        obj.transform.SetParent(transform);
        outline = obj.AddComponent<LineRenderer>();
        outline.positionCount = 5;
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
            ShowHighlight(left);
            if (RecordHandler.Instance != null)
                RecordHandler.Instance.SetSelectedQuads(group, left, right);
        }
    }

    void ShowHighlight(Transform quad)
    {
        if (outline == null) return;
        var mesh = quad.GetComponent<MeshFilter>();
        if (mesh == null || mesh.sharedMesh == null) return;

        Bounds b = mesh.sharedMesh.bounds;
        Vector3 off = new Vector3(0, 0, -0.01f);
        outline.SetPosition(0, quad.TransformPoint(new Vector3(b.min.x, b.min.y, 0) + off));
        outline.SetPosition(1, quad.TransformPoint(new Vector3(b.max.x, b.min.y, 0) + off));
        outline.SetPosition(2, quad.TransformPoint(new Vector3(b.max.x, b.max.y, 0) + off));
        outline.SetPosition(3, quad.TransformPoint(new Vector3(b.min.x, b.max.y, 0) + off));
        outline.SetPosition(4, quad.TransformPoint(new Vector3(b.min.x, b.min.y, 0) + off));
        outline.enabled = true;
    }

    public void ClearSelection()
    {
        selectedGroup = null;
        if (outline != null) outline.enabled = false;
    }

    public Transform GetSelectedGroup() => selectedGroup;
    public bool HasSelection() => selectedGroup != null;

    void OnDestroy() { if (outlineMat) Destroy(outlineMat); }
}
