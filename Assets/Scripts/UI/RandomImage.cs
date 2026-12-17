// Start에서 후보 목록 중 하나를 골라 같은 오브젝트의 Image에 표시한다.

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Image))]
public class RandomImage : MonoBehaviour
{
    [SerializeField] private List<Sprite> RandomDoodle = new List<Sprite>();
    private void Start()
    { 
        
        ShowRandomImage();
    }
    private void ShowRandomImage()
    {
        if (RandomDoodle.Count == 0)
        {
            Debug.Log("그림 없음");
            return;
        }
        
        int roll = UnityEngine.Random.Range(0, RandomDoodle.Count);

        GetComponent<Image>().sprite = RandomDoodle[roll];
    }
}
