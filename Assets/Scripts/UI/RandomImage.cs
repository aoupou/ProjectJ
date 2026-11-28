using System.Collections.Generic;
using UnityEngine;

public class RandomImage : MonoBehaviour
{
    [SerializeField] private List<Sprite> objectSprites = new List<Sprite>();
    int roll = UnityEngine.Random.Range(0, 100);
}
