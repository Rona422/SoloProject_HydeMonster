using System.Collections;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(Animator))]
[RequireComponent(typeof(NavMeshAgent))]
[RequireComponent(typeof(AudioSource))]
public class Enemy : MonoBehaviour
{
    [Header("手の長さ")]
    [SerializeField]
    private float handLength = 2f;

    // ターゲット
    private Transform _target;
    public Transform Target{get => _target;set{_target = value;agent.isStopped = (_target == null);}}
    [Header("Move")]
    [SerializeField] private float repathInterval = 0.1f; // 目的地更新間隔
    [SerializeField] private float stopDistance = 1.5f;    // この距離で止まる
    private float nextRepathTime;
    // 参照群
    public EnemyGenerator generator { private get; set; }
    // 内部参照群
    private Animator animator;
    private NavMeshAgent agent;
    private AudioSource audioSource;
    // 攻撃コルーチン識別キー
    private string attackCoroutineKey;
    // 自フロー
    Coroutine coroutine;
    void Awake()
    {
        animator = GetComponent<Animator>();
        agent = GetComponent<NavMeshAgent>();
        agent.stoppingDistance = stopDistance;
        audioSource = GetComponent<AudioSource>();
        attackCoroutineKey = $"{nameof(Enemy)}:Attack:{GetInstanceID()}";
        coroutine = StartCoroutine(EnemyFlow());
    }
    void OnDisable()
    {
        if (CoroutineRunner.instance != null)
            CoroutineRunner.instance.Stop(attackCoroutineKey);
    }
    private IEnumerator EnemyFlow()
    {
        while (true) {
            // 更新インターバル
            yield return new WaitForSeconds(repathInterval);
            // ターゲット未設定なら何もしない||NavMeshに乗っていない事故対策||オブジェクトが非アクティブ
            if (_target == null || !agent.isOnNavMesh || !gameObject.activeInHierarchy) yield break;
            agent.SetDestination(_target.position);
            // 攻撃距離に入っているか
            if (!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance)
            {
                // 攻撃開始
                audioSource.Stop();
                agent.isStopped = true;
                yield return CoroutineRunner.instance.RunOnce(attackCoroutineKey, AttackRoutine());
            }
            else
            {
                agent.isStopped = false;
            }
            yield return null;
        }
    }
    private System.Collections.IEnumerator AttackRoutine()
    {
        // アニメーション再生
        // SEは遅れて再生
        CoroutineRunner.instance.DelayedCall(0.6f, () =>
        AudioManager.instance.PlaySE(generator.attackSE));
        animator.SetTrigger("Attack");
        yield return new WaitForSeconds(0.6f);
        // ターゲットと自分との距離
        float distance = Vector3.Distance(_target.position, transform.position);
        // まだ攻撃範囲内ならヒット
        if (distance<=stopDistance+ handLength)
        {
            HitAttack();
        }
        else
        {
            yield return new WaitForSeconds(1.2f);
            // 攻撃範囲外なら移動再開
            animator.SetTrigger("Walk");
            audioSource.Play();
            agent.isStopped = false;
        }
    }
    private void HitAttack()
    {
        //BGM停止
        AudioManager.instance.StopBGM();
        // 自フローを止める
        StopCoroutine(coroutine);
        // エネミー勝利アニメーション
        CoroutineRunner.instance.DelayedCall(1.5f, () =>
        AudioManager.instance.PlaySE(generator.victorySE));
        animator.SetTrigger("Victory");
        // エネミーの生成を止める
        if (generator != null)
            generator.StopSpawning();
        // ゲーム終了処理
        var director = BaseScene.CurrentAs<GameDirector>();
        if (director != null)
        {
            director.IsWin = false;
            director.IsEndGame = true;
        }
    }
}
