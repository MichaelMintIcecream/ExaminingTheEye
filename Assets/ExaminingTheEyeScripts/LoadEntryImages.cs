using UnityEngine;
using UnityEngine.UI;
using System.IO;
using System.Linq;

/// <summary>
/// Loads left and right eye images from NewImages folders and assigns them to entry buttons
/// Uses raw textures instead of sprites
/// </summary>
public class LoadEntryImages : MonoBehaviour
{
    [Header("Configuration")]
    [Tooltip("Path to the images folder relative to Assets")]
    public string imagesFolderPath = "NewImages";

    [Tooltip("The Content GameObject containing the Entry buttons")]
    public Transform contentParent;

    [Tooltip("Auto-find Content parent if not assigned")]
    public bool autoFindContent = true;

    void Start()
    {
        LoadImages();
    }

    public void LoadImages()
    {
        // Find Content parent if not assigned
        if (contentParent == null && autoFindContent)
        {
            GameObject contentObj = GameObject.Find("Content");
            if (contentObj != null)
            {
                contentParent = contentObj.transform;
                Debug.Log("[LoadEntryImages] Found Content GameObject");
            }
            else
            {
                Debug.LogError("[LoadEntryImages] Content GameObject not found!");
                return;
            }
        }

        if (contentParent == null)
        {
            Debug.LogError("[LoadEntryImages] Content parent not assigned!");
            return;
        }

        // Get all entry children
        int entryCount = contentParent.childCount;
        Debug.Log($"[LoadEntryImages] Found {entryCount} entries in Content");

        // Build the full path to NewImages folder
        string basePath = Path.Combine(Application.dataPath, imagesFolderPath);

        if (!Directory.Exists(basePath))
        {
            Debug.LogError($"[LoadEntryImages] Images folder not found at: {basePath}");
            return;
        }

        // Get all numbered folders (1, 2, 3, etc.)
        var folders = Directory.GetDirectories(basePath)
            .Select(f => new { Path = f, Name = Path.GetFileName(f) })
            .Where(f => int.TryParse(f.Name, out _))
            .OrderBy(f => int.Parse(f.Name))
            .ToList();

        Debug.Log($"[LoadEntryImages] Found {folders.Count} numbered image folders");

        // Assign images to entries
        for (int i = 0; i < Mathf.Min(entryCount, folders.Count); i++)
        {
            Transform entry = contentParent.GetChild(i);
            string folderPath = folders[i].Path;
            string folderName = folders[i].Name;

            // Find both left and right eye images
            string leftImagePath = FindLeftEyeImage(folderPath);
            string rightImagePath = FindRightEyeImage(folderPath);

            if (!string.IsNullOrEmpty(leftImagePath) && !string.IsNullOrEmpty(rightImagePath))
            {
                AssignImagesToEntry(entry, leftImagePath, rightImagePath, folderName, i + 1);
            }
            else
            {
                Debug.LogWarning($"[LoadEntryImages] Missing images in folder: {folderName} (L: {leftImagePath != null}, R: {rightImagePath != null})");
            }
        }

        Debug.Log("[LoadEntryImages] Image loading complete!");
    }

    string FindLeftEyeImage(string folderPath)
    {
        // Look for files ending with _L.jpg or _L.png (but not "copy")
        var leftImages = Directory.GetFiles(folderPath, "*_L.*")
            .Where(f => !f.Contains("copy", System.StringComparison.OrdinalIgnoreCase))
            .Where(f => f.EndsWith(".jpg", System.StringComparison.OrdinalIgnoreCase) ||
                       f.EndsWith(".png", System.StringComparison.OrdinalIgnoreCase) ||
                       f.EndsWith(".jpeg", System.StringComparison.OrdinalIgnoreCase))
            .ToArray();

        if (leftImages.Length > 0)
        {
            return leftImages[0];
        }

        // If no _L image found, try to find any image that isn't _R
        var allImages = Directory.GetFiles(folderPath)
            .Where(f => !f.Contains("_R", System.StringComparison.OrdinalIgnoreCase))
            .Where(f => !f.Contains(".meta"))
            .Where(f => !f.Contains(".DS_Store"))
            .Where(f => f.EndsWith(".jpg", System.StringComparison.OrdinalIgnoreCase) ||
                       f.EndsWith(".png", System.StringComparison.OrdinalIgnoreCase) ||
                       f.EndsWith(".jpeg", System.StringComparison.OrdinalIgnoreCase))
            .ToArray();

        return allImages.Length > 0 ? allImages[0] : null;
    }

    string FindRightEyeImage(string folderPath)
    {
        // Look for files ending with _R.jpg or _R.png (but not "copy")
        var rightImages = Directory.GetFiles(folderPath, "*_R.*")
            .Where(f => !f.Contains("copy", System.StringComparison.OrdinalIgnoreCase))
            .Where(f => f.EndsWith(".jpg", System.StringComparison.OrdinalIgnoreCase) ||
                       f.EndsWith(".png", System.StringComparison.OrdinalIgnoreCase) ||
                       f.EndsWith(".jpeg", System.StringComparison.OrdinalIgnoreCase))
            .ToArray();

        return rightImages.Length > 0 ? rightImages[0] : null;
    }

