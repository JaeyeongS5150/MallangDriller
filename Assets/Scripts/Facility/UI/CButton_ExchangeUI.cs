using UnityEngine;
using UnityEngine.UI;

public class CButton_ExchangeUI : MonoBehaviour
{
    #region 인스펙터

    [SerializeField] private Button _openButton;
    [SerializeField] private CFacilityUI_Exchange _exchangeUI;

    #endregion

    private void Awake()
    {
        if (_openButton == null)
        {
            _openButton = GetComponent<Button>();
        }

        if (_openButton == null)
        {
            return;
        }

        _openButton.onClick.RemoveAllListeners();
        _openButton.onClick.AddListener(OnClickOpen);
    }

    private void OnClickOpen()
    {
        if (_exchangeUI == null)
        {
            return;
        }

        _exchangeUI.OpenExchange();
    }
}
