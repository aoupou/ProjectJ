// GameSession이 사용하는 save.json을 읽고 쓴다. SaveData와 SavedItem의 필드 이름은 JSON의 키로 쓰인다.

using UnityEngine;
using System;
using System.IO;
using System.Collections.Generic;

[Serializable]
public struct SavedItem
{
    public string key;
    public int count;
}

[Serializable]
public sealed class SaveData
{
    public int beads;
    public int PlayerMaxHp;
    public int Moverange;
    public int[] upgradeLevels;
    public string[] clearedStageIds;
    public List<SavedItem> inventory;

    // 얕은 복사라서 배열과 목록은 원본과 공유한다. 내용을 바꿀 때는 새 배열이나 목록을 만들어 넣는다.
    public SaveData Copy() => (SaveData)MemberwiseClone();
}

public static class SaveManager 
{

    private static string SavePath =>
        Path.Combine(Application.persistentDataPath, "save.json");

    // 세션에서 처음 데이터를 요청할 때 읽는다. 파일이나 폴더가 없으면 새 데이터로 시작한다.
    public static SaveData Load()
    {
        try
        {
            string json = File.ReadAllText(SavePath);
            SaveData data = JsonUtility.FromJson<SaveData>(json);

            if (data == null || data.beads < 0)
                throw new InvalidDataException("세이브의 비즈 데이터를 읽을 수 없습니다.");

            return data;
        }
        catch (FileNotFoundException)
        {
            // 첫 실행에는 저장 파일이 없으므로 비즈 0개로 시작
            return new SaveData();
        }
        catch (DirectoryNotFoundException)
        {
            return new SaveData();
        }
    }

    // 변경 내용을 임시 파일에 모두 쓴 다음 기존 파일을 교체하거나 새로 만든다.
    public static void Save(SaveData data)
    {
        string path = SavePath;
        string temporaryPath = path + ".tmp";

        Directory.CreateDirectory(Application.persistentDataPath);

        // 임시 파일 쓰기가 끝난 뒤 실제 저장 파일을 교체해요.
        string json = JsonUtility.ToJson(data, prettyPrint: true);
        File.WriteAllText(temporaryPath, json);

        if (File.Exists(path))
            File.Replace(temporaryPath, path, null);
        else
            File.Move(temporaryPath, path);
    }
    
}
