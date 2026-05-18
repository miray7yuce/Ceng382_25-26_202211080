using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace CateringApp.Services
{
    public record PdfItemRow(string Name, int Quantity, decimal UnitPrice, decimal SubTotal, string? Options = null);

    public record ReceiptPdfData(
        int OrderId, string OrderCode, DateTime OrderDate,
        string CustomerName, string CustomerEmail,
        string CatererName, string? CatererAddress,
        string DeliveryAddress, string OrderStatus,
        decimal TotalAmount, IReadOnlyList<PdfItemRow> Items);

    public record AgreementPdfData(
        int OrderId, string OrderCode, DateTime OrderDate,
        string CustomerName, string CustomerEmail,
        string CatererName, string DeliveryAddress,
        decimal TotalAmount, IReadOnlyList<PdfItemRow> Items);

    public class PdfService
    {
        // ────────────────────────────────────────────────────────────────
        //  RECEIPT PDF
        // ────────────────────────────────────────────────────────────────
        public byte[] GenerateReceiptPdf(ReceiptPdfData d)
        {
            return Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(40);
                    page.DefaultTextStyle(x => x.FontFamily("Arial").FontSize(10).FontColor("#1a1a1a"));

                    page.Content().Column(col =>
                    {
                        // ── masthead ────────────────────────────────────
                        col.Item().BorderBottom(3).BorderColor("#0a0a0a").PaddingBottom(12).Row(row =>
                        {
                            row.RelativeItem().Column(c =>
                            {
                                c.Item().DefaultTextStyle(x =>
                                    x.FontFamily("Times New Roman").FontSize(26).Bold().FontColor("#0a0a0a"))
                                    .Text("Yummy-Yey");
                                c.Item().DefaultTextStyle(x =>
                                    x.FontSize(7).FontColor("#6a6a6a"))
                                    .Text("PREMIUM CATERING MARKETPLACE");
                            });
                            row.ConstantItem(130).Column(c =>
                            {
                                c.Item().AlignRight().DefaultTextStyle(x =>
                                    x.FontSize(8).Bold().FontColor("#6a6a6a"))
                                    .Text("ORDER RECEIPT");
                                c.Item().AlignRight().DefaultTextStyle(x =>
                                    x.FontFamily("Times New Roman").FontSize(16).Bold().FontColor("#0a0a0a"))
                                    .Text(d.OrderCode);
                                c.Item().AlignRight().DefaultTextStyle(x =>
                                    x.FontSize(8).FontColor("#6a6a6a"))
                                    .Text(d.OrderDate.ToString("dd MMM yyyy HH:mm"));
                            });
                        });

                        col.Item().PaddingTop(16);

                        // ── info grid ───────────────────────────────────
                        col.Item().Border(1).BorderColor("#c8c8c8").Table(table =>
                        {
                            table.ColumnsDefinition(c =>
                            {
                                c.ConstantColumn(130);
                                c.RelativeColumn();
                            });

                            void InfoRow(string label, string value)
                            {
                                table.Cell().Background("#f0ede6").BorderBottom(1).BorderColor("#e8e4dc")
                                    .Padding(9).DefaultTextStyle(x => x.FontSize(8).Bold().FontColor("#3a3a3a"))
                                    .Text(label);
                                table.Cell().BorderBottom(1).BorderColor("#e8e4dc")
                                    .Padding(9).DefaultTextStyle(x => x.FontSize(10).FontColor("#0a0a0a"))
                                    .Text(value);
                            }

                            InfoRow("ORDER CODE",   d.OrderCode);
                            InfoRow("ORDER DATE",   d.OrderDate.ToString("dd MMM yyyy HH:mm"));
                            InfoRow("CUSTOMER",     d.CustomerName);
                            InfoRow("EMAIL",        d.CustomerEmail);
                            InfoRow("CATERER",      d.CatererName);
                            InfoRow("DELIVERY TO",  d.DeliveryAddress);
                            InfoRow("STATUS",       d.OrderStatus.ToUpper());
                        });

                        col.Item().PaddingTop(20);

                        // ── items label ─────────────────────────────────
                        col.Item().DefaultTextStyle(x =>
                            x.FontSize(8).Bold().FontColor("#0a0a0a"))
                            .Text("ORDER ITEMS");
                        col.Item().PaddingTop(6);

                        // ── items table ─────────────────────────────────
                        col.Item().Table(table =>
                        {
                            table.ColumnsDefinition(c =>
                            {
                                c.RelativeColumn(4);
                                c.RelativeColumn(1);
                                c.RelativeColumn(2);
                                c.RelativeColumn(2);
                            });

                            // header
                            table.Header(header =>
                            {
                                header.Cell().Background("#0a0a0a").Padding(8)
                                    .DefaultTextStyle(x => x.FontSize(8).Bold().FontColor("#f8f6f1"))
                                    .Text("ITEM");
                                header.Cell().Background("#0a0a0a").Padding(8).AlignCenter()
                                    .DefaultTextStyle(x => x.FontSize(8).Bold().FontColor("#f8f6f1"))
                                    .Text("QTY");
                                header.Cell().Background("#0a0a0a").Padding(8).AlignRight()
                                    .DefaultTextStyle(x => x.FontSize(8).Bold().FontColor("#f8f6f1"))
                                    .Text("UNIT PRICE");
                                header.Cell().Background("#0a0a0a").Padding(8).AlignRight()
                                    .DefaultTextStyle(x => x.FontSize(8).Bold().FontColor("#f8f6f1"))
                                    .Text("SUBTOTAL");
                            });

                            // rows
                            bool odd = false;
                            foreach (var item in d.Items)
                            {
                                string bg = odd ? "#faf9f5" : "#ffffff";
                                odd = !odd;

                                table.Cell().Background(bg).BorderBottom(1).BorderColor("#e8e4dc").Padding(9)
                                    .Column(c =>
                                    {
                                        c.Item().DefaultTextStyle(x => x.FontSize(10).FontColor("#0a0a0a"))
                                            .Text(item.Name);
                                        if (!string.IsNullOrEmpty(item.Options))
                                            c.Item().DefaultTextStyle(x => x.FontSize(8).FontColor("#6a6a6a").Italic())
                                                .Text(item.Options);
                                    });
                                table.Cell().Background(bg).BorderBottom(1).BorderColor("#e8e4dc").Padding(9)
                                    .AlignCenter().DefaultTextStyle(x => x.FontSize(10).Bold().FontColor("#0a0a0a"))
                                    .Text($"×{item.Quantity}");
                                table.Cell().Background(bg).BorderBottom(1).BorderColor("#e8e4dc").Padding(9)
                                    .AlignRight().DefaultTextStyle(x => x.FontSize(10).FontColor("#0a0a0a"))
                                    .Text($"₺{item.UnitPrice:N2}");
                                table.Cell().Background(bg).BorderBottom(1).BorderColor("#e8e4dc").Padding(9)
                                    .AlignRight().DefaultTextStyle(x => x.FontSize(10).Bold().FontColor("#0a0a0a"))
                                    .Text($"₺{item.SubTotal:N2}");
                            }

                            // total row
                            table.Cell().ColumnSpan(3).Background("#f0ede6").BorderTop(2).BorderColor("#0a0a0a")
                                .Padding(10).AlignRight()
                                .DefaultTextStyle(x => x.FontSize(9).Bold().FontColor("#0a0a0a"))
                                .Text("TOTAL");
                            table.Cell().Background("#f0ede6").BorderTop(2).BorderColor("#0a0a0a")
                                .Padding(10).AlignRight()
                                .DefaultTextStyle(x => x.FontFamily("Times New Roman").FontSize(15).Bold().FontColor("#0a0a0a"))
                                .Text($"₺{d.TotalAmount:N2}");
                        });

                        col.Item().PaddingTop(28);

                        // ── disclaimer ──────────────────────────────────
                        col.Item().BorderTop(1).BorderColor("#c8c8c8").PaddingTop(10)
                            .DefaultTextStyle(x => x.FontSize(8).FontColor("#c8c8c8").Italic())
                            .Text($"This is a simulation — no real payment was charged.  © {DateTime.UtcNow.Year} Yummy-Yey.");
                    });

                    page.Footer().AlignRight().Text(text =>
                    {
                        text.Span("Page ").FontSize(8).FontColor("#c8c8c8");
                        text.CurrentPageNumber().FontSize(8).FontColor("#c8c8c8");
                        text.Span(" of ").FontSize(8).FontColor("#c8c8c8");
                        text.TotalPages().FontSize(8).FontColor("#c8c8c8");
                    });
                });
            })
            .GeneratePdf();
        }

        // ────────────────────────────────────────────────────────────────
        //  AGREEMENT PDF
        // ────────────────────────────────────────────────────────────────
        public byte[] GenerateAgreementPdf(AgreementPdfData d)
        {
            return Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(40);
                    page.DefaultTextStyle(x => x.FontFamily("Arial").FontSize(10).FontColor("#1a1a1a"));

                    page.Content().Column(col =>
                    {
                        // ── black header bar ────────────────────────────
                        col.Item().Background("#0a0a0a").Padding(20).Column(h =>
                        {
                            h.Item().AlignCenter()
                                .DefaultTextStyle(x => x.FontFamily("Times New Roman").FontSize(24).Bold().FontColor("#f8f6f1"))
                                .Text("Yummy-Yey");
                            h.Item().PaddingTop(4).AlignCenter()
                                .DefaultTextStyle(x => x.FontSize(9).Bold().FontColor("#f8f6f1"))
                                .Text("CATERING SERVICE AGREEMENT");
                            h.Item().PaddingTop(2).AlignCenter()
                                .DefaultTextStyle(x => x.FontSize(8).FontColor("#c8c8c8").Italic())
                                .Text("Online Order Service Contract");
                        });

                        col.Item().PaddingTop(16);

                        // ── meta block ──────────────────────────────────
                        col.Item().Border(1).BorderColor("#c8c8c8").Background("#f0ede6").Table(table =>
                        {
                            table.ColumnsDefinition(c =>
                            {
                                c.ConstantColumn(160);
                                c.RelativeColumn();
                            });

                            void MetaRow(string label, string value)
                            {
                                table.Cell().BorderBottom(1).BorderColor("#c8c8c8").Padding(8)
                                    .DefaultTextStyle(x => x.FontSize(8).Bold().FontColor("#6a6a6a"))
                                    .Text(label);
                                table.Cell().BorderBottom(1).BorderColor("#c8c8c8").Padding(8)
                                    .DefaultTextStyle(x => x.FontSize(10).Bold().FontColor("#0a0a0a"))
                                    .Text(value);
                            }

                            MetaRow("AGREEMENT NO",  $"AGR-{d.OrderCode}");
                            MetaRow("DATE",          d.OrderDate.ToString("dd MMMM yyyy"));
                            MetaRow("ORDER CODE",    d.OrderCode);
                        });

                        col.Item().PaddingTop(20);

                        // shared section header helper
                        void SectionHeader(string num, string title)
                        {
                            col.Item().BorderBottom(2).BorderColor("#0a0a0a").PaddingBottom(4)
                                .DefaultTextStyle(x => x.FontSize(8).Bold().FontColor("#0a0a0a"))
                                .Text($"{num}. {title}");
                            col.Item().PaddingTop(6);
                        }

                        // ── 1. PARTIES ──────────────────────────────────
                        SectionHeader("1", "PARTIES");
                        col.Item().Text(text =>
                        {
                            text.DefaultTextStyle(x => x.FontSize(10).FontColor("#3a3a3a").LineHeight(1.6f));
                            text.Span("This agreement is made via ");
                            text.Span("Yummy-Yey Online Catering Platform").Bold();
                            text.Span(" [Platform] between ");
                            text.Span(d.CatererName).Bold();
                            text.Span(" [Service Provider] and ");
                            text.Span($"{d.CustomerName} ({d.CustomerEmail})").Bold();
                            text.Span(" [Customer].");
                        });
                        col.Item().PaddingBottom(18);

                        // ── 2. SERVICE SCOPE ─────────────────────────────
                        SectionHeader("2", "SERVICE SCOPE");
                        col.Item().DefaultTextStyle(x => x.FontSize(10).FontColor("#3a3a3a"))
                            .Text("The Service Provider agrees to provide the following items:");
                        col.Item().PaddingTop(8);
                        col.Item().Table(table =>
                        {
                            table.ColumnsDefinition(c =>
                            {
                                c.RelativeColumn(4);
                                c.RelativeColumn(1);
                                c.RelativeColumn(2);
                                c.RelativeColumn(2);
                            });

                            table.Header(header =>
                            {
                                header.Cell().Background("#f0ede6").BorderBottom(2).BorderColor("#0a0a0a").Padding(7)
                                    .DefaultTextStyle(x => x.FontSize(8).Bold().FontColor("#3a3a3a"))
                                    .Text("ITEM");
                                header.Cell().Background("#f0ede6").BorderBottom(2).BorderColor("#0a0a0a").Padding(7).AlignCenter()
                                    .DefaultTextStyle(x => x.FontSize(8).Bold().FontColor("#3a3a3a"))
                                    .Text("QTY");
                                header.Cell().Background("#f0ede6").BorderBottom(2).BorderColor("#0a0a0a").Padding(7).AlignRight()
                                    .DefaultTextStyle(x => x.FontSize(8).Bold().FontColor("#3a3a3a"))
                                    .Text("UNIT PRICE");
                                header.Cell().Background("#f0ede6").BorderBottom(2).BorderColor("#0a0a0a").Padding(7).AlignRight()
                                    .DefaultTextStyle(x => x.FontSize(8).Bold().FontColor("#3a3a3a"))
                                    .Text("SUBTOTAL");
                            });

                            foreach (var item in d.Items)
                            {
                                table.Cell().BorderBottom(1).BorderColor("#c8c8c8").Padding(7)
                                    .DefaultTextStyle(x => x.FontSize(10)).Text(item.Name);
                                table.Cell().BorderBottom(1).BorderColor("#c8c8c8").Padding(7).AlignCenter()
                                    .DefaultTextStyle(x => x.FontSize(10).Bold()).Text($"×{item.Quantity}");
                                table.Cell().BorderBottom(1).BorderColor("#c8c8c8").Padding(7).AlignRight()
                                    .DefaultTextStyle(x => x.FontSize(10)).Text($"₺{item.UnitPrice:N2}");
                                table.Cell().BorderBottom(1).BorderColor("#c8c8c8").Padding(7).AlignRight()
                                    .DefaultTextStyle(x => x.FontSize(10).Bold()).Text($"₺{item.SubTotal:N2}");
                            }

                            table.Cell().ColumnSpan(3).Background("#f0ede6").BorderTop(2).BorderColor("#0a0a0a")
                                .Padding(8).AlignRight()
                                .DefaultTextStyle(x => x.FontSize(9).Bold().FontColor("#0a0a0a"))
                                .Text("GRAND TOTAL");
                            table.Cell().Background("#f0ede6").BorderTop(2).BorderColor("#0a0a0a")
                                .Padding(8).AlignRight()
                                .DefaultTextStyle(x => x.FontFamily("Times New Roman").FontSize(15).Bold().FontColor("#0a0a0a"))
                                .Text($"₺{d.TotalAmount:N2}");
                        });
                        col.Item().PaddingBottom(18);

                        // ── 3. DELIVERY ──────────────────────────────────
                        SectionHeader("3", "DELIVERY INFORMATION");
                        col.Item().DefaultTextStyle(x => x.FontSize(10).FontColor("#3a3a3a").LineHeight(1.6f))
                            .Text($"Delivery Address: {d.DeliveryAddress}");
                        col.Item().DefaultTextStyle(x => x.FontSize(10).FontColor("#3a3a3a").LineHeight(1.6f))
                            .Text($"Order Date: {d.OrderDate:dd/MM/yyyy HH:mm}");
                        col.Item().PaddingTop(4)
                            .DefaultTextStyle(x => x.FontSize(10).FontColor("#3a3a3a").LineHeight(1.6f))
                            .Text("The Service Provider agrees to deliver the order as soon as it is prepared.");
                        col.Item().PaddingBottom(18);

                        // ── 4. PAYMENT ───────────────────────────────────
                        SectionHeader("4", "PAYMENT TERMS");
                        col.Item().Text(text =>
                        {
                            text.DefaultTextStyle(x => x.FontSize(10).FontColor("#3a3a3a").LineHeight(1.6f));
                            text.Span("Total payment of ");
                            text.Span($"₺{d.TotalAmount:N2}").Bold().FontColor("#0a0a0a");
                            text.Span(" was simulated via the platform. This document is for educational/demo purposes only and creates no real financial obligation.");
                        });
                        col.Item().PaddingBottom(18);

                        // ── 5. TERMS ─────────────────────────────────────
                        SectionHeader("5", "TERMS AND CONDITIONS");
                        string[] terms =
                        {
                            "The Platform acts solely as an intermediary between the Customer and Service Provider.",
                            "Product quality and delivery timeline are the sole responsibility of the Service Provider.",
                            "Order cancellation is only possible before preparation begins.",
                            "The Customer is responsible for any errors in the delivery address.",
                            "For food allergies and special dietary requirements, contact the Service Provider directly.",
                            "This contract has been created digitally and its legal validity is simulated."
                        };
                        foreach (var term in terms)
                        {
                            col.Item().Row(r =>
                            {
                                r.ConstantItem(14).DefaultTextStyle(x => x.FontSize(10).FontColor("#0a0a0a")).Text("•");
                                r.RelativeItem().DefaultTextStyle(x => x.FontSize(10).FontColor("#3a3a3a").LineHeight(1.5f)).Text(term);
                            });
                            col.Item().PaddingBottom(3);
                        }

                        col.Item().PaddingTop(24);

                        // ── SIGNATURES ───────────────────────────────────
                        col.Item().BorderTop(1).BorderColor("#c8c8c8").PaddingTop(20).Row(row =>
                        {
                            row.RelativeItem().PaddingRight(16).Column(sig =>
                            {
                                sig.Item().DefaultTextStyle(x => x.FontSize(8).Bold().FontColor("#0a0a0a")).Text("CUSTOMER");
                                sig.Item().PaddingTop(4).DefaultTextStyle(x => x.FontSize(12).Bold().FontColor("#0a0a0a")).Text(d.CustomerName);
                                sig.Item().DefaultTextStyle(x => x.FontSize(8).FontColor("#6a6a6a").Italic()).Text(d.CustomerEmail);
                                sig.Item().PaddingTop(28).Height(1).BorderBottom(1).BorderColor("#0a0a0a");
                                sig.Item().PaddingTop(4).DefaultTextStyle(x => x.FontSize(7).FontColor("#c8c8c8")).Text("Signature / Digital Approval");
                                sig.Item().PaddingTop(2).DefaultTextStyle(x => x.FontSize(8).Bold().FontColor("#0a0a0a")).Text(d.OrderDate.ToString("dd/MM/yyyy"));
                            });

                            row.RelativeItem().PaddingLeft(16).Column(sig =>
                            {
                                sig.Item().DefaultTextStyle(x => x.FontSize(8).Bold().FontColor("#0a0a0a")).Text("SERVICE PROVIDER");
                                sig.Item().PaddingTop(4).DefaultTextStyle(x => x.FontSize(12).Bold().FontColor("#0a0a0a")).Text(d.CatererName);
                                sig.Item().DefaultTextStyle(x => x.FontSize(8).FontColor("#6a6a6a").Italic()).Text("Via Yummy-Yey Platform");
                                sig.Item().PaddingTop(28).Height(1).BorderBottom(1).BorderColor("#0a0a0a");
                                sig.Item().PaddingTop(4).DefaultTextStyle(x => x.FontSize(7).FontColor("#c8c8c8")).Text("Signature / Digital Approval");
                                sig.Item().PaddingTop(2).DefaultTextStyle(x => x.FontSize(8).Bold().FontColor("#0a0a0a")).Text(d.OrderDate.ToString("dd/MM/yyyy"));
                            });
                        });

                        col.Item().PaddingTop(20).BorderTop(1).BorderColor("#c8c8c8").PaddingTop(10).Column(footer =>
                        {
                            footer.Item().AlignCenter()
                                .DefaultTextStyle(x => x.FontSize(8).FontColor("#c8c8c8").Italic())
                                .Text("This agreement has been automatically generated by Yummy-Yey Online Catering Platform.");
                            footer.Item().PaddingTop(2).AlignCenter()
                                .DefaultTextStyle(x => x.FontSize(8).FontColor("#c8c8c8").Italic())
                                .Text($"Agreement No: AGR-{d.OrderCode}  |  Generated: {DateTime.UtcNow:dd/MM/yyyy HH:mm} UTC");
                            footer.Item().PaddingTop(6).AlignCenter()
                                .DefaultTextStyle(x => x.FontSize(7).FontColor("#c8c8c8"))
                                .Text("This document is for simulation purposes only and has no real legal binding.");
                        });
                    });

                    page.Footer().AlignRight().Text(text =>
                    {
                        text.Span("Page ").FontSize(8).FontColor("#c8c8c8");
                        text.CurrentPageNumber().FontSize(8).FontColor("#c8c8c8");
                    });
                });
            })
            .GeneratePdf();
        }
    }
}
