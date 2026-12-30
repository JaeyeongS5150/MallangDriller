using System;
using System.Collections;
using MallangDriller.Drilling;
using UnityEngine;

/// <summary>KYH : 굴착 씬 진입 시 지상의 출격 요청을 받아 출격 시작</summary>
public class UndergroundSortieStarter : MonoBehaviour
{
    [Header("굴착 컨트롤러 · 저장 연결")]
    [SerializeField] private DrillRunController _drillRunController;
    [SerializeField] private UndergroundSaveBridge _saveBridge;

    [Header("테스트 자동 시작 (1구역부터)")]
    [SerializeField] private bool _isStartWithoutRequest = true;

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

    /// <summary>KYH : 검은 화면에서 저장 데이터 (시설 레벨 · 진행 기록)를 적용 → 페이드가 끝난 뒤 요청한 구역으로 한 번만 출격</summary>
    private IEnumerator Start()
    {
        // 다른 컴포넌트의 Start가 끝난 뒤 적용
        yield return null;

        bool hasRequest = SortieRequest.TryConsume(out int zone);

        if (!hasRequest && !_isStartWithoutRequest)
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
