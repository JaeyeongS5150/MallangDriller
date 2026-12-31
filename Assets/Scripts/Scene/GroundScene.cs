using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>KYH : 지상 씬 흐름 관리 (출격 버튼 → 출발 구역 선택 (스타트 대시 해금 시) → 굴착 씬 전환)</summary>
public class GroundScene : MonoBehaviour
{
    [Header("출격 버튼 · 팝업 · 저장")]
    [SerializeField] private Button _sortieButton;
    [SerializeField] private BasePopupGroup _popupGroup;
    [SerializeField] private GroundSaveBridge _saveBridge;

    [Header("출발 구역 선택 팝업 · 안내 토스트")]
    [SerializeField] private SortieZonePopup _zonePopup;
    [SerializeField] private ToastView _toast;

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

    /// <summary>KYH : 다른 씬에서 안내할 내용을 남겼으면 페이드가 끝난 뒤 토스트로 표시</summary>
    private IEnumerator Start()
    {
        if (!SceneFallback.TryConsumeMessage(out string message))
        {
            yield break;
        }

        yield return new WaitWhile(() => FadeUI.IsTransitioning);

        _toast.Show(message);
    }

    /// <summary>KYH : 스타트 대시 유물이 해금되고 열린 구역이 2개 이상이면 출발 구역 선택 / 아니면 1구역으로 바로 출격</summary>
    private void HandleSortieClicked()
    {
        int unlockedZones = GetUnlockedStartZoneCount();

        if (RelicUnlocks.IsUnlocked(ERelic.StartDash) && unlockedZones > 1)
        {
            _zonePopup.Open(unlockedZones, StartSortie);
            return;
        }

        StartSortie(SortieRequest.DefaultZone);
    }

    /// <summary>KYH : 열린 출발 구역 수 (마지막 출격 기록 · 게임 세션의 스타트 대시 보상 중 큰 값)</summary>
    private int GetUnlockedStartZoneCount()
    {
        GameSaveData save = SaveManager.Instance.Current;
        int recordedZones = save.hasProgress ? save.progress.LastZone : SortieRequest.DefaultZone;

        return Mathf.Max(recordedZones, QuestRewardLink.GetUnlockedStartZoneCount(save.session));
    }

    /// <summary>KYH : 출격 요청을 한 번만 등록하고 지상 상태를 저장한 뒤 굴착 씬으로 전환 (중복 입력 잠금)</summary>
    private void StartSortie(int zone)
    {
        if (!SortieRequest.TryRequest(zone))
        {
            return;
        }

        _saveBridge.CaptureAndSave();

        if (!SceneFallback.TryLoadScene(_undergroundSceneName, _fadeDuration, "출격 화면으로 이동하지 못해 타이틀로 돌아왔어요"))
        {
            SortieRequest.Cancel();
            return;
        }

        _popupGroup.CloseAll();
        _sortieButton.interactable = false;
    }
}
