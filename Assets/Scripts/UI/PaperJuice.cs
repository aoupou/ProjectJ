// 화면 요소가 떨어지거나 흔들리는 동안 코루틴으로 위치와 크기를 바꾸고 원래 상태로 되돌린다.

using System.Collections;
using UnityEngine;

// 종이 움직임 (창, 카드, 글자에 붙음. UiJuice가 붙여 줌)
// 종이를 책상에 툭 놓기, 종이 흔들기, 톡 튀기
public class PaperJuice : MonoBehaviour
{
    bool saved;
    bool playing; // 움직이는 중
    Vector3 startScale;
    Vector3 startPosition;
    float startAngle;

    void Save()
    {
        if (saved == false)
        {
            startScale = transform.localScale;
            startPosition = transform.localPosition;
            startAngle = transform.localEulerAngles.z;
            saved = true;
        }
    }

    void GoBack()
    {
        transform.localScale = startScale;
        transform.localPosition = startPosition;
        transform.localRotation = Quaternion.Euler(0f, 0f, startAngle);
    }

    void OnDisable()
    {
        // 움직이는 중에 꺼지면 원래대로
        if (playing)
        {
            GoBack();
            playing = false;
        }
    }

    void Begin()
    {
        // 가만히 있을 때만 원래 모양을 새로 잼 (다른 코드가 크기를 바꿨을 수도 있어서)
        if (playing == false)
        {
            saved = false;
        }

        StopAllCoroutines();
        Save();
        GoBack();
        playing = true;
    }


    // 종이를 위에서 툭 놓음 (기울어져서 내려오다가 반대로 살짝 넘어갔다 제자리)
    public void Drop()
    {
        Begin();
        StartCoroutine(DropAni());
    }

    IEnumerator DropAni()
    {
        float angle = 6f;

        if (Random.value < 0.5f)
        {
            angle = -6f;
        }

        float time = 0f;
        float total = JuiceSettings.popInTime + 0.1f;

        while (time < total)
        {
            time += Time.unscaledDeltaTime;
            float rate = time / total;

            if (rate < 0.7f)
            {
                // 내려오는 중 (처음엔 빠르고 끝에 느리게)
                float r = rate / 0.7f;
                float ease = 1f - (1f - r) * (1f - r);

                float nowAngle = Mathf.Lerp(angle, -angle * 0.25f, ease);
                float height = Mathf.Lerp(40f, 0f, ease);
                float size = Mathf.Lerp(1.08f, 1f, ease);

                transform.localRotation = Quaternion.Euler(0f, 0f, startAngle + nowAngle);
                transform.localPosition = startPosition + new Vector3(0f, height, 0f);
                transform.localScale = startScale * size;
            }
            else
            {
                // 반대로 살짝 넘어간 거 제자리로
                float r = (rate - 0.7f) / 0.3f;
                float nowAngle = Mathf.Lerp(-angle * 0.25f, 0f, r);

                transform.localRotation = Quaternion.Euler(0f, 0f, startAngle + nowAngle);
                transform.localPosition = startPosition;
                transform.localScale = startScale;
            }

            yield return null;
        }

        GoBack();
        playing = false;
    }


    // 종이가 좌우로 팔랑팔랑 (실패, 돈 부족)
    public void Wobble(float angle)
    {
        Begin();
        StartCoroutine(WobbleAni(angle));
    }

    IEnumerator WobbleAni(float angle)
    {
        float time = 0f;

        while (time < 0.35f)
        {
            time += Time.unscaledDeltaTime;

            float power = angle * (1f - time / 0.35f);
            float nowAngle = Mathf.Sin(time * 40f) * power;

            transform.localRotation = Quaternion.Euler(0f, 0f, startAngle + nowAngle);
            yield return null;
        }

        GoBack();
        playing = false;
    }


    // 톡 튐 (숫자, 아이콘)
    public void Punch(float power)
    {
        Begin();
        StartCoroutine(PunchAni(power));
    }

    IEnumerator PunchAni(float power)
    {
        float time = 0f;

        while (time < 0.2f)
        {
            time += Time.unscaledDeltaTime;

            float size = 1f + power * (1f - time / 0.2f);
            transform.localScale = startScale * size;
            yield return null;
        }

        GoBack();
        playing = false;
    }
}
