// 플레이 중 EnchantManager 인스펙터에 강화 단계 편집 기능을 추가한다. 저장 버튼은 실제 강화 기록을 바꾼다.

using System;
using System.IO;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(EnchantManager))]
public sealed class EnchantManagerEditor : Editor
{
    private static readonly string[] UpgradeLabels =
        { "검", "창", "총", "마법", "체력", "이동력" };

    private int selectedIndex;
    private int? pendingLevel;

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("현재 강화 단계", EditorStyles.boldLabel);

        if (!EditorApplication.isPlaying)
        {
            EditorGUILayout.HelpBox("Play 모드에서 강화 단계를 확인하고 저장할 수 있어요.", MessageType.Info);
            return;
        }

        var upgrade = serializedObject.FindProperty("upgrade").objectReferenceValue as Upgrade;
        if (upgrade == null)
        {
            EditorGUILayout.HelpBox("Upgrade 컴포넌트를 연결해 주세요.", MessageType.Warning);
            return;
        }

        int index = EditorGUILayout.Popup("강화 항목", selectedIndex, UpgradeLabels);
        if (index != selectedIndex)
        {
            selectedIndex = index;
            pendingLevel = null;
        }

        var type = (UpgradeType)selectedIndex;
        int currentLevel = GameSession.GetUpgradeLevel(type);
        int maxLevel = upgrade.GetMaxLevel(type);

        EditorGUILayout.LabelField("현재 저장값", $"{currentLevel}강 / 최대 {maxLevel}강");

        EditorGUI.BeginChangeCheck();
        int enteredLevel = EditorGUILayout.IntField("변경할 단계", pendingLevel ?? currentLevel);
        if (EditorGUI.EndChangeCheck())
            pendingLevel = enteredLevel;

        bool validLevel = enteredLevel >= 0 && enteredLevel <= maxLevel;
        if (!validLevel)
            EditorGUILayout.HelpBox($"0~{maxLevel} 범위의 값을 입력해 주세요.", MessageType.Warning);

        using (new EditorGUI.DisabledScope(!validLevel || enteredLevel == currentLevel))
        {
            if (GUILayout.Button("강화 단계 저장"))
                SaveLevel(type, enteredLevel);
        }
    }

    private void SaveLevel(UpgradeType type, int level)
    {
        try
        {
            // 현재 비즈 잔액을 함께 저장하고 선택한 항목의 단계만 바꾼다.
            GameSession.SaveUpgradeResult(type, GameSession.Beads, level);
            pendingLevel = null;
            Debug.Log($"{UpgradeLabels[selectedIndex]} {level}강 저장 완료", target);
        }
        catch (Exception exception) when (
            exception is IOException || exception is UnauthorizedAccessException)
        {
            Debug.LogException(exception, target);
            EditorUtility.DisplayDialog("강화 단계 저장 실패", "Console에서 오류를 확인해 주세요.", "확인");
        }
    }
}
