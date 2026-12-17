// 준비 화면에서 입장 조건을 확인하고 선택한 MapData를 다음 전투의 Map.Awake에 넘긴다.

using TMPro;
using UnityEngine;

public class GoToSTG : MonoBehaviour
{
    [SerializeField] private Stg stg;
    [SerializeField] private Stage_change stage_change;
    [SerializeField] private TMP_Text stageInfoText;
    [SerializeField] private GameObject shopEntrance;

    // Element 0은 1스테이지, Element 3은 4스테이지의 맵이다.
    [SerializeField] private MapData[] stageMaps = new MapData[4];

    private static MapData pendingMap;

    public enum Stg
    {
        stg0 = 1,
        stg1,
        stg2,
        stg3,
        stg4,
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetPendingMap()
    {
        pendingMap = null;
    }

 
    public static void TestSetMap(MapData map) // 테스트 버튼용: 다음 전투 씬에서 쓸 맵
    {
        pendingMap = map;
    }

    // 전투판이 시작할 때 한 번 꺼내고 이전 선택이 다음 전투에 남지 않게 한다.
    internal static MapData TakePendingMap()
    {
        MapData map = pendingMap;
        pendingMap = null;
        return map;
    }

    private void OnEnable()
    {
        if (shopEntrance != null)
            shopEntrance.SetActive(GameSession.IsStageCleared("Stg1"));
    }

    internal static bool CanEnterStage(int stageNumber) =>
        stageNumber <= 1 || GameSession.IsStageCleared($"Stg{stageNumber - 1}");

    // DragIMG는 1~4를 보낸다. 기존 씬의 열거형은 stg0이 1이고 stg1이 2라서 기준값을 더한다.
    public void SelectStage(int stageNumber)
    {
        stg = (Stg)((int)Stg.stg0 + stageNumber);
    }

    // 출발 버튼에서 호출한다. 선택한 맵을 먼저 보관해야 만화 씬을 거쳐도 전투에서 꺼낼 수 있다.
    public void PushGo()
    {
        int index = (int)stg - (int)Stg.stg1;
        if (index < 0 || index > (int)Stg.stg4 - (int)Stg.stg1)
            return;

        if (stageMaps == null || index >= stageMaps.Length || stageMaps[index] == null)
        {
            if (stageInfoText != null)
                stageInfoText.text = $"스테이지 {index + 1} 준비 중";
            return;
        }

        if (!CanEnterStage(index + 1))
        {
            UiJuice.Toast($"{index}스테이지를 먼저 클리어해 주세요");
            return;
        }

        if (stage_change == null || !Application.CanStreamedLevelBeLoaded("SampleScene"))
        {
            Debug.LogError("전투 씬 연결과 빌드 설정을 확인해 주세요.", this);
            return;
        }

        pendingMap = stageMaps[index];
        ComicPlayer.Play(pendingMap.name + "_Start", "SampleScene"); // 처음 들어가면 만화 (Stg1_Start 등) 보고 전투로
    }
}
