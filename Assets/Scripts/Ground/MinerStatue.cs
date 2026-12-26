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
        _popupRoot.SetActive(true);
    }

    /// <summary> SJY : 정산 보너스 설정 팝업 닫기 </summary>
    public void Close()
    {
        _popupRoot.SetActive(false);
    }
}