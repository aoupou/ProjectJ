// 쓰는 글자들 폰트에 미리 넣어둠 (폰트 파일이 계속 바뀌는 거 막으려고)

using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore;
using UnityEngine.TextCore.LowLevel;

// 교보 SDF 폰트를 Static으로 굽는다 (11/29)
// Dynamic이면 플레이할 때마다 처음 나온 글자가 에셋에 추가돼서 파일이 계속 바뀌고 팀원끼리 충돌남
// → GameFontChars.txt(영문·숫자·기호 + 완성형 한글 2350자 + 프로젝트에서 쓰는 글자)를 미리 다 굽고 Static으로 고정
// 같은 에셋을 고치는 거라 씬에 연결된 폰트는 그대로 유지됨
// 실행: 메뉴 ProjectJ → 게임 폰트 Static으로 굽기 (한 사람만 하고 커밋)
// 나중에 네모로 깨지는 글자가 있으면 GameFontChars.txt에 그 글자를 추가하고 다시 실행
public static class GameFontStaticBaker
{
    private const string FontAssetPath = "Assets/Resources/" + GameFont.AssetPath + ".asset";
    private const string FontFilePath = "Assets/Resources/" + GameFont.SourcePath + ".ttf";
    private const string CharsPath = "Assets/Scripts/Editor/GameFontChars.txt";

    private const int PointSize = 40;   // 글자 하나를 굽는 크기 (작을수록 파일이 작아짐)
    private const int Padding = 5;      // PointSize의 1/8 정도
    private const int AtlasSize = 2048; // 다 안 들어가면 텍스처가 자동으로 하나 더 생김

    [MenuItem("ProjectJ/게임 폰트 Static으로 굽기")]
    private static void Bake()
    {
        TMP_FontAsset fontAsset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
        TextAsset chars = AssetDatabase.LoadAssetAtPath<TextAsset>(CharsPath);

        if (fontAsset == null || chars == null)
        {
            Debug.LogWarning($"[폰트] {FontAssetPath} 또는 {CharsPath} 가 없음");
            return;
        }

        // ttf 파일 경로로 직접 불러오기
        // (Static 에셋은 원본 ttf 연결이 비어 있고, Font 에셋으로 불러오면 윈도우 기본 폰트가 잡히는 경우가 있었음)
        string ttfPath = System.IO.Path.GetFullPath(FontFilePath);
        FontEngine.InitializeFontEngine();
        FontEngineError error = FontEngine.LoadFontFace(ttfPath, PointSize);
        FaceInfo face = FontEngine.GetFaceInfo();

        if (error != FontEngineError.Success || !face.familyName.Contains("Kyobo"))
        {
            Debug.LogWarning($"[폰트] 교보 폰트를 못 불러옴 ({error}, {face.familyName}). 아무것도 안 바꿈");
            return;
        }

        // 굽는 설정 바꾸기 (인스펙터 Generation Settings 값)
        SerializedObject so = new SerializedObject(fontAsset);
        so.FindProperty("m_AtlasWidth").intValue = AtlasSize;
        so.FindProperty("m_AtlasHeight").intValue = AtlasSize;
        so.FindProperty("m_AtlasPadding").intValue = Padding;
        so.FindProperty("m_IsMultiAtlasTexturesEnabled").boolValue = true;
        so.FindProperty("m_SourceFontFile").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Font>(FontFilePath); // Static이라 비어 있던 원본 ttf 다시 연결
        so.ApplyModifiedProperties();

        // 굽는 동안은 Dynamic이어야 글자가 추가됨
        fontAsset.atlasPopulationMode = AtlasPopulationMode.Dynamic;

        if (fontAsset.sourceFontFile == null)
        {
            Debug.LogWarning("[폰트] 폰트 에셋에 원본 ttf 연결이 없음");
            return;
        }

        // 크기 바뀐 기준으로 폰트 정보 넣기 (인스펙터 Apply 버튼이 하는 것과 같음)
        fontAsset.faceInfo = face;

        Material mat = fontAsset.material;
        mat.SetFloat(ShaderUtilities.ID_TextureWidth, AtlasSize);
        mat.SetFloat(ShaderUtilities.ID_TextureHeight, AtlasSize);
        if (mat.HasProperty(ShaderUtilities.ID_GradientScale))
        {
            mat.SetFloat(ShaderUtilities.ID_GradientScale, Padding + 1);
        }

        // 기존 글자 지우고 목록 글자 전부 굽기
        fontAsset.ClearFontAssetData(true);
        fontAsset.TryAddCharacters(chars.text.Replace("\n", "").Replace("\r", ""), out string missing);

        // 고정
        fontAsset.atlasPopulationMode = AtlasPopulationMode.Static;

        EditorUtility.SetDirty(fontAsset);
        EditorUtility.SetDirty(mat);
        foreach (Texture2D tex in fontAsset.atlasTextures)
        {
            EditorUtility.SetDirty(tex);
        }
        AssetDatabase.SaveAssets();

        Debug.Log($"[폰트] Static으로 굽기 완료: {fontAsset.faceInfo.familyName} {fontAsset.faceInfo.pointSize}pt, 글자 {fontAsset.characterTable.Count}개, 텍스처 {fontAsset.atlasTextures.Length}장");
        if (!string.IsNullOrEmpty(missing))
        {
            Debug.Log($"[폰트] 폰트 파일에 없어서 못 구운 글자 {missing.Length}개: {missing}");
        }
    }
}
