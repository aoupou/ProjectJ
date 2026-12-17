// 시작 위치와 크기를 맞추고, Battle이 요청한 타일 좌표를 플레이어가 서 있을 화면 위치로 바꾼다.

using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using static Battle;

public class Player_SAndP : MonoBehaviour
{
    public Battle battle;
    public Map map;
    [SerializeField] private Vector2 positionInTile = new Vector2(0.5f, 0.5f);
    public float PlayerSize;
    [SerializeField] private AudioClip moveInSound;  // 마법진으로 들어갈 때
    [SerializeField] private AudioClip moveOutSound; // 마법진에서 나올 때
    [SerializeField, Range(0f, 1f)] private float moveVolume = 1f;

    private SpriteAnimator animator;
    private SpriteRenderer spriteRenderer;
    private AudioSource audioSource;

    private bool isMoving;

    private void Awake()
    {
        animator = GetComponent<SpriteAnimator>();
        spriteRenderer = GetComponent<SpriteRenderer>();

        // 씬에 AudioSource가 없어도 동작하도록 없으면 추가
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
            audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;

        SetSize();      // 플레이어 크기 설정
    }

    private void Start()
    {
        animator.SetState("Idle", true);
        SetPosition();  // 플레이어 위치 설정
    }

    private void SetSize()
    {
        transform.localScale = new Vector3(
            map.TileWidthSize * PlayerSize,
            map.TileHeightSize * PlayerSize,
            1
        );
    }

    private void SetPosition()
    {
        if (!map.HasPlayerTile)
        {
            Debug.LogError("Map에 플레이어 시작 타일이 없습니다.");
            return;
        }

        if (!map.TryGetPlayerWorldPosition(out Vector3 worldPosition))
        {
            Debug.LogError("플레이어 타일의 월드 좌표를 가져오지 못했습니다.");
            return;
        }

        transform.position = GetPositionOnTile(worldPosition);
    }

    // 시작 배치와 이동에 같은 Inspector 보정값을 적용합니다.
    public Vector3 GetPositionOnTile(Vector3 tileWorldPosition)
    {
        return tileWorldPosition +
            new Vector3(positionInTile.x, positionInTile.y, 0f);
    }

    // PlayerInput이 액션 이름으로 찾는 진입점이다. 이동 가능 여부와 좌우 반전은 한곳에서 처리한다.
    public void OnMoveUp(InputValue value) => TryMove(Vector2Int.up);
    public void OnMoveDown(InputValue value) => TryMove(Vector2Int.down);
    public void OnMoveLeft(InputValue value) => TryMove(Vector2Int.left);
    public void OnMoveRight(InputValue value) => TryMove(Vector2Int.right);

    // 기존 키보드 경로는 화면상의 위치만 바꾼다. 클릭 이동과 턴 판정은 Battle.MovePlayer에서 처리한다.
    private void TryMove(Vector2Int direction)
    {
        if (battle == null || battle.CurrentStep != Battle_Step.SelectDirection || isMoving)
            return;

        if (direction.x != 0)
            spriteRenderer.flipX = direction.x < 0;

        Vector3 movement = new Vector3(direction.x * map.TileWidthSize, direction.y * map.TileHeightSize, 0f);
        StartCoroutine(Move(movement));
    }

    private IEnumerator Move(Vector3 movement)
    {
        isMoving = true;

        Vector3 targetPosition = transform.position + movement;

        // 마법진 속으로 들어감
        PlaySound(moveInSound);
        yield return PlayOnce("WalkingOff");

        // 이동할 칸으로 순간이동
        transform.position = targetPosition;

        // 마법진 속에서 나옴
        PlaySound(moveOutSound);
        yield return PlayOnce("WalkingOn");

        // 이동 완료 → Idle
        animator.SetState("Idle", true);

        isMoving = false;
    }

    // 효과음 재생 (Inspector에 안 넣었으면 아무것도 안 함)
    private void PlaySound(AudioClip clip)
    {
        if (clip == null)
            return;

        audioSource.PlayOneShot(clip, moveVolume);
    }

    // 애니메이션을 한 번 재생하고 끝날 때까지 기다림
    private IEnumerator PlayOnce(string state)
    {
        animator.SetState(state, true);

        // 컬렉션에 없는 상태면 기다리지 않음
        if (animator.State != state)
            yield break;

        float elapsedTime = 0f;

        // loop가 켜져 있어도 1회 재생 시간이 지나면 끝냄
        while (!animator.IsFinished && elapsedTime < animator.Duration)
        {
            elapsedTime += Time.deltaTime;
            yield return null;
        }
    }
}
