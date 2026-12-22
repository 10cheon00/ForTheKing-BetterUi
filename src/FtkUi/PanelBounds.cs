using System;

namespace FtkUi
{
    // Top-left coordinates in the panel parent's space (positive Y is up).
    // Save a fraction of the viewport, so adding a damage row won't shift the title.
    internal struct PanelBounds
    {
        private readonly float left, top, width, height, maxX, minY;

        internal PanelBounds(float left, float top, float width, float height, float panelWidth, float panelHeight)
        {
            this.left = left;
            this.top = top;
            this.width = Math.Max(1, width);
            this.height = Math.Max(1, height);
            maxX = left + Math.Max(0, width - panelWidth);
            minY = top - Math.Max(0, height - panelHeight);
        }

        internal float ClampX(float x) => Math.Max(left, Math.Min(maxX, x));
        internal float ClampY(float y) => Math.Min(top, Math.Max(minY, y));
        internal float SaveX(float x) => (ClampX(x) - left) / width;
        internal float SaveY(float y) => (top - ClampY(y)) / height;
        internal float LoadX(float x, float home) => ClampX(x >= 0 && x <= 1 ? left + x * width : home);
        internal float LoadY(float y, float home) => ClampY(y >= 0 && y <= 1 ? top - y * height : home);
    }
}
