using System;
using System.Collections.Generic;

namespace Registiq.Entities
{
    public class FloorData
    {
        public string Id { get; set; } = Guid.NewGuid().ToString();
        public string Name { get; set; } = "Этаж 1";
        public int Order { get; set; }
        public List<RoomData> Rooms { get; set; } = new();
    }

    public class RoomLayout
    {
        // Legacy field kept only for JSON migration from old saves
        public List<RoomData>? Rooms { get; set; }
        public List<FloorData> Floors { get; set; } = new();
    }

    public class RoomData
    {
        public string Id { get; set; } = Guid.NewGuid().ToString();
        public string Name { get; set; } = "Помещение";
        public double X { get; set; }
        public double Y { get; set; }
        public double Width { get; set; }
        public double Height { get; set; }
        public List<int> EquipmentIds { get; set; } = new();
    }
}