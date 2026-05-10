using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;
using Registiq.Entities;

namespace Registiq.Context;

public partial class AppDbContext : DbContext
{
    public AppDbContext()
    {
    }

    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public virtual DbSet<Cancellation> Cancellations { get; set; }

    public virtual DbSet<Employer> Employers { get; set; }

    public virtual DbSet<Equipment> Equipment { get; set; }

    public virtual DbSet<EquipmentCategory> EquipmentCategories { get; set; }

    public virtual DbSet<EquipmentReceipt> EquipmentReceipts { get; set; }
    public virtual DbSet<EquipmentMovement> EquipmentMovements { get; set; }

    public virtual DbSet<EquipmentRepair> EquipmentRepairs { get; set; }
    public virtual DbSet<Inventory> Inventories { get; set; }

    public virtual DbSet<InventoryHistory> InventoryHistories { get; set; }

    public virtual DbSet<Log> Logs { get; set; }

    public virtual DbSet<Repair> Repairs { get; set; }

    public virtual DbSet<SuppliesCategory> SuppliesCategories { get; set; }

    public virtual DbSet<Supply> Supplies { get; set; }

    public virtual DbSet<User> Users { get; set; }

    

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
#warning To protect potentially sensitive information in your connection string, you should move it out of source code. You can avoid scaffolding the connection string by using the Name= syntax to read it from configuration - see https://go.microsoft.com/fwlink/?linkid=2131148. For more guidance on storing connection strings, see https://go.microsoft.com/fwlink/?LinkId=723263.
        => optionsBuilder.UseSqlite("Data Source=Registiq.db");

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Cancellation>(entity =>
        {
            entity.ToTable("Cancellation");

            entity.HasIndex(e => e.SuppliesId, "idx_cancellation_suppliesid");

            entity.Property(e => e.CancellationId).HasColumnName("CancellationID");
            entity.Property(e => e.DateCancellation).HasColumnType("DATETIME");
            entity.Property(e => e.Note).HasColumnType("TEXT(255)");
            entity.Property(e => e.SuppliesId).HasColumnName("SuppliesID");

            entity.HasOne(d => d.Supplies).WithMany(p => p.Cancellations).HasForeignKey(d => d.SuppliesId);
        });

        modelBuilder.Entity<Employer>(entity =>
        {
            entity.Property(e => e.EmployerId).HasColumnName("EmployerID");
            entity.Property(e => e.FullName).HasColumnType("TEXT(150)");
            entity.Property(e => e.Gender).HasColumnType("TEXT(10)");
            entity.Property(e => e.Post).HasColumnType("TEXT(50)");
        });

        modelBuilder.Entity<Equipment>(entity =>
        {
            entity.HasKey(e => e.ItemId);

            entity.HasIndex(e => e.CategoryId, "idx_equipment_categoryid");

            entity.HasIndex(e => e.DateLastReceipt, "idx_equipment_datelastreceipt");

            entity.Property(e => e.ItemId).HasColumnName("ItemID");
            entity.Property(e => e.CategoryId).HasColumnName("CategoryID");
            entity.Property(e => e.DateLastReceipt).HasColumnType("DATETIME");
            entity.Property(e => e.Title).HasColumnType("TEXT(50)");
            entity.Property(e => e.CardNumber).HasColumnType("TEXT(50)");
            entity.Property(e => e.InventoryNumber).HasColumnType("TEXT(50)");
            entity.Property(e => e.OkofCode).HasColumnType("TEXT(50)");
            entity.Property(e => e.AssetType).HasColumnType("TEXT(50)");
            entity.Property(e => e.AccountNumber).HasColumnType("TEXT(50)");
            entity.Property(e => e.AccountingAcceptanceDate).HasColumnType("DATETIME");
            entity.Property(e => e.BalanceValue).HasColumnType("DECIMAL(18,2)");
            entity.Property(e => e.AccumulatedDepreciation).HasColumnType("DECIMAL(18,2)");
            entity.Property(e => e.CurrentDepartment).HasColumnType("TEXT(100)");
            entity.Property(e => e.CurrentResponsiblePerson).HasColumnType("TEXT(150)");
            entity.Ignore(e => e.ResidualValue);
            entity.HasOne(d => d.Category).WithMany(p => p.Equipment).HasForeignKey(d => d.CategoryId);
        });
        modelBuilder.Entity<EquipmentMovement>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.ToTable("EquipmentMovement");

