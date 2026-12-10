// Sahnede EventSystem yoksa yeni Input System modülüyle bir tane oluşturur (eski Input Manager kullanılmaz).
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace Fener.UI
{
    [DefaultExecutionOrder(-200)]
    public class UIEventSystemGuard : MonoBehaviour
    {
        void Awake() { Ensure(); }

        public static EventSystem Ensure()
        {
            var es = EventSystem.current != null ? EventSystem.current : FindAnyObjectByType<EventSystem>();
            if (es != null)
            {
                if (es.GetComponent<BaseInputModule>() == null) AddModule(es.gameObject);
                return es;
            }
            var go = new GameObject("EventSystem");
            es = go.AddComponent<EventSystem>();
            AddModule(go);
            return es;
        }

        static void AddModule(GameObject go)
        {
            var m = go.AddComponent<InputSystemUIInputModule>();
            if (m.actionsAsset == null) m.AssignDefaultActions();
        }
    }
}
