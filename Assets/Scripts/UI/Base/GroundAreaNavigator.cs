using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>KYH : 지상 맵 구역 (기지 · 유물)</summary>
public enum EGroundArea
{
    Base,
    Relic
}

/// <summary>KYH : 지상 맵 구역 이동</summary>
public class GroundAreaNavigator : MonoBehaviour
{
    [Header("카메라")]
    [SerializeField] private Transform _cameraTransform;
    [SerializeField] private float _baseAreaX = 0f;
    [SerializeField] private float _relicAreaX = -20f;
    [SerializeField, Min(0f)] private float _moveDuration = 0.5f;

    [Header("화면 이동 버튼")]
    [SerializeField] private Button _toRelicAreaButton;
    [SerializeField] private Button _toBaseAreaButton;

    [Header("구역별 UI")]
    [SerializeField] private List<GameObject> _baseAreaObjects = new List<GameObject>();
    [SerializeField] private List<GameObject> _relicAreaObjects = new List<GameObject>();

    [Header("이동 전에 닫을 팝업")]
    [SerializeField] private BasePopupGroup _popupGroup;

    private Coroutine _moveRoutine;

    public EGroundArea CurrentArea { get; private set; } = EGroundArea.Base;

    /// <summary>KYH : 구역 이동이 끝났을 때</summary>
    public event Action<EGroundArea> OnAreaChanged;

    private void Start()
    {
        SetCameraX(_baseAreaX);
        ApplyArea(EGroundArea.Base);
    }

    private void OnEnable()
    {
        _toRelicAreaButton.onClick.AddListener(HandleToRelicAreaClicked);
        _toBaseAreaButton.onClick.AddListener(HandleToBaseAreaClicked);
    }

    private void OnDisable()
    {
        _toRelicAreaButton.onClick.RemoveListener(HandleToRelicAreaClicked);
        _toBaseAreaButton.onClick.RemoveListener(HandleToBaseAreaClicked);
    }

    #region ==== 이동 ====

    private void HandleToRelicAreaClicked()
    {
        MoveTo(EGroundArea.Relic);
    }

    private void HandleToBaseAreaClicked()
    {
        MoveTo(EGroundArea.Base);
    }

    /// <summary>KYH : 다른 구역으로 카메라 이동 (이동 중에는 무시)</summary>
    public void MoveTo(EGroundArea area)
    {
        if (_moveRoutine != null || area == CurrentArea)
        {
            return;
        }

        AudioManager.Instance.PlayAreaMove();

        _popupGroup.CloseAll();
        SetAreaObjectsActive(false, false);
        _moveRoutine = StartCoroutine(MoveRoutine(area));
    }

    /// <summary>KYH : 카메라를 부드럽게 옮긴 뒤 구역 표시 적용</summary>
    private IEnumerator MoveRoutine(EGroundArea area)
    {
        float startX = _cameraTransform.position.x;
        float targetX = area == EGroundArea.Base ? _baseAreaX : _relicAreaX;
        float elapsed = 0f;

        while (elapsed < _moveDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, elapsed / _moveDuration);
            SetCameraX(Mathf.Lerp(startX, targetX, t));
            yield return null;
        }

        SetCameraX(targetX);
        _moveRoutine = null;

        ApplyArea(area);
        OnAreaChanged?.Invoke(area);
    }

    private void SetCameraX(float x)
    {
        Vector3 position = _cameraTransform.position;
        position.x = x;
        _cameraTransform.position = position;
    }

    #endregion ==== 이동 ====

    #region ==== 표시 ====

    /// <summary>KYH : 현재 구역 기록 · 구역별 UI 표시</summary>
    private void ApplyArea(EGroundArea area)
    {
        CurrentArea = area;
        SetAreaObjectsActive(area == EGroundArea.Base, area == EGroundArea.Relic);
    }

    /// <summary>KYH : 구역별 UI와 화면 이동 버튼 켜기 · 끄기</summary>
    private void SetAreaObjectsActive(bool isBaseActive, bool isRelicActive)
    {
        _toRelicAreaButton.gameObject.SetActive(isBaseActive);
        _toBaseAreaButton.gameObject.SetActive(isRelicActive);

        foreach (GameObject target in _baseAreaObjects)
        {
            target.SetActive(isBaseActive);
        }

        foreach (GameObject target in _relicAreaObjects)
        {
            target.SetActive(isRelicActive);
        }
    }

    #endregion ==== 표시 ====
}
