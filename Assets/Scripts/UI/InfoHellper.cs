using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class InfoHellper : MonoBehaviour
{
    [SerializeField] private List<Image> ImageList = new List<Image>();

    // 1. 폴디드 2. 스프리드 3. 인포 이미지
    public void PushSpread()
    {
        if (ImageList.Count != 3)
        {
            Debug.Log("이미지 속히 넣을것. 이상.");
            return;
        }

        DeActiveUI(0);
        DeActiveUI(2);
        ActiveUI(1);
    }
    public void Pushfolded()
    {
        if (ImageList.Count != 3)
        {
            Debug.Log("이미지 속히 넣을것. 이상.");
            return;
        }
        ActiveUI(0);
        ActiveUI(2);
        DeActiveUI(1);
    }
    public void ActiveUI(int ImageNUM)
    {
        ImageList[ImageNUM].gameObject.SetActive(true);
    }
    public void DeActiveUI(int ImageNUM)
    {
        ImageList[ImageNUM].gameObject.SetActive(false);
    }

}
