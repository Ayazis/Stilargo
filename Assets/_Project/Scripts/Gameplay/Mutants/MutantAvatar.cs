using System;
using Stilargo.Gameplay.Animation;
using UnityEngine;

namespace Stilargo.Gameplay.Mutants
{
    /// <summary>
    /// Dresses a cloned soldier body as a mutant: its "Avatar" child (the soldier model and rifle) is replaced by
    /// the mutant model, and the body's animation view plays on the new model. Use on an inactive, unconstructed
    /// body, so nothing has cached the old avatar yet.
    /// </summary>
    public static class MutantAvatar
    {
        // The child that holds a unit's visible model (see MainSceneCreator).
        private const string AvatarChildName = "Avatar";

        public static void Wear(GameObject body, GameObject avatarPrefab)
        {
            if (body == null)
            {
                throw new ArgumentNullException(nameof(body));
            }

            if (avatarPrefab == null)
            {
                throw new ArgumentNullException(nameof(avatarPrefab));
            }

            Transform old = body.transform.Find(AvatarChildName);
            if (old == null)
            {
                throw new InvalidOperationException($"'{body.name}' has no '{AvatarChildName}' child to replace.");
            }

            GameObject avatar = UnityEngine.Object.Instantiate(avatarPrefab, body.transform, false);
            avatar.name = AvatarChildName;
            avatar.transform.SetLocalPositionAndRotation(old.localPosition, old.localRotation);
            Discard(old.gameObject);

            Animator animator = avatar.GetComponentInChildren<Animator>(true);
            if (animator == null)
            {
                throw new InvalidOperationException($"{avatarPrefab.name} has no Animator.");
            }

            UnitAnimationView view = body.GetComponent<UnitAnimationView>();
            if (view == null)
            {
                throw new InvalidOperationException($"'{body.name}' has no {nameof(UnitAnimationView)}.");
            }

            view.UseAvatar(animator);
        }

        // Destroy only runs at the end of the frame; detached and deactivated now, the old model is never copied
        // along with the body nor woken up in the meantime.
        private static void Discard(GameObject old)
        {
            old.SetActive(false);
            old.transform.SetParent(null, false);
            UnityEngine.Object.Destroy(old);
        }
    }
}
