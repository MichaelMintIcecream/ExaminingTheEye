using UnityEngine;
using TMPro;

public class EntryData : MonoBehaviour
{
    public string patientName = "Unknown Patient";
    public string dateOfPhoto = "N/A";
    public string medicalID = "000000";
    public string leftEyeImagePath, rightEyeImagePath;
    public Texture2D leftEyeTexture, rightEyeTexture;
    public bool autoSetupFromChildren = true;

    private TextMeshProUGUI nameText, dateText, idText;

    void Start()
    {
        if (autoSetupFromChildren) FindTextComponents();
    }

    void FindTextComponents()
    {
        foreach (var text in GetComponentsInChildren<TextMeshProUGUI>())
        {
            if (text.name.Contains("Name")) { nameText = text; patientName = ExtractValue(text.text); }
            else if (text.name.Contains("Date")) { dateText = text; dateOfPhoto = ExtractValue(text.text); }
            else if (text.name.Contains("ID") || text.name.Contains("Medical")) { idText = text; medicalID = ExtractValue(text.text); }
        }
    }

    string ExtractValue(string text)
    {
        if (string.IsNullOrEmpty(text)) return "";
        int colon = text.IndexOf(':');
        return (colon >= 0 && colon < text.Length - 1) ? text.Substring(colon + 1).Trim() : text.Trim();
    }

    public void SetImagePaths(string left, string right) { leftEyeImagePath = left; rightEyeImagePath = right; }
    public void SetTextures(Texture2D left, Texture2D right) { leftEyeTexture = left; rightEyeTexture = right; }

    public void SetMedicalInfo(string name, string date, string id)
    {
        patientName = name; dateOfPhoto = date; medicalID = id;
        if (nameText != null) nameText.text = name;
        if (dateText != null) dateText.text = date;
        if (idText != null) idText.text = id;
    }
}
