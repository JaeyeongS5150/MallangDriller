using UnityEngine;
using UnityEngine.UI;

/// <summary>KYH : 지상 씬 흐름 관리 (출격 버튼 → 굴착 씬 전환)</summary>
public class GroundScene : MonoBehaviour
{
    [Header("출격 버튼 · 팝업 · 저장")]
    [SerializeField] private Button _sortieButton;
    [SerializeField] private BasePopupGroup _popupGroup;
    [SerializeField] private GroundSaveBridge _saveBridge;

    [Header("출발 구역")]
    [SerializeField, Min(1)] private int _startZone = SortieRequest.DefaultZone;

    [Header("전환할 씬")]
    [SerializeField] private string _undergroundSceneName = "UndergroundScene";
    [SerializeField] private float _fadeDuration = 0.5f;

    private void OnEnable()
    {
        _sortieButton.onClick.AddListener(HandleSortieClicked);
    }

    private void OnDisable()
    {
        _sortieButton.onClick.RemoveListener(HandleSortieClicked);
    }

    /// <summary>KYH : 출격 요청을 한 번만 등록하고 지상 상태를 저장한 뒤 굴착 씬으로 전환 (중복 입력 잠금)</summary>
    private void HandleSortieClicked()
    {
        if (!SortieRequest.TryRequest(_startZone))
        {
            return;
        }

        _saveBridge.CaptureAndSave();

        if (!FadeUI.Instance.LoadScene(_undergroundSceneName, _fadeDuration))
        {
            SortieRequest.Cancel();
            return;
        }

        _popupGroup.CloseAll();
        _sortieButton.interactable = false;
    }
}
