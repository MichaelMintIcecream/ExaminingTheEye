using UnityEngine;
using TMPro;

/// <summary>
/// Loads images and medical information into ImageGroup quads
/// Automatically attached to ImageGroups when they receive data
/// </summary>
public class ImageQuadLoader : MonoBehaviour
{
    [Header("Text Display")]
    public TextMeshProUGUI nameText;
    public TextMeshProUGUI dateText;
    public TextMeshProUGUI medicalIDText;

    [Header("Current Data")]
    public string currentName;
    public string currentDate;
    public string currentMedicalID;

    private Transform leftQuad;
    private Transform rightQuad;

    void Start()
    {
        // Find quads in this ImageGroup
        FindQuads();

        // Try to find text components if not assigned
        if (nameText == null || dateText == null || medicalIDText == null)
        {
            FindTextComponents();
        }
    }

    void FindQuads()
    {
        leftQuad = transform.Find("LeftEyeQuad");
        rightQuad = transform.Find("RightEyeQuad");

        if (leftQuad == null || rightQuad == null)
        {
            Debug.LogWarning($"[ImageQuadLoader] Could not find quads in {gameObject.name}");
        }
    }

    void FindTextComponents()
    {
        // Look for TextMeshPro components in this ImageGroup
        TextMeshProUGUI[] texts = GetComponentsInChildren<TextMeshProUGUI>();

        foreach (var text in texts)
        {
            string textName = text.name.ToLower();
            if (textName.Contains("name") && nameText == null)
            {
                nameText = text;
            }
            else if (textName.Contains("date") && dateText == null)
            {
                dateText = text;
            }
            else if ((textName.Contains("id") || textName.Contains("medical")) && medicalIDText == null)
            {
                medicalIDText = text;
            }
        }

        Debug.Log($"[ImageQuadLoader] Auto-found texts - Name: {nameText != null}, Date: {dateText != null}, ID: {medicalIDText != null}");
    }

    void LoadTexturesToQuads(Texture2D leftTexture, Texture2D rightTexture)
    {
        if (leftQuad == null || rightQuad == null)
        {
            FindQuads();
            if (leftQuad == null || rightQuad == null)
            {
                Debug.LogError("[ImageQuadLoader] Cannot load textures - quads not found");
                return;
            }
        }

        // Get materials
        Renderer leftRenderer = leftQuad.GetComponent<Renderer>();
        Renderer rightRenderer = rightQuad.GetComponent<Renderer>();

        if (leftRenderer != null && rightRenderer != null)
        {
            // Set textures on materials
            leftRenderer.material.mainTexture = leftTexture;
            rightRenderer.material.mainTexture = rightTexture;

            // Reset any texture transforms (crop/scale)
            leftRenderer.material.mainTextureOffset = Vector2.zero;
            leftRenderer.material.mainTextureScale = Vector2.one;
            rightRenderer.material.mainTextureOffset = Vector2.zero;
            rightRenderer.material.mainTextureScale = Vector2.one;

            Debug.Log("[ImageQuadLoader] Textures loaded to quads");
        }
        else
        {
            Debug.LogError("[ImageQuadLoader] Quad renderers not found");
        }
    }

    void LoadMedicalInfo(string name, string date, string id)
    {
        currentName = name;
        currentDate = date;
        currentMedicalID = id;

        // Update text fields if they exist
        if (nameText != null)
        {
            nameText.text = name;
        }

        if (dateText != null)
        {
            dateText.text = date;
        }

        if (medicalIDText != null)
        {
            medicalIDText.text = id;
        }

        Debug.Log($"[ImageQuadLoader] Medical info updated - Name: {name}, Date: {date}, ID: {id}");
    }

    // Optional: Manual load methods
    public void SetTextures(Texture2D left, Texture2D right)
    {
        LoadTexturesToQuads(left, right);
    }

    public void SetMedicalInfo(string name, string date, string id)
    {
        LoadMedicalInfo(name, date, id);
    }

    public void ClearTextures()
    {
        if (leftQuad != null && rightQuad != null)
        {
            Renderer leftRenderer = leftQuad.GetComponent<Renderer>();
            Renderer rightRenderer = rightQuad.GetComponent<Renderer>();

            if (leftRenderer != null) leftRenderer.material.mainTexture = null;
            if (rightRenderer != null) rightRenderer.material.mainTexture = null;
        }
    }
}
