using UnityEngine;

public class ControllerCrop : MonoBehaviour
{
    public Transform rightHand;
    public LayerMask interactableLayer;
    public Color outlineColor = Color.yellow;
    public float outlineWidth = 0.01f;
    public float outlineOffset = 0.01f;
    public float minCropSize = 0.1f;
    public float holdThreshold = 0.4f;

    private Vector3 startPosition, curPosition;
    private Transform leftQuad, rightQuad, hitQuad, currentImageGroup;
    private bool isCropping;
    private LineRenderer cropOutline;
    private float buttonHoldTime;
    private bool buttonHeld;
    private bool cropActivated;

    void Start()
    {
        GameObject outlineObj = new GameObject("CropOutline");
        outlineObj.transform.SetParent(transform);
        cropOutline = outlineObj.AddComponent<LineRenderer>();
        cropOutline.positionCount = 5;
        cropOutline.startWidth = cropOutline.endWidth = outlineWidth;
        cropOutline.loop = false;
        cropOutline.useWorldSpace = true;

        Material mat = new Material(Shader.Find("Unlit/Color"));
        mat.color = outlineColor;
        mat.SetInt("_ZTest", (int)UnityEngine.Rendering.CompareFunction.Always);
        mat.SetInt("_ZWrite", 0);
        cropOutline.material = mat;
        cropOutline.startColor = cropOutline.endColor = outlineColor;
        cropOutline.enabled = false;
    }

    void Update()
    {
        if (rightHand == null) return;

        // Track B button hold time
        if (OVRInput.GetDown(OVRInput.Button.Two))
        {
            buttonHeld = true;
            buttonHoldTime = 0f;
            cropActivated = false;
        }

        if (buttonHeld && OVRInput.Get(OVRInput.Button.Two))
        {
            buttonHoldTime += Time.deltaTime;

            // Long hold: activate crop
            if (!cropActivated && buttonHoldTime >= holdThreshold)
            {
                cropActivated = true;
                RaycastHit hit;
                if (TryRaycastImageGroup(out hit))
                    StartCropping(hit.transform.root, hit);
            }
            else if (cropActivated && isCropping)
            {
                RaycastHit hit;
                if (TryRaycastImageGroup(out hit))
                {
                    curPosition = hit.point;
                    UpdateCropOutline();
                }
            }
        }

        if (OVRInput.GetUp(OVRInput.Button.Two))
        {
            if (cropActivated && isCropping)
                EndCropping();
            else if (!cropActivated)
            {
                // Short tap: reset crop
                RaycastHit resetHit;
                if (TryRaycastImageGroup(out resetHit))
                    ResetCrop(resetHit.transform.root);
            }
            buttonHeld = false;
            cropActivated = false;
        }
    }

    bool TryRaycastImageGroup(out RaycastHit hit)
    {
        Ray ray = new Ray(rightHand.position, rightHand.forward);
        return Physics.Raycast(ray, out hit, Mathf.Infinity, interactableLayer) && hit.transform.root.CompareTag("ImageGroup");
    }

    void StartCropping(Transform imageGroup, RaycastHit hit)
    {
        currentImageGroup = imageGroup;
        leftQuad = imageGroup.Find("LeftEyeQuad");
        rightQuad = imageGroup.Find("RightEyeQuad");
        if (leftQuad == null || rightQuad == null) return;

        hitQuad = (hit.transform == leftQuad || hit.transform == rightQuad) ? hit.transform : leftQuad;
        startPosition = curPosition = hit.point;
        isCropping = true;
    }

    void EndCropping()
    {
        if (leftQuad != null && rightQuad != null)
            ApplyCrop();
        isCropping = false;
        if (cropOutline != null) cropOutline.enabled = false;
    }

