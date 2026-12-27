using System.Collections;
using UnityEngine;
using Zenject;

public class LightFireplace : MonoBehaviour
{
    private int _needToItems = 15;
    private float _timeFireplace = 20f;
    private float _powerFireplace = 0.175f;
    private float _radius = 2f;
    private LayerMask _playerLayer;

    private bool activeFireplace = false;
    private float maxTime;
    private Coroutine temperatureCoroutine;

    [Inject]
    public void Contruct(PlayerSettings playerSettings , FireplaceSettings fireplaceSettings)
    {
        _needToItems = fireplaceSettings.NeedToItems;
        _timeFireplace = fireplaceSettings.TimeFireplace;
        _powerFireplace = fireplaceSettings.PowerFireplace;
        _radius = fireplaceSettings.Radius;
        _playerLayer = playerSettings.PlayerLayer;
    }

    private void Start()
    {
        maxTime = _timeFireplace;
    }

    private void Update()
    {
        if (activeFireplace)
        {
            if (_timeFireplace > 0)
            {
                _timeFireplace -= Time.deltaTime;
            }
            else
            {
                activeFireplace = false;
                _timeFireplace = maxTime;
                _needToItems = 15;

                if (temperatureCoroutine != null)
                {
                    StopCoroutine(temperatureCoroutine);
                    temperatureCoroutine = null;
                }
            }
        }
    }

    public void ThrowAnObject(int amount)
    {
        _needToItems -= amount;

        if (_needToItems <= 0 && !activeFireplace)
        {
            activeFireplace = true;
            temperatureCoroutine = StartCoroutine(UpdateTemperature());
        }
    }

    private IEnumerator UpdateTemperature()
    {
        while (activeFireplace)
        {
            ApplyTemperatureEffect();
            yield return new WaitForSeconds(1f);
        }
    }

    private void ApplyTemperatureEffect()
    {
        Collider[] hits = Physics.OverlapSphere(transform.position, _radius, _playerLayer);

        foreach (var hit in hits)
        {
            if (hit.TryGetComponent(out TemperatureScale temperatureScale))
            {
                temperatureScale.SetTemperature(-_powerFireplace);
            }
        }
    }
}