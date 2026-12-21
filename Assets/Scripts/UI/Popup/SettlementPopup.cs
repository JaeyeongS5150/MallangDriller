using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>KYH : 출격 결과 · 정산 팝업 (종료 사유, 가동 시간, 도달 · 최고 깊이, 광물 수량)</summary>
public class SettlementPopup : PopupBase
{
    [SerializeField] private TMP_Text _titleText;
    [SerializeField] private TMP_Text _resultText;
    [SerializeField] private TMP_Text _totalText;
    [SerializeField] private Button _confirmButton;

    private Action _onConfirmed;

    /// <summary>KYH : 정산 중에는 ESC로 닫히지 않음 (확인 버튼으로만 진행)</summary>
    public override bool CanCloseWithEscape => false;

    private void Awake()
    {
        _confirmButton.onClick.AddListener(HandleConfirmClicked);
    }

    /// <summary>KYH : 출격 결과와 확인 시 실행할 동작 설정 (Open 후 호출)</summary>
    public void Setup(RunResult result, IReadOnlyDictionary<OreType, int> oreCounts, Action onConfirmed)
    {
        if (_titleText != null)
        {
            _titleText.text = GetEndReasonText(result.EndReason);
        }

        _resultText.text = BuildResultText(result, oreCounts);

        // TODO KYH : 실입고 · 초과량(06), 골드 계산 담당 확정 후 실제 합계 표시
        _totalText.text = "획득 골드 : (연결 필요)";

        _onConfirmed = onConfirmed;
        _confirmButton.interactable = true;
    }

    protected override void OnClose()
    {
        _onConfirmed = null;
    }

    /// <summary>KYH : 종료 사유 표시 문구</summary>
    private static string GetEndReasonText(RunEndReason reason)
    {
        switch (reason)
        {
            case RunEndReason.ManualReturn:
                return "수동 귀환";
            case RunEndReason.FuelEmpty:
                return "연료 소진";
            case RunEndReason.GoalReached:
                return "목표 깊이 도달";
            default:
                return reason.ToString();
        }
    }

    /// <summary>KYH : 출격 정보와 광물별 수량 문구 생성</summary>
    private static string BuildResultText(RunResult result, IReadOnlyDictionary<OreType, int> oreCounts)
    {
        StringBuilder builder = new StringBuilder();

        builder.AppendLine($"가동 시간 : {FormatPlayTime(result.PlayTimeSeconds)}");
        builder.AppendLine($"도달 깊이 : {FormatMeter(result.ReachedDepth)} m");
        builder.AppendLine($"최고 기록 : {FormatMeter(result.HighestDepth)} m{(result.IsNewRecord ? " (갱신!)" : string.Empty)}");
        builder.AppendLine();

        if (oreCounts == null || oreCounts.Count == 0)
        {
            builder.Append("획득한 광물이 없어요.");
            return builder.ToString();
        }

        foreach (KeyValuePair<OreType, int> pair in oreCounts)
        {
            // TODO KYH : OreTable의 한글 광물명으로 교체
            builder.AppendLine($"{pair.Key} x {pair.Value.ToString("N0", CultureInfo.InvariantCulture)}");
        }

        return builder.ToString();
    }

    private static string FormatMeter(double depth)
    {
        return ((long)Math.Max(0d, depth)).ToString("N0", CultureInfo.InvariantCulture);
    }

    /// <summary>KYH : 가동 시간을 분:초 (1시간 이상이면 시:분:초) 형식으로</summary>
    private static string FormatPlayTime(double seconds)
    {
        TimeSpan time = TimeSpan.FromSeconds(Math.Max(0d, seconds));

        return time.TotalHours >= 1d
            ? $"{(int)time.TotalHours}:{time.Minutes:00}:{time.Seconds:00}"
            : $"{time.Minutes:00}:{time.Seconds:00}";
    }

    /// <summary>KYH : 확인 - 버튼을 잠그고 팝업을 닫은 뒤 설정된 동작을 한 번만 실행</summary>
    private void HandleConfirmClicked()
    {
        Action onConfirmed = _onConfirmed;

        _confirmButton.interactable = false;
        Close();
        onConfirmed?.Invoke();
    }
}
