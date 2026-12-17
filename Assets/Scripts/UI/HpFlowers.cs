// Battle이 전달한 체력을 꽃잎 수로 표시한다. 체력이 바뀔 때와 낮을 때의 효과도 맡는다.

using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// HP를 꽃으로 보여줌: 꽃잎 1장 = HP 1, 꽃 1송이 = HP 5
// 그림: Resources/HpFlower/flower_1~5.png (꽃잎 1~5장, 흰색이라 색을 입혀 씀)
// Battle이 HP 글자(PHpTxt, EHpTxt) 자리에 코드로 만듦 (씬 수정 없음). 글자는 숨김
public class HpFlowers : MonoBehaviour
{
    public const int PetalsPerFlower = 5;

    public Color petalColor = Color.white;                        // 꽃잎 색
    public Color emptyColor = new Color(0.6f, 0.6f, 0.6f, 0.35f); // 다 떨어진 꽃 (연한 회색)
    public float flowerSize = 64f;                                // 꽃 한 송이 크기 (UI 단위)
    public int flowersPerRow = 4;                                 // 한 줄에 몇 송이

    static Sprite[] flowerSprites; // [1]~[5] = 꽃잎 1~5장

    List<Image> flowers = new List<Image>();     // 뒤에 깔린 회색 꽃 (꽃잎 5장)
    List<Image> petalImages = new List<Image>(); // 그 위에 남은 꽃잎
    int lastHp = -1;
    float blink; // HP 낮을 때 빨간 깜빡임 정도 (0~1, BattleJuice가 정함)

    // HP 글자 자리에 꽃 칸을 만들고 글자는 숨김
    public static HpFlowers Create(TMP_Text hpText, Color color)
    {
        GameObject box = new GameObject(hpText.name + "_Flowers", typeof(RectTransform));
        box.transform.SetParent(hpText.transform.parent, false);

        // 글자랑 같은 자리, 같은 크기
        RectTransform textRect = hpText.rectTransform;
        RectTransform boxRect = box.GetComponent<RectTransform>();
        boxRect.anchorMin = textRect.anchorMin;
        boxRect.anchorMax = textRect.anchorMax;
        boxRect.pivot = textRect.pivot;
        boxRect.anchoredPosition = textRect.anchoredPosition;
        boxRect.sizeDelta = textRect.sizeDelta;

        HpFlowers hpFlowers = box.AddComponent<HpFlowers>();
        hpFlowers.petalColor = color;

        GridLayoutGroup grid = box.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(hpFlowers.flowerSize, hpFlowers.flowerSize * 0.84f); // 그림 비율 256x214
        grid.spacing = new Vector2(2f, 2f);
        grid.childAlignment = TextAnchor.MiddleCenter;
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = hpFlowers.flowersPerRow;

        hpText.enabled = false; // 글자 숨김 (오브젝트는 그대로 둠)

        return hpFlowers;
    }

    public void Show(int hp, int maxHp)
    {
        if (flowerSprites == null)
        {
            LoadSprites();
        }

        // 최대 HP만큼 꽃 송이 수 (5 넘으면 한 송이 더)
        int flowerCount = (maxHp + PetalsPerFlower - 1) / PetalsPerFlower;

        while (flowers.Count < flowerCount)
        {
            GameObject flowerObject = new GameObject("Flower", typeof(RectTransform));
            flowerObject.transform.SetParent(transform, false);

            Image image = flowerObject.AddComponent<Image>();
            image.preserveAspect = true;
            image.raycastTarget = false;
            flowers.Add(image);

            // 꽃잎은 회색 꽃 위에 같은 크기로 겹침
            GameObject petalObject = new GameObject("Petals", typeof(RectTransform));
            petalObject.transform.SetParent(flowerObject.transform, false);

            RectTransform petalRect = petalObject.GetComponent<RectTransform>();
            petalRect.anchorMin = Vector2.zero;
            petalRect.anchorMax = Vector2.one;
            petalRect.offsetMin = Vector2.zero;
            petalRect.offsetMax = Vector2.zero;

            Image petalImage = petalObject.AddComponent<Image>();
            petalImage.preserveAspect = true;
            petalImage.raycastTarget = false;
            petalImages.Add(petalImage);
        }

        for (int i = 0; i < flowers.Count; i++)
        {
            flowers[i].gameObject.SetActive(i < flowerCount);
        }

        // 송이마다 남은 꽃잎 수
        for (int i = 0; i < flowerCount; i++)
        {
            int petals = hp - i * PetalsPerFlower;

            if (petals > PetalsPerFlower)
            {
                petals = PetalsPerFlower;
            }

            // 뒤에는 항상 회색 꽃 (빠진 꽃잎 자리가 보이게)
            flowers[i].sprite = flowerSprites[PetalsPerFlower];
            flowers[i].color = emptyColor;

            if (petals > 0)
            {
                petalImages[i].enabled = true;
                petalImages[i].sprite = flowerSprites[petals];
                petalImages[i].color = petalColor;
            }
            else
            {
                petalImages[i].enabled = false;
            }
        }

        // HP가 줄거나 늘면 바뀐 송이가 톡 튐 (꺼져 있으면 코루틴 못 돌려서 건너뜀)
        if (lastHp >= 0 && hp != lastHp && gameObject.activeInHierarchy)
        {
            int changed = Mathf.Min(hp, lastHp) / PetalsPerFlower;

            if (changed < flowerCount)
            {
                StartCoroutine(Pop(flowers[changed].transform));
            }
        }

        lastHp = hp;
    }

    public void SetBlink(float amount) // HP 낮음 깜빡임 (0 = 없음, 1 = 빨강)
    {
        blink = amount;
    }

    void Update()
    {
        // 꽃잎 있는 송이만 빨강 쪽으로 깜빡임
        foreach (Image petal in petalImages)
        {
            if (petal.enabled == false)
            {
                continue;
            }

            petal.color = Color.Lerp(petalColor, new Color(1f, 0.3f, 0.3f), blink);
        }
    }

    void OnDisable()
    {
        // 튀는 도중에 꺼지면 커진 채로 남아서 원래 크기로 돌려놓음
        foreach (Image flower in flowers)
        {
            flower.transform.localScale = Vector3.one;
        }
    }

    IEnumerator Pop(Transform flower)
    {
        float time = 0f;

        while (time < 0.25f)
        {
            time += Time.unscaledDeltaTime;
            float size = 1.4f - (time / 0.25f) * 0.4f; // 1.4배 → 1배
            flower.localScale = new Vector3(size, size, 1f);
            yield return null;
        }

        flower.localScale = Vector3.one;
    }

    static void LoadSprites()
    {
        flowerSprites = new Sprite[PetalsPerFlower + 1];

        for (int i = 1; i <= PetalsPerFlower; i++)
        {
            flowerSprites[i] = Resources.Load<Sprite>("HpFlower/flower_" + i);
        }
    }
}
