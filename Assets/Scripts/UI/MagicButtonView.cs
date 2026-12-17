// Battle이 무기 창을 열 때 현재 마도 스택을 받아 버튼 색과 채움 막대를 그린다.
// 클릭과 마법 사용 가능 여부의 최종 판단은 Battle.ChooseWeapon에서 맡는다.

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

internal sealed class MagicButtonView
{
    private readonly Dictionary<Graphic, Color> originalColors = new Dictionary<Graphic, Color>();
    private Image magicFill;

    // 부족한 스택을 클릭으로 확인할 수 있도록 버튼 자체는 계속 활성화한다.
    public void Refresh(GameObject weaponPanel, int stacks)
    {
        bool ready = stacks >= PlayerSkills.RequiredMagicStacks;
        foreach (Button button in weaponPanel.GetComponentsInChildren<Button>(true))
        {
            if (!CallsChooseMagic(button))
                continue;

            foreach (Graphic graphic in button.GetComponentsInChildren<Graphic>(true))
            {
                if (!originalColors.TryGetValue(graphic, out Color original))
                {
                    original = graphic.color;
                    originalColors.Add(graphic, original);
                }

                graphic.color = ready ? original :
                    new Color(original.r * 0.5f, original.g * 0.5f, original.b * 0.5f, original.a);
            }

            UpdateFill(button, stacks);
        }
    }

    private static bool CallsChooseMagic(Button button)
    {
        for (int i = 0; i < button.onClick.GetPersistentEventCount(); i++)
        {
            if (button.onClick.GetPersistentMethodName(i) == nameof(Battle.ChooseMagic))
                return true;
        }
        return false;
    }

    // 막대는 처음 열 때 한 번 만들고 다음부터 채운 비율만 바꾼다.
    private void UpdateFill(Button button, int stacks)
    {
        Image buttonImage = button.targetGraphic as Image;

        if (buttonImage == null)
            return;

        if (magicFill == null)
        {
            // 버튼 그림을 그대로 복사해서 위에 올림 (글자보다는 밑에)
            GameObject fillObject = new GameObject("MagicStackFill", typeof(RectTransform));
            fillObject.transform.SetParent(button.transform, false);
            fillObject.transform.SetSiblingIndex(0);

            RectTransform fillRect = fillObject.GetComponent<RectTransform>();
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = Vector2.zero;
            fillRect.offsetMax = Vector2.zero;

            magicFill = fillObject.AddComponent<Image>();
            magicFill.sprite = buttonImage.sprite;
            magicFill.preserveAspect = buttonImage.preserveAspect;
            magicFill.type = Image.Type.Filled;
            magicFill.fillMethod = Image.FillMethod.Horizontal;
            magicFill.fillOrigin = 0; // 왼쪽부터
            magicFill.raycastTarget = false;

            // 칸 나누는 세로줄 4개
            for (int i = 1; i < PlayerSkills.RequiredMagicStacks; i++)
            {
                GameObject line = new GameObject("Line", typeof(RectTransform));
                line.transform.SetParent(fillObject.transform, false);

                RectTransform lineRect = line.GetComponent<RectTransform>();
                float x = (float)i / PlayerSkills.RequiredMagicStacks;
                lineRect.anchorMin = new Vector2(x, 0.15f);
                lineRect.anchorMax = new Vector2(x, 0.85f);
                lineRect.sizeDelta = new Vector2(2f, 0f);

                Image lineImage = line.AddComponent<Image>();
                lineImage.color = new Color(0f, 0f, 0f, 0.35f);
                lineImage.raycastTarget = false;
            }
        }

        magicFill.color = originalColors[buttonImage]; // 원래 색
        magicFill.fillAmount = (float)stacks / PlayerSkills.RequiredMagicStacks;
    }
}
