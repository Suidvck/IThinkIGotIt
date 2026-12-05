using ITGI.Core;
using UnityEngine;

namespace ITGI.Data
{
    [CreateAssetMenu(fileName = "PartData_", menuName = "ITGI/Data/Part Data", order = 1)]
    public class PartDataSO : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField] private string partId = "steel_beam";
        [SerializeField] private string displayName = "Steel Beam";
        [SerializeField] private PartCategory category = PartCategory.Structural;
        [TextArea(2, 4)]
        [SerializeField] private string description = string.Empty;

        [Header("Visuals & Prefab")]
        [SerializeField] private GameObject prefab;
        [SerializeField] private Sprite icon;
        [SerializeField] private Vector3 defaultSize = Vector3.one;

        [Header("Physics & Structural Limits")]
        [Min(0.05f)]
        [SerializeField] private float baseMass = 10f;
        [Min(100f)]
        [SerializeField] private float defaultBreakForce = 15000f;
        [Min(100f)]
        [SerializeField] private float defaultBreakTorque = 12000f;
        [SerializeField] private bool canBeWelded = true;
        [SerializeField] private string defaultJointType = JointTypeNames.Fixed;

        [Header("Wiring & Control Capabilities")]
        [SerializeField] private bool isControlSource = false;
        [SerializeField] private bool isActuator = false;
        [SerializeField] private string defaultBindingName = InputBindings.Throttle;

        [Header("Economy")]
        [Min(0)]
        [SerializeField] private int basePrice = 20;

        public string PartId => partId;
        public string DisplayName => string.IsNullOrEmpty(displayName) ? partId : displayName;
        public PartCategory Category => category;
        public string Description => description;
        public GameObject Prefab => prefab;
        public Sprite Icon => icon;
        public Vector3 DefaultSize => new Vector3(
            Mathf.Max(0.05f, defaultSize.x),
            Mathf.Max(0.05f, defaultSize.y),
            Mathf.Max(0.05f, defaultSize.z));
        public float BaseMass => Mathf.Max(0.05f, baseMass);
        public float DefaultBreakForce => Mathf.Max(100f, defaultBreakForce);
        public float DefaultBreakTorque => Mathf.Max(100f, defaultBreakTorque);
        public bool CanBeWelded => canBeWelded;
        public string DefaultJointType => string.IsNullOrWhiteSpace(defaultJointType) ? JointTypeNames.Fixed : defaultJointType;
        public bool IsControlSource => isControlSource;
        public bool IsActuator => isActuator;
        public string DefaultBindingName => string.IsNullOrWhiteSpace(defaultBindingName) ? InputBindings.Throttle : defaultBindingName;
        public int BasePrice => Mathf.Max(0, basePrice);

        public void ConfigureRuntime(
            string id,
            string label,
            PartCategory partCategory,
            GameObject partPrefab,
            Sprite partIcon,
            Vector3 size,
            float mass,
            int price,
            float breakForce,
            float breakTorque,
            bool weldable = true,
            string desc = "")
        {
            ConfigureRuntime(
                id,
                label,
                partCategory,
                partPrefab,
                partIcon,
                size,
                mass,
                price,
                breakForce,
                breakTorque,
                weldable,
                desc,
                JointTypeNames.Fixed,
                controlSource: false,
                actuator: false,
                bindingName: InputBindings.Throttle);
        }

        public void ConfigureRuntime(
            string id,
            string label,
            PartCategory partCategory,
            GameObject partPrefab,
            Sprite partIcon,
            Vector3 size,
            float mass,
            int price,
            float breakForce,
            float breakTorque,
            bool weldable,
            string desc,
            string jointType,
            bool controlSource,
            bool actuator,
            string bindingName)
        {
            partId = id;
            displayName = label;
            category = partCategory;
            prefab = partPrefab;
            icon = partIcon;
            defaultSize = size;
            baseMass = Mathf.Max(0.05f, mass);
            basePrice = Mathf.Max(0, price);
            defaultBreakForce = Mathf.Max(100f, breakForce);
            defaultBreakTorque = Mathf.Max(100f, breakTorque);
            canBeWelded = weldable;
            description = desc ?? string.Empty;
            defaultJointType = string.IsNullOrWhiteSpace(jointType) ? JointTypeNames.Fixed : jointType;
            isControlSource = controlSource;
            isActuator = actuator;
            defaultBindingName = string.IsNullOrWhiteSpace(bindingName) ? InputBindings.Throttle : bindingName;
        }
    }
}
