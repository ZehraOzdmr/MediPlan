using MediPlan.Data.VeriTabani;
using MediPlan.Domain.Arayuzler;
using MediPlan.Domain.Hatalar;
using MediPlan.Domain.Temel;
using Microsoft.EntityFrameworkCore;

namespace MediPlan.Data.Depolar;

/// <summary>
/// IDeposu sözleşmesinin SQLite/EF Core ile çalışan gerçek hali.
/// T yerine Hasta, Doktor, Randevu gibi herhangi bir varlık gelebilir.
/// </summary>
public class Depo<T> : IDeposu<T> where T : TemelVarlik
{
    private readonly MediPlanVeriTabani _veriTabani;
    private readonly DbSet<T> _tablo;

    public Depo(MediPlanVeriTabani veriTabani)
    {
        _veriTabani = veriTabani;
        _tablo = veriTabani.Set<T>();
    }

    public IQueryable<T> Sorgu() => _tablo.AsNoTracking();

    public T? IdIleGetir(int id)
        => _tablo.AsNoTracking().FirstOrDefault(v => v.Id == id);

    public List<T> TumunuGetir()
        => _tablo.AsNoTracking().ToList();

    public void Ekle(T varlik)
    {
        _tablo.Add(varlik);
        Kaydet();
    }

    public void Guncelle(T varlik)
    {
        T mevcut = _tablo.Find(varlik.Id)
            ?? throw new MediPlanHatasi("Güncellenecek kayıt bulunamadı.");

        _veriTabani.Entry(mevcut).CurrentValues.SetValues(varlik);
        Kaydet();
    }

    public void Sil(T varlik)
    {
        T? mevcut = _tablo.Find(varlik.Id);
        if (mevcut is null)
            return;

        _tablo.Remove(mevcut);
        Kaydet();
    }

    private void Kaydet()
    {
        try
        {
            _veriTabani.SaveChanges();
        }
        catch (DbUpdateException hata)
        {
            throw new MediPlanHatasi(
                "Kayıt işlemi yapılamadı. Aynı kayıt zaten var ya da bu kayıt başka kayıtlarla ilişkili olabilir.",
                hata);
        }
        finally
        {
            _veriTabani.ChangeTracker.Clear();
        }
    }
}