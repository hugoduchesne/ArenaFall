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
        Target.Value = Detector.Value.UpdateDetector();
        if (Target.Value == null)
        {
            Debug.LogWarning("Target is null");
        }
        else
        {
            Debug.Log(Target.Value.name);
        }
        return Detector.Value.UpdateDetector() == null ? Status.Failure : Status.Success;
    }
    
}

