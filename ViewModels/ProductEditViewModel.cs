using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;

namespace TradeVerse.ViewModels
{
    public class ProductEditViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "اسم المنتج مطلوب")]
        [StringLength(100)]
        [Display(Name = "اسم المنتج")]
        public string Name { get; set; }

        [Required(ErrorMessage = "وصف المنتج مطلوب")]
        [Display(Name = "الوصف")]
        public string Description { get; set; }

        [Required(ErrorMessage = "سعر المنتج مطلوب")]
        [Range(0.01, 1000000.00, ErrorMessage = "يجب أن يكون السعر بين 0.01 و 1,000,000.00")]
        [Display(Name = "السعر")]
        public decimal Price { get; set; }

        [Required(ErrorMessage = "يجب اختيار فئة للمنتج")]
        [Display(Name = "الفئة")]
        public int CategoryId { get; set; }

        // لعرض الصورة الحالية
        public string? ExistingImageUrl { get; set; }

        // لرفع صورة جديدة (اختياري)
        [Display(Name = "تغيير صورة المنتج (اختياري)")]
        public IFormFile? ImageFile { get; set; }

        // لتعبئة القائمة المنسدلة
        public SelectList? Categories { get; set; }
    }
}
