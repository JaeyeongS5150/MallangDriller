using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

/// <summary>KYH : 설정 팝업 (볼륨 · 전체화면 · 해상도)</summary>
public class SettingsPopup : PopupBase
{
    private const string MasterVolumeKey = "Settings_MasterVolume";
    private const string CustomResolutionLabel = "사용자 정의";

    [Header("볼륨 · 전체화면 · 해상도 · 닫기")]
    [SerializeField] private Slider _masterVolumeSlider;
    [SerializeField] private Toggle _fullScreenToggle;
    [SerializeField] private TMP_Dropdown _resolutionDropdown;
    [SerializeField] private Button _closeButton;

    private readonly List<Resolution> _resolutions = new List<Resolution>();
    private bool _hasCustomOption;

    /// <summary>KYH : 닫기 버튼 연결 · 볼륨 · 전체화면 · 해상도 초기화</summary>
    private void Awake()
    {
        if (_closeButton != null)
        {
            _closeButton.onClick.AddListener(Close);
        }

        InitializeVolume();
        InitializeFullScreen();
        InitializeResolutionDropdown();
    }

    /// <summary>KYH : 저장된 설정값 적용 (볼륨)</summary>
    public static void ApplySavedSettings()
    {
        AudioListener.volume = PlayerPrefs.GetFloat(MasterVolumeKey, 1f);
    }

    /// <summary>KYH : 열릴 때 현재 화면 상태로 UI 갱신 (전체화면 여부 · 현재 해상도)</summary>
    protected override void OnShow()
    {
        if (_fullScreenToggle != null)
        {
            _fullScreenToggle.SetIsOnWithoutNotify(Screen.fullScreenMode != FullScreenMode.Windowed);
        }

        RefreshResolutionDropdown();
    }

    /// <summary>KYH : 닫힐 때 설정값 저장</summary>
    protected override void OnClose()
    {
        PlayerPrefs.Save();
    }

    #region ==== 초기화 ====

    /// <summary>KYH : 볼륨 슬라이더 초기화</summary>
    private void InitializeVolume()
    {
        if (_masterVolumeSlider == null)
        {
            return;
        }

        _masterVolumeSlider.minValue = 0f;
        _masterVolumeSlider.maxValue = 1f;
        _masterVolumeSlider.SetValueWithoutNotify(PlayerPrefs.GetFloat(MasterVolumeKey, 1f));
        _masterVolumeSlider.onValueChanged.AddListener(HandleMasterVolumeChanged);
    }

    /// <summary>KYH : 전체화면 토글 변경 처리 연결 (표시값은 OnShow에서 갱신)</summary>
    private void InitializeFullScreen()
    {
        if (_fullScreenToggle == null)
        {
            return;
        }

        _fullScreenToggle.onValueChanged.AddListener(HandleFullScreenChanged);
    }

    /// <summary>KYH : 지원 해상도 목록 구성 · 드롭다운 변경 처리 연결 (표시값은 OnShow에서 갱신)</summary>
    private void InitializeResolutionDropdown()
    {
        if (_resolutionDropdown == null)
        {
            return;
        }

        BuildResolutionList();
        _resolutionDropdown.onValueChanged.AddListener(HandleResolutionChanged);
    }

    /// <summary>KYH : 지원 해상도를 높은 해상도부터 정렬 (같은 크기는 하나만)</summary>
    private void BuildResolutionList()
    {
        List<Resolution> supported = new List<Resolution>(Screen.resolutions);
        supported.Sort(CompareResolutionDescending);

        _resolutions.Clear();

        foreach (Resolution resolution in supported)
        {
            if (_resolutions.Count > 0 && IsSameSize(_resolutions[_resolutions.Count - 1], resolution))
            {
                continue;
            }

            _resolutions.Add(resolution);
        }
    }

    /// <summary>KYH : 현재 해상도로 드롭다운 갱신 (목록에 없으면 '사용자 정의' 항목을 맨 아래에 추가)</summary>
    private void RefreshResolutionDropdown()
    {
        if (_resolutionDropdown == null)
        {
            return;
        }

        List<string> options = new List<string>(_resolutions.Count + 1);
        int currentIndex = -1;

        for (int i = 0; i < _resolutions.Count; i++)
        {
            Resolution resolution = _resolutions[i];
            options.Add($"{resolution.width} x {resolution.height}");

            if (resolution.width == Screen.width && resolution.height == Screen.height)
            {
                currentIndex = i;
            }
        }

        _hasCustomOption = currentIndex < 0;

        if (_hasCustomOption)
        {
            options.Add($"{CustomResolutionLabel} ({Screen.width} x {Screen.height})");
            currentIndex = options.Count - 1;
        }

        _resolutionDropdown.ClearOptions();
        _resolutionDropdown.AddOptions(options);
        _resolutionDropdown.SetValueWithoutNotify(currentIndex);
    }

    /// <summary>KYH : 해상도 내림차순 비교 (너비 → 높이)</summary>
    private static int CompareResolutionDescending(Resolution a, Resolution b)
    {
        if (a.width != b.width)
        {
            return b.width.CompareTo(a.width);
        }

        return b.height.CompareTo(a.height);
    }

    private static bool IsSameSize(Resolution a, Resolution b)
    {
        return a.width == b.width && a.height == b.height;
    }

    #endregion ==== 초기화 ====

    #region ==== 설정 변경 ====

    /// <summary>KYH : 전체 볼륨 변경 · 저장</summary>
    private void HandleMasterVolumeChanged(float volume)
    {
        AudioListener.volume = volume;
        PlayerPrefs.SetFloat(MasterVolumeKey, volume);
    }

    /// <summary>KYH : 전체화면 / 창모드 전환</summary>
    private void HandleFullScreenChanged(bool isFullScreen)
    {
        Screen.fullScreenMode = isFullScreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
    }

    /// <summary>KYH : 선택한 해상도 적용 ('사용자 정의' 선택 시 변경 없음)</summary>
    private void HandleResolutionChanged(int index)
    {
        if (index < 0 || index >= _resolutions.Count)
        {
            return;
        }

        Resolution resolution = _resolutions[index];
        Screen.SetResolution(resolution.width, resolution.height, Screen.fullScreenMode);

        RemoveCustomOption();
    }

    /// <summary>KYH : 목록의 해상도를 고르면 '사용자 정의' 항목 제거 (맨 아래 항목이라 선택 위치는 그대로)</summary>
    private void RemoveCustomOption()
    {
        if (!_hasCustomOption)
        {
            return;
        }

        _resolutionDropdown.options.RemoveAt(_resolutionDropdown.options.Count - 1);
        _resolutionDropdown.RefreshShownValue();
        _hasCustomOption = false;
    }

    /// <summary>SJY : 설정값 저장 후 메인 메뉴로 이동</summary>
    public void ReturnToMainMenu()
    {
        PlayerPrefs.Save();
        Close();
        SceneManager.LoadScene("TitleScene");
    }

    #endregion ==== 설정 변경 ====
}
