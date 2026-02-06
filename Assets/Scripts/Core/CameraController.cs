using UnityEngine;

namespace ShatteredDominion.Core
{
    /// <summary>
    /// RTS-камера как в Dawn of War / StarCraft.
    /// Управление: WASD, края экрана, колёсико мыши, средняя кнопка для вращения.
    /// </summary>
    public class CameraController : MonoBehaviour
    {
        [Header("Движение")]
        [Tooltip("Скорость движения камеры")]
        [SerializeField] private float moveSpeed = 20f;
        
        [Tooltip("Ускорение при зажатом Shift")]
        [SerializeField] private float fastMoveMultiplier = 2f;
        
        [Header("Края экрана")]
        [Tooltip("Включить движение при наведении на края экрана")]
        [SerializeField] private bool edgeScrolling = true;
        
        [Tooltip("Толщина зоны у края экрана (в пикселях)")]
        [SerializeField] private float edgeThickness = 20f;
        
        [Header("Зум (приближение)")]
        [Tooltip("Скорость зума колёсиком")]
        [SerializeField] private float zoomSpeed = 10f;
        
        [Tooltip("Минимальная высота камеры")]
        [SerializeField] private float minZoom = 10f;
        
        [Tooltip("Максимальная высота камеры")]
        [SerializeField] private float maxZoom = 80f;
        
        [Header("Вращение")]
        [Tooltip("Скорость вращения камеры")]
        [SerializeField] private float rotationSpeed = 100f;
        
        [Header("Границы карты")]
        [Tooltip("Ограничить движение камеры границами карты")]
        [SerializeField] private bool useBounds = true;
        
        [Tooltip("Минимальная позиция X")]
        [SerializeField] private float minX = -50f;
        
        [Tooltip("Максимальная позиция X")]
        [SerializeField] private float maxX = 50f;
        
        [Tooltip("Минимальная позиция Z")]
        [SerializeField] private float minZ = -50f;
        
        [Tooltip("Максимальная позиция Z")]
        [SerializeField] private float maxZ = 50f;
        
        // Внутренние переменные
        private Vector3 _moveDirection;
        private float _currentZoom;
        private Transform _transform;
        
        /// <summary>
        /// Start вызывается один раз при запуске.
        /// Аналог constructor + componentDidMount в React.
        /// </summary>
        private void Start()
        {
            // Кэшируем transform для производительности
            // (обращение к transform каждый кадр — дорого)
            _transform = transform;
            
            // Запоминаем начальную высоту как текущий зум
            _currentZoom = _transform.position.y;
        }
        
        /// <summary>
        /// Update вызывается КАЖДЫЙ КАДР (60+ раз в секунду).
        /// Здесь обрабатываем ввод игрока.
        /// Аналог requestAnimationFrame или игрового цикла.
        /// </summary>
        private void Update()
        {
            HandleKeyboardInput();
            HandleEdgeScrolling();
            HandleZoom();
            HandleRotation();
            ApplyMovement();
            ClampPosition();
        }
        
        /// <summary>
        /// Обработка WASD / стрелок.
        /// </summary>
        private void HandleKeyboardInput()
        {
            _moveDirection = Vector3.zero;
            
            // GetKey возвращает true ПОКА кнопка зажата
            // (GetKeyDown — только в момент нажатия)
            
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow))
                _moveDirection += _transform.forward;
                
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow))
                _moveDirection -= _transform.forward;
                
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow))
                _moveDirection += _transform.right;
                
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow))
                _moveDirection -= _transform.right;
        }
        
        /// <summary>
        /// Движение камеры когда мышь у края экрана.
        /// Классика RTS-жанра.
        /// </summary>
        private void HandleEdgeScrolling()
        {
            if (!edgeScrolling) return;
            
            Vector3 mousePos = Input.mousePosition;
            
            // Проверяем не вышла ли мышь за пределы окна
            if (mousePos.x < 0 || mousePos.x > Screen.width ||
                mousePos.y < 0 || mousePos.y > Screen.height)
                return;
            
            // Левый край
            if (mousePos.x < edgeThickness)
                _moveDirection -= _transform.right;
            
            // Правый край
            if (mousePos.x > Screen.width - edgeThickness)
                _moveDirection += _transform.right;
            
            // Нижний край
            if (mousePos.y < edgeThickness)
                _moveDirection -= _transform.forward;
            
            // Верхний край
            if (mousePos.y > Screen.height - edgeThickness)
                _moveDirection += _transform.forward;
        }
        
        /// <summary>
        /// Зум колёсиком мыши.
        /// Меняем высоту камеры (ось Y).
        /// </summary>
        private void HandleZoom()
        {
            // Input.mouseScrollDelta.y: положительное = вперёд, отрицательное = назад
            float scrollInput = Input.mouseScrollDelta.y;
            
            if (Mathf.Abs(scrollInput) > 0.01f)
            {
                _currentZoom -= scrollInput * zoomSpeed;
                _currentZoom = Mathf.Clamp(_currentZoom, minZoom, maxZoom);
                
                Vector3 pos = _transform.position;
                pos.y = _currentZoom;
                _transform.position = pos;
            }
        }
        
        /// <summary>
        /// Вращение камеры средней кнопкой мыши.
        /// </summary>
        private void HandleRotation()
        {
            // Mouse button 2 = средняя кнопка (колёсико)
            if (Input.GetMouseButton(2))
            {
                // Input.GetAxis("Mouse X") — движение мыши по горизонтали
                float rotation = Input.GetAxis("Mouse X") * rotationSpeed * Time.deltaTime;
                _transform.Rotate(0f, rotation, 0f, Space.World);
            }
        }
        
        /// <summary>
        /// Применяем накопленное движение.
        /// </summary>
        private void ApplyMovement()
        {
            if (_moveDirection.magnitude < 0.1f) return;
            
            // Нормализуем чтобы диагональное движение не было быстрее
            _moveDirection.Normalize();
            
            // Убираем вертикальную составляющую (камера не должна лететь вверх/вниз от WASD)
            _moveDirection.y = 0;
            
            // Множитель скорости при зажатом Shift
            float speedMultiplier = Input.GetKey(KeyCode.LeftShift) ? fastMoveMultiplier : 1f;
            
            // Time.deltaTime — время с прошлого кадра
            // Это делает движение независимым от FPS
            // (иначе на 120 FPS камера двигалась бы в 2 раза быстрее чем на 60)
            _transform.position += _moveDirection * (moveSpeed * speedMultiplier * Time.deltaTime);
        }
        
        /// <summary>
        /// Ограничиваем позицию камеры границами карты.
        /// </summary>
        private void ClampPosition()
        {
            if (!useBounds) return;
            
            Vector3 pos = _transform.position;
            
            pos.x = Mathf.Clamp(pos.x, minX, maxX);
            pos.z = Mathf.Clamp(pos.z, minZ, maxZ);
            
            _transform.position = pos;
        }
    }
}