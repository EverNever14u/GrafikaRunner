using UnityEngine;
using UnityEngine.SceneManagement;

public class ScoreManager : MonoBehaviour
{

    public float score;
    [SerializeField] private float endScore = 10000;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        score = 0;
    }

    // Update is called once per frame
    void Update()
    {
        score += Time.deltaTime;
        if (score * 1000 > endScore)
        {
            score = 10;
            PlayerPrefs.SetInt("Wynik gry", (int)(score * 1000));
            SceneManager.LoadScene(5);
        }


        PlayerPrefs.SetInt("Wynik gry", (int) (score * 1000));
        
    }

    void OnGUI()
    {
        GUI.color = Color.green;
        GUI.Label(new Rect(5, 5, 300, 150), "Wynik: " + (int)(score * 1000));
    }
}
