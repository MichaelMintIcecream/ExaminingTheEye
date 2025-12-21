using UnityEngine;

public class StereoLaserPointer : MonoBehaviour
{
    [Header("Controller")]
    public Transform leftHand;
    public LayerMask interactableLayer;

    [Header("Settings")]
    public Color laserColor = Color.red;
    public float dotSize = 0.02f;
    public float outlineWidth = 0.005f;
    public float disparitySpeed = 0.5f;
    public float maxDisparity = 0.3f;
    public float holdThreshold = 0.5f;

    private GameObject leftDot, rightDot;
    private Material leftDotMat, rightDotMat;
    private LineRenderer leftRect, rightRect;
    private Material leftRectMat, rightRectMat;
    private Transform leftQuad, rightQuad, hitQuad;
    private Vector2 baseUV, rectStartUV, rectEndUV;
    private float currentDisparity, yHoldTime;
    private bool isPlaced, isDrawingRect, isRectMode;

    void Start()
    {
        CreateDots();
        CreateRectangles();
    }

    void Update()
    {
        if (leftHand == null) return;
        HandleYButton();
        if (isPlaced && !isDrawingRect) AdjustDisparity();
    }

    void HandleYButton()
    {
        if (OVRInput.GetDown(OVRInput.Button.Four))
        {
            yHoldTime = 0f;
            isDrawingRect = false;
            RaycastHit hit;
            if (TryRaycast(out hit)) RecordStart(hit);
        }

        if (OVRInput.Get(OVRInput.Button.Four))
        {
            yHoldTime += Time.deltaTime;
            if (yHoldTime > holdThreshold && hitQuad != null)
            {
                isDrawingRect = true;
                RaycastHit hit;
                if (TryRaycast(out hit)) UpdateDrawing(hit);
            }
        }

        if (OVRInput.GetUp(OVRInput.Button.Four))
        {
            if (yHoldTime < holdThreshold)
            {
                if (isPlaced) RemovePointer();
                else if (hitQuad != null) FinalizeDot();
            }
            else if (isDrawingRect) FinalizeRect();

            isDrawingRect = false;
            if (!isRectMode) { leftRect.enabled = false; rightRect.enabled = false; }
        }
    }

    void RecordStart(RaycastHit hit)
    {
        Transform root = hit.transform.root;
        if (!IsValidTag(root)) return;

        leftQuad = root.Find("LeftEyeQuad");
        rightQuad = root.Find("RightEyeQuad");
        if (leftQuad == null || rightQuad == null) { hitQuad = null; return; }

        hitQuad = (hit.transform == leftQuad || hit.transform == rightQuad) ? hit.transform : leftQuad;
        Vector3 local = hitQuad.InverseTransformPoint(hit.point);
        rectStartUV = rectEndUV = baseUV = new Vector2(Mathf.Clamp01(local.x + 0.5f), Mathf.Clamp01(local.y + 0.5f));
        currentDisparity = 0f;
    }

    void UpdateDrawing(RaycastHit hit)
    {
        if (hitQuad == null) return;
        Vector3 local = hitQuad.InverseTransformPoint(hit.point);
        rectEndUV = new Vector2(Mathf.Clamp01(local.x + 0.5f), Mathf.Clamp01(local.y + 0.5f));
        UpdateRectPositions();
        leftRect.enabled = rightRect.enabled = true;
        leftDot.SetActive(false); rightDot.SetActive(false);
    }

    void FinalizeDot()
    {
        isRectMode = false; isPlaced = true;
        UpdateDotPositions();
        leftDot.SetActive(true); rightDot.SetActive(true);
        leftRect.enabled = rightRect.enabled = false;
    }

    void FinalizeRect()
    {
        float w = Mathf.Abs(rectEndUV.x - rectStartUV.x);
        float h = Mathf.Abs(rectEndUV.y - rectStartUV.y);
        if (w < 0.02f && h < 0.02f) { FinalizeDot(); return; }

        isRectMode = isPlaced = true;
        leftDot.SetActive(false); rightDot.SetActive(false);
        UpdateRectPositions();
        leftRect.enabled = rightRect.enabled = true;
    }

    void RemovePointer()
    {
        leftDot.SetActive(false); rightDot.SetActive(false);
        leftRect.enabled = rightRect.enabled = false;
        isPlaced = isRectMode = false;
        leftQuad = rightQuad = null;
    }

    void CreateDots()
    {
        leftDot = CreateDot("LeftDot", 6, out leftDotMat);
        rightDot = CreateDot("RightDot", 7, out rightDotMat);
    }

    GameObject CreateDot(string name, int layer, out Material mat)
    {
        var dot = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        dot.name = name;
        dot.transform.localScale = Vector3.one * dotSize;
        dot.layer = layer;
        Destroy(dot.GetComponent<Collider>());
        mat = new Material(Shader.Find("Unlit/Color")) { color = laserColor };
        dot.GetComponent<Renderer>().material = mat;
        dot.SetActive(false);
        return dot;
    }

