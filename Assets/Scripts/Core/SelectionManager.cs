using System.Collections.Generic;
using UnityEngine;

namespace ShatteredDominion.Core
{
    /// <summary>
    /// Менеджер выделения юнитов.
    /// - Левый клик — выделить одного юнита
    /// - Зажать и тянуть — рамка выделения (box selection)
    /// - Клик по земле — снять выделение
    /// </summary>
    public class SelectionManager : MonoBehaviour
    {
        [Header("Слои")]
        [Tooltip("Слой юнитов для выделения")]
        [SerializeField] private LayerMask unitLayer;
        
        [Tooltip("Слой земли")]
        [SerializeField] private LayerMask groundLayer;
        
        [Header("Визуал выделения")]
        [Tooltip("Цвет круга выделения")]
        [SerializeField] private Color selectionColor = Color.green;
        
        [Tooltip("Размер круга выделения")]
        [SerializeField] private float selectionRadius = 1.2f;
        
        [Header("Рамка выделения")]
        [Tooltip("Цвет рамки")]
        [SerializeField] private Color boxColor = new Color(0f, 1f, 0f, 0.3f);
        
        [Tooltip("Цвет границы рамки")]
        [SerializeField] private Color boxBorderColor = Color.green;
        
        [Tooltip("Минимальный размер для активации рамки (в пикселях)")]
        [SerializeField] private float minBoxSize = 10f;
        
        // Список выделенных юнитов (теперь несколько!)
        private List<GameObject> _selectedUnits = new List<GameObject>();
        private List<GameObject> _selectionIndicators = new List<GameObject>();
        
        // Для рамки выделения
        private bool _isDragging = false;
        private Vector2 _dragStartPos;
        private Rect _selectionBox;
        
        private Camera _mainCamera;
        
        // Текстуры для рисования рамки
        private Texture2D _boxTexture;
        private Texture2D _borderTexture;
        
        /// <summary>
        /// Singleton — доступ из любого скрипта.
        /// </summary>
        public static SelectionManager Instance { get; private set; }
        
        /// <summary>
        /// Список выделенных юнитов (только для чтения).
        /// </summary>
        public IReadOnlyList<GameObject> SelectedUnits => _selectedUnits;
        
        /// <summary>
        /// Первый выделенный юнит (для совместимости).
        /// </summary>
        public GameObject SelectedUnit => _selectedUnits.Count > 0 ? _selectedUnits[0] : null;
        
        /// <summary>
        /// Проверка — выделен ли конкретный юнит.
        /// </summary>
        public bool IsSelected(GameObject unit) => _selectedUnits.Contains(unit);
        
        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else
            {
                Destroy(gameObject);
                return;
            }
            
            CreateBoxTextures();
        }
        
        private void Start()
        {
            _mainCamera = Camera.main;
        }
        
        private void Update()
        {
            HandleMouseInput();
        }
        
        /// <summary>
        /// Обработка ввода мыши.
        /// </summary>
        private void HandleMouseInput()
        {
            // Начало клика/драга
            if (Input.GetMouseButtonDown(0))
            {
                _dragStartPos = Input.mousePosition;
                _isDragging = true;
            }
            
            // Во время драга — обновляем рамку
            if (Input.GetMouseButton(0) && _isDragging)
            {
                UpdateSelectionBox();
            }
            
            // Отпустили кнопку
            if (Input.GetMouseButtonUp(0) && _isDragging)
            {
                _isDragging = false;
                
                // Если рамка маленькая — это обычный клик
                if (_selectionBox.width < minBoxSize && _selectionBox.height < minBoxSize)
                {
                    HandleSingleClick();
                }
                else
                {
                    // Иначе — выделение рамкой
                    SelectUnitsInBox();
                }
            }
        }
        
