using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public struct FacilityLevelEntry
{
    public EFacility facility;
    public int level;
}

[Serializable]
public struct OreCountEntry
{
    public EOre ore;
    public int count;
}

/// <summary>
/// BSU : 씬 전환 및 세이브/로드 기준으로 유지할 런타임 게임 세션 데이터
/// </summary>
[Serializable]
public class CGameSessionData
{
    [Header("보유 골드")]
    [SerializeField] private int _gold;

    [Header("시설 레벨")]
    [SerializeField] private List<FacilityLevelEntry> _facilityLevels = new();

    [Header("창고 보유 자원량")]
    [SerializeField] private List<OreCountEntry> _storageOres = new();

    [Header("퀘스트 상태")]
    [SerializeField] private List<int> _activeQuestIds = new();
    [SerializeField] private List<int> _completedQuestIds = new();
    [SerializeField] private List<EQuestLocationTrigger> _reachedLocations = new();

    [Header("최고 도달 깊이 / 구간")]
    [SerializeField] private float _maxReachedDepth;
    [SerializeField] private EQuestLocationTrigger _highestReachedZone = EQuestLocationTrigger.None;

    [Header("임시 해금 플래그")]
    [SerializeField] private List<string> _unlockedSkills = new();
    [SerializeField] private List<string> _unlockedPassives = new();

    private readonly Dictionary<EFacility, int> _facilityLevelMap = new();
    private readonly Dictionary<EOre, int> _oreCountMap = new();
    private readonly HashSet<int> _activeQuestSet = new();
    private readonly HashSet<int> _completedQuestSet = new();
    private readonly HashSet<EQuestLocationTrigger> _reachedLocationSet = new();
    private readonly HashSet<string> _unlockedSkillSet = new();
    private readonly HashSet<string> _unlockedPassiveSet = new();

    public event Action<int> OnGoldChanged;
    public event Action<EFacility, int> OnFacilityLevelChanged;
    public event Action<EOre, int> OnOreCountChanged;
    public event Action OnQuestStateChanged;
    public event Action<float, EQuestLocationTrigger> OnMaxDepthUpdated;

    public int Gold => _gold;
    public float MaxReachedDepth => _maxReachedDepth;
    public EQuestLocationTrigger HighestReachedZone => _highestReachedZone;
    public IReadOnlyCollection<int> ActiveQuestIds => _activeQuestSet;
    public IReadOnlyCollection<int> CompletedQuestIds => _completedQuestSet;
    public IReadOnlyCollection<EQuestLocationTrigger> ReachedLocations => _reachedLocationSet;
    public IReadOnlyCollection<string> UnlockedSkills => _unlockedSkillSet;
    public IReadOnlyCollection<string> UnlockedPassives => _unlockedPassiveSet;

    public CGameSessionData()
    {
        ResetToDefaults();
    }

    public void ResetToDefaults()
    {
        _gold = 0;
        _maxReachedDepth = 0f;
        _highestReachedZone = EQuestLocationTrigger.None;

        _facilityLevelMap.Clear();
        foreach (EFacility facility in Enum.GetValues(typeof(EFacility)))
        {
            if (facility == EFacility.None)
            {
                continue;
            }
            _facilityLevelMap[facility] = 1;
        }

        _oreCountMap.Clear();
        _activeQuestSet.Clear();
        _completedQuestSet.Clear();
        _reachedLocationSet.Clear();
        _unlockedSkillSet.Clear();
        _unlockedPassiveSet.Clear();

        SyncListsFromRuntime();
    }

    #region 골드

    public void SetGold(int gold)
    {
        _gold = Mathf.Max(0, gold);
        OnGoldChanged?.Invoke(_gold);
    }

    public void AddGold(int amount)
    {
        SetGold(_gold + amount);
    }

    public bool TrySpendGold(int amount)
    {
        if (amount < 0 || amount > _gold)
        {
            return false;
        }
        SetGold(_gold - amount);
        return true;
    }

    #endregion

    #region 시설 레벨

    public int GetFacilityLevel(EFacility facility)
    {
        if (facility == EFacility.None)
        {
            return 0;
        }
        return _facilityLevelMap.TryGetValue(facility, out int lv) ? lv : 1;
    }

    public void SetFacilityLevel(EFacility facility, int level)
    {
        if (facility == EFacility.None)
        {
            return;
        }
        int clamped = Mathf.Max(1, level);
        _facilityLevelMap[facility] = clamped;
        SyncFacilityList();
        OnFacilityLevelChanged?.Invoke(facility, clamped);
    }

    #endregion

    #region 창고 자원량

    public int GetOreCount(EOre ore)
    {
        if (ore == EOre.None)
        {
            return 0;
        }
        return _oreCountMap.TryGetValue(ore, out int count) ? count : 0;
    }

