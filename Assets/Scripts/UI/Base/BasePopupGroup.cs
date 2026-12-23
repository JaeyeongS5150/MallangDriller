using UnityEngine;

/// <summary>KYH : 지상씬 시설 팝업 일괄 닫기</summary>
public class BasePopupGroup : MonoBehaviour
{
    [SerializeField] private CFacilityUIManager _uiManager;
    [SerializeField] private CFacilityUI_ExchangeSell _exchangeSellUI;

    /// <summary>KYH : 열려 있는 시설 팝업을 모두 닫기 (연구소 팝업 열기 · 닫기, 구역 이동 전에 사용)</summary>
    public void CloseAll()
    {
        _exchangeSellUI.Close();

        foreach (CFacilityPopupUIBase popup in FindObjectsOfType<CFacilityPopupUIBase>())
        {
            _uiManager.ClosePopup(popup);
        }
    }

    /// <summary>KYH : 맨 위 팝업 하나 닫기 (판매 팝업 → 강화 팝업 순서) · 닫은 팝업이 없으면 false</summary>
    public bool CloseTopmost()
    {
        if (_exchangeSellUI.gameObject.activeSelf)
        {
            _exchangeSellUI.Close();
            return true;
        }

        foreach (CFacilityPopupUIBase popup in FindObjectsOfType<CFacilityPopupUIBase>())
        {
            _uiManager.ClosePopup(popup);
            return true;
        }

        return false;
    }
}
