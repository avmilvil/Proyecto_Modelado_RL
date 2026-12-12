using System;
using UnityEngine;

public class DeliveryStateMachine : MonoBehaviour
{
    public enum RobotState
    {
        AtBase,
        GoingToPharmacy,
        PickingUpMedication,
        GoingToConsultation,
        WaitingForPin,
        DeliveringMedication,
        ReturningToBase
    }

    public event Action<RobotState, string> OnStateChanged;

    public RobotState CurrentState { get; private set; } = RobotState.AtBase;
    public string CurrentDetail { get; private set; } = "Esperando selección de medicamento.";

    private string expectedPin = "";

    public void SetState(RobotState newState, string detail = "")
    {
        CurrentState = newState;
        CurrentDetail = detail;
        OnStateChanged?.Invoke(CurrentState, CurrentDetail);
    }

    public void PrepareConsultation(string pin)
    {
        expectedPin = pin;
    }

    public bool ValidatePin(string enteredPin)
    {
        return !string.IsNullOrEmpty(expectedPin) && enteredPin.Trim() == expectedPin;
    }
}