    public void SetOreCount(EOre ore, int count)
    {
        if (ore == EOre.None)
        {
            return;
        }
        int clamped = Mathf.Max(0, count);
        _oreCountMap[ore] = clamped;
        SyncOreList();
        OnOreCountChanged?.Invoke(ore, clamped);
    }

    public bool TryAddOre(EOre ore, int delta)
    {
        if (ore == EOre.None)
        {
            return false;
        }
        int next = GetOreCount(ore) + delta;
        if (next < 0)
        {
            return false;
        }

        SetOreCount(ore, next);
        return true;
    }

    public IReadOnlyDictionary<EOre, int> GetAllOres() => _oreCountMap;

    #endregion

    #region 퀘스트 / 트리거 / 최고 도달 깊이 / 해금

    public bool IsQuestActive(int questId) => _activeQuestSet.Contains(questId);
    public bool IsQuestCompleted(int questId) => _completedQuestSet.Contains(questId);

    public bool ActivateQuest(int questId)
    {
        if (_completedQuestSet.Contains(questId))
        {
            return false;
        }
        if (!_activeQuestSet.Add(questId))
        {
            return false;
        }

        SyncQuestLists();
        OnQuestStateChanged?.Invoke();
        return true;
    }

    public bool CompleteQuest(int questId)
    {
        _activeQuestSet.Remove(questId);
        if (!_completedQuestSet.Add(questId))
        {
            return false;
        }

        SyncQuestLists();
        OnQuestStateChanged?.Invoke();
        return true;
    }

    /// <summary>
    /// 팀원 주행 시스템에서 전달한 깊이(float)로 최고 도달 기록 및 구간을 갱신합니다.
    /// 구간 기준: Zone_1(0~), Zone_2(10,000~), Zone_3(50,000~), Zone_4(200,000~), Zone_5(500,000~)
    /// </summary>
    public bool RecordRunDepth(
        float depth,
        float zone1Depth = 0f,
        float zone2Depth = 10000f,
        float zone3Depth = 50000f,
        float zone4Depth = 200000f,
        float zone5Depth = 500000f)
    {
        if (float.IsNaN(depth) || float.IsInfinity(depth))
        {
            return false;
        }

        float normalizedDepth = Mathf.Max(0f, depth);
        bool depthUpdated = false;

        if (normalizedDepth > _maxReachedDepth)
        {
            _maxReachedDepth = normalizedDepth;
            depthUpdated = true;
        }

        EQuestLocationTrigger reachedZone = EvaluateZoneFromDepth(
            _maxReachedDepth,
            zone1Depth,
            zone2Depth,
            zone3Depth,
            zone4Depth,
            zone5Depth);

        bool zoneAdded = false;
        if (reachedZone != EQuestLocationTrigger.None)
        {
            zoneAdded = AddReachedZonesUpTo(reachedZone);
            if ((int)reachedZone > (int)_highestReachedZone)
            {
                _highestReachedZone = reachedZone;
            }
        }

        if (depthUpdated || zoneAdded)
        {
            SyncQuestLists();
            OnMaxDepthUpdated?.Invoke(_maxReachedDepth, _highestReachedZone);
            return true;
        }

        return false;
    }

    private EQuestLocationTrigger EvaluateZoneFromDepth(
        float depth,
        float zone1Depth,
        float zone2Depth,
        float zone3Depth,
        float zone4Depth,
        float zone5Depth)
    {
        if (depth >= zone5Depth)
        {
            return EQuestLocationTrigger.Zone_5;
        }
        if (depth >= zone4Depth)
        {
            return EQuestLocationTrigger.Zone_4;
        }
        if (depth >= zone3Depth)
        {
            return EQuestLocationTrigger.Zone_3;
        }
        if (depth >= zone2Depth)
        {
            return EQuestLocationTrigger.Zone_2;
        }
        if (depth >= zone1Depth)
        {
            return EQuestLocationTrigger.Zone_1;
        }

        return EQuestLocationTrigger.None;
    }

    private bool AddReachedZonesUpTo(EQuestLocationTrigger highestZone)
    {
        bool anyAdded = false;

        if ((int)highestZone >= (int)EQuestLocationTrigger.Zone_1)
        {
            if (_reachedLocationSet.Add(EQuestLocationTrigger.Zone_1))
            {
                anyAdded = true;
            }
        }
        if ((int)highestZone >= (int)EQuestLocationTrigger.Zone_2)
        {
            if (_reachedLocationSet.Add(EQuestLocationTrigger.Zone_2))
            {
                anyAdded = true;
            }
        }
        if ((int)highestZone >= (int)EQuestLocationTrigger.Zone_3)
        {
            if (_reachedLocationSet.Add(EQuestLocationTrigger.Zone_3))
            {
                anyAdded = true;
            }
        }
        if ((int)highestZone >= (int)EQuestLocationTrigger.Zone_4)
        {
            if (_reachedLocationSet.Add(EQuestLocationTrigger.Zone_4))
            {
                anyAdded = true;
            }
        }
        if ((int)highestZone >= (int)EQuestLocationTrigger.Zone_5)
        {
            if (_reachedLocationSet.Add(EQuestLocationTrigger.Zone_5))
            {
                anyAdded = true;
            }
        }

        return anyAdded;
    }

