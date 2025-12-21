using UnityEngine;
using System.Collections.Generic;

public class ThumbstickContrast : MonoBehaviour
{
    public Transform leftHand;
    public Transform rightHand;
    public LayerMask interactableLayer;
    public float contrastSpeed = 1.0f;
    public float minContrast = 0.1f, maxContrast = 5.0f;
    public float redFilterSpeed = 0.5f;
    public float minRedFilter = 0.0f, maxRedFilter = 1.0f;

    private class GroupData
    {
        public Material leftMat, rightMat;
        public Renderer leftRend, rightRend;
        public float contrast = 1.0f, redFilter = 0.0f;
    }

    private Dictionary<Transform, GroupData> groupDataMap = new Dictionary<Transform, GroupData>();
    private Transform currentGroup;
    private GroupData currentData;

    void Update()
    {
        if (OVRInput.GetDown(OVRInput.Button.One) && rightHand != null)
        {
            RaycastHit resetHit;
            if (TryRaycast(rightHand, out resetHit))
            {
                Transform group = FindImageGroup(resetHit.transform);
                if (group != null) ResetGroup(group);
            }
        }

        if (leftHand == null) return;

        RaycastHit hit;
        if (TryRaycast(leftHand, out hit))
        {
            Transform group = FindImageGroup(hit.transform);
            if (group != null)
            {
                if (currentGroup != group || NeedsMaterialRefresh(group))
                    SetupGroup(group);
                if (currentData != null) AdjustValues();
            }
        }
    }

    bool TryRaycast(Transform hand, out RaycastHit hit)
    {
        Ray ray = new Ray(hand.position, hand.forward);
        if (Physics.Raycast(ray, out hit, Mathf.Infinity, interactableLayer))
            return FindImageGroup(hit.transform) != null;
        return false;
    }

    Transform FindImageGroup(Transform t)
    {
        Transform current = t;
        while (current != null)
        {
            if (current.CompareTag("ImageGroup")) return current;
            current = current.parent;
        }
        return null;
    }

    bool NeedsMaterialRefresh(Transform group)
    {
        if (!groupDataMap.TryGetValue(group, out GroupData data)) return false;
        if (data.leftRend == null || data.rightRend == null) return true;
        return data.leftRend.sharedMaterial != data.leftMat || data.rightRend.sharedMaterial != data.rightMat;
    }

    void SetupGroup(Transform group)
    {
        currentGroup = group;
        groupDataMap.Remove(group);

        var leftQuad = group.Find("LeftEyeQuad");
        var rightQuad = group.Find("RightEyeQuad");
        if (leftQuad == null || rightQuad == null) { currentData = null; return; }

        var leftRend = leftQuad.GetComponent<Renderer>();
        var rightRend = rightQuad.GetComponent<Renderer>();
        if (leftRend == null || rightRend == null) { currentData = null; return; }

        var oldLeft = leftRend.material;
        var oldRight = rightRend.material;
        var leftMat = new Material(oldLeft);
        var rightMat = new Material(oldRight);

        CopyTextureProperties(oldLeft, leftMat);
        CopyTextureProperties(oldRight, rightMat);

        leftRend.material = leftMat;
        rightRend.material = rightMat;

        currentData = new GroupData {
            leftMat = leftMat, rightMat = rightMat,
            leftRend = leftRend, rightRend = rightRend
        };
        groupDataMap[group] = currentData;
    }

    void CopyTextureProperties(Material from, Material to)
    {
        to.mainTexture = from.mainTexture;
        to.mainTextureOffset = from.mainTextureOffset;
        to.mainTextureScale = from.mainTextureScale;
    }

    void AdjustValues()
    {
        if (!OVRInput.Get(OVRInput.Button.PrimaryHandTrigger)) return;

        Vector2 stick = OVRInput.Get(OVRInput.Axis2D.PrimaryThumbstick);
        bool changed = false;

        if (Mathf.Abs(stick.x) >= 0.1f)
        {
            currentData.contrast = Mathf.Clamp(currentData.contrast + stick.x * contrastSpeed * Time.deltaTime, minContrast, maxContrast);
            changed = true;
        }
        if (Mathf.Abs(stick.y) >= 0.1f)
        {
            currentData.redFilter = Mathf.Clamp(currentData.redFilter + stick.y * redFilterSpeed * Time.deltaTime, minRedFilter, maxRedFilter);
            changed = true;
        }
        if (changed) ApplyValues(currentData);
    }

    void ApplyValues(GroupData data)
    {
        if (data.leftMat == null || data.rightMat == null) return;

        if (data.leftMat.HasProperty("_Contrast"))
        {
            data.leftMat.SetFloat("_Contrast", data.contrast);
            data.rightMat.SetFloat("_Contrast", data.contrast);
        }

        Color c = new Color(1f, 1f - data.redFilter, 1f - data.redFilter, 1f);
        data.leftMat.SetColor("_Color", c);
        data.rightMat.SetColor("_Color", c);

        if (data.leftMat.HasProperty("_Brightness"))
        {
            data.leftMat.SetFloat("_Brightness", 0f);
            data.rightMat.SetFloat("_Brightness", 0f);
        }
    }

    void ResetGroup(Transform group)
    {
        if (groupDataMap.TryGetValue(group, out GroupData data))
        {
            data.contrast = 1.0f;
            data.redFilter = 0.0f;
            ApplyValues(data);
            return;
        }

        var leftQuad = group.Find("LeftEyeQuad");
        var rightQuad = group.Find("RightEyeQuad");
        if (leftQuad == null || rightQuad == null) return;

        var leftRend = leftQuad.GetComponent<Renderer>();
        var rightRend = rightQuad.GetComponent<Renderer>();
        if (leftRend == null || rightRend == null) return;

        Material leftMat = leftRend.material;
        Material rightMat = rightRend.material;

        if (leftMat.HasProperty("_Contrast"))
        {
            leftMat.SetFloat("_Contrast", 1.0f);
            rightMat.SetFloat("_Contrast", 1.0f);
        }
        leftMat.SetColor("_Color", Color.white);
        rightMat.SetColor("_Color", Color.white);
    }
}
