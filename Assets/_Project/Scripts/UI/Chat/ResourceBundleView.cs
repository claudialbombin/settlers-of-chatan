using Chatan.Core;
using UnityEngine;

namespace Chatan.UI
{
    /// <summary>Row of icons with the resources of one side of a deal.</summary>
    public class ResourceBundleView : MonoBehaviour
    {
        [Tooltip("One per resource type.")]
        [SerializeField] private ResourceSlotView[] slots;

        /// <summary>Shows only the resources that are part of the bundle.</summary>
        public void Show(ResourceBundle bundle)
        {
            foreach (ResourceSlotView slot in slots)
            {
                int amount = bundle[slot.Type];
                slot.gameObject.SetActive(amount > 0);
                if (amount > 0)
                {
                    slot.SetAmount(amount);
                }
            }
        }
    }
}
