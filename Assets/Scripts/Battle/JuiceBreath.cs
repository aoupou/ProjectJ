// Battle이 플레이어 그림에 붙인다. LateUpdate에서 숨쉬기와 눌림 효과를 크기에 반영한다.

using UnityEngine;

// 캐릭터 숨쉬기 (위아래로 아주 살짝 늘었다 줄었다) + 착지할 때 찌그러짐
// Battle.Start에서 플레이어·적에 저절로 붙음
public class JuiceBreath : MonoBehaviour
{
    public float breathSize = 0.025f; // 숨쉬기 크기 (2.5%)
    public float breathSpeed = 2.5f;

    Vector3 baseScale;
    bool hasBase;
    float squash; // 0이면 보통, 음수면 납작

    public void Squash() // 착지: 납작해졌다가 돌아옴
    {
        squash = -0.22f;
    }

    void LateUpdate()
    {
        // 다른 스크립트(Player_SAndP, enemy_SAndP)가 Start에서 크기를 정한 뒤에 기억
        if (hasBase == false)
        {
            baseScale = transform.localScale;
            hasBase = true;
        }

        breathSize = JuiceSettings.breathSize; // 테스트 창 '연출' 탭 값
        breathSpeed = JuiceSettings.breathSpeed;
        float breath = Mathf.Sin(Time.time * breathSpeed) * breathSize;

        float scaleY = 1f + breath + squash;
        float scaleX = 1f - squash * 0.5f; // 납작해지면 옆으로 퍼짐

        transform.localScale = new Vector3(baseScale.x * scaleX, baseScale.y * scaleY, baseScale.z);

        squash = Mathf.MoveTowards(squash, 0f, Time.deltaTime * 1.2f);
    }
}
