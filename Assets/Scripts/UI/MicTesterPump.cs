// MicTester için kare pompası (gizli nesne): 3 sn kayıt bitince geri çalar.
using UnityEngine;

namespace Fener.UI
{
    public class MicTesterPump : MonoBehaviour { void Update() => MicTester.Pump(); }
}
