using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>KYH : 굴착 HUD 스킬 버튼 한 칸 (잠김 · 사용 가능 · 효과 중 · 재사용 대기 표시)</summary>
public class SkillButtonView : MonoBehaviour
{
    private const string LockedText = "잠김";

    [SerializeField] private Button _button;
    [SerializeField] private Image _cooldownOverlay;
    [SerializeField] private GameObject _lockOverlay;
    [SerializeField] private TMP_Text _timeText;
    [SerializeField] private Color _activeTextColor = new Color(1f, 0.85f, 0.35f);
    [SerializeField] private Color _cooldownTextColor = Color.white;

    private int _shownSeconds = -1;

    public event Action OnClicked;

    private void Awake()
    {
        _button.onClick.AddListener(HandleClicked);
    }

    private void OnDestroy()
    {
        _button.onClick.RemoveListener(HandleClicked);
    }

    /// <summary>KYH : 스킬 상태 표시 (효과 중이면 남은 지속 시간, 대기 중이면 남은 재사용 시간과 어두운 원형 게이지)</summary>
    public void SetState(bool isUnlocked, bool canUse, float activeRemaining, float cooldownRemaining, float cooldownSeconds)
    {
        _button.interactable = isUnlocked && canUse;

        // 상태가 바뀔 때만 켜고 끔
        if (_lockOverlay.activeSelf == isUnlocked)
        {
            _lockOverlay.SetActive(!isUnlocked);
        }

        if (!isUnlocked)
        {
            _cooldownOverlay.fillAmount = 0f;
            SetTimeText(LockedText, -2, _cooldownTextColor);
            return;
        }

        bool isActive = activeRemaining > 0f;
        bool isCoolingDown = !isActive && cooldownRemaining > 0f;

        _cooldownOverlay.fillAmount = isCoolingDown && cooldownSeconds > 0f ? Mathf.Clamp01(cooldownRemaining / cooldownSeconds) : 0f;

        if (isActive)
        {
            int seconds = Mathf.CeilToInt(activeRemaining);
            SetTimeText(seconds.ToString(), seconds, _activeTextColor);
        }
        else if (isCoolingDown)
        {
            int seconds = Mathf.CeilToInt(cooldownRemaining);
            SetTimeText(seconds.ToString(), seconds + 10000, _cooldownTextColor);
        }
        else
        {
            SetTimeText(string.Empty, -1, _cooldownTextColor);
        }
    }

    /// <summary>KYH : 표시 값이 바뀔 때만 글자 갱신 (key : 효과 중 초 / 대기 중 초+10000 / 비움 -1 / 잠김 -2)</summary>
    private void SetTimeText(string text, int key, Color color)
    {
        if (_shownSeconds == key)
        {
            return;
        }

        _shownSeconds = key;
        _timeText.text = text;
        _timeText.color = color;
    }

    private void HandleClicked()
    {
        OnClicked?.Invoke();
    }
}
