using UnityEngine;
using System.Collections.Generic;
using System.Collections;

public class QuestManager : MonoBehaviour
{
    [System.Serializable]
    public sealed class QuestDefinition
    {
        [Header("番号")]
        public int questNumber=-1;
        [Header("テキスト")]
        [TextArea]
        public string questText="";
        [Header("位置")]
        public Transform questPoint=null;
    }
    #region Reference
    [Header("QuestAreaのプレハブ")]
    [SerializeField]
    private GameObject questAreaPrefab;
    [Header("Questテキストを表示するUI")]
    [SerializeField]
    private TMPro.TextMeshProUGUI questTextUI;
    [Header("Questクリア時のSE")]
    [SerializeField]
    private SeDef questClearSE;
    [Header("Quest一覧（番号・テキスト・場所）")]
    [SerializeField]
    private List<QuestDefinition> quests;
    #endregion
    // 今のクエスト
    private QuestArea questAreaInstance;
    // 今のクエスト番号
    private int currentQuestIndex=0;
    // 処理本体用
    private Coroutine Coroutine;
    void Start()
    {
        // クエスト開始
        StartQuestFlow();
    }
    void OnEnable()
    {
        StartQuestFlow();
    }
    void OnDisable()
    {
        StopQuestFlow();
    }
    public void StartQuestFlow()
    {
        // 一度停止してから開始
        StopQuestFlow();
        Coroutine = StartCoroutine(QuestFlow());
    }
    public void StopQuestFlow()
    {
        // クエストフロー及び現在のクエスト停止
        if (Coroutine != null)
        {
            StopCoroutine(Coroutine);
            Coroutine = null;
        }
        if (questAreaInstance != null)
        {
            Destroy(questAreaInstance.gameObject);
            questAreaInstance = null;
        }
    }
    // クエストフロー
    private IEnumerator QuestFlow()
    {
        // クエストエリアのプレハブがない場合はクエスト開始できない
        if (questAreaPrefab == null) yield break;
        QuestDefinition clearQuest = new QuestDefinition() { questText = "" };
        while (true)
        {
            // クエスト番号に該当するクエストをランダムに1つ取得
            var quest = FindRandomQuestByNumber(currentQuestIndex);
            // クエスト適用
            if (ApplyQuest(quest))
            {
                // クエストエリアに入るまで待機
                yield return new WaitUntil(() => questAreaInstance == null || questAreaInstance.isInArea);
                // クエストクリアSE再生
                if (questClearSE != null)
                    AudioManager.instance.PlaySE(questClearSE);
                // クエストクリア通知
                var director = BaseScene.CurrentAs<GameDirector>();
                if (director != null)
                    director.EventQuest(currentQuestIndex);
                // クエスト番号を更新して次のクエストへ
                currentQuestIndex++;
            }
            // クエストが見つからない場合及びクエストが適用できない場合はクエスト終了
            else
            {
                // まっさらなクエストを適用
                ApplyQuest(new QuestDefinition());
                // ゲームクリア処理
                GameDirector director = BaseScene.CurrentAs<GameDirector>();
                if (director != null)
                {
                    director.IsWin = true;
                    director.IsEndGame = true;
                }
                yield break;
            }
        }
    }
    // クエスト適用
    private bool ApplyQuest(QuestDefinition quest)
    {
        if(quest == null)
        {
            return false;
        }
        // クエストテキストUIにクエスト番号とクエストテキストを表示
        if (questTextUI != null)
        {
            questTextUI.text = "Quest " + $"{currentQuestIndex}： {quest.questText}";
        }
        // 文字がない場合はクエストテキストUIを空にする
        else
        {
            questTextUI.text = string.Empty;
        }
        // 今あるクエストエリアを削除
        if (questAreaInstance != null)
        {
            Destroy(questAreaInstance.gameObject);
            questAreaInstance = null;
        }
        // クエストエリアを適用することが出来るかどうか
        if (questAreaPrefab == null || quest.questPoint == null)
        {
            return false;
        }
        else
        {
            // クエストエリアのプレハブをクエストポイントに生成してクエストエリアインスタンスを取得
            var go = Instantiate(questAreaPrefab, quest.questPoint.position, quest.questPoint.rotation, quest.questPoint);
            // クエストエリアインスタンスを取得
            {
                questAreaInstance = go.GetComponent<QuestArea>();
                if (questAreaInstance == null)
                    questAreaInstance = go.AddComponent<QuestArea>();
            }
            return true;
        }
    }
    // クエスト番号に該当するクエストをランダムに1つ返す
    private QuestDefinition FindRandomQuestByNumber(int questNumber)
    {
        if (quests == null || quests.Count == 0)
            return null;
        // クエスト番号に該当するクエストを全て抽出
        var candidates = new List<QuestDefinition>();
        foreach (var q in quests)
        {
            if (q != null && q.questNumber == questNumber)
                candidates.Add(q);
        }
        // 抽出されたクエストがあるかどうか
        if (candidates.Count != 0)
        {
            // 抽出されたクエストの中からランダムに1つ返す
            return candidates[Random.Range(0, candidates.Count)];
        }
        else
        {
            // 抽出されたクエストがない場合はnullを返す
            return null;
        }
    }
}
