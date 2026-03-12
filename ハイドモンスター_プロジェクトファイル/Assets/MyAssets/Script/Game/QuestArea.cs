using UnityEngine;

public class QuestArea : MonoBehaviour
{
    // ’†‚É“ü‚Á‚Ä‚«‚½‚çtrue
    [SerializeField]
    public bool isInArea { get;private set; } = false;
    void OnTriggerEnter(Collider other)
    {
        if (other.gameObject.layer == LayerMask.NameToLayer("Player"))
        {
            isInArea = true;
        }
        
    }
    void OnTriggerExit(Collider other)
    {
        if (other.gameObject.layer == LayerMask.NameToLayer("Player"))
        {
            isInArea = false;
        }
    }
}
