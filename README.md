# Proyecto_Modelado_RL

Simulación en **Unity 6.6 (`6000.6.8f1`)** de un robot móvil autónomo de tipo diferencial para el transporte de medicamentos entre farmacia y consultas hospitalarias mediante **Reinforcement Learning (RL)** con **Unity ML-Agents**, combinada con una máquina de estados para gestionar el flujo de reparto y la validación por PIN.

---

## ¿Qué se ha implementado?

* **Entorno hospitalario en Unity:** escenario interior construido con ProBuilder que incluye zona base, pasillos, áreas de farmacia asociadas a medicamentos y zonas de consulta.
* **Control de reparto y máquina de estados:** coordinación del ciclo completo de entrega (`AtBase`, `GoingToPharmacy`, `PickingUpMedication`, `GoingToConsultation`, `WaitingForPin`, `DeliveringMedication` y `ReturningToBase`) mediante `DeliveryController` y `DeliveryStateMachine`, incluyendo validación por PIN, gestión de ruta de regreso (con punto intermedio en pasillo cuando aplica), *timeout* de misión y aborto manual.
* **Agente de navegación con RL:** controlador (`RobotAgent`) con `Ray Perception Sensor 3D` y `Decision Requester` entrenado mediante PPO en ML-Agents para navegar hacia objetivos evitando obstáculos fijos.
* **Registro de métricas e interfaz:** registro automático de resultados de misión mediante `MissionMetricsLogger`, cambio de cámaras con `CameraSwitcher` e interfaz vinculada al reparto y la validación por PIN.

---

## Cómo ejecutar la simulación

1. Abre **Unity Hub** y añade o selecciona la carpeta del proyecto (`Proyecto_Modelado_RL`).
2. Ábrelo con **Unity 6.6 (`6000.6.8f1`)** (comprueba `ProjectSettings/ProjectVersion.txt` si Unity Hub te pide elegir versión).
3. En la ventana **Project**, ve a `Assets/Scenes/` y haz doble clic en **`0.unity`** (es la escena principal y completa de la simulación; `1.unity` y `SampleScene.unity` corresponden a pruebas o escenas secundarias).
4. Pulsa **Play** para iniciar la simulación.

---

## Funcionamiento y comportamiento esperado

* **Flujo completo de misión:** el robot avanza desde la base hacia la farmacia asignada, realiza la recogida, se dirige a la consulta correspondiente, espera y valida el PIN de entrega, completa la entrega y regresa hacia la base.
* **PIN de validación por consulta:**
  * **Consulta 1 (`consultation1Target`):** PIN `2413`
  * **Consulta 2 (`consultation2Target`):** PIN `6453`
* **Supervisión y aborto:** las misiones disponen de un límite de tiempo configurable (*timeout*, 120 s por defecto) y posibilidad de aborto manual con la tecla `F9` si está activado en `DeliveryController`.
* **Comportamiento en navegación:** la política entrenada resuelve el desplazamiento entre zonas, aunque al tratarse de un enfoque reactivo basado en RL (sin planificador global), las trayectorias y maniobras pueden variar según la posición y orientación al reanudar tras pausas o al volver a la base, así como al pasar cerca de paredes, muebles, puertas o zonas estrechas.

---

## Controles de cámara

Durante la ejecución en Unity:
* **Tecla `Q`:** cambiar a la vista de la **cámara principal** (*Main Camera*).
* **Tecla `E`:** cambiar a la vista de la **cámara del robot**.

---

## Estructura del repositorio y notas técnicas

* `Assets/`: scripts en C#, escenas de Unity, materiales, recursos y modelos entrenados (`.onnx`) en `Assets/IA_Models/`.
* `Packages/` y `ProjectSettings/`: dependencias y configuración del proyecto en Unity.
* Archivos de configuración `.yaml` para el entrenamiento con ML-Agents.
* Por configuración de `.gitignore`, carpetas temporales o generadas como `Library/`, `Temp/`, `Logs/` y el historial completo de entrenamientos (`results/`) quedan excluidas del repositorio remoto.