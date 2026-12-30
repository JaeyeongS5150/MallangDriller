using UnityEngine;

/// <summary>KYH : 지상씬 시설 팝업 일괄 닫기 (시설 강화 · 판매 · 교환소)</summary>
public class BasePopupGroup : MonoBehaviour
{
    [Header("시설 팝업")]
    [SerializeField] private CFacilityUIManager _uiManager;
    [SerializeField] private CFacilityUI_ExchangeSell _exchangeSellUI;
    [SerializeField] private ExchangeSellPopup _exchangePopup;

    /// <summary>KYH : 열려 있는 시설 팝업을 모두 닫기</summary>
    public void CloseAll()
    {
        _exchangeSellUI.Close();
        _exchangePopup.Close();

        foreach (CFacilityPopupUIBase popup in FindObjectsOfType<CFacilityPopupUIBase>())
        {
            _uiManager.ClosePopup(popup);
        }
    }

    /// <summary>KYH : 맨 위 팝업 하나 닫기 (판매 팝업 → 강화 팝업 순서 · 닫은 팝업이 없으면 false)</summary>
    public bool CloseTopmost()
    {
        if (_exchangeSellUI.gameObject.activeSelf)
        {
            _exchangeSellUI.Close();
            return true;
        }

        // 강화 팝업은 열린 순서를 아는 UI 매니저가 맨 위 하나만 닫음
        if (FindObjectOfType<CFacilityPopupUIBase>() != null)
        {
            _uiManager.CloseTopPopup();
            return true;
        }

        return false;
    }
}
