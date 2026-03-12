using UnityEngine;
using UnityEngine.AI;

public class EnemyGenerator : MonoBehaviour
{
    #region Reference
    [Header("エネミーが参照するデータ")]
    [SerializeField]
    public SeDef attackSE;
    [SerializeField]
    public SeDef victorySE;
    [Header("Enemy/生成する敵プレファブ")]
    [SerializeField] 
    private GameObject enemyPrefab;
    private GameObject nowEnemyInstance;
    [Header("Player/基準(中心)になるプレイヤーTransform")]
    [SerializeField] 
    private Transform player;
    [Header("NavMesh Filter/生成を許可するNavMesh Areaマスク")]
    [SerializeField] private int areaMask = NavMesh.AllAreas;
    #endregion

    #region CoolTimeParameter
    [Header("Control")]
    [Header("再生成クールタイム(秒) 最小")]
    [Min(0f)]
    [SerializeField] private float respawnCoolTimeMin = 10f;
    [Header("再生成クールタイム(秒) 最大")]
    [Min(0f)]
    [SerializeField] private float respawnCoolTimeMax = 12f;
    #endregion

    #region SpawnParameter
    [Header("Spawn")]
    [Header("ドーナツ内側半径")]
    [SerializeField] private float innerRadius = 8f;
    [Header("ドーナツ外側半径")]
    [SerializeField] private float outerRadius = 12f;
    [Header("NavMesh.SamplePositionの許容ズレ")]
    [SerializeField] private float sampleMaxDistance = 20f;
    [Header("多いほど湧きやすいが重くなる")]
    [SerializeField] private int maxTries = 5;
    #endregion

    // 処理本体用
    private Coroutine respawnCoroutine;

    public void SetPlayer(Transform playerTransform)
    {
        player = playerTransform;
    }
    void OnEnable()
    {
        respawnCoroutine = StartCoroutine(RespawnLoop());
    }
    void OnDisable()
    {
        DestroyNowEnemy();
        if (respawnCoroutine != null)
        {
            StopCoroutine(respawnCoroutine);
            respawnCoroutine = null;
        }
    }

    public void StopSpawning()
    {
        if (respawnCoroutine != null)
        {
            StopCoroutine(respawnCoroutine);
            respawnCoroutine = null;
        }
    }

    private void DestroyNowEnemy()
    {
        if (nowEnemyInstance != null)
        {
            Destroy(nowEnemyInstance);
            nowEnemyInstance = null;
        }
    }
    // 敵再生成ループコルーチン
    private System.Collections.IEnumerator RespawnLoop()
    {
        // 最初に生成
        DestroyNowEnemy();
        TrySpawnEnemy();
        while (true)
        {
            float wait = GetRespawnCoolTime();
            // 指定秒数待機
            yield return new WaitForSeconds(wait);
            // 既存の敵を削除
            DestroyNowEnemy();
            //  新しい敵を生成
            TrySpawnEnemy();
        }
    }
    // 再生成クールタイムをランダムに取得する
    private float GetRespawnCoolTime()
    {
        float min = respawnCoolTimeMin;
        float max = respawnCoolTimeMax;
        if (max < min) max = min;
        float coolTime = Random.Range(min, max);
        Debug.Log("Enemy Respawn CoolTime: " + coolTime.ToString("F2") + " seconds");
        return coolTime;
    }
    // プレイヤーの周囲に敵を生成する
    public bool TrySpawnEnemy()
    {
        if (player == null || enemyPrefab == null) return false;
        // 内側半径が外側半径より大きい場合は補正
        if (outerRadius < innerRadius) outerRadius = innerRadius;
        // プレイヤー位置を中心にする
        Vector3 origin = player.position;
        // 最大試行回数だけランダムな点を試す
        for (int i = 0; i < maxTries; i++)
        {
            // ランダムな方向ベクトルを生成
            Vector3 candidate;
            {
                Vector2 dir = Random.insideUnitCircle.normalized;
                // ゼロベクトルは無視
                if (dir.sqrMagnitude < 1e-6f) continue;
                // ドーナツ状のランダムな距離を生成
                float r = Mathf.Sqrt(Random.Range(innerRadius * innerRadius, outerRadius * outerRadius));
                // 3D座標に変換
                candidate = origin + new Vector3(dir.x, 0f, dir.y) * r;
            }
            // 取得した点からsampleMaxDistance分の範囲でNavMesh上の位置を探す
            if (!NavMesh.SamplePosition(candidate, out NavMeshHit hit, sampleMaxDistance, areaMask))
                continue;
            // プレイヤーまで到達可能なルートがあるかチェック
            if (!CanReachTarget(hit.position, player.position))
                continue;
            nowEnemyInstance = EnemyInstantiate(enemyPrefab, hit.position, Quaternion.identity);
            return true;
        }
        return false;
    }
    // NavMesh上で目的地に到達可能かどうか
    private bool CanReachTarget(Vector3 from, Vector3 to)
    {
        var path = new NavMeshPath();
        if (!NavMesh.CalculatePath(from, to, areaMask, path))
            return false;
        return path.status == NavMeshPathStatus.PathComplete;
    }
    // 敵を生成する
    private GameObject EnemyInstantiate(GameObject original, Vector3 position, Quaternion rotation)
    {
        Debug.Log("Enemy Instantiate at " + position.ToString());
        GameObject instance = Instantiate(original, position, rotation);
        Enemy enemy;
        // Enemyコンポーネントを確実に持っている状態にする
        {
            enemy = instance.GetComponent<Enemy>();
            if (enemy == null)
            {
                enemy = instance.AddComponent<Enemy>();
            }
        }
        enemy.Target = player;
        enemy.generator = this;
        return instance;
    }
}
