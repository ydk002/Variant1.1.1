using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace UMFST.MIP.BookStore.Models
{
    public class Author
    {
        [Key]
        public int AuthorId { get; set; }

        [Required]
        public string Name { get; set; }

        public virtual ICollection<Book> Books { get; set; } = new List<Book>();
    }
}

