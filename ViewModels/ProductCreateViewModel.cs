using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;

namespace TradeVerse.ViewModels
{
    public class ProductCreateViewModel
    {
        [Required(ErrorMessage = "اسم المنتج مطلوب")]
        [StringLength(100)]
        [Display(Name = "اسم المنتج")]
        public string Name { get; set; }

        [Required(ErrorMessage = "وصف المنتج مطلوب")]
        [Display(Name = "الوصف")]
        public string Description { get; set; }

        [Required(ErrorMessage = "سعر المنتج مطلوب")]
        [Range(0.01, 1000000.00, ErrorMessage = "يجب أن يكون السعر أكبر من صفر.")]
        [Display(Name = "السعر")]
        public decimal Price { get; set; }

        [Required(ErrorMessage = "يجب اختيار فئة للمنتج")]
        [Display(Name = "الفئة")]
        public int CategoryId { get; set; }

        [Required(ErrorMessage = "الرجاء اختيار ملف صورة للمنتج.")]
        [Display(Name = "صورة المنتج")]
        public IFormFile ImageFile { get; set; }

        // هذه ستحمل قائمة الفئات لعرضها في القائمة المنسدلة
        public IEnumerable<SelectListItem>? Categories { get; set; }
    }
}
