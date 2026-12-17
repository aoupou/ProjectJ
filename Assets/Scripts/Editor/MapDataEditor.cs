// MapData 인스펙터에서 타일 생성 버튼을 누르면 맵의 칸 데이터를 갱신한다.

using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(MapData))]
public class MapDataEditor : Editor
{
    private bool[] tileFoldouts;

    public override void OnInspectorGUI()
    {
        MapData mapData = (MapData)target;

        // Width
        mapData.width = EditorGUILayout.IntField("Width", mapData.width);

        // Height
        mapData.height = EditorGUILayout.IntField("Height", mapData.height);

        EditorGUILayout.Space();

        serializedObject.Update();
        EditorGUILayout.PropertyField(serializedObject.FindProperty("enemyData"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("secondPhaseEnemy"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("objectPlacements"), true);
        EditorGUILayout.PropertyField(serializedObject.FindProperty("Unlock"), true);
        EditorGUILayout.PropertyField(serializedObject.FindProperty("clearData"));

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("맵 이미지", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(serializedObject.FindProperty("settings1"), new GUIContent("설정 1"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("settings2"), new GUIContent("설정 2"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("enemyInfo"), new GUIContent("적 인포"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("enemyInfoFolded"), new GUIContent("적 인포 폴디드"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("enemyInfoSpread"), new GUIContent("적 인포 스프레드"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("note"), new GUIContent("노트"));
        serializedObject.ApplyModifiedProperties();

        EditorGUILayout.LabelField("Tiles");
        mapData.tiles ??= new System.Collections.Generic.List<TileData>();

        // Foldout 배열 크기 맞추기
        if (tileFoldouts == null || tileFoldouts.Length != mapData.tiles.Count)
        {
            tileFoldouts = new bool[mapData.tiles.Count];
        }

        for (int i = 0; i < mapData.tiles.Count; i++)
        {
            TileData tile = mapData.tiles[i];

            // 좌표를 제목으로 사용
            tileFoldouts[i] = EditorGUILayout.Foldout(
                tileFoldouts[i],
                $"({tile.x}, {tile.y})",
                true
            );

            if (tileFoldouts[i])
            {
                EditorGUI.indentLevel++;

                tile.x = EditorGUILayout.IntField("X", tile.x);
                tile.y = EditorGUILayout.IntField("Y", tile.y);

                EditorGUI.indentLevel--;
            }
        }

        EditorGUILayout.Space();

        if (GUILayout.Button("타일 자동 생성"))
        {
            mapData.GenerateTiles();

            // 리스트 크기가 바뀌었으므로 Foldout도 다시 생성
            tileFoldouts = new bool[mapData.tiles.Count];

            EditorUtility.SetDirty(mapData);
        }
    }
}
