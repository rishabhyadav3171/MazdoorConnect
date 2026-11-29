using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MazdoorConnect.Shared.Dtos
{
    public class SkillDto
    {
        public int SkillId { get; set; }
        public string NameHindi { get; set; } = string.Empty;
        public string NameEnglish { get; set; } = string.Empty;
        public string IconName { get; set; } = string.Empty;
    }
}
