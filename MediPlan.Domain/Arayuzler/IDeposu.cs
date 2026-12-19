using MediPlan.Domain.Temel;

namespace MediPlan.Domain.Arayuzler;

/// <summary>
/// Veri deposu sözleşmesi. Veritabanının nasıl çalıştığını bilmez, sadece neler yapılabileceğini söyler.
/// </summary>
public interface IDeposu<T> where T : TemelVarlik
{
    // Filtreleme ve sıralama için sorgulanabilir liste
    IQueryable<T> Sorgu();

    T? IdIleGetir(int id);

    List<T> TumunuGetir();

    void Ekle(T varlik);

    void Guncelle(T varlik);

    void Sil(T varlik);
}