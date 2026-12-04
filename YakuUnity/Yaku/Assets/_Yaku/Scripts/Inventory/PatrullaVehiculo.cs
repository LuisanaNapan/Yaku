using System.Collections;
using UnityEngine;

public class PatrullaVehiculo : MonoBehaviour
{
    [Header("Movimiento")]
    [Tooltip("Velocidad a la que avanza el vehículo")]
    public float velocidadAvance = 3f;
    [Tooltip("Distancia en metros antes de dar la vuelta")]
    public float distanciaTramo = 10f;

    [Header("Giro")]
    [Tooltip("Velocidad a la que rota (grados por segundo)")]
    public float velocidadGiro = 90f;
    [Tooltip("Grados que gira al llegar al final (180 = media vuelta, 90 = circuito cuadrado)")]
    public float anguloGiro = 180f;
    [Tooltip("Pequeña pausa antes y después de girar")]
    public float pausa = 0.5f;

    [Header("Ajuste de Modelo 3D")]
    [Tooltip("Si avanza de costado o hacia atrás, cambia este eje en el Inspector")]
    public Vector3 ejeFrontal = Vector3.forward;

    private void Start()
    {
        StartCoroutine(CicloPatrulla());
    }

    private IEnumerator CicloPatrulla()
    {
        while (true)
        {
            // 1. Avanzar hasta cubrir la distancia del tramo
            float distanciaRecorrida = 0f;
            while (distanciaRecorrida < distanciaTramo)
            {
                float paso = velocidadAvance * Time.deltaTime;
                transform.Translate(ejeFrontal.normalized * paso, Space.Self);
                distanciaRecorrida += paso;
                yield return null;
            }

            yield return new WaitForSeconds(pausa);

            // 2. Dar la vuelta suavemente
            float rotacionAcumulada = 0f;
            float objetivoRotacion = Mathf.Abs(anguloGiro);
            float direccion = Mathf.Sign(anguloGiro);

            while (rotacionAcumulada < objetivoRotacion)
            {
                float pasoGiro = velocidadGiro * Time.deltaTime;
                if (rotacionAcumulada + pasoGiro > objetivoRotacion)
                {
                    pasoGiro = objetivoRotacion - rotacionAcumulada;
                }

                transform.Rotate(0f, pasoGiro * direccion, 0f, Space.Self);
                rotacionAcumulada += pasoGiro;
                yield return null;
            }

            yield return new WaitForSeconds(pausa);
        }
    }

    // Dibuja una línea amarilla en la vista Scene para ver hasta dónde llegará
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Vector3 inicio = transform.position + Vector3.up * 0.5f;
        Vector3 destino = inicio + transform.TransformDirection(ejeFrontal.normalized) * distanciaTramo;
        Gizmos.DrawLine(inicio, destino);
        Gizmos.DrawSphere(destino, 0.3f);
    }
}