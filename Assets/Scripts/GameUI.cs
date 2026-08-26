using UnityEngine;
using UnityEngine.SceneManagement;

public class GameUI : MonoBehaviour
{
   public void ReturnToDualSenseTester()
    {
        SceneManager.LoadScene("DualSenseTester");
    }
}
