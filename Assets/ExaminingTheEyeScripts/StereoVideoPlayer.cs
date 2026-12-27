using UnityEngine;
using UnityEngine.Video;

/// <summary>
/// Plays side-by-side stereo videos on ImageGroup quads using the existing LeftEyeShader and RightEyeShader
/// Video should have left eye on left half, right eye on right half
/// </summary>
public class StereoVideoPlayer : MonoBehaviour
{
    [Header("Video Source")]
    [Tooltip("Side-by-side stereo video file (left eye on left half, right eye on right half)")]
    public VideoClip stereoVideoClip;

    [Header("Target Quads")]
    public Transform leftEyeQuad;
    public Transform rightEyeQuad;

    [Header("Playback Settings")]
    public bool playOnAwake = true;
    public bool loop = true;
    [Range(0f, 2f)]
    public float playbackSpeed = 1.0f;

    [Header("Auto-Find Settings")]
    public bool autoFindQuads = true;

    private VideoPlayer videoPlayer;
    private RenderTexture videoRenderTexture;
    private Material leftMaterial;
    private Material rightMaterial;
    private bool intentionallyPaused;

    void Start()
    {
        SetupVideoPlayer();
    }

    public void SetupVideoPlayer()
    {
        // Auto-find quads if needed
        if (autoFindQuads && (leftEyeQuad == null || rightEyeQuad == null))
        {
            FindQuads();
        }

        if (leftEyeQuad == null || rightEyeQuad == null)
        {
            Debug.LogError("[StereoVideoPlayer] LeftEyeQuad or RightEyeQuad not assigned!");
            return;
        }

        if (stereoVideoClip == null)
        {
            Debug.LogError("[StereoVideoPlayer] No stereo video clip assigned!");
            return;
        }

        // Get or create materials
        GetMaterials();

        // Setup video player
        SetupSideBySideVideo();

        Debug.Log("[StereoVideoPlayer] Video player setup complete");
    }

    void FindQuads()
    {
        leftEyeQuad = transform.Find("LeftEyeQuad");
        rightEyeQuad = transform.Find("RightEyeQuad");

        if (leftEyeQuad != null && rightEyeQuad != null)
        {
            Debug.Log("[StereoVideoPlayer] Auto-found LeftEyeQuad and RightEyeQuad");
        }
        else
        {
            Debug.LogWarning("[StereoVideoPlayer] Could not auto-find quads. Please assign manually.");
        }
    }

    void GetMaterials()
    {
        Renderer leftRenderer = leftEyeQuad.GetComponent<Renderer>();
        Renderer rightRenderer = rightEyeQuad.GetComponent<Renderer>();

        if (leftRenderer != null && rightRenderer != null)
        {
            // Create material instances
            leftMaterial = new Material(leftRenderer.material);
            rightMaterial = new Material(rightRenderer.material);

            // Assign to renderers
            leftRenderer.material = leftMaterial;
            rightRenderer.material = rightMaterial;

            Debug.Log("[StereoVideoPlayer] Created material instances");
        }
        else
        {
            Debug.LogError("[StereoVideoPlayer] Could not find renderers on quads!");
        }
    }

    void SetupSideBySideVideo()
    {
        // Create render texture for full video
        int width = (int)stereoVideoClip.width;
        int height = (int)stereoVideoClip.height;

        videoRenderTexture = new RenderTexture(width, height, 0);
        videoRenderTexture.Create();

        // Create video player
        videoPlayer = gameObject.AddComponent<VideoPlayer>();
        videoPlayer.clip = stereoVideoClip;
        videoPlayer.renderMode = VideoRenderMode.RenderTexture;
        videoPlayer.targetTexture = videoRenderTexture;
        videoPlayer.playOnAwake = false;
        videoPlayer.isLooping = loop;
        videoPlayer.playbackSpeed = playbackSpeed;

        // Apply to materials with UV offset to show left/right halves
        leftMaterial.mainTexture = videoRenderTexture;
        leftMaterial.mainTextureScale = new Vector2(0.5f, 1.0f);
        leftMaterial.mainTextureOffset = new Vector2(0.0f, 0.0f);

        rightMaterial.mainTexture = videoRenderTexture;
        rightMaterial.mainTextureScale = new Vector2(0.5f, 1.0f);
        rightMaterial.mainTextureOffset = new Vector2(0.5f, 0.0f);

        // Ensure looping and handle end-of-video
        videoPlayer.prepareCompleted += OnVideoPrepared;
        videoPlayer.loopPointReached += OnLoopPointReached;
        videoPlayer.errorReceived += OnVideoError;
        videoPlayer.Prepare();

        Debug.Log("[StereoVideoPlayer] Side-by-side video initialized, preparing...");
    }

    void OnVideoPrepared(VideoPlayer vp)
    {
        Debug.Log("[StereoVideoPlayer] Video prepared, starting playback");
        vp.isLooping = true;
        if (playOnAwake)
        {
            vp.Play();
        }
    }

    void OnLoopPointReached(VideoPlayer vp)
    {
        // Safety: force restart if looping didn't kick in
        if (loop && !vp.isPlaying)
        {
            vp.time = 0;
            vp.Play();
        }
    }

    void OnVideoError(VideoPlayer vp, string message)
    {
        Debug.LogError($"[StereoVideoPlayer] Video error: {message}. Attempting restart.");
        vp.Stop();
        vp.Prepare();
    }

    void Update()
    {
        // Guard against video silently stopping (but respect intentional pauses)
        if (loop && !intentionallyPaused && videoPlayer != null && videoPlayer.isPrepared && !videoPlayer.isPlaying)
        {
            videoPlayer.time = 0;
            videoPlayer.Play();
        }
    }

    public void Play()
    {
        intentionallyPaused = false;
        if (videoPlayer != null) videoPlayer.Play();
    }

    public void Pause()
    {
        intentionallyPaused = true;
        if (videoPlayer != null) videoPlayer.Pause();
    }

    public void Stop()
    {
        intentionallyPaused = true;
        if (videoPlayer != null) videoPlayer.Stop();
    }

    public void SetPlaybackSpeed(float speed)
    {
        playbackSpeed = Mathf.Clamp(speed, 0f, 2f);
        if (videoPlayer != null) videoPlayer.playbackSpeed = playbackSpeed;
    }

    public bool IsPlaying()
    {
        return videoPlayer != null && videoPlayer.isPlaying;
    }

    public void SeekToTime(float seconds)
    {
        if (videoPlayer != null) videoPlayer.time = seconds;
    }

    public float GetCurrentTime()
    {
        return videoPlayer != null ? (float)videoPlayer.time : 0f;
    }

    public float GetDuration()
    {
        return videoPlayer != null ? (float)videoPlayer.length : 0f;
    }

    void OnDestroy()
    {
        if (videoRenderTexture != null) Destroy(videoRenderTexture);
        if (leftMaterial != null) Destroy(leftMaterial);
        if (rightMaterial != null) Destroy(rightMaterial);
    }
}
