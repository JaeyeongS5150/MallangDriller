using UnityEngine;

/// <summary>SJY : BGM 및 효과음 재생 관리</summary>
public class AudioManager : PersistentSingleton<AudioManager>
{
    [Header("Audio Sources")]
    [SerializeField] private AudioSource _bgmSource;
    [SerializeField] private AudioSource _sfxSource;
    [SerializeField] private AudioSource _loopSfxSource;

    [Header("공통 팝업 효과음")]
    [SerializeField] private AudioClip _popupOpenClip;
    [SerializeField] private AudioClip _popupCloseClip;
    [SerializeField, Range(0f, 1f)] private float _popupVolume = 0.35f;

    [Header("지상 효과음")]
    [SerializeField] private AudioClip _areaMoveClip;
    [SerializeField] private AudioClip _upgradeClip;
    [SerializeField] private AudioClip _sellClip;
    [SerializeField] private AudioClip _errorClip;

    [Header("퀘스트 및 유물 효과음")]
    [SerializeField] private AudioClip _questCompleteClip;
    [SerializeField] private AudioClip _relicUnlockClip;
    [SerializeField] private AudioClip _bonusAdjustClip;

    [Header("굴착기 효과음")]
    [SerializeField] private AudioClip _drillStartClip;
    [SerializeField] private AudioClip _drillLoopClip;
    [SerializeField] private AudioClip _drillStopClip;
    [SerializeField] private AudioClip _returnClip;

    [Header("드론 및 광물 효과음")]
    [SerializeField] private AudioClip _droneLaunchClip;
    [SerializeField] private AudioClip _droneMiningClip;
    [SerializeField] private AudioClip _oreGainClip;
    [SerializeField] private AudioClip _storageFullClip;

    [Header("연료 효과음")]
    [SerializeField] private AudioClip _fuelLowClip;
    [SerializeField] private AudioClip _fuelEmptyClip;

    [Header("엔딩 효과음")]
    [SerializeField] private AudioClip _endingRumbleClip;
    [SerializeField] private AudioClip _endingCrackClip;
    [SerializeField] private AudioClip _endingBreakClip;
    [SerializeField] private AudioClip _endingRevealClip;
    [SerializeField] private AudioClip _endingWaterClip;

    private float _lastDroneLaunchTime = float.NegativeInfinity;
    private float _lastDroneMiningTime = float.NegativeInfinity;
    private float _lastOreGainTime = float.NegativeInfinity;
    private float _lastStorageFullTime = float.NegativeInfinity;

    protected override void OnInitialize()
    {
        SettingsPopup.ApplySavedSettings();
    }

    #region ==== BGM ====

    /// <summary>SJY : 배경 음악 재생</summary>
    public void PlayBGM(AudioClip clip, float volume = 1f, bool loop = true)
    {
        if (clip == null)
        {
            return;
        }

        _bgmSource.volume = Mathf.Clamp01(volume);
        _bgmSource.loop = loop;

        if (_bgmSource.clip == clip && _bgmSource.isPlaying)
        {
            return;
        }

        _bgmSource.clip = clip;
        _bgmSource.Play();
    }

    /// <summary>SJY : 배경 음악 정지</summary>
    public void StopBGM()
    {
        _bgmSource.Stop();
    }

    #endregion

    #region ==== SFX ====

    /// <summary>SJY : 일반 효과음 재생</summary>
    public void PlaySFX(AudioClip clip, float volume = 1f)
    {
        if (clip == null)
        {
            return;
        }

        _sfxSource.PlayOneShot(clip, Mathf.Clamp01(volume));
    }

    #endregion

    #region ==== Loop SFX ====

    /// <summary>SJY : 반복 효과음 재생</summary>
    public void PlayLoopSFX(AudioClip clip, float volume = 1f)
    {
        if (clip == null)
        {
            return;
        }

        _loopSfxSource.volume = Mathf.Clamp01(volume);

        if (_loopSfxSource.clip == clip && _loopSfxSource.isPlaying)
        {
            return;
        }

        _loopSfxSource.clip = clip;
        _loopSfxSource.loop = true;
        _loopSfxSource.Play();
    }

    /// <summary>SJY : 반복 효과음 정지</summary>
    public void StopLoopSFX()
    {
        _loopSfxSource.Stop();
    }

    /// <summary>SJY : 반복 효과음 일시정지</summary>
    public void PauseLoopSFX()
    {
        _loopSfxSource.Pause();
    }

    /// <summary>SJY : 반복 효과음 재개</summary>
    public void ResumeLoopSFX()
    {
        _loopSfxSource.UnPause();
    }

    /// <summary>SJY : 팝업 열기 효과음 재생</summary>
    public void PlayPopupOpen()
    {
        PlaySFX(_popupOpenClip, _popupVolume);
    }

    /// <summary>SJY : 팝업 닫기 효과음 재생</summary>
    public void PlayPopupClose()
    {
        PlaySFX(_popupCloseClip, _popupVolume);
    }

