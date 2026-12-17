// Battle이 연결한 얼굴 아이콘을 피격과 상태 변화에 맞춰 갱신한다. 마우스가 가리키는 캐릭터도 찾는다.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// 전투 화면 왼쪽 위 얼굴 아이콘 (Player_Icon, Enemy_Icon): 평소 얼굴 ↔ 맞았을 때 얼굴
// 그림: Resources/Portraits/Player_Idle, Player_Hit, Stg1~4_Idle, Stg1~4_Hit
// Battle.Start에서 저절로 붙음 (씬 수정 없음)
public class BattlePortraits : MonoBehaviour
{
    Image playerIcon;
    Image enemyIcon;
    Camera battleCamera;
    SpriteRenderer playerBody;
    SpriteRenderer enemyBody;
    PointerEventData hoverPointer;
    readonly List<RaycastResult> hoverHits = new List<RaycastResult>();
    Sprite playerIdle;
    Sprite playerHit;
    Sprite enemyIdle;
    Sprite enemyHit;

    Coroutine playerBack;
    Coroutine enemyBack;

    // 적 독: 걸려 있는 동안 아이콘이랑 적 모습 연보라
    public PlayerSkills Skills; // Battle이 넣어 줌 (독 남은 턴 보려고)
    Color poisonColor = new Color(0.8f, 0.65f, 1f); // 연보라

    void LateUpdate()
    {
        bool poisoned = Skills != null && Skills.PoisonTurns > 0;

        if (enemyIcon != null)
        {
            if (poisoned)
            {
                enemyIcon.color = poisonColor;
            }
            else
            {
                enemyIcon.color = Color.white;
            }
        }

        // 몸은 흰색(평소)이나 연보라일 때만 바꿈 (맞아서 빨갛게 번쩍이는 중이면 안 건드림)
        if (enemyBody != null)
        {
            Color now = enemyBody.color;
            bool isWhite = now.r == 1f && now.g == 1f && now.b == 1f;
            bool isPoison = now.r == poisonColor.r && now.g == poisonColor.g && now.b == poisonColor.b;

            if (poisoned && isWhite)
            {
                enemyBody.color = new Color(poisonColor.r, poisonColor.g, poisonColor.b, now.a);
            }
            else if (!poisoned && isPoison)
            {
                enemyBody.color = new Color(1f, 1f, 1f, now.a);
            }
        }
    }

    public void Setup(string mapName, Camera camera, SpriteRenderer playerRenderer, SpriteRenderer enemyRenderer)
    {
        battleCamera = camera;
        playerBody = playerRenderer;
        enemyBody = enemyRenderer;
        playerIcon = FindIcon("Player_Icon");
        enemyIcon = FindIcon("Enemy_Icon");

        playerIdle = Resources.Load<Sprite>("Portraits/Player_Idle");
        playerHit = Resources.Load<Sprite>("Portraits/Player_Hit");
        enemyIdle = Resources.Load<Sprite>("Portraits/" + mapName + "_Idle");
        enemyHit = Resources.Load<Sprite>("Portraits/" + mapName + "_Hit");

        SetFace(playerIcon, playerIdle);
        SetFace(enemyIcon, enemyIdle);
    }

    public bool TryGetHoveredCharacter(out bool isEnemy)
    {
        isEnemy = false;
        if (Mouse.current == null || !Application.isFocused)
            return false;

        Vector2 screenPoint = Mouse.current.position.ReadValue();
        EventSystem eventSystem = EventSystem.current;
        if (eventSystem != null)
        {
            hoverPointer ??= new PointerEventData(eventSystem);
            hoverPointer.position = screenPoint;
            eventSystem.RaycastAll(hoverPointer, hoverHits);

            foreach (RaycastResult hit in hoverHits)
            {
                if (hit.module is not GraphicRaycaster)
                    continue;

                if (playerIcon != null && hit.gameObject.transform.IsChildOf(playerIcon.transform))
                    return true;

                isEnemy = enemyIcon != null && hit.gameObject.transform.IsChildOf(enemyIcon.transform);
                return isEnemy;
            }
        }

        if (battleCamera == null)
            return false;

        Ray ray = battleCamera.ScreenPointToRay(screenPoint);
        if (HitsCharacter(playerBody, ray))
            return true;

        isEnemy = HitsCharacter(enemyBody, ray);
        return isEnemy;
    }

    static bool HitsCharacter(SpriteRenderer body, Ray ray) =>
        body != null && body.enabled && body.gameObject.activeInHierarchy &&
        body.sprite != null && body.color.a > 0f && body.bounds.IntersectRay(ray);

    Image FindIcon(string name)
    {
        // 꺼져 있는 것도 찾음 (정보창 접기/펼치기로 부모가 꺼져 있을 수 있어서. GameObject.Find는 꺼진 건 못 찾음)
        foreach (Image image in FindObjectsByType<Image>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (image.name == name)
            {
                return image;
            }
        }

        return null;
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