    void AssignImagesToEntry(Transform entry, string leftImagePath, string rightImagePath, string folderName, int folderNumber)
    {
        // Load left eye texture
        Texture2D leftTexture = LoadTextureFromFile(leftImagePath);
        if (leftTexture == null)
        {
            Debug.LogError($"[LoadEntryImages] Failed to load left texture: {leftImagePath}");
            return;
        }

        // Load right eye texture
        Texture2D rightTexture = LoadTextureFromFile(rightImagePath);
        if (rightTexture == null)
        {
            Debug.LogError($"[LoadEntryImages] Failed to load right texture: {rightImagePath}");
            Destroy(leftTexture);
            return;
        }

        // Apply left texture directly to button thumbnail
        ApplyTextureToButton(entry, leftTexture);

        // Add or get EntryData component
        EntryData entryData = entry.GetComponent<EntryData>();
        if (entryData == null)
        {
            entryData = entry.gameObject.AddComponent<EntryData>();
        }

        // Set textures and paths
        entryData.SetTextures(leftTexture, rightTexture);
        entryData.SetImagePaths(leftImagePath, rightImagePath);

        // Generate medical information from folder name
        string imageName = Path.GetFileNameWithoutExtension(leftImagePath);
        string patientName = $"Patient {folderNumber}";
        string date = System.DateTime.Now.ToString("yyyy-MM-dd");
        string medicalID = $"ID-{folderNumber:D6}";

        entryData.SetMedicalInfo(patientName, date, medicalID);

        Debug.Log($"[LoadEntryImages] Loaded entry {folderNumber}: {patientName} with images from folder {folderName}");
    }

    void ApplyTextureToButton(Transform entry, Texture2D texture)
    {
        // Try to find RawImage component first (best for raw textures)
        RawImage rawImage = FindRawImageInEntry(entry);
        if (rawImage != null)
        {
            rawImage.texture = texture;
            Debug.Log("[LoadEntryImages] Applied texture to RawImage");
            return;
        }

        // Fallback to Image component
        Image imageComponent = FindImageComponentInEntry(entry);
        if (imageComponent != null)
        {
            // Apply texture directly via material
            if (imageComponent.material != null)
            {
                imageComponent.material.mainTexture = texture;
                Debug.Log("[LoadEntryImages] Applied texture directly to Image material");
            }
            else
            {
                Debug.LogWarning("[LoadEntryImages] Image component has no material, texture not applied");
            }
        }
        else
        {
            Debug.LogWarning("[LoadEntryImages] No Image or RawImage component found in entry");
        }
    }

    Texture2D LoadTextureFromFile(string filePath)
    {
        if (!File.Exists(filePath))
        {
            Debug.LogError($"[LoadEntryImages] File not found: {filePath}");
            return null;
        }

        byte[] imageData = File.ReadAllBytes(filePath);
        Texture2D texture = new Texture2D(2, 2);

        if (texture.LoadImage(imageData))
        {
            return texture;
        }
        else
        {
            Debug.LogError($"[LoadEntryImages] Failed to load image data: {filePath}");
            Destroy(texture);
            return null;
        }
    }

    RawImage FindRawImageInEntry(Transform entry)
    {
        // First check if the entry itself has a RawImage component
        RawImage rawImg = entry.GetComponent<RawImage>();
        if (rawImg != null) return rawImg;

        // Then check immediate children for an object named "Image"
        Transform imageChild = entry.Find("Image");
        if (imageChild != null)
        {
            rawImg = imageChild.GetComponent<RawImage>();
            if (rawImg != null) return rawImg;
        }

        // Finally, search all children
        return entry.GetComponentInChildren<RawImage>();
    }

    Image FindImageComponentInEntry(Transform entry)
    {
        // First check if the entry itself has an Image component
        Image img = entry.GetComponent<Image>();
        if (img != null) return img;

        // Then check immediate children for an object named "Image"
        Transform imageChild = entry.Find("Image");
        if (imageChild != null)
        {
            img = imageChild.GetComponent<Image>();
            if (img != null) return img;
        }

        // Finally, search all children
        return entry.GetComponentInChildren<Image>();
    }

    // Optional: Call this from editor or inspector button
    public void ReloadImages()
    {
        // Clear existing textures first
        if (contentParent != null)
        {
            for (int i = 0; i < contentParent.childCount; i++)
            {
                Transform entry = contentParent.GetChild(i);

                // Clear RawImage
                RawImage rawImg = FindRawImageInEntry(entry);
                if (rawImg != null)
                {
                    if (rawImg.texture != null)
                    {
                        Destroy(rawImg.texture);
                        rawImg.texture = null;
                    }
                }

                // Clear Image material texture
                Image img = FindImageComponentInEntry(entry);
                if (img != null && img.material != null && img.material.mainTexture != null)
                {
                    Destroy(img.material.mainTexture);
                    img.material.mainTexture = null;
                }

                // Clear EntryData
                EntryData entryData = entry.GetComponent<EntryData>();
                if (entryData != null)
                {
                    if (entryData.leftEyeTexture != null) Destroy(entryData.leftEyeTexture);
                    if (entryData.rightEyeTexture != null) Destroy(entryData.rightEyeTexture);
                }
            }
        }

        LoadImages();
    }
}
