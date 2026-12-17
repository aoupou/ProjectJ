// ComicPlayer가 읽는 페이지와 컷 정보다. ComicDataEditor에서 화면에 보여 줄 영역을 편집한다.

using System.Collections.Generic;
using UnityEngine;

// 만화 한 편 (예: 1스테 시작). Assets/Comics 안에 두고 Comic 씬 ComicPlayer의 comics 목록에 넣음
// 컷 위치는 인스펙터에서 그림 위 네모를 끌어서 고침 (ComicDataEditor)
[System.Serializable]
public class ComicPage
{
    public Sprite page;                         // 만화 한 페이지 그림
    public List<Rect> cuts = new List<Rect>();  // 컷마다 화면에 꽉 차게 보일 부분 (그림 픽셀, 왼쪽 위가 0,0, 16:9), 순서대로
}

[CreateAssetMenu(fileName = "Comic", menuName = "ProjectJ/만화")]
public class ComicData : ScriptableObject
{
    public List<ComicPage> pages = new List<ComicPage>();
}
