// 테스트 창에서 밸런스 바꾸기 전 원래 값 저장(Keep), RestoreAll로 되돌림

using System.Collections.Generic;
using UnityEngine;

// 테스트 창 '밸런스' 탭에서 무기·아이템·적 데이터(에셋)를 바꾸기 전에 원래 값을 적어 둠
// 에디터에서는 플레이 중에 에셋을 바꾸면 플레이를 꺼도 바뀐 채로 남아서, 끌 때(그리고 다음 시작할 때) 되돌림
// → 테스트 창에서 바꾼 값은 이번 플레이 동안만
public static class BalanceBackup
{
    static Dictionary<ScriptableObject, string> originals = new Dictionary<ScriptableObject, string>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Begin()
    {
        RestoreAll(); // 지난번에 못 되돌린 게 있으면 (도메인 리로드 꺼져서 값이 남아 있음)
        Application.quitting -= RestoreAll;
        Application.quitting += RestoreAll;
    }

    public static void Keep(ScriptableObject data) // 바꾸기 직전에 부름 (처음 한 번만 적어 둠)
    {
        if (data != null && !originals.ContainsKey(data))
        {
            originals[data] = JsonUtility.ToJson(data);
        }
    }

    public static void RestoreAll() // 전부 원래대로
    {
        foreach (KeyValuePair<ScriptableObject, string> pair in originals)
        {
            if (pair.Key != null)
            {
                JsonUtility.FromJsonOverwrite(pair.Value, pair.Key);
            }
        }

        originals.Clear();
    }

    public static int Count => originals.Count; // 바꾼 에셋 수
}
