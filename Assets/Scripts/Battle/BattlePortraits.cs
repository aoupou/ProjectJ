using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// 전투 화면 왼쪽 위 얼굴 아이콘 (Player_Icon, Enemy_Icon): 평소 얼굴 ↔ 맞았을 때 얼굴
// 그림: Resources/Portraits/Player_Idle, Player_Hit, Stg1~4_Idle, Stg1~4_Hit
// Battle.Start에서 저절로 붙음 (씬 수정 없음)
public class BattlePortraits : MonoBehaviour
{
    Image playerIcon;
    Image enemyIcon;
    Sprite playerIdle;
    Sprite playerHit;
    Sprite enemyIdle;
    Sprite enemyHit;

    Coroutine playerBack;
    Coroutine enemyBack;

    public void Setup(string mapName)
    {
        playerIcon = FindIcon("Player_Icon");
        enemyIcon = FindIcon("Enemy_Icon");

        playerIdle = Resources.Load<Sprite>("Portraits/Player_Idle");
        playerHit = Resources.Load<Sprite>("Portraits/Player_Hit");
        enemyIdle = Resources.Load<Sprite>("Portraits/" + mapName + "_Idle");
        enemyHit = Resources.Load<Sprite>("Portraits/" + mapName + "_Hit");

        SetFace(playerIcon, playerIdle);
        SetFace(enemyIcon, enemyIdle);
    }

    Image FindIcon(string name)
    {
        GameObject icon = GameObject.Find(name);

        if (icon == null)
        {
            return null;
        }

        return icon.GetComponent<Image>();
    }

    void SetFace(Image icon, Sprite face)
    {
        if (icon == null || face == null) // 그림 없으면 원래 그림 그대로
        {
            return;
        }

        icon.sprite = face;
    }

    public void PlayerHit(float time) // time 동안 맞은 얼굴 (Battle이 피격 애니 길이를 넘겨줌)
    {
        if (playerBack != null)
        {
            StopCoroutine(playerBack);
        }

        SetFace(playerIcon, playerHit);
        playerBack = StartCoroutine(BackToIdle(playerIcon, playerIdle, time));
    }

    public void EnemyHit(float time)
    {
        if (enemyBack != null)
        {
            StopCoroutine(enemyBack);
        }

        SetFace(enemyIcon, enemyHit);
        enemyBack = StartCoroutine(BackToIdle(enemyIcon, enemyIdle, time));
    }

    IEnumerator BackToIdle(Image icon, Sprite idle, float hitFaceTime)
    {
        // 맞을 때 아이콘도 살짝 흔들림
        Vector3 start = Vector3.zero;

        if (icon != null)
        {
            start = icon.rectTransform.anchoredPosition;
        }

        float time = 0f;

        while (time < hitFaceTime)
        {
            time += Time.deltaTime; // 피격 애니랑 같은 시간 (히트스톱·슬로우 때 같이 멈춤)

            if (icon != null && time < 0.2f)
            {
                icon.rectTransform.anchoredPosition = start + new Vector3(Random.Range(-4f, 4f), Random.Range(-4f, 4f), 0f);
            }
            else if (icon != null)
            {
                icon.rectTransform.anchoredPosition = start;
            }

            yield return null;
        }

        if (icon != null)
        {
            icon.rectTransform.anchoredPosition = start;
        }

        SetFace(icon, idle);
    }
}
