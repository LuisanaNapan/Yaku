using UnityEngine;

public class FishSwim : MonoBehaviour
{
    [Header("Movimiento")]
    [Tooltip("Velocidad a la que nada el pez")]
    public float speed = 1.5f;
    [Tooltip("Qué tan rápido gira hacia su nuevo destino")]
    public float turnSpeed = 2.5f;

    [Header("Área de nado (radio alrededor de su posición inicial)")]
    public float swimRadiusX = 4f;
    public float swimRadiusZ = 4f;
    [Tooltip("Variación vertical opcional (déjalo en 0 si quieres que mantenga su altura Y)")]
    public float verticalRange = 0.2f;

    [Header("Balanceo al nadar")]
    public float wiggleSpeed = 6f;
    public float wiggleAngle = 8f;

    [Header("Ajuste de orientación del modelo")]
    [Tooltip("Si el pez nada de costado o de reversa, prueba cambiar Y a 90, -90 o 180")]
    public Vector3 modelRotationOffset = Vector3.zero;

    private Vector3 startPos;
    private Vector3 targetPos;
    private float waitTimer;

    void Start()
    {
        startPos = transform.position;
        PickNewTarget();
    }

    void Update()
    {
        if (waitTimer > 0f)
        {
            waitTimer -= Time.deltaTime;
            return;
        }

        Vector3 direction = targetPos - transform.position;
        float distance = direction.magnitude;

        if (distance < 0.25f)
        {
            waitTimer = Random.Range(0.2f, 1.2f);
            PickNewTarget();
            return;
        }

        // Mover hacia el destino
        transform.position = Vector3.MoveTowards(transform.position, targetPos, speed * Time.deltaTime);

        // Rotar suavemente hacia el destino + ligero coleteo
        if (direction.sqrMagnitude > 0.001f)
        {
            Quaternion lookRot = Quaternion.LookRotation(direction.normalized) * Quaternion.Euler(modelRotationOffset);
            float wiggle = Mathf.Sin(Time.time * wiggleSpeed) * wiggleAngle;
            Quaternion wiggleRot = lookRot * Quaternion.Euler(0f, wiggle, 0f);
            transform.rotation = Quaternion.Slerp(transform.rotation, wiggleRot, turnSpeed * Time.deltaTime);
        }
    }

    void PickNewTarget()
    {
        float randomX = startPos.x + Random.Range(-swimRadiusX, swimRadiusX);
        float randomZ = startPos.z + Random.Range(-swimRadiusZ, swimRadiusZ);
        float randomY = startPos.y + Random.Range(-verticalRange, verticalRange);
        targetPos = new Vector3(randomX, randomY, randomZ);
    }

    // Dibuja en el editor el área donde nadará el pez al seleccionarlo
    void OnDrawGizmosSelected()
    {
        Vector3 center = Application.isPlaying ? startPos : transform.position;
        Gizmos.color = new Color(0f, 0.8f, 1f, 0.4f);
        Gizmos.DrawWireCube(center, new Vector3(swimRadiusX * 2f, verticalRange * 2f + 0.1f, swimRadiusZ * 2f));
    }
}