using System;
using UnityEngine;

namespace MallangDriller.Drilling
{
	/// <summary>LSH : 개인 테스트 씬에서 출격 상태를 표시하고 굴착을 제어</summary>
	[RequireComponent(typeof(DrillRunController))]
	public sealed class DrillRunPreview : MonoBehaviour
	{
		private DrillRunController _controller;
		private string _fuelCheck;
		private bool _showLastResult;

		#region ===== 출격 정보 =====

		/// <summary>LSH : 테스트 대상 굴착 컨트롤러 참조</summary>
		private void Awake()
		{
			_controller = GetComponent<DrillRunController>();
		}

		/// <summary>LSH : 굴착 수치와 상태별 조작 버튼 표시</summary>
		private void OnGUI()
		{
			DrillRun run = _controller.Run;
			GUILayout.Label($"깊이 {run.Depth:F1}m   역대 최고 {_controller.HighestDepth:F1}m   " +
				$"{(int)_controller.CurrentStratum}구역   가동 {run.Elapsed:F1}초   연료 {run.Fuel:F1}/{run.MaxFuel:F0}");
			DrawControls(run);

			if (run.State != DrillRunState.Base)
			{
				if (run.State != DrillRunState.Result)
				{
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
					DroneState.Mining => $"{drone.Target.Name} 채굴 중",
					_ => "종료"
				};
				GUILayout.Label($"드론 {drone.Number}   {task}   완료 {drone.CompletedCount}건   최근 광물 {drone.LastMined?.Name}");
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
		}

		/// <summary>LSH : 이번 출격의 광물별 획득량과 초과량을 표시</summary>
		private void DrawOreResult(DrillRunResult result, EOre ore, string name)
		{
			GUILayout.Label($"{name}   획득 {result.GetStoredAmount(ore)}개   초과 {result.GetOverflowAmount(ore)}개");
		}

		#endregion ===== 출격 정보 =====

		#region ===== 테스트 입력 =====

		/// <summary>LSH : 실제 출격과 분리해 석탄 회복 상한과 보상 중복 처리를 확인</summary>
		private void CheckFuelRecovery(OreData coal)
		{
			DrillRun sample = new DrillRun();
			sample.TryStart(20d, 60d);
			sample.Advance(1d);
			sample.TryRecordReward(sample.RunId, Guid.NewGuid(), coal, 1);
			double capped = sample.Fuel;

			sample.Advance(10d);
			Guid rewardId = Guid.NewGuid();
			sample.TryRecordReward(sample.RunId, rewardId, coal, 1);
			double first = sample.Fuel;
			sample.TryRecordReward(sample.RunId, rewardId, coal, 1);
			double repeated = sample.Fuel;
			sample.TryRecordReward(sample.RunId, Guid.NewGuid(), coal, 1);
			_fuelCheck = $"최대 60   잔량 59 → {capped}   잔량 50 → {first}   " +
				$"같은 보상 재요청 → {repeated}   다른 보상 추가 → {sample.Fuel}";
		}

		/// <summary>LSH : 기지에서 새 출격과 직전 결과 조회 및 연료 검수 처리</summary>
		private void DrawBaseControls()
		{
			if (GUILayout.Button("출격") && _controller.TryStartRun())
			{
				_showLastResult = false;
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

			if (_controller.Coal != null && GUILayout.Button("석탄 회복 검수"))
			{
				CheckFuelRecovery(_controller.Coal);
			}
			if (!string.IsNullOrEmpty(_fuelCheck))
			{
				GUILayout.Label(_fuelCheck);
			}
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
					bool paused = run.State == DrillRunState.Paused;
					if (GUILayout.Button(paused ? "재개" : "일시정지"))
					{
						run.SetPaused(!paused);
					}
					if (!paused && GUILayout.Button("수동 귀환"))
					{
						_controller.TryReturn(run.RunId);
					}
					break;
				case DrillRunState.Result:
					DrawResult(_controller.LastResult);
					if (GUILayout.Button("기지 복귀"))
					{
						run.ReturnToBase();
					}
					break;
			}
		}

		#endregion ===== 테스트 입력 =====
	}
}
