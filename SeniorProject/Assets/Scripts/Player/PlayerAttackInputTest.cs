using UnityEngine;

[RequireComponent(typeof(PlayerInputHandler))]
public class PlayerAttackInputTest : MonoBehaviour
{
    private PlayerInputHandler inputHandler;

    private void Awake()
    {
        inputHandler = GetComponent<PlayerInputHandler>();
    }

    private void Update()
    {
        if (inputHandler.AttackPressed)
        {
            Debug.Log("ATTACK INPUT DETECTED");
        }
    }
}