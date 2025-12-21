using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class SequenceButton : MonoBehaviour
{
    public int recordIndex;
    public TextMeshProUGUI orderText;
    public Image buttonImage;

    private Button button;
    private Color originalColor;

    void Start()
    {
        button = GetComponent<Button>();
        if (button == null) return;

        if (orderText == null) orderText = GetComponentInChildren<TextMeshProUGUI>();
        if (buttonImage == null) buttonImage = GetComponent<Image>();
        if (buttonImage != null) originalColor = buttonImage.color;
        if (orderText != null) orderText.text = "";

        button.onClick.AddListener(OnClick);
    }

    void OnClick()
    {
        if (SequenceManager.Instance != null)
            SequenceManager.Instance.ToggleEntryInSequence(recordIndex, this);
    }

    public void SetSequenceOrder(int order, Color color)
    {
        if (orderText != null) orderText.text = order > 0 ? order.ToString() : "";
        if (buttonImage != null) buttonImage.color = order > 0 ? color : originalColor;
    }

    public int GetCurrentOrder() => orderText != null && int.TryParse(orderText.text, out int o) ? o : 0;
    public bool IsInSequence() => GetCurrentOrder() > 0;
    public void SetRecordIndex(int idx) => recordIndex = idx;
}
