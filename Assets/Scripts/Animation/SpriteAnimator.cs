// SetState("이름")로 애니메이션 고르면 Update에서 시간 지날 때마다 다음 그림으로 바꿈

using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class SpriteAnimator : MonoBehaviour
{
    [SerializeField] private SpriteAnimationCollection collection;

    private SpriteRenderer spriteRenderer;
    private SpriteAnimationData current;
    private float time;

    public string State { get; private set; }
    public bool IsFinished { get; private set; }

    // 지금 애니메이션 한 번 도는 시간 (초)
    public float Duration
    {
        get
        {
            if (current == null || current.sprites == null)
            {
                return 0f;
            }

            return current.sprites.Length / current.framesPerSecond;
        }
    }

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    private void OnEnable()
    {
        if (collection != null)
        {
            SetState(collection.defaultState, true);
        }
    }

    public void SetCollection(SpriteAnimationCollection animationCollection)
    {
        if (animationCollection == null || animationCollection == collection)
        {
            return;
        }

        collection = animationCollection;
        current = null;
        State = null;
        SetState(collection.defaultState, true);
    }

    // 이름으로 애니메이션 틀기. 같은 거면 이어서 틂 (restart가 true면 처음부터)
    public void SetState(string state, bool restart = false)
    {
        if (!restart && state == State && current != null)
        {
            return;
        }

        SpriteAnimationData next = null;
        if (collection != null)
        {
            next = collection.Get(state);
        }

        if (next == null)
        {
            Debug.LogWarning("[SpriteAnimator] '" + state + "' 애니메이션이 없음", this);
            return;
        }

        State = state;
        current = next;
        time = 0f;
        IsFinished = false;
        Apply();
    }

    // 애니메이션 데이터 직접 넣어서 처음부터 틀기 (콤보용)
    public void Play(SpriteAnimationData anim, string stateName = null)
    {
        if (anim == null)
        {
            return;
        }

        State = stateName;
        current = anim;
        time = 0f;
        IsFinished = false;
        Apply();
    }

    // 이 이름 애니메이션 있는지
    public bool HasState(string state)
    {
        if (collection == null)
        {
            return false;
        }

        return collection.Get(state) != null;
    }

    private void Update()
    {
        if (current == null || IsFinished)
        {
            return;
        }

        time += Time.deltaTime;
        Apply();
    }

    private void Apply()
    {
        Sprite[] frames = current.sprites;
        if (frames == null || frames.Length == 0)
        {
            return;
        }

        int frame = (int)(time * current.framesPerSecond);

        if (current.loop)
        {
            frame = frame % frames.Length; // 반복이면 처음으로 돌아감
        }
        else if (frame >= frames.Length)
        {
            frame = frames.Length - 1; // 반복 아니면 마지막 그림에서 멈춤
            IsFinished = true;
        }

        spriteRenderer.sprite = frames[frame];
    }
}
