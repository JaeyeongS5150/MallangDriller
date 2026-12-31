using System;
using System.Collections;
using MallangDriller.Drilling;
using UnityEngine;

/// <summary>KYH : 굴착 씬 진입 시 지상의 출격 요청을 받아 출격 시작 · 요청 없이 들어오면 저장된 진행 중 출격 이어하기</summary>
public class UndergroundSortieStarter : MonoBehaviour
{
    [Header("굴착 컨트롤러 · 저장 연결")]
    [SerializeField] private DrillRunController _drillRunController;
    [SerializeField] private UndergroundSaveBridge _saveBridge;

    [Header("테스트 자동 시작 (1구역부터)")]
    [SerializeField] private bool _isStartWithoutRequest = true;

    [Header("이어하기 실패 시 이동할 씬")]
    [SerializeField] private string _groundSceneName = "GroundScene";
    [SerializeField] private float _fadeDuration = 0.5f;

    private bool _isHoldingFade;

    private void Awake()
    {
        if (FadeUI.IsTransitioning)
        {
            FadeUI.Instance.HoldFadeIn();
            _isHoldingFade = true;
        }
    }

    private void OnDestroy()
    {
        ReleaseFade();
    }

    /// <summary>KYH : 검은 화면에서 저장 데이터 (시설 레벨 · 진행 기록)를 적용 → 페이드가 끝난 뒤 요청한 구역으로 한 번만 출격 / 요청이 없고 진행 중 출격이 저장돼 있으면 이어하기</summary>
    private IEnumerator Start()
    {
        // 다른 컴포넌트의 Start가 끝난 뒤 적용
        yield return null;

        bool hasRequest = SortieRequest.TryConsume(out int zone);
        bool isResume = !hasRequest && SaveManager.Instance.Current.HasActiveRun;

        if (!hasRequest && !isResume && !_isStartWithoutRequest)
        {
            ReleaseFade();
            yield break;
        }

        if (!hasRequest)
        {
            zone = SortieRequest.DefaultZone;
        }

        // 적용 중 오류가 나도 검은 화면에 멈추지 않도록 페이드는 항상 풂
        try
        {
            _saveBridge.ApplySavedState();
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
        }
        finally
        {
            ReleaseFade();
        }

        yield return new WaitWhile(() => FadeUI.IsTransitioning);

        if (isResume)
        {
            ResumeActiveRun();
            yield break;
        }

        if (!_drillRunController.TrySelectStartZone(zone))
        {
            Debug.LogWarning($"{zone}구역 선택 실패 - 해금되지 않은 구역 (1구역으로 출격)");
        }

        if (!_drillRunController.TryStartRun())
        {
            Debug.LogError($"출격 시작 실패 - 현재 상태 : {_drillRunController.Run.State} (DrillRunController의 Base Storage 연결 · 시설 데이터 확인) → 타이틀로 이동");
            SceneFallback.ReturnToTitle("출격을 시작하지 못해 타이틀로 돌아왔어요");
        }
    }

    /// <summary>KYH : 저장된 출격 이어하기 (실패하면 기지로 이동해 안내 토스트)</summary>
    private void ResumeActiveRun()
    {
        if (_saveBridge.TryRestoreActiveRun())
        {
            return;
        }

        SceneFallback.SetPendingMessage("출격 기록을 불러오지 못해 기지에서 시작합니다");
        SceneFallback.TryLoadScene(_groundSceneName, _fadeDuration, "기지로 이동하지 못해 타이틀로 돌아왔어요");
    }

    private void ReleaseFade()
    {
        if (!_isHoldingFade)
        {
            return;
        }

        _isHoldingFade = false;

        if (FadeUI.HasInstance)
        {
            FadeUI.Instance.ReleaseFadeIn();
        }
    }
}
