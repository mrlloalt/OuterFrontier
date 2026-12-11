using System.Collections.Generic;
using UnityEngine;

public class FireDangerZone : MonoBehaviour
{
    // NOVO: registro estático pra evitar FindObjectsByType em loops
    public static readonly List<FireDangerZone> All = new List<FireDangerZone>();

    void OnEnable()
    {
        if (!All.Contains(this)) All.Add(this);
    }

    void OnDisable()
    {
        All.Remove(this);
    }

    private void OnTriggerEnter(Collider other)
    {
        EnemyAISimple enemy = other.GetComponent<EnemyAISimple>();
        if (enemy != null) enemy.EnterFireZone(this);
    }

    private void OnTriggerExit(Collider other)
    {
        EnemyAISimple enemy = other.GetComponent<EnemyAISimple>();
        if (enemy != null) enemy.ExitFireZone(this);
    }
}