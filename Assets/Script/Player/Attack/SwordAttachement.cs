using UnityEngine;

public class SwordAttachment : MonoBehaviour
{
    [SerializeField] private Animator animator;
    [SerializeField] private Transform sword;

    [Header("Offset local dans la main")]
    [SerializeField] private Vector3 localPosition;
    [SerializeField] private Vector3 localRotation;
    [SerializeField] private Vector3 localScale = Vector3.one;

    private void Start()
    {
        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
        }

        if (animator == null)
        {
            Debug.LogError("Animator introuvable.");
            return;
        }

        if (sword == null)
        {
            Debug.LogError("Sword introuvable.");
            return;
        }

        Transform rightHand = animator.GetBoneTransform(HumanBodyBones.RightHand);

        if (rightHand == null)
        {
            Debug.LogError("Bone RightHand introuvable. Vérifie que le rig est Humanoid.");
            return;
        }

        sword.SetParent(rightHand, false);
        sword.localPosition = localPosition;
        sword.localRotation = Quaternion.Euler(localRotation);
        sword.localScale = localScale;
    }
}