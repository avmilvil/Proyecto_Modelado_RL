# Proyecto_Modelado_RL

Simulación en **Unity 6** de un robot móvil autónomo de tipo diferencial para el transporte de medicamentos entre farmacia y consultas hospitalarias mediante **Reinforcement Learning (RL)** con **Unity ML-Agents**, combinada con una máquina de estados para gestionar el flujo de reparto y la validación por PIN.

---

## ¿Qué se ha implementado?

* **Entorno hospitalario en Unity 6:** escenario interior construido con ProBuilder que incluye zona base, pasillos, áreas de farmacia asociadas a medicamentos y zonas de consulta.
* **Control de reparto y máquina de estados:** coordinación del ciclo completo de entrega (`AtBase`, `GoingToPharmacy`, `PickingUpMedication`, `GoingToConsultation`, `WaitingForPin`, `DeliveringMedication` y `ReturningToBase`) mediante `DeliveryController` y `DeliveryStateMachine`, incluyendo validación por PIN y gestión de ruta de regreso (con punto intermedio en pasillo cuando aplica).
* **Agente de navegación con RL:** controlador y sensores (`RobotAgent` / `RobotSensor`) entrenados con ML-Agents para navegar entre puntos evitando obstáculos.
* **Interfaz y control de cámaras:** interfaz táctil en *World Space* vinculada al robot para operar el reparto y alternar vistas durante la ejecución.

---

## Cómo ejecutar la simulación

1. Abre **Unity Hub** y añade o selecciona la carpeta del proyecto (`Proyecto_Modelado_RL`).
2. Ábrelo con la versión de **Unity 6** instalada en tu equipo (comprueba `ProjectSettings/ProjectVersion.txt` si Unity Hub te pide elegir versión).
3. En la ventana **Project**, ve a `Assets/Scenes/` y haz doble clic en **`0.unity`** (es la escena principal y completa de la simulación; `1.unity` y `SampleScene.unity` corresponden a pruebas o escenas secundarias).
4. Pulsa **Play** para iniciar la simulación.

---

## Funcionamiento y comportamiento esperado

* **Flujo completo de misión:** el robot avanza desde la base hacia la farmacia asignada, realiza la recogida, se dirige a la consulta correspondiente, espera y valida el PIN de entrega, completa la entrega y regresa hacia la base
* **PIN de validación por consulta:**
  * **Consulta inferior (`consultation1Target`):** PIN `2413`
  * **Consulta superior (`consultation2Target`):** PIN `6453`
* **Comportamiento en navegación:** la política entrenada resuelve el desplazamiento entre zonas, aunque al tratarse de un enfoque reactivo basado en RL (sin planificador global), las trayectorias y maniobras pueden variar según la posición/orientación con la que se reanuda tras pausas o al volver a la base, así como al pasar cerca de paredes, muebles, puertas o zonas estrechas

---

## Controles de cámara

Durante la ejecución en Unity:
* **Tecla `Q`:** cambiar a la vista de la **cámara principal** (*Main Camera*).
* **Tecla `E`:** cambiar a la vista de la **cámara del robot**.

---

## Estructura del repositorio y notas técnicas

* `Assets/`: scripts en C#, escenas de Unity, materiales, recursos y modelos entrenados (`.onnx`) en `Assets/IA_Models/`.
* `Packages/` y `ProjectSettings/`: dependencias y configuración del proyecto en Unity.
* Archivos de configuración `.yaml` (`robot_config.yaml` / `config/config/robot_config.yaml`).
* Por configuración de `.gitignore`, carpetas temporales/generadas como `Library/`, `Temp/`, `Logs/` y el historial completo de entrenamientos (`results/`) quedan excluidas del repositorio remoto.