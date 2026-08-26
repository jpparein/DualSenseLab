using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SplashScreen : MonoBehaviour
{
    IEnumerator Start()
    {
        yield return new WaitForSeconds(4f);
        SceneManager.LoadScene("DualSenseTester");
    }
}
