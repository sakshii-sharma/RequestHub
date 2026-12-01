using System;
using System.Collections.Generic;
using System.Text;

namespace RequestHub.Application.Categories
{
    public class UpdateCategoryRequest
    {
        public string Name { get; set; } = string.Empty;
        public int SlaHours { get; set; }
        public bool IsActive { get; set; }
        public bool RequiresApproval { get; set; }
        public int DepartmentId { get; set; }
    }
}
