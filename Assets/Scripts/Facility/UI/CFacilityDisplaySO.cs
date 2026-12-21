using UnityEngine;

// BSU: 시설별 UI 표시 데이터
[CreateAssetMenu(fileName = "FacilityDisplay_", menuName = "SO/Facility/Display")]
public class CFacilityDisplaySO : ScriptableObject
{
    #region 인스펙터

    [Header("대상 시설")]
    public EFacility facility;

    [Header("표시 텍스트")]
    public string displayName;

    [TextArea(3, 6)]
    public string descriptionFormat; // 레벨 = {0}Lv, 세부 수치 = {1}

    #endregion
}