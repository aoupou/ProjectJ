// Start에서 인스펙터에 지정한 스테이지 번호를 표시한다. 보상 계산은 ClearManager에서 한다.

using TMPro;
using UnityEngine;

public class clear : MonoBehaviour
{
    [SerializeField] private float current_stage;
    [SerializeField] private TMP_Text clear_text;
    void Start()
    {
        clear_text.text = $"{current_stage} stage clear!!!";
    }

    void Update()
    {
        
    }
}