    /// <summary>SJY : 구역 이동 효과음 재생</summary>
    public void PlayAreaMove()
    {
        PlaySFX(_areaMoveClip, 0.35f);
    }

    /// <summary>SJY : 시설 강화 효과음 재생</summary>
    public void PlayUpgrade()
    {
        PlaySFX(_upgradeClip, 0.6f);
    }

    /// <summary>SJY : 광물 판매 효과음 재생</summary>
    public void PlaySell()
    {
        PlaySFX(_sellClip, 0.5f);
    }

    /// <summary>SJY : 행동 실패 효과음 재생</summary>
    public void PlayError()
    {
        PlaySFX(_errorClip, 0.4f);
    }

    /// <summary>SJY : 퀘스트 완료 효과음 재생</summary>
    public void PlayQuestComplete()
    {
        PlaySFX(_questCompleteClip, 0.6f);
    }

    /// <summary>SJY : 유물 해금 효과음 재생</summary>
    public void PlayRelicUnlock()
    {
        PlaySFX(_relicUnlockClip, 0.7f);
    }

    /// <summary>SJY : 정산 보너스 조절 효과음 재생</summary>
    public void PlayBonusAdjust()
    {
        PlaySFX(_bonusAdjustClip, 0.35f);
    }

    #endregion

    #region ==== 굴착기 효과음 ====

    // <summary>SJY : 굴착기 가동 효과음</summary>
    public void PlayDrillStart()
    {
        PlaySFX(_drillStartClip, 0.6f);
        PlayLoopSFX(_drillLoopClip, 0.2f);
    }

    // <summary>SJY : 굴착기 종료 효과음</summary>
    public void PlayDrillStop()
    {
        StopLoopSFX();
        PlaySFX(_drillStopClip, 0.5f);
    }

    // <summary>SJY : 지상 귀환 효과음</summary>
    public void PlayReturn()
    {
        PlaySFX(_returnClip, 0.5f);
    }

    /// <summary>SJY : 굴착기 반복 효과음 재생</summary>
    public void PlayDrillLoop()
    {
        PlayLoopSFX(_drillLoopClip, 0.2f);
    }

    #endregion

    #region ==== 드론 및 광물 효과음 ====

    /// <summary>SJY : 드론 출격 효과음</summary>
    public void PlayDroneLaunch()
    {
        PlayLimitedSFX(_droneLaunchClip, 0.25f, 0.15f, ref _lastDroneLaunchTime);
    }

    /// <summary>SJY : 드론 채굴 효과음</summary>
    public void PlayDroneMining()
    {
        PlayLimitedSFX(_droneMiningClip, 0.25f, 0.15f, ref _lastDroneMiningTime);
    }

    /// <summary>SJY : 광물 획득 효과음</summary>
    public void PlayOreGain()
    {
        PlayLimitedSFX(_oreGainClip, 0.4f, 0.1f, ref _lastOreGainTime);
    }

    /// <summary>SJY : 창고 용량 초과 효과음</summary>
    public void PlayStorageFull()
    {
        PlayLimitedSFX(_storageFullClip, 0.35f, 2f, ref _lastStorageFullTime);
    }

    /// <summary>SJY : 일정 시간 내 동일 효과음 중복 재생 방지</summary>
    private void PlayLimitedSFX(AudioClip clip, float volume, float interval, ref float lastTime)
    {
        if (clip == null || Time.unscaledTime - lastTime < interval)
        {
            return;
        }

        lastTime = Time.unscaledTime;
        PlaySFX(clip, volume);
    }

    #endregion

    #region ==== 연료 효과음 ====
    /// <summary>SJY : 연료 부족 경고음 재생</summary>
    public void PlayFuelLow()
    {
        PlaySFX(_fuelLowClip, 0.5f);
    }

    /// <summary>SJY : 연료 소진 효과음 재생</summary>
    public void PlayFuelEmpty()
    {
        PlaySFX(_fuelEmptyClip, 0.6f);
    }

    #endregion

    #region ==== 엔딩 효과음 ====

    /// <summary>SJY : 엔딩 지하 진동 효과음</summary>
    public void PlayEndingRumble()
    {
        PlaySFX(_endingRumbleClip, 0.5f);
    }

    /// <summary>SJY : 엔딩 벽 균열 효과음</summary>
    public void PlayEndingCrack()
    {
        PlaySFX(_endingCrackClip, 0.7f);
    }

    /// <summary>SJY : 엔딩 벽 파괴 효과음</summary>
    public void PlayEndingBreak()
    {
        PlaySFX(_endingBreakClip, 0.8f);
    }

    /// <summary>SJY : 엔딩 온천 발견 효과음</summary>
    public void PlayEndingReveal()
    {
        PlaySFX(_endingRevealClip, 0.7f);
    }

    /// <summary>SJY : 엔딩 온천 물소리 반복 재생</summary>
    public void PlayEndingWater()
    {
        PlayLoopSFX(_endingWaterClip, 0.25f);
    }

    #endregion
}