using UnityEngine;
using UnityEngine.EventSystems;
using TMPro;

/// <summary>
/// 简单的工具提示组件
/// </summary>
public class Tooltip : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [TextArea(3, 10)]
    public string tooltipText = "工具提示内容";
    
    [SerializeField] private GameObject tooltipPrefab;
    private GameObject currentTooltip;
    
    public void OnPointerEnter(PointerEventData eventData)
    {
        if (tooltipPrefab != null && !string.IsNullOrEmpty(tooltipText))
        {
            // 创建工具提示
            currentTooltip = Instantiate(tooltipPrefab, transform);
            
            // 设置位置
            RectTransform rectTransform = currentTooltip.GetComponent<RectTransform>();
            if (rectTransform != null)
            {
                rectTransform.anchoredPosition = new Vector2(0, 60);
            }
            
            // 设置文本
            TextMeshProUGUI textComponent = currentTooltip.GetComponentInChildren<TextMeshProUGUI>();
            if (textComponent != null)
            {
                textComponent.text = tooltipText;
            }
        }
    }
    
    public void OnPointerExit(PointerEventData eventData)
    {
        if (currentTooltip != null)
        {
            Destroy(currentTooltip);
            currentTooltip = null;
        }
    }
    
    private void OnDisable()
    {
        if (currentTooltip != null)
        {
            Destroy(currentTooltip);
            currentTooltip = null;
        }
    }
}