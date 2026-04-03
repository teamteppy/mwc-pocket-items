using HutongGames.PlayMaker;
using MSCLoader;
using System.Collections.Generic;
using UnityEngine;

namespace MWCPocketItems
{
    public class MWCPocketItems : Mod
    {
        public override string ID => "MWCPocketItems";
        public override string Name => "Carry More Items";
        public override string Author => "teamteppy";
        public override string Version => "1.4";
        public override string Description => "Hold 3 items (Keybind: '3')";
        public override Game SupportedGames => Game.MyWinterCar;

        private SettingsKeybind pocketKey;
        private SettingsKeybind debugKey;

        private FsmGameObject pickedObject;
        private FsmGameObject raycastHitObject;
        private FsmBool handEmpty;
        private FsmInt lenght;
        private Transform itemPivot;
        private PlayMakerFSM pickUpFsm;

        private const int MAX_POCKET_SLOTS = 3;
        private Stack<GameObject> pocket = new Stack<GameObject>();

        private Camera fpsCamera;

        private float pocketFullTimer = 0f;
        private float itemTooBigTimer = 0f;

        private string[] pocketWhitelist = new string[]
        {
            "air cleaner",
            "airfilter",
            "alternator",
            "alternator belt",
            "automatic transmission fluid",
            "aux shaft",
            "back panel",
            "basketball",
            "battery",
            "bottle",
            "brake fluid",
            "brake lining",
            "brake lines",
            "brake master cylinder",
            "bucket",
            "bucket lid",
            "bumper front",
            "bumper rear",
            "camera",
            "camshaft",
            "car jack",
            "car light bulb box",
            "car radio",
            "carburettor",
            "cd case",
            "cigarettes",
            "classifieds magazine",
            "clock gauge",
            "clutch",
            "coil spring",
            "coffee cup",
            "coffee pan",
            "coolant",
            "column shroud",
            "center console",
            "crankshaft",
            "crankshaft pulley",
            "dash bottom cover",
            "dash top cover",
            "dashboard meters",
            "diesel",
            "disc brake",
            "distributor",
            "drive gear",
            "driveshaft",
            "drum brake",
            "electrics",
            "empty",
            "energy drink",
            "engine plate",
            "envelope",
            "exhaust headers",
            "exhaust manifold",
            "exhaust muffler",
            "exhaust pipe",
            "exhaust pipe rear",
            "extinguisher clamp",
            "fan belt",
            "fire extinguisher",
            "firewood",
            "fireworks bag",
            "flashlight",
            "flexplate",
            "flywheel",
            "fresh air duct",
            "front left brake assembly",
            "front link",
            "front lower control arm",
            "front right brake assembly",
            "front upper control arm",
            "fuel pump",
            "fuel strainer",
            "fuel tank pipe",
            "fur dices",
            "fuse",
            "gasoline",
            "gear lever",
            "gear linkage",
            "gear stick",
            "gearbox crossmember",
            "grill charcoal",
            "grille",
            "ground coffee",
            "halfshaft",
            "hand brake lever",
            "handbrake",
            "head gasket",
            "head light assembly",
            "headgasket",
            "headlight",
            "heater box",
            "heater hose",
            "helmet",
            "hubcap",
            "ignition coil",
            "inspection cover",
            "instrument panel",
            "juice",
            "lantern",
            "light bulb",
            "macaron box",
            "main bearing",
            "milk",
            "mosquito spray",
            "motor oil",
            "mudflap",
            "notepad",
            "oil filter",
            "oil pump",
            "oilpan",
            "parts magazine",
            "parcel shelf",
            "pedal box",
            "piston",
            "pizza",
            "potato chips",
            "r20 battery",
            "radiator",
            "ratchet set",
            "rear light",
            "rear lower control arm",
            "rear plate",
            "rear upper control arm",
            "rocker",
            "rocker cover",
            "rocker shaft",
            "rocket(clone)",
            "sausages",
            "seat cover suomi",
            "shifter automatic",
            "shock absorber",
            "shopping bag",
            "sledgehammer",
            "spark plug",
            "spindle",
            "spray can",
            "spring 6.5",
            "starter",
            "steering column",
            "steering rack",
            "steering rod",
            "steering shaft",
            "steering wheel",
            "stock steering wheel",
            "strut",
            "subwoofer",
            "sugar",
            "thermostat",
            "thermostat housing",
            "timing belt",
            "timing belt cover",
            "timing chain",
            "timing cover",
            "trail arm",
            "tv remote control",
            "two stroke fuel",
            "ventilation box",
            "warning triangle",
            "water pump",
            "winter coverall",
            "winter jacket",
            "wiper motor assembly",
            "wishbone",
            "wiring",
            "xmas lights",
            "yeast",
            // For mod https://www.nexusmods.com/mywintercar/mods/814
            "bucket",
            "baggie",
            "wf_",
            "seeds",
            "soil bag",
            "grow lamp",
            "watering can",
            "fertilizer",
            "seedling",
        };

        private bool IsWhitelisted(string itemName)
        {
            string itemNameLower = itemName.ToLower();

            foreach (string entry in pocketWhitelist)
            {
                if (itemNameLower.Contains(entry.ToLower()))
                {
                    return true;
                }
            }

            return false;
        }

