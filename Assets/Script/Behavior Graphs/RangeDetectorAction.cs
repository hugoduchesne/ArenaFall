using System;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Unity.Properties;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "RangeDetector", story: "Update Range [Detector] and Assign [target]", category: "Action", id: "a8b744d798d28d7a572664145bb81697")]
public partial class RangeDetectorAction : Action
{
    [SerializeReference] public BlackboardVariable<RangeDetector> Detector;
    [SerializeReference] public BlackboardVariable<GameObject> Target;

    protected override Status OnUpdate()
    {
        if (Detector == null || Detector.Value == null)
        {
            Target.Value = null;
            return Status.Failure;
        }

        GameObject potentialTarget = Detector.Value.UpdateDetector(Target.Value);
        
        if (potentialTarget == null)
        {
            Target.Value = null;
            return Status.Failure;
        }
        
        PlayerInfo playerInfo = potentialTarget.GetComponent<PlayerInfo>();
        
        if (playerInfo != null && playerInfo.IsDead())
        {
            Target.Value = null;
            return Status.Failure;
        }

        Target.Value = potentialTarget;
        return Status.Success;
    }
    
}