            entity.HasIndex(e => e.EquipmentId, "idx_equipmentmovement_equipmentid");

            entity.Property(e => e.Id).HasColumnName("Id");
            entity.Property(e => e.EquipmentId).HasColumnName("EquipmentID");
            entity.Property(e => e.MovementDate).HasColumnType("DATETIME");
            entity.Property(e => e.DocumentName).HasColumnType("TEXT(100)");
            entity.Property(e => e.DocumentNumber).HasColumnType("TEXT(50)");
            entity.Property(e => e.Department).HasColumnType("TEXT(100)");
            entity.Property(e => e.ResponsiblePerson).HasColumnType("TEXT(150)");

            entity.HasOne(d => d.Equipment).WithMany(p => p.Movements).HasForeignKey(d => d.EquipmentId);
        });

        modelBuilder.Entity<EquipmentRepair>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.ToTable("EquipmentRepair");

            entity.HasIndex(e => e.EquipmentId, "idx_equipmentrepair_equipmentid");

            entity.Property(e => e.Id).HasColumnName("Id");
            entity.Property(e => e.EquipmentId).HasColumnName("EquipmentID");
            entity.Property(e => e.RepairDate).HasColumnType("DATETIME");
            entity.Property(e => e.DocumentName).HasColumnType("TEXT(100)");
            entity.Property(e => e.DocumentNumber).HasColumnType("TEXT(50)");
            entity.Property(e => e.RepairCost).HasColumnType("DECIMAL(18,2)");

            entity.HasOne(d => d.Equipment).WithMany(p => p.Repairs).HasForeignKey(d => d.EquipmentId);
        });
        modelBuilder.Entity<EquipmentCategory>(entity =>
        {
            entity.HasKey(e => e.CategoryId);

            entity.ToTable("EquipmentCategory");

            entity.Property(e => e.CategoryId).HasColumnName("CategoryID");
            entity.Property(e => e.Name).HasColumnType("TEXT(50)");
        });

        modelBuilder.Entity<EquipmentReceipt>(entity =>
        {
            entity.HasKey(e => e.ReceiptId);

            entity.HasIndex(e => e.ItemId, "idx_equipmentreceipts_itemid");

            entity.Property(e => e.ReceiptId).HasColumnName("ReceiptID");
            entity.Property(e => e.DateReceipt).HasColumnType("DATETIME");
            entity.Property(e => e.ItemId).HasColumnName("ItemID");
            entity.Property(e => e.Note).HasColumnType("TEXT(255)");
            entity.Property(e => e.Supplier).HasColumnType("TEXT(100)");

            entity.HasOne(d => d.Item).WithMany(p => p.EquipmentReceipts).HasForeignKey(d => d.ItemId);
        });

        modelBuilder.Entity<Inventory>(entity =>
        {
            entity.HasKey(e => e.InventoryNumber);

            entity.ToTable("Inventory");

            entity.HasIndex(e => e.DateDebiting, "idx_inventory_datedebiting");

            entity.HasIndex(e => e.EmployerId, "idx_inventory_employerid");

            entity.HasIndex(e => e.ItemId, "idx_inventory_itemid");

            entity.Property(e => e.DateDebiting).HasColumnType("DATETIME");
            entity.Property(e => e.EmployerId).HasColumnName("EmployerID");
            entity.Property(e => e.ItemId).HasColumnName("ItemID");
            entity.Property(e => e.Note).HasColumnType("TEXT(255)");
            entity.Property(e => e.DisposalReason).HasColumnType("TEXT(255)");
            entity.Property(e => e.Status).HasColumnType("TEXT(255)");

            entity.HasOne(d => d.Employer).WithMany(p => p.Inventories).HasForeignKey(d => d.EmployerId);

            entity.HasOne(d => d.Item).WithMany(p => p.Inventories).HasForeignKey(d => d.ItemId);
        });

        modelBuilder.Entity<InventoryHistory>(entity =>
        {
            entity.HasKey(e => e.HistoryId);

            entity.ToTable("InventoryHistory");

            entity.HasIndex(e => e.InventoryNumber, "idx_inventoryhistory_inventory");

            entity.Property(e => e.HistoryId).HasColumnName("HistoryID");
            entity.Property(e => e.Action).HasColumnType("TEXT(50)");
            entity.Property(e => e.DateChange).HasColumnType("DATETIME");
            entity.Property(e => e.EmployerId).HasColumnName("EmployerID");
            entity.Property(e => e.Note).HasColumnType("TEXT(255)");

            entity.HasOne(d => d.Employer).WithMany(p => p.InventoryHistories).HasForeignKey(d => d.EmployerId);

            entity.HasOne(d => d.InventoryNumberNavigation).WithMany(p => p.InventoryHistories).HasForeignKey(d => d.InventoryNumber);
        });

        modelBuilder.Entity<Log>(entity =>
        {
            entity.Property(e => e.LogId).HasColumnName("LogID");
            entity.Property(e => e.Action).HasColumnType("TEXT(255)");
            entity.Property(e => e.Timestamp)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnType("DATETIME");
            entity.Property(e => e.UserId).HasColumnName("UserID");

            entity.HasOne(d => d.User).WithMany(p => p.Logs).HasForeignKey(d => d.UserId);
        });

        modelBuilder.Entity<Repair>(entity =>
        {
            entity.HasKey(e => e.RequestId);

            entity.ToTable("Repair");

            entity.HasIndex(e => e.InventoryNumber, "idx_repair_inventorynumber");

            entity.Property(e => e.RequestId).HasColumnName("RequestID");
            entity.Property(e => e.DateRequest).HasColumnType("DATETIME");
            entity.Property(e => e.Note).HasColumnType("TEXT(255)");
            entity.Property(e => e.Status).HasColumnType("TEXT(50)");

            entity.HasOne(d => d.InventoryNumberNavigation).WithMany(p => p.Repairs).HasForeignKey(d => d.InventoryNumber);
        });

        modelBuilder.Entity<SuppliesCategory>(entity =>
        {
            entity.HasKey(e => e.CategoryId);

            entity.ToTable("SuppliesCategory");

            entity.Property(e => e.CategoryId).HasColumnName("CategoryID");
            entity.Property(e => e.Name).HasColumnType("TEXT(50)");
        });

        modelBuilder.Entity<Supply>(entity =>
        {
            entity.HasKey(e => e.SuppliesId);

            entity.HasIndex(e => e.CategoryId, "idx_supplies_categoryid");

            entity.HasIndex(e => e.DateLastReceipt, "idx_supplies_datelastreceipt");

            entity.Property(e => e.SuppliesId).HasColumnName("SuppliesID");
            entity.Property(e => e.CategoryId).HasColumnName("CategoryID");
            entity.Property(e => e.DateLastReceipt).HasColumnType("DATETIME");
            entity.Property(e => e.Title).HasColumnType("TEXT(50)");

            entity.HasOne(d => d.Category).WithMany(p => p.Supplies).HasForeignKey(d => d.CategoryId);
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.HasIndex(e => e.Username, "IX_Users_Username").IsUnique();

            entity.Property(e => e.UserId).HasColumnName("UserID");
            entity.Property(e => e.PasswordHash).HasColumnType("TEXT(255)");
            entity.Property(e => e.Role).HasColumnType("TEXT(50)");
            entity.Property(e => e.Username).HasColumnType("TEXT(50)");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
