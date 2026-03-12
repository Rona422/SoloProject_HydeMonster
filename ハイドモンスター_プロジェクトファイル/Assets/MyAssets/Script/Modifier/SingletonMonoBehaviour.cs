using UnityEngine;

public abstract class SingletonMonoBehaviour<T> : MonoBehaviour where T : MonoBehaviour
{
    protected static T _instance;
    public static T instance
    {
        get
        {
            if (_instance == null)
            {
                // ÉVÅ[ÉìÇ©ÇÁåüçı
                _instance = FindAnyObjectByType<T>();
                // å©Ç¬Ç©ÇÁÇ»ÇØÇÍÇŒé©ìÆê∂ê¨
                if (_instance == null)
                {
                    var go = new GameObject(typeof(T).Name);
                    _instance = go.AddComponent<T>();
                }
            }
            return _instance;
        }
    }
    public static bool TryGet(out T inst)
    {
        inst = instance;
        return inst != null;
    }
    protected virtual void Awake()
    {
        if (_instance == null)
        {
            _instance = this as T;
        }
        else if (_instance != this)
        {
            Destroy(gameObject);
        }
    }
}