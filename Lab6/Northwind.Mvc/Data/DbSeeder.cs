using Northwind.Mvc.Models;

namespace Northwind.Mvc.Data;

public static class DbSeeder
{
    public static void Seed(ApplicationDbContext context)
    {
        // Önce eski verileri temizle
        context.ContactInfos.RemoveRange(context.ContactInfos);
        context.Shippers.RemoveRange(context.Shippers);
        context.SaveChanges();

        var shippers = new List<Shipper>
        {
            new Shipper { CompanyName = "Speedy Express", Phone = "(503) 555-9831" },
            new Shipper { CompanyName = "United Package", Phone = "(503) 555-3199" },
            new Shipper { CompanyName = "Federal Shipping", Phone = "(503) 555-9931" }
        };
        context.Shippers.AddRange(shippers);
        context.SaveChanges();

        var contacts = new List<ContactInfo>
        {
            new ContactInfo { ShipperId = shippers[0].ShipperId, Email = "speedy@express.com", Website = "www.speedyexpress.com", Phone = "(503) 555-9831", Address = "123 Main St", City = "Portland", Country = "USA", PostalCode = "97201", IsActive = true },
            new ContactInfo { ShipperId = shippers[1].ShipperId, Email = "info@unitedpackage.com", Website = "www.unitedpackage.com", Phone = "(503) 555-3199", Address = "456 Oak Ave", City = "Seattle", Country = "USA", PostalCode = "98101", IsActive = true },
            new ContactInfo { ShipperId = shippers[2].ShipperId, Email = "contact@fedshipping.com", Website = "www.fedshipping.com", Phone = "(503) 555-9931", Address = "789 Pine Rd", City = "New York", Country = "USA", PostalCode = "10001", IsActive = true }
        };
        context.ContactInfos.AddRange(contacts);
        context.SaveChanges();
    }
}