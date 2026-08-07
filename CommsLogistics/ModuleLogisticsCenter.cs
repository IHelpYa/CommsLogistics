using UnityEngine;

namespace CommsLogistics
{
    public class ModuleLogisticsCenter : PartModule
    {
        [KSPEvent(guiActive = true, guiName = "Open Logistics")]
        public void OpenLogistics()
        {
            Debug.Log("[CommsLogistics] Logistics button clicked.");

            CommsLogisticsMono.Instance.OpenWindow(vessel);
        }
    }
}