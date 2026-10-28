using UnityEngine;

public class CloudMovement : MonoBehaviour {
    [Header("Speed")]
    public float moveSpeed = 2f;
    public float floatSpeed = 2f;
    public float floatAmplitude = 0.5f;

    [Header("Space Limit")]
    private float limitLeft = -6.25f;
    private float limitRight = 6.25f;
    private float limitBottom = -4.5f;
    private float limitTop = 4.5f;

    private int directionX = 1;
    private float randomPhase;
    private float baseY;

    void Start() {
        randomPhase = Random.Range(0f, 10f);
        RespawnCloud(true);
    }

    void Update() {
        transform.Translate(Vector3.right * directionX * moveSpeed * Time.deltaTime, Space.World);

        float floatOffset = Mathf.Sin((Time.time + randomPhase) * floatSpeed) * floatAmplitude;

        float targetY = Mathf.Clamp(baseY + floatOffset, limitBottom, limitTop);

        Vector3 pos = transform.position;
        pos.y = Mathf.Lerp(pos.y, targetY, Time.deltaTime * 5f);
        transform.position = pos;

        float currentWidthOffset = transform.localScale.x * 2.5f;

        if (directionX > 0 && transform.position.x > limitRight + currentWidthOffset) {
            RespawnCloud(false);
        } else if (directionX < 0 && transform.position.x < limitLeft - currentWidthOffset) {
            RespawnCloud(false);
        }
    }

    void RespawnCloud(bool initialSpawn) {
        directionX = Random.Range(0, 2) == 0 ? 1 : -1;

        moveSpeed = Random.Range(0.15f, 0.75f);

        float baseScaleX = 0.2f;
        float baseScaleY = 0.1f;
        float baseScaleZ = 0.1f;

        float scaleMultiplier = Random.Range(0.5f, 3.0f);

        transform.localScale = new Vector3(
            baseScaleX * scaleMultiplier,
            baseScaleY * scaleMultiplier,
            baseScaleZ * scaleMultiplier
        );

        float currentWidthOffset = transform.localScale.x * 2.5f;

        float spawnX;
        if (initialSpawn) {
            spawnX = Random.Range(limitLeft, limitRight);
        } else {
            spawnX = (directionX > 0) ? limitLeft - currentWidthOffset : limitRight + currentWidthOffset;
        }

        baseY = Random.Range(limitBottom, limitTop);
        float spawnY = baseY;

        float spawnZ = Random.Range(0.4f, 0.6f);

        transform.position = new Vector3(spawnX, spawnY, spawnZ);
    }
}