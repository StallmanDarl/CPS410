using UnityEngine;

public class PlayerScore : MonoBehaviour
{
    [Header("Score")]
    [SerializeField] private float currentScore = 0;

    public void UpdateScore(float points)
    {
        currentScore += points;

        Debug.Log("Player Score: " + currentScore);
    }

}