        /// <summary>
        /// Обновляем размер рамки выделения.
        /// </summary>
        private void UpdateSelectionBox()
        {
            Vector2 currentPos = Input.mousePosition;
            
            // Вычисляем прямоугольник (Rect требует положительные размеры)
            float x = Mathf.Min(_dragStartPos.x, currentPos.x);
            float y = Mathf.Min(_dragStartPos.y, currentPos.y);
            float width = Mathf.Abs(currentPos.x - _dragStartPos.x);
            float height = Mathf.Abs(currentPos.y - _dragStartPos.y);
            
            _selectionBox = new Rect(x, y, width, height);
        }
        
        /// <summary>
        /// Обычный клик — выделяем одного юнита или снимаем выделение.
        /// </summary>
        private void HandleSingleClick()
        {
            Ray ray = _mainCamera.ScreenPointToRay(Input.mousePosition);
            RaycastHit hit;
            
            // Клик по юниту
            if (Physics.Raycast(ray, out hit, 100f, unitLayer))
            {
                // Shift — добавить к выделению
                if (Input.GetKey(KeyCode.LeftShift))
                {
                    ToggleUnitSelection(hit.collider.gameObject);
                }
                else
                {
                    // Без Shift — выделить только этого
                    DeselectAll();
                    SelectUnit(hit.collider.gameObject);
                }
                return;
            }
            
            // Клик по земле — снять выделение
            if (Physics.Raycast(ray, out hit, 100f, groundLayer))
            {
                if (!Input.GetKey(KeyCode.LeftShift))
                {
                    DeselectAll();
                }
            }
        }
        
        /// <summary>
        /// Выделяем всех юнитов внутри рамки.
        /// </summary>
        private void SelectUnitsInBox()
        {
            // Без Shift — сначала снимаем старое выделение
            if (!Input.GetKey(KeyCode.LeftShift))
            {
                DeselectAll();
            }
            
            // Находим всех юнитов на сцене
            // В будущем лучше хранить список юнитов, но для начала сойдёт
            GameObject[] allUnits = GameObject.FindGameObjectsWithTag("Unit");
            
            // Если юниты не имеют тега, ищем по слою
            if (allUnits.Length == 0)
            {
                // Альтернативный способ — найти все объекты со слоем Unit
                var allObjects = FindObjectsByType<Collider>(FindObjectsSortMode.None);
                foreach (var col in allObjects)
                {
                    if (((1 << col.gameObject.layer) & unitLayer) != 0)
                    {
                        if (IsInSelectionBox(col.gameObject))
                        {
                            SelectUnit(col.gameObject);
                        }
                    }
                }
            }
            else
            {
                foreach (var unit in allUnits)
                {
                    if (IsInSelectionBox(unit))
                    {
                        SelectUnit(unit);
                    }
                }
            }
            
            Debug.Log($"Выделено юнитов: {_selectedUnits.Count}");
        }
        
        /// <summary>
        /// Проверяем, находится ли юнит внутри рамки выделения.
        /// </summary>
        private bool IsInSelectionBox(GameObject unit)
        {
            // Переводим позицию юнита в экранные координаты
            Vector3 screenPos = _mainCamera.WorldToScreenPoint(unit.transform.position);
            
            // Проверяем что юнит перед камерой
            if (screenPos.z < 0) return false;
            
            // Проверяем попадание в рамку
            return _selectionBox.Contains(new Vector2(screenPos.x, screenPos.y));
        }
        
        /// <summary>
        /// Выделить юнита (добавить в список).
        /// </summary>
        public void SelectUnit(GameObject unit)
        {
            if (_selectedUnits.Contains(unit)) return;
            
            _selectedUnits.Add(unit);
            CreateIndicatorForUnit(unit);
            
            Debug.Log($"+ Выделен: {unit.name}");
        }
        
        /// <summary>
        /// Переключить выделение юнита.
        /// </summary>
        public void ToggleUnitSelection(GameObject unit)
        {
            if (_selectedUnits.Contains(unit))
            {
                DeselectUnit(unit);
            }
            else
            {
                SelectUnit(unit);
            }
        }
        
