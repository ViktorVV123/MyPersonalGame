using UnityEngine;
using UnityEngine.AI;

namespace ShatteredDominion.Units
{
    /// <summary>
    /// Боевая система юнита.
    /// Автоматически атакует врагов в радиусе видимости.
    /// </summary>
    public class UnitCombat : MonoBehaviour
    {
        [Header("Настройки боя")]
        [Tooltip("Радиус обнаружения врагов")]
        [SerializeField] private float detectionRange = 10f;
        
        [Tooltip("Слой врагов")]
        [SerializeField] private LayerMask enemyLayer;
        
        [Tooltip("Автоматически атаковать врагов в радиусе")]
        [SerializeField] private bool autoAttack = true;
        
        [Header("Визуал атаки")]
        [Tooltip("Цвет линии атаки (для отладки)")]
        [SerializeField] private Color attackLineColor = Color.red;
        
        // Компоненты
        private UnitStats _stats;
        private NavMeshAgent _agent;
        private Transform _transform;
        
        // Текущая цель
        private GameObject _currentTarget;
        private UnitStats _targetStats;
        
        // Таймер атаки
        private float _lastAttackTime;
        
        // Состояния
        private bool _isAttacking = false;
        
        /// <summary>
        /// Текущая цель.
        /// </summary>
        public GameObject CurrentTarget => _currentTarget;
        
        /// <summary>
        /// Атакует ли юнит сейчас.
        /// </summary>
        public bool IsAttacking => _isAttacking;
        
        private void Start()
        {
            _transform = transform;
            _stats = GetComponent<UnitStats>();
            _agent = GetComponent<NavMeshAgent>();
            
            if (_stats == null)
            {
                Debug.LogError($"UnitCombat: Не найден UnitStats на {gameObject.name}");
                enabled = false;
            }
        }
        
        private void Update()
        {
            if (!_stats.IsAlive) return;
            
            // Если есть цель — проверяем её
            if (_currentTarget != null)
            {
                UpdateTargetStatus();
            }
            
            // Автопоиск врагов
            if (autoAttack && _currentTarget == null)
            {
                FindNearestEnemy();
            }
            
            // Атакуем если можем
            if (_currentTarget != null)
            {
                ProcessAttack();
            }
        }
        
        /// <summary>
        /// Проверяем статус текущей цели.
        /// </summary>
        private void UpdateTargetStatus()
        {
            // Цель уничтожена?
            if (_currentTarget == null)
            {
                ClearTarget();
                return;
            }
            
            // Цель мертва?
            if (_targetStats != null && !_targetStats.IsAlive)
            {
                ClearTarget();
                return;
            }
            
            // Цель вышла из радиуса обнаружения?
            float distance = Vector3.Distance(_transform.position, _currentTarget.transform.position);
            if (distance > detectionRange * 1.5f) // Даём запас чтобы не терять цель сразу
            {
                ClearTarget();
            }
        }
        
        /// <summary>
        /// Поиск ближайшего врага.
        /// </summary>
        private void FindNearestEnemy()
        {
            Collider[] colliders = Physics.OverlapSphere(_transform.position, detectionRange, enemyLayer);
            
            float closestDistance = float.MaxValue;
            GameObject closestEnemy = null;
            
            foreach (var col in colliders)
            {
                // Не атакуем себя
                if (col.gameObject == gameObject) continue;
                
                // Проверяем что у цели есть UnitStats и она жива
                var targetStats = col.GetComponent<UnitStats>();
                if (targetStats == null || !targetStats.IsAlive) continue;
                
                float distance = Vector3.Distance(_transform.position, col.transform.position);
                if (distance < closestDistance)
                {
                    closestDistance = distance;
                    closestEnemy = col.gameObject;
                }
            }
            
            if (closestEnemy != null)
            {
                SetTarget(closestEnemy);
            }
        }
        
        /// <summary>
        /// Установить цель для атаки.
        /// </summary>
        public void SetTarget(GameObject target)
        {
            if (target == gameObject) return; // Не атакуем себя
            
            _currentTarget = target;
            _targetStats = target.GetComponent<UnitStats>();
            _isAttacking = true;
            
            Debug.Log($"{gameObject.name} нацелился на {target.name}");
        }
        
        /// <summary>
        /// Сбросить цель.
        /// </summary>
        public void ClearTarget()
        {
            _currentTarget = null;
            _targetStats = null;
            _isAttacking = false;
        }
        
        /// <summary>
        /// Обработка атаки.
        /// </summary>
        private void ProcessAttack()
        {
            if (_currentTarget == null || _targetStats == null) return;
            
            float distance = Vector3.Distance(_transform.position, _currentTarget.transform.position);
            float attackRange = _stats.AttackRange;
            
            // Если враг в радиусе атаки
            if (distance <= attackRange)
            {
                // Останавливаемся
                if (_agent != null && _agent.hasPath)
                {
                    _agent.ResetPath();
                }
                
                // Поворачиваемся к цели
                LookAtTarget();
                
                // Атакуем по таймеру
                if (Time.time >= _lastAttackTime + (1f / _stats.AttackSpeed))
                {
                    Attack();
                    _lastAttackTime = Time.time;
                }
            }
            else
            {
                // Идём к врагу
                if (_agent != null)
                {
                    _agent.SetDestination(_currentTarget.transform.position);
                }
            }
        }
        
        /// <summary>
        /// Повернуться к цели.
        /// </summary>
        private void LookAtTarget()
        {
            if (_currentTarget == null) return;
            
            Vector3 direction = (_currentTarget.transform.position - _transform.position).normalized;
            direction.y = 0; // Только горизонтальный поворот
            
            if (direction != Vector3.zero)
            {
                Quaternion targetRotation = Quaternion.LookRotation(direction);
                _transform.rotation = Quaternion.Slerp(_transform.rotation, targetRotation, Time.deltaTime * 10f);
            }
        }
        
        /// <summary>
        /// Выполнить атаку.
        /// </summary>
        private void Attack()
        {
            if (_targetStats == null || !_targetStats.IsAlive) return;
            
            // Наносим урон
            _targetStats.TakeDamage(_stats.Damage, _stats.UnitDamageType);
            
            Debug.Log($"{gameObject.name} атакует {_currentTarget.name} на {_stats.Damage} урона");
        }
        
        /// <summary>
        /// Приказ атаковать конкретную цель (по команде игрока).
        /// </summary>
        public void CommandAttack(GameObject target)
        {
            if (target == null || target == gameObject) return;
            
            var targetStats = target.GetComponent<UnitStats>();
            if (targetStats == null || !targetStats.IsAlive) return;
            
            SetTarget(target);
        }
        
        /// <summary>
        /// Отрисовка радиуса в редакторе.
        /// </summary>
        private void OnDrawGizmosSelected()
        {
            // Радиус обнаружения
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, detectionRange);
            
            // Радиус атаки
            if (_stats != null)
            {
                Gizmos.color = Color.red;
                Gizmos.DrawWireSphere(transform.position, _stats.AttackRange);
            }
            
            // Линия к цели
            if (_currentTarget != null)
            {
                Gizmos.color = attackLineColor;
                Gizmos.DrawLine(transform.position, _currentTarget.transform.position);
            }
        }
    }
}