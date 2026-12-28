using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>KYH : 시설 강화 팝업 보조 표시 (다음 레벨 효과 · 강화 결과 안내)</summary>
public class FacilityUpgradeFeedbackView : MonoBehaviour
{
    private const string LevelDataPath = "SO/Facility_LevelDataSO/";

    [Header("시설 · 비용 · 골드")]
    [SerializeField] private CFacilityManager _facilityManager;
    [SerializeField] private CFacility_UpgradeCostTable _costTable;
    [SerializeField] private CGoldManager _goldManager;

    [Header("강화 팝업 · 연구소 팝업")]
    [SerializeField] private Button _upgradeButton;
    [SerializeField] private FacilityLabPopup _labPopup;

    [Header("다음 레벨 효과 · 결과 안내 텍스트")]
    [SerializeField] private TMP_Text _nextEffectText;
    [SerializeField] private TMP_Text _feedbackText;

    private CFacility_Drill_LevelDataSO _drillLevelData;
    private CFacility_FuelTank_LevelDataSO _fuelTankLevelData;
    private CFacility_Storage_LevelDataSO _storageLevelData;
    private CFacility_Drone_LevelDataSO _droneLevelData;
    private CFacility_Exchange_LevelDataSO _exchangeLevelData;

    private EFacility _currentFacility = EFacility.None;
    private bool _isDirty;
    private bool _isWaitingResult;
    private bool _isUpgraded;

    /// <summary>KYH : 시설별 레벨 데이터 불러오기</summary>
    private void Awake()
    {
        _drillLevelData = Resources.Load<CFacility_Drill_LevelDataSO>(LevelDataPath + "Facility_Drill_LevelDataSO");
        _fuelTankLevelData = Resources.Load<CFacility_FuelTank_LevelDataSO>(LevelDataPath + "Facility_FuelTank_LevelDataSO");
        _storageLevelData = Resources.Load<CFacility_Storage_LevelDataSO>(LevelDataPath + "Facility_Storage_LevelDataSO");
        _droneLevelData = Resources.Load<CFacility_Drone_LevelDataSO>(LevelDataPath + "Facility_Drone_LevelDataSO");
        _exchangeLevelData = Resources.Load<CFacility_Exchange_LevelDataSO>(LevelDataPath + "Facility_Exchange_LevelDataSO");
    }

    private void OnEnable()
    {
        _labPopup.OnFacilitySelected += HandleFacilityOpened;

        _upgradeButton.onClick.AddListener(HandleUpgradeClicked);
        _facilityManager.OnFacilityChanged += HandleFacilityChanged;
    }

    private void OnDisable()
    {
        _labPopup.OnFacilitySelected -= HandleFacilityOpened;
        _upgradeButton.onClick.RemoveListener(HandleUpgradeClicked);
        _facilityManager.OnFacilityChanged -= HandleFacilityChanged;
    }

    /// <summary>KYH : 시설 버튼 · 강화 버튼을 누른 프레임 끝에서 표시 갱신</summary>
    private void LateUpdate()
    {
        if (_currentFacility == EFacility.None || (!_isDirty && !_isWaitingResult))
        {
            return;
        }

        if (_isWaitingResult)
        {
            ShowResult();
        }

        _isDirty = false;
        _isWaitingResult = false;
        RefreshNextEffect();
    }

    #region ==== 입력 ====

    private void HandleFacilityOpened(EFacility facility)
    {
        _currentFacility = facility;
        _feedbackText.text = string.Empty;
        _isDirty = true;
    }

    private void HandleUpgradeClicked()
    {
        _isWaitingResult = true;
        _isUpgraded = false;
    }

    private void HandleFacilityChanged(EFacility facility)
    {
        if (facility == _currentFacility)
        {
            _isUpgraded = true;
        }
    }

    #endregion ==== 입력 ====

    #region ==== 표시 ====

    /// <summary>KYH : 강화 성공 · 최대 레벨 · 골드 부족 안내</summary>
    private void ShowResult()
    {
        int level = _facilityManager.GetFacilityLevel(_currentFacility);

        if (_isUpgraded)
        {
            _feedbackText.text = $"Lv.{level} 강화 완료!";
        }
        else if (!_costTable.GetUpgradeCost(_currentFacility, out int cost))
        {
            _feedbackText.text = "이미 최대 레벨이에요";
        }
        else
        {
            int shortage = Mathf.Max(0, cost - _goldManager.GetGold());
            _feedbackText.text = $"골드가 {DisplayFormat.Count(shortage)}G 부족해요";
        }
    }

    /// <summary>KYH : 다음 레벨 효과 문구 갱신 (최대 레벨이면 안내)</summary>
    private void RefreshNextEffect()
    {
        int level = _facilityManager.GetFacilityLevel(_currentFacility);

        _nextEffectText.text = level >= FacilityLevelSave.MaxLevel
            ? "더 이상 강화할 수 없어요"
            : $"다음 레벨 (Lv.{level + 1}) : {GetEffectText(level + 1)}";
    }

    /// <summary>KYH : 레벨 데이터에서 해당 레벨의 효과 문구 생성</summary>
    private string GetEffectText(int level)
    {
        switch (_currentFacility)
        {
            case EFacility.Drill:
                return $"속도 {_drillLevelData.GetFacilityLevelData(level)}m/s";

            case EFacility.FuelTank:
                return $"연료 용량 {_fuelTankLevelData.GetFacilityLevelData(level)}";

            case EFacility.Storage:
                Dictionary<EOre, int> storage = _storageLevelData.GetFacilityLevelData(level);
                return string.Join(" · ", GroundOre.StorageOres.Select(ore => $"{GroundOre.GetName(ore)} {storage[ore]}"));

            case EFacility.Drone:
                (int droneAmount, float cooldown, float miningTime) drone = _droneLevelData.GetFacilityLevelData(level);
                return $"드론 {drone.droneAmount}대 · 탐지 {drone.cooldown}초 · 채굴 {drone.miningTime}초";

            case EFacility.Exchange:
                return $"판매율 {_exchangeLevelData.GetFacilityLevelData(level)}%";

            default:
                return string.Empty;
        }
    }

    #endregion ==== 표시 ====
}
