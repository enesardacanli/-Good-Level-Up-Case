using UnityEngine;
using System.Collections;

public class AutoDestroy : MonoBehaviour
{
    private ParticleSystem ps;

    
    private void OnEnable()
    {
        if (ps == null) ps = GetComponent<ParticleSystem>();

        float delay = 1f; 

        if (ps != null)
        {
            
            delay = ps.main.duration + ps.main.startLifetime.constantMax;
            ps.Play(); 
        }

        
        StartCoroutine(DespawnAfterDelay(delay));
    }

    private IEnumerator DespawnAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);

        
        if (PoolManager.Instance != null)
        {
            PoolManager.Instance.Despawn(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }
}