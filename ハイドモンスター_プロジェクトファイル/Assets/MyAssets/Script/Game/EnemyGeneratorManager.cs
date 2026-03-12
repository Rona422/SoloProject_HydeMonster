using UnityEngine;
using System.Collections.Generic;

public class EnemyGeneratorManager : SingletonMonoBehaviour<EnemyGeneratorManager>
{
    [Header("éQè∆")]
    [SerializeField]
    private Transform player;
    [SerializeField]
    private GameObject enemyGeneratorPrefab;

    [Header("ê∂ê¨çœÇ›EnemyGeneratoràÍóó")]
    [SerializeField]
    private List<EnemyGenerator> enemyGenerators = new();
    public void SpawnOne()
    {
        if (enemyGeneratorPrefab == null)
            return;

        GameObject go = Instantiate(enemyGeneratorPrefab, transform);
        go.transform.localPosition = Vector3.zero;
        go.transform.localRotation = Quaternion.identity;
        var gen = go.GetComponent<EnemyGenerator>();
        if (gen == null)
            gen = go.AddComponent<EnemyGenerator>();

        if (player != null)
            gen.SetPlayer(player);

        enemyGenerators.Add(gen);
    }
    public void SetPaused(bool isPaused)
    {
        if (enemyGenerators == null)
            return;

        for (int i = enemyGenerators.Count - 1; i >= 0; i--)
        {
            var g = enemyGenerators[i];
            if (g == null)
            {
                enemyGenerators.RemoveAt(i);
                continue;
            }

            g.enabled = !isPaused;
            if (isPaused)
                g.StopSpawning();
        }
    }
}
