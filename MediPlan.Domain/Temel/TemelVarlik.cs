namespace MediPlan.Domain.Temel;

/// <summary>
/// Veritabanındaki tüm nesnelerin ortak atası.
/// Her nesnenin bir kimliği (Id) ve oluşturulma tarihi vardır.
/// </summary>
public abstract class TemelVarlik
{
    public int Id { get; set; }

    public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;
}