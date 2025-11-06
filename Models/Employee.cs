using System.ComponentModel.DataAnnotations;

namespace UMFST.MIP.BookStore.Models
{
    public class Employee
    {
        [Key]
        public int EmployeeId { get; set; }
        public string Name { get; set; }
    }
}
