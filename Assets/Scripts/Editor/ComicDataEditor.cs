// ComicData 인스펙터에서 페이지와 컷 영역을 편집한다. ComicPlayer가 저장한 영역을 따라 화면을 움직인다.

using UnityEditor;
using UnityEngine;

// 만화 에셋(ComicData) 인스펙터: 페이지 그림 위에 컷 네모를 그려서 끌어서 고침
// 네모 안을 끌면 옮김, 오른쪽 아래 작은 네모를 끌면 크기 바꿈 (화면 비율 16:9로 고정)
[CustomEditor(typeof(ComicData))]
public class ComicDataEditor : Editor
{
    int dragPage = -1;   // 끄는 중인 페이지
    int dragCut = -1;    // 끄는 중인 컷
    bool resizing;       // true면 크기 바꾸기, false면 옮기기
    int selectedPage = -1;
    int selectedCut = -1;
    int undoGroup;       // 한 번 끄는 동안 바뀐 걸 Ctrl+Z 한 번에 되돌리게 묶음

    static Vector2 copiedSize; // 크기 복사한 값 (0이면 복사 안 함)

    public override void OnInspectorGUI()
    {
        ComicData comic = (ComicData)target;

        EditorGUILayout.HelpBox("네모 안을 끌면 옮기기, 오른쪽 아래 작은 네모를 끌면 크기 바꾸기 (16:9 고정). 잘못 만지면 Ctrl+Z.\n네모 = 그 컷에서 화면에 꽉 차게 보이는 부분. 숫자 = 나오는 순서. 네모 클릭하면 복사·지우기·순서 버튼 나옴.", MessageType.Info);

        for (int p = 0; p < comic.pages.Count; p++)
        {
            ComicPage page = comic.pages[p];

            if (page.page == null)
            {
                continue;
            }

            EditorGUILayout.LabelField((p + 1) + "페이지  (" + page.page.name + ")", EditorStyles.boldLabel);
            DrawPage(comic, p);

            EditorGUILayout.BeginHorizontal();

            if (GUILayout.Button("컷 추가"))
            {
                Undo.RecordObject(comic, "컷 추가");
                page.cuts.Add(new Rect(100, 100, 640, 360));
                EditorUtility.SetDirty(comic);
            }

            if (GUILayout.Button("모든 컷 지우기"))
            {
                if (EditorUtility.DisplayDialog("모든 컷 지우기", (p + 1) + "페이지 컷을 전부 지울까요? (Ctrl+Z로 되돌릴 수 있음)", "지우기", "취소"))
                {
                    Undo.RecordObject(comic, "모든 컷 지우기");
                    page.cuts.Clear();
                    selectedCut = -1;
                    EditorUtility.SetDirty(comic);
                    GUIUtility.ExitGUI();
                }
            }

            EditorGUILayout.EndHorizontal();

            // 고른 컷 버튼들
            if (selectedPage == p && selectedCut >= 0 && selectedCut < page.cuts.Count)
            {
                EditorGUILayout.BeginHorizontal();

                if (GUILayout.Button((selectedCut + 1) + "번 컷 복사"))
                {
                    // 같은 크기로 바로 뒤에 하나 더 (살짝 옆에)
                    Undo.RecordObject(comic, "컷 복사");
                    Rect copy = page.cuts[selectedCut];
                    copy.x += 40;
                    copy.y += 40;
                    page.cuts.Insert(selectedCut + 1, copy);
                    selectedCut++;
                    EditorUtility.SetDirty(comic);
                }

                if (GUILayout.Button("크기 복사"))
                {
                    copiedSize = new Vector2(page.cuts[selectedCut].width, page.cuts[selectedCut].height);
                    GUIUtility.ExitGUI();
                }

                if (copiedSize.x > 0 && GUILayout.Button("크기 붙여넣기 (" + copiedSize.x + ")"))
                {
                    Undo.RecordObject(comic, "크기 붙여넣기");
                    Rect cut = page.cuts[selectedCut];
                    cut.width = copiedSize.x;
                    cut.height = copiedSize.y;
                    page.cuts[selectedCut] = cut;
                    EditorUtility.SetDirty(comic);
                }

                EditorGUILayout.EndHorizontal();
                EditorGUILayout.BeginHorizontal();

                if (GUILayout.Button((selectedCut + 1) + "번 컷 지우기"))
                {
                    Undo.RecordObject(comic, "컷 지우기");
                    page.cuts.RemoveAt(selectedCut);
                    selectedCut = -1;
                    EditorUtility.SetDirty(comic);
                    GUIUtility.ExitGUI();
                }

                if (GUILayout.Button((selectedCut + 1) + "번 컷 앞으로") && selectedCut > 0)
                {
                    Undo.RecordObject(comic, "컷 순서");
                    Rect cut = page.cuts[selectedCut];
                    page.cuts[selectedCut] = page.cuts[selectedCut - 1];
                    page.cuts[selectedCut - 1] = cut;
                    selectedCut--;
                    EditorUtility.SetDirty(comic);
                }

                if (GUILayout.Button((selectedCut + 1) + "번 컷 뒤로") && selectedCut < page.cuts.Count - 1)
                {
                    Undo.RecordObject(comic, "컷 순서");
                    Rect cut = page.cuts[selectedCut];
                    page.cuts[selectedCut] = page.cuts[selectedCut + 1];
                    page.cuts[selectedCut + 1] = cut;
                    selectedCut++;
                    EditorUtility.SetDirty(comic);
                }

                EditorGUILayout.EndHorizontal();
            }

            EditorGUILayout.Space(10);
        }

        EditorGUILayout.Space(10);
        DrawDefaultInspector();
    }

