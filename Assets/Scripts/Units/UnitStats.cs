using UnityEngine;
using System;

namespace ShatteredDominion.Units
{
    public class UnitStats : MonoBehaviour
    {
        [Header("Здоровье")]
        [SerializeField] private float maxHealth = 100f;
        [SerializeField] private float currentHealth;
        [SerializeField] private float healthRegen = 0f;
        
        [Header("Броня")]
        [SerializeField] private float armor = 0f;
        [SerializeField] private ArmorType armorType = ArmorType.Light;
        
        [Header("Атака")]
        [SerializeField] private float damage = 10f;
        [SerializeField] private DamageType damageType = DamageType.Kinetic;
        [SerializeField] private float attackSpeed = 1f;
        [SerializeField] private float attackRange = 5f;
        
        public event Action<float, float> OnHealthChanged;
        public event Action OnDeath;
        
        public float MaxHealth => maxHealth;
        public float CurrentHealth => currentHealth;
        public float HealthPercent => currentHealth / maxHealth;
        public bool IsAlive => currentHealth > 0;
        public float Damage => damage;
        public DamageType UnitDamageType => damageType;
        public float AttackSpeed => attackSpeed;
        public float AttackRange => attackRange;
        
        public enum ArmorType { Unarmored, Light, Medium, Heavy, Building }
        public enum DamageType { Kinetic, Thermal, Energy, Toxic, Siege }
        
        private void Awake()
        {
            currentHealth = maxHealth;
        }
        
        private void Update()
        {
            if (healthRegen > 0 && currentHealth < maxHealth && IsAlive)
            {
                Heal(healthRegen * Time.deltaTime);
            }
        }
        
        public void TakeDamage(float incomingDamage, DamageType type = DamageType.Kinetic)
        {
            if (!IsAlive) return;
            
            float multiplier = GetDamageMultiplier(type, armorType);
            float finalDamage = Mathf.Max((incomingDamage * multiplier) - armor, 1f);
            
            currentHealth = Mathf.Max(currentHealth - finalDamage, 0f);
            OnHealthChanged?.Invoke(currentHealth, maxHealth);
            
            Debug.Log($"{gameObject.name} получил {finalDamage:F1} урона. HP: {currentHealth:F1}/{maxHealth}");
            
            if (currentHealth <= 0) Die();
        }
        
        public void Heal(float amount)
        {
            if (!IsAlive) return;
            currentHealth = Mathf.Min(currentHealth + amount, maxHealth);
            OnHealthChanged?.Invoke(currentHealth, maxHealth);
        }
        
        private void Die()
        {
            Debug.Log($"{gameObject.name} погиб!");
            OnDeath?.Invoke();
            Destroy(gameObject, 0.1f);
        }
        
        private float GetDamageMultiplier(DamageType dmg, ArmorType arm)
        {
            if (dmg == DamageType.Kinetic && arm == ArmorType.Light) return 1.5f;
            if (dmg == DamageType.Kinetic && arm == ArmorType.Heavy) return 0.5f;
            if (dmg == DamageType.Thermal && arm == ArmorType.Heavy) return 1.5f;
            if (dmg == DamageType.Siege && arm == ArmorType.Building) return 2.0f;
            return 1.0f;
        }
        
        [ContextMenu("Test: Take 20 Damage")]
        private void TestTakeDamage() => TakeDamage(20f);
        
        [ContextMenu("Test: Heal 30")]
        private void TestHeal() => Heal(30f);
    }
}