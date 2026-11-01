using UnityEngine;
using System.Collections;

public class UIBumpEffect : MonoBehaviour {
    private Vector3 originalScale;
    public float bumpScale = 1.2f;
    public float duration = 0.15f;

    void Start() {
        originalScale = transform.localScale;
        StartCoroutine(BumpLoopRoutine());
    }

    IEnumerator BumpLoopRoutine() {
        while (true) {
            float elapsed = 0f;
            while (elapsed < duration) {
                float t = elapsed / duration;
                transform.localScale = Vector3.Lerp(originalScale, originalScale * bumpScale, Mathf.Sin(t * Mathf.PI));
                elapsed += Time.deltaTime;
                yield return null;
            }
            transform.localScale = originalScale;
            yield return null;
        }
    }
}