    void ApplyCrop()
    {
        float minX, maxX, minY, maxY;
        float size = CalculateSquare(out minX, out maxX, out minY, out maxY);
        if (size < minCropSize) return;

        Material leftMat = leftQuad.GetComponent<Renderer>().material;
        Material rightMat = rightQuad.GetComponent<Renderer>().material;

        // Get the current crop state (offset and scale)
        Vector2 currentOffset = leftMat.mainTextureOffset;
        Vector2 currentScale = leftMat.mainTextureScale;

        // Map the new crop region (in quad 0-1 space) to the current texture space
        // newOffset = currentOffset + minUV * currentScale
        // newScale = (maxUV - minUV) * currentScale
        Vector2 newOffset = new Vector2(
            currentOffset.x + minX * currentScale.x,
            currentOffset.y + minY * currentScale.y
        );
        Vector2 newScale = new Vector2(
            (maxX - minX) * currentScale.x,
            (maxY - minY) * currentScale.y
        );

        leftMat.mainTextureOffset = rightMat.mainTextureOffset = newOffset;
        leftMat.mainTextureScale = rightMat.mainTextureScale = newScale;
    }

    float CalculateSquare(out float minX, out float maxX, out float minY, out float maxY)
    {
        Vector2 uvStart = WorldToUV(startPosition);
        Vector2 uvEnd = WorldToUV(curPosition);

        float dragX = uvEnd.x - uvStart.x;
        float dragY = uvEnd.y - uvStart.y;
        float desiredSize = Mathf.Max(Mathf.Abs(dragX), Mathf.Abs(dragY));

        float maxSizeX = dragX >= 0 ? (1f - uvStart.x) : uvStart.x;
        float maxSizeY = dragY >= 0 ? (1f - uvStart.y) : uvStart.y;
        float size = Mathf.Max(0.01f, Mathf.Min(desiredSize, Mathf.Min(maxSizeX, maxSizeY)));

        if (dragX >= 0) { minX = uvStart.x; maxX = uvStart.x + size; }
        else { minX = uvStart.x - size; maxX = uvStart.x; }

        if (dragY >= 0) { minY = uvStart.y; maxY = uvStart.y + size; }
        else { minY = uvStart.y - size; maxY = uvStart.y; }

        return size;
    }

    Vector2 WorldToUV(Vector3 worldPos)
    {
        Vector3 local = hitQuad.InverseTransformPoint(worldPos);
        return new Vector2(Mathf.Clamp01(local.x + 0.5f), Mathf.Clamp01(local.y + 0.5f));
    }

    Vector3 UVToWorld(float uvX, float uvY)
    {
        return hitQuad.TransformPoint(new Vector3(uvX - 0.5f, uvY - 0.5f, 0f));
    }

    void ResetCrop(Transform imageGroup)
    {
        var left = imageGroup.Find("LeftEyeQuad");
        var right = imageGroup.Find("RightEyeQuad");
        if (left == null || right == null) return;

        Material leftMat = left.GetComponent<Renderer>().material;
        Material rightMat = right.GetComponent<Renderer>().material;
        leftMat.mainTextureOffset = rightMat.mainTextureOffset = Vector2.zero;
        leftMat.mainTextureScale = rightMat.mainTextureScale = Vector2.one;
    }

    void UpdateCropOutline()
    {
        if (hitQuad == null || cropOutline == null) return;

        float minX, maxX, minY, maxY;
        CalculateSquare(out minX, out maxX, out minY, out maxY);

        Vector3 offset = -hitQuad.forward * outlineOffset;
        cropOutline.SetPosition(0, UVToWorld(minX, minY) + offset);
        cropOutline.SetPosition(1, UVToWorld(maxX, minY) + offset);
        cropOutline.SetPosition(2, UVToWorld(maxX, maxY) + offset);
        cropOutline.SetPosition(3, UVToWorld(minX, maxY) + offset);
        cropOutline.SetPosition(4, UVToWorld(minX, minY) + offset);
        cropOutline.enabled = true;
    }
}
