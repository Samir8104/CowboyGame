using UnityEngine;
using TMPro;

public class playerHealthScript : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI healthText;
    [SerializeField] private float maxHP;
    [SerializeField] private float bulletDamage;
    [SerializeField] private float healthPackHeal;
    [SerializeField] private float passiveHealTimer; // in seconds
    [SerializeField] private float healPerInterval; 
    [SerializeField] private float healingInterval; // in seconds

    private bool inCombat;
    private float timeSinceLastHit = 0f;
    private float timeBetweenHeals = 0f;
    public float actualHP;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        actualHP = maxHP;
        healthText.text = "HP: " + actualHP;
        inCombat = false;
    }

    // Update is called once per frame
    void Update()
    {
        if (inCombat) // Basic combat timer, activating once the player takes damage
        {
            CombatTimer();
        }
        else
        {
            if (actualHP < maxHP) // Stops running once you're full health
            {
                PassiveHealing();
            }
        }
    }

    private void CombatTimer()
    {
        // passiveHealTimer is time it takes until player is considered no longer "in combat"
        if (timeSinceLastHit > passiveHealTimer)
        {
            inCombat = false;
        }
        else
        {
            timeSinceLastHit += Time.deltaTime;
        }
    }

    private void PassiveHealing()
    {
        // Heal an amount in specified intervals, rather than continuously
        if (timeBetweenHeals > healingInterval)
        {
            actualHP += healPerInterval;
            if (actualHP > maxHP) // No overhealing
            {
                actualHP = maxHP;
            }
            healthText.text = "HP: " + actualHP;
            timeBetweenHeals = 0f;
        }
        else
        {
            timeBetweenHeals += Time.deltaTime;
        }
    }

    public void TakeDamage()
    {
        actualHP -= bulletDamage;
        if (actualHP <= 0) // Check for death only when damage is taken
        {
            Destroy(gameObject);
        }
        healthText.text = "HP: " + actualHP; // Only update when health changes
        inCombat = true; // Taking damage = In combat (for the sake of passive healing)
        timeSinceLastHit = 0f;
    }

    private void OnTriggerEnter(Collider collision)
    {
        if (collision.gameObject.tag == "Enemy Bullet") // Bullet tag = Take damage
        {
            Destroy(collision.gameObject);
        }
        if (collision.gameObject.tag == "Health Item") // Health tag = Heal damage
        {
            Destroy(collision.gameObject);
            actualHP += healthPackHeal;
            if (actualHP > maxHP) // No overhealing
            {
                actualHP = maxHP;
            }
            healthText.text = "HP: " + actualHP; // Only update when health changes
        }
    }
}
