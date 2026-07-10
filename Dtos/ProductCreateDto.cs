using System.ComponentModel.DataAnnotations;

namespace BasicAPI.Dtos
{
   public class ProductCreateDto
    {
        [Required]
        public string Name { get; set; } = string.Empty;

        [Range(0.01, double.MaxValue)]
        public decimal Price { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Danh mục không hợp lệ.")]
        public int CategoryId { get; set; }
    }
}