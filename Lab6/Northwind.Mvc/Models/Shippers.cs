using System.ComponentModel.DataAnnotations;

namespace Northwind.Mvc.Models;

public class Shipper
{
    [Key]
    public int ShipperId { get; set; }

    public string? CompanyName { get; set; }
    public string? Phone { get; set; }

    public ICollection<ContactInfo>? ContactInfos { get; set; }
}