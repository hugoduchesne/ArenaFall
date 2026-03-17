using System;
using Unity.Behavior;
using UnityEngine;

[Serializable, Unity.Properties.GeneratePropertyBag]
[Condition(name: "Line Of Sight check", story: "Check [Target] with Line Of Sight [Detector]", category: "Conditions", id: "472c4aa37a721fa969395c7db59dfa48")]
public partial class LineOfSightCheckCondition : Condition
{
    [SerializeReference] public BlackboardVariable<GameObject> Target;
    [SerializeReference] public BlackboardVariable<LineOfSightDetector> Detector;

    public override bool IsTrue()
    {
        if (Target == null || Target.Value == null)
        {
            //Debug.Log("LOS Condition: Target is null");
            return false;
        }

        if (Detector == null || Detector.Value == null)
        {
            //Debug.Log("LOS Condition: Detector is null");
            return false;
        }
        
        return Detector.Value.PerformDetection(Target.Value) != null;
    }
    


}
