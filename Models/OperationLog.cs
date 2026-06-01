using System;

namespace GameModManager.Models
{
    public class OperationLog : BaseEntity
    {
        public string CommandName { get; set; }
        public int? ModId { get; set; }
        public string ModName { get; set; }
        public DateTime Timestamp { get; set; }
        public string Details { get; set; }
    }
}
