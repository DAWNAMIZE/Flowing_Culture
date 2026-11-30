using System;
using UnityEngine;

/// <summary>
/// Health with fall damage and drowning. Drives the on-screen health bar.
/// </summary>
public class PlayerHealth : MonoBehaviour
{
    [Header("Health")]
    [SerializeField] private float maxHealth = 100f;

    [Header("Hazards")]
    [SerializeField] private float waterTopY = 3.74f;
    [SerializeField] private float drownDepth = 0.55f;
    [SerializeField] private float drownDamagePerSecond = 18f;
    [SerializeField] private float fallDamageThreshold = 7f;
    [SerializeField] private float fallDamagePerMeter = 8f;

    public event Action<float, float> OnHealthChanged;
    public event Action OnDied;

    public float Current { get; private set; }
    public float Max { get { return maxHealth; } }
    public bool IsAlive { get { return Current > 0f; } }

    private CharacterController controller;
    private float highestAirborneY;
    private bool wasGrounded = true;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        Current = maxHealth;
        highestAirborneY = transform.position.y;
    }

    private void Start()
    {
        NotifyChanged();
    }

    private void Update()
    {
        if (GameManager.Instance == null || !GameManager.Instance.IsPlaying) return;
        if (Current <= 0f) return;

        bool inBoat = BoatController.IsControlling;

        if (!inBoat && transform.position.y < waterTopY - drownDepth)
        {
            TakeDamage(drownDamagePerSecond * Time.deltaTime);
        }

        if (controller != null && controller.enabled)
        {
            bool grounded = controller.isGrounded;

            if (!grounded)
            {
                if (transform.position.y > highestAirborneY) highestAirborneY = transform.position.y;
            }
            else
            {
                if (!wasGrounded)
                {
                    float fallDistance = highestAirborneY - transform.position.y;
                    if (fallDistance > fallDamageThreshold)
                    {
                        float damage = (fallDistance - fallDamageThreshold) * fallDamagePerMeter;
                        TakeDamage(damage);
                    }
                }
                highestAirborneY = transform.position.y;
            }

            wasGrounded = grounded;
        }
    }

    public void TakeDamage(float amount)
    {
        if (amount <= 0f || Current <= 0f) return;

        Current = Mathf.Max(0f, Current - amount);
        NotifyChanged();

        if (Current <= 0f && OnDied != null) OnDied.Invoke();
    }

    public void Heal(float amount)
    {
        if (amount <= 0f) return;
        Current = Mathf.Min(maxHealth, Current + amount);
        NotifyChanged();
    }

    public void ResetHealth()
    {
        Current = maxHealth;
        highestAirborneY = transform.position.y;
        wasGrounded = true;
        NotifyChanged();
    }

    public void SetHealth(float value)
    {
        Current = Mathf.Clamp(value, 0f, maxHealth);
        NotifyChanged();
    }

    public void ResetFallTracking()
    {
        highestAirborneY = transform.position.y;
        wasGrounded = true;
    }

    private void NotifyChanged()
    {
        if (OnHealthChanged != null) OnHealthChanged(Current, maxHealth);
    }
}
