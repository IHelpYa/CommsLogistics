using CommNet;
using Contracts.Predicates;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace CommsLogistics
{
    [KSPAddon(KSPAddon.Startup.Flight, false)]
    public class CommsLogisticsMono : MonoBehaviour
    {
        public static CommsLogisticsMono Instance;

        public void Awake()
        {
            Instance = this;
        }

        public void OpenWindow(Vessel receiver)
        {
            Debug.Log($"[CommsLogistics] Open Window Command From Vessel {receiver.id},name {receiver.vesselName}");
            showWindow = true;
        }

        //Reciver Vessel
        Vessel ActiveVessel = FlightGlobals.ActiveVessel;
        bool ActiveComm;
        Guid activevesselId;
        public double LastEC;
        public double NetECPerSecond;

        // Sender Vessel
        Vessel TargetVessel;
        bool TargetComm;
        Guid TargetvesselId;
        float timer = 0f;

        // Transfers list
        public static List<Transfer> Transfers = new List<Transfer>();

        public const double EcPerKgPerSecond = 2.5;
        public const int powerConsumption = 25;
        public const double transferrate = 1.0;
        public double timemultiply = Time.deltaTime;

        private bool showWindow = false;
        // Increased height to 600f to make room for the transfer list
        private Rect windowRect = new Rect(Screen.width / 2f - 250f, Screen.height / 2f - 300f, 500f, 600f);
        private Vector2 vesselScroll;
        private Vector2 transferScroll; // Added scroll vector for the transfers list
        private Guid? SelectedSenderId = null;
        private string SelectedResource = null;
        private double TransferRate = 1.0;
        private TransferResult LastTransferResult = TransferResult.Success;

        public void Update()
        {
            ActiveVessel = FlightGlobals.ActiveVessel;
            ActiveComm = ActiveVessel.connection != null && ActiveVessel.connection.IsConnected;
            activevesselId = ActiveVessel.id;
            double ec = GetResourceAmount(ActiveVessel, "ElectricCharge");
            double dt = Time.time;
            NetECPerSecond = (ec - LastEC) / dt;
            LastEC = ec;
            if (TargetVessel != null)
            {
                TargetComm = TargetVessel.connection != null && TargetVessel.connection.IsConnected;
                TargetvesselId = TargetVessel.id;
            }
            if (Input.GetKeyDown(KeyCode.L))
                showWindow = !showWindow;
            timer += Time.deltaTime;

            if (timer >= 1f)
            {
                foreach (Transfer transfer in Transfers)
                {
                    TransferResult processor = ProcessTransfer(transfer, timer);
                    Debug.Log($"[CommsLogistics] Process Transfer Has Been Done, {processor}");
                }
                timer = 0f;
            }
        }

        public void OnGUI()
        {
            if (!showWindow)
                return;

            windowRect = GUILayout.Window(
                GetInstanceID(),
                windowRect,
                DrawWindow,
                "Comms Logistics");
        }

        public void OpenLogisticsWindow(Vessel receiver)
        {
            if (receiver == null)
                return;

            ActiveVessel = receiver;

            SelectedSenderId = null;
            SelectedResource = null;
            TransferRate = 1.0;

            LastTransferResult = TransferResult.Success;

            showWindow = true;
        }

        public void CloseLogisticsWindow()
        {
            showWindow = false;

            SelectedSenderId = null;
            SelectedResource = null;
        }

        private void DrawWindow(int windowID)
        {
            Vessel receiver = FlightGlobals.FindVessel(
                ActiveVessel != null
                    ? ActiveVessel.id
                    : Guid.Empty
            );

            // -------------------------
            // HEADER
            // -------------------------

            GUILayout.BeginHorizontal();

            GUILayout.Label(
                "Create Logistics Transfer",
                GUILayout.ExpandWidth(true)
            );

            if (GUILayout.Button("X", GUILayout.Width(30)))
            {
                CloseLogisticsWindow();
                GUIUtility.ExitGUI();
            }

            GUILayout.EndHorizontal();

            GUILayout.Space(5);

            // -------------------------
            // RECEIVER
            // -------------------------

            GUILayout.BeginHorizontal();

            GUILayout.Label(
                "Receiver:",
                GUILayout.Width(70)
            );

            if (receiver != null)
            {
                GUILayout.Label(receiver.vesselName);
            }
            else
            {
                GUILayout.Label("Invalid Vessel");
            }

            GUILayout.EndHorizontal();

            GUILayout.Space(10);

            // -------------------------
            // SENDER
            // -------------------------

            GUILayout.Label("Sender:");

            vesselScroll = GUILayout.BeginScrollView(
                vesselScroll,
                GUILayout.Height(130)
            );

            if (receiver != null)
            {
                foreach (Vessel vessel in FlightGlobals.Vessels)
                {
                    if (vessel == null)
                        continue;

                    // Don't allow the receiver to be its own sender.
                    if (vessel.id == receiver.id)
                        continue;

                    // Only logistics centers.
                    if (!vessel.HasPartModule(typeof(ModuleLogisticsCenter)))
                    {
                        continue;
                    }

                    bool selected =
                        SelectedSenderId.HasValue &&
                        SelectedSenderId.Value == vessel.id;

                    string vesselName = selected
                        ? "> " + vessel.vesselName
                        : vessel.vesselName;

                    if (GUILayout.Button(
                        vesselName,
                        GUILayout.ExpandWidth(true)
                    ))
                    {
                        SelectedSenderId = vessel.id;
                        TargetVessel = vessel;
                    }
                }
            }

            GUILayout.EndScrollView();

            // -------------------------
            // SELECTED SENDER
            // -------------------------

            GUILayout.Space(5);

            GUILayout.BeginHorizontal();

            GUILayout.Label(
                "Selected:",
                GUILayout.Width(70)
            );

            if (SelectedSenderId.HasValue)
            {
                Vessel sender =
                    FlightGlobals.FindVessel(SelectedSenderId.Value);

                GUILayout.Label(
                    sender != null
                        ? sender.vesselName
                        : "Invalid Vessel"
                );
            }
            else
            {
                GUILayout.Label("None");
            }

            GUILayout.EndHorizontal();

            GUILayout.Space(10);

            // -------------------------
            // RESOURCE
            // -------------------------

            GUILayout.Label("Resource:");

            if (SelectedResource == null)
            {
                GUILayout.Label("None selected");
            }
            else
            {
                GUILayout.Label(SelectedResource);
            }

            GUILayout.BeginHorizontal();

            foreach (PartResourceDefinition resource
                in PartResourceLibrary.Instance.resourceDefinitions)
            {
                if (GUILayout.Button(
                    resource.name,
                    GUILayout.Width(90)
                ))
                {
                    SelectedResource = resource.name;
                }
            }

            GUILayout.EndHorizontal();

            GUILayout.Space(10);

            // -------------------------
            // TRANSFER RATE
            // -------------------------

            GUILayout.BeginHorizontal();

            GUILayout.Label(
                "Rate:",
                GUILayout.Width(50)
            );

            TransferRate = GUILayout.HorizontalSlider(
                (float)TransferRate,
                0.0f,
                10.0f
            );

            GUILayout.Label(
                TransferRate.ToString("F2") + "/s",
                GUILayout.Width(60)
            );

            GUILayout.EndHorizontal();

            GUILayout.Space(10);

            // -------------------------
            // CREATE BUTTON
            // -------------------------

            bool canCreate =
                receiver != null &&
                SelectedSenderId.HasValue &&
                SelectedResource != null &&
                TransferRate > 0;

            GUI.enabled = canCreate;

            if (GUILayout.Button(
                "Create Transfer",
                GUILayout.Height(35)
            ))
            {
                Transfer transfer = new Transfer();

                transfer.SenderVesselId =
                    SelectedSenderId.Value;

                transfer.ReceiverVesselId =
                    receiver.id;

                transfer.Resource =
                    SelectedResource;

                transfer.MaxRate =
                    TransferRate;

                transfer.CurrentRate =
                    TransferRate;

                transfer.Enabled = true;
                transfer.Paused = false;
                transfer.TotalTransferred = 0;

                Transfers.Add(transfer);

                LastTransferResult =
                    TransferResult.Success;
            }

            GUI.enabled = true;

            GUILayout.Space(10);

            // -------------------------
            // ACTIVE TRANSFERS
            // -------------------------

            GUILayout.Label("Active Transfers:");

            transferScroll = GUILayout.BeginScrollView(
                transferScroll,
                GUILayout.Height(130)
            );

            Transfer transferToRemove = null;

            if (Transfers.Count == 0)
            {
                GUILayout.Label("No active transfers.");
            }
            else
            {
                foreach (Transfer t in Transfers)
                {
                    GUILayout.BeginHorizontal(GUI.skin.box);

                    Vessel s = FlightGlobals.FindVessel(t.SenderVesselId);
                    Vessel r = FlightGlobals.FindVessel(t.ReceiverVesselId);

                    string sName = s != null ? s.vesselName : "Unknown";
                    string rName = r != null ? r.vesselName : "Unknown";

                    GUILayout.BeginVertical();
                    GUILayout.Label($"{sName} -> {rName}");
                    GUILayout.Label($"{t.Resource} @ {t.MaxRate:F2}/s | Total: {t.TotalTransferred:F1}");
                    GUILayout.EndVertical();

                    if (GUILayout.Button("Stop", GUILayout.Width(50), GUILayout.Height(40)))
                    {
                        transferToRemove = t;
                    }

                    GUILayout.EndHorizontal();
                }
            }

            GUILayout.EndScrollView();

            // Safe removal of the transfer to avoid modifying the list while iterating
            if (transferToRemove != null)
            {
                Transfers.Remove(transferToRemove);
            }

            // -------------------------
            // STATUS
            // -------------------------

            GUILayout.FlexibleSpace();

            GUILayout.BeginHorizontal();

            GUILayout.Label(
                "Status:",
                GUILayout.Width(50)
            );

            GUILayout.Label(
                $"{LastTransferResult} ({(int)LastTransferResult})"
            );

            GUILayout.EndHorizontal();

            // -------------------------
            // DRAG WINDOW
            // -------------------------

            GUI.DragWindow(
                new Rect(0, 0, 10000, 25)
            );
        }

        double GetResourceAmount(Vessel vessel, string resourceName)
        {
            double total = 0;

            foreach (Part part in vessel.parts)
            {
                PartResource resource = part.Resources[resourceName];

                if (resource != null)
                    total += resource.amount;
            }

            return total;
        }

        public static double CalculateEcPerSecond(string resourceName, double unitsPerSecond)
        {
            PartResourceDefinition resource =
                PartResourceLibrary.Instance.GetDefinition(resourceName);

            if (resource == null)
                return 0;

            // density is tonnes per unit
            double kgPerSecond = resource.density * 1000.0 * unitsPerSecond;

            return kgPerSecond * EcPerKgPerSecond;
        }

        public static double CalculateKgPerSecond(string resourceName, double unitsPerSecond)
        {
            PartResourceDefinition resource =
                PartResourceLibrary.Instance.GetDefinition(resourceName);

            if (resource == null)
                return 0;

            return resource.density * 1000.0 * unitsPerSecond;
        }

        private double RequestResourceSafely(Vessel vessel, string resourceName, double amountToRequest)
        {
            if (vessel == null) return 0;

            double amountRemaining = Math.Abs(amountToRequest);
            double actualProcessed = 0;
            bool isAdding = amountToRequest < 0; // Negative request means ADDING resource

            // ---------------------------------------------------------
            // 1. LOADED VESSEL LOGIC
            // ---------------------------------------------------------
            if (vessel.loaded)
            {
                foreach (Part part in vessel.parts)
                {
                    if (part.Resources.Contains(resourceName))
                    {
                        PartResource resource = part.Resources[resourceName];

                        if (isAdding)
                        {
                            double availableSpace = resource.maxAmount - resource.amount;
                            if (availableSpace > 0)
                            {
                                double amountToAdd = Math.Min(availableSpace, amountRemaining);
                                resource.amount += amountToAdd;
                                amountRemaining -= amountToAdd;
                                actualProcessed += amountToAdd;
                            }
                        }
                        else
                        {
                            if (resource.amount > 0)
                            {
                                double amountToRemove = Math.Min(resource.amount, amountRemaining);
                                resource.amount -= amountToRemove;
                                amountRemaining -= amountToRemove;
                                actualProcessed += amountToRemove;
                            }
                        }

                        if (amountRemaining <= 0.00001) break;
                    }
                }
                return isAdding ? -actualProcessed : actualProcessed;
            }

            // ---------------------------------------------------------
            // 2. UNLOADED VESSEL LOGIC
            // ---------------------------------------------------------
            if (vessel.protoVessel != null)
            {
                foreach (ProtoPartSnapshot partSnapshot in vessel.protoVessel.protoPartSnapshots)
                {
                    foreach (ProtoPartResourceSnapshot resource in partSnapshot.resources)
                    {
                        if (resource.resourceName == resourceName)
                        {
                            if (isAdding)
                            {
                                double availableSpace = resource.maxAmount - resource.amount;
                                if (availableSpace > 0)
                                {
                                    double amountToAdd = Math.Min(availableSpace, amountRemaining);
                                    resource.amount += amountToAdd;
                                    amountRemaining -= amountToAdd;
                                    actualProcessed += amountToAdd;
                                }
                            }
                            else
                            {
                                if (resource.amount > 0)
                                {
                                    double amountToRemove = Math.Min(resource.amount, amountRemaining);
                                    resource.amount -= amountToRemove;
                                    amountRemaining -= amountToRemove;
                                    actualProcessed += amountToRemove;
                                }
                            }

                            if (amountRemaining <= 0.00001) break;
                        }
                    }
                    if (amountRemaining <= 0.00001) break;
                }
            }

            return isAdding ? -actualProcessed : actualProcessed;
        }

        public TransferResult ProcessTransfer(Transfer transfer, double timemultiply)
        {
            if (transfer == null)
                return TransferResult.TransferNull;

            Vessel sender = FlightGlobals.FindVessel(transfer.SenderVesselId);
            if (sender == null)
                return TransferResult.SenderNotFound;

            Vessel receiver = FlightGlobals.FindVessel(transfer.ReceiverVesselId);
            if (receiver == null)
                return TransferResult.ReceiverNotFound;

            if (sender.connection == null)
                return TransferResult.SenderNoComm;

            if (receiver.connection == null)
                return TransferResult.ReceiverNoComm;

            if (!sender.connection.IsConnected)
                return TransferResult.SenderDisconnected;

            if (!receiver.connection.IsConnected)
                return TransferResult.ReceiverDisconnected;

            PartResourceDefinition def =
                PartResourceLibrary.Instance.GetDefinition(transfer.Resource);

            if (def == null)
                return TransferResult.InvalidResource;

            // Calculate rate
            double ecPerSecond = CalculateEcPerSecond(
                transfer.Resource,
                transfer.MaxRate);

            double ecNeeded = ecPerSecond * timemultiply;

            // Take ElectricCharge from the receiver
            double ecTaken = RequestResourceSafely(receiver, "ElectricCharge", ecNeeded);

            if (ecTaken < ecNeeded)
            {
                // Give back the partial EC if it wasn't enough to run the transfer
                if (ecTaken > 0) RequestResourceSafely(receiver, "ElectricCharge", -ecTaken);
                return TransferResult.NoPower;
            }

            double amount = transfer.MaxRate * timemultiply;

            // Pull from sender (loaded or unloaded)
            double removed = RequestResourceSafely(sender, transfer.Resource, amount);

            if (removed <= 0)
            {
                // FIX: The sender had nothing to give, so refund the EC we took from the receiver!
                RequestResourceSafely(receiver, "ElectricCharge", -ecTaken);
                return TransferResult.NoResource;
            }

            // Add to receiver (loaded or unloaded)
            double added = RequestResourceSafely(receiver, transfer.Resource, -removed);

            if (Math.Abs(added) < removed)
            {
                // Give back any resource that didn't fit in the receiver
                double unusedResource = removed - Math.Abs(added);
                RequestResourceSafely(sender, transfer.Resource, -unusedResource);

                // FIX: Refund the proportional amount of EC for the resource we couldn't transfer
                double proportionUnused = unusedResource / removed;
                double ecToRefund = ecTaken * proportionUnused;
                if (ecToRefund > 0)
                {
                    RequestResourceSafely(receiver, "ElectricCharge", -ecToRefund);
                }

                return TransferResult.ReceiverFull;
            }

            transfer.TotalTransferred += Math.Abs(added);

            return TransferResult.Success;
        }

        public TransferResult CreateTransfer(
        Guid senderVesselId,
        string resource,
        double maxRate)
        {
            Vessel receiver = FlightGlobals.ActiveVessel;
            Vessel sender = FlightGlobals.FindVessel(senderVesselId);

            if (receiver == null)
                return TransferResult.ReceiverNotFound;

            if (sender == null)
                return TransferResult.SenderNotFound;

            if (sender.id == receiver.id)
                return TransferResult.SenderNotFound; // Replace with SameVessel if you add one

            if (sender.connection == null)
                return TransferResult.SenderNoComm;

            if (receiver.connection == null)
                return TransferResult.ReceiverNoComm;

            if (!sender.connection.IsConnected)
                return TransferResult.SenderDisconnected;

            if (!receiver.connection.IsConnected)
                return TransferResult.ReceiverDisconnected;

            if (PartResourceLibrary.Instance.GetDefinition(resource) == null)
                return TransferResult.InvalidResource;

            Transfer transfer = new Transfer
            {
                SenderVesselId = sender.id,
                ReceiverVesselId = receiver.id,
                Resource = resource,
                MaxRate = maxRate,
                CurrentRate = maxRate,
                Enabled = true,
                Paused = false,
                TotalTransferred = 0
            };

            Transfers.Add(transfer);

            return TransferResult.Success;
        }
    }

    [Serializable]
    public class Transfer
    {
        // Endpoints
        public Guid SenderVesselId;
        public Guid ReceiverVesselId;

        // Resource being transferred
        public string Resource;

        // Player-defined maximum transfer rate (units/sec)
        public double MaxRate;

        // Actual transfer rate after power limitation
        public double CurrentRate;

        // Runtime state
        public bool Enabled = true;
        public bool Paused = false;

        // Statistics
        public double TotalTransferred = 0;
    }

    public enum TransferResult
    {
        Success = 0,
        TransferNull = 1,
        SenderNotFound = 2,
        ReceiverNotFound = 3,
        SenderNoComm = 4,
        ReceiverNoComm = 5,
        SenderDisconnected = 6,
        ReceiverDisconnected = 7,
        InvalidResource = 8,
        NoPower = 9,
        NoResource = 10,
        ReceiverFull = 11
    }

    // NEW STATIC CLASS: Extension methods MUST be placed inside a non-generic static class
    public static class CommsLogisticsExtensions
    {
        public static bool HasPartModule(this Vessel vessel, Type moduleType)
        {
            if (vessel == null || moduleType == null) return false;

            if (vessel.loaded)
            {
                // 1. LOADED VESSEL: Check actual instantiated PartModules
                for (int i = 0; i < vessel.parts.Count; i++)
                {
                    Part part = vessel.parts[i];
                    for (int j = 0; j < part.Modules.Count; j++)
                    {
                        PartModule module = part.Modules[j];

                        // IsAssignableFrom catches the exact type AND any classes that inherit from it
                        if (moduleType.IsAssignableFrom(module.GetType()))
                        {
                            return true;
                        }
                    }
                }
                return false;
            }
            else
            {
                // 2. UNLOADED VESSEL: Check ProtoPartModuleSnapshots
                // Unloaded vessels do not have instantiated class objects. 
                // We MUST use the string name of the Type to check the proto nodes.
                string typeName = moduleType.Name;

                if (vessel.protoVessel != null)
                {
                    for (int i = 0; i < vessel.protoVessel.protoPartSnapshots.Count; i++)
                    {
                        ProtoPartSnapshot protoPart = vessel.protoVessel.protoPartSnapshots[i];
                        for (int j = 0; j < protoPart.modules.Count; j++)
                        {
                            ProtoPartModuleSnapshot protoModule = protoPart.modules[j];

                            if (protoModule.moduleName == typeName)
                            {
                                return true;
                            }
                        }
                    }
                }
                return false;
            }
        }
    }
}