using System.Collections.Generic;
using System.Windows.Forms;

namespace Wolfenstain3DUpdated.Engine
{
    public class InputController
    {
        private readonly HashSet<Keys> pressedKeys = new HashSet<Keys>();
        private readonly HashSet<Keys> oneShotKeys = new HashSet<Keys>();

        public void KeyDown(Keys key)
        {
            if (!pressedKeys.Contains(key))
            {
                oneShotKeys.Add(key);
            }

            pressedKeys.Add(key);
        }

        public void KeyUp(Keys key)
        {
            pressedKeys.Remove(key);
        }

        public bool IsPressed(Keys key)
        {
            return pressedKeys.Contains(key);
        }

        public bool ConsumePress(Keys key)
        {
            if (!oneShotKeys.Contains(key))
            {
                return false;
            }

            oneShotKeys.Remove(key);
            return true;
        }
    }
}
