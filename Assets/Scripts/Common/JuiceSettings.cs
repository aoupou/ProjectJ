// 손맛 연출 숫자 모음 (흔들림 세기, 히트스톱 시간 등). 테스트 창에서 바꾸거나 기본값으로 돌림

using System.Reflection;
using UnityEngine;

// 손맛 연출 숫자 모음. 테스트 창(F1) "연출" 탭에서 플레이 중에 바로 바꿔 볼 수 있음
// 테스트 창에서 바꾼 값은 그 플레이 동안만. 정한 값은 "값 복사"로 기획서에 → 여기 ResetAll 기본값을 그 숫자로 고침
public static class JuiceSettings
{
    // 전투: 맞을 때
    public static float hitStopTime;      // 히트스톱 (보통 공격, 초)
    public static float bigHitStopTime;   // 히트스톱 (센 공격)
    public static int bigDamage;          // 이 피해 이상이면 센 공격
    public static float shakeStrength;    // 화면 흔들림 (보통)
    public static float bigShakeStrength; // 화면 흔들림 (센 공격, 추가타, 폭발)
    public static float shakeTime;        // 흔들리는 시간
    public static float flashTime;        // 빨갛게 번쩍 시간
    public static float nudgeDistance;    // 맞고 밀리는 거리 (칸 배율)

    // 전투: 기타
    public static float lowHpRate;        // 최대 HP의 이 비율 이하면 꽃 깜빡임
    public static float defeatSlowScale;  // 적 쓰러질 때 슬로우 속도
    public static float defeatTime;       // 적 쓰러지는 연출 시간
    public static float breathSize;       // 숨쉬기 크기
    public static float breathSpeed;      // 숨쉬기 빠르기

    // 전투: 칸
    public static float hoverAlpha;       // 마우스 올린 칸 밝기 (갈 수 있는 칸)
    public static float hoverDimAlpha;    // 마우스 올린 칸 밝기 (못 가는 칸)
    public static float clickRingSize;    // 클릭한 칸 퍼지는 테두리 크기 (칸 배율)
    public static float clickRingTime;    // 클릭 테두리 시간
    public static float badClickTime;     // 못 가는 칸 눌렀을 때 빨간 깜빡임 시간

    // UI
    public static float buttonHoverScale;   // 버튼 마우스 올리면
    public static float buttonPressScale;   // 버튼 누르면
    public static float buttonReleaseScale; // 버튼 떼는 순간
    public static float fadeTime;           // 씬 바뀔 때 페이드
    public static float popInTime;          // 창 톡 열리는 시간
    public static float toastTime;          // 안 되는 이유 쪽지 보이는 시간

    public static float gameSpeed = 1f; // 게임 속도 (테스트 창, 기본값으로 안 돌아감)

    static JuiceSettings()
    {
        ResetAll();
    }

    public static FieldInfo[] Fields() // 위 숫자 칸 전부 (테스트 창 설정 묶음 A/B/C가 씀)
    {
        return typeof(JuiceSettings).GetFields(BindingFlags.Public | BindingFlags.Static);
    }

    public static void ResetAll() // 기본값
    {
        hitStopTime = 0.09f;
        bigHitStopTime = 0.18f;
        bigDamage = 5;
        shakeStrength = 0.12f;
        bigShakeStrength = 0.28f;
        shakeTime = 0.22f;
        flashTime = 0.16f;
        nudgeDistance = 0.25f;

        lowHpRate = 0.3f;
        defeatSlowScale = 0.3f;
        defeatTime = 1.1f;
        breathSize = 0.025f;
        breathSpeed = 2.5f;

        hoverAlpha = 0.45f;
        hoverDimAlpha = 0.15f;
        clickRingSize = 1.4f;
        clickRingTime = 0.25f;
        badClickTime = 0.25f;

        buttonHoverScale = 1.06f;
        buttonPressScale = 0.92f;
        buttonReleaseScale = 1.12f;
        fadeTime = 0.35f;
        popInTime = 0.22f;
        toastTime = 1.2f;
    }

    public static string ToText() // 기획서에 붙여 넣을 지금 값 목록
    {
        return
            "[전투 - 맞을 때]\n" +
            "히트스톱 보통: " + hitStopTime + "초\n" +
            "히트스톱 센 공격: " + bigHitStopTime + "초\n" +
            "센 공격 기준 피해: " + bigDamage + "\n" +
            "화면 흔들림 보통: " + shakeStrength + "\n" +
            "화면 흔들림 센 공격: " + bigShakeStrength + "\n" +
            "흔들림 시간: " + shakeTime + "초\n" +
            "피격 번쩍 시간: " + flashTime + "초\n" +
            "밀리는 거리: " + nudgeDistance + "칸\n" +
            "[전투 - 기타]\n" +
            "HP 깜빡임 기준: 최대 HP의 " + lowHpRate + "\n" +
            "적 쓰러짐 슬로우: " + defeatSlowScale + "배속\n" +
            "적 쓰러짐 시간: " + defeatTime + "초\n" +
            "숨쉬기 크기: " + breathSize + "\n" +
            "숨쉬기 빠르기: " + breathSpeed + "\n" +
            "[전투 - 칸]\n" +
            "마우스 칸 밝기: " + hoverAlpha + "\n" +
            "마우스 칸 밝기(못 가는 칸): " + hoverDimAlpha + "\n" +
            "클릭 테두리 크기: " + clickRingSize + "칸\n" +
            "클릭 테두리 시간: " + clickRingTime + "초\n" +
            "못 가는 칸 깜빡임: " + badClickTime + "초\n" +
            "[UI]\n" +
            "버튼 올림 크기: " + buttonHoverScale + "배\n" +
            "버튼 누름 크기: " + buttonPressScale + "배\n" +
            "버튼 뗌 크기: " + buttonReleaseScale + "배\n" +
            "화면 전환 페이드: " + fadeTime + "초\n" +
            "창 열림 시간: " + popInTime + "초\n" +
            "안내 쪽지 시간: " + toastTime + "초\n" +
            "[소리]\n" +
            "효과음 전체 크기: " + SfxPlayer.sfxVolume + "\n" +
            SoundText();
    }

    static string SoundText()
    {
        string text = "";

        foreach (string group in SfxPlayer.GroupNames())
        {
            text += "효과음 " + group + ": " + SfxPlayer.GroupVolume(group) + "\n";
        }

        return text;
    }
}
