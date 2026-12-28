using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MallangDriller.Drilling
{
	/// <summary>LSH : 굴착 씬에서 출격을 제어하고 검수용 입력과 저장을 관리</summary>
	[RequireComponent(typeof(DrillRunController))]
	public sealed class DrillRunPreview : MonoBehaviour
	{
		private const string MenuScene = "BuildTestScene";
		private const int DemoDroneLevel = 13;
		private const int DemoDroneCount = 5;
		private const float PreviewSpeed = 20000f;
		private const string ReturnReasonField = "ReturnReason";

		private string TestRunKey => gameObject.scene.name + ".DrillRun";
		private string ProgressKey => gameObject.scene.name + ".Progress";
		private string BackupKey => ProgressKey + ".backup";

		[SerializeField] private DrillRunDataSource _dataSource;
		[SerializeField] private GameHUD _hud;
		[SerializeField] private CFacilityManager _facilities;
		[SerializeField] private CGoldManager _gold;
		[SerializeField] private DepthController _depth;
		[SerializeField] private bool _testHologram;
		[SerializeField] private bool _testRestore;
		[SerializeField] private bool _editorOnlyTests;

		private bool ShowTestTools => !_editorOnlyTests || Application.isEditor;
		private bool CanTestRestore => _testRestore && ShowTestTools;

		private DrillRunController _controller;
		private CFacility_UpgradeCostTable _costTable;
		private SettlementPopup _settlement;
		private string _fuelCheck;
		private bool _showLastResult;
		private bool _showDetails;
		private bool _inputFocused;
		private bool _restoreFailed;

		#region ===== 출격 정보 =====

		/// <summary>LSH : 테스트에 필요한 굴착 컨트롤러와 강화 비용표 연결</summary>
		private void Awake()
		{
			InitializeComponents();
		}

		/// <summary>LSH : 출격 프리팹의 컴포넌트 조회</summary>
		private void InitializeComponents()
		{
			_controller = GetComponent<DrillRunController>();
			_costTable = GetComponent<CFacility_UpgradeCostTable>();
			if (_dataSource == null)
			{
				_dataSource = GetComponent<DrillRunDataSource>();
			}
			if (_depth == null)
			{
				_depth = GetComponent<DepthController>();
			}
			if (_facilities == null)
			{
				_facilities = GetComponent<CFacilityManager>();
			}
			if (_gold == null)
			{
				_gold = GetComponent<CGoldManager>();
			}
		}

		/// <summary>LSH : HUD 귀환 버튼과 정산 화면 연결</summary>
		private void OnEnable()
		{
			if (CanTestRestore)
			{
				_controller.RunEnded += SaveResult;
				_controller.ProgressChanged += SaveProgress;
			}
			if (_dataSource == null)
			{
				return;
			}

			_dataSource.OnRunEnded += ShowSettlement;
			_dataSource.OnResultRestored += ShowSettlement;
			if (_hud != null)
			{
				_hud.OnReturnClicked += _dataSource.RequestReturn;
				_hud.SetInteractable(_dataSource.IsRunning);
			}
		}

		/// <summary>LSH : HUD 귀환 버튼과 정산 화면 연결 해제</summary>
		private void OnDisable()
		{
			if (CanTestRestore)
			{
				_controller.RunEnded -= SaveResult;
				_controller.ProgressChanged -= SaveProgress;
			}
			if (_dataSource == null)
			{
				return;
			}

			_dataSource.OnRunEnded -= ShowSettlement;
			_dataSource.OnResultRestored -= ShowSettlement;
			if (_hud != null)
			{
				_hud.OnReturnClicked -= _dataSource.RequestReturn;
			}
		}

		/// <summary>LSH : 실제 정산 팝업에 이번 출격 기록과 광물을 표시하고 확인 시 기지로 복귀</summary>
		private void ShowSettlement(RunResult result)
		{
			_hud?.SetInteractable(false);
			_settlement = PopupManager.Instance.Open<SettlementPopup>();
			if (_settlement != null)
			{
				_settlement.Setup(result, _dataSource.OreCounts, ConfirmResult);
			}
		}

		/// <summary>LSH : 굴착 수치와 상태별 조작 버튼 표시</summary>
		private void OnGUI()
		{
			bool settlementOpen = _settlement != null && _settlement.IsOpen;
			if (settlementOpen && !CanTestRestore)
			{
				return;
			}

			float width = Mathf.Min(460f, Screen.width * 0.55f);
			GUILayout.BeginArea(new Rect((Screen.width - width) * 0.5f, 8f, width, Screen.height - 8f));
			GUILayout.BeginVertical(GUI.skin.box);
			if (settlementOpen)
			{
				DrawSettlementSaveButton();
			}
			else
			{
				DrawPanel(_controller.Run);
			}
			_inputFocused = !string.IsNullOrEmpty(GUI.GetNameOfFocusedControl());
			GUILayout.EndVertical();
			GUILayout.EndArea();
		}

		/// <summary>LSH : 드론 이동을 가리지 않도록 굴착 중 상세 수치는 선택해서 표시</summary>
		private void DrawPanel(DrillRun run)
		{
			bool inRun = run.State == DrillRunState.Drilling || run.State == DrillRunState.Paused;
			if (run.State == DrillRunState.Dashing)
			{
				GUILayout.Label($"스타트 대시   {_controller.SelectedZone}구역   {run.Depth:N0} / {run.StartDepth:N0}m");
				return;
			}
			if (_testHologram && _controller.HologramUnlocked && inRun)
			{
				DrawHologramControl(run);
			}

			if (!ShowTestTools)
			{
				DrawControls(run);
				return;
			}

			if (_hud != null && _dataSource != null && inRun)
			{
				if (GUILayout.Button(_showDetails ? "상세 정보 닫기" : "상세 정보"))
				{
					_showDetails = !_showDetails;
				}
				if (!_showDetails)
				{
					DrawPauseButton(run);
					return;
				}
			}

			GUILayout.Label($"깊이 {run.Depth:F1}m   역대 최고 {_controller.HighestDepth:F1}m   " +
				$"{(int)_controller.CurrentStratum}구역   가동 {run.Elapsed:F1}초   연료 {run.Fuel:F1}/{run.MaxFuel:F0}");
			DrawControls(run);

			if (run.State != DrillRunState.Base)
			{
				if (run.State != DrillRunState.Result)
				{
					if (CanTestRestore)
					{
						GUILayout.Label($"출격 ID   {run.RunId}");
					}
					DrawRunOres();
				}

				DrawFuelHistory(run);
				DrawDrones(run);
			}
		}

		/// <summary>LSH : 드론마다 현재 작업과 완료한 채굴을 표시</summary>
		private void DrawDrones(DrillRun run)
		{
			for (int i = 0; i < run.Drones.Count; i++)
			{
				MiningDrone drone = run.Drones[i];
				string task = drone.State switch
				{
					DroneState.Searching => "탐지 중",
					DroneState.Mining when drone.WaitingForOre => $"{drone.Target.Name} 대기 중",
					DroneState.Mining => $"{drone.Target.Name} 채굴 중",
					_ => "종료"
				};
				string name = drone.IsHologram ? "홀로그램" : "드론";
				if (CanTestRestore && drone.State != DroneState.Stopped)
				{
					task += $" {drone.GetRemainingTime(run.Elapsed):F2}초 남음";
				}
				GUILayout.Label($"{name} {drone.Number}   {task}   완료 {drone.CompletedCount}건   최근 광물 {drone.LastMined?.Name}");
			}
		}

		/// <summary>LSH : 현재 출격에서 획득한 광물별 수량을 표시</summary>
		private void DrawRunOres()
		{
			GUILayout.Label($"이번 출격   구리 {_controller.GetStoredAmount(EOre.Copper)}   철 {_controller.GetStoredAmount(EOre.Iron)}   " +
				$"금 {_controller.GetStoredAmount(EOre.Gold)}   다이아몬드 {_controller.GetStoredAmount(EOre.Diamond)}   " +
				$"심연석 {_controller.GetStoredAmount(EOre.Abyssite)}");
		}

		/// <summary>LSH : 이번 출격의 총 회복량과 최근 석탄 보상별 연료 변화를 표시</summary>
		private void DrawFuelHistory(DrillRun run)
		{
			GUILayout.Label($"석탄으로 회복한 연료 {run.RecoveredFuel:F1}");
			int first = Math.Max(0, run.FuelHistory.Count - run.Drones.Count);
			for (int i = first; i < run.FuelHistory.Count; i++)
			{
				FuelRecoveryRecord record = run.FuelHistory[i];
				GUILayout.Label($"{record.Elapsed:F2}초   연료 {record.Before:F1} → {record.After:F1}   보상 {record.RewardId}");
			}
		}

		/// <summary>LSH : 확정된 결과에서 종료 사유와 이번 출격의 광물 정산을 표시</summary>
		private void DrawResult(DrillRunResult result)
		{
			if (result == null)
			{
				return;
			}

			if (result.IsEnding)
			{
				GUILayout.Label("목표 깊이 1,000,000m 도달");
			}

			GUILayout.Label($"{result.EndReason}   가동 {result.Elapsed:F1}초   도달 깊이 {result.Depth:F1}m   " +
				$"역대 최고 깊이 {result.HighestDepth:F1}m   석탄 {result.CoalCount}개");
			DrawOreResult(result, EOre.Copper, "구리");
			DrawOreResult(result, EOre.Iron, "철");
			DrawOreResult(result, EOre.Gold, "금");
			DrawOreResult(result, EOre.Diamond, "다이아몬드");
			DrawOreResult(result, EOre.Abyssite, "심연석");
			GUILayout.Label($"채굴 완료 {result.CompletedCount}건 / {_controller.Log.Summary}");
		}

		/// <summary>LSH : 이번 출격의 광물별 획득량과 초과량을 표시</summary>
		private void DrawOreResult(DrillRunResult result, EOre ore, string name)
		{
			GUILayout.Label($"{name}   획득 {result.GetStoredAmount(ore)}개   초과 {result.GetOverflowAmount(ore)}개");
		}

		#endregion ===== 출격 정보 =====

		#region ===== 테스트 입력 =====

		/// <summary>LSH : H 키로 해금된 홀로그램 드론 발동</summary>
		private void Update()
		{
			if (_testHologram && !_inputFocused && Input.GetKeyDown(KeyCode.H))
			{
				_dataSource?.TryActivateHologram();
			}
		}

		/// <summary>LSH : 테스트용 발동 버튼과 남은 효과 시간 / 재사용 대기시간 표시</summary>
		private void DrawHologramControl(DrillRun run)
		{
			if (run.IsHologramActive)
			{
				GUILayout.Label($"홀로그램 {run.HologramRemaining:F1}초   드론 {run.Drones.Count}대   탐지 속도 1.5배");
			}
			else if (run.HologramCooldownRemaining > 0d)
			{
				GUILayout.Label($"홀로그램 재사용까지 {run.HologramCooldownRemaining:F1}초");
			}
			else if (run.Fuel <= DrillRun.HologramFuelCost)
			{
				GUILayout.Label("홀로그램 드론   연료 부족");
			}
			else if (run.State == DrillRunState.Drilling && GUILayout.Button($"홀로그램 드론 [H]   연료 -{DrillRun.HologramFuelCost}"))
			{
				_dataSource?.TryActivateHologram();
			}
		}

		/// <summary>LSH : 석탄 회복 상한과 중복 보상을 각각 별도 출격으로 검수</summary>
		private void CheckFuelRecovery(OreData coal)
		{
			DrillRun limitRun = new DrillRun();
			limitRun.TryStart(20d, 60d);
			limitRun.Advance(1d);
			string limit = CheckCoalReward(limitRun, coal, Guid.NewGuid(), 59, 60);

			DrillRun rewardRun = new DrillRun();
			rewardRun.TryStart(20d, 60d);
			rewardRun.Advance(10d);
			Guid rewardId = Guid.NewGuid();
			string first = CheckCoalReward(rewardRun, coal, rewardId, 50, 52);
			string repeated = CheckCoalReward(rewardRun, coal, rewardId, 52, 52, shouldApply: false);
			string next = CheckCoalReward(rewardRun, coal, Guid.NewGuid(), 52, 54);

			_fuelCheck = $"최대 {limitRun.MaxFuel}   회복 상한   {limit}\n" +
				$"석탄 1개 획득   {first}\n같은 보상 재요청   {repeated}\n다른 보상 추가   {next}";
		}

		/// <summary>LSH : 석탄 보상 처리 여부와 회복 전후 잔량을 검수</summary>
		private static string CheckCoalReward(DrillRun run, OreData coal, Guid rewardId,
			int expectedBefore, int expectedAfter, bool shouldApply = true)
		{
			double before = run.Fuel;
			bool applied = run.TryRecordReward(run.RunId, rewardId, coal, 1);
			string change = $"{before} → {run.Fuel}";
			if (applied != shouldApply)
			{
				return change + (applied ? "   실패 (중복 보상 적용)" : "   실패 (보상 미적용)");
			}
			if (before != expectedBefore || run.Fuel != expectedAfter)
			{
				return $"{change}   실패 (예상 {expectedBefore} → {expectedAfter})";
			}

			return $"{change}   통과";
		}

		/// <summary>LSH : 기지에서 새 출격과 직전 결과 조회 및 연료 검수 처리</summary>
		private void DrawBaseControls()
		{
			if (CanTestRestore || _controller.AvailableStartZones.Count > 1)
			{
				DrawStartZones();
			}
			bool hasSave = CanTestRestore && PlayerPrefs.HasKey(TestRunKey);
			if (hasSave && GUILayout.Button("이어하기"))
			{
				_restoreFailed = !TryContinueRun();
				return;
			}
			if (_restoreFailed)
			{
				GUILayout.Label("출격 복원 실패   저장 데이터 / 창고 연결 확인 필요");
			}

			bool start = GUILayout.Button(hasSave ? "저장된 출격 대신 새 출격" : "출격");
			bool preview = CanTestRestore && !hasSave && GUILayout.Button($"3구역 / 엔딩 검수 출격   {PreviewSpeed:N0}m/s");
			// 골드 UI가 없는 씬에서는 시설 강화 없이 이번 출격만 다중 드론으로 검수
			bool drones = CanTestRestore && !hasSave && CGoldUI.Instance == null
				&& GUILayout.Button($"드론 {DemoDroneCount}대 검수 출격");
			if ((start && _controller.TryStartRun()) || (preview && _controller.TryStartPreview(PreviewSpeed))
				|| (drones && _controller.TryStartPreview(droneCount: DemoDroneCount)))
			{
				if (hasSave)
				{
					ClearTestRun();
				}
				_showLastResult = false;
				_showDetails = false;
				return;
			}

			if (!ShowTestTools)
			{
				return;
			}
			if (!_editorOnlyTests && GUILayout.Button("테스트 씬 목록으로"))
			{
				ReturnToMenu();
				return;
			}

			if (_controller.LastResult != null && GUILayout.Button(_showLastResult ? "결과 닫기" : "직전 출격 결과"))
			{
				_showLastResult = !_showLastResult;
			}
			if (_showLastResult)
			{
				DrawResult(_controller.LastResult);
			}

			DrawFacilityControls();

			if (_controller.Coal != null && GUILayout.Button("석탄 회복 검수"))
			{
				CheckFuelRecovery(_controller.Coal);
			}
			if (!string.IsNullOrEmpty(_fuelCheck))
			{
				GUILayout.Label(_fuelCheck);
			}
		}

		/// <summary>LSH : 테스트 씬에서만 퀘스트 완료 통지를 재현</summary>
		private void DrawStartZones()
		{
			GUILayout.BeginHorizontal();
			foreach (int zone in _controller.AvailableStartZones)
			{
				bool selected = _controller.SelectedZone == zone;
				if (GUILayout.Toggle(selected, $"{zone}구역  {_controller.GetStartDepth(zone):N0}m", GUI.skin.button) && !selected)
				{
					_controller.TrySelectStartZone(zone);
				}
			}
			GUILayout.EndHorizontal();

			if (!CanTestRestore)
			{
				return;
			}

			string quest = _controller.AvailableDashQuest;
			if (quest != null && GUILayout.Button($"테스트   {quest} 완료 / 다음 출발 구역 해금"))
			{
				_controller.TryCompleteQuest(quest);
			}
			if (_testHologram && !_controller.HologramUnlocked && GUILayout.Button("테스트   AS02 완료 / 홀로그램 해금"))
			{
				_controller.TryCompleteQuest("AS02");
			}
		}

		private void Start()
		{
			if (CanTestRestore && !TryLoadProgress(ProgressKey))
			{
				TryLoadProgress(BackupKey);
			}
		}

		private bool TryLoadProgress(string key)
		{
			try
			{
				return PlayerPrefs.HasKey(key)
					&& _controller.TryRestoreProgress(JsonUtility.FromJson<DrillProgress>(PlayerPrefs.GetString(key)));
			}
			catch (ArgumentException)
			{
				return false;
			}
		}

		private void SaveProgress()
		{
			string json = JsonUtility.ToJson(_controller.CreateProgressData());
			PlayerPrefs.SetString(ProgressKey, json);
			PlayerPrefs.SetString(BackupKey, json);
			PlayerPrefs.Save();
		}

		private void SaveResult(DrillRunResult result)
		{
			SaveTestRun(false);
		}

		/// <summary>LSH : 정산 팝업이 열려 있어도 확인 전에 저장과 복원을 검수</summary>
		private void DrawSettlementSaveButton()
		{
			if (CanTestRestore && GUILayout.Button(_editorOnlyTests ? "정산 저장 후 씬 다시 열기" : "정산 저장 후 목록으로"))
			{
				SaveTestRun();
			}
		}

		private void ConfirmResult()
		{
			_controller.Run.ReturnToBase();
			if (CanTestRestore)
			{
				ClearTestRun();
			}
		}

		private void SaveTestRun(bool leave = true)
		{
			DrillRunSaveData data = _controller.CreateSaveData();
			if (data == null)
			{
				return;
			}

			PlayerPrefs.SetString(TestRunKey, JsonUtility.ToJson(data));
			SaveProgress();
			if (!leave)
			{
				return;
			}

#if UNITY_EDITOR
			// 빌드 목록에 없는 통합 씬도 저장 직후 같은 씬에서 이어하기 검수
			if (_editorOnlyTests)
			{
				UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(
					gameObject.scene.path, new LoadSceneParameters(LoadSceneMode.Single));
				return;
			}
#endif
			ReturnToMenu();
		}

		/// <summary>LSH : 정산 확인 전까지 같은 출격 저장본을 유지</summary>
		private bool TryContinueRun()
		{
			DrillRunSaveData data;
			try
			{
				data = JsonUtility.FromJson<DrillRunSaveData>(PlayerPrefs.GetString(TestRunKey));
			}
			catch (ArgumentException)
			{
				return false;
			}

			if (!_controller.TryRestoreRun(data))
			{
				return false;
			}

			SaveProgress();
			_restoreFailed = false;
			_showDetails = true;
			_showLastResult = false;
			_hud?.SetInteractable(_dataSource != null && _dataSource.IsRunning);
			return true;
		}

		/// <summary>LSH : 현재 씬의 이어하기 데이터만 삭제</summary>
		private void ClearTestRun()
		{
			PlayerPrefs.DeleteKey(TestRunKey);
			PlayerPrefs.Save();
			_restoreFailed = false;
		}

		/// <summary>LSH : 골드 UI가 연결된 테스트 씬에서 골드 지급과 시설 강화를 검수</summary>
		private void DrawFacilityControls()
		{
			if (_gold == null || _facilities == null || CGoldUI.Instance == null)
			{
				return;
			}

			CFacilityDataStore data = _facilities.GetFacilityData();
			if (data == null)
			{
				return;
			}

			GUILayout.Label($"보유 골드 {_gold.GetGold()}G   드론 {data.DroneData.droneAmount}대");
			if (_costTable != null && data.DroneData.droneAmount < DemoDroneCount
				&& GUILayout.Button($"드론 Lv {DemoDroneLevel} 강화 ({DemoDroneCount}대)"))
			{
				UpgradeDemoDrones(data);
			}
			if (GUILayout.Button("테스트 골드 +1,000G"))
			{
				_gold.EarnGold(1000);
			}
			if (GUILayout.Button("드릴 강화"))
			{
				_facilities.FacilityLevelUp(EFacility.Drill);
			}
			if (GUILayout.Button("연료통 강화"))
			{
				_facilities.FacilityLevelUp(EFacility.FuelTank);
			}
			if (GUILayout.Button("드론 강화"))
			{
				_facilities.FacilityLevelUp(EFacility.Drone);
			}
		}

		/// <summary>LSH : 현재 단계의 강화 비용만 지원해 드론 5대가 되는 단계까지 강화</summary>
		private void UpgradeDemoDrones(CFacilityDataStore data)
		{
			for (int i = 1; i < DemoDroneLevel && data.DroneData.droneAmount < DemoDroneCount; i++)
			{
				if (!_costTable.GetUpgradeCost(EFacility.Drone, out int cost) || cost <= 0)
				{
					return;
				}

				int gold = _gold.GetGold();
				_gold.EarnGold(cost);
				_facilities.FacilityLevelUp(EFacility.Drone);
				if (_gold.GetGold() > gold)
				{
					_gold.UseGold(_gold.GetGold() - gold);
					return;
				}
			}
		}

		/// <summary>LSH : 기지에서 빌드의 테스트 씬 선택 화면으로 복귀</summary>
		private void ReturnToMenu()
		{
			if (!Application.CanStreamedLevelBeLoaded(MenuScene))
			{
				Debug.LogWarning("빌드 목록에 테스트 씬 선택 화면이 없습니다");
				return;
			}

			Time.timeScale = 1f;
			SceneManager.LoadScene(MenuScene);
		}

		/// <summary>LSH : 일시정지 중에는 HUD의 수동 귀환 입력도 중단</summary>
		private void DrawPauseButton(DrillRun run)
		{
			bool paused = run.State == DrillRunState.Paused;
			if (GUILayout.Button(paused ? "재개" : "일시정지"))
			{
				run.SetPaused(!paused);
				_hud?.SetInteractable(_dataSource != null && _dataSource.IsRunning);
			}
			if (CanTestRestore && GUILayout.Button(_editorOnlyTests ? "출격 저장 후 씬 다시 열기" : "출격 저장 후 목록으로"))
			{
				SaveTestRun();
			}
		}

		/// <summary>LSH : 일반 플레이 검수 중 수동 귀환 사유를 선택적으로 입력</summary>
		private void DrawReturnReason()
		{
			GUILayout.Label("수동 귀환 사유 (선택)");
			GUI.SetNextControlName(ReturnReasonField);
			_controller.Log.ReturnReason = GUILayout.TextField(_controller.Log.ReturnReason, 50);
		}

		/// <summary>LSH : 출격 상태에 맞는 테스트 입력 처리</summary>
		private void DrawControls(DrillRun run)
		{
			switch (run.State)
			{
				case DrillRunState.Base:
					DrawBaseControls();
					break;
				case DrillRunState.Drilling:
				case DrillRunState.Paused:
					if (ShowTestTools && _depth != null)
					{
						GUILayout.Label($"굴착 속도 {_depth.DrillSpeed}m/s   최대 연료 {run.MaxFuel}");
						DrawReturnReason();
					}
					DrawPauseButton(run);
					if ((_hud == null || _dataSource == null) && run.State == DrillRunState.Drilling && GUILayout.Button("수동 귀환"))
					{
						_controller.TryReturn(run.RunId);
					}
					break;
				case DrillRunState.Result:
					DrawResult(_controller.LastResult);
					DrawSettlementSaveButton();
					if (GUILayout.Button("기지 복귀"))
					{
						ConfirmResult();
					}
					break;
			}
		}

		#endregion ===== 테스트 입력 =====
	}
}
