using UnityEngine;

/// <summary>SJY : 광부 슬라임 동상 클릭 및 팝업 호출</summary>
[RequireComponent(typeof(FacilityBuildingClickTarget))]
public class MinerStatue : MonoBehaviour
{
    [SerializeField] private FacilityBuildingClickTarget _clickTarget;

    private void OnEnable()
    {
        _clickTarget.OnClicked += OpenBonusPopup;
    }

    private void OnDisable()
    {
        _clickTarget.OnClicked -= OpenBonusPopup;
    }

    /// <summary>SJY : 정산 보너스 팝업 열기</summary>
    private void OpenBonusPopup()
    {
        Debug.Log("슬라임 동상 클릭");
    }
}