using UnityEngine;

namespace MaleSide
{
    public sealed class OfficeInstruction : MonoBehaviour
    {
        [SerializeField] SideDirector sideDirector;
        [SerializeField] OfficeControls office;
        [SerializeField] Transform playerView;
        [SerializeField] GameObject phoneHint, hideHint, riseHint, flashlightHint;

        void LateUpdate()
        {
            bool visible = sideDirector.Working && !office.PhoneOpen && !office.Hidden;
            bool powered = visible && sideDirector.Battery > 0;
            ShowHint(phoneHint, powered);
            ShowHint(flashlightHint, powered);
            ShowHint(hideHint, visible);
            ShowHint(riseHint, sideDirector.Working && office.Hidden);
        }

        void ShowHint(GameObject hint, bool visible)
        {
            if (!hint) return;
            if (hint.activeSelf != visible) hint.SetActive(visible);
            if (!visible) return;
            var panel = hint.transform;
            var direction = panel.position - playerView.position;
            if (direction.sqrMagnitude <= .0001f) return;
            // World-space canvas text faces local -Z. Keep it upright as the player looks around.
            var up = Mathf.Abs(direction.normalized.y) > .999f ? playerView.up : Vector3.up;
            panel.LookAt(panel.position + direction, up);
        }
    }
}