    void DrawPage(ComicData comic, int p)
    {
        ComicPage page = comic.pages[p];
        Sprite sprite = page.page;

        // 인스펙터 폭에 맞춰 그림 그리기
        float width = EditorGUIUtility.currentViewWidth - 40f;
        float scale = width / sprite.rect.width;
        float height = sprite.rect.height * scale;

        Rect area = GUILayoutUtility.GetRect(width, height);
        area.width = width;
        area.height = height;

        Texture2D texture = sprite.texture;
        Rect uv = new Rect(
            sprite.textureRect.x / texture.width,
            sprite.textureRect.y / texture.height,
            sprite.textureRect.width / texture.width,
            sprite.textureRect.height / texture.height);

        GUI.DrawTextureWithTexCoords(area, texture, uv);

        // 컷 네모
        for (int i = 0; i < page.cuts.Count; i++)
        {
            Rect box = ToScreen(page.cuts[i], area, scale);

            Color fill = new Color(1f, 0.3f, 0.3f, 0.12f);
            Color line = new Color(1f, 0.2f, 0.2f, 1f);

            if (p == selectedPage && i == selectedCut)
            {
                fill = new Color(0.2f, 0.6f, 1f, 0.2f);
                line = new Color(0.2f, 0.6f, 1f, 1f);
            }

            Handles.DrawSolidRectangleWithOutline(box, fill, line);
            Handles.DrawSolidRectangleWithOutline(Corner(box), line, line);

            GUIStyle style = new GUIStyle(EditorStyles.boldLabel);
            style.normal.textColor = line;
            style.fontSize = 14;
            GUI.Label(new Rect(box.x + 3, box.y + 1, 40, 20), (i + 1).ToString(), style);
        }

        Mouse(comic, p, area, scale);
    }

    Rect ToScreen(Rect cut, Rect area, float scale)
    {
        return new Rect(area.x + cut.x * scale, area.y + cut.y * scale, cut.width * scale, cut.height * scale);
    }

    Rect Corner(Rect box)
    {
        return new Rect(box.xMax - 8, box.yMax - 8, 8, 8);
    }

    void Mouse(ComicData comic, int p, Rect area, float scale)
    {
        Event e = Event.current;
        ComicPage page = comic.pages[p];

        // 누름: 어느 컷을 잡았는지 (나중에 나오는 컷이 위에 있으니까 뒤에서부터 찾음)
        if (e.type == EventType.MouseDown && e.button == 0 && area.Contains(e.mousePosition))
        {
            for (int i = page.cuts.Count - 1; i >= 0; i--)
            {
                Rect box = ToScreen(page.cuts[i], area, scale);
                Rect corner = Corner(box);
                corner.x -= 4;
                corner.y -= 4;
                corner.width += 8;
                corner.height += 8;

                if (corner.Contains(e.mousePosition) || box.Contains(e.mousePosition))
                {
                    dragPage = p;
                    dragCut = i;
                    resizing = corner.Contains(e.mousePosition);
                    selectedPage = p;
                    selectedCut = i;

                    // 여기부터 뗄 때까지 Ctrl+Z 한 번으로 되돌아가게 묶음 시작
                    Undo.IncrementCurrentGroup();
                    Undo.SetCurrentGroupName("컷 옮기기");
                    undoGroup = Undo.GetCurrentGroup();

                    e.Use();
                    GUIUtility.ExitGUI(); // 버튼 줄이 바뀌니까 이번 그리기는 여기서 끝 (안 하면 에러)
                }
            }

            // 빈 곳 누르면 선택 풀기
            selectedPage = -1;
            selectedCut = -1;
            e.Use();
            GUIUtility.ExitGUI();
        }

        // 끌기
        if (e.type == EventType.MouseDrag && dragPage == p && dragCut >= 0)
        {
            Undo.RecordObject(comic, "컷 옮기기"); // 바꾸기 직전에 기록해야 Ctrl+Z가 됨

            Rect cut = page.cuts[dragCut];
            float moveX = e.delta.x / scale;
            float moveY = e.delta.y / scale;

            if (resizing)
            {
                // 가로로 끈 만큼 크기 바꾸고 세로는 16:9에 맞춤
                cut.width += moveX;

                if (cut.width < 160)
                {
                    cut.width = 160;
                }

                cut.height = cut.width * 9f / 16f;
            }
            else
            {
                cut.x += moveX;
                cut.y += moveY;
            }

            page.cuts[dragCut] = cut;
            EditorUtility.SetDirty(comic);
            e.Use();
        }

        // 뗌: 숫자 정수로 맞춤
        if (e.type == EventType.MouseUp && dragPage == p && dragCut >= 0)
        {
            Undo.RecordObject(comic, "컷 옮기기");

            Rect cut = page.cuts[dragCut];
            float width = Mathf.Round(cut.width);
            page.cuts[dragCut] = new Rect(Mathf.Round(cut.x), Mathf.Round(cut.y), width, width * 9f / 16f);
            EditorUtility.SetDirty(comic);

            Undo.CollapseUndoOperations(undoGroup); // 끄는 동안 기록한 걸 하나로

            dragPage = -1;
            dragCut = -1;
            e.Use();
        }
    }
}
