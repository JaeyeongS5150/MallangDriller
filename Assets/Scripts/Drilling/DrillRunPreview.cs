using UnityEngine;

namespace MallangDriller.Drilling
{
	/// <summary>LSH : 개인 테스트 씬에서 출격 상태를 표시하고 굴착을 제어</summary>
	[RequireComponent(typeof(DrillRunController))]
	public sealed class DrillRunPreview : MonoBehaviour
	{
		private DrillRunController _controller;

		/// <summary>LSH : 테스트 대상 굴착 컨트롤러 참조</summary>
		private void Awake()
		{
			_controller = GetComponent<DrillRunController>();
		}

		/// <summary>LSH : 굴착 수치와 상태별 조작 버튼 표시</summary>
		private void OnGUI()
		{
			DrillRun run = _controller.Run;
			GUILayout.Label($"깊이 {run.Depth:F1}m   가동 {run.Elapsed:F1}초   연료 {run.Fuel:F1}/{run.MaxFuel:F0}");
			DrawControls(run);
			if (run.Drone != null && run.State != DrillRunState.Base)
			{
				MiningDrone drone = run.Drone;
				string task = run.State == DrillRunState.Result ? "종료" : "탐지 중";
				if (drone.Target != null)
				{
					task = $"{drone.Target.Name} 채굴 중";
				}
				GUILayout.Label($"드론 {task}   완료 {drone.CompletedCount}건   최근 광물 {drone.LastMined?.Name}");
			}
		}

		/// <summary>LSH : 출격 상태에 맞는 테스트 입력 처리</summary>
		private void DrawControls(DrillRun run)
		{
			switch (run.State)
			{
				case DrillRunState.Base:
					if (GUILayout.Button("출격"))
					{
						_controller.TryStartRun();
					}
					break;
				case DrillRunState.Drilling:
				case DrillRunState.Paused:
					bool paused = run.State == DrillRunState.Paused;
					if (GUILayout.Button(paused ? "재개" : "일시정지"))
					{
						run.SetPaused(!paused);
					}
					break;
				case DrillRunState.Result:
					DrillRunResult result = _controller.LastResult;
					if (result != null)
					{
						GUILayout.Label(result.EndReason);
						GUILayout.Label($"도달 깊이 {result.Depth:F1}m   역대 최고 깊이 {result.HighestDepth:F1}m");
					}
					if (GUILayout.Button("기지 복귀"))
					{
						run.ReturnToBase();
					}
					break;
			}
		}
	}
}
