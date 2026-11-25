using UnityEngine;

public class RockSpawner : MonoBehaviour
{
    [SerializeField] private GameObject rock;
    [SerializeField] private GameObject rock2;
    [SerializeField] private GameObject tallRock;
    

    float timerRock = 0f;
    float timerRock2 = 0f;
    float timerTallRock = 0f;
    [SerializeField] private float spawnTimeRock = 5f;
    [SerializeField] private float spawnTimeRock2 = 6f;
    [SerializeField] private float spawnTimeTallRock = 7f;

    private Vector3 spawnPosition = new Vector3(0f, 0.5f, 50);

    // Update is called once per frame
    void Update()
    {
        if (timerRock <= 0f)
        {
            timerRock = spawnTimeRock;

            float xPosiotion = Random.Range(-10f, 10f);
            spawnPosition.x = xPosiotion;
            Instantiate(rock, spawnPosition, transform.rotation);

        }
        else
        {
            timerRock -= Time.deltaTime;
        }


        if (timerRock2 <= 0f)
        {
            timerRock2 = spawnTimeRock2;

            float xPosiotion = Random.Range(-10f, 10f);
            spawnPosition.x = xPosiotion;
            Instantiate(rock2, spawnPosition, transform.rotation);

        }
        else
        {
            timerRock2 -= Time.deltaTime;
        }


        if (timerTallRock <= 0f)
        {
            timerTallRock = spawnTimeTallRock;

            float xPosiotion = Random.Range(-10f, 10f);
            spawnPosition.x = xPosiotion;
            Instantiate(tallRock, spawnPosition, transform.rotation);

        }
        else
        {
            timerTallRock -= Time.deltaTime;
        }
    }
}
