using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class DeliveryController : MonoBehaviour
{
    [Header("Core Components")]
    [SerializeField] private RobotAgent robotAgent;
    [SerializeField] private DeliveryStateMachine stateMachine;

    [Header("Environment Targets")]
    [SerializeField] private Transform baseSpawnTransform;
    [SerializeField] private Transform paracetamolTarget; // Upper pharmacy
    [SerializeField] private Transform ibuprofenTarget;   // Middle pharmacy
    [SerializeField] private Transform aspirinTarget;     // Lower pharmacy
    [SerializeField] private Transform consultation1Target; // Lower consultation (PIN 2413)
    [SerializeField] private Transform consultation2Target; // Upper consultation (PIN 6453)
    [SerializeField] private Transform hallwayWaypoint;

    [Header("Simulation Durations (seconds)")]
    [SerializeField] private float pickupDuration = 4.0f;
    [SerializeField] private float deliveryDuration = 3.0f;

    [Header("Consultation PINs")]
    [SerializeField] private string consultation1Pin = "2413";
    [SerializeField] private string consultation2Pin = "6453";

    [Header("UI References")]
    [SerializeField] private Text robotStatusText;
    [SerializeField] private Text selectionText;
    [SerializeField] private InputField pinInputField;
    [SerializeField] private Button startDeliveryButton;
    [SerializeField] private Button submitPinButton;
    [SerializeField] private Button[] medicationButtons;

    [Header("Metrics & Timeout")]
    [SerializeField] private MissionMetricsLogger metricsLogger;
    [SerializeField] private float missionTimeoutSeconds = 120f;
    [SerializeField] private KeyCode abortMissionKey = KeyCode.F9;
    [SerializeField] private bool enableStuckAbort = false;

    private string selectedMedication = "";
    private Transform currentPharmacyTarget;
    private Transform currentConsultationTarget;
    private string currentConsultationName = "";
    private bool readyToStart;
    private bool returningViaWaypoint;
    private Coroutine sequenceCoroutine;
    private float currentMissionStartTime = 0f;

    // Deja la UI inicial bloqueada hasta elegir medicamento
    private void Awake()
    {
        if (stateMachine == null)
            stateMachine = GetComponent<DeliveryStateMachine>();

        ResetMissionUi("Seleccione un medicamento...", true);
    }

    // Suscribe eventos del robot y de la máquina de estados
    private void OnEnable()
    {
        if (robotAgent != null) robotAgent.OnMissionTargetReached += HandleTargetReached;
        if (stateMachine != null) stateMachine.OnStateChanged += HandleStateChanged;
        if (metricsLogger != null && robotAgent != null) robotAgent.OnObstacleCollision += metricsLogger.RegisterCollision;
    }

    // Limpia suscripciones al desactivar
    private void OnDisable()
    {
        if (robotAgent != null) robotAgent.OnMissionTargetReached -= HandleTargetReached;
        if (stateMachine != null) stateMachine.OnStateChanged -= HandleStateChanged;
        if (metricsLogger != null) robotAgent.OnObstacleCollision -= metricsLogger.RegisterCollision;
    }

    // Marca el estado inicial en base
    private void Start()
    {
        SetMissionState(DeliveryStateMachine.RobotState.AtBase, "En base. Selecciona un medicamento.");
    }

    private void Update()
    {
        if (!enableStuckAbort || metricsLogger == null || !metricsLogger.IsMissionActive) return;

        if (missionTimeoutSeconds > 0f && (Time.time - currentMissionStartTime) >= missionTimeoutSeconds)
        {
            AbortStuckMission("Timeout");
        }
        else if (Input.GetKeyDown(abortMissionKey))
        {
            AbortStuckMission("Abortada_atascado");
        }
    }

    // Botones de medicamento
    public void SelectParacetamol() => SelectMedication("Paracetamol", paracetamolTarget);
    public void SelectIbuprofen() => SelectMedication("Ibuprofeno", ibuprofenTarget);
    public void SelectAspirin() => SelectMedication("Aspirina", aspirinTarget);

    // Guarda el medicamento elegido y habilita iniciar el reparto
    private void SelectMedication(string medicationName, Transform pharmacyTarget)
    {
        if (stateMachine != null && stateMachine.CurrentState != DeliveryStateMachine.RobotState.AtBase)
            return;

        selectedMedication = medicationName;
        currentPharmacyTarget = pharmacyTarget;
        readyToStart = true;

        if (selectionText != null) selectionText.text = $"Seleccionado: {selectedMedication}";
        if (startDeliveryButton != null) startDeliveryButton.interactable = true;

        SetMissionState(
            DeliveryStateMachine.RobotState.AtBase,
            $"Medicamento elegido: {selectedMedication}. Pulsa Iniciar Reparto."
        );
    }

    // Sortea consulta, bloquea selección y manda el robot a la farmacia
    public void StartDelivery()
    {
        if (!readyToStart || currentPharmacyTarget == null || robotAgent == null)
            return;

        if (sequenceCoroutine != null) StopCoroutine(sequenceCoroutine);

        readyToStart = false;
        bool goToFirst = Random.Range(0, 2) == 0;
        currentConsultationTarget = goToFirst ? consultation1Target : consultation2Target;
        currentConsultationName = goToFirst ? "Consulta 1" : "Consulta 2";
        stateMachine?.PrepareConsultation(goToFirst ? consultation1Pin : consultation2Pin);

        currentMissionStartTime = Time.time;
        metricsLogger?.BeginMission(selectedMedication, currentConsultationName);

        SetMissionControls(medicationsEnabled: false, startEnabled: false, pinEnabled: false, clearPin: true);
        MoveAgentTo(currentPharmacyTarget.position);

        SetMissionState(
            DeliveryStateMachine.RobotState.GoingToPharmacy,
            $"Yendo a farmacia a buscar {selectedMedication}..."
        );
    }

    // Avanza el flujo según en qué tramo estaba cuando llegó al objetivo
    private void HandleTargetReached()
    {
        if (!enabled || stateMachine == null) return;

        switch (stateMachine.CurrentState)
        {
            case DeliveryStateMachine.RobotState.GoingToPharmacy:
                sequenceCoroutine = StartCoroutine(PickupSequence());
                break;

            case DeliveryStateMachine.RobotState.GoingToConsultation:
                robotAgent.SetMovementPaused(true);
                SetMissionControls(medicationsEnabled: false, startEnabled: false, pinEnabled: true, clearPin: false);
                SetMissionState(
                    DeliveryStateMachine.RobotState.WaitingForPin,
                    $"En {currentConsultationName}.\nIntroduce el PIN y pulsa Enviar PIN."
                );
                break;

            case DeliveryStateMachine.RobotState.ReturningToBase:
                if (returningViaWaypoint && baseSpawnTransform != null)
                {
                    returningViaWaypoint = false;
                    MoveAgentTo(baseSpawnTransform.position);
                    break;
                }
                
                FinishAtBase("En base. Listo para un nuevo pedido.");
                break;
        }
    }

    // Simula la recogida en farmacia y pone rumbo a la consulta
    private IEnumerator PickupSequence()
    {
        robotAgent.SetMovementPaused(true);
        SetMissionState(
            DeliveryStateMachine.RobotState.PickingUpMedication,
            $"Recogiendo {selectedMedication} en farmacia ({pickupDuration:F0}s)..."
        );

        yield return new WaitForSeconds(pickupDuration);

        if (currentConsultationTarget != null)
        {
            MoveAgentTo(currentConsultationTarget.position);
            SetMissionState(
                DeliveryStateMachine.RobotState.GoingToConsultation,
                $"{selectedMedication} recogido. Yendo a {currentConsultationName}..."
            );
        }
    }

    // Comprueba el PIN introducido en la consulta
    public void SubmitPin()
    {
        if (stateMachine == null || stateMachine.CurrentState != DeliveryStateMachine.RobotState.WaitingForPin || pinInputField == null)
            return;

        string enteredPin = pinInputField.text;
        if (stateMachine.ValidatePin(enteredPin))
        {
            SetMissionControls(medicationsEnabled: false, startEnabled: false, pinEnabled: false, clearPin: false);
            sequenceCoroutine = StartCoroutine(DeliveryAndReturnSequence());
        }
        else
        {
            SetMissionState(
                DeliveryStateMachine.RobotState.WaitingForPin,
                $"PIN incorrecto ('{enteredPin.Trim()}').\nRevisa el PIN de {currentConsultationName}."
            );
        }
    }

    // Entrega el pedido y devuelve el robot a la base
    private IEnumerator DeliveryAndReturnSequence()
    {
        SetMissionState(
            DeliveryStateMachine.RobotState.DeliveringMedication,
            $"PIN validado. Entregando {selectedMedication}\nen {currentConsultationName} ({deliveryDuration:F0}s)..."
        );

        yield return new WaitForSeconds(deliveryDuration);

        if (baseSpawnTransform != null)
        {
            if (currentConsultationTarget == consultation2Target && hallwayWaypoint != null)
            {
                returningViaWaypoint = true;
                MoveAgentTo(hallwayWaypoint.position);
            }
            else
            {
                returningViaWaypoint = false;
                MoveAgentTo(baseSpawnTransform.position);
            }

            SetMissionState(
                DeliveryStateMachine.RobotState.ReturningToBase,
                "Entrega realizada. Volviendo a la base..."
            );
        }
        else
        {
            returningViaWaypoint = false;
            FinishAtBase("Entrega realizada. Selecciona un medicamento.");
        }
    }

    // Deja el robot alineado en base y listo para otro pedido
    private void FinishAtBase(string statusDetail)
    {
        robotAgent.SetMovementPaused(true);
        robotAgent.AlignToBaseForward();
        metricsLogger?.CompleteMission(true, "Llegada a base");
        ResetMissionUi("Seleccione un medicamento...", true);
        SetMissionState(DeliveryStateMachine.RobotState.AtBase, statusDetail);
    }

    // Corta una misión atascada, devuelve el robot a base y registra el fallo
    private void AbortStuckMission(string reason)
    {
        if (sequenceCoroutine != null)
        {
            StopCoroutine(sequenceCoroutine);
            sequenceCoroutine = null;
        }

        returningViaWaypoint = false;
        robotAgent.SetMovementPaused(true);

        if (baseSpawnTransform != null && robotAgent != null)
        {
            robotAgent.transform.position = baseSpawnTransform.position;
            robotAgent.AlignToBaseForward();
        }

        metricsLogger?.CompleteMission(false, reason);
        ResetMissionUi("Misión fallida. Selecciona un medicamento...", true);
        SetMissionState(
            DeliveryStateMachine.RobotState.AtBase,
            $"Misión registrada como fallida ({reason}). Robot devuelto a base."
        );
    }

    // Reinicia selección y controles al estado base
    private void ResetMissionUi(string selectionLabel, bool medicationsEnabled)
    {
        selectedMedication = "";
        if (selectionText != null) selectionText.text = selectionLabel;
        SetMissionControls(medicationsEnabled: medicationsEnabled, startEnabled: false, pinEnabled: false, clearPin: true);
    }

    // Activa o desactiva botones y campo de PIN en bloque
    private void SetMissionControls(bool medicationsEnabled, bool startEnabled, bool pinEnabled, bool clearPin)
    {
        if (medicationButtons != null)
        {
            foreach (Button b in medicationButtons)
                if (b != null) b.interactable = medicationsEnabled;
        }

        if (startDeliveryButton != null) startDeliveryButton.interactable = startEnabled;
        if (submitPinButton != null) submitPinButton.interactable = pinEnabled;

        if (pinInputField != null)
        {
            if (clearPin) pinInputField.text = "";
            pinInputField.interactable = pinEnabled;
        }
    }

    // Activa modo misión y envía el agente hacia un destino
    private void MoveAgentTo(Vector3 destination)
    {
        robotAgent.SetMissionMode(true);
        robotAgent.SetMovementPaused(false);
        robotAgent.SetMissionDestination(destination);
    }

    // Actualiza el estado en la máquina o directamente en UI
    private void SetMissionState(DeliveryStateMachine.RobotState state, string detail)
    {
        if (stateMachine != null)
            stateMachine.SetState(state, detail);
        else
            HandleStateChanged(state, detail);
    }

    // Refresca el texto de estado en pantalla y en consola
    private void HandleStateChanged(DeliveryStateMachine.RobotState state, string detail)
    {
        string text = string.IsNullOrEmpty(detail) ? state.ToString() : $"{state}: {detail}";
        if (robotStatusText != null) robotStatusText.text = text;
        Debug.Log($"[Robot State] {text}");
    }
}