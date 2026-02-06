using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace ShatteredDominion.Units
{
    /// <summary>
    /// Отряд (Squad) — группа юнитов, которые действуют вместе.
    /// Как в Dawn of War: выделяешь отряд — двигаются все вместе в формации.
    /// </summary>
    public class Squad : MonoBehaviour
    {
        [Header("Настройки отряда")]
        [Tooltip("Название отряда")]
        [SerializeField] private string squadName = "Squad";
        
        [Tooltip("Максимальное количество юнитов в отряде")]
        [SerializeField] private int maxSquadSize = 6;
        
        [Tooltip("Префаб юнита для спавна")]
        [SerializeField] private GameObject unitPrefab;
        
        [Header("Формация")]
        [Tooltip("Расстояние между юнитами в формации")]
        [SerializeField] private float spacing = 1.5f;
        
        [Tooltip("Тип формации")]
        [SerializeField] private FormationType formationType = FormationType.Box;
        
        [Header("Цвет отряда")]
        [Tooltip("Цвет юнитов этого отряда")]
        [SerializeField] private Color squadColor = Color.red;
        
        // Список юнитов в отряде
        private List<GameObject> _units = new List<GameObject>();
        
        // Лидер отряда (первый юнит)
        private GameObject _leader;
        
        /// <summary>
        /// Публичный доступ к юнитам отряда.
        /// </summary>
        public IReadOnlyList<GameObject> Units => _units;
        
        /// <summary>
        /// Количество живых юнитов.
        /// </summary>
        public int AliveCount => _units.Count;
        
        /// <summary>
        /// Лидер отряда.
        /// </summary>
        public GameObject Leader => _leader;
        
        /// <summary>
        /// Название отряда.
        /// </summary>
        public string SquadName => squadName;
        
        /// <summary>
        /// Типы формаций.
        /// </summary>
        public enum FormationType
        {
            Box,        // Квадрат/прямоугольник
            Line,       // Линия
            Wedge,      // Клин (треугольник)
            Column      // Колонна
        }
        
        private void Start()
        {
            // Если юниты уже есть как дочерние объекты — собираем их
            CollectExistingUnits();
        }
        
        /// <summary>
        /// Собираем юнитов которые уже являются дочерними объектами.
        /// </summary>
        private void CollectExistingUnits()
        {
            foreach (Transform child in transform)
            {
                if (child.GetComponent<NavMeshAgent>() != null)
                {
                    AddExistingUnit(child.gameObject);
                }
            }
            
            if (_units.Count > 0)
            {
                _leader = _units[0];
                Debug.Log($"Отряд '{squadName}' собран: {_units.Count} юнитов");
            }
        }
        
        /// <summary>
        /// Добавить существующего юнита в отряд.
        /// </summary>
        public void AddExistingUnit(GameObject unit)
        {
            if (_units.Count >= maxSquadSize)
            {
                Debug.LogWarning($"Отряд '{squadName}' полон!");
                return;
            }
            
            if (!_units.Contains(unit))
            {
                _units.Add(unit);
                
                // Применяем цвет отряда
                ApplySquadColor(unit);
                
                // Добавляем компонент принадлежности к отряду
                var membership = unit.GetComponent<SquadMember>();
                if (membership == null)
                {
                    membership = unit.AddComponent<SquadMember>();
                }
                membership.SetSquad(this);
                
                // Первый юнит — лидер
                if (_leader == null)
                {
                    _leader = unit;
                }
            }
        }
        
        /// <summary>
        /// Создать юнита из префаба и добавить в отряд.
        /// </summary>
        public GameObject SpawnUnit(Vector3 position)
        {
            if (_units.Count >= maxSquadSize)
            {
                Debug.LogWarning($"Отряд '{squadName}' полон!");
                return null;
            }
            
            if (unitPrefab == null)
            {
                Debug.LogError("Не назначен префаб юнита!");
                return null;
            }
            
            // Создаём юнита
            GameObject newUnit = Instantiate(unitPrefab, position, Quaternion.identity, transform);
            newUnit.name = $"{squadName}_Unit_{_units.Count + 1}";
            
            AddExistingUnit(newUnit);
            
            return newUnit;
        }
        
        /// <summary>
        /// Применить цвет отряда к юниту.
        /// </summary>
        private void ApplySquadColor(GameObject unit)
        {
            var renderer = unit.GetComponent<Renderer>();
            if (renderer != null)
            {
                // Создаём новый материал чтобы не менять общий
                renderer.material = new Material(renderer.material);
                renderer.material.color = squadColor;
            }
        }
        
        /// <summary>
        /// Двигать весь отряд к точке в формации.
        /// </summary>
        public void MoveToPosition(Vector3 destination)
        {
            if (_units.Count == 0) return;
            
            // Получаем позиции формации
            Vector3[] positions = GetFormationPositions(destination, _units.Count);
            
            // Отправляем каждого юнита на его позицию
            for (int i = 0; i < _units.Count; i++)
            {
                if (_units[i] != null)
                {
                    var agent = _units[i].GetComponent<NavMeshAgent>();
                    if (agent != null)
                    {
                        agent.SetDestination(positions[i]);
                    }
                }
            }
            
            Debug.Log($"Отряд '{squadName}' движется к {destination}");
        }
        
        /// <summary>
        /// Рассчитать позиции формации.
        /// </summary>
        public Vector3[] GetFormationPositions(Vector3 center, int count)
        {
            Vector3[] positions = new Vector3[count];
            
            switch (formationType)
            {
                case FormationType.Box:
                    positions = GetBoxFormation(center, count);
                    break;
                case FormationType.Line:
                    positions = GetLineFormation(center, count);
                    break;
                case FormationType.Wedge:
                    positions = GetWedgeFormation(center, count);
                    break;
                case FormationType.Column:
                    positions = GetColumnFormation(center, count);
                    break;
            }
            
            return positions;
        }
        
        /// <summary>
        /// Формация "Коробка" — юниты в прямоугольнике.
        /// </summary>
        private Vector3[] GetBoxFormation(Vector3 center, int count)
        {
            Vector3[] positions = new Vector3[count];
            
            // Вычисляем размер сетки
            int cols = Mathf.CeilToInt(Mathf.Sqrt(count));
            int rows = Mathf.CeilToInt((float)count / cols);
            
            // Смещение чтобы центр был в center
            float offsetX = (cols - 1) * spacing / 2f;
            float offsetZ = (rows - 1) * spacing / 2f;
            
            for (int i = 0; i < count; i++)
            {
                int col = i % cols;
                int row = i / cols;
                
                positions[i] = new Vector3(
                    center.x + col * spacing - offsetX,
                    center.y,
                    center.z + row * spacing - offsetZ
                );
            }
            
            return positions;
        }
        
        /// <summary>
        /// Формация "Линия" — юниты в ряд.
        /// </summary>
        private Vector3[] GetLineFormation(Vector3 center, int count)
        {
            Vector3[] positions = new Vector3[count];
            
            float offsetX = (count - 1) * spacing / 2f;
            
            for (int i = 0; i < count; i++)
            {
                positions[i] = new Vector3(
                    center.x + i * spacing - offsetX,
                    center.y,
                    center.z
                );
            }
            
            return positions;
        }
        
        /// <summary>
        /// Формация "Клин" — треугольник, лидер впереди.
        /// </summary>
        private Vector3[] GetWedgeFormation(Vector3 center, int count)
        {
            Vector3[] positions = new Vector3[count];
            
            positions[0] = center; // Лидер в центре впереди
            
            int row = 1;
            int index = 1;
            
            while (index < count)
            {
                int unitsInRow = row + 1;
                float offsetX = row * spacing / 2f;
                
                for (int i = 0; i < unitsInRow && index < count; i++)
                {
                    positions[index] = new Vector3(
                        center.x + i * spacing - offsetX,
                        center.y,
                        center.z - row * spacing
                    );
                    index++;
                }
                row++;
            }
            
            return positions;
        }
        
        /// <summary>
        /// Формация "Колонна" — юниты друг за другом.
        /// </summary>
        private Vector3[] GetColumnFormation(Vector3 center, int count)
        {
            Vector3[] positions = new Vector3[count];
            
            float offsetZ = (count - 1) * spacing / 2f;
            
            for (int i = 0; i < count; i++)
            {
                positions[i] = new Vector3(
                    center.x,
                    center.y,
                    center.z - i * spacing + offsetZ
                );
            }
            
            return positions;
        }
        
        /// <summary>
        /// Удалить юнита из отряда (когда погибает).
        /// </summary>
        public void RemoveUnit(GameObject unit)
        {
            if (_units.Contains(unit))
            {
                _units.Remove(unit);
                
                // Если погиб лидер — назначаем нового
                if (unit == _leader && _units.Count > 0)
                {
                    _leader = _units[0];
                    Debug.Log($"Новый лидер отряда '{squadName}': {_leader.name}");
                }
                
                Debug.Log($"Юнит удалён из отряда '{squadName}'. Осталось: {_units.Count}");
                
                // Если отряд пуст — уничтожаем объект отряда
                if (_units.Count == 0)
                {
                    Debug.Log($"Отряд '{squadName}' уничтожен!");
                    Destroy(gameObject);
                }
            }
        }
        
        /// <summary>
        /// Получить центр отряда (среднюю позицию всех юнитов).
        /// </summary>
        public Vector3 GetSquadCenter()
        {
            if (_units.Count == 0) return transform.position;
            
            Vector3 sum = Vector3.zero;
            int count = 0;
            
            foreach (var unit in _units)
            {
                if (unit != null)
                {
                    sum += unit.transform.position;
                    count++;
                }
            }
            
            return count > 0 ? sum / count : transform.position;
        }
    }
}