using UnityEngine;

public class ThumbstickScaler : MonoBehaviour
{
    public Transform rightHand;
    public LineRenderer rightRayRenderer;
    public LayerMask interactableLayer;
    public float scalingSpeed = 0.2f;
    public float minScale = 0.1f;
    public float maxScale = 3.0f;

    private Transform leftQuad, rightQuad, currentGroup;
    private float aspectRatio = 1.0f;

    void Update()
    {
        if (rightHand == null) return;

        Ray ray = new Ray(rightHand.position, rightHand.forward);
        RaycastHit hit;

        if (Physics.Raycast(ray, out hit, Mathf.Infinity, interactableLayer))
        {
            if (rightRayRenderer != null)
            {
                rightRayRenderer.SetPosition(0, rightHand.position);
                rightRayRenderer.SetPosition(1, hit.point);
            }

            Transform group = FindGroup(hit.transform);
            if (group != null)
            {
                leftQuad = group.Find("LeftEyeQuad");
                rightQuad = group.Find("RightEyeQuad");

                if (currentGroup != group)
                {
                    currentGroup = group;
                    if (leftQuad != null)
                        aspectRatio = leftQuad.localScale.x / leftQuad.localScale.y;
                }
            }

            ScaleQuads();
        }
        else
        {
            if (rightRayRenderer != null)
            {
                rightRayRenderer.SetPosition(0, rightHand.position);
                rightRayRenderer.SetPosition(1, rightHand.position + rightHand.forward * 10);
            }

            leftQuad = rightQuad = currentGroup = null;
        }
    }

    Transform FindGroup(Transform t)
    {
        Transform current = t;
        while (current != null)
        {
            if (current.CompareTag("ImageGroup") || current.CompareTag("SequenceGroup") || current.CompareTag("VideoGroup"))
                return current;
            current = current.parent;
        }
        return null;
    }

    void ScaleQuads()
    {
        if (leftQuad == null || rightQuad == null) return;
        if (OVRInput.Get(OVRInput.Button.SecondaryHandTrigger)) return;

        float input = OVRInput.Get(OVRInput.Axis2D.SecondaryThumbstick).y;
        if (Mathf.Abs(input) < 0.01f) return;

        float scaleChange = input * scalingSpeed * Time.deltaTime;
        float newHeight = Mathf.Clamp(leftQuad.localScale.y + scaleChange, minScale, maxScale);
        float newWidth = newHeight * aspectRatio;

        leftQuad.localScale = new Vector3(newWidth, newHeight, leftQuad.localScale.z);
        rightQuad.localScale = new Vector3(newWidth, newHeight, rightQuad.localScale.z);
    }
}
