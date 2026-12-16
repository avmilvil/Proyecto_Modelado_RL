using System.Globalization;
using System.IO;
using UnityEngine;

public class MissionMetricsLogger : MonoBehaviour
{
    [SerializeField] private string fileName = "evaluacion_misiones.csv";
    [SerializeField] private bool enableMetricsLogging = false;

    private string filePath;
    private int missionCounter = 0;
    private int currentCollisions = 0;
    private float missionStartTime = 0f;
    private bool missionActive = false;
    private string currentMedication = "";
    private string currentConsultation = "";

    public bool IsMissionActive => missionActive;
    public bool IsLoggingEnabled => enableMetricsLogging;

    private void Awake()
    {
        if (!enableMetricsLogging) return;
        string projectRoot = Directory.GetParent(Application.dataPath).FullName;
        string metricsDir = Path.Combine(projectRoot, "Metrics");
        Directory.CreateDirectory(metricsDir);
        filePath = Path.Combine(metricsDir, fileName);

        if (!File.Exists(filePath))
        {
            File.WriteAllText(
                filePath,
                "prueba_id,medicamento,consulta,exito,motivo_fin,duracion_seg,colisiones\n"
            );
        }
    }

    public void BeginMission(string medication, string consultation)
    {
        if (!enableMetricsLogging) return;
        missionCounter++;
        currentMedication = medication;
        currentConsultation = consultation;
        currentCollisions = 0;
        missionStartTime = Time.time;
        missionActive = true;
    }

    public void RegisterCollision()
    {
        if (!enableMetricsLogging) return;
        if (missionActive)
        {
            currentCollisions++;
        }
    }

    public void CompleteMission(bool success, string reason)
    {
        if (!enableMetricsLogging) return;
        if (!missionActive) return;

        missionActive = false;
        float duration = Time.time - missionStartTime;

        string line = string.Format(
            CultureInfo.InvariantCulture,
            "{0},{1},{2},{3},{4},{5:F2},{6}\n",
            missionCounter,
            EscapeCsv(currentMedication),
            EscapeCsv(currentConsultation),
            success ? 1 : 0,
            EscapeCsv(reason),
            duration,
            currentCollisions
        );

        File.AppendAllText(filePath, line);
        Debug.Log($"[Metrics] Prueba #{missionCounter} -> exito={(success ? 1 : 0)} ({reason}), tiempo={duration:F2}s, colisiones={currentCollisions}");
    }

    private string EscapeCsv(string value)
    {
        if (string.IsNullOrEmpty(value)) return "";
        return value.Replace(",", ";");
    }
}