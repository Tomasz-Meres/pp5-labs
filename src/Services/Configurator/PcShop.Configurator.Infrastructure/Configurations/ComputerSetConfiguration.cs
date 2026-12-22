using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PcShop.Configurator.Domain.Aggregates;
using PcShop.Configurator.Domain.Identifiers;
using PcShop.Configurator.Domain.ValueObjects;

namespace PcShop.Configurator.Infrastructure.Persistence.Configurations;

internal sealed class ComputerSetConfiguration : IEntityTypeConfiguration<ComputerSet>
{
    public void Configure(EntityTypeBuilder<ComputerSet> builder)
    {
        builder.ToTable("ComputerSets", schema: "configurator");

        // Silnie typowane identyfikatory (generowane po stronie C#, nie SQL)
        builder.HasKey(cs => cs.Id);
        builder.Property(cs => cs.Id)
            .HasConversion(id => id.Value, value => new ComputerSetId(value))
            .ValueGeneratedNever();

        builder.Property(cs => cs.CustomerId)
            .HasConversion(id => id.Value, value => new CustomerId(value))
            .IsRequired();

        builder.HasIndex(cs => cs.CustomerId);

        builder.Property(cs => cs.Currency)
            .HasMaxLength(3)
            .IsRequired();

        // Maszyna stanów zapisana jako czytelny tekst zamiast int
        builder.Property(cs => cs.State)
            .HasConversion<string>()
            .HasMaxLength(32)
            .IsRequired();

        // Właściwości wyliczane dynamicznie w C# pomijamy w schemacie SQL
        builder.Ignore(cs => cs.TotalPrice);
        builder.Ignore(cs => cs.TotalPowerDraw);
        builder.Ignore(cs => cs.PowerSupplyCapacity);

        // Kolekcja encji wewnętrznych SetComponent jako Owned Entities
        builder.OwnsMany(cs => cs.Components, componentBuilder =>
        {
            componentBuilder.ToTable("SetComponents", schema: "configurator");

            componentBuilder.WithOwner()
                .HasForeignKey("ComputerSetId");

            // Ukryty klucz cienia (ComputerSetId, Id) pozwala na dodanie kilku takich samych kości RAM / dysków
            componentBuilder.Property<int>("Id")
                .ValueGeneratedOnAdd();

            componentBuilder.HasKey("ComputerSetId", "Id");

            componentBuilder.Property(c => c.ComponentId)
                .HasConversion(id => id.Value, value => new ComponentId(value))
                .IsRequired();

            componentBuilder.Property(c => c.Name)
                .HasMaxLength(200)
                .IsRequired();

            componentBuilder.Property(c => c.Kind)
                .HasConversion<string>()
                .HasMaxLength(32)
                .IsRequired();

            // Wielopolowy Value Object Money spłaszczony do kolumn tabeli SetComponents
            componentBuilder.OwnsOne(c => c.Price, priceBuilder =>
            {
                priceBuilder.Property(m => m.Amount)
                    .HasColumnName("PriceAmount")
                    .HasPrecision(18, 2)
                    .IsRequired();

                priceBuilder.Property(m => m.Currency)
                    .HasColumnName("PriceCurrency")
                    .HasMaxLength(3)
                    .IsRequired();
            });

            componentBuilder.Navigation(c => c.Price)
                .IsRequired();

            // Jednopolowe Value Objects (HasConversion)
            componentBuilder.Property(c => c.PowerDraw)
                .HasConversion(p => p.Watts, watts => PowerDraw.Of(watts))
                .HasColumnName("PowerDrawWatts")
                .IsRequired();

            componentBuilder.Property(c => c.Socket)
                .HasConversion(
                    socket => socket != null ? socket.Value : null,
                    value => value != null ? SocketType.Parse(value) : null)
                .HasMaxLength(12);

            componentBuilder.Property(c => c.MemoryType)
                .HasConversion(
                    memoryType => memoryType != null ? memoryType.Value : null,
                    value => value != null ? MemoryType.Parse(value) : null)
                .HasMaxLength(8);
        });

        // Zapis i odczyt kolekcji bezpośrednio przez prywatne pole _components
        builder.Navigation(cs => cs.Components)
            .HasField("_components")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}