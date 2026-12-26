using System;
using UnityEngine;

namespace Radiowave
{
    // The plugin's one component: it gives the mod its frames.
    internal sealed class Driver : MonoBehaviour
    {
        public Driver(IntPtr pointer) : base(pointer) { }

        private void Update() => Core.Update();

        private void OnGUI() => Core.Gui();
    }
}
