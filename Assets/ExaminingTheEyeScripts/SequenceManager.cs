using UnityEngine;
using System.Collections.Generic;
using TMPro;

public class SequenceManager : MonoBehaviour
{
    [Header("Controller")]
    public Transform leftHand;
    public LayerMask interactableLayer;

    [Header("Playback")]
    public float defaultInterval = 3.0f;
    public float minInterval = 0.5f, maxInterval = 10.0f;
    public float intervalSpeed = 2.0f;
    public float gripHoldThreshold = 0.5f;

    [Header("Colors")]
    public Color sequencedColor = Color.blue;
    public Color playingColor = Color.green;
    public Color defaultColor = Color.white;

    [Header("Tooltips")]
    public XRControllerTooltips leftTooltips;

    private List<SequenceEntry> sequence = new List<SequenceEntry>();
    private int currentIndex;
    private float timer, currentInterval, gripHoldTime;
    private bool isPlaying, gripWasHeld;
    private bool isPointingAtSequence;
    private Transform seqGroup, seqLeft, seqRight;

    public static SequenceManager Instance { get; private set; }

    public class SequenceEntry
    {
        public int recordIndex;
        public SequenceButton button;
        public SequenceEntry(int idx, SequenceButton btn) { recordIndex = idx; button = btn; }
    }

    void Awake()
    {
        if (Instance == null) { Instance = this; currentInterval = defaultInterval; }
        else Destroy(gameObject);
    }

    void Start()
    {
        var obj = GameObject.FindWithTag("SequenceGroup");
        if (obj != null)
        {
            seqGroup = obj.transform;
            seqLeft = seqGroup.Find("LeftEyeQuad");
            seqRight = seqGroup.Find("RightEyeQuad");
        }
    }

    void Update()
    {
        HandleControls();
        if (isPlaying)
        {
            timer += Time.deltaTime;
            if (timer >= currentInterval) { timer = 0f; GoNext(false); }
        }
    }

    void HandleControls()
    {
        if (leftHand == null) return;
        RaycastHit hit;
        if (!TryRaycast(out hit))
        {
            if (isPointingAtSequence) ClearSequenceTooltips();
            return;
        }

        if (!isPointingAtSequence) SetSequenceTooltips();

        if (OVRInput.GetDown(OVRInput.Button.Four)) GoNext(true);   // Y button
        if (OVRInput.GetDown(OVRInput.Button.Three)) GoPrev();      // X button

        // Thumbstick Y adjusts playback interval directly
        float y = OVRInput.Get(OVRInput.Axis2D.PrimaryThumbstick).y;
        if (Mathf.Abs(y) > 0.1f)
            currentInterval = Mathf.Clamp(currentInterval - y * intervalSpeed * Time.deltaTime, minInterval, maxInterval);

        // Grip tap toggles playback
        if (OVRInput.GetDown(OVRInput.Button.PrimaryHandTrigger))
            TogglePlayback();
    }

    void SetSequenceTooltips()
    {
        isPointingAtSequence = true;
        if (leftTooltips == null) return;
        leftTooltips.SetText("grip", "Play/Pause");
        leftTooltips.SetText("thumbstick", "Interval");
        leftTooltips.SetText("primary", "Previous");
        leftTooltips.SetText("secondary", "Next");
        leftTooltips.SetText("trigger", "");
        leftTooltips.ShowAll();
    }

    void ClearSequenceTooltips()
    {
        isPointingAtSequence = false;
        if (leftTooltips == null) return;
        leftTooltips.HideAll();
    }

    bool TryRaycast(out RaycastHit hit)
    {
        Ray ray = new Ray(leftHand.position, leftHand.forward);
        return Physics.Raycast(ray, out hit, Mathf.Infinity, interactableLayer) && hit.transform.root.CompareTag("SequenceGroup");
    }

    public void ToggleEntryInSequence(int idx, SequenceButton btn)
    {
        int existing = sequence.FindIndex(e => e.recordIndex == idx);
        if (existing >= 0)
        {
            sequence.RemoveAt(existing);
            btn.SetSequenceOrder(0, defaultColor);
            for (int i = 0; i < sequence.Count; i++)
                sequence[i].button.SetSequenceOrder(i + 1, sequencedColor);
        }
        else
        {
            sequence.Add(new SequenceEntry(idx, btn));
            btn.SetSequenceOrder(sequence.Count, sequencedColor);
        }
    }

    void TogglePlayback()
    {
        if (sequence.Count == 0 || seqGroup == null) return;
        isPlaying = !isPlaying;
        if (isPlaying) { currentIndex = 0; timer = 0f; DisplayEntry(); }
        else ClearHighlight();
    }

    void GoNext(bool manual)
    {
        if (sequence.Count == 0) return;
        ClearHighlight();
        currentIndex = (currentIndex + 1) % sequence.Count;
        DisplayEntry();
        if (manual) timer = 0f;
    }

    void GoPrev()
    {
        if (sequence.Count == 0) return;
        ClearHighlight();
        currentIndex = (currentIndex - 1 + sequence.Count) % sequence.Count;
        DisplayEntry();
        timer = 0f;
    }

    void DisplayEntry()
    {
        if (currentIndex >= sequence.Count || seqLeft == null || seqRight == null) return;
        if (RecordHandler.Instance == null) return;

        var record = RecordHandler.Instance.GetRecord(sequence[currentIndex].recordIndex);
        if (record == null) return;

        var leftRend = seqLeft.GetComponent<Renderer>();
        var rightRend = seqRight.GetComponent<Renderer>();
        if (leftRend != null && rightRend != null)
        {
            leftRend.material.mainTexture = record.leftTexture;
            rightRend.material.mainTexture = record.rightTexture;
            leftRend.material.mainTextureOffset = rightRend.material.mainTextureOffset = Vector2.zero;
            leftRend.material.mainTextureScale = rightRend.material.mainTextureScale = Vector2.one;
        }

        UpdateLabels(record);
        sequence[currentIndex].button.SetSequenceOrder(currentIndex + 1, playingColor);
    }

    void UpdateLabels(RecordHandler.Record record)
    {
        if (seqGroup == null) return;
        foreach (var text in seqGroup.GetComponentsInChildren<TextMeshProUGUI>())
        {
            string n = text.name.ToLower();
            if (n.Contains("name")) text.text = $"Name: {record.patientName}";
            else if (n.Contains("date")) text.text = $"Date: {record.date}";
            else if (n.Contains("id") || n.Contains("medical")) text.text = $"MRN: {record.medicalID}";
        }
    }

    void ClearHighlight()
    {
        if (currentIndex < sequence.Count)
            sequence[currentIndex].button.SetSequenceOrder(currentIndex + 1, sequencedColor);
    }

    public bool IsPlaying() => isPlaying;
    public int GetSequenceCount() => sequence.Count;

    public void ClearSequence()
    {
        isPlaying = false;
        foreach (var e in sequence) e.button.SetSequenceOrder(0, defaultColor);
        sequence.Clear();
        currentIndex = 0;
    }
}
