using System;
using System.Collections.Generic;
using DataBridge.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace DataBridge.Data.Persistence;

public partial class DataBridgeContext : DbContext
{
    public DataBridgeContext(DbContextOptions<DataBridgeContext> options)
        : base(options)
    {
    }

    public virtual DbSet<Categorias> Categorias { get; set; }

    public virtual DbSet<DetalleImportacion> DetalleImportacion { get; set; }

    public virtual DbSet<LoteImportacion> LoteImportacion { get; set; }

    public virtual DbSet<Productos> Productos { get; set; }

    public virtual DbSet<Proveedores> Proveedores { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Categorias>(entity =>
        {
            entity.ToTable("CATEGORIAS");

            entity.HasIndex(e => e.Nombre, "UQ_CATEGORIAS_NOMBRE").IsUnique();

            entity.Property(e => e.Id).HasColumnName("ID");
            entity.Property(e => e.FechaRegistro)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysdatetime())")
                .HasColumnName("FECHA_REGISTRO");
            entity.Property(e => e.Nombre)
                .HasMaxLength(80)
                .HasColumnName("NOMBRE");
        });

        modelBuilder.Entity<DetalleImportacion>(entity =>
        {
            entity.ToTable("DETALLE_IMPORTACION");

            entity.HasIndex(e => e.ProductoId, "IX_DETALLE_PRODUCTO");

            entity.HasIndex(e => new { e.LoteId, e.NumeroFila }, "UQ_DETALLE_LOTE_FILA").IsUnique();

            entity.Property(e => e.Id).HasColumnName("ID");
            entity.Property(e => e.DatosOriginales).HasColumnName("DATOS_ORIGINALES");
            entity.Property(e => e.LoteId).HasColumnName("LOTE_ID");
            entity.Property(e => e.MensajeError)
                .HasMaxLength(1000)
                .HasColumnName("MENSAJE_ERROR");
            entity.Property(e => e.NumeroFila).HasColumnName("NUMERO_FILA");
            entity.Property(e => e.ProductoId).HasColumnName("PRODUCTO_ID");
            entity.Property(e => e.Resultado)
                .HasMaxLength(10)
                .IsUnicode(false)
                .HasColumnName("RESULTADO");

            entity.HasOne(d => d.Lote).WithMany(p => p.DetalleImportacion)
                .HasForeignKey(d => d.LoteId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_DETALLE_LOTE");

            entity.HasOne(d => d.Producto).WithMany(p => p.DetalleImportacion)
                .HasForeignKey(d => d.ProductoId)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("FK_DETALLE_PRODUCTOS");
        });

        modelBuilder.Entity<LoteImportacion>(entity =>
        {
            entity.ToTable("LOTE_IMPORTACION");

            entity.HasIndex(e => e.ProveedorId, "IX_LOTE_PROVEEDOR");

            entity.Property(e => e.Id).HasColumnName("ID");
            entity.Property(e => e.Archivo)
                .HasMaxLength(260)
                .HasColumnName("ARCHIVO");
            entity.Property(e => e.Estado)
                .HasMaxLength(12)
                .IsUnicode(false)
                .HasDefaultValue("PENDIENTE")
                .HasColumnName("ESTADO");
            entity.Property(e => e.FechaFin)
                .HasPrecision(0)
                .HasColumnName("FECHA_FIN");
            entity.Property(e => e.FechaInicio)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysdatetime())")
                .HasColumnName("FECHA_INICIO");
            entity.Property(e => e.Formato)
                .HasMaxLength(4)
                .IsUnicode(false)
                .HasColumnName("FORMATO");
            entity.Property(e => e.ProveedorId).HasColumnName("PROVEEDOR_ID");

            entity.HasOne(d => d.Proveedor).WithMany(p => p.LoteImportacion)
                .HasForeignKey(d => d.ProveedorId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_LOTE_PROVEEDORES");
        });

        modelBuilder.Entity<Productos>(entity =>
        {
            entity.ToTable("PRODUCTOS");

            entity.HasIndex(e => e.CategoriaId, "IX_PRODUCTOS_CATEGORIA");

            entity.HasIndex(e => new { e.ProveedorId, e.Sku }, "UQ_PRODUCTOS_PROVEEDOR_SKU").IsUnique();

            entity.Property(e => e.Id).HasColumnName("ID");
            entity.Property(e => e.CategoriaId).HasColumnName("CATEGORIA_ID");
            entity.Property(e => e.FechaRegistro)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysdatetime())")
                .HasColumnName("FECHA_REGISTRO");
            entity.Property(e => e.Nombre)
                .HasMaxLength(150)
                .HasColumnName("NOMBRE");
            entity.Property(e => e.Precio)
                .HasColumnType("decimal(12, 2)")
                .HasColumnName("PRECIO");
            entity.Property(e => e.ProveedorId).HasColumnName("PROVEEDOR_ID");
            entity.Property(e => e.Sku)
                .HasMaxLength(40)
                .HasColumnName("SKU");
            entity.Property(e => e.Stock).HasColumnName("STOCK");

            entity.HasOne(d => d.Categoria).WithMany(p => p.Productos)
                .HasForeignKey(d => d.CategoriaId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_PRODUCTOS_CATEGORIAS");

            entity.HasOne(d => d.Proveedor).WithMany(p => p.Productos)
                .HasForeignKey(d => d.ProveedorId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_PRODUCTOS_PROVEEDORES");
        });

        modelBuilder.Entity<Proveedores>(entity =>
        {
            entity.ToTable("PROVEEDORES");

            entity.HasIndex(e => e.Nombre, "UQ_PROVEEDORES_NOMBRE").IsUnique();

            entity.Property(e => e.Id).HasColumnName("ID");
            entity.Property(e => e.Activo).HasColumnName("ACTIVO");
            entity.Property(e => e.FechaRegistro)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysdatetime())")
                .HasColumnName("FECHA_REGISTRO");
            entity.Property(e => e.Nombre)
                .HasMaxLength(100)
                .HasColumnName("NOMBRE");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
