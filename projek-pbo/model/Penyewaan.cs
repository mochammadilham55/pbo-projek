namespace projek_pbo.model
{
    public class Penyewaan
    {
        private const int BatasHariDiskon = 7;
        private const decimal PersenDiskon = 0.10m;

        public int Id { get; }
        public Penyewa Penyewa { get; }
        public AlatPertanian Alat { get; }
        public decimal TarifPerHari { get; }
        public DateTime TanggalMulai { get; }
        public DateTime TanggalRencanaKembali { get; }
        public StatusSewa Status { get; private set; }
        public Pembayaran? Pembayaran { get; private set; }

        public Penyewaan(int id, Penyewa penyewa, AlatPertanian alat, decimal tarifPerHari,
            DateTime tanggalMulai, DateTime tanggalRencanaKembali, StatusSewa status,
            Pembayaran? pembayaran = null)
        {
            if (tanggalRencanaKembali.Date <= tanggalMulai.Date)
                throw new ArgumentException("Tanggal rencana kembali harus setelah tanggal mulai.");
            if (tarifPerHari <= 0)
                throw new ArgumentException("Tarif per hari harus lebih dari 0.");

            Id = id;
            Penyewa = penyewa;
            Alat = alat;
            TarifPerHari = tarifPerHari;
            TanggalMulai = tanggalMulai.Date;
            TanggalRencanaKembali = tanggalRencanaKembali.Date;
            Status = status;
            Pembayaran = pembayaran;
        }

        public int Durasi => (TanggalRencanaKembali - TanggalMulai).Days;

        public decimal HitungBiayaDasar()
        {
            return TarifPerHari * Durasi;
        }

        public decimal HitungDiskon()
        {
            int hariDiskon = Math.Max(0, Durasi - BatasHariDiskon);
            return hariDiskon * TarifPerHari * PersenDiskon;
        }

        public decimal HitungTotalBiaya()
        {
            return HitungBiayaDasar() - HitungDiskon();
        }

        public int HitungHariTerlambat(DateTime tanggalKembali)
        {
            return Math.Max(0, (tanggalKembali.Date - TanggalRencanaKembali).Days);
        }

        // Komposisi: pembayaran hanya dibuat oleh penyewaannya, dengan nominal sebesar total biaya sewa.
        public void BuatPembayaran(string metode, DateTime tanggal, decimal jumlahDiterima,
            string bankTujuan, string noReferensi)
        {
            if (Pembayaran != null)
                throw new InvalidOperationException("Penyewaan ini sudah memiliki pembayaran.");

            Pembayaran pembayaran = Pembayaran.Buat(metode, HitungTotalBiaya(), tanggal,
                jumlahDiterima, bankTujuan, noReferensi);
            pembayaran.Proses();
            Pembayaran = pembayaran;
        }

        public void Selesaikan()
        {
            if (Status != StatusSewa.Aktif)
                throw new InvalidOperationException("Penyewaan ini sudah selesai.");
            Status = StatusSewa.Selesai;
        }
    }
}
