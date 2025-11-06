using System.ComponentModel.DataAnnotations;

namespace UMFST.MIP.BookStore.Models
{
    public class Store
    {
        [Key]
        public int StoreId { get; set; }
        public string Name { get; set; }
        public string Currency { get; set; }
    }
}
