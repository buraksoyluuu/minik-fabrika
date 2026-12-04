#if MF_QA
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;

namespace MinikFabrika.Game
{
    /// <summary>Yalnız test APK'sı: her dokunuşta UI'da en üstteki hedefleri loglar.</summary>
    public sealed class QaProbe : MonoBehaviour
    {
        private readonly List<RaycastResult> _hits = new List<RaycastResult>();
        private void Update()
        {
            if (!Input.GetMouseButtonDown(0) || EventSystem.current == null) return;
            var e = new PointerEventData(EventSystem.current) { position = Input.mousePosition };
            _hits.Clear(); EventSystem.current.RaycastAll(e, _hits);
            Debug.Log("[QA] down " + (int)e.position.x + "," + (int)e.position.y + " → " +
                      string.Join(" | ", _hits.Take(4).Select(h => h.gameObject.name + "<" + (h.gameObject.transform.parent ? h.gameObject.transform.parent.name : "") )));
        }
    }
}
#endif
