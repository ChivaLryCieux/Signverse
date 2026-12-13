using MagicaCloth2;
using UnityEngine;

/// <summary>Transfers a Magica spring's displacement to a rigid equipment bone after simulation.</summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(MagicaCloth))]
public sealed class BackpackSpringFollower : MonoBehaviour
{
    [SerializeField] private Transform spring;
    [SerializeField] private Transform equipment;
    [Tooltip("可选。把相对位移限制在装备支点到该 Tip 的轴线上。")]
    [SerializeField] private Transform travelAxisTip;

    private MagicaCloth cloth;
    private Vector3 springRest;
    private Vector3 equipmentRest;
    private bool applied;

    private void Awake()
    {
        cloth = GetComponent<MagicaCloth>();
        if (!spring || !equipment || spring.parent != equipment.parent ||
            (travelAxisTip && travelAxisTip.parent != equipment))
        {
            Debug.LogError("背包弹簧需要同一父级下的驱动点和装备骨，以及装备自己的 Tip。", this);
            enabled = false;
            return;
        }
        springRest = spring.localPosition;
        equipmentRest = equipment.localPosition;
    }

    private void OnEnable() => MagicaManager.OnPostSimulation += ApplyMotion;

    private void ApplyMotion()
    {
        if (!cloth.isActiveAndEnabled || !cloth.IsValid())
        {
            Restore();
            return;
        }
        Transform parent = equipment.parent;
        Vector3 offset = parent.TransformVector(spring.localPosition - springRest);
        if (travelAxisTip)
        {
            Vector3 axis = equipment.TransformVector(travelAxisTip.localPosition);
            offset = Vector3.Project(offset, axis);
        }
        // The solver also inherits the animated parent's motion between simulation ticks.
        offset = Vector3.ClampMagnitude(offset, cloth.SerializeData.springConstraint.limitDistance);
        equipment.localPosition = equipmentRest + parent.InverseTransformVector(offset);
        applied = true;
    }

    private void LateUpdate()
    {
        if (!cloth.isActiveAndEnabled) Restore();
    }

    private void OnDisable()
    {
        MagicaManager.OnPostSimulation -= ApplyMotion;
        Restore();
    }

    private void Restore()
    {
        if (applied && equipment) equipment.localPosition = equipmentRest;
        applied = false;
    }
}
