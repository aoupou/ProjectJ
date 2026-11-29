using System.Collections.Generic;
using UnityEngine;

internal sealed class MapObjects
{
    private readonly List<(Vector2Int Tile, GameObject View, int Heal)> apples = new();

    public bool HasApple(Vector2Int tile) => apples.Exists(apple => apple.Tile == tile);

    public void AddApple(Vector2Int tile, GameObject view, int healAmount)
    {
        apples.Add((tile, view, Mathf.Max(0, healAmount)));
    }

    public bool TryCollectApple(Vector2Int tile, out int healAmount)
    {
        healAmount = 0;
        int index = apples.FindIndex(apple => apple.Tile == tile);
        if (index < 0)
            return false;

        var apple = apples[index];
        apples.RemoveAt(index);
        Object.Destroy(apple.View);
        healAmount = apple.Heal;
        return true;
    }
}
