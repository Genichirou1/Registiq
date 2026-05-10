using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Registiq.Entities
{
    public class RoomLayout
    {
        public List<RoomData> Rooms { get; set; } = new();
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
