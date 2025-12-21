using UnityEngine;
using TMPro;

public class RecordHandler : MonoBehaviour
{
    [System.Serializable]
    public class Record
    {
        public Texture2D leftTexture, rightTexture;
        public string patientName, date, medicalID;
    }

    public Record[] records;

    private Transform selectedGroup, selectedLeft, selectedRight;

    public static RecordHandler Instance { get; private set; }

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    public void SetSelectedQuads(Transform group, Transform left, Transform right)
    {
        selectedGroup = group;
        selectedLeft = left;
        selectedRight = right;
    }

    public void LoadRecord(int index)
    {
        if (index < 0 || index >= records.Length) return;
        var r = records[index];
        LoadRecordWithInfo(index, r.patientName, r.date, r.medicalID);
    }

    public void LoadRecordWithInfo(int index, string name, string date, string id)
    {
        if (index < 0 || index >= records.Length) return;
        if (selectedLeft == null || selectedRight == null) return;

        var record = records[index];
        if (record.leftTexture == null || record.rightTexture == null) return;

        string finalName = string.IsNullOrEmpty(name) ? record.patientName : name;
        string finalDate = string.IsNullOrEmpty(date) ? record.date : date;
        string finalID = string.IsNullOrEmpty(id) ? record.medicalID : id;

        LoadTextures(record.leftTexture, record.rightTexture);
        LoadMedicalInfo(finalName, finalDate, finalID);
    }

    void LoadTextures(Texture2D left, Texture2D right)
    {
        var leftRend = selectedLeft.GetComponent<Renderer>();
        var rightRend = selectedRight.GetComponent<Renderer>();
        if (leftRend == null || rightRend == null) return;

        var leftMat = leftRend.material;
        var rightMat = rightRend.material;

        // Verify correct shaders
        if (leftMat.shader != Shader.Find("Custom/LeftEyeShader"))
            leftRend.material = leftMat = new Material(Shader.Find("Custom/LeftEyeShader"));
        if (rightMat.shader != Shader.Find("Custom/RightEyeShader"))
            rightRend.material = rightMat = new Material(Shader.Find("Custom/RightEyeShader"));

        leftMat.mainTexture = left;
        rightMat.mainTexture = right;
        leftMat.mainTextureOffset = rightMat.mainTextureOffset = Vector2.zero;
        leftMat.mainTextureScale = rightMat.mainTextureScale = Vector2.one;

        if (QuadSelector.Instance != null) QuadSelector.Instance.ClearSelection();
    }

    void LoadMedicalInfo(string name, string date, string id)
    {
        if (selectedGroup == null) return;

        var loader = selectedGroup.GetComponent<ImageQuadLoader>();
        if (loader != null)
        {
            loader.SetMedicalInfo($"Name: {name}", $"Date: {date}", $"MRN: {id}");
            return;
        }

        foreach (var text in selectedGroup.GetComponentsInChildren<TextMeshProUGUI>())
        {
            string n = text.name.ToLower();
            if (n.Contains("name")) text.text = $"Name: {name}";
            else if (n.Contains("date")) text.text = $"Date: {date}";
            else if (n.Contains("id") || n.Contains("medical")) text.text = $"MRN: {id}";
        }
    }

    public bool HasSelection() => selectedLeft != null && selectedRight != null;
    public Transform GetSelectedGroup() => selectedGroup;
    public void ClearSelection() { selectedGroup = selectedLeft = selectedRight = null; }
    public int GetRecordCount() => records.Length;
    public Record GetRecord(int index) => (index >= 0 && index < records.Length) ? records[index] : null;
}
