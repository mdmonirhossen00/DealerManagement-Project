using System;
using System.ComponentModel.DataAnnotations;

namespace DealerManagement.Model.Entities
{
    public class Menu
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Menu Name is required.")]
        [StringLength(100)]
        [Display(Name = "Menu Name")]
        public string Name { get; set; } = string.Empty;

        [StringLength(100)]
        public string? Controller { get; set; }

        [StringLength(100)]
        public string? Action { get; set; }

        [StringLength(250)]
        public string? Url { get; set; }

        [StringLength(100)]
        [Display(Name = "Icon Class")]
        public string? IconClass { get; set; }

        [Display(Name = "Parent Menu")]
        public int ParentId { get; set; }

        [Display(Name = "Sub Parent")]
        public int SubParentId { get; set; }

        [Display(Name = "Sub Child")]
        public int SubChildId { get; set; }

        [Display(Name = "Display Order")]
        public int DisplayOrder { get; set; }

        [StringLength(100)]
        public string? Module { get; set; }

        public bool IsActive { get; set; } = true;
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        [Range(1, int.MaxValue, ErrorMessage = "Order Level must be at least 1.")]
        [Display(Name = "Order Level")]
        public int OrderLevel { get; set; } = 1;

        public string? Operation { get; set; }

        // Computed / UI properties matching ShampanERP
        public int TotalChild { get; set; }
        public int TotalSubChild { get; set; }
    }
}

