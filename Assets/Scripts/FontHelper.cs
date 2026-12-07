// Royal Candy — shared font helper (Unity 6 safe).
// Unity 6 REMOVED the old built-in sans font: calling GetBuiltinResource
// with its name THROWS an ArgumentException instead of returning null,
// which aborted the whole UI build. The ONLY built-in font name that is
// safe in Unity 6 is "LegacyRuntime.ttf", and even that is wrapped in
// try/catch here so a missing font can never crash the game — a Text
// simply keeps Unity's default font. Every script that sets a font
// MUST use FontHelper.
using UnityEngine;
using UnityEngine.UI;

namespace RoyalCandy
{
    public static class FontHelper
    {
        private static Font _cached;
        private static bool _resolved;

        public static Font DefaultFont
        {
            get
            {
                if (_resolved) return _cached;
                _resolved = true;
                try
                {
                    _cached = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                }
                catch (System.Exception)
                {
                    _cached = null;
                }
                return _cached;
            }
        }

        public static void Apply(Text txt)
        {
            if (txt == null) return;
            try
            {
                Font f = DefaultFont;
                if (f != null) txt.font = f;
            }
            catch (System.Exception)
            {
                // Keep Unity's default font; never throw from font setup.
            }
        }
    }
}