    void CreateRectangles()
    {
        leftRect = CreateRect("LeftRect", 6, out leftRectMat);
        rightRect = CreateRect("RightRect", 7, out rightRectMat);
    }

    LineRenderer CreateRect(string name, int layer, out Material mat)
    {
        var obj = new GameObject(name);
        obj.transform.SetParent(transform);
        obj.layer = layer;
        var lr = obj.AddComponent<LineRenderer>();
        lr.positionCount = 5;
        lr.startWidth = lr.endWidth = outlineWidth;
        lr.useWorldSpace = true;
        mat = new Material(Shader.Find("Unlit/Color")) { color = laserColor };
        mat.SetInt("_ZTest", (int)UnityEngine.Rendering.CompareFunction.Always);
        mat.SetInt("_ZWrite", 0);
        lr.material = mat;
        lr.startColor = lr.endColor = laserColor;
        lr.enabled = false;
        return lr;
    }

    bool TryRaycast(out RaycastHit hit)
    {
        Ray ray = new Ray(leftHand.position, leftHand.forward);
        return Physics.Raycast(ray, out hit, Mathf.Infinity, interactableLayer) && IsValidTag(hit.transform.root);
    }

    bool IsValidTag(Transform root) => root.CompareTag("ImageGroup") || root.CompareTag("SequenceGroup");

    void AdjustDisparity()
    {
        if (OVRInput.Get(OVRInput.Button.PrimaryHandTrigger)) return;
        float input = OVRInput.Get(OVRInput.Axis2D.PrimaryThumbstick).y;
        if (Mathf.Abs(input) < 0.1f) return;

        currentDisparity = Mathf.Clamp(currentDisparity + input * disparitySpeed * Time.deltaTime, -maxDisparity, maxDisparity);
        if (isRectMode) UpdateRectPositions(); else UpdateDotPositions();
    }

    void UpdateDotPositions()
    {
        if (leftQuad == null || rightQuad == null) return;
        float half = currentDisparity / 2f;
        leftDot.transform.position = UVToWorld(leftQuad, new Vector2(Mathf.Clamp01(baseUV.x - half), baseUV.y)) - leftQuad.forward * 0.01f;
        rightDot.transform.position = UVToWorld(rightQuad, new Vector2(Mathf.Clamp01(baseUV.x + half), baseUV.y)) - rightQuad.forward * 0.01f;
    }

    void UpdateRectPositions()
    {
        if (leftQuad == null || rightQuad == null) return;
        float minX = Mathf.Min(rectStartUV.x, rectEndUV.x), maxX = Mathf.Max(rectStartUV.x, rectEndUV.x);
        float minY = Mathf.Min(rectStartUV.y, rectEndUV.y), maxY = Mathf.Max(rectStartUV.y, rectEndUV.y);
        float half = currentDisparity / 2f;
        SetRectPos(leftRect, leftQuad, minX - half, maxX - half, minY, maxY);
        SetRectPos(rightRect, rightQuad, minX + half, maxX + half, minY, maxY);
    }

    void SetRectPos(LineRenderer lr, Transform quad, float minX, float maxX, float minY, float maxY)
    {
        Vector3 off = -quad.forward * 0.01f;
        lr.SetPosition(0, UVToWorld(quad, new Vector2(minX, minY)) + off);
        lr.SetPosition(1, UVToWorld(quad, new Vector2(maxX, minY)) + off);
        lr.SetPosition(2, UVToWorld(quad, new Vector2(maxX, maxY)) + off);
        lr.SetPosition(3, UVToWorld(quad, new Vector2(minX, maxY)) + off);
        lr.SetPosition(4, UVToWorld(quad, new Vector2(minX, minY)) + off);
    }

    Vector3 UVToWorld(Transform quad, Vector2 uv) => quad.TransformPoint(new Vector3(uv.x - 0.5f, uv.y - 0.5f, 0f));

    public void SetDisparity(float d)
    {
        currentDisparity = Mathf.Clamp(d, -maxDisparity, maxDisparity);
        if (isPlaced) { if (isRectMode) UpdateRectPositions(); else UpdateDotPositions(); }
    }

    public float GetDisparity() => currentDisparity;
    public bool IsPlaced() => isPlaced;

    void OnDestroy()
    {
        if (leftDot) Destroy(leftDot);
        if (rightDot) Destroy(rightDot);
        if (leftDotMat) Destroy(leftDotMat);
        if (rightDotMat) Destroy(rightDotMat);
        if (leftRectMat) Destroy(leftRectMat);
        if (rightRectMat) Destroy(rightRectMat);
    }
}
