using projek_pbo.model;
using projek_pbo.repository;

namespace projek_pbo.controller
{
    public class c_Penyewaan
    {
        private readonly IPenyewaanRepository penyewaanRepository = new PenyewaanRepository();

        private static void PastikanAkses()
        {
            if (c_Auth.PenggunaAktif?.MenuTersedia().Contains(MenuAplikasi.KelolaSewa) != true)
                throw new InvalidOperationException("Anda tidak memiliki akses Kelola Sewa.");
        }

        public List<Penyewaan> AmbilSewaAktif(string cariNamaPenyewa = "")
        {
            PastikanAkses();
            return penyewaanRepository.AmbilSewaAktif(cariNamaPenyewa);
        }

        public List<Penyewa> AmbilPenyewa() { PastikanAkses(); return penyewaanRepository.AmbilPenyewa(); }
        public List<AlatPertanian> AmbilAlatTersedia() { PastikanAkses(); return penyewaanRepository.AmbilAlatTersedia(); }
        public List<Penyewaan> AmbilRiwayat(string cari = "") { PastikanAkses(); return penyewaanRepository.AmbilRiwayat(cari); }

        public Penyewaan Hitung(Penyewa penyewa, AlatPertanian alat, DateTime mulai, DateTime kembali)
        {
            return new Penyewaan(0, penyewa, alat, alat.TarifPerHari, mulai, kembali, StatusSewa.Aktif);
        }

        public Hasil BuatSewa(Penyewa penyewa, AlatPertanian alat, DateTime mulai, DateTime kembali,
            string metode, decimal diterima, string bank, string referensi)
        {
            return Hasil.Coba(() =>
            {
                PastikanAkses();
                if (mulai.Date != DateTime.Today)
                    throw new ArgumentException("Transaksi sewa langsung dimulai hari ini.");
                if (penyewa.Nama.Length > 100 || penyewa.NoTelepon.Length > 20 || penyewa.Alamat.Length > 200)
                    throw new ArgumentException("Data penyewa melebihi panjang yang diizinkan.");
                var sewa = Hitung(penyewa, alat, mulai, kembali);
                sewa.BuatPembayaran(metode, DateTime.Today, diterima, bank, referensi);
                alat.Sewakan();
                int id = penyewaanRepository.SimpanSewaDanPembayaran(sewa);

                string keterangan = sewa.Pembayaran is PembayaranTunai tunai
                    ? $"Pembayaran lunas. Kembalian: Rp{tunai.Kembalian:N2}"
                    : "Pembayaran menunggu verifikasi.";
                return $"Sewa #{id} berhasil disimpan. {keterangan}";
            });
        }

        // Petugas memastikan uang transfer sudah masuk, lalu pembayaran dilunasi.
        public Hasil CatatPembayaran(int penyewaanId)
        {
            return Hasil.Coba(() =>
            {
                PastikanAkses();
                Pembayaran bayar = penyewaanRepository.AmbilSewa(penyewaanId)?.Pembayaran
                    ?? throw new InvalidOperationException("Pembayaran tidak ditemukan.");
                bayar.Lunasi();
                penyewaanRepository.UbahStatusPembayaran(bayar);
                return $"Pembayaran sewa #{penyewaanId} sudah lunas.";
            });
        }
    }
}
