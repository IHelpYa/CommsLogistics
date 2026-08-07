using System;
using UnityEngine;

namespace CommsLogistics
{
    // This attribute tells KSP to add this module to all career, science, and sandbox saves, 
    // and to run it in Flight, the Space Center, and the Tracking Station.
    [KSPScenario(ScenarioCreationOptions.AddToAllGames, GameScenes.FLIGHT, GameScenes.SPACECENTER, GameScenes.TRACKSTATION)]
    public class CommsLogisticsScenario : ScenarioModule
    {
        // -------------------------
        // SAVE DATA
        // -------------------------
        public override void OnSave(ConfigNode node)
        {
            base.OnSave(node);

            // Iterate through your active transfers and create a ConfigNode for each one
            foreach (Transfer transfer in CommsLogisticsMono.Transfers)
            {
                ConfigNode transferNode = node.AddNode("LOGISTICS_TRANSFER");

                transferNode.AddValue("SenderVesselId", transfer.SenderVesselId.ToString());
                transferNode.AddValue("ReceiverVesselId", transfer.ReceiverVesselId.ToString());
                transferNode.AddValue("Resource", transfer.Resource);
                transferNode.AddValue("MaxRate", transfer.MaxRate);
                transferNode.AddValue("CurrentRate", transfer.CurrentRate);
                transferNode.AddValue("Enabled", transfer.Enabled);
                transferNode.AddValue("Paused", transfer.Paused);
                transferNode.AddValue("TotalTransferred", transfer.TotalTransferred);
            }

            Debug.Log($"[CommsLogistics] Saved {CommsLogisticsMono.Transfers.Count} active transfers to persistence.");
        }

        // -------------------------
        // LOAD DATA
        // -------------------------
        public override void OnLoad(ConfigNode node)
        {
            base.OnLoad(node);

            // Clear the list first so we don't duplicate entries if OnLoad is called multiple times
            CommsLogisticsMono.Transfers.Clear();

            // Find all nodes we saved previously
            ConfigNode[] transferNodes = node.GetNodes("LOGISTICS_TRANSFER");

            foreach (ConfigNode tNode in transferNodes)
            {
                Transfer transfer = new Transfer();

                // Safely parse GUIDs
                if (tNode.HasValue("SenderVesselId"))
                    transfer.SenderVesselId = new Guid(tNode.GetValue("SenderVesselId"));

                if (tNode.HasValue("ReceiverVesselId"))
                    transfer.ReceiverVesselId = new Guid(tNode.GetValue("ReceiverVesselId"));

                // Parse Strings
                if (tNode.HasValue("Resource"))
                    transfer.Resource = tNode.GetValue("Resource");

                // Safely parse Doubles
                if (tNode.HasValue("MaxRate") && double.TryParse(tNode.GetValue("MaxRate"), out double maxRate))
                    transfer.MaxRate = maxRate;

                if (tNode.HasValue("CurrentRate") && double.TryParse(tNode.GetValue("CurrentRate"), out double currentRate))
                    transfer.CurrentRate = currentRate;

                if (tNode.HasValue("TotalTransferred") && double.TryParse(tNode.GetValue("TotalTransferred"), out double totalTransferred))
                    transfer.TotalTransferred = totalTransferred;

                // Safely parse Booleans
                if (tNode.HasValue("Enabled") && bool.TryParse(tNode.GetValue("Enabled"), out bool enabled))
                    transfer.Enabled = enabled;

                if (tNode.HasValue("Paused") && bool.TryParse(tNode.GetValue("Paused"), out bool paused))
                    transfer.Paused = paused;

                // Add it back to your main list
                CommsLogisticsMono.Transfers.Add(transfer);
            }

            Debug.Log($"[CommsLogistics] Loaded {CommsLogisticsMono.Transfers.Count} active transfers from persistence.");
        }
    }
}