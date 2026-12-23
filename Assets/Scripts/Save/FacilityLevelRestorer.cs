using UnityEngine;

/// <summary>KYH : 저장된 시설 레벨 복원 (임시 : 강화 비용만큼 골드를 넣고 강화해 골드 증감 없이 레벨만 맞춤)</summary>
public static class FacilityLevelRestorer
{
    public static void Restore(CFacilityManager facilityManager, CFacility_UpgradeCostTable costTable, CGoldManager goldManager, FacilityLevelSave target)
    {
        facilityManager.EnsureInitialized();

        foreach (EFacility facility in FacilityLevelSave.Facilities)
        {
            int targetLevel = target.Get(facility);

            while (facilityManager.GetFacilityLevel(facility) < targetLevel)
            {
                if (!costTable.GetUpgradeCost(facility, out int cost))
                {
                    break;
                }

                int levelBefore = facilityManager.GetFacilityLevel(facility);

                goldManager.EarnGold(cost);
                facilityManager.FacilityLevelUp(facility);

                if (facilityManager.GetFacilityLevel(facility) == levelBefore)
                {
                    goldManager.UseGold(cost);
                    Debug.LogWarning($"{facility} 레벨 복원 실패 (Lv.{levelBefore} → 목표 Lv.{targetLevel})");
                    break;
                }
            }
        }
    }
}
