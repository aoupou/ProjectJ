// 펼치기와 접기 버튼이 호출되면 안내 이미지와 버튼 표시를 전환한다.

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class InfoHellper : MonoBehaviour
{
    [SerializeField] private List<Image> ImageList = new List<Image>();

    // 씬 버튼의 OnClick 이름을 유지한다.
    public void PushSpread() => SetExpanded(true);
    public void Pushfolded() => SetExpanded(false);

    private void SetExpanded(bool expanded)
    {
        if (ImageList.Count != 3)
        {
            Debug.LogWarning("접힌 그림, 펼친 그림, 정보 그림을 순서대로 연결해 주세요.", this);
            return;
        }

        ImageList[0].gameObject.SetActive(!expanded);
        ImageList[2].gameObject.SetActive(!expanded);
        ImageList[1].gameObject.SetActive(expanded);
    }
}
