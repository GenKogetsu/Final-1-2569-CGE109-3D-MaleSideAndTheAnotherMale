using UnityEngine;

namespace MaleSide
{
    public sealed class OfficeInstruction : MonoBehaviour
    {
        [SerializeField] SideDirector sideDirector;
        [SerializeField] OfficeControls office;
        [SerializeField] Transform playerView;
        [SerializeField] GameObject phoneHint, hideHint, riseHint;

        void LateUpdate()
        {
            bool visible = sideDirector.Working && !office.PhoneOpen && !office.Hidden;
            phoneHint.SetActive(visible && sideDirector.Battery > 0);
            hideHint.SetActive(visible);
            if (riseHint)
            {
                bool hidden = sideDirector.Working && office.Hidden;
                riseHint.SetActive(hidden);
                if (hidden) FacePlayer(riseHint.transform);
            }
            if (!visible) return;
            FacePlayer(phoneHint.transform);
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
