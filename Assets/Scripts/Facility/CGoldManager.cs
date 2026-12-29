using System;
using UnityEngine;

/// <summary>
/// BSU : CGameSessionData 기반 골드 관리 매니저
/// </summary>
public class CGoldManager : MonoBehaviour
{
    private CGameSessionData _session;
    private int _fallbackGold = 0;

    public event Action<int> OnGoldChanged;

    public void BindSession(CGameSessionData session)
    {
        if (_session != null)
        {
            _session.OnGoldChanged -= HandleSessionGoldChanged;
        }

        _session = session;

        if (_session != null)
        {
            _session.OnGoldChanged += HandleSessionGoldChanged;
            OnGoldChanged?.Invoke(_session.Gold);
        }
    }

    private void OnDestroy()
    {
        if (_session != null)
        {
            _session.OnGoldChanged -= HandleSessionGoldChanged;
        }
    }

    private void HandleSessionGoldChanged(int newGold)
    {
        OnGoldChanged?.Invoke(newGold);
    }

    /// <summary>
    /// BSU : 새 게임/명시적 리셋 전용 (씬 전환 시 호출 금지)
    /// </summary>
    public void ResetGold()
    {
        if (_session != null)
        {
            _session.SetGold(0);
            return;
        }

        _fallbackGold = 0;
        OnGoldChanged?.Invoke(_fallbackGold);
    }

    public void EarnGold(int gold)
    {
        if (gold <= 0) return;

        if (_session != null)
        {
            _session.AddGold(gold);
            Debug.Log($"골드 벌음 : {gold} (현재: {_session.Gold})");
            return;
        }

        _fallbackGold += gold;
        OnGoldChanged?.Invoke(_fallbackGold);
        Debug.Log($"골드 벌음 : {gold}");
    }

    public bool UseGold(int gold)
    {
        if (gold < 0) return false;

        if (_session != null)
        {
            bool paid = _session.TrySpendGold(gold);
            if (paid)
            {
                Debug.Log($"골드 사용 : {gold} (남은 골드: {_session.Gold})");
            }
            else
            {
                Debug.Log($"골드 부족, 현재 골드 : {_session.Gold}");
            }
            return paid;
        }

        if (gold <= _fallbackGold)
        {
            _fallbackGold -= gold;
            OnGoldChanged?.Invoke(_fallbackGold);
            Debug.Log($"골드 사용 : {gold}");
            return true;
        }

        Debug.Log($"골드 부족, 현재 골드 : {_fallbackGold}");
        return false;
    }

    public int GetGold()
    {
        return _session != null ? _session.Gold : _fallbackGold;
    }
}