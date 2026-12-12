using HMS.Domain.Entities.Inventory;
using HMS.Domain.Entities.Pharmacy;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HMS.Infrastructure.Persistence.Configurations;

// ==================== Pharmacy Configurations ====================

public sealed class MedicineConfiguration : IEntityTypeConfiguration<Medicine>
{
    public void Configure(EntityTypeBuilder<Medicine> builder)
    {
        builder.ToTable("Medicines");
        builder.HasKey(m => m.Id);

        builder.Property(m => m.Code).IsRequired().HasMaxLength(40);
        builder.Property(m => m.Name).IsRequired().HasMaxLength(200);
        builder.Property(m => m.GenericName).IsRequired().HasMaxLength(200);
        builder.Property(m => m.Manufacturer).HasMaxLength(150);
        builder.Property(m => m.Category).IsRequired().HasMaxLength(80);
        builder.Property(m => m.DosageForm).IsRequired().HasMaxLength(60);
        builder.Property(m => m.Strength).HasMaxLength(80);
        builder.Property(m => m.UnitOfMeasure).IsRequired().HasMaxLength(40);
        builder.Property(m => m.DefaultMrp).HasPrecision(18, 2);
        builder.Property(m => m.CreatedBy).HasMaxLength(128);
        builder.Property(m => m.UpdatedBy).HasMaxLength(128);
        builder.Property(m => m.DeletedBy).HasMaxLength(128);
        builder.Property(m => m.RowVersion).IsRowVersion();

        builder.HasIndex(m => new { m.HospitalId, m.Code })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");

        builder.HasOne(m => m.Hospital).WithMany().HasForeignKey(m => m.HospitalId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class MedicineBatchConfiguration : IEntityTypeConfiguration<MedicineBatch>
{
    public void Configure(EntityTypeBuilder<MedicineBatch> builder)
    {
        builder.ToTable("MedicineBatches");
        builder.HasKey(b => b.Id);

        builder.Property(b => b.BatchNumber).IsRequired().HasMaxLength(60);
        builder.Property(b => b.PurchasePrice).HasPrecision(18, 2);
        builder.Property(b => b.SellingPrice).HasPrecision(18, 2);
        builder.Property(b => b.CreatedBy).HasMaxLength(128);
        builder.Property(b => b.UpdatedBy).HasMaxLength(128);
        builder.Property(b => b.DeletedBy).HasMaxLength(128);
        builder.Property(b => b.RowVersion).IsRowVersion();

        builder.HasIndex(b => new { b.BranchId, b.MedicineId, b.BatchNumber })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");

        builder.HasIndex(b => new { b.HospitalId, b.BranchId, b.MedicineId, b.ExpiryDate, b.AvailableQuantity });

        builder.HasOne(b => b.Hospital).WithMany().HasForeignKey(b => b.HospitalId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(b => b.Branch).WithMany().HasForeignKey(b => b.BranchId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(b => b.Medicine).WithMany(m => m.Batches).HasForeignKey(b => b.MedicineId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(b => b.Supplier).WithMany().HasForeignKey(b => b.SupplierId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class PharmacySaleConfiguration : IEntityTypeConfiguration<PharmacySale>
{
    public void Configure(EntityTypeBuilder<PharmacySale> builder)
    {
        builder.ToTable("PharmacySales");
        builder.HasKey(s => s.Id);

        builder.Property(s => s.SaleNumber).IsRequired().HasMaxLength(64);
        builder.Property(s => s.CustomerName).HasMaxLength(200);
        builder.Property(s => s.TotalAmount).HasPrecision(18, 2);
        builder.Property(s => s.DiscountAmount).HasPrecision(18, 2);
        builder.Property(s => s.NetAmount).HasPrecision(18, 2);
        builder.Property(s => s.DispensedBy).HasMaxLength(128);
        builder.Property(s => s.Notes).HasMaxLength(1000);
        builder.Property(s => s.CreatedBy).HasMaxLength(128);
        builder.Property(s => s.UpdatedBy).HasMaxLength(128);
        builder.Property(s => s.DeletedBy).HasMaxLength(128);
        builder.Property(s => s.RowVersion).IsRowVersion();

        builder.HasIndex(s => new { s.HospitalId, s.SaleNumber })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");

        builder.HasIndex(s => new { s.HospitalId, s.BranchId, s.DispensedAtUtc });

        builder.HasOne(s => s.Hospital).WithMany().HasForeignKey(s => s.HospitalId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(s => s.Branch).WithMany().HasForeignKey(s => s.BranchId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(s => s.Patient).WithMany().HasForeignKey(s => s.PatientId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(s => s.Prescription).WithMany().HasForeignKey(s => s.PrescriptionId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class PharmacySaleItemConfiguration : IEntityTypeConfiguration<PharmacySaleItem>
{
    public void Configure(EntityTypeBuilder<PharmacySaleItem> builder)
    {
        builder.ToTable("PharmacySaleItems");
        builder.HasKey(i => i.Id);

        builder.Property(i => i.MedicineName).IsRequired().HasMaxLength(200);
        builder.Property(i => i.BatchNumber).IsRequired().HasMaxLength(60);
        builder.Property(i => i.UnitPrice).HasPrecision(18, 2);
        builder.Property(i => i.LineTotal).HasPrecision(18, 2);

        builder.HasOne(i => i.PharmacySale).WithMany(s => s.Items).HasForeignKey(i => i.PharmacySaleId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(i => i.Medicine).WithMany().HasForeignKey(i => i.MedicineId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(i => i.MedicineBatch).WithMany().HasForeignKey(i => i.MedicineBatchId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class PharmacyReturnConfiguration : IEntityTypeConfiguration<PharmacyReturn>
{
    public void Configure(EntityTypeBuilder<PharmacyReturn> builder)
    {
        builder.ToTable("PharmacyReturns");
        builder.HasKey(r => r.Id);

        builder.Property(r => r.ReturnNumber).IsRequired().HasMaxLength(64);
        builder.Property(r => r.Reason).IsRequired().HasMaxLength(500);
        builder.Property(r => r.TotalRefundAmount).HasPrecision(18, 2);
        builder.Property(r => r.ProcessedBy).HasMaxLength(128);
        builder.Property(r => r.CreatedBy).HasMaxLength(128);
        builder.Property(r => r.UpdatedBy).HasMaxLength(128);
        builder.Property(r => r.DeletedBy).HasMaxLength(128);
        builder.Property(r => r.RowVersion).IsRowVersion();

        builder.HasIndex(r => new { r.HospitalId, r.ReturnNumber })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");

        builder.HasOne(r => r.Hospital).WithMany().HasForeignKey(r => r.HospitalId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(r => r.Branch).WithMany().HasForeignKey(r => r.BranchId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(r => r.PharmacySale).WithMany().HasForeignKey(r => r.PharmacySaleId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class PharmacyReturnItemConfiguration : IEntityTypeConfiguration<PharmacyReturnItem>
{
    public void Configure(EntityTypeBuilder<PharmacyReturnItem> builder)
    {
        builder.ToTable("PharmacyReturnItems");
        builder.HasKey(i => i.Id);

        builder.Property(i => i.RefundAmount).HasPrecision(18, 2);

        builder.HasOne(i => i.PharmacyReturn).WithMany(r => r.Items).HasForeignKey(i => i.PharmacyReturnId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(i => i.PharmacySaleItem).WithMany().HasForeignKey(i => i.PharmacySaleItemId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class PharmacyStockLedgerConfiguration : IEntityTypeConfiguration<PharmacyStockLedger>
{
    public void Configure(EntityTypeBuilder<PharmacyStockLedger> builder)
    {
        builder.ToTable("PharmacyStockLedgers");
        builder.HasKey(l => l.Id);

        builder.Property(l => l.ReferenceNumber).HasMaxLength(80);
        builder.Property(l => l.Notes).HasMaxLength(500);
        builder.Property(l => l.PerformedBy).HasMaxLength(128);
        builder.Property(l => l.CreatedBy).HasMaxLength(128);
        builder.Property(l => l.UpdatedBy).HasMaxLength(128);
        builder.Property(l => l.DeletedBy).HasMaxLength(128);
        builder.Property(l => l.RowVersion).IsRowVersion();

        builder.HasIndex(l => new { l.HospitalId, l.MedicineId, l.OccurredAtUtc });

        builder.HasOne(l => l.Hospital).WithMany().HasForeignKey(l => l.HospitalId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(l => l.Branch).WithMany().HasForeignKey(l => l.BranchId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(l => l.Medicine).WithMany().HasForeignKey(l => l.MedicineId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(l => l.MedicineBatch).WithMany().HasForeignKey(l => l.MedicineBatchId).OnDelete(DeleteBehavior.Restrict);
    }
}

// ==================== Inventory & Procurement Configurations ====================

public sealed class SupplierConfiguration : IEntityTypeConfiguration<Supplier>
{
    public void Configure(EntityTypeBuilder<Supplier> builder)
    {
        builder.ToTable("Suppliers");
        builder.HasKey(s => s.Id);

        builder.Property(s => s.Code).IsRequired().HasMaxLength(40);
        builder.Property(s => s.Name).IsRequired().HasMaxLength(200);
        builder.Property(s => s.ContactPerson).HasMaxLength(150);
        builder.Property(s => s.Phone).HasMaxLength(32);
        builder.Property(s => s.Email).HasMaxLength(200);
        builder.Property(s => s.TaxNumber).HasMaxLength(64);
        builder.Property(s => s.Address).HasMaxLength(500);
        builder.Property(s => s.PaymentTerms).HasMaxLength(100);
        builder.Property(s => s.CreatedBy).HasMaxLength(128);
        builder.Property(s => s.UpdatedBy).HasMaxLength(128);
        builder.Property(s => s.DeletedBy).HasMaxLength(128);
        builder.Property(s => s.RowVersion).IsRowVersion();

        builder.HasIndex(s => new { s.HospitalId, s.Code })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");

        builder.HasOne(s => s.Hospital).WithMany().HasForeignKey(s => s.HospitalId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class InventoryItemConfiguration : IEntityTypeConfiguration<InventoryItem>
{
    public void Configure(EntityTypeBuilder<InventoryItem> builder)
    {
        builder.ToTable("InventoryItems");
        builder.HasKey(i => i.Id);

        builder.Property(i => i.Code).IsRequired().HasMaxLength(40);
        builder.Property(i => i.Name).IsRequired().HasMaxLength(200);
        builder.Property(i => i.Category).IsRequired().HasMaxLength(80);
        builder.Property(i => i.UnitOfMeasure).IsRequired().HasMaxLength(40);
        builder.Property(i => i.StandardCost).HasPrecision(18, 2);
        builder.Property(i => i.Description).HasMaxLength(500);
        builder.Property(i => i.CreatedBy).HasMaxLength(128);
        builder.Property(i => i.UpdatedBy).HasMaxLength(128);
        builder.Property(i => i.DeletedBy).HasMaxLength(128);
        builder.Property(i => i.RowVersion).IsRowVersion();

        builder.HasIndex(i => new { i.HospitalId, i.Code })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");

        builder.HasOne(i => i.Hospital).WithMany().HasForeignKey(i => i.HospitalId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class InventoryStockBalanceConfiguration : IEntityTypeConfiguration<InventoryStockBalance>
{
    public void Configure(EntityTypeBuilder<InventoryStockBalance> builder)
    {
        builder.ToTable("InventoryStockBalances");
        builder.HasKey(b => b.Id);

        builder.Property(b => b.CreatedBy).HasMaxLength(128);
        builder.Property(b => b.UpdatedBy).HasMaxLength(128);
        builder.Property(b => b.DeletedBy).HasMaxLength(128);
        builder.Property(b => b.RowVersion).IsRowVersion();

        builder.HasIndex(b => new { b.HospitalId, b.BranchId, b.InventoryItemId })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");

        builder.HasOne(b => b.Hospital).WithMany().HasForeignKey(b => b.HospitalId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(b => b.Branch).WithMany().HasForeignKey(b => b.BranchId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(b => b.InventoryItem).WithMany(i => i.StockBalances).HasForeignKey(b => b.InventoryItemId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class StockRequisitionConfiguration : IEntityTypeConfiguration<StockRequisition>
{
    public void Configure(EntityTypeBuilder<StockRequisition> builder)
    {
        builder.ToTable("StockRequisitions");
        builder.HasKey(r => r.Id);

        builder.Property(r => r.RequisitionNumber).IsRequired().HasMaxLength(64);
        builder.Property(r => r.RequestedBy).HasMaxLength(128);
        builder.Property(r => r.ApprovedBy).HasMaxLength(128);
        builder.Property(r => r.RejectionReason).HasMaxLength(500);
        builder.Property(r => r.Notes).HasMaxLength(1000);
        builder.Property(r => r.CreatedBy).HasMaxLength(128);
        builder.Property(r => r.UpdatedBy).HasMaxLength(128);
        builder.Property(r => r.DeletedBy).HasMaxLength(128);
        builder.Property(r => r.RowVersion).IsRowVersion();

        builder.HasIndex(r => new { r.HospitalId, r.RequisitionNumber })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");

        builder.HasOne(r => r.Hospital).WithMany().HasForeignKey(r => r.HospitalId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(r => r.Branch).WithMany().HasForeignKey(r => r.BranchId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(r => r.Department).WithMany().HasForeignKey(r => r.DepartmentId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class StockRequisitionItemConfiguration : IEntityTypeConfiguration<StockRequisitionItem>
{
    public void Configure(EntityTypeBuilder<StockRequisitionItem> builder)
    {
        builder.ToTable("StockRequisitionItems");
        builder.HasKey(i => i.Id);

        builder.HasOne(i => i.StockRequisition).WithMany(r => r.Items).HasForeignKey(i => i.StockRequisitionId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(i => i.InventoryItem).WithMany().HasForeignKey(i => i.InventoryItemId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class PurchaseOrderConfiguration : IEntityTypeConfiguration<PurchaseOrder>
{
    public void Configure(EntityTypeBuilder<PurchaseOrder> builder)
    {
        builder.ToTable("PurchaseOrders");
        builder.HasKey(p => p.Id);

        builder.Property(p => p.OrderNumber).IsRequired().HasMaxLength(64);
        builder.Property(p => p.TotalAmount).HasPrecision(18, 2);
        builder.Property(p => p.ApprovedBy).HasMaxLength(128);
        builder.Property(p => p.Notes).HasMaxLength(1000);
        builder.Property(p => p.CreatedBy).HasMaxLength(128);
        builder.Property(p => p.UpdatedBy).HasMaxLength(128);
        builder.Property(p => p.DeletedBy).HasMaxLength(128);
        builder.Property(p => p.RowVersion).IsRowVersion();

        builder.HasIndex(p => new { p.HospitalId, p.OrderNumber })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");

        builder.HasOne(p => p.Hospital).WithMany().HasForeignKey(p => p.HospitalId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(p => p.Branch).WithMany().HasForeignKey(p => p.BranchId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(p => p.Supplier).WithMany().HasForeignKey(p => p.SupplierId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class PurchaseOrderItemConfiguration : IEntityTypeConfiguration<PurchaseOrderItem>
{
    public void Configure(EntityTypeBuilder<PurchaseOrderItem> builder)
    {
        builder.ToTable("PurchaseOrderItems");
        builder.HasKey(i => i.Id);

        builder.Property(i => i.UnitCost).HasPrecision(18, 2);
        builder.Property(i => i.LineTotal).HasPrecision(18, 2);

        builder.HasOne(i => i.PurchaseOrder).WithMany(p => p.Items).HasForeignKey(i => i.PurchaseOrderId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(i => i.InventoryItem).WithMany().HasForeignKey(i => i.InventoryItemId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class GoodsReceiptNoteConfiguration : IEntityTypeConfiguration<GoodsReceiptNote>
{
    public void Configure(EntityTypeBuilder<GoodsReceiptNote> builder)
    {
        builder.ToTable("GoodsReceiptNotes");
        builder.HasKey(g => g.Id);

        builder.Property(g => g.GrnNumber).IsRequired().HasMaxLength(64);
        builder.Property(g => g.SupplierInvoiceNumber).HasMaxLength(80);
        builder.Property(g => g.ReceivedBy).HasMaxLength(128);
        builder.Property(g => g.Notes).HasMaxLength(1000);
        builder.Property(g => g.CreatedBy).HasMaxLength(128);
        builder.Property(g => g.UpdatedBy).HasMaxLength(128);
        builder.Property(g => g.DeletedBy).HasMaxLength(128);
        builder.Property(g => g.RowVersion).IsRowVersion();

        builder.HasIndex(g => new { g.HospitalId, g.GrnNumber })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");

        builder.HasOne(g => g.Hospital).WithMany().HasForeignKey(g => g.HospitalId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(g => g.Branch).WithMany().HasForeignKey(g => g.BranchId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(g => g.PurchaseOrder).WithMany(p => p.GoodsReceipts).HasForeignKey(g => g.PurchaseOrderId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(g => g.Supplier).WithMany().HasForeignKey(g => g.SupplierId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class GoodsReceiptItemConfiguration : IEntityTypeConfiguration<GoodsReceiptItem>
{
    public void Configure(EntityTypeBuilder<GoodsReceiptItem> builder)
    {
        builder.ToTable("GoodsReceiptItems");
        builder.HasKey(i => i.Id);

        builder.Property(i => i.UnitCost).HasPrecision(18, 2);
        builder.Property(i => i.LotNumber).HasMaxLength(80);

        builder.HasOne(i => i.GoodsReceiptNote).WithMany(g => g.Items).HasForeignKey(i => i.GoodsReceiptNoteId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(i => i.PurchaseOrderItem).WithMany().HasForeignKey(i => i.PurchaseOrderItemId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(i => i.InventoryItem).WithMany().HasForeignKey(i => i.InventoryItemId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class StockMovementLedgerConfiguration : IEntityTypeConfiguration<StockMovementLedger>
{
    public void Configure(EntityTypeBuilder<StockMovementLedger> builder)
    {
        builder.ToTable("StockMovementLedgers");
        builder.HasKey(l => l.Id);

        builder.Property(l => l.ReferenceNumber).HasMaxLength(80);
        builder.Property(l => l.Notes).HasMaxLength(500);
        builder.Property(l => l.PerformedBy).HasMaxLength(128);
        builder.Property(l => l.CreatedBy).HasMaxLength(128);
        builder.Property(l => l.UpdatedBy).HasMaxLength(128);
        builder.Property(l => l.DeletedBy).HasMaxLength(128);
        builder.Property(l => l.RowVersion).IsRowVersion();

        builder.HasIndex(l => new { l.HospitalId, l.InventoryItemId, l.OccurredAtUtc });

        builder.HasOne(l => l.Hospital).WithMany().HasForeignKey(l => l.HospitalId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(l => l.Branch).WithMany().HasForeignKey(l => l.BranchId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(l => l.Department).WithMany().HasForeignKey(l => l.DepartmentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(l => l.InventoryItem).WithMany().HasForeignKey(l => l.InventoryItemId).OnDelete(DeleteBehavior.Restrict);
    }
}
