// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using EricksonLopez.ValueObjects;
using EricksonLopez.ValueObjects.Commercial;

namespace EricksonLopez.ValueObjects.Samples.Levels;

/// <summary>
/// Level 10: Enterprise Domain-Driven Design (DDD) &amp; Multi-Tenant SaaS Architecture.
/// Demonstrates Aggregate Roots composed purely of Value Objects across Clean Architecture boundaries.
/// </summary>
public sealed class Level10_EnterpriseDddPatterns : ILevel
{
    /// <inheritdoc />
    public int LevelNumber => 10;

    /// <inheritdoc />
    public string Title => "Enterprise Reference Architecture";

    /// <inheritdoc />
    public Task RunAsync()
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("\n===============================================================================");
        Console.WriteLine(" [LEVEL 10] ENTERPRISE ARCHITECTURE: DDD, MULTI-TENANCY, AUDIT, AND DATERANGE");
        Console.WriteLine("===============================================================================");
        Console.ResetColor();

        Console.WriteLine("[1. Multi-Tenant Context & Licensing]");
        TenantCode tenant = TenantCode.Create("acme-global-corp").Value;
        LicenseKey license = LicenseKey.Create("ABCD-EF01-2345-6789").Value;
        TimeZoneCode tz = TimeZoneCode.Create("America/Santo_Domingo").Value;
        LanguageCode lang = LanguageCode.Create("en").Value;
        LocaleCode locale = LocaleCode.Create("en-US").Value;
        WebsiteUrl webUrl = WebsiteUrl.Create("https://acme.enterprise.com").Value;

        Console.WriteLine($"  - Tenant={tenant}, License={license}, Config={tz}/{lang}/{locale}, URL={webUrl}");

        Console.WriteLine("\n[2. Complete Audit Traceability]");
        CreatedBy createdBy = CreatedBy.Create("usr-system-provisioner").Value;
        ModifiedBy modifiedBy = ModifiedBy.Create("usr-finance-admin").Value;
        DeletedBy deletedBy = DeletedBy.Create("usr-compliance-archiver").Value;
        Subject subject = Subject.Create("Monthly Billing Batch Approval").Value;
        MessageBody body = MessageBody.Create("Automated reconciliation completed across all tenants.").Value;
        Comment comment = Comment.Create("Approved after automated invariant verification.").Value;
        FileName fileName = FileName.Create("Billing_Report_August_2026.pdf").Value;
        ContentType mime = ContentType.Create("application/pdf").Value;
        Console.WriteLine($"  - Audit: {createdBy} -> {modifiedBy} / {deletedBy}, Subject='{subject}', Body='{body}', Attachment='{fileName}' ({mime}), Note='{comment}'");

        Console.WriteLine("\n[3. DateRange & BusinessDate]");
        DateRange deliveryWindow = DateRange.Create(new DateOnly(2026, 8, 30), new DateOnly(2026, 9, 7)).Value;
        DateRange q3 = DateRange.Create(new DateOnly(2026, 7, 1), new DateOnly(2026, 9, 30)).Value;
        BusinessDate invoiceDate = BusinessDate.Create(new DateOnly(2026, 8, 24)).Value;
        BusinessDate dueDate = BusinessDate.Create(new DateOnly(2026, 9, 24)).Value;
        Console.WriteLine($"  - Delivery={deliveryWindow} ({deliveryWindow.DurationInDays}d), Q3 overlaps={q3.Overlaps(deliveryWindow)}, Issue={invoiceDate} < Due={dueDate}");

        Console.WriteLine("\n[4. Composite Aggregate Root: EnterpriseOrder]");
        var order = new EnterpriseOrder(
            id: Guid.NewGuid(),
            tenant: tenant,
            orderNumber: OrderNumber.Create("ORD-2026-9001").Value,
            customerCode: CustomerCode.Create("CUST-7700").Value,
            currency: CurrencyCode.USD,
            createdBy: createdBy,
            deliveryWindow: deliveryWindow,
            invoiceDate: invoiceDate);

        order.AddItem(SKU.Create("LAPTOP-DEV-PRO").Value, Quantity.Create(2).Value, Money.USD(1500.00m));
        order.AddItem(SKU.Create("MONITOR-4K-27").Value, Quantity.Create(4).Value, Money.USD(400.00m));

        Money subtotal = order.CalculateSubtotal();
        TaxRate taxRate = TaxRate.Create(18.0m).Value;
        Money taxAmount = taxRate.CalculateTax(subtotal);
        Money total = subtotal + taxAmount;
        Money[] schedule = PaymentTermSchedule.AllocateInstallments(
            total,
            [StandardPaymentTerm.Create(dueDays: 15, paymentPercentage: 50m).Value, StandardPaymentTerm.Create(dueDays: 30, paymentPercentage: 50m).Value]).Value;

        Console.WriteLine($"  - Order {order.OrderNumber} (Tenant={order.Tenant}): Lines={order.Items.Count}, Subtotal={subtotal}, Tax={taxAmount}, Total={total}");
        Console.WriteLine($"  - Installments: 50%={schedule[0]}, 50%={schedule[1]}");

        return Task.CompletedTask;
    }

    private sealed class EnterpriseOrder
    {
        public Guid Id { get; }
        public TenantCode Tenant { get; }
        public OrderNumber OrderNumber { get; }
        public CustomerCode CustomerCode { get; }
        public CurrencyCode Currency { get; }
        public CreatedBy CreatedBy { get; }
        public DateRange DeliveryWindow { get; }
        public BusinessDate InvoiceDate { get; }
        public List<OrderItem> Items { get; } = [];

        public EnterpriseOrder(
            Guid id,
            TenantCode tenant,
            OrderNumber orderNumber,
            CustomerCode customerCode,
            CurrencyCode currency,
            CreatedBy createdBy,
            DateRange deliveryWindow,
            BusinessDate invoiceDate)
        {
            Id = id;
            Tenant = tenant;
            OrderNumber = orderNumber;
            CustomerCode = customerCode;
            Currency = currency;
            CreatedBy = createdBy;
            DeliveryWindow = deliveryWindow;
            InvoiceDate = invoiceDate;
        }

        public void AddItem(SKU sku, Quantity quantity, Money unitPrice) =>
            Items.Add(new OrderItem(sku, quantity, unitPrice));

        public Money CalculateSubtotal()
        {
            Money acc = Money.Zero(Currency);
            foreach (OrderItem item in Items)
            {
                acc += item.UnitPrice * item.Quantity.Value;
            }

            return acc;
        }
    }

    private sealed record OrderItem(SKU Sku, Quantity Quantity, Money UnitPrice);
}
