using UnityEngine;
using UnityEngine.Video;

public class VideoPlaybackController : MonoBehaviour
{
    [Header("Controller")]
    public Transform leftHand;
    public LayerMask interactableLayer;

    [Header("Speed")]
    public float minSpeed = 0.25f;
    public float maxSpeed = 2.0f;
    public float speedAdjustRate = 1.0f;

    [Header("Tooltips")]
    public XRControllerTooltips leftTooltips;

    private VideoPlayer videoPlayer;
    private StereoVideoPlayer stereoPlayer;
    private Transform videoGroup;
    private float currentSpeed = 1.0f;
    private bool isPointingAtVideo;

    void Update()
    {
        if (leftHand == null) return;

        RaycastHit hit;
        if (TryRaycast(out hit))
        {
            Transform group = FindVideoGroup(hit.transform);
            if (group != null)
            {
                if (videoGroup != group) SetupVideoGroup(group);

                if (!isPointingAtVideo) SetVideoTooltips();

                if (videoPlayer != null)
                {
                    AdjustSpeed();
                    if (OVRInput.GetDown(OVRInput.Button.PrimaryHandTrigger))
                        TogglePlay();
                }
            }
        }
        else if (isPointingAtVideo)
        {
            ClearVideoTooltips();
        }
    }

    bool TryRaycast(out RaycastHit hit)
    {
        Ray ray = new Ray(leftHand.position, leftHand.forward);
        return Physics.Raycast(ray, out hit, Mathf.Infinity, interactableLayer) && FindVideoGroup(hit.transform) != null;
    }

    Transform FindVideoGroup(Transform t)
    {
        Transform current = t;
        while (current != null)
        {
            if (current.CompareTag("VideoGroup")) return current;
            current = current.parent;
        }
        return null;
    }

    void SetupVideoGroup(Transform group)
    {
        videoGroup = group;
        videoPlayer = group.GetComponent<VideoPlayer>() ?? group.GetComponentInChildren<VideoPlayer>();
        stereoPlayer = group.GetComponent<StereoVideoPlayer>() ?? group.GetComponentInChildren<StereoVideoPlayer>();

        if (videoPlayer != null)
        {
            videoPlayer.isLooping = true;
            currentSpeed = (float)videoPlayer.playbackSpeed;
        }
    }

    void AdjustSpeed()
    {
        float y = OVRInput.Get(OVRInput.Axis2D.PrimaryThumbstick).y;
        if (Mathf.Abs(y) < 0.1f) return;

        currentSpeed = Mathf.Clamp(currentSpeed + y * speedAdjustRate * Time.deltaTime, minSpeed, maxSpeed);
        videoPlayer.playbackSpeed = currentSpeed;
    }

    void TogglePlay()
    {
        if (videoPlayer == null) return;
        if (stereoPlayer != null)
        {
            if (videoPlayer.isPlaying) stereoPlayer.Pause();
            else stereoPlayer.Play();
        }
        else
        {
            if (videoPlayer.isPlaying) videoPlayer.Pause();
            else videoPlayer.Play();
        }
    }

    void SetVideoTooltips()
    {
        isPointingAtVideo = true;
        if (leftTooltips == null) return;
        leftTooltips.SetText("grip", "Play/Pause");
        leftTooltips.SetText("thumbstick", "Speed");
        leftTooltips.SetText("trigger", "");
        leftTooltips.SetText("primary", "");
        leftTooltips.SetText("secondary", "");
        leftTooltips.ShowAll();
    }

    void ClearVideoTooltips()
    {
        isPointingAtVideo = false;
        if (leftTooltips == null) return;
        leftTooltips.HideAll();
    }

    public bool IsPlaying() => videoPlayer != null && videoPlayer.isPlaying;
    public VideoPlayer GetVideoPlayer() => videoPlayer;
    public float GetSpeed() => currentSpeed;
}
