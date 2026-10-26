using UnityEngine;
using System.Collections;
using UnityEngine.UI;
using System;

public class DamageOverlayUI : MonoBehaviour
{
    [SerializeField] private Image overlayImage;
    [SerializeField, Range(0f, 1f)] private float maxAlpha = 0.25f;
    [SerializeField] private float flashDuration = 0.2f;

    private Coroutine flashCoroutine;

    private GameObject DamageOverlay;

    private void Awake()
    {
        if (DamageOverlay != null)
        {
            DamageOverlay.SetActive(true);
        }

        if (overlayImage == null)
        {
            overlayImage = GetComponent<Image>();
        }

        if (overlayImage == null)
        {
            Debug.LogError("DamageOverlayUI needs and Image reference.", this);
            enabled = false;
            return;
        }

        SetAlpha(0);
    }

    public void Flash()
    {
        if (overlayImage == null)
            return;

        if (flashCoroutine != null)
            StopCoroutine(flashCoroutine);

        flashCoroutine = StartCoroutine(FlashRoutine());
    }

    private IEnumerator FlashRoutine()
    {
        SetAlpha(maxAlpha);

        yield return new WaitForSeconds(flashDuration);

        SetAlpha(0f);
        flashCoroutine = null;
    }

    private void SetAlpha(float alpha)
    {
        Color color = overlayImage.color;
        color.a = alpha;
        overlayImage.color = color;
    }
}
