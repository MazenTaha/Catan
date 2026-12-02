using UnityEngine;
using UnityEngine.UI;

namespace Catnight
{
    internal sealed class TableControlButton : Button
    {
        private Outline focusOutline;

        public void ShowFocusWith(Color color)
        {
            focusOutline = gameObject.AddComponent<Outline>();
            focusOutline.effectColor = color;
            focusOutline.effectDistance = new Vector2(2f, -2f);
            focusOutline.enabled = currentSelectionState == SelectionState.Selected;
        }

        protected override void DoStateTransition(SelectionState state, bool instant)
        {
            base.DoStateTransition(state, instant);
            if (focusOutline != null)
                focusOutline.enabled = state == SelectionState.Selected;
        }

        protected override void OnDisable()
        {
            if (focusOutline != null) focusOutline.enabled = false;
            base.OnDisable();
        }
    }
}
