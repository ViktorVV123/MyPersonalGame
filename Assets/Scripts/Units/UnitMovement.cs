using UnityEngine;
using UnityEngine.AI;
using ShatteredDominion.Core;


namespace ShatteredDominion.Units
{
    /// <summary>
    /// Движение юнита по клику мыши.
    /// Использует NavMesh для поиска пути (как в RTS-играх).
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class UnitMovement : MonoBehaviour
    {
        [Header("Настройки")]
        [Tooltip("Слой земли для кликов (создай Layer 'Ground')")]
        [SerializeField] private LayerMask groundLayer;
        
        [Tooltip("Показывать маркер цели")]
        [SerializeField] private bool showDestinationMarker = true;
        
        // Компоненты
        private NavMeshAgent _agent;
        private Camera _mainCamera;
        
        // Для визуализации цели (опционально)
        private GameObject _destinationMarker;
        
        /// <summary>
        /// Инициализация — получаем ссылки на компоненты.
        /// </summary>
        private void Start()
        {
            // GetComponent<T>() — получить компонент с этого же объекта
            // Аналог document.getElementById(), но для компонентов Unity
            _agent = GetComponent<NavMeshAgent>();
            
            // Camera.main — ссылка на камеру с тегом "MainCamera"
            _mainCamera = Camera.main;
            
            // Создаём маркер цели (маленькая сфера)
            if (showDestinationMarker)
            {
                CreateDestinationMarker();
            }
        }
        
        /// <summary>
        /// Update — каждый кадр проверяем клик мыши.
        /// </summary>
        private void Update()
        {
            // Двигаемся если этот юнит выделен (проверяем через IsSelected)
            if (SelectionManager.Instance != null && 
                SelectionManager.Instance.IsSelected(gameObject))
            {
                if (Input.GetMouseButtonDown(1))
                {
                    MoveToClickPosition();
                }
            }

            UpdateDestinationMarker();
        }
        
        /// <summary>
        /// Двигаем юнита к позиции клика.
        /// </summary>
        private void MoveToClickPosition()
        {
            Ray ray = _mainCamera.ScreenPointToRay(Input.mousePosition);
            RaycastHit hit;

            if (Physics.Raycast(ray, out hit, 100f, groundLayer))
            {
                Vector3 destination = hit.point;
        
                // Проверяем — есть ли у юнита отряд
                var member = GetComponent<SquadMember>();
                if (member != null && member.Squad != null)
                {
                    // Двигаем весь отряд в формации
                    member.Squad.MoveToPosition(destination);
                }
                else
                {
                    // Одиночный юнит — двигаем как раньше
                    _agent.SetDestination(destination);
                }

                if (_destinationMarker != null)
                {
                    _destinationMarker.transform.position = destination + Vector3.up * 0.1f;
                    _destinationMarker.SetActive(true);
                }

                Debug.Log($"Движение к точке: {destination}");
            }
        }
        
        /// <summary>
        /// Создаём визуальный маркер цели.
        /// </summary>
        private void CreateDestinationMarker()
        {
            // Создаём примитив сферу
            _destinationMarker = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            _destinationMarker.name = "DestinationMarker";
            _destinationMarker.transform.localScale = Vector3.one * 0.5f;
            
            // Убираем коллайдер (чтобы не мешал кликам)
            Destroy(_destinationMarker.GetComponent<Collider>());
            
            // Делаем зелёным
            var renderer = _destinationMarker.GetComponent<Renderer>();
            renderer.material.color = Color.green;
            
            // Скрываем пока нет цели
            _destinationMarker.SetActive(false);
        }
        
        /// <summary>
        /// Скрываем маркер когда юнит дошёл до цели.
        /// </summary>
        private void UpdateDestinationMarker()
        {
            if (_destinationMarker == null || !_destinationMarker.activeSelf) return;
            
            // remainingDistance — сколько осталось идти
            // stoppingDistance — дистанция остановки агента
            if (!_agent.pathPending && _agent.remainingDistance <= _agent.stoppingDistance)
            {
                _destinationMarker.SetActive(false);
            }
        }
    }
}