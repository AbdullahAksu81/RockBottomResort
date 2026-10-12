using UnityEngine;

namespace RockBottom.Core
{
    /// <summary>In the scene: hands the balance asset to <see cref="Balance"/> before anything else runs.</summary>
    [DefaultExecutionOrder(-1000)]
    public class BalanceHolder : MonoBehaviour
    {
        [SerializeField] GameBalanceProfile profile;
        void Awake() { if (profile != null) Balance.P = profile; }
    }
}