    public bool AddReachedLocation(EQuestLocationTrigger zone)
    {
        if (zone == EQuestLocationTrigger.None)
        {
            return false;
        }
        if (!_reachedLocationSet.Add(zone))
        {
            return false;
        }

        if ((int)zone > (int)_highestReachedZone)
        {
            _highestReachedZone = zone;
        }

        SyncQuestLists();
        return true;
    }

    public bool HasReachedLocation(EQuestLocationTrigger zone)
    {
        if (zone == EQuestLocationTrigger.None)
        {
            return false;
        }
        return _reachedLocationSet.Contains(zone);
    }

    public bool UnlockSkill(string skillId)
    {
        if (string.IsNullOrWhiteSpace(skillId))
        {
            return false;
        }
        if (!_unlockedSkillSet.Add(skillId))
        {
            return false;
        }
        SyncUnlockLists();
        return true;
    }

    public bool UnlockPassive(string passiveId)
    {
        if (string.IsNullOrWhiteSpace(passiveId))
        {
            return false;
        }
        if (!_unlockedPassiveSet.Add(passiveId))
        {
            return false;
        }
        SyncUnlockLists();
        return true;
    }

    #endregion

    #region 직렬화 동기화

    public void RebuildRuntimeFromLists()
    {
        _facilityLevelMap.Clear();
        foreach (EFacility facility in Enum.GetValues(typeof(EFacility)))
        {
            if (facility != EFacility.None)
            {
                _facilityLevelMap[facility] = 1;
            }
        }
        for (int i = 0; i < _facilityLevels.Count; i++)
        {
            if (_facilityLevels[i].facility != EFacility.None)
            {
                _facilityLevelMap[_facilityLevels[i].facility] = Mathf.Max(1, _facilityLevels[i].level);
            }
        }

        _oreCountMap.Clear();
        for (int i = 0; i < _storageOres.Count; i++)
        {
            if (_storageOres[i].ore != EOre.None)
            {
                _oreCountMap[_storageOres[i].ore] = Mathf.Max(0, _storageOres[i].count);
            }
        }

        _activeQuestSet.Clear();
        for (int i = 0; i < _activeQuestIds.Count; i++)
        {
            _activeQuestSet.Add(_activeQuestIds[i]);
        }

        _completedQuestSet.Clear();
        for (int i = 0; i < _completedQuestIds.Count; i++)
        {
            _completedQuestSet.Add(_completedQuestIds[i]);
        }

        _reachedLocationSet.Clear();
        _highestReachedZone = EQuestLocationTrigger.None;
        for (int i = 0; i < _reachedLocations.Count; i++)
        {
            EQuestLocationTrigger zone = _reachedLocations[i];
            if (zone == EQuestLocationTrigger.None)
            {
                continue;
            }
            _reachedLocationSet.Add(zone);
            if ((int)zone > (int)_highestReachedZone)
            {
                _highestReachedZone = zone;
            }
        }

        _unlockedSkillSet.Clear();
        for (int i = 0; i < _unlockedSkills.Count; i++)
        {
            _unlockedSkillSet.Add(_unlockedSkills[i]);
        }

        _unlockedPassiveSet.Clear();
        for (int i = 0; i < _unlockedPassives.Count; i++)
        {
            _unlockedPassiveSet.Add(_unlockedPassives[i]);
        }
    }

    private void SyncListsFromRuntime()
    {
        SyncFacilityList();
        SyncOreList();
        SyncQuestLists();
        SyncUnlockLists();
    }

    private void SyncFacilityList()
    {
        _facilityLevels.Clear();
        foreach (KeyValuePair<EFacility, int> pair in _facilityLevelMap)
        {
            _facilityLevels.Add(new FacilityLevelEntry { facility = pair.Key, level = pair.Value });
        }
    }

    private void SyncOreList()
    {
        _storageOres.Clear();
        foreach (KeyValuePair<EOre, int> pair in _oreCountMap)
        {
            _storageOres.Add(new OreCountEntry { ore = pair.Key, count = pair.Value });
        }
    }

    private void SyncQuestLists()
    {
        _activeQuestIds.Clear();
        _activeQuestIds.AddRange(_activeQuestSet);

        _completedQuestIds.Clear();
        _completedQuestIds.AddRange(_completedQuestSet);

        _reachedLocations.Clear();
        _reachedLocations.AddRange(_reachedLocationSet);
    }

    private void SyncUnlockLists()
    {
        _unlockedSkills.Clear();
        _unlockedSkills.AddRange(_unlockedSkillSet);

        _unlockedPassives.Clear();
        _unlockedPassives.AddRange(_unlockedPassiveSet);
    }

    #endregion
}