using projek_pbo.model;

namespace projek_pbo.repository
{
    public interface IPenyewaanRepository
    {
        List<Penyewa> AmbilPenyewa();
        List<AlatPertanian> AmbilAlatTersedia();
        List<Penyewaan> AmbilRiwayat(string cari);
        int SimpanSewaDanPembayaran(Penyewaan sewa);
        Penyewaan? AmbilSewa(int id);
        void UbahStatusPembayaran(Pembayaran pembayaran);
        List<Penyewaan> AmbilSewaAktif(string namaPenyewa);
        List<Penyewaan> AmbilTerakhir(int jumlah);
        int HitungAktif();
        int HitungTerlambat(DateTime hariIni);
        decimal TotalPembayaranLunas(DateTime awal, DateTime akhir);
    }
}