        /// <summary>
        /// Снять выделение с конкретного юнита.
        /// </summary>
        public void DeselectUnit(GameObject unit)
        {
            int index = _selectedUnits.IndexOf(unit);
            if (index >= 0)
            {
                _selectedUnits.RemoveAt(index);
                
                // Удаляем индикатор
                if (index < _selectionIndicators.Count)
                {
                    Destroy(_selectionIndicators[index]);
                    _selectionIndicators.RemoveAt(index);
                }
                
                Debug.Log($"- Снято выделение: {unit.name}");
            }
        }
        
        /// <summary>
        /// Снять выделение со всех юнитов.
        /// </summary>
        public void DeselectAll()
        {
            _selectedUnits.Clear();
            
            // Удаляем все индикаторы
            foreach (var indicator in _selectionIndicators)
            {
                if (indicator != null) Destroy(indicator);
            }
            _selectionIndicators.Clear();
        }
        
        /// <summary>
        /// Создаём индикатор выделения для юнита.
        /// </summary>
        private void CreateIndicatorForUnit(GameObject unit)
        {
            var indicator = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            indicator.name = $"SelectionIndicator_{unit.name}";
            indicator.transform.localScale = new Vector3(selectionRadius, 0.05f, selectionRadius);
            
            Destroy(indicator.GetComponent<Collider>());
            
            var renderer = indicator.GetComponent<Renderer>();
            renderer.material.color = selectionColor;
            
            _selectionIndicators.Add(indicator);
        }
        
        /// <summary>
        /// Обновляем позиции индикаторов.
        /// </summary>
        private void LateUpdate()
        {
            for (int i = 0; i < _selectedUnits.Count && i < _selectionIndicators.Count; i++)
            {
                if (_selectedUnits[i] != null && _selectionIndicators[i] != null)
                {
                    Vector3 pos = _selectedUnits[i].transform.position;
                    pos.y = 0.1f;
                    _selectionIndicators[i].transform.position = pos;
                }
            }
        }
        
        /// <summary>
        /// Создаём текстуры для рисования рамки.
        /// </summary>
        private void CreateBoxTextures()
        {
            // Текстура заливки
            _boxTexture = new Texture2D(1, 1);
            _boxTexture.SetPixel(0, 0, boxColor);
            _boxTexture.Apply();
            
            // Текстура границы
            _borderTexture = new Texture2D(1, 1);
            _borderTexture.SetPixel(0, 0, boxBorderColor);
            _borderTexture.Apply();
        }
        
        /// <summary>
        /// Рисуем рамку выделения (GUI).
        /// OnGUI вызывается для отрисовки UI элементов.
        /// </summary>
        private void OnGUI()
        {
            if (!_isDragging) return;
            if (_selectionBox.width < minBoxSize && _selectionBox.height < minBoxSize) return;
            
            // GUI координаты инвертированы по Y
            Rect screenRect = new Rect(
                _selectionBox.x,
                Screen.height - _selectionBox.y - _selectionBox.height,
                _selectionBox.width,
                _selectionBox.height
            );
            
            // Рисуем заливку
            GUI.DrawTexture(screenRect, _boxTexture);
            
            // Рисуем границу (4 линии)
            float borderWidth = 2f;
            
            // Верх
            GUI.DrawTexture(new Rect(screenRect.x, screenRect.y, screenRect.width, borderWidth), _borderTexture);
            // Низ
            GUI.DrawTexture(new Rect(screenRect.x, screenRect.y + screenRect.height - borderWidth, screenRect.width, borderWidth), _borderTexture);
            // Лево
            GUI.DrawTexture(new Rect(screenRect.x, screenRect.y, borderWidth, screenRect.height), _borderTexture);
            // Право
            GUI.DrawTexture(new Rect(screenRect.x + screenRect.width - borderWidth, screenRect.y, borderWidth, screenRect.height), _borderTexture);
        }
    }
}