        public override void ModSetup()
        {
            SetupFunction(Setup.OnLoad, Mod_OnLoad);
            SetupFunction(Setup.OnSave, Mod_OnSave);
            SetupFunction(Setup.OnGUI, Mod_OnGUI);
            SetupFunction(Setup.Update, Mod_Update);
            SetupFunction(Setup.ModSettings, Mod_Settings);
        }

        private void Mod_Settings()
        {
            pocketKey = Keybind.Add("PocketKey", "Pocket Item", KeyCode.Alpha3);
        }

        private void Mod_OnLoad()
        {
            fpsCamera = GameObject.Find("FPSCamera").GetComponent<Camera>();
            GameObject player = GameObject.Find("PLAYER");

            foreach (var fsm in player.GetComponentsInChildren<PlayMakerFSM>())
            {
                if (fsm.FsmName == "PickUp")
                {
                    pickUpFsm = fsm;

                    foreach (var v in fsm.FsmVariables.GameObjectVariables)
                    {
                        if (v.Name == "PickedObject") { pickedObject = v; }
                        if (v.Name == "RaycastHitObject") { raycastHitObject = v; }
                    }

                    foreach (var v in fsm.FsmVariables.BoolVariables)
                    {
                        if (v.Name == "HandEmpty") { handEmpty = v; }
                    }

                    foreach (var v in fsm.FsmVariables.IntVariables)
                    {
                        if (v.Name == "Lenght") { lenght = v; }
                    }

                    break;
                }
            }

            itemPivot = player.transform.Find("Pivot/AnimPivot/Camera/FPSCamera/1Hand_Assemble/ItemPivot");
        }

        private void Mod_OnSave()
        {
            while (pocket.Count > 0)
            {
                GameObject item = pocket.Pop();

                item.transform.SetParent(null);
                item.layer = LayerMask.NameToLayer("Parts");

                Rigidbody rb = item.GetComponent<Rigidbody>();
                if (rb != null)
                {
                    rb.isKinematic = true;
                    rb.velocity = Vector3.zero;
                    rb.angularVelocity = Vector3.zero;
                }

                item.transform.position = new Vector3(-8.42f, 0.2f, 9.29f);
            }
        }

        private void Mod_OnGUI()
        {
            if (itemTooBigTimer > 0f)
            {
                GUIStyle style = new GUIStyle();
                style.fontSize = 30;
                style.fontStyle = FontStyle.Bold;
                style.normal.textColor = Color.yellow;
                style.alignment = TextAnchor.UpperCenter;

                GUI.Label(new Rect(0, 60, Screen.width, 60), "Liikaa tavaraa! ):", style);
            }

            if (pocketFullTimer > 0f)
            {
                GUIStyle style = new GUIStyle();
                style.fontSize = 30;
                style.fontStyle = FontStyle.Bold;
                style.normal.textColor = Color.yellow;
                style.alignment = TextAnchor.UpperCenter;

                GUI.Label(new Rect(0, 60, Screen.width, 60), "Liikaa tavaraa! (3/3)", style);
            }
        }

        private void LogToFile(string message)
        {
            string path = Application.persistentDataPath + "/MSCPauseMod_debug.txt";
            System.IO.File.AppendAllText(path, message + "\n");
        }

        private void Mod_Update()
        {
            if (pocket.Count > 0)
            {
                int i = 0;
                foreach (GameObject item in pocket)
                {
                    Vector3 viewportPos = fpsCamera.ViewportToWorldPoint(
                        new Vector3(0.1f, 0.5f - (i * 0.1f), 0.5f)
                    );
                    item.transform.position = viewportPos;
                    i++;
                }
            }

            if (itemTooBigTimer > 0f)
            {
                itemTooBigTimer -= Time.deltaTime;
            }

            if (pocketFullTimer > 0f)
            {
                pocketFullTimer -= Time.deltaTime;
            }

            if (pocketKey.GetKeybindDown())
            {
                if (pocket.Count > 0 && pickedObject.Value == null)
                {
                    GameObject item = pocket.Pop();

                    item.transform.SetParent(itemPivot, true);
                    item.transform.localPosition = Vector3.zero;

                    pickedObject.Value = item;
                    raycastHitObject.Value = item;
                    handEmpty.Value = false;
                    lenght.Value = item.name.Length;

                    Rigidbody rb = item.GetComponent<Rigidbody>();
                    if (rb != null)
                    {
                        rb.isKinematic = false;
                        rb.velocity = Vector3.zero;
                        rb.angularVelocity = Vector3.zero;
                    }

                    pickUpFsm.SendEvent("FINISHED");
                }
                else if (pickedObject.Value != null && pocket.Count < MAX_POCKET_SLOTS)
                {
                    GameObject held = pickedObject.Value;

                    if (!IsWhitelisted(held.name))
                    {
                        itemTooBigTimer = 1f;
                        return;
                    }

                    Rigidbody rb = held.GetComponent<Rigidbody>();
                    if (rb != null)
                    {
                        rb.isKinematic = true;
                        rb.velocity = Vector3.zero;
                        rb.angularVelocity = Vector3.zero;
                    }

                    held.transform.SetParent(fpsCamera.transform);
                    held.transform.localRotation = Quaternion.Euler(20f, 120f, 0f);
                    pickedObject.Value = null;
                    pickUpFsm.SendEvent("DROP_PART");
                    pocket.Push(held);
                }
                else if (pickedObject.Value != null && pocket.Count >= MAX_POCKET_SLOTS)
                {
                    pocketFullTimer = 1f;
                }
            }
        }
    }
}