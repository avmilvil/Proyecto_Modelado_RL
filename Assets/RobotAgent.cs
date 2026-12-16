using System;
using UnityEngine;
using Unity.MLAgents;
using Unity.MLAgents.Sensors;
using Unity.MLAgents.Actuators;

public class RobotAgent : Agent
{
    [Header("Referencias del Entorno")]
    [SerializeField] private Transform targetTransform;
    [SerializeField] private Transform[] spawnPoints;
    [SerializeField] private Transform[] targetSpawnPoints;

    [Header("Parámetros Cinemáticos")]
    [SerializeField] private float maxLinearVelocity = 2.0f;
    [SerializeField] private float maxAngularVelocity = 120.0f;

    [Header("Control de Misión y Pausa")]
    [SerializeField] private bool missionMode = true;
    [SerializeField] private bool movementPaused = true;

    public event Action OnMissionTargetReached;
    public event Action OnObstacleCollision;

    private Rigidbody rb;
    private Vector3 initialPosition;
    private Quaternion initialRotation;
    private float previousDistanceToTarget;
    private float lastHitTime = 0f;
    private float lastCollisionTime = 0f;

    public bool MissionMode => missionMode;
    public bool MovementPaused => movementPaused;

    public override void Initialize()
    {
        rb = GetComponent<Rigidbody>();
        initialPosition = transform.localPosition;
        initialRotation = transform.localRotation;

        if (missionMode)
        {
            MaxStep = 0;
        }
        else
        {
            movementPaused = false;
        }

        if (movementPaused && rb != null)
        {
            rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
            rb.angularVelocity = Vector3.zero;
        }
    }

    public void SetMissionMode(bool enabled)
    {
        missionMode = enabled;
        MaxStep = missionMode ? 0 : MaxStep;
        if (!missionMode)
        {
            movementPaused = false;
        }
    }

    public void SetMovementPaused(bool paused)
    {
        movementPaused = paused;
        if (paused && rb != null)
        {
            rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
            rb.angularVelocity = Vector3.zero;
        }
    }

    public void AlignToBaseForward()
    {
        transform.localRotation = initialRotation;
        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }
    }

    public void SetMissionDestination(Vector3 worldDestination, bool resetDistanceBaseline = true)
    {
        if (targetTransform != null)
        {
            targetTransform.position = new Vector3(worldDestination.x, targetTransform.position.y, worldDestination.z);
            if (resetDistanceBaseline)
            {
                previousDistanceToTarget = Vector3.Distance(transform.position, targetTransform.position);
            }
        }
    }

    public override void OnEpisodeBegin()
    {
        // Reinicia velocidades antes de colocar el agente
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        // En modo misión el flujo de destinos lo controla DeliveryController
        if (missionMode)
        {
            previousDistanceToTarget = Vector3.Distance(transform.position, targetTransform.position);
            return;
        }

        movementPaused = false;

        if (spawnPoints != null && spawnPoints.Length > 0 && targetSpawnPoints != null && targetSpawnPoints.Length > 0)
        {
            int robotIdx = UnityEngine.Random.Range(0, spawnPoints.Length);
            int targetIdx = UnityEngine.Random.Range(0, targetSpawnPoints.Length);

            transform.position = spawnPoints[robotIdx].position;
            transform.rotation = spawnPoints[robotIdx].rotation;
            targetTransform.position = targetSpawnPoints[targetIdx].position;
        }
        else
        {
            transform.localPosition = initialPosition;
            transform.localRotation = initialRotation;
        }

        previousDistanceToTarget = Vector3.Distance(transform.position, targetTransform.position);
    }

    public override void CollectObservations(VectorSensor sensor)
    {
        // Dirección normalizada y distancia al objetivo actual
        Vector3 dirToTarget = (targetTransform.position - transform.position).normalized;
        sensor.AddObservation(transform.InverseTransformDirection(dirToTarget));
        sensor.AddObservation(Vector3.Distance(transform.position, targetTransform.position));

        // Velocidad lineal local y giro en Y
        sensor.AddObservation(transform.InverseTransformDirection(rb.linearVelocity));
        sensor.AddObservation(rb.angularVelocity.y);
    }

    public override void OnActionReceived(ActionBuffers actions)
    {
        if (movementPaused)
        {
            rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
            rb.angularVelocity = Vector3.zero;
            return;
        }

        float forwardAction = Mathf.Clamp(actions.ContinuousActions[0], -1f, 1f);
        float turnAction = Mathf.Clamp(actions.ContinuousActions[1], -1f, 1f);

        // Avance y giro en el plano horizontal
        transform.Rotate(Vector3.up * (turnAction * maxAngularVelocity * Time.fixedDeltaTime));

        Vector3 moveDirection = transform.forward * (forwardAction * maxLinearVelocity);
        rb.linearVelocity = new Vector3(moveDirection.x, rb.linearVelocity.y, moveDirection.z);

        // Recompensa por acercarse al objetivo y pequeña penalización por paso
        float currentDistance = Vector3.Distance(transform.position, targetTransform.position);
        float distanceDelta = previousDistanceToTarget - currentDistance;

        AddReward(distanceDelta * 2.0f);
        AddReward(-0.005f);

        previousDistanceToTarget = currentDistance;

        // Mantiene la inclinación bloqueada en X y Z
        Vector3 rotacionActual = transform.localEulerAngles;
        transform.localEulerAngles = new Vector3(0f, rotacionActual.y, 0f);
    }

    public override void Heuristic(in ActionBuffers actionsOut)
    {
        var continuousActions = actionsOut.ContinuousActions;

        float vertical = 0f;
        float horizontal = 0f;

        if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) vertical = 1f;
        if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) vertical = -1f;
        if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) horizontal = 1f;
        if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) horizontal = -1f;

        if (vertical == 0f) vertical = Input.GetAxis("Vertical");
        if (horizontal == 0f) horizontal = Input.GetAxis("Horizontal");

        continuousActions[0] = vertical;
        continuousActions[1] = horizontal;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Target") && Time.time - lastHitTime > 0.5f)
        {
            lastHitTime = Time.time;

            if (missionMode)
            {
                OnMissionTargetReached?.Invoke();
                return;
            }

            AddReward(10f);
            EndEpisode();
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("Wall") || collision.gameObject.CompareTag("Obstacle"))
        {
            if (Time.time - lastCollisionTime > 0.5f)
            {
                lastCollisionTime = Time.time;
                AddReward(-2.0f);
                OnObstacleCollision?.Invoke();
            }

            if (missionMode)
            {
                return;
            }

            EndEpisode();
        }
    }
}