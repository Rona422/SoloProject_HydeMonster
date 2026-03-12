using UnityEngine;
public class YawFollow : MonoBehaviour
{
    [SerializeField] Transform target;
    void Update()
    {
        if (target == null) return;
        Vector3 euler = transform.eulerAngles;
        euler.y = target.eulerAngles.y;
        transform.eulerAngles = euler;
    }
}
