using UnityEngine;
using UnityEngine.UI;

/// <summary> SJY : 광부 슬라임 동상 팝업 열기 및 닫기 관리 </summary>
[RequireComponent(typeof(FacilityBuildingClickTarget))]
public class MinerStatue : MonoBehaviour
{
    [Header("열기 · 닫기")]
    [SerializeField] private FacilityBuildingClickTarget _clickTarget;
    [SerializeField] private GameObject _popupRoot;
    [SerializeField] private Button _dimButton;

    [Header("정산 보너스")]
    [SerializeField] private SettlementBonusPopup _bonusPopup;

    public bool IsOpen => _popupRoot.activeSelf;

    private void Awake()
    {
        _popupRoot.SetActive(false);
    }

    private void OnEnable()
    {
        _clickTarget.OnClicked += Open;
        _dimButton.onClick.AddListener(Close);
    }

    private void OnDisable()
    {
        _clickTarget.OnClicked -= Open;
        _dimButton.onClick.RemoveListener(Close);
    }

    private void Update()
    {
        if (IsOpen && Input.GetKeyDown(KeyCode.Escape))
        {
            Close();
        }
    }

    /// <summary> SJY : 정산 보너스 설정 팝업 열기 </summary>
    public void Open()
    {
        if (IsOpen)
        {
            return;
        }

        _popupRoot.SetActive(true);

        if (AudioManager.HasInstance && !FadeUI.IsTransitioning)
        {
            AudioManager.Instance.PlayPopupOpen();
        }
    }

    /// <summary> SJY : 정산 보너스 설정 팝업 닫기 </summary>
    public void Close()
    {
        if (!IsOpen)
        {
            return;
        }

        if (!_bonusPopup.ApplyBonusRates())
        {
            Debug.Log("정산 보너스 합계가 100%가 아니므로 기존 배율을 유지합니다.");
        }

        _popupRoot.SetActive(false);

        if (AudioManager.HasInstance && !FadeUI.IsTransitioning)
        {
            AudioManager.Instance.PlayPopupClose();
        }
    }
}