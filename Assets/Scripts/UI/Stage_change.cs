// 버튼이나 Battle이 지정한 목적지를 씬 이름으로 바꿔 이동한다. 버튼의 진입점은 ChangeStage다.

using UnityEngine;
using UnityEngine.SceneManagement;

public class Stage_change : MonoBehaviour
{
    [SerializeField] private Stg stg_num;

    // 씬이 숫자를 저장하므로 기존 번호는 유지한다. 1~4번 개별 전투 씬은 GoToSTG와 SampleScene으로 통합됐다.
    public enum Stg
    {
        title = 0,
        stg_changer = 5,
        shop = 6,
        stg_CLR = 7,
        Game_Over = 8,
        Forge = 9,
        Nooooo = 14,
        Quit = 15,
        Sample = 16
    }

    public void ChangeStageTo(Stg destination)
    {
        stg_num = destination;
        ChangeStage();
    }

    // 버튼은 인스펙터에 저장한 목적지를 쓰고, 전투 결과는 ChangeStageTo가 지정한 목적지를 쓴다.
    public void ChangeStage()
    {
        switch (stg_num)
        {
            case Stg.title:
                SceneManager.LoadScene("Title");
                break;
            case Stg.stg_changer:
                if (SceneManager.GetActiveScene().name == "Title")
                    ComicPlayer.Play("Start", "stage_choice");
                else
                    SceneManager.LoadScene("stage_choice");
                break;
            case Stg.shop:
                SceneManager.LoadScene("shop");
                break;
            case Stg.stg_CLR:
                SceneManager.LoadScene("stg_CLR");
                break;
            case Stg.Game_Over:
                SceneManager.LoadScene("Game_Over");
                break;
            case Stg.Forge:
                SceneManager.LoadScene("Forge");
                break;
            case Stg.Quit:
                Application.Quit();
                break;
            case Stg.Sample:
                SceneManager.LoadScene("SampleScene");
                break;
        }
    }
}
