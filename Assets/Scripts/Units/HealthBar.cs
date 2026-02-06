using UnityEngine;

namespace ShatteredDominion.Units
{
    /// <summary>
    /// Полоска здоровья над юнитом.
    /// Всегда повёрнута к камере (Billboard).
    /// </summary>
    public class HealthBar : MonoBehaviour
    {
        [Header("Настройки")]
        [Tooltip("Высота над юнитом")]
        [SerializeField] private float heightOffset = 2.5f;
        
        [Tooltip("Ширина полоски")]
        [SerializeField] private float barWidth = 1.5f;
        
        [Tooltip("Высота полоски")]
        [SerializeField] private float barHeight = 0.15f;
        
        [Header("Цвета")]
        [Tooltip("Цвет здоровья (высокое)")]
        [SerializeField] private Color healthyColor = Color.green;
        
        [Tooltip("Цвет здоровья (среднее)")]
        [SerializeField] private Color damagedColor = Color.yellow;
        
        [Tooltip("Цвет здоровья (низкое)")]
        [SerializeField] private Color criticalColor = Color.red;
        
        [Tooltip("Цвет фона")]
        [SerializeField] private Color backgroundColor = new Color(0.2f, 0.2f, 0.2f, 0.8f);
        
        [Header("Поведение")]
        [Tooltip("Показывать только когда HP < 100%")]
        [SerializeField] private bool hideWhenFull = true;
        
        [Tooltip("Скрыть через N секунд без изменений (0 = не скрывать)")]
        [SerializeField] private float hideDelay = 3f;
        
        // Компоненты
        private UnitStats _stats;
        private Transform _target;
        private Camera _mainCamera;
        
        // Объекты полоски
        private GameObject _barContainer;
        private GameObject _backgroundBar;
        private GameObject _healthBar;
        private Renderer _healthRenderer;
        
        // Для автоскрытия
        private float _lastChangeTime;
        private bool _isVisible = true;
        
        private void Start()
        {
            _mainCamera = Camera.main;
            _target = transform.parent;
            
            // Получаем UnitStats с родителя
            if (_target != null)
            {
                _stats = _target.GetComponent<UnitStats>();
            }
            
            if (_stats == null)
            {
                Debug.LogError($"HealthBar: Не найден UnitStats на {_target?.name}");
                Destroy(gameObject);
                return;
            }
            
            // Подписываемся на изменение здоровья
            _stats.OnHealthChanged += OnHealthChanged;
            _stats.OnDeath += OnDeath;
            
            // Создаём визуал
            CreateHealthBar();
            
            // Начальное состояние
            UpdateBar(_stats.CurrentHealth, _stats.MaxHealth);
        }
        
        private void OnDestroy()
        {
            // Отписываемся от событий
            if (_stats != null)
            {
                _stats.OnHealthChanged -= OnHealthChanged;
                _stats.OnDeath -= OnDeath;
            }
        }
        
        /// <summary>
        /// Создаём 3D-объекты для полоски здоровья.
        /// </summary>
        private void CreateHealthBar()
        {
            // Контейнер
            _barContainer = new GameObject("HealthBarContainer");
            _barContainer.transform.SetParent(transform);
            _barContainer.transform.localPosition = Vector3.zero;
            
            // Фон (тёмная полоска)
            _backgroundBar = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _backgroundBar.name = "Background";
            _backgroundBar.transform.SetParent(_barContainer.transform);
            _backgroundBar.transform.localScale = new Vector3(barWidth, barHeight, 0.05f);
            _backgroundBar.transform.localPosition = Vector3.zero;
            
            Destroy(_backgroundBar.GetComponent<Collider>());
            _backgroundBar.GetComponent<Renderer>().material.color = backgroundColor;
            
            // Полоска здоровья (цветная)
            _healthBar = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _healthBar.name = "Health";
            _healthBar.transform.SetParent(_barContainer.transform);
            _healthBar.transform.localScale = new Vector3(barWidth, barHeight, 0.06f);
            _healthBar.transform.localPosition = Vector3.zero;
            
            Destroy(_healthBar.GetComponent<Collider>());
            _healthRenderer = _healthBar.GetComponent<Renderer>();
            _healthRenderer.material.color = healthyColor;
        }
        
        private void LateUpdate()
        {
            if (_target == null || _barContainer == null) return;
            
            // Позиция над юнитом
            transform.position = _target.position + Vector3.up * heightOffset;
            
            // Billboard — поворот к камере
            if (_mainCamera != null)
            {
                transform.LookAt(transform.position + _mainCamera.transform.forward);
            }
            
            // Автоскрытие
            if (hideDelay > 0 && _isVisible)
            {
                if (Time.time - _lastChangeTime > hideDelay)
                {
                    SetVisible(false);
                }
            }
        }
        
        /// <summary>
        /// Обработчик изменения здоровья.
        /// </summary>
        private void OnHealthChanged(float current, float max)
        {
            UpdateBar(current, max);
            _lastChangeTime = Time.time;
            
            if (!_isVisible)
            {
                SetVisible(true);
            }
        }
        
        /// <summary>
        /// Обновить визуал полоски.
        /// </summary>
        private void UpdateBar(float current, float max)
        {
            if (_healthBar == null) return;
            
            float percent = current / max;
            
            // Масштабируем полоску здоровья
            Vector3 scale = _healthBar.transform.localScale;
            scale.x = barWidth * percent;
            _healthBar.transform.localScale = scale;
            
            // Сдвигаем чтобы полоска уменьшалась слева направо
            Vector3 pos = _healthBar.transform.localPosition;
            pos.x = -barWidth * (1f - percent) / 2f;
            _healthBar.transform.localPosition = pos;
            
            // Меняем цвет в зависимости от HP
            if (_healthRenderer != null)
            {
                if (percent > 0.6f)
                    _healthRenderer.material.color = healthyColor;
                else if (percent > 0.3f)
                    _healthRenderer.material.color = damagedColor;
                else
                    _healthRenderer.material.color = criticalColor;
            }
            
            // Скрываем если полное здоровье
            if (hideWhenFull && percent >= 1f)
            {
                SetVisible(false);
            }
        }
        
        /// <summary>
        /// Показать/скрыть полоску.
        /// </summary>
        private void SetVisible(bool visible)
        {
            _isVisible = visible;
            if (_barContainer != null)
            {
                _barContainer.SetActive(visible);
            }
        }
        
        /// <summary>
        /// При смерти юнита.
        /// </summary>
        private void OnDeath()
        {
            Destroy(gameObject);
        }
    }
}