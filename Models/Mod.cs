using System;

namespace GameModManager.Models
{
    public class Mod : BaseEntity
    {
        public string Name { get; set; }
        public string Description { get; set; }
        public string Category { get; set; }
        public string Tags { get; set; }
        public string Version { get; set; }
        public string FilePath { get; set; }
        public bool IsActive { get; set; }
        public string FileHash { get; set; }
        public long FileSize { get; set; }
        public DateTime AddedDate { get; set; }
    }
}
