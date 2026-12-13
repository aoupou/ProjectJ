using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

public class DragIMG : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler

{
    [SerializeField] private Button enter;
    [SerializeField] private Image image;
    [SerializeField] private RectTransform targetArea;
    [SerializeField] private GoToSTG Stg;
    [SerializeField] private IMGSTG stg;
    [SerializeField] private UI_tojo UI;
    [SerializeField] private DragIMG[] otherImages;
    [SerializeField] private TMP_Text StgN;
    [SerializeField] private TMP_Text StgN_Off;
    [Header("이미지 변경")]
    [SerializeField] private Sprite placedSprite; // 영역에 놓였을 때 이미지
    private Image uiImage;
    private Sprite originalSprite; // 원래 이미지

    private RectTransform imageRect;
    private Vector2 originalPosition;
    private Vector2 dragStartPosition;
    
    private void Start()
    {
        enter.interactable = false;
        Color color = image.color;
        color.a = 0.5f;
        image.color = color;
    }

    public enum IMGSTG // 이미지가 몇 스테이지로 가는 이미지인지 인스펙터에서 설정
    {
        defalt = 0,
        stg1, 
        stg2, 
        stg3, 
        stg4,
    };
    private void Awake()
    {
        if (!GoToSTG.CanEnterStage((int)stg))
        {
            gameObject.SetActive(false);
            return;
        }

        if (StgN != null)
        {
            StgN.gameObject.SetActive(false);
        }

        imageRect = GetComponent<RectTransform>();
        originalPosition = imageRect.anchoredPosition;

        uiImage = GetComponent<Image>();
        originalSprite = uiImage.sprite;
    }

    public void OnBeginDrag(PointerEventData eventData) // 드래그 시작
    {
        dragStartPosition = imageRect.anchoredPosition;
        GameSound.Play("Paper"); // 쪽지 집는 소리
    }

    public void OnDrag(PointerEventData eventData) // 드래그 중
    {
        if (imageRect.parent is not RectTransform parentRect ||
            !RectTransformUtility.ScreenPointToLocalPointInRectangle(
                parentRect, eventData.position - eventData.delta, eventData.pressEventCamera, out Vector2 previousPoint) ||
            !RectTransformUtility.ScreenPointToLocalPointInRectangle(
                parentRect, eventData.position, eventData.pressEventCamera, out Vector2 currentPoint))
            return;

        imageRect.anchoredPosition += currentPoint - previousPoint;
    }
    public void OnEndDrag(PointerEventData eventData) // 드래그 종료
    {
        RectTransform imageRect = GetComponent<RectTransform>();

        Vector3 imageCenter = imageRect.TransformPoint(imageRect.rect.center);
        Vector2 centerInTarget = targetArea.InverseTransformPoint(imageCenter);

        bool isInside = targetArea.rect.Contains(centerInTarget);
        
        if(isInside)
        {
            OnPlacedTarget();
        }
        else
        {
            imageRect.anchoredPosition = dragStartPosition;
        }
    }
    void OnPlacedTarget()
    {
        Color color = image.color;
        color.a = 1.0f;
        image.color = color;
        enter.interactable = true;
        // 다른 이미지 복구
        foreach (DragIMG other in otherImages)
        {
            if (other != null && other != this && other.gameObject.activeInHierarchy)
            {
                other.imageRect.anchoredPosition = other.originalPosition;
                other.uiImage.sprite = other.originalSprite;
                if (other.StgN != null)
                {
                    other.StgN.gameObject.SetActive(false);
                    other.StgN_Off.gameObject.SetActive(true);
                }
            }
        }
        // 현재 이미지 변경
        if (placedSprite != null)
        {
            uiImage.sprite = placedSprite;
        }
        if(StgN != null)
        {
            StgN.gameObject.SetActive(true);
        }
        STGnSellect();
        StgN_Off.gameObject.SetActive(false);
    }
    void STGnSellect()
    {
        switch (stg)
        {
            case IMGSTG.stg1:
                {
                    Stg.STG1Sellect();
                    UI.StageTo(UI_tojo.Stage_sellect.stage1);
                    break;
                }
            case IMGSTG.stg2:
                {
                    Stg.STG2Sellect();
                    UI.StageTo(UI_tojo.Stage_sellect.stage2);
                    break;
                }
            case IMGSTG.stg3:
                {
                    Stg.STG3Sellect();
                    UI.StageTo(UI_tojo.Stage_sellect.stage3);
                    break;
                }
            case IMGSTG.stg4:
                {
                    Stg.STG4Sellect();
                    UI.StageTo(UI_tojo.Stage_sellect.stage4);
                    break;
                }
        }
    }
}
