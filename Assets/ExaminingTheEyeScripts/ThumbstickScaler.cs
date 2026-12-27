using UnityEngine;

public class ThumbstickScaler : MonoBehaviour
{
    [Header("Controller References")]
    public Transform rightHand;
    public Transform leftHand;
    public LineRenderer rightRayRenderer;
    public LineRenderer leftRayRenderer;

    [Header("Settings")]
    public LayerMask interactableLayer;
    public float scalingSpeed = 0.2f;
    public float gripSpeedMultiplier = 3.0f;
    public float hapticStrength = 0.2f;

    private Transform leftQuad, rightQuad, currentGroup;
    private float aspectRatio = 1.0f;
    private BoxCollider groupCollider;
    private Vector3 initialColliderSize;

    // Two-controller scaling state
    private bool isTwoHandScaling;
    private Transform twoHandScalingGroup;
    private Transform twoHandLeftQuad;
    private Transform twoHandRightQuad;
    private BoxCollider twoHandCollider;
    private float initialControllerDistance;
    private Vector3 initialLeftQuadScale;
    private Vector3 initialRightQuadScale;
    private Vector3 initialColliderSizeTwoHand;

    void Update()
    {
        if (rightHand == null) return;

        // Cast rays from both controllers
        Ray rightRay = new Ray(rightHand.position, rightHand.forward);
        RaycastHit rightHit;
        bool rightHitValid = Physics.Raycast(rightRay, out rightHit, Mathf.Infinity, interactableLayer);

        RaycastHit leftHit = default;
        bool leftHitValid = false;
        if (leftHand != null)
        {
            Ray leftRay = new Ray(leftHand.position, leftHand.forward);
            leftHitValid = Physics.Raycast(leftRay, out leftHit, Mathf.Infinity, interactableLayer);
        }

        // Update ray renderers
        UpdateRayRenderer(rightRayRenderer, rightHand, rightHitValid ? rightHit.point : (Vector3?)null);
        if (leftHand != null)
            UpdateRayRenderer(leftRayRenderer, leftHand, leftHitValid ? leftHit.point : (Vector3?)null);

        // Check for two-controller scaling
        bool bothTriggersHeld = OVRInput.Get(OVRInput.Button.PrimaryIndexTrigger) &&
                                 OVRInput.Get(OVRInput.Button.SecondaryIndexTrigger);

        // If already two-hand scaling, continue as long as both triggers are held
        if (isTwoHandScaling)
        {
            if (bothTriggersHeld)
            {
                ContinueTwoHandScaling();
                return;
            }
            else
            {
                // Triggers released, stop two-hand scaling
                isTwoHandScaling = false;
                twoHandScalingGroup = null;
                twoHandLeftQuad = null;
                twoHandRightQuad = null;
                twoHandCollider = null;
                OVRInput.SetControllerVibration(0, 0, OVRInput.Controller.LTouch);
                OVRInput.SetControllerVibration(0, 0, OVRInput.Controller.RTouch);
            }
        }
        // Start new two-hand scaling if both rays hit the same group
        else if (rightHitValid && leftHitValid && bothTriggersHeld)
        {
            Transform rightGroup = FindGroup(rightHit.transform);
            Transform leftGroup = FindGroup(leftHit.transform);

            // Both pointing at the same group
            if (rightGroup != null && rightGroup == leftGroup)
            {
                StartTwoHandScaling(rightGroup);
                return;
            }
        }

        // Single-hand thumbstick scaling (existing behavior)
        if (rightHitValid)
        {
            Transform group = FindGroup(rightHit.transform);
            if (group != null)
            {
                leftQuad = group.Find("LeftEyeQuad");
                rightQuad = group.Find("RightEyeQuad");

                if (currentGroup != group)
                {
                    currentGroup = group;
                    groupCollider = group.GetComponent<BoxCollider>();
                    if (groupCollider != null)
                        initialColliderSize = groupCollider.size;
                    if (leftQuad != null)
                        aspectRatio = leftQuad.localScale.x / leftQuad.localScale.y;
                }
            }

            ScaleQuads();
        }
        else
        {
            leftQuad = rightQuad = currentGroup = null;
            groupCollider = null;
        }
    }

    void UpdateRayRenderer(LineRenderer renderer, Transform hand, Vector3? hitPoint)
    {
        if (renderer == null || hand == null) return;
        renderer.SetPosition(0, hand.position);
        renderer.SetPosition(1, hitPoint ?? (hand.position + hand.forward * 10));
    }

    void StartTwoHandScaling(Transform group)
    {
        Transform left = group.Find("LeftEyeQuad");
        Transform right = group.Find("RightEyeQuad");
        if (left == null || right == null) return;

        isTwoHandScaling = true;
        twoHandScalingGroup = group;
        twoHandLeftQuad = left;
        twoHandRightQuad = right;
        twoHandCollider = group.GetComponent<BoxCollider>();

        initialControllerDistance = Vector3.Distance(leftHand.position, rightHand.position);
        initialLeftQuadScale = left.localScale;
        initialRightQuadScale = right.localScale;

        if (twoHandCollider != null)
            initialColliderSizeTwoHand = twoHandCollider.size;

        aspectRatio = left.localScale.x / left.localScale.y;

        ContinueTwoHandScaling();
    }

    void ContinueTwoHandScaling()
    {
        if (twoHandLeftQuad == null || twoHandRightQuad == null) return;

        // Calculate scale based on controller distance
        float currentDistance = Vector3.Distance(leftHand.position, rightHand.position);
        float scaleFactor = currentDistance / initialControllerDistance;

        // Apply scaled values
        float newHeight = initialLeftQuadScale.y * scaleFactor;
        float newWidth = newHeight * aspectRatio;

        twoHandLeftQuad.localScale = new Vector3(newWidth, newHeight, twoHandLeftQuad.localScale.z);
        twoHandRightQuad.localScale = new Vector3(newWidth, newHeight, twoHandRightQuad.localScale.z);

        // Scale collider
        if (twoHandCollider != null)
        {
            twoHandCollider.size = new Vector3(newWidth, newHeight, twoHandCollider.size.z);
        }

        // Haptic feedback
        OVRInput.SetControllerVibration(hapticStrength, hapticStrength, OVRInput.Controller.LTouch);
        OVRInput.SetControllerVibration(hapticStrength, hapticStrength, OVRInput.Controller.RTouch);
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

        float input = OVRInput.Get(OVRInput.Axis2D.SecondaryThumbstick).y;
        if (Mathf.Abs(input) < 0.01f) return;

        float grip = OVRInput.Get(OVRInput.Axis1D.SecondaryHandTrigger);
        float speed = scalingSpeed * (1f + grip * gripSpeedMultiplier);
        float scaleChange = input * speed * Time.deltaTime;
        float newHeight = leftQuad.localScale.y + scaleChange;
        if (newHeight <= 0f) return;
        float newWidth = newHeight * aspectRatio;

        leftQuad.localScale = new Vector3(newWidth, newHeight, leftQuad.localScale.z);
        rightQuad.localScale = new Vector3(newWidth, newHeight, rightQuad.localScale.z);

        // Scale the collider to match the quad size
        if (groupCollider != null)
        {
            groupCollider.size = new Vector3(newWidth, newHeight, groupCollider.size.z);
        }
    }
}
