using Northwind.Mvc.Models;

namespace Northwind.Mvc.Data;

public static class DbSeeder
{
    public static void Seed(ApplicationDbContext context)
    {
        if (!context.Shippers.Any())
        {
            var shippers = new List<Shipper>
            {
                new Shipper { CompanyName = "Speedy Express", Phone = "(503) 555-9831" },
                new Shipper { CompanyName = "United Package", Phone = "(503) 555-3199" },
                new Shipper { CompanyName = "Federal Shipping", Phone = "(503) 555-9931" }
            };
            context.Shippers.AddRange(shippers);
            context.SaveChanges();
        }

        if (!context.ContactInfos.Any())
        {
            var contacts = new List<ContactInfo>
            {
                new ContactInfo { ShipperId = 1, Email = "speedy@express.com", Website = "www.speedyexpress.com", Phone = "(503) 555-9831", Address = "123 Main St", City = "Portland", Country = "USA", PostalCode = "97201" },
                new ContactInfo { ShipperId = 2, Email = "info@unitedpackage.com", Website = "www.unitedpackage.com", Phone = "(503) 555-3199", Address = "456 Oak Ave", City = "Seattle", Country = "USA", PostalCode = "98101" },
                new ContactInfo { ShipperId = 3, Email = "contact@fedshipping.com", Website = "www.fedshipping.com", Phone = "(503) 555-9931", Address = "789 Pine Rd", City = "New York", Country = "USA", PostalCode = "10001" }
            };
            context.ContactInfos.AddRange(contacts);
            context.SaveChanges();
        }
    }
}