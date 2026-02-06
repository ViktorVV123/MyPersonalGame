using UnityEngine;

namespace ShatteredDominion.Units
{
    /// <summary>
    /// Компонент принадлежности к отряду.
    /// Каждый юнит знает к какому отряду он относится.
    /// </summary>
    public class SquadMember : MonoBehaviour
    {
        private Squad _squad;
        
        /// <summary>
        /// Отряд к которому принадлежит юнит.
        /// </summary>
        public Squad Squad => _squad;
        
        /// <summary>
        /// Установить отряд.
        /// </summary>
        public void SetSquad(Squad squad)
        {
            _squad = squad;
        }
        
        /// <summary>
        /// Когда юнит уничтожается — убираем из отряда.
        /// </summary>
        private void OnDestroy()
        {
            if (_squad != null)
            {
                _squad.RemoveUnit(gameObject);
            }
        }
    }
}