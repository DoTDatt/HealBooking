using System.ComponentModel.DataAnnotations.Schema;

namespace HealthBookingWeb.Models
{
    public class Article
    {
        public int ArticleId { get; set; }
        public string Title { get; set; }
        public string Content { get; set; }
        public string ImagePath { get; set; } 
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        [NotMapped]
        public IFormFile ImageFile { get; set; }

    }

}
