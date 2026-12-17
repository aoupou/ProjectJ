// 애니메이션 하나: 그림들 + 초당 몇 장 + 반복할지

using UnityEngine;

[CreateAssetMenu(
    fileName = "SpriteAnimationData",
    menuName = "Animation/Sprite Animation Data"
)]
public class SpriteAnimationData : ScriptableObject
{
    public Sprite[] sprites;

    public float framesPerSecond = 12f;

    public bool loop = true;
}