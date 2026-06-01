using System;
using System.Collections.Generic;

namespace GameModManager.Models
{
    public class Profile : BaseEntity
    {
        public string Name { get; set; }
        public string Description { get; set; }
        public DateTime CreatedDate { get; set; }
        public List<Mod> Mods { get; set; } = new();
        public override string ToString() => Name;
    }
}
