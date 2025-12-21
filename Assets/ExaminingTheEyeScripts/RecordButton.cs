using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class RecordButton : MonoBehaviour
{
    public int recordIndex;

    private string patientName, dateOfPhoto, medicalID;

    void Start()
    {
        var button = GetComponent<Button>();
        if (button == null) return;

        button.onClick.AddListener(OnClick);
        ExtractMedicalInfo();
    }

    void ExtractMedicalInfo()
    {
        var entryData = GetComponent<EntryData>();
        if (entryData != null)
        {
            patientName = entryData.patientName;
            dateOfPhoto = entryData.dateOfPhoto;
            medicalID = entryData.medicalID;
            return;
        }

        foreach (var text in GetComponentsInChildren<TextMeshProUGUI>())
        {
            string n = text.name.ToLower();
            if (n.Contains("name")) patientName = text.text;
            else if (n.Contains("date")) dateOfPhoto = text.text;
            else if (n.Contains("id") || n.Contains("medical")) medicalID = text.text;
        }
    }

    void OnClick()
    {
        if (RecordHandler.Instance != null)
            RecordHandler.Instance.LoadRecordWithInfo(recordIndex, patientName, dateOfPhoto, medicalID);
    }

    public void SetIndex(int idx) => recordIndex = idx;
    public void SetMedicalInfo(string name, string date, string id)
    {
        patientName = name;
        dateOfPhoto = date;
        medicalID = id;
    }
}
