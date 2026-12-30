using UnityEngine;

/// <summary>KYH : 최고 기록 갱신 알림</summary>
public class RecordAlertView : ToastView
{
    [Header("문구")]
    [SerializeField] private string _messageFormat = "최고 기록 갱신! {0} m";

    /// <summary>KYH : 갱신된 기록으로 알림 표시</summary>
    public void Show(double depth)
    {
        Show(string.Format(_messageFormat, DisplayFormat.Meter(depth)));
    }
}
