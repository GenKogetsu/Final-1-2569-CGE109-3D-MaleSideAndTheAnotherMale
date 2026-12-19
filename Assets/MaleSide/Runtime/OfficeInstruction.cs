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
            phoneHint.SetActive(powered);
            if (flashlightHint) flashlightHint.SetActive(powered);
            hideHint.SetActive(visible);
            if (riseHint)
            {
                bool hidden = sideDirector.Working && office.Hidden;
                riseHint.SetActive(hidden);
                if (hidden) FacePlayer(riseHint.transform);
            }
            if (!visible) return;
            FacePlayer(phoneHint.transform);
            if (flashlightHint && powered) FacePlayer(flashlightHint.transform);
            FacePlayer(hideHint.transform);
        }

        void FacePlayer(Transform hint)
        {
            var direction = hint.position - playerView.position;
            if (direction.sqrMagnitude > .0001f)
                hint.rotation = Quaternion.LookRotation(direction, playerView.up);
        }
    }
}
