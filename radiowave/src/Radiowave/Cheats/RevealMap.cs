using UnityEngine;

namespace Radiowave
{
    internal sealed class RevealMap : Button
    {
        public override string Id => "RevealMap";
        public override string Name => "Reveal Map";
        public override Category Category => Category.Game;
        public override string Description => "Puts every room of the current area on the map.";
        public override string Caption => "Reveal";

        protected override string Press()
        {
            RoomManager rooms = Object.FindObjectOfType<RoomManager>();
            if (rooms == null) return "This area has no map";
            rooms.AddAllRooms();
            return "Map revealed";
        }
    }
}
